# OCPP Overlay Networking

## Section 1: Summary Information

### 1.1 Proposal Title
Overlay networking: OCPP messages over more than one hop.

### 1.2 Proposal Date
2026-12-30

### 1.3 Proponent
GraphDefined GmbH

### 1.4 OCPP and IETF RFC References
- OCPP 1.6 JSON, OCPP 2.1 Edition 2 Part 2 (Local Controller topologies) and Part 4 (JSON over WebSockets)
- RFC 6455 (The WebSocket Protocol), RFC 2782 (priority and weight, as in DNS SRV records)

### 1.5 Current Status
Implemented in WWCP_OCPP for OCPP 1.6 and OCPP 2.1. Not submitted to the OCA TWG.


## Section 2: Introduction and Rationale

### 2.1 Abstract
Every node - charging station, local controller, gateway, CSMS - has an identification. The frames of
OCPP get two more elements: where a message goes, and where it has been. With these, nodes in between can forward
messages for any number of stations over one connection, over any number of hops, in both directions.

### 2.2 Problem Statement
An OCPP frame does not say whom it is for, or from: that is a property of the connection. A local controller
therefore needs one connection to the CSMS for every station behind it, and two of them in a row are
hard to operate at all.

### 2.3 Rationale
One connection for many stations, firewalls and signing gateways as nodes of their own, more than one way to
a station, and local answers while the CSMS cannot be reached.


## Section 3: Technical Details

The key words MUST, MUST NOT, SHOULD and MAY are used as in RFC 2119.

### 3.1 Current State
A connection in *standard mode* uses the frames of OCPP-J, unchanged.

### 3.2 Proposed Change

#### 3.2.1 Networking mode
A client that wants the overlay network sends the HTTP header `X-OCPP-NetworkingMode: OverlayNetwork` with its
WebSocket upgrade. The mode belongs to the connection, and is the same in both directions. Without the header a connection
is in standard mode. A node MAY have connections of both kinds: a charging station that knows nothing of all this
stays as it is.

#### 3.2.2 Frames

| | Standard mode | Overlay network |
|---|---|---|
| CALL | `[2, id, action, payload]` | `[2, destination, path, id, action, payload]` |
| CALLRESULT | `[3, id, payload]` | `[3, destination, path, id, payload]` |
| CALLERROR | `[4, id, code, text, details]` | `[4, destination, path, id, code, text, details]` |
| CALLRESULTERROR | `[5, id, code, text, details]` | `[5, destination, path, id, code, text, details]` |
| SEND | `[6, id, action, payload]` | `[6, destination, path, id, action, payload]` |

- **destination**: the identification of a node, or an array of them (source routing: the nodes to go through, in this order).
- **path**: the nodes the message has been at, its sender first. One node MAY be written as a string.

A node that sends a message of its own MUST name itself as the first node of the path. A node that forwards MUST append itself.

#### 3.2.3 Names

| Name | Who answers to it |
|---|---|
| any other | The node with this identification |
| `CSMS` (OCPP 2.1), `CentralSystem` (OCPP 1.6) | The back end - **anycast**: any node that is told to stand for it |
| `*` | Everybody - **broadcast** |

A node answers to its own identification, and to the anycast names its operator gives it. A message for one of
those is not forwarded.

#### 3.2.4 Forwarding
- A node looks up the *next hop* of a destination: a connection, or a route through another node (a *hub*). Of several routes the
  one with the lowest priority is taken; of those with the same priority one is chosen at random, by weight. A weight of 0 is
  taken only when there is no other.
- A request MAY get another identification on every hop: two stations may use the same one. The answer comes back
  under the identification its asker chose.
- Over one connection there is only one open CALL at a time in each direction. A node queues the others.
- The payload MUST NOT be changed, unless an operator wants exactly that. A signature that is already there stays.
- What cannot be forwarded MUST be answered with a CALLERROR. It carries the reason a filter gave.
- Local controllers and gateways forward what no filter decides on. Every other node forwards nothing until it is told to.

#### 3.2.5 Broadcast
Only a SEND can be a broadcast: nobody could match the answers of everybody to one request.

- A node that gets a broadcast processes it, *and* passes it on to each of its neighbours in the overlay network - once for
  every connection, whatever number of names is known for it.
- It MUST NOT pass it on to a node of the path, and MUST NOT over a connection in standard mode.
- It MUST remember the sender and the identification of a broadcast for at least 5 minutes, and ignore
  another copy: in a ring the path alone does not end it. A broadcast therefore keeps its identification.

#### 3.2.6 Dynamic routing
`NotifyNetworkTopology` is a SEND, usually a broadcast, in which a node says who is connected with it:

```json
[ 6, "*", "LC-1", "4711", "NotifyNetworkTopology", {
    "networkTopologyInformation": {
        "routingNode":  "LC-1",
        "routes": [
            { "destinationId": "CS-01", "priority": 0, "weight": 1, "timeout": 180 },
            { "destinationId": "CS-02", "priority": 0, "weight": 1, "timeout": 180 }
        ],
        "notBefore":    "2026-12-30T12:00:00Z"
    }
} ]
```

**The node that announces**
- lists the nodes at the other end of its own connections, never what it has learnt from others, and never the CSMS;
- sends it at once when that changes, and repeats it (once a minute by default).

**A node that learns**
- replaces everything the same node said before: who is no longer in the list is no longer there;
- MUST ignore the message when `routingNode` is not the first node of the path, when it is older than the one
  before (`notBefore`), when it is not valid yet or no longer, and when the signature policy refuses it;
- MUST NOT learn a route to itself, to `*`, to a name it answers to, or - unless its operator allows it - to the CSMS;
- MUST prefer its own connections and configured routes. The priority of a learnt route is at least 1;
- forgets a route when `timeout` seconds are over (without one: after three times its own interval), or
  when it can no longer reach the hub.

As everybody announces only its own connections, there is no counting to infinity as in distance vector protocols.

Without `NotifyNetworkTopology` a CSMS learns the way to a station from the path of its BootNotification.

### 3.3 Compatibility
Nothing changes in standard mode. Announcing and learning are both switched off by default.

### 3.4 Risks and Mitigation
- *Loops*: by a wrong configuration a CALL can still go in a circle; the request timeout ends it. Broadcasts end by themselves.
- *Broadcast storms*: every node sends a broadcast over each of its connections at most once.

### 3.5 Performance Implications
A few dozen bytes per hop. With *n* announcing nodes there are *n* broadcasts per interval.

### 3.6 Security Considerations
- Who may announce routes decides where the messages for others go. Learning is therefore opt-in, `MayRoute` limits it, and the
  announcements SHOULD be signed, with a signature policy that verifies them.
- A node believes what the *path* says about nodes further away. Only signatures prove who sent a message.
- TLS ends at every hop. Confidentiality from end to end needs the End-to-End Security Extensions.


## Section 4: Testing

### 4.1 Testing Methodology
The conformance tests of OCPPConformanceTests, `Overlay/` and `Framing/`: raw WebSocket peers below and above two real
local controllers, in OCPP 1.6 and OCPP 2.1.

### 4.2 Expected Results
- Every request and response crosses three hops, up and down, and arrives as it was sent (`EveryMessage_*`).
- Broadcasts in a ring, over two connections of the same two nodes, and next to stations in standard mode (`ABroadcast_*`).
- A station that moves from one local controller to another is found again without any configuration (`AStation_IsFound_WhereverItConnects`).
- What must not be learnt is not (`NotEverything_IsBelieved`, `AnUnwantedSignature_TeachesNothing`, `ARoute_IsForgotten`).


## Section 5: Implementation and Deployment Plan

### 5.1 Implementation Plan
Implemented: `Broadcasts` and `DynamicRouting` in `WWCP_OCPP_Common/NetworkingNode/`, `Routing` in WWCP_Core, and a forwarding rule
with a filter for every message in `OCPPAdapter/Forwarding/` of both versions.

```csharp
localController.OCPP.DynamicRouting.AnnouncesRoutes  = true;
csms.           OCPP.DynamicRouting.LearnsRoutes     = true;
csms.           OCPP.DynamicRouting.MayRoute         = (hub, destination) => trustedControllers.Contains(hub);
```

Not implemented: multicast groups, and the `uplink`/`downlink` information of a route as a criterion.

### 5.2 Deployment Plan
One connection after the other: both modes work side by side.

### 5.3 Rollback Plan
Without the header, and with both switches off, everything is as before.


## Section 6: Conclusion

### 6.1 Summary
Two more elements in a frame are enough for networks of any depth, and one message is enough to run them without
configuring routes.
