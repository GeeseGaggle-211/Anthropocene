# Anthropocene — Chalcolithic Slice D Technical Contract
**Steward Political Bandwidth, Direct Directives, Civic-Gated Annexation, Forced Nucleation & Generational Cycling**

**Status:** Normative technical contract for Slice D implementation (branch `features/chalcolithic-copper-polities`, stacked directly on Slice A [`ChalcolithicSliceAContract.md`](ChalcolithicSliceAContract.md), Slice B [`ChalcolithicSliceBContract.md`](ChalcolithicSliceBContract.md), and Slice C [`ChalcolithicSliceCContract.md`](ChalcolithicSliceCContract.md)).  
**Conceptual parent:** [`ChalcolithicConceptualPlan.md`](ChalcolithicConceptualPlan.md) (§2 and §6).  
**Contract dependencies:** `AGENTS.md` (Anthropocene Engineering Doctrine), [`TurnResolutionPasses.md`](TurnResolutionPasses.md), [`CivicGovernance.md`](CivicGovernance.md), [`EconomicControlContract.md`](EconomicControlContract.md), [`DemographyQoLContract-v1.1.md`](DemographyQoLContract-v1.1.md), [`ContactKnowledge.md`](ContactKnowledge.md), [`Performance.md`](Performance.md), [`ChalcolithicSliceAContract.md`](ChalcolithicSliceAContract.md), [`ChalcolithicSliceBContract.md`](ChalcolithicSliceBContract.md), [`ChalcolithicSliceCContract.md`](ChalcolithicSliceCContract.md).  
**Language constraint:** `Tools/Headless/Anthropocene.Headless.csproj` targets `net8.0` with `<LangVersion>9</LangVersion>` and `<EnableDefaultCompileItems>false</EnableDefaultCompileItems>`. All simulation files under `Assets/_Anthropocene/Simulation/*.cs` and headless checks under `Tools/Headless/*.cs` MUST use valid C# 9 syntax (block-scoped namespaces, no collection expressions, no primary constructors, no `required` members).

---

## 1. Engineering Doctrine Compliance Header

| Doctrine Dimension | Slice D Commitment |
| --- | --- |
| **Authoritative State** | 1. `ChalcolithicSettings.GovernanceEnabled` (`[OptionalField] bool`, default `false` in C#, `true` in `ChalcolithicOpeningConfig.json` once Slice D lands) plus all validated Slice D levers on `ChalcolithicSettings` (`CopperEconomy.cs`), with `[OnDeserializing]` defaults preserving 100% compatibility for legacy, Slice A, Slice B, and Slice C saves.<br>2. Activation of Slice C's pre-placed `[OptionalField]` seams on `TributePact` (`Polities.cs`): `DirectiveKind` (`int`, cast to `SubordinateDirective` `0..4`), `BandwidthCost` (`double`), `DirectlyIntegrated` (`bool`, `true` iff `Kind == PactKind.DirectAnnexed`), and `PactKind.DirectAnnexed = 3`. **NEVER stored on `CampInventory`.**<br>3. Activation and additive extension of `WorldState.Polities.CapitalStates` (`[OptionalField] List<PolityCapitalState>`, sparse — created only for active overlord capitals, sorted ascending by `Camp`, already canonicalized by `PolityGraph.CanonicalCopy()`): existing `Camp`, `BandwidthCapacity`, `BandwidthLoad`, `OverextensionRatio`, plus additive `[OptionalField]` generational cycling state (`ReignYears`, `Legitimacy`, `SuccessionCount`, `RecentShockSeverity`, `LastEnforcementEfficacy`, `ShockPostureApplied`).<br>4. Zero new fields on `Tile` (`365 bytes/tile` unchanged), zero new fields on `CampInventory`, zero new `WorkforceRoles` (reuses `WorkforceRoles.Steward` from PR #51 and `WorkforceRoles.Retinue` from Slice B), and zero new `Order` serialization fields (uses `Destination == -1` and discrete option codes in `Order.Population`). |
| **Transient (Non-Authoritative) State** | Per-turn `GovernanceDirectiveSpec` computed inside `PolityPlan` / `Camp.PolityObligation` (active directive kind, enforcement efficacy $\eta_{\text{enf}} \in [0.25, 1.0]$, target deltas for `DemandControl`), `ConquestPlan` entries in `PolityPlan` carrying `ConquestMode` (`HarshSubjugation` / `ForcedNucleation` / `DirectAnnexation`) onto resisted `BackedRaids`, and `DraftIntent.PolityStamp` updated to hash active directive and overextension state. Never saved or fingerprinted. |
| **Temporal Abstraction (`SmoothCalendar` Safety)** | **Strictly `O(1)` in elapsed turn duration `dt`. Zero hoarded mana. Zero sub-turn ticks.**<br>- **Steward Administrative Bandwidth:** Instantaneous per-turn continuous flow ratio $\Omega = B_{\text{load}} / \max(0.25, B_{\text{cap}})$ — both Steward labor capacity and sustained political governance load are continuous rates per unit time, making $\Omega$, $\eta_{\text{enf}}$, and `OverextensionPenalty` **exact invariants of `dt`** with zero stockpiled currency.<br>- **Institutional Legitimacy & Shock EMA:** Closed-form exponential relaxation via `CivicGovernance.Relax(..., dt)` (semigroup-exact across `1×20yr == 2×10yr == 4×5yr == 20×1yr` to `< 1e-11`).<br>- **Generational Succession Clock:** Physical-year accumulator `ReignYears += dt` crossing deterministic keyed reign thresholds $T_k = T_{\text{reign}} \cdot (0.75 + 0.50 \cdot u_k)$ keyed to `(Seed, 810, CampId, SuccessionCount)` (never `w.Turn`!), carrying exact remainder `ReignYears -= T_k` so succession events occur at identical physical years regardless of `SmoothCalendar` step compression.<br>- **Directives & Annexation Effects:** Scale analytically with `horizon.Years` inside `DemandControl` and `PolityEconomy`. |
| **Computational Scaling (Current, 3,000+ Camps, RL)** | Let $C$ = live camps ($C = 3{,}000+$ at mature-empire scale), $|P| \le C$ = active vertical pacts (single-tier depth-$\le 1$ forest invariant from Slice C), $D_{\text{pat}} \le 12$ = `MaxTributariesPerOverlord`, $K_{\text{con}}$ = bounded local contacts per camp.<br>- `GovernanceEconomy.ComputeBandwidth` & `UpdateCapitalStates`: single linear pass $O(C + |P|)$ using $O(1)$ `TradeCorridorIndex` and cached `WarfareEconomy.EffectiveDistance` lookups (`< 0.15 ms` at 3,000 camps).<br>- `DemandControl` political Steward request + directive priority adjustment: $O(1)$ per camp (at most 1 extra `LabourRequest` for capitals + at most 1 directive bias on subordinates).<br>- `ExecuteForcedNucleation`: $O(\text{local radius-1} + |\text{victim herds/hunters}|)$ — strictly local, zero global scans.<br>- `AdvanceGenerationalCycling`: $O(|\text{CapitalStates}| + |P|) \le O(C)$ linear pass (`< 0.10 ms` at 3,000 camps).<br>- `HeuristicTribePolicy.DecideGovernanceOrders` & `LegalActions.Build`: $O(D_{\text{pat}} + K_{\text{con}})$ per camp.<br>**ZERO $O(C^2)$ global scans. Target incremental overhead `< 4%` over Slice C (`< 15%` total A+B+C+D over pre-Chalcolithic baseline) at 3,000+ camps.** |
| **RL & Observation Safety** | **`AgentObservation.SchemaVersion` stays `32`** via strictly additive default-zero fields on `ObservationDto`, `ObservedSettlementDto`, and `ObservedSubordinateDto`, preserving all 87 prior fixed suites untouched and avoiding a destructive rewrite of single-camp `AgentObservation`.<br>- Human Player 0, Native AI, and RL share identical `OrderKind.IssueDirective` and `OrderKind.AnnexOrSubjugate` (`Destination == -1`).<br>- Unified multi-settlement telemetry (`IntegratedSubordinates`: `ObservedIntegratedSubordinateDto[]`) is exposed **ONLY** to the owning capital for `DirectlyIntegrated == true` subordinates; indirect vassals continue exposing ONLY coarse `LoyaltyBand` (`0..4`), never private foreign food/stocks/exact troops.<br>- Pre-validated compact target arrays (`GovernanceDirectiveTargets`, `GovernancePeacefulAnnexTargets`, `GovernanceConquestTargets`) populate on `SettlementObservation` even when `forValidation == true`, keeping `BuildForValidation.KnownSettlements` empty (`AgentContractChecks.cs:258`) in every mode! |
| **Rejected Architectures** | 1. **Hoarded abstract political-point "mana"** spent like arcade currency to force obedience (violates physical simulation doctrine and `SmoothCalendar` duration invariance).<br>2. **Rewriting `AgentObservation` / `Ownership.Bind` / `Camp.SocietyId` into monolithic multi-camp empires** (would break `Society`-per-settlement economics, `Fission`, `SaveCodec`, and dozens of existing tests; unified governance is achieved cleanly via `DirectlyIntegrated` edges, direct directives, and `IntegratedSubordinates` telemetry).<br>3. **Removing razed camps from `WorldState.Camps`** (breaks `TurnResolver.cs:651` tile uniqueness, `NeolithicProduction.NormalizeFixedHousing`, `FisheryState.Normalize`, `Ownership.Bind`, and `History` lookups; razed camps stay in `w.Camps` with `Population == 0`, matching starved-camp extinction semantics).<br>4. **Setting `KilnSite.Camp = -1` or `WeirSite.Camp = -1` on abandonment/razing** (`KilnEconomy.cs:90` and `WeirEconomy.cs:124` throw `ArgumentException` on `s.Camp < 0`; razed kilns/weirs MUST be removed from `w.Kilns`/`w.Weirs`, while `Smelters` and `Fortifications` support `ReleaseAbandoned`).<br>5. **Applying `ApplySubordinateDirectives` post-hoc after `DemandController.Allocation` is already compiled** (would bypass `DemandControl`'s exact bundle feasibility solver and risk violating `Survival` meal sanctity; directives MUST enter `DemandController.Plan` as bounded Continuity/Development priorities strictly below `Survival` and `Protected`).<br>6. **Per-turn random coin-flip succession crises** (creates step-count drift under `SmoothCalendar` duration splitting; replaced by deterministic keyed physical-year `ReignYears` clock + continuous `dt`-exact `Legitimacy` relaxation).<br>7. **Arbitrary hard cap of 2–3 settlements regardless of civic development** (instead, Steward flow bandwidth + nonlinear distance overhead organically creates compact cores ringed by dubious vassals). |
| **Validation Strategy** | 1. Legacy (`Chalcolithic == null`), Slice A-only, Slice B-only, and Slice C-only (`GovernanceEnabled == false`) bit-exactness across all 87 prior fixed suites.<br>2. Dedicated deterministic fixed suite `Tools/Headless/ChalcolithicSliceDChecks.cs` (`--chalcolithic-d-only`, registered as fixed suite #88 in `Program.cs` & `Anthropocene.Headless.csproj`) covering all 16 contract categories (§9.1).<br>3. Final Master Benchmark & Broad-Spectrum Ecosystem Validation (§10): full **88/88** fixed suite green, **80-tribe & 320-tribe (1,000–3,000-camp)** scale profiling vs pre-Chalcolithic baseline, and **8-seed (`5 Continents + 3 Archipelagos`)** polity-spectrum census confirming all 6 historical archetypes coexist organically. |

---

## 2. Opt-In Gating Inside `ChalcolithicSettings` & Backward Compatibility

### 2.1 Feature Gate Predicates (`Assets/_Anthropocene/Simulation/GovernanceEconomy.cs`)
Slice D lives under `SimulationConfig.Chalcolithic` behind `GovernanceEnabled` (default `false` in C#):

```csharp
public static bool Enabled(SimulationConfig cfg)
    => cfg?.Chalcolithic != null
       && cfg.Chalcolithic.Enabled
       && cfg.Chalcolithic.WarfareEnabled
       && cfg.Chalcolithic.PolitiesEnabled
       && cfg.Chalcolithic.GovernanceEnabled;

public static bool Enabled(WorldState w) => w != null && Enabled(w.Config);
```

- **Save Backward Compatibility (`DataContractSerializer`):**
  - Legacy, Slice A, Slice B, and Slice C saves lack Slice D `[OptionalField]` members on `ChalcolithicSettings` and `PolityCapitalState`.
  - Extend `ChalcolithicSettings.InitializeSliceDefaults(StreamingContext context)` (`[OnDeserializing]` in `CopperEconomy.cs`) to set `GovernanceEnabled = false` and copy every Slice D numeric lever from `new ChalcolithicSettings()` before XML overwrites any present fields.
  - Inside `ChalcolithicSettings.Validate(SimulationConfig cfg)`: run Slice D bounds checks **ONLY when `GovernanceEnabled == true`**.
  - On `PolityCapitalState` (`Polities.cs`), add `[OnDeserializing] private void InitializeGovernanceDefaults(StreamingContext context)` setting `Legitimacy = 0.75; LastEnforcementEfficacy = 1.0;` (keeping `ReignYears = 0; SuccessionCount = 0; RecentShockSeverity = 0; ShockPostureApplied = 0;`).
- **100% Bit-Exact Bypass Rule:** Whenever `!GovernanceEconomy.Enabled(cfg)`:
  - `PolityGraph.CapitalStates` remains `null`.
  - `PolityEconomy.OverextensionPenalty` returns `0.0`; `CanAcceptAdditionalSubordinate` runs Slice C's exact count check; `ApplySubordinateDirectives` is a no-op; `OnDecisiveCoerciveVictory` executes Slice C's exact `CoercedVassal` creation.
  - `OrderRules.Validate` rejects `IssueDirective` and `AnnexOrSubjugate`; `LegalActions.Build` emits zero Slice D actions.
  - `DemandControl`, `Trade`, `Agents`, `PlanningIndex`, `ObservationContract`, `TurnPlanning`, and `TurnResolver` run their exact pre-Slice-D code paths bit-identically. All 87 prior fixed suites remain untouched and green.
- **Opening Profile & CLI:** Once Slice D lands and passes all checks, flip `"GovernanceEnabled": true` and explicitly serialize every Slice D lever in `Assets/_Anthropocene/Resources/ChalcolithicOpeningConfig.json`. Add CLI flag `--governance` in `OpeningGame.cs` (enabling `Enabled = WarfareEnabled = PolitiesEnabled = GovernanceEnabled = true`).

### 2.2 Slice D Parameters on `ChalcolithicSettings` & `Validate()` Bounds
Appended to `ChalcolithicSettings` (`CopperEconomy.cs`) with `[System.Runtime.Serialization.OptionalField]`:

| Field | Default | Units / Semantics | `Validate()` Bounds (when `GovernanceEnabled`) |
| --- | --- | --- | --- |
| `GovernanceEnabled` | `false` | Master Slice D opt-in flag (`true` in `ChalcolithicOpeningConfig.json` once Slice D lands). | bool |
| **Physical Steward Bandwidth** | | | |
| `GovernanceBaseBandwidth` | `2.0` | Baseline personal-rule bandwidth capacity for an independent settlement at reference size `80` (scaled `[0.35, 1.25]`). | `> 0`, finite |
| `GovernanceBandwidthPerSteward` | `0.45` | Ongoing bandwidth capacity units generated per effective `Steward` (`S_eff`). | `> 0`, finite |
| `GovernanceDomesticStewardShare` | `0.65` | Fraction of `RequiredStewards` counted as domestic-primary (contributing `GovernanceDomesticSynergy = 0.35` each; excess Stewards contribute `1.00`). | `[0, 1.0]` |
| `GovernanceDomesticStewardSynergy` | `0.35` | Shared polity-administration contribution per domestic-primary Steward. | `[0, 1.0]` |
| `GovernanceComplexityGain` | `1.20` | Complexity multiplier gain `1 + gain * C` on Steward administrative throughput. | `[0, 4.0]` |
| `GovernanceAccountingMultiplier` | `1.65` | Throughput multiplier when capital holds PR #51 Tier 3A `TokensAndAccounting`. | `[1.0, 4.0]` |
| `MaxPoliticalStewardFraction` | `0.08` | Cap on extra political `Stewards` requested by `DemandControl` as a share of `FreePopulation`. | `[0, 0.25]` |
| **Bandwidth Cost Hierarchy** | | | |
| `BandwidthCostConfederacy` | `0.15` | Lowest base bandwidth cost of peer Confederacy membership (`+0.04` per peer beyond 2 -> `0.15..0.21` at `12` members). | `> 0`, finite |
| `BandwidthCostPatronClient` | `0.45` | Light base bandwidth cost of an indirect voluntary `PatronClient` tie. | `> 0`, finite |
| `BandwidthCostHegemonicClient` | `0.75` | Moderate base bandwidth cost of an indirect `HegemonicClient` tie. | `> 0`, finite |
| `BandwidthCostCoercedVassal` | `1.10` | Base bandwidth cost of an indirect `CoercedVassal` subject. | `> 0`, finite |
| `BandwidthCostDirectAnnexed` | `2.20` | Heavy base bandwidth cost of a `DirectlyIntegrated` core settlement. | `> BandwidthCostCoercedVassal`, finite |
| `BandwidthIndirectDistanceSlope` | `0.06` | Gentle effective-distance overhead slope for indirect pacts (`1 + slope * d_eff`). | `[0, 0.50]` |
| `BandwidthDirectDistanceSlope` | `0.22` | Steep effective-distance overhead slope for direct annexation & directives (`1 + slope * d_eff + quad * d_eff^2`). | `[BandwidthIndirectDistanceSlope, 1.0]` |
| `BandwidthDirectDistanceQuad` | `0.025` | Quadratic distance friction on `DirectAnnexed` (enforces compact cores!). | `[0, 0.25]` |
| `BandwidthDirectiveFortify` | `1.10` | Base surcharge for `SubordinateDirective.FortifyPriority`. | `> 0`, finite |
| `BandwidthDirectiveExport` | `1.45` | Base surcharge for `SubordinateDirective.ExportCopperOrCraft`. | `> 0`, finite |
| `BandwidthDirectiveLevy` | `1.60` | Base surcharge for `SubordinateDirective.LevyMobilization`. | `> 0`, finite |
| `BandwidthDirectiveTribute` | `1.30` | Base surcharge for `SubordinateDirective.TributeFocus`. | `> 0`, finite |
| `IntegratedDirectiveDiscount` | `0.65` | Directive surcharge multiplier for `DirectlyIntegrated` towns (shared accounting/offices). | `(0.20, 1.0]` |
| **Overextension Feedback** | | | |
| `OverextensionEnforcementExponent` | `1.15` | Smooth enforcement degradation exponent $\eta_{\text{enf}} = \operatorname{clamp}(\Omega^{-p}, 0.25, 1)$. | `[0.5, 3.0]` |
| `OverextensionLoyaltyPenaltyScale` | `0.45` | Multiplier converting excess overextension $(\Omega - 1)_+$ into peripheral loyalty equilibrium penalty. | `[0, 2.0]` |
| `OverextensionDistanceSlope` | `0.12` | Extra peripheral distance amplification `0.60 + slope * d_eff` on overextension loyalty decay. | `[0, 0.50]` |
| `NonIntegratedDirectiveResentment` | `0.08` | Loyalty equilibrium penalty when issuing explicit directives to a non-integrated vassal. | `[0, 0.35]` |
| **Conquest, Forced Nucleation & Civic-Gated Annexation** | | | |
| `AnnexMinComplexity` | `0.45` | Minimum capital `CivicComplexity (C)` required for civic-gated Direct Annexation. | `[0.10, 0.95]` |
| `AnnexMinStewards` | `4` | Minimum staffed `Stewards` at the capital required for Direct Annexation. | `1..50` |
| `AnnexMaxEffectiveDistance` | `5.0` | Max corridor-discounted effective distance $d_{\text{eff}}$ for Direct Annexation (`5` overland, `10` river, `10` Sailing!). | `[1.5, 10.0]` |
| `AnnexMaxProjectedOverextension` | `1.15` | Max post-annexation $\Omega_{\text{after}}$ permitted to execute Direct Annexation. | `[0.80, 1.80]` |
| `PeacefulAnnexMinLoyalty` | `0.72` | Minimum existing subordinate `Loyalty` required for peaceful `AnnexOrSubjugate(mode: 0)`. | `[0.50, 0.98]` |
| `IntegratedExtractionFrictionFactor` | `0.55` | Extraction-resistance multiplier (`-45%` friction) on `DirectlyIntegrated` towns. | `(0.10, 1.0]` |
| `IntegratedTradeMarginReduction` | `0.60` | Trade margin reduction (`0.40×` margin) between capital and `DirectlyIntegrated` towns. | `[0, 0.85]` |
| `IntegratedTradeRangeBonus` | `3` | Extra trade range between capital and `DirectlyIntegrated` towns. | `0..8` |
| `IntegratedDefenseShare` | `0.85` | Share of capital projected defense committed to a raided `DirectlyIntegrated` town. | `[PatronDefenseShare, 1.0]` |
| `ForcedNucleationBreachThreshold` | `0.65` | Minimum `BackedRaid` breach ratio to raze and forced-nucleate a defeated target. | `[VassalSubjugationBreachThreshold, 1.0]` |
| `NucleationMaxEffectiveDistance` | `4.0` | Max $d_{\text{eff}}$ from victor capital to execute `ForcedNucleation` (synoecism). | `[1.5, 8.0]` |
| `NucleationCaptiveShare` | `0.45` | Share of razed free survivors taken as `Captives` into victor capital (`55%` stay free: `70%` nucleated to capital, `30%` flee to nearest refuge). | `[0.10, 0.85]` |
| `NucleationCapitalFreeShare` | `0.70` | Share of non-captive razed free survivors nucleated directly into victor capital (remainder flees to nearest alive refuge camp within `CaptiveEscapeRefugeRange`, fallback to victor). | `[0.30, 1.0]` |
| `HarshSubjugationInitialLoyalty` | `0.35` | Starting `Loyalty` on early/low-civic `HarshSubjugation` (`TributeTierHeavy`, requires active Retinue deterrence). | `[0.15, 0.60]` |
| **Generational Cycling & Cultural Shock Posture** | | | |
| `MeanReignYears` | `22.0` | Mean ruler-reign generation period $T_{\text{reign}}$ (keyed range `[16.5, 27.5]` yr). | `[8.0, 60.0]` |
| `SuccessionShockBase` | `0.34` | Raw legitimacy & vassal-loyalty shock on succession for a zero-durability warlord (mitigated up to `75%` by $I_{\text{dur}}$). | `[0, 0.80]` |
| `LegitimacyRelaxRate` | `0.040` | Annual exponential relaxation rate $\lambda_{\text{leg}}$ of `PolityCapitalState.Legitimacy` ($t_{1/2} \approx 17.3$ yr). | `> 0`, finite |
| `ShockMemoryRelaxRate` | `0.045` | Annual exponential decay rate of `PolityCapitalState.RecentShockSeverity`. | `> 0`, finite |
| `LegitimacyDefeatShock` | `0.30` | Immediate `Legitimacy` drop when capital suffers a raid defeat (mitigated by $I_{\text{dur}}$). | `[0, 0.80]` |
| `LegitimacyFamineShock` | `0.25` | Immediate `Legitimacy` drop when capital suffers acute famine (`FoodNeedsMetRatio < 0.80`). | `[0, 0.80]` |
| `PolityFractureLegitimacyThreshold` | `0.25` | `Legitimacy` floor below which succession/crisis triggers peripheral vassal fracture cascade. | `(0.05, 0.60]` |
| `CoreDeintegrationLegitimacyThreshold` | `0.15` | Extreme collapse floor (with $\Omega > 1.25$) where outer `DirectlyIntegrated` towns revert to autonomous `CoercedVassal`. | `(0, PolityFractureLegitimacyThreshold)` |
| `MartialShockTradeFriction` | `0.15` | Extra bilateral foreign trade margin penalty during martial warlord crisis escalation (`M > 0`). | `[0, 0.50]` |

---

## 3. Physical Steward Administrative Bandwidth (`GovernanceEconomy.cs` — Zero Mana)

### 3.1 Authoritative State Extensions (`Polities.cs`)
Activate Slice C's pre-placed seam fields without altering any serialized Slice C field names or types:

```csharp
namespace Anthropocene.Simulation
{
    // Extend Slice C PactKind (0..2 unchanged):
    public enum PactKind
    {
        PatronClient = 0,
        HegemonicClient = 1,
        CoercedVassal = 2,
        DirectAnnexed = 3 // Slice D civic-gated integrated core town
    }

    // Stored in TributePact.DirectiveKind (existing [OptionalField] int):
    public enum SubordinateDirective
    {
        None = 0,                // Autonomous local Elder (zero directive bandwidth surcharge)
        FortifyPriority = 1,     // Elevate FortificationConstruction/Maintenance priority
        ExportCopperOrCraft = 2, // Elevate CopperOre/Ingots/Tools & Cloth output/export
        LevyMobilization = 3,    // Raise Retinue/militia levy boost to Overlord defense/projection
        TributeFocus = 4         // Prioritize full tribute delivery above local Development
    }

    // Encoded in Order.Population for OrderKind.AnnexOrSubjugate (Destination == -1):
    public enum ConquestMode
    {
        PeacefulAnnex = 0,        // Integrate willing loyal nearby subordinate (no raid)
        ConquerAnnex = 1,         // Backed conquest campaign -> DirectAnnexed if civic gate holds
        ConquerNucleate = 2,      // Backed conquest campaign -> Raze / Forced Nucleation (synoecism)
        ConquerHarshSubjugate = 3 // Backed conquest campaign -> Heavy CoercedVassal (early/low-civic)
    }

    // Extended in place in Polities.cs (already canonicalized by PolityGraph.CanonicalCopy()):
    [Serializable]
    public sealed class PolityCapitalState
    {
        public int Camp;
        public double BandwidthCapacity, BandwidthLoad, OverextensionRatio;
        [System.Runtime.Serialization.OptionalField] public double ReignYears;
        [System.Runtime.Serialization.OptionalField] public double Legitimacy = 0.75;
        [System.Runtime.Serialization.OptionalField] public int SuccessionCount;
        [System.Runtime.Serialization.OptionalField] public double RecentShockSeverity;
        [System.Runtime.Serialization.OptionalField] public double LastEnforcementEfficacy = 1.0;
        [System.Runtime.Serialization.OptionalField] public int ShockPostureApplied; // 0=None, 1=Martial, 2=Mercantile

        [System.Runtime.Serialization.OnDeserializing]
        private void InitializeGovernanceDefaults(System.Runtime.Serialization.StreamingContext context)
        {
            Legitimacy = 0.75;
            LastEnforcementEfficacy = 1.0;
        }
        public PolityCapitalState Copy() => (PolityCapitalState)MemberwiseClone();
    }
}
```

### 3.2 Continuous Per-Turn Flow Capacity $B_{\text{cap}}(w, c)$ (`O(1)` in `dt`, Zero Carryover)
Evaluated purely from committed camp state (never stored as spendable points):
1. **Personal-rule baseline:**
   $$B_0(c) = \text{GovernanceBaseBandwidth} \cdot \operatorname{clamp}\!\left(\frac{c.\text{Population}}{80.0},\; 0.35,\; 1.25\right)$$
2. **Physical Steward administrative flow (`WorkforceRoles.Steward` from PR #51):**
   - If `!CivicGovernance.Enabled(cfg)`: $S_{\text{eff}} = 0$, $B_{\text{cap}} = B_0(c)$ (warlord chiefdom capacity only; Direct Annexation stays locked!).
   - If `CivicGovernance.Enabled(cfg)`:
     - $S_{\text{tot}} = \text{CultivationEconomy.Workers}(c, \text{WorkforceRoles.Steward})$
     - $S_{\text{dom}} = \text{CivicGovernance.RequiredStewards}(w, c)$
     - $S_{\text{core}} = \min(S_{\text{tot}},\; \text{GovernanceDomesticStewardShare} \cdot S_{\text{dom}})$
     - $S_{\text{pol}} = \max(0,\; S_{\text{tot}} - S_{\text{core}})$
     - $S_{\text{eff}} = \text{GovernanceDomesticStewardSynergy} \cdot S_{\text{core}} + S_{\text{pol}}$
     - $C = \operatorname{clamp}(c.\text{CivicComplexity}, 0, 1)$, $\text{cov} = 0.60 + 0.40 \cdot \text{CivicGovernance.CivicCoverage}(w, c)$
     - $\text{has3A} = \text{CivicGovernance.HasAccounting}(w, c)$ (`CivicPrecedents.TokensAndAccounting`, PR #51 Tier 3A)
     - $f_{\text{align}} = \sqrt{\max(1.0,\; \text{CivicGovernance.AlignmentFriction}(w, c))}$
     $$B_{\text{cap}}(w, c) = B_0(c) + \text{GovernanceBandwidthPerSteward} \cdot S_{\text{eff}} \cdot \big(1 + \text{GovernanceComplexityGain} \cdot C\big) \cdot \text{cov} \cdot \frac{\text{has3A} ? \text{GovernanceAccountingMultiplier} : 1.0}{f_{\text{align}}}$$

### 3.3 Exact Bandwidth Cost Hierarchy & Corridor Distance Relief (`TradeCorridorIndex`)
For any capital $o$ and subordinate $s$, let $d_{\text{eff}}(o, s)$ be the corridor-discounted effective distance from `PolityWarfareSeam.EffectiveDistance(w, o, s, out _, out bool sameRiver, out bool sameSea)` — automatically reusing Slice A's `TradeCorridorIndex` (`0.50×` along connected river basins, `0.45×` across Sailing sea components, ruggedness-weighted overland!).

| Political Tie / Control Mode | Exact Bandwidth Load Formula | Illustrative Cost (River $d=6 \Rightarrow d_{\text{eff}}=3.0$ vs Overland $d=6 \Rightarrow d_{\text{eff}}=6.0$) |
| --- | --- | --- |
| **Peer Confederacy (`Confederacy`)** | $c_{\text{conf}}(L) = 0.60 \cdot (1 + 0.08 \cdot \max(0, |L.\text{Members}| - 2))$ | `0.60–0.89` (lightest!) |
| **Indirect Voluntary `PatronClient`** | $0.85 \cdot (1 + 0.08\,d_{\text{eff}})$ | `1.05` (river) vs `1.26` (overland) |
| **Indirect `HegemonicClient`** | $1.05 \cdot (1 + 0.08\,d_{\text{eff}})$ | `1.30` (river) vs `1.55` (overland) |
| **Indirect `CoercedVassal`** | $1.25 \cdot (1 + 0.08\,d_{\text{eff}})$ | `1.55` (river) vs `1.85` (overland) |
| **Civic-Gated `DirectAnnexed` (`DirectlyIntegrated`)** | $3.20 \cdot (1 + 0.30\,d_{\text{eff}} + 0.04\,d_{\text{eff}}^2)$ | `7.23` (river, viable!) vs `13.57` (overland, prohibitive!) |
| **Explicit `SubordinateDirective` Surcharge** | $b_{\text{dir}}(\text{dir}) \cdot (1 + 0.30\,d_{\text{eff}}) \cdot (\text{DirectlyIntegrated} ? 0.65 : 1.00)$<br>where $b_{\text{dir}} \in \{\text{Fortify}=1.40,\; \text{Tribute}=1.60,\; \text{Export}=1.80,\; \text{Levy}=2.00\}$ | Annexed river town (`Fortify`): `+1.73`; Overland vassal (`Levy`): `+5.60`! |

- **Total Capital Load & Overextension Ratio:**
  $$B_{\text{load}}(o) = \mathbb{1}[o \in L] \cdot c_{\text{conf}}(L) + \sum_{p:\, p.\text{OverlordCamp} == o.\text{Id}} p.\text{BandwidthCost}, \qquad \Omega(o) = \frac{B_{\text{load}}(o)}{\max(0.25,\; B_{\text{cap}}(w, o))}$$

### 3.4 Smooth Overextension Feedback (`OverextensionPenalty` & Enforcement Degradation)
Whenever $\Omega(o) > 1.0$:
1. **Polity-Wide Enforcement Efficacy ($\eta_{\text{enf}}(o) \in [0.25, 1.0]$):**
   $$\eta_{\text{enf}}(o) = \Omega(o) \le 1.0 \;?\; 1.0 \;:\; \operatorname{clamp}\!\big(\Omega(o)^{-\text{OverextensionEnforcementExponent}},\; 0.25,\; 1.0\big)$$
   - Scales every active Directive's target weight inside `DemandControl` and levy contribution linearly by $\eta_{\text{enf}}(o)$.
   - Scales `DirectlyIntegrated` extraction-friction relief (`1 - (1 - 0.55) * eta_enf`) and internal trade discount (`0.60 * eta_enf`).
   - Caps voluntary/coerced tribute compliance $\phi_{\text{comply}}$ at `min(phi_comply(L), 0.50 + 0.50 * eta_enf)`.
2. **Distance-Amplified Peripheral Vassal Loyalty Decay (Plugging Directly into Slice C §4.4 $L_{\text{eq}}$!):**
   - Provide both the base polity overload `OverextensionPenalty(WorldState w, Camp overlord)` (returning `Clamp(0.45 * max(0, Omega - 1), 0, 0.75)`) AND the edge-aware overload used inside `PolityEconomy.Close`:
     $$\text{OverextensionPenalty}(w, o, p) = \begin{cases} 0 & \Omega(o) \le 1.0 \\ \operatorname{clamp}\!\Big(0.45 \cdot (\Omega(o) - 1.0) \cdot \big(0.60 + 0.12\,d_{\text{eff}}(o, s)\big) \cdot \big(p.\text{DirectlyIntegrated} ? 0.55 : 1.00\big),\; 0,\; 0.75\Big) & \Omega(o) > 1.0 \end{cases}$$
   - Plus non-integrated micromanagement friction inside $L_{\text{eq}}$: subtract `NonIntegratedDirectiveResentment (0.08)` whenever `p.DirectiveKind != 0 && !p.DirectlyIntegrated`.
   - **Emergent Core-Plus-Ring Guarantee:** Overextended capitals lose enforcement AND shed distant indirect vassals FIRST while preserving their compact river-linked annexed core!

### 3.5 Direct Directives & `DemandControl` Integration (Cross-Slice Seam Refinement!)
> **Cross-Slice Seam Catch (from Slice C §8.2):** Slice C's placeholder stub `PolityEconomy.ApplySubordinateDirectives(w, sub, pact, alloc)` was typed against `DemandController.Allocation`. Mutating an already-compiled `Allocation` post-hoc would bypass `DemandControl`'s exact bundle/material/food-room feasibility solver and risk violating `Survival` meal sanctity! Therefore, Slice D resolves directives **inside `DemandController.Plan`** via a pure `GovernanceDirectiveSpec` attached to `Camp.PolityObligation` during `PlanningCampAt` (while keeping `PolityEconomy.ApplySubordinateDirectives` as the canonical dispatch helper called inside `DemandController.Plan` during request construction!).

- **Directive Eligibility Matrix:**
  - `None (0)`: always legal on any active subordinate.
  - `FortifyPriority (1)`: legal on `DirectAnnexed`, `CoercedVassal`, `HegemonicClient`, AND `PatronClient` (defensive coordination!).
  - `ExportCopperOrCraft (2)`, `LevyMobilization (3)`, `TributeFocus (4)`: legal on `DirectAnnexed`, `CoercedVassal`, and `HegemonicClient` (**forbidden** on autonomous voluntary `PatronClient`!).
- **Exact Physical Effects of Active Directive (all scaled by $\eta_{\text{enf}}(o)$ and strictly BELOW `Survival` meals & `Protected` clothing!):**
  1. **`FortifyPriority (1)`:** Inside `DemandController.Plan`: boosts `fortBuild` (`FortificationConstruction`) `PriorityScore` by `1 + 2.0 * eta_enf` and moves `fortUpkeep` + up to `50% * eta_enf` of Tier-1/Tier-2 gap ahead of ordinary non-essential Development.
  2. **`ExportCopperOrCraft (2)`:** Inside `DemandController.Plan`: raises export smelting/casting/weaving Development priority (`CopperSmelting`, `CopperTools`, `CopperOre` extraction, `Cloth`) by `1 + 1.8 * eta_enf`, up to `ExportIngotCapPerTurn` while keeping `WoodFuelSafetyReserveFraction` intact; in `Trade.Plan`, gives capital priority tie-break (`+15%` valuation affinity) on that subordinate's exported ingots/tools/cloth!
  3. **`LevyMobilization (3)`:** Inside `DemandController.Plan`: adds a `Continuity` `WorkforceRoles.Retinue` request targeting `min(MaxRetinueFraction, 0.06 + 0.04 * eta_enf) * FreePop` (capped below `Survival` meals & `FreePop - Stewards`); inside `PolityEconomy`: raises that subordinate's levy multiplier to Overlord regional military projection from `+0.15 * Loyalty` to `+0.30 * Loyalty * eta_enf` (`+0.35 * eta_enf` if `DirectlyIntegrated`, still obeying Slice C's `+0.50` total overlord levy cap!).
  4. **`TributeFocus (4)`:** Inside `DemandController.Plan`: throttles subordinate's non-food `Development` requests by `(1 - 0.65 * eta_enf)` until active `TributeExports`, `CorveeLabor`, and `StapleFood` reserve margins are fully staffed; raises `phi_comply` floor by `+0.20 * eta_enf` (capped `<= 1.0`), at the cost of `-0.06` to subordinate's $L_{\text{eq}}$ when `!DirectlyIntegrated`!
- **Capital Political Steward Staffing inside `DemandControl.cs`:**
  - When `GovernanceEconomy.Enabled(w)` AND `CivicGovernance.StewardAvailable(w, c)` AND `c.PolityObligation?.DesiredPoliticalStewards > 0`:
    - Submit a pure-labor `LabourRequest("polity stewards", ServiceClass.Continuity, WorkforceRoles.Steward, desiredForCurrentLoad)` strictly **below `Survival` meals & `Protected` clothing**, capped at `MaxPoliticalStewardFraction * FreePopulation` (never starving the capital to sustain an empire!).

---

## 4. Conquest Pathways: Harsh Subjugation, Forced Nucleation & Civic-Gated Direct Annexation

### 4.1 Early / Low-Civic Conquest Pathways
When a capital lacks the civic gate (`!CanDirectAnnex`) — or explicitly selects an early conquest mode via `AnnexOrSubjugate` — decisive military victory (`breach >= VassalSubjugationBreachThreshold`) on a resisted `DemandTribute` / `AnnexOrSubjugate` campaign dispatches inside `PolityEconomy.OnDecisiveCoerciveVictory`:

1. **Pathway 1A — Harsh Subjugation (`ConquestMode.ConquerHarshSubjugate`):**
   - Imposes `TributePact { Kind = PactKind.CoercedVassal, Form = BestLegalForm(w, victor, victim), AnnualBurdenShare = ch.TributeTierHeavy (0.24), Loyalty = ch.HarshSubjugationInitialLoyalty (0.35), PatronCredibility = 0.25, DirectlyIntegrated = false, ... }`.
   - With `Loyalty = 0.35 < VassalDubiousThreshold (0.50)` and `R_ext = 0.73`, the coerced subject immediately threatens quiet non-compliance/revolt unless the victor maintains strong active Retinue deterrence ($\rho_{\text{deter}} \ge 0.65$)!
2. **Pathway 1B — Razing / Forced Nucleation (`ConquestMode.ConquerNucleate`, Synoecism):**
   - **Preconditions:** `breach >= ch.ForcedNucleationBreachThreshold (0.65)`, `d_eff(victor, victim) <= ch.NucleationMaxEffectiveDistance (4.0)`, `victim.Population > 0`, `victor.Population > 0`. (If `breach` is in `[0.55, 0.65)`, falls back cleanly to `HarshSubjugation`!)
   - **Executed atomically in `GovernanceEconomy.ExecuteForcedNucleation(w, victor, victim, raid, record)` inside `PolityEconomy.Close` (BEFORE `Immigration`, `Fission`, and `TurnResolver.Invariants`):**
     1. **Exact Fixed-Capital & Operator Release (Verified Against Every Repo `Validate()`!):**
        - **Cultivation:** For every `t` in `w.Map.Radius(victim.Tile, 1)`: if `w.Tiles[t].CultivationOperator == victim.Id`, set `CultivationOperator = -1; CultivationOperatingFraction = 0;`.
        - **Irrigation:** `IrrigationEconomy.ReleaseAbandoned(w, victim.Id)`.
        - **Fishery sites:** For every `site` in `w.FisherySites`: if `site.OperatorCampId == victim.Id`, set `site.OperatorCampId = -1`; clear `victim.LastSelectedFishingGrounds.Clear()`.
        - **Fixed Housing:** `w.FixedHousing?.RemoveAll(s => s.CampId == victim.Id); NeolithicProduction.FixedHousingChanged(w);` (razed housing removed cleanly; `NormalizeFixedHousing` stays 100% valid!).
        - **Kilns (`KilnEconomy.cs:90` CRITICAL CATCH — forbids `Camp < 0`!):** If `w.Kilns != null && w.Kilns.TryGetValue(victim.Tile, out var kiln) && kiln.Camp == victim.Id`, call `w.Kilns.Remove(victim.Tile)`.
        - **Weirs (`WeirEconomy.cs:124` CRITICAL CATCH — forbids `Camp < 0`!):** Remove every `(tile, site)` in `w.Weirs` with `site.Camp == victim.Id`.
        - **Smelters:** `CopperEconomy.ReleaseAbandoned(w, victim)` (halves `site.Capacity *= 0.50`, sets `site.Camp = -1`).
        - **Fortifications:** `WarfareEconomy.ReleaseAbandoned(w, victim)` and `w.Fortifications?.Remove(victim.Tile)`.
        - **Civic & Sanitation Capital:** `CivicGovernance.ReleaseAbandoned(victim)`.
        - **Pastures & Subsistence Claims:** Remove `w.PastureAgreements` referencing `victim.Id` and `w.SubsistenceClaims` with `Claimant == victim.Id`.
        - **Political Graph:** Remove `victim` from any `Confederacy` (dissolving if `< 2` members), remove any pact where `SubordinateCamp == victim.Id`, and release all pacts where `OverlordCamp == victim.Id` (single-tier invariant!).
     2. **Exact Portable Inventory, Copper Mass & Food Conservation:**
        - **Copper (100% conserved, `<= 1e-9`):** Transfer 100% of `victim.Inventory.{CopperOre, CopperIngots, CopperTools, CopperWeapons}` to `victor.Inventory` and zero on `victim`.
        - **Other portable goods:** Transfer `f_loot = Clamp(0.85 * rho_proj, 0.35, 0.85)` of `{Cloth, AnimalFabric, Pots, Tools, HandTools, FarmTools, HerdingTools, FishingTools, LightHousingUnits, Stone, Clay, Wood, HousingMaterial}` to `victor.Inventory`, zeroing all remaining fields on `victim.Inventory` (burned/abandoned in the sack).
        - **Food:** Transfer `f_food = rho_food` (corridor-aware, capped by `victor` storage room) of `(PlantFood, AnimalFood, AquaticFood)` to `victor`; log uncarried remainder as `FoodBurned` and set `victim.PlantFood = victim.AnimalFood = victim.AquaticFood = 0`.
     3. **Exact Livestock Conservation (`sum(herd.Animals)` invariant == 0 delta!):**
        - Iterate `w.Herds` with `h.DomesticCamp == victim.Id` in ascending `h.Id` order:
          - If `CultivationEconomy.HusbandryEnabled(victor)`: transfer entire herd cleanly (`h.DomesticCamp = victor.Id; h.OwnerSociety = victor.SocietyId; h.Tile = victor.Tile;`).
          - Else (`!HusbandryEnabled(victor)`): release herd to wild (`h.DomesticCamp = -1; h.OwnerSociety = 0;`) so live animals remain strictly conserved on the map without orphaned domestic herds!
     4. **Exact Population & Detached-Hunter Conservation (`TurnResolver.Invariants` EXACT integer `0` delta!):**
        - **Step A (Detached `victim` `Hunter`s — ZERO orphans!):** For every `h` in `w.Hunters.Where(h => h.SourceCamp == victim.Id && h.Population > 0).OrderBy(h => h.Id).ToArray()`:
          - Choose recipient `dest`: if `h.Tile == victim.Tile`, `dest = victor`; else nearest alive non-victim camp within `CaptiveEscapeReturnRange (12)` preferring kin/confederates, fallback `victor`.
          - Transfer `h.Population`, `h.GrowthRemainder`, `h.DeathRemainder`, and `h.CarriedFood` directly into `dest` (`dest.Population += h.Population`, `dest.GrowthRemainder += h.GrowthRemainder`, `dest.DeathRemainder += h.DeathRemainder`, `dest.PlantFood += h.CarriedFood`), set `h.Population = 0`, then `w.Hunters.RemoveAll(h => h.Population <= 0)`.
        - **Step B (`victim.Population` survivors):**
          - Existing `existingCap = Math.Min(victim.Captives, victim.Population)` transferred to `victor` via `WarfareEconomy.TransferPeople(w, victim, victor, existingCap, fromCaptives: true, toCaptives: true, record, "NucleationCaptives")`.
          - Remaining `freeRem = victim.Population`:
            - `newCap = Math.Min(freeRem, (int)Math.Ceiling(freeRem * ch.NucleationCaptiveShare))` -> transferred to `victor` via `TransferPeople(..., fromCaptives: false, toCaptives: true, ..., "NucleationCaptives")`.
            - `freeLeft = victim.Population`:
              - Locate nearest alive refuge camp `refuge` (`refuge.Id != victim.Id && refuge.Id != victor.Id && refuge.Population > 0 && dist <= CaptiveEscapeRefugeRange (8)`, tie-break kin/confederate then lowest `dist` then lowest `Id`).
              - `toRefuge = refuge != null ? (int)Math.Floor(freeLeft * (1.0 - ch.NucleationCapitalFreeShare)) : 0`.
              - If `toRefuge > 0`: transfer via `TransferPeople(w, victim, refuge, toRefuge, fromCaptives: false, toCaptives: false, record, "NucleationRefugees")`.
              - Transfer exact remaining `victim.Population` to `victor` via `TransferPeople(w, victim, victor, victim.Population, fromCaptives: false, toCaptives: false, record, "ForcedNucleation")`!
          - Assert `victim.Population == 0`, `victim.Captives == 0`, `victim.Workforce.Assignments.Count == 0`, `victim.IsVillage = false`, `victim.VillageTurns = 0`.
        - **CRITICAL INVARIANT:** **NEVER remove `victim` from `w.Camps`!** Keeping `victim` in `w.Camps` with `Population == 0` preserves `TurnResolver.cs:651` (`Camp.Tile` uniqueness), `Fission.cs:349`, `CampPlacement.Resolve`, `Ownership.Bind`, and `SaveCodec`!
     5. **Reputation & History:** `victor.PredatorReputation = Math.Min(1.0, victor.PredatorReputation + 0.35)`; emit `PolityReport { Kind = "ForcedNucleation", ActorCamp = victor.Id, TargetCamp = victim.Id, Quantity = totalNucleated }`.

### 4.2 Civic-Gated Direct Annexation (`DirectlyIntegrated` / `PactKind.DirectAnnexed`)
1. **Strict Civic & Physical Gate (`GovernanceEconomy.CanDirectAnnex(WorldState w, Camp capital, Camp target, bool peaceful, out string reason)`):**
   - `GovernanceEconomy.Enabled(w)` AND `CivicGovernance.Enabled(w.Config)`.
   - `CivicGovernance.HasAccounting(w, capital)` (`CivicPrecedents.TokensAndAccounting` Tier 3A!).
   - `capital.CivicComplexity >= ch.AnnexMinComplexity (0.45)`.
   - `CultivationEconomy.Workers(capital, WorkforceRoles.Steward) >= ch.AnnexMinStewards (4)`.
   - `capital` is independent (`OverlordCamp < 0`) and has `< MaxTributariesPerOverlord` subordinates (or `target` is already its subordinate).
   - **Corridor-Aware Core Reach:** `effectiveDist(capital, target) <= ch.AnnexMaxEffectiveDistance (5.0)` (`<= 5` overland, `<= 10` along shared river basin, `<= 10` across shared Sailing sea!).
   - **Spare Bandwidth:** Replacing/adding `target` as `DirectAnnexed` yields projected $\Omega_{\text{after}} \le \text{AnnexMaxProjectedOverextension (1.15)}$.
   - If `peaceful == true`: `target` MUST already have an active `TributePact` with `OverlordCamp == capital.Id`, `!DirectlyIntegrated`, and `Loyalty >= ch.PeacefulAnnexMinLoyalty (0.72)`.
   - If `peaceful == false`: target defeated with `breach >= VassalSubjugationBreachThreshold` (and not a fellow Confederacy member).
2. **Unified Multi-Settlement Governance Effects (Zero Rewrite of `AgentObservation`!):**
   - Upgrades/creates `TributePact { Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true, AnnualBurdenShare = Clamp(priorOrStandard, 0.12, 0.22), Loyalty = peaceful ? Math.Max(priorLoyalty, 0.78) : 0.58, PatronCredibility = Math.Max(priorCred, 0.70), DefensiveLevyOwed = true, FamineReliefPromised = true }`.
   - **Lower extraction friction:** $R_{\text{ext,eff}} = R_{\text{ext}} \cdot \big(1 - (1 - 0.55)\cdot \eta_{\text{enf}}\big)$ in $L_{\text{eq}}$!
   - **Unified internal market (`Trade.cs`):** Margin multiplied by `1 - ch.IntegratedTradeMarginReduction * eta_enf` (`0.40×` at full enforcement) and `+ch.IntegratedTradeRangeBonus (+3)` range between capital and integrated towns.
   - **Stronger mutual defense:** Capital defends integrated town at `ch.IntegratedDefenseShare (0.85) * eta_enf * ProjectDefense`; integrated town provides `+0.25 * Loyalty * eta_enf` levy support (`+0.35` under `LevyMobilization`).
   - **Shared Polity Identity:** `SettlementContact.PolityId = capital.Id` (unified polity tag), `ObservedOverlordCamp = capital.Id`.
   - **Unified Multi-Settlement Observation Telemetry (`ObservedIntegratedSubordinateDto[] IntegratedSubordinates`):** Exposed exclusively to the owning capital on `SettlementObservation` / `ObservedSettlementDto` (`SchemaVersion = 32` preserved!), reporting each directly integrated town's `Camp`, `Tile`, `Population`, `FoodCondition`, `DeficitTurns`, `FortificationTier`, `FortificationCoverage`, `CopperIngots`, `CopperWeapons`, `RetinuePopulation`, `ActiveDirective`, `DirectiveCompliance`, `LoyaltyBand`, `BandwidthCost`, `EffectiveDistance`, `RiverCorridor`, and `SailingCorridor`.

---

## 5. Generational Cycling, Institutional Durability & Cultural Shock Posture

### 5.1 Institutional Durability Index $I_{\text{dur}}(w, o) \in [0, 1]$
Computed per active overlord capital $o$ in `GovernanceEconomy.AdvanceGenerationalCycling(w, record, years)` (invoked inside `PolityEconomy.Close` right BEFORE `VassalLoyalty` relaxation so legitimacy shocks feed directly into loyalty and fracture!):
1. $f_{\text{civic}} = \text{CivicGovernance.Enabled}(cfg) \;?\; \big(0.55 \cdot C_o \cdot \text{CivicCoverage}(w, o) + 0.45 \cdot \mathbb{1}[\text{HasAccounting}(w, o)]\big) \;:\; 0.0$.
2. $f_{\text{corr}} = \frac{|\{p \in \text{subs}(o) : \text{sameRiver}(o, p) \lor \text{sameSea}(o, p)\}|}{\max(1, |\text{subs}(o)|)}$ (`TradeCorridorIndex`).
3. $f_{\text{trade}} = \operatorname{clamp}\!\big(\bar{\tau}_{\text{subs}}(o) + 0.50 \cdot \text{CivicCooperation.Signals}(o).\text{diversity},\; 0,\; 1\big)$.
4. $f_{\text{bw}} = \operatorname{clamp}\!\big(1.0 - \max(0, \Omega(o) - 1.0),\; 0,\; 1\big)$.
$$I_{\text{dur}}(w, o) = \operatorname{clamp}\!\big(0.38\,f_{\text{civic}} + 0.24\,f_{\text{corr}} + 0.20\,f_{\text{trade}} + 0.18\,f_{\text{bw}},\; 0,\; 1\big)$$

### 5.2 `dt`-Invariant Succession Clock & Legitimacy Dynamics
For each active overlord capital $o$ with state `st` in `w.Polities.CapitalStates`:
1. **Discrete Turn Shocks:**
   - `shock = 0`:
     - Capital suffered a breached raid defeat (`breach >= 0.35`): `shock += ch.LegitimacyDefeatShock * (1.0 - 0.50 * I_dur)`.
     - Capital suffered acute famine (`o.FoodNeedsMetRatio < 0.80`): `shock += ch.LegitimacyFamineShock * Clamp((0.80 - o.FoodNeedsMetRatio) / 0.20, 0, 1) * (1.0 - 0.45 * I_dur)`.
     - Any client experienced a Patron failure this turn: `shock += 0.12 * (1.0 - 0.40 * I_dur)`.
     - Mercantile trade-buffer shock relief (`M < 0` with active trade): `shock *= (1.0 - 0.20 * Math.Max(0, -M_o) * f_trade)`.
   - Apply discrete shock: `st.Legitimacy = Clamp(st.Legitimacy - shock, 0, 1)`.
   - Update shock memory EMA (`dt`-exact): `st.RecentShockSeverity = CivicGovernance.Relax(st.RecentShockSeverity, Clamp(shock * 2.2 + Math.Max(0, Omega - 1.0) * 0.5, 0, 1), ch.ShockMemoryRelaxRate, years)`.
2. **Deterministic Physical-Year Succession Clock (100% `SmoothCalendar` `dt`-Invariant!):**
   - `st.ReignYears += years;`
   - Current ruler reign length: `T_k = ch.MeanReignYears * (0.75 + 0.50 * Numbers.Random(w.Seed, 810 /* SuccessionStream */, o.Id, st.SuccessionCount))` *(keyed ONLY to `SuccessionCount`, NEVER `w.Turn`!)*.
   - While `st.ReignYears >= T_k` (capped at `<= 2` iterations for huge synthetic `dt`):
     - `st.ReignYears -= T_k; st.SuccessionCount++;`
     - $\Delta L_{\text{succ}} = \text{SuccessionShockBase} \cdot (1.0 - 0.75 \cdot I_{\text{dur}}) \cdot \big(1.0 + 0.35 \cdot \max(0, \Omega - 1.0)\big)$
     - `st.Legitimacy = Clamp(st.Legitimacy - deltaL_succ, 0, 1);`
     - Apply succession loyalty dip across $o$'s subordinates:
       - Indirect `CoercedVassal` / `HegemonicClient` / `PatronClient`: `pact.Loyalty = Clamp(pact.Loyalty - 0.75 * deltaL_succ, 0, 1)`.
       - `DirectlyIntegrated` core town: `pact.Loyalty = Clamp(pact.Loyalty - 0.35 * deltaL_succ, 0, 1)`.
     - Emit `PolityReport { Kind = "Succession", ActorCamp = o.Id, Quantity = deltaL_succ }`.
     - Recompute next `T_k` for the new `st.SuccessionCount`.
3. **Continuous `dt`-Exact Legitimacy Relaxation:**
   $$L_{\text{leg,eq}} = \operatorname{clamp}\!\big(0.30 + 0.65\,I_{\text{dur}} - 0.30\,\max(0, \Omega - 1.0) - 0.20\,\text{RecentShockSeverity},\; 0.05,\; 1.0\big)$$
   $$\text{st.Legitimacy} \leftarrow \text{CivicGovernance.Relax}(\text{st.Legitimacy},\; L_{\text{leg,eq}},\; \text{LegitimacyRelaxRate},\; \text{years})$$
4. **Polity Fracture & Core De-Integration Cascade:**
   - If `st.Legitimacy < ch.PolityFractureLegitimacyThreshold (0.25)`:
     - Every non-integrated subordinate suffers an acute fracture loyalty drop `-0.28 * (1.0 - 0.45 * isCorridorConnected)`; subordinates dropping `< VassalRebellionThreshold (0.25)` secede immediately (`PolityReport { Kind = "SuccessionFracture", ActorCamp = sub.Id, TargetCamp = o.Id }`), creating a 1-turn `DiplomaticTruce("Fracture")`.
     - If `st.Legitimacy < ch.CoreDeintegrationLegitimacyThreshold (0.15)` AND `Omega > 1.25`: outer `DirectlyIntegrated` towns with `d_eff > 0.70 * AnnexMaxEffectiveDistance` revert cleanly to autonomous `CoercedVassal` (`DirectlyIntegrated = false; DirectiveKind = 0; Kind = PactKind.CoercedVassal;`) and emit `PolityReport { Kind = "CoreDeintegrated" }`.

### 5.3 Cultural Shock Posture (`M ∈ [-1, +1]`)
Active whenever `st.RecentShockSeverity >= 0.30 || st.Legitimacy < 0.45` (or Confederacy member under acute shock):
- **Martial Warlord Posture (`M >= +0.20`, `ShockPostureApplied = 1`):**
  - Escalates foreign trade friction in `Trade.Respond` by `1 + ch.MartialShockTradeFriction * st.RecentShockSeverity * Math.Max(0, M)` (real feud/trade-breakdown cost when lashing out during crisis).
  - Heuristic AI prioritizes `Alert`/`MartialAusterity`, `LevyMobilization`/`TributeFocus`, and punitive `Enforce` / raiding to reclaim prestige — risking rapid overextension and peripheral secession!
- **Mercantile / Corporate League Posture (`M <= -0.15`, `ShockPostureApplied = 2`):**
  - Grants Confederacy solidarity boost during shared shocks (`Cohesion += 0.06 * shock * Math.Max(0, -M)` clamped `<= 1`) and `-20%` trade-buffered legitimacy shock mitigation.
  - Heuristic AI clears heavy directives (`None`), eases coercive terms (`RenegotiateOrSecede(mode: 1)`), enables `WealthPatronage`, prioritizes `FortifyPriority` / `ExportCopperOrCraft`, and leans on trade & mutual defense — preserving corridors while still never locked out of self-defense!

---

## 6. Unified Player 0 / AI / RL Orders & Schema-32 Observation Contract

### 6.1 Append-Only `OrderKind`s (`Model.cs:11`, `ActionContract.cs`, `TurnPlanning.cs`)
Append strictly AFTER Slice C's `RenegotiateOrSecede` (preserving every prior enum integer ordinal!):

```csharp
public enum OrderKind
{
    NoOp, Move, Dispatch, Hunt, Fish, Reintegrate, Economy,
    FissionPolicy, ImmigrationPolicy, CivicFocus, Prospect,
    MartialFocus, SecurityPosture, LaunchRaid,                                    // Slice B
    TributePosture, ProposeConfederacy, ProposePatronage, DemandTribute, RenegotiateOrSecede, // Slice C
    IssueDirective,    // Slice D Diplomatic slot (IsDiplomaticOrder), Destination == -1
    AnnexOrSubjugate   // Slice D Diplomatic slot (IsDiplomaticOrder), Destination == -1
}
```

**CRITICAL `CampPlacement` Safety Invariant:** Both Slice D orders MUST enforce `order.Destination == -1` (validated in early-return branches BEFORE `ActionContract.cs:36` so `CampPlacement.Resolve` at `TurnPlanning.cs:84` NEVER interprets them as camp tile movement!).

| OrderKind | Slot (`TurnPlanning.cs`) | `Target` | `Destination` | `Population` (Option Code) | `OrderRules.Validate` Conditions (Strictly from `AgentObservation`!) |
| --- | --- | --- | --- | --- | --- |
| `IssueDirective` | `IsDiplomaticOrder` | `campId` in `settlement.GovernanceDirectiveTargets` | `-1` | `0..4` (`SubordinateDirective`) | `o.GovernanceEnabled`, `settlement != null`, `target` in `GovernanceDirectiveTargets`, `order.Population` in `0..4`, AND `(entry.AllowedDirectiveMask & (1 << order.Population)) != 0`. |
| `AnnexOrSubjugate` | `IsDiplomaticOrder` | `campId` in `GovernancePeacefulAnnexTargets` (`mode == 0`) or `GovernanceConquestTargets` (`mode in 1..3`) | `-1` | `0..3` (`ConquestMode`) | `o.GovernanceEnabled`, `settlement != null`, `settlement.OverlordCamp < 0`; if `mode == 0`: `target` in `GovernancePeacefulAnnexTargets` AND `settlement.CanDirectAnnexCivicGate`; if `mode in 1..3`: `settlement.CanProjectCoercion`, `target` in `GovernanceConquestTargets` AND `(entry.AllowedModeMask & (1 << mode)) != 0`. |

- **Turn-Planning Slot & `PlanningDraft` Consistency (`TurnPlanning.cs`):**
  - Extend `IsDiplomaticOrder(OrderKind kind)` to include `OrderKind.IssueDirective` and `OrderKind.AnnexOrSubjugate` (at most 1 diplomatic order per camp per turn, mutually exclusive with `LaunchRaid`; excluded from `acceptedActions` alongside Slice C diplomatic orders).
  - Include each camp's active `DirectiveKind`, `EnforcementEfficacy`, `DesiredPoliticalStewards`, and `DirectlyIntegrated` flag inside `DraftIntent.PolityStamp` so `Prepare(withDraft)` remains 100% bit-identical to `Prepare(withoutDraft)`.

### 6.2 Strictly Additive `SchemaVersion = 32` Telemetry (`PlanningIndex.cs`, `ObservationContract.cs`, `Agents.cs`)
`AgentObservation.SchemaVersion` **stays `32`**:
1. **`AgentObservation` & `ObservationDto`:**
   - `public bool GovernanceEnabled;`
   - `public double AnnexMinComplexity, AnnexMaxEffectiveDistance, NucleationMaxEffectiveDistance;`
   - `public int AnnexMinStewards;`
2. **`SettlementObservation` & `ObservedSettlementDto` (Owner-Only):**
   - `public double BandwidthCapacity, BandwidthLoad, OverextensionRatio, EnforcementEfficacy;`
   - `public double PolityLegitimacy, ReignYears, InstitutionalDurability, RecentShockSeverity;`
   - `public int SuccessionCount;`
   - `public bool CanDirectAnnexCivicGate;`
   - `public SubordinateDirective ActiveOverlordDirective;`
   - `public double ActiveOverlordDirectiveEfficacy;`
   - `public ObservedIntegratedSubordinateDto[] IntegratedSubordinates;` *(unified multi-settlement governance telemetry for `DirectlyIntegrated == true` towns ONLY; empty when `forValidation == true`!)*
   - `public GovernanceDirectiveTarget[] GovernanceDirectiveTargets;` *(populated even when `forValidation == true`!)*
   - `public int[] GovernancePeacefulAnnexTargets;` *(populated even when `forValidation == true`!)*
   - `public GovernanceConquestTarget[] GovernanceConquestTargets;` *(populated even when `forValidation == true`!)*
3. **`ObservedSubordinateDto` (Slice C DTO, Additive Default-Zero Fields):**
   - `public int DirectiveKind; public double BandwidthCost; public bool DirectlyIntegrated;`
4. **`BuildForValidation` Safety (`AgentContractChecks.cs:258`):** `BuildForValidation.KnownSettlements` remains `Array.Empty<SettlementContactObservation>()` in every mode; `OrderRules.Validate` and `LegalActions.Build` read ONLY `GovernanceDirectiveTargets`, `GovernancePeacefulAnnexTargets`, `GovernanceConquestTargets`, and scalar settlement flags.

---

## 7. Broad-Spectrum Heuristic AI Governance Logic (`Agents.cs`)

Implemented in `HeuristicTribePolicy.DecideGovernanceOrders(AgentObservation o, SettlementObservation s, Mandate m)` (invoked inside `DecidePolityOrders` when `o.GovernanceEnabled`, strictly observation-safe, tie-broken via `Numbers.Hash(o.PolicySeed, 820, targetId, o.Turn)` — stream `820`, disjoint from Slice B `610`, Slice C `710`, and Succession `810`!):

1. **Bandwidth Hygiene First (Prevents Self-Destructive Overextension):**
   - If `s.OverextensionRatio > 1.05`: find the highest-`BandwidthCost` subordinate currently holding a non-zero `DirectiveKind` (preferring non-integrated peripheral vassals first!) and emit `IssueDirective(sub.Camp, SubordinateDirective.None)` to shed micromanagement overhead before outer vassals revolt!
2. **Cultural Shock Posture (`s.RecentShockSeverity >= 0.30 || s.PolityLegitimacy < 0.45`):**
   - **Mercantile / Corporate (`M <= -0.15`):** If any non-integrated subordinate has `DirectiveKind == TributeFocus` or `LevyMobilization`, clear it (`None`); else ease harsh vassal terms (`RenegotiateOrSecede(mode: 1)`) or apply `FortifyPriority` if bandwidth `< 0.85` and under threat.
   - **Martial Warlord (`M >= +0.20`):** Under threat with bandwidth `< 1.0`, issue `LevyMobilization` on loyal subordinate OR `TributeFocus` on secure (`FoodCondition >= 2`) subordinate; escalate `SecurityPosture` to `Alert` / `MartialAusterity` as needed.
3. **Civic-Gated Peaceful Direct Annexation (`mode = 0`, Compact Core Formation):**
   - When `s.CanDirectAnnexCivicGate && s.OverextensionRatio < 0.85 && s.GovernancePeacefulAnnexTargets.Length > 0`:
     - Pick closest eligible loyal subordinate `t` (preferring river/Sailing corridor towns!) whose projected annexation keeps `OverextensionRatio < 0.95` and integrated count `< 4`. Emit `AnnexOrSubjugate(t, mode: 0)`.
4. **Targeted Direct Directives (Only When Spare Bandwidth `< 0.90`!):**
   - Scan `s.IntegratedSubordinates` first (lower `0.65×` bandwidth cost, zero resentment!), then loyal vassals only if `OverextensionRatio < 0.75`:
     - If an integrated border town has `FortificationTier == 0` while external predator threatens -> `IssueDirective(sub.Camp, FortifyPriority)`.
     - Else if capital lacks ingots (`s.CopperIngots < 4.0`) and integrated town has copper stock/smelters -> `IssueDirective(sub.Camp, ExportCopperOrCraft)`.
     - Else if acute war/threat and integrated town has no directive -> `IssueDirective(sub.Camp, LevyMobilization)`.
5. **Conquest Mode Selection (`AnnexOrSubjugate` modes `1 / 2 / 3` vs Peaceful Trade-Hub Restraint):**
   - **Pacifistic / Peaceful Trade-Hub Restraint:** Settlements with `M < 0.10` NEVER emit `ConquerNucleate (2)` or `ConquerHarshSubjugate (3)` (they thrive via trade, voluntary `PatronClient` pacts, Confederacies, and peaceful `mode = 0` integration!).
   - **Mature Stratified-Martial Proto-State (`CanDirectAnnexCivicGate`, `M >= 0.15`, `OverextensionRatio < 0.80`):** Against a vulnerable nearby non-allied non-truced target in `GovernanceConquestTargets` with `ConquerAnnex` bit set and perceived offense `>= 1.55 * D_est(t)`: emit `AnnexOrSubjugate(t.Camp, mode: 1)`.
   - **Early / Low-Civic Warlord (`!CanDirectAnnexCivicGate`, `M >= 0.30`, `P >= 0.10`):**
     - Against a small nearby unfortified target (`ConquerNucleate` bit set, `t.SizeBand < OwnSizeBand`, `t.FortificationBand == 0`, `M >= 0.45`, capital not heavily crowded `CrowdingMortalityRate < 0.025`): emit `AnnexOrSubjugate(t.Camp, mode: 2)` (synoecism!).
     - Against a larger/fortified vulnerable target (`ConquerHarshSubjugate` bit set, `OverextensionRatio < 1.10`): emit `AnnexOrSubjugate(t.Camp, mode: 3)` (harsh subjugation!).
   - Otherwise fall through seamlessly to Slice C's 5-archetype diplomacy (Confederacies, Voluntary Patronage, standard `DemandTribute`).

---

## 8. Clean Parallel File Ownership Split (Implementation Plan)

Designed for **2 sequential waves with 2 strictly disjoint parallel workers in Stage D2** (3 implementation workers + 1 verification/benchmark worker), guaranteeing **zero concurrent edits to any file**:

### Stage D1 — Core Bandwidth, Nucleation, Cycling & Settings (`impl-d-core`, 5 files)
1. `Assets/_Anthropocene/Simulation/GovernanceEconomy.cs` *(new)* — `Enabled`, `BandwidthCapacity`, `PactBandwidthCost`, `ConfederacyBandwidthCost`, `ComputeCapitalMetrics`, `OverextensionPenalty` (both base and distance-aware overloads), `EnforcementEfficacy`, `CanDirectAnnex`, `DirectiveSpecFor`, `DesiredPoliticalStewards`, `ExecuteForcedNucleation` (full conserved site/hunter/herd/copper/people synoecism), `AdvanceGenerationalCycling`, `UpdateCapitalStates`, `Validate`.
2. `Assets/_Anthropocene/Simulation/CopperEconomy.cs` — append `GovernanceEnabled` + all Slice D levers on `ChalcolithicSettings`, extend `[OnDeserializing] InitializeSliceDefaults`, and add gated Slice D `Validate()` rules.
3. `Assets/_Anthropocene/Simulation/Polities.cs` — add `PactKind.DirectAnnexed = 3`, `SubordinateDirective`, `ConquestMode`, `GovernanceDirectiveSpec`, `GovernanceDirectiveTarget`, `GovernanceConquestTarget`, `ObservedIntegratedSubordinateDto`, extend `PolityCapitalState` with `[OptionalField]` cycling fields + `[OnDeserializing]`, extend `PolityPlan`/`PolityTurnObligation` with directive/conquest/steward fields.
4. `Assets/_Anthropocene/Simulation/Model.cs` — append `OrderKind.IssueDirective` and `OrderKind.AnnexOrSubjugate` strictly after Slice C's `RenegotiateOrSecede`.
5. `Assets/_Anthropocene/Simulation/SaveCodec.cs` — invoke `GovernanceEconomy.Validate(world)` in `MigrateGenerationalDefaults` (reusing `Polities.CanonicalCopy()` for `CapitalStates`).

*Gate D1 -> D2:* `dotnet build -c Release Tools/Headless/Anthropocene.Headless.csproj` succeeds with 0 errors and all 87 existing fixed suites stay green (`GovernanceEnabled == false`).

### Stage D2a — Turn Pipeline, Polity Resolution, `DemandControl` & Trade (`impl-d-passes`, 5 files — runs in PARALLEL with Stage D2b!)
1. `Assets/_Anthropocene/Simulation/PolityEconomy.cs` — bind all 4 Slice D seam hooks (`OverextensionPenalty`, `CanAcceptAdditionalSubordinate`, `ApplySubordinateDirectives`, `OnDecisiveCoerciveVictory`), process `IssueDirective` & `AnnexOrSubjugate` in `Plan`/`Open`, apply `DirectlyIntegrated` extraction-friction/defense/levy multipliers, and invoke `GovernanceEconomy.AdvanceGenerationalCycling` + `UpdateCapitalStates` in `Close`.
2. `Assets/_Anthropocene/Simulation/DemandControl.cs` — add `polityStewards` Continuity `LabourRequest` for capitals (strictly below `Survival`/`Protected`, capped by `MaxPoliticalStewardFraction`) and apply `GovernanceDirectiveSpec` (`FortifyPriority`, `ExportCopperOrCraft`, `LevyMobilization`, `TributeFocus`) inside `ExecutePhase` (strictly below `Survival` meals!).
3. `Assets/_Anthropocene/Simulation/TurnPlanning.cs` — add `IssueDirective` and `AnnexOrSubjugate` to `IsDiplomaticOrder`, include directive/overextension/steward-demand signature in `DraftIntent.PolityStamp`.
4. `Assets/_Anthropocene/Simulation/TurnResolver.cs` — invoke `GovernanceEconomy.Validate(w)` inside `Invariants`.
5. `Assets/_Anthropocene/Simulation/Trade.cs` — apply `DirectlyIntegrated` internal-market discount (`0.40×` margin, `+3` range), `ExportCopperOrCraft` capital trade affinity, and martial crisis shock friction (`MartialShockTradeFriction`).

### Stage D2b — Unified Agency, Schema-32 Telemetry, Heuristic AI & Profile (`impl-d-agency-ai`, 6 files — ZERO file overlap with Stage D2a!)
1. `Assets/_Anthropocene/Simulation/ActionContract.cs` — `OrderRules.Validate` & `LegalActions.Build` for `IssueDirective` and `AnnexOrSubjugate` (`Destination == -1`).
2. `Assets/_Anthropocene/Simulation/PlanningIndex.cs` — populate Slice D bandwidth/legitimacy/reign/directive fields, `IntegratedSubordinates` (`ObservedIntegratedSubordinateDto[]`), `ObservedSubordinateDto` Slice D fields, and pre-validated `GovernanceDirectiveTargets`/`GovernancePeacefulAnnexTargets`/`GovernanceConquestTargets` (even when `forValidation == true`!).
3. `Assets/_Anthropocene/Simulation/ObservationContract.cs` — mirror additive Slice D fields onto `ObservationDto`, `ObservedSettlementDto`, and `ObservedSubordinateDto` (`SchemaVersion = 32` preserved!).
4. `Assets/_Anthropocene/Simulation/Agents.cs` — add `AgentObservation` governance config scalars (keeping `BuildForValidation.KnownSettlements` empty!) and implement `HeuristicTribePolicy.DecideGovernanceOrders` (§7).
5. `Assets/_Anthropocene/Resources/ChalcolithicOpeningConfig.json` — set `"GovernanceEnabled": true` and explicitly serialize every Slice D lever.
6. `Assets/_Anthropocene/Scripts/Runtime/Presentation/OpeningGame.cs` — add `--governance` CLI override flag.

### Stage D3 — Verification Suite #88 & Final Master Benchmarks (`verify-d`, 3 files)
1. `Tools/Headless/ChalcolithicSliceDChecks.cs` *(new)* — 16 focused deterministic tests (`--chalcolithic-d-only`) + `--chalcolithic-master-benchmark` + `--chalcolithic-ecosystem-census`.
2. `Tools/Headless/Anthropocene.Headless.csproj` — register `<Compile Include="ChalcolithicSliceDChecks.cs" />`.
3. `Tools/Headless/Program.cs` — register `--chalcolithic-d-only`, `--chalcolithic-master-benchmark`, `--chalcolithic-ecosystem-census`, and fixed suite #88 (`ChalcolithicSliceDChecks`) in `fixedChecks`.

---

## 9. Fixed Suite #88: `Tools/Headless/ChalcolithicSliceDChecks.cs` (`--chalcolithic-d-only`)

| # | Test Case | Asserted Invariants |
| --- | --- | --- |
| 1 | `LegacyAndSliceABCBitExactness` | Worlds with `Chalcolithic == null`, Slice A-only, Slice B-only, and Slice C-only (`GovernanceEnabled == false`) match pre-Slice-D fingerprints bit-identically; `CapitalStates == null`; `AgentObservation.SchemaVersion == 32`; `OrderRules` rejects `IssueDirective` and `AnnexOrSubjugate` when disabled. |
| 2 | `ConfigValidationAndSliceCSaveCompatibility` | `ChalcolithicOpeningConfig.json` validates cleanly; invalid Slice D levers throw `ArgumentException`; a serialized Slice A/B/C save (missing all Slice D fields) loads via `[OnDeserializing]` with `GovernanceEnabled == false` and passes `Validate()`. |
| 3 | `PhysicalStewardBandwidthZeroMana` | Bandwidth capacity scales monotonically with `Stewards`, `CivicComplexity (C)`, and PR #51 `TokensAndAccounting` (`1.65×`), is strictly non-hoarded (adding zero unused capacity across turns), and yields identical $\Omega$ under `1×20yr`, `2×10yr`, and `4×5yr` turns (`dt`-invariant!). |
| 4 | `BandwidthCostHierarchyAndCorridorRelief` | Peer Confederacy (`0.15..0.21`) < Indirect Patron (`0.45+`) < Hegemonic (`0.75+`) < Coerced (`1.10+`) << `DirectAnnexed` (`2.20+`) & Explicit Directives (`1.10–1.60`); shared river basin (`0.50×`) and Sailing sea (`0.45×`) cut bandwidth distance overhead cleanly relative to equidistant overland ties. |
| 4b | `ConquestVassalInheritanceAndSingleTierInvariant` | Defeating/annexing/nucleating an overlord transfers in-range former subordinates directly to the victor (`CoercedVassal`, `Loyalty = 0.45`, within `MaxTributariesPerOverlord` and projected `Omega <= 1.05`, `VassalInherited` report) via `TryInheritFormerSubordinates` / `TryInheritFormerSubordinatesIndexed` across `ApplyDirectAnnexation`, `ExecuteForcedNucleation`, `OnDecisiveCoerciveVictory`, and coercive `PactCreate` submission (AI core cap `< 6`); out-of-range or over-cap subordinates are released, preserving strict single-tier depth `<= 1`. |
| 5 | `OverextensionDegradationAndCorePlusRing` | Exceeding `BandwidthCapacity` ($\Omega > 1.0$) smoothly lowers $\eta_{\text{enf}}$ across the polity AND accelerates distant indirect vassal loyalty decay faster than compact annexed core towns — causing distant vassals to break away FIRST while the compact core holds! |
| 6 | `DirectivesDemandControlAndSurvivalSanctity` | All 4 `SubordinateDirective` modes (`FortifyPriority`, `ExportCopperOrCraft`, `LevyMobilization`, `TributeFocus`) visibly steer subordinate `DemandControl` allocation & levies scaled by $\eta_{\text{enf}}$, while **NEVER starving `Survival` meals or `Protected` clothing**; non-integrated vassal directives incur resentment whereas integrated towns do not. |
| 7 | `EarlyHarshSubjugationDeterrenceRequirement` | Low-civic warlord lacking `TokensAndAccounting` cannot Direct-Annex; decisive conquest via `ConquerHarshSubjugate` imposes `TributeTierHeavy` + `Loyalty = 0.35`, which holds under strong nearby Retinue deterrence and fractures rapidly once Retinue is withdrawn. |
| 8 | `ForcedNucleationExactConservationAndSiteRelease` | `ConquerNucleate` (synoecism) on a village holding `FixedHousing`, `Kilns`, `Weirs`, `Smelters`, `Fortifications`, `Cultivation`, `Canals`, `FisherySites`, domestic `Herds`, `CopperOre`/`Ingots`/`Tools`/`Weapons`, food, and detached `Hunters`: leaves `victim.Population == 0` in `w.Camps`, cleanly releases/removes every site (`KilnEconomy`/`WeirEconomy`/`CopperEconomy`/`WarfareEconomy`/`NormalizeFixedHousing`/`TurnResolver.Invariants` ALL pass!), conserves total world population (`delta == 0`), domestic+wild animals (`delta == 0`), and global copper mass (`<= 1e-9`)! |
| 9 | `CivicGatedDirectAnnexationPeacefulAndConquered` | Direct Annexation is rejected if ANY of `{TokensAndAccounting, C >= 0.45, Stewards >= 4, d_eff <= 4.0, Omega_after <= 1.15}` fails; once met, both peaceful integration (`mode = 0`, loyal subordinate) and conquered annexation (`mode = 1`) succeed, lowering extraction friction, unlocking `0.40×` internal trade margin & `0.85` capital defense, and populating `IntegratedSubordinates`. |
| 10 | `GenerationalCyclingSmoothCalendarDtInvariance` | `Legitimacy`, `RecentShockSeverity`, and keyed `ReignYears` succession transitions match across `1×20yr`, `2×10yr`, and `4×5yr` turns (`< 1e-9` legitimacy error; identical physical-year succession counts with zero short-turn explosion!). |
| 11 | `WarlordFractureVsRiverineProtoStateDurability` | Matched 120-year shock & succession test: overland non-accounting coercive warlord ($I_{\text{dur}} \approx 0.15$) fractures repeatedly across generations, while riverine `TokensAndAccounting` proto-state ($I_{\text{dur}} \approx 0.85$) absorbs succession & defeat shocks and endures! |
| 12 | `CulturalShockPostureDivergence` | Under identical legitimacy shock: martial warlord (`M > 0.3`) escalates austerity/levies/coercion and incurs higher foreign trade friction, while mercantile/corporate league (`M < -0.3`) clears heavy directives, eases terms, preserves trade corridors, and boosts Confederacy solidarity. |
| 13 | `UnifiedPlayerZeroAiRlAgencyAndFogPrivacy` | Human Player 0, Native AI, and RL share identical `IssueDirective` & `AnnexOrSubjugate` (`Destination == -1`) validation between `Build` and `BuildForValidation` (`BuildForValidation.KnownSettlements.Count == 0`); `EntityActionMask.Allows` matches every legal action; `IntegratedSubordinates` exposes detailed telemetry ONLY for `DirectlyIntegrated == true` towns and NEVER leaks non-integrated vassal private stocks! |
| 14 | `PoliticalStewardsDemandControlCap` | Overlord capital with active bandwidth load automatically staffs extra `WorkforceRoles.Steward` via `DemandControl` (capped at `MaxPoliticalStewardFraction`) during prosperity, and gracefully sheds political Stewards before starving `Survival` meals during famine. |
| 15 | `SaveCodecRoundtripAndParallelDeterminism` | Mid-annexation, mid-directive, mid-reign save/load preserves exact `SaveCodec.Fingerprint`, `CapitalStates`, `DirectlyIntegrated`, and `DirectiveKind`; `PhaseExecution.Sequential` vs `PhaseExecution.Desktop` and `Prepare(withDraft)` vs `Prepare(withoutDraft)` produce bit-identical fingerprints. |
| 16 | `ScaleStressTest3000Camps` | Synthetic 3,000-camp world with active proto-states, annexed cores, directives, vassal rings, and confederacies executes `GovernanceEconomy` strictly linearly (`O(C)`) with `< 4%` incremental turn-time overhead over Slice C and zero invariant errors. |

---

## 10. Final Master Benchmark & Broad-Spectrum Ecosystem Validation Plan

Once Slice D passes `--chalcolithic-d-only`, execute the complete end-of-project master validation suite before closing the `features/chalcolithic-copper-polities` branch:

### 10.1 Full 88/88 Fixed Suite & Opt-In Regression Gate
```bash
dotnet build -c Release Tools/Headless/Anthropocene.Headless.csproj
dotnet run -c Release --project Tools/Headless/Anthropocene.Headless.csproj -- --jobs=4 --check-timings
```
- **Pass criteria:** **88/88** fixed suites green (including all 84 pre-Chalcolithic suites + #85 Slice A + #86 Slice B + #87 Slice C + #88 Slice D), zero modified assertions in legacy suites, zero `TurnResolver.Invariants` errors.

### 10.2 Master Performance & Mature-Empire Scale Benchmark (`--chalcolithic-master-benchmark`)
Run paired wall-clock, allocation, and determinism profiles comparing **Pre-Chalcolithic Baseline (`Chalcolithic == null`)** vs **Full Chalcolithic A+B+C+D (`ChalcolithicOpeningConfig.json`)** using `PhaseExecution(4, 64)` (mirroring `SocialScaleBenchmark.cs` & `ExecutionChecks.Scale`):

| Tier | Map & Tribe Scale | Horizon | Target Camp Count | Quantitative Pass Gates |
| --- | --- | --- | --- | --- |
| **Tier 1 — Standard** | `1024×512`, `Players = 80`, seed `1729` | 12 opening + 20 post-opening turns | ~300–700 camps | Cumulative A+B+C+D `turnP50Ms` overhead `< 15%` vs baseline; Slice D delta vs Slice C `< 4%`; `SaveCodec` roundtrip bit-identical; Sequential vs Desktop(4) bit-identical. |
| **Tier 2 — Mature Empire** | `2048×1024`, `Players = 320`, `BenchmarkScale = true`, seed `1729` | 12 opening + 20–25 post-opening turns | **1,000–3,000+ camps** | Strictly linear $O(C)$ scaling (per-camp turn time at 3,000 camps $\le 1.25\times$ per-camp time at 500 camps); zero `O(C^2)` hotspots in `PhaseProfile`; managed allocations & `PeakWorkingSet64` within `+15%` of baseline. |
| **Tier 3 — RL Step Latency** | Mature Tier-1 snapshot (`500+` camps) | 100 agent observations | `SchemaVersion == 32` | Median `AgentObservationBuilder.Build` + `LegalActions.Build` + `ObservationContract.Serialize` `< 2.0 ms`/agent; `Build` vs `BuildForValidation` 100% validation parity. |

### 10.3 Multi-Seed Broad-Spectrum Polity Ecosystem Census (`--chalcolithic-ecosystem-census`)
Run **8 full worlds** — **5 `Continents` seeds** (`1, 7, 17, 42, 1729`) and **3 `Archipelagos` seeds** (`3, 19, 101`) — on `ChalcolithicOpeningConfig.json` (`Players = 32`, opening + 35 post-Neolithic `SmoothCalendar` turns), logging a structured census table verifying a healthy, diverse historical ecosystem (zero degenerate conquest monoculture, zero mutual-annihilation collapse, zero continent-wide map-painting):

| Ecosystem Dimension | Measured Metrics | Healthy Non-Degenerate Pass Band |
| --- | --- | --- |
| **1. Core-Plus-Ring Proto-States** | Count of capitals holding `DirectlyIntegrated` towns + concurrent indirect vassals; max/median annexed core size; mean $\Omega$. | Non-zero civic-gated proto-states across seeds; median annexed core size `1–4` towns; zero single-capital continent-wide annexation (`max annexed <= 8`). |
| **2. Cycling Early Warlords** | Cumulative `HarshSubjugation`, `ForcedNucleation`, `Succession`, `SuccessionFracture`, and `VassalSeceded` events. | Non-zero early warlord conquests AND non-zero generational fractures/secessions (confirming overextended warlords cycle organically!). |
| **3. Institutional Durability Separation** | Mean pact/polity survival duration & fracture rate per succession: river/Sailing + `TokensAndAccounting` capitals vs overland non-accounting warlords. | Mature riverine/accounting proto-states exhibit measurably lower fracture rate per succession and longer mean polity duration than overland non-accounting warlords. |
| **4. Greek-Style Confederacies** | Confederacies founded, naturally dissolved, enduring corporate leagues, and Delian-League hegemonic conversions. | Active peer defensive & corporate leagues across both `Continents` and `Archipelagos`, including both enduring leagues and threat-dissolved/drifting cases. |
| **5. Voluntary Patrons & Peaceful Trade Hubs** | Active `PatronClient` pacts, `ClientDefected` on failure, active multi-hop copper corridors, and terminal population / QoL of peaceful low-`M` (`M < -0.15`) hubs vs martial (`M > +0.20`) centers. | Peaceful low-`M` copper/textile hubs and voluntary patrons remain thriving, competitive peers (median QoL & survival parity — zero forced-conquest monoculture!). |
| **6. Physical Conservation & Invariants** | World population identity (`peopleBefore + Growth - Deaths`), global copper mass drift, live animal conservation, food accounting, and `TurnResolver.Invariants`. | **Zero** exceptions and **exact** conservation (`<= 1e-9` float, `0` integer delta) across every turn of all 8 seeds. |
