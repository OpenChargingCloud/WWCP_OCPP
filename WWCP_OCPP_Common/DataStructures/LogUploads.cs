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

using System.Net;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

using org.GraphDefined.Vanaheimr.Illias;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    #region (enum) LogUploadStatus

    /// <summary>
    /// How the upload of a log goes.
    /// </summary>
    public enum LogUploadStatus
    {

        /// <summary>
        /// It has begun.
        /// </summary>
        Uploading,

        /// <summary>
        /// The file is there.
        /// </summary>
        Uploaded,

        /// <summary>
        /// It has failed, for no reason there is a better word for.
        /// </summary>
        UploadFailure,

        /// <summary>
        /// The server did not understand it.
        /// </summary>
        BadMessage,

        /// <summary>
        /// The server does not allow it.
        /// </summary>
        PermissionDenied,

        /// <summary>
        /// The server takes no uploads like this one.
        /// </summary>
        NotSupportedOperation,

        /// <summary>
        /// Another request has taken its place.
        /// </summary>
        Canceled

    }

    #endregion

    #region (record) LogUploadProgress / LogUploadAnswer

    /// <summary>
    /// What is told about the upload of a log.
    /// </summary>
    /// <param name="Status">How it goes.</param>
    /// <param name="ReasonCode">A reason code of OCPP 2.1, where there is one.</param>
    /// <param name="Info">What went wrong.</param>
    public sealed record LogUploadProgress(LogUploadStatus  Status,
                                           String?          ReasonCode   = null,
                                           String?          Info         = null);

    /// <summary>
    /// What to answer to a request for a log.
    /// </summary>
    /// <param name="FileName">The name of the file, or null where the request is rejected.</param>
    /// <param name="CancelsAnother">Whether an upload that was going on is cancelled for this one.</param>
    /// <param name="Upload">The upload: to be started once the answer is out.</param>
    /// <param name="ReasonCode">Why the request is rejected.</param>
    /// <param name="Info">Why the request is rejected, in words.</param>
    public sealed record LogUploadAnswer(String?      FileName,
                                         Boolean      CancelsAnother   = false,
                                         Func<Task>?  Upload           = null,
                                         String?      ReasonCode       = null,
                                         String?      Info             = null);

    #endregion


    /// <summary>
    /// Uploads the logs of a charging station or a charge point to an HTTP(S) server, one at a time
    /// (OCPP 2.1, N01; OCPP 1.6, 5.9; OCPP 1.6 security white paper, N01).
    /// </summary>
    /// <param name="Clock">The timers used.</param>
    /// <param name="TrustedRoots">The root certificates to believe besides those of the operating system: those of the back end (N01.FR.15, N01.FR.16).</param>
    public sealed class LogUploads(TimeProvider                          Clock,
                                   Func<IEnumerable<X509Certificate2>>?  TrustedRoots   = null)
    {

        #region (class) AnUpload

        private sealed class AnUpload
        {
            public readonly CancellationTokenSource  Cancellation   = new();
            public readonly TaskCompletionSource     Ended          = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public volatile Boolean                  HasBegun;
        }

        #endregion

        #region Data

        /// <summary>
        /// From this size on the server is asked first whether it wants to have the file (N01.FR.22).
        /// </summary>
        public const Int32 AskFirstFrom = 1024 * 1024;

        private readonly Lock       ongoingLock   = new();
        private          AnUpload?  ongoing;

        #endregion

        #region Properties

        /// <summary>
        /// The longest one attempt may take.
        /// </summary>
        public TimeSpan                              AttemptTimeout               { get; set; }  = TimeSpan.FromMinutes(5);

        /// <summary>
        /// How long to wait before the next attempt, where the back end wants some, but does not say this.
        /// </summary>
        public TimeSpan                              DefaultRetryInterval         { get; set; }  = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Whether to believe the TLS certificate of a server, where somebody else decides about this.
        /// </summary>
        public RemoteCertificateValidationCallback?  RemoteCertificateValidator   { get; set; }

        #endregion


        #region Accept(Location, IsADirectory, FileName, File, Retries, RetryInterval, Tell)

        /// <summary>
        /// What to answer to a request for a log. An upload that is going on is cancelled.
        /// </summary>
        /// <param name="Location">Where to upload the log to.</param>
        /// <param name="IsADirectory">Whether this is always a directory. Otherwise it is one where it ends with a slash, and the file itself where it does not (N01.FR.21, N01.FR.29).</param>
        /// <param name="FileName">The name of the file, where the location does not say it.</param>
        /// <param name="File">The log, or null where there is none.</param>
        /// <param name="Retries">How often to try again.</param>
        /// <param name="RetryInterval">How long to wait before.</param>
        /// <param name="Tell">Tell the back end how it goes.</param>
        public LogUploadAnswer Accept(String                         Location,
                                      Boolean                        IsADirectory,
                                      String                         FileName,
                                      Byte[]?                        File,
                                      Byte?                          Retries,
                                      TimeSpan?                      RetryInterval,
                                      Func<LogUploadProgress, Task>  Tell)
        {

            if (!Uri.TryCreate(Location, UriKind.Absolute, out var url) || url.Host.Length == 0)
                return new (null, ReasonCode: "InvalidURL",         Info: "The location is no URL.");

            if (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps)
                return new (null, ReasonCode: "UnsupportedParam",   Info: "Logs are uploaded to http:// and https:// locations only.");

            // N01.FR.05
            if (File is null)
                return new (null, ReasonCode: "NotFound",           Info: "There is no such log, or nothing in it.");

            #region Where to, and what it is called there

            var fileName = Uri.UnescapeDataString(url.Segments.LastOrDefault() ?? "").Trim('/');

            if (Location.EndsWith('/'))
            {
                url       = new Uri(Location + Uri.EscapeDataString(FileName));
                fileName  = FileName;
            }

            else if ((IsADirectory || url.AbsolutePath == "/") && url.Query.Length == 0)
            {
                url       = new Uri(Location + "/" + Uri.EscapeDataString(FileName));
                fileName  = FileName;
            }

            else if (fileName.Length == 0)
                fileName  = FileName;

            #endregion

            var mine = new AnUpload();
            AnUpload? before;

            lock (ongoingLock)
            {
                before   = ongoing;
                ongoing  = mine;
            }

            before?.Cancellation.Cancel();

            return new (
                       fileName,
                       before is not null,
                       () => Upload(mine, before, url, File, Retries ?? 0, RetryInterval ?? DefaultRetryInterval, Tell)
                   );

        }

        #endregion

        #region (private) Upload(Mine, Before, URL, File, Retries, RetryInterval, Tell)

        private async Task Upload(AnUpload                       Mine,
                                  AnUpload?                      Before,
                                  Uri                            URL,
                                  Byte[]                         File,
                                  Byte                           Retries,
                                  TimeSpan                       RetryInterval,
                                  Func<LogUploadProgress, Task>  Tell)
        {

            Mine.HasBegun = true;

            try
            {

                // The end of the one before is told first.
                if (Before?.HasBegun == true)
                    await Before.Ended.Task;

                var result = new LogUploadProgress(LogUploadStatus.Canceled);

                try
                {

                    Mine.Cancellation.Token.ThrowIfCancellationRequested();

                    await Told(Tell, new (LogUploadStatus.Uploading));

                    // What does not work is tried again, whatever it was: this is what the back end
                    // asked for. Only the last failure is told (N01.FR.10).
                    for (var attempt = 0; ; attempt++)
                    {

                        result = await Attempt(URL, File, Mine.Cancellation.Token);

                        if (result.Status == LogUploadStatus.Uploaded || attempt >= Retries)
                            break;

                        await Task.Delay(RetryInterval, Clock, Mine.Cancellation.Token);

                    }

                }
                catch (OperationCanceledException) when (Mine.Cancellation.IsCancellationRequested)
                {
                    result = new (LogUploadStatus.Canceled);
                }

                // Nothing is going on any more for whoever is told of its end.
                lock (ongoingLock)
                {
                    if (ReferenceEquals(ongoing, Mine))
                        ongoing = null;
                }

                await Told(Tell, result);

            }
            finally
            {
                Mine.Ended.TrySetResult();
            }

        }

        /// <summary>
        /// A back end that can not be told does not end an upload.
        /// </summary>
        private static async Task Told(Func<LogUploadProgress, Task>  Tell,
                                       LogUploadProgress              Progress)
        {
            try
            {
                await Tell(Progress);
            }
            catch (Exception e)
            {
                DebugX.LogException(e, $"Telling how the upload of a log goes ({Progress.Status})");
            }
        }

        #endregion

        #region (private) Attempt(URL, File, CancellationToken)

        private async Task<LogUploadProgress> Attempt(Uri                URL,
                                                      Byte[]             File,
                                                      CancellationToken  CancellationToken)
        {

            try
            {

                using var timeout  = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
                timeout.CancelAfter(AttemptTimeout);

                using var handler  = new SocketsHttpHandler {
                                         AllowAutoRedirect  = false,          // N01.FR.30
                                         UseCookies         = false
                                     };

                handler.SslOptions.RemoteCertificateValidationCallback = RemoteCertificateValidator ?? Believe;

                using var client   = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };

                using var request  = new HttpRequestMessage(HttpMethod.Put, URL) {
                                         Content = new ByteArrayContent(File)
                                     };

                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

                if (File.Length > AskFirstFrom)
                    request.Headers.ExpectContinue = true;

                // N01.FR.25
                if (URL.UserInfo.Length > 0)
                    request.Headers.Authorization = new AuthenticationHeaderValue(
                                                        "Basic",
                                                        Convert.ToBase64String(Encoding.UTF8.GetBytes(LoginOf(URL.UserInfo)))
                                                    );

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);

                var info = $"The server answered with {(Int32) response.StatusCode}.";

                return (Int32) response.StatusCode switch {
                           >= 200 and < 300  => new (LogUploadStatus.Uploaded),
                           >= 300 and < 400  => new (LogUploadStatus.UploadFailure, "RedirectNotAllowed", info),
                           400               => new (LogUploadStatus.BadMessage,            Info: info),
                           401 or 403        => new (LogUploadStatus.PermissionDenied,      Info: info),
                           405 or 501        => new (LogUploadStatus.NotSupportedOperation, Info: info),
                           _                 => new (LogUploadStatus.UploadFailure,         Info: info)
                       };

            }
            catch (OperationCanceledException) when (!CancellationToken.IsCancellationRequested)
            {
                return new (LogUploadStatus.UploadFailure, Info: "The server took too long.");
            }
            catch (Exception e) when (e is HttpRequestException or IOException)
            {
                return new (LogUploadStatus.UploadFailure, Info: e.Message);
            }

        }

        /// <summary>
        /// The login and the password of a URL. A colon can be part of the password, but not of the login.
        /// </summary>
        private static String LoginOf(String UserInfo)
        {

            var colon = UserInfo.IndexOf(':');

            return colon < 0
                       ? Uri.UnescapeDataString(UserInfo) + ":"
                       : Uri.UnescapeDataString(UserInfo[..colon]) + ":" + Uri.UnescapeDataString(UserInfo[(colon + 1)..]);

        }

        #endregion

        #region (private) Believe(Sender, Certificate, Chain, Errors)

        /// <summary>
        /// Whether to believe the certificate of a server: where the operating system does, or where
        /// it comes from one of the trusted roots.
        /// </summary>
        private Boolean Believe(Object            Sender,
                                X509Certificate?  Certificate,
                                X509Chain?        Chain,
                                SslPolicyErrors   Errors)
        {

            if (Errors == SslPolicyErrors.None)
                return true;

            // Nobody else may vouch for another name.
            if (Errors != SslPolicyErrors.RemoteCertificateChainErrors || Certificate is null)
                return false;

            var roots = TrustedRoots?.Invoke().ToArray() ?? [];

            if (roots.Length == 0)
                return false;

            using var chain = new X509Chain();

            chain.ChainPolicy.TrustMode       = X509ChainTrustMode.CustomRootTrust;
            chain.ChainPolicy.RevocationMode  = X509RevocationMode.NoCheck;
            chain.ChainPolicy.CustomTrustStore. AddRange(roots);
            chain.ChainPolicy.ApplicationPolicy.Add(new Oid("1.3.6.1.5.5.7.3.1"));

            // What the server sent along.
            foreach (var element in Chain?.ChainPolicy.ExtraStore ?? [])
                chain.ChainPolicy.ExtraStore.Add(element);

            foreach (var element in Chain?.ChainElements ?? Enumerable.Empty<X509ChainElement>())
                chain.ChainPolicy.ExtraStore.Add(element.Certificate);

            using var certificate = X509CertificateLoader.LoadCertificate(Certificate.GetRawCertData());

            return chain.Build(certificate);

        }

        #endregion

    }

}
