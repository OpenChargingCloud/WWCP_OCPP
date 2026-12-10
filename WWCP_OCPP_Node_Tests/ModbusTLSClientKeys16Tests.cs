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

using OCPP16 = cloud.charging.open.protocols.OCPPv1_6;
using OCPP21 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.Tests
{

    /// <summary>
    /// The configuration keys of OCPP 1.6 that stand for
    /// ModbusTLSClientController (white paper "Secure Modbus", section 9.6),
    /// of any source of the meters: named by a meter's id, as at a Local
    /// Controller, spelled as the variables with a small first word, with the
    /// access of the variables, and each change one SetVariables entry of the
    /// meter's instance.
    /// </summary>
    [TestFixture]
    public class ModbusTLSClientKeys16Tests
    {

        #region (class) TwoMeters

        /// <summary>
        /// Two meters named as a Local Controller names them, one with a dot,
        /// that keep what is set and refuse a Unit of 7.
        /// </summary>
        private sealed class TwoMeters : OCPP21.IModbusTLSClientSource,
                                      OCPP21.ISetVariablesSource
        {

            public readonly Dictionary<(String Meter, String Variable), String> Values = new() {
                [("grid-1", "URL")]       = "mbaps://meter.example:802",
                [("grid-1", "Password")]  = "secret",
                [("pool.a", "URL")]       = ""
            };

            public readonly List<(String Meter, String Variable, String Value)> Set = [];

            public IEnumerable<String> Variables               => [ "Identities" ];
            public IEnumerable<String> Meters                  => [ "grid-1", "pool.a" ];
            public IEnumerable<String> MeterVariables          => [ "URL", "Unit", "State", "RootCAs", "Password", "TOTPSecret", "SSHHostKeyPins" ];
            public IEnumerable<String> WritableMeterVariables  => [ "URL", "Unit", "RootCAs", "Password", "TOTPSecret", "SSHHostKeyPins" ];

            public String? Value(String Variable)
                => Variable == "Identities" ? "reader=ReadOnly" : null;

            public String? MeterValue(String Meter, String Variable)
                => Values.TryGetValue((Meter, Variable), out var value) ? value : Variable == "State" ? "notRead" : "";

            public Task<IReadOnlyList<OCPP21.SetVariableResult>> SetVariablesAsync(IReadOnlyList<OCPP21.SetVariableEntry>  Entries,
                                                                                   OCPP21.DataConsistencyModel             DataConsistencyModel,
                                                                                   CancellationToken                       CancellationToken)
            {

                var results = new List<OCPP21.SetVariableResult>();

                foreach (var entry in Entries)
                {

                    var meter    = entry.Data.Component.Instance!;
                    var variable = entry.Data.Variable.Name;
                    var value    = entry.Data.AttributeValue ?? "";
                    var refused  = variable == "Unit" && value == "7";

                    if (!refused)
                    {
                        Set.Add((meter, variable, value));
                        Values[(meter, variable)] = value;
                    }

                    results.Add(new OCPP21.SetVariableResult(
                                    AttributeStatus:      refused ? OCPP21.SetVariableStatus.Rejected : OCPP21.SetVariableStatus.Accepted,
                                    Component:            entry.Data.Component,
                                    Variable:             entry.Data.Variable,
                                    AttributeStatusInfo:  refused ? new OCPP21.StatusInfo("InvalidValue", "Unit 7 is taken.") : null
                                ));

                }

                return Task.FromResult<IReadOnlyList<OCPP21.SetVariableResult>>(results);

            }

        }

        #endregion


        #region TheKeysAreTheVariablesWithASmallFirstWord()

        /// <summary>
        /// Each variable of ModbusTLSClientController has the name of its key.
        /// </summary>
        [Test]
        public void TheKeysAreTheVariablesWithASmallFirstWord()
        {

            Assert.Multiple(() => {
                Assert.That(ModbusTLSClientKeys16.KeyOf("URL"),                     Is.EqualTo("url"));
                Assert.That(ModbusTLSClientKeys16.KeyOf("Unit"),                    Is.EqualTo("unit"));
                Assert.That(ModbusTLSClientKeys16.KeyOf("ReadIdentity"),            Is.EqualTo("readIdentity"));
                Assert.That(ModbusTLSClientKeys16.KeyOf("RootCAs"),                 Is.EqualTo("rootCAs"));
                Assert.That(ModbusTLSClientKeys16.KeyOf("TOTPSecret"),              Is.EqualTo("totpSecret"));
                Assert.That(ModbusTLSClientKeys16.KeyOf("SSHHostKeyPins"),          Is.EqualTo("sshHostKeyPins"));
                Assert.That(ModbusTLSClientKeys16.KeyOf("SSHTrustOnFirstUse"),      Is.EqualTo("sshTrustOnFirstUse"));
                Assert.That(ModbusTLSClientKeys16.KeyOf("CertificateFingerprint"),  Is.EqualTo("certificateFingerprint"));
            });

        }

        #endregion

        #region TheKeysOfAMeterAreThoseOfItsInstance()

        /// <summary>
        /// "meters.identities" and a key per variable of each meter, named by
        /// its id - one with a dot as well -, found whatever their case, with
        /// the access of the variable; a password is listed without its value.
        /// </summary>
        [Test]
        public void TheKeysOfAMeterAreThoseOfItsInstance()
        {

            var keys = new ModbusTLSClientKeys16(new TwoMeters());

            Assert.Multiple(() => {

                Assert.That(keys.Keys, Is.EqualTo(new[] {
                                           "meters.identities",
                                           "meters.grid-1.url", "meters.grid-1.unit", "meters.grid-1.state", "meters.grid-1.rootCAs",
                                           "meters.grid-1.password", "meters.grid-1.totpSecret", "meters.grid-1.sshHostKeyPins",
                                           "meters.pool.a.url", "meters.pool.a.unit", "meters.pool.a.state", "meters.pool.a.rootCAs",
                                           "meters.pool.a.password", "meters.pool.a.totpSecret", "meters.pool.a.sshHostKeyPins"
                                       }));

                Assert.That(keys.Get("meters.identities")?.Value,         Is.EqualTo("reader=ReadOnly"));
                Assert.That(keys.Get("meters.identities")?.AccessRights,  Is.EqualTo(OCPP16.AccessRights.ReadOnly));
                Assert.That(keys.Get("METERS.GRID-1.URL")?.Key,           Is.EqualTo("meters.grid-1.url"));
                Assert.That(keys.Get("meters.grid-1.url")?.Value,         Is.EqualTo("mbaps://meter.example:802"));
                Assert.That(keys.Get("meters.grid-1.url")?.AccessRights,  Is.EqualTo(OCPP16.AccessRights.ReadWrite));
                Assert.That(keys.Get("meters.pool.a.state")?.Value,       Is.EqualTo("notRead"));
                Assert.That(keys.Get("meters.pool.a.state")?.AccessRights,     Is.EqualTo(OCPP16.AccessRights.ReadOnly));
                Assert.That(keys.Get("meters.grid-1.password")?.AccessRights,  Is.EqualTo(OCPP16.AccessRights.WriteOnly));
                Assert.That(keys.Get("meters.grid-1.password")?.Value,         Is.Empty, "a password was read");

                Assert.That(keys.Get("meters.grid-2.url"),                Is.Null);
                Assert.That(keys.Get("meters.grid-1.readIdentity"),       Is.Null, "a variable the source does not answer is a key");
                Assert.That(keys.Get("meters.grid-1."),                   Is.Null);
                Assert.That(keys.Get("meters"),                           Is.Null);
                Assert.That(keys.Get("dns.servers"),                      Is.Null);

            });

        }

        #endregion

        #region AChangeIsOneEntryOfTheMetersInstance()

        /// <summary>
        /// A key that is written reaches the source as the variable of the
        /// meter it names, and is Accepted where the source accepts it,
        /// Rejected where it refuses it or the variable's limits do. A key read
        /// only, and "meters.identities", are Rejected without reaching it; a
        /// key that is none of the meters' is not answered.
        /// </summary>
        [Test]
        public async Task AChangeIsOneEntryOfTheMetersInstance()
        {

            var meters  = new TwoMeters();
            var told    = new List<String>();
            var keys    = new ModbusTLSClientKeys16(meters, told.Add);

            var url       = await keys.ChangeAsync("meters.pool.a.url",       "mbaps://pool.example",  "CP-16");
            var password  = await keys.ChangeAsync("METERS.GRID-1.PASSWORD",  "another",               "CP-16");
            var taken     = await keys.ChangeAsync("meters.grid-1.unit",      "7",                     "CP-16");
            var tooHigh   = await keys.ChangeAsync("meters.grid-1.unit",      "256",                   "CP-16");
            var state     = await keys.ChangeAsync("meters.grid-1.state",     "reading",               "CP-16");
            var listed    = await keys.ChangeAsync("meters.identities",       "a=ReadOnly",            "CP-16");
            var unknown   = await keys.ChangeAsync("meters.grid-2.url",       "mbaps://x.example",     "CP-16");

            Assert.Multiple(() => {

                Assert.That(url,       Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(password,  Is.EqualTo(OCPP16.ConfigurationStatus.Accepted));
                Assert.That(taken,     Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
                Assert.That(tooHigh,   Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
                Assert.That(state,     Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
                Assert.That(listed,    Is.EqualTo(OCPP16.ConfigurationStatus.Rejected));
                Assert.That(unknown,   Is.Null);

                Assert.That(meters.Set, Is.EqualTo(new[] {
                                            ("pool.a", "URL",      "mbaps://pool.example"),
                                            ("grid-1", "Password", "another")
                                        }));

                Assert.That(keys.Get("meters.pool.a.url")?.Value, Is.EqualTo("mbaps://pool.example"));
                Assert.That(told, Has.Some.Contains("meters.grid-1.unit was not changed for CP-16: Unit 7 is taken."));
                Assert.That(told, Has.Some.Contains("meters.grid-1.state was not changed for CP-16"));

            });

        }

        #endregion

    }

}
