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
    /// The outcome of a test of a connection to a peer that a CSMS asked for
    /// with TestConnection: ConnectionTestType of the white paper "CSMS
    /// Migration", section 5.1.
    /// </summary>
    /// <remarks>
    /// Durations in decimal seconds. The steps are for people and diagnostic
    /// agents to read; what a machine is to evaluate is in the other
    /// properties.
    /// </remarks>
    public class ConnectionTest : IEquatable<ConnectionTest>
    {

        #region Properties

        /// <summary>
        /// The peer tested: an instance of OCPPPeerController.
        /// </summary>
        public String                             Peer            { get; }

        /// <summary>
        /// The endpoint of the peer tested (section 3.4).
        /// </summary>
        public String                             ConnectionId    { get; }

        /// <summary>
        /// The URL of the endpoint, without credentials.
        /// </summary>
        public String                             URL             { get; }

        /// <summary>
        /// Whether the connection was made and the Heartbeat was answered.
        /// </summary>
        public Boolean                            OK              { get; }

        /// <summary>
        /// The stage the test ended at; none when OK.
        /// </summary>
        public String?                            FailedAt        { get; }

        /// <summary>
        /// How long the test took, in seconds.
        /// </summary>
        public Decimal                            Duration        { get; }

        /// <summary>
        /// The sub-protocol the server agreed on (ocpp2.1, ocpp1.6, ...).
        /// </summary>
        public String?                            Subprotocol     { get; }

        /// <summary>
        /// The pin of the key the server showed (spki:&lt;hex&gt;), whether it
        /// was believed or not.
        /// </summary>
        public String?                            ServerKeyPin    { get; }

        /// <summary>
        /// What happened, step by step.
        /// </summary>
        public IReadOnlyList<ConnectionTestStep>  Steps           { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The outcome of a test of a connection.
        /// </summary>
        /// <param name="Peer">The peer tested.</param>
        /// <param name="ConnectionId">The endpoint of the peer tested.</param>
        /// <param name="URL">The URL of the endpoint, without credentials.</param>
        /// <param name="OK">Whether the connection was made and the Heartbeat was answered.</param>
        /// <param name="Duration">How long the test took, in seconds.</param>
        /// <param name="Steps">What happened, step by step.</param>
        /// <param name="FailedAt">The stage the test ended at; none when OK.</param>
        /// <param name="Subprotocol">The sub-protocol the server agreed on.</param>
        /// <param name="ServerKeyPin">The pin of the key the server showed.</param>
        public ConnectionTest(String                           Peer,
                              String                           ConnectionId,
                              String                           URL,
                              Boolean                          OK,
                              Decimal                          Duration,
                              IEnumerable<ConnectionTestStep>  Steps,
                              String?                          FailedAt       = null,
                              String?                          Subprotocol    = null,
                              String?                          ServerKeyPin   = null)
        {

            this.Peer          = Peer;
            this.ConnectionId  = ConnectionId;
            this.URL           = URL;
            this.OK            = OK;
            this.Duration      = Duration;
            this.Steps         = [.. Steps];
            this.FailedAt      = FailedAt;
            this.Subprotocol   = Subprotocol;
            this.ServerKeyPin  = ServerKeyPin;

            unchecked
            {

                hashCode = this.Peer.         GetHashCode()       * 23 ^
                           this.ConnectionId. GetHashCode()       * 19 ^
                           this.URL.          GetHashCode()       * 17 ^
                           this.OK.           GetHashCode()       * 13 ^
                           this.Duration.     GetHashCode()       * 11 ^
                           this.Steps.Count.  GetHashCode()       *  7 ^
                          (this.FailedAt?.    GetHashCode() ?? 0) *  5 ^
                          (this.Subprotocol?. GetHashCode() ?? 0) *  3 ^
                          (this.ServerKeyPin?.GetHashCode() ?? 0);

            }

        }

        #endregion


        #region (static) TryParse    (JSON, out Test, out ErrorResponse)

        /// <summary>
        /// Try to parse the given JSON representation of the outcome of a test of a connection.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Test">The outcome of the test.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                   JSON,
                                       [NotNullWhen(true)]  out ConnectionTest?  Test,
                                       [NotNullWhen(false)] out String?          ErrorResponse)
        {

            try
            {

                Test = null;

                if (!JSON.ParseMandatoryText("peer",          "peer",                     out String? peer,          out ErrorResponse))
                    return false;

                if (!JSON.ParseMandatoryText("connectionId",  "connection id",            out String? connectionId,  out ErrorResponse))
                    return false;

                if (!JSON.ParseMandatoryText("url",           "URL",                      out String? url,           out ErrorResponse))
                    return false;

                if (!JSON.ParseMandatory    ("ok",            "whether it was made",      out Boolean ok,            out ErrorResponse))
                    return false;

                if (!JSON.ParseMandatory    ("duration",      "duration",                 out Decimal duration,      out ErrorResponse))
                    return false;

                if (JSON.ParseOptional("failedAt",      "stage it ended at",  out String? failedAt,      out ErrorResponse) && ErrorResponse is not null)
                    return false;

                if (JSON.ParseOptional("subprotocol",   "sub-protocol",       out String? subprotocol,   out ErrorResponse) && ErrorResponse is not null)
                    return false;

                if (JSON.ParseOptional("serverKeyPin",  "server key pin",     out String? serverKeyPin,  out ErrorResponse) && ErrorResponse is not null)
                    return false;

                if (JSON["steps"] is not JArray stepsJSON)
                {
                    ErrorResponse = "The mandatory 'steps' of a connection test must be an array!";
                    return false;
                }

                var steps = new List<ConnectionTestStep>();

                foreach (var item in stepsJSON)
                {

                    if (item is not JObject stepJSON ||
                        !ConnectionTestStep.TryParse(stepJSON, out var step, out ErrorResponse))
                    {
                        ErrorResponse ??= "A step of a connection test must be a JSON object!";
                        return false;
                    }

                    steps.Add(step);

                }

                Test = new ConnectionTest(peer, connectionId, url, ok, duration, steps, failedAt, subprotocol, serverKeyPin);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                Test           = null;
                ErrorResponse  = "The given JSON representation of a connection test is invalid: " + e.Message;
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

                                              new JProperty("peer",          Peer),
                                              new JProperty("connectionId",  ConnectionId),
                                              new JProperty("url",           URL),
                                              new JProperty("ok",            OK),
                   FailedAt     is not null ? new JProperty("failedAt",      FailedAt)      : null,
                                              new JProperty("duration",      Duration),
                   Subprotocol  is not null ? new JProperty("subprotocol",   Subprotocol)   : null,
                   ServerKeyPin is not null ? new JProperty("serverKeyPin",  ServerKeyPin)  : null,
                                              new JProperty("steps",         new JArray(Steps.Select(step => step.ToJSON())))

               );

        #endregion

        #region (static) TryParseCBOR(CBOR, out Test, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of the outcome of a test of a
        /// connection: the keys of its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Test">The outcome of the test.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                 CBOR,
                                           [NotNullWhen(true)]  out ConnectionTest?  Test,
                                           [NotNullWhen(false)] out String?          ErrorResponse)
        {

            try
            {

                Test = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a connection test is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText   ("peer",          "peer",                 out var peer,          out ErrorResponse))
                    return false;

                if (!CBOR.ParseMandatoryText   ("connectionId",  "connection id",        out var connectionId,  out ErrorResponse))
                    return false;

                if (!CBOR.ParseMandatoryText   ("url",           "URL",                  out var url,           out ErrorResponse))
                    return false;

                if (!CBOR.ParseMandatoryBoolean("ok",            "whether it was made",  out var ok,            out ErrorResponse))
                    return false;

                if (!CBOR.ParseMandatoryDecimal("duration",      "duration",             out var duration,      out ErrorResponse))
                    return false;

                CBOR.ParseOptionalText("failedAt",      "stage it ended at",  out var failedAt,      out ErrorResponse);
                if (ErrorResponse is not null) return false;

                CBOR.ParseOptionalText("subprotocol",   "sub-protocol",       out var subprotocol,   out ErrorResponse);
                if (ErrorResponse is not null) return false;

                CBOR.ParseOptionalText("serverKeyPin",  "server key pin",     out var serverKeyPin,  out ErrorResponse);
                if (ErrorResponse is not null) return false;

                if (!CBOR.ParseMandatoryList<ConnectionTestStep>("steps",
                                             "steps",
                                             ConnectionTestStep.TryParseCBOR,
                                             out var steps,
                                             out ErrorResponse))
                {
                    return false;
                }

                Test = new ConnectionTest(peer, connectionId, url, ok, duration, steps, failedAt, subprotocol, serverKeyPin);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                Test           = null;
                ErrorResponse  = "The given CBOR representation of a connection test is invalid: " + e.Message;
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
                   ("peer",          OCPPCBORExtensions.Text  (Peer)),
                   ("connectionId",  OCPPCBORExtensions.Text  (ConnectionId)),
                   ("url",           OCPPCBORExtensions.Text  (URL)),
                   ("ok",            OCPPCBORExtensions.Flag  (OK)),
                   ("failedAt",      OCPPCBORExtensions.Text  (FailedAt)),
                   ("duration",      OCPPCBORExtensions.Number(Duration)),
                   ("subprotocol",   OCPPCBORExtensions.Text  (Subprotocol)),
                   ("serverKeyPin",  OCPPCBORExtensions.Text  (ServerKeyPin)),
                   ("steps",         CBORValue.FromArray(Steps.Select(step => step.ToCBOR())))
               );

        #endregion


        #region IEquatable<ConnectionTest> Members

        /// <summary>
        /// Compares two outcomes of a test for equality.
        /// </summary>
        /// <param name="Object">An outcome of a test to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ConnectionTest test &&
                   Equals(test);


        /// <summary>
        /// Compares two outcomes of a test for equality.
        /// </summary>
        /// <param name="Test">An outcome of a test to compare with.</param>
        public Boolean Equals(ConnectionTest? Test)

            => Test is not null &&

               Peer.        Equals(Test.Peer)         &&
               ConnectionId.Equals(Test.ConnectionId) &&
               URL.         Equals(Test.URL)          &&
               OK.          Equals(Test.OK)           &&
               Duration.    Equals(Test.Duration)     &&

               String.Equals(FailedAt,     Test.FailedAt)     &&
               String.Equals(Subprotocol,  Test.Subprotocol)  &&
               String.Equals(ServerKeyPin, Test.ServerKeyPin) &&

               Steps.SequenceEqual(Test.Steps);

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

            => OK
                   ? $"{Peer}/{ConnectionId}: connected in {Duration} s"
                   : $"{Peer}/{ConnectionId}: failed at {FailedAt}";

        #endregion

    }

}
