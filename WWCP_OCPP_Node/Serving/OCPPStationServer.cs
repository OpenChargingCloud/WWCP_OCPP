/*
 * Copyright (c) 2014-2026 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of WWCP OCPP <https://github.com/OpenChargingCloud/WWCP_OCPP>
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

#region Usings

using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP.Node.Serving;
using cloud.charging.open.protocols.WWCP.Node.SecureShell;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The station port of a node that serves charging stations: a message
    /// server of OCPP with a networking node per version - the one of OCPP 2.1
    /// listens, and hands a WebSocket of OCPP 1.6 to the one of OCPP 1.6 -,
    /// and OCPP-over-SSH on the one subsystem it shares with commissioning.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What every server others connect to has - the logins, the accepted
    /// chains, the door, the TLS of the port, HTTP/3, DNS-SD, the daily look at
    /// the chains, changes while the node runs - is the <see cref="InboundServer"/>'s.
    /// What is OCPP's is said here: a charging station is let in without a
    /// connection written down, the subsystem is the one commissioning serves
    /// as well, a back end that connects is let in only where the kind reports
    /// to one, and what the log says is said of charging stations.
    /// </para>
    /// <para>
    /// OCPP connects by its own <see cref="OCPPServingNode"/>: nothing is told
    /// to the node of connecting (round 1 of Node-Connections-Concept.md).
    /// </para>
    /// </remarks>
    public sealed class OCPPStationServer : MessageServer
    {

        #region Properties

        /// <summary>
        /// The node whose station port this is.
        /// </summary>
        /// <remarks>
        /// Asked of the base's node rather than kept beside it: what is
        /// overridden here is called by the base's constructor already.
        /// </remarks>
        private OCPPServingNode Station
            => (OCPPServingNode) Node;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The station port of the given node: its logins and accepted chains
        /// read, a server per version attached to the node of that version, and
        /// nothing listening yet.
        /// </summary>
        /// <param name="Node">The node it is the station port of.</param>
        /// <param name="Protocol">OCPP, as the node speaks it.</param>
        /// <param name="Setup">The section, the listener "ocpp" and the words of the station port.</param>
        internal OCPPStationServer(OCPPServingNode        Node,
                                   MessageServerProtocol  Protocol,
                                   MessageServerSetup     Setup)

            : base(Node,
                   Protocol,
                   Setup)

        { }

        #endregion


        #region (internal) StartNow() / StopNow()

        /// <summary>
        /// Listen for the charging stations, where the section switches the
        /// port on - when the kind says, not with the node.
        /// </summary>
        internal Task StartNow()
            => Start();

        /// <summary>
        /// Listen no longer: whoever is in is let go of.
        /// </summary>
        internal Task StopNow()
            => Stop();

        #endregion


        #region (protected override) What OCPP says otherwise

        /// <inheritdoc/>
        protected override void Registered()
        {
            // OCPP connects by the node's own connecting, which the kind set.
        }

        /// <inheritdoc/>
        protected override String? LetInOthers(WebSocketServerConnection  Connection,
                                               String                     Login,
                                               String                     How,
                                               String                     Detail,
                                               X509Certificate2?          ByCertificate)

            => Station.LetInAsStation(Connection, Login, How, Detail, ByCertificate);

        /// <inheritdoc/>
        protected override String SSHSubsystemOfLogin(User_Id Login)
            => Station.SSHSubsystemOfStationLogin(Login);

        /// <inheritdoc/>
        protected override void CertificatesChecked()
            => Station.StationCertificatesChecked();

        /// <inheritdoc/>
        protected override String ServiceInstance
            => Station.StationPortInstance;

        /// <inheritdoc/>
        protected override IEnumerable<String> ServiceText()
            => Station.StationPortServiceText(Settings);

        /// <inheritdoc/>
        protected override String PortText
            => "the charging station port";

        /// <inheritdoc/>
        protected override void SayWhatItWillDo(IEnumerable<String> Speaking)
            => Station.SayWhatTheStationPortWillDo();

        /// <inheritdoc/>
        protected override void SayListening()
            => Station.SayTheStationsConnect();

        /// <inheritdoc/>
        protected override void SayServedOverSSH()
            => Station.SayTheStationsConnectOverSSH();

        /// <inheritdoc/>
        protected override void SayStopped()
            => Station.SayTheStationPortStopped();

        /// <inheritdoc/>
        protected override void SayUnencryptedByChoice()
            => Station.SayTheStationPortUnencryptedByChoice();

        /// <inheritdoc/>
        protected override void SayNoLongerServedOverSSH(String Why)
            => Station.SayOCPPOverSSHNoLongerServed(Why);

        /// <inheritdoc/>
        protected override void TakeHTTP3(Boolean Accept)
        {

            base.TakeHTTP3(Accept);

            // A back end whose one-time password is bound to its TLS session
            // signs in over HTTP/3 only: what is said of its connection follows.
            Station.FollowTheBackEnds();

        }

        #endregion

        #region (protected override) The subsystem it shares with commissioning

        /// <inheritdoc/>
        /// <remarks>
        /// Not the subsystem of these servers alone: the one handler of the
        /// node hands an account to commissioning and a WebSocket login to these
        /// - see OCPPServingNode.Commissioning.cs -, and is put on by the node.
        /// </remarks>
        protected override SSHSubsystem? SubsystemOverSSH()

            => SshServers.Any()
                   ? new SSHSubsystem(SshSubsystem, OCPPServingNode.OCPPOverSSHLabel, (context, cancellationToken) => ValueTask.CompletedTask)
                   : null;

        /// <inheritdoc/>
        protected override String? PutOnSSH(SSHSubsystem Subsystem)
            => Station.ServeTheOCPPSubsystem();

        /// <inheritdoc/>
        protected override void TakeOffSSH()
            => Station.ServeTheOCPPSubsystem();

        #endregion

        #region (protected override) The back ends that connect

        /// <inheritdoc/>
        /// <remarks>
        /// Only where the kind reports to a back end at all - and then said,
        /// how many of its connections the other end makes.
        /// </remarks>
        protected override void Listening()
        {

            if (!Station.LetsBackEndsConnectHere)
                return;

            base.Listening();

            Station.SayTheBackEndsThatConnect();

        }

        /// <inheritdoc/>
        protected override void ServedOverSSH()
        {
            if (Station.LetsBackEndsConnectHere)
                base.ServedOverSSH();
        }

        #endregion

    }

}
