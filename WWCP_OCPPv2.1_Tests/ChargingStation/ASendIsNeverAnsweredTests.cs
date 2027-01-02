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

using System.Collections.Concurrent;

using NUnit.Framework;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation
{

    /// <summary>
    /// "The receiver SHALL NOT respond to a SEND message with a CALLRESULT or
    /// CALLERROR message" (OCPP 2.1 Edition 2, Part 4, 4.2.4) - not even to one
    /// it does not know or cannot read.
    /// </summary>
    [TestFixture]
    public class ASendIsNeverAnsweredTests : AChargingStationTests
    {

        #region ASend_TheCSMSCannotProcess_IsNotAnswered(Kind)

        /// <summary>
        /// A charging station sends its CSMS a SEND of an action the CSMS has no
        /// processor for, or one of a known action it cannot read: no error comes
        /// back. The refusal of an unknown CALL right after it does, over the same
        /// connection, so that an error for the SEND would have come before it.
        /// </summary>
        [TestCase("unknown JSON")]
        [TestCase("unknown binary")]
        [TestCase("unreadable JSON")]
        public async Task ASend_TheCSMSCannotProcess_IsNotAnswered(String Kind)
        {

            Assert.Multiple(() => {
                Assert.That(testCSMS1,         Is.Not.Null);
                Assert.That(chargingStation1,  Is.Not.Null);
            });

            var sendId    = Request_Id.NewRandom();
            var arrived   = new ConcurrentQueue<Request_Id>();
            var refused   = new ConcurrentQueue<Request_Id>();

            testCSMS1!.OCPP.IN.OnJSONSendMessageReceived                  += (timestamp, sender, connection, message, ct) => { arrived.Enqueue(message.MessageId); return Task.CompletedTask; };
            testCSMS1. OCPP.IN.OnBinarySendMessageReceived                += (timestamp, sender, connection, message, ct) => { arrived.Enqueue(message.MessageId); return Task.CompletedTask; };
            chargingStation1!.OCPP.IN.OnJSONRequestErrorMessageReceived   += (timestamp, sender, connection, error,   ct) => { refused.Enqueue(error.  RequestId); return Task.CompletedTask; };
            chargingStation1. OCPP.IN.OnBinaryRequestErrorMessageReceived += (timestamp, sender, connection, error,   ct) => { refused.Enqueue(error.  RequestId); return Task.CompletedTask; };

            if (Kind == "unknown binary")
                await chargingStation1.OCPP.OUT.SendBinarySendMessage(
                          new OCPP_BinarySendMessage(Timestamp.Now,
                                                     EventTracking_Id.New,
                                                     NetworkingMode.Standard,
                                                     SourceRouting.CSMS,
                                                     NetworkPath.From(chargingStation1.Id),
                                                     sendId,
                                                     "NoSuchSend",
                                                     "Hello world!".ToUTF8Bytes())
                      );

            else
                await chargingStation1.OCPP.OUT.SendJSONSendMessage(
                          new OCPP_JSONSendMessage(Timestamp.Now,
                                                   EventTracking_Id.New,
                                                   NetworkingMode.Standard,
                                                   SourceRouting.CSMS,
                                                   NetworkPath.From(chargingStation1.Id),
                                                   sendId,
                                                   Kind == "unknown JSON"
                                                       ? "NoSuchSend"
                                                       : "MessageTransfer",   // ...without its mandatory vendorId!
                                                   new JObject())
                      );

            var callId  = Request_Id.NewRandom();

            var state   = await chargingStation1.OCPP.OUT.SendJSONRequestAndWait(
                                    new OCPP_JSONRequestMessage(
                                        RequestTimestamp:  Timestamp.Now,
                                        EventTrackingId:   EventTracking_Id.New,
                                        NetworkingMode:    NetworkingMode.Standard,
                                        Destination:       SourceRouting.CSMS,
                                        NetworkPath:       NetworkPath.From(chargingStation1.Id),
                                        RequestId:         callId,
                                        Action:            "NoSuchAction",
                                        Payload:           new JObject(),
                                        RequestTimeout:    Timestamp.Now + TimeSpan.FromSeconds(10)
                                    )
                                );

            // Messages may be processed side by side: give a late error a moment.
            await Task.Delay(500);

            Assert.Multiple(() => {
                Assert.That(state.JSONRequestErrorMessage?.ErrorCode,  Is.EqualTo(ResultCode.NotImplemented),  "an unknown CALL was not refused");
                Assert.That(arrived,                                   Has.Member(sendId),                     "the SEND did not arrive");
                Assert.That(refused,                                   Has.Member(callId),                     "the test does not see refusals");
                Assert.That(refused,                                   Has.No.Member(sendId),                  "the SEND was answered with an error");
            });

        }

        #endregion

    }

}
