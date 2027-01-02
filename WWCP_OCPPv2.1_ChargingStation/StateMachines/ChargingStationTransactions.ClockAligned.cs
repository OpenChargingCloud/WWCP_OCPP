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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The clock-aligned meter values (J01).
    /// </summary>
    /// <remarks>
    /// There is no main energy meter, so that nothing is ever said about EVSE 0.
    /// </remarks>
    public sealed partial class ChargingStationTransactions
    {

        #region Data

        /// <summary>
        /// How many clock-aligned meter values wait for the end of a transaction at most.
        /// </summary>
        internal const   Int32    MaxCollected  = 500;

        private readonly AlignedTimer  intervals;
        private readonly AlignedTimer  txEndedIntervals;

        #endregion

        #region Properties

        /// <summary>
        /// Which clock-aligned meter values are sent: the AlignedDataCtrlr of the station. There are
        /// none, until the CSMS asks for them.
        /// </summary>
        public AlignedDataCtrlr  AlignedSettings    { get; }

        private AlignedDataCtrlr? AlignedData
            => station.GetComponentConfigs(nameof(AlignedDataCtrlr)).OfType<AlignedDataCtrlr>().FirstOrDefault(settings => settings.Enabled != false);

        private Boolean SignsAlignedValues
            => AlignedData?.SignReadings == true;

        #endregion


        #region (private, static) ClockAlignedByDefault()

        private static AlignedDataCtrlr ClockAlignedByDefault()

            => new (
                   Measurands:         [ Measurand.Energy_Active_Import_Register ],
                   Interval:           TimeSpan.Zero,
                   TxEndedMeasurands:  [],
                   TxEndedInterval:    TimeSpan.Zero,
                   Available:          true,
                   Enabled:            true,
                   SendDuringIdle:     false,
                   SignReadings:       false,
                   Supported:          [ Measurand.Energy_Active_Import_Register ]
               );

        #endregion

        #region (internal) ClockWasSet(By)

        /// <summary>
        /// The clock was wrong until now.
        /// </summary>
        internal void ClockWasSet(TimeSpan By)
        {
            foreach (var at in evses.Values)
                lock (at)
                    at.Machine.ClockWasSet(By);
        }

        #endregion

        #region WaitForTheClock() / (private) TimerOf(Interval, Then)

        /// <summary>
        /// Wait for the next intervals to begin, as they are configured now.
        /// </summary>
        public void WaitForTheClock()
        {
            intervals.       Restart();
            txEndedIntervals.Restart();
        }


        private AlignedTimer TimerOf(Func<AlignedDataCtrlr, TimeSpan?>  Interval,
                                     Action<DateTimeOffset>             Then)

            => new (
                   station.Clock,
                   () => station.Now,
                   () => AlignedData is AlignedDataCtrlr settings
                             ? Interval(settings) ?? TimeSpan.Zero
                             : TimeSpan.Zero,
                   Then,
                   e  => DebugX.LogException(e, $"Charging station '{station.Id}': its clock-aligned meter values")
               );

        #endregion

        #region (private) AnIntervalBegins(At)

        /// <summary>
        /// Tell the CSMS what every energy meter says: within the transaction, where there is one,
        /// and otherwise by itself (J01.FR.14, J01.FR.22). The latter is not worth being kept for
        /// later while nobody listens.
        /// </summary>
        private void AnIntervalBegins(DateTimeOffset At)
        {

            if (AlignedData is not AlignedDataCtrlr settings ||
               !settings.Measurands.Contains(Measurand.Energy_Active_Import_Register) ||
               !station.IsAccepted)
            {
                return;
            }

            // J01.FR.19, J01.FR.20: this is about the entire station.
            if (settings.SendDuringIdle == true && station.EVSEs.Any(evse => evse.IsCharging))
                return;

            var idle = new List<(EVSE_Id Id, MeterValue Value)>();

            foreach (var evse in station.EVSEs.OrderBy(evse => evse.Id))
            {

                if (evse.IsCharging)
                    InTheBackground(
                        evse,
                        machine => {
                            this.At(evse).AlignedAt = At;
                            return machine.MeterValuesAreDue(TriggerReason.MeterValueClock);
                        }
                    );

                else
                    idle.Add((evse.Id, EnergyOf(evse, At, evse.MeterReading?.Value, ReadingContext.SampleClock, SignsAlignedValues)));

            }

            if (station.Connectivity.IsOnline)
                _ = Task.Run(async () => {
                        try
                        {
                            foreach (var (id, value) in idle)
                                await station.SendMeterValues(id, [ value ]);
                        }
                        catch (Exception e)
                        {
                            DebugX.LogException(e, $"Charging station '{station.Id}': sending its clock-aligned meter values");
                        }
                    });

        }

        #endregion

        #region (private) ATxEndedIntervalBegins(At) / CollectedAt(At, Step)

        /// <summary>
        /// Note down for the end of every transaction what its energy meter says now (E06.FR.11).
        /// </summary>
        private void ATxEndedIntervalBegins(DateTimeOffset At)
        {

            if (AlignedData?.TxEndedMeasurands.Contains(Measurand.Energy_Active_Import_Register) != true)
                return;

            foreach (var evse in station.EVSEs)
            {

                var at = this.At(evse);

                lock (at)
                {

                    if (!evse.IsCharging || at.Collected.LastOrDefault()?.Timestamp >= At)
                        continue;

                    // Every second one goes, and neither the first nor the last ones alone.
                    if (at.Collected.Count >= MaxCollected)
                    {
                        var kept = at.Collected.Where((_, number) => number % 2 == 0).ToArray();
                        at.Collected.Clear();
                        at.Collected.AddRange(kept);
                    }

                    at.Collected.Add(EnergyOf(evse, At, evse.MeterReading?.Value, ReadingContext.SampleClock, SignsAlignedValues));

                }

            }

        }


        /// <summary>
        /// The clock-aligned meter values of a transaction that ends: without an interval only those
        /// of its start and its end.
        /// </summary>
        private List<MeterValue> CollectedAt(AtAnEVSE         At,
                                             TransactionStep  Step)
        {

            if (AlignedData is not AlignedDataCtrlr settings ||
               !settings.TxEndedMeasurands.Contains(Measurand.Energy_Active_Import_Register))
            {
                return [];
            }

            if (settings.TxEndedInterval > TimeSpan.Zero)
                return [.. At.Collected];

            var values = new List<MeterValue>();

            if (At.EVSE.StartTimestamp is DateTimeOffset start)
                values.Add(EnergyOf(At.EVSE, start, At.EVSE.MeterStartValue, ReadingContext.TransactionBegin, SignsAlignedValues));

            if (!Has(SampledData?.TxEndedMeasurands))
                values.Add(EnergyOf(At.EVSE, Step.Timestamp, At.EVSE.MeterStopValue, ReadingContext.TransactionEnd, SignsAlignedValues));

            return values;

        }

        #endregion

    }

}
