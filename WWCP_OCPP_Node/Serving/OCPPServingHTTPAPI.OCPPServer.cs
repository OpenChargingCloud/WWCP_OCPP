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
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.OCPP.Node.Serving;
using cloud.charging.open.protocols.WWCP.Node.Certificates;
using cloud.charging.open.protocols.WWCP.Node.Web;
using cloud.charging.open.protocols.WWCP.Node.Logins;
using cloud.charging.open.protocols.WWCP.Node.Serving;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The part of the JSON API that is about the charging station server: its
    /// socket, the chains it accepts and the charging stations that may sign
    /// in. What it presents is the node's certificate store's - TLS server
    /// identities told the listener "ocpp", and their server keys.
    /// </summary>
    /// <remarks>
    /// Three pages worth of routes, in three groups, and the groups are not the
    /// same resource. Reading is reading; changing the server and the list of
    /// charging stations is "stations", a day's work on a site; generating a
    /// key and naming a certificate authority is "certificates", which is
    /// neither. Which resource "stations" is, is the kind's to say - see
    /// <see cref="StationsResource"/>.
    /// </remarks>
    public abstract partial class OCPPServingHTTPAPI
    {

        #region (private) RegisterOCPPServerRoutes()

        /// <summary>
        /// Everything under /v1/configuration/ocpp-server.
        /// </summary>
        private void RegisterOCPPServerRoutes()
        {

            var root = HTTPPath.Root + "v1/configuration/ocpp-server";

            AddHandler(root,                          GetOCPPServer,            HTTPMethod.GET);
            AddHandler(root,                          PutOCPPServer,            HTTPMethod.PUT);

            // What the station port presents is the node's: TLS server
            // identities of its store told the listener "ocpp", and the server
            // keys under /v1/certificates/serverKeys - see WWCP_Node.

            // The logins, their groups and the chains a client certificate may
            // lead to: every WebSocket server's routes - see WWCP_Node.
            RegisterWebSocketLoginRoutes(
                new WebSocketLoginRoutes(
                    root,
                    () => Serving.WebSocketLogins,
                    () => Serving.ClientTrust,
                    StationsResource,
                    "charging station",
                    [ "ocpp", "station" ],
                    Serving.StationLoginRemoved,
                    [
                        WebSocketLoginMark.LocalController,
                        WebSocketLoginMark.Gateway
                    ],
                    Targets: true
                )
            );

            // Whether what is not for this node is forwarded at all - see
            // OCPPServingNode.Targets.cs. A day's work on a site, as the
            // logins and their targets are.
            AddHandler(HTTPPath.Root + "v1/configuration/forwarding",  GetForwarding,  HTTPMethod.GET);
            AddHandler(HTTPPath.Root + "v1/configuration/forwarding",  PutForwarding,  HTTPMethod.PUT);

        }

        #endregion

        #region (private) GetForwarding(Request) / PutForwarding(Request)

        /// <summary>
        /// GET /api/v1/configuration/forwarding: whether this node forwards.
        /// </summary>
        private Task<HTTPResponse> GetForwarding(HTTPRequest Request)
        {

            if (!TryAuthorize(Request, Permission.Read(StationsResource), false, out _, out var refused))
                return Task.FromResult(refused);

            return Task.FromResult(JSONResponse(Request, HTTPStatusCode.OK, Serving.ForwardingJSON()));

        }

        /// <summary>
        /// PUT /api/v1/configuration/forwarding with {"enabled"}: switch forwarding on or off - or,
        /// with nothing said, back to what this kind of node does.
        /// </summary>
        private Task<HTTPResponse> PutForwarding(HTTPRequest Request)
        {

            if (!TryAuthorize(Request, Permission.Edit(StationsResource), true, out var user, out var refused))
                return Task.FromResult(refused);

            if (!TryParseJSONObject(Request, out var json, out var errorResponse))
                return Task.FromResult(errorResponse);

            if (!Serving.TryUpdateForwardingConfiguration(json, out var error, out var notSaved))
                return Task.FromResult(NotChanged(Request, HTTPStatusCode.BadRequest, error, notSaved));

            Log.Notice($"'{user.Id}' switched forwarding {(Serving.Forwards ? "on" : "off")}.", "ocpp", "forwarding", "config", "web");

            return Task.FromResult(JSONResponse(Request, HTTPStatusCode.OK, Serving.ForwardingJSON()));

        }

        #endregion

        #region (private) GetOCPPServer(Request) / PutOCPPServer(Request)

        /// <summary>
        /// GET /api/v1/configuration/ocpp-server: the server the charging
        /// stations connect to - as every message server is read.
        /// </summary>
        private Task<HTTPResponse> GetOCPPServer(HTTPRequest Request)
        {

            if (Serving.StationPort is MessageServer stationPort)
                return GetMessageServer(Request, stationPort, StationsResource);

            if (!TryAuthorize(Request, Permission.Read(StationsResource), false, out _, out var refused))
                return Task.FromResult(refused);

            return Task.FromResult(
                       JSONResponse(Request, HTTPStatusCode.OK, Serving.OCPPServerConfigurationJSON())
                   );

        }

        /// <summary>
        /// PUT /api/v1/configuration/ocpp-server: change it - as every message
        /// server is changed.
        /// </summary>
        /// <remarks>
        /// Answers with the whole thing as it now stands - including
        /// <c>state.waitingForARestart</c>, which is how the page finds out
        /// that the port it just changed is not the port that is listening.
        /// </remarks>
        private Task<HTTPResponse> PutOCPPServer(HTTPRequest Request)
        {

            if (Serving.StationPort is MessageServer stationPort)
                return PutMessageServer(Request, stationPort, StationsResource, [ "ocpp", "station" ]);

            if (!TryAuthorize(Request, Permission.Edit(StationsResource), true, out _, out var refused))
                return Task.FromResult(refused);

            return Task.FromResult(NotChanged(Request, HTTPStatusCode.BadRequest, $"This {Serving.NodeNoun} has no charging station server.", false));

        }

        #endregion

        #region (protected override) MessageServerJSONOf(Server)

        /// <summary>
        /// The station port as OCPP says it - see OCPPServingNode.OCPPServerConfigurationJSON -;
        /// any other message server as every node says it.
        /// </summary>
        protected override JObject MessageServerJSONOf(MessageServer Server)

            => ReferenceEquals(Server, Serving.StationPort)
                   ? Serving.OCPPServerConfigurationJSON()
                   : base.MessageServerJSONOf(Server);

        #endregion

    }

}
