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

using System.Reflection;

using NUnit.Framework;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.DataStructures.PredefinedStrings
{

    /// <summary>
    /// Wire format tests for certificate signing uses.
    /// </summary>
    [TestFixture]
    public class CertificateSigningUse_Tests
    {

        // CertificateSigningUseEnumType of the OCPP 2.1 Edition 2 part 3 JSON schemas
        // (SignCertificateRequest.json, CertificateSignedRequest.json).
        private static readonly Dictionary<String, CertificateSigningUse> officialWireValues = new() {
            { "ChargingStationCertificate", CertificateSigningUse.ChargingStationCertificate },
            { "V2GCertificate",             CertificateSigningUse.V2GCertificate             },
            { "V2G20Certificate",           CertificateSigningUse.V2G20Certificate           }
        };

        // Our own certificate signing uses, none of them in the official JSON schemas.
        private static readonly Dictionary<String, CertificateSigningUse> vendorExtensions = new() {
            { "ModbusTLSClientCertificate",        CertificateSigningUse.ModbusTLSClientCertificate        },
            { "ClientCertificate",                 CertificateSigningUse.ClientCertificate                 },
            { "ServerCertificate",                 CertificateSigningUse.ServerCertificate                 },
            { "KeyAgreementCertificate",           CertificateSigningUse.KeyAgreementCertificate           },
            { "SSHKey",                            CertificateSigningUse.SSHKey                            },
            { "LogUploadClientCertificate",        CertificateSigningUse.LogUploadClientCertificate        },
            { "FirmwareDownloadClientCertificate", CertificateSigningUse.FirmwareDownloadClientCertificate },
            { "LogUploadSSHKey",                   CertificateSigningUse.LogUploadSSHKey                   },
            { "FirmwareDownloadSSHKey",            CertificateSigningUse.FirmwareDownloadSSHKey            },
            { "DNSClientCertificate",              CertificateSigningUse.DNSClientCertificate              },
            { "LocalControllerCertificate",        CertificateSigningUse.LocalControllerCertificate        },
            { "ChargingTicketCertificate",         CertificateSigningUse.ChargingTicketCertificate         }
        };


        #region WireValues_Test()

        [Test]
        public void WireValues_Test()
        {

            Assert.Multiple(() => {

                foreach (var (wireValue, certificateSigningUse) in officialWireValues.Concat(vendorExtensions))
                {
                    Assert.That(certificateSigningUse.ToString(),                   Is.EqualTo(wireValue));
                    Assert.That(CertificateSigningUse.Parse(wireValue).ToString(),  Is.EqualTo(wireValue));
                    Assert.That(CertificateSigningUse.Parse(wireValue),             Is.EqualTo(certificateSigningUse));
                }

                Assert.That(CertificateSigningUse.V2G20Certificate, Is.Not.EqualTo(CertificateSigningUse.V2GCertificate));

            });

        }

        #endregion

        #region AllConstantsArePinned_Test()

        [Test]
        public void AllConstantsArePinned_Test()
        {

            var definedWireValues = typeof(CertificateSigningUse).
                                        GetProperties(BindingFlags.Public | BindingFlags.Static).
                                        Where (property => property.PropertyType == typeof(CertificateSigningUse)).
                                        Select(property => property.GetValue(null)!.ToString()).
                                        ToArray();

            Assert.That(definedWireValues, Is.EquivalentTo(officialWireValues.Keys.Concat(vendorExtensions.Keys)));

        }

        #endregion

    }

}
