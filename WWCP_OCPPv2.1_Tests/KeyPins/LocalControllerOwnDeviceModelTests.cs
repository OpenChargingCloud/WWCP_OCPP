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

using System.Security.Cryptography;

using NUnit.Framework;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.tests.OverlayNetworking;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.KeyPins
{

    /// <summary>
    /// A local controller answers its own Device Model - EVQICtrlr[TLSServer] of the white paper "Key
    /// Pins and TLS 1.3 Raw Public Keys for Local Controllers" (sections 5.5 and 7.4) - for the requests
    /// addressed to itself, and forwards the same requests addressed to a station behind it, untouched
    /// and unanswered by its own.
    /// </summary>
    /// <remarks>
    /// The CSMS, the local controller "GD-NN001" in overlay networking, and the station "GD-CP001"
    /// behind it, as the forwarding tests have them. The controller's keys come from a fake source.
    /// </remarks>
    [TestFixture]
    public class LocalControllerOwnDeviceModelTests : AChargingStationWithNetworkingNodeTests
    {

        #region Data

        private static readonly String pinA = APin();
        private static readonly String pinB = APin();
        private static readonly String pinC = APin();

        private static readonly DateTimeOffset created = DateTimeOffset.Parse("2026-11-01T08:00:00Z");

        #endregion

        #region (class) ATLSServer / AReadOnlyTLSServer

        /// <summary>
        /// The keys of a Local Controller's listener, as LocalController keeps them: a current key, an
        /// announced next one, and the switch from the one to the other - remembering each request that
        /// asked for a switch, and refusing all of them where told to.
        /// </summary>
        private class AReadOnlyTLSServer : IEVQICtrlrSource
        {

            public String       Current   { get; set; } = pinA;
            public String?      Next      { get; set; } = pinB;

            public IEnumerable<String> TLSServerVariables
                => [ "KeyPins", "NextKeyPin", "KeyCreated", "RawPublicKeys", "ActiveKeyPin" ];

            public String? TLSServerValue(String Variable)

                => Variable switch {
                       "KeyPins"        => Next is not null ? $"{Current},{Next}" : Current,
                       "NextKeyPin"     => Next ?? "",
                       "KeyCreated"     => created.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                       "RawPublicKeys"  => "Off",
                       "ActiveKeyPin"   => Current,
                       _                => null
                   };

        }

        private sealed class ATLSServer : AReadOnlyTLSServer, ITLSServerKeySwitch
        {

            public List<(String Pin, SetVariablesRequest? Request)>  Switches  { get; } = [];

            public StatusInfo?  Refusal  { get; set; }

            public Task<StatusInfo?> SwitchToNextKeyAsync(KeyPin                NextKeyPin,
                                                          SetVariablesRequest?  Request,
                                                          CancellationToken     CancellationToken)
            {

                Switches.Add((NextKeyPin.ToHex(), Request));

                if (Refusal is not null)
                    return Task.FromResult<StatusInfo?>(Refusal);

                if (NextKeyPin.ToHex() == Next)
                {
                    Current = Next;
                    Next    = null;
                }

                return Task.FromResult<StatusInfo?>(null);

            }

        }

        /// <summary>
        /// The keys of a Local Controller's listener with a start and an end each (Key Pins Specification
        /// 0.2, 7.2): the key with the latest start that is valid now is presented, and a window that
        /// would leave none valid is refused.
        /// </summary>
        private sealed class ATLSServerWithWindows : IEVQICtrlrSource, ITLSServerKeyWindows
        {

            public static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-07T12:00:00Z");

            public Dictionary<String, (DateTimeOffset Created, DateTimeOffset? From, DateTimeOffset? Until)>  Keys  { get; } = new () {
                [pinA] = (created, null, null),
                [pinB] = (created, DateTimeOffset.Parse("2026-12-14T00:00:00Z"), null)
            };

            public List<(String Pin, String Variable, DateTimeOffset? Value, SetVariablesRequest? Request)>  Writes  { get; } = [];

            private Boolean ValidNow((DateTimeOffset Created, DateTimeOffset? From, DateTimeOffset? Until) Key)
                => (Key.From ?? Key.Created) <= Now && (Key.Until is null || Now < Key.Until);

            private String? Presented
                => Keys.Where(key => ValidNow(key.Value)).OrderByDescending(key => key.Value.From ?? key.Value.Created).Select(key => key.Key).FirstOrDefault();

            public IEnumerable<String> TLSServerVariables
                => [ "KeyPins", "KeyCreated", "RawPublicKeys", "ActiveKeyPin" ];

            public String? TLSServerValue(String Variable)

                => Variable switch {
                       "KeyPins"        => String.Join(",", new[] { Presented }.Concat(Keys.Keys.Where(pin => pin != Presented)).OfType<String>()),
                       "KeyCreated"     => created.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                       "RawPublicKeys"  => "Off",
                       "ActiveKeyPin"   => Presented,
                       _                => null
                   };

            public IEnumerable<KeyPin> TLSServerKeys
                => Keys.Keys.Select(KeyPin.Parse);

            public String? TLSServerKeyValue(KeyPin KeyPin, String Variable)

                => Keys.TryGetValue(KeyPin.ToHex(), out var key)
                       ? Variable switch {
                             "KeyValidFrom"   => key.From?. ToString("yyyy-MM-ddTHH:mm:ssZ") ?? "",
                             "KeyValidUntil"  => key.Until?.ToString("yyyy-MM-ddTHH:mm:ssZ") ?? "",
                             "KeyCreated"     => key.Created.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                             _                => null
                         }
                       : null;

            public Task<StatusInfo?> SetKeyWindowAsync(KeyPin                KeyPin,
                                                       String                Variable,
                                                       DateTimeOffset?       Value,
                                                       SetVariablesRequest?  Request,
                                                       CancellationToken     CancellationToken)
            {

                Writes.Add((KeyPin.ToHex(), Variable, Value, Request));

                if (!Keys.TryGetValue(KeyPin.ToHex(), out var key))
                    return Task.FromResult<StatusInfo?>(new StatusInfo("UnknownVariable", "No such key."));

                var changed = Variable == "KeyValidFrom" ? key with { From = Value } : key with { Until = Value };

                if (changed.Until is DateTimeOffset end && end <= (changed.From ?? changed.Created))
                    return Task.FromResult<StatusInfo?>(new StatusInfo("InvalidValue", "The end is not after the start."));

                var before = Keys[KeyPin.ToHex()];
                Keys[KeyPin.ToHex()] = changed;

                if (Presented is null)
                {
                    Keys[KeyPin.ToHex()] = before;
                    return Task.FromResult<StatusInfo?>(new StatusInfo("NoValidKey", "No key would be valid now."));
                }

                return Task.FromResult<StatusInfo?>(null);

            }

        }

        #endregion

        #region SetUp / TearDown

        /// <summary>
        /// The controller's EVQICtrlr, from a fake source a test may replace.
        /// </summary>
        private ATLSServer? tlsServer;

        [SetUp]
        public void GiveTheControllerItsKeys()
        {

            Assert.That(localController1, Is.Not.Null);

            tlsServer = new ATLSServer();

            localController1!.RemoveComponent(nameof(EVQICtrlr), EVQICtrlr.TLSServer);
            Assert.That(localController1.AddComponent(new EVQICtrlr(tlsServer)), Is.True);

            // Charging station 1 is reachable via the local controller.
            testCSMS1!.Routing.AddOrUpdateStaticRouting(chargingStation1!.Id, localController1.Id);

        }

        [TearDown]
        public void TakeTheControllersKeysAway()
        {
            localController1?.RemoveComponent(nameof(EVQICtrlr), EVQICtrlr.TLSServer);
        }

        #endregion

        #region (private static) APin() / Entry(Variable, Value)

        private static String APin()
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            return KeyPin.FromKey(key).ToHex();
        }

        private static SetVariableData Entry(String Variable, String Value, String? Instance = EVQICtrlr.TLSServer)

            => new (
                   Component:        new Component(Name: nameof(EVQICtrlr), Instance: Instance),
                   Variable:         new Variable (Name: Variable),
                   AttributeValue:   Value
               );

        private static GetVariableData Asked(String Variable, String? Instance = EVQICtrlr.TLSServer)

            => new (
                   Component:   new Component(Name: nameof(EVQICtrlr), Instance: Instance),
                   Variable:    new Variable (Name: Variable)
               );

        #endregion


        #region TryCheck_ActiveKeyPinIsTheOnlyWritableOne_Test()

        /// <summary>
        /// ActiveKeyPin takes one key pin, with or without colons, and nothing else; every other variable
        /// of EVQICtrlr[TLSServer] is read-only, and one it does not have is not found. Writable it is only
        /// where the source switches keys.
        /// </summary>
        [Test]
        public void TryCheck_ActiveKeyPinIsTheOnlyWritableOne_Test()
        {

            static String? ReasonOf(Boolean Fits, StatusInfo? Refusal)
                => Fits ? null : Refusal?.ReasonCode;

            static MutabilityTypes? MutabilityOf(ComponentConfig Component, String Variable)
                => Component.VariableConfigs.Single(variable => variable.Name == Variable).Attributes?.Mutability;

            var switching = new EVQICtrlr(new ATLSServer());
            var showing   = new EVQICtrlr(new AReadOnlyTLSServer());

            Assert.Multiple(() => {

                Assert.That(ReasonOf(EVQICtrlr.TryCheck("ActiveKeyPin",   pinB,                                  out var refusal), refusal), Is.Null);
                Assert.That(ReasonOf(EVQICtrlr.TryCheck("activekeypin",   KeyPin.Parse(pinB).ToHexWithColons(),  out refusal),     refusal), Is.Null);
                Assert.That(ReasonOf(EVQICtrlr.TryCheck("ActiveKeyPin",   "",                                    out refusal),     refusal), Is.EqualTo("InvalidValue"), "no pin");
                Assert.That(ReasonOf(EVQICtrlr.TryCheck("ActiveKeyPin",   $"{pinA},{pinB}",                      out refusal),     refusal), Is.EqualTo("InvalidValue"), "two pins");
                Assert.That(ReasonOf(EVQICtrlr.TryCheck("ActiveKeyPin",   pinB[..62],                            out refusal),     refusal), Is.EqualTo("InvalidValue"), "62 digits");

                Assert.That(ReasonOf(EVQICtrlr.TryCheck("KeyPins",        pinB,                                  out refusal),     refusal), Is.EqualTo("ReadOnly"));
                Assert.That(ReasonOf(EVQICtrlr.TryCheck("NextKeyPin",     pinB,                                  out refusal),     refusal), Is.EqualTo("ReadOnly"));
                Assert.That(ReasonOf(EVQICtrlr.TryCheck("KeyCreated",     "2026-11-12T00:00:00Z",                out refusal),     refusal), Is.EqualTo("ReadOnly"));
                Assert.That(ReasonOf(EVQICtrlr.TryCheck("RawPublicKeys",  "On",                                  out refusal),     refusal), Is.EqualTo("ReadOnly"));
                Assert.That(ReasonOf(EVQICtrlr.TryCheck("KeyPin",         pinB,                                  out refusal),     refusal), Is.EqualTo("NotFound"));

                Assert.That(MutabilityOf(switching, "ActiveKeyPin"),    Is.EqualTo(MutabilityTypes.ReadWrite));
                Assert.That(MutabilityOf(switching, "KeyPins"),         Is.EqualTo(MutabilityTypes.ReadOnly));
                Assert.That(switching.SetVariablesSource,               Is.Not.Null);

                Assert.That(MutabilityOf(showing,   "ActiveKeyPin"),    Is.EqualTo(MutabilityTypes.ReadOnly), "a source that switches nothing");
                Assert.That(showing.SetVariablesSource,                 Is.Null);

                Assert.That(switching.Instance,                         Is.EqualTo("TLSServer"));
                Assert.That(switching.VariableConfigs.Single(variable => variable.Name == "RawPublicKeys").Characteristics?.ValuesList,
                                                                        Is.EqualTo(new[] { "Off", "On" }));
                Assert.That(switching.VariableConfigs.Single(variable => variable.Name == "KeyCreated").Characteristics?.DataType,
                                                                        Is.EqualTo(DataTypes.DateTime));

            });

        }

        #endregion


        #region GetVariables_ToTheController_IsAnsweredByItsOwnDeviceModel_Test()

        /// <summary>
        /// GetVariables addressed to the local controller is answered from its own EVQICtrlr, read from the
        /// source at that moment, and goes no further: neither FORWARD nor the station behind it sees it.
        /// </summary>
        [Test]
        public async Task GetVariables_ToTheController_IsAnsweredByItsOwnDeviceModel_Test()
        {

            var forwarded  = 0;
            var atStation  = 0;

            localController1!.OCPP.FORWARD.OnGetVariablesRequestReceived += (timestamp, sender, connection, request, ct) => { Interlocked.Increment(ref forwarded); return Task.CompletedTask; };
            chargingStation1!.OCPP.IN.     OnGetVariablesRequestReceived += (timestamp, sender, connection, request, ct) => { Interlocked.Increment(ref atStation); return Task.CompletedTask; };

            var response = await testCSMS1!.GetVariables(
                                     Destination:    SourceRouting.To(localController1.Id),
                                     VariableData:   [
                                                         Asked("KeyPins"),
                                                         Asked("NextKeyPin"),
                                                         Asked("KeyCreated"),
                                                         Asked("RawPublicKeys"),
                                                         Asked("ActiveKeyPin"),
                                                         Asked("KeyPin", "TLSClient")
                                                     ]
                                 );

            Assert.Multiple(() => {

                Assert.That(forwarded,                                                           Is.EqualTo(0), "FORWARD saw a request for the controller itself!");
                Assert.That(atStation,                                                           Is.EqualTo(0), "The station got a request for the controller!");

                Assert.That(response.Result.ResultCode,                                         Is.EqualTo(OCPP.ResultCode.OK));
                Assert.That(response.Results.Take(5).Select(result => result.AttributeStatus),  Is.All.EqualTo(GetVariableStatus.Accepted));

            });

            // The local controller also exposes DeviceDataCtrlr capability discovery of its own Device Model.
            var capabilities = await testCSMS1.GetVariables(
                                         Destination:    SourceRouting.To(localController1.Id),
                                         VariableData:   [
                                                             new GetVariableData(new Component(nameof(DeviceDataCtrlr)), new Variable("ConditionalUpdatesSupported")),
                                                             new GetVariableData(new Component(nameof(DeviceDataCtrlr)), new Variable("SupportedConsistencyModels")),
                                                             new GetVariableData(new Component(nameof(DeviceDataCtrlr)), new Variable("TransactionScope")),
                                                             new GetVariableData(new Component(nameof(DeviceDataCtrlr)), new Variable("TransactionalComponents"))
                                                         ]
                                     );

            var capByName = capabilities.Results.ToDictionary(r => r.Variable.Name, r => r.AttributeValue, StringComparer.OrdinalIgnoreCase);

            Assert.Multiple(() => {
                Assert.That(capabilities.Results.Select(r => r.AttributeStatus), Is.All.EqualTo(GetVariableStatus.Accepted));
                Assert.That(capByName["ConditionalUpdatesSupported"],            Is.EqualTo("true"));
                Assert.That(capByName["SupportedConsistencyModels"],             Is.EqualTo("IndependentRequests,BASE,ACID"));
                Assert.That(capByName["TransactionScope"],                       Is.EqualTo("PerSource"));
                Assert.That((capByName["TransactionalComponents"] ?? "").Split(','), Does.Contain(nameof(EVQICtrlr)));
            });

            Assert.Multiple(() => {
                Assert.That(response.Results.Take(5).Select(result => result.AttributeValue),   Is.EqualTo(new[] { $"{pinA},{pinB}", pinB, "2026-11-01T08:00:00Z", "Off", pinA }));
                Assert.That(response.Results.LastOrDefault()?.AttributeStatus,                   Is.EqualTo(GetVariableStatus.UnknownComponent), "EVQICtrlr[TLSClient] is a station's");

            });

        }

        #endregion

        #region SetVariables_ActiveKeyPin_SwitchesToTheNextKeyOnly_Test()

        /// <summary>
        /// Writing the announced next key's pin into ActiveKeyPin switches to it, with the request handed
        /// to the switch; writing it again - now the current key's - is accepted and switches nothing;
        /// any other pin, no pin, and the read-only variables are refused with the reason.
        /// </summary>
        [Test]
        public async Task SetVariables_ActiveKeyPin_SwitchesToTheNextKeyOnly_Test()
        {

            var toTheNext   = await SetVariables(localController1!.Id, Entry("ActiveKeyPin", KeyPin.Parse(pinB).ToHexWithColons()));
            var again       = await SetVariables(localController1. Id, Entry("ActiveKeyPin", pinB));
            var toAnother   = await SetVariables(localController1. Id, Entry("ActiveKeyPin", pinC));
            var toTheOld    = await SetVariables(localController1. Id, Entry("ActiveKeyPin", pinA));
            var toNothing   = await SetVariables(localController1. Id, Entry("ActiveKeyPin", "next"));
            var readOnly    = await SetVariables(localController1. Id, Entry("KeyPins",      pinC));

            Assert.Multiple(() => {

                Assert.That(toTheNext.AttributeStatus,                      Is.EqualTo(SetVariableStatus.Accepted), toTheNext.AttributeStatusInfo?.AdditionalInfo);
                Assert.That(again.    AttributeStatus,                      Is.EqualTo(SetVariableStatus.Accepted), again.    AttributeStatusInfo?.AdditionalInfo);

                Assert.That(tlsServer!.Switches.Select(@switch => @switch.Pin),
                                                                            Is.EqualTo(new[] { pinB }), "one switch, to the next key, and none for the pin already current");
                Assert.That(tlsServer.Switches[0].Request?.NetworkPath.Source,
                                                                            Is.EqualTo(testCSMS1!.Id), "the switch is handed the request with its sender");
                Assert.That(tlsServer.Current,                              Is.EqualTo(pinB));

                Assert.That(toAnother.AttributeStatus,                      Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(toAnother.AttributeStatusInfo?.ReasonCode,      Is.EqualTo("InvalidValue"));
                Assert.That(toAnother.AttributeStatusInfo?.AdditionalInfo ?? "",
                                                                            Does.Contain("neither the key pin of the current key"));

                Assert.That(toTheOld. AttributeStatus,                      Is.EqualTo(SetVariableStatus.Rejected), "the key switched away from is no way back");

                Assert.That(toNothing.AttributeStatus,                      Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(toNothing.AttributeStatusInfo?.ReasonCode,      Is.EqualTo("InvalidValue"));

                Assert.That(readOnly. AttributeStatus,                      Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(readOnly. AttributeStatusInfo?.ReasonCode,      Is.EqualTo("ReadOnly"));

                Assert.That(tlsServer.Switches.Count,                       Is.EqualTo(1));
                Assert.That(tlsServer.Current,                              Is.EqualTo(pinB));

            });

        }

        #endregion

        #region SetVariables_ASwitchTheSourceRefuses_IsRejectedWithItsReason_Test()

        /// <summary>
        /// Where the source refuses the switch - the right "certificates:edit" missing, say - the write is
        /// rejected with the source's reason, and the key stays.
        /// </summary>
        [Test]
        public async Task SetVariables_ASwitchTheSourceRefuses_IsRejectedWithItsReason_Test()
        {

            tlsServer!.Refusal = new StatusInfo("NotAuthorized", "Switching the server key needs certificates:edit.");

            var result = await SetVariables(localController1!.Id, Entry("ActiveKeyPin", pinB));

            Assert.Multiple(() => {
                Assert.That(result.AttributeStatus,                      Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(result.AttributeStatusInfo?.ReasonCode,      Is.EqualTo("NotAuthorized"));
                Assert.That(result.AttributeStatusInfo?.AdditionalInfo ?? "",
                                                                         Does.Contain("certificates:edit"));
                Assert.That(tlsServer.Current,                           Is.EqualTo(pinA));
            });

        }

        #endregion

        #region Variables_ToTheController_AreDecidedEntryByEntry_Test()

        /// <summary>
        /// A signed SetVariables or GetVariables addressed to the local controller is decided entry by
        /// entry, by the resource of each entry's component, as a charging station decides its own: the
        /// entry outside the signer's rights is "Rejected" with "NotAuthorized", the other one is applied,
        /// and with ACID none of the request is.
        /// </summary>
        /// <remarks>
        /// The controller's own Device Model used to answer every entry the request as a whole was let
        /// through for: a signer that may change the configuration changed the name servers as well.
        /// </remarks>
        [Test]
        public async Task Variables_ToTheController_AreDecidedEntryByEntry_Test()
        {

            var keyPair            = ECCKeyPair.GenerateKeys()!;
            var role               = UserRole_Id.Parse("configurator");
            var policy             = localController1!.OCPP.SignaturePolicy;
            var permissionsBefore  = policy.PermissionsOfRole;
            var tableBefore        = policy.ActionPermissions.ToArray();

            policy.AddVerificationRule(SetVariablesRequest.DefaultJSONLDContext, VerificationRuleActions.VerifyAll);
            policy.AddVerificationRule(GetVariablesRequest.DefaultJSONLDContext, VerificationRuleActions.VerifyAll);

            localController1.UserRoles.Add(new UserRole(Id: role, KeyPairs: [ keyPair ]));

            // May change and read what the controller is made of, but not how it resolves names.
            policy.PermissionsOfRole  = name => name == role.ToString()
                                                    ? [ "configuration:edit", "configuration:read" ]
                                                    : [];

            // A row for the whole request, which the signer does not hold: with the entries decided
            // one by one it decides nothing.
            policy.AddActionPermissions([
                ActionPermission.Needs("SetVariables", "signatures:edit"),
                ActionPermission.Needs("GetVariables", "signatures:read")
            ]);

            policy.Mode               = MessagePolicyModes.Enforce;

            static SetVariableData TheNameServers()

                => new (
                       Component:        new Component(Name: "DNSClientController"),
                       Variable:         new Variable (Name: "Servers"),
                       AttributeValue:   "192.0.2.53"
                   );

            async Task<SetVariablesResponse> SetBoth(DataConsistencyModel? Model)

                => await testCSMS1!.SetVariables(
                             Destination:            SourceRouting.To(localController1.Id),
                             VariableData:           [ TheNameServers(), Entry("ActiveKeyPin", pinB) ],
                             DataConsistencyModel:   Model,
                             SignInfos:              [ keyPair.ToSignInfo1("configurator") ]
                         );

            try
            {

                var asOneChange  = await SetBoth(DataConsistencyModel.ACID);
                var switchedNot  = tlsServer!.Switches.Count;

                var independent  = await SetBoth(null);

                var read         = await testCSMS1!.GetVariables(
                                             Destination:    SourceRouting.To(localController1.Id),
                                             VariableData:   [
                                                                 new GetVariableData(
                                                                     Component:  new Component(Name: "DNSClientController"),
                                                                     Variable:   new Variable (Name: "Servers")
                                                                 ),
                                                                 Asked("KeyPins")
                                                             ],
                                             SignInfos:      [ keyPair.ToSignInfo1("configurator") ]
                                         );

                Assert.Multiple(() => {

                    Assert.That(asOneChange.SetVariableResults.Select(result => result.AttributeStatus),
                                Is.All.EqualTo(SetVariableStatus.Rejected),                                      "With ACID a part of the request was applied!");
                    Assert.That(asOneChange.SetVariableResults.Select(result => result.AttributeStatusInfo?.ReasonCode),
                                Is.All.EqualTo("NotAuthorized"));
                    Assert.That(switchedNot,                                                                  Is.EqualTo(0));

                    Assert.That(independent.Result.ResultCode,                                                Is.EqualTo(OCPP.ResultCode.OK));
                    Assert.That(independent.SetVariableResults.First().AttributeStatus,                       Is.EqualTo(SetVariableStatus.Rejected),
                                "An entry outside the signer's rights was looked at!");
                    Assert.That(independent.SetVariableResults.First().AttributeStatusInfo?.ReasonCode,       Is.EqualTo("NotAuthorized"));
                    Assert.That(independent.SetVariableResults.First().AttributeStatusInfo?.AdditionalInfo,   Does.Contain("dns:edit"));
                    Assert.That(independent.SetVariableResults.Last(). AttributeStatus,                       Is.EqualTo(SetVariableStatus.Accepted),
                                "The entry within the signer's rights was refused with the other one!");
                    Assert.That(tlsServer.Switches.Select(@switch => @switch.Pin),                            Is.EqualTo(new[] { pinB }));

                    Assert.That(read.Results.First().AttributeStatus,                                         Is.EqualTo(GetVariableStatus.Rejected));
                    Assert.That(read.Results.First().AttributeStatusInfo?.ReasonCode,                         Is.EqualTo("NotAuthorized"));
                    Assert.That(read.Results.First().AttributeStatusInfo?.AdditionalInfo,                     Does.Contain("dns:read"));
                    Assert.That(read.Results.Last(). AttributeStatus,                                         Is.EqualTo(GetVariableStatus.Accepted));

                });

            }
            finally
            {
                localController1.UserRoles.Clear();
                policy.Mode               = MessagePolicyModes.Off;
                policy.PermissionsOfRole  = permissionsBefore;
                policy.ClearActionPermissions();
                policy.AddActionPermissions(tableBefore);
            }

        }

        #endregion

        #region GetReport_ToTheController_ReportsItsOwnComponent_Test()

        /// <summary>
        /// GetReport and GetBaseReport addressed to the local controller are accepted, and the report
        /// follows from the controller itself: EVQICtrlr[TLSServer] with its values and characteristics; a
        /// configuration inventory lists only what a CSMS may write.
        /// </summary>
        [Test]
        public async Task GetReport_ToTheController_ReportsItsOwnComponent_Test()
        {

            var reportParts  = NotifyReportsOf(4901);
            var report       = await testCSMS1!.GetReport(
                                         Destination:          SourceRouting.To(localController1!.Id),
                                         GetReportRequestId:   4901,
                                         ComponentCriteria:    [],
                                         ComponentVariables:   [ new ComponentVariable(Component: new Component(Name: nameof(EVQICtrlr))) ]
                                     );
            var reportData   = await CompleteReport(reportParts);

            var configParts  = NotifyReportsOf(4902);
            var config       = await testCSMS1!.GetBaseReport(
                                         Destination:              SourceRouting.To(localController1.Id),
                                         GetBaseReportRequestId:   4902,
                                         ReportBase:               ReportBase.ConfigurationInventory
                                     );
            var configData   = await CompleteReport(configParts);

            var activeKeyPin = reportData.Single(data => data.Variable.Name == "ActiveKeyPin");

            Assert.Multiple(() => {

                Assert.That(report.Status,                                                     Is.EqualTo(GenericDeviceModelStatus.Accepted));
                Assert.That(reportParts.Select(part => part.NetworkPath.Source).Distinct(),    Is.EqualTo(new[] { localController1.Id }), "the report comes from the controller");

                Assert.That(reportData.Select(data => data.Component.Name).Distinct(),         Is.EqualTo(new[] { nameof(EVQICtrlr) }));
                Assert.That(reportData.Select(data => data.Variable.Name),                     Is.EquivalentTo(new[] { "KeyPins", "NextKeyPin", "KeyCreated", "RawPublicKeys", "ActiveKeyPin" }));
                Assert.That(activeKeyPin.VariableAttributes.Single().Value,                    Is.EqualTo(pinA));
                Assert.That(activeKeyPin.VariableAttributes.Single().Mutability,               Is.EqualTo(MutabilityTypes.ReadWrite));

                Assert.That(config.Status,                                                     Is.EqualTo(GenericDeviceModelStatus.Accepted));
                Assert.That(configData.Where(data => data.Component.Name == nameof(EVQICtrlr)).Select(data => data.Variable.Name),
                                                                                               Is.EqualTo(new[] { "ActiveKeyPin" }));

            });

        }

        #endregion


        #region Reports_OfTheController_LeaveOutWhatTheSignersMayNotRead_Test()

        /// <summary>
        /// A signed GetReport or GetBaseReport addressed to the local controller is decided variable by
        /// variable, as a charging station's: a signer who may read the configuration is told the keys of
        /// the station port; a signer who may read the name servers and nothing else is not - its report
        /// of them is an EmptyResultSet, and its base report leaves them out. A row of the table for the
        /// whole request decides nothing.
        /// </summary>
        [Test]
        public async Task Reports_OfTheController_LeaveOutWhatTheSignersMayNotRead_Test()
        {

            var configurator       = ECCKeyPair.GenerateKeys()!;
            var nameServers        = ECCKeyPair.GenerateKeys()!;
            var policy             = localController1!.OCPP.SignaturePolicy;
            var permissionsBefore  = policy.PermissionsOfRole;
            var tableBefore        = policy.ActionPermissions.ToArray();

            policy.AddVerificationRule(GetReportRequest.    DefaultJSONLDContext, VerificationRuleActions.VerifyAll);
            policy.AddVerificationRule(GetBaseReportRequest.DefaultJSONLDContext, VerificationRuleActions.VerifyAll);

            localController1.UserRoles.Add(new UserRole(Id: UserRole_Id.Parse("configurator"), KeyPairs: [ configurator ]));
            localController1.UserRoles.Add(new UserRole(Id: UserRole_Id.Parse("nameservers"),  KeyPairs: [ nameServers  ]));

            policy.PermissionsOfRole  = name => name switch {
                                                    "configurator"  => [ "configuration:read" ],
                                                    "nameservers"   => [ "dns:read" ],
                                                    _               => []
                                                };

            policy.AddActionPermissions([
                ActionPermission.Needs("GetReport",      "signatures:read"),
                ActionPermission.Needs("GetBaseReport",  "signatures:read")
            ]);

            policy.Mode               = MessagePolicyModes.Enforce;

            async Task<(GenericDeviceModelStatus Status, List<ReportData> Data)> ReportOfTheKeys(Int32 RequestId, KeyPair SignedBy)
            {

                var parts     = NotifyReportsOf(RequestId);
                var response  = await testCSMS1!.GetReport(
                                          Destination:          SourceRouting.To(localController1.Id),
                                          GetReportRequestId:   RequestId,
                                          ComponentCriteria:    [],
                                          ComponentVariables:   [ new ComponentVariable(Component: new Component(Name: nameof(EVQICtrlr))) ],
                                          SignInfos:            [ SignedBy.ToSignInfo1() ]
                                      );

                return (response.Status, response.Status == GenericDeviceModelStatus.Accepted ? await CompleteReport(parts) : []);

            }

            try
            {

                var ofTheConfigurator  = await ReportOfTheKeys(4911, configurator);
                var ofTheNameServers   = await ReportOfTheKeys(4912, nameServers);

                var baseParts          = NotifyReportsOf(4913);
                var baseReport         = await testCSMS1!.GetBaseReport(
                                                   Destination:              SourceRouting.To(localController1.Id),
                                                   GetBaseReportRequestId:   4913,
                                                   ReportBase:               ReportBase.FullInventory,
                                                   SignInfos:                [ nameServers.ToSignInfo1() ]
                                               );
                var baseData           = baseReport.Status == GenericDeviceModelStatus.Accepted
                                             ? await CompleteReport(baseParts)
                                             : [];

                Assert.Multiple(() => {

                    Assert.That(ofTheConfigurator.Status,                                    Is.EqualTo(GenericDeviceModelStatus.Accepted));
                    Assert.That(ofTheConfigurator.Data.Select(data => data.Variable.Name),  Is.SupersetOf(new[] { "KeyPins", "ActiveKeyPin" }));

                    Assert.That(ofTheNameServers. Status,                                    Is.EqualTo(GenericDeviceModelStatus.EmptyResultSet),
                                "A signer who may not read the keys of the station port was told them!");

                    Assert.That(baseReport.Result.ResultCode,                                Is.EqualTo(OCPP.ResultCode.OK), baseReport.Result.Description);
                    Assert.That(baseReport.Status,                                           Is.AnyOf(GenericDeviceModelStatus.Accepted, GenericDeviceModelStatus.EmptyResultSet));
                    Assert.That(baseData.Select(data => data.Component.Name),               Has.None.EqualTo(nameof(EVQICtrlr)),
                                "The base report told a signer the keys it may not read!");

                });

            }
            finally
            {
                localController1.UserRoles.Clear();
                policy.Mode               = MessagePolicyModes.Off;
                policy.PermissionsOfRole  = permissionsBefore;
                policy.ClearActionPermissions();
                policy.AddActionPermissions(tableBefore);
            }

        }

        #endregion


        #region SetVariables_ForAStationBehindTheController_IsForwardedUntouched_Test()

        /// <summary>
        /// The same SetVariables and GetVariables addressed to the station behind the local controller are
        /// forwarded, and answered by the station's own Device Model, which has no EVQICtrlr: the
        /// controller's own component neither answers nor changes, and its keys are not switched.
        /// </summary>
        [Test]
        public async Task SetVariables_ForAStationBehindTheController_IsForwardedUntouched_Test()
        {

            var forwarded  = 0;
            var atStation  = 0;

            localController1!.OCPP.FORWARD.OnSetVariablesRequestReceived += (timestamp, sender, connection, request, ct) => { Interlocked.Increment(ref forwarded); return Task.CompletedTask; };
            chargingStation1!.OCPP.IN.     OnSetVariablesRequestReceived += (timestamp, sender, connection, request, ct) => { Interlocked.Increment(ref atStation); return Task.CompletedTask; };

            var set  = await SetVariables(chargingStation1.Id, Entry("ActiveKeyPin", pinB));

            var get  = await testCSMS1!.GetVariables(
                                 Destination:    SourceRouting.To(chargingStation1.Id),
                                 VariableData:   [ Asked("KeyPins") ]
                             );

            Assert.Multiple(() => {

                Assert.That(set.AttributeStatus,                     Is.EqualTo(SetVariableStatus.UnknownComponent), "the station's answer, not the controller's");
                Assert.That(get.Results.Single().AttributeStatus,    Is.EqualTo(GetVariableStatus.UnknownComponent), "the station's answer, not the controller's");

                Assert.That(forwarded,                               Is.EqualTo(1));
                Assert.That(atStation,                               Is.EqualTo(1));

                Assert.That(tlsServer!.Switches,                     Is.Empty, "the controller's key was switched by a request for a station!");
                Assert.That(tlsServer.Current,                       Is.EqualTo(pinA));

            });

        }

        #endregion


        #region KeyWindows_AreReadAndWrittenPerKey_Test()

        /// <summary>
        /// Keys with a start and an end (Key Pins Specification 0.2, 7.2; Achim, 2026-12-07): the start,
        /// the end and the creation of each key are variables with its pin as the instance, read and - the
        /// start and the end - written by the CSMS; the source's refusals come back with their reason, a
        /// key the listener does not have as UnknownVariable, and ActiveKeyPin is read-only.
        /// </summary>
        [Test]
        public async Task KeyWindows_AreReadAndWrittenPerKey_Test()
        {

            var windows = new ATLSServerWithWindows();

            localController1!.RemoveComponent(nameof(EVQICtrlr), EVQICtrlr.TLSServer);
            Assert.That(localController1.AddComponent(new EVQICtrlr(windows)), Is.True);

            static SetVariableData Write(String Variable, String Pin, String Value)
                => new (Component:       new Component(Name: nameof(EVQICtrlr), Instance: EVQICtrlr.TLSServer),
                        Variable:        new Variable (Name: Variable, Instance: Pin),
                        AttributeValue:  Value);

            static GetVariableData Read(String Variable, String Pin)
                => new (Component:  new Component(Name: nameof(EVQICtrlr), Instance: EVQICtrlr.TLSServer),
                        Variable:   new Variable (Name: Variable, Instance: Pin));

            var read      = await testCSMS1!.GetVariables(
                                      Destination:    SourceRouting.To(localController1.Id),
                                      VariableData:   [ Read("KeyValidFrom", pinB), Read("KeyValidUntil", pinB), Read("KeyCreated", pinA), Read("KeyValidFrom", pinC) ]
                                  );

            var later     = await SetVariables(localController1.Id, Write("KeyValidFrom",  pinB, "2027-01-01T00:00:00Z"));
            var noEnd     = await SetVariables(localController1.Id, Write("KeyValidUntil", pinA, ""));
            var backwards = await SetVariables(localController1.Id, Write("KeyValidUntil", pinB, "2026-12-01T00:00:00Z"));
            var noneLeft  = await SetVariables(localController1.Id, Write("KeyValidUntil", pinA, "2026-12-07T00:00:00Z"));
            var notATime  = await SetVariables(localController1.Id, Write("KeyValidFrom",  pinB, "soon"));
            var unknown   = await SetVariables(localController1.Id, Write("KeyValidFrom",  pinC, "2027-01-01T00:00:00Z"));
            var active    = await SetVariables(localController1.Id, Entry("ActiveKeyPin",  pinB));

            Assert.Multiple(() => {

                Assert.That(read.Results.Take(3).Select(result => result.AttributeStatus), Is.All.EqualTo(GetVariableStatus.Accepted));
                Assert.That(read.Results.Take(3).Select(result => result.AttributeValue),  Is.EqualTo(new[] { "2026-12-14T00:00:00Z", "", "2026-11-01T08:00:00Z" }));
                Assert.That(read.Results.Last().AttributeStatus,                            Is.Not.EqualTo(GetVariableStatus.Accepted), "a key the listener does not have was read");

                Assert.That(later.    AttributeStatus,                    Is.EqualTo(SetVariableStatus.Accepted), later.AttributeStatusInfo?.AdditionalInfo);
                Assert.That(windows.Keys[pinB].From,                      Is.EqualTo(DateTimeOffset.Parse("2027-01-01T00:00:00Z")));
                Assert.That(windows.Writes[0].Request?.NetworkPath.Source, Is.EqualTo(testCSMS1!.Id), "the write is handed the request with its sender");

                Assert.That(noEnd.    AttributeStatus,                    Is.EqualTo(SetVariableStatus.Accepted), noEnd.AttributeStatusInfo?.AdditionalInfo);
                Assert.That(windows.Writes[1].Value,                      Is.Null, "\"\" is no end");

                Assert.That(backwards.AttributeStatus,                    Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(backwards.AttributeStatusInfo?.ReasonCode,    Is.EqualTo("InvalidValue"));

                Assert.That(noneLeft. AttributeStatus,                    Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(noneLeft. AttributeStatusInfo?.ReasonCode,    Is.EqualTo("NoValidKey"));

                Assert.That(notATime. AttributeStatus,                    Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(notATime. AttributeStatusInfo?.ReasonCode,    Is.EqualTo("InvalidValue"));

                Assert.That(unknown.  AttributeStatus,                    Is.EqualTo(SetVariableStatus.UnknownVariable));

                Assert.That(active.   AttributeStatus,                    Is.EqualTo(SetVariableStatus.Rejected));
                Assert.That(active.   AttributeStatusInfo?.ReasonCode,    Is.EqualTo("ReadOnly"));

                Assert.That(windows.Writes.Count,                         Is.EqualTo(4), "a value that is no time, or a key nobody has, reached the source");

            });

        }

        #endregion

        #region (private) SetVariables(Destination, Entry)

        private async Task<SetVariableResult> SetVariables(NetworkingNode_Id  Destination,
                                                           SetVariableData    Entry)
        {

            var response = await testCSMS1!.SetVariables(
                                     Destination:    SourceRouting.To(Destination),
                                     VariableData:   [ Entry ]
                                 );

            Assert.That(response.Result.ResultCode, Is.EqualTo(OCPP.ResultCode.OK), response.Result.Description);

            return response.SetVariableResults.Single();

        }

        #endregion

        #region (private) NotifyReportsOf(RequestId) / CompleteReport(Parts)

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
