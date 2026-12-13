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

namespace cloud.charging.open.protocols.OCPPv1_6.tests.DataTypes
{

    internal static partial class MessageSamples
    {

        private const String Custom = """{ "vendorId": "GraphDefined" }""";

        /// <summary>
        /// A sample of each message of the extensions of this implementation
        /// that has no official schema: every property its parser reads,
        /// written as its writer writes it.
        /// </summary>
        /// <remarks>
        /// Not here: the binary messages (BinaryDataTransfer, SecureDataTransfer),
        /// which have no JSON, and the messages of signature policies, user roles
        /// and the network topology, which have no parser yet.
        /// </remarks>
        public static readonly IReadOnlyDictionary<String, String> OfTheExtensions = new Dictionary<String, String> {

            // Web payments: DataTransfers of the vendor "cloud.charging.open"
            { "NotifyWebPaymentStartedRequest",       $$"""{ "vendorId": "cloud.charging.open", "messageId": "NotifyWebPaymentStarted", "data": { "connectorId": 1, "timeout": 30 }, "customData": {{Custom}} }""" },
            { "NotifyWebPaymentStartedResponse",      $$"""{ "status": "Accepted", "customData": {{Custom}} }""" },
            { "NotifyWebPaymentFailedRequest",        $$"""{ "vendorId": "cloud.charging.open", "messageId": "NotifyWebPaymentFailed", "data": { "connectorId": 1, "errorMessage": { "en": "declined" } }, "customData": {{Custom}} }""" },
            { "NotifyWebPaymentFailedResponse",       $$"""{ "status": "Accepted", "customData": {{Custom}} }""" },

            // E2E security: signer roles and the signature policy
            { "AddSignerRoleRequest",                 $$"""{ "signerRole": { "role": "support", "description": "Telephone support", "permissions": [ "state:read", "reset:run" ], "keys": [ { "kid": "NzbLsXh8uDCcd-6MNwXF4W_7noWXFZAfHkxZsRGC9Xs", "jwk": { "crv": "P-256", "kty": "EC", "x": "f83OJ3D2xF1Bg8vub9tLe1gHMzV76e8Tus9uPHvRVEU", "y": "x_FEzRu9m36HLN_tue659LNpXW6pCyStikYjKIWI5a0" }, "label": "Technician 4711" } ], "version": 7, "signatures": [ { "protected": "eyJhbGciOiJFUzI1NiJ9", "header": { "jwk": { "crv": "P-256", "kty": "EC", "x": "f83OJ3D2xF1Bg8vub9tLe1gHMzV76e8Tus9uPHvRVEU", "y": "x_FEzRu9m36HLN_tue659LNpXW6pCyStikYjKIWI5a0" } }, "signature": "DtEhU3ljbEg8L38VWAfUAqOyKAM6-Xx-F4GawxaepmXFCgfTjDxw5djxLa8ISlSApmWQxfKTUJqPP3-Kg6NU1Q" } ] }, "customData": {{Custom}} }""" },
            { "AddSignerRoleResponse",                $$"""{ "status": "Rejected", "reasonCode": "VersionNotNewer", "additionalInfo": "The role is known in version 7.", "customData": {{Custom}} }""" },
            { "UpdateSignerRoleRequest",              $$"""{ "signerRole": { "role": "support", "description": "Telephone support", "permissions": [ "state:read", "reset:run" ], "keys": [ { "kid": "NzbLsXh8uDCcd-6MNwXF4W_7noWXFZAfHkxZsRGC9Xs", "jwk": { "crv": "P-256", "kty": "EC", "x": "f83OJ3D2xF1Bg8vub9tLe1gHMzV76e8Tus9uPHvRVEU", "y": "x_FEzRu9m36HLN_tue659LNpXW6pCyStikYjKIWI5a0" }, "label": "Technician 4711" } ], "version": 7, "signatures": [ { "protected": "eyJhbGciOiJFUzI1NiJ9", "header": { "jwk": { "crv": "P-256", "kty": "EC", "x": "f83OJ3D2xF1Bg8vub9tLe1gHMzV76e8Tus9uPHvRVEU", "y": "x_FEzRu9m36HLN_tue659LNpXW6pCyStikYjKIWI5a0" } }, "signature": "DtEhU3ljbEg8L38VWAfUAqOyKAM6-Xx-F4GawxaepmXFCgfTjDxw5djxLa8ISlSApmWQxfKTUJqPP3-Kg6NU1Q" } ] }, "customData": {{Custom}} }""" },
            { "UpdateSignerRoleResponse",             $$"""{ "status": "Rejected", "reasonCode": "VersionNotNewer", "additionalInfo": "The role is known in version 7.", "customData": {{Custom}} }""" },
            { "DeleteSignerRoleRequest",              $$"""{ "role": "support", "version": 7, "customData": {{Custom}} }""" },
            { "DeleteSignerRoleResponse",             $$"""{ "status": "Rejected", "reasonCode": "VersionNotNewer", "additionalInfo": "The role is known in version 7.", "customData": {{Custom}} }""" },
            { "GetSignerRolesRequest",                $$"""{ "roles": [ "support", "systemadmin" ], "customData": {{Custom}} }""" },
            { "GetSignerRolesResponse",               $$"""{ "status": "Accepted", "signerRoles": [ { "role": "support", "description": "Telephone support", "permissions": [ "state:read", "reset:run" ], "keys": [ { "kid": "NzbLsXh8uDCcd-6MNwXF4W_7noWXFZAfHkxZsRGC9Xs", "jwk": { "crv": "P-256", "kty": "EC", "x": "f83OJ3D2xF1Bg8vub9tLe1gHMzV76e8Tus9uPHvRVEU", "y": "x_FEzRu9m36HLN_tue659LNpXW6pCyStikYjKIWI5a0" }, "label": "Technician 4711" } ], "version": 7, "signatures": [ { "protected": "eyJhbGciOiJFUzI1NiJ9", "header": { "jwk": { "crv": "P-256", "kty": "EC", "x": "f83OJ3D2xF1Bg8vub9tLe1gHMzV76e8Tus9uPHvRVEU", "y": "x_FEzRu9m36HLN_tue659LNpXW6pCyStikYjKIWI5a0" } }, "signature": "DtEhU3ljbEg8L38VWAfUAqOyKAM6-Xx-F4GawxaepmXFCgfTjDxw5djxLa8ISlSApmWQxfKTUJqPP3-Kg6NU1Q" } ] } ], "customData": {{Custom}} }""" },
            { "SetSignaturePolicyRequest",            $$"""{ "policy": { "version": 3, "entries": [ { "id": "firmware", "match": { "action": "UpdateFirmware", "direction": "CSMS->CS" }, "require": { "anyOf": [ "release-manager" ], "count": 2 }, "onViolation": "Refuse" } ], "signatures": [ { "protected": "eyJhbGciOiJFUzI1NiJ9", "signature": "DtEhU3ljbEg8L38VWAfUAqOyKAM6-Xx-F4GawxaepmXFCgfTjDxw5djxLa8ISlSApmWQxfKTUJqPP3-Kg6NU1Q" } ] }, "customData": {{Custom}} }""" },
            { "SetSignaturePolicyResponse",           $$"""{ "status": "Rejected", "reasonCode": "VersionNotNewer", "additionalInfo": "The role is known in version 7.", "customData": {{Custom}} }""" },
            { "GetSignaturePolicyRequest",            $$"""{ "customData": {{Custom}} }""" },
            { "GetSignaturePolicyResponse",           $$"""{ "status": "Accepted", "policy": { "version": 3, "entries": [ { "id": "firmware", "match": { "action": "UpdateFirmware", "direction": "CSMS->CS" }, "require": { "anyOf": [ "release-manager" ], "count": 2 }, "onViolation": "Refuse" } ], "signatures": [ { "protected": "eyJhbGciOiJFUzI1NiJ9", "signature": "DtEhU3ljbEg8L38VWAfUAqOyKAM6-Xx-F4GawxaepmXFCgfTjDxw5djxLa8ISlSApmWQxfKTUJqPP3-Kg6NU1Q" } ] }, "customData": {{Custom}} }""" },

            // Testing extensions
            { "AdjustTimeScaleRequest",               $$"""{ "scale": 2.5, "customData": {{Custom}} }""" },
            { "AdjustTimeScaleResponse",              $$"""{ "status": "Accepted", "customData": {{Custom}} }""" },
            { "AttachCableRequest",                   $$"""{ "connectorId": 1, "resistorValue": 2700.5, "customData": {{Custom}} }""" },
            { "AttachCableResponse",                  $$"""{ "status": "Accepted", "customData": {{Custom}} }""" },
            { "GetPWMValueRequest",                   $$"""{ "connectorId": 1, "customData": {{Custom}} }""" },
            { "GetPWMValueResponse",                  $$"""{ "status": "Accepted", "customData": {{Custom}} }""" },
            { "SetCPVoltageRequest",                  $$"""{ "voltage": 9.5, "voltageError": 2.5, "processingDelay": 2, "transitionTime": 3, "customData": {{Custom}} }""" },
            { "SetCPVoltageResponse",                 $$"""{ "status": "Accepted", "customData": {{Custom}} }""" },
            { "SetErrorStateRequest",                 $$"""{ "faultType": "PhaseLoss", "connectorId": 1, "processingDelay": 2, "duration": 60, "customData": {{Custom}} }""" },
            { "SetErrorStateResponse",                $$"""{ "status": "Accepted", "customData": {{Custom}} }""" },
            { "SwipeRFIDCardRequest",                 $$"""{ "idTag": "AABBCCDD", "readerId": 1, "simulationMode": "Hardware", "processingDelay": 2, "customData": {{Custom}} }""" },
            { "SwipeRFIDCardResponse",                $$"""{ "status": "Accepted", "customData": {{Custom}} }""" },
            { "GetExecutingEnvironmentRequest",       $$"""{ "customData": {{Custom}} }""" },
            { "GetExecutingEnvironmentResponse",      $$"""{ "status": "Accepted", "processId": 4711, "restartURL": "https://example.org/restart", "restartSecret": "secret", "customData": {{Custom}} }""" },
            { "QueryDNSRequest",                      $$"""{ "name": "ntske1.cpo.example", "recordTypes": [ "A", "AAAA" ], "server": 2, "customData": {{Custom}} }""" },
            { "QueryDNSResponse",                     $$"""{ "status": "Accepted", "reasonCode": "UnknownServer", "name": "1.2.0.192.in-addr.arpa.", "reverseLookupOf": "192.0.2.1", "recordTypes": [ "PTR", "TYPE65534" ], "server": 2, "answeredBy": "tls://[2001:db8::53]:853", "responseCode": "NoError", "authoritative": true, "truncated": false, "timedOut": false, "dnssec": "Insecure", "runtime": 38, "answers": [ { "name": "1.2.0.192.in-addr.arpa.", "type": "PTR", "ttl": 3600, "value": "resolver1.cpo.example." } ], "omittedAnswers": 3, "certificates": [ { "server": "2001:db8::53", "accepted": false, "status": "PinMismatch", "certificateFingerprint": "41C7", "rootFingerprint": "9D2E" } ], "error": "none", "customData": {{Custom}} }""" },

            // DNS Push in Operation, chapter 5: subscription tests
            { "GetDNSSubscriptionsRequest",           $$"""{ "server": 2, "name": "csms.cpo.example.", "includeRecords": true, "customData": {{Custom}} }""" },
            { "GetDNSSubscriptionsResponse",          $$"""{ "status": "Accepted", "reasonCode": "Busy", "subscriptions": [ { "name": "csms.cpo.example.", "type": "HTTPS", "server": 1, "transport": "TLS", "state": "Subscribed", "since": "2026-12-12T09:00:00Z", "lastPush": "2026-12-12T09:30:00Z", "pushes": 3, "dnssec": "Insecure", "usedBy": [ "csms" ], "records": [ { "name": "7f3a.push-test.ocpp.cpo.example.", "type": "TXT", "ttl": 60, "value": "\"t2\"" } ] } ], "connections": [ { "connectionId": "csms", "onDNSChange": "MoveOnRemoval", "dialledThrough": [ "csms.cpo.example HTTPS 1 node-b.ocpp.cpo.example", "node-b.ocpp.cpo.example AAAA 2001:db8::b" ], "current": true, "pendingMove": "2026-12-12T09:31:00Z", "lastMove": "2026-12-12T08:00:00Z", "movesThisHour": 1 } ], "proxied": [ { "name": "ntske1.cpo.example.", "type": "A", "upstream": "Subscribed", "subscribers": 2, "lastChange": "2026-12-12T09:15:00Z" } ], "customData": {{Custom}} }""" },
            { "TestDNSPushRequest",                   $$"""{ "requestId": 7, "name": "7f3a.push-test.ocpp.cpo.example.", "expect": "\"t2\"", "type": "TXT", "server": 2, "timeout": 60, "customData": {{Custom}} }""" },
            { "TestDNSPushResponse",                  $$"""{ "status": "Rejected", "reasonCode": "Busy", "customData": {{Custom}} }""" },
            { "NotifyDNSPushTestResultRequest",       $$"""{ "requestId": 7, "stage": "Completed", "outcome": "Received", "server": 2, "transport": "OCPP", "subscribedAt": "2026-12-12T09:00:00Z", "receivedAt": "2026-12-12T09:00:04Z", "records": [ { "name": "7f3a.push-test.ocpp.cpo.example.", "type": "TXT", "ttl": 60, "value": "\"t2\"" } ], "dnssec": "Insecure", "error": "none", "customData": {{Custom}} }""" },
            { "NotifyDNSPushTestResultResponse",      $$"""{ "customData": {{Custom}} }""" },
            { "QueryModbusRequest",                   $$"""{ "evse": 1, "unit": 1, "function": 16, "address": 40094, "count": 2, "values": [ 1, 65535 ], "identity": "3f2a9c1d0b7e6a55", "credentials": "Ephemeral", "newConnection": true, "timeout": 10, "customData": {{Custom}} }""" },
            { "QueryModbusResponse",                  $$"""{ "status": "Accepted", "reasonCode": "NoMeter", "evse": 1, "unit": 1, "function": 3, "address": 40000, "count": 2, "transport": "mbaps", "url": "mbaps://10.0.0.5:802", "connection": "New", "outcome": "Answered", "registers": [ 21365, 28243 ], "exceptionCode": 1, "exception": "IllegalFunction", "requestPDU": "039C400002", "responsePDU": "030453756E53", "signedInAs": { "credentials": "Named", "method": "Certificate", "login": "cs001", "identity": "3f2a9c1d0b7e6a55", "role": "ReadOnlySunSpec", "fingerprint": "7A1C", "notAfter": "2028-03-31T23:59:59Z" }, "meter": { "accepted": true, "status": "Accepted", "certificateFingerprint": "41C7", "rootFingerprint": "9D2E", "hostKeyFingerprint": "SHA256:Hc2b", "tlsVersion": "TLSv1.3", "cipherSuite": "TLS_AES_128_GCM_SHA256" }, "runtime": 61, "error": "none", "customData": {{Custom}} }""" },

            // NTS: synchronization and server tests on demand (Secure Time Synchronization, section 3.3.5)
            { "SyncNetworkTimeRequest",               $$"""{ "requestId": 4711, "group": "legal", "customData": {{Custom}} }""" },
            { "SyncNetworkTimeResponse",              $$"""{ "status": "Rejected", "statusInfo": { "reasonCode": "Busy", "additionalInfo": "A round runs." }, "customData": {{Custom}} }""" },
            { "TestTimeServerRequest",                $$"""{ "requestId": 4712, "server": "ptbtime2.ptb.de", "group": "legal", "customData": {{Custom}} }""" },
            { "TestTimeServerResponse",               $$"""{ "status": "Rejected", "statusInfo": { "reasonCode": "UnknownServer", "additionalInfo": "Not listed." }, "customData": {{Custom}} }""" },
            { "NotifyNetworkTimeResultRequest",       $$"""{ "requestId": 4712, "generatedAt": "2026-11-10T14:04:01Z", "test": { "host": "ptbtime2.ptb.de", "ok": false, "failedAt": "TimeRequest", "duration": 3.096, "offset": 0.0012, "roundTrip": 0.019, "steps": [ { "elapsed": 0, "stage": "Configuration", "level": "Info", "text": "Asking." }, { "elapsed": 3.096, "stage": "TimeRequest", "level": "Error", "text": "No answer." } ] }, "customData": {{Custom}} }""" },
            { "NotifyNetworkTimeResultResponse",      $$"""{ "customData": {{Custom}} }""" },

            // Connections: tests, lists and closes on demand (CSMS Migration, section 5)
            { "TestConnectionRequest",                $$"""{ "requestId": 17, "peer": "csms-new", "connectionId": "8f3c2a1e", "customData": {{Custom}} }""" },
            { "TestConnectionResponse",               $$"""{ "status": "Rejected", "statusInfo": { "reasonCode": "UnknownPeer", "additionalInfo": "csms-old, csms-new" }, "customData": {{Custom}} }""" },
            { "NotifyConnectionTestResultRequest",    $$"""{ "requestId": 17, "generatedAt": "2026-12-02T10:15:04Z", "test": { "peer": "csms-new", "connectionId": "8f3c2a1e", "url": "wss://ocpp.newcpo.example.net/cp001", "ok": true, "duration": 2.412, "subprotocol": "ocpp1.6", "serverKeyPin": "spki:4f2a9c", "steps": [ { "elapsed": 0, "stage": "Configuration", "level": "Info", "text": "OCPP 1.6 to wss://ocpp.newcpo.example.net/cp001." }, { "elapsed": 2.412, "stage": "Close", "level": "Notice", "text": "Closed. The connection can be made." } ] }, "customData": {{Custom}} }""" },
            { "NotifyConnectionTestResultResponse",   $$"""{ "customData": {{Custom}} }""" },
            { "GetConnectionsRequest",                $$"""{ "includeInactive": false, "customData": {{Custom}} }""" },
            { "GetConnectionsResponse",               $$"""{ "connections": [ { "connectionId": "a1d07b44", "peer": "csms-old", "role": "Service", "kind": "CSMS", "direction": "Outbound", "url": "wss://csms.oldcpo.example.org/cp001", "ocppVersion": "OCPP16", "enabled": true, "connectionMode": "OnDemand", "state": "Connected", "since": "2026-12-02T10:16:00Z", "registrationStatus": "Accepted", "subprotocol": "ocpp1.6", "transport": "SSH", "self": false } ], "customData": {{Custom}} }""" },
            { "CloseConnectionRequest",               $$"""{ "connectionId": "a1d07b44", "reason": "Migrated to NEWCPO.", "customData": {{Custom}} }""" },
            { "CloseConnectionResponse",              $$"""{ "status": "Rejected", "statusInfo": { "reasonCode": "SecurityError", "additionalInfo": "Not yours to close." }, "customData": {{Custom}} }""" },

            { "TimeTravelRequest",                    $$"""{ "timestamp": "2026-10-09T12:00:00Z", "customData": {{Custom}} }""" },
            { "TimeTravelResponse",                   $$"""{ "status": "Accepted", "customData": {{Custom}} }""" },

            // SSH over WebSocket: a tunnel to the SSH server of a charge point
            { "OpenSSHTunnelRequest",                 $$"""{ "tunnelId": "ssh-4711", "url": "wss://csms.example.org/sshTunnels/ssh-4711", "validUntil": "2026-11-28T12:00:00Z", "customData": {{Custom}} }""" },
            { "OpenSSHTunnelResponse",                $$"""{ "status": "Rejected", "statusInfo": { "reasonCode": "NotSupported", "additionalInfo": "No SSH here." }, "customData": {{Custom}} }""" },

            // Certificate Enrollment over OCPP: a node makes a key and asks for its certificate
            { "EnrollCertificateRequest",             $$"""{ "requestId": 4711, "certificateType": "LogUploadClientCertificate", "keyAlgorithm": "ecdsa-p256", "subject": { "commonName": "CS001-meter", "organizationName": "Example CPO", "organizationalUnitName": "Meters", "countryName": "DE", "serialNumber": "4711" }, "subjectAltNames": { "dnsNames": [ "cs001.cpo.example" ], "ipAddresses": [ "192.0.2.1" ] }, "replaces": { "hashAlgorithm": "SHA256", "issuerNameHash": "AA", "issuerKeyHash": "BB", "serialNumber": "01" }, "hashRootCertificate": { "hashAlgorithm": "SHA256", "issuerNameHash": "CC", "issuerKeyHash": "DD", "serialNumber": "02" }, "extensions": [ { "@context": "https://open.charging.cloud/context/pki/file-server", "critical": true, "hosts": [ "logs.cpo.example" ] } ], "customData": {{Custom}} }""" },
            { "EnrollCertificateResponse",            $$"""{ "status": "Rejected", "statusInfo": { "reasonCode": "UnknownCertificateType", "additionalInfo": "No keys here." }, "identityId": "3f2a9c1d0b7e6a55", "customData": {{Custom}} }""" },

            // ChangeTransactionTariff of OCPP 2.1 as a message of its own: the transaction identification of OCPP 1.6, an integer
            { "ChangeTransactionTariffRequest",       """{"tariff":{"tariffId":"tariffId1","description":[{"format":"HTML","language":"de","content":"content1","customData":{"vendorId":"GraphDefined"}}],"currency":"EUR","energy":{"prices":[{"priceKwh":2.5,"conditions":{"startTimeOfDay":"08:00","endTimeOfDay":"18:00","dayOfWeek":["Tuesday"],"validFromDate":"2026-10-01","validToDate":"2026-12-31","evseKind":"DC","minEnergy":2.5,"maxEnergy":2.5,"minCurrent":2.5,"maxCurrent":2.5,"minPower":2.5,"maxPower":2.5,"minTime":2,"maxTime":2,"minChargingTime":2,"maxChargingTime":2,"minIdleTime":2,"maxIdleTime":2,"customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}}],"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"validFrom":"2026-10-09T12:00:00Z","chargingTime":{"prices":[{"priceMinute":2.5,"conditions":{"startTimeOfDay":"08:00","endTimeOfDay":"18:00","dayOfWeek":["Tuesday"],"validFromDate":"2026-10-01","validToDate":"2026-12-31","evseKind":"DC","minEnergy":2.5,"maxEnergy":2.5,"minCurrent":2.5,"maxCurrent":2.5,"minPower":2.5,"maxPower":2.5,"minTime":2,"maxTime":2,"minChargingTime":2,"maxChargingTime":2,"minIdleTime":2,"maxIdleTime":2,"customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}}],"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"idleTime":{"prices":[{"priceMinute":2.5,"conditions":{"startTimeOfDay":"08:00","endTimeOfDay":"18:00","dayOfWeek":["Tuesday"],"validFromDate":"2026-10-01","validToDate":"2026-12-31","evseKind":"DC","minEnergy":2.5,"maxEnergy":2.5,"minCurrent":2.5,"maxCurrent":2.5,"minPower":2.5,"maxPower":2.5,"minTime":2,"maxTime":2,"minChargingTime":2,"maxChargingTime":2,"minIdleTime":2,"maxIdleTime":2,"customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}}],"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"fixedFee":{"prices":[{"conditions":{"startTimeOfDay":"08:00","endTimeOfDay":"18:00","dayOfWeek":["Tuesday"],"validFromDate":"2026-10-01","validToDate":"2026-12-31","evseKind":"DC","paymentBrand":"paymentBrand1","paymentRecognition":"paymentRecognition1","customData":{"vendorId":"GraphDefined"}},"priceFixed":2.5,"customData":{"vendorId":"GraphDefined"}}],"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"reservationTime":{"prices":[{"priceMinute":2.5,"conditions":{"startTimeOfDay":"08:00","endTimeOfDay":"18:00","dayOfWeek":["Tuesday"],"validFromDate":"2026-10-01","validToDate":"2026-12-31","evseKind":"DC","minEnergy":2.5,"maxEnergy":2.5,"minCurrent":2.5,"maxCurrent":2.5,"minPower":2.5,"maxPower":2.5,"minTime":2,"maxTime":2,"minChargingTime":2,"maxChargingTime":2,"minIdleTime":2,"maxIdleTime":2,"customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}}],"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"reservationFixed":{"prices":[{"conditions":{"startTimeOfDay":"08:00","endTimeOfDay":"18:00","dayOfWeek":["Tuesday"],"validFromDate":"2026-10-01","validToDate":"2026-12-31","evseKind":"DC","paymentBrand":"paymentBrand1","paymentRecognition":"paymentRecognition1","customData":{"vendorId":"GraphDefined"}},"priceFixed":2.5,"customData":{"vendorId":"GraphDefined"}}],"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"minCost":{"exclTax":2.5,"inclTax":2.5,"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"maxCost":{"exclTax":2.5,"inclTax":2.5,"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}},"transactionId":4711,"customData":{"vendorId":"GraphDefined"}}""" },
            { "ChangeTransactionTariffResponse",      """{"status":"Rejected","statusInfo":{"reasonCode":"reasonCode1","additionalInfo":"additionalInfo1","customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}}""" },

            // SetDefaultTariff of OCPP 2.1 as a message of its own: the connector identification of OCPP 1.6 in place of the EVSE identification, 0 for all connectors
            { "SetDefaultTariffRequest",              """{"connectorId":0,"tariff":{"tariffId":"tariffId1","description":[{"format":"HTML","language":"de","content":"content1","customData":{"vendorId":"GraphDefined"}}],"currency":"EUR","energy":{"prices":[{"priceKwh":2.5,"conditions":{"startTimeOfDay":"08:00","endTimeOfDay":"18:00","dayOfWeek":["Tuesday"],"validFromDate":"2026-10-01","validToDate":"2026-12-31","evseKind":"DC","minEnergy":2.5,"maxEnergy":2.5,"minCurrent":2.5,"maxCurrent":2.5,"minPower":2.5,"maxPower":2.5,"minTime":2,"maxTime":2,"minChargingTime":2,"maxChargingTime":2,"minIdleTime":2,"maxIdleTime":2,"customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}}],"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"validFrom":"2026-10-09T12:00:00Z","chargingTime":{"prices":[{"priceMinute":2.5,"conditions":{"startTimeOfDay":"08:00","endTimeOfDay":"18:00","dayOfWeek":["Tuesday"],"validFromDate":"2026-10-01","validToDate":"2026-12-31","evseKind":"DC","minEnergy":2.5,"maxEnergy":2.5,"minCurrent":2.5,"maxCurrent":2.5,"minPower":2.5,"maxPower":2.5,"minTime":2,"maxTime":2,"minChargingTime":2,"maxChargingTime":2,"minIdleTime":2,"maxIdleTime":2,"customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}}],"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"idleTime":{"prices":[{"priceMinute":2.5,"conditions":{"startTimeOfDay":"08:00","endTimeOfDay":"18:00","dayOfWeek":["Tuesday"],"validFromDate":"2026-10-01","validToDate":"2026-12-31","evseKind":"DC","minEnergy":2.5,"maxEnergy":2.5,"minCurrent":2.5,"maxCurrent":2.5,"minPower":2.5,"maxPower":2.5,"minTime":2,"maxTime":2,"minChargingTime":2,"maxChargingTime":2,"minIdleTime":2,"maxIdleTime":2,"customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}}],"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"fixedFee":{"prices":[{"conditions":{"startTimeOfDay":"08:00","endTimeOfDay":"18:00","dayOfWeek":["Tuesday"],"validFromDate":"2026-10-01","validToDate":"2026-12-31","evseKind":"DC","paymentBrand":"paymentBrand1","paymentRecognition":"paymentRecognition1","customData":{"vendorId":"GraphDefined"}},"priceFixed":2.5,"customData":{"vendorId":"GraphDefined"}}],"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"reservationTime":{"prices":[{"priceMinute":2.5,"conditions":{"startTimeOfDay":"08:00","endTimeOfDay":"18:00","dayOfWeek":["Tuesday"],"validFromDate":"2026-10-01","validToDate":"2026-12-31","evseKind":"DC","minEnergy":2.5,"maxEnergy":2.5,"minCurrent":2.5,"maxCurrent":2.5,"minPower":2.5,"maxPower":2.5,"minTime":2,"maxTime":2,"minChargingTime":2,"maxChargingTime":2,"minIdleTime":2,"maxIdleTime":2,"customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}}],"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"reservationFixed":{"prices":[{"conditions":{"startTimeOfDay":"08:00","endTimeOfDay":"18:00","dayOfWeek":["Tuesday"],"validFromDate":"2026-10-01","validToDate":"2026-12-31","evseKind":"DC","paymentBrand":"paymentBrand1","paymentRecognition":"paymentRecognition1","customData":{"vendorId":"GraphDefined"}},"priceFixed":2.5,"customData":{"vendorId":"GraphDefined"}}],"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"minCost":{"exclTax":2.5,"inclTax":2.5,"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"maxCost":{"exclTax":2.5,"inclTax":2.5,"taxRates":[{"type":"type1","tax":2.5,"stack":2,"customData":{"vendorId":"GraphDefined"}}],"customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}}""" },
            { "SetDefaultTariffResponse",             """{"status":"DuplicateTariffId","statusInfo":{"reasonCode":"reasonCode1","additionalInfo":"additionalInfo1","customData":{"vendorId":"GraphDefined"}},"customData":{"vendorId":"GraphDefined"}}""" }

        };

        /// <summary>
        /// Every sample: of the messages with an official schema, and of the extensions.
        /// </summary>
        public static IReadOnlyDictionary<String, String> All
            => all.Value;

        // Read at its first use - after the samples of both parts of this class are there.
        private static readonly Lazy<IReadOnlyDictionary<String, String>> all

            = new (AllSamples);

        // A method, not a lambda in the initializer: there the compiler takes the other part's fields as possibly null.
        private static IReadOnlyDictionary<String, String> AllSamples()
            => FromTheSchemas.Concat(OfTheExtensions).ToDictionary(sample => sample.Key, sample => sample.Value);

    }

}
