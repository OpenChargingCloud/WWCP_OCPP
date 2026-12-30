# OCPP Networking Nodes Extensions

The *OCPP Networking Nodes Extensions* allow you to to have networking nodes between charging stations
and charging station management systems to optimize communication flows within larger charge parks and
improve the overall network security.


The frames and the rules are specified in [OCPP Overlay Networking](../../../../OCPP_CSE/OverlayNetworking.md). They are the same for
OCPP v1.6 and v2.1.


## Steps

1. The networking node connects to the charging station management system and registers itself as a networking node.

2. The charging station connects to the networking node and registers itself as a charging station.

3. The networking node sends a NotifyNetworkTopology message (a SEND, there is no response) as a broadcast. It lists all nodes
directly connected with it, and replaces what the node said before. It is sent again whenever that changes, and once a minute.
The node does so only when `OCPP.DynamicRouting.AnnouncesRoutes` is set.

4. Networking nodes in between pass the broadcast on. Each announces its own connections only, never those of others.

5. The charging station management system now is aware, that the charging station is reachable via the networking node, when
`OCPP.DynamicRouting.LearnsRoutes` is set. Without it, it learns the way from the BootNotification of the charging station.



## High Availablity Networking

1. Charging stations might maintain multiple networking connections to multiple networking nodes and/or charging station management systems.
In this case the charging station should include a *priority* to each network connection (setup) to indicate its preferred connection.

2. The charging station should send Heartbeats via all network connections to indicate its availability.
The heartbeat should also include the *priority* of the network connection.



### Your participation

This software is Open Source under the Apache 2.0 license. We appreciate
your participation in this ongoing project, and your help to improve it
and the e-mobility ICT in general. If you find bugs, want to request a
feature or send us a pull request, feel free to use the normal GitHub
features to do so. For this please read the Contributor License Agreement
carefully and send us a signed copy or use a similar free and open license.
