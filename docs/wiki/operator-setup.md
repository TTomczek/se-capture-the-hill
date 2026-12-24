# Operator setup

## Configuration file

`CaptureTheHillConfig.xml` is stored in the world's storage. If it is absent, the mod creates a configuration with defaults. Stop the server before editing the file, then restart it; the mod saves configuration on unload. The host's interface determines where world storage is exposed.

The scalar element names below match the configuration fields. The repository does not include a generated XML sample, so use the existing file as the serialization-format reference rather than copying an unverified template.

### Capture and discovery

| Setting | Default | Meaning |
|---|---:|---|
| `GroundBaseCaptureTimeInSeconds` | 600 | Ground-base capture duration, seconds |
| `AtmosphereBaseCaptureTimeInSeconds` | 600 | Atmosphere-base capture duration, seconds |
| `SpaceBaseCaptureTimeInSeconds` | 600 | Space-base capture duration, seconds |
| `GroundBaseCaptureRadius` | 150 | Ground-base capture radius, meters |
| `AtmosphereBaseCaptureRadius` | 250 | Atmosphere-base capture radius, meters |
| `SpaceBaseCaptureRadius` | 250 | Space-base capture radius, meters |
| `GroundBaseDiscoveryRadius` | 10000 | Ground-base discovery radius, meters |
| `AtmosphereBaseDiscoveryRadius` | 10000 | Atmosphere-base discovery radius, meters |
| `SpaceBaseDiscoveryRadius` | 15000 | Space-base discovery radius, meters |
| `BroadcastBaseDiscoveryToFaction` | `true` | Share discoveries with the discoverer's faction; when disabled, discovery is sent only to nearby players |

### Scoring and rounds

| Setting | Default | Meaning |
|---|---:|---|
| `PointsForFactionToWin` | 2500 | Points needed to end a round |
| `RoundPrizeCredits` | 2000000 | Prize for the winning faction |
| `CeasefireDurationMinutes` | 30 | Time before the next round |
| `SmallPlanetPluralityPointsPerMinute` | 1 | Small-planet plurality rate |
| `SmallPlanetFullControlPointsPerMinute` | 5 | Small-planet full-control rate |
| `MediumPlanetPluralityPointsPerMinute` | 2 | Medium-planet plurality rate |
| `MediumPlanetFullControlPointsPerMinute` | 10 | Medium-planet full-control rate |
| `LargePlanetPluralityPointsPerMinute` | 3 | Large-planet plurality rate |
| `LargePlanetFullControlPointsPerMinute` | 15 | Large-planet full-control rate |
| `ExtraLargePlanetPluralityPointsPerMinute` | 4 | Extra-large-planet plurality rate |
| `ExtraLargePlanetFullControlPointsPerMinute` | 20 | Extra-large-planet full-control rate |

### Special bases and other settings

| Setting | Default | Meaning |
|---|---:|---|
| `GroundSpecialBaseProbabilityPercent` | 30 | Chance that a ground base is special |
| `AtmosphereSpecialBaseProbabilityPercent` | 30 | Chance that an atmosphere base is special |
| `SpaceSpecialBaseProbabilityPercent` | 30 | Chance that a space base is special |
| `GroundSpecialBases` | Unset | Allowed ground special-base names; unset or empty allows all |
| `AtmosphereSpecialBases` | Unset | Allowed atmosphere special-base names; unset or empty allows all |
| `SpaceSpecialBases` | Unset | Allowed space special-base names; unset or empty allows all |
| `DominanceStrengthSmallGrid` | 1 | Presence weight for small grids |
| `DominanceStrengthLargeGrid` | 2 | Presence weight for large grids |
| `EnableDebugLogging` | `false` | Enables debug logging |

Special-base names must be valid for that base type; unknown names and names for another type are ignored. See [Features](features.md#special-base-bonuses) for the catalog.

### Planet-size settings

`SmallPlanet`, `MediumPlanet`, `LargePlanet`, and `ExtraLargePlanet` each contain these fields:

| Nested setting | Meaning |
|---|---|
| `MinRadiusKm`, `MinRadiusInclusive` | Minimum planet radius and whether it is included |
| `MaxRadiusKm`, `MaxRadiusInclusive` | Maximum planet radius and whether it is included |
| `MinGroundBases`, `MaxGroundBases` | Ground-base count range |
| `MinAtmosphereBases`, `MaxAtmosphereBases` | Atmosphere-base count range |
| `MinSpaceBases`, `MaxSpaceBases` | Space-base count range |
| `AtmosphereBandMinPercent`, `AtmosphereBandMaxPercent` | Atmosphere placement band as a percent of atmosphere thickness |

Defaults:

| Category | Radius bounds | Ground | Atmosphere | Space | Atmosphere band |
|---|---|---:|---:|---:|---:|
| `SmallPlanet` | 0 km inclusive to 10 km exclusive | 1–2 | 0–1 | 0–0 | 55–65% |
| `MediumPlanet` | 10 km inclusive to 20 km inclusive | 1–2 | 0–1 | 1–2 | 55–65% |
| `LargePlanet` | 20 km exclusive to 40 km inclusive | 2–4 | 2–3 | 1–2 | 55–65% |
| `ExtraLargePlanet` | Above 40 km; no upper bound | 3–5 | 2–3 | 2–3 | 55–65% |

The extra-large upper bound is internally unbounded; do not enter a literal `Infinity` without checking the serializer's output.

### Validation notes

- Prize must be a non-negative integer; ceasefire must be 0–525,600 minutes. Blank values restore defaults; invalid nonblank values become zero. A zero prize disables the prize, and zero ceasefire starts the next round immediately.
- Special-base chances accept 0–100; invalid values return to 30%. An unset or empty allowed-name list allows all applicable specials.
- Invalid planet-radius bounds restore all planet-size defaults. Invalid base-count ranges or atmosphere bands restore their defaults.
- Missing or negative scoring rates use the built-in rate. Capture times/radii, win threshold, and grid-dominance strengths have no equivalent validation; avoid unsupported values.

## LCD setup

Choose a **Capture the Hill** script from the panel's script selector. Available scripts and their output are listed under [LCD scripts](features.md#lcd-scripts). The connection graph supports `Mode=Manual` or `Mode: Manual` in panel Custom Data; `Mode=Automatic` is the default.
