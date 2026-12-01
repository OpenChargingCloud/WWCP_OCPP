import { request }  from '@node/api/client';
import { webSocketLoginsAPI } from '@node/connecting/api/webSocketLogins';
import type { MessageServer, MessageServerLogging, MessageServerSSH, MessageServerUpdate } from '@node/connecting/api/messageServer';


// What a node that serves the charging stations below it keeps for them, and
// how it is asked: its section "ocppServer", and - every WebSocket server's,
// see WWCP_Node's connecting/api/webSocketLogins - the chains a station's
// certificate may lead to and the charging stations that may sign in with
// their login groups, at "/configuration/ocpp-server". A local controller and
// a gateway keep them alike, and serve them by the same routes -
// OCPPServingHTTPAPI's - so the types and the calls are here, for the pages of
// both. A kind of node spreads the calls into its own api where it wants them
// there as well.
//
// What the station port presents is not here: it is the node's certificate
// store's - TLS server identities told the listener "ocpp", and their server
// keys - see "@node/api/client" and the Server identities page.

export type { AuthMethod, ClientAuthentication, ClientTrust, LoginGroup, LoginGroupUpdate, StationKeyPin, StationSSHKey,
              TOTPSettings, TOTPUpdate, TrustedChain, WebSocketLogin, WebSocketLogins } from '@node/connecting/api/webSocketLogins';
export { fingerprintInURL, inEnglish, textOf, type I18NString } from '@node/connecting/api/webSocketLogins';


/** What of the charging station server ends up in the event log: what of every message server does. */
export type OCPPServerLogging = MessageServerLogging;

/**
 * OCPP-over-SSH: the subsystem the stations ask for on this node's SSH server -
 * and, beside what every message server says of it, where the stations connect,
 * how many are connected over SSH, and how many have a key.
 */
export interface OCPPServerSSH extends MessageServerSSH {
    state: MessageServerSSH['state'] & {
        url:               string | null;
        connections:       number;
        stationsWithAKey:  number;
    };
}

/**
 * The server the charging stations below this node connect to: a message server
 * of the node - see WWCP_Node's connecting/api/messageServer -, and what OCPP
 * says of OCPP-over-SSH beside.
 */
export interface OCPPServerConfiguration extends MessageServer {
    ssh:  OCPPServerSSH;
}

/** What a PUT to the charging station server may carry; everything is optional. */
export type OCPPServerUpdate = MessageServerUpdate;


/** How the station server of a node is asked: what a node that serves those below it has. */
export const stationServerAPI = {

    ocppServer: {

        get:   ()                          => request<OCPPServerConfiguration>('GET', '/configuration/ocpp-server'),
        /** Only the fields given are changed; the answer is the whole thing as it now stands. */
        save:  (update: OCPPServerUpdate)  => request<OCPPServerConfiguration>('PUT', '/configuration/ocpp-server', update),

        trust:   webSocketLoginsAPI.trust,
        logins:  webSocketLoginsAPI.logins,
        groups:  webSocketLoginsAPI.groups

    }

};
