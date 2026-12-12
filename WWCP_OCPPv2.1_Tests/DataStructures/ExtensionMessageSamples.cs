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

namespace cloud.charging.open.protocols.OCPPv2_1.tests.DataStructures
{

    internal static partial class MessageSamples
    {

        private const String Custom      = """{ "vendorId": "GraphDefined" }""";
        private const String StatusInfo  = """{ "reasonCode": "NoError", "additionalInfo": "fine" }""";
        private const String IdToken     = """{ "idToken": "AABBCCDD", "type": "ISO14443" }""";
        private const String Tariff      = """{ "tariffId": "T1", "currency": "EUR", "energy": { "prices": [ { "priceKwh": 0.39 } ] } }""";

        /// <summary>
        /// A sample of each message of the extensions of this implementation -
        /// testing, binary streams, E2E charging tariffs and security, ... - that
        /// has no official schema: every property its parser reads, written as its
        /// writer writes it.
        /// </summary>
        /// <remarks>
        /// Not here: the binary messages (BinaryDataTransfer, GetFile, SendFile,
        /// SecureDataTransfer), which have no JSON, and their responses.
        /// </remarks>
        public static readonly IReadOnlyDictionary<String, String> OfTheExtensions = new Dictionary<String, String> {

            // Certificate revocation lists
            { "NotifyCRLRequest",                     $$"""{ "requestId": 2, "status": "Available", "location": "https://example.org/crl", "customData": {{Custom}} }""" },
            { "NotifyCRLResponse",                    $$"""{ "customData": {{Custom}} }""" },

            // E2E charging tariffs
            { "GetDefaultChargingTariffRequest",      $$"""{ "evseIds": [ 1, 2 ], "customData": {{Custom}} }""" },
            { "GetDefaultChargingTariffResponse",     $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "chargingTariffs": [ {{Tariff}} ], "chargingTariffMap": { "T1": [ "1", "2" ] }, "customData": {{Custom}} }""" },
            { "GetUserChargingTariffRequest",         $$"""{ "idToken": {{IdToken}}, "customData": {{Custom}} }""" },
            // Its class has no tariffs yet - its parser reads them and drops them.
            { "GetUserChargingTariffResponse",        $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "RemoveDefaultChargingTariffRequest",   $$"""{ "chargingTariffId": "T1", "evseIds": [ 1, 2 ], "customData": {{Custom}} }""" },
            { "RemoveDefaultChargingTariffResponse",  $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "evseStatusInfos": [ { "evseId": 1, "status": "NotFound", "reasonCode": "NoTariff", "additionalInfo": "none", "customData": {{Custom}} } ], "customData": {{Custom}} }""" },
            { "SetDefaultE2EChargingTariffRequest",   $$"""{ "chargingTariff": {{Tariff}}, "evseIds": [ 1, 2 ], "customData": {{Custom}} }""" },
            { "SetDefaultE2EChargingTariffResponse",  $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "evseStatusInfos": [ { "evseId": 1, "status": "TooLarge", "customData": {{Custom}} } ], "customData": {{Custom}} }""" },
            { "SetUserChargingTariffRequest",         $$"""{ "idToken": {{IdToken}}, "chargingTariff": {{Tariff}}, "customData": {{Custom}} }""" },
            { "SetUserChargingTariffResponse",        $$"""{ "status": "Rejected", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },

            // Binary streams: files and directories
            { "DeleteFileRequest",                    $$"""{ "fileName": "/logs/2026.txt", "fileSHA256": "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=", "fileSHA512": "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8gISIjJCUmJygpKissLS4vMDEyMzQ1Njc4OTo7PD0+Pw==", "customData": {{Custom}} }""" },
            { "DeleteFileResponse",                   $$"""{ "fileName": "/logs/2026.txt", "status": "Locked", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "GetFileRequest",                       $$"""{ "fileName": "/logs/2026.txt", "priority": 2, "customData": {{Custom}} }""" },
            { "ListDirectoryRequest",                 $$"""{ "directoryPath": "/logs", "format": "JSONWithMetadata", "withFileSizes": true, "withFileDates": true, "withSHA256FileHashes": true, "withSHA512FileHashes": true, "customData": {{Custom}} }""" },
            { "ListDirectoryResponse",                $$"""{ "directoryPath": "/logs", "status": "Success", "directoryListing": { "2026.txt": null, "old": { "2025.txt": null } }, "customData": {{Custom}} }""" },

            // E2E security: signer roles and the signature policy
            { "AddSignerRoleRequest",                 $$"""{ "signerRole": { "role": "support", "description": "Telephone support", "permissions": [ "state:read", "reset:run" ], "keys": [ { "kid": "NzbLsXh8uDCcd-6MNwXF4W_7noWXFZAfHkxZsRGC9Xs", "jwk": { "crv": "P-256", "kty": "EC", "x": "f83OJ3D2xF1Bg8vub9tLe1gHMzV76e8Tus9uPHvRVEU", "y": "x_FEzRu9m36HLN_tue659LNpXW6pCyStikYjKIWI5a0" }, "label": "Technician 4711" } ], "version": 7, "signatures": [ { "protected": "eyJhbGciOiJFUzI1NiJ9", "header": { "jwk": { "crv": "P-256", "kty": "EC", "x": "f83OJ3D2xF1Bg8vub9tLe1gHMzV76e8Tus9uPHvRVEU", "y": "x_FEzRu9m36HLN_tue659LNpXW6pCyStikYjKIWI5a0" } }, "signature": "DtEhU3ljbEg8L38VWAfUAqOyKAM6-Xx-F4GawxaepmXFCgfTjDxw5djxLa8ISlSApmWQxfKTUJqPP3-Kg6NU1Q" } ] }, "customData": {{Custom}} }""" },
            { "AddSignerRoleResponse",                $$"""{ "status": "Rejected", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "UpdateSignerRoleRequest",              $$"""{ "signerRole": { "role": "support", "description": "Telephone support", "permissions": [ "state:read", "reset:run" ], "keys": [ { "kid": "NzbLsXh8uDCcd-6MNwXF4W_7noWXFZAfHkxZsRGC9Xs", "jwk": { "crv": "P-256", "kty": "EC", "x": "f83OJ3D2xF1Bg8vub9tLe1gHMzV76e8Tus9uPHvRVEU", "y": "x_FEzRu9m36HLN_tue659LNpXW6pCyStikYjKIWI5a0" }, "label": "Technician 4711" } ], "version": 7, "signatures": [ { "protected": "eyJhbGciOiJFUzI1NiJ9", "header": { "jwk": { "crv": "P-256", "kty": "EC", "x": "f83OJ3D2xF1Bg8vub9tLe1gHMzV76e8Tus9uPHvRVEU", "y": "x_FEzRu9m36HLN_tue659LNpXW6pCyStikYjKIWI5a0" } }, "signature": "DtEhU3ljbEg8L38VWAfUAqOyKAM6-Xx-F4GawxaepmXFCgfTjDxw5djxLa8ISlSApmWQxfKTUJqPP3-Kg6NU1Q" } ] }, "customData": {{Custom}} }""" },
            { "UpdateSignerRoleResponse",             $$"""{ "status": "Rejected", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "DeleteSignerRoleRequest",              $$"""{ "role": "support", "version": 7, "customData": {{Custom}} }""" },
            { "DeleteSignerRoleResponse",             $$"""{ "status": "Rejected", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "GetSignerRolesRequest",                $$"""{ "roles": [ "support", "systemadmin" ], "customData": {{Custom}} }""" },
            { "GetSignerRolesResponse",               $$"""{ "status": "Accepted", "signerRoles": [ { "role": "support", "description": "Telephone support", "permissions": [ "state:read", "reset:run" ], "keys": [ { "kid": "NzbLsXh8uDCcd-6MNwXF4W_7noWXFZAfHkxZsRGC9Xs", "jwk": { "crv": "P-256", "kty": "EC", "x": "f83OJ3D2xF1Bg8vub9tLe1gHMzV76e8Tus9uPHvRVEU", "y": "x_FEzRu9m36HLN_tue659LNpXW6pCyStikYjKIWI5a0" }, "label": "Technician 4711" } ], "version": 7, "signatures": [ { "protected": "eyJhbGciOiJFUzI1NiJ9", "header": { "jwk": { "crv": "P-256", "kty": "EC", "x": "f83OJ3D2xF1Bg8vub9tLe1gHMzV76e8Tus9uPHvRVEU", "y": "x_FEzRu9m36HLN_tue659LNpXW6pCyStikYjKIWI5a0" } }, "signature": "DtEhU3ljbEg8L38VWAfUAqOyKAM6-Xx-F4GawxaepmXFCgfTjDxw5djxLa8ISlSApmWQxfKTUJqPP3-Kg6NU1Q" } ] } ], "customData": {{Custom}} }""" },
            { "SetSignaturePolicyRequest",            $$"""{ "policy": { "version": 3, "entries": [ { "id": "firmware", "match": { "action": "UpdateFirmware", "direction": "CSMS->CS" }, "require": { "anyOf": [ "release-manager" ], "count": 2 }, "onViolation": "Refuse" } ], "signatures": [ { "protected": "eyJhbGciOiJFUzI1NiJ9", "signature": "DtEhU3ljbEg8L38VWAfUAqOyKAM6-Xx-F4GawxaepmXFCgfTjDxw5djxLa8ISlSApmWQxfKTUJqPP3-Kg6NU1Q" } ] }, "customData": {{Custom}} }""" },
            { "SetSignaturePolicyResponse",           $$"""{ "status": "Rejected", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "GetSignaturePolicyRequest",            $$"""{ "customData": {{Custom}} }""" },
            { "GetSignaturePolicyResponse",           $$"""{ "status": "Accepted", "policy": { "version": 3, "entries": [ { "id": "firmware", "match": { "action": "UpdateFirmware", "direction": "CSMS->CS" }, "require": { "anyOf": [ "release-manager" ], "count": 2 }, "onViolation": "Refuse" } ], "signatures": [ { "protected": "eyJhbGciOiJFUzI1NiJ9", "signature": "DtEhU3ljbEg8L38VWAfUAqOyKAM6-Xx-F4GawxaepmXFCgfTjDxw5djxLa8ISlSApmWQxfKTUJqPP3-Kg6NU1Q" } ] }, "customData": {{Custom}} }""" },

            // NTS key establishment
            { "NTSKERequest",                         $$"""{ "aeadAlgorithm": "AES_256_GCM", "customData": {{Custom}} }""" },
            { "NTSKEResponse",                        $$"""{ "serverInfos": [ { "c2sKey": "AQID", "s2cKey": "BAUG", "cookies": [ "BwgJ" ], "urls": [ "https://time.example" ], "aeadAlgorithm": "AES_256_GCM" } ], "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },

            // DNS over OCPP
            { "ResolveDNSRequest",                    $$"""{ "queries": [ "AAABAAABAAAAAAABB2V4YW1wbGUDY29tAAABAAEAACkQAAAAAAAAAA==", "AAABAAABAAAAAAABB2V4YW1wbGUDY29tAAAcAAEAACkQAAAAAAAAAA==" ], "timeout": 5, "via": [ "lc-17" ], "customData": {{Custom}} }""" },
            { "ResolveDNSResponse",                   $$"""{ "answers": [ "AACBgAABAAEAAAABB2V4YW1wbGUDY29tAAABAAHADAABAAEAAA4QAARduNgiAAApEAAAAAAAAAA=", "AACBgAABAAAAAAABB2V4YW1wbGUDY29tAAAcAAEAACkQAAAAAAAAAA==" ], "customData": {{Custom}} }""" },

            // DNS Push over OCPP: SUBSCRIBE, UNSUBSCRIBE and their DSO response; a PUSH and a Retry Delay
            { "SubscribeDNSRequest",                  $$"""{ "messages": [ "AAEwAAAAAAAAAAAAAEAAEQdleGFtcGxlA2NvbQAAAQAB", "AAAwAAAAAAAAAAAAAEIAAgAB" ], "customData": {{Custom}} }""" },
            { "SubscribeDNSResponse",                 $$"""{ "answers": [ "AAGwAAAAAAAAAAAA" ], "customData": {{Custom}} }""" },
            { "PushDNSRequest",                       $$"""{ "messages": [ "AAAwAAAAAAAAAAAAAEEAGwdleGFtcGxlA2NvbQAAAQABAAAOEAAEwAACAQ==", "AAAwAAAAAAAAAAAAAAIABAAAE4g=" ], "customData": {{Custom}} }""" },
            { "PushDNSResponse",                      $$"""{ "customData": {{Custom}} }""" },

            // NTS: SyncNetworkTime and TestTimeServer (Synchronization and Time
            // Server Tests on Demand); the outcome of a test is in
            // NetworkTimeResultTests, as a sample has room for one of the two
            { "SyncNetworkTimeRequest",               $$"""{ "requestId": 4711, "group": "legal", "customData": {{Custom}} }""" },
            { "SyncNetworkTimeResponse",              $$"""{ "status": "Rejected", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "TestTimeServerRequest",                $$"""{ "requestId": 4712, "client": "ptb2", "customData": {{Custom}} }""" },
            { "TestTimeServerResponse",               $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "NotifyNetworkTimeResultRequest",       $$"""{ "requestId": 4711, "generatedAt": "2026-11-10T14:03:12Z", "round": { "group": "legal", "ok": true, "duration": 3.021, "answered": 3, "required": 2, "agreeing": 2, "offset": -0.00175, "spread": 0.0007, "deviationExceeded": true, "legalTime": false, "legalTimeReason": "OffBy", "error": "none", "clients": [ { "client": "ptb1", "host": "ptbtime1.ptb.de", "ok": true, "offset": -0.0021, "roundTrip": 0.0183, "keyExchange": "Reused", "preflight": true, "signedResponse": true, "error": "none" } ] }, "customData": {{Custom}} }""" },
            { "NotifyNetworkTimeResultResponse",      $$"""{ "customData": {{Custom}} }""" },

            // Connections: tests, lists and closes on demand (CSMS Migration, section 5)
            { "TestConnectionRequest",                $$"""{ "requestId": 17, "peer": "csms-new", "connectionId": "8f3c2a1e", "customData": {{Custom}} }""" },
            { "TestConnectionResponse",               $$"""{ "status": "Rejected", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "NotifyConnectionTestResultRequest",    $$"""{ "requestId": 17, "generatedAt": "2026-12-02T10:15:04Z", "test": { "peer": "csms-new", "connectionId": "8f3c2a1e", "url": "wss://ocpp.newcpo.example.net/DE*NEW*E000123", "ok": false, "failedAt": "ServerAuthentication", "duration": 0.088, "subprotocol": "ocpp2.1", "serverKeyPin": "spki:4f2a9c", "steps": [ { "elapsed": 0, "stage": "Configuration", "level": "Info", "text": "OCPP 2.1 to wss://ocpp.newcpo.example.net/DE*NEW*E000123." }, { "elapsed": 0.088, "level": "Error", "text": "The chain ends at no root of the station's connections." } ] }, "customData": {{Custom}} }""" },
            { "NotifyConnectionTestResultResponse",   $$"""{ "customData": {{Custom}} }""" },
            { "GetConnectionsRequest",                $$"""{ "includeInactive": true, "customData": {{Custom}} }""" },
            { "GetConnectionsResponse",               $$"""{ "connections": [ { "connectionId": "8f3c2a1e", "peer": "csms-new", "role": "Primary", "kind": "CSMS", "direction": "Outbound", "url": "wss://ocpp.newcpo.example.net/DE*NEW*E000123", "ocppVersion": "OCPP21", "enabled": true, "connectionMode": "Persistent", "state": "Connected", "since": "2026-12-02T10:16:00Z", "registrationStatus": "Accepted", "subprotocol": "ocpp2.1", "transport": "WebSocket", "self": true }, { "connectionId": "lc-1", "direction": "Inbound", "ocppVersion": "OCPP16", "enabled": false, "connectionMode": "OnDemand", "state": "Disabled" } ], "customData": {{Custom}} }""" },
            { "CloseConnectionRequest",               $$"""{ "connectionId": "a1d07b44", "reason": "Migrated to NEWCPO.", "customData": {{Custom}} }""" },
            { "CloseConnectionResponse",              $$"""{ "status": "Rejected", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },

            // Web payments: NotifyWebPaymentStarted is a message of OCPP 2.1, NotifyWebPaymentFailed a DataTransfer of the vendor "cloud.charging.open"
            { "NotifyWebPaymentFailedRequest",       $$"""{ "vendorId": "cloud.charging.open", "messageId": "NotifyWebPaymentFailed", "data": { "evseId": 1, "errorMessage": { "en": "declined" } }, "customData": {{Custom}} }""" },
            { "NotifyWebPaymentFailedResponse",       $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },

            // Testing extensions
            { "AdjustTimeScaleRequest",              $$"""{ "scale": 2.5, "customData": {{Custom}} }""" },
            { "AdjustTimeScaleResponse",              $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "AttachCableRequest",                   $$"""{ "evseId": 1, "resistorValue": 2700.5, "connectorId": 1, "customData": {{Custom}} }""" },
            { "AttachCableResponse",                  $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "GetPWMValueRequest",                   $$"""{ "evseId": 1, "customData": {{Custom}} }""" },
            { "GetPWMValueResponse",                  $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "SetCPVoltageRequest",                  $$"""{ "voltage": 9.5, "voltageError": 2.5, "processingDelay": 2, "transitionTime": 3, "customData": {{Custom}} }""" },
            { "SetCPVoltageResponse",                 $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "SetCEVoltageRequest",                  $$"""{ "voltage": 9.5, "voltageError": 2.5, "processingDelay": 2, "transitionTime": 3, "customData": {{Custom}} }""" },
            { "SetCEVoltageResponse",                 $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "SetIDVoltageRequest",                  $$"""{ "voltage": 9.5, "voltageError": 2.5, "processingDelay": 2, "transitionTime": 3, "customData": {{Custom}} }""" },
            { "SetIDVoltageResponse",                 $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "SetErrorStateRequest",                 $$"""{ "faultType": "ResidualCurrent", "evse": { "id": 1, "connectorId": 1 }, "processingDelay": 2, "duration": 60, "customData": {{Custom}} }""" },
            { "SetErrorStateResponse",                $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "SwipeRFIDCardRequest",                 $$"""{ "idToken": {{IdToken}}, "readerId": 1, "simulationMode": "Hardware", "processingDelay": 2, "customData": {{Custom}} }""" },
            { "SwipeRFIDCardResponse",                $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "GetExecutingEnvironmentRequest",       $$"""{ "customData": {{Custom}} }""" },
            { "GetExecutingEnvironmentResponse",      $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "processId": 4711, "restartURL": "https://example.org/restart", "restartSecret": "secret", "customData": {{Custom}} }""" },
            { "QueryDNSRequest",                      $$"""{ "name": "ntske1.cpo.example", "recordTypes": [ "A", "AAAA" ], "serverId": "dns-1", "customData": {{Custom}} }""" },
            { "QueryDNSResponse",                     $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "name": "1.2.0.192.in-addr.arpa.", "reverseLookupOf": "192.0.2.1", "recordTypes": [ "PTR", "TYPE65534" ], "serverId": "dns-1", "answeredBy": "tls://[2001:db8::53]:853", "responseCode": "NoError", "authoritative": true, "truncated": false, "timedOut": false, "dnssec": "Insecure", "runtime": 38, "answers": [ { "name": "1.2.0.192.in-addr.arpa.", "type": "PTR", "ttl": 3600, "value": "resolver1.cpo.example." } ], "omittedAnswers": 3, "certificates": [ { "server": "2001:db8::53", "accepted": false, "status": "PinMismatch", "certificateFingerprint": "41C7", "rootFingerprint": "9D2E" } ], "error": "none", "customData": {{Custom}} }""" },

            // DNS Push in Operation, chapter 5: subscription tests
            { "GetDNSSubscriptionsRequest",           $$"""{ "serverId": "dns-1", "name": "csms.cpo.example.", "includeRecords": true, "customData": {{Custom}} }""" },
            { "GetDNSSubscriptionsResponse",          $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "subscriptions": [ { "name": "csms.cpo.example.", "type": "HTTPS", "serverId": "dns-1", "transport": "TLS", "state": "Subscribed", "since": "2026-12-12T09:00:00Z", "lastPush": "2026-12-12T09:30:00Z", "pushes": 3, "dnssec": "Insecure", "usedBy": [ "csms" ], "records": [ { "name": "7f3a.push-test.ocpp.cpo.example.", "type": "TXT", "ttl": 60, "value": "\"t2\"" } ] } ], "connections": [ { "connectionId": "csms", "onDNSChange": "MoveOnRemoval", "dialledThrough": [ "csms.cpo.example HTTPS 1 node-b.ocpp.cpo.example", "node-b.ocpp.cpo.example AAAA 2001:db8::b" ], "current": true, "pendingMove": "2026-12-12T09:31:00Z", "lastMove": "2026-12-12T08:00:00Z", "movesThisHour": 1 } ], "proxied": [ { "name": "ntske1.cpo.example.", "type": "A", "upstream": "Subscribed", "subscribers": 2, "lastChange": "2026-12-12T09:15:00Z" } ], "customData": {{Custom}} }""" },
            { "TestDNSPushRequest",                   $$"""{ "requestId": 7, "name": "7f3a.push-test.ocpp.cpo.example.", "expect": "\"t2\"", "type": "TXT", "serverId": "dns-1", "timeout": 60, "customData": {{Custom}} }""" },
            { "TestDNSPushResponse",                  $$"""{ "status": "Rejected", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },
            { "NotifyDNSPushTestResultRequest",       $$"""{ "requestId": 7, "stage": "Completed", "outcome": "Received", "serverId": "dns-1", "transport": "OCPP", "subscribedAt": "2026-12-12T09:00:00Z", "receivedAt": "2026-12-12T09:00:04Z", "records": [ { "name": "7f3a.push-test.ocpp.cpo.example.", "type": "TXT", "ttl": 60, "value": "\"t2\"" } ], "dnssec": "Insecure", "error": "none", "customData": {{Custom}} }""" },
            { "NotifyDNSPushTestResultResponse",      $$"""{ "customData": {{Custom}} }""" },
            { "QueryModbusRequest",                   $$"""{ "meter": "grid-1", "unit": 1, "function": 16, "address": 40094, "count": 2, "values": [ 1, 65535 ], "identity": "3f2a9c1d0b7e6a55", "credentials": "Ephemeral", "newConnection": true, "timeout": 10, "customData": {{Custom}} }""" },
            { "QueryModbusResponse",                  $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "evseId": 1, "unit": 1, "function": 3, "address": 40000, "count": 2, "transport": "mbaps", "url": "mbaps://10.0.0.5:802", "connection": "New", "outcome": "Answered", "registers": [ 21365, 28243 ], "exceptionCode": 1, "exception": "IllegalFunction", "requestPDU": "039C400002", "responsePDU": "030453756E53", "signedInAs": { "credentials": "Named", "method": "Certificate", "login": "cs001", "identity": "3f2a9c1d0b7e6a55", "role": "ReadOnlySunSpec", "fingerprint": "7A1C", "notAfter": "2028-03-31T23:59:59Z" }, "meter": { "accepted": true, "status": "Accepted", "certificateFingerprint": "41C7", "rootFingerprint": "9D2E", "hostKeyFingerprint": "SHA256:Hc2b", "tlsVersion": "TLSv1.3", "cipherSuite": "TLS_AES_128_GCM_SHA256" }, "runtime": 61, "error": "none", "customData": {{Custom}} }""" },
            { "TimeTravelRequest",                    $$"""{ "timestamp": "2026-10-09T12:00:00Z", "customData": {{Custom}} }""" },
            { "TimeTravelResponse",                   $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },

            // SSH over WebSocket: a tunnel to the SSH server of a charging station
            { "OpenSSHTunnelRequest",                 $$"""{ "tunnelId": "ssh-4711", "url": "wss://csms.example.org/sshTunnels/ssh-4711", "validUntil": "2026-11-28T12:00:00Z", "customData": {{Custom}} }""" },
            { "OpenSSHTunnelResponse",                $$"""{ "status": "Rejected", "statusInfo": {{StatusInfo}}, "customData": {{Custom}} }""" },

            // Certificate Enrollment over OCPP: a node makes a key and asks for its certificate
            { "EnrollCertificateRequest",             $$"""{ "requestId": 4711, "certificateType": "ModbusTLSClientCertificate", "keyAlgorithm": "ecdsa-p256", "subject": { "commonName": "CS001-meter", "organizationName": "Example CPO", "organizationalUnitName": "Meters", "countryName": "DE", "serialNumber": "4711" }, "subjectAltNames": { "dnsNames": [ "cs001.cpo.example" ], "ipAddresses": [ "192.0.2.1" ] }, "replaces": { "hashAlgorithm": "SHA256", "issuerNameHash": "AA", "issuerKeyHash": "BB", "serialNumber": "01" }, "hashRootCertificate": { "hashAlgorithm": "SHA256", "issuerNameHash": "CC", "issuerKeyHash": "DD", "serialNumber": "02" }, "extensions": [ { "@context": "https://open.charging.cloud/context/pki/modbus-tls", "critical": true, "role": "ReadOnlySunSpec", "evses": [ 1, 2 ] } ], "customData": {{Custom}} }""" },
            { "EnrollCertificateResponse",            $$"""{ "status": "Accepted", "statusInfo": {{StatusInfo}}, "identityId": "3f2a9c1d0b7e6a55", "customData": {{Custom}} }""" }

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
