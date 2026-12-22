/*
 * Copyright (c) 2014-2025 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using cloud.charging.open.protocols.WWCP;

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// Message details, for a message to be displayed at a charging station.
    /// </summary>
    public class MessageInfo : ACustomData,
                               ICBORSerializable<MessageInfo>,
                               IEquatable<MessageInfo>
    {

        #region Properties

        /// <summary>
        /// Master resource identifier, unique within an exchange context.
        /// It is defined within the OCPP context as a positive Integer value (greater or equal to zero).
        /// </summary>
        public DisplayMessage_Id  Id                { get; }

        /// <summary>
        /// The priority of this message.
        /// </summary>
        public MessagePriority    Priority          { get; }

        /// <summary>
        /// The message info.
        /// </summary>
        public MessageContents    Messages          { get; }

        /// <summary>
        /// Optional state during the message should be shown.
        /// When omitted this message should be shown in any state of the charging station.
        /// </summary>
        public MessageState?      State             { get; }

        /// <summary>
        /// Optional timestamp after which the message should be shown.
        /// If omitted: Show it at once.
        /// </summary>
        public DateTimeOffset?    StartTimestamp    { get; }

        /// <summary>
        /// Optional timestamp after which the message should be removed.
        /// </summary>
        public DateTimeOffset?    EndTimestamp      { get; }

        /// <summary>
        /// When the message should only be shown during a specific transaction and removed after afterwards.
        /// </summary>
        public Transaction_Id?    TransactionId     { get; }

        /// <summary>
        /// When the charging station has multiple displays, this optional field can be used to define to which display the message should be shown on.
        /// </summary>
        public Component?         Display           { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new message details, for a message to be displayed at a charging station.
        /// </summary>
        /// <param name="Id">Master resource identifier, unique within an exchange context. It is defined within the OCPP context as a positive Integer value (greater or equal to zero).</param>
        /// <param name="Priority">The priority of this message.</param>
        /// <param name="Messages">The message info.</param>
        /// <param name="State">Optional state during the message should be shown. When omitted this message should be shown in any state of the charging station.</param>
        /// <param name="StartTimestamp">Optional timestamp after which the message should be shown. If omitted: Show it at once.</param>
        /// <param name="EndTimestamp">Optional timestamp after which the message should be removed.</param>
        /// <param name="TransactionId">When the message should only be shown during a specific transaction and removed after afterwards.</param>
        /// <param name="Display">When the charging station has multiple displays, this optional field can be used to define to which display the message should be shown on.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public MessageInfo(DisplayMessage_Id  Id,
                           MessagePriority    Priority,
                           MessageContents    Messages,
                           MessageState?      State            = null,
                           DateTimeOffset?    StartTimestamp   = null,
                           DateTimeOffset?    EndTimestamp     = null,
                           Transaction_Id?    TransactionId    = null,
                           Component?         Display          = null,
                           CustomData?        CustomData       = null)

            : base(CustomData)

        {

            this.Id              = Id;
            this.Priority        = Priority;
            this.Messages        = Messages;
            this.State           = State;
            this.StartTimestamp  = StartTimestamp;
            this.EndTimestamp    = EndTimestamp;
            this.TransactionId   = TransactionId;
            this.Display         = Display;

            unchecked
            {

                hashCode = this.Id.             GetHashCode()       * 23 ^
                           this.Priority.       GetHashCode()       * 19 ^
                           this.Messages.       GetHashCode()       * 17 ^
                          (this.State?.         GetHashCode() ?? 0) * 13 ^
                          (this.StartTimestamp?.GetHashCode() ?? 0) * 11 ^
                          (this.EndTimestamp?.  GetHashCode() ?? 0) *  7 ^
                          (this.TransactionId?. GetHashCode() ?? 0) *  5 ^
                          (this.Display?.       GetHashCode() ?? 0) *  3 ^
                           base.                GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "description": "Contains message details, for a message to be displayed on a Charging Station.",
        //     "javaType": "MessageInfo",
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "display": {
        //             "$ref": "#/definitions/ComponentType"
        //         },
        //         "id": {
        //             "description": "Unique id within an exchange context. It is defined within the OCPP context as a positive Integer value (greater or equal to zero).",
        //             "type": "integer",
        //             "minimum": 0.0
        //         },
        //         "priority": {
        //             "$ref": "#/definitions/MessagePriorityEnumType"
        //         },
        //         "state": {
        //             "$ref": "#/definitions/MessageStateEnumType"
        //         },
        //         "startDateTime": {
        //             "description": "From what date-time should this message be shown. If omitted: directly.",
        //             "type": "string",
        //             "format": "date-time"
        //         },
        //         "endDateTime": {
        //             "description": "Until what date-time should this message be shown, after this date/time this message SHALL be removed.",
        //             "type": "string",
        //             "format": "date-time"
        //         },
        //         "transactionId": {
        //             "description": "During which transaction shall this message be shown.\r\nMessage SHALL be removed by the Charging Station after transaction has\r\nended.",
        //             "type": "string",
        //             "maxLength": 36
        //         },
        //         "message": {
        //             "$ref": "#/definitions/MessageContentType"
        //         },
        //         "messageExtra": {
        //             "type": "array",
        //             "additionalItems": false,
        //             "items": {
        //                 "$ref": "#/definitions/MessageContentType"
        //             },
        //             "minItems": 1,
        //             "maxItems": 4
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "id",
        //         "priority",
        //         "message"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, CustomMessageInfoParser = null)

        /// <summary>
        /// Parse the given JSON representation of message info.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomMessageInfoParser">A delegate to parse custom message info.</param>
        public static MessageInfo Parse(JObject                                    JSON,
                                        CustomJObjectParserDelegate<MessageInfo>?  CustomMessageInfoParser   = null)
        {

            if (TryParse(JSON,
                         out var messageInfo,
                         out var errorResponse,
                         CustomMessageInfoParser))
            {
                return messageInfo;
            }

            throw new ArgumentException("The given JSON representation of message info is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, out MessageInfo, out OnException, CustomMessageInfoParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of a message info.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="MessageInfo">The parsed message info.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                JSON,
                                       [NotNullWhen(true)]  out MessageInfo?  MessageInfo,
                                       [NotNullWhen(false)] out String?       ErrorResponse)

            => TryParse(JSON,
                        out MessageInfo,
                        out ErrorResponse,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a message info.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="MessageInfo">The parsed message info.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomMessageInfoParser">A delegate to parse custom message info.</param>
        public static Boolean TryParse(JObject                                    JSON,
                                       [NotNullWhen(true)]  out MessageInfo?      MessageInfo,
                                       [NotNullWhen(false)] out String?           ErrorResponse,
                                       CustomJObjectParserDelegate<MessageInfo>?  CustomMessageInfoParser   = null)
        {

            try
            {

                MessageInfo = default;

                #region Id                [mandatory]

                if (!JSON.ParseMandatory("id",
                                         "message identifier",
                                         DisplayMessage_Id.TryParse,
                                         out DisplayMessage_Id Id,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Priority          [mandatory]

                if (!JSON.ParseMandatory("priority",
                                         "message priority",
                                         MessagePriority.TryParse,
                                         out MessagePriority Priority,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Messages          [mandatory]

                if (!JSON.ParseMandatoryJSON("message",
                                             "message content",
                                             MessageContent.TryParse,
                                             out MessageContent? Message,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (JSON.ParseOptionalHashSet("messageExtra",
                                              "messages extra",
                                              MessageContent.TryParse,
                                              out HashSet<MessageContent> messages,
                                              out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                var Messages = new MessageContents(Message);

                Messages.Set(messages);

                #endregion

                #region State             [optional]

                if (JSON.ParseOptional("state",
                                       "message state",
                                       MessageState.TryParse,
                                       out MessageState? State,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region StartTimestamp    [optional]

                if (JSON.ParseOptional("startDateTime",
                                       "start timestamp",
                                       out DateTime? StartTimestamp,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region EndTimestamp      [optional]

                if (JSON.ParseOptional("endDateTime",
                                       "end timestamp",
                                       out DateTime? EndTimestamp,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region TransactionId     [optional]

                if (JSON.ParseOptional("transactionId",
                                       "transaction identification",
                                       Transaction_Id.TryParse,
                                       out Transaction_Id? TransactionId,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Display           [optional]

                // It was read from "customData" - which also made any message
                // with custom data unreadable, because that is not a component.
                if (JSON.ParseOptionalJSON("display",
                                           "display",
                                           Component.TryParse,
                                           out Component? Display,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region CustomData        [optional]

                if (JSON.ParseOptionalJSON("customData",
                                           "custom data",
                                           WWCP.CustomData.TryParse,
                                           out CustomData? CustomData,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                MessageInfo = new MessageInfo(
                                  Id,
                                  Priority,
                                  Messages,
                                  State,
                                  StartTimestamp,
                                  EndTimestamp,
                                  TransactionId,
                                  Display,
                                  CustomData
                              );

                if (CustomMessageInfoParser is not null)
                    MessageInfo = CustomMessageInfoParser(JSON,
                                                          MessageInfo);

                return true;

            }
            catch (Exception e)
            {
                MessageInfo    = default;
                ErrorResponse  = "The given JSON representation of message info is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomMessageInfoSerializer = null, CustomMessageContentSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomMessageInfoSerializer">A delegate to serialize custom message info objects.</param>
        /// <param name="CustomMessageContentSerializer">A delegate to serialize custom message contents.</param>
        /// <param name="CustomComponentSerializer">A delegate to serialize custom component objects.</param>
        /// <param name="CustomEVSESerializer">A delegate to serialize custom EVSEs.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<MessageInfo>?     CustomMessageInfoSerializer      = null,
                              CustomJObjectSerializerDelegate<MessageContent>?  CustomMessageContentSerializer   = null,
                              CustomJObjectSerializerDelegate<Component>?       CustomComponentSerializer        = null,
                              CustomJObjectSerializerDelegate<EVSE>?            CustomEVSESerializer             = null,
                              CustomJObjectSerializerDelegate<CustomData>?      CustomCustomDataSerializer       = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("id",              Id.                  Value),
                                 new JProperty("priority",        Priority.            ToString()),
                                 new JProperty("message",         Messages.First().    ToJSON(CustomMessageContentSerializer,
                                                                                              CustomCustomDataSerializer)),

                           Messages.Count > 1
                               ? new JProperty("messageExtra",    Messages.Skip(1).Select(message => message.ToJSON(CustomMessageContentSerializer,
                                                                                                                    CustomCustomDataSerializer)))
                               : null,

                           State.HasValue
                               ? new JProperty("state",           State.         Value.ToString())
                               : null,

                           StartTimestamp.HasValue
                               ? new JProperty("startDateTime",   StartTimestamp.Value.ToISO8601())
                               : null,

                           EndTimestamp.HasValue
                               ? new JProperty("endDateTime",     EndTimestamp.  Value.ToISO8601())
                               : null,

                           TransactionId.HasValue
                               ? new JProperty("transactionId",   TransactionId. Value.Value)
                               : null,

                           Display is not null
                               ? new JProperty("display",         Display.             ToJSON(CustomComponentSerializer,
                                                                                              CustomEVSESerializer,
                                                                                              CustomCustomDataSerializer))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",      CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomMessageInfoSerializer is not null
                       ? CustomMessageInfoSerializer(this, json)
                       : json;

        }

        #endregion


        #region (static) TryParseCBOR(CBOR, out MessageInfo, out ErrorResponse, CustomMessageInfoParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a message information.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="MessageInfo">The message information.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                  CBOR,
                                       [NotNullWhen(true)]  out MessageInfo?  MessageInfo,
                                       [NotNullWhen(false)] out String?           ErrorResponse)

            => TryParseCBOR(CBOR,
                            out MessageInfo,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a message information.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="MessageInfo">The message information.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomMessageInfoParser">An optional delegate to read custom message information.</param>
        public static Boolean TryParseCBOR(CBORValue                                   CBOR,
                                       [NotNullWhen(true)]  out MessageInfo?           MessageInfo,
                                       [NotNullWhen(false)] out String?            ErrorResponse,
                                       CustomCBORParserDelegate<MessageInfo>?  CustomMessageInfoParser)
        {

            try
            {

                MessageInfo = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a message information is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryUInt64("id",
                                               "display message identification",
                                               out var IdNumber,
                                               out ErrorResponse))
                {
                    return false;
                }

                if (IdNumber > UInt64.MaxValue || !DisplayMessage_Id.TryParse((UInt64) IdNumber, out var Id))
                {
                    ErrorResponse = $"Invalid display message identification '{IdNumber}'!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("priority",
                                             "message priority",
                                             out var PriorityText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!MessagePriority.TryParse(PriorityText, out var Priority))
                {
                    ErrorResponse = $"Invalid message priority '{PriorityText}'!";
                    return false;
                }

                if (!CBOR.ParseMandatory("message",
                                         "message",
                                         OCPPv2_1.MessageContent.TryParseCBOR,
                                         out MessageContent? Message,
                                         out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptionalList<MessageContent>("messageExtra",
                                               "extra messages",
                                               OCPPv2_1.MessageContent.TryParseCBOR,
                                               out var MessageExtra,
                                               out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                MessageState? State = null;

                if (CBOR.ParseOptionalText("state",
                                           "message state",
                                           out var StateText,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (!MessageState.TryParse(StateText!, out var StateValue))
                    {
                        ErrorResponse = $"Invalid message state '{StateText}'!";
                        return false;
                    }

                    State = StateValue;

                }

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("startDateTime",
                                        "start timestamp",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? StartTimestamp,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("endDateTime",
                                        "end timestamp",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? EndTimestamp,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                Transaction_Id? TransactionId = null;

                if (CBOR.ParseOptionalText("transactionId",
                                           "transaction identification",
                                           out var TransactionIdText,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (!Transaction_Id.TryParse(TransactionIdText!, out var TransactionIdValue))
                    {
                        ErrorResponse = $"Invalid transaction identification '{TransactionIdText}'!";
                        return false;
                    }

                    TransactionId = TransactionIdValue;

                }

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("display",
                                   "display",
                                   OCPPv2_1.Component.TryParseCBOR,
                                   out Component? Display,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData",
                                   "custom data",
                                   OCPPCBORExtensions.TryParseCustomData,
                                   out CustomData? CustomData,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                MessageInfo = new MessageInfo(
                                  Id,
                                  Priority,
                                  new MessageContents(new[] { Message }.Concat(MessageExtra)),
                                  State,
                                  StartTimestamp,
                                  EndTimestamp,
                                  TransactionId,
                                  Display,
                                  CustomData
                              );

                if (CustomMessageInfoParser is not null)
                    MessageInfo = CustomMessageInfoParser(CBOR,
                                             MessageInfo);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                MessageInfo  = default;
                ErrorResponse  = "The given CBOR representation of a message information is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<MessageInfo>.TryParse(CBOR, out MessageInfo, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a message information - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<MessageInfo>.TryParse(CBORValue                         CBOR,
                                                             out MessageInfo                  Value,
                                                             [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomMessageInfoSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this message information: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomMessageInfoSerializer">A delegate to serialize custom message information.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<MessageInfo>? CustomMessageInfoSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("id",                                     CBORValue.FromUInt64(Id.Value)),
                           ("priority",                               CBORValue.FromText(Priority.ToString())),
                           ("message",                                Messages.First().ToCBOR()),
                           ("messageExtra",                           OCPPCBORExtensions.Array(Messages.Skip(1), message => message.ToCBOR())),
                           ("state",                                  OCPPCBORExtensions.Text(State?.ToString())),
                           ("startDateTime",                          StartTimestamp?.ToCBOR()),
                           ("endDateTime",                            EndTimestamp?.  ToCBOR()),
                           ("transactionId",                          OCPPCBORExtensions.Text(TransactionId?.Value)),
                           ("display",                                Display?.ToCBOR()),
                           ("customData",              CustomData?.ToCBOR())
                       );

            return CustomMessageInfoSerializer is not null
                       ? CustomMessageInfoSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Operator overloading

        #region Operator == (MessageInfo1, MessageInfo2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="MessageInfo1">A message info.</param>
        /// <param name="MessageInfo2">Another message info.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (MessageInfo? MessageInfo1,
                                           MessageInfo? MessageInfo2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(MessageInfo1, MessageInfo2))
                return true;

            // If one is null, but not both, return false.
            if (MessageInfo1 is null || MessageInfo2 is null)
                return false;

            return MessageInfo1.Equals(MessageInfo2);

        }

        #endregion

        #region Operator != (MessageInfo1, MessageInfo2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="MessageInfo1">A message info.</param>
        /// <param name="MessageInfo2">Another message info.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (MessageInfo? MessageInfo1,
                                           MessageInfo? MessageInfo2)

            => !(MessageInfo1 == MessageInfo2);

        #endregion

        #endregion

        #region IEquatable<MessageInfo> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two message infos for equality.
        /// </summary>
        /// <param name="Object">Message content to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is MessageInfo messageInfo &&
                   Equals(messageInfo);

        #endregion

        #region Equals(MessageInfo)

        /// <summary>
        /// Compares two message infos for equality.
        /// </summary>
        /// <param name="MessageInfo">Message content to compare with.</param>
        public Boolean Equals(MessageInfo? MessageInfo)

            => MessageInfo is not null &&

               Id.      Equals(MessageInfo.Id)       &&
               Priority.Equals(MessageInfo.Priority) &&
               Messages. Equals(MessageInfo.Messages)  &&

            ((!State.         HasValue    && !MessageInfo.State.         HasValue)    ||
               State.         HasValue    &&  MessageInfo.State.         HasValue    && State.         Value.Equals(MessageInfo.State.         Value)) &&

            ((!StartTimestamp.HasValue    && !MessageInfo.StartTimestamp.HasValue)    ||
               StartTimestamp.HasValue    &&  MessageInfo.StartTimestamp.HasValue    && StartTimestamp.Value.Equals(MessageInfo.StartTimestamp.Value)) &&

            ((!EndTimestamp.  HasValue    && !MessageInfo.EndTimestamp.  HasValue)    ||
               EndTimestamp.  HasValue    &&  MessageInfo.EndTimestamp.  HasValue    && EndTimestamp.  Value.Equals(MessageInfo.EndTimestamp.  Value)) &&

            ((!TransactionId. HasValue    && !MessageInfo.TransactionId. HasValue)    ||
               TransactionId. HasValue    &&  MessageInfo.TransactionId. HasValue    && TransactionId. Value.Equals(MessageInfo.TransactionId. Value)) &&

             ((Display        is     null &&  MessageInfo.Display        is     null) ||
               Display        is not null &&  MessageInfo.Display        is not null && Display.             Equals(MessageInfo.Display))              &&

               base.    Equals(MessageInfo);

        #endregion

        #endregion

        #region (override) GetHashCode()

        private readonly Int32 hashCode;

        /// <summary>
        /// Return the hash code of this object.
        /// </summary>
        public override Int32 GetHashCode()
            => hashCode;

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => String.Concat(

                   Messages.First().Content.SubstringMax(30),

                   $" ({Id}, {Priority})"

               );

        #endregion

    }

}
