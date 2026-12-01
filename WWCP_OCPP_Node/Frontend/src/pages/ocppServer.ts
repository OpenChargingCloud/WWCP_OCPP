import { extendMessageServerPage, messageServerPage } from '@node/connecting/pages/messageServer';
import type { Page } from '@node/router';
import { html, nothing, type TemplateResult } from '@node/view';

import type { OCPPServerConfiguration } from '../api/stationServer';


/**
 * The server the charging stations connect to, and which of them may: the page
 * of every message server of WWCP_Node - its WebSocket port, its ways in, OCPP's
 * security profiles, SSH, HTTP/3 and the log -, at "/configuration/ocpp-server",
 * which is where loginServer() of a node that serves charging stations points.
 *
 * Beside what every server has, OCPP says where the stations connect over SSH,
 * how many do, and how many have a key to.
 */
export const ocppServerPage: Page = messageServerPage;


extendMessageServerPage({
    cards: Server => Server.protocol === 'OCPP' ? [ stationsOverSSHCard(Server as OCPPServerConfiguration) ] : []
});


/** Where the charging stations connect over SSH, and how many do - while OCPP-over-SSH is switched on. */
function stationsOverSSHCard(Server: OCPPServerConfiguration): TemplateResult {

    const ssh = Server.ssh;

    if (!ssh.enabled)
        return html``;

    return html`
        <section class="card" id="ssh-stations-card">

            <h2><i class="fa-solid fa-charging-station"></i> Charging stations over SSH</h2>

            <dl class="kv">
                ${ssh.state.url === null ? nothing : html`
                    <dt>Stations connect to</dt>
                    <dd><code id="ssh-url">${ssh.state.url}</code>, subsystem <code>${ssh.subsystem}</code></dd>
                `}

                <dt>Connected over SSH</dt>
                <dd id="ssh-connections">${ssh.state.connections}</dd>

                <dt>Stations with an SSH key</dt>
                <dd id="ssh-stations-with-a-key">${ssh.state.stationsWithAKey}</dd>
            </dl>

        </section>
    `;

}
