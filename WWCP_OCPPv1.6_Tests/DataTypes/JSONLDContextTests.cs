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

using System.Reflection;

using NUnit.Framework;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPPv1_6.CP;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.DataTypes
{

    /// <summary>
    /// The JSON-LD context of a message chooses the rules it is signed and verified by, and is signed with it. So it
    /// has to be a context of this version of OCPP, and that of the message itself.
    /// </summary>
    [TestFixture]
    public class JSONLDContextTests
    {

        #region Data

        /// <summary>
        /// Everything of the OCPP 1.6 assembly that has a JSON-LD context, with this context.
        /// </summary>
        private static IEnumerable<(Type Type, String Context)> Contexts

            => typeof(HeartbeatRequest).Assembly.GetTypes().
                   Where  (type => !type.ContainsGenericParameters).
                   SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).
                                           Where (one => one.FieldType == typeof(JSONLDContext)).
                                           Select(one => (type, one.GetValue(null)!.ToString()!))).
                   OrderBy(one => one.type.FullName);

        #endregion


        #region NoContext_IsOfAnotherVersion()

        [Test]
        public void NoContext_IsOfAnotherVersion()
        {

            var contexts = Contexts.ToArray();

            // An empty list would have nothing to complain about.
            Assert.That(contexts, Has.Length.GreaterThan(100));

            // Those that both versions share name none.
            Assert.That(contexts.Where (one => one.Context.Contains("/ocpp/v") && !one.Context.Contains("/ocpp/v1.6/")).
                                 Select(one => $"{one.Type.Name}: {one.Context}"),
                        Is.Empty);

        }

        #endregion

        #region EveryContext_NamesItsMessage()

        [Test]
        public void EveryContext_NamesItsMessage()
        {

            var messages = Contexts.Where(one => one.Type.Name.EndsWith("Request")  ||
                                                 one.Type.Name.EndsWith("Response") ||
                                                 one.Type.Name.EndsWith("Message")).ToArray();

            Assert.That(messages, Has.Length.GreaterThan(100));

            Assert.That(messages.Where (one => !IsNameOf(one.Context[(one.Context.LastIndexOf('/') + 1)..], one.Type)).
                                 Select(one => $"{one.Type.Name}: {one.Context}"),
                        Is.Empty);

            // "NTSKERequest" is "ntsKERequest", so only the first letter has to be a small one.
            static Boolean IsNameOf(String Name, Type Type)
                => Name.Equals(Type.Name, StringComparison.OrdinalIgnoreCase) && Char.IsLower(Name[0]);

        }

        #endregion

    }

}
