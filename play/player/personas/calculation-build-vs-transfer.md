# Build at the grant vs field-build

Checked 28 Oct 2026 against campaign catalog `play/campaign/data.xml`, engine 0.8.004, and Copse turn-3 report `report.3.6.txt`. Contract in that report: **CT0026** deliver **2** farming complexes `[farms]` to Rootfast `[120001]`.

Capacity on a stack is **quantity × catalog capacity**. Two truck modules merged onto one stack have **300** capacity, which is more than a tank platoon’s 200. Two separate stacks do not add together: a size-1000 farm fits in neither 150 bay. `TRANSFER` of the same module type merges. Nesting one truck inside another does not pool the bays, and the inner truck is itself size 250.

## What has to fit

A nested farming complex counts as size **1000**. Crew, fuel, food, and air count as well. Per truck module, for one 13-week fuel period and one quarter of rations:

| Load | Size |
|------|------|
| 1 terran (crew 1 per `[trucks]` module) | 4 |
| 1 oil (fuel is 1 oil × module count per 13 weeks) | 4 |
| 13 food + 13 breathing gas (1 each per crew per week) | 26 |
| Overhead per module | **34** |

Free room after that overhead is 150 − 34 = **116** per added module. The farm is not split across stacks.

| Convoy, one stack | Capacity | Holds |
|-------------------|----------|--------|
| 2 modules | 300 | No farm. Spare after overhead is 232, short of 1000. |
| 7 modules | 1050 | The bare farm (spare 50) and not the 7 crew plus 7 oil (those are 56). |
| 8 modules | 1200 | One farm, crew, and one fuel load (used 1064, spare 136). Spare food and air last **8 weeks** (16 size per week). One listed hop. |
| **9 modules** | **1350** | One farm plus a full quarter of rations (used 1306, spare **44**). |
| 18 modules | 2700 | Both farms plus a full quarter (used 2612, spare **88**). 17 is short by 28. |
| 20 modules | 3000 | Both farms, not one each. Used 2680 with quarter rations, spare **320**. |

Copse truck `[338336]` is one module, capacity 150, used 19, free 131. It can be the first module of the merged stack. Eight more modules bring it to 9.

## Optimum engineering trucks

Field `USE` of agricultural complex `[agrplx]` on `[engtrk]` takes ceiling(4 × 10 ÷ Q) weeks for one farm, where Q is the number of operating engineering modules **on that stack**. One stack runs one long order, so two farms on one stack are serial. Two stacks build in parallel. The factory has two `[factry]` modules, so each `[mobctr]` build is ceiling(2 ÷ 2) = **1 week** and costs **2 iron + 2 titanium**. The second stack cannot leave until the factory has finished it.

Contract date for two stacks of Q, in weeks, is `2Q + travel + ceiling(40 ÷ Q)`. Travel is ceiling(3 ÷ 0.4) = **8 weeks** per listed 3-week hop.

| Q on each of 2 stacks | Modules | Factory | Field | Contract | Iron | Titanium | Crew |
|-----------------------|---------|---------|-------|----------|------|----------|------|
| 1 | 2 | 2 | 40 | 42 + travel | 4 | 4 | 4 |
| 2 | 4 | 4 | 20 | 24 + travel | 8 | 8 | 8 |
| 3 | 6 | 6 | 14 | 20 + travel | 12 | 12 | 12 |
| **4** | **8** | **8** | **10** | **18 + travel** | **16** | **16** | **16** |
| 5 | 10 | 10 | 8 | 18 + travel | 20 | 20 | 20 |
| 6 | 12 | 12 | 7 | 19 + travel | 24 | 24 | 24 |

**Optimum is 4 modules on each of 2 engineering trucks (8 modules).** A fifth pair spends two more factory weeks and saves two field weeks, so the contract date does not move, and it costs 4 more titanium. One stack of 8 also finishes in 18 + travel, and the first farm waits for the second build. Two stacks of 4 deliver the first farm at 4 + travel + 10, while the factory is still cutting the second stack.

Copse cannot start this from the turn-3 report. The grant has no titanium, and the factory holds no `[mobctr]` copy. Factory technology capacity is 2 and is free. Iron on hand is 30, and the mine adds about 3 a week, so the 16 iron is the easy half.

## Twenty trucks, and building the farms at the grant

Ground transport `[grndtr]` is 2 iron and, on this two-module factory, **1 week per truck module**. Each farm is 10 iron and ceiling(4 ÷ 2) = **2 weeks**. The factory has one long slot, so truck weeks and farm weeks add.

| Plan | Truck modules | Factory weeks | Iron | Crew | Oil per 13 weeks | Then the road |
|------|---------------|---------------|------|------|------------------|---------------|
| One farm, one-hop fit | 8 | 8 + 2 = **10** | 16 + 10 = **26** | 8 | 8 | 6 weeks per hop |
| One farm, quarter rations | **9** | 9 + 2 = **11** | 18 + 10 = **28** | 9 | 9 | 6 weeks per hop |
| Both farms, quarter rations | **18** | 18 + 4 = **22** | 36 + 20 = **56** | 18 | 18 | one convoy, 6 weeks per hop |
| Twenty trucks, both farms | **20** | 20 + 4 = **24** | 40 + 20 = **60** | 20 | 20 | spare 320 after quarter rations |
| Twenty trucks **per farm** | **40** | 40 + 4 = **44** | 80 + 20 = **100** | 40 | 40 | two convoys; 11 modules over the fit on each |

Twenty modules is two past the 18 that already carry both farms. Twenty per farm is a second convoy of the same size, and the extra 11 modules on each stack are empty bay: 11 weeks and 22 iron per farm.

Local farm production, before any truck work, is **20 iron and 4 weeks** for the two complexes. Once crewed (5 each) and left on the grant they would add 5 food a week each. That food is not the contract. CT0026 pays when the modules are at Rootfast. The three farms already there `[240006]` are the grant granary (15 food a week) and are the wrong cargo to ship.

Copse iron at the report: 12 in the bay, 15 on the iron mine, 3 on the coal mine. The mine’s 3 a week covers a 22-week truck program. Oil does not: 6 in the bay and 3 on the truck. An 18-module convoy wants 18 oil for one fuel period.

## Which finishes sooner

Count factory time plus the road. H is the number of listed 3-week hops. Rootfast is not on the turn-3 exit list, so H is still unknown. Truck hops are 6 weeks. Engineering hops are 8.

| Plan | Weeks until both farms are at Rootfast |
|------|----------------------------------------|
| 2 engineering stacks × 4, after titanium and `[mobctr]` are in hand | **18 + 8H** |
| 18 merged trucks, farms built at the grant | **22 + 6H** |
| 20 merged trucks, same farms | **24 + 6H** |

One hop: field-build 26, eighteen-truck haul 28. Two hops: both 34. Three hops: the haul is 40 and the field build is 42. The haul wins on a long road because the trucks are faster and the farms are already built. The field build wins on a short road, and only after 16 titanium and a `[mobctr]` copy exist. Twenty trucks add two factory weeks to the haul and do not change the road.
