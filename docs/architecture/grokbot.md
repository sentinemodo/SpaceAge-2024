# Grok Bot ideas

Ideas collected for Cursor agents. Do not implement from this file unless explicitly asked by Andrzej.

## Open

- [ ] Technologies for creating underground regions
- [ ] Visibility system: **stack stealth vs detection** — design [`play/designer/stack-visibility.md`](../../play/designer/stack-visibility.md); wishlist + load conservation in [`play/designer/engine-wishlist.md`](../../play/designer/engine-wishlist.md). Still open: planet/region/resource **map** blur (home-system-only galaxy), stealth/detection catalog on campaign modules, settlement aggregate reporting.
- [ ] Press releases to Discord: publish game press releases to a Discord channel.
- [ ] Asteroid mining, refining & engineering materials (Elite Dangerous inspiration): ring/belt types and reserve tiers, four extraction methods (laser, abrasion, sub-surface, deep core), prospector/collector/refinery chain, dual resource classes (market commodities + G1–G4 raw engineering materials in 7 tradable groups), engineer blueprints/experimental effects, in-flight synthesis, and raw material trading — full reference tables in [`elite-dangerous-mining-inspiration.md`](./elite-dangerous-mining-inspiration.md).

## Done

- [x] Technologies for building underwater and surface (above-water) cities — see [`play/designer/ocean-cities.md`](../play/designer/ocean-cities.md): pontoon `ptncty`, under-surface `uscty` (no terair), dome `dmdcty` on liquid (still terair), `udrill`, tidal `tdlpln`, `uwtruk`/`uwtank`, undersea resource seeds, stealth + USE seat gate.
- [x] Branch offices enabling recruitment in regions beyond headquarters — L1 tech/module `brnofc` (requires `corpmg`): 1 terran / 2 wk, 20 cash / 2 wk, upkeep 40, no HQ region effects. See `play/designer/economy.md`.
- [x] GM log: `TurnGmLog` + `/gm-log` on turn runs → `gmturn-log.{turn}.txt` (channels: `all`, `research`, `battles`, `market`; default off). Fauna deferred until growth ships.
