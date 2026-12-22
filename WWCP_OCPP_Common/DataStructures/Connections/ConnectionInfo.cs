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
    /// One connection of a station, as GetConnections reports it:
    /// ConnectionType of the white paper "CSMS Migration", section 5.2.
    /// </summary>
    /// <remarks>
    /// The enumerations are kept as the words they are sent as, and a word
    /// this version does not know is read all the same. Credentials,
    /// passwords and secrets are never part of it.
    /// </remarks>
    public class ConnectionInfo : IEquatable<ConnectionInfo>
    {

        #region Values

        // PeerRoleEnumType
        public const String Primary        = "Primary";
        public const String Successor      = "Successor";
        public const String Observer       = "Observer";
        public const String EnergyManager  = "EnergyManager";
        public const String Service        = "Service";
        public const String Custom         = "Custom";

        // Direction
        public const String Outbound       = "Outbound";
        public const String Inbound        = "Inbound";

        // OCPPVersionEnumType
        public const String OCPP16         = "OCPP16";
        public const String OCPP201        = "OCPP201";
        public const String OCPP21         = "OCPP21";

        // ConnectionMode
        public const String Persistent     = "Persistent";
        public const String OnDemand       = "OnDemand";

        // ConnectionStateEnumType
        public const String Connected      = "Connected";
        public const String Connecting     = "Connecting";
        public const String Lost           = "Lost";
        public const String NotConnected   = "NotConnected";
        public const String Disabled       = "Disabled";
        public const String Standby        = "Standby";

        // Transport
        public const String WebSocket      = "WebSocket";
        public const String SSH            = "SSH";

        #endregion

        #region Properties

        /// <summary>
        /// The station's id of the endpoint of the connection (section 3.4).
        /// </summary>
        public String           ConnectionId          { get; }

        /// <summary>
        /// The peer it belongs to; none for an inbound connection of no peer.
        /// </summary>
        public String?          Peer                  { get; }

        /// <summary>
        /// The peer's role: Primary, Successor, Observer, EnergyManager, Service or Custom.
        /// </summary>
        public String?          Role                  { get; }

        /// <summary>
        /// The peer's kind (a label).
        /// </summary>
        public String?          Kind                  { get; }

        /// <summary>
        /// Who made it: Outbound (the station) or Inbound (the other end).
        /// </summary>
        public String           Direction             { get; }

        /// <summary>
        /// For an outbound connection: its URL, without credentials.
        /// </summary>
        public String?          URL                   { get; }

        /// <summary>
        /// OCPP16, OCPP201 or OCPP21.
        /// </summary>
        public String           OCPPVersion           { get; }

        /// <summary>
        /// Whether the peer is enabled (section 3.1).
        /// </summary>
        public Boolean          Enabled               { get; }

        /// <summary>
        /// Persistent or OnDemand (section 3.2).
        /// </summary>
        public String           ConnectionMode        { get; }

        /// <summary>
        /// Connected, Connecting, Lost, NotConnected, Disabled or Standby.
        /// </summary>
        public String           State                 { get; }

        /// <summary>
        /// Since when it is in that state.
        /// </summary>
        public DateTimeOffset?  Since                 { get; }

        /// <summary>
        /// What the peer answered to the BootNotification.
        /// </summary>
        public String?          RegistrationStatus    { get; }

        /// <summary>
        /// The sub-protocol agreed on.
        /// </summary>
        public String?          Subprotocol           { get; }

        /// <summary>
        /// What it runs over: WebSocket or SSH.
        /// </summary>
        public String?          Transport             { get; }

        /// <summary>
        /// True for the connection the GetConnections request came over.
        /// </summary>
        public Boolean?         Self                  { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// One connection of a station.
        /// </summary>
        /// <param name="ConnectionId">The station's id of the endpoint of the connection.</param>
        /// <param name="Direction">Outbound or Inbound.</param>
        /// <param name="OCPPVersion">OCPP16, OCPP201 or OCPP21.</param>
        /// <param name="Enabled">Whether the peer is enabled.</param>
        /// <param name="ConnectionMode">Persistent or OnDemand.</param>
        /// <param name="State">Connected, Connecting, Lost, NotConnected, Disabled or Standby.</param>
        /// <param name="Peer">The peer it belongs to.</param>
        /// <param name="Role">The peer's role.</param>
        /// <param name="Kind">The peer's kind.</param>
        /// <param name="URL">For an outbound connection: its URL, without credentials.</param>
        /// <param name="Since">Since when it is in that state.</param>
        /// <param name="RegistrationStatus">What the peer answered to the BootNotification.</param>
        /// <param name="Subprotocol">The sub-protocol agreed on.</param>
        /// <param name="Transport">WebSocket or SSH.</param>
        /// <param name="Self">True for the connection the request came over.</param>
        public ConnectionInfo(String           ConnectionId,
                              String           Direction,
                              String           OCPPVersion,
                              Boolean          Enabled,
                              String           ConnectionMode,
                              String           State,
                              String?          Peer                 = null,
                              String?          Role                 = null,
                              String?          Kind                 = null,
                              String?          URL                  = null,
                              DateTimeOffset?  Since                = null,
                              String?          RegistrationStatus   = null,
                              String?          Subprotocol          = null,
                              String?          Transport            = null,
                              Boolean?         Self                 = null)
        {

            this.ConnectionId        = ConnectionId;
            this.Direction           = Direction;
            this.OCPPVersion         = OCPPVersion;
            this.Enabled             = Enabled;
            this.ConnectionMode      = ConnectionMode;
            this.State               = State;
            this.Peer                = Peer;
            this.Role                = Role;
            this.Kind                = Kind;
            this.URL                 = URL;
            this.Since               = Since;
            this.RegistrationStatus  = RegistrationStatus;
            this.Subprotocol         = Subprotocol;
            this.Transport           = Transport;
            this.Self                = Self;

            unchecked
            {

                hashCode = this.ConnectionId.       GetHashCode()       * 47 ^
                           this.Direction.          GetHashCode()       * 43 ^
                           this.OCPPVersion.        GetHashCode()       * 41 ^
                           this.Enabled.            GetHashCode()       * 37 ^
                           this.ConnectionMode.     GetHashCode()       * 31 ^
                           this.State.              GetHashCode()       * 29 ^
                          (this.Peer?.              GetHashCode() ?? 0) * 23 ^
                          (this.Role?.              GetHashCode() ?? 0) * 19 ^
                          (this.Kind?.              GetHashCode() ?? 0) * 17 ^
                          (this.URL?.               GetHashCode() ?? 0) * 13 ^
                          (this.Since?.             GetHashCode() ?? 0) * 11 ^
                          (this.RegistrationStatus?.GetHashCode() ?? 0) *  7 ^
                          (this.Subprotocol?.       GetHashCode() ?? 0) *  5 ^
                          (this.Transport?.         GetHashCode() ?? 0) *  3 ^
                          (this.Self?.              GetHashCode() ?? 0);

            }

        }

        #endregion


        #region (static) TryParse    (JSON, out Connection, out ErrorResponse)

        /// <summary>
        /// Try to parse the given JSON representation of a connection.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Connection">The connection.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                   JSON,
                                       [NotNullWhen(true)]  out ConnectionInfo?  Connection,
                                       [NotNullWhen(false)] out String?          ErrorResponse)
        {

            try
            {

                Connection = null;

                if (!JSON.ParseMandatoryText("connectionId",    "connection id",      out String? connectionId,    out ErrorResponse))
                    return false;

                if (!JSON.ParseMandatoryText("direction",       "direction",          out String? direction,       out ErrorResponse))
                    return false;

                if (!JSON.ParseMandatoryText("ocppVersion",     "OCPP version",       out String? ocppVersion,     out ErrorResponse))
                    return false;

                if (!JSON.ParseMandatory    ("enabled",         "enabled",            out Boolean enabled,         out ErrorResponse))
                    return false;

                if (!JSON.ParseMandatoryText("connectionMode",  "connection mode",    out String? connectionMode,  out ErrorResponse))
                    return false;

                if (!JSON.ParseMandatoryText("state",           "state",              out String? state,           out ErrorResponse))
                    return false;

                if (JSON.ParseOptional("peer",                "peer",                 out String?          peer,                out ErrorResponse) && ErrorResponse is not null)
                    return false;

                if (JSON.ParseOptional("role",                "role",                 out String?          role,                out ErrorResponse) && ErrorResponse is not null)
                    return false;

                if (JSON.ParseOptional("kind",                "kind",                 out String?          kind,                out ErrorResponse) && ErrorResponse is not null)
                    return false;

                if (JSON.ParseOptional("url",                 "URL",                  out String?          url,                 out ErrorResponse) && ErrorResponse is not null)
                    return false;

                if (JSON.ParseOptional("since",               "since",                out DateTimeOffset?  since,               out ErrorResponse) && ErrorResponse is not null)
                    return false;

                if (JSON.ParseOptional("registrationStatus",  "registration status",  out String?          registrationStatus,  out ErrorResponse) && ErrorResponse is not null)
                    return false;

                if (JSON.ParseOptional("subprotocol",         "sub-protocol",         out String?          subprotocol,         out ErrorResponse) && ErrorResponse is not null)
                    return false;

                if (JSON.ParseOptional("transport",           "transport",            out String?          transport,           out ErrorResponse) && ErrorResponse is not null)
                    return false;

                if (JSON.ParseOptional("self",                "self",                 out Boolean?         self,                out ErrorResponse) && ErrorResponse is not null)
                    return false;

                Connection = new ConnectionInfo(connectionId, direction, ocppVersion, enabled, connectionMode, state,
                                                peer, role, kind, url, since, registrationStatus, subprotocol, transport, self);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                Connection     = null;
                ErrorResponse  = "The given JSON representation of a connection is invalid: " + e.Message;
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

                                                    new JProperty("connectionId",        ConnectionId),
                   Peer               is not null ? new JProperty("peer",                Peer)                    : null,
                   Role               is not null ? new JProperty("role",                Role)                    : null,
                   Kind               is not null ? new JProperty("kind",                Kind)                    : null,
                                                    new JProperty("direction",           Direction),
                   URL                is not null ? new JProperty("url",                 URL)                     : null,
                                                    new JProperty("ocppVersion",         OCPPVersion),
                                                    new JProperty("enabled",             Enabled),
                                                    new JProperty("connectionMode",      ConnectionMode),
                                                    new JProperty("state",               State),
                   Since.HasValue                 ? new JProperty("since",               Since.Value.ToISO8601()) : null,
                   RegistrationStatus is not null ? new JProperty("registrationStatus",  RegistrationStatus)      : null,
                   Subprotocol        is not null ? new JProperty("subprotocol",         Subprotocol)             : null,
                   Transport          is not null ? new JProperty("transport",           Transport)               : null,
                   Self.HasValue                  ? new JProperty("self",                Self.Value)              : null

               );

        #endregion

        #region (static) TryParseCBOR(CBOR, out Connection, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a connection: the keys
        /// of its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Connection">The connection.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                 CBOR,
                                           [NotNullWhen(true)]  out ConnectionInfo?  Connection,
                                           [NotNullWhen(false)] out String?          ErrorResponse)
        {

            try
            {

                Connection = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a connection is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText   ("connectionId",    "connection id",    out var connectionId,    out ErrorResponse))
                    return false;

                if (!CBOR.ParseMandatoryText   ("direction",       "direction",        out var direction,       out ErrorResponse))
                    return false;

                if (!CBOR.ParseMandatoryText   ("ocppVersion",     "OCPP version",     out var ocppVersion,     out ErrorResponse))
                    return false;

                if (!CBOR.ParseMandatoryBoolean("enabled",         "enabled",          out var enabled,         out ErrorResponse))
                    return false;

                if (!CBOR.ParseMandatoryText   ("connectionMode",  "connection mode",  out var connectionMode,  out ErrorResponse))
                    return false;

                if (!CBOR.ParseMandatoryText   ("state",           "state",            out var state,           out ErrorResponse))
                    return false;

                CBOR.ParseOptionalText("peer",                "peer",                 out var peer,                out ErrorResponse);
                if (ErrorResponse is not null) return false;

                CBOR.ParseOptionalText("role",                "role",                 out var role,                out ErrorResponse);
                if (ErrorResponse is not null) return false;

                CBOR.ParseOptionalText("kind",                "kind",                 out var kind,                out ErrorResponse);
                if (ErrorResponse is not null) return false;

                CBOR.ParseOptionalText("url",                 "URL",                  out var url,                 out ErrorResponse);
                if (ErrorResponse is not null) return false;

                CBOR.ParseOptionalValue("since",
                                        "since",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? since,
                                        out ErrorResponse);
                if (ErrorResponse is not null) return false;

                CBOR.ParseOptionalText("registrationStatus",  "registration status",  out var registrationStatus,  out ErrorResponse);
                if (ErrorResponse is not null) return false;

                CBOR.ParseOptionalText("subprotocol",         "sub-protocol",         out var subprotocol,         out ErrorResponse);
                if (ErrorResponse is not null) return false;

                CBOR.ParseOptionalText("transport",           "transport",            out var transport,           out ErrorResponse);
                if (ErrorResponse is not null) return false;

                CBOR.ParseOptionalBoolean("self",             "self",                 out var self,                out ErrorResponse);
                if (ErrorResponse is not null) return false;

                Connection = new ConnectionInfo(connectionId, direction, ocppVersion, enabled, connectionMode, state,
                                                peer, role, kind, url, since, registrationStatus, subprotocol, transport, self);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                Connection     = null;
                ErrorResponse  = "The given CBOR representation of a connection is invalid: " + e.Message;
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
                   ("connectionId",        OCPPCBORExtensions.Text(ConnectionId)),
                   ("peer",                OCPPCBORExtensions.Text(Peer)),
                   ("role",                OCPPCBORExtensions.Text(Role)),
                   ("kind",                OCPPCBORExtensions.Text(Kind)),
                   ("direction",           OCPPCBORExtensions.Text(Direction)),
                   ("url",                 OCPPCBORExtensions.Text(URL)),
                   ("ocppVersion",         OCPPCBORExtensions.Text(OCPPVersion)),
                   ("enabled",             OCPPCBORExtensions.Flag(Enabled)),
                   ("connectionMode",      OCPPCBORExtensions.Text(ConnectionMode)),
                   ("state",               OCPPCBORExtensions.Text(State)),
                   ("since",               Since?.ToCBOR()),
                   ("registrationStatus",  OCPPCBORExtensions.Text(RegistrationStatus)),
                   ("subprotocol",         OCPPCBORExtensions.Text(Subprotocol)),
                   ("transport",           OCPPCBORExtensions.Text(Transport)),
                   ("self",                OCPPCBORExtensions.Flag(Self))
               );

        #endregion


        #region IEquatable<ConnectionInfo> Members

        /// <summary>
        /// Compares two connections for equality.
        /// </summary>
        /// <param name="Object">A connection to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ConnectionInfo connection &&
                   Equals(connection);


        /// <summary>
        /// Compares two connections for equality.
        /// </summary>
        /// <param name="Connection">A connection to compare with.</param>
        public Boolean Equals(ConnectionInfo? Connection)

            => Connection is not null &&

               ConnectionId.  Equals(Connection.ConnectionId)   &&
               Direction.     Equals(Connection.Direction)      &&
               OCPPVersion.   Equals(Connection.OCPPVersion)    &&
               Enabled.       Equals(Connection.Enabled)        &&
               ConnectionMode.Equals(Connection.ConnectionMode) &&
               State.         Equals(Connection.State)          &&
               Since.         Equals(Connection.Since)          &&
               Self.          Equals(Connection.Self)           &&

               String.Equals(Peer,               Connection.Peer)               &&
               String.Equals(Role,               Connection.Role)               &&
               String.Equals(Kind,               Connection.Kind)               &&
               String.Equals(URL,                Connection.URL)                &&
               String.Equals(RegistrationStatus, Connection.RegistrationStatus) &&
               String.Equals(Subprotocol,        Connection.Subprotocol)        &&
               String.Equals(Transport,          Connection.Transport);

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

            => $"{ConnectionId}{(Peer is not null ? $" ({Peer})" : "")}: {Direction} {OCPPVersion}, {ConnectionMode}, {State}{(Self == true ? ", self" : "")}";

        #endregion

    }

}
