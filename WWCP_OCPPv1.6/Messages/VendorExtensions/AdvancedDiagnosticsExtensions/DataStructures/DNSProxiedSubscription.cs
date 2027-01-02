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

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// A name a Local Controller holds upstream for its stations
    /// (DNS Push in Operation, section 5.2).
    /// </summary>
    public sealed class DNSProxiedSubscription : IEquatable<DNSProxiedSubscription>
    {

        #region Properties

        /// <summary>
        /// The name.
        /// </summary>
        public String           Name { get; }

        /// <summary>
        /// The record type.
        /// </summary>
        public String           Type { get; }

        /// <summary>
        /// Subscribed, Polling or Unreachable.
        /// </summary>
        public String           Upstream { get; }

        /// <summary>
        /// How many stations subscribe to it.
        /// </summary>
        public UInt32?          Subscribers { get; }

        /// <summary>
        /// When it last changed upstream.
        /// </summary>
        public DateTimeOffset?  LastChange { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new proxied DNS subscription.
        /// </summary>
        /// <param name="Name">The name.</param>
        /// <param name="Type">The record type.</param>
        /// <param name="Upstream">Subscribed, Polling or Unreachable.</param>
        /// <param name="Subscribers">How many stations subscribe to it.</param>
        /// <param name="LastChange">When it last changed upstream.</param>
        public DNSProxiedSubscription(String           Name,
                                      String           Type,
                                      String           Upstream,
                                      UInt32?          Subscribers = null,
                                      DateTimeOffset?  LastChange = null)
        {

            if (String.IsNullOrWhiteSpace(Name))
                throw new ArgumentNullException(nameof(Name), "The given name must not be null or empty!");

            if (String.IsNullOrWhiteSpace(Type))
                throw new ArgumentNullException(nameof(Type), "The given record type must not be null or empty!");

            if (String.IsNullOrWhiteSpace(Upstream))
                throw new ArgumentNullException(nameof(Upstream), "The given upstream must not be null or empty!");

            this.Name = Name.Trim();
            this.Type = Type.Trim();
            this.Upstream = Upstream.Trim();
            this.Subscribers = Subscribers;
            this.LastChange = LastChange;

            unchecked
            {
                hashCode = this.Name.GetHashCode() * 31 ^
                           this.Type.GetHashCode() * 31 ^
                           this.Upstream.GetHashCode() * 31 ^
                           this.Subscribers.GetHashCode() * 31 ^
                           this.LastChange.GetHashCode();
            }

        }

        #endregion


        #region (static) TryParse    (JSON, out DNSProxiedSubscription, out ErrorResponse)

        /// <summary>
        /// Try to parse the given JSON representation of a proxied DNS subscription.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="DNSProxiedSubscription">The parsed proxied DNS subscription.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                   JSON,
                                       [NotNullWhen(true)]  out DNSProxiedSubscription?  DNSProxiedSubscription,
                                       [NotNullWhen(false)] out String?          ErrorResponse)
        {

            DNSProxiedSubscription = null;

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

                if (!JSON.ParseMandatoryText("upstream",
                                             "upstream",
                                             out var _upstream,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!DNSPushTests.IsOneOf(_upstream, [ "Subscribed", "Polling", "Unreachable" ]))
                {
                    ErrorResponse = $"'upstream' must be one of Subscribed, Polling, Unreachable, not '{_upstream}'!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_upstream))
                {
                    ErrorResponse = "'upstream' must not be empty!";
                    return false;
                }

                if (!DNSPushTests.TryUInt32(JSON, "subscribers", 0, out var _subscribers, out ErrorResponse))
                    return false;

                if (JSON.ParseOptional("lastChange",
                                       "last change",
                                       out DateTimeOffset? _lastChange,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                DNSProxiedSubscription = new DNSProxiedSubscription(_name,
                                                                  _type,
                                                                  _upstream,
                                                                  _subscribers,
                                                                  _lastChange);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ErrorResponse = "The given JSON representation of a proxied DNS subscription is invalid: " + e.Message;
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
                   new JProperty("upstream", Upstream),
                   Subscribers.HasValue ? new JProperty("subscribers", Subscribers.Value) : null,
                   LastChange.HasValue ? new JProperty("lastChange", LastChange.Value.ToISO8601()) : null
               );

        #endregion

        #region (static) TryParseCBOR(CBOR, out DNSProxiedSubscription, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a proxied DNS subscription: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="DNSProxiedSubscription">The proxied DNS subscription.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                 CBOR,
                                           [NotNullWhen(true)]  out DNSProxiedSubscription?  DNSProxiedSubscription,
                                           [NotNullWhen(false)] out String?          ErrorResponse)
        {

            DNSProxiedSubscription = null;

            try
            {

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a proxied DNS subscription is not a map!";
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

                if (!CBOR.ParseMandatoryText("upstream",
                                             "upstream",
                                             out var _upstream,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!DNSPushTests.IsOneOf(_upstream, [ "Subscribed", "Polling", "Unreachable" ]))
                {
                    ErrorResponse = $"'upstream' must be one of Subscribed, Polling, Unreachable, not '{_upstream}'!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_upstream))
                {
                    ErrorResponse = "'upstream' must not be empty!";
                    return false;
                }

                if (!DNSPushTests.TryCBORUInt32(CBOR, "subscribers", 0, out var _subscribers, out ErrorResponse))
                    return false;

                CBOR.ParseOptionalValue("lastChange",
                                        "last change",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? _lastChange,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                DNSProxiedSubscription = new DNSProxiedSubscription(_name,
                                                                  _type,
                                                                  _upstream,
                                                                  _subscribers,
                                                                  _lastChange);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ErrorResponse = "The given CBOR representation of a proxied DNS subscription is invalid: " + e.Message;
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
                   ("upstream", CBORValue.FromText(Upstream)),
                   ("subscribers", OCPPCBORExtensions.UInt(Subscribers)),
                   ("lastChange", LastChange?.ToCBOR())
               );

        #endregion


        #region Operator overloading

        public static Boolean operator == (DNSProxiedSubscription? A, DNSProxiedSubscription? B)
            => ReferenceEquals(A, B) || (A is not null && A.Equals(B));

        public static Boolean operator != (DNSProxiedSubscription? A, DNSProxiedSubscription? B)
            => !(A == B);

        #endregion

        #region IEquatable<DNSProxiedSubscription> Members

        public override Boolean Equals(Object? Object)
            => Object is DNSProxiedSubscription other && Equals(other);

        public Boolean Equals(DNSProxiedSubscription? Other)

            => Other is not null &&
               String.Equals(Name, Other.Name, StringComparison.Ordinal) &&
               String.Equals(Type, Other.Type, StringComparison.Ordinal) &&
               String.Equals(Upstream, Other.Upstream, StringComparison.Ordinal) &&
               Equals(Subscribers, Other.Subscribers) &&
               Equals(LastChange, Other.LastChange);

        #endregion

        #region (override) GetHashCode()

        private readonly Int32 hashCode;

        public override Int32 GetHashCode()
            => hashCode;

        #endregion

        #region (override) ToString()

        public override String ToString()
            => $"{Name} {Type}: {Upstream}, {Subscribers ?? 0} subscriber(s)";

        #endregion

    }

}
