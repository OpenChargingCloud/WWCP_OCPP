/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using System.Reflection;

using NUnit.Framework;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.DataStructures
{

    /// <summary>
    /// The JSON-LD context of a message chooses the rules it is signed and verified by, and is signed with it. So it
    /// has to be a context of this version of OCPP, and that of the message itself.
    /// </summary>
    [TestFixture]
    public class JSONLDContextTests
    {

        #region Data

        /// <summary>
        /// Everything of the OCPP 2.1 assembly that has a JSON-LD context, with this context.
        /// </summary>
        private static IEnumerable<(Type Type, String Context)> Contexts

            => typeof(HeartbeatRequest).Assembly.GetTypes().
                   Where  (type => !type.ContainsGenericParameters).
                   SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).
                                           Where (one => one.FieldType == typeof(JSONLDContext)).
                                           Select(one => (type, one.GetValue(null)!.ToString()!))).
                   OrderBy(one => one.type.FullName);

        #endregion


        #region NoContext_IsOfAnotherVersion()

        [Test]
        public void NoContext_IsOfAnotherVersion()
        {

            var contexts = Contexts.ToArray();

            // An empty list would have nothing to complain about.
            Assert.That(contexts, Has.Length.GreaterThan(200));

            // Those that both versions share name none.
            Assert.That(contexts.Where (one => one.Context.Contains("/ocpp/v") && !one.Context.Contains("/ocpp/v2.1/")).
                                 Select(one => $"{one.Type.Name}: {one.Context}"),
                        Is.Empty);

        }

        #endregion

        #region EveryContext_NamesItsMessage()

        [Test]
        public void EveryContext_NamesItsMessage()
        {

            var messages = Contexts.Where(one => one.Type.Name.EndsWith("Request")  ||
                                                 one.Type.Name.EndsWith("Response") ||
                                                 one.Type.Name.EndsWith("Message")).ToArray();

            Assert.That(messages, Has.Length.GreaterThan(100));

            // A MessageTransfer carries whatever somebody wants to send, and its context is just "message".
            Assert.That(messages.Where (one => one.Type != typeof(MessageTransferMessage)).
                                 Where (one => !IsNameOf(one.Context[(one.Context.LastIndexOf('/') + 1)..], one.Type)).
                                 Select(one => $"{one.Type.Name}: {one.Context}"),
                        Is.Empty);

            // "NTSKERequest" is "ntsKERequest", so only the first letter has to be a small one.
            static Boolean IsNameOf(String Name, Type Type)
                => Name.Equals(Type.Name, StringComparison.OrdinalIgnoreCase) && Char.IsLower(Name[0]);

        }

        #endregion

        #region TheContext_NamesTheMessageAndItsSender(Message, Context)

        // A battery swap is reported by the charging station, and requested by the CSMS.
        [TestCase(typeof(BatterySwapRequest),               "cs/batterySwapRequest")]
        [TestCase(typeof(BatterySwapResponse),              "csms/batterySwapResponse")]
        [TestCase(typeof(RequestBatterySwapRequest),        "csms/requestBatterySwapRequest")]
        [TestCase(typeof(RequestBatterySwapResponse),       "cs/requestBatterySwapResponse")]
        [TestCase(typeof(ChangeTransactionTariffResponse),  "cs/changeTransactionTariffResponse")]
        [TestCase(typeof(ChangeTransactionTariffRequest),   "csms/changeTransactionTariffRequest")]
        [TestCase(typeof(AdjustPeriodicEventStreamRequest), "csms/adjustPeriodicEventStreamRequest")]
        [TestCase(typeof(GetPeriodicEventStreamsResponse),  "cs/getPeriodicEventStreamsResponse")]
        [TestCase(typeof(SetDERControlResponse),            "cs/setDERControlResponse")]
        // The charging station reports its DER controls, and their alarms, starts and stops.
        [TestCase(typeof(NotifyDERAlarmRequest),            "cs/notifyDERAlarmRequest")]
        [TestCase(typeof(NotifyDERAlarmResponse),           "csms/notifyDERAlarmResponse")]
        [TestCase(typeof(NotifyDERStartStopRequest),        "cs/notifyDERStartStopRequest")]
        [TestCase(typeof(NotifyDERStartStopResponse),       "csms/notifyDERStartStopResponse")]
        [TestCase(typeof(ReportDERControlRequest),          "cs/reportDERControlRequest")]
        [TestCase(typeof(ReportDERControlResponse),         "csms/reportDERControlResponse")]
        public void TheContext_NamesTheMessageAndItsSender(Type Message, String Context)
        {
            Assert.That(Contexts.Single(one => one.Type == Message).Context,
                        Is.EqualTo($"https://open.charging.cloud/context/ocpp/v2.1/{Context}"));
        }

        #endregion

        #region AMessageForTheHardware_HasAContextOfItsOwn(Request, Response)

        [TestCase(typeof(AdjustTimeScaleRequest),          typeof(AdjustTimeScaleResponse))]
        [TestCase(typeof(AttachCableRequest),              typeof(AttachCableResponse))]
        [TestCase(typeof(GetExecutingEnvironmentRequest),  typeof(GetExecutingEnvironmentResponse))]
        [TestCase(typeof(GetPWMValueRequest),              typeof(GetPWMValueResponse))]
        [TestCase(typeof(SetCEVoltageRequest),             typeof(SetCEVoltageResponse))]
        [TestCase(typeof(SetCPVoltageRequest),             typeof(SetCPVoltageResponse))]
        [TestCase(typeof(SetErrorStateRequest),            typeof(SetErrorStateResponse))]
        [TestCase(typeof(SetIDVoltageRequest),             typeof(SetIDVoltageResponse))]
        [TestCase(typeof(SwipeRFIDCardRequest),            typeof(SwipeRFIDCardResponse))]
        [TestCase(typeof(TimeTravelRequest),               typeof(TimeTravelResponse))]
        public void AMessageForTheHardware_HasAContextOfItsOwn(Type Request, Type Response)
        {

            var contexts = Contexts.ToDictionary(one => one.Type, one => one.Context);

            Assert.Multiple(() => {
                Assert.That(contexts[Request],   Is.EqualTo($"https://open.charging.cloud/context/ocpp/v2.1/csms/{NameOf(Request)}"));
                Assert.That(contexts[Response],  Is.EqualTo($"https://open.charging.cloud/context/ocpp/v2.1/cs/{NameOf(Response)}"));
            });

            static String NameOf(Type Type)
                => Char.ToLowerInvariant(Type.Name[0]) + Type.Name[1..];

        }

        #endregion

    }

}
