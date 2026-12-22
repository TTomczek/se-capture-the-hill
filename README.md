# se-capture-the-hill
A Capture the Hill Gamemode mod for Space Engineers

## Special capture bases

Some capture bases are special and grant their owning faction a bonus. Bonuses stack additively.

Your faction's active bonuses are shown by the `/cth bonuses` chat command and the LCD script `Capture the Hill: Base Bonuses` (refreshed every 10 seconds).

The capture progress of the bases your faction has discovered is shown by the `/cth bases` chat command and the LCD script `Capture the Hill: Capture Progress` (refreshed every 10 seconds).

| Name | Base type | Bonus | Prefab subtype id |
|---|---|---|---|
| Geothermal Power Plant | Ground | +5% hydrogen engine output | `cth-capture-base-ground-geothermal-power-plant` |
| Mineral Mine | Ground | +5% ship drill yield | `cth-capture-base-ground-mineral-mine` |
| Resource Processing Planet | Ground | +5% refinery yield | `cth-capture-base-ground-resource-processing-planet` |
| Atmospheric Laboratory | Atmosphere | +5% wind turbine output | `cth-capture-base-atmo-atmospheric-laboratory` |
| Planetary Trade Hub | Atmosphere | -5% service prices | `cth-capture-base-atmo-planetary-trade-hub` |
| Planetary Defense Station | Atmosphere | -10% capture progress loss | `cth-capture-base-atmo-planetary-defense-station` |
| Solar Farm | Space | +5% solar panel output | `cth-capture-base-space-solar-farm` |
| Orbital Elevator | Space | -5% atmospheric/hydrogen thruster consumption | `cth-capture-base-space-orbital-elevator` |
| 0g Laboratory | Space | -5% ion thruster consumption | `cth-capture-base-space-0g-laboratory` |

Settings in `CaptureTheHillConfig.xml`:

- `GroundSpecialBaseProbabilityPercent`, `AtmosphereSpecialBaseProbabilityPercent`, `SpaceSpecialBaseProbabilityPercent`: 0-100, default 30.
- `GroundSpecialBases`, `AtmosphereSpecialBases`, `SpaceSpecialBases`: names to allow; missing or empty allows all.

Limitations:

- No special prefabs exist yet, so the default prefab is used. A special prefab must keep the capture base component.
- Hand drills get no mining bonus.
- The trade price bonus has no effect until priced services exist.
- Block bonuses are applied by the server and updated every 5 seconds.
