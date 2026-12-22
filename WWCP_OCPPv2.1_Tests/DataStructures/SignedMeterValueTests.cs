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

using NUnit.Framework;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.DataStructures
{

    /// <summary>
    /// Two signed meter values are the same where their document, their
    /// methods and their public key are.
    /// </summary>
    [TestFixture]
    public class SignedMeterValueTests
    {

        #region TwoValues_AreTheSame_ByTheirPublicKeyToo()

        /// <summary>
        /// The public key is compared with the public key - it once was
        /// compared with the encoding method, so that two values with the same
        /// key were not the same, and two with different keys could not be
        /// told apart.
        /// </summary>
        [Test]
        public void TwoValues_AreTheSame_ByTheirPublicKeyToo()
        {

            var value         = new SignedMeterValue("OCMF|{}|{}", "OCMF", "", "b2NhOmJhc2UxNjphc24xOjMwNTk=");
            var same          = new SignedMeterValue("OCMF|{}|{}", "OCMF", "", "b2NhOmJhc2UxNjphc24xOjMwNTk=");
            var anotherKey    = new SignedMeterValue("OCMF|{}|{}", "OCMF", "", "b2NhOmJhc2UxNjphc24xOjMwNWE=");
            var noKey         = new SignedMeterValue("OCMF|{}|{}", "OCMF", "");

            Assert.That(value.Equals(same),        Is.True);
            Assert.That(value == same,             Is.True);
            Assert.That(value.Equals(anotherKey),  Is.False);
            Assert.That(value != anotherKey,       Is.True);
            Assert.That(value.Equals(noKey),       Is.False);

        }

        #endregion

    }

}
