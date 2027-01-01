# Player order syntax (agent / RAG manual)

**Human-facing publish copy:** [`docs/human/rules.md`](../docs/human/rules.md) — website SSOT, no code references.

Checked **2 Oct 2026** against engine **0.8.003** (`Game/Program.cs` → `EngineVersion`).

Sources: `Game/orders/EOrderType.cs`, `Game/orders/OrderFactory.cs`, `Game/orders/OrdersReader.cs`, `Game/orders/Orders.cs`, `Game/orders/JumpOrder.cs`, `Game/orders/MoveOrder.cs`, `Game/orders/LongOrder.cs` (`CanOperate`, atmosphere and effective location), `Game/orders/SetOrder.cs` (`ENERGY`, `SHARING`, …), `Game/orders/SeeOrder.cs` / `Game/orders/ESeeScope.cs`, `Game/orders/UseOrder.cs` (underwater settlement seat tender), `Game/visibility/StackVisibility.cs`, `Game/game/SpaceTransit.cs` (`f(ΔAU)`, mass factor, baked space-exit weeks), `Game/Game.cs` (week loop, `GenerateOffers`, `ProcessBuyOffers`), `Game/Program.cs` (`/data`, `/turn-dir`, `/reports`, `/no-turn`, `/check`), `Game/Research.cs` (weekly output, breakthrough, preference, space-object proximity and reveal), `Game/SurveyReports.cs`, `Game/data structures/SurveyObjects.cs`, `Game/data structures/ModuleStack.Upkeep.cs` (sick bay, medical consume, quarterly maintenance, high-gravity bill, `AllowBank` on cash upkeep), `Game/data structures/ModuleStack.Economy.cs` (`AllowBank`, `HasBankAccess`), `Game/data structures/ModuleStack.Energy.cs` (regional pool, priority allocation, `SET ENERGY`), `Game/data structures/ModuleEnergyPriority.cs` (default priority by module group), `Game/data structures/ModuleStack.Reporting.cs` (`Visible`, nested report filter, `IsUnderwaterStealthy`, `energy priority` line), `Game/data structures/Location.cs` (`HasUnderwaterPresence`), `Game/data structures/Galaxy.cs` (`LoadXml` / `LoadExits` / save of environment attrs, belt and alderson exits), `Game/data structures/Alderson.cs` (`PairName`, orbit only), `Game/data structures/Belt.cs` (`LocationType` space), `Game/data structures/Planet.cs` / `Moon.cs` (`HasEnvironmentAttrs`), `Game/data structures/ELocationType.cs` (`atmosphere`), `Game/data structures/BodyEnvironment.cs` (`EffectiveLocationType`, `HasAtmosphereResources`, `LaunchSurcharge`, `SurfaceOrbitSurcharge`, `BansNonShuttleSurfaceHop`, settlement temperature, gravity), `Game/data structures/Orbit.cs` (`HasAtmosphere`, orbit resources), `Game/data structures/ModuleType.cs` (`Detection` / `Stealth`, `IsShipHullType` / `IsShuttleUnit` / `Underwater`), `Game/data structures/Technology.cs` (`DetectionBonus`), `Game/data structures/Exits.cs` / `ExitMode.cs` / `Region.cs` (region **Exits:** lines), `Game/data structures/Faction.cs` (blank line before `Bank report:`), `Game/reports/ReportWriter.cs` (faction report sections and blank lines), `Game/battle/Battles.cs` (blank line between consecutive battles), `Game/game/DataFile.cs` (`LoadLocationType`, `LoadOrders` / `SaveOrders` delegate to `OrderXml`), `Game/game/OrderXml.cs` (XML switch, including `jump`), `Game/game/ModuleTypeGroupXml.cs` (`RESEARCH GROUP` tokens), `Game/game/CatalogLoader.cs` (`planet-atmosphere`, `location-type`, `underwater`, `detection`, `stealth`), `Game/game/Market.cs` (`GetPrice`, `payBuyer`, `availableFunds`), `Game/game/Market.Clearing.cs` (regional buy clearing, pro-rata), `Game/data structures/Offer.cs` (`GetEffectiveBidCap`, `MatchesAsk`), `Game/effects/Effects.cs` (`LoadXml` effect types), `Game/effects/Producing.cs` (omit empty `technology=`), each `Game/orders/*Order.Parse` / `Execute`. Sample prefix usage: `Tests/SampleGame/orders.*.txt`.

Not source of truth: legacy Alderson docs in [`docs/legacy/alderson/`](../docs/legacy/alderson/). Turn order files are **Windows-1251** (same as reports). Verbs are case-insensitive; most arguments are not.

**33** verbs register in `OrderFactory.ByVerb` (text via `OrdersReader`, saved games via `OrderXml`): **26 immediate**, **7 long**. See [Turn sequence](#turn-sequence), [Immediate vs long](#immediate-vs-long), and [Text vs XML](#text-vs-xml).

## Campaign setting — The Alderson Points

Human-facing copy: [`docs/human/rules.md`](../docs/human/rules.md). Canonical shutdown blurb:

In a single catastrophic day on **18 September 2152**, the Points **shut down** for no apparent reasons. **Commerce died. Colonies starved.** After **four years**, most reopened, some new points appeared some pairs become unstable. Some systems remain isolated. And **two Points that led to Earth stayed dark**, leaving only mystery and **Fear**.

## Prefixes and subjects

Order of a line after comments are stripped: **leading `-`/`+` conditions**, then **duration** (`N` on its own token, or `@` glued to the verb), then the **verb**. `OrdersReader` counts leading `+`/`-` on the first token as condition depth, then tries to read that token as a repeat count, then strips `@`/`+`/`-` from the verb.

### File headers


| Line                         | Meaning                                                                                                                             |
| ---------------------------- | ----------------------------------------------------------------------------------------------------------------------------------- |
| `#faction <id> "<password>"` | Selects the faction and sets it as subject. Password must match (`GetQuotedToken`). Must appear before stacks/people.               |
| `#modulestack <id            | newN>`                                                                                                                              |
| `#person <id                 | newN>`                                                                                                                              |
| `#end`                       | Recognized header, not an order. `finished` is reset every line, so later lines are still read — put `#end` last, as in SampleGame. |


Orders after a failed `#modulestack` / `#person` (wrong owner) are ignored until a valid subject is set.

### Comments and blanks

Empty lines are dropped. `;` and `//` start a comment; **whichever appears first** wins (`LineParser.CommentIndex`). The rest of the line is discarded.

```
#modulestack 000012
; Caste Prime Headquarters [000012]
@produce cash   // also a comment
```

### Repeat

- Default repeat is **1**.
- `N verb …` — first token is an integer: repeat **N** times (`5 use shtlas as new1`).
- `@verb …` — unlimited (`Repeat = -1`), e.g. `@produce cash`, `@use farmng`.
- A leading minus on a numeric first token is both a **condition dash** and a repeat: `-3 use armcbt as new4 for 000025` means “if the parent failed, USE three times”.

On **immediate** orders, `N` / `@` is how many **weeks** the order may succeed (once per week while it stays on the list). On **long** orders, `N` / `@` is how many **durations** to complete (`5 use` is five builds; `@produce cash` never finishes).

**When to use `@` (human-facing playbooks):**

| Pattern | Use `@`? | Example |
| -------- | -------- | ------- |
| Standing production / extraction | **Yes** | `@produce cash`, `@use farmng`, `@use hcdril` |
| Standing cargo pulls / market | **Yes** | `@get all food from <farms>`, `@get all carbon from <cdrill>` |
| One-shot market buy / sell | **No** | `buy 25 terran at 50`, `sell 50 food at average` |
| One-shot cargo move | **No** | `get 15 terran from <cargob>` (staff farm once) |
| Long job that runs once | **No** | `use twnbld as new1`, `move R00014` |
| Stage inputs **before** a long job on the same subject | **`+` prefix**, not `@` alone | `use twnbld as new1` then `+get 30 iron from <cargob>` |

Do not default every line to `@`. Over-using `@` on one-shot `GET`/`BUY`/`SELL` clutters the template and hides which orders are meant to retry every week.

### Conditions (`-` / `+`)

Leading `-` and `+` on the first token nest against **earlier orders on the same subject**. Depth is the count of those characters. Condition characters must sit on the **same token** as the verb (`-stack new1`, not `-` on its own line).

`ExecuteList` only starts an order whose `ConditionalOrders` list is **empty**. That makes the two signs opposite in practice:


| Prefix   | Stored on                                            | Effect                                                                                                                                                                                                                      |
| -------- | ---------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `-child` | parent goes into the **child’s** `ConditionalOrders` | Child is skipped until the parent **finishes** (`Executed`). Then `RemoveConditions` clears the wait. Use this to hop then build: `move O00001` then `-use filidx as new108 for 101`.                                       |
| `+child` | child goes into the **parent’s** `ConditionalOrders` | **Parent waits** until the child finishes. `move R00001` then `+get 20 iron from 200001` runs GET first, then MOVE. |

Factory town build (materials before `USE`):

```
#modulestack <factry-id>
use twnbld as new1
+get 30 iron from <cargob-id>
+get 2 titani from <cargob-id>
```

Disabled stack staging (crew/fuel before `MOVE`):

```
#modulestack new1
move R00014
+get 6 terran from <hq-id>
+get 10 oil from <hq-id>
```

Immediate and long orders share one list. A `-` under a long parent waits until that long **finishes** (`Executed`), not merely starts (`Executing`). Stack them: `--+-use`, `-+get`, `--+--give`.

## Turn sequence

From `Game.exe` (`Program.Main`) and `Game.Execute`. A turn is **13 weeks**. Combat details: `play/player/battle.md`.

### Host pipeline

`Program.Main` is public. Engine version from `Program.EngineVersion` (see `Game/Program.cs`). Flags share one parse loop: `/reports` and `/no-turn` are bare switches (no following argument); `/data`, `/turn-dir`, and `/check` take the next token.


| Flag        | Argument  | Effect                                                                                     |
| ----------- | --------- | ------------------------------------------------------------------------------------------ |
| `/data`     | directory | Catalog and saved-game directory (default: cwd).                                           |
| `/turn-dir` | directory | Orders, reports, and announcements directory (default: cwd).                               |
| `/reports`  | none      | After load, write faction reports only (below).                                            |
| `/no-turn`  | none      | After load, between-turn orders only (below).                                              |
| `/check`    | filename  | Stub. Stores the argument, then `OrdersReader.Check` returns 0. Does not parse or execute. |


Always: load catalog (`data.xml`) and the saved game. Then one branch (`/check` wins if a filename was stored):

`**/check`:** stub only. No orders, no Execute, no reports, no save.

`**/reports`:** `ReportWriter.GenerateReports(turn_dir)` only. No order load, no events, no `Game.Execute`, no `SaveGame`. Filenames use the **saved** `turn` (seed `turn="1"` writes `report.1.{faction}.txt` into `/turn-dir`). Faction XML (`report.{turn}.{faction}.xml`) is written when that faction’s `xml-report` option is true (default). Does not increment the turn and does not write `gameout`.

`**/no-turn`:** load orders, run **between-turn** immediates only (`AllowedBetweenTurns` — live text verbs: `CONTRACT`, `GRANT`, `PASSWORD`, `RUMOR`, `PRESS`), write announcements (`announce.{turn}.{faction}.txt` for new contracts at that location and for press releases), save. Pending `PASSWORD` changes apply when `/no-turn` saves.

**Full run** (none of the above):

1. `Request.Load` and `EventsReaders.Load` are **stubs** (return 0 / null). `Game.Events.Execute` is also a stub (returns 0). No GM events run.
2. Load `order.*` files (`OrdersReader`).
3. `Game.Execute` (below) — `turn++` first, so seed `turn="1"` becomes turn 2.
4. Write faction reports (`ReportWriter.GenerateReports`), then save the game (`gameout.{turn}.xml` into `/data`). After that increment the files are `report.2.{faction}.txt` (and `.xml` when `xml-report` is true) plus `gameout.2.xml`.

Text reports insert **blank lines** between major sections: after the engine-version line, between declared stances and `Events this quarter:` when declarations exist (`Faction.Report`), before/after `Technology reports:` when that section is present, before/after `**Survey reports:`** when that section is present (between technology reports and battles), before `Battles report:`, between consecutive battles (`Battles.Report`), after each space system, and before each visible region. The galaxy block ends with a blank line.

Faction report order after battles: **Contract reports:** (open charters), **Contract events:** (completions and rewards), **Bank report:** (balance plus **Account activity:** debits/credits with amount and balance after). Bank lines do not repeat under **Events this quarter:**.

**Foreign stacks in the galaxy report** use [stack visibility](#stack-visibility-reports-and-see): nested children that fail the detection check are skipped under a visible parent (you may see a settlement root but not a nested garrison). Your own stacks always report in full.

### Each turn (`Game.Execute`)

Clear last turn’s event reports, then `turn++`. Drop stale per-unit stances (`DropStaleUnitAttitudes`: missing, empty, or now-own stacks).

**Weeks 1–13**, in order:

1. Clear each subject’s “already did a long order” flag and each immediate’s `Executed` flag.
2. **Orders** (`ExecuteOrders`):
  - Every **faction** (e.g. `CONTRACT`, `PASSWORD`, `PRESS`).
  - **Module stacks that still have orders** (`HasOrders`), looping until a pass does nothing. Each stack: immediate loop → one long → immediate loop, drop finished non-repeating orders, then tick **effects** (`Moving`, `Producing*`, `Training*`).
  - **People that still have orders**, same loop (person effects are commented out and do not tick here).
3. **Sick-bay heal** — stacks whose module type heals `wndtrn` (catalog: sick bay `[sckbay]`). With medicines `[medici]` on the stack, convert up to **4 wounded per bay** into terran `[terran]` this week and consume 1 medici each. Without medicines, count unmedicated weeks and every **4 weeks** convert **2 wounded per bay**. Medical facility `[medfac]` heal is catalog-only (`target="stacked"`) and does not run here.
4. **Medical consume** — `medici` for remaining wounded/mad crew on each stack (`wndtrn` / `madtrn`). Food and breathing gas are not deducted here.
5. **Contracts** — evaluate triggers and pay rewards.
6. **Buy offers** — after all orders for the week finish (`ExecuteOrders`), `ProcessBuyOffers` runs. Local item/module `BUY` orders only post or reuse standing offers during the week (`BuyOrder.Execute`); **matching waits until this step**. **Each region** has its own market: listings follow the **offerent’s current region** (moving a trader moves its standing buy/sell to that region’s report bucket). Per region, `Market.ProcessBuyClearing` clears item and module buys against the cheapest **regional** sell for each type (pro-rata among equal bids; higher bid wins over any-price). Technology buys still use per-offer `Offer.Process`. **`BUY … EVERYWHERE` / `IN <region>`** is **stubbed** (local region only; see designer wishlist for future planetary market). `SELL` only lists; matching is from the buy side.
7. **Battles** — `Battle.StartAtLocations` then `Execute` (see `play/player/battle.md`). Then drop stale per-unit stances again.

After week 13: **quarterly maintenance**, then **quarterly wounded outcome**, then clear long/immediate flags; drop unformed stacks that should not report (`RemoveNonReporting`).

**Quarterly maintenance** (`ExecuteMaintenance`, once, week 13): **player factions 2–11 only** — NPC owners (UN `[1]`, militias, fauna, etc.) skip the upkeep/supply pass entirely. For those NPC stacks, reports treat modules as **active** unless **damage** disables them; missing crew, fuel, or energy does not print disabled/immobile for NPC-owned gear (player factions still follow crew/energy/fuel rules). Player stacks: cash upkeep, then food, then terran air `[terair]` if the stack needs canned air (orbit, space, or a moon region). Bills auto-GET from this stack’s own nest (self, then nested children), then the parent chain, then other same-owner stacks at the same location. Cash shortfall can also debit the faction bank when the stack has `**AllowBank` true** (default; see [SET](#set)). When cash (or any other upkeep item) is actually deducted (`taken > 0`), the stack logs `week 13: paid N cash [cash] upkeep.` (`ItemType.ReportName` is `cash [cash]`; same `paid N {item} upkeep.` shape for food/air). Each formed stack pays its own `UpkeepNetto` (`localUpkeep` does not roll nested children into the parent bill). Nested hangar craft still pay if they remain nested through week 13; after hangar launch they pay as roots (4 alien fighter drones `[alndrn]` at 20 cash each = `paid 80 cash [cash] upkeep.`). Unpaid food/air can wound healthy terrans (catalog 25%). Unpaid cash can damage the module or print race off-duty. `medici` is skipped here (already weekly).

**High gravity** (`BodyEnvironment.GravityAt` == `high`): that stack’s local cash bill is multiplied by **1.5** (ceiling). Stacks with people or `population-maximum` > 0 also add **2 food**. Planets with no `gravity` attribute load as `normal`; moons with no attribute load as `low`. SampleGame maps have no `gravity=` attrs, so this surcharge does not fire there.

**Quarterly wounded outcome** (once, week 13): each remaining `wndtrn` rolls independently — **25%** die of wounds (`roll < 25`), **25%** recover to terran (`roll ≥ 75`), **50%** stay wounded. An officer anywhere on the stack (including nested modules) with trained `**hmedic`** skill lowers the recover threshold by that skill’s catalog `cure-chance` (e.g. `25` → recover at `roll ≥ 50`). Death threshold is unchanged. Not gated on medici. `madtrn` is not rolled here.

**End of turn (once):**

- Bank: quarterly interest (`AddQuarterlyInterest`). Balance is stored and reported as **whole credits** (rounded half away from zero).
- `UpdateRates` — each quarter after bank interest: (1) **offer-pressure drift** per region — standing buy bids **below** list pull the regional price down (max **10%**/quarter toward the highest such bid); standing sell asks **above** list pull it up (max **10%**/quarter toward the lowest such ask); when both apply, targets are averaged first. Bids/asks that are **economic outliers** are ignored for drift (sell ask > **10×** list; buy bid < list÷**10**, e.g. bid 1 at list 100). (2) then sync each posted item price to the **galaxy-wide average** across regions (integer, min 1 when average ≥ 0.5). Standing offer **objects** keep their saved price — only regional price lists move; (3) player factions 2–11: if balance > 5000, deposit rate −0.005 (floor 0.01); if balance < 0, credit rate +0.005 (ceiling 0.25).
- `GenerateOffers` — NPC faction `[1]` stacks whose module type is `city` auto-list on-hand inventory as `SellItems` `Offer`s (same objects as XML `<selling>`; not leftover player `SELL` orders). Skips cash. Skips an item type if that city already has a **buy or sell** offer for it (no simultaneous buy+sell of the same type; standing offers are not rewritten, so existing NPC city sells **remain** at their saved quantity and price). Quantity for a **new** listing is on-hand; price is `Market.GetPrice` (regional average if any region posted a price, else catalog nominal `value`, else 0); skip if price ≤ 0. Farms and other non-city stacks are not auto-listed. Listings appear on this turn’s reports and save; weekly buy matching (step 6) can hit them from **next** turn. Duration-0 leftover `receiving-items` on cities (old market delivery) **persist** after save but **never complete**; there is no player verb that clears them.

Standing `@buy` / `@sell` stay on the order list and retry each week at step 6. A successful regional buy marks the leftover `BUY` executed for that week (same as before); `@buy` retries next week. NPC city auto-listings have no leftover `SELL` and persist as market `Offer`s. `ATTACK` / `TACTIC` / `DECLARE` during step 2 only set stance; shooting is step 7.

**Market payment:** when a buy clears, `**payBuyer` spends local cash on the trading stack first**, then debits the faction bank if the buyer has bank access (`AllowBank` / `HasBankAccess`). With `SET ALLOW BANK FALSE`, only on-hand cash counts — insufficient local cash logs `BUY failed, not enough cash.` and skips the trade (bank balance unchanged).

## Immediate vs long

A turn is **13 weeks**. Each week, for each faction / stack / person, the engine:

1. Runs **immediate** orders in a loop until a pass does nothing.
2. Runs **at most one long** order (the first ready one on that subject).
3. Runs **immediate** again, so `GET` / `STACK` / `SEE` can fire the same week after a move or a finished build.

The two kinds are independent except where you chain them with `-` / `+`. An immediate line after an unfinished long still runs if it has no pending conditions.


|                       | Immediate                                                                      | Long                                                                                                                                                                                                                                                    |
| --------------------- | ------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| How many per week     | As many as can succeed (loop until idle)                                       | **One** per subject                                                                                                                                                                                                                                     |
| Duration              | Finishes in the week it succeeds (or retries later)                            | Occupies the long slot for `Duration` weeks (`use-time`, produce duration, move legs, …)                                                                                                                                                                |
| Needs an active stack | No (probes and cargo still have their own checks)                              | Yes: formed, enough crew and energy (`CanOperate`)                                                                                                                                                                                                      |
| Repeat `N` / `@`      | Succeed up to N weeks, or every week forever                                   | Complete N full durations, or never stop                                                                                                                                                                                                                |
| After a turn          | Dropped when `Executed` and repeat is used up; otherwise stays on the template | Same; in-progress work is kept as an effect (`Moving`, `Producing*`, `Training*`, `Receiving*`, `Fuelled`; `lightly-damaged` is a module marker). Those types **load again** after save (`Effects.LoadXml`). `JUMP` has no effect type (same-week hop). |


**Immediate** orders are setup, probes, cargo, module transfers, stance, and stacking. They do not consume the week’s long slot. `FORM`, `GET`, `GIVE`, and `TRANSFER` can all fire the same week as a `USE` or `MOVE`.

**Long** orders are the week’s work: jump, move, produce, repair, research, train, use. A second long on the same subject waits until the first completes (or until its conditions clear). Accepting modules mid-week can mark the receiver as having already used its long slot. `JUMP` occupies the long slot but does **not** call `CanOperate` (see [JUMP](#jump)).

`CONTRACT`, `GRANT`, `PASSWORD`, `RUMOR`, and `PRESS` are immediate and also **allowed between turns** (`/no-turn`). No other live text verb is.

## Order playbooks (templates)

Hard-science campaign drafts should follow these patterns. Ground every id in the **text report** and orders template at the bottom — do not invent stack ids.

### Operational vs deactivated stacks

Turn-1 campaign stacks start **online** with crew already aboard nested modules. Do **not** issue `**SET ONLINE TRUE`** unless the report marks a stack **deactivated** (`Online=false`, e.g. captured modules).

`**ACTIVATE` / `DEACTIVATE`** toggle individual module copies within a stack (`module.Activated`). Use `**DEACTIVATE**` to park modules you are not running; use `**ACTIVATE**` only to turn copies back on after you deactivated them. Do not use `**ACTIVATE**` as a bootstrap substitute for `**SET ONLINE TRUE**`.

A stack marked **disabled** in the report is online but not yet operational — usually missing **crew**, **energy**, **fuel**, or **repairs**. Long orders (`USE`, `PRODUCE`, `REPAIR`, …) require `CanOperate`:

- sufficient **crew** (`terran` items on the stack),
- sufficient **energy** — from the stack’s own tree **and**, for same-owner **sharing root stacks in the same region**, from the **regional power pool** (see [Regional energy pool](#regional-energy-pool)),
- sufficient **fuel** when the module consumes fuel,
- **repaired** damage when modules are damaged,
- other catalog **operate-in** conditions as applicable.

Stage inputs with `**GET`** from other stacks at the same location, or `**BUY**` at a UN market after `**WITHDRAW**` cash into a trading stack.

**Factory-built military units (`USE grndtr` / `USE armcbt`):** new scout trucks and tank squads form **empty** — report shows `crew: N/0` and status **disabled** until you stage crew (and usually **oil** fuel) on the `newN` stack. `**@move` on a disabled stack fails every week** (`MOVE failed. … is disabled.`). After `use grndtr as new1 for <hq-id>` / `use armcbt as new2 for <hq-id>` (campaign military: **two** tank squads — `new2` and `new3` — before Mid Vale columns), open `#modulestack new1` / `#modulestack new2` / `#modulestack new3` and stage crew/fuel **before** `@move`.

**Slow HQ-nested builds (`use armcbt` / `use mcored` … `as newN for <hq-id>`):** the unit may not exist at HQ until mid-quarter. Bare `@get` on `#modulestack newN` in week 1 fails with `receiver is not present` / capacity errors and **poisons** later GET attempts. Use `active newN` then `-get` crew/fuel on the **same subject** — the leading `-` makes GET wait until `ACTIVE` succeeds. Fast `grndtr` scouts can use `@get` once the truck forms (usually week 1). Factory iron/titani for `use twnbld` use **`+get` under the `USE` line** (see [Conditions (`-` / `+`)](#conditions--)), not bare `get` lines above an unrelated header.

### MOVE readiness (disabled stacks cannot move)

`**MOVE` requires an operational mover** (`ModuleStack.IsActive` / `HasOperationalModules`). A stack listed **disabled** or **partially disabled** in the report cannot start a hop until you fix the blockers. `**@move` retries every week but keeps failing** until the stack is operational.

Before `@move` on any mobile `#modulestack`, ensure **in that same stack block** (lines after its header, before the first `@move`):

1. **Crew** — `@get` enough `**terran`** from HQ/cargo (or `@buy` at market) when `crew: required/0` or the unit was factory-built empty (`newN` stacks).
2. **Fuel** — `@get` `**oil`** when the module lists fuel requirements (trucks `[trucks]`, tanks `[tanks]`, moblab `[msrvtm]`, shuttles). Ground units burn **oil** per catalog `fuel-requirements`.
3. **Repairs** — run `**@repair`** (or `@use repair` tech) on the stack first when the report marks it **disabled** from **damage** (not just missing crew).
4. **Energy** — run `@produce energy` on plants in the **same region** (sibling root stacks pool power with sharing on). Nested modules only draw from their **root tree** plus the regional pool, not from nested stacks under another faction’s city shell. If the region is short, lower-priority stacks shed copies first ([Regional energy pool](#regional-energy-pool)); use `set energy` to protect critical units. MOVE does not fix crew/energy shortfalls by itself.
5. **Spaceships** — a hull without a **command bridge** (`spctrl`) cannot move at all. Large ships need enough command modules (1 bridge + 1 command module per 15 modules). Nest `use spctrl as new… for <hull-id>` (and drives, cargo) **before** `@move` / `@jump`. Surface↔orbit hops on atmospheres also need `**@get h2o2`** (oxyhydro launch surcharge) on the mover or nested cargo.

**Order-file pattern:** under `#modulestack new1` (or any stack that will `move`), either list **`+get`** lines **under** the `move` line (GET runs first, then MOVE — preferred), or list one-shot `get` lines in the **same `#modulestack` block before** `move` if you do not need conditioning. Do not issue `move` alone on a freshly `USE`d module — it will stay disabled all quarter. Use `@move` only when you want the hop to retry every week until it succeeds.

**USE tech placement:** `@use farmng` / `use farmng` only under `#modulestack` headers whose module type is **farms** (farming complex). `@use hcdril` only under **sdrill** (surface drill). Putting either on factory `[factry]`, HQ, or cargob blocks that stack's long-order slot with `USE failed` all quarter.

Typical bootstrap at headquarters (SampleGame and campaign turn 1):

1. **Staff crew** — if the report shows `crew: N/0`, either `**GET` `terran`** from headquarters/cargo, or **buy crew at market** (see below).
2. `**GET` fuel and inputs** — e.g. `@get all carbon from <cdrill-id>` into the cargo bay, then coal plant `@produce energy`.
3. `**@produce energy`** on coal or wind plants so nested stacks meet energy requirements.
4. `**@use farmng` / `@use hcdril**` / `**@use twnbld**` (factory builds) once the stack can operate.
5. `**@get**` surplus into the cargo bay; `**SELL … AT AVERAGE**` for exports; local `**@buy**` for metals (see [BUY](#buy) — no `**AT AVERAGE**` on BUY).

#### Buy crew when short (campaign turn 1 example)

When headquarters lacks enough `terran` to staff every nested module, withdraw bank cash into the cargo bay and buy colonists at a UN city (Assembly on Arbor, Slagport on Anvil):

```
#modulestack 200003
; cargo bay — trading stack at HQ
withdraw 1500
buy 25 terran at 50

#modulestack 200006
get 15 terran from 200003
@use farmng

#modulestack 200004
get 6 terran from 200003
@use hcdril
```

Adjust quantities to match catalog crew per module (`cdrill` 6, `farms` 5×qty, `factry` 10×qty, `cplant` 2×qty). `**GIVE`/`GET**` distributes bought `terran` to nested stacks. Campaign seed games now pre-place crew on each nested stack so turn 1 can skip the market buy when the report already shows crew aboard.

Order stacks on the **same subject**: HQ or branch office `@produce cash` / `@produce terran`, cargo bay `@get` / `@sell` / `@buy`, each module stack its own `#modulestack` block.

**Orders template (report footer):** reuse **numeric stack ids** for formed stacks; **unformed stacks** show the same **`newN` alias** as in `use … as newN`. For **officers in training**, the template uses **`#person newN`** matching `train terran officer as newN` — do not copy the internal id from the comment line (`[102209]`). **`has person newN`** (not placeholder ids like `000001`) when conditioning on a trainee. Do **not** paste template comment lines (`; + …`, `; items: …`) into the order file. Empty `#person` blocks (unformed, no orders) are omitted. Do **not** emit `#person` CEO blocks unless issuing a person-only verb (`TRAIN`, `ACTIVE`, `SEE`). `**@produce cash`** / `**@produce terran`** belong under `#modulestack <id>` for a producing command module (`corphq` or `brnofc`), never under `#person` or cargo bay. After `#modulestack <id>`, put verb lines immediately — comments do not change the subject.

### Multi-stop MOVE (preferred)

**Syntax:** `MOVE <dest> [<dest2> …]` | `MOVE BACK` on one line — e.g. `move R00014 R00009` walks Grant → Farm Belt → Mid Vale using report exit durations.

**In transit:** effects and the orders template list **from** origin **to** destination (ids), leg length, and weeks left. No new `move` next turn continues toward the current destination. Mid-trip only `move <same dest>`, `move back`, or `move <origin-id>` (return time = weeks already traveled). Other `move` targets fail with an event; travel still **continues toward the current destination** that week. `get`/`give` fail silently; other long orders wait. Immediate orders use origin until half the leg, then destination (visible to observers).

**Subject:** a **mobile `#modulestack`** (shuttle, infantry stack, ship hull, …) or a **formed `#person`**. Immobile stacks (`corphq`, `brnofc`, `cargob`, …) cannot move.

**Space fuel on MOVE:** pre-flight fuel applies to the mover and nested **propulsion** modules only (e.g. reaction drive). Nested passengers such as hangar-launched drones do not block the parent hull's MOVE.

**Person foot travel:** `#person <id>` may `move` **ground region-to-region hops on the same body** only. Speed comes from the person's race move mode (terran **ground 0.1** — same as `[inftry]`). Orbit, space, and **naval-only** exits fail with the same move-mode events as stacks (`movable by sea`, `move in space`, …). Starting a walk from a host stack (CEO on HQ) **steps the person onto the region** automatically. Bulk cargo, orbit, and combat still use vehicles — board with `ACTIVE` + `STACK` on a `#modulestack` mover:

```
#modulestack 100
move R00014 R00009
```

Conditional `-move` chains are optional; for reconnaissance prefer a **single** `MOVE` with multiple region ids on the vehicle stack (or on foot when only a lone officer is traveling).

### Turn-1 economic bootstrap (pattern)

**Campaign military and economic personas** use `**@produce terran`** on HQ instead of `@produce cash` — early quarters need manpower for nested crew and factory builds more than bank income. Researcher and contractor personas keep `@produce cash`. After researching L1 `brnofc`, a branch office in a second settlement can `@produce terran` (1 / 2 weeks) or `@produce cash` (20 / 2 weeks); it does **not** copy HQ region upkeep-reduction or fast-construction effects.

Economic personas with a paid **mcored** copy on the factory also issue **GRANT** lines (bank debit) before drilling and nesting:

```
#modulestack <cplant-id>
@produce energy

#modulestack <hq-id>
set hold 20 terran
@produce terran

#modulestack <sdrill-id>
grant item 50 iron to <sdrill-id>
grant item 10 titani to <sdrill-id>
@use hcdril
@use iminng

#modulestack <factry-id>
grant technology mcored to <factry-id>
grant technology msrvtm to <factry-id>
use mcored as new108 for <hq-id>
+get 25 iron from <cargob-id>
+get 10 titani from <cargob-id>

#modulestack new108
has 1 cdrill
-get 6 terran from <hq-id>
deactivate 1

#modulestack <farms-id>
@use farmng

#modulestack <cargob-id>
@get all food from <farms-id>
@get all carbon from <sdrill-id>
sell 200 food at average
```

**Military bootstrap (grndtr + two armcbt):** issue bank **GRANT** lines on cargob and factory before factory `USE` / `+get`:

```
#modulestack <cargob-id>
grant item 50 iron to <cargob-id>
grant item 20 oil to <cargob-id>
grant item 10 titani to <cargob-id>
@get all food from <farms-id>
@get all carbon from <sdrill-id>

#modulestack <factry-id>
grant technology armcbt to <factry-id>
use grndtr as new1 for <hq-id>
+get 30 iron from <cargob-id>
...
```

**Researcher bootstrap (moblab on adjacent anomaly):** issue bank **GRANT** lines before factory `USE` / `+get`:

```
#modulestack <cargob-id>
grant item 2 iron to <cargob-id>
grant item 2 silici to <cargob-id>
@get all food from <farms-id>
@get all carbon from <sdrill-id>

#modulestack <factry-id>
grant technology msrvtm to <factry-id>
use msrvtm as newNNN for <hq-id>
+get 2 iron from <cargob-id>
+get 2 silici from <cargob-id>

#modulestack newNNN
move <anomaly-region-id>
+get 1 terran from <hq-id>
+get 2 oil from <cargob-id>
+get 2 food from <cargob-id>
@research <anomaly-region-id>
```

`msrvtm` use consumes 2 iron and 2 silici; grants match that staging. Sdrill: `@use hcdril` for coal — defer `@use iminng` until after the survey column moves. Defer UN town charters until moblab research is underway.

Contractor town charter variant (defer for economic until production is maxed):

```
#modulestack <factry-id>
use twnbld as new1
+get 30 iron from <cargob-id>
+get 2 titani from <cargob-id>

#modulestack new1
transfer 1 to faction 1
```

Replace ids from the report template. When nested stacks already show crew in turn-1 reports, skip the market-buy block above. `**use twnbld as new1**` (10 weeks) builds a `**town**` module on the factory stack; then `**transfer 1 to faction 1**` on that new stack hands it to United Star Nations at headquarters and completes turn-1 **CT0006–CT0015** `**give-module`** contracts (reward e.g. `**ctypln**`). The `**+get**` lines stage **30 iron** and **2 titani** before the long `USE` starts. Open contracts appear under **Contract reports:** in the faction report and **Contracts:** in the grant region. Defer ground `**MOVE`** until a shuttle or other mobile stack exists; people ride on that stack.

### Activating disabled stacks

**Disabled** = missing crew, energy, fuel, or repairs. Long orders and `MOVE` fail until fixed.

Factory-built units (`use grndtr`, `use armcbt`) start **empty** — new id but no crew, so `IsActive` is false until staged.

```
#modulestack new1
move R00014
+get 6 terran from <hq-id>
+get 10 oil from <hq-id>
```

Before `move`: crew, fuel, `@repair` if damaged, `@produce energy` upstream, `get h2o2` for atmospheric hops (one-shot). `active newN` then `-get` when the unit forms mid-quarter. `@use farmng` only on farms; `@use hcdril` only on surface drills.

## Text vs XML

`DataFile.LoadOrders` calls `OrderXml.LoadAll`; `DataFile.SaveOrders` calls `OrderXml.SaveAll`. XML builds leftover orders when loading a saved game. Divergences:


| Verb                                    | Text (`OrdersReader` → `OrderFactory`)  | XML (`OrderXml` → `OrderFactory`) |
| --------------------------------------- | --------------------------------------- | --------------------------------- |
| `COPY` comments mention `COPY all TO …` | **not parsed** — technology id required | technology + receiver attributes  |


Player turn files use **text**. XML matters for saved games, not for `order.*` drafts. Text `-` / `+` syntax is unchanged.

**Nested conditions:** `Order.SaveXml` writes leftover `-` / `+` children as nested `<order conditions="…">` under the parent (top-level save is `Level == 0` only). `saveXml_post` writes only the **next remaining condition level**, once (no duplicate nested siblings); recursion still persists leftover `+USE` trees. `LoadAll` walks those nested `<order>` elements and assigns the same `-` / `+` links as text (`AssignCondition`). Duplicate subject + conditions + verb XML is skipped. Frozen SampleGame `gamein.2_contract.xml` / `gamein.3_contract.xml` keep those leftovers; player-facing turn 2/3 reports are unchanged.

**Saved effects:** `Effects.LoadXml` accepts `fuelled`, `moving`, `producing-modules`, `producing-items`, `producing-energy`, `receiving-items`, `receiving-modules`, `receiving-technology`, `lightly-damaged`, and `training-officer`. `Producing.SaveXml` writes `technology=` only when Technology is not null; `LoadXml` skips a missing or empty attribute, so `@produce energy` leftovers round-trip as `producing-energy` with no tech id. `producing-modules` still writes `technology=` (`ProducingModule.SaveXml`), so leftover `USE` can match after load. `receiving-items` now writes a nested `<receiving>` cargo payload. Skill training still saves as `type="training-officer"` with a `skill` attribute (not a player-facing verb — issue `TRAIN SKILL`). Leftover `TRAIN` XML uses a child `<officer>` element (`name` / `race` / optional `officer-parent`), not an attribute; `LoadXml` sets `TrainingOfficer` from that child. `USE` leftover reconnects to a matching `Producing*` effect; leftover `TRAIN` reconnects to a matching `TrainingOfficer` / `TrainingSkill` and continues `DurationLeft` from the effect. Leftover `PRODUCE` does **not** (`Producing` on the order is null after load, so it starts a new duration while the loaded effect stays frozen). Duration-0 `receiving-items` leftovers do not deliver cargo.

---

## Immediate orders

ACTIVE, ACTIVATE, ALIAS, ATTACK, BUY, CAPTURE, CONTRACT, COPY, DECLARE, DEACTIVATE, DEPOSIT, ERASE, FORM, GET, GIVE, GRANT, HAS, NAME, PASSWORD, PRESS, SEE, SELL, SET, STACK, TACTIC, TRANSFER, WITHDRAW.

### ACTIVE

**Syntax:** `ACTIVE <modulestack-id|newN>`

**Subject:** any orderable (observer).

Succeeds if the named stack is already active (`IsActive`). Used as a condition parent (SampleGame: `active new2` then `--stack new3`).

### ACTIVATE

**Syntax:** `ACTIVATE [N|ALL] [MODULES]`

**Subject:** modulestack.

Turns **player-inactive** module copies back on (`module.Activated = true`). Optional quantity defaults to **all** inactive copies (`Quantity = -1`). `N` or `ALL` may be followed by optional `MODULES`. Walks copies in stack order; skips copies that are already activated. Succeeds only if at least one copy is activated (`Executed` when count > 0). In-progress long effects on the stack rescale duration when active copy count changes (`effects.RecalculateDuration`).

Per-module report status after activation: **active** when operational; **disabled** when online and activated but heavily/critically damaged or missing crew/energy; **deactivated** when `SET ONLINE FALSE`. Player-inactive copies show **inactive** until activated.

### ALIAS

**Syntax:** `ALIAS "<alias>"`

**Subject:** modulestack.

Sets the stack’s `Alias` string.

### ATTACK

**Syntax:** `ATTACK <unit-id>` | `ATTACK REGION <region-id>`

**Subject:** a holder (stack).

Sets the owner’s attitude toward that unit id to **enemy**. Combat itself is resolved later from tactics (`destroy` / `capture`).

`ATTACK REGION` declares **enemy** on armed operational stacks and patrolling stacks in that region (attitude hostile or worse toward the attacker’s owner), then queues a **MOVE** into the region if not already there (`PatrolGuard.QueueMoveToRegion`).

### BUY

**Syntax:**

- `BUY <quantity\|ALL> <item-id\|module-id> [AT <price>|AVERAGE [+<offset>]|+<offset>] [EVERYWHERE]`
- `BUY <technology-id> [AT <price>] [EVERYWHERE]`

**Subject:** an offerent (trading stack).

Posts a standing buy on the local market. During the week `Execute` only creates or reuses the offer; **local item/module matching runs later** in `ProcessBuyOffers` (see [Turn sequence](#turn-sequence)). Matching can complete against leftover player `SELL` and against market `Offer`s (XML `<selling>`, including NPC city auto-listings from end of turn). Quantity `ALL` sets `AllQuantity`.

**Price:**

- Omitted `AT` — any price (`MatchesAsk` accepts any ask; bid cap for clearing ties is regional `Market.GetPrice`).
- `AT <number>` — max price per unit (**must be ≥ 1**; zero/negative rejected at parse).
- `AT AVERAGE` — cap at regional average (`Market.GetPrice`), same basis as [SELL](#sell) `AT AVERAGE`.
- `AT AVERAGE +N` or shorthand `**AT +N`** — cap at average **+ N** (e.g. `@buy all terran at +1` outbids `@buy all terran` at list when both compete for the same sell).

**Regional clearing:** within one region market, competing buys at the **same bid cap** split available sell quantity **pro-rata** (by each buyer’s budget, capacity, and remaining demand). A **higher bid** (numeric cap or `AT +N`) takes the tier alone — any-price buyers at list do not share with `at +1`. Cheapest regional sell is cleared first; the loop repeats until no sell or no matching buys.

Optional trailing **`EVERYWHERE`** or **`IN <region-id>`** is parsed but **not implemented**: `BuyOrder` logs `BUY failed, cross-region market matching is not available (local region only).` Use `@buy` without those tokens for the **same region** as the buyer stack. Future **planetary** market (one body, many regions) is on the engine wishlist. Technology buys still match immediately via `Offer.Process`, not regional clearing. First token is treated as a **technology id** if it is in the catalog (do not write a trailing `technology` word — Parse would reject it). Sample: `@buy all terran`, `@buy all iron at average`, `@buy all terran at +1`.

### CAPTURE

**Syntax:** `CAPTURE <unit-id>|ALL` | `CAPTURE REGION <region-id>`

**Subject:** modulestack.

Sets tactic to **capture**. A specific id is the preferred target and is marked enemy if that stack exists. `ALL` prefers every enemy at the location. Successful battle peels go onto new stacks `c00001`, `c00002`, … (see `play/player/battle.md`).

`CAPTURE REGION` sets capture + `ALL` preference, declares region entry enemies (same rules as `ATTACK REGION`), and queues **MOVE** into the region.

Immobile stacks cannot capture. Execute reports `CAPTURE failed. Immobile units may only use destroy.` **once per week**, marks the order **executed** (default one-shot is consumed that week; `@capture` retries next week), and does not set the tactic.

### CONTRACT

**Syntax:**

- `CONTRACT [<contract-id>] <location> GIVE <quantity> <module-id> TO <stack-id> REWARD <technology-id|stack-id> [technology|unit] [TITLE "<title>"] [FLAVOUR|FLAVOR "<text>"]` — optional leading `CTnnnn` id; **unit** reward transfers the named escrow stack.
- `CONTRACT [<contract-id>] <location> GIVE … REWARD items <quantity> <item-id> [<quantity> <item-id> …] [TITLE …]` — **items** reward adds catalog item stacks onto the **delivering modulestack** (same stack as a technology copy would target: last giver stack, else a winner stack at the contract region).
- `CONTRACT [<contract-id>] <location> DESTROY <stack-id> REWARD <amount> cash [TITLE "<title>"] [FLAVOUR|FLAVOR "<text>"]` — fauna or hostile stack cull (`destroy-stack` trigger).
- `CONTRACT <location> PRESENCE REWARD <technology-id> [TITLE "<title>"] [FLAVOUR|FLAVOR "<text>"]` — first player Interest with a stack in that region **or** the parent planet/moon orbit wins (live trigger `region-presence`).
- `CONTRACT <location> RESEARCH <stack-id> [POINTS <n>] REWARD <stack-id> UNIT [TITLE "<title>"] [FLAVOUR|FLAVOR "<text>"]`
- `CONTRACT <contract-id> WITHDRAW`

**Subject:** **faction** (`#faction` as subject). Also allowed **between turns**.

Publishes a location contract, or withdraws one by id. GIVE pays the technology when a non-issuer delivers that module quantity to the receiver. RESEARCH pays the **unit** when a same-location lab accumulates `POINTS` (default **5**) on the target wreckage stack. Execute requires a technology reward on GIVE and a unit reward on RESEARCH. Optional TITLE/FLAVOUR store on the contract. If the subject is not a faction, Execute does nothing.

### COPY

**Syntax:** `COPY <technology-id> TO <stack-id>`

**Subject:** modulestack (source).

Copies the named catalog technology onto a receiver at the **same location**, if the **source stack already holds** that technology copy, and the receiver has remaining technology capacity. The source keeps its copy (use `ERASE` to drop a copy from a stack). The leftover template prints `COPY <technology-id> TO <stack-id>` (alias while the receiver is unformed). `COPY all` is not implemented. Condition `COPY` on the `USE` that forms the receiver (`--copy … to newN` under `-use … as newN`) so it does not retry against an unformed stack.

### ERASE

**Syntax:** `ERASE <technology-id>`

**Subject:** modulestack.

Removes one local copy of the named technology from the subject stack. Fails if the stack does not hold that copy. Frees technology capacity (`level` points per copy). Does not affect faction-wide “seen” technology or skills already granted.

### DECLARE

**Syntax:**

- `DECLARE FACTION <id> <attitude>`
- `DECLARE UNIT <id> <attitude>`
- `DECLARE DEFAULT <attitude>`
- `DECLARE UNKNOWN <attitude>`

**Subject:** any orderable (applies to its owner).

One-way stance. Attitudes (case-insensitive): `enemy`, `hostile`, `neutral`, `friendly`, `ally`. `enemy` is the combat stance (faction-wide when targeting a faction). Sample: `-declare faction 2 enemy`.

### DEACTIVATE

**Syntax:** `DEACTIVATE [N|ALL] [MODULES]`

**Subject:** modulestack.

Turns active copies **player-inactive** (`module.Activated = false`). Optional quantity defaults to **all** activated copies. Same `N` / `ALL` / optional `MODULES` parsing as [ACTIVATE](#activate). Walks copies in stack order; skips copies already inactive. Succeeds only if at least one copy is deactivated.

**Effect on stats:** inactive copies still count toward **mass**, **capacity**, and **capture** (`Quantity`, not `QuantityActive`). **Upkeep**, **crew requirement**, and **combat attack/defense** scale with `QuantityActive`. **Energy production and draw** scale with **operable** activated copies (after regional priority shedding). Weekly **consume** (`ConsumeNetto`) still uses full `Quantity` (you cannot stop consumption by deactivating copies).

**Reports:** stack header adds `, N module(s) inactive` when `QuantityInactive > 0`. Per-module detail shows **inactive** for `Activated=false` copies. Distinct from `**SET ONLINE FALSE`** (whole stack **deactivated**) and from damage **disabled** (online, activated, but too damaged or short crew/energy). In-progress long effects rescale duration when active copy count changes.

Sample: `deactivate 2 modules`, `@deactivate all` to keep a stack mothballed but still aboard for transport.

### DEPOSIT

**Syntax:** `DEPOSIT <quantity|ALL>`

**Subject:** item holder (stack or person).

Moves cash [cash] from the subject into the owner’s bank account. `ALL` deposits every cash unit the holder carries. Fails if the holder has less cash than requested. Credits the bank and logs `deposited N cash [cash] to bank account.` on the subject.

### FORM

**Syntax:** `FORM NEW [WITH <n>] [AS "<alias>"|newN]`

**Subject:** modulestack.

Creates an empty stack as a sibling of the former. `WITH n` immediately transfers `n` modules into it (internal `TransferOrder`). `AS` names/aliases the new stack via `GetOrCreateNewModuleStack`. Execute always uses the formed stack — **include `AS`** so the new unit exists.

### GET

**Syntax:**

- `GET <quantity\|ALL> <item-id> FROM <stack-or-person>`
- `GET ALL FROM <stack-or-person>` — all item types from one holder
- `GET <quantity\|ALL> <item-id>` — that item from all friendly holders here
- `GET ALL` — all items from all friendly holders here
- Negative quantity: leave that many behind (`get -15 carbon from 000015`)

**Subject:** item holder (stack or person).

**CEO on a working stack:** `#person <ceo-id>` then `stack <factry-id>` (or `sdrill` / `cplant`, same region). With **executive management `[exmgmt]`** (seed skill, not trainable), the CEO applies **+25%** productivity on **energy** (`production duration` 75% on `@produce energy`), **extraction** (125% output), and **production** (`USE` duration) while nested on that stack; `#person <ceo-id>` + `stack <hq-id>` to return.

Moves cargo from a same-location holder into the subject if capacity allows. `newN` transferers are created if needed. If the named holder is not in this region, parse keeps the order and warns `WARNING: source unit [id] is not in this region.` When the transferer is a modulestack with a **hold** on that item type, available quantity is reduced by the reserve (see [SET](#set) `HOLD`).

### GRANT

**Syntax:** `GRANT technology <tech-id> TO <modulestack-id|newN>` · `GRANT item <quantity> <item-id> TO <modulestack-id|newN>` · `GRANT skill <skill-id> TO <person-id>` · `GRANT module …`

**Subject:** `#faction` or any owned `#modulestack` / `#person` (issuer is always that faction’s bank; debits per catalog copy cost). GRANT lines may appear directly under `#faction` (before any `#modulestack`) or inside a stack block.

**TO target:** use the numeric **modulestack id** from the report or Orders template (e.g. `280005`), not aliases like `factory`, `cargob`, or `newN`.

Economic bootstrap: buy technology copies onto the factory stack (`GRANT technology mcored TO <factry-id>`, `GRANT technology msrvtm TO <factry-id>`) and stage bulk items on a drill or cargo stack (`GRANT item 50 iron TO <sdrill-id>`, `GRANT item 10 titani TO <sdrill-id>`) **before** `@use iminng` / `use mcored as newN` so paid inputs exist the same quarter.

**Grant towns** often **buy** iron/carbon but do **not** **sell** them. When bank balance stays **above ~5000** cash, **`GRANT item`** onto cargob (then `+get` under factory `USE`) is preferred over leaving a factory line idle all quarter for pit mining — debit is catalog item cost, not a market offer.

Ground **`MOVE R…`** targets must be **adjacent grant exits** listed under the homeworld grant region in the Galaxy report (each `move` in a stack block must target a region listed under `Exits:` from the stack’s current region, starting at the grant cell).

### GIVE

**Syntax:**

- `GIVE <quantity\|ALL> <item-id> TO <stack-or-person|newN>`
- `GIVE ALL TO <stack-or-person|newN>`
- Negative quantity: leave that many behind (`give -20 terran to new6`)

**Subject:** item holder.

Moves cargo to a receiver (same-location capacity check). Receiver may be an unformed `newN`. If the named receiver is not in this region, parse keeps the order and warns `WARNING: receiver unit [id] is not in this region.` Fails when attitude toward the receiver’s owner is below **neutral** (`GiveOrder.canGiveToReceiver`).

### HAS

**Syntax:**

- `HAS <quantity> <item-id\|module-type-id>`
- `HAS PERSON <person-id|newN>`
- `HAS MODULES [<quantity>]` — omit quantity to mean “any modules” (`quantity = -1`)

**Subject:** holder / stack (module counts require a stack).

Condition probe: succeeds if recursive cargo / nested module count / person presence meets the threshold. Sample: `-+has person 000001`.

### NAME

**Syntax:**

- `NAME "<new name>"` — rename this stack
- `NAME <planet|moon|orbit|region> "<new name>"` — rename that map object; the stack must be **in that location**

**Subject:** modulestack.

### PASSWORD

**Syntax:**

- `PASSWORD "<new-password>"` or `PASSWORD new-password` (unquoted token when it contains no spaces)
- The new password must be non-empty and must not contain `"` (order files quote the `#faction` password separately).

**Subject:** **faction** only — place directly under `#faction` before any `#modulestack`. Also allowed **between turns**.

Queues the new password on the issuer. The **current turn still uses the old password** in `#faction` headers and for login until turn execution finishes; `ApplyPendingFactionPasswords` runs at end of `Game.Execute` (and after `/no-turn` immediates). The next saved `gamein.xml` and report orders template carry the new password. Event: `password change scheduled for after this turn.` when queued; `password changed.` when applied.

### PRESS

**Syntax:**

- `PRESS [<planet-id>|<moon-id>] TITLE "<title>" [FLAVOUR|FLAVOR "<text>"]`
- Optional scope: first token may be a planet or moon id (`P00001`, `M00003`, …). When set, only factions with stacks on that body see the release in the faction report **Press releases:** block and in `announce.*`.
- Without scope: global press (all factions).
- Bare tokens after scope: first unused token is the title, the next is flavour. Title or flavour is required.

**Subject:** **faction** (`#faction` as subject). Also allowed **between turns**.

Creates a `PressRelease` and reports `issued press release {title}.` on the issuer. If the subject is not a faction, Execute does nothing. `/no-turn` writes scoped releases into `announce.{turn}.{faction}.txt` only for factions present on that body (`Contract.All.WriteAnnouncements`).

**Contract completion press (automatic):** when a contract completes, UN (issuer faction **1**) posts a scoped press release on the contract location's planet or moon — title `{Interest} closes {contract title}`, flavour cites `{Interest}`, contract id, region, and body name. Visible in the faction report **Press releases:** block when the reader has stacks on that body.

### RUMOR

**Syntax:**

- `RUMOR <planet-id> TITLE "<title>" [FLAVOUR|FLAVOR "<text>"]`
- Bare tokens after the planet id: first unused token is the title, the next is flavour. Title or flavour is required.

**Subject:** **faction** (`#faction` as subject). Also allowed **between turns**.

Creates an anonymous publication scoped to `<planet-id>`. The issuer is not shown on reports or announcements. Rumors persist in `<publications>` on save/load. Faction reports list **Rumors:** after **Events this quarter:** and before **Contract reports:**. `/no-turn` also writes rumors into `announce.{turn}.{faction}.txt` (`Contract.All.WriteAnnouncements`).

**Fauna rumors (automatic):** before each report generation and at the start of turn processing (`Events.Execute`), the engine scans fauna factions **14–17**. When a stack sits in a region **adjacent** to a region holding any settlement-group module, an anonymous rumor is added for that planet — title `Hostile fauna in {region name}`, flavour cites the module type, stack id, fauna region id, and a neighbouring settlement region. One rumor per stack (deduped by stack id). Treat as **contact** for diplomacy with that fauna faction.

### Stack visibility (reports and SEE)

Designer spec: [`play/designer/stack-visibility.md`](../designer/stack-visibility.md). Human summary: [`docs/human/rules.md`](../../docs/human/rules.md) (SEE / STACK).

**Visibility test (foreign targets):** some **formed** observer stack you own must satisfy **`detection > effective stealth`** (strict). The faction report uses the **best** margin among observers in the target’s **star system** (you must have at least one formed observer with `Size > 0` in that system). **Own** stacks are always visible to you. Faction **`NPC`** (United Star Nations) sees everything.

**Who observes:** any **formed** stack you own with modules aboard counts — **including nested** stacks (a scout nested under a foreign city still observes from its location). **Unformed** `newN` placeholders and **empty** stacks do not observe.

**Detection** (observer stack):

| Source | Effect |
| ------ | ------ |
| Module type | Catalog `detection` (campaign default **1** when omitted in XML) |
| Technologies on stack | Sum of catalog `detection-bonus` |
| Orbit sweep | **+1** when the observer is in **orbit** of a planet or moon and the target is in a **region** of that body. Units in the same orbit, and units on a belt, do not receive this bonus |
| Underwater channel | **+1** when the target is [underwater-stealthy](#underwater-settlement-and-stealth) and you have **underwater presence** in the target’s **region**, or an own **spaceship hull** in that body’s orbit |

Orbit **+1** does **not** apply when the target is underwater-stealthy (orbital pass alone is not enough without the underwater channel).

**Stealth** (target stack):

| Source | Effect |
| ------ | ------ |
| Module type | Catalog `stealth` (default **0**) |
| Nesting | **+1 per level** under a location root (`STACK` under a city adds stealth) |
| Underwater-stealthy | **+1** (see below) |
| Same body, different region | **+1 per region hop** (shortest path on that planet/moon’s region graph; same region or orbit↔surface on one body = 0 hops) |
| Geography | **+10** other star system; **+1** other planet; **+1** other moon (when both sides resolve); belt: **+2** from your **region** on a planet to a unit on that planet’s **belt**, else **+1** when target is on a belt you are not on |
| Fauna owner (factions **14–17**) | **+1** when the observer would get orbit **+1** |

**Reports:** `ModuleStack.Report` skips nested foreign subtrees when `Visible` fails. Orbit **resource** lines still require your faction to **occupy that orbit** (`Orbit.Visible` — own stack present), separate from detecting foreign hulls.

**Regions from orbit:** a formed stack you own in a planet or moon **orbit** (size above 0) makes every region of that body visible, even with no stack of yours in the region. **Underground** regions (`location-type="underground"`) stay hidden unless you have a stack there. Sea and land regions are listed. Stacks inside a revealed region still use detection versus stealth; undersea stacks keep their extra stealth level. Deep-pocket quantities and full anomaly records in a faction XML report still require a stack in that region.

**Pending orders on visible stacks:** when a foreign stack is visible, its **leftover order lines** from the saved template may appear in your report (e.g. `use …`, `move …`) even when nested module detail is hidden.

### SEE

**Syntax:**

- `SEE <stack-id|newN> [AT <region-id>|ANYWHERE]`
- `SEE PERSON <person-id|newN> [AT <region-id>|ANYWHERE]`
- `SEE <person-id|newN> PERSON [AT <region-id>|ANYWHERE]`

**Subject:** `#modulestack` or `#person`. The **observer** for detection is the subject stack, or the **host stack** when the subject is a person (`Person.Parent`).

| Scope | Target must be |
| ----- | -------------- |
| *(default)* | In the **same location** as the observer (same region or same orbit instance) |
| `AT <region-id>` | In that **region** |
| `ANYWHERE` | Anywhere (stealth still uses geography from observer location to target) |

**Foreign module stack:** succeeds when scope matches and **`detection > stealth`** for the **observer stack** (not faction-best). **Own** module stacks bypass stealth. Both targets must be **formed**. Unformed observers never detect.

**Foreign person:** same scope rules; success when the person is listed among units at the observer’s location (`ModuleStack.All[location]`). **Own** persons bypass the check.

On success: event `saw {target} in {location}.` On failure: silent (order stays unexecuted).

Both person word orders parse (`person` must be lowercase). Leftover/template (`SeeOrder.Report`) prints `see <id> person` (or `see newN person` if unformed), plus ` at R…` or ` anywhere`. Saved games: `<see see-type="…" at-region="R…"/>` or `anywhere="yes"`.

### SELL

**Syntax:**

- `SELL <quantity\|ALL> <item-id\|module-id> [AT <price>|AVERAGE]`
- `SELL <technology-id> [AT <price>|AVERAGE]`

**Subject:** offerent.

Lists a standing sell (`Offer`) and keeps a leftover `SELL` on the template. Matching is driven from the buy side; Execute does not complete the trade itself. `AT AVERAGE` uses `Market.GetPrice` (regional average if any region posted a price, else catalog nominal `value`, else 0). Sample: `-sell 1 wnplnt`. Same technology-id rule as BUY (no trailing `technology` word). NPC city auto-listings are `Offer`s only (no leftover `SELL`); see [Turn sequence](#turn-sequence).

### Regional energy pool

Same-owner **root** module stacks in one **region** with `Sharing=true` share one **energy pool**: production and demand from each root’s **whole nested tree** are totaled regionally. A wind plant as its own root stack can power a sibling factory root; nested `cplant` under your HQ tree does **not** pool to a separate root factory unless that factory is under the same root.

When **nominal** regional demand exceeds supply, the engine reduces **operable module copies** stack by stack, highest **`EffectiveEnergyPriority`** first (tie-break: stack id). Defaults by module group are in [`docs/human/rules.md`](../docs/human/rules.md) (energy 0 … cargo/research 10). **`SET ENERGY <priority>`** overrides per stack; persisted as `energy-priority="…"` when not default.

**Reports:** root stack detail uses regional totals for `energy: prod/required` when applicable. Stack header adds `, energy priority N` only when N ≠ default. **`not sharing`** excludes a root from the pool (cargo isolation and no regional power draw/contribution).

Long-order failure when starved: `… has not enough energy to operate - {regional required} required, {regional nominal production} available.` (`LongOrder` / `HasRegionalEnergySurplus` on nominal totals).

### SET

**Syntax:**

- `SET AVOID|ONLINE|ALLOW BANK|SHARING|PATROL TRUE|FALSE`
- `SET ENERGY <priority>`
- `SET HOLD <quantity> <item-id>`

**Subject:** modulestack.

Flag name and `TRUE`/`FALSE` are **case-insensitive**; Parse stores the flag as uppercase `AVOID`, `ONLINE`, `ALLOW BANK`, `SHARING`, or `PATROL`. **`SET ENERGY`** takes a signed integer priority (see [Regional energy pool](#regional-energy-pool)).

- `SET AVOID TRUE|FALSE` — sets `IsAvoiding`. Not a battle tactic (see `play/player/battle.md`).
- `SET ONLINE TRUE|FALSE` — `ModuleStack.SetOnline`: stack `Online` and every `module.Online`. When `Online=false`, every copy reports **deactivated** and `QuantityOperational` is 0. Captured modules are left `Online=false`. Per-copy player shutdown is [DEACTIVATE](#deactivate); per-copy turn-on without changing `Online` is [ACTIVATE](#activate). Sample: `set online true`.
- `SET ALLOW BANK TRUE|FALSE` — sets `AllowBank` on the stack (default **true** on new stacks and when the save omits `allow-bank`). When **false**, market buys and quarterly **cash upkeep** may spend only **local cash** on that stack — the faction bank is not debited (`HasBankAccess` is false). People nested on the stack inherit the parent’s setting. Sample: `set allow bank false` on a trading stack to cap market spend to withdrawn cash.
- `SET SHARING TRUE|FALSE` — sets `Sharing` on the stack (default **true**). When **true**, other same-owner stacks in the same unit or region may draw that stack’s inventory (including nested stacks and crew-held items) to satisfy **USE** consume items, fuel, and quarterly upkeep after their own local `ItemStacks` are exhausted. The stack also joins the **regional energy pool** with other sharing **root** stacks in the region. When **false**, the stack is isolated (`not sharing` in reports; no regional power sharing). Sample: `set sharing false` on a private cargo reserve.
- `SET ENERGY <priority>` — `ModuleStack.SetEnergyPriority`: override default shedding order for this stack ([Regional energy pool](#regional-energy-pool)). **Higher numbers shut down first.** Order XML: `<set flag-name="ENERGY" energy-priority="…"/>`. Sample: `set energy 15` on a spare factory so it sheds before default production (6); `set energy 2` on HQ/command to keep it powered longer than factories when the region is short.
- `SET PATROL TRUE|FALSE` — sets `IsPatrolling` (default **false**). When **true**, an **armed operational root** stack in a region blocks **MOVE** entry by factions whose attitude toward the patroller’s owner is **hostile or enemy** (`PatrolGuard.FindBlocker`). Also blocks **NAME** on map objects for non-**ally** factions when a patroller is present. Persisted as `patrol="true"` on save. Sample: `set patrol true` on a garrison.
- `SET HOLD <quantity> <item-id>` — `ModuleStack.SetItemHold`: reserves that many units of the item on this stack. Other stacks’ **GET** from this stack and this stack’s **GIVE** treat the reserve as unavailable (`GetTransferrableQuantity`). `SET HOLD 0 <item-id>` clears the reserve. Persisted as `<hold item-type="…" quantity="…">` on save. Immediate order (runs once when executed). Typical HQ pattern beside `@produce terran`: `set hold 20 terran` so outgoing **GET**/**GIVE** cannot drain crew below 20.

### STACK

**Syntax:** `STACK <parent-id|newN>` or `STACK TOP` or `STACK OUT`

**Subject:** stack (or person as item holder).

Nests the subject under another stack (same location, same faction, not self), under the root parent (`TOP`), or out into the location (`OUT`). `**top` and `out` must be lowercase.** Fighter drones may only `STACK OUT` (location) or stack under a fighter drone bay; stacking under a hull fails. Shuttles may also nest under a frigate hull.

Nesting adds **+1 stealth per level** for foreign observers ([stack visibility](#stack-visibility-reports-and-see)): a garrison under a visible city root may stay off the report while the city line appears. Orbit observers with default **detection 1** usually see foreign **roots** in a region but not **one level nested** (1 > 1 fails).

### SYNCHRO

**Syntax:** `SYNCHRO <tag>`

**Subject:** faction, modulestack, or person.

Rendezvous. The order does not change the world by itself. Every live `SYNCHRO` with the same tag (any faction, stack, or person; tag match ignores case) must be **ready in the same week** before any of them count as executed. Ready means its own `+`/`-` conditions are already clear, so the immediate pass is allowed to try it. A lone `SYNCHRO` never fires. While any copy of that tag is still waiting, none of them are marked executed, and each ready copy tries again next week.

When the last copy becomes ready, **all** of them execute together, report `synchronized <tag>.`, and release orders conditioned on them. Follow-up orders on other modulestacks run in a later pass of that same week.

Use a distinct tag per signal. A third `SYNCHRO` with the same tag joins the same barrier and holds it until that copy is ready too.

`-synchro <tag>` waits until the parent order finishes, then signals (signal after `MOVE` arrives). `+synchro <tag>` is the other way: the parent waits until the signal fires.

```
#modulestack 000001
synchro move_signal
-move R00001

#modulestack 000002
has 2 tanks
-synchro move_signal
```

`000001` does not move until `000002` has two `tanks` modules and both `move_signal` orders fire.

```
#faction 2
#modulestack 000001
move R00001
+synchro arrived
synchro given
-move R00002

#faction 1
#modulestack 000002
synchro arrived
-give 2 iron to 000003
--synchro given
```

`arrived` fires as soon as both copies are ready, which **unblocks** `move R00001` (the `+` child gates the parent; it does not mean “signal after I arrive”). `000002` then gives, and `given` fires, which unblocks `move R00002`. To signal only after a move completes, put `-synchro` under that `MOVE`.

### TACTIC

**Syntax:** `TACTIC destroy|capture|evade` or `TACTIC prioritize armed|command|storage`

**Subject:** modulestack.

Persists firing/evade/priority tactics. Destroy and capture are exclusive. The three `prioritize` kinds are exclusive with each other (`ApplyPrioritizeTactic` removes the others) and may coexist with destroy/capture/evade. `prioritize storage` prefers storage-group stacks (`IsCargoStack()`, e.g. `cargob`). Sample: `-tactic prioritize armed`, `tactic prioritize storage`, `-tactic capture`.

Immobile stacks may only `destroy`. `TACTIC capture` and `TACTIC evade` report `TACTIC failed. Immobile units may only use destroy.` **once per week**, mark the order **executed** (default one-shot consumed; `@tactic` retries next week), and do not change tactics. `prioritize armed|command|storage` still applies on immobile stacks.

### TRANSFER

**Syntax:**

- `TRANSFER <n> TO <stack-id>`
- `TRANSFER ALL [DAMAGED] [MODULES] TO <stack-id|FACTION <id>>`
- `TRANSFER MODULE <index> TO <stack-id|FACTION <id>>`

**Subject:** modulestack (source).

Moves modules of this stack’s type onto an **existing** receiver stack, or **changes ownership** to another faction. Module type is the transferer’s, same as XML load (`quantity`, optional `index`, optional `transfer-all` / `damaged-only`, or `receiver-faction` instead of `receiver`).

**To a stack:** `n` must be a positive integer. The receiver id must already exist (no `newN` create). Instantaneous: same type **merges** into the receiver; a different type **nests** under it (nested package takes the receiver’s owner). Fighter drones (`alndrn`) may only nest in a **location** (`STACK OUT`) or a **fighter drone bay** (`drnbay`); `TRANSFER` them onto a hull fails — target the bay. Shuttles (`shuttl`) may also nest under a frigate hull.

**To a faction:** `TRANSFER … TO FACTION <id>` hands the peeled modules to that faction at the transferer’s **current location** (root stack placed in the region). Use this to fulfill `**give-module`** contracts at the contract site when no issuer stack is available to receive a normal merge/nest — the delivery must still be at the contract location. Notifies open `**give-module**` contracts for that issuer and module type.

Copies the source’s long-order-used flag onto the package so the receiver cannot take a second long this week. Emptying the last module removes the source stack. Notifies `**give-module**` contracts on stack delivery. Fails with `TRANSFER failed. tried to transfer more modules than having.` Execute does not check same location for stack targets.

### WITHDRAW

**Syntax:** `WITHDRAW <quantity|ALL>`

**Subject:** item holder (stack or person).

Moves cash [cash] from the owner’s bank account into the subject as cargo. Only **positive** bank balance counts (credit line is not withdrawable). `ALL` withdraws the full positive balance. Fails if the account has less than requested or the subject lacks cargo capacity. Debits the bank and logs `withdrew N cash [cash] from bank account.` on the subject. Not the same as `CONTRACT … WITHDRAW`.

---

## Long orders

JUMP, MOVE, PRODUCE, REPAIR, RESEARCH, TRAIN, USE.

### JUMP

**Syntax:** `JUMP <alderson-id>`

**Subject:** modulestack.

Alderson-gate hop. Parse takes **one** token; it must be an **Alderson Gate** id in `Alderson.All` (not a planet, region, orbit, moon, belt, or star). Throws `Bad syntax or unknown JUMP destination` otherwise. Text and XML both parse (`OrderXml` case `jump`). Leftover XML is `<jump destination="…"/>` (the gate id) plus optional `duration-left`. There is no `Report` override: a leftover that is still `NotExecuted` prints `jump` with no destination.

**Who:** `ModuleType.IsShipHullType` — groups `frigate`, `corvette`, `destroyer`, `cruiser`, `capital`, `ark`, `shuttle`, `spacecraft`, or a shuttle unit (`shuttl`, `alndrn`). Else `JUMP failed. Only ships can jump.` Unformed (null module type) fails with no event line.

**Where:** the stack must be in an **orbit whose holder is an Alderson Gate** (`orbit.OrbitHolder as Alderson`). Planet/moon orbits and all regions fail (`GateAt` returns null). That gate must have XML `pair` set (`Alderson.PairName`). Else `JUMP failed. Unit is not at an Alderson Gate.` The destination gate’s **name** must equal that `pair` value. Else `JUMP failed. Destination is not the paired Gate.` Pairing is one-way (only the origin’s `pair` is checked). Gates have **orbit only, no regions** — frigates occupy the gate orbit; they do not land. SampleGame maps have no `<alderson>` objects, so JUMP parse fails there. Campaign maps pair gates (e.g. Helios Gate `[P00009]` ↔ Fomal Gate `[P00010]`). Planet `pair` is unused by JUMP.

**Execute:** occupies the long slot (`base.Execute`). Does **not** call `CanOperate` (crew, energy, `operate-in`, and disabled stacks do not block). Does not consume fuel and does not start a `Moving` effect. Duration is 1 and completes in the **same** week: logs `jumping to {gate ReportName}, ETA 1.` then sets `Parent` to the arrival and logs `arrived at {arrival ReportName} via JUMP.` Arrival is the destination gate’s `Orbit`. Nested children stay nested on the jumper; a nested shuttle issued JUMP unnests to the arrival. Failure and success both set `Executed` (long `Executed` is not cleared each week, so `@jump` does not retry). Repeat `N` is not decremented on arrival.

### MOVE

**Syntax:** `MOVE <dest> [<dest2> …]`

**Subject:** `#modulestack` (vehicle or infantry stack) or **formed `#person`** (foot travel — ground **region→region** on one body only; terran speed matches `[inftry]`). Vehicles still required for orbit, space, naval-only exits, and cargo — see [Order playbooks](#order-playbooks-templates).

Walks a route in one order — e.g. `move R00014 R00009` (Grant → Farm Belt → Mid Vale). Each dest token is a **region**, **star**, **planet**, **moon**, **belt**, **alderson**, **anomaly**, or **orbit** id (person foot travel: **regions only** on the same surface). Conditional `-move` / `+move` chains are optional; prefer listing all ground hops on one `MOVE` line for reconnaissance. Immobile stacks (e.g. `corphq`) cannot move. Stars, planets, moons, anomalies, and Alderson Gates resolve to their **orbit**. A **belt** token is the belt itself (location-type **space**, not a landing). Starts a `Moving` effect, consumes fuel when required (stacks only), changes parent on arrival.

**Exits on the report:** a **region** block includes `Exits:` (`Region.Report` → `Exits.Report`). A region destination prints `{name} [id] (x,y), {region type}, {ground|naval|space} travel duration N week(s).` A non-region destination prints that location’s `ReportName` plus the mode duration — `orbit [id], space travel duration N week(s).` for an orbit, or `{name} [id] at AU N, belt, space travel duration N week(s).` for a belt. Orbit reports and `Belt.Report` do not list exits (belt exits still exist in the save and are used by MOVE). Maps without `orbit=` / `belt=` / `alderson=` exits (SampleGame) never show those lines.

**Exit hints** (appended before the trailing period, only when you **own** the source region): `, anomaly detected` toward an unresolved anomaly cell; `, deep pocket of resources detected` when you hold **mcored** tech or core drill module in the source region and the destination has a deep pocket; `, settlement detected` when the destination region holds any settlement-group module (`town`, `city`, `metropoly`, dome variants). Hints do not name the settlement or its owner.

**Orbit atmosphere line** (`Orbit.HasAtmosphere`): each orbit header ends with `, has atmosphere` or `, has no atmosphere`. True when the orbit has `<resource>` or `<race>` entries, or the parent planet/moon has races, or parent `atmosphere` ≠ `none` (any non-none band — thin, terair, hostile — counts). Optional `suitable for {race}` lists orbit and inherited body races.

**Orbit resource line** (`Orbit.Report`): cloud-deck `Resources:` quantities (e.g. gas-giant `heliu3` / `deutrm`) appear only when your faction has a module stack **in that orbit** (`Orbit.Visible`, same rule as region surface resources). The atmosphere header still prints on parent planet/moon reports when the body is visible in the galaxy report.

**Duration** (`movementDuration`) is not always the printed exit duration. Space hops use `SpaceTransit` (`Game/game/SpaceTransit.cs`). `JUMP` is a separate 1-week hop and does **not** use AU.

- Same-planet **region → region**: ground or naval (`tryCompatibleSurfaceMode`); weeks = ceil(exit duration / mover Speed). Needs a compatible surface exit from here. If that surface match fails, a listed space exit uses baked space-exit weeks (below); otherwise AU weeks.
- Same-parent **region ↔ orbit** (e.g. Arbor surface → Arbor orbit): space; **1 week**, even if the exit lists more. Needs a space-capable mover (or nested space stack). Then the surface↔orbit environment rules below run before departure.
- **Belt** hops (current or dest is a belt): space. A listed space exit uses baked space-exit weeks; otherwise AU weeks. Occupying a belt is **space**, not a landing — there is no solid surface.
- Region ↔ orbit with a **listed space exit** (different parent — typically a surface region to a Gate orbit): baked space-exit weeks. No listed exit: AU weeks. Alderson Gates have **orbit only, no regions**. Frigates occupy the Gate orbit; they do not land.
- **Orbit ↔ orbit** (planet, moon, Gate, or other): space; AU weeks. ΔAU is `|BodyAu(here) − BodyAu(dest)|` (a moon is `planet.AU + moon.AU`).
- Any other hop: listed space exit → baked space-exit weeks; else AU weeks.

A stack with a **space** move mode may attempt a hop even when the current location lists no matching exit (`isWay` returns true). Ground- or naval-only stacks need an exit from here to the dest. Unformed stacks fail with `MOVE failed. unformed units cannot move.`

#### Space weeks (`SpaceTransit`)

Catalog space `speed` omitted defaults to **1**. Effective speed is that catalog speed (max of this stack and nested space movers) times a mass factor. Thrust is the sum of nested space `mass-capacity` (this stack plus children). Zero thrust leaves the mass factor at 1.

```
load = (sum nested space mass-capacity) / max(Mass, 1)
massFactor = clamp(load / (40000 / 4150), 0.67, 1.50)
effectiveSpeed = catalogSpaceSpeed × massFactor
```

**AU hops** (`DurationWeeks` → `DurationWeeksFromRaw` → `RoundUpWeeks`): ΔAU ≈ 0 is 1 week. Speed ≤ 0 treated as 1.

```
if ΔAU < 0.1:
    f = 50 × ΔAU                    // moon-scale; no premature floor
else:
    f = 6 + 33 × ln((1 + ΔAU) / 2.7) / ln(80 / 2.7)

if f ≈ 1.0: weeks = 1               // bypass mass/speed (same-body orbit hops)
else: weeks = RoundUpWeeks(f / effectiveSpeed)
```

`RoundUpWeeks` = `max(1, ceil(weeks − ε))` — one ceil after dividing by `effectiveSpeed`. When `f` is exactly 1 week at speed 1, duration stays **1** even if mass factor < 1 (cargo hull).

The log is the two-point fit through (1.7, 6) and (79, 39). Default workshop frigate (one `[fustor]`, mass **4150**, mass factor **1.00**, speed **1**):


| Hop                    | ΔAU  | Weeks  |
| ---------------------- | ---- | ------ |
| Planet → moon          | 0.04 | **2**  |
| Planet → belt          | 1.7  | **6**  |
| Planet → gas giant     | 4.2  | **13** |
| Planet → Alderson Gate | 79   | **39** |


Scout (factor 1.50) / cargo (factor 0.67) on the same hops: moon 2 / 3, belt 4 / 9, gas giant 9 / 19, Gate 26 / 59. SampleGame `rctdrv` / `autdrv` list thrust **10000** (omitted speed → 1); a default-mass hull then hits the **0.67** clamp.

**Baked space exits** (`ExitDurationWeeks`): `RoundUpWeeks(exitDuration / effectiveSpeed)`. Same-body surface↔orbit stays **1 week** and does not use this formula. `JUMP` stays **1 week**, not AU.

#### Surface↔orbit environment

Same-body region↔orbit only (`BodyEnvironment.IsSurfaceOrbitHop`). Runs once when the hop starts (`MovingTo` is still empty). Failures set `Executed` (the leftover is consumed; `@move` does not retry).

**Ship landing ban** (`BansNonShuttleSurfaceHop`): a non-shuttle **ship hull** (`IsShipHullType` and not `IsShuttleUnit` — frigates, corvettes, …) cannot hop region↔orbit when the surface body **emitted** environment attrs and `atmosphere` is not `none`. Fail: `MOVE failed. Spaceships cannot use solid-surface exits on atmospheres.` Shuttles (`shuttl`, `alndrn`, group `shuttle`) still ferry. Vacuum moons (`atmosphere="none"`, e.g. Selene) stay landable for frigates. Bodies that **omit** `gravity` / `temperature` / `atmosphere` (SampleGame Earth) stay landable. Save writes those three attrs only when they were emitted (`HasEnvironmentAttrs`).

**Launch surcharge** (`LaunchSurcharge` / `SurfaceOrbitSurcharge`): same hop, **both ways**, consumes oxyhydro `[h2o2]` from the mover or nested cargo when the body emitted environment attrs. Quantity is a table of gravity × atmosphere (hostile adds 4):


| Gravity | Atmosphere `none` | Other atmosphere (`thin` / `terair` / `hostile`) |
| ------- | ----------------- | ------------------------------------------------ |
| high    | 16                | 16 (+4 if hostile → 20)                          |
| normal  | 4                 | 8 (+4 if hostile → 12)                           |
| low     | 0                 | 2 (+4 if hostile → 6)                            |


Arbor / Anvil (`normal` + `terair`) = **8** `h2o2` both ways. Selene (`low` + `none`) = **0**. Omitted attrs (SampleGame Earth) = **0**. Short cargo: `MOVE failed. Not enough unit of oxyhydro [h2o2] for launch.` Success logs `consumed {N units of oxyhydro [h2o2]} for launch.` (or `for launch for {mover}.` if a nested holder paid). This is separate from drive fuel (`needFuel`).

### PRODUCE

**Syntax:** `PRODUCE ENERGY` or `PRODUCE <item-id>`

**Subject:** modulestack.

Starts energy or item production using the stack’s module type (`ProducingEnergy` / `ProducingItems`), duration from `ProduceDuration`. **`@produce energy` on plants with no fuel and no `produce-energy-consume` inputs (e.g. wind) runs one week per cycle** instead of the catalog `produce-duration` (often 13). Fuelled plants (coal, fission) still use `ProduceDuration` and consume fuel each cycle. Unformed stacks ignore `@produce` for that week with **no** event line. Energy production has no catalog technology (null Technology); save omits empty `technology=` so the leftover `producing-energy` effect loads. Those effects survive save/load; a leftover `@produce` does **not** reconnect to them (unlike leftover `USE`). When you assign a new top-level `@produce` on a stack that still carries a different leftover `@produce` from last turn, the engine drops the old order (and cancels its in-progress production effect) so only the new target runs. Sample: `@produce cash`, `@produce energy`, `@produce terran`.

**Location and atmosphere** (`LongOrder.CanOperate`): module `operation-allowed-in location-type` is checked against `BodyEnvironment.EffectiveLocationType` (not raw `Location.LocationType`). Catalog values: `solid-surface`, `liquid-surface`, `orbit`, `atmosphere`, `space`, `underground`. A **gas-giant orbit** whose parent planet emitted `atmosphere` ≠ `none` counts as `**atmosphere`** (e.g. ram scoop `[ramsco]` with `location-type="atmosphere"` — fixture catalog `Tests/fixtures/gas-atmosphere/data-ramsco.xml`, not main SampleGame `Tests/data.xml`). Habitable or vacuum orbits stay `orbit`.

Module `operation-allowed-in planet-atmosphere="…"` names an atmosphere **band token** (`terair`, `thin`, `hostile`, `none` — same strings as map `atmosphere=` attrs). `BodyEnvironment.HasAtmosphereResources` passes when the location’s orbit `<resource>` list includes that item type, or the parent body’s atmosphere band matches, or the parent **did not** emit explicit environment attrs (`HasEnvironmentAttrs`: any of `gravity`, `temperature`, `atmosphere` on planet/moon XML). When attrs were emitted and the band does not match, the week logs `PRODUCE failed: {module} cannot operate in {location}.` SampleGame Earth omits those attrs, so wind plants and other `terair` modules still produce there. Explicit `atmosphere="none"` on a sea body blocks them (unit test fixture).

Module `operation-allowed-in planet-type="…"` restricts passive operations to the parent planet or moon’s catalog type (e.g. `gasgnt` for ram scoops). Checked via `BodyEnvironment.MatchesPlanetType`; same `cannot operate in {location}` failure line as the other gates.

### REPAIR

**Syntax:** `REPAIR`

**Subject:** modulestack only.

Spends spare parts (`spare`) and restores damage on the stack (or its parent scope). Engineering shop `[engshp]` restores **20 damage per active copy** and consumes **1 spare per copy**; otherwise **10 damage for 1 spare**; **1 damage** if unsupplied. Event: `repaired N damage.` For a slower tech path that consumes spare at job start, use `**USE repair`** (see [USE](#use)).

### RESEARCH

**Syntax:**

- `RESEARCH`
- `RESEARCH <stack-id|technology-id|tag|item-id|module-id|space-object>`
- `RESEARCH TECHNOLOGY <id>`
- `RESEARCH ITEM <id>`
- `RESEARCH MODULE <id>`
- `RESEARCH GROUP <group>` — quote `"space station"` (two words)
- `RESEARCH TAG <tag>`

**Subject:** modulestack (must be group **research**).

Weekly output is catalog `research-output` × module count plus `**produce effect="research output"`** from trained officers anywhere on the lab stack whose `usable-in` matches the lab root (`Research.WeeklyOutput`; computer library `[cmplib]` is 1; sensor officer `[snsroff]` adds +1 per officer in Tests catalog). Breakthrough is a weekly hazard against the cheapest available tech cost (`Research.RollBreakthrough`; default cost 8, 16, 32… by level, catalog `cost` overrides). Else points accumulate. Preference (`RESEARCH TECHNOLOGY` / `GROUP` / `TAG` / …) is a ~50% pick from the matching subset (`PreferredTechnologies`). Bare tokens resolve in this order: existing **stack id**, known **technology**, **tag** (such as `military`), **item**, **module**, then **space object** (star, planet, moon, belt, region, or orbit id). `TAG` forces a tag preference even when the token is also a technology id. `RESEARCH TAG repair` prefers catalog techs whose `tags` include `repair`: medical services `[medtec]`, medicines refining `[medirf]`, preventive servicing `[servic]`, and engineering shop `[engshp]` (`engshp` also keeps `production`). `RESEARCH TAG research` prefers file indexing `[filidx]`, advanced computing `[advres]`, sick bay construction `[sckcns]`, and shipboard pharmacy `[pharms]`. Bare `research repair` still matches technology **repair and maintenance** `[repair]` (that id has no `repair` tag). Bare `research military` is a **tag**; `research group military` is a **group**.

**Space-object survey reveal:** when the target is a space-object id (not a wreckage stack id), each week that passes the proximity gate queues that body’s catalog `**description=`** for the faction report under `**Survey reports:`** (`SurveyReports.QueueIfNew` → `ObjectsToShow`; after the report, `AllShown` moves it to `ObjectsSeen`). Each body is shown **once per faction**, like technology reports; objects with no `description` are skipped. Turn **1** reports auto-seed the home **star** and home **planet** blurbs for player factions **2–11** (from the faction’s `corphq` location; `SurveyReports.SeedTurnOneHomeBlurbs`).

**Proximity** (`Research.IsResearcherAtSpaceObject`): the lab must be at the target **orbit**, **region**, or **belt**, or on the target **planet** or **moon**’s orbit or one of its surface regions. **Stars** have no proximity gate (any star id passes). If proximity fails, the week logs `RESEARCH failed: {lab} is not at {object}.` and **no research points accrue** that week. When proximity passes (or the target is a star), reveal is queued if new and the week proceeds normally — RP accrue or a breakthrough roll as for any other `RESEARCH`. Space-object preference still biases breakthroughs toward technologies that produce or consume resources found on that body (`Research.ResourcesOf`).

`GROUP` uses `ModuleTypeGroupXml` tokens: `agricultural`, `ark`, `capital`, `command`, `corvette`, `cruiser`, `destroyer`, `energy`, `extraction`, `frigate`, `habitat`, `infantry`, `military`, `production`, `propulsion`, `research`, `settlement`, `shuttle`, `spacecraft`, `space station`, `storage`, `vehicle`. Quote `"space station"` (`GetQuotedToken`); load also accepts aliases `spacestation` and `spaceStation`. Save writes `group="space station"`, not enum `spaceStation`. Unknown names fall back to untyped `Any` (`parseModuleTypeGroup` catch). GROUP prefers techs whose `usable-in` module group or produced module group matches the stored token: `research group settlement` / `frigate` / `storage` prefer those catalog groups. The stored `space station` token does not equal the engine name `spaceStation`, so that preference currently matches nothing. SampleGame `Tests/data.xml` has no `corvette` / `destroyer` / `cruiser` / `capital` / `ark` module groups. Campaign `play/campaign/data.xml` emits `group="frigate"` on patrol hull `[sshull]` and distinct groups on `corhul` (`corvette`), `deshul` (`destroyer`), `cruhul` (`cruiser`), and `arkhul` (`ark`).

### TRAIN

**Syntax:**

- On a **person:** `TRAIN SKILL <skill-id>`
- On a **modulestack:** `TRAIN <race-id> OFFICER AS "<alias>"|newN [FOR <parent-stack>]`

**Subject:** person (skill) or stack (officer).

Starts `TrainingSkill` or `TrainingOfficer` (officer requires matching crew of that race). **`TRAIN SKILL` requires the faction to have discovered that skill** (via a researched technology’s `<grants-skill>` entry, or **`GRANT skill`** which also marks it known). Undiscovered skills fail with `TRAIN failed: skill … is not known to the faction`. New skills appear under **Technology reports** on the breakthrough turn as `- skill [id]: …` lines, the same layout as produced items. Catalog technology descriptions list unlocked skill ids. `AS` is required for officer training. Duration is catalog `officer-training-duration` / `training-duration`. Both effects survive save/load as `type="training-officer"` (skill training is the `skill` attribute). After save/load, leftover `TRAIN` reconnects to that effect and **continues** `DurationLeft` (does not restart), same idea as leftover `USE`:

- **Same skill**, or **same officer race and person** — leftover `TRAIN` is kept (not duplicated). Training **continues**.
- **Otherwise** — leftover `TRAIN` is dropped. The old training effect **freezes** while the new `TRAIN` runs. Reissue the original skill or officer to **resume**.
- Conditioned lines (`-train` / `+train`) do not merge or drop leftovers this way.

### USE

**Syntax:** `USE <technology-id> [AS <alias|newN>] [FOR <parent-id>]`

**Subject:** modulestack.

Uses a loaded (or level-0) technology: consumes catalog inputs and after `use-time` produces items or a module. `AS` names the new module stack; `FOR` is the nest parent. `AS` and `FOR` are independent (`use wndtrb for 000021` is valid). Level 0 techs do not need to be copied onto the stack. Duration scales with `UseTime`, efficiency, and active quantity. `use-allowed-in` can restrict module **group**, a specific module type (`module="sckbay"` for shipboard pharmacy `[pharms]`), **location-type** (against `BodyEnvironment.EffectiveLocationType` — gas-giant orbits with atmosphere ≠ `none` count as `atmosphere`), **planet-type**, and **planet-atmosphere** (same band-token gate as `PRODUCE`; failure line `USE failed: {tech} cannot operate in {location}.`).

**Consume items at the factory:** on job start, `USE` debits every catalog `use-consume` item from the **producer stack’s own `ItemStacks` first**, then from other same-owner stacks in the same region whose cargo has `**Sharing=true`** (including nested bays on the grant). Materials sitting in a sibling cargo bay with default sharing still count; a bay marked `**set sharing false**` does not. Best practice: `**get**` iron, titani, and other inputs onto the factory before `**use armcbt**` (same turn is fine), or leave HQ cargo sharing enabled. Check the factory line in the report for on-hand iron/titani before issuing `USE`. Failure: `USE failed: not enough resources.` with no production started.

**Settlement temperature:** if the tech produces a **settlement**-group module, `BodyEnvironment.AllowsSettlement` must pass at the producer’s location. **Habitable** (planet default when XML omits `temperature`) always allows. **Cold** allows only module types `clddom` and `cryhab`. **Hot** allows only `hotdom`. Otherwise `USE failed: {module} cannot settle a {cold|hot} world.` SampleGame `Tests/data.xml` has none of those exception types. Moons with no `temperature` attribute load as **cold** (`ParseTemperature` of an empty string), so `USE popcnt` / `ctypln` / `dmecns` on a SampleGame moon fails this gate. Planets with no attribute load as **habitable**.

**Underwater seat tender (campaign):** when `USE` produces a **settlement**-group module, an extra tender check runs (`UseOrder.HasUnderwaterTenderForSettlement`). The **seat location** (the `FOR` parent’s location, else the producer’s) must already hold the producer’s faction’s **underwater** craft (`Location.HasUnderwaterPresence`: own stack with `ModuleType.Underwater` and quantity > 0, including nested). Gate triggers when the produced settlement has catalog `underwater="yes"` (campaign: under-surface city `[uscty]`), **or** when producing small dome city `[dmdcty]` into a **liquid-surface** seat. Non-settlement underwater builds (`uwtruk`, `uwtank`, `udrill`) skip this gate. Surface naval (`coastr` / `gunbot`) does **not** count as tender. Failure: `USE failed: {module} requires an underwater transport or combat craft in {location}.` Solid-surface `dmdcty` seats skip this gate.

**Settlement air upkeep (campaign flavour):** under-surface city `[uscty]` omits `<upkeep type="terair"/>` (shaft air). Small dome city `[dmdcty]` always bills food + terran air `[terair]` + cash, including on liquid-surface (closed shell, no surface shaft). Underwater vehicles still **consume** `terair` as crew life support.

**Underwater settlement and stealth:** catalog `underwater="yes"` modules, and small dome city `[dmdcty]` on **liquid-surface**, are **underwater-stealthy** (+1 stealth; orbit sweep **+1** does not apply to them). Reveal them with the **underwater channel** (+1 detection when you have underwater craft in the target **region**, or a **ship hull** on that body’s orbit). Surface-only presence is not enough. Pontoon and normal surface cities use standard [stack visibility](#stack-visibility-reports-and-see) only.

In-progress work is a `Producing*` effect. It only ticks when a matching unconditioned `USE` runs that week (`Use()`). After save/load, the leftover order reconnects to that effect (`producing-modules` persists `technology=`):

- **Same technology** — production **continues**; inputs are not consumed again. A new `AS` / `FOR` **retargets** the producing effect’s receiver/parent.
- **Different technology** — the leftover `USE` is dropped. The old producing effect **freezes** (stays on the stack, duration unchanged) while the new `USE` runs. Reissue the original tech to **resume** that frozen effect, still without consuming again.
- Conditioned lines (`-use` / `+use`) do not merge or drop leftovers this way.

Omit `FOR`: `ReceiverParent` defaults to the **producer**. `ProducingModule` treats that as “no extra nest”: the product is **formed as a sibling** (`produced.Parent = Producer.Parent`, same orbit/region). At complete it does **not** stack under the producer. `use spctrl as new102` therefore leaves a command bridge sitting next to the shuttle.

`use TECH as newX for 101` stacks the product under hull `101` when production **completes**, same location required (`STACK failed. Parent is in different location.` if the hull has already left). Alternative: `#modulestack new102` then `stack 101` (immediate, also same location). A nested factory can `USE` while the hull’s long slot is a `MOVE` (one long **per subject**). The shuttle itself may only `USE` in **orbit**.

**Receiver aliases (`newN` only):** name new module stacks with the engine `**newN`** pattern (`new1`, `new108`, …). Do **not** invent prose aliases (`scout1`, `tanks1`) — `#modulestack scout1` can resolve to the wrong owner at parse time and abort the turn. Pattern: under factory `#modulestack <factry-id>` issue `use grndtr as new1 for <hq-id>` and one or two `use armcbt as newN for <hq-id>` lines (campaign military: **new2** and **new3** before engaging Mid Vale fauna), then switch subjects with `#modulestack new1` / `#modulestack new2` / `#modulestack new3` for `@move` / `@attack`. Reuse the **same** `newN` token in both the `USE … as newN` line and the later `#modulestack newN` header.

Effect-producing techs (`use-produce effect=…`) run through `ProducingEffect`. **Repair and maintenance** `[repair]` (`use-time` 2, production-group module): consumes **1 spare** at start, then after duration repairs **1 HP** on the producer’s parent scope (nested factory repairs its parent stack and nested children — same walk as `REPAIR`). Fails with `USE failed: no damage to repair.` if scope has no damage (spare not consumed). Event: `repaired 1 damage.` For faster weekly repairs use `**REPAIR`** instead (10/20 HP per week).