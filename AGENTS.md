# Working on WWCP_OCPP

The Open Charge Point Protocol in C# on .NET 11: OCPP 1.6 with its security
extensions, and OCPP 2.1, which is OCPP 2.0.1 as well. It has the messages, the
networking and the nodes on both ends, with extensions of our own such as
end-to-end signatures, overlay networking and OCPP over CBOR and SSH. Use English
for code, comments, documentation and commit messages.

## Find the right file

| Area | Where |
|---|---|
| Requests, responses and data types | `WWCP_OCPPv1.6/` and `WWCP_OCPPv2.1/`, in `Messages/` and `DataStructures/` |
| Receiving, sending and forwarding a message | `OCPPAdapter/Incoming/`, `Outgoing/` and `Forwarding/` of the same two |
| What both versions share: WebSockets, CBOR, SSH, DNS, certificates | `WWCP_OCPP_Common/` |
| A charging station | `WWCP_OCPPv1.6_ChargePoint/`, `WWCP_OCPPv2.1_ChargingStation/` |
| A back end | `WWCP_OCPPv1.6_CentralSystem/`, `WWCP_OCPPv2.1_CSMS/` |
| Between them | `…_LocalController/`, `…_Gateway/`, `…_EnergyMeter/` and others |
| The bridge between OCPP and a WWCP_Node: connections, Device Model, enrollment, and their pages in `Frontend/` | `WWCP_OCPP_Node/` |
| Tests every node with that bridge has to pass | `WWCP_OCPP_Node_TestKit/` |
| Our extensions of OCPP | [OCPP_CSE/](OCPP_CSE/README.md), and the `README.md` files in the `…Extensions/` folders below `Messages/` |

`WWCP_OCPPv1.5/` is no longer maintained. Do not extend it.

## Who builds on it

[ChargingStation](https://github.com/OpenChargingCloud/ChargingStation),
[LocalController](https://github.com/OpenChargingCloud/LocalController) and
[CSMS](https://github.com/OpenChargingCloud/CSMS) among others. `Test…Node` is
not only for tests: these classes are the base of real products.

- **What the owner of a node decides, wins.** A callback such as
  `OnResetByOwner` or `OnChangeAvailabilityByOwner` that gives an answer is the
  answer. The default behaviour of the node only fills the gap.
- Look for who uses a public member before you change it. Its users are in other
  repositories.

## Rules to keep

- **The specification decides**, not what the code does today. Name the
  requirement in the comment, such as `// B01.FR.01`.
- **A difference from the JSON of OCPP may be an extension of ours.** Look into
  `OCPP_CSE` and the extension READMEs before you correct one.
- **A feature belongs in both versions**, or the commit says why not.
- **Answer `Accepted` only to what is done.** Do not offer a configuration key or
  a variable that has no effect.
- **What a request causes is sent after its response.** The nodes have
  `AfterTheResponse(…)` for it.
- **What a peer sends is hostile until it is checked.** `TryParse` returns
  `false` and an error, and does not throw.
- **Signatures cover the bytes.** A change of how a message is written to JSON or
  CBOR breaks signatures made before, and needs its tests in both.
- **Hand the node's DNS client to every client you create.** The operating
  system resolves no names, and .NET's `HttpClient` would let it.
- **Do not wait for the network while you hold a lock.**
- Passwords, one-time passwords and private keys never go into a log.

## Build and test

You need the .NET 11 SDK, Node.js 24, and `core.longpaths` on Windows. There is
no solution file, and the projects reference other repositories as sibling
directories: ChargyCore.NET, Hermod, Norn, Styx, WWCP_Core and WWCP_Node, and
what these need in turn. The easiest is a checkout of
[ChargingStationCLI](https://github.com/OpenChargingCloud/ChargingStationCLI)
with its submodules, where this repository is `libs/WWCP_OCPP`.

```sh
dotnet test WWCP_OCPPv1.6_Tests/WWCP_OCPPv1.6_Tests.csproj   --configuration Release
dotnet test WWCP_OCPPv2.1_Tests/WWCP_OCPPv2.1_Tests.csproj   --configuration Release
dotnet test WWCP_OCPP_Node_Tests/WWCP_OCPP_Node_Tests.csproj --configuration Release
```

- Run one class with `--filter "FullyQualifiedName~DNSOverSSHEndToEndTests"`.
- **There is no CI here.** ChargingStationCLI runs `WWCP_OCPP_Node_Tests` on every
  push, for the commit it pins, and the two protocol suites only at night. Run
  them yourself.
- `--no-build` tests what was built last. The protocol suites are in no solution
  of ChargingStationCLI, so building that does not build them.
- **No test builds** `WWCP_OCPPv1.6_LocalController`, `WWCP_OCPPv2.1_TimeServer`
  and `WWCP_OCPPv2.1_CommissioningService`. Build them by name when you change
  something they use.
- After a change of a node or of `WWCP_OCPP_Node`, run the tests of
  ChargingStation as well.
- The tests of `WWCP_OCPP_Node/Frontend/` run with those of the nodes that use
  it: `npm test` in `ChargingStation/Frontend` of ChargingStation.
- The tests open real sockets. Wait for a state, not for a time. On a busy
  machine, run a red test again by itself before you judge it.

The build compiles the TypeScript and SCSS of the older web pages. The `.js`
files are committed and the `.css` files are not. `typescript` is pinned, because
its version decides the bytes of the `.js` files: a build that changes one of
them is a mistake.

## Style

Follow the code around you: framework type names (`String`, `Int32`, `Boolean`),
parameters in PascalCase, aligned columns, `#region` blocks and XML
documentation. New files start with the AGPL header of the existing ones. Keep
the line endings of a file. A comment says why, not what.

## Prepare the change

- Add a test that fails without the change, and see it fail.
- Update the README of the extension when its messages change.
- Vulnerabilities: see [SECURITY.md](SECURITY.md).
- State which checks you ran and which you left out.
