# Chalcolithic Copper & Polities — Master Validation Report

**Branch:** `features/chalcolithic-urban-fission-colonization` (stacked on `features/chalcolithic-copper-polities` / PR #71)  
**Scope:** End-to-end verification, scale benchmarking, multi-seed broad-spectrum ecosystem census, and multi-density polity-scale / progressive-overhead audit for the complete Chalcolithic stack (**Slice A + Slice B + Slice C + Slice D + Polity-Scale Rebalance + Urban Fission & Deliberate Colonization**) stacked on PR #51 (`CivicGovernance`) and PR #59 (`Sailing` + `FoodPreservation`).  
**Normative contracts:** [`ChalcolithicConceptualPlan.md`](ChalcolithicConceptualPlan.md), [`ChalcolithicSliceAContract.md`](ChalcolithicSliceAContract.md), [`ChalcolithicSliceBContract.md`](ChalcolithicSliceBContract.md), [`ChalcolithicSliceCContract.md`](ChalcolithicSliceCContract.md), [`ChalcolithicSliceDContract.md`](ChalcolithicSliceDContract.md), [`ChalcolithicColonizationContract.md`](ChalcolithicColonizationContract.md).

---

## 1. Delivered Architecture & Branch Commit History

All Chalcolithic slices are strictly opt-in under `SimulationConfig.Chalcolithic` (`Enabled`, `WarfareEnabled`, `PolitiesEnabled`, `GovernanceEnabled`, `ColonizationEnabled`, all `false` by default in C# and `true` in `Assets/_Anthropocene/Resources/ChalcolithicOpeningConfig.json`), preserving `Tile` layout (`365 bytes/tile`), `AgentObservation.SchemaVersion == 32`, `SaveCodec` backward compatibility across legacy/A/B/C/D/Colonization saves, and bit-exact bypass when disabled.

| Commit | Slice | Scope & Key Subsystems | Fixed Suite |
| --- | --- | --- | --- |
| `ad48988` | Plan | [`ChalcolithicConceptualPlan.md`](ChalcolithicConceptualPlan.md) | — |
| `150bc7d` | **Slice A** | `CopperEconomy.cs`, `TradeCorridorIndex`, `SmelterSite`, copper ore/ingots/targeted tools, fuel safety reserve, river/Sailing trade reach | Suite #85 `ChalcolithicSliceAChecks` (**245** assertions) |
| `d8b780e` | **Slice B** | `WarfareEconomy.cs`, `FortificationSite`, `WorkforceRoles.Retinue`, copper weapons, analytical corridor-aware raids, captives, `CivicMartialEthos`, `MartialFocus`, `SecurityPosture`, `LaunchRaid` | Suite #86 `ChalcolithicSliceBChecks` (**381** assertions) |
| `c84ddb3` | **Slice C** | `Polities.cs`, `PolityEconomy.cs`, `Confederacy` + Delian-League drift, `PatronClient` / `HegemonicClient` / `CoercedVassal` pacts, corridor-legal tribute forms, `TributePosture` / `ProposeConfederacy` / `ProposePatronage` / `DemandTribute` / `RenegotiateOrSecede` | Suite #87 `ChalcolithicSliceCChecks` (**492** assertions) |
| `81b7165` | **Slice D** | `GovernanceEconomy.cs`, concave-saturated Steward administrative bandwidth (zero mana, `dt`-invariant), `SubordinateDirective` integration inside `DemandControl`, `HarshSubjugation` / `ForcedNucleation` / civic-gated `DirectAnnexed` core towns, generational succession & legitimacy cycling, cultural shock posture, `IssueDirective` / `AnnexOrSubjugate`, compiled `FastJsonContractWriter` RL serialization | Suite #88 `ChalcolithicSliceDChecks` (**514** assertions) |
| `4f5ee72` | **Polity-Scale Rebalance** | Wide progressive Steward bandwidth ladder (`0.15..0.21` Confederacy < `0.45` Patron < `0.75` Hegemonic < `1.10` Coerced < `2.20` DirectAnnexed), corridor-first ranges (`MaxConfederacyMembers = 12`, `ConfederacyBaseRange = 9`, `ConfederacyMaxSpan = 22`, `WealthTributeOverlandRange = 11`, river/Sailing bonus `6/8`, contact range `14`, `AnnexMaxEffectiveDistance = 5.0`), Chalcolithic settled-village hinterland sighting + bounded partner contact relay, logarithmic `SizeBand`/`MilitaryBand` `1..7` (with contact validator & `EstimateOwnMilitaryBand` parity), `ConfederacyMerge` (`PolityMutationKind = 10`), 2-member Delian dominance guard (`wStar >= 0.72`, `domRatio >= 2.6`), voluntary Patronage peeling from small weak leagues, conquest vassal inheritance preserving depth `<= 1`, and calibrated non-double-counted `EstimateContactBaseDefense` + BFS pruning | +5 new unit tests across Suites #87 (**492**) & #88 (**514**) |
| `07bcb74` | **Urban Fission & Colonization** | `Colonization.cs`, opt-in `ColonizationEnabled`, mature-city organic fission (`UrbanFissionCohortCap = 180` + river/Sailing corridor reach gated at `Population >= 1200`, 9-turn urban cooldown, AI `FissionPolicy` steering), bounded river/Sailing corridor recon in `ContactKnowledge.EndTurn`, unified `OrderKind.FoundColony` (`Destination = -1`) over `<= 4` `ColonySiteTarget[]` (`SchemaVersion = 32`, `PlanningIndex.ColonyTargetsFor` cache), zero-mana conserved transfer + starter `HousingMaterial`/`Wood` deducted from founder stock + `Steward`/`Retinue` retention + `Farmer -> Gatherer`, `AutonomousClient` (`ConfederacyMember` / `PatronClient` `0.85` fallback) & civic-gated `IntegratedCore` (`DirectAnnexed` `0.88`), `SmoothCalendar` physical-day cooldown (`160 yr`), 8-turn colony & 5-turn founder fission pacing, parallel `--jobs=N` option on `--chalcolithic-ecosystem-census` + `DIM7_COLONIZATION` | Suite #89 `ChalcolithicColonizationChecks` (**139** assertions) |
| `7d1b6fd` | **Civic-Polity Spectrum Rebalance** | `PolitiesEnabled`-gated `O(P)` hierarchy stratification push in `CivicGovernance.CivicLocalIndex`, `O(P+L)` friendly-polity threat exclusion & lowland peace norm in `WarfareEconomy.WarfareLocalIndex`, and owner-local ally filtering + `DesiredMartialFocus` hysteresis in `Agents.cs` (zero change when `PolitiesEnabled == false`) | +Test #9 in Suite #89 (**146** assertions) |
| *(this commit)* | **Immigration Cultural Dilution & Scaling** | Opt-in `ImmigrationScalingEnabled` (`CopperEconomy.cs`, `Immigration.cs`, `SocialRelocation.cs`, `TurnResolver.cs`): exact `α = 1.0` frozen-baseline simultaneous mass-weighted blending of `P` and `M` (`C` unchanged), `1%` candidate step & ramp-consistent sizing avoiding `m = 4` collapse, `ImmigrationFissionBlockMinShare = 0.08` (rejected intents & `< 8%` flows do not block fission), attainable civic/sanitation construction credit in relocation forecasts, river/Sailing/polity immigration corridors (`+4/+6/+4` hexes, `0.50×` corridor distance cost), plus universal bit-exact `SharedRelocationFood` overlap gating & tile receipt caching, `Capacity` metadata/fixed-housing caching, scalarized `RealizableMaterials` + Pass-2 skip, and tightened sound `UtilityUpperBound` (`--bound-audit` 89/89 PASS) | +Test #10 in Suite #89 (**197** assertions) |

---

## 2. Build, Fixed Suites & Contract Verification

### Reproducible Commands
```bash
dotnet build -c Release Tools/Headless/Anthropocene.Headless.csproj
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- 0 --check-timings --jobs=4
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- --chalcolithic-d-only
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- --chalcolithic-colonization-only
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- --chalcolithic-master-benchmark --tier=1,2a,3
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- --chalcolithic-ecosystem-census --jobs=4
python3 Tools/Docs/Check-CurrentContract.py
```

### Verification Results
- **Release build (`net8.0`, `LangVersion 9`):** **0 errors, 0 new warnings** (only the 2 pre-existing `CS0649` warnings in `AgriculturalTechnology.cs` and `SharedAllocation.cs`; `22.38s`).
- **Full Fixed Suite (`--jobs=4 --check-timings`):** **89/89 suites PASS (`0` failures)**, wall `87.0s`, peak working set `2,202 MiB`.
  - Pre-Chalcolithic legacy suites (#1–#84): **84/84 PASS** with zero modified legacy assertions (including `AgentContractChecks`, `SchemaVersion == 32`, `BuildForValidation.KnownSettlements` empty).
  - `ChalcolithicSliceAChecks` (#85): **245/245 PASS** (`1.0s`).
  - `ChalcolithicSliceBChecks` (#86): **381/381 PASS** (`2.3s`).
  - `ChalcolithicSliceCChecks` (#87): **492/492 PASS** (`2.9s`; `SLICE_C_SCALE_3000`: 3,000 camps / 347 leagues / 1,046 pacts in `159.74 ms` vs `base600_ms = 18.35 ms`).
  - `ChalcolithicSliceDChecks` (#88): **514/514 PASS** (`4.5s`; `SLICE_D_SCALE_3000`: 3,000 camps / 225 leagues / 300 pacts / 300 capitals in `332.47 ms` vs `base600_ms = 39.03 ms`).
  - `ChalcolithicColonizationChecks` (#89): **146/146 PASS** (`0.3s`).
- **Contract Documentation Check (`Check-CurrentContract.py`):** **PASS**.

---

## 3. Master Performance & Mature-Empire Scale Benchmark (§10.2)

Measured in `Release` with `PhaseExecution(4, 64)` on `ChalcolithicOpeningConfig.json` (`FullABCD`) vs `GovernanceEnabled = false` (`SliceC`) vs matched `AnnualLandFoodOpeningConfig.json` + Sailing/Preservation (`PreChalcolithicBaseline`).

### Tier 1 — Standard World (`1024×512`, `Players = 80`, seed `1729`, 28 turns: 8 opening + 20 post-opening)

| Profile | `genMs` | Alive / Term Camps | Pop | `turnP50Ms` | `turnP95Ms` | `postP50Ms` | `turnTotalMs` | `allocP50MiB` | `peakWsMiB` | `saveMs` / `loadMs` | `saveExact` |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | :---: |
| `PreChalcolithicBaseline` | 12,282.8 | 120 / 120 | 183,418 | 949.10 | 1,169.72 | 1,031.98 | 25,986.3 | 267.28 | 1,191.7 | 4,727.7 / 6,354.5 | True |
| `ChalcolithicSliceC` | 9,012.4 | 103 / 103 | 169,966 | 727.08 | 1,176.77 | 805.04 | 20,323.4 | 287.39 | 1,242.3 | 4,813.0 / 5,445.1 | True |
| `ChalcolithicFullABCD` | 9,089.6 | 103 / 103 | 169,966 | 691.47 | 1,193.99 | 804.96 | 19,823.1 | 287.45 | 1,866.0 | 4,499.1 / 5,216.6 | True |

- **Cumulative A+B+C+D vs Baseline:** `turnP50Ms = -27.15%`, `turnTotalMs = -23.72%` (**PASS `< 15%`**); `allocP50MiB = +7.55%` (**PASS `<= +15%`**).
- **Slice D vs Slice C:** `turnP50Ms = -4.90%`, `turnTotalMs = -2.46%` (**PASS `< 4%`**); `allocP50MiB = +0.02%` (`287.39 -> 287.45 MiB`).
- **Determinism:** `Sequential` vs `Desktop(4)` = **`BIT_EXACT`** (`*` elevated `peakWsMiB` on `FullABCD` reflects loading `wSeq` and `wPar` simultaneously for the determinism check).

### Tier 2A — Controlled 500 vs 3,000-Camp Paired Scaling (`512×256`, `PhaseExecution(4, 64)`)

| Camp Count | Pre-Chalcolithic Baseline | Chalcolithic Slice C | Chalcolithic Full A+B+C+D | Slice D vs Slice C | Per-Camp (Slice D) |
| ---: | ---: | ---: | ---: | ---: | ---: |
| **500 camps** | `2,038.9 ms` | `2,490.3 ms` | `2,640.8 ms` | `+6.04%` | `5.282 ms/camp` |
| **3,000 camps** | `12,765.9 ms` | `15,752.5 ms` | `16,527.6 ms` | `+4.92%` (`WARN` vs `+1.77%` prior run) | `5.509 ms/camp` |

- **Scaling Law (`500 -> 3,000` camps):** `5.282 -> 5.509 ms/camp` = **`1.043×` (PASS `<= 1.25×` — strictly linear `O(C)`)**.
- **3,000-Camp Scalar `PhaseProfile` Top 15:**
  1. `Resolve/Immigration/Evaluate`: `17,032.30 ms` (`incl 17,274.80 ms`)
  2. `Prepare/Intents/Intent/Allocator`: `10,834.20 ms` (`incl 10,859.71 ms`, 3,000 calls)
  3. `Resolve/Economy`: `4,478.11 ms` (`incl 4,489.07 ms`)
  4. `Decide/Observation/Settlements`: `2,139.64 ms` (`incl 2,145.41 ms`, 3,000 calls)
  5. `Prepare/Validate/Observation/Settlements`: `1,862.00 ms` (3,000 calls)
  6. `Decide/Observation/Forecasts/Housing.FixedAt`: `591.89 ms` (21,000 calls)
  7. `Resolve/FieldAttraction`: `531.19 ms`
  8. `Decide/Observation/Forecasts`: `365.85 ms` (`incl 957.74 ms`, 3,000 calls)
  9. `Decide`: `264.11 ms` (`incl 3,712.69 ms`)
  10. `Resolve/Immigration/Evaluate/Housing.FixedAt`: `242.50 ms` (744,333 calls)
  11. `Prepare/Needs/Camp`: `202.12 ms` (3,000 calls)
  12. `Resolve`: `175.51 ms` (`incl 22,969.74 ms`)
  13. `Resolve/ContactKnowledge`: `152.61 ms`
  14. `Decide/Observation/Knowledge`: `128.23 ms` (3,000 calls)
  15. `Prepare/Trade.Plan/Valuation`: `127.43 ms`
  - **Hotspot Audit:** **ZERO** `Polities.*`, `Warfare.*`, `Copper.*`, or `GovernanceEconomy` entries appear in the top 15 (`< 127 ms` each).

### Tier 2B — Live Mature-Empire Stress Run (Pre-Rebalance Reference, `2048×1024`, `Players = 320`, `BenchmarkScale = true`, seed `1729`)

- **Horizon:** 29 turns (9 opening + 20 post-opening), `genMs = 52,480.4 ms`, `462/467` alive camps (`5` organic `ForcedNucleation` razings), `772,195` total population, `turnP50Ms = 4,680.86 ms`, `turnP95Ms = 10,135.19 ms`, `peakWsMiB = 4,964.0 MiB`, `saveExact = True`.

### Tier 3 — RL Step Latency & Validation Parity (500-Camp Mature World, 100 Agents, `SchemaVersion = 32`)

| Metric | Prior Baseline (`81b7165`) | After Rebalance | Pass Gate | Status |
| --- | ---: | ---: | :---: | :---: |
| Median `Build + LegalActions + Serialize` | `0.690 ms/agent` | **`1.623 ms/agent`** | `< 2.0 ms/agent` | **PASS** |
| P95 `Build + LegalActions + Serialize` | `0.860 ms/agent` | `2.251 ms/agent` | — | **PASS** |
| Max `Build + LegalActions + Serialize` | `1.181 ms/agent` | `16.855 ms/agent` | — | **PASS** |
| Legal actions verified (`Build` vs `BuildForValidation`) | `7,389 / 7,389` | **`22,994 / 22,994` (100%)** | `100%` | **PASS** |
| `BuildForValidation.KnownSettlements` violations | `0` | **`0`** | `0` | **PASS** |
| `AgentObservation.SchemaVersion` | `32` | **`32`** | `32` | **PASS** |

*(The wider corridor ranges, hinterland village sightings, and partner contact relay more than tripled legal diplomatic/conquest actions per agent from `7,389` to `22,994`, increasing median step latency from `0.690` to `1.623 ms/agent` while remaining under the `< 2.0 ms/agent` RL budget.)*

---

## 4. Multi-Seed Broad-Spectrum Polity Ecosystem Census (§10.3)

Run on `ChalcolithicOpeningConfig.json` (`Players = 32`) across **8 primary `1024×512` worlds** (5 `Continents`: seeds `1, 7, 17, 42, 1729`; 3 `Archipelagos`: seeds `3, 19, 101`) plus **2 dense `256×128` (`Players = 16`) companion worlds** (`DenseCont_17`, `DenseArch_19`), each simulated through opening + **35 post-opening `SmoothCalendar` turns**.

### Per-Seed Census Table

| World | Shape & Grid | Alive / Term | Pop | AnnexCaps (Ring / Max / Mean Ω) | Harsh / Nucl | Succ / Frac / Sec | Conf (Fnd / Join / Dis / End / Delian) | Pat (Fnd / End) | Smelters / Cu Trades | Err / Rej / Inv | SaveExact |
| --- | --- | ---: | ---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| `Cont_1` | Continents 1024×512 s=1 | 41 / 41 | 123,150 | 0 (0 / 0 / 0.00) | 0 / 0 | 6 / 1 / 0 | 6 / — / 1 / 5 / 0 | 1 / 0 | 6 / 0 | 0 / 0 / 0 | True |
| `Cont_7` | Continents 1024×512 s=7 | 50 / 50 | 130,462 | 1 (0 / 1 / 0.17) | 0 / 0 | 8 / 0 / 0 | 12 / — / 2 / 10 / 0 | 1 / 0 | 7 / 2 | 0 / 0 / 0 | True |
| `Cont_17` | Continents 1024×512 s=17 | 46 / 46 | 132,265 | 1 (0 / 1 / 0.27) | 0 / 0 | 10 / 0 / 0 | 10 / — / 1 / 9 / 0 | 1 / 0 | 9 / 29 | 0 / 0 / 0 | True |
| `Cont_42` | Continents 1024×512 s=42 | 72 / 72 | 171,914 | 1 (0 / 1 / 0.12) | 0 / 0 | 9 / 0 / 0 | 12 / — / 1 / 11 / 0 | 2 / 0 | 10 / 31 | 0 / 0 / 0 | True |
| `Cont_1729` | Continents 1024×512 s=1729 | 60 / 61 | 155,025 | 0 (0 / 0 / 0.00) | 3 / 1 | 3 / 1 / 2 | 11 / — / 1 / 9 / 0 | 1 / 0 | 12 / 6 | 0 / 0 / 0 | True |
| `Arch_3` | Archipelagos 1024×512 s=3 | 49 / 49 | 134,215 | 2 (0 / 1 / 0.30) | 0 / 0 | 5 / 0 / 0 | 9 / — / 1 / 7 / 1 | 1 / 0 | 2 / 0 | 0 / 0 / 0 | True |
| `Arch_19` | Archipelagos 1024×512 s=19 | 51 / 51 | 142,187 | 0 (0 / 0 / 0.00) | 0 / 0 | 0 / 0 / 0 | 12 / — / 2 / 10 / 0 | 0 / 0 | 3 / 2 | 0 / 0 / 0 | True |
| `Arch_101` | Archipelagos 1024×512 s=101 | 40 / 40 | 162,457 | 1 (0 / 1 / 0.14) | 0 / 0 | 7 / 0 / 0 | 7 / — / 3 / 4 / 0 | 3 / 2 | 5 / 3 | 0 / 0 / 0 | True |
| `DenseCont_17` | Continents 256×128 s=17 | 25 / 25 | 85,921 | 1 (0 / 1 / 0.28) | 1 / 0 | 5 / 0 / 1 | 4 / — / 1 / 3 / 0 | 1 / 0 | 9 / 7 | 0 / 0 / 0 | True |
| `DenseArch_19` | Archipelagos 256×128 s=19 | 19 / 19 | 65,910 | 0 (0 / 0 / 0.00) | 0 / 0 | 0 / 0 / 0 | 3 / — / 0 / 3 / 0 | 0 / 0 | 4 / 0 | 0 / 0 / 0 | True |

### 6-Dimension Ecosystem Assessment (`Primary 8` / `All 10`)

| §10.3 Ecosystem Dimension | Primary 8 Worlds | All 10 Worlds | Assessment |
| --- | --- | --- | --- |
| **1. Core-Plus-Ring Proto-States** | `6` annexing capitals, `6` `DirectAnnexed` pacts, `maxCore = 1`, `meanOmega = 0.201` (down from `0.461`) | `7` annexing capitals, `7` `DirectAnnexed` pacts, `maxCore = 1`, `meanOmega = 0.215` (down from `0.460`) | **Healthy** — Lighter progressive ladder keeps single-annex capitals comfortably un-overextended (`Omega ~ 0.21`), leaving headroom for multi-town cores on denser maps (§5). |
| **2. Cycling Early Warlords** | `3` `HarshSubjugation`, `1` `ForcedNucleation`, `48` `Succession`, `2` `SuccessionFracture`, `2` `VassalSeceded`, `2` `DirectivesIssued` | `4` `HarshSubjugation` (up from `1`), `1` `ForcedNucleation`, `53` `Succession`, `2` `SuccessionFracture`, `3` `VassalSeceded`, `3` `DirectivesIssued` | **Healthy** — Coercive warlord campaigns doubled after eliminating 4× defense double-counting. |
| **3. Institutional Durability Separation** | `riverAcc`: `0 / 25` (`0.0%`, `104.0 yr`, `n=2`) vs `overlandNoAcc`: `2 / 12` (`16.7%`, `48.9 yr`, `n=7`) | `riverAcc`: `0 / 25` (`0.0%`, `104.0 yr`, `n=2`) vs `overlandNoAcc`: `2 / 13` (`15.4%`, `47.3 yr`, `n=8`) | **Strong Pass** — Riverine `TokensAndAccounting` capitals sustain `>2×` longer pact durations with `0.0%` fracture rate. |
| **4. Greek-Style Confederacies** | `79` founded, `73` joined, `12` dissolved, `65` enduring (`201` members), `1` Delian conversion (down from `11`) | `86` founded, `80` joined, `13` dissolved, `71` enduring (`220` members, up from `190`), `1` Delian conversion (down from `13`) | **Strong Pass** — 2-member Delian guard preserves peer leagues instead of prematurely collapsing pairs into hegemonies. |
| **5. Voluntary Patrons, Peaceful Low-M Hubs & Copper** | `10` patrons (`2` end, `16` reliefs), `54` smelters, `1,501` copper receipts, `73` copper trades; Low-`M` (`n=114`, pop `3,450`, QoL `0.878`) vs High-`M` (`n=169`, pop `1,499`, QoL `0.829`) | `11` patrons (`2` end, `23` reliefs), `67` smelters, `1,882` receipts, `80` trades; Low-`M` (`n=128`, pop `3,523`, QoL `0.877`) vs High-`M` (`n=185`, pop `1,532`, QoL `0.825`); quadrants (`SM/EM/EMerc/SMerc`): `31 / 268 / 114 / 40` | **Strong Pass** — Peaceful hubs thrive alongside martial polities with zero conquest monoculture. |
| **6. Physical Conservation & Invariants** | `0` exceptions, `0` rejected AI orders, `0` invariant failures, `8/8` exact `SaveCodec` roundtrips (`409/410` alive, `1,151,675` pop) | `0` exceptions, `0` rejected AI orders, `0` invariant failures, `10/10` exact `SaveCodec` roundtrips (`453/454` alive, `1,303,506` pop) | **Spotless Pass** — Exact conservation across ~450 simulated world-turns including live `ForcedNucleation`. |

---

## 5. Multi-Density Polity-Scale & Progressive-Overhead Census

Measured across **9 worlds spanning 3 spatial densities** (`1024×512` at `32p`, `64p`, `80p`, plus `256×128` at `32p`; 35 post-opening turns each, `ChalcolithicOpeningConfig.json` with only `Players` overridden in memory and `StartSeparation <= 6` on `256×128`).

| World | Alive Camps / Total Pop | City Pop (`p50` / `p90` / `max`) | `MaxSize` / `MaxMil` | Leagues (`n` / `mems` / `med` / `mean` / `max` / `ConfMrg` / `Ω`) | Patron/Heg (`n` / `med` / `max` / `PatFnd` / `Ω`) | Proto-Nations Direct (`n` / `ring` / `core med–max` / `tot max` / `Ω`) |
| --- | ---: | :---: | :---: | :---: | :---: | :---: |
| `Cont_7_32p` | 50 / 130,203 | 1,090 / 6,746 / 7,667 | `6` / `7` | 10 / 26 / 2.0 / 2.60 / 5 / 0 / `0.042` | 0 / — / — / 1 / — | 1 / 0 / 2.0–2 / 2 / `0.174` |
| `Arch_19_32p` | 51 / 141,064 | 1,527 / 6,536 / 7,253 | `6` / `7` | 10 / 26 / 2.0 / 2.60 / 4 / 0 / `0.042` | 0 / — / — / 0 / — | 0 / — / — / — / — |
| `Cont_42_32p` | 72 / 171,852 | 1,429 / 6,486 / 7,478 | `6` / `7` | 11 / 49 / 2.0 / **4.45** / **12** / 0 / `0.048` | 0 / — / — / 2 / — | 1 / 0 / 2.0–2 / 2 / `0.119` |
| `Cont_7_64p` | 90 / 277,436 | 2,298 / 6,861 / 7,882 | `6` / `7` | 13 / 30 / 2.0 / 2.31 / 4 / 0 / `0.046` | 2 / **2.5** / **3** / 4 / `0.082` | 1 / 0 / 2.0–2 / 2 / `0.376` |
| `Arch_19_64p` | 96 / 280,064 | 1,784 / 6,810 / 7,880 | `6` / `7` | 14 / 33 / 2.0 / 2.36 / 3 / 0 / `0.034` | 4 / 2.0 / **3** / 10 / `0.115` | 4 / 0 / 2.25–**3** / **3** / `0.270` |
| `Cont_7_80p` | 113 / 341,105 | 2,328 / 6,790 / 7,885 | `6` / `7` | 17 / 40 / 2.0 / 2.35 / 4 / 0 / `0.044` | 4 / 2.0 / **3** / 6 / `0.077` | 1 / 0 / 2.0–2 / 2 / `0.376` |
| `Arch_19_80p` | 128 / 375,088 | 1,716 / 6,887 / 8,301 | `6` / `7` | 19 / 53 / 2.0 / 2.79 / **11** / 0 / `0.041` | 5 / 2.0 / **3** / 12 / `0.112` | 3 / 0 / 2.0–2 / 2 / `0.200` |
| `DenseC17_32p` (`256×128`) | 55 / 165,154 | 2,315 / 6,495 / 7,612 | `6` / `7` | 9 / 26 / 2.0 / 2.89 / **7** / **4** / `0.048` | 1 / 2.0 / 2 / 2 / `0.036` | 2 / 0 / **2.5–3** / **3** / `0.378` |
| `DenseA19_32p` (`256×128`) | 44 / 112,377 | 1,898 / 6,925 / 7,746 | `6` / `7` | 6 / 15 / 2.0 / 2.50 / 5 / 0 / `0.038` | 0 / — / — / 3 / — | 2 / **1** / **2.5–3** / **3** / `0.526` |

### Key Findings & Geographic-Density Note
- **Progressive overhead ladder holds across every map:** Peer Leagues carry the lowest load (`meanOmega = 0.034–0.048`, down from `~0.205`), Patron/Hegemonic nets sit intermediate (`0.036–0.115`), and Direct-Annexed Proto-Nations carry the highest (`0.119–0.526`, `max 0.695`) with zero continent-wide map-painting (`maxCore = 3 <= 8`).
- **Before vs After scale:** Prior to this rebalance (`81b7165`), Leagues topped out at `max = 8` (and collapsed prematurely via 13 Delian flips), Proto-Nations were `18/18` size `2`, and `97–98%` of mature towns saturated at `SizeBand = 4` / `MilitaryBand = 4`. Now `MaxSizeBand = 6` (`4,000–9,999`), `MaxMilBand = 7` (`3,000+`), peak Leagues reach `11–12` (`Cont_42_32p`: `mean = 4.45, p90 = 10.0, max = 12, >=6: 3`; `DenseC17_32p`: `ConfMrg = 4, max = 7, 17,756` pop), Patron/Hegemonic nets reach size `3` (`PatFnd = 10–12`), and Direct-Annexed Proto-Nations reach `core = 3` including a core-plus-ring state (`DenseA19_32p`).
- **Why `median` stays `2.0` on `1024×512` maps:** A `1024×512` world has `524,288` hexes (~`4,000+` hexes per camp even at `Players = 80`), leaving non-clustered starting pairs isolated beyond Chalcolithic overland reach (`ConfederacyBaseRange = 9`, `ConfederacyMaxSpan = 22`) so `ConfMrg` stays `0` on `1024×512` while immediately firing (`ConfMrg = 4`) on `256×128 / 32p` (`16×` higher spatial density). We deliberately avoided stretching overland reach beyond historical Chalcolithic limits just to force cross-continent merges on sparse 524k-hex maps.
- **Next barrier to `10,000+` cities:** Across all 9 worlds, largest cities sit at `p90 = 6,486–6,925` and `max = 7,253–8,301` (`0` cities `>= 10,000`). The ceiling is local urban ecology/crowding + disease + local arable/water capacity and absence of Bronze/Iron-Age bulk transport, storage, and urban sanitation scaling — not political overhead.

---

## 6. Urban Fission & Deliberate Colonization — Before vs After Ecosystem & Scale Validation

Measured on `features/chalcolithic-urban-fission-colonization` with `ChalcolithicOpeningConfig.json` (`ColonizationEnabled = true`, `ColonyMinFounderPopulation = 1100`, `ColonyCooldownYears = 160.0`, mature-city urban fission cap & corridor reach gated at `Population >= 1200`, 9-turn settled urban fission cooldown, 8-turn colony maturity cooldown, 5-turn founder organic-fission cooldown). See [`ChalcolithicColonizationContract.md`](ChalcolithicColonizationContract.md) for the full contract.

### 6.1 Master Performance & RL Parity Benchmark (`--chalcolithic-master-benchmark --tier=1,2a,3`)

| Tier | Profile / Metric | Value | Gate | Status |
| --- | --- | ---: | :---: | :---: |
| **Tier 1** (`1024×512`, `80p`, 28t) | `PreChalcolithicBaseline` (`120/120` camps, `183,418` pop) | `turnP50Ms = 939.28`, `turnTotalMs = 26,963.0`, `allocP50MiB = 267.23`, `saveExact = True` | — | — |
| **Tier 1** | `ChalcolithicSliceC` (`183/183` camps, `230,337` pop) | `turnP50Ms = 788.04`, `turnTotalMs = 27,432.1`, `allocP50MiB = 291.78`, `saveExact = True` | — | — |
| **Tier 1** | `ChalcolithicFullABCD` (`182/182` camps, `228,948` pop) | `turnP50Ms = 782.85`, `turnTotalMs = 25,702.8`, `allocP50MiB = 292.24`, `saveExact = True` | `saveExact` | **PASS** |
| **Tier 1** | `fullVsBaseP50` / `fullVsBaseTotal` | **`-16.65%` / `-4.67%`** | `< +15%` | **PASS** |
| **Tier 1** | `sliceDvsCP50` / `sliceDvsCTotal` | **`-0.66%` / `-6.30%`** | `< +4%` | **PASS** |
| **Tier 1** | Determinism (`Sequential` vs `Desktop(4)`) | **`BIT_EXACT`** | `BIT_EXACT` | **PASS** |
| **Tier 2A** (`500 -> 3,000` camps) | `ms500` (`Base / C / D`) | `2,257.7 / 2,698.3 / 2,778.3 ms` | — | — |
| **Tier 2A** | `ms3000` (`Base / C / D`) | `13,178.3 / 17,513.5 / 18,944.2 ms` | — | — |
| **Tier 2A** | `msPerCamp` (`500 -> 3,000`) & ratio | `5.557 -> 6.315` (**`1.136×`**) | `<= 1.25×` | **PASS** |
| **Tier 2A** | `sliceDvsC` (3,000 camps) | `+8.17%` | `< +4%` | `WARN` |
| **Tier 2A** | `fullVsBase` (3,000 camps) | `+43.75%` | `< +15%` | `WARN` |
| **Tier 2A** | Top 15 scalar `PhaseProfile` | **0** `Colonization` / `Polities` / `Warfare` / `Copper` / `GovernanceEconomy` entries (`#15 Resolve/Civic.Close 148.95 ms`) | — | **PASS** |
| **Tier 3 RL** (`500` camps, `100` agents) | `medianMs` / `p95Ms` / `maxMs` | **`1.621` / `2.230` / `18.492 ms/agent`** | `< 2.0 ms` | **PASS** |
| **Tier 3 RL** | `Build` vs `BuildForValidation` parity | **`23,082 / 23,082` (`100%`)**, `valKnownViolations = 0`, `Schema = 32` | `100%` / `0` | **PASS** |

### 6.2 Full 10-World Per-Seed Census (`--chalcolithic-ecosystem-census --jobs=4`, Post-Rebalance)

| World | Alive / Term | Pop | `Fiss` | `Col` (`Alive`, `Auto`/`Core`) | `AnnexCaps` (`Ring`/`Max`/`Ω`) | `ProtoMean` | `ConfMax` / `Mean` | `Harsh`/`Nucl` | `Succ`/`Frac`/`Sec` | `Conf` (`Fnd`/`Dis`/`End`/`Delian`) | `Pat` (`Fnd`/`End`) | `Smelters`/`CuTr` | `Err/Rej/Inv` | `SaveExact` |
| --- | ---: | ---: | ---: | :---: | :---: | ---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| `Cont_1` | 137 / 137 | 316,843 | 55 | 50 (50, 48/2) | 13 (11 / 4 / 0.54) | 4.06 | 8 / 4.00 | 2 / 0 | 271 / 16 / 2 | 16 / 1 / 13 / 0 | 37 / 27 | 19 / 54 | 0/0/0 | True |
| `Cont_7` | 139 / 140 | 239,004 | 72 | 36 (36, 32/4) | 12 (5 / 3 / 0.41) | 3.10 | 12 / 4.19 | 0 / 0 | 193 / 8 / 0 | 19 / 1 / 16 / 1 | 29 / 21 | 22 / 31 | 0/0/0 | True |
| `Cont_17` | 122 / 124 | 242,846 | 55 | 37 (37, 32/5) | 13 (7 / 3 / 0.48) | 3.05 | 8 / 4.14 | 0 / 2 | 184 / 8 / 0 | 18 / 2 / 14 / 1 | 23 / 15 | 31 / 91 | 0/0/0 | True |
| `Cont_42` | 169 / 169 | 332,918 | 93 | 44 (44, 38/6) | 13 (6 / 3 / 0.43) | 3.25 | 12 / 5.41 | 6 / 0 | 204 / 8 / 4 | 25 / 2 / 17 / 0 | 24 / 18 | 23 / 57 | 0/0/0 | True |
| `Cont_1729` | 145 / 146 | 299,777 | 72 | 42 (41, 41/1) | 9 (7 / 3 / 0.45) | 3.65 | 8 / 4.33 | 0 / 1 | 220 / 10 / 0 | 23 / 2 / 18 / 1 | 29 / 24 | 30 / 63 | 0/0/0 | True |
| `Arch_3` | 134 / 134 | 264,357 | 67 | 35 (35, 28/7) | 15 (6 / 3 / 0.52) | 3.38 | 10 / 3.56 | 0 / 0 | 285 / 21 / 0 | 23 / 4 / 18 / 0 | 43 / 21 | 4 / 7 | 0/0/0 | True |
| `Arch_19` | 124 / 124 | 247,913 | 65 | 27 (27, 26/1) | 9 (3 / 3 / 0.43) | 2.79 | 7 / 4.11 | 1 / 0 | 160 / 13 / 1 | 21 / 2 / 18 / 0 | 23 / 10 | 8 / 60 | 0/0/0 | True |
| `Arch_101` | 143 / 143 | 337,664 | 68 | 43 (43, 34/9) | 21 (13 / 4 / 0.59) | 3.31 | 6 / 3.83 | 3 / 0 | 327 / 14 / 3 | 19 / 5 / 12 / 0 | 39 / 20 | 12 / 35 | 0/0/0 | True |
| `DenseCont_17` | 76 / 76 | 150,922 | 47 | 13 (13, 12/1) | 10 (4 / 3 / 0.52) | 3.50 | 8 / 6.67 | 0 / 0 | 138 / 4 / 0 | 6 / 1 / 3 / 0 | 23 / 10 | 17 / 68 | 0/0/0 | True |
| `DenseArch_19` | 57 / 57 | 126,628 | 28 | 13 (13, 7/6) | 9 (5 / 2 / 0.43) | 3.29 | 3 / 2.50 | 1 / 0 | 151 / 13 / 1 | 2 / 0 / 2 / 0 | 33 / 19 | 12 / 21 | 0/0/0 | True |

### 6.3 PR #71 (`ColonizationEnabled = false`) vs Colonization + Civic-Polity Rebalance

| Metric | `PRIMARY_8` PR #71 | `PRIMARY_8` Final | `ALL_10` PR #71 | `ALL_10` Final |
| --- | ---: | ---: | ---: | ---: |
| Mean alive camps / world | `51.1` (`409 / 8`) | **`139.1` (`1,113 / 8`, `4.3×` start)** | `45.3` (`453 / 10`) | **`124.6` (`1,246 / 10`)** |
| Total terminal population | `1,151,675` | **`2,281,322`** | `1,303,506` | **`2,558,872`** |
| Organic fissions / deliberate colonies | — | `547` / `314` (`313` alive, **`99.7%`**) | — | `622` / `340` (`339` alive, **`99.7%`**) |
| Colony charters (`Autonomous` / `Integrated`) | — | `279` / `35` (`11.1%` core) | — | `298` / `42` (`12.4%` core) |
| Annexing capitals (`corePlusRing`) | `6` (`0`) | **`105` (`58`)** | `7` (`0`) | **`124` (`67`)** |
| `DirectAnnexed` pacts (`maxCore` / `meanOmega`) | `6` (`1` / `0.201`) | **`202` (`4` / `0.481`, `protoMean = 3.32`)** | `7` (`1` / `0.215`) | **`234` (`4` / `0.480`, `protoMean = 3.34`)** |
| Enduring Confederacies (`members` / `confMax` / `confMean`) | `65` (`201` / — / —) | **`126` (`531` / `12` / `4.20`)** | `71` (`220` / — / —) | **`131` (`556` / `12` / `4.27`)** |
| `riverAcc` vs `overlandNoAcc` fracture rate | `0.0%` vs `16.7%` | **`0.0%` (`0/354`) vs `16.7%` (`84/504`)** | `0.0%` vs `15.4%` | **`0.0%` (`0/381`) vs `16.4%` (`97/591`)** |
| Voluntary patrons formed (`end` / `reliefs`) | `10` (`2` / `16`) | **`247` (`156` / `272`)** | `11` (`2` / `23`) | **`303` (`185` / `392`)** |
| Active smelters / copper receipts / copper trades | `54` / `1,501` / `73` | **`149` / `4,115` / `398`** | `67` / `1,882` / `80` | **`178` / `4,982` / `487`** |
| `HarshSubjugation` / `ForcedNucleation` / `Directives` | `3` / `1` / `2` | **`12` / `3` / `131`** | `4` / `1` / `3` | **`13` / `3` / `152`** |
| Low-`M` vs High-`M` (`n`, `meanPop`, `QoL`) | `114 (3,450, 0.878)` vs `169 (1,499, 0.829)` | **`362 (2,765, 0.839)` vs `399 (1,550, 0.789)`** | `128 (3,523, 0.877)` vs `185 (1,532, 0.825)` | **`414 (2,794, 0.835)` vs `425 (1,538, 0.784)`** |
| Quadrants (`StratMart/EgalMart/EgalMerc/StratMerc`) | — | **`30 / 584 / 442 / 57`** | `31 / 268 / 114 / 40` | **`33 / 641 / 502 / 70`** *(pre-rebalance: `26 / 1,003 / 180 / 7`)* |
| Exceptions / rejected orders / invariant failures / saves | `0 / 0 / 0 / 8/8` | **`0 / 0 / 0 / 8/8`** | `0 / 0 / 0 / 10/10` | **`0 / 0 / 0 / 10/10`** |

### 6.4 Civic-Polity Spectrum Rebalance — 4-World Probe (`Cont_1`, `Cont_42`, `Arch_101`, `DenseCont_17`)

| Metric | Before (`07bcb74`, `n = 511`) | After Rebalance (`n = 525`) |
| --- | ---: | ---: |
| Mean `P` / `P_env` | `-0.682` / `-0.433` | **`-0.615` / `-0.398`** |
| Mean `M` / `M_env` | `+0.204` / `+0.093` | **`+0.014` / `+0.005`** |
| `MartialFocus` (`Auto` / `Conciliatory` / `Martial`) | `509 / 2 / 0` | **`475 / 34 / 16`** |
| `Strat-Martial (P+, M+)` | `12` (`2.3%`, `12` ProtoCaps) | **`12` (`2.3%`, `10` ProtoCaps)** |
| `Strat-Mercantile (P+, M-)` | `4` (`0.8%`, `3` ProtoCaps) | **`36` (`6.9%`, `33` ProtoCaps)** |
| `Egal-Martial (P-, M+)` | `411` (`80.4%`, `18` ProtoCaps, `217` League) | **`264` (`50.3%`, `1` ProtoCap, `129` League)** |
| `Egal-Mercantile (P-, M-)` | `84` (`16.4%`, `16` ProtoCaps, `21` League) | **`213` (`40.6%`, `13` ProtoCaps, `63` League)** |
| `ProtoCap_Core+Ring` (`n`, mean `P`, `% P+`, mean `M`, `Ω`) | `25`, `-0.15`, `28.0%`, `+0.06`, `0.77` | **`34`, `+0.38`, `85.3%`, `-0.18`, `0.71`** |
| `ProtoCap_CoreOnly` (`n`, mean `P`, `% P+`, mean `M`, `Ω`) | `24`, `-0.18`, `33.3%`, `+0.08`, `0.66` | **`23`, `+0.11`, `60.9%`, `-0.17`, `0.59`** |
| `ProtoCapitals` `P` median (`min..max`) | `-0.18` (`-0.94..+0.65`) | **`+0.44` (`-0.74..+0.89`)** |
| `League_Anchor` / `League_Member` `% M+` | `72.5%` / `94.9%` | **`51.4%` / `70.3%`** |
| `Sub_DirectAnnexed` / `Sub_PatronClient` `% M+` | `87.1%` / `84.1%` | **`46.4%` / `58.7%`** |

---

## 7. Chalcolithic Immigration Cultural Dilution, Pop-Growth Scaling & Performance Verification

Verified on `features/chalcolithic-urban-fission-colonization` with `ImmigrationScalingEnabled = true`, `ImmigrationCulturalDilutionWeight = 1.0`, `ImmigrationRiverRangeBonus = 4`, `ImmigrationSailingRangeBonus = 6`, `ImmigrationPolityRangeBonus = 4`, `ImmigrationCorridorDistanceMultiplier = 0.50`, and `ImmigrationFissionBlockMinShare = 0.08` (chosen after a 3-world sweep comparing `0.02`, `0.08`, and `0.25`; `0.08` reversed pop drag without camp explosion).

### 7.1 Build, Fixed Suites & Soundness Audit
- **Release build:** `0` errors, `2` pre-existing `CS0649` warnings (`24.95s`).
- **Full Fixed Suite (`0 --check-timings --jobs=4`):** **89/89 PASS** (`78.8s` wall, peak `2,056 MiB`); Suite #89 `ChalcolithicColonizationChecks` = **`197` assertions PASS**.
- **Bound Soundness Audit (`--bound-audit`):**
  - `--bound-audit --chalcolithic-colonization-only`: **PASS** (`197` assertions, `0` violations).
  - `--bound-audit --civic-only`: **PASS** (`4,649` assertions, `0` violations).
  - `0 --bound-audit --jobs=4` (verified before the `0.02 -> 0.08` threshold change; `UtilityUpperBound` unchanged): **89/89 PASS**, `0` bound violations across all suites.
- **`python3 Tools/Docs/Check-CurrentContract.py`:** **PASS**.

### 7.2 Paired Live Probe (`Cont_1` & `Cont_42`, 35 Post-Opening Turns) & 500-Camp Scalar Profile

| World / Setting | Pre-Fix (`imm=true` vs `false`) | Post-Fix (`blk=0.08`, `imm=true` vs `false`) | `m == 4` Share | Migrants (River) | Cultural Dilution (`mean\|ΔP\|` / `max`, `mean\|ΔM\|` / `max`) | `≥5k` City Pop Delta |
| --- | ---: | ---: | ---: | ---: | :---: | ---: |
| `Cont_1` | `-7,385` (`-26` camps) | **`+6,177` (`+2.02%`, `+2` camps)** | `59.9% → 15.2%` | `11,829 → 21,035` (`217` riv) | `0.0176 / 0.2412`, `0.0096 / 0.1891` | **`+11,173` (`18 → 20` cities)** |
| `Cont_42` | `-47,186` (`-84` camps) | **`+10,825` (`+3.05%`, `+1` camp)** | `44.0% → 7.6%` | `14,606 → 37,310` (`726` riv) | `0.0184 / 0.1362`, `0.0131 / 0.1405` | **`+15,221` (`15 → 18` cities)** |
| `Arch_101` *(sweep)* | `≥5k` `-2,866` (`-2.35%`) | `324,821` vs `330,330` (`145` vs `157` camps) | — | `18,665` (`40–52` sail at `0.02/0.25`) | — | **`+4,842` (`20 → 21` cities)** |

- **500-camp scalar `PhaseProfile`:**
  - `SharedRelocationFoodEnabled = false`: `2,038 ms → 599.6 ms` (**`3.40×` faster**), `forecasts`: `15,349 → 3,840`, `boundPruned`: `10.7% → 88.2%` (`7,239 / 8,209`).
  - `SharedRelocationFoodEnabled = true`: `4,266 ms → 783.2 ms` (**`5.45×` faster**), `forecasts`: `21,527 → 3,840`, `boundPruned`: `7.1% → 88.2%` (`7,239 / 8,209`).

### 7.3 Final 10-World Ecosystem Census (`blk = 0.08`, `--chalcolithic-ecosystem-census --jobs=4`)
- **Conservation & saves:** `exceptions = 0`, `rejectedOrders = 0`, `invariantFailures = 0`, `saveRoundtrips = 10/10` (**PASS**).
- **Scale & population:** `totalAlive = 1,374 / 1,388` (up from `1,246`), `totalPop = 2,588,900` (up from `2,558,872`), `fissions = 744` (up from `622`), `colonies = 356 / 356` (`100.0%` survival; `309` auto / `47` core).
- **Polities:** `annexCaps = 127` (`corePlusRing = 67`, `directAnnexedPacts = 233`, `maxCore = 4`, `meanOmega = 0.437`, `protoMean = 3.18`), `enduringConfederacies = 136` (`693` members, `confMax = 12`, `confMean = 4.63`), `riverAcc` fracture rate `0.000` (`0/377`) vs `overlandNoAcc` `0.189` (`96/507`).
- **Civic spectrum:** `lowM` (`n = 402`, mean pop `2,833.0`, QoL `0.826`, nutr `0.995`) vs `highM` (`n = 537`, mean pop `1,210.4`, QoL `0.783`, nutr `0.973`); all 4 quadrants active (`StratMart / EgalMart / EgalMerc / StratMerc = 26 / 771 / 502 / 75`).

### 7.4 Final Master Benchmark (`--chalcolithic-master-benchmark --tier=1,2a,3`)
- **Tier 1 (`1024×512`, `80p`, 28 turns):** `ChalcolithicFullABCD` `turnP50Ms = 790.14` (`-17.28%` vs baseline `955.19`), `turnTotalMs = 26,092.9` (`-5.21%` vs `27,527.0`), `sliceDvsCTotal = -1.05%`, `161/161` camps, `227,298` pop, **`sequentialVsDesktop4 = BIT_EXACT`**, `saveExact = True` (**`gateFull = PASS`**).
- **Tier 2A (`500 → 3,000` camps, `PhaseExecution(4, 64)`):** `ms500 (Base/C/D) = 1,461.7 / 1,724.6 / 1,911.4 ms`, `ms3000 (Base/C/D) = 9,140.3 / 11,003.5 / 11,681.7 ms`, `msPerCamp = 3.823 → 3.894`, **`ratio = 1.019×`** (`<= 1.25×` **PASS**).
  - `Resolve/Immigration/Evaluate` (3,000 camps, scalar): **`4,685.79 ms excl` / `4,732.76 ms incl`** (down from `17,950.33 / 18,199.87 ms` — **`3.83×–3.85×` faster**; `Resolve/Immigration/Evaluate/Housing.FixedAt` evicted from top 15).
- **Tier 3 RL (`500` camps, `100` agents, `SchemaVersion = 32`):** `medianMs = 1.609` (`< 2.0 ms` **PASS**), `p95Ms = 2.088`, `maxMs = 15.605`, **`parity = 23,082 / 23,082` (`100%` PASS)**, `valKnownViolations = 0`.

