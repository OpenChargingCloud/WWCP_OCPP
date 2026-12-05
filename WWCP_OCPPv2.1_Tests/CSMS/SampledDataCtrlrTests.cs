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

using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.CSMS
{

    /// <summary>
    /// SampledDataCtrlr of a station that holds its sampling settings itself:
    /// each value read from the station at every read, written to it, and
    /// its measurand lists limited to what the station samples.
    /// </summary>
    [TestFixture]
    public class SampledDataCtrlrTests : AChargingStationTests
    {

        #region (class) AStationsSettings

        /// <summary>
        /// The sampling settings of a station: TxUpdatedInterval and
        /// TxUpdatedMeasurands written, TxStartedMeasurands only read.
        /// </summary>
        private sealed class AStationsSettings : ISampledDataSource,
                                                 ISetVariablesSource
        {

            public Dictionary<String, String>  Values  { get; } = new (StringComparer.OrdinalIgnoreCase) {
                                                                      ["TxUpdatedInterval"]    = "0",
                                                                      ["TxUpdatedMeasurands"]  = "Energy.Active.Import.Register",
                                                                      ["TxStartedMeasurands"]  = "Energy.Active.Import.Register"
                                                                  };

            public List<String[]>              Calls   { get; } = [];

            public IEnumerable<String>   Variables          => [ "TxUpdatedInterval", "TxUpdatedMeasurands", "TxStartedMeasurands" ];
            public IEnumerable<String>   WritableVariables  => [ "TxUpdatedInterval", "TxUpdatedMeasurands" ];
            public IEnumerable<String>?  Measurands         => [ "Energy.Active.Import.Register", "Power.Active.Import" ];

            public String? Value(String Variable)
                => Values.TryGetValue(Variable, out var value) ? value : null;

            public Task<IReadOnlyList<SetVariableResult>> SetVariablesAsync(IReadOnlyList<SetVariableEntry>  Entries,
                                                                            DataConsistencyModel             DataConsistencyModel,
                                                                            CancellationToken                CancellationToken)
            {

                Calls.Add([.. Entries.Select(entry => $"{entry.Variable.Name}={entry.Data.AttributeValue}")]);

                return Task.FromResult<IReadOnlyList<SetVariableResult>>(
                           [.. Entries.Select(entry => {

                                   var accepted = SampledDataCtrlr.TryCheck(entry.Variable.Name, entry.Data.AttributeValue, Measurands, out var refusal);

                                   if (accepted)
                                       Values[entry.Variable.Name] = entry.Data.AttributeValue ?? "";

                                   return new SetVariableResult(
                                              AttributeStatus:      accepted ? SetVariableStatus.Accepted : SetVariableStatus.Rejected,
                                              Component:            entry.Data.Component,
                                              Variable:             entry.Data.Variable,
                                              AttributeType:        entry.Data.AttributeType,
                                              AttributeStatusInfo:  refusal
                                          );

                               })]
                       );

            }

        }

        #endregion


        #region ItsValuesAreReadFromTheStation_AtEveryRead_Test()

        /// <summary>
        /// What the station holds is what a CSMS reads, also after it changed
        /// elsewhere; a variable the station does not answer is not there.
        /// </summary>
        [Test]
        public async Task ItsValuesAreReadFromTheStation_AtEveryRead_Test()
        {

            var settings = new AStationsSettings();

            Assert.That(chargingStation1!.AddComponent(new SampledDataCtrlr(settings)), Is.True);

            var first = await GetVariables("TxUpdatedInterval", "TxUpdatedMeasurands", "TxStartedMeasurands", "Enabled");

            settings.Values["TxUpdatedInterval"] = "300";

            var second = await GetVariables("TxUpdatedInterval");

            Assert.Multiple(() => {
                Assert.That(first.Take(3).Select(result => result.AttributeValue),  Is.EqualTo(new[] { "0", "Energy.Active.Import.Register", "Energy.Active.Import.Register" }));
                Assert.That(first[3].AttributeStatus,                               Is.EqualTo(GetVariableStatus.UnknownVariable));
                Assert.That(second[0].AttributeValue,                               Is.EqualTo("300"));
            });

        }

        #endregion

        #region WhatTheStationWrites_IsSetThere_AndTheRestIsReadOnly_Test()

        /// <summary>
        /// The variables the station writes reach it, those of one request at
        /// once; one it only reads is ReadOnly; a measurand it does not sample,
        /// and an interval that is no number of seconds, are refused.
        /// </summary>
        [Test]
        public async Task WhatTheStationWrites_IsSetThere_AndTheRestIsReadOnly_Test()
        {

            var settings = new AStationsSettings();

            Assert.That(chargingStation1!.AddComponent(new SampledDataCtrlr(settings)), Is.True);

            var results  = await SetVariables(("TxUpdatedInterval",   "60"),
                                              ("TxUpdatedMeasurands", "Energy.Active.Import.Register,Power.Active.Import"),
                                              ("TxStartedMeasurands", "Power.Active.Import"));

            var refused  = await SetVariables(("TxUpdatedMeasurands", "Voltage"),
                                              ("TxUpdatedInterval",   "-1"),
                                              ("TxUpdatedInterval",   "soon"));

            Assert.Multiple(() => {

                Assert.That(settings.Calls.First(),                                    Is.EqualTo(new[] { "TxUpdatedInterval=60", "TxUpdatedMeasurands=Energy.Active.Import.Register,Power.Active.Import" }));
                Assert.That(results.Select(result => result.AttributeStatus),          Is.EqualTo(new[] { SetVariableStatus.Accepted, SetVariableStatus.Accepted, SetVariableStatus.Rejected }));
                Assert.That(results[2].AttributeStatusInfo?.ReasonCode,                Is.EqualTo("ReadOnly"));
                Assert.That(settings.Values["TxUpdatedInterval"],                      Is.EqualTo("60"));
                Assert.That(settings.Values["TxStartedMeasurands"],                    Is.EqualTo("Energy.Active.Import.Register"));

                Assert.That(refused.Select(result => result.AttributeStatus),          Is.All.EqualTo(SetVariableStatus.Rejected));
                Assert.That(refused[0].AttributeStatusInfo?.AdditionalInfo,            Does.Contain("not supported"));
                Assert.That(refused[1].AttributeStatusInfo?.ReasonCode,                Is.EqualTo("ValueOutOfRange"));
                Assert.That(refused[2].AttributeStatusInfo?.ReasonCode,                Is.EqualTo("InvalidValue"));
                Assert.That(settings.Values["TxUpdatedMeasurands"],                    Is.EqualTo("Energy.Active.Import.Register,Power.Active.Import"));

            });

        }

        #endregion

        #region ItsMeasurandListsList_OnlyWhatTheStationSamples_Test()

        /// <summary>
        /// The valuesList of a measurand list is what the station samples; the
        /// interval is a number of seconds.
        /// </summary>
        [Test]
        public void ItsMeasurandListsList_OnlyWhatTheStationSamples_Test()
        {

            var controller = new SampledDataCtrlr(new AStationsSettings());

            var updated    = controller.VariableConfigs.Single(variable => variable.Name == "TxUpdatedMeasurands");
            var started    = controller.VariableConfigs.Single(variable => variable.Name == "TxStartedMeasurands");
            var interval   = controller.VariableConfigs.Single(variable => variable.Name == "TxUpdatedInterval");

            Assert.Multiple(() => {
                Assert.That(updated.Characteristics?.ValuesList,                       Is.EqualTo(new[] { "Energy.Active.Import.Register", "Power.Active.Import" }));
                Assert.That(updated.Attributes?.Mutability,                            Is.EqualTo(MutabilityTypes.ReadWrite));
                Assert.That(started.Attributes?.Mutability,                            Is.EqualTo(MutabilityTypes.ReadOnly));
                Assert.That(interval.Characteristics?.DataType,                        Is.EqualTo(DataTypes.Integer));
                Assert.That(interval.Characteristics?.MinLimit,                        Is.EqualTo(0));
                Assert.That(SampledDataCtrlr.TryCheck("Available", "true", null, out var readOnly), Is.False);
                Assert.That(readOnly?.ReasonCode,                                      Is.EqualTo("ReadOnly"));
                Assert.That(SampledDataCtrlr.TryCheck("Nothing",   "1",    null, out var notFound), Is.False);
                Assert.That(notFound?.ReasonCode,                                      Is.EqualTo("NotFound"));
                Assert.That(SampledDataCtrlr.TryCheck("TxUpdatedMeasurands", "Voltage,Frequency", null, out _), Is.True, "every measurand of OCPP 2.1, where the station does not say");
            });

        }

        #endregion


        #region (private) GetVariables(params Variables)

        private async Task<IReadOnlyList<GetVariableResult>> GetVariables(params String[] Variables)
        {

            var response = await testCSMS1!.GetVariables(
                                     Destination:   SourceRouting.To(chargingStation1!.Id),
                                     VariableData:  [.. Variables.Select(variable => new GetVariableData(
                                                                                         Component:  new Component(Name: nameof(SampledDataCtrlr)),
                                                                                         Variable:   new Variable (Name: variable)
                                                                                     ))]
                                 );

            Assert.That(response.Results.Count(), Is.EqualTo(Variables.Length));

            return [.. response.Results];

        }

        #endregion

        #region (private) SetVariables(params Entries)

        private async Task<IReadOnlyList<SetVariableResult>> SetVariables(params (String Variable, String Value)[] Entries)
        {

            var response = await testCSMS1!.SetVariables(
                                     Destination:   SourceRouting.To(chargingStation1!.Id),
                                     VariableData:  [.. Entries.Select(entry => new SetVariableData(
                                                                                    Component:       new Component(Name: nameof(SampledDataCtrlr)),
                                                                                    Variable:        new Variable (Name: entry.Variable),
                                                                                    AttributeValue:  entry.Value
                                                                                ))]
                                 );

            Assert.That(response.SetVariableResults.Count(), Is.EqualTo(Entries.Length));

            return [.. response.SetVariableResults];

        }

        #endregion

    }

}
