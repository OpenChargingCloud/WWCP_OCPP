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

using System.Text;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// What a node wants to know again when its process starts the next time: one JSON object in one
    /// file. It is written beside it first and moved over it, so that a crash leaves the old one or
    /// the new one, and never half of one.
    /// </summary>
    /// <param name="Path">The file.</param>
    public sealed class JSONFile(String Path)
    {

        #region Data

        private readonly Object   itsLock   = new();
        private          String?  written;

        #endregion

        #region Properties

        /// <summary>
        /// The file.
        /// </summary>
        public String  Path    { get; } = Path;

        #endregion


        #region Read()

        /// <summary>
        /// What was written, or null where there is nothing yet. A file that cannot be read is
        /// put aside, and not written over.
        /// </summary>
        public JObject? Read()
        {
            lock (itsLock)
            {

                if (!File.Exists(Path))
                    return null;

                try
                {

                    // Strings that look like a time stay strings.
                    using var reader = new JsonTextReader(new StringReader(File.ReadAllText(Path, Encoding.UTF8))) {
                                           DateParseHandling = DateParseHandling.None
                                       };

                    return JObject.Load(reader);

                }
                catch (JsonException e)
                {
                    DebugX.LogException(e, $"'{Path}' cannot be read and is put aside");
                    File.Move(Path, $"{Path}.broken", overwrite: true);
                    return null;
                }

            }
        }

        #endregion

        #region Write(What)

        /// <summary>
        /// Write what there is to say now, unless this is what was written the last time. A disk that
        /// is full or gone is no reason to stop charging.
        /// </summary>
        public void Write(Func<JObject> What)
        {
            lock (itsLock)
            {
                try
                {

                    var text = What().ToString(Formatting.Indented);

                    if (text == written)
                        return;

                    if (System.IO.Path.GetDirectoryName(Path) is String directory && directory.Length > 0)
                        Directory.CreateDirectory(directory);

                    File.WriteAllText(Path + ".new", text, new UTF8Encoding(false));
                    File.Move        (Path + ".new", Path, overwrite: true);

                    written = text;

                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    DebugX.LogException(e, $"'{Path}' cannot be written");
                }
            }
        }

        #endregion

    }

}
