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

using System.Diagnostics;

using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Norn.Monitoring;
using org.GraphDefined.Vanaheimr.Norn.NTS;

using Error = org.GraphDefined.Vanaheimr.Illias.Error;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// A time server that is asked for the time over NTS: whoever is between it and this node can
    /// neither change what it says, nor say it in its place.
    /// </summary>
    public sealed class TimeServer : IDisposable
    {

        #region Data

        private MeasurementEngine?  engine;

        #endregion

        #region Properties

        /// <summary>
        /// What it is called in the device model.
        /// </summary>
        public String                                                  Id          { get; }

        /// <summary>
        /// Where it is, and what is expected of it.
        /// </summary>
        public NTSServerEndpoint                                       EndPoint    { get; }

        /// <summary>
        /// Who has the keys for it: another node of the OCPP network, which is asked over the
        /// connection there is already (NTSKE). Null for the key exchange of RFC 8915 over a TLS
        /// connection of its own.
        /// </summary>
        public Func<CancellationToken, Task<NTSKE_ServerInfo?>>?       Keys        { get; }

        /// <summary>
        /// How its time is protected, in the words of the white paper "Secure Time Synchronization".
        /// </summary>
        public String                                                  Mode
            => EndPoint.Protection switch {
                   NTPProtection.NTPOverTLS  => "NTPTLS",
                   NTPProtection.NTPOverSSH  => "NTPSSH",
                   NTPProtection.None        => "NTP",
                   _                         => "NTS"
               };

        #endregion

        #region Constructor(s)

        /// <summary>
        /// A time server that hands out its keys itself.
        /// </summary>
        /// <param name="Id">What it is called in the device model.</param>
        /// <param name="EndPoint">Where it is, and what is expected of it.</param>
        public TimeServer(String             Id,
                          NTSServerEndpoint  EndPoint)
        {
            this.Id        = Id;
            this.EndPoint  = EndPoint;
        }

        /// <summary>
        /// A time server whose keys come from another node of the OCPP network.
        /// </summary>
        /// <param name="Id">What it is called in the device model.</param>
        /// <param name="Keys">Asks for the keys, and for the address of the time server.</param>
        /// <param name="Priority">Those with the lowest priority are asked first.</param>
        public TimeServer(String                                              Id,
                          Func<CancellationToken, Task<NTSKE_ServerInfo?>>  Keys,
                          Byte                                                Priority   = 0)

            : this(Id,
                   new NTSServerEndpoint(DomainName.Localhost, Priority: Priority))

        {
            this.Keys = Keys;
        }

        #endregion


        #region (internal) Measure(Round, Clock, DNSClient, Timeout, CancellationToken)

        /// <summary>
        /// Ask it for the time.
        /// </summary>
        internal async Task<NTSMeasurementResult> Measure(Guid               Round,
                                                          TimeProvider       Clock,
                                                          DNSClient          DNSClient,
                                                          TimeSpan           Timeout,
                                                          CancellationToken  CancellationToken)
        {

            if (Keys is not null)
                return await WithTheKeysOfAnother(Round, Clock, DNSClient, Timeout, CancellationToken);

            // It has one of its own, as an engine remembers its key exchanges by the name of the server:
            // two servers at one address are two servers nevertheless.
            engine ??= new MeasurementEngine(
                           new MonitoringConfig {
                               NTPTimeout    = Timeout,
                               NTSKETimeout  = Timeout
                           },
                           Clock
                       );

            return await engine.MeasureSingleServer(EndPoint, Round, DNSClient, CancellationToken);

        }

        #endregion

        #region (private) WithTheKeysOfAnother(...)

        private async Task<NTSMeasurementResult> WithTheKeysOfAnother(Guid               Round,
                                                                      TimeProvider       Clock,
                                                                      DNSClient          DNSClient,
                                                                      TimeSpan           Timeout,
                                                                      CancellationToken  CancellationToken)
        {

            var stopwatch = Stopwatch.StartNew();

            NTSMeasurementResult Failed(String Why, DomainName? Host = null)
                => new (Host ?? EndPoint.Hostname, Round, Timestamp: Clock.GetUtcNow()) {
                       Success        = false,
                       ErrorMessage   = Error.Create(Why),
                       TotalDuration  = stopwatch.Elapsed
                   };

            try
            {

                var info = await Keys!(CancellationToken);

                if (info is null)
                    return Failed("Nobody has handed out keys for this time server!");

                // "udp://" and the address.
                var address = info.URLs.
                                  Select        (url => Uri.TryCreate(url.ToString(), UriKind.Absolute, out var uri) ? uri : null).
                                  FirstOrDefault(uri => uri is { Scheme: "udp", Port: > 0 });

                if (address is null || !DomainName.TryParse(address.Host, out var host, out _))
                    return Failed("It is not said where the time server is!");

                using var keys       = new NTSKE_Response(
                                           [
                                               NTSKE_Record.NextProtocolNegotiation (0),   // NTPv4
                                               NTSKE_Record.AEADAlgorithmNegotiation([ info.AEADAlgorithm ?? AEADAlgorithms.AES_SIV_CMAC_256 ]),
                                               .. info.Cookies.Select(cookie => new NTSKE_Record(false, NTSKE_RecordTypes.NewCookieForNTPv4, cookie))
                                           ],
                                           info.C2SKey,
                                           info.S2CKey
                                       );

                await using var client = new NTSClient(
                                             host,
                                             NTP_Port:      IPPort.Parse((UInt16) address.Port),
                                             DNSClient:     DNSClient,
                                             TimeProvider:  Clock
                                         );

                var answer           = await client.QueryTime(Timeout, keys, CancellationToken: CancellationToken);

                if (!answer.Success || answer.Response is null)
                    return Failed(answer.ErrorMessage ?? "The time server has not answered!", host);

                var offset           = answer.Response.ClockOffset    ?? TimeSpan.Zero;
                var delay            = answer.Response.RoundTripDelay ?? answer.StopwatchRoundTripTime ?? stopwatch.Elapsed;

                return new NTSMeasurementResult(host, Round, Timestamp: Clock.GetUtcNow()) {
                           Success        = true,
                           TotalDuration  = stopwatch.Elapsed,
                           NTP            = new NTPMeasurementResult {
                                                Success                 = true,
                                                NTSAuthenticationValid  = true,
                                                UniqueIdMatched         = true,
                                                Offset                  = offset,
                                                MeasuredOffset          = offset,
                                                RoundTripDelay          = delay < TimeSpan.Zero ? TimeSpan.Zero : delay,
                                                RemoteHost              = host,
                                                Stratum                 = answer.Response.Stratum,
                                                Precision               = answer.Response.Precision,
                                                RootDelaySeconds        = answer.Response.RootDelay      / 65536.0,
                                                RootDispersionSeconds   = answer.Response.RootDispersion / 65536.0
                                            }
                       };

            }
            catch (OperationCanceledException) when (CancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e)
            {
                return Failed(e.Message);
            }

        }

        #endregion


        #region Dispose()

        public void Dispose()
            => engine?.Dispose();

        #endregion

    }

}
