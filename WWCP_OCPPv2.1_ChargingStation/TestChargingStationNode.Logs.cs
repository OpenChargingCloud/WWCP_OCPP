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

using System.Globalization;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The logs of a charging station, and how the CSMS gets them (N01).
    /// </summary>
    public partial class TestChargingStationNode
    {

        /// <summary>
        /// The uploads of the logs, where the owner of this node does not answer a GetLog itself.
        /// </summary>
        public LogUploads LogUploads { get; }


        #region (private) NoteDownWhatIsSaid()

        /// <summary>
        /// The diagnostics are what was said between the CSMS and this node: which message it was,
        /// but nothing of what was in it.
        /// </summary>
        private void NoteDownWhatIsSaid()
        {

            Task Note(String Message)
            {
                StationLog.Add(Message);
                return Task.CompletedTask;
            }

            OCPP.IN. OnJSONRequestMessageReceived       += (timestamp, sender, connection, message,         ct) => Note($"{message.Action} received ({message.RequestId})");
            OCPP.IN. OnBinaryRequestMessageReceived     += (timestamp, sender, connection, message,         ct) => Note($"{message.Action} received ({message.RequestId})");
            OCPP.IN. OnJSONRequestErrorMessageReceived  += (timestamp, sender, connection, message,         ct) => Note($"{message.ErrorCode} received ({message.RequestId})");

            OCPP.OUT.OnJSONRequestMessageSent           += (timestamp, sender, connection, message, result, ct) => Note($"{message.Action} sent ({message.RequestId}): {result}");
            OCPP.OUT.OnBinaryRequestMessageSent         += (timestamp, sender, connection, message, result, ct) => Note($"{message.Action} sent ({message.RequestId}): {result}");
            OCPP.OUT.OnJSONRequestErrorMessageSent      += (timestamp, sender, connection, message, result, ct) => Note($"{message.ErrorCode} sent ({message.RequestId}): {result}");

        }

        #endregion

        #region (private) AnswerTo(GetLogRequest)

        /// <summary>
        /// Upload a log, once the answer is out.
        /// </summary>
        private GetLogResponse AnswerTo(GetLogRequest Request)
        {

            // There is no DataCollector.
            var entries  = Request.LogType == LogType.DiagnosticsLog || Request.LogType == LogType.SecurityLog
                               ? StationLog.Entries(
                                     Request.LogType == LogType.SecurityLog,
                                     Request.Log.OldestTimestamp,
                                     Request.Log.LatestTimestamp
                                 )
                               : [];

            var answer   = LogUploads.Accept(
                               Request.Log.RemoteLocation.ToString(),
                               false,
                               StationLog.FileNameOf(Id.ToString(), Request.LogType.ToString(), Request.LogRequestId, Now),
                               entries.Count > 0
                                   ? StationLog.FileOf(entries)
                                   : null,
                               Request.Retries,
                               Request.RetryInterval,
                               progress => TellOf(Request, progress)
                           );

            if (answer.Upload is null)
                return new GetLogResponse(
                           Request,
                           LogStatus.Rejected,
                           StatusInfo:  new StatusInfo(answer.ReasonCode!, answer.Info)
                       );

            AfterTheResponse(Request, answer.Upload);

            return new GetLogResponse(
                       Request,
                       answer.CancelsAnother
                           ? LogStatus.AcceptedCanceled
                           : LogStatus.Accepted,
                       answer.FileName
                   );

        }

        #endregion

        #region (private) TellOf(Request, Progress)

        /// <summary>
        /// Tell whoever asked for a log how its upload goes.
        /// </summary>
        private Task TellOf(GetLogRequest      Request,
                            LogUploadProgress  Progress)
        {

            var status = Progress.Status switch {
                             LogUploadStatus.Uploading              => UploadLogStatus.Uploading,
                             LogUploadStatus.Uploaded               => UploadLogStatus.Uploaded,
                             LogUploadStatus.BadMessage             => UploadLogStatus.BadMessage,
                             LogUploadStatus.PermissionDenied       => UploadLogStatus.PermissionDenied,
                             LogUploadStatus.NotSupportedOperation  => UploadLogStatus.NotSupportedOperation,
                             LogUploadStatus.Canceled               => UploadLogStatus.AcceptedCanceled,
                             _                                      => UploadLogStatus.UploadFailure
                         };

            StationLog.Add($"The upload of the {Request.LogType} ({Request.LogRequestId.ToString(CultureInfo.InvariantCulture)}): {status}{(Progress.Info is null ? "" : $", {Progress.Info}")}");

            // The end of a cancelled upload must not hide that the next one is going on.
            if (Progress.Status != LogUploadStatus.Canceled || lastLogStatus?.RequestId == Request.LogRequestId)
                lastLogStatus = (status, Request.LogRequestId);

            return OCPP.OUT.LogStatusNotification(
                       new LogStatusNotificationRequest(
                           Request.NetworkPath.Source.IsNullOrEmpty
                               ? SourceRouting.CSMS
                               : SourceRouting.To(Request.NetworkPath.Source),
                           status,
                           Request.LogRequestId,
                           StatusInfo:  Progress.ReasonCode is null
                                            ? null
                                            : new StatusInfo(Progress.ReasonCode, Progress.Info)
                       )
                   );

        }

        #endregion

    }

}
