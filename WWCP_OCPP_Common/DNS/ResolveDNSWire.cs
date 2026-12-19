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

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// The fields of ResolveDNS, DNS over OCPP (white paper "DNS over OCPP", section 3), as every
    /// version of OCPP carries them: the message of OCPP 2.1, and the <c>data</c> of a DataTransfer of
    /// the vendor <see cref="VendorId"/> and the message <see cref="MessageId"/> over OCPP 2.0.1 and
    /// 1.6.
    /// </summary>
    /// <remarks>
    /// The DNS messages are base64 in JSON (RFC 4648 section 4) and byte strings in CBOR. A query is
    /// at most 700 characters of base64 and at most 512 octets; an answer is limited by the payload
    /// size its query offered, and by nothing here.
    /// </remarks>
    public static class ResolveDNSWire
    {

        #region Data

        /// <summary>
        /// The vendor of the DataTransfer that carries ResolveDNS over OCPP 2.0.1 and 1.6.
        /// </summary>
        public const String  VendorId                 = "cloud.charging.open.dns";

        /// <summary>
        /// The message of the DataTransfer that carries ResolveDNS over OCPP 2.0.1 and 1.6, and the
        /// action of the message of OCPP 2.1.
        /// </summary>
        public const String  MessageId                = "ResolveDNS";

        /// <summary>
        /// The most queries in one request.
        /// </summary>
        public const Int32   MaxQueries               = 16;

        /// <summary>
        /// The most characters of base64 of one query in JSON.
        /// </summary>
        public const Int32   MaxQueryBase64Length     = 700;

        /// <summary>
        /// The most octets of one query.
        /// </summary>
        public const Int32   MaxQueryOctets           = 512;

        /// <summary>
        /// The timeout of a request where it says none, in seconds.
        /// </summary>
        public const Byte    DefaultTimeoutSeconds    = 10;

        /// <summary>
        /// The shortest timeout of a request, in seconds.
        /// </summary>
        public const Byte    MinTimeoutSeconds        = 1;

        /// <summary>
        /// The longest timeout of a request, in seconds.
        /// </summary>
        public const Byte    MaxTimeoutSeconds        = 30;

        /// <summary>
        /// The most entries of <c>via</c>: a query is forwarded at most four times.
        /// </summary>
        public const Int32   MaxVia                   = 4;

        /// <summary>
        /// The longest identity in <c>via</c>.
        /// </summary>
        public const Int32   MaxViaLength             = 48;

        #endregion


        #region TryParseJSON(JSON, Key, AreQueries, out Messages, out ErrorResponse)

        /// <summary>
        /// Read the DNS messages of the given key of a JSON object: 1 to 16 strings of base64.
        /// </summary>
        /// <param name="JSON">The JSON object.</param>
        /// <param name="Key">"queries" or "answers".</param>
        /// <param name="AreQueries">Whether the messages are queries, which have a limit of their own.</param>
        /// <param name="Messages">The DNS messages.</param>
        /// <param name="ErrorResponse">What is wrong with them.</param>
        public static Boolean TryParseJSON(JObject                                  JSON,
                                           String                                   Key,
                                           Boolean                                  AreQueries,
                                           [NotNullWhen(true)]  out List<Byte[]>?   Messages,
                                           [NotNullWhen(false)] out String?         ErrorResponse)

            => AreQueries
                   ? TryParseJSON(JSON, Key, 1, MaxQueries, MaxQueryBase64Length, MaxQueryOctets, "A query",       out Messages, out ErrorResponse)
                   : TryParseJSON(JSON, Key, 1, MaxQueries, null,                 null,           "A DNS message", out Messages, out ErrorResponse);

        #endregion

        #region TryParseJSON(JSON, Key, MinCount, MaxCount, MaxBase64Length, MaxOctets, out Messages, out ErrorResponse)

        /// <summary>
        /// Read the DNS messages of the given key of a JSON object: strings of base64, as many as
        /// and as long as the given limits say - for the messages of DNS Push (white paper "DNS
        /// Push for OCPP", section 4.3), which are encoded as the queries of ResolveDNS are.
        /// </summary>
        /// <param name="JSON">The JSON object.</param>
        /// <param name="Key">The key of the array of the messages.</param>
        /// <param name="MinCount">The fewest messages.</param>
        /// <param name="MaxCount">The most messages.</param>
        /// <param name="MaxBase64Length">The most characters of base64 of one message; null for no limit of its own.</param>
        /// <param name="MaxOctets">The most octets of one message; null for no limit of its own.</param>
        /// <param name="Messages">The DNS messages.</param>
        /// <param name="ErrorResponse">What is wrong with them.</param>
        public static Boolean TryParseJSON(JObject                                  JSON,
                                           String                                   Key,
                                           Int32                                    MinCount,
                                           Int32                                    MaxCount,
                                           Int32?                                   MaxBase64Length,
                                           Int32?                                   MaxOctets,
                                           [NotNullWhen(true)]  out List<Byte[]>?   Messages,
                                           [NotNullWhen(false)] out String?         ErrorResponse)

            => TryParseJSON(JSON, Key, MinCount, MaxCount, MaxBase64Length, MaxOctets, "A DNS message", out Messages, out ErrorResponse);


        private static Boolean TryParseJSON(JObject                                  JSON,
                                            String                                   Key,
                                            Int32                                    MinCount,
                                            Int32                                    MaxCount,
                                            Int32?                                   MaxBase64Length,
                                            Int32?                                   MaxOctets,
                                            String                                   What,
                                            [NotNullWhen(true)]  out List<Byte[]>?   Messages,
                                            [NotNullWhen(false)] out String?         ErrorResponse)
        {

            Messages = null;

            if (JSON[Key] is not JArray array)
            {
                ErrorResponse = $"'{Key}' is missing, or not an array of DNS messages!";
                return false;
            }

            if (!TryCount(array.Count, Key, MinCount, MaxCount, out ErrorResponse))
                return false;

            var messages = new List<Byte[]>(array.Count);

            foreach (var item in array)
            {

                if (item.Type != JTokenType.String || item.Value<String>() is not String text)
                {
                    ErrorResponse = $"'{Key}' holds a value that is no string of base64!";
                    return false;
                }

                if (MaxBase64Length.HasValue && text.Length > MaxBase64Length.Value)
                {
                    ErrorResponse = $"{What} of '{Key}' has more than {MaxBase64Length.Value} characters of base64!";
                    return false;
                }

                Byte[] message;

                try
                {
                    message = Convert.FromBase64String(text);
                }
                catch (FormatException)
                {
                    ErrorResponse = $"'{Key}' holds a value that is no base64!";
                    return false;
                }

                if (!TryMessage(message, Key, MaxOctets, What, out ErrorResponse))
                    return false;

                messages.Add(message);

            }

            Messages       = messages;
            ErrorResponse  = null;
            return true;

        }

        #endregion

        #region TryParseCBOR(CBOR, Key, AreQueries, out Messages, out ErrorResponse)

        /// <summary>
        /// Read the DNS messages of the given key of a CBOR map: 1 to 16 byte strings - or, as a
        /// translation from JSON writes them, strings of base64.
        /// </summary>
        /// <param name="CBOR">The CBOR map.</param>
        /// <param name="Key">"queries" or "answers".</param>
        /// <param name="AreQueries">Whether the messages are queries, which have a limit of their own.</param>
        /// <param name="Messages">The DNS messages.</param>
        /// <param name="ErrorResponse">What is wrong with them.</param>
        public static Boolean TryParseCBOR(CBORValue                                CBOR,
                                           String                                   Key,
                                           Boolean                                  AreQueries,
                                           [NotNullWhen(true)]  out List<Byte[]>?   Messages,
                                           [NotNullWhen(false)] out String?         ErrorResponse)

            => AreQueries
                   ? TryParseCBOR(CBOR, Key, 1, MaxQueries, MaxQueryOctets, "A query",       out Messages, out ErrorResponse)
                   : TryParseCBOR(CBOR, Key, 1, MaxQueries, null,           "A DNS message", out Messages, out ErrorResponse);

        #endregion

        #region TryParseCBOR(CBOR, Key, MinCount, MaxCount, MaxOctets, out Messages, out ErrorResponse)

        /// <summary>
        /// Read the DNS messages of the given key of a CBOR map: byte strings - or, as a
        /// translation from JSON writes them, strings of base64 - as many as and as long as the
        /// given limits say; for the messages of DNS Push (white paper "DNS Push for OCPP",
        /// section 4.3).
        /// </summary>
        /// <param name="CBOR">The CBOR map.</param>
        /// <param name="Key">The key of the array of the messages.</param>
        /// <param name="MinCount">The fewest messages.</param>
        /// <param name="MaxCount">The most messages.</param>
        /// <param name="MaxOctets">The most octets of one message; null for no limit of its own.</param>
        /// <param name="Messages">The DNS messages.</param>
        /// <param name="ErrorResponse">What is wrong with them.</param>
        public static Boolean TryParseCBOR(CBORValue                                CBOR,
                                           String                                   Key,
                                           Int32                                    MinCount,
                                           Int32                                    MaxCount,
                                           Int32?                                   MaxOctets,
                                           [NotNullWhen(true)]  out List<Byte[]>?   Messages,
                                           [NotNullWhen(false)] out String?         ErrorResponse)

            => TryParseCBOR(CBOR, Key, MinCount, MaxCount, MaxOctets, "A DNS message", out Messages, out ErrorResponse);


        private static Boolean TryParseCBOR(CBORValue                                CBOR,
                                            String                                   Key,
                                            Int32                                    MinCount,
                                            Int32                                    MaxCount,
                                            Int32?                                   MaxOctets,
                                            String                                   What,
                                            [NotNullWhen(true)]  out List<Byte[]>?   Messages,
                                            [NotNullWhen(false)] out String?         ErrorResponse)
        {

            Messages = null;

            if (CBOR.Kind != CBORValueKind.Map ||
                !CBOR.TryGetValue(CBORValue.FromText(Key), out var value) ||
                value.Kind != CBORValueKind.Array)
            {
                ErrorResponse = $"'{Key}' is missing, or not an array of DNS messages!";
                return false;
            }

            var items = value.AsArray();

            if (!TryCount(items.Count, Key, MinCount, MaxCount, out ErrorResponse))
                return false;

            var messages = new List<Byte[]>(items.Count);

            foreach (var item in items)
            {

                Byte[] message;

                if (item.Kind == CBORValueKind.ByteString)
                    message = item.AsBytes();

                else if (item.Kind == CBORValueKind.TextString)
                {
                    try
                    {
                        message = Convert.FromBase64String(item.AsText());
                    }
                    catch (FormatException)
                    {
                        ErrorResponse = $"'{Key}' holds a value that is no base64!";
                        return false;
                    }
                }

                else
                {
                    ErrorResponse = $"'{Key}' holds a value that is no byte string!";
                    return false;
                }

                if (!TryMessage(message, Key, MaxOctets, What, out ErrorResponse))
                    return false;

                messages.Add(message);

            }

            Messages       = messages;
            ErrorResponse  = null;
            return true;

        }

        #endregion

        #region ToJSON(Messages) / ToCBOR(Messages)

        /// <summary>
        /// The given DNS messages as JSON: strings of base64.
        /// </summary>
        public static JArray ToJSON(IEnumerable<Byte[]> Messages)

            => new (Messages.Select(message => Convert.ToBase64String(message)));

        /// <summary>
        /// The given DNS messages as CBOR: byte strings.
        /// </summary>
        public static CBORValue ToCBOR(IEnumerable<Byte[]> Messages)

            => CBORValue.FromArray(Messages.Select(CBORValue.FromBytes));

        #endregion

        #region TryParseTimeout / TryParseVia (JSON and CBOR)

        /// <summary>
        /// Read the optional <c>timeout</c>: 1 to 30 seconds.
        /// </summary>
        public static Boolean TryParseTimeout(JObject                           JSON,
                                              out Byte?                         Timeout,
                                              [NotNullWhen(false)] out String?  ErrorResponse)
        {

            Timeout = null;

            if (JSON["timeout"] is not JToken token || token.Type == JTokenType.Null)
            {
                ErrorResponse = null;
                return true;
            }

            if (token.Type != JTokenType.Integer)
            {
                ErrorResponse = "'timeout' is no integer!";
                return false;
            }

            return TryTimeout(token.Value<Int64>(), out Timeout, out ErrorResponse);

        }

        /// <summary>
        /// Read the optional <c>timeout</c>: 1 to 30 seconds.
        /// </summary>
        public static Boolean TryParseTimeout(CBORValue                         CBOR,
                                              out Byte?                         Timeout,
                                              [NotNullWhen(false)] out String?  ErrorResponse)
        {

            Timeout = null;

            if (!CBOR.TryGetValue(CBORValue.FromText("timeout"), out var value) || value.Kind == CBORValueKind.Null)
            {
                ErrorResponse = null;
                return true;
            }

            if (value.Kind == CBORValueKind.UnsignedInteger)
                return TryTimeout(value.AsUInt64() > Int64.MaxValue ? Int64.MaxValue : (Int64) value.AsUInt64(), out Timeout, out ErrorResponse);

            if (value.Kind == CBORValueKind.NegativeInteger)
                return TryTimeout(-1, out Timeout, out ErrorResponse);

            ErrorResponse = "'timeout' is no integer!";
            return false;

        }

        /// <summary>
        /// Read the optional <c>via</c>: at most four identities of at most 48 characters.
        /// </summary>
        public static Boolean TryParseVia(JObject                                 JSON,
                                          [NotNullWhen(true)]  out List<String>?  Via,
                                          [NotNullWhen(false)] out String?        ErrorResponse)
        {

            Via = [];

            if (JSON["via"] is not JToken token || token.Type == JTokenType.Null)
            {
                ErrorResponse = null;
                return true;
            }

            if (token is not JArray array || array.Any(item => item.Type != JTokenType.String))
            {
                Via            = null;
                ErrorResponse  = "'via' is no array of identities!";
                return false;
            }

            return TryVia(array.Select(item => item.Value<String>()!), out Via, out ErrorResponse);

        }

        /// <summary>
        /// Read the optional <c>via</c>: at most four identities of at most 48 characters.
        /// </summary>
        public static Boolean TryParseVia(CBORValue                               CBOR,
                                          [NotNullWhen(true)]  out List<String>?  Via,
                                          [NotNullWhen(false)] out String?        ErrorResponse)
        {

            Via = [];

            if (!CBOR.TryGetValue(CBORValue.FromText("via"), out var value) || value.Kind == CBORValueKind.Null)
            {
                ErrorResponse = null;
                return true;
            }

            if (value.Kind != CBORValueKind.Array || value.AsArray().Any(item => item.Kind != CBORValueKind.TextString))
            {
                Via            = null;
                ErrorResponse  = "'via' is no array of identities!";
                return false;
            }

            return TryVia(value.AsArray().Select(item => item.AsText()), out Via, out ErrorResponse);

        }

        #endregion


        #region DataTransfer over OCPP 2.0.1 and 1.6

        /// <summary>
        /// Whether a DataTransfer is a ResolveDNS.
        /// </summary>
        /// <param name="VendorId">The vendor of the DataTransfer.</param>
        /// <param name="MessageId">The message of the DataTransfer.</param>
        public static Boolean IsResolveDNS(String   VendorId,
                                           String?  MessageId)

            => VendorId  == ResolveDNSWire.VendorId &&
               MessageId == ResolveDNSWire.MessageId;

        /// <summary>
        /// The <c>data</c> of a DataTransfer that asks a ResolveDNS: the request object of OCPP 2.1.
        /// </summary>
        /// <param name="Queries">The DNS queries.</param>
        /// <param name="Timeout">How long the asker waits, in seconds.</param>
        /// <param name="Via">The nodes that forwarded the queries.</param>
        public static JObject RequestData(IEnumerable<Byte[]>   Queries,
                                          Byte?                 Timeout   = null,
                                          IEnumerable<String>?  Via       = null)
        {

            var data = new JObject(new JProperty("queries", ToJSON(Queries)));

            if (Timeout.HasValue)
                data.Add("timeout", Timeout.Value);

            if (Via?.Any() == true)
                data.Add("via", new JArray(Via));

            return data;

        }

        /// <summary>
        /// The <c>data</c> of the response to a DataTransfer that asked a ResolveDNS: the response
        /// object of OCPP 2.1.
        /// </summary>
        /// <param name="Answers">The DNS answers, one for every query, in their order.</param>
        public static JObject ResponseData(IEnumerable<Byte[]> Answers)

            => new (new JProperty("answers", ToJSON(Answers)));

        /// <summary>
        /// Read the <c>data</c> of a DataTransfer that asks a ResolveDNS.
        /// </summary>
        /// <param name="Data">The data of the DataTransfer.</param>
        /// <param name="Queries">The DNS queries.</param>
        /// <param name="Timeout">How long the asker waits, in seconds; null for the default.</param>
        /// <param name="Via">The nodes that forwarded the queries.</param>
        /// <param name="ErrorResponse">What is wrong with the data.</param>
        public static Boolean TryParseRequestData(JToken?                                  Data,
                                                  [NotNullWhen(true)]  out List<Byte[]>?   Queries,
                                                  out Byte?                                Timeout,
                                                  [NotNullWhen(true)]  out List<String>?   Via,
                                                  [NotNullWhen(false)] out String?         ErrorResponse)
        {

            Queries  = null;
            Timeout  = null;
            Via      = null;

            // OCPP 1.6 says data is a string: a JSON object written into one is read as well.
            var json = Data switch {
                           JObject jobject                                 => jobject,
                           JValue { Type: JTokenType.String } text         => TryJObject(text.Value<String>()),
                           _                                               => null
                       };

            if (json is null)
            {
                ErrorResponse = "The data of a ResolveDNS is no JSON object!";
                return false;
            }

            return TryParseJSON   (json, "queries", true, out Queries, out ErrorResponse) &&
                   TryParseTimeout(json, out Timeout,                  out ErrorResponse) &&
                   TryParseVia    (json, out Via,                      out ErrorResponse);

        }

        /// <summary>
        /// Read the <c>data</c> of the response to a DataTransfer that asked a ResolveDNS: as many
        /// answers as there were queries.
        /// </summary>
        /// <param name="Data">The data of the DataTransfer response.</param>
        /// <param name="QueryCount">How many queries were asked.</param>
        /// <param name="Answers">The DNS answers.</param>
        /// <param name="ErrorResponse">What is wrong with the data.</param>
        public static Boolean TryParseResponseData(JToken?                                  Data,
                                                   Int32                                    QueryCount,
                                                   [NotNullWhen(true)]  out List<Byte[]>?   Answers,
                                                   [NotNullWhen(false)] out String?         ErrorResponse)
        {

            Answers = null;

            var json = Data switch {
                           JObject jobject                                 => jobject,
                           JValue { Type: JTokenType.String } text         => TryJObject(text.Value<String>()),
                           _                                               => null
                       };

            if (json is null)
            {
                ErrorResponse = "The data of a ResolveDNS response is no JSON object!";
                return false;
            }

            if (!TryParseJSON(json, "answers", false, out Answers, out ErrorResponse))
                return false;

            if (Answers.Count != QueryCount)
            {
                ErrorResponse  = $"The response has {Answers.Count} answers for {QueryCount} queries!";
                Answers        = null;
                return false;
            }

            return true;

        }

        internal static JObject? TryJObject(String? Text)
        {

            if (String.IsNullOrWhiteSpace(Text))
                return null;

            try
            {
                return JObject.Parse(Text);
            }
            catch
            {
                return null;
            }

        }

        #endregion


        #region (private static) TryCount / TryMessage / TryTimeout / TryVia

        private static Boolean TryCount(Int32                             Count,
                                        String                            Key,
                                        Int32                             MinCount,
                                        Int32                             MaxCount,
                                        [NotNullWhen(false)] out String?  ErrorResponse)
        {

            if (Count < MinCount)
            {
                ErrorResponse = Count == 0
                                    ? $"'{Key}' holds no DNS message!"
                                    : $"'{Key}' holds fewer than {MinCount} DNS messages!";
                return false;
            }

            if (Count > MaxCount)
            {
                ErrorResponse = $"'{Key}' holds more than {MaxCount} DNS messages!";
                return false;
            }

            ErrorResponse = null;
            return true;

        }

        private static Boolean TryMessage(Byte[]                            Message,
                                          String                            Key,
                                          Int32?                            MaxOctets,
                                          String                            What,
                                          [NotNullWhen(false)] out String?  ErrorResponse)
        {

            if (MaxOctets.HasValue && Message.Length > MaxOctets.Value)
            {
                ErrorResponse = $"{What} of '{Key}' has more than {MaxOctets.Value} octets!";
                return false;
            }

            if (Message.Length > UInt16.MaxValue)
            {
                ErrorResponse = $"A DNS message of '{Key}' has more than {UInt16.MaxValue} octets!";
                return false;
            }

            ErrorResponse = null;
            return true;

        }

        private static Boolean TryTimeout(Int64                             Value,
                                          out Byte?                         Timeout,
                                          [NotNullWhen(false)] out String?  ErrorResponse)
        {

            if (Value < MinTimeoutSeconds || Value > MaxTimeoutSeconds)
            {
                Timeout        = null;
                ErrorResponse  = $"'timeout' is not between {MinTimeoutSeconds} and {MaxTimeoutSeconds} seconds!";
                return false;
            }

            Timeout        = (Byte) Value;
            ErrorResponse  = null;
            return true;

        }

        private static Boolean TryVia(IEnumerable<String>                     Identities,
                                      [NotNullWhen(true)]  out List<String>?  Via,
                                      [NotNullWhen(false)] out String?        ErrorResponse)
        {

            Via = [.. Identities];

            if (Via.Count > MaxVia)
            {
                Via            = null;
                ErrorResponse  = $"'via' holds more than {MaxVia} identities!";
                return false;
            }

            if (Via.Any(identity => identity.Length == 0 || identity.Length > MaxViaLength))
            {
                Via            = null;
                ErrorResponse  = $"'via' holds an identity that is empty or longer than {MaxViaLength} characters!";
                return false;
            }

            ErrorResponse = null;
            return true;

        }

        #endregion

    }

}
