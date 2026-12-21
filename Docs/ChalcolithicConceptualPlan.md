# Anthropocene — Copper Working & Chalcolithic Conceptual Plan

**Status:** Conceptual design plan (pre-implementation; no C# architecture, save-schema layout, or numeric calibration approval yet).

**Repository baseline:** `main` at `07f3501`.

**Stack assumptions (in-flight Neolithic PRs, not yet merged on `main`):** This plan builds conceptually on the open Neolithic foundation stack rather than re-inventing overlapping primitives:

- **PR #48 — Smooth Calendar:** Organic post-opening timescale shortening following `20 * exp(-ln(2) * elapsedYears / 1200)` with duration-safe planning boundaries.
- **PR #49 — Plough & Irrigation:** Field maintenance/harvesting gains from ploughs and Elder-funded irrigation.
- **PR #51 / #53 — Civic Governance & Reversible Feedback:** Continuous settlement Complexity (`C`), Stratification (`P`), the Steward role, Tier 3A Tokens & Accounting, Tier 3B Sanitation, and reversible institutional drift informed by local welfare and cooperation.
- **PR #59 — Sailing & Food Preservation:** Maritime range/access and pottery-supported food preservation (stacked on PR #54).
- **PR #60 — Kiln Capital:** Builder-made fixed kiln capacity, Kiln Firing progression, and renewable Wood fuel consumed by high-heat pottery firing.
- **PR #63 — Seasonal Herding:** Seasonal pasture mobility and negotiated grazing.
- **PR #64 — Livestock Exchange & Cattle Traction:** Conserved livestock offers/escrow and paid cattle traction paired with ploughs.
- **PR #65 — Hunter Scouting, Prospecting & Perform Expedition:** Fog-of-war scouting, tiered prospecting filtered by material discoverability (ready for Copper Working), and analytical turn-horizon extraction for discovered distant deposits.

Where a section references an existing merged system on `main`, it cites the current document under `Docs/`. Where it references PR #48–#65, those capabilities are treated as upstream conceptual prerequisites rather than already-merged behavior.

**Scope:** Transitioning Anthropocene from disparate Neolithic villages toward small nation-states and loose confederacies across four progressive slices (A–D): (A) Copper Economy & Trade Reach, (B) Baseline & Copper Warfare, Fortifications, Raiding & Captives, (C) Coercive Tribute, Ad-Hoc Confederacies & Patron-Client/Vassal Networks, and (D) Steward Political Bandwidth, Direct Directives & Civic-Gated Annexation.

**Non-goals:** Tin Bronze and Bronze Age territorial empires, hex-by-hex tactical wargaming, medieval European feudalism, C# API/struct specifications, save-codec versions, and numeric tuning tables.

---

## 1. Vision & Verified Historical Context

The core thesis from archaeology and anthropology is that **metallurgy and coercive polity formation are orthogonal, mutually reinforcing axes—not a single linear ladder.** Copper neither automatically created conquering states nor served as a prerequisite for violence, fortification, or complex urbanism. Rather, copper intersected with surplus agriculture, transport corridors, fixed-capital lock-in, and institutional legitimacy to amplify trade dependency, elite wealth finance, military durability, and regional consolidation.

### 1.1 Copper Metallurgy & Tool Productivity

- **Technological arc:** Native copper cold-hammering and annealing began in the Pre-Pottery Neolithic of Anatolia and Iran (~8500–7000 BCE), roughly three millennia before smelting. Smelting of surficial oxide and carbonate ores (malachite, azurite) emerged around ~5000 BCE (earliest direct slag at Belovode in the Balkans; early Iran at Tal-i Iblis—whether diffused from one origin or polycentric remains debated). Casting progressed from open single-face molds to bivalve/core-cast shaft-hole tools (Balkans, ~4600–4200 BCE) and early lost-wax prestige casting (Mehrgarh, Balochistan; Nahal Mishmar hoard, Southern Levant). Arsenical copper delivered cleaner castings, a silvery sheen, and meaningfully higher hardness only when roughly 3–5%+ arsenic was paired with heavy cold-working—while introducing toxic fumes and depleting arsenic during repeated remelting. Isolated anomalies such as Pločnik tin-bronze foil (~4650 BCE) did not constitute a Bronze Age; systemic tin bronze arrived asynchronously (~2700–2000 BCE+) as a long-distance trade-network technology.
- **Tool productivity reality check:** Experimental archaeology proves that hybrid stone-and-copper toolkits persisted for over two millennia. Flint and chert remained sharper and far cheaper for cereal sickles (stone-poor Lower Mesopotamia even relied on baked clay sickles), animal butchery, light knives, and hard-rock mining (copper mines themselves were dug with stone hammerstones, antler picks, and fire-setting). Soft copper wore down quickly in gritty soil, leaving tilling to wooden ards, stone hoes, and bone/antler. Copper genuinely excelled in:
  1. **Heavy woodworking & forest clearing:** Non-shattering flat/flanged and shaft-hole axes, adzes, chisels, and later saws—unlocking timber construction, joinery, carts, and plank boats.
  2. **Craft piercing & indirect lithics:** Copper awls and needles outperformed bone and resist snapping; copper-tipped punches even enabled master flint-knappers to produce long Chalcolithic blades.
  3. **Fishing:** Malleable copper wire bent into repairable, tensile-loaded J-hooks and barbs.
  4. **Repairability & recyclability:** Shattered ground-stone axes were a total loss; rolled copper edges hammered sharp in minutes, and broken metal recast with very little mass loss.
- **The Surplus Paradox & secondary products:** Because copper barely raised direct crop yields, the economic surplus supporting smiths, fortifications, and retinues came primarily from **Secondary Products intensification and agro-logistics**—wool/textile industries converting bulky food and pasture into portable export wealth, wooden ox-ards/ploughs, wheeled carts, pack donkeys (initially domesticated in NE Africa ~5000 BCE, scaled into Near Eastern caravans during the 4th millennium), small-scale irrigation, bulk storage, and salt.
- **Resource geography, fuel & wealth finance:** Copper ores clustered in upland/rift zones while fertile alluvial valleys (Lower Mesopotamia, Nile Valley, Indus plain) held none, creating structural highland–lowland corridors. Charcoal fuel constrained **arid-zone and scaled slagging-furnace** smelting (early small-scale crucible smelting was dwarfed by domestic wood fuel, and temperate European coppicing prevented wholesale deforestation), creating a spatial trade-off between hauling high-grade ore to fuel-rich villages versus smelting near mines into compact ingots. Above all, copper unlocked a **portable, recyclable, hard-to-counterfeit store of value and prestige asset**, often pulled into production by social demand rather than pure utilitarian efficiency (for instance, North American Old Copper foragers abandoned utilitarian copper knives and points back to stone while retaining awls and ornaments, and Andean metallurgy emphasized sacred/status sheet-metal wealth finance).

### 1.2 Weaponry, Raiding & Coercive Tribute

- **Weaponry & defense:** Authentic Chalcolithic copper implements included flat/flanged axes, cast shaft-hole hammer-axes (primarily utilitarian and social with secondary combat roles), tanged/riveted daggers, spearheads, and mostly ritual/prestige lost-wax maceheads (metal halberds peaked later in the Final Copper Age to Early Bronze Age). The earliest known swords appear only at the terminal Late Chalcolithic (**Arslantepe VIA**, ~3300–3000 BCE: **9 cast arsenical-copper short swords and 12 spearheads** in a palace cache—elite retinue equipment, not mass infantry gear). Flint arrows, clay/stone slings (~1,200 ovoid sling bullets plus ~120 larger balls at Tell Hamoukar, ~3500 BCE), clubs, and stone maces did the bulk of killing. Fortified enclosures and mass violence predated copper (e.g., Neolithic Hacılar IIA/I, Early Chalcolithic ceramic-phase Levantine slingstone caches at 'En Esur/'En Zippori, and Late Neolithic San Juan ante Portam Latinam with zero copper weapons).
- **Copper's real military edge:** Durability, recyclability, cold-worked arsenical hardening, and **monopolizable wealth finance**. Any village could chip flint arrows or shape clay sling bullets; elites controlling clustered ore, smelting know-how, and fuel could arm, reward, and retain loyal retinues while projecting credible deterrence.
- **Raiding dynamics:** Violence occurred village-vs-village, mobile pastoralist-vs-farmer, and rising town-vs-hinterland (e.g., Tell Brak/Majnuna, Tell Hamoukar, Tell Yunatsite). Ranked by logistical viability, targets were: **(1) livestock** (self-propelled wealth and food), **(2) captives/unfree labor** (absorbed into households and Late Chalcolithic textile/craft workshops), **(3) portable high-value goods** (copper, textiles, prestige objects), and **(4) stored grain** (bulky overland, so raiders carried limited quantities and burned/spoiled granaries and crops instead). Indirect famine from burned stores, destroyed housing, and missed planting windows—plus depopulated buffer zones, defensive nucleation, and site abandonment—often exceeded direct combat mortality.
- **From raiding to tribute:** Shifting from roving banditry to predictable protection rackets ("pay or be raided") was **rare and fragile**. It demanded durable power asymmetry, anchored victims unable to walk away easily, and exclusion of rival raiders. On foot, bulk grain tribute decayed steeply past roughly a single day's walk (~15–30 km) unless navigable rivers, coasts, or pack animals carried it; farther out, tribute shifted to livestock, cloth, copper, or captives. Victims resisted through flight/fission, local fortifications, and counter-alliances.
- **Manpower ceilings:** Part-time farmer-warriors formed the norm for brief seasonal defense and raiding, tightly bound by agricultural calendars. Small, surplus-fed armed retinues emerged only in larger Late Chalcolithic centers, competing directly against farming, craftwork, and building for thin agrarian surpluses.

### 1.3 Village-to-Polity Consolidation & Generational Cycling

- **Multiple historical pathways:**
  - *Coercive / hierarchical consolidation:* Southern Mesopotamia (Ubaid → Uruk: alluvial grain + navigable rivers + wool textiles traded for highland copper + seals and corvée labor), Northern Mesopotamia (indigenous Tell Brak, Hamoukar, Arslantepe centers prior to southern contact), and Predynastic Egypt (extreme Nile circumscription + river transport + desert copper/gold routes consolidating into a territorial state).
  - *Metallurgy without conquest states:* Balkans/Varna (extreme burial wealth without cities or bureaucracy), Ghassulian Levant (prestige lost-wax copper and shrines across mostly unfortified villages), Iberian Los Millares/Zambujal/Valencina (decentralized household crucible smelting; institutional classification debated between kinship chiefdoms and early states), and Indus/Harappa (urbanism, standardized weights/seals, and metallurgy under corporate/heterarchical governance without clear warrior kings).
  - *Complex polities without metallurgy:* Cucuteni-Trypillia mega-sites (thousands of residents with low household inequality and communal assembly buildings, dissolving when rising inequality eroded consensus), Liangzhu China (hydraulic rice-and-jade proto-state, zero metallurgy), Andean Caral-Supe/Norte Chico, and Mesoamerican tribute states.
- **Authentic institutions instead of medieval feudalism:** Textbook European feudalism (written fief charters, hereditary armored cavalry, manorial serfdom carved from a fallen empire) is anachronistic for the Chalcolithic. Authentic equivalents were **patrimonial, composite, and ritually legitimated** across three overlapping modes:
  1. *Peer alliances, defensive confederations & ritual/trade leagues* (including debated cultic/political city-seal networks such as Uruk III–Early Dynastic I "Kengir League").
  2. *Asymmetric patron-client & tributary obligations*, balancing **staple finance** (bulky local food/labor, resilient but distance-capped without water transport) against **wealth finance** (portable copper/textiles/prestige goods, longer-range but brittle if trade shifts). Indirect dominance was far more common than direct occupation.
  3. *Core consolidation & trade enclaves/colonies*, governed by **distance-parity**: near cores absorbed or nucleated villages, whereas distant outposts had to negotiate as trade diasporas alongside capable local elites.
- **Circumscription & exit vs. submission:** Early low-capital villages neutralized threats by moving or fissioning. Villages accepted tribute or overlordship only when **environmental circumscription**, **social circumscription** (filled frontiers), **fixed-capital lock-in** (improved fields, fixed housing, granaries, canals), **appropriable above-ground grain**, and the **security dilemma** raised exit costs above compliance.
- **Scale limits & cycling:** Without specialized bureaucracy/accounting (seals/tokens), riverine bulk transport, and durable institutional legitimacy, non-bureaucratic chiefdoms rarely held direct territory past a half-day's walk or a handful of subordinate settlements per tier—routinely fracturing every ~15–25 years on succession crises, defeats, or over-extraction.

### 1.4 Historical Anachronisms & Video-Game Myths Rejected

| Rejected Myth / Anachronism | Authentic Conceptual Direction |
| --- | --- |
| Copper replaces stone across every task | Hybrid stone+copper toolkits persist; flint dominates sickles, light blades, butchery, and mining |
| Blanket copper bonus to crop yields & herding | Copper accelerates woodworking, clearing, construction, crafts, and fishing plus low-wear recasting; agrarian surplus rests on ploughs, irrigation, traction, and secondary products |
| Mass swords, metal armor, war chariots, mounted cavalry raiders | Axes, daggers, spears, slings, arrows, and rare elite short swords; no chariots, metal armor, or cavalry warfare in the Chalcolithic |
| Medieval fiefs, written charters, and subinfeudation | Loose peer confederacies, patrimonial patron-client bargains, coerced tributary subjects, and civic-gated core integration |
| Frictionless overland grain tribute over long distances | Steep overland staple decay lifted by rivers/coasts; distant tribute shifts to portable wealth (copper, cloth, livestock, captives) |
| Abstract hoarded political-point "mana" | Ongoing per-turn administrative bandwidth generated by Stewards, Civic Complexity, and accounting precedents |
| Inevitable single-track military statehood | Metallurgy and coercion are orthogonal; trade hubs, corporate leagues, and cycling chiefdoms remain authentic outcomes |

---

## 2. Cross-Cutting Architectural Commitments

All four slices inherit Anthropocene's engineering doctrine ([TurnResolutionPasses.md](TurnResolutionPasses.md), [Performance.md](Performance.md), and `AGENTS.md`).

### 2.1 Temporal Abstraction & Smooth Calendar

Because turns shorten organically post-opening under the **Smooth Calendar (PR #48)** rather than staying locked forever at twenty years, every Chalcolithic process—ore smelting, tool wear and recasting, raid exposure and damage, deterrence, martial ethos drift, captive assimilation, tribute settlement, vassal loyalty drift, and administrative bandwidth—**must be formulated analytically per turn horizon and remain constant-work in elapsed duration.** No tactical multi-round combat loops, hex-by-hex army marching, or sub-turn seasonal economic ticks are permitted.

### 2.2 Polity Topology & Scaling Discipline

- **Sparse directed relational graph first:** Rather than forcing an immediate rewrite from Anthropocene's current one-camp-per-society runtime into monolithic empires, polities emerge first as bounded, sparse edges between settlements that retain autonomous local economies—supporting both horizontal ad-hoc confederacies and vertical patron-client/vassal hierarchies. Direct multi-settlement governance unlocks only when a capital earns sufficient civic capacity (Slice D).
- **Local, bounded cost:** Every settlement interacts only with known, reachable neighbors under explicit range and degree bounds (mirroring existing trade and relocation scaling). Global all-pairs diplomacy, global market clearing, and iterative continent-wide rerouting are rejected so simulations remain viable at hundreds of founding tribes, thousands of post-fission camps, large maps, and RL training throughput.

### 2.3 Reuse of Existing Foundations

| System / Document | Status | Chalcolithic Conceptual Role |
| --- | --- | --- |
| Clustered Copper geology & discoverability ([GeologicalResources.md](GeologicalResources.md), [ResourceRichness.md](ResourceRichness.md), [SpawnResourceAccess.md](SpawnResourceAccess.md)) | Merged on `main` | Preserves natural highland–lowland ore asymmetry (16.5% of starts within 2 steps; median 13 steps to trace, 29–34 to ≥100 units; 86.25% of Archipelago starts lacking land routes) and gates ore discovery behind Copper Working without requiring ore sightings to unlock the tech |
| Renewable Wood & vegetation coupling ([CurrentSimulationContract.md](CurrentSimulationContract.md)) | Merged on `main` | Supplies charcoal fuel for smelting so heavy arid/scaled metallurgy creates authentic local woodland pressure without unfreezing stored land condition |
| Tool wear & acyclic production layers ([ConfigurationUnits.md](ConfigurationUnits.md)) | Merged on `main` | Grounds output-based wear and recasting; replaces legacy zero-wear copper hooks and provisional farming/herding placeholders flagged in [HerdValuationGrounding.md](HerdValuationGrounding.md) |
| Fixed-capital lock-in & relocation ([Fission.md](Fission.md), [CurrentSimulationContract.md](CurrentSimulationContract.md)) | Merged on `main` | Supplies the physical exit-vs-submit trade-off (abandoned fixed housing/fields and expectation shocks vs. paying tribute or relocating/fissioning) |
| Bilateral Trade ([Trade.md](Trade.md)) | Merged on `main` | Base handshake extended in Slice A for Player 0 parity, copper goods, river/maritime range boosts, and bounded multi-hop intermediary arbitrage |
| Physical Demography ([DemographyQoLContract-v1.1.md](DemographyQoLContract-v1.1.md)) | Merged on `main` | Absorbs conserved violent combat/raid deaths through cause-specific mortality and tracks shared physical food/shelter needs for Captives |
| Demand Control ([EconomicControlContract.md](EconomicControlContract.md)) | Merged on `main` | Arbitrates survival meals, active tribute/fortification/policing Continuity, copper/wall/retinue Development, and emergency martial austerity |
| Contact Knowledge & unified agent boundary ([ContactKnowledge.md](ContactKnowledge.md), `DesignSpec.txt` §13) | Merged on `main` | Carries dated, qualitative, observation-safe settlement intelligence and exposes identical perception and actions to Human Player 0, Native AI, and RL |
| Smooth Calendar (PR #48), Plough & Irrigation (PR #49), Sailing & Preservation (PR #59), Seasonal Herding (PR #63), Livestock Exchange & Cattle Traction (PR #64) | In-flight PR stack | Supplies organic timescale shortening, the Secondary Products agrarian surplus engine, maritime logistics, and conserved animal transfers |
| Kiln Capital (PR #60) | In-flight PR stack | High-heat pyrotechnology prerequisite (`Kiln Firing`) and precedent for Builder-made fixed firing capacity burning renewable Wood fuel |
| Civic Governance (PR #51 / #53) | In-flight PR stack | Supplies `Complexity C`, `Stratification P`, `Stewards`, Tier 3A `Tokens & Accounting`, Tier 3B `Sanitation`, and reversible civic drift; Slice B extends `(C, P)` with a third orthogonal continuous coordinate `M ∈ [-1, +1]` (Pacifistic ↔ Warlike) using the same `dt`-invariant reversible-hysteresis pattern (`dM/dt` toward a local environmental/lived-history attractor plus gentle policy steering, avoiding discrete personality switches) |
| Scouting, Prospecting & Perform Expedition (PR #65) | In-flight PR stack | Discovers exposed copper sites through fog of war and enables bounded analytical distant ore extraction |

### 2.4 Conservation, Determinism & Observation Safety

- **Strict conservation:** Every combat/raid death commits through physical demography; every captive transfer, escape, return, or generational assimilation conserves world population; every looted, smelted, traded, recast, or tribute-paid unit of food, livestock, wood, ore, ingot, or equipment is conserved with zero duplication or hidden sinks.
- **Determinism:** Simultaneous turn resolution relies on frozen pre-turn snapshots, pure parallel evaluation where independent, keyed deterministic randomness, and canonical ID-ordered commits—invariant across threading, iteration order, and save/load continuation.
- **Observation safety:** Human Player 0, Native AI, and RL policies share one policy boundary using dated qualitative intelligence bands (`DesignSpec.txt` §13). No policy may inspect hidden tiles, rival submitted orders, or exact private foreign stocks, troop counts, or loyalty thresholds.

### 2.5 Explicitly Rejected Architectures

- **Hex-by-hex tactical warbands** moving across the map each turn (incompatible with multi-year smoothed turns and analytical economics).
- **All-pairs global diplomacy, raiding, or market-clearing loops** scaling quadratically with camp count.
- **Hoarded abstract political-point mana** spent like arcade currency to force obedience.
- **Gating all violence behind Copper Working** (contradicts both archaeology and emergent Neolithic fixed-capital raiding incentives).
- **Immediate monolithic multi-camp Society rewrites** before relational polities and Steward bandwidth are proven.
- **Flattening copper deposit scarcity** in world generation to eliminate long-distance trade and highland–lowland corridors.

---

## 3. Slice A — Copper Economy, Metallurgy Chain & Trade Reach

**Objective:** Turn Anthropocene's existing clustered copper geology into a historically grounded, fuel- and transport-constrained metallurgy economy that drives highland–lowland trade corridors without distorting agricultural balance.

### 3.1 Discovery & Unlock

- **Prerequisites:** Requires **Kiln Firing** (PR #60 high-heat pyrotechnology) combined with relevant craft/prospecting practice—**or** contact/trade diffusion from a neighbor that already possesses Copper Working.
- **Geology interaction:** Preserves the rule in [GeologicalResources.md](GeologicalResources.md) that *identifying copper ore is not a prerequisite for discovering Copper Working*. Unlocking Copper Working activates discoverability so Hunter prospecting (PR #65) can begin recognizing exposed, non-deep copper sites through the fog of war.

### 3.2 Physical Metallurgy Chain

The single core Chalcolithic material chain runs cleanly through existing production chronology principles (extraction → furnace/smelter processing → finished casting):

- **Copper Ore → Copper Ingots:** Raw copper ore (local radius-1 extraction, analytical **Perform Expedition** from PR #65, specialized mining-outpost daughter camps, or trade) smelted with **renewable Wood fuel (charcoal)** inside **Builder-made fixed smelter/furnace capacity** yields durable, compact, tradeable **Copper Ingots**.
- **Copper Ingots → Cast Implements:** Ingots cast into **Copper Tools** (Slice A) and **Copper Weapons** (Slice B). Broken or worn implements incur low net metal attrition through **recasting/remelting**, distinguishing persistent circulating metal stock from disposable stone or perishable goods.
- **Arsenical hardening & era boundary:** No separate Arsenic geological resource is added for the Chalcolithic; mature mastery of Copper Working represents improved casting and work-hardened arsenical-copper performance (and its health/remelting trade-offs conceptually). Tin Bronze and cassiterite supply chains remain deferred to the next era.
- **Ore-vs-fuel spatial trade-off:** Hauling dense ore overland to wood-rich farming villages competes directly against building smelters near arid mining districts to ship compact ingots while stressing local renewable Wood regeneration.

### 3.3 Targeted Copper Tool Productivity

- **Where Copper Tools shine:** Heavy woodworking and timber extraction; construction speed across fixed Housing, Kilns, Smelters, Civic infrastructure, Sanitation, and Fortifications; craftwork/toolmaking/leather-and-textile piercing; fishing hooks; and **forest-clearing speed** when opening new fields in wooded biomes—paired with dramatically reduced replacement labor via recasting.
- **Retiring legacy placeholders:** Existing unused placeholders in configuration (accelerated copper farming intensity, copper herding animal-count leaps, and zero-wear copper housing multipliers) are retired. Direct farming and herding productivity remains governed by **Plough, Irrigation, and Cattle Traction** (PR #49 / #64), preserving hybrid stone-and-copper toolkits naturally wherever flint/wood/clay remain cheaper or equally effective.

### 3.4 Bridging Copper Geography & Trade Upgrades

Rather than diluting copper's natural geological rarity (where median starts sit 13–29+ land steps from substantial deposits and most Archipelago starts lack a land route), Slice A bridges fertile valleys to mineralized highlands through two complementary routes:

1. **Expeditions & specialized outposts:** Local discovery via prospecting enables **Perform Expedition** (PR #65) and purposeful fission/founding of specialized mining daughter settlements near accessible ore pockets.
2. **Trade network upgrades ([Trade.md](Trade.md)):**
   - **Player 0 Trade parity:** Bring the human player onto the same trade participation and observation boundary as AI settlements.
   - **Copper trade goods:** Add raw Copper Ore, Copper Ingots, and Copper Tools (plus Copper Weapons in Slice B) to the trade registry alongside food, cloth, animal fabric, pottery, and housing materials.
   - **River & Sailing range amplification:** Extend effective trade reach along navigable rivers and Sailing-enabled coastal corridors (PR #59), lowering transport penalty on bulky goods and unlocking island copper.
   - **Bounded multi-hop intermediary hub arbitrage:** Allow settlements sitting at geographic chokepoints to relay copper and highland/lowland goods across bounded local hops without global market clearing—allowing ore-poor alluvial valleys to pay for highland ingots with surplus textiles, pots, livestock, or food.

### 3.5 Slice A Conceptual Validation Criteria

- Highland–lowland copper corridors emerge organically between ore districts, wood-rich smelting hubs, and ore-poor agricultural valleys.
- Heavy smelting visibly pressures local renewable Wood supply in fuel-scarce biomes.
- Settlements maintain rational hybrid stone+copper toolkits rather than replacing stone universally.
- Direct farm yields do not spike merely from owning Copper Tools (agrarian leaps stay tied to Secondary Products, ploughs, irrigation, and traction).
- All ore, wood, ingot, tool, trade, and recasting flows remain deterministic, duration-safe, and strictly conserved.

---

## 4. Slice B — Baseline & Copper Warfare, Fortifications, Raiding & Captives

**Objective:** Introduce historically grounded Neolithic-to-Chalcolithic violence, defense, material destruction, and conserved captive labor—with Copper Weapons escalating wealth-financed retinues, durability, deterrence, and coercive reach.

### 4.1 Baseline Neolithic Conflict vs. Copper Escalation

Violence is **not** locked behind Copper Working. Baseline stone/bow/sling raiding, village defense, and simple **Ditch & Palisade** fortifications become active whenever settlements hold worth-stealing assets (stored food, herds, portable goods, fixed capital, or people). **Copper Weapons** serve as the decisive force multiplier: lower attrition via recasting, superior close-quarters and breach performance, prestigious deterrence signals, and a monopolizable wealth-finance lever that lets elites bind full-time armed retainers.

### 4.2 Three-Pillar Settlement Military Model

Each settlement derives defensive and offensive capability from three distinct, physically funded pillars:

1. **Part-time Militia:** Temporary mobilization of resident population for emergency home defense and brief local raids, paid directly in lost economic labor during the turn. Egalitarian, low-stratification citizen settlements and higher Martial Ethos (`M > 0`, see §4.5) gain stronger voluntary defensive cohesion and morale.
2. **Dedicated Armed Retinue:** A full-time, surplus-fed specialist role whose offensive projection, intimidation credibility, tribute enforcement, and captive policing scale strongly with **Copper Weapons** and higher **Stratification (`P`)** / wealth finance, while higher Martial Ethos (`M > 0`) lowers domestic mobilization and austerity friction.
3. **Fixed Fortification Capital:** Builder-made, site-bound defensive capital subject to ongoing upkeep and deterioration (starting with baseline **Ditch & Palisade**, progressing to **Mudbrick / Stone Ramparts** unlocked at higher Complexity `C`). **Copper Tools** significantly speed timber-palisade and construction work. Fortifications dramatically raise attacker breach costs and casualties without requiring hex-grid siege simulations.

### 4.3 Analytical Raiding Mechanics (Duration-Safe)

- **Projection & transport decay:** Effective raiding strength decays steeply with terrain-ruggedness overland distance, while navigable rivers and Sailing coastlines extend viable reach.
- **Distance-bounded loot priority:** Mirrors historical logistics:
  1. **Livestock** (self-propelled herds, conserved transfers).
  2. **Captives / unfree labor** (see §4.4).
  3. **Portable high-value goods** (Copper Ingots, tools, weapons, cloth, pots).
  4. **Carried food** (sharply capped over land by transport bulk).
- **Physical destruction:** Contested or successful raids damage fixed capital—burning/spoiling granaries and pottery stores, damaging fixed Housing, Kilns/Smelters, and Fortifications, and disrupting active cultivation—creating realistic multi-year famine, buffer-zone abandonment, and defensive-nucleation pressures.
- **Conserved mortality:** Battle and raid casualties occur on both sides and commit through **Physical Demography** ([DemographyQoLContract-v1.1.md](DemographyQoLContract-v1.1.md)) as cause-specific violent deaths, never disappearing outside population accounting.

### 4.4 Captives & Unfree Labor Lifecycle

Captives act as a primary historical raiding target—and a major economic link between warfare, textile/mining output, and rising Stratification—modeled as a **conserved scalar cohort** per settlement:

- **Shared physical accounting:** Captives share the settlement's physical food, shelter, and demographic conservation ledgers rather than existing as a free magical bonus.
- **Labor assignment:** Assignable to labor-intensive work such as mining/expeditions, construction, textile craft, gathering, or farming.
- **Civic & security feedback:** Holding captives pushes **Stratification (`P`)** upward (PR #51) and introduces continuous **unrest and escape risk**. Armed Retinues and Fortifications deter escapes; escaped captives are conserved (returning to known origin settlements or joining nearby camps). Heavy military defeats can trigger mass captive flight or unrest.
- **Generational assimilation:** Unless replenished through new raids or tribute, captives gradually assimilate into the free resident population on a duration-safe generational timescale. Captives may also be demanded as tribute in Slice C.

### 4.5 Cultural Spectrum: Pacifistic ↔ Warlike (`M ∈ [-1, +1]`)

Slice B introduces a third continuous cultural-institutional coordinate—**Martial Ethos (`M ∈ [-1, +1]`, Pacifistic / Conciliatory ↔ Warlike / Martial)**—alongside Complexity (`C`) and Stratification (`P`) from PR #51/#53. Extending `(C, P)` rather than adding discrete personality switches keeps cultural evolution `O(1)` per settlement, `dt`-invariant, and grounded in geography and lived history.

- **Orthogonal archetypes:** Separating `M` from `P` and `C` avoids collapsing *Stratified = Warlike* or *Egalitarian = Peaceful*, preserving four historically distinct modes:
  1. *Stratified + Low-Martial:* Trade and ritual-prestige centers (e.g., Ghassulian Levant, Varna, corporate Indus/Harappa).
  2. *Stratified + Warlike:* Warrior-king and palace-retinue centers (e.g., Predynastic Upper Egypt, Arslantepe VIA, Longshan citadels).
  3. *Egalitarian + Warlike:* Armed citizen confederacies and independent highland/pastoralist clans (e.g., Greek hoplite-style leagues, frontier villages).
  4. *Egalitarian + Pacifistic:* Conflict-avoidant agrarian and trade settlements (e.g., Trypillia-style agglomerations, peaceful river hamlets).
- **Local environmental & historical drivers:**
  - *Toward Warlike (`+1`):* Chronic raid exposure and frontier threats, mobile/pastoral or resource-poor upland ecology (low sunk fixed-capital risk relative to tempting alluvial neighbors), military victories, and high captive or retinue shares.
  - *Toward Pacifistic (`-1`):* High bilateral or multi-hop trade volume (violence disrupts profitable partners), high vulnerable fixed capital with poor offensive reach, prolonged local peace, and voluntary league integration.
  - *Generational inertia & gentle steering:* Following PR #53's reversible-hysteresis pattern (`dM/dt` toward the local attractor), frontier communities scarred by raids remain martial well after threats recede, while long-peaceful river valleys harden slowly. Player and AI policy can gently steer `M` over time rather than snapping culture instantly.
- **Symmetric pole trade-offs:** Neither pole is a trap or a free bonus:
  - *Warlike (`M > 0`):* Stronger Militia and Retinue combat cohesion and morale, lower mobilization and emergency-austerity friction, stronger deterrence credibility, and lower domestic pushback against raiding or holding captives—**at the cost of** higher trade bargaining friction with foreigners, harder formation of voluntary leagues and patronage, slower peaceful assimilation of migrants and captives, and higher internal feud/crowding friction when warriors sit idle.
  - *Pacifistic (`M < 0`):* Lower trade bargaining friction and stronger multi-hop/confederate trust, stronger peaceful immigration pull, faster captive and migrant assimilation, lower voluntary league/patronage coordination cost, and calmer civic cohesion—**at the cost of** sluggish militia mobilization, weak offensive raiding morale, and acute vulnerability if deterrence is not covered by fortifications, allies, or a protective patron. Pacifistic settlements are never defenseless or suicidal; they still fortify, seek defensive leagues, trade, arbitrate, or relocate when threatened.

### 4.6 Observation-Safe Military Intelligence

Scouting (**Hunter** reconnaissance, PR #65), trade caravans, kinship ties, and diplomatic contact refresh **dated, qualitative bands** on known settlements—apparent size, fortification tier, apparent military and copper-arming level, polity affiliation, and reputation as a predator or reliable patron. Internal cultural orientation (`M`) remains **distinct from external Reputation**: neighbors observe coarse dated reputation and past behavior (raids, protection kept or broken, trade reliability), never raw internal `M` values. Exact hidden food stocks, exact weapon counts, private orders, and unrefreshed remote changes remain invisible across Human, AI, and RL policies.

### 4.7 Budget Priority inside Demand Control

Extending [EconomicControlContract.md](EconomicControlContract.md) without breaking survival guarantees:

- **Essential meals remain sacred** ahead of military or tribute spending.
- **Continuity** covers active Tribute Obligations (Slice C) plus baseline Fortification upkeep, minimal guard posture, and Captive policing (preventing slow collapse of maintained defenses and holding existing captives).
- **Development** funds copper smelting, new Copper Tools/Weapons, new or upgraded Fortifications, and offensive Retinue expansion.
- **Emergency Martial/Defense Priority posture:** An explicit temporary austerity posture allows a threatened or ambitious settlement to throttle Development and non-fatal comfort goods to survive predatory neighbors or rapidly equip defenders/warbands.

### 4.8 Slice B Conceptual Validation Criteria

- Fixed-capital villages and herd-rich settlements emerge naturally as attractive raid targets; unfortified wealthy targets suffer heavier loss or relocate.
- Fortifications shift raid profitability enough to induce peace, deterrence, or target redirection without making settlements invincible.
- Raids generate authentic indirect cascades (food-reserve collapse, local depopulation, nucleation) while strictly conserving people, animals, food, and metal.
- Captive holdings remain conserved across raids, escapes, returns, deaths, and assimilation, pushing Stratification upward and requiring ongoing policing effort.
- Martial Ethos (`M`) diverges organically across peaceful trade valleys, threatened frontiers, and predatory centers independently of Stratification (`P`), exhibiting hysteresis without instant slider-flipping and maintaining viable trade-offs at both poles (neither pacifism nor militarism dominates unconditionally).

---

## 5. Slice C — Coercive Tribute, Ad-Hoc Confederacies, Patron-Client Obligations & Dubious Vassals

**Objective:** Convert raw military asymmetry and shared threat into enduring—yet fragile—political institutions linking autonomous settlements into loose leagues, tributary networks, and proto-states.

### 5.1 Same-Turn Coercive Tribute Resolution ("Pay or Be Raided")

On multi-year turns, threats resolve inside the turn's diplomatic/military phase (conceptually mirroring the same-turn handshake in [Trade.md](Trade.md)):

- **Backed coercive demand:** An aggressor submits a demand backed by real projected military power, specifying tribute composition aligned to transport reality—**short-range staples, food, and corvée labor** (viable only within roughly one-day overland reach, expanded along rivers and coasts) versus **longer-range portable wealth** (Copper Ingots, Cloth, Livestock, or Captives).
- **Target decision tree:** The threatened settlement weighs three responses using its observation-safe view of relative power, alliances, and exit costs:
  1. **Submit:** Pay the demanded tribute and gain temporary non-aggression/protection. Initial submission establishes an **auto-renewing Tribute Pact** that persists each turn until renegotiated, defaulted, or broken. Active tribute draws from **Continuity** (below essential meals), squeezing growth and reserves and risking default during famine.
  2. **Resist:** Refuse payment and mobilize Militia, Retinue, Fortifications, and Confederacy/Patron defenders, executing the aggressor's backed raid.
  3. **Exit:** Abandon the site, relocate, or fission out of projection range when fixed-capital lock-in and environmental/social circumscription remain low.

### 5.2 Four-Tier Institutional Spectrum & Organic Transitions

The political graph supports horizontal leagues alongside vertical hierarchies, allowing relationships to evolve organically as relative power shifts:

1. **Ad-Hoc Federations & Loose Confederacies (Greek City-State Leagues):** Horizontal coalitions of smaller peer entities pooling **mutual defense deterrence**, **safe lower-friction trade**, and optional crisis assistance without surrendering local autonomy to a permanent sovereign. Catalyzed by shared external threats, kinship, trade ties, or egalitarian/low-stratification governance—with **Egalitarian + Warlike (`P < 0, M > 0`)** settlements naturally anchoring fierce Greek-style defensive leagues and independent frontier resistance. A confederacy can dissolve when threats recede, persist as a durable corporate league, or **drift into an asymmetric Hegemonic League** (a Delian-League trajectory) if one member outgrows the rest and monopolizes defense and trade coordination.
2. **Voluntary / Negotiated Patron-Client Pacts:** An asymmetric mutual bargain. The **Patron** supplies credible third-party deterrence, copper/trade access, and optional famine-buffer relief; the **Client** owes modest tribute, defensive/offensive military levies, or short-range corvée labor. If a patron fails to defend a client or withdraws famine/trade support, legitimacy plunges and clients defect.
3. **Coerced Tributary Subjects / Vassals:** Semi-autonomous subordinate settlements held under threat or defeat. Their **dubious loyalty decays** with distance from credible military projection, over-extraction, patron defeats, or domestic famine. Holding distant vassals requires either visible nearby deterrence or steady wealth-finance patronage (sharing copper, prestige, or trade benefits).
4. **Conquest (Razing / Forced Nucleation vs. Civic-Gated Annexation):** Detailed in Slice D.

### 5.3 Unified Player, AI & RL Agency

Human Player 0, Native AI, and RL policies share identical diplomatic levers inside the unified agent-policy boundary:

- **Standing security postures:** Automatic defaults governing defense mobilization, threshold to accept/resist/exit coercive demands, and confederate mutual-aid commitment.
- **Explicit targeted bilateral actions:** Proposing or joining a Confederacy, offering or requesting Patron-Client terms, demanding Tribute, launching a Raid, renegotiating/defaulting on an existing pact, issuing a Vassal Directive (Slice D), or declaring Secession.

### 5.4 Viable Non-Military Trajectories

Peaceful trade/craft hubs and corporate defensive confederacies remain deliberately competitive peer trajectories alongside predatory warlord states and hegemonic empires. **Pacifistic / low-`M` settlements** naturally gravitate toward trade hubs, voluntary patronage, and defensive confederacies—leveraging copper-wealth exchange, lower bargaining friction, fortified prosperity, and civic stability to deter opportunists and flourish without forcing every society to become a conqueror.

### 5.5 Slice C Conceptual Validation Criteria

- Uncircumscribed, low-capital camps predictably choose **Exit** (relocation/fission) over submitting to heavy tribute; circumscribed, high-capital villages choose **Submit**, **Fortify**, or **Confederate**.
- Riverine and coastal hegemons sustain staple-tribute extraction significantly farther than foot-bound upland warlords, who shift to portable wealth tribute.
- Ad-hoc confederacies emerge in response to regional predators, dissolve peacefully when threats vanish, and occasionally drift into hegemonic leagues under uneven member growth.
- Patron failures trigger authentic client defection and realignment; dubious vassals quietly stop complying or rebel once military projection fades.

---

## 6. Slice D — Steward Political Bandwidth, Direct Directives, Civic-Gated Annexation & Generational Cycling

**Objective:** Complete the village-to-small-nation-state transition with physically grounded administrative ceilings—preventing effortless map-painting while allowing institutionally mature capitals to administer compact cores surrounded by dubious, semi-autonomous vassal rings.

### 6.1 Physical Administrative Bandwidth (No Abstract Mana)

Consistent with Anthropocene's physical simulation doctrine, governance capacity is **not** a hoarded, spendable mana currency. It is an **ongoing per-turn administrative bandwidth** generated continuously by:

- Dedicated **Stewards** (PR #51),
- Civic **Complexity (`C`)** (PR #51), and
- Institutional **Precedents**, notably **Tokens & Accounting** (PR #51 Tier 3A).

Different forms of political control consume sharply different bandwidth shares:

- **Light bandwidth:** Peer Confederacy seats, voluntary Patron-Client ties, and indirect autonomous Vassal relationships (leaving local Elders to run day-to-day economies).
- **Heavy bandwidth plus distance overhead:** **Direct Annexation** and **Explicit Directives / Ordered Management** (actively overriding a subordinate settlement's economic allocation, fortification/construction priorities, tribute mix, or military levy commitment).

**Overextension feedback:** Whenever active governance, annexation, and directive loads exceed a capital's administrative bandwidth, enforcement degrades across the polity and **Vassal loyalty decay accelerates**. This organically produces the historical **core-plus-ring shape**: a compact, directly governed capital core ringed by looser, semi-autonomous vassals whose obedience weakens sharply as military threat grows distant.

### 6.2 Conquest Pathways

1. **Early / Low-Civic Conquest** (capital below the Steward, Complexity, and Tokens & Accounting threshold for direct rule):
   - **Harsh Subjugation:** Impose a heavily extracted coerced Vassal relationship requiring active Retinue deterrence to prevent rapid flight or revolt.
   - **Razing / Forced Nucleation (Synoecism):** Break and abandon the defeated settlement, extract portable loot and captives, and absorb displaced survivors into the victor's settlement—concentrating population and labor directly inside the capital's radius.
2. **Civic-Gated Direct Annexation:** Once a capital achieves sufficient Complexity (`C`), Steward staffing, and Tokens & Accounting—and holds spare administrative bandwidth—it can directly integrate a conquered or willing nearby settlement under unified multi-settlement governance, reducing extraction friction and unlocking coordinated directives and shared polity identity within its physical reach.

### 6.3 Generational Cycling & Durable Proto-States

Multi-year smoothed turns naturally express ruler-reign and succession horizons:

- **Fragile warlord polities** relying on personal intimidation, distant vassals, or a single trade bottleneck fracture back into autonomous villages, rival chiefdoms, or liberated confederates upon military defeat, famine, failed protection, or administrative overextension.
- **Durable proto-states** combining **Stewards + Tokens & Accounting**, **riverine/coastal transport**, **diversified staple + manufactured wealth economies**, and **institutional legitimacy** endure shocks and carry Anthropocene smoothly toward the Bronze Age transition.
- **Cultural shock posture:** Cultural orientation (`M`) shapes how polities absorb shocks—martial warlord polities more readily escalate raids, coercion, or austerity while risking internal feud and trade breakdown, whereas mercantile/corporate leagues lean on negotiation, trade, and defensive pooling—without acting as a hard lock against adaptation.

### 6.4 Slice D Conceptual Validation Criteria

- Expanding polities naturally hit Steward bandwidth limits—transitioning from loose hegemony to a directly managed core plus dubious distant vassal rings without arbitrary hard settlement caps.
- Heavy direct directives noticeably strain bandwidth and erode peripheral loyalty if overused relative to indirect vassal autonomy.
- Overextended warlord polities cycle and fracture organically after defeats or famines, preventing monotonous snowballing, while riverine/accounting-backed polities show measurably higher multi-century durability.
- Bounded sparse relational graphs preserve healthy scaling characteristics across thousands of settlements and smooth-calendar duration changes.

---

## 7. Handoff to Per-Slice Technical Specifications

Implementation remains intentionally gated until each slice receives its own approved technical contract (starting with Slice A). Deferred engineering decisions include:

1. **Slice A contract:** Exact unlock/diffusion criteria for Copper Working; furnace/smelter capacity recipes, renewable Wood/charcoal fuel ratios, and low-wear recasting math; exact targeted multipliers for Copper Tools (and retiring legacy farming/herding/zero-wear placeholders); bounded multi-hop trade arbitrage algorithm, river/Sailing range formulation, and Player 0 trade UI/observation additions; save-format and compatibility migration from PR #48–#65.
2. **Slice B contract:** Militia/Retinue/Fortification strength, breach, distance-decay, and loot/destruction formulas; physical-demography violent-mortality integration; Captive cohort state, assignment, policing/escape, assimilation rate, and Stratification coupling; Martial Ethos (`M`) attractor drivers, reversible-hysteresis rate, gentle policy steering order, and symmetric combat/trade/assimilation coupling equations; observation-safe dated intelligence bands (keeping `M` distinct from neighbor Reputation); Demand Control emergency martial-priority contract.
3. **Slice C contract:** Same-turn coercive demand, Submit/Resist/Exit utility and payoff evaluation, ongoing Tribute Pact lifecycle, Confederacy formation/dissolution/Delian-League drift rules, Patron-Client obligation accounting, Vassal loyalty decay law, and full RL/Player/AI bilateral action schemas and masks.
4. **Slice D contract:** Steward administrative bandwidth equations, Direct Directive override semantics and costs, multi-settlement observation/UI upgrade for civic-gated Direct Annexation, forced nucleation/synoecism transfer conservation, generational cycling triggers, and mature-empire/3,000+-camp performance and RL-training benchmark gates.
