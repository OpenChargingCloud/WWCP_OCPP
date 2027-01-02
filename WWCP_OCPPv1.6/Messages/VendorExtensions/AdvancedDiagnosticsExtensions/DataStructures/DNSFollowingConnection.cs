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
    /// A connection that dialled by name, and what it dialled through
    /// (DNS Push in Operation, section 5.2).
    /// </summary>
    public sealed class DNSFollowingConnection : IEquatable<DNSFollowingConnection>
    {

        #region Properties

        /// <summary>
        /// The connection (peer) id.
        /// </summary>
        public String               ConnectionId { get; }

        /// <summary>
        /// Its setting onDNSChange: Ignore, MoveOnRemoval, MoveToBetter or Reconnect.
        /// </summary>
        public String               OnDNSChange { get; }

        /// <summary>
        /// The chain of its last dial: origin name, alias names, record and target, address.
        /// </summary>
        public IEnumerable<String>  DialledThrough { get; }

        /// <summary>
        /// Whether every link of the chain is still in the records held.
        /// </summary>
        public Boolean              Current { get; }

        /// <summary>
        /// When a move that is waiting for its spread will start.
        /// </summary>
        public DateTimeOffset?      PendingMove { get; }

        /// <summary>
        /// When it last moved.
        /// </summary>
        public DateTimeOffset?      LastMove { get; }

        /// <summary>
        /// How many moves within the last hour, against maxMovesPerHour.
        /// </summary>
        public UInt32?              MovesThisHour { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new connection that follows DNS changes.
        /// </summary>
        /// <param name="ConnectionId">The connection (peer) id.</param>
        /// <param name="OnDNSChange">Its setting onDNSChange: Ignore, MoveOnRemoval, MoveToBetter or Reconnect.</param>
        /// <param name="DialledThrough">The chain of its last dial: origin name, alias names, record and target, address.</param>
        /// <param name="Current">Whether every link of the chain is still in the records held.</param>
        /// <param name="PendingMove">When a move that is waiting for its spread will start.</param>
        /// <param name="LastMove">When it last moved.</param>
        /// <param name="MovesThisHour">How many moves within the last hour, against maxMovesPerHour.</param>
        public DNSFollowingConnection(String               ConnectionId,
                                      String               OnDNSChange,
                                      IEnumerable<String>  DialledThrough,
                                      Boolean              Current,
                                      DateTimeOffset?      PendingMove = null,
                                      DateTimeOffset?      LastMove = null,
                                      UInt32?              MovesThisHour = null)
        {

            if (String.IsNullOrWhiteSpace(ConnectionId))
                throw new ArgumentNullException(nameof(ConnectionId), "The given connection identification must not be null or empty!");

            if (String.IsNullOrWhiteSpace(OnDNSChange))
                throw new ArgumentNullException(nameof(OnDNSChange), "The given ondnschange must not be null or empty!");

            this.ConnectionId = ConnectionId.Trim();
            this.OnDNSChange = OnDNSChange.Trim();
            this.DialledThrough = DialledThrough?.ToArray() ?? [];
            this.Current = Current;
            this.PendingMove = PendingMove;
            this.LastMove = LastMove;
            this.MovesThisHour = MovesThisHour;

            unchecked
            {
                hashCode = this.ConnectionId.GetHashCode() * 31 ^
                           this.OnDNSChange.GetHashCode() * 31 ^
                           this.DialledThrough.Aggregate(0, (hash, entry) => hash * 31 ^ entry.GetHashCode()) * 31 ^
                           this.Current.GetHashCode() * 31 ^
                           this.PendingMove.GetHashCode() * 31 ^
                           this.LastMove.GetHashCode() * 31 ^
                           this.MovesThisHour.GetHashCode();
            }

        }

        #endregion


        #region (static) TryParse    (JSON, out DNSFollowingConnection, out ErrorResponse)

        /// <summary>
        /// Try to parse the given JSON representation of a connection that follows DNS changes.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="DNSFollowingConnection">The parsed connection that follows DNS changes.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                   JSON,
                                       [NotNullWhen(true)]  out DNSFollowingConnection?  DNSFollowingConnection,
                                       [NotNullWhen(false)] out String?          ErrorResponse)
        {

            DNSFollowingConnection = null;

            try
            {

                if (!JSON.ParseMandatoryText("connectionId",
                                             "connection identification",
                                             out var _connectionId,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_connectionId))
                {
                    ErrorResponse = "'connectionId' must not be empty!";
                    return false;
                }

                if (!JSON.ParseMandatoryText("onDNSChange",
                                             "onDNSChange",
                                             out var _onDNSChange,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_onDNSChange))
                {
                    ErrorResponse = "'onDNSChange' must not be empty!";
                    return false;
                }

                if (!DNSPushTests.TryTexts(JSON, "dialledThrough", true, out var _dialledThrough, out ErrorResponse))
                    return false;

                if (!DNSPushTests.TryFlag(JSON, "current", out var _current_, out ErrorResponse))
                    return false;

                if (!_current_.HasValue)
                {
                    ErrorResponse = "'current' is missing!";
                    return false;
                }

                var _current = _current_.Value;

                if (JSON.ParseOptional("pendingMove",
                                       "pending move",
                                       out DateTimeOffset? _pendingMove,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (JSON.ParseOptional("lastMove",
                                       "last move",
                                       out DateTimeOffset? _lastMove,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                if (!DNSPushTests.TryUInt32(JSON, "movesThisHour", 0, out var _movesThisHour, out ErrorResponse))
                    return false;

                DNSFollowingConnection = new DNSFollowingConnection(_connectionId,
                                                                  _onDNSChange,
                                                                  _dialledThrough,
                                                                  _current,
                                                                  _pendingMove,
                                                                  _lastMove,
                                                                  _movesThisHour);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ErrorResponse = "The given JSON representation of a connection that follows DNS changes is invalid: " + e.Message;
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
                   new JProperty("connectionId", ConnectionId),
                   new JProperty("onDNSChange", OnDNSChange),
                   new JProperty("dialledThrough", new JArray(DialledThrough)),
                   new JProperty("current", Current),
                   PendingMove.HasValue ? new JProperty("pendingMove", PendingMove.Value.ToISO8601()) : null,
                   LastMove.HasValue ? new JProperty("lastMove", LastMove.Value.ToISO8601()) : null,
                   MovesThisHour.HasValue ? new JProperty("movesThisHour", MovesThisHour.Value) : null
               );

        #endregion

        #region (static) TryParseCBOR(CBOR, out DNSFollowingConnection, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a connection that follows DNS changes: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="DNSFollowingConnection">The connection that follows DNS changes.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                 CBOR,
                                           [NotNullWhen(true)]  out DNSFollowingConnection?  DNSFollowingConnection,
                                           [NotNullWhen(false)] out String?          ErrorResponse)
        {

            DNSFollowingConnection = null;

            try
            {

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a connection that follows DNS changes is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("connectionId",
                                             "connection identification",
                                             out var _connectionId,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_connectionId))
                {
                    ErrorResponse = "'connectionId' must not be empty!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("onDNSChange",
                                             "onDNSChange",
                                             out var _onDNSChange,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_onDNSChange))
                {
                    ErrorResponse = "'onDNSChange' must not be empty!";
                    return false;
                }

                if (!DNSPushTests.TryCBORTexts(CBOR, "dialledThrough", true, out var _dialledThrough, out ErrorResponse))
                    return false;

                CBOR.ParseOptionalBoolean("current", "current", out var _current_, out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (!_current_.HasValue)
                {
                    ErrorResponse = "'current' is missing!";
                    return false;
                }

                var _current = _current_.Value;

                CBOR.ParseOptionalValue("pendingMove",
                                        "pending move",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? _pendingMove,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("lastMove",
                                        "last move",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? _lastMove,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (!DNSPushTests.TryCBORUInt32(CBOR, "movesThisHour", 0, out var _movesThisHour, out ErrorResponse))
                    return false;

                DNSFollowingConnection = new DNSFollowingConnection(_connectionId,
                                                                  _onDNSChange,
                                                                  _dialledThrough,
                                                                  _current,
                                                                  _pendingMove,
                                                                  _lastMove,
                                                                  _movesThisHour);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ErrorResponse = "The given CBOR representation of a connection that follows DNS changes is invalid: " + e.Message;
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
                   ("connectionId", CBORValue.FromText(ConnectionId)),
                   ("onDNSChange", CBORValue.FromText(OnDNSChange)),
                   ("dialledThrough", CBORValue.FromArray(DialledThrough.Select(CBORValue.FromText))),
                   ("current", CBORValue.FromBoolean(Current)),
                   ("pendingMove", PendingMove?.ToCBOR()),
                   ("lastMove", LastMove?.ToCBOR()),
                   ("movesThisHour", OCPPCBORExtensions.UInt(MovesThisHour))
               );

        #endregion


        #region Operator overloading

        public static Boolean operator == (DNSFollowingConnection? A, DNSFollowingConnection? B)
            => ReferenceEquals(A, B) || (A is not null && A.Equals(B));

        public static Boolean operator != (DNSFollowingConnection? A, DNSFollowingConnection? B)
            => !(A == B);

        #endregion

        #region IEquatable<DNSFollowingConnection> Members

        public override Boolean Equals(Object? Object)
            => Object is DNSFollowingConnection other && Equals(other);

        public Boolean Equals(DNSFollowingConnection? Other)

            => Other is not null &&
               String.Equals(ConnectionId, Other.ConnectionId, StringComparison.Ordinal) &&
               String.Equals(OnDNSChange, Other.OnDNSChange, StringComparison.Ordinal) &&
               DialledThrough.SequenceEqual(Other.DialledThrough) &&
               Equals(Current, Other.Current) &&
               Equals(PendingMove, Other.PendingMove) &&
               Equals(LastMove, Other.LastMove) &&
               Equals(MovesThisHour, Other.MovesThisHour);

        #endregion

        #region (override) GetHashCode()

        private readonly Int32 hashCode;

        public override Int32 GetHashCode()
            => hashCode;

        #endregion

        #region (override) ToString()

        public override String ToString()
            => $"{ConnectionId} ({OnDNSChange}): {String.Join(" / ", DialledThrough)}{(Current == true ? "" : " (changed)")}";

        #endregion

    }

}
