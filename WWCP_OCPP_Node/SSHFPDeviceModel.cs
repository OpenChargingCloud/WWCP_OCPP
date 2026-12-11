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

using System.Diagnostics.CodeAnalysis;

using Newtonsoft.Json.Linq;

using cloud.charging.open.protocols.WWCP.Node.SecureShell;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The three variables of SSHFP that every component holding the pins of
    /// an SSH client has - SSHFP, SSHFPUpdates and SSHFPHostKeyPins (white
    /// paper "SSH Host Key Fingerprints in the DNS", section 9) -, read from
    /// and written into the JSON of the node's entries: "sshfp",
    /// "sshfpUpdates" and "sshfpHostKeyPins".
    /// </summary>
    /// <remarks>
    /// The pins adopted from SSHFP records are written by the node alone: a
    /// CSMS may clear them, so that the next connection adopts anew, and
    /// nothing else. An entry written without them keeps them - see
    /// <see cref="Write"/>.
    /// </remarks>
    public static class SSHFPDeviceModel
    {

        #region Keys

        /// <summary>The level, as the node writes it: "off", "any", "resolver", "dnssec"; left out for the default.</summary>
        public const String LevelKey    = "sshfp";

        /// <summary>The update mode, as the node writes it: "keep", "follow", "followAndReport"; left out for the default.</summary>
        public const String UpdatesKey  = "sshfpUpdates";

        /// <summary>The host keys adopted from SSHFP records.</summary>
        public const String PinsKey     = "sshfpHostKeyPins";

        /// <summary>The names of the three variables, as every component has them.</summary>
        public static readonly String[] Variables = [ "SSHFP", "SSHFPUpdates", "SSHFPHostKeyPins" ];

        #endregion


        #region Reading: LevelOf / UpdatesOf / PinsOf / ValueOf

        /// <summary>
        /// The level of an entry as the Device Model shows it - "Off", "Any",
        /// "Resolver" or "DNSSEC" -, the default where it says none.
        /// </summary>
        public static String LevelOf(JToken? Entry)

            => ParsedLevelOf(Entry).AsOption();

        /// <summary>
        /// The update mode of an entry as the Device Model shows it - "Keep",
        /// "Follow" or "FollowAndReport" -, the default where it says none.
        /// </summary>
        public static String UpdatesOf(JToken? Entry)

            => ParsedUpdatesOf(Entry).AsOption();

        /// <summary>
        /// The host keys an entry adopted from SSHFP records, comma separated;
        /// "" for none.
        /// </summary>
        public static String PinsOf(JToken? Entry)

            => String.Join(",", AdoptedPinsOf(Entry));

        /// <summary>
        /// The value of one of the three variables of an entry; null where the
        /// variable is none of them.
        /// </summary>
        public static String? ValueOf(String   Variable,
                                      JToken?  Entry)

            => Variable switch {
                   "SSHFP"             => LevelOf  (Entry),
                   "SSHFPUpdates"      => UpdatesOf(Entry),
                   "SSHFPHostKeyPins"  => PinsOf   (Entry),
                   _                   => null
               };

        /// <summary>
        /// The level an entry says, the default where it says none or one that
        /// is not one.
        /// </summary>
        public static SSHFPLevel ParsedLevelOf(JToken? Entry)

            => (Entry as JObject)?[LevelKey]?.Type == JTokenType.String &&
               SSHFPExtensions.TryParse(Entry![LevelKey]!.Value<String>(), out SSHFPLevel level)
                   ? level
                   : SSHFPExtensions.DefaultLevel;

        /// <summary>
        /// The update mode an entry says, the default where it says none.
        /// </summary>
        public static SSHFPUpdates ParsedUpdatesOf(JToken? Entry)

            => (Entry as JObject)?[UpdatesKey]?.Type == JTokenType.String &&
               SSHFPExtensions.TryParse(Entry![UpdatesKey]!.Value<String>(), out SSHFPUpdates updates)
                   ? updates
                   : SSHFPExtensions.DefaultUpdates;

        /// <summary>
        /// The host keys an entry adopted from SSHFP records.
        /// </summary>
        public static IReadOnlyList<String> AdoptedPinsOf(JToken? Entry)

            => (Entry as JObject)?[PinsKey] is JArray pins
                   ? [.. pins.Values<String>().OfType<String>()]
                   : [];

        #endregion

        #region Writing: Settings / TrySet / Write / MayName

        /// <summary>
        /// What a change of the Device Model makes of the three variables of
        /// one entry: the level and the update mode as the node writes them,
        /// null for the default, and whether the adopted pins are cleared.
        /// </summary>
        public sealed class Settings
        {

            /// <summary>The level as the node writes it; null for the default.</summary>
            public String?                Level        { get; private set; }

            /// <summary>The update mode as the node writes it; null for the default.</summary>
            public String?                Updates      { get; private set; }

            /// <summary>The host keys adopted before, as the entry said them.</summary>
            public IReadOnlyList<String>  AdoptedPins  { get; private set; } = [];

            /// <summary>Whether a CSMS cleared the adopted pins.</summary>
            public Boolean                PinsCleared  { get; private set; }

            /// <summary>
            /// The settings of the given entry - an "ssh" object of a time or
            /// name server, an SSH peer, or a connection.
            /// </summary>
            public static Settings Of(JToken? Entry)
            {

                var level    = ParsedLevelOf  (Entry);
                var updates  = ParsedUpdatesOf(Entry);

                return new Settings {
                           Level        = level   == SSHFPExtensions.DefaultLevel   ? null : level.  AsText(),
                           Updates      = updates == SSHFPExtensions.DefaultUpdates ? null : updates.AsText(),
                           AdoptedPins  = AdoptedPinsOf(Entry)
                       };

            }

            /// <summary>
            /// The same settings, for a change that may be refused.
            /// </summary>
            public Settings Clone()

                => new () {
                       Level        = Level,
                       Updates      = Updates,
                       AdoptedPins  = AdoptedPins,
                       PinsCleared  = PinsCleared
                   };

            /// <summary>
            /// Nothing of SSHFP any more: what an entry that no longer goes over
            /// SSH, or shares its connection, is left with - the node keeps no
            /// adopted pins for such an entry.
            /// </summary>
            public void Reset()
            {
                Level        = null;
                Updates      = null;
                PinsCleared  = false;
                AdoptedPins  = [];
            }

            /// <summary>
            /// The level, parsed.
            /// </summary>
            public SSHFPLevel ParsedLevel

                => SSHFPExtensions.TryParse(Level, out SSHFPLevel level) ? level : SSHFPExtensions.DefaultLevel;

            /// <summary>
            /// Whether SSHFP records may name the host key of a server dialled
            /// by the given name or address: SSHFP is not off, and the server is
            /// dialled by a name that can have records - as the node checks an
            /// entry before it stores it (NTSServerSSH.CanBeBelievedAt).
            /// </summary>
            public Boolean MayName(String? Host)

                => ParsedLevel != SSHFPLevel.Off &&
                   Host is not null && SSHFPRules.HasRecords(Host);

            /// <summary>
            /// Set one of the three variables; false with the reason where the
            /// value is none it takes, or the variable is none of them - see
            /// <see cref="IsOne(String)"/>.
            /// </summary>
            /// <param name="Variable">The variable, in any case.</param>
            /// <param name="Value">Its value.</param>
            /// <param name="Where">The variable as a sentence names it.</param>
            /// <param name="Problem">Why it was not set.</param>
            public Boolean TrySet(String                            Variable,
                                  String                            Value,
                                  String                            Where,
                                  [NotNullWhen(false)] out String?  Problem)
            {

                Problem = null;

                switch (Variable.ToLowerInvariant())
                {

                    case "sshfp":
                        if (!SSHFPExtensions.TryParse(Value, out SSHFPLevel level))
                        {
                            Problem = $"{Where}: '{Value}' is no level of SSHFP, which are Off, Any, Resolver and DNSSEC.";
                            return false;
                        }
                        Level = level == SSHFPExtensions.DefaultLevel ? null : level.AsText();
                        return true;

                    case "sshfpupdates":
                        if (!SSHFPExtensions.TryParse(Value, out SSHFPUpdates updates))
                        {
                            Problem = $"{Where}: '{Value}' is no update mode of SSHFP, which are Keep, Follow and FollowAndReport.";
                            return false;
                        }
                        Updates = updates == SSHFPExtensions.DefaultUpdates ? null : updates.AsText();
                        return true;

                    // Adopted pins come from the DNS: they are cleared, so that
                    // the next connection adopts anew, and nothing else. Pins
                    // somebody chooses go where configured pins go.
                    case "sshfphostkeypins":
                        if (Value.Trim().Length > 0)
                        {
                            Problem = $"{Where} is written by the station from SSHFP records, and is only cleared: an empty value " +
                                       "has the next connection adopt anew; a host key of your own goes where the configured host keys go.";
                            return false;
                        }
                        PinsCleared  = true;
                        AdoptedPins  = [];
                        return true;

                    default:
                        Problem = $"{Where} is no variable of SSHFP.";
                        return false;

                }

            }

            /// <summary>
            /// Write the settings into an entry: the level and the update mode
            /// where they are not the default, and the adopted pins only where
            /// a CSMS cleared them - an entry written without them keeps those
            /// the node adopted meanwhile.
            /// </summary>
            public void Write(JObject Entry)
            {

                Entry.Remove(LevelKey);
                Entry.Remove(UpdatesKey);
                Entry.Remove(PinsKey);

                if (Level   is not null)
                    Entry[LevelKey]    = Level;

                if (Updates is not null)
                    Entry[UpdatesKey]  = Updates;

                if (PinsCleared)
                    Entry[PinsKey]     = new JArray();

            }

        }

        /// <summary>
        /// Whether the given variable is one of the three, in any case.
        /// </summary>
        public static Boolean IsOne(String Variable)

            => Variable.ToLowerInvariant() is "sshfp" or "sshfpupdates" or "sshfphostkeypins";

        #endregion

    }

}
