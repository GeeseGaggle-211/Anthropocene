# Hunter scouting, prospecting, and expeditions (#11)

## Authority, rollout gate and temporal abstraction

Stacked on PR #64 ([LivestockTraction.md](LivestockTraction.md), observation schema 31),
Issue #11 broadens existing `Hunter` groups and Neolithic settlement planning into a
dual-mode exploration and distant-resource extraction system rather than introducing
separate Scout or Prospector unit classes.

- **Opt-in rollout gate:** Nullable `SimulationConfig.Expeditions` (`ExpeditionSettings`).
  Absent (`null`) in `Assets/_Anthropocene/Resources/OpeningConfig.json` and older saves,
  preserving bit-identical PR #64 behavior. Enabled in
  `CivicGovernanceOpeningConfig.json`, `AnnualLandFoodOpeningConfig.json`, and via CLI
  `--expeditions`.
- **Observation schema 32:** Adds owner-only `AgentObservation.ExpeditionsEnabled`,
  `DiscoveredDistantSources` (dated `ObservedBand` and `SurveyedDays` only — never live
  unseen stocks, `BurialDepth.Deep`, or `DeepQuantity`), and `SurveyedTiles`
  (`TileSurveySnapshot[]`); adds owner-only `SettlementObservation.ExpeditionEnabled`,
  `MaxExpeditionCrewPercent`, `ExpeditionPolicy`, legal `ExpeditionSites`,
  `InformationNeeds`, and `ExpeditionReports`; adds owner-only `UnitObservation` scout
  metadata (`ScoutObjective`, `ScoutTargetTile`, `ScoutHomeReturn`, always redacted for
  `ForeignHunters`). Player, Native AI, and RL share the same `OrderRules` and
  `EconomicConstraints`.
- **Dual-mode temporal abstraction:**
  1. **Spatial scouting and prospecting:** Existing `Hunter` entities (`Dispatch` / `Move` /
     `Prospect` / `Reintegrate`) traverse fog of war, expand live vision
     (`ContactKnowledge`, `Fission`, `Trade`, leaving `PastureEconomy`'s live-vision rule
     unchanged), permanently discover accessible materials in `WorldState.MaterialKnowledge`,
     and record dated ecological/site snapshots in `Society.SurveyMemory`. Dispatched
     scouts carry optional `ScoutObjective`, `ScoutTargetTile`, and `ScoutHomeReturn`
     metadata and are never tagged with `EconomicTransitionRecall`.
  2. **Analytical `Perform Expedition`:** Recurring extraction from an already-discovered
     distant Stone, Clay, or Wood source (`distance >= 2`) runs as an analytical
     turn-horizon camp plan over `TurnHorizon.Years` (mirroring PR #63 `PastureEconomy`).
     It allocates a temporary crew from uncommitted camp `Gatherers` (preserving
     `MinimumCamp` and `PhysicalDemography`'s locked prior cohort with zero entity ID
     churn) and executes in `O(1)` time with respect to `dt` under `SmoothCalendar`.

Every endurance, decay, travel, and yield equation uses physical `Years` and `Days`,
never raw turn counts. See [validation and native playthroughs](HunterExpeditionsPlaythroughs.md).

## Engineering Doctrine declaration

| Doctrine criterion | Contract |
| --- | --- |
| **Authoritative state** | Nullable `SimulationConfig.Expeditions`; extended `WorldState.MaterialKnowledge` (`Society`, `Source`, `Tile`, `Material`, `DiscoveredDays`, `SurveyedDays`, `ObservedBand`); sparse `Society.SurveyMemory` (`List<TileSurveySnapshot>`); optional `Hunter` scouting metadata; optional `Camp.ExpeditionPolicy` (`EconomicIntent.Expedition`); transient `PreparedTurn.ExpeditionPlans` / `Camp.ExpeditionRuntime`; persisted `TurnRecord.ExpeditionReports`. |
| **Temporal abstraction** | Spatial `Hunter` entities for fog-of-war discovery; analytical `O(1)`-in-`dt` turn-horizon `Perform Expedition` for recurring distant resource hauling. |
| **Computational scaling** | `InformationNeeds`: `O(camps * requests)`. Prospecting: `O(active_hunters * 7)`. Expedition planning: `O(eligible_camps * bounded_known_sources_in_range)` over `HardMaxRange <= 8` using per-Society `MaterialAccessIndex` lookups. Resolution: `O(active_expeditions)` grouped by `(SourceId, Tile, Material)`. Zero full-map scans, zero `O(population)` loops, zero `O(dt / timestep)` loops. |
| **Mature-game & RL scale** | `SurveyMemory` is hard-capped at `MaxSurveyEntriesPerSociety = 256` (LRU by `SurveyedDays`) and expires after `SurveyMemoryYears = 100` physical years. Only camps with active `ExpeditionPolicy` or unmet needs evaluate distant sources. |
| **RL parity** | Observation Schema 32 exposes identical owner-only fields and legal actions (`OrderKind.Prospect`, `EconomicIntent.Expedition`) to Player, Native AI, and RL; zero hidden-map leakage and zero demographic-law changes. |
| **Rejected architectures** | Separate Scout/Prospector unit classes; hidden automatic distant extraction inside `MaterialEconomy.Gather`; spatial multi-turn cargo hauling as the sole extraction model; exposing live unseen stocks or `BurialDepth.Deep` / `DeepQuantity`; global per-camp map scans. |

## Prospecting, Copper-readiness, knowledge persistence and Pottery endurance

- **Tiered prospecting (`OrderKind.Prospect`):** Legal for any `Hunter` with optional
  `Destination` within `HunterMovement` (same `Enter` and `WaterMovementCost` checks as
  `Move`/`Hunt`/`Fish`), mutually exclusive with `Hunt`/`Fish` on that turn.
  In Close (`ExpeditionEconomy.ResolveProspecting`, canonical `Hunter.Id` order), an
  active `Prospect` order surveys all traversable tiles within `ProspectRadius` (default
  `1`, 7 tiles); passive movement or a Hunter located beyond radius 1 from its source camp
  surveys `hunter.Tile` only (radius `0`).
- **Copper-ready permanent `MaterialKnowledge`:** Prospecting inspects both surface pools
  and all deposit sites on each surveyed tile (`site.Exposure > 0 && site.Burial != BurialDepth.Deep`),
  filtering the full `ResourceCatalog` through `ResourceCatalog.Discoverable(mat, societyTechs)`.
  `DeepQuantity` and `BurialDepth.Deep` sites are never read. Pre-tech minerals such as
  Copper remain invisible until their discovery technology (`CopperWorking`) is unlocked,
  making Issue #11 auto-ready for Issue #10 with zero pre-tech or deep-deposit leakage.
  `MaterialKnowledge` is permanent per Society, refreshed on revisit or extraction, and
  copied to daughter societies at `Fission.Found`.
- **Decaying, LRU-bounded `SurveyMemory`:** Each surveyed tile records a dated
  `TileSurveySnapshot` (`Tile`, `SurveyedDays`, `FreshwaterSource`, `FreshwaterBand`,
  `PastureForageBand`, `WildHerdSpecies`, `WildHerdBand`, `SiteSupportBand` via pure
  `LazyEcology.ProjectEcology` with `AnnualLandFoodEnabled`-aware projection, and
  `HasObservedClaim`). Entries are copied on `Fission.Found`, capped at
  `MaxSurveyEntriesPerSociety = 256` (LRU by `SurveyedDays`), and pruned after
  `SurveyMemoryYears = 100` physical years in `ExpeditionEconomy.PruneSurveyMemory`.
- **Standalone Pottery endurance hook (`Logistics.cs`):** Normalized source-camp Pottery
  coverage is `potteryCoverage = hasPottery ? clamp(Pots / (residents * PotsPerResident), 0, 1) : 0`,
  designed to compose cleanly with `FoodPreservation` and `Sailing` when PR #59 merges.
  Detached Hunter `Supply.Capacity` and `ProvisionDepartures` desired carry scale by
  `endurance = 1 + PotteryCarryBonus * potteryCoverage`, still drawing only real camp food
  above `CampProvisionReserveTurns`. `Supply.CommittedCapacity` preserves loaded jar
  legality when `SmoothCalendar` shrinks subsequent turn durations or home Pots depreciate.

## Analytical `Perform Expedition` and 3-step contention barrier

- **Known-tile ruggedness-weighted routing:** Only discovered `Stone`, `Clay`, or `Wood`
  sources in the Society's own `MaterialKnowledge` at distance `2 <= d <= EffectiveRange`
  are eligible, where
  `EffectiveRange = min(HardMaxRange, BaseExpeditionRange + floor(PotteryRangeBonus * potteryCoverage))`
  (`HardMaxRange = 8`). Shortest paths traverse only known tiles (`Visible U Memory.Explored`)
  across `TraversableLand` and `Watercraft`-permitted `Shallows`, with per-step cost
  `(isShallows ? WaterMovementCost : 1.0) * (1.0 + RuggednessTravelScale * ruggedness)`
  using fog-safe normalized PR #45 `TerrainPlane.FitKnown` ruggedness (`/ 100.0`).
- **Analytical formulas (`O(1)` in `dt`):**
  - `endurance = 1 + PotteryCarryBonus * potteryCoverage`
  - `workFraction = max(0, 1 - (2 * effDist * TravelDaysPerHex) / (TripCycleDays * endurance))`
  - `extractCap = crew * years * workFraction * extractionRate`
  - `haulCap = crew * years * BaseHaulPerWorkerYear * endurance / max(1, effDist)`
  - `lossRate = clamp(LossPerExtraHex * max(0, effDist - 1) / endurance, 0, MaxTransitLoss)`
  - `requestedGross = min(extractCap, haulCap, usefulShortfall / max(1e-6, 1 - lossRate))`
  - `provisionFood = crew * years * ExtraProvisionFoodPerWorkerYear * effDist / endurance`
  - `delivered = realizedGross * (1 - lossRate)`
- **Strict local dominance:** At `d <= 1`, `workFraction = 1`, `lossRate = 0`,
  `provisionFood = 0`, and no haul cap applies, so local extraction strictly dominates
  `Perform Expedition` per worker-year.
- **Real costs and safety guards:**
  - Committed crew (`CommittedCrew`) is deducted from home `Gatherers`, and `AwayCrew`
    shifts crew drinking claims to the expedition target tile's freshwater source.
  - Typed food provisions are escrowed in `ExpeditionEconomy.Open` strictly from post-meal,
    post-`ProtectedClothing` opening surplus (never raiding protected clothing feedstocks).
    After harvest (`GenerationalEconomy.cs`), `ExpeditionEconomy.VerifyFoodMargin` scales
    down or cancels plans and refunds typed escrow if harvest fell short.
  - Optional `ExpeditionHazardRatePerYear` (default `0.0`) wires into
    `PhysicalDemography.AdditionalMortality` as
    `rate * (Crew / LinkedPopulation) * AwayFraction` without modifying demographic laws.
- **3-step material barrier (`GenerationalEconomy.cs`):** When `Expeditions` is disabled
  or zero active `ExpeditionRuntime` plans exist, the single-loop
  `NeolithicProduction.ResolveCampNeolithic` path runs untouched (bit-identical to PR #64).
  When active expeditions exist:
  1. **Step 4a:** All camps (canonical `Camp.Id` order) execute local radius-1
     `MaterialEconomy.Gather` first (local proximity priority).
  2. **Step 4b:** `ExpeditionEconomy.Resolve` groups active claims by
     `(SourceId, Tile, Material)` (canonical order), snapshots opening `DepositBody`
     stock once per body ID, materializes remote Wood ecology if needed, sums requests in
     ascending order for ID-swap invariance, scales competing claims proportionally when
     demand exceeds remaining finite stock, debits `MaterialSourceState`, credits raw
     `delivered` directly to `Camp.Inventory.{Stone,Clay,Wood}` (note `GoodsStorage.cs`
     tracks finished `CraftGood`s only, not raw Stone/Clay/Wood), refunds proportional
     unused typed food (`1 - fillRatio`), refreshes `MaterialKnowledge`, and emits
     canonical `ExpeditionReport`s.
  3. **Step 4c:** All camps run `NeolithicProduction.FinishCampNeolithic` (refreshing
     `HousingMaterialPlan` if Clay or Wood was delivered so same-turn crafting uses
     expedition deliveries immediately, with crafted outputs obeying `GoodsStorage` when
     enabled), `Trade.SettleAfterProduction`, `ResolveNeeds`, and `PhysicalDemography`.

## Elder `InformationNeed` seam, Native AI and presentation surfaces

- **Five ranked `InformationNeed` categories (`DemandControl.cs`):** Computed purely from
  owner state and memory (`MaterialSearch` for Stone/Clay/Wood, `PastureSearch`,
  `WaterSearch`, `SettlementSiteSearch`, `ContactRouteSearch`). Never reads unseen tiles,
  deposits, herds, or foreign state.
- **Native AI bounded frontier scouting (`Agents.cs`):** `HeuristicTribePolicy.Decide`
  dispatches at most 1 bounded scout per camp when `AllowScouting` is enabled, population
  and food margins are safe above `MinimumCamp` and `CampProvisionReserveTurns`, and the
  top actionable need (`MaterialSearch`, `SettlementSiteSearch`, `PastureSearch`, or
  `WaterSearch`) meets `ScoutUrgencyThreshold`. Frontier steering reads only
  `Tiles U RememberedTiles` static geography clues and returns to `Reintegrate` when
  satisfied or at return margin (`ContactRouteSearch` is emitted for player/RL and
  satisfied incidentally along routes).
- **Automatic `Perform Expedition` (`DemandControl.cs`):** Evaluates discovered distant
  sources in `EffectiveRange` only when material bottlenecks block useful crafting/upkeep
  after survival and Protected clothing budgets are satisfied.
- **Hover and Unity UI (`HoverDetails.cs`, `OpeningVillageInspector.cs`, `OpeningGame.cs`,
  `OpeningPlanning.cs`, `OpeningDetails.cs`):**
  - `TileDetails.Describe` and `DescribeRemembered` (gated on `o.ExpeditionsEnabled`)
    surface permanent `DISCOVERED MATERIALS` (dated `ObservedBand` + physical-year age,
    Copper-ready) and dated `SURVEY` snapshots (freshwater, pasture, site support,
    wildlife sighting, observed claim) without exposing live unseen stocks or live headers.
    Owner-only `EXPEDITION` settlement lines and scout tags never leak rival state.
  - `OpeningVillageInspector.cs` adds the `EXPEDITIONS & SCOUTING` section (`Off` /
    `Elder chooses` / `Choose distant source` enforcing `ExpeditionPolicy.Valid`, crew cap
    slider, scouting toggle, Pottery effective range summary, active `InformationNeeds`,
    recent `ExpeditionReports`) plus Column 3 distant-source counts.
  - `OpeningGame.cs` / `OpeningPlanning.cs` / `OpeningDetails.cs` add `PROSPECT [P]` mode
    and 1-click `PROSPECT HERE` buttons, enable remembered-tile hover/inspection, add the
    `JsonUtility` null-guard regex for `"Expeditions"` so `OpeningConfig.json` stays null
    in Unity, and log owner expedition reports in the journal.

## Sweepable provisional constants (`ExpeditionSettings`)

All 18 defaults match identically across `ExpeditionEconomy.cs`,
`CivicGovernanceOpeningConfig.json`, and `AnnualLandFoodOpeningConfig.json` (absent in
`OpeningConfig.json`):

| Parameter | Default | Validation bound | Role / unit |
| --- | ---: | --- | --- |
| `ProspectRadius` | `1` | `0..4` | Active `OrderKind.Prospect` hex radius (`0` = passive tile only) |
| `SurveyMemoryYears` | `100` | `> 0` (finite) | Physical-year expiry for `Society.SurveyMemory` |
| `MaxSurveyEntriesPerSociety` | `256` | `> 0` | Hard per-Society LRU entry cap on `SurveyMemory` |
| `BaseExpeditionRange` | `4` | `2..HardMaxRange` | Base known-path hex range for `Perform Expedition` |
| `PotteryRangeBonus` | `2` | `0..16` | Extra hex range at full Pottery coverage (`floor(bonus * coverage)`) |
| `HardMaxRange` | `8` | `BaseExpeditionRange..16` | Hard BFS routing radius cap |
| `TravelDaysPerHex` | `4` | `> 0` (finite) | One-way transit days per effective hex (`2 * effDist * TravelDaysPerHex` round-trip) |
| `RuggednessTravelScale` | `0.5` | `>= 0` (finite) | Step-cost multiplier on normalized PR #45 `TerrainAnalysis` ruggedness |
| `TripCycleDays` | `91.25` | `> 0` (finite) | Nominal expedition trip cycle (days; 1 legacy season) |
| `BaseHaulPerWorkerYear` | `8.0` | `> 0` (finite) | Annual haul ceiling per crew-year before distance division |
| `LossPerExtraHex` | `0.08` | `0..1` (finite) | Transit material loss per effective hex beyond distance 1 |
| `MaxTransitLoss` | `0.60` | `0..<1` (finite) | Upper clamp on transit material loss fraction |
| `PotteryCarryBonus` | `0.50` | `>= 0` (finite) | Endurance bonus at full Pottery coverage (`endurance = 1 + bonus * coverage`) |
| `PotsPerResident` | `0.10` | `> 0` (finite) | Normalized Pottery coverage denominator (`clamp(Pots / (residents * PotsPerResident), 0, 1)`) |
| `ExtraProvisionFoodPerWorkerYear` | `0.15` | `>= 0` (finite) | Extra escrowed food per crew-year x `effectiveDistance / endurance` |
| `MaxExpeditionCrewFraction` | `0.25` | `(0, 0.5]` (finite) | Maximum camp population share assignable to `Perform Expedition` |
| `ExpeditionHazardRatePerYear` | `0.0` | `[0, 1)` (finite) | Sweepable annual expedition hazard wired into `PhysicalDemography.AdditionalMortality` |
| `ScoutUrgencyThreshold` | `0.25` | `[0, 1]` (finite) | Minimum `InformationNeed.Urgency` for Native AI scout dispatch |

## Active-state scaling and memory bounds

Measured via `Tools/CivicGovernanceSweep` (`--expedition-audit`,
[HunterExpeditionsScale-20261203.json](Experiments/HunterExpeditionsScale-20261203.json))
across 80 (`1,280` tiles), 320 (`5,120` tiles), and 1,280 (`20,480` tiles) settlements at
20- and 100-year horizons (100% expedition completion, exact finite-stock/delivery/loss
conservation, zero pre-tech Copper or `BurialDepth.Deep` leakage):

| Camps | Horizon | Mode | InfoNeeds (ms) | Prospect (ms) | Plan+Open (ms) | Resolve (ms) | Total Alloc (MiB) | Managed Heap (MiB) |
| ---: | ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 80 | 20 yr | target | 2.91 | 27.69 | 154.74 | 0.59 | 5.90 | 1.71 |
| 80 | 20 yr | automatic | 3.09 | 23.62 | 45.59 | 0.38 | 2.43 | 1.73 |
| 80 | 100 yr | target | 2.60 | 29.13 | 85.81 | 0.35 | 5.90 | 1.71 |
| 80 | 100 yr | automatic | 2.67 | 21.91 | 24.92 | 0.34 | 2.43 | 1.73 |
| 320 | 20 yr | target | 15.60 | 75.64 | 230.94 | 1.27 | 24.10 | 5.21 |
| 320 | 20 yr | automatic | 14.51 | 63.39 | 44.25 | 1.20 | 10.12 | 5.29 |
| 320 | 100 yr | target | 14.04 | 62.34 | 240.42 | 1.92 | 24.12 | 5.23 |
| 320 | 100 yr | automatic | 8.20 | 63.19 | 43.06 | 1.79 | 10.12 | 5.31 |
| 1,280 | 20 yr | target | 42.56 | 337.45 | 753.62 | 35.98 | 96.41 | 19.07 |
| 1,280 | 20 yr | automatic | 46.48 | 257.15 | 252.09 | 52.86 | 40.29 | 19.39 |
| 1,280 | 100 yr | target | 18.35 | 226.53 | 542.09 | 3.00 | 96.41 | 19.08 |
| 1,280 | 100 yr | automatic | 27.20 | 168.74 | 159.55 | 2.93 | 40.29 | 19.39 |

- **Duration invariance (`O(1)` in `dt`):** Allocations are bit-identical between 20-year
  and 100-year turns in `automatic` mode (`2.43` / `10.12` / `40.29` MiB) and within
  `<= 0.09%` (exact 320-camp spread `0.0835%`) in `target` mode (`5.90` / `24.10–24.12` / `96.41` MiB), with no yearly loop.
- **Hard LRU & physical-year memory bound (`lruCapCheck`):** Pushing `320` surveyed tiles
  into one Society caps `SurveyMemory.Count` at exactly `256` (`MaxSurveyEntriesPerSociety`);
  advancing `101` physical years and running `PruneSurveyMemory` drops `SurveyMemory.Count`
  to `0`.
