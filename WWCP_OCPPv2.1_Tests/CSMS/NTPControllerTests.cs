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

#region Usings

using NUnit.Framework;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.CSMS
{

    /// <summary>
    /// The NTP controllers of the Secure Time Synchronization white paper, as a
    /// CSMS reads them: the variables of the paper, read from their source at
    /// every read, the variables of legal time in the legal group only, no
    /// clock variables, and nothing a CSMS may change yet.
    /// </summary>
    /// <remarks>
    /// The test station has the controllers of an InMemoryNTPSource: a "legal"
    /// group of ptb1 to ptb4 and a "local" group of lc1 and lc2. The tests that
    /// ask only over the wire name the components by their names, so that
    /// they can run against a station of any version.
    /// </remarks>
    [TestFixture]
    public class NTPControllerTests : AChargingStationTests
    {

        #region GetVariables_TheVariablesOfThePaper_Test()

        /// <summary>
        /// A CSMS reads the variables of the paper: the groups, the clients of a
        /// group, the quorum, the authority of legal time, the server of a
        /// client and its mode.
        /// </summary>
        [Test]
        public async Task GetVariables_TheVariablesOfThePaper_Test()
        {

            var results = await GetVariables(("NTPController",             null,     "ClientGroups"),
                                             ("NTPClientGroupController",  "legal",  "Clients"),
                                             ("NTPClientGroupController",  "legal",  "MinServers"),
                                             ("NTPClientGroupController",  "legal",  "MaxDeviation"),
                                             ("NTPClientGroupController",  "legal",  "LegalTimeAuthority"),
                                             ("NTPClientController",       "ptb1",   "ServerURL"),
                                             ("NTPClientController",       "ptb1",   "Mode"),
                                             ("NTPClientController",       "lc2",    "ServerURL"));

            Assert.Multiple(() => {
                Assert.That(results.Select(result => result.AttributeStatus),  Is.All.EqualTo(GetVariableStatus.Accepted));
                Assert.That(results.Select(result => result.AttributeValue),   Is.EqualTo(new[] { "legal,local", "ptb1,ptb2,ptb3,ptb4", "2", "60", "PTB", "ptbtime1.ptb.de", "NTS", "lc2.local" }));
            });

        }

        #endregion

        #region GetVariables_LegalTimeOnlyInTheLegalGroup_Test()

        /// <summary>
        /// The variables of legal time exist in the legal group only, even where
        /// the source would have a value for another group.
        /// </summary>
        [Test]
        public async Task GetVariables_LegalTimeOnlyInTheLegalGroup_Test()
        {

            var results = await GetVariables(("NTPClientGroupController",  "legal",  "LegalTimeTolerance"),
                                             ("NTPClientGroupController",  "legal",  "LegalTimeMaxAge"),
                                             ("NTPClientGroupController",  "local",  "MaxErrors"),
                                             ("NTPClientGroupController",  "local",  "LegalTimeAuthority"),
                                             ("NTPClientGroupController",  "local",  "LegalTimeTolerance"));

            Assert.Multiple(() => {
                Assert.That(results.Select(result => result.AttributeStatus),  Is.EqualTo(new[] { GetVariableStatus.Accepted,      GetVariableStatus.Accepted,      GetVariableStatus.Accepted,
                                                                                                  GetVariableStatus.UnknownVariable, GetVariableStatus.UnknownVariable }));
                Assert.That(results.Take(3).Select(result => result.AttributeValue),  Is.EqualTo(new[] { "1", "3600", "50" }));
            });

        }

        #endregion

        #region GetVariables_NoClockVariablesInTheNTPControllers_Test()

        /// <summary>
        /// The clock belongs to ClockCtrlr: a group or a client of time servers
        /// has no date, time zone or time offset of its own.
        /// </summary>
        [Test]
        public async Task GetVariables_NoClockVariablesInTheNTPControllers_Test()
        {

            var results = await GetVariables(("NTPClientGroupController",  "legal",  "DateTime"),
                                             ("NTPClientGroupController",  "legal",  "TimeZone"),
                                             ("NTPClientGroupController",  "legal",  "TimeOffset"),
                                             ("NTPClientGroupController",  "legal",  "TimeAdjustmentReportingThreshold"),
                                             ("NTPClientController",       "ptb1",   "DateTime"),
                                             ("NTPClientController",       "ptb1",   "TimeOffset"));

            Assert.That(results.Select(result => result.AttributeStatus),  Is.All.EqualTo(GetVariableStatus.UnknownVariable));

        }

        #endregion

        #region SetVariables_IsReadOnlyForNow_Test()

        /// <summary>
        /// Until the setters exist, every variable is read-only: a CSMS is told
        /// so, and the value stays as it was.
        /// </summary>
        [Test]
        public async Task SetVariables_IsReadOnlyForNow_Test()
        {

            var response = await testCSMS1!.SetVariables(
                                     Destination:    SourceRouting.To(chargingStation1!.Id),
                                     VariableData:   [
                                                         new SetVariableData(
                                                             Component:        new Component(Name: "NTPClientGroupController", Instance: "legal"),
                                                             Variable:         new Variable (Name: "MinServers"),
                                                             AttributeValue:   "3"
                                                         ),
                                                         new SetVariableData(
                                                             Component:        new Component(Name: "NTPClientController",      Instance: "ptb1"),
                                                             Variable:         new Variable (Name: "ServerURL"),
                                                             AttributeValue:   "time.example.org"
                                                         ),
                                                         new SetVariableData(
                                                             Component:        new Component(Name: "NTPController"),
                                                             Variable:         new Variable (Name: "ClientGroups"),
                                                             AttributeValue:   "legal"
                                                         )
                                                     ]
                                 );

            var after    = await GetVariables(("NTPClientGroupController",  "legal",  "MinServers"));

            Assert.Multiple(() => {
                Assert.That(response.SetVariableResults.Select(result => result.AttributeStatus),                Is.All.EqualTo(SetVariableStatus.Rejected));
                Assert.That(response.SetVariableResults.Select(result => result.AttributeStatusInfo?.ReasonCode), Is.All.EqualTo("ReadOnly"));
                Assert.That(after.Single().AttributeValue,                                                         Is.EqualTo("2"));
            });

        }

        #endregion

        #region GetBaseReport_ListsTheNTPComponentsWithTheirCharacteristics_Test()

        /// <summary>
        /// A full inventory lists the NTP controller, both groups and all six
        /// clients, the variables of legal time in the legal group only, each
        /// variable read-only and with the characteristics of the paper; a
        /// configuration inventory lists none of them while they are read-only.
        /// </summary>
        [Test]
        public async Task GetBaseReport_ListsTheNTPComponentsWithTheirCharacteristics_Test()
        {

            var fullParts     = NotifyReportsOf(5801);
            var full          = await testCSMS1!.GetBaseReport(
                                          Destination:              SourceRouting.To(chargingStation1!.Id),
                                          GetBaseReportRequestId:   5801,
                                          ReportBase:               ReportBase.FullInventory
                                      );
            var fullReport    = await CompleteReport(fullParts);

            var configParts   = NotifyReportsOf(5802);
            var config        = await testCSMS1!.GetBaseReport(
                                          Destination:              SourceRouting.To(chargingStation1!.Id),
                                          GetBaseReportRequestId:   5802,
                                          ReportBase:               ReportBase.ConfigurationInventory
                                      );
            var configReport  = await CompleteReport(configParts);

            var ntp           = fullReport.Where(reportData => reportData.Component.Name.StartsWith("NTP")).ToList();
            var controller    = ntp.Where(reportData => reportData.Component.Name == "NTPController").ToList();
            var legal         = ntp.Where(reportData => reportData.Component.Name == "NTPClientGroupController" && reportData.Component.Instance == "legal").ToList();
            var local         = ntp.Where(reportData => reportData.Component.Name == "NTPClientGroupController" && reportData.Component.Instance == "local").ToList();
            var clients       = ntp.Where(reportData => reportData.Component.Name == "NTPClientController").ToList();

            var maxDeviation  = legal.  Single(reportData => reportData.Variable.Name == "MaxDeviation");
            var mode          = clients.First (reportData => reportData.Variable.Name == "Mode");

            Assert.Multiple(() => {

                Assert.That(full.Status,                                                                    Is.EqualTo(GenericDeviceModelStatus.Accepted));

                Assert.That(controller.Select(reportData => reportData.Variable.Name),                      Is.EquivalentTo(new[] { "ClientGroups", "SuggestedGroups", "LegalTime", "LegalTimeReason" }));
                Assert.That(legal.Count,                                                                    Is.EqualTo(16));
                Assert.That(local.Count,                                                                    Is.EqualTo(13));
                Assert.That(local.Any(reportData => reportData.Variable.Name.StartsWith("LegalTime")),      Is.False);
                Assert.That(clients.Select(reportData => reportData.Component.Instance).Distinct(),         Is.EquivalentTo(new[] { "ptb1", "ptb2", "ptb3", "ptb4", "lc1", "lc2" }));
                Assert.That(clients.Count,                                                                  Is.EqualTo(6 * 19));

                Assert.That(ntp.Select(reportData => reportData.VariableAttributes.Single().Mutability),    Is.All.EqualTo(MutabilityTypes.ReadOnly));

                Assert.That(maxDeviation.VariableAttributes.Single().Value,                                 Is.EqualTo("60"));
                Assert.That(maxDeviation.VariableCharacteristics?.DataType,                                 Is.EqualTo(DataTypes.Decimal));
                Assert.That(maxDeviation.VariableCharacteristics?.MinLimit,                                 Is.EqualTo(0.001m));
                Assert.That(maxDeviation.VariableCharacteristics?.MaxLimit,                                 Is.EqualTo(3600m));

                Assert.That(mode.VariableCharacteristics?.DataType,                                         Is.EqualTo(DataTypes.OptionList));
                Assert.That(mode.VariableCharacteristics?.ValuesList,                                       Is.EqualTo(new[] { "NTP", "NTS", "NTSSSH", "NTPTLS", "NTPSSH" }));

                Assert.That(config.Status,                                                                  Is.Not.EqualTo(GenericDeviceModelStatus.Rejected));
                Assert.That(configReport.Any(reportData => reportData.Component.Name.StartsWith("NTP")),    Is.False);

            });

        }

        #endregion


        // ---- With the in-memory source --------------------------------------

        #region GetVariables_ReadsTheSourceAtEveryRead_Test()

        /// <summary>
        /// GetVariables answers what the source says at that moment: a changed
        /// quorum, a client taken out of a group, legal time lost.
        /// </summary>
        [Test]
        public async Task GetVariables_ReadsTheSourceAtEveryRead_Test()
        {

            ntpSource1!.Group  ["legal"]["MinServers"]  = "3";
            ntpSource1. Members["legal"].Remove("ptb4");
            ntpSource1. Controller["LegalTime"]          = "false";
            ntpSource1. Controller["LegalTimeReason"]    = "Stale";

            var results = await GetVariables(("NTPClientGroupController",  "legal",  "MinServers"),
                                             ("NTPClientGroupController",  "legal",  "Clients"),
                                             ("NTPController",             null,     "LegalTime"),
                                             ("NTPController",             null,     "LegalTimeReason"));

            Assert.That(results.Select(result => result.AttributeValue),  Is.EqualTo(new[] { "3", "ptb1,ptb2,ptb3", "false", "Stale" }));

        }

        #endregion

        #region GetVariables_WhatTheSourceCannotAnswerIsUnknown_Test()

        /// <summary>
        /// A variable of the paper that the source cannot answer is an unknown
        /// variable, not an empty value, and a group the source does not have is
        /// an unknown component.
        /// </summary>
        [Test]
        public async Task GetVariables_WhatTheSourceCannotAnswerIsUnknown_Test()
        {

            var results = await GetVariables(("NTPClientGroupController",  "legal",  "Preflight"),
                                             ("NTPClientController",       "ptb1",   "NTSKEServerURL"),
                                             ("NTPClientController",       "ptb1",   "SignedResponses"),
                                             ("NTPClientGroupController",  "grid",   "Enabled"));

            Assert.That(results.Select(result => result.AttributeStatus),
                        Is.EqualTo(new[] { GetVariableStatus.UnknownVariable, GetVariableStatus.UnknownVariable, GetVariableStatus.UnknownVariable, GetVariableStatus.UnknownComponent }));

        }

        #endregion

        #region AllOf_OneControllerPerGroupAndClient_Test()

        /// <summary>
        /// AllOf makes the NTP controller, one controller per group and one per
        /// client; a client named by two groups belongs to the first, and a
        /// group or client the source does not have is refused.
        /// </summary>
        [Test]
        public void AllOf_OneControllerPerGroupAndClient_Test()
        {

            var source = new InMemoryNTPSource();
            source.Members["local"].Add("PTB1");

            var all    = NTPController.AllOf(source).ToList();

            Assert.Multiple(() => {

                Assert.That(all.OfType<NTPController>().Count(),                                       Is.EqualTo(1));
                Assert.That(all.OfType<NTPClientGroupController>().Select(group => group.Instance),    Is.EqualTo(new[] { "legal", "local" }));
                Assert.That(all.OfType<NTPClientController>().Select(client => client.Instance),       Is.EqualTo(new[] { "ptb1", "ptb2", "ptb3", "ptb4", "lc1", "lc2" }));
                Assert.That(all.OfType<NTPClientController>().First().Group,                           Is.EqualTo("legal"));

                Assert.That(new NTPClientGroupController(source, "LEGAL").IsLegal,                     Is.True);
                Assert.That(new NTPClientGroupController(source, "local").IsLegal,                     Is.False);

                Assert.That(() => new NTPClientGroupController(source, "grid"),                        Throws.ArgumentException);
                Assert.That(() => new NTPClientController     (source, "local", "ptb9"),               Throws.ArgumentException);

            });

        }

        #endregion

        #region AWritingSourceMakesTheControllersReadWrite_Test()

        /// <summary>
        /// The controllers of a source that takes a change are ReadWrite where
        /// the source writes, ReadOnly elsewhere, and hand every write to the
        /// source; a stand-in for a new group or client is made the same way.
        /// </summary>
        [Test]
        public void AWritingSourceMakesTheControllersReadWrite_Test()
        {

            static MutabilityTypes? MutabilityOf(ComponentConfig Component, String Variable)
                => Component.VariableConfigs.First(variable => variable.Name == Variable).Attributes?.Mutability;

            var source      = new AWritingNTPSource(new InMemoryNTPSource());
            var controller  = new NTPController           (source);
            var legal       = new NTPClientGroupController(source, "legal");
            var client      = new NTPClientController     (source, "legal", "ptb1");
            var newGroup    = NTPClientGroupController.NewInstance(source, "grid");
            var newClient   = NTPClientController.     NewInstance(source, "grid", "grid1");

            Assert.Multiple(() => {

                Assert.That(MutabilityOf(controller, "ClientGroups"),  Is.EqualTo(MutabilityTypes.ReadWrite));
                Assert.That(MutabilityOf(controller, "LegalTime"),     Is.EqualTo(MutabilityTypes.ReadOnly));
                Assert.That(MutabilityOf(legal,      "MinServers"),    Is.EqualTo(MutabilityTypes.ReadWrite));
                Assert.That(MutabilityOf(legal,      "LastCheck"),     Is.EqualTo(MutabilityTypes.ReadOnly));
                Assert.That(MutabilityOf(client,     "ServerURL"),     Is.EqualTo(MutabilityTypes.ReadWrite));
                Assert.That(MutabilityOf(client,     "Mode"),          Is.EqualTo(MutabilityTypes.ReadOnly));

                Assert.That(new ComponentConfig[] { controller, legal, client, newGroup, newClient }.Select(component => component.SetVariablesSource),
                            Is.All.SameAs(source));

                Assert.That(newGroup. IsNew,                           Is.True);
                Assert.That(newClient.IsNew,                           Is.True);
                Assert.That(newClient.Group,                           Is.EqualTo("grid"));
                Assert.That(legal.    IsNew,                           Is.False);
                Assert.That(MutabilityOf(newClient,  "ServerURL"),     Is.EqualTo(MutabilityTypes.ReadWrite));

                // A source that reads only: the same controllers, read-only.
                Assert.That(new NTPClientGroupController(new InMemoryNTPSource(), "legal").SetVariablesSource,  Is.Null);

            });

        }

        #endregion

        #region TryCheck_SaysWhyAValueCannotBeSet_Test()

        [Test]
        public void TryCheck_SaysWhyAValueCannotBeSet_Test()
        {

            Assert.Multiple(() => {

                Assert.That(NTPClientGroupController.TryCheck("legal", "MinServers", "0",    out var low),     Is.False);
                Assert.That(low?.ReasonCode,                                                                    Is.EqualTo("ValueOutOfRange"));
                Assert.That(low?.AdditionalInfo,                                                                Does.Contain("NTPClientGroupController[legal].MinServers"));

                Assert.That(NTPClientController.TryCheck("ptb1", "OnPinMismatch", "Ignore",  out var option),  Is.False);
                Assert.That(option?.ReasonCode,                                                                 Is.EqualTo("InvalidValue"));

                Assert.That(NTPController.TryCheck("ClientGroups", "legal,local,grid",       out _),           Is.True);
                Assert.That(ClockController.TryCheck("TimeSource", "NTP,RealTimeClock",      out _),           Is.True);
                Assert.That(ClockController.TryCheck("TimeSource", "NTP,Sundial",            out var list),    Is.False);
                Assert.That(list?.AdditionalInfo,                                                               Does.Contain("Sundial"));

            });

        }

        #endregion

        #region TryCheck_TheAEADAlgorithmIsOneOfTheTwoOrNone_Test()

        /// <summary>
        /// AEADAlgorithm is one of the paper's two, in any case, or empty: the
        /// server's key exchange offers every algorithm then, and the server
        /// chooses.
        /// </summary>
        [Test]
        public void TryCheck_TheAEADAlgorithmIsOneOfTheTwoOrNone_Test()
        {

            var siv     = NTPClientController.TryCheck("ptb1", "AEADAlgorithm", "AES-SIV-CMAC-256", out var sivRefusal);
            var gcm     = NTPClientController.TryCheck("ptb1", "AEADAlgorithm", "aes-128-gcm-siv",  out var gcmRefusal);
            var none    = NTPClientController.TryCheck("ptb1", "AEADAlgorithm", "",                 out var noneRefusal);
            var other   = NTPClientController.TryCheck("ptb1", "AEADAlgorithm", "AES-256-GCM-SIV",  out var otherRefusal);

            Assert.Multiple(() => {
                Assert.That(siv,                         Is.True,   sivRefusal?. AdditionalInfo);
                Assert.That(gcm,                         Is.True,   gcmRefusal?. AdditionalInfo);
                Assert.That(none,                        Is.True,   noneRefusal?.AdditionalInfo);
                Assert.That(other,                       Is.False);
                Assert.That(otherRefusal?.ReasonCode,    Is.EqualTo("InvalidValue"));
            });

        }

        #endregion

        #region TheValuesListIsWhatTheSourceSupports_Test()

        /// <summary>
        /// A source that supports fewer modes than the paper has them offers a
        /// CSMS only those: in the paper's order and spelling, whatever order
        /// and case the source says them in, and never a value the paper does
        /// not have. A source that says nothing offers every mode, and the
        /// other variables keep the paper's values (STS 3.2.4).
        /// </summary>
        [Test]
        public void TheValuesListIsWhatTheSourceSupports_Test()
        {

            var source = new InMemoryNTPSource();
            source.Supported["Mode"]     = [ "ntptls", "Sundial", "NTS" ];
            source.Supported["Versions"] = [ "V4" ];

            static IEnumerable<String>? ValuesListOf(NTPClientController  Controller,
                                                     String               Variable)

                => Controller.VariableConfigs.First(variable => variable.Name == Variable).Characteristics?.ValuesList;

            var narrowed  = new NTPClientController(source,                  "legal", "ptb1");
            var paper     = new NTPClientController(new InMemoryNTPSource(), "legal", "ptb1");

            Assert.Multiple(() => {
                Assert.That(ValuesListOf(narrowed, "Mode"),           Is.EqualTo(new[] { "NTS", "NTPTLS" }));
                Assert.That(ValuesListOf(narrowed, "AEADAlgorithm"),  Is.EqualTo(new[] { "AES-SIV-CMAC-256", "AES-128-GCM-SIV" }));
                Assert.That(ValuesListOf(narrowed, "OnPinMismatch"),  Is.EqualTo(new[] { "Refuse", "Record", "Accept" }));
                Assert.That(ValuesListOf(paper,    "Mode"),           Is.EqualTo(new[] { "NTP", "NTS", "NTSSSH", "NTPTLS", "NTPSSH" }));
                Assert.That(ValuesListOf(narrowed, "Versions"),       Is.EqualTo(new[] { "v4" }));
                Assert.That(ValuesListOf(paper,    "Versions"),       Is.EqualTo(new[] { "v5", "v4" }));
            });

        }

        #endregion

        #region TryCheck_VersionsIsASequenceOfThePapersVersions_Test()

        /// <summary>
        /// Versions is a SequenceList of v5 and v4, the preferred one first: by
        /// the paper alone both orders pass, and a version it does not have is
        /// refused. Checked with a source that speaks NTPv4 alone, v5 is refused
        /// as one it does not support (STS 3.2.4).
        /// </summary>
        [Test]
        public void TryCheck_VersionsIsASequenceOfThePapersVersions_Test()
        {

            var source = new InMemoryNTPSource();
            source.Supported["Versions"] = [ "v4" ];

            var both      = NTPClientController.TryCheck(        "ptb1", "Versions", "v5,v4", out var bothRefusal);
            var reversed  = NTPClientController.TryCheck(        "ptb1", "Versions", "v4, v5", out var reversedRefusal);
            var v3        = NTPClientController.TryCheck(        "ptb1", "Versions", "v4,v3", out var v3Refusal);
            var v4Only    = NTPClientController.TryCheck(source, "ptb1", "Versions", "v4",    out var v4OnlyRefusal);
            var v5There   = NTPClientController.TryCheck(source, "ptb1", "Versions", "v5,v4", out var v5ThereRefusal);

            Assert.Multiple(() => {
                Assert.That(both,                               Is.True,  bothRefusal?.AdditionalInfo);
                Assert.That(reversed,                           Is.True,  reversedRefusal?.AdditionalInfo);
                Assert.That(v3,                                 Is.False);
                Assert.That(v3Refusal?.AdditionalInfo,          Is.EqualTo("'NTPClientController[ptb1].Versions' is a list of v5, v4, and \"v3\" is none of them!"));
                Assert.That(v4Only,                             Is.True,  v4OnlyRefusal?.AdditionalInfo);
                Assert.That(v5There,                            Is.False);
                Assert.That(v5ThereRefusal?.AdditionalInfo,     Is.EqualTo("'NTPClientController[ptb1].Versions' takes v4 here: \"v5\" is not supported!"));
            });

        }

        #endregion

        #region TryCheck_AModeTheSourceDoesNotSupportIsRefused_Test()

        /// <summary>
        /// Checked with its source, a mode of the paper the source does not
        /// support is refused as an invalid value that says what is supported;
        /// one it supports passes in any case. Checked by the paper alone, every
        /// mode of the paper passes.
        /// </summary>
        [Test]
        public void TryCheck_AModeTheSourceDoesNotSupportIsRefused_Test()
        {

            var source = new InMemoryNTPSource();
            source.Supported["Mode"] = [ "NTS" ];

            var ntp       = NTPClientController.TryCheck(source, "ptb1", "Mode", "NTP",  out var ntpRefusal);
            var nts       = NTPClientController.TryCheck(source, "ptb1", "Mode", "nts",    out var ntsRefusal);
            var stranger  = NTPClientController.TryCheck(source, "ptb1", "Mode", "Sundial", out var strangerRefusal);
            var byPaper   = NTPClientController.TryCheck(        "ptb1", "Mode", "NTP",  out var byPaperRefusal);

            Assert.Multiple(() => {
                Assert.That(ntp,                                Is.False);
                Assert.That(ntpRefusal?.ReasonCode,             Is.EqualTo("InvalidValue"));
                Assert.That(ntpRefusal?.AdditionalInfo,         Is.EqualTo("'NTPClientController[ptb1].Mode' takes NTS here: \"NTP\" is not supported!"));
                Assert.That(nts,                                Is.True,  ntsRefusal?.AdditionalInfo);
                Assert.That(stranger,                           Is.False);
                Assert.That(strangerRefusal?.AdditionalInfo,    Is.EqualTo("'NTPClientController[ptb1].Mode' is NTS, not \"Sundial\"!"));
                Assert.That(byPaper,                            Is.True,  byPaperRefusal?.AdditionalInfo);
            });

        }

        #endregion

        #region TheStationFindsItsNTPControllers_Test()

        [Test]
        public void TheStationFindsItsNTPControllers_Test()
        {

            Assert.Multiple(() => {
                Assert.That(chargingStation1!.NTPController,                              Is.Not.Null);
                Assert.That(chargingStation1. LegalTimeClientController?.IsLegal,         Is.True);
                Assert.That(chargingStation1. NetworkTimeClientController("lc1")?.Group,  Is.EqualTo("local"));
            });

        }

        #endregion


        #region (class) AWritingNTPSource

        /// <summary>
        /// An in-memory source that says it writes the paper's writable
        /// variables, and accepts whatever it is handed.
        /// </summary>
        private sealed class AWritingNTPSource(InMemoryNTPSource Values) : INTPControllerSource,
                                                                            ISetVariablesSource
        {

            public IEnumerable<String>  ControllerVariables          => Values.ControllerVariables;
            public IEnumerable<String>  GroupVariables               => Values.GroupVariables;
            public IEnumerable<String>  ClientVariables              => Values.ClientVariables;
            public IEnumerable<String>  WritableControllerVariables  => [ "ClientGroups" ];
            public IEnumerable<String>  WritableGroupVariables       => [ "Enabled", "Clients", "MinServers" ];
            public IEnumerable<String>  WritableClientVariables      => [ "Enabled", "ServerURL" ];
            public IEnumerable<String>  Groups                       => Values.Groups;

            public IEnumerable<String> ClientsOf      (String Group)                    => Values.ClientsOf(Group);
            public String?             ControllerValue(String Variable)                 => Values.ControllerValue(Variable);
            public String?             GroupValue     (String Group,  String Variable)  => Values.GroupValue(Group, Variable);
            public String?             ClientValue    (String Client, String Variable)  => Values.ClientValue(Client, Variable);

            public Task<IReadOnlyList<SetVariableResult>> SetVariablesAsync(IReadOnlyList<SetVariableEntry>  Entries,
                                                                            DataConsistencyModel             DataConsistencyModel,
                                                                            CancellationToken                CancellationToken)

                => Task.FromResult<IReadOnlyList<SetVariableResult>>(
                       [.. Entries.Select(entry => new SetVariableResult(SetVariableStatus.Accepted, entry.Data.Component, entry.Data.Variable))]
                   );

        }

        #endregion

        #region (private) GetVariables(params Asked)

        private async Task<IReadOnlyList<GetVariableResult>> GetVariables(params (String Component, String? Instance, String Variable)[] Asked)
        {

            Assert.That(testCSMS1,        Is.Not.Null);
            Assert.That(chargingStation1, Is.Not.Null);

            var response = await testCSMS1!.GetVariables(
                                     Destination:    SourceRouting.To(chargingStation1!.Id),
                                     VariableData:   [.. Asked.Select(asked => new GetVariableData(
                                                                                   Component:   new Component(Name: asked.Component, Instance: asked.Instance),
                                                                                   Variable:    new Variable (Name: asked.Variable)
                                                                               ))]
                                 );

            return [.. response.Results];

        }

        #endregion

        #region (private) NotifyReportsOf(RequestId)

        /// <summary>
        /// Collect the NotifyReport requests the CSMS receives for the given report.
        /// </summary>
        private ConcurrentList<NotifyReportRequest> NotifyReportsOf(Int32 RequestId)
        {

            var parts = new ConcurrentList<NotifyReportRequest>();

            testCSMS1!.OCPP.IN.OnNotifyReportRequestReceived += (timestamp, sender, connection, notifyReportRequest, ct) => {

                if (notifyReportRequest.NotifyReportRequestId == RequestId)
                    parts.TryAdd(notifyReportRequest);

                return Task.CompletedTask;

            };

            return parts;

        }

        #endregion

        #region (private static) CompleteReport(Parts)

        /// <summary>
        /// Wait for the last part of a report, and return all of its report data.
        /// </summary>
        private static async Task<List<ReportData>> CompleteReport(ConcurrentList<NotifyReportRequest> Parts)
        {

            var deadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(10);

            while (DateTimeOffset.UtcNow < deadline &&
                   !(Parts.Any(part => part.ToBeContinued != true) &&
                     Parts.Count == Parts.Max(part => part.SequenceNumber) + 1))
            {
                await Task.Delay(20);
            }

            Assert.That(Parts.Any(part => part.ToBeContinued != true), Is.True, "The last part of the report never came!");

            return [.. Parts.OrderBy(part => part.SequenceNumber).SelectMany(part => part.ReportData)];

        }

        #endregion

    }

}
