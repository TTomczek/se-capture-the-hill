# Gameplay

## Bases and discovery

The server places bases on eligible planets with gravity that do not already have bases. Atmosphere bases require at least 2,000 m of atmosphere. Planet-size settings control how many bases of each type can spawn.

Discovering a base reveals its GPS. By default, the discovery is shared with the discoverer's faction; server configuration can instead limit it to nearby players.

## Capturing and access

Faction members capture bases by establishing dominating presence in the capture area. Capture duration and radius depend on base type and are server-configurable. When attacking an owned base, progress drains; at zero, the base becomes neutral, and the attackers must capture it from neutral.

Access rules can prevent capture even when a base looks nearby, and losing access can stop progress. A faction without bases on a planet may enter through ground or space, but not atmosphere. Once it has a base there, access depends on nearby bases of the same type or adjacent base types. Expanding to another planet requires an owned space base on a linked, reachable planet and entry through the highest available base type on the destination.

## Scoring and rounds

Points are earned per planet per minute. Full planetary control earns its configured rate; otherwise, only a faction with a unique plurality earns the plurality rate. A tie earns no plurality points. Rates vary by planet size.

A round ends when a faction reaches the configured point threshold. If the top score is tied, the round is a draw. At round end, bases are removed, the winning faction receives the configured prize, and a ceasefire begins. The next round clears points and spawns bases; special bases may be retained during a positive ceasefire.

## Chat commands

Use `/cth` followed by a command:

| Command | What it shows |
|---|---|
| `help` or `?` | Lists available commands |
| `bases` | Capture progress of bases known to your faction |
| `bonuses` | Your faction's special-base bonuses |
| `events` | Latest gameplay events |
| `leaderboard` or `lb` | Current leaderboard |
