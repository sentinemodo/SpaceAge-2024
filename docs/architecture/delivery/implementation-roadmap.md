# Campaign implementation roadmap

Last updated: 2026-10-18 (maximize events pane)

Grouped backlog from architect × designer × GM brainstorm, plus player-facing platform items. Use this for prioritization and handoffs — not a schedule commitment.

**Related SSOT:** [`future-work.md`](../future-work.md) · [`campaign-play.md`](campaign-play.md) · [`play/designer/engine-wishlist.md`](../../play/designer/engine-wishlist.md) · [`play/README.md`](../../play/README.md)

**Recommended order:** Set 0 → 1 → 2 → 3 (parallel Set 5 GM ops) → 6 (CI + comms early if desired) → 4 (combat depth last).

---

## Set 0 — Truth & contracts (architect)

| Item | Objective | Suggested surface / owner |
|------|-----------|---------------------------|
| EngineVersion doc sync | `overview`, `cicd-conventions`, `saveload-quirks` match `Game/Program.cs` | Architect docs |
| Lobby status schema ADR | One JSON contract: `website/public/status.json`, game-host `/api/public/lobby-status`, TS types | `docs/architecture/adr/` |
| **Tech tree JSON schema ADR** | Stable export shape: `{ id, level, requires[], grantsModules[], nameEn, description }` from catalog; faction overlay `{ factionId, technologyIds[] }` from save | `docs/architecture/adr/` + build script |
| **GM log parse contract** | Document `gmturn-log.{turn}.txt` sections and fields (`faction=`, `selected=`, market lines) for UI parsers | `delivery/implementation-roadmap.md` + optional `play/designer/gmlog-format.md` |
| Unified GM turn state machine | Diagram: `play/turn.ps1`, game-host GM routes, hosted-beta runbook | `delivery/game-host.md` |
| Player-facing docs sync | Campaign catalog path vs `Tests/data.xml` for `/player` and player-agent | `delivery/player-facing-docs-sync.md` |
| Turn-start events file format | Spec for `EventsReaders.Load` decoupled from `EventReports` | ADR + `Game/Events.cs` |
| Game.exe spawn observability | Structured stderr / exit codes for game-host and CI | `game-host/lib/game-exe.mjs` |
| Faction isolation test matrix | game-host UT-005 + player-agent audit + campaign folder rules | `delivery/` checklist |

---

## Set 1 — Galaxy integrity & player trust (TDD)

| Item | Objective | Wishlist / code |
|------|-----------|-----------------|
| Moon `@name` + exit pass | Unique moon ids; moon/orbit hops where campaign needs them | `engine-wishlist.md` |
| Player galaxy fog | Factions 2–11: hide systems until presence | `SpaceSystem.Visible` |
| Reject orphan conditional orders | Text + XML load drop depth-N with no open parent | `OrdersReader`, `OrderXml` |
| Same-stack verb phases | Documented order: e.g. PRODUCE before USE on same stack | `Orders.Execute` |
| Stack visibility v2 (optional) | Person stealth, detection tech tree, observer index perf | `stack-visibility.md`, `grokbot.md` |

---

## Set 2 — Economy that doesn’t lie (TDD)

| Item | Objective | Wishlist / code |
|------|-----------|-----------------|
| Multi-line `use-consume` on techs | `corpmg`, `brnofc` bill all materials | `CatalogLoader` |
| `@produce` item filter | `@produce terran` vs `@produce cash` on dual-line HQ | `ProduceOrder` |
| Planetary market | Body-scoped `BUY … EVERYWHERE` after unlock | `Game.ProcessBuyOffers`, `Market` |
| Settlement buy-book → garrison | Filled NPC autobuy spawns nested defence | `GenerateOffers` / Events |
| Planet tech → NPC autobuy ladder | Expand standing buys by body research ceiling | `SettlementBuyBook` |
| Factory → auto-sell one module | Quarter-end listing from nested `factry` | `GenerateOffers` |

---

## Set 3 — Events spine & mid-game simulation (TDD)

| Item | Objective | Wishlist / code |
|------|-----------|-----------------|
| `Request.Load` + `EventsReaders.Load` | Load turn-start / week-13 event files | `Program.cs`, stub hooks |
| `Events.Execute` | Scheduler for world mutations | `Game/Events.cs` |
| Fauna quarterly growth / movement | Tier breed, random MOVE, split | `engine-wishlist.md`, `fauna.md` |
| Wild fauna AI (14–17) | Roam/forage without player orders | Events or GM orders |
| Regional hazards | Tornado, earthquake, wildfire by region-type | `RegionalEffects` |
| Planetary conditions | Solar flare, ideal season, dust storm | `PlanetaryEffects` |
| Hostility flip (12 / 13) | First spaceship production on planet → default enemy | `UseOrder` / Produce hook |
| Militia yearly raid | 3× `inftry` toward random player HQ on planet | Events |
| Contract triggers | `survive-weeks`, `region-resource-below`, `capture-stack`, multi-reward | `IContractTrigger`, `Contract` |

**GM until live:** hand-sim flip/raids in run-local `gm/decisions.md` ([Set 5](#set-5--run-the-table-now-gm)).

---

## Set 4 — Combat & equipment depth (TDD, later)

| Item | Objective | Wishlist / code |
|------|-----------|-----------------|
| Range bands | `long` / `middle` / `close`; artillery second line | `Battle`, catalog `range` |
| Aerial combat | Fighters above ground lines | `Battle`, hangar modules |
| **Fauna engage tags (tech / equipment)** | Gate **ATTACK** vs tagged fauna (e.g. **aerial**, **rock-mask** / burrow, **vacuum** belt critters) — requires matching tech, module, or cargo item | `engine-wishlist.md`; `AttackOrder`, `Battle`; see [`fauna.md`](../../play/designer/fauna.md) |
| Item radiation / vacuum bonuses | Vests, suits, dosimeters | `ItemType`, battle/medical |
| `capital` / `ark` module group | L10 hull naming | `EModuleTypesGroup` |
| `REPAIR` without operational repairer | Fix captured / heavily damaged guns | `play/player/order_wishlist.md` |
| `medfac` heal path | L2 clinic on weekly wounded path | `technologies_wishlist.md`, upkeep |

---

## Set 5 — Run the table now (GM)

| Item | Objective | Suggested surface / owner |
|------|-----------|---------------------------|
| Quarter ritual | isolate → publish → 10 orders → `turn.ps1 <id> <N>` → win scan → `next` | `play/README.md` |
| **Enable GM log on turns** | Run `turn.ps1 -GmLog research` or `-GmLog all` (or `$env:GM_LOG`) so **`turn/gmturn-log.{N}.txt`** exists for visualization | `play/turn.ps1`, `Game.exe /gm-log` |
| Manual `/no-turn` | UN CONTRACT/PRESS until script exists | Documented `Game.exe` line |
| `gm/decisions.md` | Timestamped hand-sim rulings (flip, raids, grants) | Gitignored run `gm/` |
| `gm/beat-queue.json` | Designer vector ids, target turn, applied flag | Gitignored run `gm/` |
| `gm/quarter-checklist.md` | Stale `turn/order.*`, explicit turn N, publish | Gitignored run `gm/` |
| `gm/orders.1.*` staging | Optional UN on full turn via `turn.ps1` | `play/turn.ps1` behaviour |
| Post-`draft-run` isolation audit | Human gate before `turn.ps1` when using LLM drafts | `tools/player-agent/` |
| Order-window status ritual | `accepting-orders` → refresh at partial submit → `processing` at 10 | `generate-status.ps1` |
| Endgame packet | Final status push, archive run id, campaign closed | GM commit message + status |
| **Unified GM console (web)** | **Single page: review faction reports, run engine without advancing turn counter, advance turn in a separate explicit step** | **See [Set 6 — GM console](#set-6--platform--automation--comms)** |

---

## Set 6 — Platform, automation & comms (architect + implementers)

### GM console & turn control

| Item | Objective | Suggested surface / owner |
|------|-----------|---------------------------|
| **Unified GM page** | One UI to open current-turn reports (all factions or scoped), trigger **`/reports`**-equivalent and **full execute without `Turn++`**, and **promote turn** (`gameout` → `gamein`, or hosted equivalent) as a **separate confirmed action** | **`game-host/` GM routes + static or Astro admin route; mirror semantics of `play/reports.ps1`, `Game.exe /no-turn`, `play/turn.ps1`, `play/next.ps1`** |
| **GM log visualization** | **Parse and browse `gmturn-log.{turn}.txt`** (Windows-1251, written when `/gm-log` or `turn.ps1 -GmLog` / `$env:GM_LOG` enables channels). **Research view:** timeline of `[research breakthrough]` sections — **faction**, lab stack, target pool, **`selected=` tech id** per week/turn. **Aggregate view:** merge logs across turns + optional **`gamein.xml`** faction `<technology name="…"/>` for **cumulative “researched by whom”** (all factions 1–13). Filter channels: research / battles / market | **GM console tab; `game-host` upload or read from run `turn/`; parser for key=value lines in `Game/reports/TurnGmLog.cs`; tests with `Tests/TTurnGmLog.cs` fixtures** |
| Split “simulate” vs “commit” | **Simulate:** load state, run 13 weeks or reports-only, show diffs/logs, **no save** or save to scratch path. **Commit:** save `gameout`, bump turn, refresh lobby status | game-host session API; optional `Game.exe` flags only if ADR-approved |
| `play/no-turn.ps1` | Wrap `/no-turn` + UN order staging + optional `next` | Implementer; GM documents in README |
| `/check` in play pipeline | Order lint before `turn.ps1` | `OrdersReader.Check` + script hook |
| NPC 12 / 13 on full turns | Militia `order.*` when designed | TDD + `turn.ps1` copy rules |
| Engine CI on GHA | Restore → build → `Tests.dll` | `.github/workflows/` |
| Test categories | Fast vs full PR gates | ADR-0004 |
| Player-agent in GM playbook | `ingest-rag` + `draft-run` with audit | `local-player-agent.md` |
| RunPod ops ADR | game-host GPU vs player-agent GPU | `docs/architecture/adr/` |

### Website & client UX

| Item | Objective | Suggested surface / owner |
|------|-----------|---------------------------|
| **Technology illustrations** | Picture per tech (or tier/icon set) on lobby and/or manual pages | **`website/` static assets; map `technology/@name` → image URL; designer art brief in `play/designer/`** |
| **Fauna illustrations** | Icons for fauna factions / module types in reports and lore | **`website/` + optional embed in visual tool legend** |
| **Module stack illustrations** | Hull / settlement / key module silhouettes for stacks referenced in reports | **Catalog `module/@name` or `group` → asset; campaign catalog ids ≤6 chars** |
| Asset pipeline | Naming convention, fallbacks when missing, WebP, cache headers | `website/public/images/` or CDN; document in `delivery/website.md` |
| **Hover context in client** | **Tooltip / popover on map cells, stacks, tech links, market lines — id, name, blurb, link to rules** | **`tools/visual-tool/` and/or game-host `/client`; parse report XML + catalog snippets; no secrets in hover payload** |
| Hover data contract | Stable JSON or HTML `title` fields from report XML + read-only catalog fragment API | game-host `GET /api/catalog/snippet?id=` or baked static JSON from `play/campaign/data.xml` |
| **Tech tree visualization** | **Interactive graph** of campaign technologies: nodes = tech id / level / branch; edges = **`requires`** (and optional `use-produce` module unlocks). **Per-faction overlay:** known vs unknown from save or report; **GM overlay:** all factions’ known set from `gamein.xml` (multi-color or filter by faction 2–11, UN 1, militias 12–13) | **`website/` public reference tree from baked JSON; GM console + `/client` faction-scoped tree; source `play/campaign/data.xml` + [`play/designer/technology.md`](../../play/designer/technology.md); build script `website/scripts/build-tech-tree.mjs` (or game-host at startup)** |
| Tech tree UX | Pan/zoom, search by id/name, click → description + linked modules/items; show **who researched** when GM log + save merged | D3 / React Flow / Mermaid interactive; reuse tech illustrations row when assets exist |
| **Multi-select units (Ctrl+click)** | **Ctrl** (or Cmd) toggles stacks/units on the map; **Shift+click** optional range on same region list. Selection set drives both detail and orders panes | **`tools/visual-tool/` + game-host `/client`; map layer hit targets from report XML stack ids |
| **Selection detail panel (top-right)** | For **one or many** selected units, show a **superset summary**: shared location/region, union of module types, aggregate crew/cargo/energy where additive, flags only if true for **all** selected (e.g. “all operational”), per-unit rows when fields differ. Single selection = full stack detail (existing behaviour) | Top-right inspector pane; data from parsed report + optional draft `order.*` merge when editing |
| **Orders window ↔ selection** | **Orders pane lists only orders belonging to selected unit(s)** — nested order tree per stack, combined list with stack id prefix when multi-select. Empty selection → faction-wide order list or placeholder. Draft edit scope: append/change orders for selected stacks only | Orders panel component; filter `OrdersReader`-equivalent structure from loaded turn draft or report-embedded order hints if present |
| **XML report view / download** | **View** faction-scoped `report.{turn}.{faction}.xml` in-client (pretty-print / collapsible tree / optional syntax highlight). **Download** as file (`report.{turn}.{faction}.xml`, correct Windows-1251 or UTF-8 export label). PBEM: open local copy from `factions/NN/` when GM shares file out-of-band is insufficient — engine already writes XML when `xml-report` is true (campaign default) | **`tools/visual-tool/` tab or drawer; game-host reuses `GET /api/session/report.xml` + `Content-Disposition` download route; GM console: pick faction + turn, same file from run `turn/`** |
| **Maximize events pane (swap focus with galaxy map)** | **Layout toggle:** expand **Events** / turn log / `EventReports` panel to primary viewport; **collapse or minimize galaxy map** (regional + system views) to a strip, icon, or secondary tab. Reverse toggle restores map-first layout. Persist preference in `localStorage` | **`tools/visual-tool/` layout shell; game-host `/client`; keyboard shortcut optional (e.g. `E` / `M`)** |

### Notifications & email

| Item | Objective | Suggested surface / owner |
|------|-----------|---------------------------|
| **Email server deployment** | Outbound mail for turn ready, deadline, contract awarded, password reset (if ever needed) | **Railway / VPS SMTP relay, Resend, SendGrid, or self-hosted Postfix — ADR for provider, secrets, rate limits** |
| Email templates | Turn N open, reports isolated, N−1 factions submitted, processing started | HTML + plain text; Windows-1251 awareness for quoted report excerpts optional |
| Opt-in per faction | Email in run `persona.md` or lobby profile; never commit live addresses to repo | Gitignored run data |
| **Discord notifications** | Webhook posts: status transitions (`reports-out`, `accepting-orders`, `processing`), optional @role on deadline | **`game-host` hook after `generate-status` equivalent; or GitHub Action on status.json push** |
| Discord ↔ run binding | One webhook per campaign run id; test channel vs prod | `game-host` env `DISCORD_WEBHOOK_URL` |
| Notification dedup | Don’t spam on every partial order submit unless configured | Debounce in status generator |

---

## Set 7 — Designer content (feeds Sets 2–4 & website art)

| Item | Objective | Owner |
|------|-----------|--------|
| Mid-game contract vectors | Pirates, bombardment, empty-system wrecks | `play/designer/contracts.md` + run `gamein` |
| New beats (optional) | Alderson queue, Gate sidelobe charters, ice-export ladder, belt claim, CME net, split-orbit wreck, dust-season Anvil | Add rows to `engine-wishlist.md` when engine-ready |
| **Art brief for website** | Style guide (hard-science, no magic), list of priority tech/fauna/module ids for Set 6 images | `play/designer/` markdown |
| Hostile city stacks | Rootfast / Crusthold archive arc XML | Designer run `gamein` |

---

## Engine stubs (quick reference)

| Surface | Status | Primary set |
|---------|--------|-------------|
| `Events` pipeline (`Request`, `EventsReaders`, `Events.Execute`) | Stub (+ fauna rumors) | 3 |
| `OrdersReader.Check` | Stub | 6 |
| `BUY … EVERYWHERE` / `IN <region>` | Local only | 2 |
| `DataFile.LoadXml` / `SaveXml` (some paths) | Partial | `future-work.md` |
| `EventReports` vs `Events` | Live vs stub — do not conflate | — |

---

## New ideas backlog (not yet on engine wishlist)

1. Alderson transit queue (clearance time/cash on concurrent `JUMP`).
2. Passive Gate sidelobe UN research charters (empty systems).
3. Aeolus ice-export `give-module` ladder.
4. Belt claim registry (`survive-weeks` + drill).
5. Convoy escrow markets (Fomal–Helios trade).
6. CME early-warning net (feeds planetary conditions).
7. Split-orbit consortium wreck (two-faction research).
8. Dust-season Anvil contract (until regional hazards live).

---

## Implementation notes (added 2026-10-17)

### Unified GM page

- **Reports without progressing:** same as `Game.exe … /reports` — load `gamein.xml`, `GenerateReports`, no `Execute`, no `SaveGame`.
- **Run turn without progressing:** ambiguous in PBEM — clarify as either (a) **full `Execute` + save to scratch** without copying to next turn’s `gamein`, or (b) **`/no-turn`** for CONTRACT/PRESS only. UI should label both.
- **Progressing turn separately:** explicit **Promote turn** = today’s `play/next.ps1` (copy `gameout.N.xml` → `gamein.xml`) plus status refresh; require confirmation and show turn number.

### Website pictures

- Start with **campaign catalog** ids in `play/campaign/data.xml`; fall back to generic group icon (`frigate`, `city`, fauna faction).
- Keep **Tests/data.xml** art out of scope unless SampleGame docs need icons.

### Email & Discord

- **Never** attach full faction reports or passwords to webhooks/email; link to authenticated game-host session or remind players to open isolated text reports.
- Prefer **Discord** for ops visibility; **email** for players who don’t monitor Discord.

### Hover context in client

- Source: faction report XML (stack names, region ids) + public catalog names/descriptions (no unrevealed tech spoilers unless report already revealed).
- Performance: lazy-fetch snippet on first hover; cache per session.

### GM log visualization (research by whom)

- **Live engine output:** `TurnGmLog.WriteFile` → `{turn-dir}/gmturn-log.{turn}.txt` ([`Game/reports/TurnGmLog.cs`](../../Game/reports/TurnGmLog.cs)). Channels: `research`, `battles`, `market`, `all`. CLI: `/gm-log research,battles`; play: `turn.ps1 -GmLog all`.
- **Research sections** log breakthrough dice and **`selected={techId}`** with **`faction={id}`** and lab stack id — use for **turn-by-turn** “who got what this quarter.”
- **Cumulative state** is authoritative in save XML: each `<faction><technology name="…"/></faction>` in run `data/gamein.xml` / `gameout.*.xml` ([`Faction.LoadXml`](../../Game/data structures/Faction.cs)). GM UI should show **both**: event log (when/how) + save snapshot (current known set).
- **Player-facing tree** must not expose other factions’ unknown tech unless report/intel rules allow; **GM tree** shows all factions with toggle.
- Optional later: structured JSON gmlog alongside `.txt` (engine change — ADR if added).

### Tech tree visualization

- **Graph build:** walk `play/campaign/data.xml` `<technology>` nodes; edge on `@requires` (multi-require AND as separate edges or grouped node — pick one in ADR).
- **Levels:** use catalog `level` attribute; layout by level bands (L0–L10) per [`play/designer/technology.md`](../../play/designer/technology.md).
- **Three surfaces:** (1) **lobby / docs** — spoiler-safe full tree, no faction overlay; (2) **player client** — overlay from authenticated faction’s known tech in session save; (3) **GM console** — all factions + link from gmlog `selected=` events to tree nodes.
- Regenerate JSON when campaign catalog changes (same cadence as `basic_technologies.md` sync).

### Multi-select, detail superset, orders pane (client wishlist)

- **Interaction:** plain click = single select (replace set); **Ctrl+click** = toggle unit in selection; **Escape** = clear. Visual: selected stacks highlighted on regional map and stack list.
- **Top-right superset:** when `|selection| > 1`, show header “N units selected” then grouped fields — **same value once**, **conflicting values** as bulleted per stack id (e.g. ` [117] operational`, `[450] disabled`). Include location if all share region/orbit; else list locations. Do not double-count nested modules across stacks unless user selects parent and child together (document rule: selection is always **root stack ids** from report unless nest drill-down is added later).
- **Orders window:** filter draft orders (`order.{faction}.txt` parse tree or in-memory model) by `subject` stack id ∈ selection. Multi-select = **concatenate** sections sorted by stack id; editing one block must not drop orders for other selected stacks. If selection empty, show all faction orders (current default) or prompt “select a unit on the map.”
- **GM vs player:** same UX; GM may select across factions only if console is in multi-faction mode (otherwise lock to one session faction).
- **Dependencies:** stable stack id in report XML (already required for visual tool); order draft loader in client (game-host session API or local file in PBEM tooling).

### XML report view / download

- **Source files:** `turn/report.{turn}.{faction}.xml` ([`play/player/rules.md`](../../play/player/rules.md)); written on full turn and on `/reports` when faction `xml-report` is enabled. **Not** copied into `play/runs/.../factions/NN/` by `isolate.ps1` (text only) — hosted client and GM run dir are the primary XML paths.
- **View:** read-only panel; validate well-formed XML client-side; link to ADR-0010 / exit `<target>` docs for map-related nodes.
- **Download:** `GET /api/session/report.xml?download=1` or dedicated route; filename must include turn + faction id; do not expose other factions’ XML on player session.
- **GM:** list available `report.*.{1–13}.xml` in run turn folder; view/download any (ops only, not public lobby).

### Maximize events pane vs galaxy map

- **Events content:** stack/person/faction **`EventReports`** lines from report text/XML (orders executed, damage, market, contracts, rumours). Same data as report “Events” sections — not the engine turn-start **`Events`** pipeline stub.
- **UX:** one control (“Maximize events” / “Show map”) swaps which pane gets ~full height; map may stay as thumbnail for context. Mobile: events-first default optional.
- **Does not** replace XML/text report download; complements reading long event streams without scrolling a tiny sub-panel.

---

## Handoff cheat sheet

| Role | Read first |
|------|------------|
| TDD | Set 1–4 rows → failing test in `Tests/` |
| Designer | Set 7 + open `engine-wishlist.md` rows |
| GM | Set 5 + GM console items in Set 6 |
| Website / client | Set 6 website + hover + **tech tree** + gmlog parser UI, `delivery/website.md` |
| Architect | Set 0 + email/Discord ADR in Set 6 |
