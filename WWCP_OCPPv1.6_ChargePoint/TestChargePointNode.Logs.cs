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

using System.Globalization;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// The logs of a charge point, and how the central system gets them: the diagnostics of the
    /// core specification (5.9), and the logs of the security white paper (N01).
    /// </summary>
    public partial class TestChargePointNode
    {

        /// <summary>
        /// The uploads of the logs, where the owner of this node does not answer a GetLog or a
        /// GetDiagnostics itself. There is one at a time, whichever of both asked for it.
        /// </summary>
        public LogUploads LogUploads { get; }


        #region (private) NoteDownWhatIsSaid()

        /// <summary>
        /// The diagnostics are what was said between the central system and this node: which
        /// message it was, but nothing of what was in it.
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

            var answer = LogUploads.Accept(
                             Request.Log.RemoteLocation.ToString(),
                             false,
                             StationLog.FileNameOf(Id.ToString(), Request.LogType.ToString(), Request.LogRequestId, Now),
                             FileOf(
                                 Request.LogType == LogTypes.SecurityLog,
                                 Request.Log.OldestTimestamp,
                                 Request.Log.LatestTimestamp
                             ),
                             Request.Retries,
                             Request.RetryInterval,
                             progress => {

                                 Note(Request.LogType.ToString(), progress);

                                 return SendLogStatus(
                                            progress.Status switch {
                                                LogUploadStatus.Uploading              => UploadLogStatus.Uploading,
                                                LogUploadStatus.Uploaded               => UploadLogStatus.Uploaded,
                                                LogUploadStatus.BadMessage             => UploadLogStatus.BadMessage,
                                                LogUploadStatus.PermissionDenied       => UploadLogStatus.PermissionDenied,
                                                LogUploadStatus.NotSupportedOperation  => UploadLogStatus.NotSupportedOperation,
                                                // OCPP 1.6 has no word for an upload another request cancelled.
                                                _                                      => UploadLogStatus.UploadFailure
                                            },
                                            Request.LogRequestId
                                        );

                             }
                         );

            if (answer.Upload is null)
                return new GetLogResponse(Request, LogStatus.Rejected);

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

        #region (private) AnswerTo(GetDiagnosticsRequest)

        /// <summary>
        /// Upload the diagnostics, once the answer is out. Without a file name there are none.
        /// </summary>
        private GetDiagnosticsResponse AnswerTo(GetDiagnosticsRequest Request)
        {

            Task Tell(LogUploadProgress Progress)
            {

                Note("diagnostics", Progress);

                return SendDiagnosticsStatus(
                           Progress.Status switch {
                               LogUploadStatus.Uploading  => DiagnosticsStatus.Uploading,
                               LogUploadStatus.Uploaded   => DiagnosticsStatus.Uploaded,
                               _                          => DiagnosticsStatus.UploadFailed
                           }
                       );

            }

            var file    = FileOf(false, Request.StartTime, Request.StopTime);

            var answer  = LogUploads.Accept(
                              Request.Location,
                              true,
                              StationLog.FileNameOf(Id.ToString(), "Diagnostics", null, Now),
                              file,
                              Request.Retries,
                              Request.RetryInterval,
                              Tell
                          );

            if (answer.Upload is not null)
                AfterTheResponse(Request, answer.Upload);

            // There is no other way to say that it does not work to this place.
            else if (file is not null)
                AfterTheResponse(Request, () => Tell(new LogUploadProgress(LogUploadStatus.UploadFailure, answer.ReasonCode, answer.Info)));

            return new GetDiagnosticsResponse(Request, answer.FileName);

        }

        #endregion

        #region (private) FileOf(OnlySecurity, Oldest, Latest) / Note(What, Progress)

        private Byte[]? FileOf(Boolean          OnlySecurity,
                               DateTimeOffset?  Oldest,
                               DateTimeOffset?  Latest)

            => StationLog.Entries(OnlySecurity, Oldest, Latest) is { Count: > 0 } entries
                   ? StationLog.FileOf(entries)
                   : null;

        private void Note(String             What,
                          LogUploadProgress  Progress)

            => StationLog.Add($"The upload of the {What}: {Progress.Status}{(Progress.Info is null ? "" : $", {Progress.Info}")}");

        #endregion

    }

}
