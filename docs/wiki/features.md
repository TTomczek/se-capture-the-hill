# Features

## Special-base bonuses

Bonuses belong to the owning faction and stack additively. Block-related bonuses are applied by the server.

| Special base | Effect |
|---|---|
| Geothermal Power Plant | +5% hydrogen-engine power |
| Mineral Mine | +5% ship-drill yield; hand drills are not affected |
| Resource Processing Planet | +5% refinery yield |
| Atmospheric Laboratory | +5% wind-turbine power |
| Planetary Trade Hub | 5% lower service prices; currently has no effect until priced services exist |
| Planetary Defense Station | 10% slower capture-progress loss while defending |
| Solar Farm | +5% solar-panel power |
| Orbital Elevator | 5% lower atmospheric- and hydrogen-thruster consumption |
| 0g Laboratory | 5% lower ion-thruster consumption |

Use `/cth bonuses` or the **Capture the Hill: Base Bonuses** LCD to view faction bonuses.

## Event history

Events are saved with the world. The history keeps the latest 50 events; `/cth events` shows up to 10, newest first. The **Capture the Hill: Events** LCD requests up to 50 and displays what fits. Timestamps use server-local time.

## LCD scripts

Select one of these scripts in the panel's script selector:

| Script | Displays |
|---|---|
| **Capture the Hill: Connection Graph** | Base connections |
| **Capture the Hill: Leaderboard** | Current leaderboard |
| **Capture the Hill: Base Bonuses** | Faction bonuses |
| **Capture the Hill: Capture Progress** | Base capture progress |
| **Capture the Hill: Events** | Recent gameplay events |

Most report LCDs refresh every 10 seconds. For the connection graph, panel Custom Data accepts `Mode=Manual` or `Mode: Manual`; `Mode=Automatic` also works and is the default.
