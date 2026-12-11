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

using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;

using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Configuration;
using cloud.charging.open.protocols.WWCP.Node.TestKit;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.TestKit
{

    /// <summary>
    /// QueryModbus of the white paper "QueryModbus" (SecureModbus/QueryModbus.md),
    /// as the bridge turns it into OCPP: the node is asked through
    /// IModbusQueryNode, and what it says comes back as Accepted with what the
    /// meter said, or as Rejected with the reason code where nothing was sent.
    /// </summary>
    /// <remarks>
    /// The meter is a fake: a node of the kind under test is only asked whether
    /// its OCPP nodes are given the bridge, and how it answers without meters;
    /// what the bridge makes of an answer is asked of a bridge over a node that
    /// answers what the test says - in OCPP 2.1 and in OCPP 1.6. Whether a
    /// kind of node asks its meters right is the kind's own tests' to say.
    /// </remarks>
    public abstract class QueryModbusTests : ABridgeTests
    {

        #region Data

        private String              directory      = "";
        private String              fakeDirectory  = "";
        private IBridgedNode?       station;
        private MeterQueryingNode?  fake;
        private DeviceModelBridge?  fakeBridge;

        #endregion

        #region SetUp / TearDown

        [SetUp]
        public void AStationAndANodeWithAFakeMeter()
        {

            directory      = TestNodes.TemporaryDirectory("query-modbus");
            station        = Nodes.New(directory, TestNodes.Offline);

            fakeDirectory  = TestNodes.TemporaryDirectory("query-modbus-fake");
            fake           = MeterQueryingNode.Made(fakeDirectory);
            fakeBridge     = new DeviceModelBridge(fake,
                                                   () => [],
                                                   ConnectsOCPP2_1: () => false,
                                                   ConnectsOCPP1_6: () => false);

        }

        [TearDown]
        public async Task TakeItAwayAgain()
        {

            if (station is not null)
                await station.DisposeAsync();

            if (fake is not null)
                await fake.DisposeAsync();

            station     = null;
            fake        = null;
            fakeBridge  = null;

            TestNodes.Remove(directory);
            TestNodes.Remove(fakeDirectory);

        }

        #endregion

        #region (class)  MeterQueryingNode

        /// <summary>
        /// A node that reads a meter, and answers every QueryModbus with what
        /// the test says - and remembers what it was asked.
        /// </summary>
        public sealed class MeterQueryingNode(String       AccountsPath,
                                              String       ConfigFile,
                                              String       CertificatesPath) : WWCPNode(HTTPPort:          TestPorts.Free(),
                                                                                         AccountsPath:      AccountsPath,
                                                                                         ConfigFile:        new WWCPConfigFile(ConfigFile),
                                                                                         DNSClient:         new DNSClient([
                                                                                                                new DNSServerConfig(IPv4Address.Parse("192.0.2.53"), IPPort.DNS)
                                                                                                            ]),
                                                                                         CertificatesPath:  CertificatesPath,
                                                                                         LogToConsole:      false,
                                                                                         BridgeDebugLog:    false),
                                                                                IModbusQueryNode
        {

            /// <summary>
            /// What the node answers; Accepted with nothing by default.
            /// </summary>
            public Func<ModbusQuery, ModbusQueryResult>  Answer    { get; set; } = query => new ModbusQueryResult(null);

            /// <summary>
            /// What the node was asked.
            /// </summary>
            public List<ModbusQuery>                     Asked     { get; } = [];

            public Task<ModbusQueryResult> QueryModbusAsync(ModbusQuery        Query,
                                                            CancellationToken  CancellationToken   = default)
            {
                lock (Asked)
                    Asked.Add(Query);
                return Task.FromResult(Answer(Query));
            }

            /// <summary>
            /// Such a node, with its files in the given directory.
            /// </summary>
            public static MeterQueryingNode Made(String Directory)
            {

                System.IO.Directory.CreateDirectory(Directory);

                var configFile = Path.Combine(Directory, WWCPConfigFile.DefaultFileName);
                File.WriteAllText(configFile, TestNodes.Offline.ToString());

                return new MeterQueryingNode(Path.Combine(Directory, "accounts"),
                                             configFile,
                                             Path.Combine(Directory, "certificates"));

            }

        }

        #endregion

        #region (helper) Ask  (Bridge, EVSE, Function, Address, Count = null, Values = null, ...)

        private static Task<OCPPv2_1.CS.QueryModbusResponse> Ask(DeviceModelBridge     Bridge,
                                                                  UInt32                EVSE,
                                                                  Int64                 Function,
                                                                  Int64                 Address,
                                                                  Int64?                Count          = null,
                                                                  IEnumerable<Int64>?   Values         = null,
                                                                  Int64?                Unit           = null,
                                                                  String?               Identity       = null,
                                                                  String?               Credentials    = null,
                                                                  Boolean?              NewConnection  = null,
                                                                  TimeSpan?             Timeout        = null)

            => Bridge.QueryModbus(
                   new OCPPv2_1.CSMS.QueryModbusRequest(
                       SourceRouting.To(NetworkingNode_Id.Parse("cs1")),
                       EVSE,
                       Function,
                       Address,
                       Count,
                       Values,
                       Unit,
                       Identity,
                       Credentials,
                       NewConnection,
                       Timeout,
                       NetworkPath: NetworkPath.From(NetworkingNode_Id.Parse("CSMS1"))
                   )
               );

        #endregion

        #region (helper) Ask16(Bridge, EVSE, Function, Address, Count = null, Values = null, ...)

        private static Task<OCPPv1_6.CP.QueryModbusResponse> Ask16(DeviceModelBridge     Bridge,
                                                                    UInt32                EVSE,
                                                                    Int64                 Function,
                                                                    Int64                 Address,
                                                                    Int64?                Count          = null,
                                                                    IEnumerable<Int64>?   Values         = null,
                                                                    String?               Credentials    = null)

            => Bridge.QueryModbus(
                   new OCPPv1_6.CS.QueryModbusRequest(
                       SourceRouting.To(NetworkingNode_Id.Parse("cp1")),
                       EVSE,
                       Function,
                       Address,
                       Count,
                       Values,
                       Credentials:  Credentials,
                       NetworkPath:  NetworkPath.From(NetworkingNode_Id.Parse("CentralSystem1"))
                   )
               );

        #endregion

        #region (helper) Answered

        /// <summary>
        /// What a meter answers to a read of the SunSpec marker, over Modbus/TLS.
        /// </summary>
        private static ModbusQueryResult Answered(ModbusQuery Query)

            => new (null,
                    EVSE:         Query.EVSE,
                    Unit:         1,
                    Function:     3,
                    Address:      40000,
                    Count:        2,
                    Transport:    "mbaps",
                    URL:          "mbaps://10.0.0.5:802",
                    Connection:   "New",
                    Outcome:      "Answered",
                    Registers:    [ 21365, 28243 ],
                    RequestPDU:   "039C400002",
                    ResponsePDU:  "030453756E53",
                    SignedInAs:   new ModbusQueryClient("Configured", "Certificate", Identity: "3f2a9c1d0b7e6a55", Role: "ReadOnlySunSpec", Fingerprint: "7A1C",
                                                        NotAfter: new DateTimeOffset(2028, 3, 31, 23, 59, 59, TimeSpan.Zero)),
                    Meter:        new ModbusQueryMeter(true, "Accepted", "41C7", "9D2E", TLSVersion: "TLSv1.3", CipherSuite: "TLS_AES_128_GCM_SHA256"),
                    Runtime:      TimeSpan.FromMilliseconds(61.83));

        #endregion


        #region TheStationAnswersQueryModbusThroughTheBridge()

        /// <summary>
        /// The OCPP nodes of the station are given the bridge to answer
        /// QueryModbus with, and not left to say they read no meter.
        /// </summary>
        [Test]
        public void TheStationAnswersQueryModbusThroughTheBridge()
        {

            Assert.Multiple(() => {
                Assert.That(station!.OCPPv2_1Node,                                                     Is.InstanceOf<OCPPv2_1.IQueryModbusNode>());
                Assert.That(((OCPPv2_1.IQueryModbusNode) station.OCPPv2_1Node).QueryModbusProcessor,  Is.Not.Null);
                Assert.That(station.OCPPv1_6Node,                                                      Is.InstanceOf<OCPPv1_6.IQueryModbusNode>());
                Assert.That(((OCPPv1_6.IQueryModbusNode) station.OCPPv1_6Node).QueryModbusProcessor,  Is.Not.Null);
            });

        }

        #endregion

        #region ANodeThatReadsNoMeterSaysSo()

        /// <summary>
        /// A node where no meter may be read - none configured, and no EVSE a
        /// meter could be read at - answers Rejected with NoMeter, in both
        /// versions, and names the EVSE. A kind of node that has a place for a
        /// meter is not asked this.
        /// </summary>
        [Test]
        public async Task ANodeThatReadsNoMeterSaysSo()
        {

            var bridge = station!.Node.MeterSlots().Count > 0
                             ? null
                             : station.Bridge;

            if (bridge is null)
                Assert.Ignore($"This kind of node, {station.Node.Kind.Name}, has a place for a meter.");

            var response    = await Ask  (bridge!, 2, 3, 40000, 2);
            var response16  = await Ask16(bridge!, 2, 3, 40000, 2);

            Assert.Multiple(() => {

                Assert.That(response.Status,                    Is.EqualTo(OCPPv2_1.GenericStatus.Rejected));
                Assert.That(response.StatusInfo?.ReasonCode,    Is.EqualTo(ModbusQueryRefusals.NoMeter));
                Assert.That(response.Error,                     Does.Contain("reads no meter"));
                Assert.That(response.EVSE,                      Is.EqualTo(2));
                Assert.That(response.Outcome,                   Is.Null);

                Assert.That(response16.Status,                  Is.EqualTo(OCPPv1_6.GenericStatus.Rejected));
                Assert.That(response16.ReasonCode,              Is.EqualTo(ModbusQueryRefusals.NoMeter));
                Assert.That(response16.Error,                   Does.Contain("reads no meter"));
                Assert.That(response16.EVSE,                    Is.EqualTo(2));

            });

        }

        #endregion

        #region WhatTheMeterSaidIsAccepted()

        /// <summary>
        /// What the node says came back is Accepted, with every property of the
        /// answer - registers, PDUs, whom the meter was shown, what was made of
        /// the meter - and the runtime in whole milliseconds.
        /// </summary>
        [Test]
        public async Task WhatTheMeterSaidIsAccepted()
        {

            fake!.Answer = Answered;

            var response = await Ask(fakeBridge!, 1, 3, 40000, 2);

            Assert.Multiple(() => {

                Assert.That(response.Status,          Is.EqualTo(OCPPv2_1.GenericStatus.Accepted));
                Assert.That(response.StatusInfo,      Is.Null);
                Assert.That(response.EVSE,            Is.EqualTo(1));
                Assert.That(response.Unit,            Is.EqualTo(1));
                Assert.That(response.Function,        Is.EqualTo(3));
                Assert.That(response.Address,         Is.EqualTo(40000));
                Assert.That(response.Count,           Is.EqualTo(2));
                Assert.That(response.Transport,       Is.EqualTo("mbaps"));
                Assert.That(response.URL,             Is.EqualTo("mbaps://10.0.0.5:802"));
                Assert.That(response.Connection,      Is.EqualTo("New"));
                Assert.That(response.Outcome,         Is.EqualTo("Answered"));
                Assert.That(response.Registers,       Is.EqualTo(new UInt16[] { 21365, 28243 }));
                Assert.That(response.RequestPDU,      Is.EqualTo("039C400002"));
                Assert.That(response.ResponsePDU,     Is.EqualTo("030453756E53"));
                Assert.That(response.SignedInAs,      Is.EqualTo(new OCPPv2_1.ModbusClient("Configured", "Certificate", Identity: "3f2a9c1d0b7e6a55", Role: "ReadOnlySunSpec", Fingerprint: "7A1C",
                                                                                           NotAfter: new DateTimeOffset(2028, 3, 31, 23, 59, 59, TimeSpan.Zero))));
                Assert.That(response.Meter,           Is.EqualTo(new OCPPv2_1.ModbusMeterAuthentication(true, "Accepted", "41C7", "9D2E", TLSVersion: "TLSv1.3", CipherSuite: "TLS_AES_128_GCM_SHA256")));
                Assert.That(response.QueryRuntime,    Is.EqualTo(TimeSpan.FromMilliseconds(61)));
                Assert.That(response.Error,           Is.Null);

                Assert.That(response.ToJSON()["runtime"]?.Type,     Is.EqualTo(Newtonsoft.Json.Linq.JTokenType.Integer));
                Assert.That(response.ToJSON()["runtime"]?.ToString(), Is.EqualTo("61"));

            });

        }

        #endregion

        #region WhatTheMeterSaidIsAcceptedIn16()

        /// <summary>
        /// The same in OCPP 1.6: the EVSE as "evse", and no reason code.
        /// </summary>
        [Test]
        public async Task WhatTheMeterSaidIsAcceptedIn16()
        {

            fake!.Answer = Answered;

            var response = await Ask16(fakeBridge!, 1, 3, 40000, 2);

            Assert.Multiple(() => {

                Assert.That(response.Status,          Is.EqualTo(OCPPv1_6.GenericStatus.Accepted));
                Assert.That(response.ReasonCode,      Is.Null);
                Assert.That(response.EVSE,            Is.EqualTo(1));
                Assert.That(response.Outcome,         Is.EqualTo("Answered"));
                Assert.That(response.Registers,       Is.EqualTo(new UInt16[] { 21365, 28243 }));
                Assert.That(response.SignedInAs?.Identity,  Is.EqualTo("3f2a9c1d0b7e6a55"));
                Assert.That(response.Meter?.Status,   Is.EqualTo("Accepted"));
                Assert.That(response.QueryRuntime,    Is.EqualTo(TimeSpan.FromMilliseconds(61)));

                Assert.That(response.ToJSON()["evse"]?.ToString(),     Is.EqualTo("1"));
                Assert.That(response.ToJSON()["evseId"],               Is.Null);
                Assert.That(response.ToJSON()["runtime"]?.ToString(),  Is.EqualTo("61"));

            });

        }

        #endregion

        #region WhatWasAskedReachesTheNode()

        /// <summary>
        /// Every property of the request reaches the node as it was sent - the
        /// Modbus numbers unchecked, which the node checks - with the way of
        /// signing in read from its text and whoever sent it as "ocpp:" and the
        /// start of its network path.
        /// </summary>
        [Test]
        public async Task WhatWasAskedReachesTheNode()
        {

            await Ask  (fakeBridge!, 3, 16, 40094, Values: [ 1, 2 ], Unit: 7, Identity: "3f2a9c1d0b7e6a55", NewConnection: true, Timeout: TimeSpan.FromSeconds(10));
            await Ask  (fakeBridge!, 1, 3,  40000, 2, Credentials: "Ephemeral");
            await Ask  (fakeBridge!, 1, 3,  40000, 2, Credentials: "None");
            await Ask  (fakeBridge!, 1, 3,  40000, 2, Credentials: "Configured");
            await Ask16(fakeBridge!, 1, 4,  30000, 2, Credentials: "Ephemeral");

            Assert.That(fake!.Asked, Has.Count.EqualTo(5));

            var write = fake.Asked[0];

            Assert.Multiple(() => {

                Assert.That(write.EVSE,                 Is.EqualTo(3));
                Assert.That(write.Function,             Is.EqualTo(16));
                Assert.That(write.Address,              Is.EqualTo(40094));
                Assert.That(write.Count,                Is.Null);
                Assert.That(write.Values,               Is.EqualTo(new Int64[] { 1, 2 }));
                Assert.That(write.Unit,                 Is.EqualTo(7));
                Assert.That(write.Identity,             Is.EqualTo("3f2a9c1d0b7e6a55"));
                Assert.That(write.Credentials,          Is.Null);
                Assert.That(write.NewConnection,        Is.True);
                Assert.That(write.Timeout,              Is.EqualTo(TimeSpan.FromSeconds(10)));
                Assert.That(write.AskedBy,              Is.EqualTo(ChangeOrigin.OCPP("CSMS1")));

                Assert.That(fake.Asked[1].Credentials,  Is.EqualTo(ModbusQueryCredentials.Ephemeral));
                Assert.That(fake.Asked[1].Values,       Is.Null);
                Assert.That(fake.Asked[1].NewConnection, Is.False);
                Assert.That(fake.Asked[2].Credentials,  Is.EqualTo(ModbusQueryCredentials.None));
                Assert.That(fake.Asked[3].Credentials,  Is.EqualTo(ModbusQueryCredentials.Configured));

                Assert.That(fake.Asked[4].Function,     Is.EqualTo(4));
                Assert.That(fake.Asked[4].Credentials,  Is.EqualTo(ModbusQueryCredentials.Ephemeral));
                Assert.That(fake.Asked[4].AskedBy,      Is.EqualTo(ChangeOrigin.OCPP("CentralSystem1")));

            });

        }

        #endregion

        #region AMeterNamedByItsIdReachesTheNode()

        /// <summary>
        /// A meter named by its id instead of the meter of an EVSE (white paper
        /// "Secure Modbus", section 9.7.3) reaches the node as named, in both
        /// versions, with no EVSE.
        /// </summary>
        [Test]
        public async Task AMeterNamedByItsIdReachesTheNode()
        {

            await fakeBridge!.QueryModbus(new OCPPv2_1.CSMS.QueryModbusRequest(SourceRouting.To(NetworkingNode_Id.Parse("cs1")),
                                                                                null, 3, 40000, 2,
                                                                                Meter:        "grid-1",
                                                                                NetworkPath:  NetworkPath.From(NetworkingNode_Id.Parse("CSMS1"))));

            await fakeBridge!.QueryModbus(new OCPPv1_6.CS.QueryModbusRequest(SourceRouting.To(NetworkingNode_Id.Parse("cp1")),
                                                                              null, 3, 40000, 2,
                                                                              Meter:        "pool.a",
                                                                              NetworkPath:  NetworkPath.From(NetworkingNode_Id.Parse("CentralSystem1"))));

            Assert.That(fake!.Asked, Has.Count.EqualTo(2));

            Assert.Multiple(() => {
                Assert.That(fake.Asked[0].Meter,  Is.EqualTo("grid-1"));
                Assert.That(fake.Asked[0].EVSE,   Is.Null);
                Assert.That(fake.Asked[1].Meter,  Is.EqualTo("pool.a"));
                Assert.That(fake.Asked[1].EVSE,   Is.Null);
            });

        }

        #endregion

        #region AWayOfSigningInNobodyKnowsIsRefused()

        /// <summary>
        /// A way of signing in that is none of Configured, Ephemeral and None is
        /// Rejected with InvalidRequest, and the node is not asked.
        /// </summary>
        [Test]
        public async Task AWayOfSigningInNobodyKnowsIsRefused()
        {

            var response    = await Ask  (fakeBridge!, 1, 3, 40000, 2, Credentials: "Named");
            var response16  = await Ask16(fakeBridge!, 1, 3, 40000, 2, Credentials: "ephemeral");

            Assert.Multiple(() => {
                Assert.That(response.Status,                  Is.EqualTo(OCPPv2_1.GenericStatus.Rejected));
                Assert.That(response.StatusInfo?.ReasonCode,  Is.EqualTo(ModbusQueryRefusals.InvalidRequest));
                Assert.That(response.Error,                   Does.Contain("Named"));
                Assert.That(response16.Status,                Is.EqualTo(OCPPv1_6.GenericStatus.Rejected));
                Assert.That(response16.ReasonCode,            Is.EqualTo(ModbusQueryRefusals.InvalidRequest));
                Assert.That(fake!.Asked,                      Is.Empty);
            });

        }

        #endregion

        #region WhereNothingWasSentTheReasonCodeSaysWhy()

        /// <summary>
        /// What the node refuses is Rejected with its reason code - in OCPP 2.1
        /// in statusInfo, with the reason in words as additionalInfo and as
        /// error, in OCPP 1.6 as reasonCode - and nothing of an answer.
        /// </summary>
        [TestCase(ModbusQueryRefusals.UnknownEVSE)]
        [TestCase(ModbusQueryRefusals.UnsupportedFunction)]
        [TestCase(ModbusQueryRefusals.InvalidRequest)]
        [TestCase(ModbusQueryRefusals.UnknownIdentity)]
        [TestCase(ModbusQueryRefusals.WriteRoleRequired)]
        [TestCase(ModbusQueryRefusals.Busy)]
        public async Task WhereNothingWasSentTheReasonCodeSaysWhy(String ReasonCode)
        {

            fake!.Answer = query => ModbusQueryResult.Rejected(ReasonCode, $"Refused: {ReasonCode}.", query.EVSE);

            var response    = await Ask  (fakeBridge!, 4, 6, 40094, Values: [ 1 ]);
            var response16  = await Ask16(fakeBridge!, 4, 6, 40094, Values: [ 1 ]);

            Assert.Multiple(() => {

                Assert.That(response.Status,                       Is.EqualTo(OCPPv2_1.GenericStatus.Rejected));
                Assert.That(response.StatusInfo?.ReasonCode,       Is.EqualTo(ReasonCode));
                Assert.That(response.StatusInfo?.AdditionalInfo,   Is.EqualTo($"Refused: {ReasonCode}."));
                Assert.That(response.Error,                        Is.EqualTo($"Refused: {ReasonCode}."));
                Assert.That(response.EVSE,                         Is.EqualTo(4));
                Assert.That(response.Outcome,                      Is.Null);
                Assert.That(response.Registers,                    Is.Empty);

                Assert.That(response16.Status,                     Is.EqualTo(OCPPv1_6.GenericStatus.Rejected));
                Assert.That(response16.ReasonCode,                 Is.EqualTo(ReasonCode));
                Assert.That(response16.Error,                      Is.EqualTo($"Refused: {ReasonCode}."));
                Assert.That(response16.EVSE,                       Is.EqualTo(4));

            });

        }

        #endregion

        #region AModbusExceptionIsAnAnswer()

        /// <summary>
        /// A meter that refuses a write with a Modbus exception answered: the
        /// response is Accepted, with the exception code and its name.
        /// </summary>
        [Test]
        public async Task AModbusExceptionIsAnAnswer()
        {

            fake!.Answer = query => new ModbusQueryResult(null,
                                                          EVSE:           query.EVSE,
                                                          Function:       6,
                                                          Address:        40094,
                                                          Count:          1,
                                                          Transport:      "mbaps",
                                                          Connection:     "New",
                                                          Outcome:        "Exception",
                                                          ExceptionCode:  1,
                                                          Exception:      "IllegalFunction",
                                                          RequestPDU:     "069C9E0001",
                                                          ResponsePDU:    "8601",
                                                          SignedInAs:     new ModbusQueryClient("Named", "Certificate", Identity: "3f2a9c1d0b7e6a55", Role: "ReadOnlySunSpec"),
                                                          Runtime:        TimeSpan.FromMilliseconds(48));

            var response    = await Ask  (fakeBridge!, 1, 6, 40094, Values: [ 1 ], Identity: "3f2a9c1d0b7e6a55");
            var response16  = await Ask16(fakeBridge!, 1, 6, 40094, Values: [ 1 ]);

            Assert.Multiple(() => {

                Assert.That(response.Status,                Is.EqualTo(OCPPv2_1.GenericStatus.Accepted));
                Assert.That(response.Outcome,               Is.EqualTo("Exception"));
                Assert.That(response.ExceptionCode,         Is.EqualTo(1));
                Assert.That(response.ExceptionName,         Is.EqualTo("IllegalFunction"));
                Assert.That(response.ResponsePDU,           Is.EqualTo("8601"));
                Assert.That(response.SignedInAs?.Credentials, Is.EqualTo("Named"));
                Assert.That(response.ToJSON()["exception"]?.ToString(), Is.EqualTo("IllegalFunction"));

                Assert.That(response16.Status,              Is.EqualTo(OCPPv1_6.GenericStatus.Accepted));
                Assert.That(response16.ExceptionCode,       Is.EqualTo(1));
                Assert.That(response16.ExceptionName,       Is.EqualTo("IllegalFunction"));

            });

        }

        #endregion

    }

}
