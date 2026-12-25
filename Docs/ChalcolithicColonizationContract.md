# Chalcolithic Urban Fission & Deliberate Colonization — Normative Contract

**Branch:** `features/chalcolithic-urban-fission-colonization` (stacked on `features/chalcolithic-copper-polities` / PR #71)  
**Primary files:** `Assets/_Anthropocene/Simulation/Colonization.cs`, `Fission.cs`, `ContactKnowledge.cs`, `CopperEconomy.cs`, `Immigration.cs`, `SocialRelocation.cs`, `SharedRelocationFood.cs`, `PlanningIndex.cs`, `ObservationContract.cs`, `ActionContract.cs`, `TurnResolver.cs`, `SaveCodec.cs`, `Agents.cs`, `Model.cs`, `PolityEconomy.cs`  
**Verification suite:** `Tools/Headless/ChalcolithicColonizationChecks.cs` (Suite #89, `--chalcolithic-colonization-only`, `197` assertions)

---

## 1. Opt-In Isolation & Backward Compatibility

- **Master gate:** `[OptionalField] public bool ColonizationEnabled = false;` on `ChalcolithicSettings` (`Assets/_Anthropocene/Simulation/CopperEconomy.cs`).
- **Default state:** `false` in C# `new ChalcolithicSettings()` and in all legacy serialized saves missing the field (`[OnDeserializing] InitializeSliceDefaults`); `true` in `Assets/_Anthropocene/Resources/ChalcolithicOpeningConfig.json`.
- **Bypass guarantee:** When `Colonization.Enabled(w)` (`cfg?.Chalcolithic != null && cfg.Chalcolithic.Enabled && cfg.Chalcolithic.ColonizationEnabled`) is `false`:
  - `ContactKnowledge.EndTurn` skips corridor reconnaissance.
  - `Fission` preserves exact pre-colonization cohort sizes, radii, and cooldowns.
  - `SettlementObservation.ColonyTargets` is empty (`Array.Empty<ColonySiteTarget>()`).
  - `OrderRules.Validate` rejects `OrderKind.FoundColony`.
  - `TurnResolver.Resolve` skips `Colonization.Resolve`.
  - All 88 pre-existing fixed suites remain untouched and bit-exact.
- **Data layout:** Zero `Tile` struct growth (`365 bytes/tile` preserved). `AgentObservation.SchemaVersion` remains **`32`** (additive optional DTO/observation fields only).
- **Save compatibility:** `[OptionalField] public double ColonyCooldownUntilDays;` on `Camp` (defaults to `0.0`, validated finite and `>= 0` in `SaveCodec.Load` via `Colonization.ValidateLoadedCamp`) and `[OptionalField] public List<ColonyReport> Colonies;` on `TurnRecord`.

---

## 2. Configuration Levers (`ChalcolithicSettings` & `ChalcolithicOpeningConfig.json`)

| Lever | Type | C# Default / JSON | `Validate()` Bound | Meaning |
| --- | --- | ---: | --- | --- |
| `ColonizationEnabled` | `bool` | `false` / `true` | — | Opt-in gate for urban fission extensions, corridor recon, and deliberate colonization |
| `UrbanFissionCohortCap` | `int` | `180` | `[40, 600]` | Maximum daughter cohort for non-distress organic fission from mature settled villages (`Population >= 1200`) |
| `FissionRiverRange` | `int` | `7` | `[0, 16]` | Connected river-corridor search radius for mature-city organic fission |
| `FissionSailingRange` | `int` | `8` | `[0, 16]` | Connected Sailing coastal search radius for mature-city organic fission |
| `ColonyReconRiverRange` | `int` | `8` | `[0, 16]` | Bounded river-bank reconnaissance distance for settled villages (`IsVillage == true`) |
| `ColonyReconSailingRange` | `int` | `10` | `[0, 16]` | Bounded Sailing coastal reconnaissance distance for settled villages (`IsVillage == true`) |
| `ColonyMinFounderPopulation` | `int` | `1100` | `[80, 2000]` | Minimum total and free population required to charter a deliberate colony |
| `ColonyCohortFraction` | `double` | `0.12` | `[0.05, 0.35]` | Target share of free population sent in a deliberate colony charter |
| `ColonyMinCohort` | `int` | `60` | `[20, 200]` | Minimum viable deliberate colony cohort |
| `ColonyMaxCohort` | `int` | `180` | `[ColonyMinCohort, 500]` | Maximum deliberate colony cohort |
| `ColonyOverlandRange` | `int` | `6` | `[3, 14]` | Maximum overland hex distance for non-corridor fertile colony sites |
| `ColonyRiverRange` | `int` | `10` | `[0, 20]` | Maximum connected river-corridor hex distance for colony sites |
| `ColonySailingRange` | `int` | `12` | `[0, 20]` | Maximum connected Sailing coastal hex distance for colony sites |
| `ColonyCopperRange` | `int` | `8` | `[3, 16]` | Maximum hex distance for known copper-deposit colony sites (also allows river/Sailing range up to `max(ColonyCopperRange, ColonyRiverRange, ColonySailingRange)`) |
| `ColonyCooldownYears` | `double` | `160.0` | `[0, 200.0]` | Founder physical-day cooldown (`ColonyCooldownYears * cfg.DaysPerYear`) between deliberate colony charters (`SmoothCalendar`, `O(1)` in `dt`) |
| `ColonyMaxProjectedOverextension` | `double` | `1.05` | `[0.75, 1.50]` | Maximum projected Steward bandwidth ratio (`load / capacity`) permitted for `AutonomousClient` charters |
| `ColonyStarterHousingMaterialPerCapita` | `double` | `0.15` | `[0, 1.0]` | Target starter `HousingMaterial` per colonist transferred from founder stock (capped at `25%` of founder's remaining stock) |
| `ColonyStarterWoodPerCapita` | `double` | `0.20` | `[0, 1.0]` | Target starter `Wood` per colonist transferred from founder stock (capped at `20%` of founder's remaining stock) |

---

## 3. Organic Mature-City Fission (`Fission.cs` & `Agents.cs`)

- **Mature-city gating:** When `Colonization.Enabled(w) && camp.IsVillage && camp.Population >= 1200`:
  - `urbanCap = cfg.Chalcolithic.UrbanFissionCohortCap` (`180`) is prioritized ahead of the un-capped proportional policy cohort in `Fission.DistressSizes` for non-distress urban splits (distress and `urbanCap == 0` behavior remain unchanged).
  - `useCorridorFission` expands candidate destinations beyond `FissionRadius` along connected river corridors (`FissionRiverRange = 7`, capped by `CopperEconomy.MaxRiverEdgesVisited`) and, when Sailing is enabled, connected coastal shallows (`FissionSailingRange = 8`, capped by `CopperEconomy.MaxCoastalVisit`).
- **Settled urban maturity cooldown:** In `Fission.Found`, when `Colonization.Enabled(w) && parent.IsVillage`, both `parent.FissionEligibleTurn` and `camp.FissionEligibleTurn` are raised to at least `w.Turn + 1 + Math.Max(8, w.Config.FissionDaughterCooldownTurns)` (9 turns = 180 yr at `dt = 20 yr`), preventing cascade splits of mature cities and freshly split daughters.
- **Political independence & kinship:** Organic fission daughters start politically independent (`OverlordCamp == -1`, `Confederacy == null`) and inherit kinship affinity via `Kinship.PolicyAffinity(parent.FissionPolicy)`.
- **AI `FissionPolicy` steering (`Agents.cs`):** Settled villages with `Population >= 1200` emit `OrderKind.FissionPolicy` steering toward `Encourage` when `(CrowdingMortalityRate >= 0.060 || (CivicStratification <= -0.25 && Population >= 1600)) && threatScore < 0.55`, `Discourage` when `CivicStratification >= 0.30 && CrowdingMortalityRate < 0.035`, and `Neutral` otherwise.

---

## 4. Bounded Corridor Reconnaissance (`ContactKnowledge.cs`)

- In `ContactKnowledge.EndTurn`, when `Colonization.Enabled(w)` and `corridors != null`, settled villages (`c.IsVillage == true`) add connected land tiles along:
  - River basins (`corridors.HasRiver(c.Tile)`) within `ColonyReconRiverRange = 8` (`CopperEconomy.MaxRiverEdgesVisited` bound).
  - Coastal shallows (`FishingEconomy.SailingEnabled(w, c) && corridors.IsCoastalShallows(c.Tile)`) within `ColonyReconSailingRange = 10` (`CopperEconomy.MaxCoastalVisit` bound).
- Mobile non-village camps (`!c.IsVillage`) receive zero corridor reconnaissance.
- Off-corridor interior land tiles beyond normal vision/hinterland remain strictly unexplored (fog of war preserved).

---

## 5. Unified RL / Player-0 / AI Action & Observation Contract

- **`OrderKind.FoundColony` (`Model.cs`, `ActionContract.cs`):**
  - `Order.Entity`: founder camp ID (must be an independent camp, `OverlordCamp < 0`).
  - `Order.Target`: destination tile ID (must match a pre-validated entry in `settlement.ColonyTargets`).
  - `Order.Population`: `(int)ColonyCharter` (`0 = AutonomousClient`, `1 = IntegratedCore`).
  - `Order.Destination`: **must ALWAYS be `-1`** (enforced in both `OrderRules.Validate` and `LegalActions.Build`).
- **Pre-validated candidate list (`ColonySiteTarget[]`):**
  - At most **`4`** (`Colonization.MaxSitesPerFounder = 4`) unique explored/visible habitable tiles per eligible founder, one best representative per bucket: `Copper`, `River`, `Coastal`, `Fertile`, sorted canonically by `Tile`.
  - Exposes `Tile`, `AllowedCharterMask` (bit 0 `AutonomousClient`, bit 1 `IntegratedCore`), `HexDistance`, `Kind` (`ColonySiteKind`), `Quality`, `EffectiveDistance`, `RiverCorridor`, `SailingCorridor`, `CopperBand`.
  - Computed lazily and cached per turn on `PlanningIndex.ColonyTargetsFor(Camp)` (`ConcurrentDictionary`), eliminating duplicate work between `AgentObservationBuilder.Build` and `BuildForValidation`.
- **Observation & DTO parity (`ObservationContract.cs`, `PlanningIndex.cs`):**
  - `AgentObservation.SchemaVersion` remains **`32`**.
  - Additive fields: `ColonizationEnabled` on `AgentObservation`/`ObservationDto`; `ColonyTargets` and `ColonyCooldownUntilDays` on `SettlementObservation`/`ObservedSettlementDto`.
  - `BuildForValidation` preserves empty `KnownSettlements` and achieves `100%` action-validation parity with `Build` / `LegalActions.Build`.
- **AI heuristic (`Agents.cs` `TryBuildColonyOrder`):**
  - Launches only when independent, `IsVillage`, `Nutrition >= 0.95`, `DeficitTurns == 0`, off cooldown, and `ColonyTargets.Length > 0`.
  - Scores `0.55 * ct.Quality + copperTerm + corridorTerm + crowdingTerm + scaleTerm + coreBonus - 0.025 * ct.EffectiveDistance - overextPenalty - threatPenalty - peerPenalty` (`scaleTerm` from `1100`, `peerPenalty = 0.12 * max(0, existingPeers - 1)`, `coreBonus = 0.10` when civic-gated & outside a league & `integratedCount < 3`, launch threshold `0.75`).
  - Chooses `IntegratedCore` when legal and `(!canAuto || p >= 0.05 || (ConfederacyId == 0 && OverextensionRatio < 0.65 && integratedCount < 4))`, else `AutonomousClient`.

---

## 6. Resolution, Conservation & Charters (`Colonization.cs`, `TurnResolver.cs`)

### Execution Order
`TurnResolver.Resolve` collects `OrderKind.FoundColony` orders and invokes `Colonization.Resolve` immediately **after `Immigration.Resolve`** and **before `Fission.Resolve`**, passing `mobile` so both founder and newly founded colony sit out same-turn organic fission. If at least one colony is founded, `socialForecasts` is rebuilt before `Fission.Resolve` so fission never reads a stale cache. `TurnResolver.Invariants` validates `Colonization.Validate(w)` (finite nonnegative `ColonyCooldownUntilDays`).

### Simultaneous Contention Determinism
All valid pending expeditions are sorted canonically by:
1. Ascending `EffectiveDistance` (closest expedition wins).
2. Descending `Colonists`.
3. Ascending keyed hash `Numbers.Hash(w.Seed, ColonyContentionStream, founder.Id ^ tile, w.Turn)`.
4. Ascending `Founder.Id`.

Later expeditions targeting any tile within `MinimumCampSpacing` of an already committed colony tile are deferred and logged. Dead camp tiles remain marked blocked in `BuildSpacingBlockedGrid` so rival camp overlap invariants can never fail.

### Zero-Mana Physical Conservation
For each committed colony (`colonists` out of `before`, fraction `f = colonists / before`):
- **Headcount:** exact integer transfer (`founder.Population = before - colonists`, `colony.Population = colonists`). `Captives` on founder are reconciled via `WarfareEconomy.ReconcileCaptiveCasualties`.
- **Food & all `CampInventory` doubles:** exact proportional transfer (`f`) across `PlantFood`, `AnimalFood`, `AquaticFood`, every `double` field in `Fission.InventoryFields`, `GrowthRemainder`, and `DeathRemainder`.
- **Real starter construction stock (zero mana):** tops up `colony.Inventory.HousingMaterial` toward `colonists * 0.15` (capped at `25%` of remaining founder `HousingMaterial`) and `colony.Inventory.Wood` toward `colonists * 0.20` (capped at `20%` of remaining founder `Wood`) strictly deducted from founder stock.
- **Workforce (`SplitColonyWorkforce`):** exact largest-remainder split preserving `Steward` and `Retinue` on the founder (`FreeOnly <= FreePopulation`). Departing `Farmer`s are drawn proportionally and arrive as unassigned `Gatherer`s on the uncultivated colony tile (matching `Fission.SplitWorkforce`).
- **Herds:** whole-animal domestic transfer (`(int)((long)herd.Animals * colonists / before)`, plus 1 animal minimum for textile-need husbandry when `Animals >= 2`), splitting fractional remainders and counters identically with zero animals created or lost.
- **Colony initial state:** `IsVillage = true`, `StationaryTurns = Math.Max(1, founder.StationaryTurns)`, `CivicCapital = 0`, `SanitationCapital = 0`, `KinAffinity = 1.0`, copied `MaterialKnowledge`, `Ownership.Bind`, and `ContactKnowledge.RecordKin`.
- **Physical-day & maturity pacing:**
  - `founder.ColonyCooldownUntilDays = w.Days + ch.ColonyCooldownYears * cfg.DaysPerYear` (`160.0` yr — `O(1)` in `dt`, invariant under `SmoothCalendar` subdivision).
  - `founder.FissionEligibleTurn = Math.Max(founder.FissionEligibleTurn, w.Turn + 1 + Math.Max(4, cfg.FissionDaughterCooldownTurns))` (5 turns = 100 yr).
  - `colony.FissionEligibleTurn = w.Turn + 1 + Math.Max(7, cfg.FissionDaughterCooldownTurns)` (8 turns = 160 yr).

### Charter Legality & Political Outcomes
Evaluated both during observation generation (`EvaluateSiteCharters`) and live post-immigration resolution (`Resolve`):
- **`IntegratedCore`:** Requires `GovernanceEnabled`, `CanDirectAnnexCivicGate`, `subCount < MaxTributariesPerOverlord`, `dEff <= AnnexMaxEffectiveDistance`, and projected Steward load `<= AnnexMaxProjectedOverextension`. Creates a `DirectAnnexed` pact (`DirectlyIntegrated = true`, `Loyalty = 0.88`, `TributeTierModest`).
- **`AutonomousClient`:**
  - If founder is in a `Confederacy` with `Members.Count < MaxConfederacyMembers`, `Distance(anchorTile, tile) <= ConfederacyMaxSpan`, and projected load `<= ColonyMaxProjectedOverextension`: joins the colony into `myLeague.Members` (`ConfederacyMember`).
  - Otherwise (non-league founder, full league, or outside span): falls back cleanly to a `PatronClient` pact (`Loyalty = 0.85`, `TributeTierModest`) when `subCount < MaxTributariesPerOverlord`, within `WealthTributeRange` (and land-reachable via `HasLandPathWithin` when overland), and projected load `<= ColonyMaxProjectedOverextension`.
  - If `PolitiesEnabled == false`, colony starts `Independent`.
- **Corridor-safe `TributeForm`:** `StapleFood` iff `hexDist <= PolityEconomy.StapleTributeRange(cfg, p.RiverCorridor, p.SailingCorridor)`, else `PortableWealth`.

---

## 7. Scaling Bounds & Performance

- **Temporal scaling:** `O(1)` in `dt` (`SmoothCalendar` physical-day cooldown; no sub-turn stepping).
- **Spatial locality:** Single `CollectLandReachable` BFS per founder only when overland candidates survive upper-bound pruning (`dEff >= hexDist`); `O(1)` river/Sailing `dEff` fast-path; bounded `MaxRiverEdgesVisited` / `MaxCoastalVisit` traversals; lazy `SpacingBlockedTiles()` and `ColonyTargetsFor(Camp)` caching on `PlanningIndex`.
- **Zero-hotspot overhead:** Absent from the Top 15 scalar `PhaseProfile` entries at `3,000` camps (`Tier 2A` scaling ratio `1.136× <= 1.25×`); Tier 3 RL median step latency `1.621 ms/agent` (`< 2.0 ms/agent`) with `23,082 / 23,082` (`100%`) parity.

---

## 8. Verification Suite #89 (`ChalcolithicColonizationChecks.cs`)

1. `LegacyBypassAndSaveCompatibility` — deterministic bypass when `ColonizationEnabled == false`, empty `ColonyTargets`, rejected `FoundColony`, legacy JSON & `SaveCodec` defaults.
2. `ConfigValidationAndDtoRoundtrip` — `ChalcolithicOpeningConfig.json` validation, exact Pass 4 defaults (`ColonyMinFounderPopulation == 1100`, `ColonyCooldownYears == 160.0`), invalid lever rejection, `SchemaVersion == 32` DTO roundtrip.
3. `BoundedCorridorReconAndFogSafety` — river (`<= 8`) and Sailing (`<= 10`) recon strictly beyond `HinterlandRadius`, interior fog preserved, mobile camps excluded.
4. `UrbanOrganicFissionCohortAndCorridorReach` — mature city (`1200` pop) caps cohort at `180`, reaches river corridor beyond `FissionRadius`, daughter starts independent with high `KinAffinity`, exact headcount conservation.
5. `DeliberateFoundColonyExactConservation` — exact conservation of people, whole-animal herds, food, copper, `HousingMaterial`, `Wood`, `Cloth`, `Pots`, starter kit deduction, `Steward`/`Retinue` retention, `Farmer -> Gatherer` conversion, `CivicCapital == SanitationCapital == 0`, `KinAffinity == 1.0`, `RecordKin`, fission exclusion.
6. `ChartersAndGateRejection` — `PatronClient` (`0.85`, `PortableWealth` beyond `StapleTributeOverlandRange`), `ConfederacyMember`, full-league fallback to `PatronClient`, `DirectAnnexed` (`0.88`, `StapleFood`), civic & distance gate rejections.
7. `SimultaneousContentionAndSmoothCalendarCooldown` — closest `EffectiveDistance` wins regardless of order list ordering; `160 yr` cooldown invariant across `7×20`, `14×10`, and `28×5` turns (`140 yr` active, `160 yr` expired).
8. `UnifiedAgencyParitySaveAndParallelDeterminism` — `Build`/`BuildForValidation` parity, `Destination != -1` rejection, `ColonyTargets <= 4`, `LegalActions` emits `FoundColony` for Player 0, `PhaseExecution(1)` vs `PhaseExecution(4, 64)` `BIT_EXACT`, exact `SaveCodec` roundtrip.
9. `CivicSpectrumPolityBalanceChecks` — friendly `Confederacy` allies excluded from `M_env` threat/temptation and `ComputeThreatScore` so peaceful trading villages steer `MartialFocus.Conciliatory`; `DirectAnnexed` proto-capital hierarchy stratification push exceeds peer `Confederacy` anchor (`> +0.25` `P_env`, `> +0.15` realized `P`); `PolitiesEnabled == false` isolates `M_env` and `P_env` completely from any polity graph state.

---

## 9. Civic-Polity Spectrum Coupling (`PolitiesEnabled`-Gated)

To prevent artificial egalitarian compression of proto-capitals and peacetime martial drift across allied villages, all three hooks are gated strictly on `PolityEconomy.Enabled(world)` (`o.PolitiesEnabled`), keeping pre-Polity suites (`#1–#86`) bit-exact:

- **Polity hierarchy stratification push (`CivicGovernance.cs` `CivicLocalIndex`):** One `O(P)` pass over `world.Polities.Pacts` accumulates per-overlord weight (`DirectAnnexed`/`DirectlyIntegrated`: `+0.22`, `CoercedVassal`: `+0.16`, `HegemonicClient`: `+0.12`, `PatronClient`: `+0.06`, active `SubordinateDirective`: `+0.06`), saturating via `0.58 * (-expm1(-score / 0.50))` and assigning `+0.10` district spillover to non-overlord direct subordinates (`0.0` for peer `Confederacy` members). Combined with `WarfareEconomy.StratificationPush` and clamped to `[0, 0.95]` before scaling negative `pEnv`.
- **Friendly-polity threat exclusion & lowland peace norm (`WarfareEconomy.cs` `WarfareLocalIndex`):** One `O(P + L)` index excludes same-`Confederacy`, overlord, subordinate, and sibling-subordinate contacts from `predSum` and `targetTemptation`; softens non-predatory stronger neighbors (`k.PredatorBand == 0`) from `0.25` to `0.10`; damps settled lowland village livestock push (`0.70 -> 0.35`, preserving `0.70` for mobile/upland pastoralists); and adds a bounded commercial peace norm (`polityPeacePull = 0.14 * peace * min(1, tradeAct / 0.22)`) for peaceful `Confederacy`/`PatronClient`/`DirectAnnexed` members with `raidExp < 0.05` and `PredatorReputation < 0.15`.
- **Owner-local AI threat & `MartialFocus` steering (`Agents.cs`):** `ComputeThreatScore` mirrors the same friendly-polity exclusion using only owner-local observation fields (`OverlordCamp`, `ConfederacyMembers`, `Subordinates`, keeping `CoercedVassal` with `LoyaltyBand <= 1` visible as a threat) and `0.10` non-predatory stronger weight; `DesiredMartialFocus` allows peaceful trade hubs (`>= 1` trade with `raidExp < 0.05`, `PredatorReputation < 0.15`, `threatScore < 0.22`) to steer `Conciliatory` with hysteresis and lowers `Martial` escalation threshold to `threatScore >= 0.55`.

---

## 10. Chalcolithic Immigration Cultural Dilution, Pop-Growth Scaling & Performance (`ImmigrationScalingEnabled`)

### Opt-In Settings (`ChalcolithicSettings` & `ChalcolithicOpeningConfig.json`)
All six numeric levers are validated unconditionally in `ChalcolithicSettings.Validate` (regardless of `GovernanceEnabled`). Legacy saves and `new ChalcolithicSettings()` default `ImmigrationScalingEnabled = false`.

| Lever | Type | C# Default / JSON | `Validate()` Bound | Meaning |
| --- | --- | ---: | --- | --- |
| `ImmigrationScalingEnabled` | `bool` | `false` / `true` | — | Opt-in gate for cultural dilution, sizing/fission fixes, civic credit, and corridors |
| `ImmigrationCulturalDilutionWeight` | `double` | `1.0` | `[0, 1.0]` | Weight `α` in simultaneous mass-weighted blending of `P` and `M` (`C` unchanged) |
| `ImmigrationRiverRangeBonus` | `int` | `4` | `[0, 12]` | Extra hex range along same-basin river corridors (`4 + 4 = 8`) |
| `ImmigrationSailingRangeBonus` | `int` | `6` | `[0, 14]` | Extra hex range along shared-sea Sailing corridors (`4 + 6 = 10`) |
| `ImmigrationPolityRangeBonus` | `int` | `4` | `[0, 12]` | Extra hex range between same-Confederacy or voluntary patron/client partners (`4 + 4 = 8`) |
| `ImmigrationCorridorDistanceMultiplier` | `double` | `0.50` | `(0, 1.0]` | Private distance cost multiplier for river/Sailing immigration corridors |
| `ImmigrationFissionBlockMinShare` | `double` | `0.08` | `[0, 0.25]` | Minimum source emigration share or destination arrival share required to exclude a camp from same-turn `Fission.Resolve` |

### Normative Behavior (when `Immigration.ChalcolithicScalingEnabled(cfg)` is true)
- **Canonical simultaneous cultural dilution (`Immigration.Resolve`):** Captures frozen pre-commit `P` (`CivicStratification`) and `M` (`CivicMartialEthos`) for all camps, accumulates incoming cultural mass across all simultaneous accepted arrivals per destination, and blends `x' = x_0 + wBlend * (meanSrcX - x_0)` where `wBlend = (α * sumM) / (stayPop + α * sumM)` (order-invariant, multi-hop chains read frozen pre-commit source ethos, `CivicComplexity` `C` untouched because `CivicCoverage` already dilutes physically with headcount). Records optional `SourceStratification`, `SourceMartialEthos`, `DestinationStratificationBefore`/`After`, `DestinationMartialEthosBefore`/`After`, `RiverCorridor`, and `SailingCorridor` fields on `MigrationReport`.
- **Sizing collapse fix & fission exclusion threshold (`Immigration.Evaluate` / `Resolve`):** Adds `1%` (`0.01`) to candidate fractions; when `preferred <= 0` (`maxGroup` fell below deadband), selects the largest accepted ramp-consistent size (`size <= max(minGroup, Size(u))`) rather than collapsing to maximum `MoverUtilityChange` (`m = 4`); ranks destinations by ramp-effective utility `u * min(1, chosenSize / max(1, 0.025 * pop))`. Rejected intents and flows strictly below `ImmigrationFissionBlockMinShare` (`8%` of source residents or post-departure destination stayers) do not exclude camps from same-turn `Fission.Resolve`. When migrations commit, `TurnResolver.Resolve` rebuilds `socialForecasts` before `Fission.Resolve`.
- **Attainable civic/sanitation construction forecast credit (`SocialRelocation.cs`):** In `Forecast` (skipped when `CrowdingMitigationOverride`/`DiseaseMitigationOverride` are active or on new sites), credits remaining builder labor, `CorveeBuilderYears`, `HousingMaterial`, and unused raw `Wood`/`Clay` toward `CivicCapital` and `SanitationCapital` maintenance/construction plus nutrition-gated spare-surplus `Steward` projection, preventing artificial `+4%` crowding/disease shock spikes on well-provisioned cities. `UtilityUpperBound` bounds coverage monotonically in `[covLo, 1.0]` and `[0, SanitationWaterRatio]` (NaN-guarded to match `CivicGovernance.SanitationCoverage`).
- **Corridor reach (`Immigration.Evaluate`):** Extends candidate discovery across remembered contacts, same-society settlements, and voluntary/confederacy polity partners up to `EffectiveMaxDistance(cfg, river, sailing, samePolity)`, applying `ImmigrationCorridorDistanceMultiplier` (`0.50×`) on river/Sailing corridors.

### Universal Bit-Exact Performance Optimizations (Always Active)
- **`SharedRelocationFood` overlap gating & tile receipt cache:** `Immigration.Decide` skips pair-coupled baseline/source recomputation when `distance > Math.Max(cfg.GatherRadius, 1) + cfg.GatherRadius` (disjoint gathering footprints); `SharedRelocationFood` caches exact tile receipts keyed by `TileClaimKey` (`<= 2` own claims, no counterpart/additional camp), cleared on `Add`.
- **`SocialRelocationForecastCache`:** Caches `FixedHousingNow`/`FixedHousingEnd`, summed `SourceStone`/`SourceClay`/`SourceWood`, and cloth/animal-fabric/housing/light-housing recipe references on `Capacity`; scalarizes `RealizableMaterials` with proportional slack `Math.Max(1e-9, raw * 1e-9)` to skip redundant Pass-2 `MaterialEconomy.Forecast`; tightens `UtilityUpperBound` soundly using O(1) cloth/housing production bounds (including `CorveeBuilderYears` Craftsperson fallback when lacking `Construction`). Verified across all 89 suites with `--bound-audit` (`0` violations).
- **Suite #89 Test #10 (`ImmigrationCulturalDilutionAndScalingChecks`):** Covers opt-in isolation & `GovernanceEnabled=false` validation, multi-source simultaneous dilution & multi-hop frozen ethos, `m = 4` sizing-collapse fix (`OFF = 4` vs `ON = 25`), `< 8%` / rejected-intent / `>= 8%` fission-exclusion rules, 4,000-pop civic credit + `AuditBounds`, river/Sailing/polity corridors, `PhaseExecution(1)` vs `PhaseExecution(4, 64)` bit-exactness, and `SaveCodec` roundtrip.

