# Manual In-Game Test Catalog

Use this catalog to verify integration and player-visible behavior that requires a running Space Engineers multiplayer game. It complements automated tests; it does not replace them.

## Common test setup

- Use a disposable multiplayer world with Capture the Hill enabled on the server and every client. Back up the world before testing because base ownership and discovery are saved.
- Use at least four clients: two members of Faction A, one member of Faction B, and one player who is not in a faction. Create additional factions when a scenario needs them.
- Use a world with planets of known size, planetary gravity, and varied atmosphere. For base-spawning checks, start with a fresh world so bases have not already been created.
- Make ships used for capture owned by a player in the faction being tested. Keep test ships and players inside or outside the configured capture/discovery radii as each scenario requires.
- To shorten capture and scoring checks, stop the server, edit `CaptureTheHillConfig.xml` in the world's storage, then restart it. For example, set the relevant base capture times to a small value and `PointsForFactionToWin` to a reachable value. Do not edit the file while the server is running; the mod saves configuration on unload.
- Unless a scenario says otherwise, use the normal configuration and allow the server to finish starting before testing.

## Joining and base spawning

### 1. Joining client receives the welcome message

**Preconditions:** A mod-enabled multiplayer server is running and a client has not yet joined it.

**Steps:**
1. Join the server with the client.
2. Check the in-game chat.

**Expected result:** The client sees the Capture the Hill welcome message, with instructions to join or create a faction, explore planets, and use `/cth help`.

### 2. Eligible planets receive visible capture bases

**Preconditions:** Use a fresh world with at least one planet with gravity and an atmosphere thick enough for atmosphere bases (at least 2 km).

**Steps:**
1. Start the server and wait for startup to finish.
2. Visit planets and inspect the spawned structures and their positions.

**Expected result:** Capture-base prefabs are visible and named on eligible planets. Ground bases are on the surface, atmosphere bases are above the surface within the atmosphere, and space bases are at the planetary gravity boundary. The number of each type is within the configured range for that planet's size; do not expect an exact count when a range has multiple values.

### 3. Ineligible atmosphere and gravity do not produce invalid bases

**Preconditions:** Have a test planet with atmosphere thickness below 2 km and, if available, a body with no planetary gravity. Use a fresh world or a planet not previously populated by the mod.

**Steps:**
1. Start the server.
2. Inspect the test bodies for spawned capture bases.

**Expected result:** The thin-atmosphere planet has no atmosphere bases. A body with no planetary gravity has no capture bases. Other eligible base types on the thin-atmosphere planet may still spawn.

## Discovery, capture, and access

### 4. Discovering a base shares GPS according to configuration

**Preconditions:** Faction A has two online members; Faction B is online. The server is configured first with `BroadcastBaseDiscoveryToFaction=true` (the default), then repeat with it set to `false` after restarting.

**Steps:**
1. In the first run, have one Faction A member approach an undiscovered base within its discovery radius.
2. Check GPS on both Faction A members and the Faction B member.
3. In the second run, have one Faction A member discover another base and check the same clients.

**Expected result:** With faction broadcasting enabled, both Faction A members receive the base GPS and Faction B does not. With it disabled, only the discovering player receives the GPS. Re-entering range after discovery does not repeatedly add the same GPS.

### 5. A player without a faction cannot capture a base

**Preconditions:** A neutral base is available and the unaligned player owns a ship that can enter its capture radius.

**Steps:**
1. Enter the capture radius in the ship without joining a faction.
2. Observe the player's notification and the base.

**Expected result:** The player is told that faction membership is required. The base remains neutral and does not gain capture progress for that player.

### 6. A faction-owned ship captures a neutral base

**Preconditions:** Use a neutral base and a faction-owned ship. Set that base type's capture time to a short duration.

**Steps:**
1. Bring the ship into capture range.
2. Observe the base name/progress and server chat while it is being captured.
3. Keep the ship in range until the configured capture time elapses.

**Expected result:** Capture progress appears and increases. Players on the server are notified when the faction starts capturing; after the full capture time, the base changes to that faction and all players are notified of the capture.

### 7. A change in the dominating faction resets neutral-base progress

**Preconditions:** A neutral base, faction-owned ships from Factions A and B, and a short capture time.

**Steps:**
1. Keep only Faction A's ship in range until capture progress is nonzero.
2. Remove it and bring Faction B's ship into range before the base is captured.
3. Observe progress and notifications, then keep Faction B's ship in range for the full capture time.

**Expected result:** The change of dominating faction resets progress to zero before Faction B starts capturing. Faction B is announced as the capturing faction and captures the base only after a full uninterrupted capture period.

### 8. Attacking an owned base warns defenders and makes it neutral before recapture

**Preconditions:** Faction A owns a base; members of Factions A and B are online. Use a short capture time.

**Steps:**
1. Bring a Faction B ship into capture range and keep it there.
2. Observe chat for Faction A's members as progress falls.
3. Continue until the defending faction's progress reaches zero.
4. Keep Faction B's ship in range until the base is captured.

**Expected result:** Faction A is notified that its base is under attack and is notified again when it loses the base. The base becomes neutral at zero progress, then Faction B can capture it after the required capture time; all players are notified of the new ownership.

### 9. Capture access rules block and allow the appropriate targets

**Preconditions:** Use a world with multiple planets and ground, atmosphere, and space bases. Factions A and B are available; a base-access graph can be viewed using the connection-graph LCD scenarios below.

**Steps:**
1. With Faction A owning no bases, attempt to capture a ground or space base on another planet, then attempt an atmosphere base.
2. Give Faction A a base. Attempt to capture a same-planet base shown as inaccessible, then one shown as accessible through local adjacency.
3. Attempt to expand to another planet without an owned space base. Then give Faction A a space base on a reachable planet and retry a reachable destination.
4. For an inaccessible target, leave and re-enter its range; if practical, change the access condition while capture is in progress.

**Expected result:** A faction with no bases may enter through a ground or space base, but not an atmosphere base. A faction with bases can capture only targets allowed by local adjacency or interplanetary access; interplanetary expansion requires an owned space base, a reachable destination, and entry through the highest available base type on that planet. Blocked players receive the unmet access reason, are not repeatedly notified during the same blocked episode, and cannot retain capture progress after access is lost. Re-entering range or a changed denial reason permits a new notification.

## Scoring and leaderboard

### 10. Planet control awards the appropriate points

**Preconditions:** Configure a test planet with positive plurality and full-control scoring values. Keep `PointsForFactionToWin` high enough that the test does not end the game.

**Steps:**
1. Have Faction A capture every base on the planet.
2. Wait for a points-award cycle (up to one minute), then use `/cth leaderboard`.
3. On a separate planet or run, arrange a unique plurality for Faction A without giving it every base; repeat the wait and command.

**Expected result:** Full control awards the configured full-control points once for the planet; a unique plurality awards the configured plurality points. The resulting total is visible on the leaderboard.

### 11. A tie for the most bases awards no plurality points

**Preconditions:** Configure positive plurality scoring and keep the win threshold high. Arrange two factions with equal highest base counts on one planet, without one faction owning every base.

**Steps:**
1. Record both factions' leaderboard totals.
2. Wait through a points-award cycle and request the leaderboard again.

**Expected result:** Neither tied faction receives plurality points for that planet during the cycle.

### 12. Reaching the win threshold ends the round

**Preconditions:** Configure a low positive `PointsForFactionToWin` and positive scoring for the test planet. Only one faction should be positioned to reach the threshold.

**Steps:**
1. Arrange control so the faction will reach the threshold on the next points-award cycle.
2. Wait for the cycle and observe server chat.
3. Check the leaderboard, then wait through one more points-award cycle.

**Expected result:** The winning faction is announced with the round number and prize, all capture base grids disappear, and later cycles award no points during the ceasefire.

### 13. Chat leaderboard works on request and broadcasts periodically

**Preconditions:** At least one faction has points; keep the server running for the periodic check.

**Steps:**
1. Enter `/cth help` and verify the available commands.
2. Enter `/cth leaderboard`, then `/cth lb`.
3. Wait for the next 30-minute leaderboard broadcast.

**Expected result:** Help lists the leaderboard command and `lb` alias. Both commands show the current leaderboard and points-to-win value to the requesting player. The server broadcasts the leaderboard to all connected players every 30 minutes.

### Leaderboard LCD shows the current round

**Preconditions:** An LCD panel on a grid owned by a Faction A member, and at least one other faction with points.

**Steps:**
1. Select `Capture the Hill: Leaderboard` as the panel's script while Faction A has no points.
2. Let factions score, then use a panel too small for the whole list.
3. End the round and observe the panel during the ceasefire.

**Expected result:** A centered heading, round number, points to win and divider are shown. Factions are ordered by points, the top three names are gold, silver and bronze, and Faction A is listed (even with zero points) and bold. Only overflowing faction rows scroll, one row per second in alternating directions. During the ceasefire only "No active round" is shown.

## Connection-graph LCD

### 14. The LCD shows only discovered graph information with faction-relative states

**Preconditions:** Install an LCD panel on a grid owned by a Faction A member. Arrange for Faction A to discover at least one base, leave another base undiscovered, and have neutral, Faction A-owned, and Faction B-owned bases available.

**Steps:**
1. Select `Capture the Hill: Connection Graph` as the panel's script.
2. Observe the graph, then discover the previously hidden base and observe again.
3. Compare node colors and saturation for bases Faction A owns, can capture, cannot capture, and does not own.

**Expected result:** Only discovered nodes and their visible links are shown; discovering another base adds it to the graph. Faction-owned bases are green, neutral bases white, and enemy bases red. Capturable nodes have full saturation and inaccessible nodes are greyed. Planets without discovered bases and edges to undiscovered bases are hidden.

### 15. Automatic and manual graph navigation work in-game

**Preconditions:** The graph contains multiple discovered planets and base types. The panel grid can be moved through the relevant altitude bands.

**Steps:**
1. Set the panel's Custom Data to `Mode=Automatic`. Move the grid through the Solar System, Space, Atmosphere, and Ground altitude bands.
2. Change Custom Data to `Mode=Manual`.
3. Use the panel's Capture Graph Up, Down, Left, and Right terminal/toolbar actions to change layers and selected nodes.

**Expected result:** Automatic mode changes layers based on altitude and selects the nearest planet on base layers; crossing a layer boundary does not cause rapid flickering. Manual actions change layers and cycle selections; unavailable base layers are skipped. The panel shows the current layer name and highlights its layer indicator.

### 16. Empty and factionless graph states have clear messages

**Preconditions:** Have one LCD grid owned by a faction with no discovered bases, and another LCD grid whose owner is not in a faction.

**Steps:**
1. Select the connection-graph script on each panel.
2. Wait for the panel to refresh.

**Expected result:** The faction-owned grid with no discoveries shows `No discovered bases`. The grid without a faction shows `Join a faction` instead of a graph.

## Special capture bases

### 17. Special bases spawn and are marked on the LCD

**Preconditions:** Fresh world; set all three `...SpecialBaseProbabilityPercent` values to `100`.

**Steps:**
1. Start the server, inspect spawned bases and the server log.
2. Discover some bases and open the connection-graph LCD.

**Expected result:** Every base is special (name in its display name). Without special prefab assets the default prefab is used and a warning is logged. The LCD shows a category icon beside each discovered special node; node colors are unchanged.

### 18. Special base bonuses apply and are removed

**Preconditions:** Faction A owns blocks of each affected kind: ship drill, refinery (also one with yield modules), hydrogen engine, wind turbine, solar panel, atmospheric, hydrogen and ion thrusters.

**Steps:**
1. Record ore gained, refined output, power output and thruster consumption.
2. Capture the matching special base, wait at least 5 seconds and measure again, both on the server and on a client.
3. Lose the base, wait and measure again.
4. Restart the server while owning the base and measure again.

**Expected result:** Each value changes by the catalog percentage for Faction A only, stacks additively with several bases, returns to the original after loss and does not compound after a restart.

### 19. Planetary Defense Station slows progress loss

**Steps:**
1. Own a Planetary Defense Station and let an enemy attack another owned base.
2. Time how long it takes to become neutral and compare with no station.

**Expected result:** Progress is lost 10% slower.

## Base bonus LCD and chat command

### 20. Bonus LCD and `/cth bonuses` show the faction's bonuses

**Preconditions:** A dedicated server; Faction A owns several special bases, including two with the same effect. An LCD panel is on a Faction A grid and another on a grid whose owner has no faction.

**Steps:**
1. Select `Capture the Hill: Base Bonuses` on both panels and enter `/cth bonuses`.
2. Capture or lose a special base and wait up to 10 seconds.
3. Use a small panel so that the rows do not fit.
4. Lose all special bases, then enter `/cth bonuses` without a faction.

**Expected result:** LCD and private chat reply list each base with its signed effect and the totals. The LCD updates within 10 seconds and scrolls one row per second, bouncing at each end, only when rows overflow. Factionless cases show `Join a faction`; no bonuses shows `No active bonuses`. A viewer from another faction sees the same bonuses on the panel.

## Capture progress LCD and chat command

### 21. Capture Progress LCD and `/cth bases` show the known bases

**Preconditions:** A dedicated server; Faction A has discovered several bases, owns at least one and has not discovered another. An LCD panel is on a Faction A grid and another on a grid whose owner has no faction.

**Steps:**
1. Select `Capture the Hill: Capture Progress` on both panels and enter `/cth bases`.
2. Let a Faction B ship attack an owned base and compare the LCD and chat values over time.
3. Use a small panel so that the rows do not fit.
4. Enter `/cth bases` without a faction, then in a faction that has discovered no base.

**Expected result:** Only discovered bases are listed, owned ones first with `Defend`, others with `Attack`, each with its meter to one decimal or `Not captured` at 0.0%. The LCD updates within 10 seconds and scrolls one row per second, bouncing at each end, only when rows overflow; the chat reply is a single private message with current values. The last cases show `Join a faction` and `No known bases`.

## Event history

### Events LCD and `/cth events` show the latest events

**Preconditions:** A dedicated server with short capture times, two factions and a player without a faction. LCD panels of different sizes are available.

**Steps:**
1. Enter `/cth events` in a fresh world and select `Capture the Hill: Events` on the panels.
2. Let one faction capture a base and the other neutralize and capture it, then end the round and wait out the ceasefire.
3. Enter `/cth events` without a faction, then restart the server and enter it again.

**Expected result:** A fresh world lists the Round 1 start. Events appear newest first with server date and time, without progress updates. The chat reply is private and has at most 10 events; each panel shows as many as fit without scrolling and updates within 10 seconds. The history survives the restart and round change.

## Rounds

### 22. Round end pays the prize and the next round starts

**Preconditions:** A dedicated server with a low `PointsForFactionToWin` and `CeasefireDurationMinutes` of 7. The winning faction has one online and one offline member and owns a special base.

**Steps:**
1. Note both members' balances and let the faction win.
2. Check chat, the world, `/cth bonuses` and balances (the offline member after rejoining).
3. Join with another client during the ceasefire.
4. Restart the server, then wait for the ceasefire to end.

**Expected result:** The prize is split between the members exactly once, the remainder going to the leader. All base grids and their GPS markers (also those of the offline member) are removed, other GPS markers stay, and the winner keeps its bonuses. The joining client sees the ceasefire status. The ceasefire time survives the restart, a reminder appears 5 minutes before the end, then Round 2 is announced with new neutral bases on every planet, zero points and no old bonuses. `/cth lb` shows the round number.

