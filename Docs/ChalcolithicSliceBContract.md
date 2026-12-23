# Anthropocene — Chalcolithic Slice B Technical Contract
**Baseline & Copper Warfare, Three-Pillar Settlement Military, Fortifications, Duration-Safe Raiding, Conserved Captives & Martial Ethos (`M`)**

**Status:** Normative technical contract for Slice B implementation (branch `features/chalcolithic-copper-polities`, stacked directly on Slice A [ChalcolithicSliceAContract.md](ChalcolithicSliceAContract.md)).  
**Conceptual parent:** [ChalcolithicConceptualPlan.md](ChalcolithicConceptualPlan.md) (§2 and §4).  
**Contract dependencies:** `AGENTS.md` (Anthropocene Engineering Doctrine), [TurnResolutionPasses.md](TurnResolutionPasses.md), [DemographyQoLContract-v1.1.md](DemographyQoLContract-v1.1.md), [CivicGovernance.md](CivicGovernance.md), [ContactKnowledge.md](ContactKnowledge.md), [EconomicControlContract.md](EconomicControlContract.md), [ChalcolithicSliceAContract.md](ChalcolithicSliceAContract.md).  
**Language constraint:** `Tools/Headless/Anthropocene.Headless.csproj` targets `net8.0` with `<LangVersion>9</LangVersion>` and `<EnableDefaultCompileItems>false</EnableDefaultCompileItems>`. All simulation files under `Assets/_Anthropocene/Simulation/*.cs` and test files under `Tools/Headless/*.cs` MUST use valid C# 9 syntax (block-scoped namespaces, no collection expressions, no primary constructors, no `required` members).

---

## 1. Engineering Doctrine Compliance Header

| Doctrine Dimension | Slice B Commitment |
| --- | --- |
| **Authoritative State** | 1. `ChalcolithicSettings.WarfareEnabled` (`[OptionalField] bool`, default `false` in code, `true` in `ChalcolithicOpeningConfig.json` once Slice B lands) plus all validated Slice B parameters inside `SimulationConfig.Chalcolithic`.<br>2. `CampInventory.CopperWeapons` (`[OptionalField] double`, default `0`) — portable, proportionally split on fission via `Fission.InventoryFields`, recastable at `RecastRecoveryFraction = 0.85` into `CopperIngots`.<br>3. `WorldState.Fortifications` (`[OptionalField] Dictionary<int, FortificationSite>`, tile-keyed, mirroring `WorldState.Kilns`/`Weirs`/`Smelters`). **NEVER on `CampInventory`.**<br>4. Direct `[OptionalField]` state on `Camp` (**NEVER on `CampInventory`**): `CivicMartialEthos` ($M \in [-1, +1]$), `LastEnvironmentalMartialEthos` ($M_{\text{env}} \in [-1, +1]$), `MartialFocus` (`Auto`/`Conciliatory`/`Martial`), `SecurityPosture` (`Normal`/`Alert`/`MartialAusterity`), `RecentRaidExposure`, `RecentMilitaryOutcome`, `Captives` (`int`, $0 \le \text{Captives} \le \text{Population}$), `CaptiveAssimilationRemainder`, `CaptiveEscapeRemainder`, `CaptiveOrigins` (sparse `List<CaptiveOrigin>`, cap `8`), `PredatorReputation` ($\in [0, 1]$), `PatronReputation` ($\in [0, 1]$).<br>5. `SettlementContact` dated qualitative intel fields (`[OptionalField] int`: `IntelTurn`, `SizeBand`, `FortificationBand`, `MilitaryBand`, `CopperArmingBand`, `WealthBand`, `PredatorBand`, `PatronBand`, `PolityId`).<br>6. `TurnRecord.Raids` (`[OptionalField] List<RaidReport>`, `null` when warfare disabled or no raids).<br>7. New workforce role constant `WorkforceRoles.Retinue` in `WorkforceRoles.All` ONLY (**strictly excluded from `WorkforceRoles.Specialists` and `WorkforceRoles.Extractors`**). |
| **Transient (Non-Authoritative) State** | On `Camp`: `[NonSerialized] internal double PendingWarfareMortalityRate;`, `ActiveFortificationCapital`, `ActiveFortificationTier`, `UseActiveFortification`, `MobilizedMilitia`. On `PreparedTurn`: `List<RaidPlan> Raids`. On `ProductionOrder`: `FortificationOrder Fortification`. Reuses `WorldState.TradeCorridors` (`TradeCorridorIndex`) from Slice A. Never saved or fingerprinted. |
| **Temporal Abstraction (`SmoothCalendar` Safety)** | **Strictly `O(1)` in elapsed turn duration `dt`.** Zero tactical combat rounds, zero hex-by-hex warband marching, zero `O(dt / timestep)` loops.<br>- **Fortification upkeep & decay:** Semigroup-exact `CivicGovernance.RetainCapital` exponential law (`1×20yr == 4×5yr == 20×1yr == 7300×1d` to `< 1e-13`).<br>- **Martial Ethos (`M`):** Semigroup-exact 3-region piecewise-affine analytical solver for PR #53's reversible-hysteresis ODE (`1×20yr == 4×5yr == 20×1yr` to `< 1e-12`, max 3 segment steps, zero allocations).<br>- **Raiding & combat:** All raid loot, capture, destruction, and weapon-wear fractions use continuous annual hazard integrals `1 - exp(-r * dt)`, and combat deaths supply annual mortality rates `d_war [yr^-1]` directly to `PhysicalDemography` (so shorter `SmoothCalendar` turns never trigger a raid-frequency explosion!).<br>- **Captive escape & assimilation:** Continuous annual hazard integrals `1 - exp(-r * dt)` with persisted fractional remainders so short turns stay smooth and unbiased.<br>- **EMAs (`RecentRaidExposure`, `RecentMilitaryOutcome`, `PredatorReputation`, `PatronReputation`):** Exact exponential `CivicGovernance.Relax`. |
| **Computational Scaling (Current, 3,000+ Camps, RL)** | Let $C$ = live camps, $R_{\text{raids}} \le C$ = active raid orders, $K_{\text{con}}$ = bounded local contacts per camp (typically $\le 12$), $B_{\text{raid}} = \text{BaseRaidRange} \le 5$ (radius-5 disk $\le 91$ tiles).<br>- Overland ruggedness reachability (`WarfareEconomy.OverlandDistance`): bounded Dijkstra within hex radius `BaseRaidRange` (`<= 91` tiles), invoked ONLY for non-corridor pairs with `hexDist <= BaseRaidRange` and cached per `(originTile, targetTile)` per turn (`O(C * K_con)` with tiny constant; zero map-wide `TerrainMetrics.Build`!).<br>- River & Sailing corridor reach: `O(1)` lookup on Slice A's `TradeCorridorIndex`.<br>- `ResolveRaids`: `O(R_raids)` canonical evaluation and commit.<br>- `CommitPostDemography` (captures, escapes, assimilation) & `WarfareEconomy.Close` (`M` evolution, reputation EMAs, site cleanup): `O(C * K_con)` single linear pass (`< 0.4 ms` at 3,000 camps).<br>- `DemandControl` military requests: constant `3` Continuity + `3` Development requests per active camp.<br>- Memory footprint: ~120 bytes/camp scalar fields + sparse `Fortifications` (`<= C` entries); **zero per-tile bytes** (`Tile` stays `365 bytes/tile`).<br>**Zero `O(C^2)` global scans. Zero per-person loops. Target overhead `< 8%` at 3,000+ camps.** |
| **RL & Observation Safety** | Unified agent boundary (`ActionContract.cs`, `ObservationContract.cs`, `Agents.cs`): Human Player 0, Native AI, and RL share identical `OrderKind`s (`MartialFocus`, `SecurityPosture`, `LaunchRaid`) and identical dated qualitative intelligence bands on `ObservedContactDto`. **Internal `CivicMartialEthos (M)` is NEVER exposed on foreign contacts**; neighbors see only dated behavioral `PredatorBand`/`PatronBand` and coarse `SizeBand`/`FortificationBand`/`MilitaryBand`/`CopperArmingBand`/`WealthBand`. Defender `Prepare` NEVER peeks at incoming same-turn `LaunchRaid` orders. **`AgentObservation.SchemaVersion` stays `32`** via strictly additive default-zero DTO fields, keeping all 85 existing fixed suites 100% untouched. |
| **Rejected Architectures** | 1. **Storing `FortificationSite` or `Captives` on `CampInventory`** (`Fission.InventoryFields` splits all `CampInventory` doubles by reflection; fixed walls and unfree cohorts must stay with the parent settlement).<br>2. **Adding `WorkforceRoles.Retinue` to `WorkforceRoles.Specialists`** (`Specialists` is iterated as crafting/manufacturing roles in `MaterialEconomy.Forecast`, `NeolithicProduction`, `ProductionDemand`, and multiple fixed tests).<br>3. **Storing `Captives` outside `Camp.Population`** (would duplicate physical food/clothing/housing/crowding/disease accounting and break `TurnResolver.Invariants` conservation checks).<br>4. **Applying raid deaths directly to `Camp.Population` before `SustainGeneration`** (violates `GenerationalEconomy.cs:1192` cohort lock and bypasses `PhysicalDemography` cause-specific accounting).<br>5. **Applying raid deaths through pool-wide `PhysicalDemography.AdditionalMortality` onto detached hunters** (distant scouting hunters would suffer home-raid casualties; solved via per-cohort `DemographicCohortInput.AdditionalMortality`).<br>6. **Fixed per-order raid loot/deaths independent of `dt`** (would allow `20x` raiding lethality when `SmoothCalendar` compresses turns from `20 yr` to `1 yr`).<br>7. **Hex-by-hex tactical warbands or multi-round siege loops** (violates analytical turn-horizon abstraction).<br>8. **Triggering `TerrainMetrics.Build` across the full map for raid ruggedness** (unnecessary `Width * Height` pass; local `Tile.Relief` bounded Dijkstra within `BaseRaidRange` is exact and strictly local).<br>9. **Exposing raw internal `M` to foreign observers or gating baseline warfare behind `CopperWorking`**. |
| **Validation Strategy** | 1. Legacy (`Chalcolithic == null`) and Slice-A-only (`Chalcolithic.Enabled == true, WarfareEnabled == false`) bit-exactness across all 85 existing fixed suites.<br>2. Dedicated deterministic suite `Tools/Headless/ChalcolithicSliceBChecks.cs` (`--chalcolithic-b-only`, registered as fixed suite #86) covering 15 test categories: opt-in parity, config/Slice-A save migration, baseline Neolithic vs Copper warfare, 3-pillar combat & fortification deterrence, `SmoothCalendar` `dt`-invariance (`M` ODE, walls, raids, captives), strict population/captive/livestock/copper-mass/food conservation (`<= 1e-9`), detached-hunter casualty isolation, captive labor/stratification/escape/assimilation lifecycle, 4-archetype orthogonal `(P, M)` divergence & hysteresis, symmetric `M` pole trade-offs, dated observation-safe military intel & `SchemaVersion == 32`, `DemandControl` survival sanctity & `MartialAusterity`, unified Player 0/AI/RL orders + flight evasion, SaveCodec roundtrip, and sequential-vs-parallel determinism.<br>3. Multi-seed Continents + Archipelagos native heuristic sweep on `ChalcolithicOpeningConfig.json` confirming broad non-degenerate coexistence (predatory raiders, fortified trade hubs, armed egalitarian frontiers, copper centers — zero mutual-annihilation collapse) + 3,000-camp stress check (`< 8%` overhead). |

---

## 2. Opt-In Gating Inside `ChalcolithicSettings` & Slice-A Save Compatibility

### 2.1 Feature Gate Predicates (`Assets/_Anthropocene/Simulation/WarfareEconomy.cs`)
Slice B lives under the existing `SimulationConfig.Chalcolithic` block (`Model.cs:39`) behind a dedicated sub-flag `WarfareEnabled`:

```csharp
public static bool Enabled(SimulationConfig cfg)
    => cfg?.Chalcolithic != null && cfg.Chalcolithic.Enabled && cfg.Chalcolithic.WarfareEnabled;
public static bool Enabled(WorldState w) => w != null && Enabled(w.Config);
```

- **Default in code:** `WarfareEnabled = false`.
- **Slice-A save backward compatibility (CRITICAL):** Saves serialized under Slice A have `Chalcolithic.Enabled == true` but lack all Slice B `[OptionalField]` members (which `DataContractSerializer` leaves at `0` / `false` because it skips field initializers!).
  - Therefore, `ChalcolithicSettings` MUST define `[System.Runtime.Serialization.OnDeserializing] private void InitializeSliceBDefaults(StreamingContext context)` initializing every Slice B parameter below to its validated default while keeping `WarfareEnabled = false`.
  - Inside `ChalcolithicSettings.Validate(SimulationConfig cfg)`: run Slice B bounds checks ONLY when `WarfareEnabled == true` (so legacy Slice A configs and synthetic partial fixtures stay 100% valid, while any invalid `WarfareEnabled == true` configuration immediately throws `ArgumentException`).
- **100% Bit-Exact Bypass Rule:** Whenever `!WarfareEconomy.Enabled(config)`, every Slice B hook across `NeolithicProduction`, `MaterialEconomy`, `DemandControl`, `Trade`, `CivicGovernance`, `Fission`, `Immigration`, `SocialRelocation`, `ContactKnowledge`, `ActionContract`, `Agents`, `GenerationalEconomy`, `TurnPlanning`, and `TurnResolver` is bypassed cleanly. All 85 existing fixed suites (legacy + Slice A) MUST remain bit-identical and green.
- **Opening Profile (`Assets/_Anthropocene/Resources/ChalcolithicOpeningConfig.json`):** Once Slice B lands and passes all checks, flip `"WarfareEnabled": true` and serialize all Slice B fields below explicitly. Add CLI override `--warfare` in `OpeningGame.cs` (sets `config.Chalcolithic ??= new ChalcolithicSettings { Enabled = true }; config.Chalcolithic.WarfareEnabled = true;`).

### 2.2 `ChalcolithicSettings` Slice B Parameters & `Validate()` Bounds
All fields below are appended to `ChalcolithicSettings` in `Assets/_Anthropocene/Simulation/CopperEconomy.cs` with `[System.Runtime.Serialization.OptionalField]`:

| Field | Default | Units / Semantics | `Validate()` Bounds (when `WarfareEnabled`) |
| --- | --- | --- | --- |
| `WarfareEnabled` | `false` | Master Slice B opt-in gate (default `false` in C#, `true` in `ChalcolithicOpeningConfig.json`). | bool |
| **Copper Weapons & Recasting** | | | |
| `IngotsPerCopperWeapon` | `1.0` | `CopperIngots` consumed per cast `CopperWeapon`. | `> 0`, finite |
| `CopperWeaponOutputPerBaseDays` | `1.0` | Base casting rate (`4.0` weapons/Toolmaker-year). | `> 0`, finite |
| `WeaponsPerRetinue` | `1.0` | `CopperWeapons` per Retinue soldier for full (`1.0`) coverage. | `> 0`, finite |
| `CopperWeaponRetinueBonus` | `0.85` | Combat multiplier gain for copper-armed Retinue (`1.0 -> 1.85×`). | `[0, 3.0]` |
| `ArsenicalWeaponBonus` | `0.25` | Additional combat gain at full `CopperMastery = 1.0` (`1.85 -> 2.10×`). | `[0, 1.5]` |
| `CopperWeaponMilitiaBonus` | `0.40` | Combat multiplier gain for surplus copper-armed Militia (`1.0 -> 1.40×`). | `[0, 2.0]` |
| `WeaponCombatWearPerYear` | `0.06` | Annualized wear hazard on weapons engaged in a raid (85% recast to `CopperIngots`). | `[0, 0.50]` |
| `WeaponPeacetimeWearPerYear` | `0.008` | Annualized peacetime Retinue drill/policing weapon wear (85% recast). | `[0, 0.20]` |
| **Fortification Capital (Tier 1 & Tier 2)** | | | |
| `FortificationTier1PerSqrtPop` | `2.0` | Full Tier-1 (Ditch & Palisade) capital units per $\sqrt{N}$. | `> 0`, finite |
| `FortificationTier2PerSqrtPop` | `4.5` | Full Tier-2 (Mudbrick/Stone Ramparts) capital units per $\sqrt{N}$. | `> Tier1PerSqrtPop`, finite |
| `FortificationTier2MinComplexity` | `0.25` | Minimum `CivicComplexity` (`C`) to unlock Tier-2 Ramparts (alongside `Construction` tech). | `[0, 1.0]` |
| `FortificationTier2NonCivicMinPop` | `120` | Fallback village population for Tier-2 unlock when `Civic` is disabled. | `>= 20` |
| `FortificationTier1DecayPerYear` | `0.030` | Annual exponential decay rate of Tier-1 timber palisade ($t_{1/2} \approx 23.1\text{ yr}$). | `> 0`, finite |
| `FortificationTier2DecayPerYear` | `0.015` | Annual exponential decay rate of Tier-2 mudbrick/stone ramparts ($t_{1/2} \approx 46.2\text{ yr}$). | `> 0`, finite |
| `FortificationBuildBuilderYears` | `1.5` | Builder-years per `1.0` unit of `FortificationConstruction`. | `> 0`, finite |
| `FortificationBuildHousingMaterials` | `0.75` | `HousingMaterial` units per `1.0` unit of `FortificationConstruction`. | `>= 0`, finite |
| `FortificationMaintainBuilderYears` | `0.75` | Builder-years per `1.0` unit of `FortificationMaintenance`. | `> 0`, finite |
| `FortificationMaintainHousingMaterials` | `0.35` | `HousingMaterial` units per `1.0` unit of `FortificationMaintenance`. | `>= 0`, finite |
| `FortificationTier1DefenseBonus` | `0.75` | Full Tier-1 defensive combat multiplier gain (`1.0 -> 1.75×`). | `[0, 3.0]` |
| `FortificationTier2DefenseBonus` | `2.00` | Full Tier-2 defensive combat multiplier gain (`1.0 -> 3.00×`). | `[>= Tier1Bonus, 5.0]` |
| `FortificationTier1GarrisonFloor` | `12.0` | Flat garrison combat floor at full Tier-1 coverage. | `>= 0`, finite |
| `FortificationTier2GarrisonFloor` | `30.0` | Flat garrison combat floor at full Tier-2 coverage. | `>= Tier1Floor`, finite |
| `FortificationPaybackYears` | `40.0` | Amortization window in `DemandControl` wall `PriorityScore`. | `> 0`, finite |
| **Three-Pillar Military & Raiding** | | | |
| `BaseRaidRange` | `5` | Max overland hex distance for raids (checked via bounded ruggedness-weighted path). | `2..12` |
| `RiverRaidRangeBonus` | `3` | Extra hex range along shared river basin (`TradeCorridorIndex`, `5 -> 8`). | `0..12` |
| `SailingRaidRangeBonus` | `4` | Extra hex range across shared sea component with Sailing (`5 -> 9`). | `0..12` |
| `RiverRaidDistanceMultiplier` | `0.55` | Effective projection distance factor along shared river corridor. | `(0, 1.0]` |
| `SailingRaidDistanceMultiplier` | `0.50` | Effective projection distance factor along Sailing sea corridor. | `(0, 1.0]` |
| `RaidProjectionScale` | `5.5` | Projection decay length $D_{\text{proj}}$ in $\rho_{\text{proj}} = \exp(-d_{\text{eff}} / D_{\text{proj}})$. | `> 0`, finite |
| `RaidOverlandFoodDecayScale` | `1.6` | Steep overland grain/food loot decay length ($\exp(-d_{\text{eff}} / 1.6)$). | `> 0`, finite |
| `RaidCorridorFoodDecayScale` | `5.0` | River/Sailing food loot decay length. | `> 0`, finite |
| `RetinueCombatWeight` | `3.2` | Base combat power per full-time `Retinue` soldier (Militia = `1.0`). | `[1.0, 10.0]` |
| `MaxRetinueFraction` | `0.15` | Normal/Alert cap on `Retinue / FreePopulation` (`0.22` under `MartialAusterity`). | `(0, 0.35]` |
| `AusterityMaxRetinueFraction` | `0.22` | Emergency `MartialAusterity` cap on `Retinue / FreePopulation`. | `[MaxRetinueFraction, 0.45]` |
| `RaidMilitiaLaborDutyShare` | `0.20` | Fraction of a mobilized Militia fighter's turn labor lost to campaign duty. | `[0.05, 0.75]` |
| `RaidCarryPerFighter` | `1.2` | Portable goods carry units per raiding fighter (`2.5×` on river/Sailing corridors). | `> 0`, finite |
| `RaidFoodPerCarryUnit` | `12.0` | Food units per carry unit for Priority-4 food looting. | `> 0`, finite |
| `RaidVarianceHalfWidth` | `0.10` | Deterministic keyed combat variance (`[0.90, 1.10]`). | `[0, 0.35]` |
| `RaidHerdLootRatePerYear` | `0.035` | Annualized livestock capture hazard at $\beta_{\text{eff}} = 1$. | `[0, 0.25]` |
| `RaidMaxHerdLootFraction` | `0.55` | Hard per-turn cap on domestic herd fraction stolen in one raid. | `(0, 0.90]` |
| `RaidCaptureRatePerYear` | `0.014` | Annualized captive seizure hazard at $\beta_{\text{eff}} = 1$. | `[0, 0.15]` |
| `RaidMaxCaptureFraction` | `0.25` | Hard per-turn cap on defender surviving population captured in one raid. | `(0, 0.50]` |
| `RaidGoodsLootRatePerYear` | `0.045` | Annualized portable goods loot hazard at $\beta_{\text{eff}} = 1$. | `[0, 0.25]` |
| `RaidDestructionRatePerYear` | `0.025` | Annualized fixed-capital damage & spoilage hazard at $\beta_{\text{eff}} = 1$. | `[0, 0.20]` |
| `RaidMaxDestructionFraction` | `0.45` | Hard per-turn cap on fixed-capital damage fraction per raid. | `(0, 0.80]` |
| `RaidBaseCombatMortalityRate` | `0.012` | Base annual violent combat mortality rate ($\text{yr}^{-1}$) routed via `PhysicalDemography`. | `[0, 0.10]` |
| `RaidMaxMortalityRate` | `0.045` | Upper bound on per-camp annual violent combat mortality rate ($\text{yr}^{-1}$). | `[RaidBaseCombatMortalityRate, 0.20]` |
| **Captives & Unfree Labor** | | | |
| `CaptivesPerGuardRetinue` | `6.5` | Captives policed per `1.0` effective Retinue-equivalent (`g_perCaptive = 1/6.5 ≈ 0.154`). | `> 0`, finite |
| `CaptiveFortificationPolicingReduction` | `0.40` | Max policing reduction from full Fortification coverage (`1 - 0.40 * fortCov`). | `[0, 0.75]` |
| `CaptiveBaseEscapeRatePerYear` | `0.060` | Annual escape hazard when completely unguarded (`0.85` reduction at full policing). | `[0, 0.50]` |
| `CaptiveAssimilationRatePerYear` | `0.025` | Base annual generational assimilation rate into free residents ($t_{1/2} \approx 27.7\text{ yr}$). | `[0, 0.20]` |
| `CaptiveStratificationPush` | `0.30` | Max upward push on `CivicGovernance` $P_{\text{env}}$ at `Captives / Pop >= 0.25`. | `[0, 0.60]` |
| `CaptiveEscapeReturnRange` | `12` | Max hex distance for escaped captives to return to their alive origin camp. | `1..24` |
| `CaptiveEscapeRefugeRange` | `8` | Max hex distance for escaped captives to join nearest alive non-self camp. | `1..20` |
| **Martial Ethos (`M`) & Pole Trade-Offs** | | | |
| `MartialRelaxationRate` | `0.022` | $\lambda_M$ in `AdvanceMartialEthos` ($\text{yr}^{-1}$, $t_{1/2} \approx 31.5\text{ yr}$). | `> 0`, finite |
| `MartialFeedbackStrength` | `0.20` | Reversible hysteresis strength $h_M$ (PR #53 exact ODE, matching `StratificationFeedbackStrength`). | `[0, 0.30]` |
| `MartialFocusSteeringShift` | `0.35` | Steering shift $\Delta M_{\text{focus}}$ for `Conciliatory` (`-0.35`) / `Martial` (`+0.35`); `Auto` = `0.0`. | `[0, 0.75]` |
| `DaughterMartialRetention` | `0.60` | Parent `M` retention on fission daughter (`M_daughter = 0.60 * M_parent`). | `[0, 1.0]` |
| `MartialTradeFrictionScale` | `0.35` | Symmetric trade margin sensitivity to mean `M` (`1 + 0.35 * meanM`, clamped `[0.65, 1.85]`). | `[0, 0.75]` |
| `PredatorTradeFrictionScale` | `0.40` | Extra trade margin penalty from `max(Predator_r, Predator_p)`. | `[0, 1.0]` |
| `MartialImmigrationFriction` | `0.035` | Destination `M` effect on `Immigration` private cost (negative = Pacifistic pull!). | `[0, 0.15]` |
| `PredatorImmigrationFriction` | `0.040` | Destination `PredatorReputation` penalty on `Immigration` private cost. | `[0, 0.20]` |
| `MartialCohesionSensitivity` | `0.08` | Base `M` effect on social cohesion scale (`+8%` calm at $M=-1$, `-8%` at $M=+1$). | `[0, 0.25]` |
| `IdleWarriorFeudPenalty` | `0.14` | Extra cohesion penalty when `M > 0` and Retinue sits idle in peacetime. | `[0, 0.35]` |
| `RaidExposureRelaxationRate` | `0.025` | Annual decay rate for `RecentRaidExposure`, `RecentMilitaryOutcome`, and reputations. | `> 0`, finite |

---

## 3. Authoritative State, Lifecycle & Exact Conservation Equations

### 3.1 `CampInventory.CopperWeapons` (`Model.cs:464`)
Add immediately after `CopperIngots`:
```csharp
[System.Runtime.Serialization.OptionalField] public double CopperWeapons;
```
- **Fission & Invariants:** Automatically split proportionally (`daughter / before`) by `Fission.InventoryFields` (`Fission.cs:110`) and `SocialRelocation.InventoryFields` (`SocialRelocation.cs:563`), and automatically checked finite `>= -1e-8` by `TurnResolver.Invariants` (`TurnResolver.cs:646`). `EconomicPlanner.Preview` (`EconomicPlanner.cs:799`) already clones via `c.Inventory.Copy()`.
- **Extended Global Copper Mass Conservation Identity (ingot-equivalents):**
  $$M(t) = \sum_{c} \left(\frac{\text{CopperOre}_c}{\text{OrePerIngot}} + \text{CopperIngots}_c + \text{CopperTools}_c \cdot \text{IngotsPerCopperTool} + \text{CopperWeapons}_c \cdot \text{IngotsPerCopperWeapon}\right)$$
  Across every turn transition (extraction, smelting, tool/weapon casting, trade, raid looting, fission, tool wear, and combat/peacetime weapon wear+recasting):
  $$M(t_{\text{end}}) - M(t_{\text{start}}) = \frac{\text{OreDelivered}_{\text{total}}}{\text{OrePerIngot}} - (1 - r_{\text{recast}})\left(\text{ToolsWorn}\cdot I_{\text{tool}} + \text{WeaponsWorn}\cdot I_{\text{wep}}\right)$$
  verified to $\le 10^{-9}$!

### 3.2 Fixed Fortification Capital (`WorldState.Fortifications`, NEVER on `CampInventory`!)
Define in `Assets/_Anthropocene/Simulation/WarfareEconomy.cs` (mirroring `KilnSite` & `SmelterSite`):
```csharp
[Serializable]
public sealed class FortificationSite
{
    public int Camp, Tile;
    public int Tier; // 0 = none, 1 = Ditch & Palisade, 2 = Mudbrick / Stone Ramparts
    public double Capital, LastUpdatedDays;
}
```
Add on `WorldState` (`Model.cs:962`, right after `Smelters`):
```csharp
[System.Runtime.Serialization.OptionalField] public Dictionary<int, FortificationSite> Fortifications;
```
- **Tier Unlock Rules:**
  - **Tier 1 (Ditch & Palisade):** Available to **every** Neolithic camp/village whenever `WarfareEconomy.Enabled(w)` — **zero `CopperWorking` requirement**! (`SpecialistOnly = false`, matching `CivicConstruction` bootstrap so pre-`Construction` settlements can dig ditches & palisades).
  - **Tier 2 (Mudbrick / Stone Ramparts):** Unlocked when `c.People.HasTech(NeolithicTech.Construction)` AND (`CivicGovernance.Enabled(cfg) ? c.CivicComplexity >= ch.FortificationTier2MinComplexity : (c.IsVillage && c.Population >= ch.FortificationTier2NonCivicMinPop)`).
- **Required Capital & Coverage (Perimeter Geometry $\propto \sqrt{N}$):**
  $$K_{\text{req},1}(N) = k_1 \sqrt{\max(1, N)}, \qquad K_{\text{req},2}(N) = k_2 \sqrt{\max(1, N)}$$
  $$\text{cov}_{\text{fort}}(w, c) = \begin{cases} 0 & \text{tier} == 0 \\ \operatorname{clamp}\!\left(\dfrac{K_{\text{active}}}{K_{\text{req,tier}}(N)},\; 0,\; 1\right) & \text{tier} \in \{1, 2\} \end{cases}$$
  where `K_active` uses the non-retroactive opening retained capital (`ActiveFortificationCapital`) during current-turn raids (`UseActiveFortification == true`, cleared after `ResolveRaids`/demography, mirroring `ActiveSanitationCapital` at `CivicGovernance.cs:449-451`).
- **Semigroup-Exact `dt`-Invariant Maintenance & Upgrade Commit:**
  - Decay rate: $\delta_1 = 0.030\text{ yr}^{-1}$ (Tier 1), $\delta_2 = 0.015\text{ yr}^{-1}$ (Tier 2).
  - Continuity maintenance target: $u_{\text{target}} = \delta_{\text{tier}} \cdot \min(K_{\text{open}}, K_{\text{req,tier}}(N)) \cdot \Delta t$.
  - Atomic post-Layer-1 commit (`WarfareEconomy.CommitFortification` in `NeolithicProduction.ResolveCampNeolithic`/`FinishCampNeolithic`, outside `if (EconomyEnabled)` so existing walls always decay even when idle):
    1. Retain opening capital via `K_retained = CivicGovernance.RetainCapital(K_open, delta(tier), years, maintPaid)`.
    2. Freeze `c.ActiveFortificationCapital = K_retained; c.ActiveFortificationTier = tier; c.UseActiveFortification = true;` BEFORE `ResolveRaids` so newly built `FortificationConstruction` cannot retroactively shield current-turn raids!
    3. Apply new construction `built`:
       - If `tier == 0 && built > 0`: create site with `Tier = upgradeToTier2 ? 2 : 1`, `Capital = built`.
       - If `tier == 1 && upgradeToTier2 && built > 0`: upgrade site to `Tier = 2` converting existing palisade/ditch earthworks at `0.50` structural credit (`Capital = 0.50 * K_retained + built`).
       - Otherwise (`tier == 1` or `tier == 2`): `Capital = K_retained + built`.
    4. Remove site if `Capital <= 1e-6`.
- **Lifecycle Guarantees:**
  - **Fission (`Fission.Found`):** Parent keeps 100% of `WorldState.Fortifications[parent.Tile]`; daughter starts with `0` fortification at her new tile.
  - **Camp Move (`TurnResolver.Move`, ANY `target != camp.Tile`):** Call `WarfareEconomy.ReleaseAbandoned(w, camp)` setting `site.Camp = -1` (identical to `CopperEconomy.ReleaseAbandoned`). Abandoned walls decay lazily via `LastUpdatedDays` and are replaced cleanly from `retained = 0` if another camp builds there later.
  - **Extinction:** `WarfareEconomy.Close` sets `site.Camp = -1` for any dead/absent camp and prunes sites whose projected capital falls `< 1e-6`.
  - **`SaveCodec`:** Canonicalize `Fortifications = w.Fortifications?.OrderBy(p => p.Key).ToDictionary(p => p.Key, p => p.Value)` in both `CopyWithoutTiles` (`SaveCodec.cs:351`) and `Fingerprint` (`SaveCodec.cs:364`), and call `WarfareEconomy.Validate(world)` in `MigrateGenerationalDefaults` and `TurnResolver.Invariants`.

### 3.3 Martial Ethos (`M ∈ [-1, +1]`) Directly on `Camp` (`Model.cs:617`)
Persisted `[OptionalField]` members on `Camp` (**NEVER on `CampInventory`**):
```csharp
public enum MartialFocus { Auto = 0, Conciliatory = 1, Martial = 2 }
public enum SecurityPosture { Normal = 0, Alert = 1, MartialAusterity = 2 }

[System.Runtime.Serialization.OptionalField] public double CivicMartialEthos;
[System.Runtime.Serialization.OptionalField] public double LastEnvironmentalMartialEthos;
[System.Runtime.Serialization.OptionalField] public MartialFocus MartialFocus;
[System.Runtime.Serialization.OptionalField] public SecurityPosture SecurityPosture;
[System.Runtime.Serialization.OptionalField] public double RecentRaidExposure;
[System.Runtime.Serialization.OptionalField] public double RecentMilitaryOutcome;
[System.Runtime.Serialization.OptionalField] public double PredatorReputation;
[System.Runtime.Serialization.OptionalField] public double PatronReputation;
```

#### Exact Local Physical Drivers of $M_{\text{env}} \in [-1, +1]$ (`O(local)`, Zero Hidden Tags)
Evaluated once per active camp in `WarfareEconomy.Close` (immediately after `CivicGovernance.Close`, so `RecentTradeVolume`, `LastCircumscription`, `CivicStratification`, and `CivicSocialMemory` are fresh) using a single linear-pass transient `WarfareLocalIndex`:
1. **Chronic Raid Exposure & Frontier Threat ($E_{\text{threat}} \in [0, 1]$):**
   - `raidExp = Clamp(c.RecentRaidExposure, 0, 1)` (updated each turn via `Relax(prior, turnRaidSignal / dt, RaidExposureRelaxationRate, dt)` where being raided or raiding adds `0.55 + 0.45 * breachSeverity` annualized over `ReferenceTurnYears`).
   - `predatorNear`: over non-moved foreign contacts in `c.People?.Memory?.Contacts` within `EffectiveRaidRange`, sum `0.50 * (k.PredatorBand / 3.0) + (k.MilitaryBand > ownMilitaryBand ? 0.25 : 0.0)`, clamped `predatorNear = Clamp(sum / 1.5, 0, 1)`.
   - $E_{\text{threat}} = \operatorname{clamp}(0.65\,\text{raidExp} + 0.35\,\text{predatorNear},\; 0,\; 1)$.
2. **Ecological & Sunk-Capital Structure ($E_{\text{eco}} \in [-1, +1]$):**
   - `herdRatio = Clamp(animalsByCamp[c.Id] / (Math.Max(1.0, c.Population) * 1.5), 0, 1)`
   - `cSunk` = immobile capital ratio (same physical formula as `CivicGovernance` Driver 2 `c_sunk`: fixed housing + fields + canals + smelters/kilns relative to total wealth + herds, in `[0, 1]`).
   - `reliefPush = w.Tiles[c.Tile].Relief >= Relief.Mountain ? 0.65 : (w.Tiles[c.Tile].Relief == Relief.Highland ? 0.50 : (w.Tiles[c.Tile].Relief == Relief.Hills ? 0.25 : 0.0))`.
   - `temptation = Clamp(targetTemptation / 2.0, 0, 1)` (over reachable known non-moved unwalled contacts: `+1.0` per `WealthBand >= 3`, `+0.45` per `WealthBand == 2`).
   - `mobileBonus = !c.IsVillage ? 0.22 * (1.0 - cSunk) : 0.0`.
   - `tradeAct = c.RecentTradeVolume / (c.RecentTradeVolume + 0.12 * Math.Max(50.0, c.Population))`.
   - `peace = 1.0 - raidExp`.
   $$E_{\text{eco}} = \operatorname{clamp}\!\Big(0.70\,\text{herdRatio}\,(1 - 0.40\,c_{\text{sunk}}) + 0.45\,\text{reliefPush} + 0.45\,\text{temptation}\,(1 - 0.55\,c_{\text{sunk}}) + \text{mobileBonus} - 0.72\,\text{tradeAct} - 0.55\,c_{\text{sunk}}\,\text{peace},\; -1,\; +1\Big)$$
3. **Military Institutions & Lived History ($E_{\text{inst}} \in [-1, +1]$):**
   - `retinueShare = Clamp(Workers(c, WorkforceRoles.Retinue) / (Math.Max(1.0, c.Population) * 0.12), 0, 1)`
   - `captiveShare = Clamp(c.Captives / (Math.Max(1.0, c.Population) * 0.20), 0, 1)`
   - `victoryBias = Clamp(c.RecentMilitaryOutcome, -1, 1)` (EMA updated toward `+1` on raid victories/successful defenses, `-0.7` on costly defeats/repulses).
   - `coop = CivicCooperation.Signals(c).cooperation` (`[0, 0.30]`, PR #53 diverse trade/migration cooperation).
   $$E_{\text{inst}} = \operatorname{clamp}\!\big(0.42\,\text{retinueShare} + 0.35\,\text{captiveShare} + 0.32\,\text{victoryBias} - 1.50\,\text{coop},\; -1,\; +1\big)$$
4. **Combined Environmental Attractor & Policy Target:**
   $$M_{\text{env}} = \operatorname{clamp}\!\big(0.45\,E_{\text{threat}} + 0.45\,E_{\text{eco}} + 0.28\,E_{\text{inst}},\; -1,\; +1\big)$$
   $$M^* = \operatorname{clamp}\!\big(M_{\text{env}} + \Delta M_{\text{focus}},\; -1,\; +1\big), \qquad \Delta M_{\text{focus}} = \begin{cases} -0.35 & \text{Conciliatory} \\ 0.00 & \text{Auto (zero cliff!)} \\ +0.35 & \text{Martial} \end{cases}$$
5. **Exact Reversible-Hysteresis Analytical ODE (PR #53 Pattern, Semigroup-Exact in `dt`):**
   $$\frac{dM}{dt} = \lambda_M \Big[ M^* - M + h_M (1 - |M^*|) \operatorname{clamp}\!\left(\frac{M}{0.15}, -1, 1\right) \Big]$$
   Implemented in `WarfareEconomy.AdvanceMartialEthos(cfg, currentM, targetM, years)` using the **exact same 3-region piecewise-affine boundary-hit algorithm** as `CivicGovernance.AdvanceStratification` (`CivicGovernance.cs:949-991`) with `width = 0.15`, `rate = ch.MartialRelaxationRate (0.022)`, `strength = ch.MartialFeedbackStrength (0.20)`.
   - **Bistability & Reversal Guarantee:** Matches PR #53 mathematically: under neutral forcing ($M^* = 0$), scarred frontier camps linger near $+0.20$ and long-peaceful valleys linger near $-0.20$ ($|M^*| < (0.20 - 0.15)/(1 + 0.20) \approx 0.0417$); stronger contrary forcing (sustained trade, prolonged peace, chronic raids, or explicit `MartialFocus`) cleanly reverses polarity with zero absorbing traps.
   - **Fission Daughter Dampening (`WarfareEconomy.InitializeDaughterView`):** Called from BOTH `Fission.Found` and `SocialRelocationForecastCache.Daughter`: sets `daughter.CivicMartialEthos = daughter.LastEnvironmentalMartialEthos = Clamp(ch.DaughterMartialRetention * parent.CivicMartialEthos, -1, 1)`, resets `MartialFocus = Auto`, `SecurityPosture = Normal`, `RecentRaidExposure = 0`, `RecentMilitaryOutcome = 0`, `PredatorReputation = 0`, `PatronReputation = 0`, `Captives = 0`, `CaptiveAssimilationRemainder = 0`, `CaptiveEscapeRemainder = 0`, `CaptiveOrigins = null`.

#### Symmetric Pole Trade-Offs of `M ∈ [-1, +1]` (Neither Pole Dominates!)

| Channel | Hook Location | Exact Formula ($M \in [-1, +1]$) | Warlike ($M > 0$) | Pacifistic ($M < 0$) |
| --- | --- | --- | --- | --- |
| **1. Offensive & Defensive Cohesion** | `WarfareEconomy` | Off: `1 + 0.28 * M` (`[0.72, 1.28]`); Def: `1 + 0.18 * M` (`[0.82, 1.18]`, + egalitarian militia `1 + 0.22 * max(0, -P)`) | High raiding morale & unit cohesion | Weaker offensive morale, still resilient behind walls (`>= 0.82×`, NEVER defenseless) |
| **2. Mobilization & Austerity Friction** | `WarfareEconomy`, `NeolithicProduction` | Militia efficiency `1 + 0.20 * M`; `MartialAusterity` QoL multiplier `1 - 0.10 * (1 - 0.55 * M)` (`0.955` at $M=+1$ vs `0.845` at $M=-1$) | Rapid mobilization, low austerity pain | Sluggish mobilization, higher emergency austerity discomfort |
| **3. Deterrence & Domestic Raid Pushback** | `WarfareEconomy`, `Agents` | Deterrence signal `1 + 0.20 * M`; captive/raid cohesion penalty scaled by `(1 - 0.50 * M)` | Credible threat deterrence, low domestic pushback | Relies on walls/trade/allies rather than menace |
| **4. Trade Bargaining Friction** | `Trade.Respond` (`Trade.cs:876`) | `margin *= Clamp(1 + 0.35 * 0.5 * (M_r + M_p) + 0.40 * max(Pred_r, Pred_p), 0.65, 1.85)` | Higher trade margin (+35%..+85%) shrinks deals | **Lower trade margin (-35%)** unlocks deeper trade corridors! |
| **5. Peaceful Immigration Pull** | `Immigration.PolicyFor` (`Immigration.cs:234`) | `privateCost += 0.035 * dest.CivicMartialEthos + 0.040 * dest.PredatorReputation` | Higher migration barrier | **Stronger immigration magnet** (-0.035 cost!) |
| **6. Captive Assimilation Speed** | `WarfareEconomy.CommitPostDemography` | $r_{\text{assim}}(M) = 0.025 \cdot (1 - 0.50\,M)$ | Slower assimilation ($0.0125/\text{yr}$, longer policing cost) | Faster integration ($0.0375/\text{yr}$) |
| **7. Civic Cohesion & Idle Warrior Feuds** | `NeolithicProduction.SocialCohesion` | `WarfareEconomy.CohesionMultiplier(w, c) = Clamp(1 - 0.08 * M - 0.14 * max(0, M) * idleRetinueShare * (1 - raidExp) - captiveFriction, 0.75, 1.12)` | Peacetime idle warrior feud/crowding friction | **Calmer civic cohesion (+8%)** supporting larger peaceful towns |
| **8. Slice C Cooperative Trust Seam** | `WarfareEconomy.CooperativeTrustFactor` | `Clamp(1 - 0.25 * M - 0.45 * PredatorReputation + 0.25 * PatronReputation, 0.20, 1.40)` | Harder voluntary league/patron formation | Easier peer confederacies & patronage |

### 3.4 Conserved `Captives` Cohort & Exact `TurnResolver.Invariants` Population Conservation
Persisted `[OptionalField]` fields directly on `Camp` (`Model.cs:618`):
```csharp
[Serializable]
public sealed class CaptiveOrigin
{
    public int OriginCamp, Count;
    public CaptiveOrigin Copy() => new CaptiveOrigin { OriginCamp = OriginCamp, Count = Count };
}

[System.Runtime.Serialization.OptionalField] public int Captives;
[System.Runtime.Serialization.OptionalField] public double CaptiveAssimilationRemainder;
[System.Runtime.Serialization.OptionalField] public double CaptiveEscapeRemainder;
[System.Runtime.Serialization.OptionalField] public List<CaptiveOrigin> CaptiveOrigins; // sparse, max 8 entries, null when empty
```

- **Fundamental Representation Invariant (ALWAYS enforced in `TurnResolver.Invariants` & `SaveCodec`):**
  $$0 \le c.\text{Captives} \le c.\text{Population}, \qquad \text{FreePopulation}(c) = c.\text{Population} - c.\text{Captives}$$
  $$\sum_{o \in c.\text{CaptiveOrigins}} o.\text{Count} \le c.\text{Captives}, \qquad |c.\text{CaptiveOrigins}| \le 8, \qquad \text{distinct } o.\text{OriginCamp} \ge 0$$
- **Shared Physical Ledgers (Zero Duplication):** Because `Captives` is a strict sub-count of `Camp.Population`, captives automatically share the camp's physical food meals, clothing coverage, housing capacity, crowding density, disease density, and births/deaths inside `PhysicalDemography`!
- **Labor Assignment & Role Restrictions:**
  - Captives CAN work labor-intensive roles (`Gatherer`, `Farmer`, `Stonecutter` [mining], `ClayMiner`, `Woodcutter`, `Builder`, `Weaver`, `Craftsperson`, `Herder`, `Fisher`) through existing `PopulationLedger`.
  - Captives CANNOT hold free-only leadership/armed roles or be dispatched as free hunters:
    $$\text{Workers}(c, \text{Steward}) + \text{Workers}(c, \text{Retinue}) \le \text{FreePopulation}(c)$$
    and `OrderKind.Dispatch` (`ActionContract.cs:33`) enforces `order.Population <= FreeGatherers` AND `FreePopulation - order.Population >= o.MinimumCamp` when `WarfareEnabled`.
  - When `ApplyCampPhysicalEvents` (or `ApplySharedDeaths`) reduces `camp.Population` by `netDeaths = -net > 0`, `WarfareEconomy.ReconcileCaptiveCasualties(camp, popBefore, netDeaths)` proportionally reduces `camp.Captives` by `capLoss = (int)((long)netDeaths * camp.Captives / popBefore)` (and clamps `camp.Captives <= camp.Population`, trimming `CaptiveOrigins` proportionally), keeping `0 <= Captives <= Population` invariant!
- **Stratification Upward Push (`WarfareEconomy.StratificationPush` -> `CivicGovernance.cs`):** When `WarfareEconomy.Enabled(w.Config)`, `StratificationPush(w, c)` combines captive-holding hierarchy (`ch.CaptiveStratificationPush * Clamp(c.Captives / (0.25 * pop), 0, 1)`), standing armed Retinue aristocracy (`0.28 * retShare * (1 + 0.65 * wepCov)`), victorious warlord prestige (`0.22 * outcome * ...`), and fortified citadel/captive synergy (`0.12 * fortCov * max(retShare, capHold)`), capped at `0.95`. In `CivicLocalIndex.Evaluate(c)`, positive `push` also attenuates negative egalitarian baseline drag (`scaled = pEnv < 0 ? pEnv * max(0, 1 - 0.65 * min(1, push)) : pEnv; pEnv = Clamp(scaled + push, -1, 1)`) so victorious captive-holding/copper-retinue centers cross organically into `Stratified + Warlike` (`P > 0, M > 0`) while peaceful or non-warfare camps remain untouched.
- **Policing, Escape / Unrest & Conserved Escape Destination (`WarfareEconomy.CommitPostDemography`):**
  1. Effective policing: $G_{\text{req}} = c.\text{Captives} / \text{CaptivesPerGuardRetinue} \cdot (1 - 0.40\,\text{cov}_{\text{fort}})$, $G_{\text{eff}} = R \cdot (1 + 0.35\,\text{cov}_{\text{wep,R}}) + 0.15\,\text{MilitiaReady}$, $p_{\text{guard}} = \operatorname{clamp}(G_{\text{eff}} / \max(1.0, G_{\text{req}}), 0, 1)$.
  2. Annual escape hazard: $r_{\text{esc}} = \text{CaptiveBaseEscapeRatePerYear} \cdot (1 - 0.85\,p_{\text{guard}})$.
  3. Over horizon $\Delta t$: $f_{\text{esc}} = 1 - e^{-r_{\text{esc}} \Delta t}$ (`-Expm1(-r_esc * dt)`), plus shock-flight $f_{\text{shock}} = \operatorname{clamp}(0.45 \cdot \text{defeatBreach}, 0, 0.50)$ if the camp suffered a breached raid defeat this turn. Combined fraction $f_{\text{tot}} = 1 - (1 - f_{\text{esc}})(1 - f_{\text{shock}})$.
  4. Integer escaped count: `progress = c.CaptiveEscapeRemainder + c.Captives * f_tot; int escaped = Math.Min(c.Captives, (int)Math.Floor(progress)); c.CaptiveEscapeRemainder = escaped >= c.Captives ? 0 : progress - escaped;`.
  5. **Strict Conservation on Escape (Zero Population Loss!):**
     - First, iterate `c.CaptiveOrigins` in canonical `OriginCamp` order: if `origin` camp exists with `origin.Population > 0` and `dist(c.Tile, origin.Tile) <= CaptiveEscapeReturnRange (12)`, transfer `ret = Math.Min(remEscaped, entry.Count)` via conserved `WarfareEconomy.TransferPeople(w, c, origin, ret, fromCaptives: true, toCaptives: false, record, "CaptiveEscapeReturn")`.
     - Second, for any remaining `remEscaped > 0`, find nearest alive camp `refuge != c` within `CaptiveEscapeRefugeRange (8)` (tie-break: lowest `PredatorReputation`, then lowest `dist`, then lowest `refuge.Id`) and transfer via `TransferPeople(w, c, refuge, remEscaped, fromCaptives: true, toCaptives: false, record, "CaptiveEscapeRefuge")`.
     - Third, if NO other alive camp exists within `CaptiveEscapeRefugeRange` (isolated camp/island): `c.Captives -= remEscaped;` (self-emancipation into free residents — **zero people vanish from the world!**).
  6. **Generational Assimilation (after escapes):**
     - `r_assim = ch.CaptiveAssimilationRatePerYear * (1.0 - 0.50 * c.CivicMartialEthos)`
     - `assimProg = c.CaptiveAssimilationRemainder + c.Captives * (-PhysicalDemography.Expm1(-r_assim * years))`
     - `int assim = Math.Min(c.Captives, (int)Math.Floor(assimProg)); c.CaptiveAssimilationRemainder = assim >= c.Captives ? 0 : assimProg - assim;`
     - `c.Captives -= assim;` (trim `CaptiveOrigins` proportionally; `c.Population` unchanged!).
- **Exact `TurnResolver.Invariants` Population Conservation Equation (`TurnResolver.cs:654`):**
  Let $P_{\text{world}}(t) = \sum_{c \in \text{Camps}} \text{LinkedPopulation}(c) = \sum_c c.\text{Population} + \sum_h h.\text{Population}$.
  Across every turn transition with raids, violent combat deaths, captures, escapes, assimilation, immigration, and fission:
  - Raid capture of $k$ people from $D \to A$: $\Delta P_D = -k$, $\Delta P_A = +k \implies \Delta P_{\text{world}} = 0$ (and `GrowthRemainder`/`DeathRemainder` move proportionally in `k / D_before`, `D.Workforce.ApplyCasualties(D_before, k)` runs!).
  - Captive escape of $e$ people from $C \to R$: $\Delta P_C = -e$, $\Delta P_R = +e \implies \Delta P_{\text{world}} = 0$ (or self-emancipation $\Delta P_C = 0$).
  - Captive assimilation of $a$ people: $\Delta C_{\text{captives}} = -a$, $\Delta P_C = 0 \implies \Delta P_{\text{world}} = 0$.
  - Violent combat deaths $D_{\text{war}}$: flow strictly through `PhysicalDemography` (`DemographicResult.AdditionalDeaths` -> `ReconcilePhysicalEvents` -> `record.Deaths`).
  Therefore, `TurnResolver.Invariants`'s existing exact global identity holds **WITHOUT EXCEPTION**:
  $$P_{\text{world}}(t_{\text{end}}) \equiv P_{\text{world}}(t_{\text{start}}) + \text{record.Growth} - \text{record.Deaths}$$
- **Fission & Immigration Free-Population Protection:**
  - `Fission` splits ONLY from free residents: daughter size capped so `parent.Population - daughter >= parent.Captives`; `daughter.Captives = 0`.
  - `Immigration.MaxGroup` capped so `source.Population - movers >= source.Captives`; migrants are always free residents.

### 3.5 Dedicated Armed Retinue (`WorkforceRoles.Retinue`) & Part-Time Militia
- **File:** `Assets/_Anthropocene/Simulation/Workforce.cs`
  - Add `public const string Retinue = "Retinue";` immediately after `Steward`.
  - Add `Retinue` to `WorkforceRoles.All` ONLY.
  - **CRITICAL CODEBASE CATCH — DO NOT ADD `Retinue` TO `WorkforceRoles.Specialists` OR `WorkforceRoles.Extractors`!**
    - Verified across `MaterialEconomy.cs:743`, `NeolithicProduction.cs:703,1200,1334`, `ProductionDemand.cs:992`, `EconomicAutomationChecks.cs:121,124`, and `CivicGovernanceChecks.cs:243`: `Specialists` is exclusively the 5 crafting roles (`Toolmaker, Potter, Weaver, Carpenter, Builder`). `Retinue` follows the exact same pattern as `Steward`.
  - **Adaptive UI label (`WorkforceRoles.Label(role, camp)`):**
    - `M <= -0.20`: `"Guard"`
    - `P <= -0.20 && M >= 0.20`: `"Warband"`
    - Otherwise: `"Retinue"`
  - **Required exclusions & gates (mirroring `Steward`):**
    1. `DemandControl.cs:3508` (`EquipmentTarget`): exclude `p.Key != WorkforceRoles.Retinue` alongside `Steward`.
    2. `EconomicIntents.cs:85`: reject `WorkforceRoles.Retinue` when `!c.WarfareEnabled`, and reject when `Stewards + Retinue > c.FreePopulation`.
    3. `Fission.cs:1236` & `SocialRelocation.cs:416`: convert `WorkforceRoles.Retinue` to `Gatherer` on daughter fission alongside `Farmer` and `Steward`.
- **Part-Time Militia:** Not a permanent `WorkforceRoles` slot; computed dynamically from `FreeAvailable = max(0, FreePopulation - Retinue)` and paid in real civilian labor (`MobilizedMilitia * RaidMilitiaLaborDutyShare` deducted from available `Gatherers` during `Prepare` / `ResolveEcology` whenever the camp executes an offensive `LaunchRaid`, or as a readiness labor cost `0.03 * FreeAvailable` under `SecurityPosture.Alert` / `0.06 * FreeAvailable` under `MartialAusterity`).

---

## 4. Analytical Duration-Safe Raiding & Exact `TurnResolutionPasses.md` Placement

### 4.1 Exact One-Way Pass Order (Zero Retroactive Claim Mutation!)
Slice B fits cleanly into [TurnResolutionPasses.md](TurnResolutionPasses.md) with zero extra economic passes and zero violation of `SustainGeneration`'s cohort lock:

| Pass | Slice B Additions (All Gated on `WarfareEconomy.Enabled(w)`) | Barrier Invariant |
| --- | --- | --- |
| **1. Interturn Decision & Prepare (`TurnPlanning.cs`)** | 1. Validate `MartialFocus`, `SecurityPosture` (`IsPolicyOrder == true`), and `LaunchRaid` (`ordinary` slot, mutually exclusive with `Move`/`Dispatch`) via `OrderRules.Validate` using `SettlementObservation.RaidTargetCamps`.<br>2. Overlay `MartialFocus`, `SecurityPosture`, and `Raiding` (`bool`) into `CampPolicies`, `DraftIntent`, and `PlanningCampAt` (never reusing stale peaceful drafts!).<br>3. `Trade.Plan` applies `WarfareEconomy.TradeMarginMultiplier` using committed `M` and `PredatorReputation` and trades `CopperWeapons`.<br>4. `DemandControl.Plan` sees effective `SecurityPosture`, `Captives`, `Fortifications`, and `MobilizedMilitia` labor deduction; schedules Continuity/Development military requests while keeping Survival meals sacred.<br>5. Freeze `PreparedTurn.Raids` (`List<RaidPlan>`, pure snapshot of accepted `LaunchRaid` orders: `AttackerCamp`, `TargetCamp`, `PlannedTargetTile`, `MobilizedMilitia`, `EffectiveDistance`, `RiverCorridor`, `SailingCorridor`). Defender `Prepare` NEVER sees incoming raids (strict WEGO observation safety!). | Every camp's `MobilizedMilitia` labor deduction, `Retinue` staff, `FortificationOrder`, and `PreparedTurn.Raids` are locked before resolution. |
| **2. Orders & Movement (`TurnResolver.cs`)** | Apply locked `MartialFocus` and `SecurityPosture` orders in canonical `Entity` order (right after `CivicFocus`). Apply `Economy` intents (`Retinue` staff). In `TurnResolver.Move`: on ANY `target != camp.Tile`, call `WarfareEconomy.ReleaseAbandoned(w, camp)` releasing `FortificationSite` (`Camp = -1`). Note: if a raided target moves away from `PlannedTargetTile`, its flight organically evades the raid! | Positions, released abandoned walls, and locked assignments fixed. |
| **3. Resource Resolution (`GenerationalEconomy.cs`, `TurnHorizonResources.cs`)** | Deduct `camp.MobilizedMilitia * RaidMilitiaLaborDutyShare` from `agriculturalLabor[camp.Id].Gatherers` alongside `ExpeditionEconomy.CommittedCrew` (`GenerationalEconomy.cs:330`). Tile integration, managed herds, and `SustainGeneration` run untouched (`actualConsumers == total` holds 100%!). | Real harvest/gather output reflects Militia campaign labor cost. Zero retroactive tile mutation. |
| **4. Production, Trade & Combat (`GenerationalEconomy.cs:514-578`)** | Set `bool deferNeeds = tradeAfterProduction || hasActiveRaids;`.<br>1. All camps run `NeolithicProduction` (crafting `CopperWeapons`, building/maintaining `Fortifications`; `CommitFortification` freezes opening retained `ActiveFortificationCapital` before adding new walls!).<br>2. If `tradeAfterProduction`: `Trade.SettleAfterProduction`.<br>3. **`WarfareEconomy.ResolveRaids(w, prepared, horizon, record)`:** Resolves all locked raids in canonical `(TargetCampId, AttackerCampId)` order (plus peacetime Retinue weapon wear): transfers conserved Livestock, portable goods, and distance-capped post-meal Food; applies fixed-capital destruction (`Pots`, `FixedHousing`, `LightHousing`, `Kilns`, `Smelters`, `Fortifications`, post-resource radius-1 `CultivationCapital`); applies weapon wear + 85% `CopperIngots` recasting; records `PendingWarfareMortalityRate` on involved camps and `PendingCaptures` on `RaidOutcome`.<br>4. If `deferNeeds`: all camps run `NeolithicProduction.ResolveNeeds` (seeing post-raid housing/cloth/pots).<br>5. **`ReconcilePhysicalDemography`:** Attaches `camp.PendingWarfareMortalityRate` to `residentCohorts[0]` ONLY (`DemographicCohortInput.AdditionalMortality`, isolating detached hunters!), integrating conserved violent combat deaths through `PhysicalDemography`! (Legacy fallback queues `pendingCampDeaths`.) Clear `PendingWarfareMortalityRate` and `UseActiveFortification`.<br>6. `ApplyStorage` (damaged `Pots` immediately cause authentic grain spoilage!).<br>7. `ReconcilePhysicalEvents` commits gross births + all deaths (including violent combat deaths) once to `camp.Population` and proportionally reconciles `Captives`. | Violent deaths strictly conserved in `record.Deaths` & `AdditionalDeaths`. Loot & copper mass strictly conserved. Housing/pot damage feeds demography & storage cleanly. |
| **5. Post-Demography Captives & Close (`TurnResolver.cs:198-286`)** | 1. Immediately after `ReconcilePhysicalEvents` (before `Reintegrate`/Close): **`WarfareEconomy.CommitPostDemography(w, prepared, horizon, record)`** commits `PendingCaptures` from surviving defenders to surviving attackers (`Sum(LinkedPopulation)` unchanged!), resolves `dt`-invariant captive escapes (conserved return/refuge/self-emancipation) and generational assimilation, and releases abandoned sites of any depopulated camps.<br>2. After `CivicGovernance.Close(w, record, horizon.Years)` (line 236): **`WarfareEconomy.Close(w, record, horizon.Years)`** updates `RecentRaidExposure`, `RecentMilitaryOutcome`, `PredatorReputation`, `PatronReputation`, computes local $M_{\text{env}}$, and advances `CivicMartialEthos` via `AdvanceMartialEthos` + cleans up dead-camp `Fortifications`.<br>3. `Immigration.Resolve` & `Fission.Resolve` enforce free-resident floors (`>= Captives`), apply `M`/Predator immigration friction, and dampen daughter `M`.<br>4. `TurnResolver.Invariants` checks exact population conservation, `0 <= Captives <= Population`, `Fortifications`, and `Camp` warfare bounds.<br>5. `ContactKnowledge.EndTurn` refreshes dated qualitative military intel bands for vision/scouts/raids (including `RecordRaid` for both parties!). | Single canonical commit boundary; exact global conservation; fog-safe dated intel ready for next turn. |

### 4.2 Bounded Local Target Range & Ruggedness-Weighted Reach (`O(1)` per Pair)
Implemented in `WarfareEconomy.EffectiveDistance(WorldState w, int fromTile, int toTile, bool sailingEnabled, out bool reachable, out bool riverCorridor, out bool sailingCorridor)`:
1. Compute `int hexDist = w.Map.Distance(fromTile, toTile);` (`O(1)`).
2. Query Slice A's `var corridors = TradeCorridorIndex.For(w);`:
   - `riverCorridor = corridors.SameRiverBasin(fromTile, toTile) && hexDist <= ch.BaseRaidRange + ch.RiverRaidRangeBonus;`
   - `sailingCorridor = sailingEnabled && corridors.SharesSeaComponent(fromTile, toTile) && hexDist <= ch.BaseRaidRange + ch.SailingRaidRangeBonus;`
3. Compute overland ruggedness-weighted path cost `overlandCost` ONLY if `hexDist <= ch.BaseRaidRange`:
   - Bounded Dijkstra restricted to `w.Map.Distance(fromTile, t) <= ch.BaseRaidRange` (`<= 91` tiles!) traversing ONLY `TraversableLand` (`ElevationLevel < 10 && Land` — **strictly forbidding walking across oceans without Sailing!**) with per-step cost by destination `Tile.Relief`:
     - `Lowland`: `1.00`, `Hills`: `1.30`, `Highland`: `1.65`, `Mountain`: `2.10`.
   - Reachable overland iff a path exists with `stepCount <= ch.BaseRaidRange`.
4. Combine best route:
   - `double best = double.PositiveInfinity;`
   - If overland reachable: `best = Math.Min(best, overlandCost);`
   - If `riverCorridor`: `best = Math.Min(best, hexDist * ch.RiverRaidDistanceMultiplier);`
   - If `sailingCorridor`: `best = Math.Min(best, hexDist * ch.SailingRaidDistanceMultiplier);`
   - `reachable = !double.IsInfinity(best);`
5. Projection & food-loot decay factors:
   $$\rho_{\text{proj}} = \exp\!\left(-\frac{d_{\text{eff}}}{\text{RaidProjectionScale}}\right), \qquad \rho_{\text{food}} = \begin{cases} \exp(-d_{\text{eff}} / 5.0) & \text{riverCorridor} \lor \text{sailingCorridor} \\ \exp(-d_{\text{eff}} / 1.6) & \text{overland} \end{cases}$$

### 4.3 Deterministic Three-Pillar Combat, Breach, Loot, Destruction & Weapon Wear
For each `RaidPlan` in canonical `(TargetCamp, AttackerCamp)` order:
1. **Evaded / Invalid Check:** If `attacker.Population <= 0` or `defender == null` or `defender.Population <= 0`: skip (`Status = "Aborted"`). If `defender.Tile != plan.PlannedTargetTile` (target fled/moved this turn!): emit `RaidReport` with `Status = "Evaded"` (zero loot, zero captures, zero combat deaths; attacker still paid Militia campaign labor and minor march wear!).
2. **Effective Pillar Forces:**
   - **Attacker:**
     - $R_A = \text{Workers}(A, \text{Retinue})$, $L_A = \text{plan.MobilizedMilitia}$.
     - $\text{cov}_{\text{wep,R},A} = \operatorname{clamp}(A.\text{Inventory.CopperWeapons} / (\max(1, R_A) \cdot \text{WeaponsPerRetinue}), 0, 1)$.
     - $M_{\text{wep,R},A} = 1 + (\text{CopperWeaponRetinueBonus} + \text{ArsenicalWeaponBonus}\cdot m_A)\cdot \text{cov}_{\text{wep,R},A}$ (where $m_A = \text{CopperEconomy.Mastery}(w, A)$).
     - Surplus weapons for militia: $\text{rem}_A = \max(0, A.\text{Inventory.CopperWeapons} - R_A \cdot \text{WeaponsPerRetinue})$, $\text{cov}_{\text{wep,L},A} = \operatorname{clamp}(\text{rem}_A / \max(1, L_A), 0, 1)$, $M_{\text{wep,L},A} = 1 + \text{CopperWeaponMilitiaBonus}\cdot \text{cov}_{\text{wep,L},A}$.
     - $M_{P,R,A} = 1 + 0.15 \max(0, P_A)$, $M_{M,\text{off},A} = 1 + 0.28\,M_A$.
     - $P_{\text{att}} = \rho_{\text{proj}} \cdot (R_A w_R M_{\text{wep,R},A} M_{P,R,A} + L_A M_{\text{wep,L},A}) \cdot M_{M,\text{off},A}$.
   - **Defender:**
     - $R_D = \text{Workers}(D, \text{Retinue})$, $F_{\text{avail},D} = \max(0, (D.\text{Population} - D.\text{Captives}) - R_D)$.
     - $s_{\text{def}} = \operatorname{clamp}(0.25 + 0.10\max(0, -P_D) + 0.10\,M_D + (D.\text{SecurityPosture} == \text{Alert} ? 0.06 : D.\text{SecurityPosture} == \text{MartialAusterity} ? 0.12 : 0), 0.12, 0.50)$, $L_D = F_{\text{avail},D} \cdot s_{\text{def}}$.
     - Egalitarian citizen defense bonus: $M_{P,\text{egal},D} = 1 + 0.22 \max(0, -P_D)$.
     - Readiness factor: $M_{\text{ready},D} = D.\text{SecurityPosture} == \text{Normal} ? 0.85 : 1.00$.
     - Active fortification coverage $\text{cov}_{\text{fort}}$ (from non-retroactive `ActiveFortificationCapital`/`ActiveFortificationTier`):
       - Tier 1: $F_{\text{def}} = 1 + 0.75\,\text{cov}_{\text{fort}}$, $F_{\text{gar}} = 12.0\,\text{cov}_{\text{fort}}$.
       - Tier 2: $F_{\text{def}} = 1 + 2.00\,\text{cov}_{\text{fort}}$, $F_{\text{gar}} = 30.0\,\text{cov}_{\text{fort}}$.
     - $P_{\text{def}} = F_{\text{def}} \cdot (R_D w_R M_{\text{wep,R},D} M_{P,R,D} + L_D M_{\text{wep,L},D} M_{P,\text{egal},D} M_{\text{ready},D}) \cdot (1 + 0.18\,M_D) + F_{\text{gar}} + \text{alliedDefensePower}$.
       *(Note: `alliedDefensePower` defaults to `0.0` in Slice B and is the exact Slice C seam for Confederacy/Patron defenders!)*
3. **Deterministic Variance & Breach Intensity ($\beta_{\text{eff}} \in [0, 1]$):**
   - `u = Numbers.Random(w.Seed, RaidVarianceStream /* 610 */, attacker.Id ^ (defender.Id * 1009), w.Turn)`
   - `varMult = (1 - ch.RaidVarianceHalfWidth) + 2 * ch.RaidVarianceHalfWidth * u`
   - `r = (P_att * varMult) / Math.Max(1.0, P_def)`
   - If `r < 0.55`: **Repulsed** (`Status = "Repulsed"`, $\beta_{\text{eff}} = 0$).
   - Else: `beta = Clamp((r - 0.55) / (r + 0.65), 0, 1)`, $\beta_{\text{eff}} = \beta / (1 + 0.35 (F_{\text{def}} - 1))$, `Status = beta_eff >= 0.40 ? "Sacked" : "Raided"`.
4. **Conserved Distance-Bounded Loot (when $\beta_{\text{eff}} > 0$):**
   - Carry budget: `carry = (R_A + L_A) * ch.RaidCarryPerFighter * rho_proj * (riverCorridor || sailingCorridor ? 2.5 : 1.0)`.
   - **Priority 1 — Livestock (self-propelled, 0 carry weight):**
     - `f_herd = Math.Min(ch.RaidMaxHerdLootFraction, -Expm1(-ch.RaidHerdLootRatePerYear * beta_eff * years))`
     - Over defender domestic herds in ascending `Herd.Id` order: `take = DeterministicCount(h.Animals * f_herd, seed, h.Id)`.
     - If `CultivationEconomy.HusbandryEnabled(attacker)`: transfer `take` live animals to attacker's matching-species domestic herd at `attacker.Tile` (creating a new `Herd` with `Id = w.NextId++` if none exists). **Total live animals strictly conserved!**
     - Else (`!HusbandryEnabled(attacker)`): slaughter `take` animals for `take * species.FoodYield * rho_food` credited to `attacker.AnimalFood` (capped by `carry * FoodPerCarryUnit`), recording `AnimalsSlaughteredForFood += take` on `RaidReport` (never creating unmanaged domestic herds on non-husbandry camps!).
   - **Priority 2 — Captives (self-propelled, 0 carry weight, committed post-demography):**
     - `f_cap = Math.Min(ch.RaidMaxCaptureFraction, -Expm1(-ch.RaidCaptureRatePerYear * beta_eff * years))`
     - `desiredCaptures = DeterministicCount(defender.Population * f_cap, seed, defender.Id)`
     - Capped by attacker's absorption sanity `Math.Max(4, (int)(attacker.Population * 0.35))`. Stored as `PendingCaptures` and committed in `CommitPostDemography` (capped at `Math.Max(0, survivingDefenderPop - (r > 3.5 ? 0 : Math.Min(w.Config.MinimumCamp, survivingDefenderPop)))`), taking defender's existing `Captives` first before seizing free residents!
   - **Priority 3 — Portable High-Value Goods (bounded by `carry`):**
     - `f_goods = -Expm1(-ch.RaidGoodsLootRatePerYear * beta_eff * years)`
     - Strict priority & unit carry weights: `CopperIngots (1.0)` -> `CopperWeapons (1.0)` -> `CopperTools (1.0)` -> `Cloth (0.5)` -> `AnimalFabric (0.5)` -> `CopperOre (2.0)` -> `Pots (1.5)`.
     - For each good, transfer `qty = Math.Min(defenderStock * f_goods, remainingCarry / unitWeight)` (respecting `GoodsStorage` room on `attacker` if enabled — excess remains unlooted, never destroyed!). Debit defender, credit attacker, decrement `remainingCarry`.
   - **Priority 4 — Carried Food (sharply distance-capped overland):**
     - `foodCap = remainingCarry * ch.RaidFoodPerCarryUnit * rho_food`, `takeFood = Math.Min(defender.Food * f_goods * rho_food, foodCap)`.
     - Debit proportionally from defender's remaining post-meal `PlantFood`, `AnimalFood`, `AquaticFood` and credit attacker's matching stores!
5. **Fixed-Capital Destruction (Defender, when $\beta_{\text{eff}} > 0$):**
   - `f_dmg = Math.Min(ch.RaidMaxDestructionFraction, -Expm1(-ch.RaidDestructionRatePerYear * beta_eff * years))`
   - Burn/spoil `defender.Inventory.Pots *= (1 - 0.70 * f_dmg)` and spoil remaining stored food `burnedFood = defender.Food * (0.35 * f_dmg)` (`defender.Food -= burnedFood`, logged to `RaidReport.FoodBurned` and `summary.DiscardedInventory`).
   - Damage `FixedHousing` at `defender.Tile` and `defender.Inventory.LightHousingUnits` by `0.45 * f_dmg`.
   - Damage `FortificationSite.Capital` at `defender.Tile` by `0.65 * f_dmg` (also `0.15 * f_dmg_skirmish` on close repulsed assaults `r >= 0.35`).
   - Damage `KilnSite.Capacity` and `SmelterSite.Capacity` at `defender.Tile` by `0.35 * f_dmg`.
   - Disrupt defender-operated radius-1 fields: `tile.CultivationCapital *= (1 - 0.30 * f_dmg)` (and sync `tile.Cultivation` float; strictly post-resource-integration so current-turn claims are NEVER retroactively modified!).
6. **Conserved Violent Deaths & Weapon Wear / 85% Recasting:**
   - Engagement scale: `eng = Clamp(0.35 + 0.65 * Math.Min(r, 1.0 / Math.Max(0.25, r)), 0.35, 1.0)`.
   - Attacker annual combat mortality rate:
     $$d_{\text{att}} = \min\!\left(d_{\max},\; d_0 \cdot \text{eng} \cdot \frac{1}{\max(0.40, r)} \cdot \big(1 + 0.80\,(F_{\text{def}} - 1)\big) \cdot (1 - 0.25\,\text{cov}_{\text{wep,R},A}) \cdot \frac{R_A + L_A}{\max(1, A.\text{Population})}\right)$$
   - Defender annual combat mortality rate:
     $$d_{\text{def}} = \min\!\left(d_{\max},\; d_0 \cdot \text{eng} \cdot \frac{\min(2.5, r)}{\max(1.0, F_{\text{def}})} \cdot (1 - 0.20\,\text{cov}_{\text{wep,R},D}) \cdot \min\!\left(1.0,\; \frac{2.0\,P_{\text{att}}}{\max(1.0, P_{\text{def,unfort}})}\right)\right)$$
   - Accumulate `attacker.PendingWarfareMortalityRate += d_att; defender.PendingWarfareMortalityRate += d_def;`.
   - **Per-Cohort Demography Plumbing (`CoupledDemography.cs` + `GenerationalEconomy.cs:1287`):**
     - Add optional defaulted parameter `double additionalMortality = 0` to `DemographicCohortInput` (`CoupledDemography.cs:15`), summed with pool `additionalMortality` in `CoupledDerivative` (`:382`) and `TryExactScalarReduction` (when `pools.Count == 1` and all cohorts agree on `AdditionalMortality`).
     - In `GenerationalEconomy.ReconcilePhysicalDemography`: pass `camp.PendingWarfareMortalityRate` ONLY on `residentCohorts[0]` (the camp cohort, NOT linked/detached hunting expeditions!), then clear `camp.PendingWarfareMortalityRate = 0`. When `PendingWarfareMortalityRate == 0`, execution is **100% bit-identical** to legacy!
   - **Weapon Wear & 85% Recasting (`CopperEconomy.ApplyWeaponWear(w, c, wornWeapons)`):**
     - Engaged weapons (`Math.Min(inv.CopperWeapons, R * WeaponsPerRetinue + 0.25 * L)`) wear by `worn = engaged * (-Expm1(-ch.WeaponCombatWearPerYear * years))` during combat; peacetime Retinue weapons wear by `engaged * (-Expm1(-ch.WeaponPeacetimeWearPerYear * years))`.
     - `actual = Math.Min(inv.CopperWeapons, worn); inv.CopperWeapons -= actual; inv.CopperIngots += actual * ch.RecastRecoveryFraction * ch.IngotsPerCopperWeapon;`.
7. **Reputation & History Updates:**
   - Attacker: `PredatorReputation` moves toward `1.0` (`+0.35..+0.65` step), `RecentRaidExposure` + `RecentMilitaryOutcome` (`+1` on Sacked/Raided, `-0.7` on Repulsed).
   - Defender: `RecentRaidExposure` spikes (`+0.50..+0.90`), `RecentMilitaryOutcome` (`+0.7` on Repulsed, `-0.8` on Sacked).

---

## 5. Observation-Safe Dated Military Intelligence & `SchemaVersion = 32` Rules

### 5.1 `ContactKnowledge.cs` Extensions
- Append `Raid` and `Scout` to `ContactSource`:
  ```csharp
  public enum ContactSource { Sighting, Trade, Kin, Migration, Raid, Scout }
  ```
- Append `[OptionalField]` dated qualitative intel bands to `SettlementContact` (`ContactKnowledge.cs:14`):
  ```csharp
  [OptionalField] public int IntelTurn;
  [OptionalField] public int SizeBand;          // 0=unknown, 1:<40, 2:40..149, 3:150..499, 4:500..1499, 5:1500..3999, 6:4000..9999, 7:10000+
  [OptionalField] public int FortificationBand; // 0=none/unknown, 1=Palisade, 2=Ramparts
  [OptionalField] public int MilitaryBand;      // 0=unknown, 1:<25, 2:25..64, 3:65..139, 4:140..399, 5:400..1099, 6:1100..2999, 7:3000+
  [OptionalField] public int CopperArmingBand;  // 0=none/unknown, 1=Sparse, 2=Copper-Armed
  [OptionalField] public int WealthBand;        // 0=unknown, 1=Lean, 2=Modest, 3=Rich, 4=Prosperous
  [OptionalField] public int PredatorBand;      // 0=peaceful/unknown, 1=Opportunist, 2=Predator, 3=Chronic Raider
  [OptionalField] public int PatronBand;        // 0=none/unknown, 1=Fair Partner, 2=Reliable Patron (Slice C seam)
  [OptionalField] public int PolityId;          // 0=independent (Slice C seam)
  ```
- **Strictly Distinct Internal `M` vs External Reputation:**
  - `PredatorBand` reads ONLY `target.PredatorReputation` (`>= 0.65 -> 3`, `>= 0.35 -> 2`, `>= 0.15 -> 1`, else `0`).
  - `PatronBand` reads ONLY `target.PatronReputation` (`>= 0.55 -> 2`, `>= 0.20 -> 1`, else `0`).
  - **Raw `target.CivicMartialEthos (M)`, exact `Population`, exact `Food`, exact `CopperWeapons`, exact `Retinue`, and unsubmitted orders NEVER enter `SettlementContact` or any foreign observation!**
- **Refresh Channels (active ONLY when `WarfareEconomy.Enabled(w)`):**
  1. `ContactKnowledge.EndTurn`: Direct vision sighting (from camp or Hunter) calls `WarfareEconomy.PopulateIntel(w, contact, targetCamp, turn)` (using `ContactSource.Scout` if sighted by a Hunter with `ScoutObjective != None` or `OrderKind.Prospect`). Note: remote corridor sightings (river/Sailing distant trade discovery) record location + `SizeBand`/`WealthBand`/`PredatorBand`/`PatronBand` without refreshing tactical `MilitaryBand` unless directly seen, traded, or raided.
  2. `ContactKnowledge.RecordTrade`: refreshes `SizeBand`, `FortificationBand`, `WealthBand`, `CopperArmingBand`, `PredatorBand`, `PatronBand`.
  3. `ContactKnowledge.RecordKin`: refreshes all bands at fission.
  4. `ContactKnowledge.RecordRaid(WorldState w, Society observer, Camp other)`: upserts `other` with `ContactSource.Raid` and refreshes all qualitative intel bands for BOTH attacker and defender (so a raided victim immediately identifies its attacker and observes its `PredatorBand`, even from outside vision radius!).
  - Between contacts, all bands stay frozen at `IntelTurn` (dated intelligence!).

### 5.2 `ObservationContract.cs` & `PlanningIndex.cs` (`SchemaVersion = 32` Preserved!)
Keep `AgentObservation.SchemaVersion = 32` (asserted across 8+ existing test suites). Add strictly **additive, default-zero/empty** fields:
1. **`AgentObservation` & `ObservationDto`:** `bool WarfareEnabled`.
2. **`SettlementContactObservation` & `ObservedContactDto`:** `int IntelTurn, SizeBand, FortificationBand, MilitaryBand, CopperArmingBand, WealthBand, PredatorBand, PatronBand, PolityId; bool RiverCorridor, SailingCorridor;`.
3. **`SettlementObservation` & `ObservedSettlementDto` (owner-only):**
   - `bool WarfareEnabled;`
   - `int RetinuePopulation, Captives, FortificationTier;`
   - `double CopperWeapons, FortificationCapital, FortificationCoverage, CivicMartialEthos, LastEnvironmentalMartialEthos, PredatorReputation, PatronReputation, RecentRaidExposure;`
   - `MartialFocus MartialFocus; SecurityPosture SecurityPosture;`
   - `int[] RaidTargetCamps;` (**CRITICAL `BuildForValidation` CATCH:** populated on `SettlementObservation` whenever `WarfareEconomy.Enabled(w)` even when `forValidation == true` — `O(|Contacts|)` bounded local check — so `TurnPlanner.Prepare`'s `BuildForValidation` validates `OrderKind.LaunchRaid` identically to full policy observations!)
   - `RaidReport[] OwnRaids;` (filtered strictly to `r.Attacker == c.Id || r.Defender == c.Id` from the last committed `TurnRecord.Raids`; empty when `forValidation == true`).

---

## 6. `DemandControl`, `ActionContract`, `Trade` & Broad-Spectrum Native AI

### 6.1 Production Recipes (`NeolithicProduction.cs`, `Trade.cs`)
1. Append to `CraftGood` (`NeolithicProduction.cs:57`, after Slice A's `CopperTools`):
   ```csharp
   public enum CraftGood { ..., SmelterConstruction, CopperSmelting, CopperTools, FortificationConstruction, FortificationMaintenance, CopperWeapons }
   ```
2. Appended inside `NeolithicProduction.Recipes(config)` ONLY when `WarfareEconomy.Enabled(config)`:
   - `FortificationConstruction`: `Specialist = Builder`, `Track = Construction`, `SpecialistOnly = false`, `Equipment = true`, `Rate = (BaseDays/DaysPerYear)/FortificationBuildBuilderYears`, `HousingMaterial = FortificationBuildHousingMaterials`. Registered in `InfrastructureGoods` and `ToolCoverageBudget.IsBuilderConstructionWork` (`2.0×` faster with `CopperTools`!).
   - `FortificationMaintenance`: `Specialist = Builder`, `Track = Construction`, `SpecialistOnly = false`, `Equipment = true`, `Rate = (BaseDays/DaysPerYear)/FortificationMaintainBuilderYears`, `HousingMaterial = FortificationMaintainHousingMaterials`. Registered in `InfrastructureGoods` and `IsBuilderConstructionWork`.
   - `CopperWeapons`: `Specialist = Toolmaker`, `Track = Toolmaking`, `SpecialistOnly = false`, `Equipment = false`, `Rate = ch.CopperWeaponOutputPerBaseDays`, `CopperIngots = ch.IngotsPerCopperWeapon`. Requires `CopperEconomy.Enabled(w, c)` (`HasTech(CopperWorking)`) OR (`WarfareEconomy.Enabled(w)` && `c.Inventory.CopperIngots > 1e-9`? Keep requiring `CopperWorking` so non-metallurgical camps buy finished `CopperWeapons` via trade!). Executes in `balanceLayer == 1` (immediately consuming ingots smelted in `balanceLayer == 0`).
3. Append `TradeGood.CopperWeapons` to `Trade.cs` (after Slice A's `CopperTools`; active count = `15`, `ListLength` stays `4`):
   - Active for all Neolithic camps when `WarfareEconomy.Enabled(cfg)` (so ore-poor military centers can import finished `CopperWeapons` and absorb `CopperWorking` via trade diffusion!).
   - Valued by domestic target weapon gap (`targetWeapons - Held(CopperWeapons)`) scaled by `V_ref(c) * (2.6 + 0.8 * max(0, M) + 0.6 * RecentRaidExposure)`, plus a producer export reservation band at `ExportReservationDiscount * makeCost` above domestic target so copper smithing hubs export weapons!

### 6.2 `DemandControl.cs` Budget Hierarchy (Survival Sacred!)
- **`Protected` & `Survival`:** Essential meals and kernel-scored clothing/shelter remain **100% sacred** ahead of all military spending — even under `MartialAusterity`!
- **`Continuity` (added inside `ExecutePhase` when `WarfareEconomy.Enabled(cfg)`):**
  1. `fortUpkeep` (`CraftGood.FortificationMaintenance`): `u = delta(tier) * min(K_open, K_req(N)) * years` whenever `K_open > Epsilon`.
  2. `captivePolicing` (`LabourRequest`, `WorkforceRoles.Retinue`): `Math.Ceiling(c.Captives / CaptivesPerGuardRetinue * (1 - 0.40 * fortCov))`, clamped to available free residents (`FreePop - Stewards`).
  3. `baselineGuard` (`LabourRequest`, `WorkforceRoles.Retinue`): `0` for quiet safe camps (`RecentRaidExposure < 0.15 && SecurityPosture == Normal`), `2–5%` of `FreePop` for villages with `Alert`/`MartialAusterity` or active raid exposure (`RecentRaidExposure >= 0.15`), clamped to `maxRetinueCap - captivePolicing`.
  4. `weaponRecasting` (`CraftGood.CopperWeapons`): when `HasTech(CopperWorking)` and `phaseFreeIngots > 0`, recast worn weapons up to `targetWeapons` from circulating scrap ingots.
- **`Development` (competes on comparable `PriorityScore` in `food / worker-year`):**
  1. `fortBuild` (`CraftGood.FortificationConstruction`): builds Tier-1 Ditch & Palisade (`K_req1 - K_open`) for any village or herd-rich/threatened camp, or upgrades to Tier-2 Ramparts (`K_req2 - 0.50*K_open`) once unlocked and prosperous/threatened. `PriorityScore = expectedAvertedLossFoodYears / annualizedBuildAndUpkeepWorkerYears` (boosted `1.5×` under `Alert`, `2.5×` under `MartialAusterity`).
  2. `newCopperWeapons` (`CraftGood.CopperWeapons` + `CopperSmelting` input bundle): casts up to `targetWeapons = Math.Ceiling(desiredRetinue * WeaponsPerRetinue + (M > 0.2 ? 0.05 * FreePop : 0))`.
  3. `retinueDevelopment` (`LabourRequest`, `WorkforceRoles.Retinue`): scales desired Retinue smoothly with `P` (`+0.04 * max(0, P)`), `M` (`+0.05 * max(0, M)`), `RecentRaidExposure`, and `SecurityPosture`, strictly capped at `MaxRetinueFraction * FreePop` (`0.22` under `MartialAusterity`, `0` if `FreePop < 24`).
- **Emergency `SecurityPosture.MartialAusterity` Posture:**
  - Never cuts `Survival` meals or `Protected` clothing!
  - Throttles non-military `Development` (caps non-military expansion requests at `0` while military `Continuity` or `fortBuild`/`newCopperWeapons`/`retinueDevelopment` have unmet demand) and temporarily reduces `Recovery` food-reserve refill target by 50% (preserving `Survival` + minimum reserve).
  - Applies domestic QoL/cohesion friction `1 - 0.10 * (1 - 0.55 * M)` inside `NeolithicProduction.ResolveNeeds` / `CommitExperiencedWelfare` so permanent peacetime austerity is self-penalizing.

### 6.3 Unified Orders (`ActionContract.cs`) & Broad-Spectrum Heuristic AI (`Agents.cs`)
1. **New `OrderKind`s (appended to `Model.cs:11`):**
   - `OrderKind.MartialFocus` (`IsPolicyOrder == true`, `Target` in `{0..2}`): legal for any own settlement when `o.WarfareEnabled`.
   - `OrderKind.SecurityPosture` (`IsPolicyOrder == true`, `Target` in `{0..2}`): legal for any own settlement when `o.WarfareEnabled`.
   - `OrderKind.LaunchRaid` (`IsPolicyOrder == false`, `Target` in `settlement.RaidTargetCamps`, `Destination == -1`, `Population == 0`): legal for any own settlement with `FreePopulation >= o.MinimumCamp` when `o.WarfareEnabled`.
   - `LegalActions.Build(o)` emits all valid `MartialFocus`, `SecurityPosture`, and `LaunchRaid` orders identically for Human Player 0, Native AI, and RL!
2. **Broad-Spectrum Non-Degenerate Heuristic AI (`Agents.cs`):**
   - **`SecurityPosture`:** Always returns to `Normal` on hunger (`Nutrition < 0.85 || CampDeficitTurns > 0`). Enters `MartialAusterity` ONLY under acute emergency (`RecentRaidExposure >= 0.45 && FortificationCoverage < 0.50 && threatScore >= 0.80`). Uses `Alert` when `threatScore >= 0.35` or preparing an active raid. De-escalates to `Normal` in peace!
   - **`MartialFocus`:** Defaults to `Auto` (letting geography drive `M`). Steers `Conciliatory` if rich peaceful trade hub (`OwnTrades.Length >= 2 && threatScore < 0.15 && M > 0.15`). Steers `Martial` only under repeated frontier raiding (`threatScore >= 0.70 && M < 0.10`).
   - **`LaunchRaid` (Strictly Observation-Safe, Anti-Suicide):**
     - Requires `campChoice.Kind == OrderKind.NoOp`, `Population >= 30`, `FreePop >= 24`, `CampFoodReserveTurns >= 1.0`, `Nutrition >= 0.90`, `DeficitTurns == 0`.
     - Pacifistic restraint: if `M < -0.25`, skips aggressive raiding (retaliates ONLY against `PredatorBand >= 2` when `RecentRaidExposure > 0.30` and overwhelming advantage `r_est >= 2.1`).
     - Trade-partner restraint: skips settlements present in `settlement.OwnTrades` unless `M > 0.50 && PredatorReputation > 0.40`.
     - Kin restraint: subtracts `0.60 * kinAffinity` from raid utility for kin owners.
     - Target scoring from dated `o.KnownSettlements`: `targetDefEst = EstimateContactBaseDefense(k)` (uses direct `MilitaryBand` midpoint with bounded within-band refinement and physical fortification-band floor `Tier-1 >= 2`, `Tier-2 >= 3` without double-counting population/walls; falls back to coarse `SizeBand` militia base × `fortWeight` × `copperWeight` when `MilitaryBand == 0`); requires `r_est >= 1.65 - 0.45 * M`; net utility = `lootAppeal(WealthBand, SizeBand) * projEst - casualtyRisk / r_est - 0.45 * ownSunkExposure - kinPenalty`. Launches raid only if `bestUtility > 0.25`.
   - **Result:** Produces stable, historically authentic coexistence of predatory frontier/pastoral raiders, fortified peaceful trade hubs, armed egalitarian villages, and copper-armed stratified centers without universal mutual annihilation.

---

## 7. Clean Seams to Slice C (`PolityEconomy.cs`)

Slice B exposes the following stable internal/public entry points on `WarfareEconomy` so Slice C plugs in directly with zero Slice B refactoring:
1. `WarfareEconomy.EffectiveDistance(WorldState w, int fromTile, int toTile, bool sailingEnabled, out bool reachable, out bool riverCorridor, out bool sailingCorridor)` — shared distance-parity & corridor geometry for Slice C tribute reach, staple-vs-wealth tribute composition, and vassal loyalty decay.
2. `WarfareEconomy.ProjectedOffensivePower(WorldState w, Camp attacker, int targetTile)` and `WarfareEconomy.DefensivePower(WorldState w, Camp defender, double alliedDefensePower = 0)` — shared deterrence & Confederacy/Patron reinforcement math.
3. `WarfareEconomy.ExecuteSingleRaid(WorldState w, Camp attacker, Camp defender, RaidPlan plan, double alliedDefensePower, double years, TurnRecord record, List<PendingCapture> pendingCaptures)` — invoked directly when a Slice C coercive tribute demand is resisted!
4. `WarfareEconomy.TransferPeople(WorldState w, Camp from, Camp to, int count, bool fromCaptives, bool toCaptives, TurnRecord record, string kind)` and `WarfareEconomy.TransferLivestock(WorldState w, Camp from, Camp to, int maxAnimals, TurnRecord record)` — reused by Slice C captive & livestock tribute settlement.
5. `WarfareEconomy.CooperativeTrustFactor(Camp c)` and `WarfareEconomy.RecordPatronAction(Camp patron, double delta, double years)` — direct hooks for Slice C league trust and patron reliability reputation (`PatronReputation` / `PatronBand`).
6. `SettlementContact.PolityId` & `ObservedContactDto.PolityId` — already serialized and schema-32 safe for Slice C polity tagging.

---

## 8. Parallel Implementation Ownership Split & Verification Plan

### 8.1 Non-Colliding 3-Worker Split (Wave 1 -> Parallel Wave 2)

| Wave / Worker | Owned Files (Strictly Disjoint!) | Deliverable |
| --- | --- | --- |
| **Wave 1: `impl-b-core`** | `WarfareEconomy.cs` *(new)*, `CopperEconomy.cs`, `Model.cs`, `Workforce.cs`, `Demography.cs`, `CoupledDemography.cs`, `SaveCodec.cs` | Core authoritative state, `ChalcolithicSettings` Slice B fields + `[OnDeserializing]` Slice-A save compatibility, `WorkforceRoles.Retinue` (`All` only), per-cohort `AdditionalMortality`, `FortificationSite` & combat/captives/`M` ODE engine, `SaveCodec` canonicalization & invariants. |
| **Wave 2A: `impl-b-econ`** *(parallel with 2B)* | `NeolithicProduction.cs`, `MaterialEconomy.cs`, `ProductionDemand.cs`, `DemandControl.cs`, `EconomicPlanner.cs`, `EconomicIntents.cs`, `Trade.cs`, `CivicGovernance.cs`, `Fission.cs`, `Immigration.cs`, `SocialRelocation.cs`, `GenerationalEconomy.cs`, `TurnResolver.cs`, `TurnPlanning.cs` | Fortification & `CopperWeapons` recipes/trade, `DemandControl` Continuity/Development + `MartialAusterity`, `TradeMarginMultiplier`, `SocialCohesion` & captive stratification hooks, free-resident Fission/Immigration guards, full one-way turn pipeline integration. |
| **Wave 2B: `impl-b-agency`** *(parallel with 2A)* | `ContactKnowledge.cs`, `PlanningIndex.cs`, `ObservationContract.cs`, `ActionContract.cs`, `Agents.cs`, `OpeningGame.cs`, `ChalcolithicOpeningConfig.json`, `Tools/Headless/ChalcolithicSliceBChecks.cs` *(new)*, `Program.cs`, `Anthropocene.Headless.csproj` | Dated qualitative military intelligence (`ContactSource.Raid`/`Scout`, bands, zero raw `M` leaks), schema-32 additive DTOs + `BuildForValidation` `RaidTargetCamps`, `MartialFocus`/`SecurityPosture`/`LaunchRaid` validation & legal masks, broad-spectrum heuristic AI, profile update, and fixed suite #86. |

### 8.2 Fixed Suite: `Tools/Headless/ChalcolithicSliceBChecks.cs` (`--chalcolithic-b-only`, Suite #86)
Register `<Compile Include="ChalcolithicSliceBChecks.cs" />` in `Tools/Headless/Anthropocene.Headless.csproj` and add `--chalcolithic-b-only` + suite #86 in `Tools/Headless/Program.cs`:

| # | Test Case | Asserted Invariants |
| --- | --- | --- |
| 1 | `LegacyAndSliceAOptInBitExactness` | Worlds with `Chalcolithic == null` and `Chalcolithic.Enabled == true, WarfareEnabled == false` match pre-Slice-B fingerprints bit-identically; `WorkforceRoles.Specialists` excludes `Retinue`; `OrderRules` rejects `MartialFocus`/`SecurityPosture`/`LaunchRaid` and `Retinue` assignment when `!WarfareEnabled`. |
| 2 | `ConfigValidationAndSliceASaveCompatibility` | `ChalcolithicOpeningConfig.json` loads & validates cleanly; invalid warfare bounds throw `ArgumentException`; a simulated Slice-A save (missing all Slice B fields) deserializes with `WarfareEnabled == false` and valid defaults without throwing. |
| 3 | `BaselineNeolithicVsCopperEscalation` | Pre-`CopperWorking` settlements execute baseline stone/militia raids and build Tier-1 `Ditch & Palisade`; `CopperWeapons` + `Retinue` measurably multiply breach/combat power, and combat/peacetime wear recasts exact `85%` mass back into `CopperIngots` (global copper mass conservation `<= 1e-9`). |
| 4 | `FortificationTiersLifecycleAndDeterrence` | Tier-1 (`Ditch & Palisade`) unlocks without `CopperWorking`, Tier-2 (`Ramparts`) requires `Construction` + Complexity/Village threshold; `CopperTools` speeds wall construction `2.0×`; walls stay with parent on fission, release (`Camp = -1`) on move, are non-retroactive within build turn, and raise attacker casualties / deter opportunistic AI raids. |
| 5 | `SmoothCalendarDtInvariance` | `AdvanceMartialEthos` ODE, `FortificationSite` `RetainCapital`, captive assimilation/escape remainders, and continuous raiding hazard integrals match across `1×20yr`, `4×5yr`, and `20×1yr` (`M` & walls `< 1e-11`; no short-turn raid-frequency explosion). |
| 6 | `CombatDeathsDemographyAndHunterIsolation` | Violent raid casualties flow strictly through `PhysicalDemography` (`AdditionalDeaths` -> `record.Deaths`), satisfying `Sum(LinkedPopulation) == peopleBefore + Growth - Deaths`; detached scouting hunters away from camp suffer **zero** home-raid casualties. |
| 7 | `LootPriorityDistanceDecayAndNonHusbandryHerds` | Loot obeys exact priority (Livestock -> Captives -> Portable Copper/Cloth/Pots -> steeply overland-capped Food); River & Sailing corridors (`TradeCorridorIndex`) extend raid range and food transport retention while impassable ocean blocks non-Sailing overland raids; non-husbandry attackers convert plundered herds cleanly to carcass food without orphaned herds. |
| 8 | `FixedCapitalDestructionAndIndirectCascade` | Successful sack damages `Pots`, `FixedHousing`, `Kilns`, `Smelters`, `Fortifications`, and post-resource `CultivationCapital` (zero retroactive current-turn harvest change), triggering real storage spoilage & exposure/QoL shock. |
| 9 | `CaptivesLifecycleConservationAndStratification` | Captured people conserve total world population (`(-k)+(+k)=0`), share physical food/shelter/demography, cannot be `Steward`/`Retinue`/`Dispatch`, push `CivicStratification` upward, are protected from Fission/Immigration free-resident splits, escape when under-policed (conserved return to origin -> refuge -> isolated self-emancipation), and assimilate faster at Pacifistic `M < 0` than Warlike `M > 0`. |
| 10 | `MartialEthosOrthogonalityAndHysteresis` | Four archetypes (`Stratified+Pacifistic`, `Stratified+Warlike`, `Egalitarian+Warlike`, `Egalitarian+Pacifistic`) diverge cleanly from physical geography & history; scarred frontier camp retains positive `M` hysteresis after threats vanish yet reverses cleanly under sustained trade/`Conciliatory` steering. |
| 11 | `SymmetricPoleTradeOffs` | `M < 0` measurably lowers `Trade.Respond` margin, strengthens `Immigration` pull, speeds captive assimilation, and raises civic cohesion; `M > 0` boosts combat cohesion, lowers `MartialAusterity` friction, and increases idle-warrior peacetime feud friction — confirming neither pole dominates unconditionally. |
| 12 | `ObservationSafeDatedMilitaryIntelAndSchema32` | `AgentObservation.SchemaVersion == 32`; Hunter scouting, trade, kinship, and raids refresh dated qualitative bands on `ObservedContactDto`; unrefreshed contacts stay frozen at `IntelTurn`; foreign observations NEVER leak raw `CivicMartialEthos`, exact `Population`, exact `CopperWeapons`, or hidden stocks. |
| 13 | `DemandControlSurvivalSanctityAndMartialAusterity` | Under food stress, `Survival` meals and `Protected` clothing ALWAYS outrank `Retinue`, `CopperWeapons`, and walls; `MartialAusterity` throttles non-military Development to accelerate urgent walls/weapons without starving residents. |
| 14 | `UnifiedOrdersFlightEvasionAndNonDegenerateAI` | Player 0, Native AI, and RL validate identical `MartialFocus`/`SecurityPosture`/`LaunchRaid` legal actions (including via `BuildForValidation`); target camp `Move` on same turn results in `Status = "Evaded"`; heuristic AI respects pacifistic/trade-partner/fortification deterrence gates. |
| 15 | `SaveCodecRoundtripAndParallelDeterminism` | `SaveCodec.Save`/`Load` preserves exact `Fingerprint`, `Fortifications`, `Captives`/`CaptiveOrigins`, `CopperWeapons`, `CivicMartialEthos`, and dated `SettlementContact` intel; `Sequential` vs `Desktop` parallel runs produce bit-identical fingerprints and `TurnRecord.Raids`. |

### 8.3 Multi-Seed Native Heuristic Sweep & 3,000-Camp Scale Gate
Run 15–25 post-Neolithic turns on `ChalcolithicOpeningConfig.json` (`WarfareEnabled = true`) across at least 3 `Continents` seeds and 2 `Archipelagos` seeds, plus a 3,000-camp scaling benchmark:
- **Coexistence & Non-Degeneracy Gate:** Confirm non-zero raids, Tier-1 & Tier-2 fortifications, `CopperWeapons` casting/recasting, and conserved captive holdings coexist alongside flourishing low-`M` trade hubs (`M < -0.20`), warlike frontiers (`M > +0.20`), and zero continent-wide mutual-annihilation collapse (aggregate population remains healthy and comparable to Slice A within expected raiding redistribution).
- **Scale Gate:** Median turn-resolution overhead `< 8%` vs Slice A at 3,000+ camps; zero `O(C^2)` regressions; zero invariant or conservation exceptions across every seed.
