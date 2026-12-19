# Requirements for Capture the Hill Mod

This file contains the requirements for this mod.
This project is a mod for the game Space Enginners by Keen Software House.
This mod aims to provide a capture the hill game mode for multiplayer servers. The mod is not intended to be used in single player games.
Players will be able to capture astronimical objects in space by gaining control over the majority of capture points scattered across the object.

## Requirement implementation status
ID|Status
--|---
0001|Implemented
0002|Implemented
0003|Implemented
0004|Implemented
0005|Implemented
0006|Implemented
0007|Implemented
0008|Implemented
0009|Implemented
0010|Not implemented
0011|Not implemented

## Requirements descriptions
This section contains the detailed descriptions of the requirements for the mod. Each requirement has a unique ID, a summary and a date of creation followed by the description.

#### 0001, Greeting of joining players, 2026-12-10

    Every player that joins the server should be greeted with a message in the chat. The message should contain information about the mod and how to play the game mode.

#### 0002, Capture base spawning, 2026-12-10

    On every planet capture bases should be spawned. Planets with a radius of under 20000 meters should have one capture at ground level.
    Until 60000 meters radius planets shouls have two capture bases, one at ground level and one at 50% of the planetary gravity.
    Planets with 60000 meters radius and above should have three capture bases, one at ground level, one at 50% of the planetary gravity and one at the outer edge of the planetary gravity.
    The bases should be spawned with a maximal distance between each other on the planet. 

#### 0003, Capture base discovery, 2026-12-10

    A gps point is created when a player gets into a configurable distance of a capture base.
    A configuration option determines if the gps point is broadcasted to all players of the faction the player is in or only only to the player that discovered the capture base.

#### 0004, Capture base capturing, 2026-12-10

    A capture base can only be captured by a player in a faction. If a player that is not a member of a faction gets into the capture range of a base, he gets notified that he needs to be in a faction to capture the base.
    A base can be captured by bringing a ship into the capture range of the base. The ship needs to be owned by a player that is a member of a faction.
    The capture ranges of the bases are configurable and can be set to different values for each base type.
    Ships have a capture strength. Small ships have a lower capture strength than large ships. The capture strength of a ship is configurable and can be set to different values for each grid size.
    The faction with the highest capture strength in the capture range of a base will start to capture the base.
    A base has a configurable capture time. Dominating a base for the capture time will result in the base being captured by the faction.
    If the dominating faction changes during capturing the progress is reset to zero.
    An already base can be captured by another faction by becoming the dominating faction in the capture range of the base.
    The progress will then gradually decrease to zero until the base becomes neutral again. The base can then be captured by the new dominating faction.

#### 0005, Capture event notifications, 2026-12-10

    When a faction starts capturing a neutral base, every player on the server should be notified in the chat. The message names the capturing faction and the base.
    When an already captured base starts being attacked by another faction, every player of the defending faction should be notified in the chat.
    When a defending faction loses a base (its capture progress reaches zero), every player of that faction should be notified in the chat that the base has been lost. The base then becomes neutral.
    When a base is captured by a faction, every player on the server should be notified in the chat. The message names the base and the capturing faction.
    Notifications are sent to players connected to the server at the time of the event.

#### 0006, Winning the game, 2026-12-10
    
    A faction wins the game by earning a configurable amount of points. Points are earned by capturing bases.
    Points are given to the factions every minute. Factions get configurable points for every planet they control all bases on and planets they control the plurality of bases on.
    
#### 0007, Leaderboard, 2026-12-11

    Every 30 minutes the current leaderboard is broadcasted to all players via the chat.

#### 0008, Configuration, 2026-12-11

    The mod should provide a configuration file that allows server owners to configure the mod to their needs. The configuration file should be in a human readable format and should be easy to edit.

#### 0009, Chat commands, 2026-12-11

    The mod should provide chat commands for players to interact with the mod. The commands should be activated by the /cth prefix.

#### 0010, Capture access between bases and planets, 2026-12-18

    A faction that currently owns no capture bases may capture any ground or space base on any planet, including a base owned by another faction. This exception bypasses all adjacency and interplanetary access rules; atmosphere bases are not eligible under this exception.
    For a faction that owns at least one base, capturing a base on the same planet requires an adjacent owned base. A base of a different type from an owned base is adjacent regardless of distance. A base of the same type is adjacent if it is among the three closest bases of that type to an owned base, ranked among all bases of that type on the planet regardless of ownership. Distance is Euclidean distance between world positions, and all bases tied at the third-closest distance are considered adjacent.
    Capturing a base on another planet requires the faction to own a space base. A planet is reachable if it is among the two closest other planets, measured by planet-center distance, from any planet where the faction owns a space base. Ties at the two-planet cutoff are resolved randomly and the choices remain stable for the world save. Additional nearest links may be added only as needed to ensure every planet is reachable from every planet with a space base; fallback ties are also randomized once and saved. A planet without a space base may be a destination but cannot be a source for interplanetary expansion.
    When entering a planet, any base of its highest available type may be captured as the entry base, with type order space, atmosphere, then ground. Capturing the entry base bypasses local adjacency; subsequent captures on that planet require normal local adjacency.
    The adjacency and interplanetary access rules apply to every ownership change, including attacks on bases owned by another faction. Eligibility is checked continuously during capture. If the faction loses the required access, capture progress is immediately reset to zero.
    When a qualifying ship is in range of a base that its faction cannot capture, notify the faction member or members who own or pilot the ship. The notification states the specific unmet access rule, such as lacking an adjacent owned base, lacking an owned space base for interplanetary expansion, or the target planet not being reachable. Send the notification once per player/base blocked episode; send it again only after the player leaves and re-enters range or the reason changes.

    #### 0011, Capture connection graph LCD script, 2026-12-19

        The mod provides a script that can be selected on LCD panels and renders the capture connection graph. Nodes are planets or capture bases; edges are the adjacency links from requirement 0010 (planet-to-planet links on the solar system layer, same-type adjacency links within a planet on the base layers). Cross-type links are not drawn.
        The graph has four layers: Solar System (planets), Space (space bases), Atmosphere (atmosphere bases) and Ground (ground bases). Base layers show only the bases of that type on one planet at a time.
        Only nodes discovered by the viewing player's faction or owner are shown. Bases of the faction members are included only if discovery broadcasting to the faction is enabled (requirement 0003). Undiscovered bases, edges to them and planets without any discovered base are hidden.
        Node colors are relative to the faction owning the grid the panel is on: bases owned by that faction are green, neutral bases are white, bases owned by other factions are red. Planets use the same colors as derived from the bases the faction has discovered. A node the grid faction can currently capture under the access rules of requirement 0010 is drawn with full saturation; a node it cannot capture is drawn at 50% saturation (greyed).
        The mode is selected with the key Mode in the panel's custom data, with the values Automatic or Manual. A missing or invalid value defaults to Automatic.
        In Automatic mode the layer follows the altitude of the grid above the planet, using the heights of the base types from requirement 0002: above the outer-gravity base height shows Solar System, from there down to the atmosphere base height shows Space, down to the ground base height shows Atmosphere and below shows Ground. The planet shown on base layers is the planet closest to the grid. Layer changes use a fixed hysteresis of 5% of the relevant boundary height to avoid flickering at the boundaries.
        In Manual mode the panel provides four terminal/toolbar actions: Up, Down, Left and Right. Left and Right move the node selection (highlighted) between nodes of the current layer; on the Solar System layer this selects the planet, on a base layer it cycles the discovered bases of the current planet only. Down moves from the Solar System layer to the highest available base type layer of the selected planet, then to the next lower layer with discovered bases; Up moves one layer up and, from the highest available base type layer of the planet, returns to the Solar System layer. Layers without discovered bases on the selected planet are skipped. The selected planet is kept when changing layers.
        The panel shows one dot per layer on its left side, vertically centered, with the dot of the currently visualized layer highlighted, and the name of the current layer centered horizontally at the top.
        If no nodes are discovered, the graph is empty and the text "No discovered bases" is shown. If the owner of the grid is not in a faction, the text "Join a faction" is shown instead of the graph.
