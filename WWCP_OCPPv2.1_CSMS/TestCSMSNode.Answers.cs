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

using System.Text.RegularExpressions;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// What a CSMS answers to event streams, DER controls, battery swaps, and to questions about
    /// certificates and VAT numbers.
    /// </summary>
    public partial class TestCSMSNode
    {

        #region Properties

        /// <summary>
        /// The periodic event streams the charging stations have opened.
        /// </summary>
        public CSMSEventStreams                                                     EventStreams                          { get; } = new();

        /// <summary>
        /// Whether to accept a periodic event stream. Null for all of them. A charging station sends
        /// its events one by one where its stream is not wanted.
        /// </summary>
        public Func<NetworkingNode_Id, ConstantStreamData, Boolean>?                WantsEventStream                      { get; set; }

        /// <summary>
        /// What answers a GetCertificateChainStatus: the OCSP responders and revocation lists of a
        /// PKI, say. Null for the answer that the status of no certificate could be found out.
        /// </summary>
        public OnGetCertificateChainStatusDelegate?                                 GetCertificateChainStatusProcessor    { get; set; }

        /// <summary>
        /// What answers a VatNumberValidation: a register of VAT numbers, say. Null for this node,
        /// which only looks whether a number is written as the VAT number of a country is, and
        /// knows no company.
        /// </summary>
        public OnVATNumberValidationDelegate?                                       VATNumberValidationProcessor          { get; set; }

        #endregion

        #region Events

        /// <summary>
        /// The values of a periodic event stream came in, here as the events they stand for.
        /// </summary>
        public event Func<NetworkingNode_Id, IReadOnlyList<EventData>, Task>?       OnStreamedEvents;

        #endregion


        #region (static) LooksLikeAVATNumber(Text)

        [GeneratedRegex("^[A-Z]{2}(?=.*[0-9])[0-9A-Z+*]{2,13}$")]
        private static partial Regex VATNumberFormat();

        /// <summary>
        /// Whether this is written as a VAT number is: the letters of a country, and then letters and
        /// digits. Spaces, dots and hyphens in between do not matter.
        /// </summary>
        public static Boolean LooksLikeAVATNumber(String Text)

            => VATNumberFormat().IsMatch(
                   String.Concat(Text.Where(character => character is not (' ' or '.' or '-'))).ToUpperInvariant()
               );

        #endregion


        #region (private) WireEventStreams()

        private void WireEventStreams()
        {

            OCPP.IN.OnSetVariableMonitoringResponseReceived += (timestamp,
                                                                sender,
                                                                connection,
                                                                request,
                                                                response,
                                                                runtime,
                                                                ct) => {

                if (request is not null)
                    EventStreams.Know(request.Destination.Last(), response.SetMonitoringResults);

                return Task.CompletedTask;

            };

            OCPP.IN.OnOpenPeriodicEventStream += (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  ct) => {

                var station   = request.NetworkPath.Source;
                var isWanted  = WantsEventStream?.Invoke(station, request.ConstantStreamData) ?? true;

                if (isWanted)
                    EventStreams.Open(station, request.ConstantStreamData);

                return Task.FromResult(
                           new OpenPeriodicEventStreamResponse(
                               request,
                               isWanted
                                   ? GenericStatus.Accepted
                                   : GenericStatus.Rejected
                           )
                       );

            };

            OCPP.IN.OnClosePeriodicEventStream += (timestamp,
                                                   sender,
                                                   connection,
                                                   request,
                                                   ct) => {

                EventStreams.Close(request.NetworkPath.Source, request.Id);

                return Task.FromResult(
                           new ClosePeriodicEventStreamResponse(request)
                       );

            };

            OCPP.IN.OnNotifyPeriodicEventStreamMessageReceived += async (timestamp,
                                                                         sender,
                                                                         connection,
                                                                         message,
                                                                         ct) => {

                var station  = message.NetworkPath.Source;
                var events   = EventStreams.EventsOf(station, message);

                // There is no way to tell the station.
                if (events.Count == 0)
                    DebugX.Log($"CSMS '{Id}': The stream {message.Id} of '{station}' is not open, or its monitor is unknown!");

                else if (OnStreamedEvents is { } listeners)
                    foreach (var listener in listeners.GetInvocationList().OfType<Func<NetworkingNode_Id, IReadOnlyList<EventData>, Task>>())
                    {
                        try
                        {
                            await listener(station, events);
                        }
                        catch (Exception e)
                        {
                            DebugX.LogException(e, $"CSMS '{Id}': {nameof(OnStreamedEvents)}");
                        }
                    }

            };

        }

        #endregion

        #region (private) WireDERControls()

        private void WireDERControls()
        {

            OCPP.IN.OnReportDERControl   += (timestamp, sender, connection, request, ct)
                => Task.FromResult(new ReportDERControlResponse  (request));

            OCPP.IN.OnNotifyDERAlarm     += (timestamp, sender, connection, request, ct)
                => Task.FromResult(new NotifyDERAlarmResponse    (request));

            OCPP.IN.OnNotifyDERStartStop += (timestamp, sender, connection, request, ct)
                => Task.FromResult(new NotifyDERStartStopResponse(request));

        }

        #endregion

        #region (private) WireBatterySwaps()

        private void WireBatterySwaps()
        {
            OCPP.IN.OnBatterySwap += (timestamp, sender, connection, request, ct)
                => Task.FromResult(new BatterySwapResponse(request));
        }

        #endregion

        #region (private) WireValidations()

        private void WireValidations()
        {

            OCPP.IN.OnGetCertificateChainStatus += (timestamp, sender, connection, request, ct)

                => GetCertificateChainStatusProcessor is OnGetCertificateChainStatusDelegate processor

                       ? processor(timestamp, sender, connection, request, ct)

                       : Task.FromResult(
                             new GetCertificateChainStatusResponse(
                                 request,
                                 request.CertificateStatusRequests.Select(certificate => new CertificateStatusInfo(
                                                                                             certificate.CertificateHashData,
                                                                                             certificate.Source,
                                                                                             CertificateStatus.Failed,
                                                                                             Now
                                                                                         ))
                             )
                         );


            OCPP.IN.OnVATNumberValidation += (timestamp, sender, connection, request, ct)

                => VATNumberValidationProcessor is OnVATNumberValidationDelegate processor

                       ? processor(timestamp, sender, connection, request, ct)

                       : Task.FromResult(
                             new VATNumberValidationResponse(
                                 request,
                                 LooksLikeAVATNumber(request.VATNumber)
                                     ? GenericStatus.Accepted
                                     : GenericStatus.Rejected,
                                 request.VATNumber,
                                 // C18.FR.10
                                 request.EVSEId
                             )
                         );

        }

        #endregion

    }

}
