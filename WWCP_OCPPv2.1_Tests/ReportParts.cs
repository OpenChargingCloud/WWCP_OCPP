/*
 * Copyright (c) 2014-2025 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using NUnit.Framework;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPPv2_1.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests
{

    /// <summary>
    /// The parts of a report, as the CSMS receives them.
    /// </summary>
    /// <remarks>
    /// A report comes in as many NotifyReport requests as it needs, each one
    /// sent when the one before it was answered. How long all of them take
    /// says how many there are and how busy the machine is, not whether the
    /// report is all right. So what is limited is the silence between two
    /// parts, not the time of the whole report.
    /// </remarks>
    public static class ReportParts
    {

        #region Data

        /// <summary>
        /// How long no further part may come before the report is given up.
        /// </summary>
        private static readonly TimeSpan  MaxSilence   = TimeSpan.FromSeconds(30);

        /// <summary>
        /// How long a report may take at all, should its parts never end.
        /// </summary>
        private static readonly TimeSpan  MaxDuration  = TimeSpan.FromMinutes(3);

        #endregion


        #region Complete(Parts)

        /// <summary>
        /// Wait for all parts of a report, and return all of its report data.
        /// </summary>
        /// <param name="Parts">The parts received so far, still being added to.</param>
        public static async Task<List<ReportData>> Complete(ConcurrentList<NotifyReportRequest> Parts)
        {

            var total    = Stopwatch.StartNew();
            var silence  = Stopwatch.StartNew();
            var seen     = 0;

            while (!AreComplete(Parts) &&
                   silence.Elapsed < MaxSilence &&
                   total.  Elapsed < MaxDuration)
            {

                await Task.Delay(20);

                if (Parts.Count != seen)
                {
                    seen = Parts.Count;
                    silence.Restart();
                }

            }

            Assert.That(AreComplete(Parts),
                        Is.True,
                        $"The report is not complete: {Parts.Count} part(s) came within {total.Elapsed.TotalSeconds:F1} s, " +
                        $"the last of them {silence.Elapsed.TotalSeconds:F1} s ago, " +
                        $"{(Parts.Any(part => part.ToBeContinued != true) ? "with" : "without")} the one that ends it!");

            return [.. Parts.OrderBy(part => part.SequenceNumber).SelectMany(part => part.ReportData)];

        }

        #endregion

        #region (private static) AreComplete(Parts)

        /// <summary>
        /// Whether the part that ends the report is there, and every one before it.
        /// </summary>
        private static Boolean AreComplete(ConcurrentList<NotifyReportRequest> Parts)

            => Parts.Any(part => part.ToBeContinued != true) &&
               Parts.Count == Parts.Max(part => part.SequenceNumber) + 1;

        #endregion

    }

}
