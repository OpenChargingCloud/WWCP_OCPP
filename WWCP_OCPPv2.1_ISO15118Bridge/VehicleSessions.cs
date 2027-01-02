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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.ISO15118.AppProtocol;
using cloud.charging.open.protocols.ISO15118.Framing;
using cloud.charging.open.protocols.ISO15118.Sap;
using cloud.charging.open.protocols.ISO15118.Session;
using cloud.charging.open.protocols.ISO15118.StateMachines;

using cloud.charging.open.protocols.OCPPv2_1.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.Vehicles
{

    #region VehicleSessionEnds / VehicleSessionResult

    /// <summary>
    /// How a session with a vehicle was over.
    /// </summary>
    public enum VehicleSessionEnds
    {

        /// <summary>
        /// The vehicle has ended it.
        /// </summary>
        Stopped,

        /// <summary>
        /// The vehicle comes back.
        /// </summary>
        Paused,

        /// <summary>
        /// The station had to refuse something.
        /// </summary>
        Refused,

        /// <summary>
        /// The vehicle was gone, or did not keep to the protocol.
        /// </summary>
        Broken

    }

    /// <summary>
    /// What became of a session with a vehicle.
    /// </summary>
    /// <param name="Ending">How it was over.</param>
    /// <param name="Protocol">The version of ISO 15118 that was spoken, or null when it did not come to that.</param>
    /// <param name="Reason">Why, where the vehicle has not ended it.</param>
    public sealed record VehicleSessionResult(VehicleSessionEnds  Ending,
                                              String?             Protocol,
                                              String?             Reason   = null);

    #endregion


    /// <summary>
    /// The sessions a charging station has with vehicles: ISO 15118-2 and ISO 15118-20 on the one side, and
    /// what OCPP makes of it on the other.
    /// </summary>
    /// <remarks>
    /// The messages of ISO 15118 are those of the state machines of WWCP_ISO15118. What a vehicle may do, and
    /// what it is offered, comes from <see cref="ChargingStationISO15118"/>. Whatever the CSMS has not decided
    /// yet is "Ongoing", and the vehicle asks again.
    /// </remarks>
    public sealed class VehicleSessions
    {

        #region Data

        internal const String  ISO15118_2     = "urn:iso:15118:2:2013:MsgDef";
        internal const String  ISO15118_20AC  = "urn:iso:std:iso:15118:-20:AC";
        internal const String  ISO15118_20DC  = "urn:iso:std:iso:15118:-20:DC";

        private readonly TestChargingStationNode                          station;
        private readonly ConcurrentDictionary<EVSE_Id, ResumableSession>  paused   = [];

        #endregion

        #region Properties

        /// <summary>
        /// The vehicles of the charging station.
        /// </summary>
        public ChargingStationISO15118       Station              { get; }

        /// <summary>
        /// For how long a vehicle may be silent (V2G_SECC_Sequence_Timeout).
        /// </summary>
        public TimeSpan                      SequenceTimeout      { get; set; } = TimeSpan.FromSeconds(60);

        /// <summary>
        /// For how long a vehicle may be silent while it charges by ISO 15118-20.
        /// </summary>
        public TimeSpan                      ChargeLoopTimeout    { get; set; } = TimeSpan.FromMilliseconds(500);

        /// <summary>
        /// For how long a vehicle waits for an answer before it is told to ask again.
        /// </summary>
        public TimeSpan                      AnswerWithin         { get; set; } = TimeSpan.FromSeconds(1);

        /// <summary>
        /// For how long a vehicle waits for a contract certificate. It gives up after five seconds, and in
        /// ISO 15118-2 there is no way to tell it to ask again.
        /// </summary>
        public TimeSpan                      ContractWithin       { get; set; } = TimeSpan.FromSeconds(4.5);

        /// <summary>
        /// The prices a vehicle is promised in ISO 15118-20, where the CSMS sends some.
        /// </summary>
        public PricingTypes                  Pricing              { get; set; } = PricingTypes.NoPricing;

        /// <summary>
        /// Whether the station would rather say itself how fast to charge (the dynamic control mode of ISO 15118-20).
        /// </summary>
        public Boolean                       PrefersDynamicMode   { get; set; }

        /// <summary>
        /// What happens when a vehicle wants to have power, and when it does not any more. By default this is
        /// what a simulated vehicle would do; a station with contactors has something better.
        /// </summary>
        public Func<EVSE_Id, Boolean, Task>  SwitchPower          { get; set; }


        internal TimeProvider                Clock
            => Station.Clock;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The sessions with vehicles.
        /// </summary>
        /// <param name="ChargingStation">A charging station that speaks ISO 15118.</param>
        public VehicleSessions(TestChargingStationNode ChargingStation)
        {

            this.station      = ChargingStation;
            this.Station      = ChargingStation.ISO15118 ?? throw new ArgumentException("This charging station does not speak ISO 15118!", nameof(ChargingStation));
            this.SwitchPower  = Simulate;

        }

        #endregion


        #region (private) Simulate(EVSEId, IsOn)

        private async Task Simulate(EVSE_Id EVSEId, Boolean IsOn)
        {

            if (!IsOn)
                await station.Simulator.SuspendEV(EVSEId);

            else if (!await station.Simulator.EVReadyToCharge(EVSEId))
                await station.Simulator.ResumeEV(EVSEId);

        }

        #endregion

        #region Serve(EVSEId, Stream, Transport = Unknown, CancellationToken = default)

        /// <summary>
        /// Talk to a vehicle until it leaves, or pauses.
        /// </summary>
        /// <param name="EVSEId">The EVSE it is connected to.</param>
        /// <param name="Stream">The connection.</param>
        /// <param name="Transport">How it is secured: ISO 15118-20 wants TLS 1.3.</param>
        /// <param name="CancellationToken">An optional token to cancel this.</param>
        public async Task<VehicleSessionResult> Serve(EVSE_Id            EVSEId,
                                                      Stream             Stream,
                                                      TransportSecurity  Transport           = TransportSecurity.Unknown,
                                                      CancellationToken  CancellationToken   = default)
        {

            String? protocol = null;

            try
            {

                #region Which version of ISO 15118?

                var mode       = Station.PhasesAt(EVSEId) == 0
                                     ? PowerMode.Dc
                                     : PowerMode.Ac;

                var offers     = Station.Settings.ProtocolSupported.
                                     Select    (text  => text.Split(',')[0]).
                                     Select    (text  => text == ISO15118_2
                                                             ? new SapOffer(ProtocolVariant.Iso15118_2, mode)
                                                             : text == (mode == PowerMode.Dc ? ISO15118_20DC : ISO15118_20AC)
                                                                   ? new SapOffer(ProtocolVariant.Iso15118_20, mode)
                                                                   : null).
                                     OfType<SapOffer>().
                                     ToArray();

                // The state machine for this answers, but does not tell what the vehicle has said.
                var (frame, _)  = await V2GTPStream.ReadRawFrameAsync(Stream, CancellationToken).WaitAsync(SequenceTimeout, CancellationToken);
                var supported   = SupportedAppProtocolCodec.DecodeAny(frame.AsSpan(8), out _) is SupportedAppProtocolReq request
                                      ? request.AppProtocols.
                                            OrderBy(one => one.Priority).
                                            Select (one => $"{one.ProtocolNamespace},{one.VersionNumberMajor},{one.VersionNumberMinor}").
                                            ToArray()
                                      : [];

                var agreed      = await SapHandshake.RunSeccSideAsync(
                                            new ReplayedStream(frame, Stream),
                                            offers,
                                            CancellationToken,
                                            Transport
                                        );

                var name        = agreed.Protocol == ProtocolVariant.Iso15118_2
                                      ? ISO15118_2
                                      : mode == PowerMode.Dc
                                            ? ISO15118_20DC
                                            : ISO15118_20AC;

                protocol        = supported.First(one => one.StartsWith(name + ",", StringComparison.Ordinal));

                #endregion

                // Whoever may not charge any more has nothing to come back to.
                paused.TryRemove(EVSEId, out var before);

                if (!Station.MayCharge(EVSEId))
                    before = null;

                await using AVehicleSession session = agreed.Protocol == ProtocolVariant.Iso15118_2
                                                          ? new ISO15118_2Session (this, EVSEId, Stream, mode, protocol, supported, before)
                                                          : new ISO15118_20Session(this, EVSEId, Stream, mode, protocol, supported, before);

                var result = await session.Run(CancellationToken);

                if (session.Paused is ResumableSession itsState)
                    paused[EVSEId] = itsState;

                return result;

            }
            catch (Exception e) when (!CancellationToken.IsCancellationRequested)
            {

                // Vehicles are unplugged, and send what they should not: this is nothing for the caller to handle.
                return new VehicleSessionResult(VehicleSessionEnds.Broken, protocol, e.Message);

            }

        }

        #endregion

    }


    #region (private) ReplayedStream

    /// <summary>
    /// A stream whose first bytes were read already.
    /// </summary>
    internal sealed class ReplayedStream(Byte[] Before, Stream Inner) : Stream
    {

        private Int32 position;

        public override Boolean  CanRead     => true;
        public override Boolean  CanWrite    => true;
        public override Boolean  CanSeek     => false;
        public override Int64    Length      => throw new NotSupportedException();
        public override Int64    Position    { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override async ValueTask<Int32> ReadAsync(Memory<Byte> Buffer, CancellationToken CancellationToken = default)
        {

            if (position >= Before.Length)
                return await Inner.ReadAsync(Buffer, CancellationToken);

            var length = Math.Min(Buffer.Length, Before.Length - position);
            Before.AsMemory(position, length).CopyTo(Buffer);
            position += length;

            return length;

        }

        public override ValueTask WriteAsync(ReadOnlyMemory<Byte> Buffer, CancellationToken CancellationToken = default)
            => Inner.WriteAsync(Buffer, CancellationToken);

        public override Task FlushAsync(CancellationToken CancellationToken)
            => Inner.FlushAsync(CancellationToken);

        public override Int32 Read     (Byte[] Buffer, Int32 Offset, Int32 Count)    => throw new NotSupportedException();
        public override void  Write    (Byte[] Buffer, Int32 Offset, Int32 Count)    => throw new NotSupportedException();
        public override Int64 Seek     (Int64 Offset, SeekOrigin Origin)             => throw new NotSupportedException();
        public override void  SetLength(Int64 Value)                                 => throw new NotSupportedException();
        public override void  Flush    ()                                            => Inner.Flush();

    }

    #endregion

}
