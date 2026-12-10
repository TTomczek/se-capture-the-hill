# Requirements for Capture the Hill Mod

This file contains the requirements for this mod.
This project is a mod for the game Space Enginners by Keen Software House.
This mod aims to provide a capture the hill game mode for multiplayer servers. The mod is not intended to be used in single player games.
Players will be able to capture astronimical objects in space by gaining control over the majority of capture points scattered across the object.

## Roles
Name|Description
---|---
Server|The server is the host of the game. It is responsible for managing the game state and sending updates to the clients. It can be a dedicated server or a player-hosted server.
Client|The client is a player in the game. It is responsible for sending input to the server and rendering the game state received from the server.


## Requirements
Requirements consist of a unique id, the date of creation, a description, a type and a status.
The description is a summary explaining the requirement.
The type is either R for requirement or C for change of an existing requirement.
The status is either N for new, I for implemented or D for deprecated.

ID| Creation date |Description|Type|Status
---|---------------|---|---|---
1|2026-12-09|The mod should greet every new player on the server with a welcome message explaining briefly how to participate in the game mode.|R|I
2|2026-12-09|Capure bases are spawned on planets. based on their size (radius) the number of bases is determined. 



### Known Bugs
Generated GPS point for capture base contains capture progress in the name, which is not intended. The GPS point should only contain the name of the capture base.
