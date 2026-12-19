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

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// A subscription a node holds at a name server (DNS Push in Operation, section 5.2).
    /// </summary>
    public sealed class DNSSubscription : IEquatable<DNSSubscription>
    {

        #region Properties

        /// <summary>
        /// The name subscribed to.
        /// </summary>
        public String                   Name { get; }

        /// <summary>
        /// The record type, as in QueryDNS.
        /// </summary>
        public String                   Type { get; }

        /// <summary>
        /// The name server it is held at.
        /// An instance of DNSServerController.
        /// </summary>
        public String                   ServerId { get; }

        /// <summary>
        /// TLS, SSH or OCPP.
        /// </summary>
        public String                   Transport { get; }

        /// <summary>
        /// Subscribed, Pending, Refused, NotSupported, RetryLater or Ended.
        /// </summary>
        public String                   State { get; }

        /// <summary>
        /// When the subscription was accepted.
        /// </summary>
        public DateTimeOffset?          Since { get; }

        /// <summary>
        /// When the last PUSH for it arrived.
        /// </summary>
        public DateTimeOffset?          LastPush { get; }

        /// <summary>
        /// How many PUSHes for it arrived.
        /// </summary>
        public UInt32?                  Pushes { get; }

        /// <summary>
        /// Secure, Insecure, Bogus or Indeterminate, where the zone is validated.
        /// </summary>
        public String?                  DNSSEC { get; }

        /// <summary>
        /// The connections that dialled through this name.
        /// </summary>
        public IEnumerable<String>      UsedBy { get; }

        /// <summary>
        /// With includeRecords: the records held, as in QueryDNS.
        /// </summary>
        public IEnumerable<DNSAnswer>   Records { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new DNS subscription.
        /// </summary>
        /// <param name="Name">The name subscribed to.</param>
        /// <param name="Type">The record type, as in QueryDNS.</param>
        /// <param name="ServerId">The name server it is held at. An instance of DNSServerController.</param>
        /// <param name="Transport">TLS, SSH or OCPP.</param>
        /// <param name="State">Subscribed, Pending, Refused, NotSupported, RetryLater or Ended.</param>
        /// <param name="Since">When the subscription was accepted.</param>
        /// <param name="LastPush">When the last PUSH for it arrived.</param>
        /// <param name="Pushes">How many PUSHes for it arrived.</param>
        /// <param name="DNSSEC">Secure, Insecure, Bogus or Indeterminate, where the zone is validated.</param>
        /// <param name="UsedBy">The connections that dialled through this name.</param>
        /// <param name="Records">With includeRecords: the records held, as in QueryDNS.</param>
        public DNSSubscription(String                   Name,
                               String                   Type,
                               String                   ServerId,
                               String                   Transport,
                               String                   State,
                               DateTimeOffset?          Since = null,
                               DateTimeOffset?          LastPush = null,
                               UInt32?                  Pushes = null,
                               String?                  DNSSEC = null,
                               IEnumerable<String>?     UsedBy = null,
                               IEnumerable<DNSAnswer>?  Records = null)
        {

            if (String.IsNullOrWhiteSpace(Name))
                throw new ArgumentNullException(nameof(Name), "The given name must not be null or empty!");

            if (String.IsNullOrWhiteSpace(Type))
                throw new ArgumentNullException(nameof(Type), "The given record type must not be null or empty!");

            if (String.IsNullOrWhiteSpace(ServerId))
                throw new ArgumentNullException(nameof(ServerId), "The given name server must not be null or empty!");

            if (String.IsNullOrWhiteSpace(Transport))
                throw new ArgumentNullException(nameof(Transport), "The given transport must not be null or empty!");

            if (String.IsNullOrWhiteSpace(State))
                throw new ArgumentNullException(nameof(State), "The given state must not be null or empty!");

            this.Name = Name.Trim();
            this.Type = Type.Trim();
            this.ServerId = ServerId.Trim();
            this.Transport = Transport.Trim();
            this.State = State.Trim();
            this.Since = Since;
            this.LastPush = LastPush;
            this.Pushes = Pushes;
            this.DNSSEC = DNSSEC?.Trim();
            this.UsedBy = UsedBy?.ToArray() ?? [];
            this.Records = Records?.ToArray() ?? [];

            unchecked
            {
                hashCode = this.Name.GetHashCode() * 31 ^
                           this.Type.GetHashCode() * 31 ^
                           this.ServerId.GetHashCode() * 31 ^
                           this.Transport.GetHashCode() * 31 ^
                           this.State.GetHashCode() * 31 ^
                           this.Since.GetHashCode() * 31 ^
                           this.LastPush.GetHashCode() * 31 ^
                           this.Pushes.GetHashCode() * 31 ^
                           (this.DNSSEC?.GetHashCode() ?? 0) * 31 ^
                           this.UsedBy.Aggregate(0, (hash, entry) => hash * 31 ^ entry.GetHashCode()) * 31 ^
                           this.Records.Aggregate(0, (hash, entry) => hash * 31 ^ entry.GetHashCode());
            }

        }

        #endregion


        #region (static) TryParse    (JSON, out DNSSubscription, out ErrorResponse)

        /// <summary>
        /// Try to parse the given JSON representation of a DNS subscription.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="DNSSubscription">The parsed DNS subscription.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                   JSON,
                                       [NotNullWhen(true)]  out DNSSubscription?  DNSSubscription,
                                       [NotNullWhen(false)] out String?          ErrorResponse)
        {

            DNSSubscription = null;

            try
            {

                if (!JSON.ParseMandatoryText("name",
                                             "name",
                                             out var _name,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (_name.Length > 255)
                {
                    ErrorResponse = "'name' must be at most 255 characters long!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_name))
                {
                    ErrorResponse = "'name' must not be empty!";
                    return false;
                }

                if (!JSON.ParseMandatoryText("type",
                                             "record type",
                                             out var _type,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (_type.Length > 16)
                {
                    ErrorResponse = "'type' must be at most 16 characters long!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_type))
                {
                    ErrorResponse = "'type' must not be empty!";
                    return false;
                }

                if (!JSON.ParseMandatoryText("serverId",
                                             "name server",
                                             out var _serverId,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (_serverId.Length > 50)
                {
                    ErrorResponse = "'serverId' must be at most 50 characters long!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_serverId))
                {
                    ErrorResponse = "'serverId' must not be empty!";
                    return false;
                }

                if (!JSON.ParseMandatoryText("transport",
                                             "transport",
                                             out var _transport,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!DNSPushTests.IsOneOf(_transport, [ "TLS", "SSH", "OCPP" ]))
                {
                    ErrorResponse = $"'transport' must be one of TLS, SSH, OCPP, not '{_transport}'!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_transport))
                {
                    ErrorResponse = "'transport' must not be empty!";
                    return false;
                }

                if (!JSON.ParseMandatoryText("state",
                                             "state",
                                             out var _state,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!DNSPushTests.IsOneOf(_state, [ "Subscribed", "Pending", "Refused", "NotSupported", "RetryLater", "Ended" ]))
                {
                    ErrorResponse = $"'state' must be one of Subscribed, Pending, Refused, NotSupported, RetryLater, Ended, not '{_state}'!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_state))
                {
                    ErrorResponse = "'state' must not be empty!";
                    return false;
                }

                if (JSON.ParseOptional("since",
                                       "since",
                                       out DateTimeOffset? _since,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (JSON.ParseOptional("lastPush",
                                       "last push",
                                       out DateTimeOffset? _lastPush,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (!DNSPushTests.TryUInt32(JSON, "pushes", 0, out var _pushes, out ErrorResponse))
                    return false;

                if (!DNSPushTests.TryText(JSON, "dnssec", out var _dNSSEC, out ErrorResponse))
                    return false;

                if (_dNSSEC is not null && !DNSPushTests.IsOneOf(_dNSSEC, [ "Secure", "Insecure", "Bogus", "Indeterminate" ]))
                {
                    ErrorResponse = $"'dnssec' must be one of Secure, Insecure, Bogus, Indeterminate, not '{_dNSSEC}'!";
                    return false;
                }

                if (!DNSPushTests.TryTexts(JSON, "usedBy", false, out var _usedBy, out ErrorResponse))
                    return false;

                if (!DNSPushTests.TryObjects<DNSAnswer>(JSON, "records", DNSAnswer.TryParse, out var _records, out ErrorResponse))
                    return false;

                DNSSubscription = new DNSSubscription(_name,
                                                    _type,
                                                    _serverId,
                                                    _transport,
                                                    _state,
                                                    _since,
                                                    _lastPush,
                                                    _pushes,
                                                    _dNSSEC,
                                                    _usedBy,
                                                    _records);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ErrorResponse = "The given JSON representation of a DNS subscription is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON()

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        public JObject ToJSON()

            => JSONObject.Create(
                   new JProperty("name", Name),
                   new JProperty("type", Type),
                   new JProperty("serverId", ServerId),
                   new JProperty("transport", Transport),
                   new JProperty("state", State),
                   Since.HasValue ? new JProperty("since", Since.Value.ToISO8601()) : null,
                   LastPush.HasValue ? new JProperty("lastPush", LastPush.Value.ToISO8601()) : null,
                   Pushes.HasValue ? new JProperty("pushes", Pushes.Value) : null,
                   DNSSEC is not null ? new JProperty("dnssec", DNSSEC) : null,
                   UsedBy.Any() ? new JProperty("usedBy", new JArray(UsedBy)) : null,
                   Records.Any() ? new JProperty("records", new JArray(Records.Select(entry => entry.ToJSON()))) : null
               );

        #endregion

        #region (static) TryParseCBOR(CBOR, out DNSSubscription, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a DNS subscription: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="DNSSubscription">The DNS subscription.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                 CBOR,
                                           [NotNullWhen(true)]  out DNSSubscription?  DNSSubscription,
                                           [NotNullWhen(false)] out String?          ErrorResponse)
        {

            DNSSubscription = null;

            try
            {

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a DNS subscription is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("name",
                                             "name",
                                             out var _name,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (_name.Length > 255)
                {
                    ErrorResponse = "'name' must be at most 255 characters long!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_name))
                {
                    ErrorResponse = "'name' must not be empty!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("type",
                                             "record type",
                                             out var _type,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (_type.Length > 16)
                {
                    ErrorResponse = "'type' must be at most 16 characters long!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_type))
                {
                    ErrorResponse = "'type' must not be empty!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("serverId",
                                             "name server",
                                             out var _serverId,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (_serverId.Length > 50)
                {
                    ErrorResponse = "'serverId' must be at most 50 characters long!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_serverId))
                {
                    ErrorResponse = "'serverId' must not be empty!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("transport",
                                             "transport",
                                             out var _transport,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!DNSPushTests.IsOneOf(_transport, [ "TLS", "SSH", "OCPP" ]))
                {
                    ErrorResponse = $"'transport' must be one of TLS, SSH, OCPP, not '{_transport}'!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_transport))
                {
                    ErrorResponse = "'transport' must not be empty!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("state",
                                             "state",
                                             out var _state,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!DNSPushTests.IsOneOf(_state, [ "Subscribed", "Pending", "Refused", "NotSupported", "RetryLater", "Ended" ]))
                {
                    ErrorResponse = $"'state' must be one of Subscribed, Pending, Refused, NotSupported, RetryLater, Ended, not '{_state}'!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_state))
                {
                    ErrorResponse = "'state' must not be empty!";
                    return false;
                }

                CBOR.ParseOptionalValue("since",
                                        "since",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? _since,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("lastPush",
                                        "last push",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? _lastPush,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (!DNSPushTests.TryCBORUInt32(CBOR, "pushes", 0, out var _pushes, out ErrorResponse))
                    return false;

                CBOR.ParseOptionalText("dnssec", "DNSSEC status", out var _dNSSEC, out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (_dNSSEC is not null && !DNSPushTests.IsOneOf(_dNSSEC, [ "Secure", "Insecure", "Bogus", "Indeterminate" ]))
                {
                    ErrorResponse = $"'dnssec' must be one of Secure, Insecure, Bogus, Indeterminate, not '{_dNSSEC}'!";
                    return false;
                }

                if (!DNSPushTests.TryCBORTexts(CBOR, "usedBy", false, out var _usedBy, out ErrorResponse))
                    return false;

                CBOR.ParseOptionalList<DNSAnswer>("records",
                                     "records",
                                     DNSAnswer.TryParseCBOR,
                                     out var _records,
                                     out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                DNSSubscription = new DNSSubscription(_name,
                                                    _type,
                                                    _serverId,
                                                    _transport,
                                                    _state,
                                                    _since,
                                                    _lastPush,
                                                    _pushes,
                                                    _dNSSEC,
                                                    _usedBy,
                                                    _records);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ErrorResponse = "The given CBOR representation of a DNS subscription is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR()

        /// <summary>
        /// Return the CBOR representation of this object: the keys of its JSON
        /// object, and its values as what they are.
        /// </summary>
        public CBORValue ToCBOR()

            => OCPPCBORExtensions.Map(
                   ("name", CBORValue.FromText(Name)),
                   ("type", CBORValue.FromText(Type)),
                   ("serverId", CBORValue.FromText(ServerId)),
                   ("transport", CBORValue.FromText(Transport)),
                   ("state", CBORValue.FromText(State)),
                   ("since", Since?.ToCBOR()),
                   ("lastPush", LastPush?.ToCBOR()),
                   ("pushes", OCPPCBORExtensions.UInt(Pushes)),
                   ("dnssec", OCPPCBORExtensions.Text(DNSSEC)),
                   ("usedBy", OCPPCBORExtensions.Array(UsedBy, CBORValue.FromText)),
                   ("records", OCPPCBORExtensions.Array(Records, entry => entry.ToCBOR()))
               );

        #endregion


        #region Operator overloading

        public static Boolean operator == (DNSSubscription? A, DNSSubscription? B)
            => ReferenceEquals(A, B) || (A is not null && A.Equals(B));

        public static Boolean operator != (DNSSubscription? A, DNSSubscription? B)
            => !(A == B);

        #endregion

        #region IEquatable<DNSSubscription> Members

        public override Boolean Equals(Object? Object)
            => Object is DNSSubscription other && Equals(other);

        public Boolean Equals(DNSSubscription? Other)

            => Other is not null &&
               String.Equals(Name, Other.Name, StringComparison.Ordinal) &&
               String.Equals(Type, Other.Type, StringComparison.Ordinal) &&
               String.Equals(ServerId, Other.ServerId, StringComparison.Ordinal) &&
               String.Equals(Transport, Other.Transport, StringComparison.Ordinal) &&
               String.Equals(State, Other.State, StringComparison.Ordinal) &&
               Equals(Since, Other.Since) &&
               Equals(LastPush, Other.LastPush) &&
               Equals(Pushes, Other.Pushes) &&
               String.Equals(DNSSEC, Other.DNSSEC, StringComparison.Ordinal) &&
               UsedBy.SequenceEqual(Other.UsedBy) &&
               Records.SequenceEqual(Other.Records);

        #endregion

        #region (override) GetHashCode()

        private readonly Int32 hashCode;

        public override Int32 GetHashCode()
            => hashCode;

        #endregion

        #region (override) ToString()

        public override String ToString()
            => $"{Name} {Type} at {ServerId} over {Transport}: {State}";

        #endregion

    }

}
