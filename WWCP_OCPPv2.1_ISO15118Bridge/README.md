# ISO 15118 for OCPP v2.1

This connects the charging station and the CSMS of this repository with the ISO 15118-2 and ISO 15118-20
state machines of WWCP_ISO15118: vehicles charge with
their contract (Plug & Charge), get contract certificates, and negotiate when and how fast they charge.

This project is in no solution. WWCP_ISO15118 makes its codecs from the XML schemas of ISO, and those must
not be distributed: see `SCHEMAS.md` over there. Everything else in this repository builds without them.

| Class | What it does |
|---|---|
| `VehicleSessions` | Talks to a vehicle over a stream, from the choice of the protocol to the end. What the vehicle may do comes from `ChargingStationISO15118` |
| `ContractCertificateIssuer` | An `IEVContractIssuer` for the CSMS: checks the request of a vehicle, and issues its contract certificate |
| `ISO15118_2Conversions`, `ISO15118_20Conversions` | Charging needs, charging schedules, and prices in both languages |

## A charging station

```csharp
station.KeepsItsCertificates(SECCId: "DE*GEF*S1234");
station.SpeaksISO15118();

var vehicles = new VehicleSessions(station) {
                   SwitchPower = (evseId, isOn) => contactors.Switch(evseId, isOn)
               };

// For every vehicle that connects to the V2G server of an EVSE:
var result   = await vehicles.Serve(evseId, tlsStream, TransportSecurity.Tls13);
```

`Serve` neither listens nor speaks TLS nor SLAC: that is up to the station. Without `SwitchPower` the
simulator of the station does what a vehicle would do.

## A CSMS

```csharp
csms.EVContractIssuer = new ContractCertificateIssuer(async (pcid, cancellationToken) => await contracts.Of(pcid)) {
                            Edition2   = new ContractAuthority(moSubCA2, [ moSubCA1 ], cps, [ cpsSubCA ]),
                            Edition20  = ...
                        };
```

Who works with a contract certificate pool wants an `IEVContractIssuer` of his own.

## What it does not do

- Vehicles do not give anything back yet: a bidirectional service can be chosen, but nobody tells the
  vehicle to discharge.
- Tariffs and price schedules are sent without a signature, as OCPP does not transport any.
- In ISO 15118-20 new charging schedules during a session need a service renegotiation: the state machines of
  WWCP_ISO15118 know no schedule renegotiation.
- `ContractCertificateIssuer` does not ask whether the certificate of a vehicle was revoked by its manufacturer.
- ISO 15118 needs OCPP v2.x: OCPP v1.6 has no messages for it.

The tests are in the repository OCPPConformanceTests, in `OCPPISO15118Tests`.
