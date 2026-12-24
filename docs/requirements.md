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
0010|Implemented
0011|Implemented
0012|Implemented
0013|Implemented
0014|Implemented
0015|Implemented
0016|Implemented
0017|Implemented

## Requirements descriptions
This section contains the detailed descriptions of the requirements for the mod. Each requirement has a unique ID, a summary and a date of creation followed by the description.

#### 0001, Greeting of joining players, 2026-12-10

    Every player that joins the server should be greeted with a message in the chat. The message should contain information about the mod and how to play the game mode.

#### 0002, Capture base spawning, 2026-12-10

    For every planet or moon with planetary gravity, spawn capture bases using the prefab configured for each base type. The trigger and timing for spawning, and the prefab definitions, are specified elsewhere.
    The three base types are ground, atmosphere and space. Ground bases are placed on the planetary surface. Space bases are placed at the game's planetary gravity influence boundary. Atmosphere bases are eligible only when the game-reported atmosphere outer radius minus the game-reported planet radius is at least 2 km.
    Place each atmosphere base along the outward radial direction from the game-reported planet radius. Its altitude is selected uniformly at random from a configurable band of atmosphere thickness; the shared default band for all planet categories is 55%–65%. The nominal atmosphere base height is 60% of the atmosphere thickness.
    For each eligible planet, choose a count independently for each base type from that type's configured inclusive integer count range for the planet's size category. Choose uniformly among the integers in the range. If a base type is ineligible, spawn zero of that type regardless of its configured minimum.
    Determine counts from planet size category only. Gravity and atmosphere affect base eligibility and placement only; they do not modify counts.
    Use the game-reported planet radius, excluding atmosphere and gravity range, to assign a planet or moon to one of four categories. The configuration defines explicit minimum and maximum radius bounds and whether each bound is inclusive. The four categories must be non-overlapping and cover all nonnegative radii. Defaults are: small, radius <10 km; medium, 10 km <= radius <=20 km; large, 20 km < radius <=40 km; extra large, radius >40 km.
    The default inclusive count ranges are: small planets: 1–2 ground bases, 0–1 atmosphere bases, 0 space bases; medium planets: 1–2 ground bases, 0–1 atmosphere bases, 1–2 space bases; large planets: 2–4 ground bases, 2–3 atmosphere bases, 1–2 space bases; extra large planets: 3–5 ground bases, 2–3 atmosphere bases, 2–3 space bases.
    If configured category bounds are invalid, use the default category bounds, log the error and notify server administrators. If a configured count range is negative or its minimum exceeds its maximum, use the default range for only that base type and category, log the error and notify server administrators.
    Distribute bases to maximize the minimum straight-line distance between every pair of placed bases. If the selected count cannot all be placed, spawn as many as can be placed and log the shortfall.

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
    
    A faction wins the game by earning a configurable amount of points through control of capture bases.
    Every minute, award points once per planet. If a faction controls all bases on a planet, award it the configured full-control points for that planet's size category. Otherwise, award the configured plurality points to the faction that controls a unique plurality of the planet's bases. A tie for the highest number of bases earns no plurality points.
    Server owners can configure nonnegative integer points-per-minute values, including zero, for each planet size category and control state. The default plurality/full-control values are: small, 1/5; medium, 2/10; large, 3/15; extra large, 4/20. Defaults increase with planet size for both control states; configured overrides may use a different progression. If a setting is absent or invalid, use the default for only that category and control state, log the issue and notify server administrators.
    
#### 0007, Leaderboard, 2026-12-11

    Every 30 minutes the current leaderboard is broadcasted to all players via the chat.

#### 0008, Configuration, 2026-12-11

    The mod should provide a configuration file that allows server owners to configure the mod to their needs. The configuration file should be in a human readable format and should be easy to edit.

#### 0009, Chat commands, 2026-12-11

    The mod should provide chat commands for players to interact with the mod. The commands should be activated by the /cth prefix.

#### 0010, Capture access between bases and planets, 2026-12-18

    A faction that currently owns no capture bases may capture any ground or space base on any planet, including a base owned by another faction. This exception bypasses all adjacency and interplanetary access rules; atmosphere bases are not eligible under this exception.
    For a faction that owns at least one base, capturing a base on the same planet requires an adjacent owned base. The planet's available base types form a chain ordered Space, Atmosphere, Ground, omitting any type for which the planet has no bases. Bases of neighboring types in this chain are adjacent regardless of distance. A base of the same type is adjacent if it is among the three closest bases of that type to an owned base, ranked among all bases of that type on the planet regardless of ownership. Distance is Euclidean distance between world positions, and all bases tied at the third-closest distance are considered adjacent.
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

#### 0012, Special capture bases, 2026-12-20

    Configure a special-base spawn probability independently for each base type in the server configuration. The default is 30% per type. Valid values are 0–100%, inclusive; an unset value uses 30%, and an invalid value is reported and uses 30%.
    Whenever a capture base is spawned, roll its type's probability. On success, choose uniformly at random from the configured special bases available for that base type. If no list is configured, all listed specials for that type are available. Ignore and report unknown special names and specials configured for the wrong base type. If no valid special options remain, spawn a normal base.
    A special base uses a prefab specific to its base type and special name. If that prefab is missing, cannot be resolved, or fails to spawn, attempt to spawn the default prefab for that base type.
    The available special bases and their fixed bonuses are:
    Ground: Production — Geothermal Power Plant (+5% hydrogen-engine power generation); Production — Mineral Mine (+5% output of all mined resources); Production — Resource Processing Planet (+5% yield from all refined ores).
    Atmosphere: Science — Atmospheric Laboratory (+5% wind-turbine power generation); Economical — Planetary Trade Hub (-5% prices for all services at capture bases owned by that faction); Military — Planetary Defense Station (-10% attack-caused capture-progress loss).
    Space: Production — Solar Farm (+5% solar-panel power generation); Economical — Orbital Elevator (-5% power consumption of atmospheric and hydrogen thrusters); Science — 0g Laboratory (-5% ion-thruster power consumption).
    A special base's bonus applies only to the faction that owns it, starting when captured and ending when it is lost or becomes neutral. Bonuses from multiple bases stack additively; for example, two +5% bonuses of the same effect grant +10%.
    On the LCD script from requirement 0011, show special bases with an icon that identifies their category. Preserve the existing ownership and capturability color meaning.

#### 0013, Round-based gameplay loop, 2026-12-20

    If no saved round state exists when the server starts, immediately begin Round 1. If saved round state exists, resume it, including its round number, faction points, base ownership, bonuses, and ceasefire timing. Ceasefire time continues to elapse while the server is offline; if it expires before the server restarts, begin the next round immediately on restart.
    At the start of each round, increment the round number after the first round, reset all faction points to zero, and spawn a new set of capture bases using requirement 0002. All newly spawned bases are neutral. Factions earn points only while a round is active, following requirement 0006. Show the current round number in both the manual leaderboard command and the periodic leaderboard broadcast.
    When one or more factions reach the configured win threshold during a points-award cycle, the faction with the highest point total wins. If the highest total is tied, the round ends in a draw with no winning faction and no prize. At round end, remove all capture bases and stop awarding points.
    At the end of a winning round, immediately award the winning faction a configurable prize of in-game credits, defaulting to 2,000,000. An unset setting uses the default; a negative or otherwise invalid value is reported and treated as zero. Split the prize as evenly as whole credits allow among all faction members at the moment the round ends, including offline members; give any indivisible remainder to the faction leader. A prize of zero disables the award. If a recipient's share cannot be credited, retain that share across server restarts and retry until it is credited; report failures and do not credit a share more than once.
    Configure the ceasefire duration in the server configuration. Its default is 30 minutes. An unset setting uses the default; a negative or otherwise invalid value is reported and treated as zero. A zero-duration ceasefire starts the next round immediately, without ceasefire announcements or a reminder.
    For a positive ceasefire, notify connected players when it begins of its duration and the time remaining until the next round. Send all connected players a reminder five minutes before the next round; if the ceasefire is shorter than five minutes, send the reminder when it begins and state the actual remaining time. Players joining during the ceasefire receive its current status. Notify all connected players when each round begins. Factions do not earn points during the ceasefire.
    The winning faction retains the active effects of its requirement 0012 special-base bonuses throughout the ceasefire, even though the round's bases have been removed. Every other faction loses those bonuses immediately at round end; if the round is a draw, all factions lose their bonuses at round end. Reset all such bonuses when the ceasefire ends, before the next round begins. If the ceasefire duration is zero, reset all bonuses before immediately starting the next round.

#### 0014, Leaderboard LCD script, 2026-12-20

    The mod provides a separate script that can be selected on LCD panels and displays the current leaderboard. During an active round, show the centered heading "Leaderboard", followed by the current round number and the total points threshold to win, then a horizontal divider.
    Below the divider, list factions with positive points, ordered by points from highest to lowest; order factions with equal points alphabetically by faction name. Always include the faction of the LCD's grid, even when it has zero points. Show each faction's points, color the first three faction names gold, silver and bronze respectively, and render the LCD grid's faction name in bold.
    If the faction list exceeds the available height below the divider, scroll the faction rows down one row per second, reversing direction at each end. If the list fits, do not scroll.
    When no round is active, show "No active round" and no faction list. During an active round with no factions qualifying for the list, show "No faction scores yet" below the divider.

#### 0015, Capture-base bonus LCD script and chat command, 2026-12-22

    The mod provides an LCD script showing the current effective special capture-base bonuses for the faction owning the LCD's grid. Everyone who can see the panel sees these bonuses. If the saved game state could not be loaded, bonuses are unavailable until the next restart. The LCD script fetches freshly calculated bonuses every 10 seconds and displays each active special capture base with its effect, along with the faction's aggregated effective total for each effect. Express each base contribution and faction total as a signed effect percentage.
    If the faction has no active bonuses, show "No active bonuses". If the LCD's grid has no faction owner, show "Join a faction". If the current bonus data cannot be obtained, report that the bonuses are unavailable rather than showing "No active bonuses".
    If the displayed rows exceed the available LCD height, scroll the rows down one row per second, reversing direction at each end; if they fit, do not scroll. Use the scrolling behavior defined for the leaderboard LCD script in requirement 0014.
    The mod provides a "/cth bonuses" chat command that privately replies to the issuing player with the same per-base effects and aggregated effective totals for the player's faction. If the player has no faction, privately tell them to join a faction. If the faction has no active bonuses, show "No active bonuses"; if current bonus data cannot be obtained, report that the bonuses are unavailable rather than showing "No active bonuses".

#### 0016, Capture progress LCD script and chat command, 2026-12-22

    The mod provides a "Capture Progress" LCD script for the faction owning the LCD's grid and a "/cth bases" chat command for the issuing player's faction. Both show capture bases discovered and shared with the relevant faction. The LCD refreshes its values every 10 seconds. The chat command privately replies with live values for all known bases in a single message.
    For each base, show "Defend" if it is owned by the relevant faction and "Attack" otherwise, regardless of which faction is currently capturing it. Show the base's current capture-meter value as a percentage of its configured capture time, including while that value is decreasing, to one decimal place. If that value is 0.0%, show "Not captured" instead.
    A faction's known bases are those discovered by the grid owner or issuing player, plus those discovered by faction members if discovery broadcasting to the faction is enabled (requirement 0003). Everyone who can see the LCD panel may view its content.
    List bases owned by the relevant faction first, then sort bases alphabetically by name within the owned and other-base groups. If the relevant grid or player has no faction, show "Join a faction". If the faction has no known bases, show "No known bases".
    If the displayed base rows exceed the available LCD height, scroll the rows down one row per second, reversing direction at each end; if they fit, do not scroll. Use the scrolling behavior defined for the leaderboard LCD script in requirement 0014.

#### 0017, Gameplay event history LCD script and chat command, 2026-12-23

    The mod keeps the latest 50 gameplay events in world-saved state, preserving them across server restarts and round boundaries. When adding an event beyond the limit, discard the oldest event.
    Record each round start and result (winning faction or draw); each base attack start, capture and neutralization; and each positive-duration ceasefire start and end. Include the relevant round, base and faction names, and the configured ceasefire duration when it starts. Do not create separate events for routine progress updates.
    Each event is a concise row with a compact server-local date and time. Show rows newest first.
    The "/cth events" command is available to all players and privately returns the latest 10 events under the heading "Latest Events". If no events exist, show "No events yet" under the heading.
    The mod provides a selectable LCD panel script with the same heading and event rows. It shows as many of the newest events as fit on the panel; if no events exist, show "No events yet".

## Ideas
This section contains ideas for future requirements that are not yet implemented or fully specified.

* Respect faction standings. Factions not at war can't capture each other's bases. Factions at war can capture each other's bases.
* Different round modes like:
  * The faction with most bases at the end of the round wins. Round is time limited.
  * The faction with the most points at the end of the round wins. Round is time limited.
  * The first faction to capture the plurality of bases wins. A base can only be captured once per round.
* Dynamic events like solar flares, asteroid showers, etc. that affect gameplay.
* Economics buying/selling ships, resources, ammo, intel etc.
* Faction alliances and diplomacy. Factions can form alliances to share bases and points.
* I18N for text and time formatting. The mod should support multiple languages and time zones.