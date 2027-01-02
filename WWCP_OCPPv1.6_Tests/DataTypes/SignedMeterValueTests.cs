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

using NUnit.Framework;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.tests.DataTypes
{

    /// <summary>
    /// Signed meter values of OCPP 1.6 after the OCA paper "Signed Meter Values in OCPP"
    /// v1.0 (2025-02-10): the SignedMeterValueType of OCPP 2.x as a JSON text in the value
    /// of a SampledValue with the format SignedData, the public key of the meter in the OCA
    /// form, and the configuration keys of both.
    /// </summary>
    [TestFixture]
    public class SignedMeterValueTests
    {

        #region Data

        /// <summary>
        /// The hex SubjectPublicKeyInfo of the example in section 5.3 of the paper.
        /// </summary>
        private const String PaperHex      = "3056301006072a8648ce3d020106052b8104000a03420004460a02ba2766d9c44f023ecc0e4e58644a87add1aadd6317e5fe4dccdb29b163a01d8a6297c84bc530f86431e92f8d46ab37830247c05cbd92fac252929e7f61";

        /// <summary>
        /// The base64 of "oca:base16:asn1:" and that hex, as section 5.3 of the paper has it.
        /// </summary>
        private const String PaperOCAKey   = "b2NhOmJhc2UxNjphc24xOjMwNTYzMDEwMDYwNzJhODY0OGNlM2QwMjAxMDYwNTJiODEwNDAwMGEwMzQyMDAwNDQ2MGEwMmJhMjc2NmQ5YzQ0ZjAyM2VjYzBlNGU1ODY0NGE4N2FkZDFhYWRkNjMxN2U1ZmU0ZGNjZGIyOWIxNjNhMDFkOGE2Mjk3Yzg0YmM1MzBmODY0MzFlOTJmOGQ0NmFiMzc4MzAyNDdjMDVjYmQ5MmZhYzI1MjkyOWU3ZjYx";

        /// <summary>
        /// A (shortened) OCMF document, as a meter signs it.
        /// </summary>
        private const String OCMF          = """OCMF|{"FV":"1.0","GI":"GraphDefined Meter","GS":"4711","PG":"T1","RD":[{"TM":"2026-12-13T12:00:00,000+0000 S","TX":"B","RV":1234.5,"RI":"1-b:1.8.0","RU":"kWh","ST":"G"}]}|{"SA":"ECDSA-secp256k1-SHA256","SD":"3045..."}""";

        private static String Base64(String Text)
            => Convert.ToBase64String(Encoding.UTF8.GetBytes(Text));

        #endregion


        #region TheExampleOfThePaper_IsEncodedAndDecoded()

        /// <summary>
        /// The example of section 5.3 of the paper: the hex SubjectPublicKeyInfo is encoded as
        /// the paper encodes it, and decoded back as upper case hex.
        /// </summary>
        [Test]
        public void TheExampleOfThePaper_IsEncodedAndDecoded()
        {

            Assert.Multiple(() => {

                Assert.That(OCAPublicKey.Encode(PaperHex),                         Is.EqualTo(PaperOCAKey));

                Assert.That(OCAPublicKey.TryDecode(PaperOCAKey, out var hex),      Is.True);
                Assert.That(hex,                                                   Is.EqualTo(PaperHex.ToUpperInvariant()));

            });

        }

        #endregion

        #region AKeyPrintedInBase64_IsDecodedAsHex()

        /// <summary>
        /// The printed public key may be base64 as well: "oca:base64:asn1:MFYw...".
        /// </summary>
        [Test]
        public void AKeyPrintedInBase64_IsDecodedAsHex()
        {

            var base64Key = Convert.ToBase64String(Convert.FromHexString(PaperHex));
            var ocaKey    = Base64($"oca:base64:asn1:{base64Key}");

            Assert.That(OCAPublicKey.TryDecode(ocaKey, out var hex), Is.True);
            Assert.That(hex,                                         Is.EqualTo(PaperHex.ToUpperInvariant()));

        }

        #endregion

        #region HexWithSeparatorsAndPrefixes_IsDecodedAsTheSame()

        /// <summary>
        /// Characters that are not hex, a 0x prefix and the case of the hex are ignored, as the
        /// paper says - e.g. a key printed with colons and in upper case.
        /// </summary>
        [Test]
        public void HexWithSeparatorsAndPrefixes_IsDecodedAsTheSame()
        {

            var withColons    = String.Join(":", Enumerable.Range(0, PaperHex.Length / 2).Select(i => PaperHex.Substring(i * 2, 2).ToUpperInvariant()));
            var withPrefixes  = String.Join(" ", Enumerable.Range(0, PaperHex.Length / 2).Select(i => "0x" + PaperHex.Substring(i * 2, 2)));

            Assert.Multiple(() => {

                Assert.That(OCAPublicKey.TryDecode(Base64($"oca:base16:asn1:{withColons}"),    out var hex1), Is.True);
                Assert.That(hex1,                                                                              Is.EqualTo(PaperHex.ToUpperInvariant()));

                Assert.That(OCAPublicKey.TryDecode(Base64($"oca:base16:asn1:0x{PaperHex}"),    out var hex2), Is.True);
                Assert.That(hex2,                                                                              Is.EqualTo(PaperHex.ToUpperInvariant()));

                Assert.That(OCAPublicKey.TryDecode(Base64($"oca:base16:asn1:{withPrefixes}"),  out var hex3), Is.True);
                Assert.That(hex3,                                                                              Is.EqualTo(PaperHex.ToUpperInvariant()));

                Assert.That(OCAPublicKey.TryDecode(Base64($"OCA:BASE16:ASN1:{PaperHex}"),      out var hex4), Is.True);
                Assert.That(hex4,                                                                              Is.EqualTo(PaperHex.ToUpperInvariant()));

            });

        }

        #endregion

        #region Garbage_IsNotAPublicKey()

        /// <summary>
        /// Anything that is not the OCA form is not decoded: no base64, another prefix,
        /// another content type or encoding, too few parts, no key, an odd number of hex digits.
        /// </summary>
        [Test]
        public void Garbage_IsNotAPublicKey()
        {

            Assert.Multiple(() => {

                foreach (var garbage in new String?[] {
                                            null,
                                            "",
                                            "   ",
                                            "not base64 at all!",
                                            PaperHex,
                                            Base64(PaperHex),
                                            Base64($"xyz:base16:asn1:{PaperHex}"),
                                            Base64($"oca:base16:pem:{PaperHex}"),
                                            Base64($"oca:base32:asn1:{PaperHex}"),
                                            Base64($"oca:base16:{PaperHex}"),
                                            Base64("oca:base16:asn1:"),
                                            Base64("oca:base16:asn1:xyz"),
                                            Base64("oca:base16:asn1:305"),
                                            Base64("oca:base64:asn1:!!!")
                                        })
                {
                    Assert.That(OCAPublicKey.TryDecode(garbage, out var hex), Is.False, $"'{garbage}'");
                    Assert.That(hex,                                          Is.Null,  $"'{garbage}'");
                }

            });

        }

        #endregion


        #region ASignedMeterValue_GoesThroughJSONAndTheValueOfASampledValue()

        /// <summary>
        /// A signed meter value as the paper writes it - an empty signing method, as it is in
        /// the OCMF document, and an empty public key, when none is sent - read back as it
        /// was, from its JSON and from the value of a SampledValue with the format SignedData.
        /// </summary>
        [Test]
        public void ASignedMeterValue_GoesThroughJSONAndTheValueOfASampledValue()
        {

            var signedMeterValue  = new SignedMeterValue(Base64(OCMF), "OCMF");
            var json              = signedMeterValue.ToJSON();
            var value             = signedMeterValue.ToValue();

            var sampledValue      = new SampledValue(
                                        value,
                                        ReadingContexts.TransactionBegin,
                                        ValueFormats.SignedData,
                                        Measurands.EnergyActiveImportRegister,
                                        Unit: UnitsOfMeasure.Wh
                                    );

            var sampledAgain      = SampledValue.Parse(sampledValue.ToJSON());

            Assert.Multiple(() => {

                Assert.That(json.ToString(Newtonsoft.Json.Formatting.None),
                            Is.EqualTo($$"""{"signedMeterData":"{{Base64(OCMF)}}","signingMethod":"","encodingMethod":"OCMF","publicKey":""}"""));

                Assert.That(value,                                                    Is.EqualTo(json.ToString(Newtonsoft.Json.Formatting.None)));
                Assert.That(signedMeterValue.SigningMethod,                           Is.Null);
                Assert.That(signedMeterValue.PublicKey,                               Is.Null);

                Assert.That(SignedMeterValue.Parse(json),                             Is.EqualTo(signedMeterValue));
                Assert.That(SignedMeterValue.Parse(json).SigningMethod,               Is.Null);
                Assert.That(SignedMeterValue.Parse(json).PublicKey,                   Is.Null);

                Assert.That(SignedMeterValue.TryParseValue(value, out var fromValue), Is.True);
                Assert.That(fromValue,                                                Is.EqualTo(signedMeterValue));
                Assert.That(Encoding.UTF8.GetString(Convert.FromBase64String(fromValue!.SignedMeterData)), Is.EqualTo(OCMF));

                Assert.That(sampledAgain.Format,                                      Is.EqualTo(ValueFormats.SignedData));
                Assert.That(SignedMeterValue.TryParseValue(sampledAgain.Value, out var fromSampledValue), Is.True);
                Assert.That(fromSampledValue,                                         Is.EqualTo(signedMeterValue));

            });

        }

        #endregion

        #region ASignedMeterValueWithItsPublicKey_GoesThroughJSONAndCBOR()

        /// <summary>
        /// A signed meter value with the public key of its meter in the OCA form and a signing
        /// method: the same after JSON and after CBOR, and its key decodes - and with custom
        /// data, the same JSON after JSON and after CBOR (custom data are equal by reference).
        /// </summary>
        [Test]
        public void ASignedMeterValueWithItsPublicKey_GoesThroughJSONAndCBOR()
        {

            var signedMeterValue  = new SignedMeterValue(
                                        Base64(OCMF),
                                        "OCMF",
                                        "ECDSA-secp256k1-SHA256",
                                        OCAPublicKey.Encode(PaperHex)
                                    );

            var withCustomData    = new SignedMeterValue(
                                        Base64(OCMF),
                                        "OCMF",
                                        "ECDSA-secp256k1-SHA256",
                                        OCAPublicKey.Encode(PaperHex),
                                        CustomData.Parse(JObject.Parse("""{ "vendorId": "GraphDefined" }"""))
                                    );

            var fromJSON          = SignedMeterValue.Parse(signedMeterValue.ToJSON());
            var cborOK            = SignedMeterValue.TryParseCBOR(CBORValue.Parse(signedMeterValue.ToCBOR().ToByteArray()), out var fromCBOR, out var errorResponse);
            var customCBOROK      = SignedMeterValue.TryParseCBOR(CBORValue.Parse(withCustomData.  ToCBOR().ToByteArray()), out var customFromCBOR, out var customErrorResponse);

            Assert.Multiple(() => {

                Assert.That(fromJSON,                                                 Is.EqualTo(signedMeterValue));
                Assert.That(fromJSON.ToJSON().ToString(),                             Is.EqualTo(signedMeterValue.ToJSON().ToString()));

                Assert.That(SignedMeterValue.Parse(withCustomData.ToJSON()).ToJSON().ToString(),  Is.EqualTo(withCustomData.ToJSON().ToString()));
                Assert.That(withCustomData.ToJSON()["customData"]?["vendorId"]?.Value<String>(),   Is.EqualTo("GraphDefined"));
                Assert.That(customCBOROK,                                             Is.True, customErrorResponse);
                Assert.That(customFromCBOR?.ToJSON().ToString(),                      Is.EqualTo(withCustomData.ToJSON().ToString()));
                Assert.That(fromJSON.PublicKey,                                       Is.EqualTo(PaperOCAKey));
                Assert.That(fromJSON.SigningMethod,                                   Is.EqualTo("ECDSA-secp256k1-SHA256"));

                Assert.That(cborOK,                                                   Is.True, errorResponse);
                Assert.That(fromCBOR,                                                 Is.EqualTo(signedMeterValue));

                Assert.That(OCAPublicKey.TryDecode(fromJSON.PublicKey, out var hex),  Is.True);
                Assert.That(hex,                                                      Is.EqualTo(PaperHex.ToUpperInvariant()));

                // Another public key is another signed meter value.
                Assert.That(new SignedMeterValue(Base64(OCMF), "OCMF", PublicKey: OCAPublicKey.Encode("3059")),
                            Is.Not.EqualTo(new SignedMeterValue(Base64(OCMF), "OCMF", PublicKey: PaperOCAKey)));

            });

        }

        #endregion

        #region AnythingElseInTheValue_IsNotASignedMeterValue()

        /// <summary>
        /// The raw text of an OCMF document in the value of a SampledValue, a number, any
        /// other JSON, or a JSON object without signed meter data is not a signed meter value
        /// after the paper.
        /// </summary>
        [Test]
        public void AnythingElseInTheValue_IsNotASignedMeterValue()
        {

            Assert.Multiple(() => {

                foreach (var value in new[] {
                                          OCMF,
                                          "1234.5",
                                          "",
                                          "   ",
                                          "{",
                                          "[]",
                                          "\"text\"",
                                          """{ "encodingMethod": "OCMF" }""",
                                          """{ "signedMeterData": 4711, "encodingMethod": "OCMF" }""",
                                          """{ "signedMeterData": "T0NNRg==" }"""
                                      })
                {
                    Assert.That(SignedMeterValue.TryParseValue(value, out var signedMeterValue), Is.False, value);
                    Assert.That(signedMeterValue,                                                Is.Null,  value);
                }

            });

        }

        #endregion


        #region TheConfigurationKeys_AreThoseOfThePaper()

        /// <summary>
        /// The configuration keys of the paper: PublicKeyWithSignedMeterValue with Never,
        /// OncePerTransaction or EveryMeterValue, and MeterPublicKey[ConnectorId].
        /// </summary>
        [Test]
        public void TheConfigurationKeys_AreThoseOfThePaper()
        {

            Assert.Multiple(() => {

                Assert.That(ConfigurationKey.Keys.PublicKeyWithSignedMeterValue,           Is.EqualTo("PublicKeyWithSignedMeterValue"));
                Assert.That(ConfigurationKey.Keys.MeterPublicKeyPrefix + 1,                Is.EqualTo("MeterPublicKey1"));

                Assert.That(PublicKeyWithSignedMeterValue.Never.             ToString(),   Is.EqualTo("Never"));
                Assert.That(PublicKeyWithSignedMeterValue.OncePerTransaction.ToString(),   Is.EqualTo("OncePerTransaction"));
                Assert.That(PublicKeyWithSignedMeterValue.EveryMeterValue.   ToString(),   Is.EqualTo("EveryMeterValue"));

                Assert.That(PublicKeyWithSignedMeterValue.Parse("OncePerTransaction"),     Is.EqualTo(PublicKeyWithSignedMeterValue.OncePerTransaction));
                Assert.That(PublicKeyWithSignedMeterValue.Parse(" everymetervalue "),      Is.EqualTo(PublicKeyWithSignedMeterValue.EveryMeterValue));
                Assert.That(PublicKeyWithSignedMeterValue.TryParse("Never", out var never), Is.True);
                Assert.That(never,                                                         Is.EqualTo(PublicKeyWithSignedMeterValue.Never));

                Assert.That(PublicKeyWithSignedMeterValue.TryParse("Sometimes", out _),    Is.False);
                Assert.That(PublicKeyWithSignedMeterValue.TryParse(""),                    Is.Null);
                Assert.That(() => PublicKeyWithSignedMeterValue.Parse("Always"),           Throws.ArgumentException);

                // The OCA form of the paper's key fits into the 500 bytes of a configuration value of OCPP 1.6.
                Assert.That(Encoding.UTF8.GetByteCount(OCAPublicKey.Encode(PaperHex)),     Is.LessThanOrEqualTo(500));

            });

        }

        #endregion

    }

}
