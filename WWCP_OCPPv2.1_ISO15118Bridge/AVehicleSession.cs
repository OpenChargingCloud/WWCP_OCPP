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

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.ISO15118.Framing;
using cloud.charging.open.protocols.ISO15118.Session;

using cloud.charging.open.protocols.OCPPv2_1.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.Vehicles
{

    /// <summary>
    /// What the sessions of both editions of ISO 15118 have in common.
    /// </summary>
    internal abstract class AVehicleSession : IAsyncDisposable
    {

        #region Data

        /// <summary>
        /// Larger than any message: a contract certificate comes with its issuers.
        /// </summary>
        protected readonly Byte[]            buffer   = new Byte[32768];

        private   readonly CancellationTokenSource  isOver   = new();

        private            Task              rest     = Task.CompletedTask;
        private            Boolean           hasPower;

        #endregion

        #region Properties

        protected VehicleSessions            Sessions             { get; }
        protected ChargingStationISO15118    Station
            => Sessions.Station;

        protected EVSE_Id                    EVSEId               { get; }
        protected Stream                     Stream               { get; }
        protected String                     Protocol             { get; }
        protected IReadOnlyList<String>      ProtocolsSupported   { get; }

        /// <summary>
        /// Is cancelled as soon as nobody waits for anything any more.
        /// </summary>
        protected CancellationToken          WhileItLasts
            => isOver.Token;

        protected DateTimeOffset             Now
            => Sessions.Clock.GetUtcNow();

        /// <summary>
        /// What the vehicle can come back to.
        /// </summary>
        public    ResumableSession?          Paused               { get; protected set; }

        /// <summary>
        /// Whether the vehicle hears that there is something else for it (K16.FR.02).
        /// </summary>
        protected Boolean                    ShallRenegotiate
            => Station.VehicleAt(EVSEId)?.ShallRenegotiate == true;

        #endregion

        #region Constructor(s)

        protected AVehicleSession(VehicleSessions        Sessions,
                                  EVSE_Id                EVSEId,
                                  Stream                 Stream,
                                  String                 Protocol,
                                  IReadOnlyList<String>  ProtocolsSupported)
        {
            this.Sessions            = Sessions;
            this.EVSEId              = EVSEId;
            this.Stream              = Stream;
            this.Protocol            = Protocol;
            this.ProtocolsSupported  = ProtocolsSupported;
        }

        #endregion


        #region Run(CancellationToken)

        /// <summary>
        /// Talk to the vehicle until it leaves.
        /// </summary>
        public abstract Task<VehicleSessionResult> Run(CancellationToken CancellationToken);

        protected VehicleSessionResult Result(VehicleSessionEnds  Ending,
                                              String?             Reason   = null)
            => new (Ending, Protocol, Reason);

        #endregion

        #region (protected) Connected(VehicleId)

        protected void Connected(String VehicleId)
        {
            if (Station.Connected(EVSEId, VehicleId, Protocol, ProtocolsSupported) is null)
                throw new SessionAborted("This charging station does not speak ISO 15118 at the moment!");
        }

        #endregion

        #region (protected) Read(Timeout, CancellationToken)

        protected async Task<(Byte[] Frame, UInt16 PayloadType)> Read(TimeSpan           Timeout,
                                                                      CancellationToken  CancellationToken)
        {

            using var waiting = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
            waiting.CancelAfter(Timeout);

            try
            {
                return await V2GTPStream.ReadRawFrameAsync(Stream, waiting.Token);
            }
            catch (OperationCanceledException) when (!CancellationToken.IsCancellationRequested)
            {
                throw new SessionAborted($"The vehicle was silent for more than {Timeout.TotalSeconds} seconds!");
            }

        }

        #endregion

        #region (protected) IsReady(What, Within)

        /// <summary>
        /// Whether something is known by now, or at least soon.
        /// </summary>
        protected async Task<Boolean> IsReady(Task      What,
                                              TimeSpan  Within)

            => What.IsCompleted ||
               await Task.WhenAny(What, Task.Delay(Within, Sessions.Clock, WhileItLasts)) == What;

        #endregion

        #region (protected) Then(What) / HasPower(IsOn)

        /// <summary>
        /// One after another, but the vehicle does not wait for it: a CSMS may be slow, or away.
        /// </summary>
        protected void Then(Func<Task> What)
        {

            rest = After(rest);

            async Task After(Task Before)
            {

                await Before;

                try
                {
                    await What();
                }
                catch (Exception e)
                {
                    DebugX.LogException(e, $"The session of the vehicle at EVSE {EVSEId}");
                }

            }

        }

        protected void HasPower(Boolean IsOn)
        {

            if (hasPower == IsOn)
                return;

            hasPower = IsOn;
            Then(() => Sessions.SwitchPower(EVSEId, IsOn));

        }

        #endregion

        #region (protected) Contract(Certificate, SubCertificates, EMAId)

        /// <summary>
        /// Whether the vehicle may charge with its contract certificate (C07).
        /// </summary>
        protected async Task<ContractAnswer> Contract(Byte[]                Certificate,
                                                      IEnumerable<Byte[]>?  SubCertificates,
                                                      String?               EMAId)
        {

            X509Certificate2[] certificates;

            try
            {
                certificates = [.. (SubCertificates ?? []).Prepend(Certificate).Select(X509CertificateLoader.LoadCertificate)];
            }
            catch (CryptographicException)
            {
                return new ContractAnswer(null, AuthorizeCertificateStatus.CertChainError);
            }

            return await Station.PresentContract(EVSEId, certificates, EMAId, WhileItLasts);

        }

        #endregion

        #region (protected) Somebody()

        /// <summary>
        /// Wait until somebody has shown a card, or the CSMS has let the vehicle charge.
        /// </summary>
        protected async Task<ContractAnswer> Somebody()
        {

            while (!Station.MayCharge(EVSEId))
                await Task.Delay(TimeSpan.FromMilliseconds(100), Sessions.Clock, WhileItLasts);

            return new ContractAnswer(AuthorizationStatus.Accepted);

        }

        #endregion

        #region (protected) Choose(Id, EVSchedule, TimeBase, PowerToleranceAcceptance = null)

        /// <summary>
        /// The vehicle has chosen how to charge.
        /// </summary>
        /// <returns>Null, or why this is not possible.</returns>
        protected async Task<String?> Choose(ChargingSchedule_Id?  Id,
                                             ChargingSchedule?     EVSchedule,
                                             DateTimeOffset        TimeBase,
                                             Boolean?              PowerToleranceAcceptance   = null)
        {

            var answer = Station.Choose(EVSEId, Id, EVSchedule, TimeBase, PowerToleranceAcceptance);

            // Whether it is possible is known at once. After that it is about telling the CSMS.
            if (await IsReady(answer, Sessions.AnswerWithin))
                return await answer;

            Then(() => answer);
            return null;

        }

        #endregion

        #region DisposeAsync()

        /// <summary>
        /// A vehicle that is not there does not charge.
        /// </summary>
        public virtual async ValueTask DisposeAsync()
        {

            HasPower(false);
            await rest;

            await isOver.CancelAsync();
            isOver.Dispose();

        }

        #endregion

    }

}
