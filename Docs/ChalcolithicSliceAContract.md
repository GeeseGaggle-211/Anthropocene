# Anthropocene — Chalcolithic Slice A Technical Contract
**Copper Economy, Metallurgy Chain, Targeted Tool Productivity & Trade Reach**

**Status:** Normative technical contract for Slice A implementation (branch `features/chalcolithic-copper-polities`, repo baseline `54e0e0d` + `ad48988`).
**Conceptual parent:** [ChalcolithicConceptualPlan.md](ChalcolithicConceptualPlan.md) (§2 and §3).
**Scope:** Opt-in `SimulationConfig.Chalcolithic`, `CopperWorking` discovery & diffusion, fixed `SmelterSite` capital, conserved `CopperOre -> CopperIngots -> CopperTools` metallurgy with output-based wear & high-recovery recasting, targeted `CopperTools` productivity (retiring legacy farming/herding stubs), Player 0 trade parity, river/Sailing corridor reach, bounded multi-hop intermediary hub arbitrage, distant copper expeditions, mining-outpost fission signaling, and `DemandControl` / native AI integration.
**Language constraint:** `Tools/Headless/Anthropocene.Headless.csproj` targets `net8.0` with `<LangVersion>9</LangVersion>` and `<EnableDefaultCompileItems>false</EnableDefaultCompileItems>`. All simulation code under `Assets/_Anthropocene/Simulation/*.cs` (auto-globbed by `.csproj:11`) and test code under `Tools/Headless/` MUST use valid C# 9 syntax (block-scoped namespaces, no collection expressions, no primary constructors).

---

## 1. Engineering Doctrine Compliance Header

| Doctrine Dimension | Slice A Commitment |
| --- | --- |
| **Authoritative State** | 1. `SimulationConfig.Chalcolithic` (`[OptionalField]`, nullable `ChalcolithicSettings`, default `null`).<br>2. `CampInventory.CopperOre` and `CampInventory.CopperIngots` (`[OptionalField] double`, default `0`) alongside existing `CampInventory.CopperTools` (`Model.cs:458`).<br>3. `WorldState.Smelters` (`[OptionalField] Dictionary<int, SmelterSite>`, keyed by tile, mirroring `WorldState.Kilns` at `Model.cs:954`). **NEVER on `CampInventory`.**<br>4. `Society.CraftExperience` (existing `[OptionalField] Dictionary<string, double>` at `Societies.cs:47`) using keys `NeolithicTech.CopperWorking` (`"CopperWorking"`, pre-unlock) and `CopperEconomy.MasteryKey` (`"CopperMastery"`, post-unlock arsenical-copper hardening).<br>5. `ProductionReceipt.CopperOre`, `CopperIngots`, `CopperIngotsRecovered` (`[OptionalField] double`) alongside existing `CopperToolsConsumed` (`NeolithicProduction.cs:72`). |
| **Transient (Non-Authoritative) State** | `Camp.SmelterServiceUsed` (`[NonSerialized] double`, mirrors `Camp.KilnServiceUsed` at `Model.cs:556`); `WorldState.TradeCorridors` (`[NonSerialized] TradeCorridorIndex`, immutable river-basin and sea-component index rebuilt lazily from `WorldState.Rivers`/`Tiles`); `ProductionOrder.SmelterConstruction` and `ProductionOrder.ExportCopperOreTarget`. Never saved or fingerprinted. |
| **Temporal Abstraction (`SmoothCalendar` Safety)** | **Strictly `O(1)` in turn duration `dt`.** Fixed smelter decay and horizon service use closed-form exponential integrals (`Capacity * exp(-k*dt)` and `Capacity * (1 - exp(-k*dt)) / k`, identical to `KilnEconomy.cs:29-39`). `CopperTools` wear is strictly **output-based** (`units / OutputsPerCopperTool`), independent of `TurnDays` or `BaseDays`. Contact diffusion scales linearly with physical `horizonYears`. Survey memory expiry uses existing physical-year `SurveyMemoryYears`. Zero sub-turn ticks or `O(dt/timestep)` loops. |
| **Computational Scaling (Current, 3,000+ Camps, RL)** | Let $C$ = live camps, $K \le 5$ = max trade requisitions per camp, $W = 4$ = trade list width, $H = 2$ = `RelayMaxHops`, $S_{\text{known}}$ = society known copper entries (typically $\le 16$).<br>- `MaterialAccessIndex` copper totals: $O(\text{bodies} \times \text{components})$ once per world load/generation.<br>- `TradeCorridorIndex`: $O(\text{Rivers} + \text{WaterTiles})$ once lazily per world (zero per-turn rebuild).<br>- Local copper extraction, smelting, tool wear/recasting, DemandControl bundles: $O(1)$ per active camp.<br>- River/Sailing trade range & transport multiplier: $O(1)$ lookup per remembered contact.<br>- Corridor contact sightings (`ContactKnowledge.EndTurn`): $O(R_{\text{river}})$ edge walk ($\le 20$ edges) per river camp; bounded coastal BFS capped at `MaxCoastalVisit = 96` tiles per Sailing camp.<br>- Multi-hop hub arbitrage (`Trade.PlanOrdinary`): $O(C \cdot K \cdot H)$ — strictly linear in $C$ (~0.05 ms at 3,000 camps).<br>- Mining-outpost fission signal: $O(|S_{\text{known}}|)$ per screened camp; zero global scans.<br>**Zero $O(C^2)$ scans. Zero global market clearing.** |
| **RL & Observation Safety** | Zero new `OrderKind`s, zero new `WorkforceRoles`, **`AgentObservation.SchemaVersion` stays `32`** (additive fields on `SettlementObservation` / `ObservedSettlementDto`, mirroring `KilnCapacity` at `ObservationContract.cs:52` so all 10 existing schema-32 test suites remain untouched). Player 0, Native AI, and RL share one unified trade and observation boundary; hub arbitrage reads only public partner offer/demand flags (`OffersIngots`, `DemandsIngots`), never private foreign stocks or curves. |
| **Rejected Architectures** | 1. Storing smelter capital on `CampInventory` (would duplicate/split fixed masonry on fission or move with nomadic camps).<br>2. Adding a separate `MaterialId.Arsenic` geological mineral (deferred; arsenical-copper hardening is modeled cleanly via metallurgical mastery).<br>3. Wiring `CopperFarmToolsSupportedIntensity` or `CopperHerdingAnimalsPerHerder` into `CultivationEconomy`/`HerdingTooling` (historically false; retired).<br>4. Global all-pairs market clearing or shortest-path trade graphs ($O(C^2)$ / $O(C^3)$ blowup at 3,000+ camps).<br>5. Retaining zero-wear worker-time `CopperTools` coverage under Chalcolithic (violates conservation and recasting economics).<br>6. Bumping `AgentObservation.SchemaVersion` past `32` for purely additive settlement telemetry in Slice A. |
| **Validation Strategy** | 1. Legacy opt-in bit-exactness across all 84 existing fixed suites (`Chalcolithic == null` and `Enabled == false`).<br>2. Dedicated deterministic suite `Tools/Headless/ChalcolithicSliceAChecks.cs` (`--chalcolithic-a-only`, registered as fixed suite #85) covering conservation ($\le 10^{-9}$), `SmoothCalendar` `dt`-invariance, unlock/diffusion, arid wood pressure, targeted productivity + zero farm/herd inflation, Player 0 trade, river/Sailing reach, 2-hop/3-hop hub arbitrage cycle-freedom, distant copper expeditions, mining-outpost fission, SaveCodec roundtrip, and determinism.<br>3. Multi-seed Continents + Archipelagos native heuristic sweep on `ChalcolithicOpeningConfig.json` + 3,000-camp scaling check (`< 10%` turn-time overhead). |

---

## 2. Opt-In Compatibility, `ChalcolithicSettings` & Opening Profile

### 2.1 `SimulationConfig.Chalcolithic` Gate
- **File:** `Assets/_Anthropocene/Simulation/Model.cs`
  - Add at line 39 (adjacent to `Preservation`):
    ```csharp
    [System.Runtime.Serialization.OptionalField] public ChalcolithicSettings Chalcolithic;
    ```
  - Default is `null`.
  - In `SimulationConfig.InitializeNeolithic` (`[OnDeserializing]`, `Model.cs:49-56`), explicitly add:
    ```csharp
    Chalcolithic = null;
    ```
  - In `SimulationConfig.Validate()` (`Model.cs:330`), add:
    ```csharp
    Chalcolithic?.Validate(this);
    ```
- **Helper gate** (in new file `Assets/_Anthropocene/Simulation/CopperEconomy.cs`):
  - `CopperEconomy.Enabled(SimulationConfig cfg) => cfg?.Chalcolithic != null && cfg.Chalcolithic.Enabled;`
  - `CopperEconomy.Enabled(WorldState w) => w != null && Enabled(w.Config);`
  - `CopperEconomy.Enabled(WorldState w, Camp c) => Enabled(w) && c != null && c.People != null && c.People.HasTech(NeolithicTech.CopperWorking);`
  - `CopperEconomy.PlayerZeroTradeEnabled(SimulationConfig cfg) => Enabled(cfg) && cfg.Chalcolithic.PlayerZeroTradeEnabled;`
- **Bit-exact legacy rule:** Whenever `!CopperEconomy.Enabled(config)`, every Slice A branch is bypassed: `NeolithicProduction.Recipes`, `MaterialEconomy.Materials`/`ActiveMaterials`, `ToolCoverageBudget`, `SpecialistProductivity`, `FishingEconomy`, `CultivationEconomy`, `ExpeditionEconomy`, `Trade`, `ContactKnowledge`, `Fission`, `DemandControl`, `Agents`, and `TurnResolver` execute their exact pre-Slice-A code paths. All 84 existing fixed suites (277,215 assertions) MUST remain green without modifying any existing test expectations.

### 2.2 `ChalcolithicSettings` Schema & Validation Bounds
Defined in `Assets/_Anthropocene/Simulation/CopperEconomy.cs` (`[Serializable] public sealed class ChalcolithicSettings`):

| Field | Default | Units / Semantics | `Validate()` Bounds |
| --- | --- | --- | --- |
| `Enabled` | `false` | Master Slice A opt-in flag (`false` guards against accidental Unity `JsonUtility` instantiation, matching `CivicGovernanceSettings.Enabled` at `CivicGovernance.cs:32`). | bool |
| **Unlock & Diffusion** | | | |
| `DiscoveryThreshold` | `400.0` | Craft/prospecting/diffusion practice points to unlock `CopperWorking`. | `> 0`, finite |
| `DiscoveryCraftWeight` | `1.0` | Multiplier on useful `KilnPots` and specialist `Tools`/`HandTools` work (`amount / recipe.Rate`) after `KilnFiring`. | `>= 0`, finite |
| `DiscoveryProspectWeight` | `0.5` | Credit per `hunter.Population * (horizonDays / BaseDays)` on active `OrderKind.Prospect` after `KilnFiring`. | `>= 0`, finite |
| `DiscoveryProspectCapPerTurn` | `40.0` | Per-hunter cap on prospecting discovery credit per turn. | `>= 0`, finite |
| `CopperTradeDiffusionBase` | `120.0` | Credit to receiver lacking `CopperWorking` per settled trade of `CopperOre`/`CopperIngots`/`CopperTools` (scaled by delivered fraction). | `>= 0`, finite |
| `GeneralTradeDiffusionPerVolume` | `4.0` | Credit per `civicVolume` person-year on non-copper trade with a `CopperWorking` partner (capped at `60.0` per trade). | `>= 0`, finite |
| `KilnFiringDiffusionMultiplier` | `1.5` | Absorption multiplier on trade/contact diffusion when receiver already holds `KilnFiring`. | `>= 1.0`, finite |
| `ContactDiffusionRange` | `6` | Max hex distance for passive neighbor contact diffusion in `CopperEconomy.Close`. | `1..20` |
| `ContactDiffusionPerYear` | `2.5` | Passive credit per physical year per known `CopperWorking` neighbor within `ContactDiffusionRange`. | `>= 0`, finite |
| `ContactDiffusionMaxPartners` | `3` | Max neighbors contributing passive contact diffusion per society per turn. | `0..16` |
| **Smelter Capital & Metallurgy** | | | |
| `SmelterBuilderYears` | `1.0` | Builder-years per `1.0` ingot/year of fixed smelter capacity (2× `KilnSettings.BuilderYears`). | `> 0`, finite |
| `SmelterHousingMaterials` | `0.5` | `HousingMaterial` units per `1.0` ingot/year of fixed smelter capacity (2× `KilnSettings.HousingMaterials`). | `> 0`, finite |
| `SmelterHalfLifeYears` | `80.0` | Exponential decay half-life of fixed `SmelterSite` capacity in physical years. | `> 0`, finite |
| `SmelterPaybackYears` | `40.0` | Amortization window used by `DemandControl` smelter investment check. | `> 0`, finite |
| `SmeltingOutputPerBaseDays` | `0.5` | Base `CopperSmelting` rate (`2.0` ingots/Toolmaker-year). | `> 0`, finite |
| `OrePerIngot` | `2.0` | `CopperOre` units consumed per `CopperIngot` produced (2× mass compaction). | `> 0`, finite |
| `WoodFuelPerIngot` | `6.0` | Renewable `Wood` charcoal fuel consumed per `CopperIngot` (60× `KilnSettings.FuelPerPot`). | `> 0`, finite |
| `IngotsPerCopperTool` | `1.0` | `CopperIngots` consumed per cast `CopperTool`. | `> 0`, finite |
| `CopperToolOutputPerBaseDays` | `1.0` | Base `CopperTools` casting rate (`4.0` tools/Toolmaker-year). | `> 0`, finite |
| **Wear, Recasting & Mastery** | | | |
| `OutputsPerCopperToolBase` | `12.0` | Equipment outputs per `CopperTool` at mastery `m = 0` (3× `OutputsPerTool = 4`). | `> 0`, finite |
| `ArsenicalHardeningBonus` | `0.50` | Additional output capacity fraction at full mastery `m = 1` (`12.0 -> 18.0` outputs/tool). | `[0, 2.0]` |
| `MasteryThreshold` | `400.0` | Cumulative smelting + copper toolmaking work (`amount / recipe.Rate`) for `m = 1.0`. | `> 0`, finite |
| `RecastRecoveryFraction` | `0.85` | Fraction of worn `CopperTool` metal mass returned to `CampInventory.CopperIngots` (15% slag/remelt attrition). | `[0, 0.99]` |
| **Targeted Tool Productivity** | | | |
| `CopperBuilderMultiplier` | `2.0` | Builder work speed multiplier across all construction/infrastructure goods (`ToolCoverageBudget`). | `[1.0, 4.0]` |
| `CopperCraftMultiplier` | `1.35` | Equipment craftwork speed multiplier (`Cloth`, `AnimalFabric`, `Pots`, `KilnPots`, `FishingTools`, `FarmTools`, `HerdingTools`). | `[1.0, 3.0]` |
| `CopperToolmakingMultiplier` | `1.25` | Indirect lithic punch/awl speed bonus on `HandTools` and `Tools` (`SpecialistProductivity.CraftRate`). | `[1.0, 3.0]` |
| `CopperWoodcuttingMultiplier` | `1.60` | Timber extraction rate multiplier for `MaterialId.Wood` only (`SpecialistProductivity.ExtractionRate`). | `[1.0, 4.0]` |
| `CopperFishingMultiplier` | `1.25` | Copper hook/barb multiplier composed onto `NetMultiplier` in `FishingEconomy`. | `[1.0, 3.0]` |
| `CopperForestClearingReduction` | `0.60` | Fractional reduction of wooded clearing overhead `(baseBuild - OpenBuild)` on wooded tiles only (`CultivationEconomy`). | `[0, 0.95]` |
| `CopperToolsPerUtilityWorker` | `0.25` | Copper tools needed per active worker for full (`1.0`) utility coverage in woodcutting/fishing/clearing/toolmaking. | `> 0`, finite |
| `CopperWoodUnitsPerOutput` | `8.0` | Wood units felled per copper-tool output unit of wear (`96–144` Wood per full copper tool lifecycle). | `> 0`, finite |
| `CopperFishingWorkerYearsPerOutput` | `10.0` | Fisher-years per copper-tool output unit of wear. | `> 0`, finite |
| `CopperClearingEffortPerTool` | `2.0` | Wooded cultivation `AdditionalEffort` units per worn `CopperTool`. | `> 0`, finite |
| **DemandControl & Export Buffers** | | | |
| `CopperToolTargetPerResident` | `0.08` | Target circulating `CopperTools` per resident (min `2.0`, max `MaxTargetCopperTools = 48.0`). | `> 0`, finite |
| `MaxTargetCopperTools` | `48.0` | Upper cap on domestic target `CopperTools` per camp. | `>= 2.0`, finite |
| `ExportIngotCapPerTurn` | `16.0` | Max surplus ingots smelted for trade per camp per turn (`Development`). | `>= 0`, finite |
| `MaxExportIngotStock` | `30.0` | Export buffer ceiling on held `CopperIngots` above domestic `ownIngotNeed` floor before surplus export smelting halts. | `>= 0`, finite |
| `MaxExportOreStock` | `40.0` | Ceiling on held `CopperOre` before surplus export mining halts. | `>= 0`, finite |
| `WoodFuelSafetyReserveFraction` | `0.40` | Max fraction of spare local accessible `Wood` (after domestic needs) that export smelting may burn in one turn. | `[0, 1.0]` |
| **Trade Reach, Parity & Arbitrage** | | | |
| `PlayerZeroTradeEnabled` | `true` | Enables Human Player 0 participation in `Trade.Eligible` (`Trade.cs:659`). | bool |
| `RiverTradeRangeBonus` | `6` | Extra hex range for partners sharing a connected river basin (`6 -> 12`). | `0..16` |
| `RiverTransportCostMultiplier` | `0.50` | Multiplier on `TradeDistanceCostPerHex * distance` along shared river corridors. | `(0, 1.0]` |
| `RiverContactRange` | `14` | Bounded river-edge walk steps for river corridor sightings in `ContactKnowledge.EndTurn`. | `0..20` |
| `SailingTradeRangeBonus` | `8` | Extra hex range for coastal partners sharing a sea component when `FishingEconomy.SailingEnabled` (`6 -> 14`). | `0..16` |
| `SailingTransportCostMultiplier` | `0.45` | Multiplier on `TradeDistanceCostPerHex * distance` along Sailing coastal corridors. | `(0, 1.0]` |
| `SailingContactRange` | `14` | Max hex range for bounded coastal BFS sightings (`MaxCoastalVisit = 96`) in `ContactKnowledge.EndTurn`. | `0..20` |
| `RelayArbitrageEnabled` | `true` | Enables bounded multi-hop intermediary hub arbitrage on `CopperIngots`. | bool |
| `RelayMaxHops` | `2` | Max relay signal propagation sweeps in `Trade.PlanOrdinary` (supports up to 3-hop `A -> B1 -> B2 -> C` corridors). | `1..4` |
| `RelayBufferMax` | `12.0` | Max relay `CopperIngots` buffer above `ownFloor` held by a hub camp (scaled by `Clamp(pop / 40.0, 0.25, 1.0)`). | `>= 0`, finite |
| `RelayBuyFactor` | `1.25` | Hop-1 hub valuation multiple of reference ingot labor cost (`1.25 * V_ref`). | `[1.0, 3.0]` |
| `RelayHopDecay` | `0.90` | Per-hop discount (`1.25 -> 1.125`) enforcing strict monotone scarcity gradient (zero cycles). | `(0.5, 0.99]` |
| `ExportReservationDiscount` | `0.65` | Producer surplus reservation multiple of smelting labor cost (`0.65 * makeCost`), strictly below `RelayBuyFactor * RelayHopDecay^(RelayMaxHops-1)`. | `(0, 0.95]` |
| **Mining Outpost Fission** | | | |
| `MiningOutpostSiteBonus` | `0.15` | Bounded desirability/shortlist ranking bonus for habitable sites (`d >= 0.85`, must pass `decision.Accepted`) within radius 1 of society-known exposed copper. | `[0, 0.25]` |
| `MiningOutpostFissionRadius` | `6` | Extended candidate search radius strictly for tiles adjacent to society-known exposed copper (no global scan). | `1..8` |

*Cross-field validation in `ChalcolithicSettings.Validate(SimulationConfig cfg)`:*
- Enforce `ExportReservationDiscount < RelayBuyFactor * Math.Pow(RelayHopDecay, Math.Max(0, RelayMaxHops - 1))` when `RelayArbitrageEnabled` so supplier reservation is mathematically guaranteed strictly below every relay hop (Lyapunov cycle-freedom guarantee).

### 2.3 Unity `JsonUtility` Guard (`OpeningGame.cs`) & `ChalcolithicOpeningConfig.json`
- **File:** `Assets/_Anthropocene/Scripts/Runtime/Presentation/OpeningGame.cs:128-146`
  1. Extend CLI profile selection:
     - `--anthropocene-chalcolithic` loads `"ChalcolithicOpeningConfig"` (checked ahead of `--anthropocene-civic-governance`).
     - `--chalcolithic` enables `config.Chalcolithic ??= new ChalcolithicSettings { Enabled = true };` (matching `--expeditions` at line 145).
  2. Immediately after `JsonUtility.FromJsonOverwrite(tuning.text, config);` (`OpeningGame.cs:138`), add regex guards matching lines 139–142:
     ```csharp
     if (!System.Text.RegularExpressions.Regex.IsMatch(tuning.text, "\"Chalcolithic\"\\s*:\\s*\\{")) config.Chalcolithic = null;
     if (!System.Text.RegularExpressions.Regex.IsMatch(tuning.text, "\"Preservation\"\\s*:\\s*\\{")) config.Preservation = null;
     if (!System.Text.RegularExpressions.Regex.IsMatch(tuning.text, "\"Kilns\"\\s*:\\s*\\{")) config.Kilns = null;
     ```
- **New Resource Profile:** `Assets/_Anthropocene/Resources/ChalcolithicOpeningConfig.json`
  - Exact copy of `Assets/_Anthropocene/Resources/AnnualLandFoodOpeningConfig.json` (retaining `SmoothCalendar`, `Agriculture`, `Civic` w/ `SanitationEnabled` + `CooperativeInstitutionsEnabled`, `AnnualLandFoodEnabled`, `SharedRelocationFoodEnabled`, `NeolithicFishingEnabled`, `CorrectedAquaticSeasonalPressureEnabled`, `Expeditions`, `Livestock`, `Pastures`, `Weirs`, `Kilns`, `Subsistence`), **plus**:
    - `"NeolithicSailingEnabled": true`
    - `"Preservation": { "StorageMultiplier": 2, "DistancePenaltyReduction": 0.5, "PotsPerResident": 0.1, "PracticePerYear": 1 }`
    - `"Chalcolithic": { "Enabled": true, ... }` with all fields from §2.2 explicitly serialized.

---

## 3. Authoritative State, Fission/Move Lifecycle & `SaveCodec`

### 3.1 `CampInventory` (`Model.cs:454-477`)
- Add two optional fields immediately after `CopperTools` (`Model.cs:458`):
  ```csharp
  [System.Runtime.Serialization.OptionalField] public double CopperOre;
  [System.Runtime.Serialization.OptionalField] public double CopperIngots;
  ```
- **Automatic conservation & invariants:**
  - `Fission.InventoryFields` (`Fission.cs:110`) and `SocialRelocation.InventoryFields` (`SocialRelocation.cs:563-575`) reflect all `double` fields on `CampInventory` -> `CopperOre`, `CopperIngots`, and `CopperTools` automatically split proportionally in `daughter / before` on fission.
  - `TurnResolver.Invariants` (`TurnResolver.cs:644`) reflects all `double` fields on `CampInventory` -> automatically checks finite, non-NaN, `>= -1e-8`.
- **CRITICAL implementation catch (`EconomicPlanner.cs:799`):**
  - `EconomicPlanner.Preview` currently constructs `new CampInventory { ... }` manually field-by-field. Replace that manual initializer with `Inventory = c.Inventory.Copy()` (or explicitly copy `CopperOre` and `CopperIngots`), otherwise `DemandControl` and `ExpeditionEconomy` previews will zero out `CopperOre` and `CopperIngots`!

### 3.2 `WorldState.Smelters` (`Model.cs:955`, `CopperEconomy.cs`)
- Define `[Serializable] public sealed class SmelterSite` mirroring `KilnSite` (`KilnEconomy.cs:20-24`):
  ```csharp
  [Serializable]
  public sealed class SmelterSite
  {
      public int Camp, Tile;
      public double Capacity, LastUpdatedDays;
  }
  ```
- On `WorldState` (`Model.cs:955`, adjacent to `Kilns` and `Weirs`):
  ```csharp
  [System.Runtime.Serialization.OptionalField] public Dictionary<int, SmelterSite> Smelters;
  ```
  *(Design note: `WorldState.Kilns` at `Model.cs:954` and `WorldState.Weirs` at `Model.cs:955` are `Dictionary<int, KilnSite>` / `Dictionary<int, WeirSite>` keyed by tile, NOT `List<>`. Matching `Dictionary<int, SmelterSite>` gives `O(1)` lookup by `c.Tile` with zero extra index and canonicalizes identically in `SaveCodec`.)*
- **Lifecycle guarantees:**
  - **Fission (`Fission.Found`):** Fixed `Smelters` are NEVER on `CampInventory`; parent keeps 100% of its `SmelterSite` at `parent.Tile`; daughter starts at `0` smelter capacity.
  - **Camp Move (`TurnResolver.Move`, `TurnResolver.cs:483`):** Whenever `target != camp.Tile`, call `CopperEconomy.ReleaseAbandoned(w, camp)` which sets `site.Camp = -1` if `w.Smelters != null && w.Smelters.TryGetValue(camp.Tile, out var site) && site.Camp == camp.Id`. The departing camp immediately loses access (`Capacity` requires `s.Camp == c.Id`). The abandoned site remains on the map decaying analytically; if a future camp occupies that tile and builds a smelter, `Commit` replaces the `s.Camp < 0` slot starting from `retained = 0` (preventing unclaimed capital transfer and avoiding foreign-site exceptions).
  - **Camp Extinction:** In `CopperEconomy.Close`, if any `SmelterSite` belongs to a camp no longer present or with `Population <= 0`, set `site.Camp = -1`.
- **Transient field on `Camp` (`Model.cs:556`):**
  - `[NonSerialized] internal double SmelterServiceUsed;` (reset to `0` in `NeolithicProduction.ResolveCampNeolithic:1192`, `BeginCampNeolithic:1290`, and `Camp.WithPrivateInventory`).

### 3.3 `Society` Copper Practice & Mastery (`Societies.cs:47`)
- Reuse existing `[OptionalField] public Dictionary<string, double> CraftExperience;` on `Society`:
  - Key `NeolithicTech.CopperWorking` (`"CopperWorking"`): discovery progress toward `Chalcolithic.DiscoveryThreshold`.
  - Key `CopperEconomy.MasteryKey` (`"CopperMastery"`): post-unlock arsenical-hardening mastery progress toward `Chalcolithic.MasteryThreshold`.
- Zero new fields on `Society`; automatically cloned on fission (`Fission.cs:1062`) and initialized on legacy load (`SaveCodec.cs:299`).

### 3.4 `SaveCodec` & Invariant Hooks
- **Envelopes & versions unchanged:** `Magic = "ANTHROPOCENE-11"`, `ExtendedMagic = "ANTHROPOCENE-12"`, `WorldState.Version = 7`, `SimulationConfig.Version = 7`, `WorldState.GeneratorVersion = 16`. Legacy ANTHROPOCENE-8..12 saves load with `Config.Chalcolithic == null`, `WorldState.Smelters == null`, `CopperOre == 0`, `CopperIngots == 0`.
- **`SaveCodec.CopyWithoutTiles` (`SaveCodec.cs:351`) & `SaveCodec.Fingerprint` (`SaveCodec.cs:364`):**
  - Add `Smelters = w.Smelters?.OrderBy(p => p.Key).ToDictionary(p => p.Key, p => p.Value),` right after `Kilns = ...`.
- **`SaveCodec.MigrateGenerationalDefaults` (`SaveCodec.cs:277`) & `TurnResolver.Invariants` (`TurnResolver.cs:648`):**
  - Call `CopperEconomy.Validate(world);` checking every `SmelterSite` (`pair.Key == s.Tile`, `0 <= s.Tile < Width * Height`, `s.Camp >= -1`, finite `Capacity >= 0`, `0 <= LastUpdatedDays <= w.Days + 1e-6`).
- **CRITICAL invariant update (`TurnResolver.cs:640`):**
  - Change `!MaterialEconomy.Materials.Contains(s.Material)` to `!MaterialEconomy.IsExtractable(w.Config, s.Material)` so `MaterialSourceState` entries for extracted `MaterialId.Copper` pass `TurnResolver.Invariants` when Chalcolithic is enabled while remaining rejected when disabled!

---

## 4. `CopperWorking` Unlock & Diffusion

All unlock/diffusion logic lives in `Assets/_Anthropocene/Simulation/CopperEconomy.cs`.

1. **Geology Discoverability Invariant (`Docs/GeologicalResources.md`):**
   - Identifying or holding copper ore is **never** a prerequisite for discovering `CopperWorking`.
   - `ResourceCatalog.Materials` (`ResourceCatalog.cs:52`) already binds `MaterialId.Copper` to `"CopperWorking"` (`== NeolithicTech.CopperWorking`). Once `s.NeolithicTechnologies.Add(NeolithicTech.CopperWorking)` runs, `ResourceCatalog.Discoverable(MaterialId.Copper, societyTechs)` immediately flips `true`, unlocking exposed non-deep copper recognition in `ExpeditionEconomy.ResolveProspecting` (`ExpeditionEconomy.cs:2516,2552`) and local radius-1 access in `MaterialEconomy.KnownSources` (`MaterialEconomy.cs:494`).
2. **Domestic Discovery Practice:**
   - **Craft hook (`CopperEconomy.RecordCraft` called from `NeolithicProduction.Produce` at `NeolithicProduction.cs:1160` alongside `KilnEconomy.Record`):**
     - Requires `CopperEconomy.Enabled(w)` and `c.People.Progression.Era == Era.Neolithic`.
     - If `!c.People.HasTech(NeolithicTech.CopperWorking)` and `c.People.HasTech(NeolithicTech.KilnFiring)`:
       - When `(recipe.Good == CraftGood.KilnPots && role == WorkforceRoles.Potter)` OR `((recipe.Good == CraftGood.Tools || recipe.Good == CraftGood.HandTools) && role == WorkforceRoles.Toolmaker)`:
         credit `work * cfg.Chalcolithic.DiscoveryCraftWeight` to `c.People.CraftExperience[NeolithicTech.CopperWorking]` (where `work = amount / recipe.Rate`).
     - If `c.People.HasTech(NeolithicTech.CopperWorking)`:
       - When `recipe.Good == CraftGood.CopperSmelting || recipe.Good == CraftGood.CopperTools`:
         credit `work` to `c.People.CraftExperience[CopperEconomy.MasteryKey]` (driving arsenical-copper hardening).
   - **Prospecting hook (`CopperEconomy.RecordProspecting` called inside `ExpeditionEconomy.ResolveProspecting` at `ExpeditionEconomy.cs:2489` when `activeProspect` succeeds):**
     - If `CopperEconomy.Enabled(w)` and `society.Progression.Era == Era.Neolithic` and `society.HasTech(NeolithicTech.KilnFiring)` and `!society.HasTech(NeolithicTech.CopperWorking)`:
       credit `Math.Min(cfg.Chalcolithic.DiscoveryProspectCapPerTurn, hunter.Population * (record.Duration / cfg.BaseDays) * cfg.Chalcolithic.DiscoveryProspectWeight)` to `society.CraftExperience[NeolithicTech.CopperWorking]`.
3. **Trade Diffusion (`CopperEconomy.RecordTradeDiffusion` called from `Trade.Finish` at `Trade.cs:1197` right after `CivicGovernance.RecordTradeDiffusion`):**
   - If `!CopperEconomy.Enabled(w)` or `receiver.Progression.Era != Era.Neolithic` or `receiver.HasTech(NeolithicTech.CopperWorking)` or `!partner.HasTech(NeolithicTech.CopperWorking)`: return.
   - Note: `KilnFiring` is **NOT** required on `receiver` for diffusion; if `receiver.HasTech(NeolithicTech.KilnFiring)`, multiply credit by `cfg.Chalcolithic.KilnFiringDiffusionMultiplier` (`1.5`).
   - If `tradeRecord.Want` or `tradeRecord.Give` is `CopperOre`, `CopperIngots`, or `CopperTools`:
     `credit = cfg.Chalcolithic.CopperTradeDiffusionBase * Math.Max(tradeRecord.Delivered, tradeRecord.GiveDelivered)`.
   - Else:
     `credit = Math.Min(60.0, cfg.Chalcolithic.GeneralTradeDiffusionPerVolume * civicVolume)`.
   - Add `credit` to `receiver.CraftExperience[NeolithicTech.CopperWorking]`.
4. **Contact Diffusion & Unlock Commit (`CopperEconomy.Close(WorldState w, TurnRecord record, double horizonYears)`):**
   - Called in `TurnResolver.Resolve` (`TurnResolver.cs:233`) right after `KilnEconomy.Close(w, record); WeirEconomy.Close(w, record);` and **BEFORE** `ExpeditionEconomy.ResolveProspecting` (`TurnResolver.cs:239`).
   - First release any `SmelterSite` owned by an extinct/absent camp (`site.Camp = -1`).
   - Build transient `Dictionary<int, Society>` and `Dictionary<int, Camp>` once (`O(C)`).
   - Iterate `w.Societies.OrderBy(s => s.Id)`:
     - Skip if `s.Progression.Era != Era.Neolithic` or `s.HasTech(NeolithicTech.CopperWorking)`.
     - Passive neighbor contact diffusion (when `horizonYears > 0 && ContactDiffusionPerYear > 0 && ContactDiffusionMaxPartners > 0` and `s.Memory?.Contacts != null`):
       - Find owning active camp(s) of `s`; count distinct non-moved known contacts `k` within `ContactDiffusionRange` whose owner society holds `NeolithicTech.CopperWorking`, capped at `ContactDiffusionMaxPartners`.
       - Credit `count * ContactDiffusionPerYear * horizonYears * (s.HasTech(NeolithicTech.KilnFiring) ? KilnFiringDiffusionMultiplier : 1.0)` to `s.CraftExperience[NeolithicTech.CopperWorking]`.
     - Unlock check: if `s.CraftExperience.TryGetValue(NeolithicTech.CopperWorking, out double exp) && exp >= cfg.Chalcolithic.DiscoveryThreshold`:
       - `s.NeolithicTechnologies.Add(NeolithicTech.CopperWorking);`
       - `record.Log("Society " + s.Id + " discovered CopperWorking.");`

---

## 5. Physical Metallurgy Chain (Strictly Conserved, `dt`-Invariant)

### 5.1 Extraction: Local Radius-1 (`MaterialEconomy.cs`) & Distant (`ExpeditionEconomy.cs`)
1. **`MaterialAccessIndex.cs` (CRITICAL BUG PREVENTION):**
   - At `MaterialAccessIndex.cs:42-43`, `totals[(body.Id, material)]` currently iterates only `MaterialEconomy.Materials` (`Stone, Clay, Wood`). Extend it to ALSO compute `totals[(body.Id, comp.Material)]` for every distinct `comp.Material` in `body.Components` (specifically populating `totals[(body.Id, MaterialId.Copper)]` once at load/gen with zero impact on legacy queries). Without this, both `MaterialEconomy.KnownSources` and `ExpeditionEconomy.Resolve:1594` would see `total == 0` for Copper!
   - At `MaterialAccessIndex.cs:48`, select `tileGroup.First(site => site.Exposure > 0 && site.Burial != BurialDepth.Deep)` instead of `tileGroup.First()` so multi-site body tiles always bind an exposed site.
2. **`MaterialEconomy.cs`:**
   - Keep `public static readonly MaterialId[] Materials = { MaterialId.Stone, MaterialId.Clay, MaterialId.Wood };` unchanged.
   - Add:
     - `public static readonly MaterialId[] ChalcolithicMaterials = { MaterialId.Stone, MaterialId.Clay, MaterialId.Wood, MaterialId.Copper };`
     - `public static MaterialId[] ActiveMaterials(SimulationConfig cfg) => CopperEconomy.Enabled(cfg) ? ChalcolithicMaterials : Materials;`
     - `public static bool IsExtractable(SimulationConfig cfg, MaterialId m) => m == MaterialId.Stone || m == MaterialId.Clay || m == MaterialId.Wood || (CopperEconomy.Enabled(cfg) && m == MaterialId.Copper);`
   - `Inventory(Camp c, MaterialId m)` (`MaterialEconomy.cs:666`): map `MaterialId.Copper => c.Inventory.CopperOre`.
   - `Specialist(MaterialId m)` (`MaterialEconomy.cs:667`): map `MaterialId.Copper => WorkforceRoles.Stonecutter` (hard-rock quarrying with stone hammerstones; Gatherer works as generalist at `GeneralistTaskEfficiency = 0.25`; ZERO new `WorkforceRoles`).
   - `KnownSources` (`MaterialEconomy.cs:492`): iterate `ActiveMaterials(w.Config)`. Existing line 494 (`DiscoveryTechnologies[(int)material]`) automatically gates `MaterialId.Copper` behind `c.People.HasTech("CopperWorking")`.
   - `ExtractKnown` (`MaterialEconomy.cs:559`): `else if (source.Material == MaterialId.Copper) c.Inventory.CopperOre += amount;`.
   - `Gather` (`MaterialEconomy.cs:578-660`): add `MaterialId.Copper` to `forecast` (`forecast[MaterialId.Copper] += amount * recipe.CopperOre` PLUS `needs?.Order?.ExportCopperOreTarget ?? 0` so arid smelter-less highland mines can extract raw ore for export!), `Shortfall` (`Math.Max(0, forecast[MaterialId.Copper] * horizon - Inventory(c, MaterialId.Copper))`), and priority (`c.StonePriority > 0 ? c.StonePriority : 1.0`).
   - `Forecast` (`MaterialEconomy.cs:675-840`): add optional tail params `double copperOreBudget = -1, double copperIngotsBudget = -1`; track `copperOre`, `copperIngots`, and `smelterServiceUsed` across steps (identical to `animalFabric`/`housingMaterial` tracking); enforce `recipe.CopperOre`, `recipe.CopperIngots`, and `CopperSmelting` smelter service ceiling.
3. **`ExpeditionEconomy.cs` (Distant Copper Prospecting & Perform Expedition):**
   - Keep `IsExpeditionMaterial(MaterialId m)` returning `Stone | Clay | Wood` for legacy callers, and add `IsExpeditionMaterial(WorldState w, Camp c, MaterialId m) => IsExpeditionMaterial(m) || (m == MaterialId.Copper && CopperEconomy.Enabled(w, c));`.
   - In `ExpeditionPolicy.Valid` (`ExpeditionEconomy.cs:141`), allow `TargetMaterial == MaterialId.Copper` structurally while `LegalSites`, `SanitizePolicy`, `ResolveTargetSite`, `HasKnownDistantMaterial`, `ReachableAutomaticCandidates`, `EconomicIntents.Validate` (`EconomicIntents.cs:91` via `c.ExpeditionSites`), and `ExpeditionEconomy.Validate(w)` (`ExpeditionEconomy.cs:2749`) all gate Copper through `IsExpeditionMaterial(w, c, mat)`. *(Verified against `ExpeditionChecks.cs:695-696`: when `Chalcolithic == null`, `ExpeditionSites` excludes Copper so `EconomicIntents.Validate` continues to reject it!)*
   - In `ExpeditionEconomy.Resolve` (`ExpeditionEconomy.cs:1499,1715-1723`): extend internal return tuple to `(double Stone, double Clay, double Wood, double Copper)`, and credit `if (material == MaterialId.Copper) camp.Inventory.CopperOre += delivered;`.
   - In `ExpeditionEconomy.ComputeInformationNeeds` (`ExpeditionEconomy.cs:1834-2050`): when `CopperEconomy.Enabled(w, c)`:
     - Compute `accCopper` (local radius-1 accessible `MaterialId.Copper`) and `reqCopper` (active demand from `alloc.Requests` bundles + domestic target ore need when `accCopper <= 1e-9 && c.Inventory.CopperOre < 4.0 && c.Inventory.CopperIngots < 2.0`).
     - Call `EvaluateMaterial(MaterialId.Copper, c.Inventory.CopperOre, accCopper, reqCopper, blockCopper, highClassCopper, activeRecipe: true)`. Urgency sits in `[0.32, 0.72]` (above `ScoutUrgencyThreshold = 0.25`, below acute survival shortages) so CopperWorking settlements without local copper organically dispatch highland/ridge prospectors.

### 5.2 Fixed Smelter Capital & Acyclic Metallurgy Recipes
1. **Enum extension (`NeolithicProduction.cs:57` — append ONLY):**
   ```csharp
   public enum CraftGood { ..., WeirConstruction, SmelterConstruction, CopperSmelting, CopperTools }
   ```
2. **`CraftRecipe` fields (`NeolithicProduction.cs:58-64`):**
   Add `public double CopperOre, CopperIngots;`.
3. **Recipe definitions (appended inside `NeolithicProduction.Recipes(config)` at `NeolithicProduction.cs:389` ONLY when `CopperEconomy.Enabled(config)`):**
   - `CraftGood.SmelterConstruction`:
     - `Specialist = WorkforceRoles.Builder`, `Track = NeolithicTech.Construction`, `SpecialistOnly = false`, `Equipment = true`
     - `Rate = config.BaseDays / config.DaysPerYear / ch.SmelterBuilderYears` (`0.25` capacity-units/Builder-interval = `1.0` ingot/yr capacity per Builder-year)
     - `HousingMaterial = ch.SmelterHousingMaterials` (`0.5`)
     - Infrastructure registration: add to `NeolithicProduction.InfrastructureGoods` (`:298`), `IsInfrastructureGood` (`:304`), `InfrastructureDemand` (`:306`), `SetInfrastructureDemand` (`:309`), and `HousingMaterial` demand (`:601`: `+ (order?.SmelterConstruction ?? 0) * (w.Config.Chalcolithic?.SmelterHousingMaterials ?? 0)`).
   - `CraftGood.CopperSmelting`:
     - `Specialist = WorkforceRoles.Toolmaker`, `Track = NeolithicTech.Toolmaking`, `SpecialistOnly = false`, `Equipment = false`
     - `Rate = ch.SmeltingOutputPerBaseDays` (`0.5` / interval = `2.0` ingots/Toolmaker-year)
     - `CopperOre = ch.OrePerIngot` (`2.0`), `Wood = ch.WoodFuelPerIngot` (`6.0`)
   - `CraftGood.CopperTools`:
     - `Specialist = WorkforceRoles.Toolmaker`, `Track = NeolithicTech.Toolmaking`, `SpecialistOnly = false`, `Equipment = false`
     - `Rate = ch.CopperToolOutputPerBaseDays` (`1.0` / interval = `4.0` tools/Toolmaker-year)
     - `CopperIngots = ch.IngotsPerCopperTool` (`1.0`)
   - **Recipe availability (`NeolithicProduction.RecipeAvailable:434`):** all three require `CopperEconomy.Enabled(w, c)` (`Chalcolithic.Enabled && HasTech(CopperWorking)`).
   - **Priority (`NeolithicProduction.Priority:413`):** `SmelterConstruction`, `CopperSmelting`, `CopperTools` read `c.CraftingPriorities.Tools` (no breaking changes to `EconomicIntent.Stamp` / `CraftingPriorities`).
   - **Stock (`NeolithicProduction.Stock:392`):** `SmelterConstruction => 0`, `CopperSmelting => c.Inventory.CopperIngots`, `CopperTools => c.Inventory.CopperTools`.
   - **GoodsStorage (`GoodsStorage.Index:59`):** all three return `-1` (`SmelterConstruction` is fixed infrastructure, `CopperSmelting` ingots are compact bullion/raw metal, `CopperTools` remain durable exempt tools matching `GoodsStorage.cs:14`).
4. **Analytical Smelter Capacity & Service (`CopperEconomy.cs`, mirroring `KilnEconomy.cs:29-69`):**
   - `SmelterCapacity(w, c, days)`:
     $$K(t) = K_0 \exp\!\left(-\frac{\ln 2}{T_{1/2}} \cdot \frac{\max(0, t - t_0)}{\text{DaysPerYear}}\right)$$
     returning `0` if `w.Smelters == null` or tile absent or `s.Camp != c.Id`.
   - `SmelterService(w, c, years)` (max ingots smeltable over turn horizon `years`, strictly `O(1)` in `dt`):
     $$S(w, c, \Delta t) = K(t_{\text{open}}) \cdot \frac{1 - e^{-k \Delta t}}{k}, \quad k = \frac{\ln 2}{T_{1/2}}$$
   - `SmelterBuildDemand(w, c, years, sources, extraCopper, extraWood)`: sizes village smelter target capacity (`dt`-invariant over `ReferenceTurnYears`) to `Math.Min(maxFromResources, domesticAnnualIngots + (hasContacts ? exportAnnualIngots : 0)) - SmelterCapacity(w, c, endDays)`, where `exportAnnualIngots` is capped by `ExportIngotCapPerTurn / ReferenceTurnYears` and spare local ore/wood under `WoodFuelSafetyReserveFraction` after recurring domestic smelting.
   - `Produce` enforcement (`NeolithicProduction.cs:1087`):
     - For `CraftGood.CopperSmelting`: cap `amount` by `Math.Max(0, CopperEconomy.SmelterService(w, c, years) - c.SmelterServiceUsed)`, `inv.CopperOre / recipe.CopperOre`, `inv.Wood / recipe.Wood`; debit `inv.CopperOre`, `inv.Wood`; credit `inv.CopperIngots += amount`; increment `c.SmelterServiceUsed += amount`.
     - For `CraftGood.CopperTools`: cap `amount` by `Math.Max(0, inv.CopperIngots - c.TradeHeldForExport(CraftGood.CopperSmelting)) / recipe.CopperIngots`; debit `inv.CopperIngots`; credit `inv.CopperTools += amount`.
     - Commit `SmelterConstruction` at `NeolithicProduction.cs:1261,1384`: `CopperEconomy.CommitSmelter(w, c, smelterBuilt, record.StartDays + record.Duration);`.
5. **Acyclic 2-Layer Balance Ordering (`NeolithicProduction.cs:1211-1251,1338-1375`, `MaterialEconomy.cs:823-839`):**
   - **`balanceLayer == 0` (tool/metal supply layer):** `CraftGood.CopperSmelting`, `CraftGood.CopperTools`, `CraftGood.Tools`, `CraftGood.HandTools` — with `CopperSmelting` strictly preceding `CopperTools` (enforced by `ScheduleKey` and `ProductionOrder` construction at `DemandControl.cs:3545`).
   - **`balanceLayer == 1` (equipment-consuming layer):** all other goods (`Housing`, `SmelterConstruction`, `KilnConstruction`, `Cloth`, `Pots`, etc.).
   - Freshly cast `CopperTools` (minus `forExport`) call `coverage.Credit(CraftGood.CopperTools, amount - forExport)` during `balanceLayer == 0`.
   - Scrap ingots recovered from `CopperTools` wear during `balanceLayer == 1` enter `inv.CopperIngots` for **next turn's** recasting or trade — strictly acyclic, zero same-turn retroactive feedback.

### 5.3 Output-Based Wear, Arsenical Hardening & High-Recovery Recasting
- **Mastery & effective durability (`CopperEconomy.cs`):**
  $$m(s) = \text{Clamp}\!\left(\frac{\text{CraftExperience}[\text{"CopperMastery"}]}{\text{MasteryThreshold}}, \; 0, \; 1\right)$$
  $$\text{OutputsPerCopperTool}(w, c) = \text{OutputsPerCopperToolBase} \cdot \left(1 + \text{ArsenicalHardeningBonus} \cdot m(c.\text{People})\right)$$
  - Default range: **`12.0`** outputs/tool at discovery ($m=0$) rising smoothly to **`18.0`** outputs/tool at mature arsenical-copper mastery ($m=1$).
  - Non-`CopperWorking` camps holding imported `CopperTools` use base durability `OutputsPerCopperToolBase` (`12.0`).
- **`ToolCoverageBudget` upgrade (`NeolithicProduction.cs:93-224`):**
  - When `!CopperEconomy.Enabled(w.Config)`: **100% legacy behavior** (zero-wear worker-time hook untouched).
  - When `CopperEconomy.Enabled(w.Config)`:
    - Store `bool chalcolithic = true; double outputsPerCopper = CopperEconomy.OutputsPerCopperTool(w, c);`
    - `remaining[2] = Math.Max(0, c.Inventory.CopperTools) * outputsPerCopper;` (consumable output units, identical dimensions to `remaining[0]` and `remaining[1]`, `dt`-invariant; note: imported finished `CopperTools` work even without `CopperWorking`).
    - `Credit(CraftGood.CopperTools, output)` adds `output * outputsPerCopper` to `remaining[2]`.
    - For every recipe `good`, `GradeMultiplier(good, grade)`:
      - `grade == 2`: `CopperBuilderMultiplier` (`2.0`) if `CopperEconomy.IsBuilderConstructionWork(good)`, else `CopperCraftMultiplier` (`1.35`) if `CopperEconomy.IsCopperCraftWork(good)`, else `1.0`.
      - `grade == 1`: `ImprovedToolsHousingMultiplier` (`1.5`) if `IsHousingWork(good)`, else `1.0`.
      - `grade == 0`: `HandToolsHousingMultiplier` (`1.0`).
    - **Waterfall order:** Whenever `GradeMultiplier(good, 2) > 1` (all Builder and Craft goods!), iterate `new[] { 2, 1, 0 }` (Copper Tools first, then Regular Tools, then Hand Tools).
    - **Output-based wear & recasting in `Spend` + `Produce` (`NeolithicProduction.cs:201-223,1138-1156`):**
      - `units = Math.Min(remaining[2], Math.Max(0, output))`
      - `remaining[2] -= units; consumed[2] += units / outputsPerCopper; used += units / (rate * multiplier);`
      - In `Produce`:
        ```csharp
        double consumedCopper = recipe.Equipment ? coverage.CopperToolsConsumed - copperBeforeBudget : 0;
        double recoveredIngots = CopperEconomy.ApplyToolWear(w, c, consumedCopper);
        ```
        where `CopperEconomy.ApplyToolWear(w, c, wornTools)` clamps `actual = Math.Min(Math.Max(0, c.Inventory.CopperTools), Math.Max(0, wornTools))`, debits `c.Inventory.CopperTools -= actual`, computes `recovered = actual * ch.RecastRecoveryFraction * ch.IngotsPerCopperTool`, credits `c.Inventory.CopperIngots += recovered`, and returns `recovered`.
      - Store `CopperToolsConsumed = consumedCopper` and `CopperIngotsRecovered = recoveredIngots` on `ProductionReceipt`.
- **Exact Global Copper Mass Conservation Identity (in ingot-equivalents):**
  Let $M(t) = \sum_{c} \left(\frac{\text{CopperOre}_c}{\text{OrePerIngot}} + \text{CopperIngots}_c + \text{CopperTools}_c \cdot \text{IngotsPerCopperTool}\right)$.
  Across every turn transition (including extraction, expeditions, smelting, casting, wear/recasting, trade, and fission):
  $$M(t_{\text{end}}) - M(t_{\text{start}}) = \frac{\text{OreDelivered}_{\text{local}} + \text{OreDelivered}_{\text{expedition}}}{\text{OrePerIngot}} - (1 - \text{RecastRecoveryFraction}) \cdot \text{IngotsPerCopperTool} \cdot \text{CopperToolsWorn}_{\text{total}}$$
  verified to $\le 10^{-9}$!
- **Ore-vs-Fuel Geography Trade-Off:**
  - Smelting 1 ingot consumes `2.0` Ore (`0.5` Stonecutter-years) and `6.0` Wood (`1.5` Woodcutter-years, `60×` Kiln `0.1` Wood/Pot).
  - Compacting 2 Ore -> 1 Ingot halves transport bulk, but smelting in arid Low-Wood zones (`~1,000` Wood at 100k scale, `50/yr` renewal) visibly drains standing renewable `Wood` stock and hits `WoodFuelSafetyReserveFraction`, creating a real spatial pull to ship raw `CopperOre` to wood-rich temperate/river valleys OR restrict arid smelting scale.

---

## 6. Targeted `CopperTools` Productivity & Retiring Legacy Stubs

### 6.1 Shared Continuous Utility Coverage Function
For non-`ToolCoverageBudget` work (Woodcutting, Fishing Hooks, Forest Clearing, Lithic Toolmaking), avoid boolean `CopperTools > 0` exploits via one pure `O(1)` coverage fraction (`CopperEconomy.UtilityCoverage`):
$$\text{cov}(w, c, N_{\text{rel}}) = \text{Clamp}\!\left(\frac{\max(0, c.\text{Inventory.CopperTools})}{\max(1, N_{\text{rel}}) \cdot \text{CopperToolsPerUtilityWorker}}, \; 0, \; 1\right)$$

### 6.2 Targeted Productivity Matrix (Active ONLY when `CopperEconomy.Enabled(w.Config)`)

| Domain | Exact Code Hook(s) | Multiplier Formula | Conserved Wear & `85%` Recasting |
| --- | --- | --- | --- |
| **1. Builder Construction** (`Housing`, `LightHousing`, `HousingMaterial`, `KilnConstruction`, `SmelterConstruction`, `WeirConstruction`, `Canal*`, `Civic*`, `Sanitation*`) | `ToolCoverageBudget` (`NeolithicProduction.cs:134-224`); `NeolithicProduction.HousingMultiplier` (`:1019`); `Fission.DaughterShelter` (`Fission.cs:221`) | `CopperBuilderMultiplier = 2.0` (`grade == 2`, waterfall `2 -> 1 -> 0`) | Output-based wear via `ToolCoverageBudget.Spend` -> `CopperEconomy.ApplyToolWear` (`85%` -> `CopperIngots`). |
| **2. Craftwork, Textiles & Lithic Toolmaking** | `ToolCoverageBudget` for `Equipment = true` goods (`Cloth`, `AnimalFabric`, `Pots`, `KilnPots`, `FishingTools`, `FarmTools`, `HerdingTools`); `SpecialistProductivity.CraftRate` (`:17-30`) for `HandTools`/`Tools` | `CopperCraftMultiplier = 1.35` on equipment craft; `1 + 0.25 * cov(artisans)` on `HandTools`/`Tools` | Equipment craft via `ToolCoverageBudget.Spend`; lithic toolmaking wears `cov * (amount / rate) / (OutputsPerCopperTool * 4)` via `ApplyToolWear` inside `Produce`. |
| **3. Woodcutting / Timber Extraction** (`MaterialId.Wood` ONLY; NOT Stone/Clay/Copper) | `SpecialistProductivity.ExtractionRate` (`:32-42`); `MaterialEconomy.ExtractKnown` (`:552-568`) | `1 + (1.60 - 1) * cov(woodWorkers)` for `MaterialId.Wood` only | In `ExtractKnown`: `worn = cov * amount / (OutputsPerCopperTool * CopperWoodUnitsPerOutput)` -> `ApplyToolWear`. |
| **4. Fishing Hooks** | `FishingEconomy.BuildAccess` (`:428,438,559`), `PreparePlan` (`:578`), `TurnHorizonResources` (`:455-465`) | `NetMultiplier(w, c) * (1 + (1.25 - 1) * cov(fishers))` (where `fishers = max(1, assignedFishers, residents * 0.15)` so `BuildAccess` & `PreparePlan` agree identically) | In `TurnHorizonResources:464`: `worn = cov * coveredWork / (OutputsPerCopperTool * CopperFishingWorkerYearsPerOutput)` -> `ApplyToolWear`. |
| **5. Forest Clearing** (Wooded `E` expansion ONLY) | `CultivationEconomy.BuildMultiplier` (`:164-170`, `764`, `912`); `CommitHorizonExpansion` (`:799`) & `Expand` (`:887`) | On wooded tiles (`Medium`/`High` veg in Temperate/Tropical/Cold): `OpenBuild + (baseBuild - OpenBuild) * (1 - 0.60 * cov(farmers))` (`Woodland 1.3->1.12`, `Forest 1.5->1.20`). On open tiles (`!wooded`): **1.00 unchanged**. | In `CommitHorizonExpansion` when wooded `end > start`: `worn = cov * woodedAdditionalEffort / CopperClearingEffortPerTool` -> `ApplyToolWear`. |

### 6.3 Explicitly Retired Legacy Stubs (Zero Farm / Herd Inflation Guarantee)
- **Direct farming (`CultivationEconomy`):** `HarvestProductivityRates` (`:186-216`), `FarmToolFieldWorkEfficiency` (`:386`), `MaintenanceMultiplier` (`:171-177`), `OpenBuild`, `AgriculturalTechnology` (`Plough`/`Irrigation`), and `LivestockEconomy` (`CattleTraction`) MUST NOT read `CopperTools` or `CopperFarmToolsSupportedIntensity`.
- **Direct herding (`HerdingTooling`):** `RequiredHerdersFor`, `AnimalsManagedBy`, and `Plan` (`NeolithicProduction.cs:231-294`) MUST NOT read `CopperTools` or `CopperHerdingAnimalsPerHerder`.
- `NeolithicConfig.CopperFarmToolsSupportedIntensity` (`0.62`) and `NeolithicConfig.CopperHerdingAnimalsPerHerder` (`6.02`) remain serialized fields strictly for save/JSON backward compatibility (`NeolithicConfig.cs:28,31,151`) and are formally retired.
- Hybrid stone+copper persistence emerges naturally: flint/wood `FarmTools`, `HerdingTools`, `Stone` quarrying, and stone fallback `HandTools`/`Tools` stay active alongside `CopperTools`.

---

## 7. Trade Upgrades (`Trade.cs`), Corridors & Bridging Copper Geography

### 7.1 Player 0 Trade Parity
- **`Trade.Eligible` (`Trade.cs:658-660`):**
  ```csharp
  internal static bool Eligible(WorldState w, Camp c)
      => w.Config.TradeEnabled && c.Population > 0
         && (c.Player != 0 || CopperEconomy.PlayerZeroTradeEnabled(w.Config))
         && CultivationEconomy.EconomyEnabled(w, c) && c.People?.Memory != null;
  ```
- Legacy tests (`TradeChecks.cs:214,239,241`) run with `Chalcolithic == null` -> `PlayerZeroTradeEnabled == false` -> 100% green.
- **Observation parity (`PlanningIndex.cs:125`, `ObservationContract.cs:33`):** Add owner-only additive fields to `SettlementObservation` and `ObservedSettlementDto` (keeping `SchemaVersion = 32`):
  - `CopperOre`, `CopperIngots`, `CopperTools`, `SmelterCapacity`, `CopperMastery` (`double`),
  - `OwnTrades` (`TradeRecord[]`, filtered strictly to `t.Requester == c.Id || t.Responder == c.Id` from the last committed `TurnRecord.Trades`; never exposes third-party trades).

### 7.2 Copper Goods in `Trade.Registry` & Value Curves
- **Enum extension (`Trade.cs:20`, append ONLY):**
  ```csharp
  public enum TradeGood { ..., Wood, CopperOre, CopperIngots, CopperTools }
  ```
- **Registry descriptors (`Trade.cs:412`):**
  - `CopperOre`: `Curve = "CopperOre"`, `Active = CopperEconomy.Enabled`, `Recipe = null`, `Parts = [ Field("CopperOre", ...) ]`.
  - `CopperIngots`: `Curve = "CopperIngots"`, `Active = CopperEconomy.Enabled`, `Recipe = CraftGood.CopperSmelting`, `Parts = [ Field("CopperIngots", ...) ]`.
  - `CopperTools`: `Curve = "CopperTools"`, `Active = CopperEconomy.Enabled`, `Recipe = CraftGood.CopperTools`, `Parts = [ Field("CopperTools", ...) ]`.
  - Note: Active goods count rises from `11` to `14`; `Trade.ListLength(cfg)` (`ceil(sqrt(14)) = 4`) stays identical (`W = 4`, `W × W = 16`).
- **Value Curves (`Trade.Builders` at `Trade.cs:523`, all using lagged `LabourPrice` via `Priced(c, ...)`):**
  1. **`"CopperOre"`:**
     - Active only for camps with `CopperWorking` (`!HasTech(CopperWorking)` -> `Unpriced`).
     - Let `ownSmeltOre = SmelterService(w, c, years) > 0 && woodRoom > 0 ? Math.Min(SmelterService * OrePerIngot, woodRoom / WoodFuelPerIngot * OrePerIngot) : 0`.
     - If `ownSmeltOre > 0`: Band 1 `[0, ownSmeltOre]` valued at `oreDemandPrice = (smeltNetBenefitPerOre) * price` (specifically `CopperTools` marginal labor saving net of smelting+wood labor, divided by `OrePerIngot`).
     - Above `ownSmeltOre`, Band 2 `[ownSmeltOre, ownSmeltOre + MaxExportOreStock]` holds a **surplus export reservation price** `oreExtractLabor * price * ExportReservationDiscount` with **`Floor = ownSmeltOre`** (so arid highland mines with `ownSmeltOre == 0` and mined `CopperOre > 0` offer 100% of their ore at `0.65 * miningCost` to wood-rich valley smelters!).
  2. **`"CopperIngots"`:**
     - Own demand (requires `CopperWorking`): `ownIngotNeed = Math.Max(0, TargetCopperTools - Held(CopperTools)) * IngotsPerCopperTool + lastTurnIngotsConsumed * 0.5`.
     - Reference benchmark ingot labor: `V_ref(c) = price * (OrePerIngot / 4.0 + WoodFuelPerIngot / 4.0 + 1.0 / (SmeltingOutputPerBaseDays * 4.0))` (`~2.5 * price`).
     - Band 1 `[0, ownIngotNeed]`: valued at `ownIngotValue = 2.2 * V_ref(c)` (strong domestic casting value).
     - Band 2 `[ownIngotNeed, ownIngotNeed + MaxExportIngotStock]`: **producer export reservation band** valued at `ExportReservationDiscount * makeCostIngot(c)` (`0.65 * makeCost`), with **`Floor = ownIngotNeed`**! Thus smelting hubs with surplus ingots above `ownIngotNeed` immediately offer them for trade at real physical cost (without needing `TradeExportLabourShare > 0`!).
     - Non-`CopperWorking` camps: `ownIngotNeed = 0`, `Unpriced` initially — *unless* activated as a Relay Hub in §7.4!
  3. **`"CopperTools"`:**
     - Active for **all** Neolithic camps when `Chalcolithic.Enabled` (even before mastering `CopperWorking`, so alluvial valleys can buy finished axes/hooks and absorb metallurgy via `CopperTradeDiffusion`!).
     - Target `T_tools = CopperEconomy.TargetCopperTools(w, c, years, c.Population)` (`Clamp(pop * 0.08, 2, 48)`).
     - Marginal first-unit value `V_tool = 3.2 * V_ref(c)` (reflecting `12–18` output capacity + builder/craft/wood/fishing speed gains), `ExponentialCurve(V_tool, T_tools, n.ValueCurveSteepness)` with `Floor = T_tools`.
- Extend `Trade.LastMaterialUse` (`Trade.cs:672-683`) array from length 4 to 6 (slots 4 = `CopperOre` consumed, 5 = `CopperIngots` consumed from `ProductionReceipt`).

### 7.3 River & Sailing Corridor Reach (`O(1)` Lookup + Bounded Corridor Contacts)
1. **`TradeCorridorIndex` (lazy `[NonSerialized]` on `WorldState`, built once from immutable `WorldState.Rivers` & `WorldState.Tiles`):**
   - **River Basins (`int[] riverBasinByTile`):** Union-Find or downstream root walk over `WorldState.Rivers` (`O(Rivers.Count)` once). Every land tile `t` with `tile.River` (or adjacent to a `RiverEdge` with `Flow > 0`) maps to its root river-mouth vertex ID (`>= 0`); non-river tiles map to `-1`.
   - **Coastal Sea Components (`int[] seaComponentByTile` for water tiles; compact per-land-tile `int primarySea` + optional secondary sea):** Flood-fill `Shallows` + `Ocean` tiles once (`O(WaterTiles)` once, skipping `Lake`!). Each coastal land tile touching `Shallows` stores the connected sea component ID(s) of its adjacent `Shallows` neighbors.
   - **Pair corridor query (`O(1)`):** Given camp `c` and partner tile `kTile` at hex distance `d`:
     - `sameRiver = riverBasinByTile[c.Tile] >= 0 && riverBasinByTile[c.Tile] == riverBasinByTile[kTile]`.
     - `sameSea = FishingEconomy.SailingEnabled(w, c) && SharesSeaComponent(c.Tile, kTile)` (also allow if partner `p` has `SailingEnabled`!).
     - Effective max range:
       ```csharp
       long baseRange = (long)cfg.TradeRange + CivicGovernance.ExtraTradeRange(w, c);
       long riverRange = sameRiver ? baseRange + ch.RiverTradeRangeBonus : baseRange;
       long seaRange = sameSea ? baseRange + ch.SailingTradeRangeBonus : baseRange;
       long allowedRange = Math.Max(riverRange, seaRange);
       ```
     - Effective transport cost inside `Trade.Respond` (`Trade.cs:879`):
       ```csharp
       double mult = 1.0;
       if (x.RiverCorridor) mult = Math.Min(mult, ch.RiverTransportCostMultiplier);
       if (x.SailingCorridor) mult = Math.Min(mult, ch.SailingTransportCostMultiplier);
       double transport = Math.Min(1.0, cfg.TradeDistanceCostPerHex * x.Distance * mult);
       ```
       *(Carry `bool RiverCorridor, SailingCorridor;` on private `Requisition` struct at `Trade.cs:861`.)*
2. **Bounded Corridor Contact Sightings (`ContactKnowledge.EndTurn`, `ContactKnowledge.cs:218-243`, ONLY when `CopperEconomy.Enabled(w)`):**
   - So river neighbors (up to `14` hexes) and Archipelago Sailing islands (up to `14` hexes across water) actually enter `ContactMemory` without `O(camps²)` scans or fog-of-war terrain leaks:
     - **River walk (`O(RiverContactRange)`):** If `c.Tile` borders a `RiverEdge`, walk up to `ch.RiverContactRange` (`14`) connected river edges upstream/downstream via vertex adjacency (strictly bounded at `<= 40` edges visited), recording `Sighting` for any foreign camp found in `campsByTile` on `edge.TileA` or `edge.TileB`.
     - **Coastal Sailing walk (`O(MaxCoastalVisit)`):** If `FishingEconomy.SailingEnabled(w, c)` and `c.Tile` borders `Shallows`, run a bounded BFS over `Shallows` and `Ocean` within `hexDist <= ch.SailingContactRange` (`14`), hard-capped at `MaxCoastalVisit = 96` water tiles visited, checking adjacent land tiles in `campsByTile` for foreign camps.
   - Records ONLY `SettlementContact` (ID, owner, tile, turn — identical to existing `Sighting`); NEVER reveals hidden terrain, ecology, or private stocks.

### 7.4 Bounded Multi-Hop Intermediary Hub Arbitrage (`Trade.PlanOrdinary`, `O(camps)`)
Executes inside `Trade.PlanOrdinary` (`Trade.cs:952-954`, right after base `Value(...)` and `Offers(...)` are computed for `participants`, ONLY when `CopperEconomy.Enabled(cfg) && cfg.Chalcolithic.RelayArbitrageEnabled`):

1. **Partner adjacency (already computed):** Reuse `partnersOf` (and symmetrize `UndirectedNeighbors[campId]` from `partnersOf`, degree `<= 2 * maxReqs`). Zero new contact scans.
2. **Public boolean signals (observation-safe):**
   - `supplyHop[x]` = `0` if `offers[x][(int)TradeGood.CopperIngots]` (direct supplier), else `int.MaxValue`.
   - `demandHop[x]` = `0` if `byCamp[x].Active[(int)TradeGood.CopperIngots] && !offers[x][(int)TradeGood.CopperIngots] && byCamp[x].Gain(TradeGood.CopperIngots, 1.0) > 1e-9` (direct end-user buyer; OR wants `CopperTools` and has `CopperWorking`), else `int.MaxValue`.
3. **Bounded `RelayMaxHops` (`2`) propagation sweeps (`O(participants * K * RelayMaxHops)`):**
   - For `step = 1 .. ch.RelayMaxHops`:
     - Update `nextSupplyHop[h] = min(supplyHop[h], min_{n in N(h)} supplyHop[n] + 1)` and `nextDemandHop[h] = min(demandHop[h], min_{n in N(h)} demandHop[n] + 1)`.
4. **Relay Hub qualification & Lyapunov valuation:**
   - Camp `h` qualifies as a **Copper Ingot Relay Hub** at downstream hop distance `dHop = demandHop[h]` iff:
     - `1 <= dHop <= ch.RelayMaxHops`, AND
     - `supplyHop[h] <= ch.RelayMaxHops` (connected to a copper supply path), AND
     - `h` has at least one neighbor `s` with `supplyHop[s] < supplyHop[h]` (or `supplyHop[s] == 0`) AND a **distinct** neighbor `d != s` with `demandHop[d] == dHop - 1`, AND
     - `h` has lagged `LabourPrice > 0`.
   - **Curve extension for qualifying hub `h`:**
     - `relayCap = ch.RelayBufferMax * Numbers.Clamp(camp.Population / 40.0, 0.25, 1.0)`.
     - `relayPrice = V_ref(h) * ch.RelayBuyFactor * Math.Pow(ch.RelayHopDecay, dHop - 1)` (e.g., Hop-1 hub `1.25 * V_ref`, Hop-2 hub `1.125 * V_ref`).
     - Enable `byCamp[h].Active[(int)TradeGood.CopperIngots] = true` (even if `h` lacks `CopperWorking`, with `ownFloor = 0`!).
     - Replace `byCamp[h].Curves[(int)TradeGood.CopperIngots]` with a 2-band `BandCurve`:
       - `[0, ownFloor]` at `ownIngotValue` (if `ownFloor > 0`),
       - `[ownFloor, ownFloor + relayCap]` at `relayPrice`.
     - **Keep `Floor = ownFloor`!**
       - **Turn `t`:** Hub `h` holds `0` surplus ingots (`Position = ownFloor`) -> buys up to `relayCap` ingots from upstream supplier (`0.65 * makeCost < relayPrice`) in exchange for `Cloth`/`Food`/`Pots`.
       - **Turn `t+1`:** Hub `h` opens with held surplus ingots (`Position = ownFloor + held`, `Floor = ownFloor`) -> `Offers[h][CopperIngots] == true` -> downstream buyer (`2.2–3.2 * V_ref > relayPrice`) buys ingots from `h`, paying hub `h` an authentic arbitrage margin!
     - Recompute `offers[h] = Offers(byCamp[h])` for modified hubs.
   - **Cycle-freedom proof:** Every trade moves ingots strictly upward along the monotone potential `Mine (0.65) < Hop-2 Hub (1.125) < Hop-1 Hub (1.25) < End-User (2.2–3.2)`, plus `Trade.cs:885` forbids two-way flow on the same curve per turn. Zero cycles, zero hoarding, exact `SettleLegs` conservation!

### 7.5 Mining Outpost Daughter Signal (`Fission.cs` & `Agents.cs`)
- **In `Fission.Evaluate` (`Fission.cs:773-805,870-878`):**
  - Active ONLY when `CopperEconomy.Enabled(w, camp)` AND camp has zero/low local radius-1 copper (`localCopper < 25.0`).
  - Gather society-known exposed copper tiles from `MaterialAccessIndex.For(w).KnownBySociety(camp.SocietyId)` where `ResolveMaterial(k) == MaterialId.Copper && k.ObservedBand > 0` (`O(|known|)`, strictly fog-safe — zero undiscovered geology reads!).
  - Candidate tile search scans `w.Map.Radius(camp.Tile, cfg.FissionRadius)` PLUS any known habitable land tiles within `w.Map.Radius(cuTile, 1)` for known copper tiles with `w.Map.Distance(camp.Tile, tile) <= Math.Max(cfg.FissionRadius, ch.MiningOutpostFissionRadius)`.
  - For any candidate `tile` whose radius-1 contains a known copper tile with max band `B` (`1..4`):
    `copperBonus = ch.MiningOutpostSiteBonus * (B / 4.0)` (`<= 0.15`).
  - **Physical Demography Safety Gate:**
    - In `EcologicalSupport` mode (`Fission.cs:791`): apply `copperBonus` ONLY to sites with `d >= 0.85` (habitable water/food viability), and the selected site STILL MUST pass `RelocationAt` (`decision.Accepted` — mover, source, and aggregate gates untouched!).
    - In Shortlist modes (`Fission.cs:870-878`): apply `copperBonus` ONLY when ranking already-`Accepted` sites (`accepted.OrderByDescending(c => score + c.Site.CopperBonus)`).

---

## 8. `DemandControl` & Native AI Integration

### 8.1 `DemandControl.cs` Complete-Bundle Metallurgy Integration
1. **Data structures:**
   - `DemandController.Bundle` (`DemandControl.cs:144-159`): add `public double CopperOre, CopperIngots;` (and sum them in `Bundle.Add`).
   - `DemandController.Allocation` (`DemandControl.cs:220-221`): add `public double AccessibleCopper, PlannedCopperExtraction;` (copied in `ClonePrePhaseAllocation`).
   - `DemandController.PhaseResult` (`DemandControl.cs:235`): add `public Request SmelterBuild;` and `public double ExportCopperOreTarget;`.
   - `ProductionOrder` (`ProductionDemand.cs:1008-1027`): add `internal double SmelterConstruction, ExportCopperOreTarget;`, include `SmelterConstruction > 0` in `HasInfrastructure`, copy both in `CopyForPreparation()`.
2. **Opening tool coverage (`DemandControl.cs:694`):**
   - When `CopperEconomy.Enabled(cfg)`:
     `coverage += Math.Max(0, c.Inventory.CopperTools) * CopperEconomy.OutputsPerCopperTool(w, c);`
   - Keep stone `toolmaking` (`Tools` / `HandTools`) as the general fallback tool route so hybrid stone+copper persists seamlessly.
3. **Complete-bundle metallurgy requests (inside `ExecutePhase`, ONLY when `CopperEconomy.Enabled(w, c)`):**
   - Track `double phaseFreeIngots = Math.Max(0, c.Inventory.CopperIngots - c.TradeExport(CraftGood.CopperSmelting));`
   - Track `double smelterService = CopperEconomy.SmelterService(w, c, years);`
   - **`Craft(CraftGood)` (`DemandControl.cs:514-526`):** populate `b.CopperOre = r.CopperOre; b.CopperIngots = r.CopperIngots;`, and apply `CopperEconomy.ToolSpeedMultiplier(w, c, good)` on Builder/Craft roles when opening `CopperTools > 0`.
   - **Request 1 — Scrap/Ingot Tool Recasting (`ServiceClass.Continuity`):**
     - `targetTools = CopperEconomy.TargetCopperTools(w, c, years, residents)`
     - `missingTools = Math.Max(0, targetTools - c.Inventory.CopperTools)`
     - `fromStockIngots = Math.Min(missingTools, phaseFreeIngots / ch.IngotsPerCopperTool)`
     - If `fromStockIngots > Epsilon`: request `"copper tool recasting"` in `ServiceClass.Continuity` for `CraftGood.CopperTools` (`units = fromStockIngots`), reserving `phaseFreeIngots -= fromStockIngots * ch.IngotsPerCopperTool`. Fast, cheap Toolmaker recasting of circulating scrap!
   - **Request 2 — Smelter Construction (`ServiceClass.Development`, mirroring `kilnBuild` at `DemandControl.cs:1191-1208`):**
     - `smelterDemand = CopperEconomy.SmelterBuildDemand(w, c, years, d.Sources, expCopper)`: requires `c.IsVillage`, `(Inventory(Copper) + Accessible(Copper) > Epsilon)` AND `(Inventory(Wood) + Accessible(Wood) > ch.WoodFuelPerIngot)`. Target capacity scales to `Math.Min(maxFromResources, domesticAnnualIngots + (hasContacts ? exportAnnualIngots : 0)) - SmelterCapacity(w, c, endDays)`, where `exportAnnualIngots` is capped by `ExportIngotCapPerTurn / ReferenceTurnYears` and spare local ore/wood under `WoodFuelSafetyReserveFraction` after recurring domestic smelting.
     - Complete bundle (`SmelterConstruction` + `HousingMaterial`), scored by payback ratio `saving / buildCost` over `SmelterPaybackYears`.
   - **Request 3 — Smelt-and-Cast New Copper Tools (`ServiceClass.Development`):**
     - `newToolsNeed = Math.Max(0, missingTools - fromStockIngots)`
     - Capped by `smelterService / ch.IngotsPerCopperTool` and available ore + wood.
     - Complete bundle: `Craft(CraftGood.CopperTools)` + `WithInput(..., IngotsPerCopperTool, CraftGood.CopperSmelting, ...)` (bundling `CopperOre`, `Wood` fuel, smelting Toolmaker labor, casting Toolmaker labor!).
     - Scored by amortized labor saved per worker-year invested.
   - **Request 4 — Export Surplus Ingot Smelting (`ServiceClass.Development`, lower priority than Request 3):**
     - Requires `smelterService > Epsilon`, at least 1 non-moved contact in `c.People.Memory.Contacts`, held net ingots below `ownIngotNeed + ch.MaxExportIngotStock` (aligned with `Trade.cs`'s domestic `Floor = ownIngotNeed` so large villages with `pop >= 375` still smelt exportable surplus above their own `Floor`), and spare accessible Wood beyond domestic Wood + `WoodFuelSafetyReserveFraction` cap.
     - Requests `CraftGood.CopperSmelting` up to `Math.Min(ch.ExportIngotCapPerTurn, ownIngotNeed + ch.MaxExportIngotStock - netIngots)`.
   - **Request 5 — Export Surplus Ore Mining (`ServiceClass.Development`, for arid/smelter-less ore districts):**
     - Requires local radius-1 `Accessible(MaterialId.Copper) > Epsilon`, at least 1 non-moved contact, and `c.Inventory.CopperOre < ch.MaxExportOreStock`.
     - Requests extraction labor (`Role = ExtractionRole(MaterialId.Copper)`) with `b.CopperOre = 1.0` up to `Math.Min(ch.MaxExportOreStock - c.Inventory.CopperOre, Accessible(MaterialId.Copper) * 0.05)`. Granted amount populates `production.ExportCopperOreTarget`.
4. **`Binding` & Staffing Compiler (`DemandControl.cs:1467-1478,2133-2146,3576-3591`):**
   - Iterate `MaterialEconomy.ActiveMaterials(cfg)` in both `Binding` and staffing compilation.
   - Check `total.CopperOre <= Inventory(MaterialId.Copper) + Accessible(MaterialId.Copper) + Epsilon` (else `"material Copper"`).
   - Check `total.Outputs.TryGetValue(CraftGood.CopperSmelting, out double smeltOut)` against `smelterService + Epsilon` (else `"smelter capacity"`).
   - Check `total.CopperIngots <= phaseFreeIngots + smeltOut + Epsilon` (else `"copper ingots"`).
   - Add `"material Copper"`, `"smelter capacity"`, `"copper ingots"` cases to `Uses(Bundle, string)`.
   - Production order prefix (`DemandControl.cs:3545`): when `CopperEconomy.Enabled(cfg)`, start `order` with `{ CraftGood.CopperSmelting, CraftGood.CopperTools, CraftGood.Tools, CraftGood.HandTools }`.
5. **Pass-2 Automatic Copper Expeditions (`DemandControl.cs:2318-3473`):**
   - Extend `ExpeditionEconomy.ReachableAutomaticCandidates` to accept `double copperShortfall = 0`.
   - In Pass 2 (`DemandControl.cs:2318-2385`), allow a CopperWorking camp with healthy survival food + `maxAutoCrew >= 1` and a known distant exposed Copper site (`HasKnownDistantMaterial`) to evaluate a Copper Ore expedition when `shortCopper > Epsilon` (either blocked Continuity/Development smelting or zero local copper with an active `SmelterSite`/tool target!), valuing delivered `CopperOre` by downstream `CopperTools` labor savings in `EvaluatePlanNetBenefit` & `TryVerifyPass2`.

### 8.2 Native AI (`Agents.cs`)
- **File:** `Assets/_Anthropocene/Simulation/Agents.cs:1239-1293` (`StaticClueScore`):
  - Under `ScoutObjective.MaterialSearch`, add:
    ```csharp
    else if (targetMaterial == MaterialId.Copper)
    {
        if (k.Relief == Relief.Highland || k.Relief == Relief.Mountain) score += 1.5;
        else if (k.Relief == Relief.Hills) score += 1.1;
        if (k.RidgeMask > 0) score += 0.7;
        if (k.ElevationLevel >= 5 && k.ElevationLevel < 10) score += 0.4;
    }
    ```
  - Under `ScoutObjective.SettlementSiteSearch`, when `o.Settlements` has `CopperWorking` and no local copper, add `+0.6` if `k.Id` is within distance 1 of a known `MaterialId.Copper` tile in `o.DiscoveredDistantSources` (strictly observation-safe).
- Existing `TryBuildScoutDispatch` (`Agents.cs:1418`) automatically dispatches Copper prospectors from the new `MaterialSearch(Copper)` `InformationNeed`.

---

## 9. Verification Plan

### 9.1 Fixed Suite: `Tools/Headless/ChalcolithicSliceAChecks.cs` (`--chalcolithic-a-only`)
- Add `<Compile Include="ChalcolithicSliceAChecks.cs" />` to `Tools/Headless/Anthropocene.Headless.csproj`.
- Register CLI switch `if (args.Contains("--chalcolithic-a-only")) { ChalcolithicSliceAChecks.Run(); return 0; }` and fixed suite #85 entry `new ParallelChecks.Entry { Name = "ChalcolithicSliceAChecks", Run = () => ChalcolithicSliceAChecks.Run() }` in `Tools/Headless/Program.cs`.

| # | Test Case | Asserted Invariants |
| --- | --- | --- |
| 1 | `LegacyOptInBitExactness` | World with `Chalcolithic == null` and world with `Chalcolithic = new ChalcolithicSettings { Enabled = false }` produce identical turn outcomes, `Recipes`, `Trade.Eligible(human) == false`, `LegalSites` excluding Copper, and `AgentObservation.SchemaVersion == 32`. |
| 2 | `ConfigAndProfileValidation` | `ChalcolithicOpeningConfig.json` loads cleanly, passes `SimulationConfig.Validate()`, has `NeolithicSailingEnabled`, `Preservation`, `Kilns`, `Expeditions`, `SmoothCalendar`, `Civic`, `Chalcolithic.Enabled == true`; invalid settings (e.g., `RecastRecoveryFraction >= 1`, `ExportReservationDiscount >= RelayBuyFactor * RelayHopDecay^(H-1)`) throw `ArgumentException`. |
| 3 | `CopperWorkingUnlockAndDiffusion` | (a) Domestic discovery requires `KilnFiring` + craft/prospecting practice, succeeds with **zero** ore on map, and immediately enables `ResourceCatalog.Discoverable(Copper)` + Hunter `Prospect` discovery of exposed non-deep copper.<br>(b) Direct copper trade & passive contact diffusion unlock `CopperWorking` on a neighbor without `KilnFiring`, scaling linearly with physical `horizonYears`. |
| 4 | `MetallurgyConservationAndRecasting` | Full loop `Local Extract CopperOre -> Build Smelter -> Smelt CopperIngots -> Cast CopperTools -> Produce Housing/Cloth (wear + 85% recasting)` satisfies exact mass balance `<= 1e-9` across every step, records `CopperToolsConsumed` and `CopperIngotsRecovered`, verifies scrap from `balanceLayer == 1` is NOT spent retroactively in `balanceLayer == 0`, and verifies arsenical-copper mastery ramps effective durability from `12.0` to `18.0`. |
| 5 | `SmoothCalendarDtInvariance` | Smelter capacity/service over 20 physical years matches across `1 × 20 yr`, `2 × 10 yr`, and `4 × 5 yr` turns (`<= 1e-6`); `CopperTools` wear per equipment output is identical across `TurnDays` = 7300, 3650, 1825. |
| 6 | `AridWoodFuelPressure` | Heavy smelting (`WoodFuelPerIngot = 6.0`) in a Low-Wood arid biome measurably depletes local standing Wood stock and caps export smelting via `WoodFuelSafetyReserveFraction`, whereas the same smelting in a High-Wood temperate biome stays sustainably renewed. |
| 7 | `TargetedProductivityAndZeroFarmInflation` | Owning `CopperTools` measurably speeds (1) Builder construction (Housing, Kiln, Smelter, Civic, Sanitation), (2) Craftwork/Textiles/Toolmaking, (3) `Wood` extraction (NOT Stone/Clay/Copper), (4) Fishing catch (`FishingEconomy`), and (5) **wooded** field clearing (`Woodland`/`Forest` build effort). Control fixture proves **zero** change in open-tile `OpenBuild`, `MaintenanceMultiplier`, `HarvestProductivityRates`, `Plough`/`Irrigation`/`CattleTraction` yields, and `HerdingTooling` animal capacity. |
| 8 | `HybridToolkitPersistence` | Copper-bearing farming/herding village continues crafting and consuming stone/wood `FarmTools`, `HerdingTools`, and fallback `HandTools`/`Tools` alongside `CopperTools`. |
| 9 | `FixedSmelterFissionMoveAndSaveRoundtrip` | `Fission.Found` proportionally splits `CopperOre`, `CopperIngots`, `CopperTools` (`<= 1e-9` conservation) while leaving 100% of `WorldState.Smelters` with the parent; moving a camp releases `SmelterSite` (`Camp = -1`); `SaveCodec.Save`/`Load` preserves exact `Fingerprint`, `Smelters`, `CopperOre`/`CopperIngots`, and `CraftExperience["CopperMastery"]` (plus ANTHROPOCENE-11 legacy load stays untouched). |
| 10 | `PlayerZeroTradeAndCorridors` | With `PlayerZeroTradeEnabled`, Player 0 trades symmetrically and observes `OwnTrades` on `SettlementObservation` without leaking foreign trades. River-connected camps trade past overland `TradeRange` (up to `6 + 4 = 10`) at `0.50x` distance cost; Sailing-enabled coastal islands trade across sea channels (up to `6 + 6 = 12`) at `0.45x` distance cost and discover corridor contacts via `ContactKnowledge.EndTurn`. |
| 11 | `BoundedMultiHopHubArbitrage` | 3-camp chain `A (Highland Mine+Smelter) --5--> B (Hub) --5--> C (Alluvial Valley, 10 hexes from A, out of direct range)` and 4-camp chain `A -- B1 -- B2 -- C`: over 2–3 turns, `CopperIngots` flow strictly `A -> B -> C` in exchange for `Cloth`/`Food`, conserving total world metal to `<= 1e-9`, keeping hub buffer `<= RelayBufferMax`, and exhibiting **zero** reverse ping-pong flows. |
| 12 | `DistantCopperExpeditionAndMiningFission` | (a) CopperWorking village with no local copper emits `MaterialSearch(Copper)`, discovers distant exposed copper via `Prospect`, and extracts `CopperOre` via both `Target` and `DemandControl` `Automatic` `Perform Expedition` (exact finite-source conservation).<br>(b) Crowded CopperWorking camp with discovered habitable copper site prefers mining-adjacent daughter site only when Physical Demography `decision.Accepted` passes. |
| 13 | `DeterminismAndParallelInvariance` | Sequential (`PhaseExecution.Sequential`) vs parallel (`PhaseExecution.Desktop`) multi-turn Chalcolithic run produces bit-identical `SaveCodec.Fingerprint` and `TurnRecord` receipts; save/load mid-run matches continuous run bit-identically. |

### 9.2 Multi-Seed Native Heuristic Sweep & Scale Gate
Run native heuristic playthroughs on `ChalcolithicOpeningConfig.json` across at least 3 `Continents` seeds and 2 `Archipelagos` seeds (15–25 turns post-Neolithic) plus a 3,000-camp stress check, reporting:
- `%` of Neolithic societies discovering `CopperWorking` (domestic vs diffusion split),
- Number of active smelters, `CopperOre`/`CopperIngots`/`CopperTools` flows, and ratio of recast scrap to newly smelted ingots,
- Highland–lowland & multi-hop relay copper trade volume (including island transfers on `Archipelagos`),
- Arid vs temperate local `Wood` depletion delta under smelting,
- Stone (`HandTools`+`Tools`+`FarmTools`) vs `CopperTools` hybrid usage share,
- Paired farm-yield control confirming zero artificial crop/herd yield inflation,
- Runtime overhead: `< 10%` median turn-resolution time increase at 3,000+ camps vs `AnnualLandFoodOpeningConfig.json`, zero `O(C^2)` regressions.

---

## 10. File Ownership & Touchpoint Map for Implementation Workers

| File | Exact Changes |
| --- | --- |
| `Assets/_Anthropocene/Simulation/CopperEconomy.cs` *(new)* | `ChalcolithicSettings`, `SmelterSite`, `TradeCorridorIndex`, `CopperEconomy` (gates, unlock/diffusion, mastery, smelter capacity/service/commit/release/validate, output-based wear/recasting, targeted utility coverage & multipliers, build demand, target tools). |
| `Assets/_Anthropocene/Simulation/Model.cs` | `SimulationConfig.Chalcolithic` + `[OnDeserializing]` reset + `Validate()`; `CampInventory.CopperOre`/`CopperIngots`; `Camp.SmelterServiceUsed`; `WorldState.Smelters` + `[NonSerialized] TradeCorridors`. |
| `Assets/_Anthropocene/Simulation/MaterialAccessIndex.cs` | Populate `totals` for all `body.Components` materials (incl. `Copper`); pick exposed non-deep site in `Sites(tile)`. |
| `Assets/_Anthropocene/Simulation/MaterialEconomy.cs` | `ChalcolithicMaterials`, `ActiveMaterials`, `IsExtractable`, `Inventory`/`Specialist` Copper support, `KnownSources`/`ExtractKnown` (with Woodcutting wear)/`Gather` (with `ExportCopperOreTarget`)/`Forecast` (with ore/ingot/smelter limits). |
| `Assets/_Anthropocene/Simulation/NeolithicProduction.cs` | Append `SmelterConstruction`, `CopperSmelting`, `CopperTools` to `CraftGood`; `CraftRecipe.CopperOre`/`CopperIngots`; `ProductionReceipt.CopperOre`/`CopperIngots`/`CopperIngotsRecovered`; `ToolCoverageBudget` Chalcolithic output-wear & targeted multipliers; `Recipes`/`Stock`/`Priority`/`RecipeAvailable`/`Produce` (layer-0 smelting->tools, layer-1 recasting)/`CommitSmelter`; `InfrastructureGoods`. |
| `Assets/_Anthropocene/Simulation/SpecialistProductivity.cs` | Targeted `CopperWoodcuttingMultiplier` (`MaterialId.Wood` only) and `CopperToolmakingMultiplier` (`HandTools`/`Tools`). |
| `Assets/_Anthropocene/Simulation/FishingEconomy.cs` & `TurnHorizonResources.cs` | Compose `CopperEconomy.FishingHookMultiplier` in `BuildAccess`/`PreparePlan`; charge conserved fishing copper-hook wear + recasting in `TurnHorizonResources`. |
| `Assets/_Anthropocene/Simulation/CultivationEconomy.cs` | Targeted wooded-tile clearing overhead reduction (`BuildMultiplier`) + conserved wooded-clearing wear in `CommitHorizonExpansion`/`Expand`; zero open-tile/maintenance/harvest changes. |
| `Assets/_Anthropocene/Simulation/ExpeditionEconomy.cs` | `IsExpeditionMaterial` Copper gating, `Resolve` CopperOre delivery, `ComputeInformationNeeds` `MaterialSearch(Copper)`, `RecordProspecting` hook. |
| `Assets/_Anthropocene/Simulation/Trade.cs` | Player 0 parity gate; append `CopperOre`/`CopperIngots`/`CopperTools` to `TradeGood` & `Registry` + `Builders`; river/Sailing range & transport cost; bounded `RelayMaxHops` intermediary hub arbitrage; `CopperEconomy.RecordTradeDiffusion` in `Finish`. |
| `Assets/_Anthropocene/Simulation/ContactKnowledge.cs` | Bounded river-walk & coastal-Sailing corridor sightings in `EndTurn` when Chalcolithic enabled. |
| `Assets/_Anthropocene/Simulation/DemandControl.cs` & `ProductionDemand.cs` | Complete-bundle metallurgy requests (Continuity recasting, Development smelter/cast/export smelting/export mining), `ProductionOrder.SmelterConstruction`/`ExportCopperOreTarget`, Pass-2 automatic Copper expeditions. |
| `Assets/_Anthropocene/Simulation/EconomicPlanner.cs` | Copy `CopperOre`/`CopperIngots` in `Preview` (`c.Inventory.Copy()`). |
| `Assets/_Anthropocene/Simulation/Fission.cs` & `Agents.cs` | Bounded mining-outpost site bonus (strictly gated by `decision.Accepted`); highland/ridge copper scout clues in `StaticClueScore`. |
| `Assets/_Anthropocene/Simulation/TurnResolver.cs` & `SaveCodec.cs` | `Move` -> `CopperEconomy.ReleaseAbandoned`; `Resolve` -> `CopperEconomy.Close`; `Invariants` -> `IsExtractable` + `CopperEconomy.Validate`; `SaveCodec` canonical `Smelters` copy/fingerprint/validate. |
| `Assets/_Anthropocene/Simulation/PlanningIndex.cs` & `ObservationContract.cs` | Additive copper & `OwnTrades` fields on `SettlementObservation` / `ObservedSettlementDto` (preserving `SchemaVersion = 32`). |
| `Assets/_Anthropocene/Scripts/Runtime/Presentation/OpeningGame.cs` & `Assets/_Anthropocene/Resources/ChalcolithicOpeningConfig.json` | Unity `JsonUtility` regex guard for `Chalcolithic` (+ `Preservation`/`Kilns`), `--anthropocene-chalcolithic` / `--chalcolithic` flags, and full Slice A opening profile JSON. |
| `Tools/Headless/ChalcolithicSliceAChecks.cs`, `Program.cs`, `Anthropocene.Headless.csproj` | Fixed suite #85 (`--chalcolithic-a-only`) verifying all 13 test categories above. |
