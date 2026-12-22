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

namespace cloud.charging.open.protocols.OCPPv1_6.tests
{

    /// <summary>
    /// How long a WebSocket client of these tests waits for the answer to its
    /// opening handshake. Hermod's own deadline is 5 seconds: right for a node
    /// out there, too short for a test machine under load, where a busy box or
    /// a stalled CI runner let a loopback handshake take longer, and the client
    /// gave up with a 408 of its own making instead of the 101 the server sent.
    /// </summary>
    internal static class Handshakes
    {

        public static readonly TimeSpan Within = TimeSpan.FromSeconds(30);

    }

}
