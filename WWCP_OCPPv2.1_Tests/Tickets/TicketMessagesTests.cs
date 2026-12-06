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

using NUnit.Framework;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.SSH;
using org.GraphDefined.Vanaheimr.Hermod.SSH.Client;
using org.GraphDefined.Vanaheimr.Hermod.SSH.Server;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPP.SSH;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.tests.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.Tickets
{

    /// <summary>
    /// The messages of the white paper "Charging Tickets" (section 10) for a station that checks
    /// charging tickets offline: SetTicketIssuers and SetTicketStatus from a CSMS to a charging
    /// station - as JSON, and over a connection.
    /// </summary>
    [TestFixture]
    public class TicketMessagesTests : ACSMSTests
    {

        #region Data

        private const String EMSP       = "DE*GDF";
        private const String KeyId      = "3f1e2d4c5b6a79881726354453627180f9e8d7c6b5a4938271605f4e3d2c1b0a";
        private const String PEM        = "-----BEGIN CERTIFICATE-----\nMIIBszCCAVmgAwIBAgIUGD\n-----END CERTIFICATE-----";

        // Bytes as a COSE_Sign begins (tag 98), with a zero and an 0xFF among them.
        private static readonly Byte[]    Status     = [ 0xD8, 0x62, 0x84, 0x40, 0xA0, 0x00, 0xFF, 0x58, 0x20, 0x01 ];

        private readonly ISshHostKey      hostKey     = SshHostKey.GenerateEd25519();
        private readonly ISshHostKey      stationKey  = SshHostKey.GenerateEd25519();

        private OCPPSshServer?            sshServer;
        private SshServer?                listener;
        private TestChargingStationNode?  station;

        #endregion

        #region SetupOnce() / StopTheSSHServer() / StopTheStation()

        [OneTimeSetUp]
        public override async Task SetupOnce()
        {

            await base.SetupOnce();

            sshServer  = testCSMS1!.AttachOCPPSshSubsystem();

            listener   = new SshServer(new SshServerOptions {
                             HostKeys       = [ hostKey ],
                             Authenticator  = SshUserAuthenticator.ForAuthorizedKeys(stationKey.PublicKeyBlob),
                             Subsystems     = (session, name, ct) => ValueTask.FromResult(name == OCPPSshServer.OCPPSubsystem ? sshServer.Handler : null)
                         });

            await listener.StartAsync(new IPSocket(IPv4Address.Localhost, IPPort.Auto), CancellationToken.None);

        }

        [OneTimeTearDown]
        public async Task StopTheSSHServer()
        {
            if (listener is not null)
                await listener.DisposeAsync();
        }

        [TearDown]
        public async Task StopTheStation()
        {

            if (station is not null)
                await station.Stop();

            station = null;

        }

        #endregion

        #region (private) Helpers

        private async Task<TestChargingStationNode> ConnectedStation(String Id)
        {

            station = new TestChargingStationNode(
                          Id:                     NetworkingNode_Id.Parse(Id),
                          VendorName:             "GraphDefined OEM #1",
                          Model:                  "VCP.1",
                          DisableSendHeartbeats:  true,
                          HTTPAPI_Disabled:       true,
                          WebAPI_Disabled:        true,
                          DNSClient:              testCSMS1!.DNSClient
                      );

            var result = await station.ConnectOCPPClient(URL.Parse($"ssh://{Id}@127.0.0.1:{listener!.LocalEndPoint.Port}"),
                                                         Ssh: new SSHClientOptions {
                                                                  Username          = User_Id.Parse(Id),
                                                                  VerifyHostKey     = blob => blob.AsSpan().SequenceEqual(hostKey.PublicKeyBlob),
                                                                  Credentials       = [ stationKey ],
                                                                  RequireStrictKex  = true
                                                              });

            Assert.That(result.IsConnected, Is.True, result.ToString());

            var until = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(10);
            // On the books of the SSH server first, and routed to by the CSMS only after that.
            while (!sshServer!.ConnectedNetworkingNodeIds.Contains(station.Id)                  ||
                   !testCSMS1!.Routing.LookupNetworkingNode(station.Id, out var route) ||
                   !ReferenceEquals(route?.Server, sshServer))
            {
                if (DateTimeOffset.UtcNow > until)
                    Assert.Fail($"Registering '{Id}' did not happen within 10 s.");
                await Task.Delay(10);
            }

            return station;

        }

        private static TicketIssuer[] Issuers()
            => [
                   new TicketIssuer("ML-DSA-44-Ed25519", KeyId, PEM),
                   new TicketIssuer("ES256",             "0a1b2c3d4e5f60718293a4b5c6d7e8f90a1b2c3d4e5f60718293a4b5c6d7e8f9", PEM)
               ];

        private static readonly NetworkPath  Path         = NetworkPath.From(NetworkingNode_Id.Parse("csms"));
        private static readonly Request_Id   RequestId    = Request_Id.Parse("1");

        #endregion


        #region TheRequestsAndResponsesGoThroughJSONUnchanged()

        /// <summary>
        /// Both requests and their responses, written as JSON and read again, are what they were; the
        /// status list is Base64; no issuers at all are written as an empty list, and read as one; a
        /// request without what it must have is refused.
        /// </summary>
        [Test]
        public void TheRequestsAndResponsesGoThroughJSONUnchanged()
        {

            var to                = SourceRouting.To(NetworkingNode_Id.Parse("cs001"));

            var setTicketIssuers  = new SetTicketIssuersRequest(to, EMSP, Issuers());
            var noLonger          = new SetTicketIssuersRequest(to, EMSP, []);
            var setTicketStatus   = new SetTicketStatusRequest (to, EMSP, Status);

            Assert.Multiple(() => {

                Assert.That(SetTicketIssuersRequest.Parse(setTicketIssuers.ToJSON(), RequestId, to, Path).ToJSON().ToString(), Is.EqualTo(setTicketIssuers.ToJSON().ToString()));
                Assert.That(SetTicketIssuersRequest.Parse(noLonger.        ToJSON(), RequestId, to, Path).ToJSON().ToString(), Is.EqualTo(noLonger.ToJSON().ToString()));
                Assert.That(SetTicketStatusRequest. Parse(setTicketStatus. ToJSON(), RequestId, to, Path).ToJSON().ToString(), Is.EqualTo(setTicketStatus.ToJSON().ToString()));

                Assert.That(SetTicketIssuersRequest.Parse(setTicketIssuers.ToJSON(), RequestId, to, Path).Issuers, Is.EqualTo(Issuers()));
                Assert.That(SetTicketStatusRequest. Parse(setTicketStatus. ToJSON(), RequestId, to, Path).Status,  Is.EqualTo(Status));

                Assert.That(noLonger.ToJSON().ToString(Newtonsoft.Json.Formatting.None),
                            Is.EqualTo("""{"emsp":"DE*GDF","issuers":[]}"""));

                Assert.That(setTicketIssuers.ToJSON()["issuers"]![0]!.ToString(Newtonsoft.Json.Formatting.None),
                            Is.EqualTo(new JObject(new JProperty("algorithm", "ML-DSA-44-Ed25519"),
                                                   new JProperty("kid",       KeyId),
                                                   new JProperty("pem",       PEM)).ToString(Newtonsoft.Json.Formatting.None)));

                Assert.That(setTicketStatus.ToJSON().ToString(Newtonsoft.Json.Formatting.None),
                            Is.EqualTo($$"""{"emsp":"DE*GDF","status":"{{Convert.ToBase64String(Status)}}"}"""));

                Assert.That(SetTicketIssuersRequest.TryParse(JObject.Parse("""{ "emsp": "DE*GDF" }"""),
                                                             RequestId, to, Path, out _, out var noIssuers), Is.False);
                Assert.That(noIssuers, Does.Contain("issuers"));

                Assert.That(SetTicketIssuersRequest.TryParse(JObject.Parse("""{ "issuers": [] }"""),
                                                             RequestId, to, Path, out _, out var noEMSP), Is.False);
                Assert.That(noEMSP, Does.Contain("e-mobility provider"));

                Assert.That(SetTicketIssuersRequest.TryParse(JObject.Parse("""{ "emsp": "DE*GDF", "issuers": [ { "algorithm": "ES256", "kid": "00" } ] }"""),
                                                             RequestId, to, Path, out _, out var noPEM), Is.False);
                Assert.That(noPEM, Is.Not.Null);

                Assert.That(SetTicketStatusRequest.TryParse(JObject.Parse("""{ "emsp": "DE*GDF" }"""),
                                                            RequestId, to, Path, out _, out var noStatus), Is.False);
                Assert.That(noStatus, Does.Contain("status"));

                Assert.That(SetTicketStatusRequest.TryParse(JObject.Parse("""{ "emsp": "DE*GDF", "status": "not Base64!" }"""),
                                                            RequestId, to, Path, out _, out var notBase64), Is.False);
                Assert.That(notBase64, Does.Contain("status"));

            });

            var accepted  = new SetTicketIssuersResponse(setTicketIssuers, GenericStatus.Accepted);
            var refused   = new SetTicketStatusResponse (setTicketStatus,  GenericStatus.Rejected, new StatusInfo("UnknownIssuer", "No issuer of DE*GDF signed this list."));

            Assert.Multiple(() => {

                Assert.That(SetTicketIssuersResponse.Parse(setTicketIssuers, accepted.ToJSON(), to, Path).ToJSON().ToString(), Is.EqualTo(accepted.ToJSON().ToString()));
                Assert.That(SetTicketStatusResponse. Parse(setTicketStatus,  refused. ToJSON(), to, Path).ToJSON().ToString(), Is.EqualTo(refused. ToJSON().ToString()));
                Assert.That(SetTicketStatusResponse. Parse(setTicketStatus,  refused. ToJSON(), to, Path).StatusInfo?.ReasonCode, Is.EqualTo("UnknownIssuer"));

            });

        }

        #endregion

        #region ACSMSGivesAStationTheIssuersAndTheStatusOfAnEMSP()

        /// <summary>
        /// SetTicketIssuers and SetTicketStatus from a CSMS to a charging station: the station is asked
        /// with the issuers and with the status list byte for byte, and its answers come back.
        /// </summary>
        [Test]
        public async Task ACSMSGivesAStationTheIssuersAndTheStatusOfAnEMSP()
        {

            var chargingStation  = await ConnectedStation("GD-TICKET-001");

            SetTicketIssuersRequest?  issuersAsked  = null;
            SetTicketStatusRequest?   statusAsked   = null;

            chargingStation.OCPP.IN.OnSetTicketIssuers += (timestamp, sender, connection, request, ct) => {
                issuersAsked = request;
                return Task.FromResult(new SetTicketIssuersResponse(request, GenericStatus.Accepted));
            };

            chargingStation.OCPP.IN.OnSetTicketStatus  += (timestamp, sender, connection, request, ct) => {
                statusAsked = request;
                return Task.FromResult(new SetTicketStatusResponse(request, GenericStatus.Rejected, new StatusInfo("UnknownIssuer")));
            };

            var to          = SourceRouting.To(chargingStation.Id);
            var issuersSet  = await testCSMS1!.OCPP.OUT.SetTicketIssuers(new SetTicketIssuersRequest(to, EMSP, Issuers()));
            var statusSet   = await testCSMS1.  OCPP.OUT.SetTicketStatus (new SetTicketStatusRequest (to, EMSP, Status));

            Assert.Multiple(() => {
                Assert.That(issuersSet.Result.ResultCode,     Is.EqualTo(ResultCode.OK), issuersSet.Result.ToString());
                Assert.That(issuersSet.Status,                Is.EqualTo(GenericStatus.Accepted));
                Assert.That(issuersAsked?.EMSP,               Is.EqualTo(EMSP));
                Assert.That(issuersAsked?.Issuers,            Is.EqualTo(Issuers()));
                Assert.That(statusSet.Result.ResultCode,      Is.EqualTo(ResultCode.OK), statusSet.Result.ToString());
                Assert.That(statusSet.Status,                 Is.EqualTo(GenericStatus.Rejected));
                Assert.That(statusSet.StatusInfo?.ReasonCode, Is.EqualTo("UnknownIssuer"));
                Assert.That(statusAsked?.EMSP,                Is.EqualTo(EMSP));
                Assert.That(statusAsked?.Status,              Is.EqualTo(Status));
            });

        }

        #endregion

    }

}
