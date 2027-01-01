# Campaign play scripts

**Dev / AI isolation** play loop for factions **2–11** (player-agent testing). Not the public beta path.

**Open beta (primary):** [`game-host/`](../game-host/README.md) — faction auth, session API, visual tool.

**Hosted beta GM scenarios (Docker + ngrok):** [`hosted-beta-gm.md`](hosted-beta-gm.md).

Engine version: `Game/Program.cs` → `EngineVersion`.

The **campaign-gm** agent (`.cursor/agents/campaign-gm.md`) **executes** these scripts and keeps this README accurate. It does **not** write or patch `play/*.ps1`, C#, or tests. Missing automation is listed under [Gaps](#gaps) — implementers add scripts; the GM only documents and runs them.

PBEM helpers orchestrate folders under `play/runs/<id>/`. The engine stays batch file-in/file-out ([ADR-0003](../docs/architecture/adr/ADR-0003-filesystem-pbem-batch.md)).

## Build Game.exe (Windows)

From the repo root:

```
nuget restore SpaceAge.sln
msbuild SpaceAge.sln /p:Configuration=Debug
```

Output: `Game\bin\Debug\Game.exe` (`bin/` is gitignored). Scripts that invoke the engine default to that path. Pass `-Exe path\to\Game.exe` to override.

## Layout

`play/runs/` is gitignored because it holds **passwords + gamein**. After `init-run`:

```
play/runs/<id>/
  data/                          Game.exe /data
    data.xml                     copy of play/campaign/data.xml
    gamein.xml                   copy of play/campaign/gamein.1.xml with factions 2–11 passwords patched
  turn/                          Game.exe /turn-dir  (empty after init)
  factions/
    02/  persona.md
    …
    11/  persona.md
```

Later:

| When | Path | Notes |
|------|------|--------|
| `/reports` | `turn/report.1.{1–13}.txt` and `.xml` | Seed `turn="1"`; campaign factions have `xml-report="True"` |
| isolate | `factions/NN/report.{T}.{id}.txt` only | NN = `02`–`11`; never `.xml`; never 1/12/13 |
| `/player` or `draft-run` draft | `factions/NN/order.{id}.txt` (latest draft) or `orders.{id}.{T}.{version}.txt` | UTF-8; **T** = report turn from `report.{T}.{id}.txt`; **version** = submit/draft sequence |
| campaign-ai | `factions/NN/story.md` | Plan: review + strategic (system, 4q) + tactical (planet/moon, 1q) + win (galaxy, T≥10) |
| `turn.ps1` | `turn/order.{id}.txt` | Windows-1251 copies from latest `orders.{id}.{T}.{version}.txt`, else `order.{id}.txt` |
| rename only | `normalize-order-filenames.ps1 -Run <id>` | Renumbers versions by file timestamp; merges legacy `T+1` names when only one report exists |
| full exe | `data/gameout.{N}.xml`, `turn/report.{N}.*` | Seed 1 → N = **2** |
| `next.ps1` | overwrite `data/gamein.xml` from `data/gameout.{N}.xml` | Keep all `gameout.*` |

Never put `gamein.xml`, `gameout*.xml`, `play/campaign/gamein.1.xml`, or any `report.*.xml` in a faction folder. Never create `factions/01`, `12`, or `13`. Never point `/data` at `play/campaign/`.

## Exact Game.exe lines

From the repo root (`<id>` is the run id):

```
Game\bin\Debug\Game.exe /data play\runs\<id>\data /turn-dir play\runs\<id>\turn /reports
Game\bin\Debug\Game.exe /data play\runs\<id>\data /turn-dir play\runs\<id>\turn
Game\bin\Debug\Game.exe /data play\runs\<id>\data /turn-dir play\runs\<id>\turn /no-turn
```

- `/reports` — load + `GenerateReports`; no `Execute`; no `SaveGame`. Seed 1 → `report.1.*`.
- Full run — `turn++` first. Seed 1 → `report.2.*` + `data\gameout.2.xml`.
- `/no-turn` — between-turn `CONTRACT` / `PRESS` only (no `turn++`). Not wrapped by a `play/*.ps1` yet; GM may run this line. `/check` is unused.

## Script examples

From the repo root (`powershell -NoProfile -File` if execution policy blocks `.\`):

```
.\play\init-run.ps1 demo
.\play\init-run.ps1 demo -Seed 20260829 -Force
.\play\reports.ps1 demo
.\play\isolate.ps1 demo
.\play\turn.ps1 demo
.\play\turn.ps1 demo 3
.\play\next.ps1 demo
.\play\next.ps1 demo 3
```

Optional `-Exe path\to\Game.exe` on `reports.ps1` / `turn.ps1`. **`turn.ps1 <run> <N>`** sets processing turn **N** explicitly: copies `data/gameout.(N-1).xml` → `gamein.xml`, clears persisted `<orders>` in that snapshot (avoids stale stack ids from an earlier save), loads `orders.*.(N-1).*`, runs the engine, isolates `report.N.*`. Without **N**, turn and order bucket are inferred from `gamein` only (easy to mis-read after a partial rollback). `turn.ps1` also accepts `-GmLog` (e.g. `all`) for `gmturn-log.{turn}.txt` in the run turn folder; when omitted, uses `$env:GM_LOG` if set. `init-run.ps1` accepts `-Exe` for consistency but does not launch the engine. **`next.ps1 <run> <N>`** copies `data/gameout.{N}.xml` → `data/gamein.xml` (`next.ps1 demo 3` uses `gameout.3.xml`). Omit **N** to promote the latest `gameout.*`. Named `-Turn N` still works.

Typical first quarter: `init-run` → `reports` → `isolate` → (ten order files in faction folders) → `turn` → `next`.

Automated AI loop (after isolate): `ingest-rag` → `draft-run` → GM review → `turn`.

```
.\play\generate-status.ps1 demo
```

Refreshes `website/public/status.json` without running the engine. `isolate.ps1`, `next.ps1`, and `turn.ps1` call this automatically after they finish.

Shared helpers live in `play/_common.ps1` (dot-sourced; not invoked directly).

## RAG refresh after isolate (Phase 4)

After `Game.exe` (or reports-only) and isolate copies `report.{turn}.{faction}.txt` into each `play/runs/<id>/factions/NN/` folder, refresh per-seat indexes **before** drafting the next turn:

```powershell
# All AI seats (factions 2–11), incremental: latest report + story + last 3 order turns
.\play\ingest-rag.ps1 -Run smoke-test -Mode campaign

# Plan only (no Ollama calls)
.\play\ingest-rag.ps1 -Run smoke-test -Mode campaign -DryRun

# Single seat (manual fallback)
dotnet run --project tools/player-agent/PlayerAgent.csproj -- `
  ingest-faction --mode campaign --run smoke-test --faction 2
```

Do **not** run `ingest-shared` on every turn unless `play/player/rules.md`, tech manuals, or `play/player/battle.md` changed ([Phase 5](../docs/architecture/delivery/local-player-agent.md)).

## Shared RAG refresh after engine / catalog updates (Phase 5)

After `/player` docs-only refresh (or human edit) when rules, battle, tech manuals, or `Tests/data.xml` / `play/campaign/data.xml` change:

```powershell
# Rebuild campaign shared index + allowlist + spot-check
.\play\refresh-shared-rag.ps1 -Mode campaign -SpotCheckVerb MOVE -SpotCheckTech helium

# Both test and campaign indexes on one machine
.\play\refresh-shared-rag.ps1 -Mode both

# Plan only
.\play\refresh-shared-rag.ps1 -Mode test -DryRun
```

Optional `-NoteRun <id>` appends a rebuild note to `play/runs/<id>/README.md`. Per-faction indexes are unchanged unless report templates or draft syntax examples need updating.

### Campaign-ai handoff

When `/campaign-ai` updates `story.md` for a seat, re-ingest that story chunk before `draft`:

```powershell
dotnet run --project tools/player-agent/PlayerAgent.csproj -- `
  ingest-faction --mode campaign --run <id> --faction <n> --story-only
```

`/campaign-ai` continues to own strategy text; the runner consumes `story.md` as RAG + prompt-pack input.

## Batch order draft (Phase 6)

After per-seat RAG refresh, draft all AI seats with the local runner. Cursor `/player` remains valid for single-seat or human-in-the-loop work ([`play/player/README.md`](../play/player/README.md)).

```powershell
# Typical loop after ingest-rag
.\play\draft-run.ps1 -Run smoke-test -Mode campaign

# Prompt packs only (audit + RAG, no chat)
.\play\draft-run.ps1 -Run smoke-test -Mode campaign -DryRun

# Isolation audit without drafting
dotnet run --project tools/player-agent/PlayerAgent.csproj -- `
  audit-isolation --mode campaign --run smoke-test
```

`draft-run` audits shared and faction indexes first (no cross-seat report leakage), then drafts AI seats **6–11** sequentially (skips human-led **2–5**; see `$HumanLedFactionIds` in `play/_common.ps1`) against one Ollama host. Results append to `play/runs/<id>/gm/isolation-audit.md`. Remote batches require `PLAYER_AGENT_BUDGET_USD` and auto-track usage under `tools/player-agent/.data/usage/`; cost notes land in `play/runs/<id>/gm/llm-usage.md` ([Phases 7–8](../docs/architecture/delivery/local-player-agent.md)).

## GM operations

Invoke `/campaign-gm` to run a table. GM loop (same mermaid as [campaign-play.md](../docs/architecture/delivery/campaign-play.md)):

```
init-run → reports → isolate → publish-status → ingest-rag → draft-run (or ten isolated campaign-ai / /player) → turn → win check → next → publish-status
```

**`/campaign-gm`** runs `generate-status.ps1` and commits/pushes `website/public/status.json` to `master` after lobby-visible steps (see [Publish to the live site](#publish-to-the-live-site)).

### Live status feed (`website/public/status.json`)

Phase 2 publishes lobby status for the public site. The GM **does not** hand-edit JSON — `play/generate-status.ps1` writes it from the run directory.

| When | Script | Typical `status` |
|------|--------|------------------|
| Run initialized, reports not yet isolated | — | `not-started` |
| After `isolate` (reports in `factions/NN/`) | auto | `reports-out` |
| Players submitting `factions/NN/order.{id}.txt` | auto on refresh | `accepting-orders` |
| All ten drafts present, before `turn` | auto | `processing` |
| After `turn` + isolate (drafts cleared) | auto | `reports-out` |
| After `next` (new `gamein.xml`) | auto | `reports-out` until orders arrive |

**Automatic hooks:** `isolate.ps1`, `next.ps1`, and `turn.ps1` call `Update-WebsiteStatus` at the end. `turn.ps1` also deletes consumed faction order drafts so the dashboard returns to `reports-out`.

**Manual refresh** (e.g. mid order collection):

```
.\play\generate-status.ps1 <id>
```

**Optional order deadline** — create `play/runs/<id>/gm/schedule.json`:

```json
{ "nextTurnAt": "2026-09-15T23:59:59Z" }
```

ISO-8601 UTC. The site shows the timestamp or "GM-scheduled" when null. Override for one run:

```
.\play\generate-status.ps1 <id> -NextTurnAt "2026-09-15T23:59:59Z"
```

See [website.md](../docs/architecture/delivery/website.md) and the **Status JSON generator** section below.

#### Publish to the live site

`/campaign-gm` pushes status after isolate, turn, next, and manual refreshes (unless the human says hold):

```powershell
.\play\generate-status.ps1 <id>   # skip if isolate/turn/next just ran
git add website/public/status.json
git commit -m "status: <id> turn N, reports-out"
git push origin master
```

CI on `master` rebuilds and deploys to [https://sentinemodo.github.io/SpaceAge-2024/](https://sentinemodo.github.io/SpaceAge-2024/). Commit **only** the generated JSON — never `play/runs/` or hand-edited fields.

Optional **between-turn** (UN contracts and press) uses `/no-turn` **before** collecting player orders or after `next`, never mixed with leftover `turn/order.{2–11}.txt` (the engine globs all `order.*`).

### Between-turn (`/no-turn`)

There is no `play/no-turn.ps1`. Until one exists, from repo root:

```
Game\bin\Debug\Game.exe /data play\runs\<id>\data /turn-dir play\runs\<id>\turn /no-turn
```

Stage only GM/UN orders (typically `turn\order.1.txt`, Windows-1251, `#faction 1 ""` then `CONTRACT` / `PRESS` per `play/player/rules.md`). Flavour and contract ids come from `/game-designer` + `/player` — the GM does not invent them. `/no-turn` does not increment the turn; `SaveGame` writes `data\gameout.{currentTurn}.xml`. Promote with `.\play\next.ps1 <id> <currentTurn>` when that file is the snapshot you want as the next `gamein.xml`.

New wrecks or receivers that are not live `CONTRACT` orders: `/game-designer` patches the **run** `data\gamein.xml` only, not committed `play/campaign/gamein.1.xml`.

### Win (crude, from text reports)

- **Solitary:** one player `corphq` left among factions 2–11.
- **Bloc:** surviving players have **mutual** `DECLARE FACTION <id> ALLY` (one-way does not count) and every other player HQ is gone.

NPC 1 / 12 / 13 do not decide this win.

### AI players (`/campaign-ai`)

One call per faction **2–11**. Workspace is `factions/NN/` plus `play/player/rules.md` (and `play/player/campaign/basic_technologies.md` when it exists). Each call reviews the previous `story.md` against this report, writes a new story (**strategic** = 4 quarters / system, **tactical** = next quarter / planet or moon, **win** = galaxy-wide when report turn ≥ 10), then invokes `/player` with the **tactical** objective (catalog **path** `play/campaign/data.xml` — campaign-ai does **not** open that XML). TDD or designer gaps wait for **human approval**. Do not feed catalog XML, `gamein.xml`, XML reports, or other factions' files.

## Encoding

- Catalog / gamein / reports / `/turn-dir` orders: **Windows-1251**.
- `/player` and `draft-run` drafts UTF-8 in `factions/NN/`; `turn.ps1` writes 1251 into `turn\`.
- `persona.md`: UTF-8.
- `story.md`: UTF-8 (campaign-ai).

Orders header: `#faction <id> "<password>"` (see `play/player/rules.md`).

UTF-8 order drafts under faction folders are converted to Windows-1251 before `Game.exe`. See [ADR-0002](../docs/architecture/adr/ADR-0002-windows-1251-io.md).

## Isolation

Text reports only into `factions/02`–`11`. No XML reports. No faction 1/12/13 folders. No gamein/gameout in a faction folder.

## NPC orders

Faction **1** (UN): versioned drafts in `gm/orders.1.{turn}.{version}.txt` (UTF-8); `turn.ps1` copies the latest match to `turn/order.1.txt` (1251) when present. Legacy `gm/order.1.txt` still works. Factions **12 / 13** submit no `order.*` until a later GM/raid slice.

## Passwords

Generated at init (10 ASCII characters, no quotes or backslashes); stored in the **run** `gamein.xml` and each `persona.md`. Committed `play/campaign/gamein.1.xml` placeholders are **not** live. Do not publish run passwords in this README.

## Gaps

Not scripts yet (GM documents and may run the documented `Game.exe` line; GM does **not** add these files):

| Need | Notes |
|------|--------|
| `play/no-turn.ps1` | Wrap `/no-turn` + UN `order.1.txt` staging + optional `next` |
| NPC 12/13 orders on a full turn | `turn.ps1` copies factions 2–11 plus optional UN `gm/orders.1.*`; militia raids / hostility-flip later |

Do not point `/data` at `play/campaign/`. Do not commit `play/runs/`.

## Status JSON generator

Run from repo root:

```powershell
pwsh -NoProfile -File ./play/generate-status.ps1 <RunId>
```

Linux/CI fallback: `node website/scripts/generate-status.mjs <RunId>`

Writes `website/public/status.json` (turn, per-faction submission state, lobby status). Reads `play/runs/<RunId>/data/gamein.xml`, faction `order.*` / isolated reports, optional `gm/schedule.json` (`nextTurnAt`).

`isolate.ps1`, `next.ps1`, and `turn.ps1` call `generate-status` at end of each step. Website checks: `cd website && npm run check && npm test && npm run build && npm run test:e2e`. Keep `play/generate-status.ps1` and `website/scripts/generate-status.mjs` in sync.
