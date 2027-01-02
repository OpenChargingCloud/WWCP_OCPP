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
    /// The fields of SubscribeDNS and PushDNS, DNS Push over OCPP (white paper "DNS Push for
    /// OCPP", section 4.3), as every version of OCPP carries them: the messages of OCPP 2.1, and
    /// the <c>data</c> of a DataTransfer of the vendor <see cref="VendorId"/> and the message
    /// <see cref="SubscribeDNSMessageId"/> or <see cref="PushDNSMessageId"/> over OCPP 2.0.1 and
    /// 1.6.
    /// </summary>
    /// <remarks>
    /// The messages are DNS Stateful Operations messages (RFC 8490) in wire format, carried as
    /// the queries of ResolveDNS are: base64 in JSON (RFC 4648 section 4) and byte strings in
    /// CBOR. They are carried, not read: a SubscribeDNS carries SUBSCRIBE, UNSUBSCRIBE or
    /// RECONFIRM, at most 512 octets each, and is answered with the DSO responses to those of
    /// its messages with a nonzero MESSAGE ID, in their order; a PushDNS carries unidirectional
    /// messages - PUSH, or a Retry Delay - at most 16382 octets each, as a PUSH fits into 16 KiB
    /// less its framing (RFC 8765 section 6.3.1).
    /// </remarks>
    public static class DNSPushWire
    {

        #region Data

        /// <summary>
        /// The vendor of the DataTransfer that carries SubscribeDNS and PushDNS over OCPP 2.0.1
        /// and 1.6: the vendor of ResolveDNS.
        /// </summary>
        public const String  VendorId                    = ResolveDNSWire.VendorId;

        /// <summary>
        /// The message of the DataTransfer that carries SubscribeDNS over OCPP 2.0.1 and 1.6,
        /// and the action of the message of OCPP 2.1.
        /// </summary>
        public const String  SubscribeDNSMessageId       = "SubscribeDNS";

        /// <summary>
        /// The message of the DataTransfer that carries PushDNS over OCPP 2.0.1 and 1.6, and
        /// the action of the message of OCPP 2.1.
        /// </summary>
        public const String  PushDNSMessageId            = "PushDNS";

        /// <summary>
        /// The most DSO messages in one request, and the most DSO responses in one response.
        /// </summary>
        public const Int32   MaxMessages                 = 16;

        /// <summary>
        /// The most octets of one message of a SubscribeDNS: SUBSCRIBE, UNSUBSCRIBE or RECONFIRM.
        /// </summary>
        public const Int32   MaxSubscribeOctets          = 512;

        /// <summary>
        /// The most characters of base64 of one message of a SubscribeDNS in JSON: as many as
        /// a query of ResolveDNS has, for as many octets.
        /// </summary>
        public const Int32   MaxSubscribeBase64Length    = ResolveDNSWire.MaxQueryBase64Length;

        /// <summary>
        /// The most octets of one message of a PushDNS: a PUSH fits into 16 KiB less its
        /// framing (RFC 8765 section 6.3.1).
        /// </summary>
        public const Int32   MaxPushOctets               = 16382;

        /// <summary>
        /// The most characters of base64 of one message of a PushDNS in JSON: those of
        /// <see cref="MaxPushOctets"/> octets, padded.
        /// </summary>
        public const Int32   MaxPushBase64Length         = (MaxPushOctets + 2) / 3 * 4;

        #endregion


        #region SubscribeDNS: TryParseSubscribeMessages / TryParseSubscribeAnswers (JSON and CBOR)

        /// <summary>
        /// Read the <c>messages</c> of a SubscribeDNS: 1 to 16 DSO messages of at most 512 octets.
        /// </summary>
        public static Boolean TryParseSubscribeMessages(JObject                                  JSON,
                                                        [NotNullWhen(true)]  out List<Byte[]>?   Messages,
                                                        [NotNullWhen(false)] out String?         ErrorResponse)

            => ResolveDNSWire.TryParseJSON(JSON, "messages", 1, MaxMessages, MaxSubscribeBase64Length, MaxSubscribeOctets, out Messages, out ErrorResponse);

        /// <summary>
        /// Read the <c>messages</c> of a SubscribeDNS: 1 to 16 DSO messages of at most 512 octets.
        /// </summary>
        public static Boolean TryParseSubscribeMessages(CBORValue                                CBOR,
                                                        [NotNullWhen(true)]  out List<Byte[]>?   Messages,
                                                        [NotNullWhen(false)] out String?         ErrorResponse)

            => ResolveDNSWire.TryParseCBOR(CBOR, "messages", 1, MaxMessages, MaxSubscribeOctets, out Messages, out ErrorResponse);

        /// <summary>
        /// Read the <c>answers</c> of a SubscribeDNS response: 0 to 16 DSO responses.
        /// </summary>
        public static Boolean TryParseSubscribeAnswers(JObject                                  JSON,
                                                       [NotNullWhen(true)]  out List<Byte[]>?   Answers,
                                                       [NotNullWhen(false)] out String?         ErrorResponse)

            => ResolveDNSWire.TryParseJSON(JSON, "answers", 0, MaxMessages, null, null, out Answers, out ErrorResponse);

        /// <summary>
        /// Read the <c>answers</c> of a SubscribeDNS response: 0 to 16 DSO responses.
        /// </summary>
        public static Boolean TryParseSubscribeAnswers(CBORValue                                CBOR,
                                                       [NotNullWhen(true)]  out List<Byte[]>?   Answers,
                                                       [NotNullWhen(false)] out String?         ErrorResponse)

            => ResolveDNSWire.TryParseCBOR(CBOR, "answers", 0, MaxMessages, null, out Answers, out ErrorResponse);

        /// <summary>
        /// Whether a SubscribeDNS response has no more answers than its request had messages: one
        /// for every message with a nonzero MESSAGE ID, and none for a unidirectional one.
        /// </summary>
        /// <param name="AnswerCount">How many answers the response has.</param>
        /// <param name="MessageCount">How many messages the request had.</param>
        /// <param name="ErrorResponse">What is wrong with them.</param>
        public static Boolean TryAnswerCount(Int32                             AnswerCount,
                                             Int32                             MessageCount,
                                             [NotNullWhen(false)] out String?  ErrorResponse)
        {

            if (AnswerCount > MessageCount)
            {
                ErrorResponse = $"The response has {AnswerCount} answers for {MessageCount} DSO messages!";
                return false;
            }

            ErrorResponse = null;
            return true;

        }

        #endregion

        #region PushDNS:      TryParsePushMessages (JSON and CBOR)

        /// <summary>
        /// Read the <c>messages</c> of a PushDNS: 1 to 16 DSO messages of at most 16382 octets.
        /// </summary>
        public static Boolean TryParsePushMessages(JObject                                  JSON,
                                                   [NotNullWhen(true)]  out List<Byte[]>?   Messages,
                                                   [NotNullWhen(false)] out String?         ErrorResponse)

            => ResolveDNSWire.TryParseJSON(JSON, "messages", 1, MaxMessages, MaxPushBase64Length, MaxPushOctets, out Messages, out ErrorResponse);

        /// <summary>
        /// Read the <c>messages</c> of a PushDNS: 1 to 16 DSO messages of at most 16382 octets.
        /// </summary>
        public static Boolean TryParsePushMessages(CBORValue                                CBOR,
                                                   [NotNullWhen(true)]  out List<Byte[]>?   Messages,
                                                   [NotNullWhen(false)] out String?         ErrorResponse)

            => ResolveDNSWire.TryParseCBOR(CBOR, "messages", 1, MaxMessages, MaxPushOctets, out Messages, out ErrorResponse);

        #endregion


        #region DataTransfer over OCPP 2.0.1 and 1.6

        /// <summary>
        /// Whether a DataTransfer is a SubscribeDNS.
        /// </summary>
        /// <param name="VendorId">The vendor of the DataTransfer.</param>
        /// <param name="MessageId">The message of the DataTransfer.</param>
        public static Boolean IsSubscribeDNS(String   VendorId,
                                             String?  MessageId)

            => VendorId  == DNSPushWire.VendorId &&
               MessageId == SubscribeDNSMessageId;

        /// <summary>
        /// Whether a DataTransfer is a PushDNS.
        /// </summary>
        /// <param name="VendorId">The vendor of the DataTransfer.</param>
        /// <param name="MessageId">The message of the DataTransfer.</param>
        public static Boolean IsPushDNS(String   VendorId,
                                        String?  MessageId)

            => VendorId  == DNSPushWire.VendorId &&
               MessageId == PushDNSMessageId;

        /// <summary>
        /// The <c>data</c> of a DataTransfer that carries a SubscribeDNS or a PushDNS: the
        /// request object of OCPP 2.1.
        /// </summary>
        /// <param name="Messages">The DSO messages.</param>
        public static JObject RequestData(IEnumerable<Byte[]> Messages)

            => new (new JProperty("messages", ResolveDNSWire.ToJSON(Messages)));

        /// <summary>
        /// The <c>data</c> of the response to a DataTransfer that carried a SubscribeDNS: the
        /// response object of OCPP 2.1. A PushDNS is answered with no data.
        /// </summary>
        /// <param name="Answers">The DSO responses, in the order of their messages.</param>
        public static JObject ResponseData(IEnumerable<Byte[]> Answers)

            => new (new JProperty("answers", ResolveDNSWire.ToJSON(Answers)));

        /// <summary>
        /// Read the <c>data</c> of a DataTransfer that carries a SubscribeDNS.
        /// </summary>
        /// <param name="Data">The data of the DataTransfer.</param>
        /// <param name="Messages">The DSO messages.</param>
        /// <param name="ErrorResponse">What is wrong with the data.</param>
        public static Boolean TryParseSubscribeDNSRequestData(JToken?                                  Data,
                                                              [NotNullWhen(true)]  out List<Byte[]>?   Messages,
                                                              [NotNullWhen(false)] out String?         ErrorResponse)
        {

            Messages = null;

            if (DataObject(Data) is not JObject json)
            {
                ErrorResponse = "The data of a SubscribeDNS is no JSON object!";
                return false;
            }

            return TryParseSubscribeMessages(json, out Messages, out ErrorResponse);

        }

        /// <summary>
        /// Read the <c>data</c> of a DataTransfer that carries a PushDNS.
        /// </summary>
        /// <param name="Data">The data of the DataTransfer.</param>
        /// <param name="Messages">The DSO messages.</param>
        /// <param name="ErrorResponse">What is wrong with the data.</param>
        public static Boolean TryParsePushDNSRequestData(JToken?                                  Data,
                                                         [NotNullWhen(true)]  out List<Byte[]>?   Messages,
                                                         [NotNullWhen(false)] out String?         ErrorResponse)
        {

            Messages = null;

            if (DataObject(Data) is not JObject json)
            {
                ErrorResponse = "The data of a PushDNS is no JSON object!";
                return false;
            }

            return TryParsePushMessages(json, out Messages, out ErrorResponse);

        }

        /// <summary>
        /// Read the <c>data</c> of the response to a DataTransfer that carried a SubscribeDNS: no
        /// more answers than there were messages.
        /// </summary>
        /// <param name="Data">The data of the DataTransfer response.</param>
        /// <param name="MessageCount">How many DSO messages were sent.</param>
        /// <param name="Answers">The DSO responses.</param>
        /// <param name="ErrorResponse">What is wrong with the data.</param>
        public static Boolean TryParseSubscribeDNSResponseData(JToken?                                  Data,
                                                               Int32                                    MessageCount,
                                                               [NotNullWhen(true)]  out List<Byte[]>?   Answers,
                                                               [NotNullWhen(false)] out String?         ErrorResponse)
        {

            Answers = null;

            if (DataObject(Data) is not JObject json)
            {
                ErrorResponse = "The data of a SubscribeDNS response is no JSON object!";
                return false;
            }

            if (!TryParseSubscribeAnswers(json, out Answers, out ErrorResponse))
                return false;

            if (!TryAnswerCount(Answers.Count, MessageCount, out ErrorResponse))
            {
                Answers = null;
                return false;
            }

            return true;

        }

        // OCPP 1.6 says data is a string: a JSON object written into one is read as well.
        private static JObject? DataObject(JToken? Data)

            => Data switch {
                   JObject jobject                          => jobject,
                   JValue { Type: JTokenType.String } text  => ResolveDNSWire.TryJObject(text.Value<String>()),
                   _                                        => null
               };

        #endregion

    }

}
