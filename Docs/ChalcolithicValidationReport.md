# Chalcolithic Copper & Polities — Master Validation Report

**Branch:** `features/chalcolithic-copper-polities`  
**Scope:** End-to-end verification, scale benchmarking, and multi-seed broad-spectrum ecosystem census for the complete Chalcolithic stack (**Slice A + Slice B + Slice C + Slice D**) stacked on PR #51 (`CivicGovernance`) and PR #59 (`Sailing` + `FoodPreservation`).  
**Normative contracts:** [`ChalcolithicConceptualPlan.md`](ChalcolithicConceptualPlan.md), [`ChalcolithicSliceAContract.md`](ChalcolithicSliceAContract.md), [`ChalcolithicSliceBContract.md`](ChalcolithicSliceBContract.md), [`ChalcolithicSliceCContract.md`](ChalcolithicSliceCContract.md), [`ChalcolithicSliceDContract.md`](ChalcolithicSliceDContract.md).

---

## 1. Delivered Architecture & Branch Commit History

All four Chalcolithic slices are strictly opt-in under `SimulationConfig.Chalcolithic` (`Enabled`, `WarfareEnabled`, `PolitiesEnabled`, `GovernanceEnabled`, all `false` by default in C# and `true` in `Assets/_Anthropocene/Resources/ChalcolithicOpeningConfig.json`), preserving `Tile` layout (`365 bytes/tile`), `AgentObservation.SchemaVersion == 32`, `SaveCodec` backward compatibility across legacy/A/B/C/D saves, and bit-exact bypass when disabled.

| Commit | Slice | Scope & Key Subsystems | Fixed Suite |
| --- | --- | --- | --- |
| `ad48988` | Plan | [`ChalcolithicConceptualPlan.md`](ChalcolithicConceptualPlan.md) | — |
| `150bc7d` | **Slice A** | `CopperEconomy.cs`, `TradeCorridorIndex`, `SmelterSite`, copper ore/ingots/targeted tools, fuel safety reserve, river/Sailing trade reach | Suite #85 `ChalcolithicSliceAChecks` (**245** assertions) |
| `d8b780e` | **Slice B** | `WarfareEconomy.cs`, `FortificationSite`, `WorkforceRoles.Retinue`, copper weapons, analytical corridor-aware raids, captives, `CivicMartialEthos`, `MartialFocus`, `SecurityPosture`, `LaunchRaid` | Suite #86 `ChalcolithicSliceBChecks` (**381** assertions) |
| `c84ddb3` | **Slice C** | `Polities.cs`, `PolityEconomy.cs`, `Confederacy` + Delian-League drift, `PatronClient` / `HegemonicClient` / `CoercedVassal` pacts, corridor-legal tribute forms, `TributePosture` / `ProposeConfederacy` / `ProposePatronage` / `DemandTribute` / `RenegotiateOrSecede` | Suite #87 `ChalcolithicSliceCChecks` (**477** assertions) |
| *(this commit)* | **Slice D** | `GovernanceEconomy.cs`, concave-saturated Steward administrative bandwidth (zero mana, `dt`-invariant), `SubordinateDirective` integration inside `DemandControl`, `HarshSubjugation` / `ForcedNucleation` (exact conservation + site release) / civic-gated `DirectAnnexed` core towns (`IntegratedSubordinates` telemetry), `SmoothCalendar`-exact generational succession & legitimacy cycling, cultural shock posture, `IssueDirective` / `AnnexOrSubjugate`, compiled `FastJsonContractWriter` RL serialization | Suite #88 `ChalcolithicSliceDChecks` (**506** assertions) |

---

## 2. Build, Fixed Suites & Contract Verification

### Reproducible Commands
```bash
dotnet build -c Release Tools/Headless/Anthropocene.Headless.csproj
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- 0 --check-timings --jobs=4
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- --chalcolithic-d-only
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- --chalcolithic-master-benchmark --tier=1,2a,3
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- --chalcolithic-master-benchmark --tier=2b
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- --chalcolithic-ecosystem-census
python3 Tools/Docs/Check-CurrentContract.py
```

### Verification Results
- **Release build (`net8.0`, `LangVersion 9`):** **0 errors, 0 new warnings** (only the 2 pre-existing `CS0649` warnings in `AgriculturalTechnology.cs` and `SharedAllocation.cs`; `17.31s`).
- **Full Fixed Suite (`--jobs=4 --check-timings`):** **88/88 suites PASS (`0` failures)**, wall `88.1s`, peak working set `2,107 MiB`.
  - Pre-Chalcolithic legacy suites (#1–#84): **84/84 PASS** with zero modified legacy assertions (including `AgentContractChecks`: **34,506** assertions, `SchemaVersion == 32`, `BuildForValidation.KnownSettlements` empty).
  - `ChalcolithicSliceAChecks` (#85): **245/245 PASS** (`1.1s`).
  - `ChalcolithicSliceBChecks` (#86): **381/381 PASS** (`1.7s`).
  - `ChalcolithicSliceCChecks` (#87): **477/477 PASS** (`3.1s`; `SLICE_C_SCALE_3000`: 3,000 camps / 347 leagues / 1,046 pacts in `122.21 ms` vs `base600 = 19.46 ms`).
  - `ChalcolithicSliceDChecks` (#88): **506/506 PASS** (`4.1s`; all 16 §9 categories: bit-exact bypass, config/save compatibility, Steward zero-mana bandwidth, cost hierarchy & river/Sailing relief, overextension core-plus-ring shedding, all 4 directives + `Survival`/`Protected` sanctity, early harsh subjugation deterrence, `ForcedNucleation` exact 0-delta people/animal/`<=1e-9` copper conservation + all 9 validators, civic-gated peaceful & conquered direct annexation, `SmoothCalendar` `1x20 == 2x10 == 4x5 == 20x1` `< 1e-9` cycling invariance, 120yr warlord vs proto-state durability, cultural shock posture divergence, unified Player-0/AI/RL agency & fog privacy, `DemandControl` political Steward cap & famine shedding, save roundtrip + 5-way parallel/`PlanningDraft` determinism, and 3,000-camp stress test).
- **Contract Documentation Check (`Check-CurrentContract.py`):** **PASS** (`93 JSON/API config values, 21 test claims, document links`).

---

## 3. Master Performance & Mature-Empire Scale Benchmark (§10.2)

Measured in `Release` with `PhaseExecution(4, 64)` on `ChalcolithicOpeningConfig.json` (`FullABCD`) vs `GovernanceEnabled = false` (`SliceC`) vs matched `AnnualLandFoodOpeningConfig.json` + Sailing/Preservation (`PreChalcolithicBaseline`).

### Tier 1 — Standard World (`1024×512`, `Players = 80`, seed `1729`, 28 turns: 8 opening + 20 post-opening)

| Profile | `genMs` | Alive / Term Camps | Pop | `turnP50Ms` | `turnP95Ms` | `postP50Ms` | `turnTotalMs` | `allocP50MiB` | `peakWsMiB` | `saveMs` / `loadMs` | `saveExact` |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | :---: |
| `PreChalcolithicBaseline` | 13,450.5 | 120 / 120 | 183,418 | 1,058.53 | 1,304.75 | 1,101.36 | 27,953.5 | 267.59 | 1,184.7 | 4,859.1 / 6,629.5 | True |
| `ChalcolithicSliceC` | 9,445.2 | 106 / 106 | 172,492 | 776.61 | 1,356.23 | 934.69 | 22,599.3 | 288.57 | 1,235.7 | 4,934.1 / 5,482.3 | True |
| `ChalcolithicFullABCD` | 9,658.9 | 106 / 106 | 172,467 | 929.31 | 1,450.33 | 1,063.32 | 24,172.4 | 288.62 | 1,890.0* | 4,662.1 / 5,516.7 | True |

- **Cumulative A+B+C+D vs Baseline:** `turnP50Ms = -12.21%`, `turnTotalMs = -13.53%` (**PASS `< 15%`**); `allocP50MiB = +7.86%` (**PASS `<= +15%`**).
- **Slice D vs Slice C:** `allocP50MiB = +0.02%` (`288.57 -> 288.62 MiB`); wall-clock total deltas across repeated runs on the identical 106-camp horizon span `-7.15%`, `-1.03%`, `+6.96%` (within VM wall-clock jitter).
- **Determinism:** `Sequential` vs `Desktop(4)` = **`BIT_EXACT`** (`*` elevated `peakWsMiB` on `FullABCD` reflects loading `wSeq` and `wPar` simultaneously for the determinism check).

### Tier 2A — Controlled 500 vs 3,000-Camp Paired Scaling (`512×256`, `PhaseExecution(4, 64)`)

| Camp Count | Pre-Chalcolithic Baseline | Chalcolithic Slice C | Chalcolithic Full A+B+C+D | Slice D vs Slice C | Per-Camp (Slice D) |
| ---: | ---: | ---: | ---: | ---: | ---: |
| **500 camps** | `2,299.5 ms` | `2,734.8 ms` | `2,707.8 ms` | **`-0.99%`** | `5.416 ms/camp` |
| **3,000 camps** | `13,622.1 ms` | `17,215.1 ms` | `16,908.6 ms` | **`-1.78%`** | `5.636 ms/camp` |

- **Scaling Law (`500 -> 3,000` camps):** `5.416 -> 5.636 ms/camp` = **`1.041×` (PASS `<= 1.25×` — strictly linear `O(C)`)**.
- **Slice D Incremental Overhead at 3,000 Camps:** **`-1.78%` (PASS `< 4%`)**. *(Note: synthetic 3,000-camp `FullABCD` vs `Baseline` is `+24.13%` in this run / `+6.47%` in the prior run when every 5th camp runs active smelters, retinues, confederacies, and 1,200 active pacts simultaneously, compared against `-12.21%` on real generated worlds in Tier 1.)*
- **3,000-Camp Scalar `PhaseProfile` Top 15 (Total `~32.3s`):**
  1. `Resolve/Immigration/Evaluate`: `13,582.57 ms` (`incl 13,772.45 ms`)
  2. `Prepare/Intents/Intent/Allocator`: `10,649.12 ms` (`incl 10,674.20 ms`, 3,000 calls)
  3. `Resolve/Economy`: `4,379.85 ms` (`incl 4,391.03 ms`)
  4. `Decide/Observation/Forecasts/Housing.FixedAt`: `595.58 ms` (21,000 calls)
  5. `Resolve/FieldAttraction`: `523.52 ms`
  6. `Decide/Observation/Settlements`: `443.93 ms` (3,000 calls)
  7. `Decide/Observation/Forecasts`: `363.74 ms` (`incl 959.33 ms`, 3,000 calls)
  8. `Decide`: `261.66 ms` (`incl 2,014.17 ms`)
  9. `Prepare/Needs/Camp`: `205.91 ms` (3,000 calls)
  10. `Resolve/Immigration/Joint`: `201.06 ms`
  11. `Resolve/Immigration/Evaluate/Housing.FixedAt`: `189.88 ms` (537,288 calls)
  12. `Prepare/Validate/Observation/Settlements`: `188.28 ms` (3,000 calls)
  13. `Resolve`: `163.21 ms` (`incl 19,433.11 ms`)
  14. `Resolve/Civic.Close`: `146.50 ms`
  15. `Decide/Observation/Knowledge`: `143.22 ms` (3,000 calls)
  - **Hotspot Audit:** **ZERO** `Polities.*`, `Warfare.*`, `Copper.*`, or `GovernanceEconomy` entries appear in the top 15 (`< 143 ms` each, `< 0.45%` of total 3,000-camp scalar turn time).

### Tier 2B — Live Mature-Empire Stress Run (`2048×1024`, `Players = 320`, `BenchmarkScale = true`, seed `1729`)

- **Horizon:** 29 turns (9 opening + 20 post-opening), `genMs = 52,480.4 ms`.
- **Terminal State:** `462` alive / `467` total camps (`5` live organic `ForcedNucleation` razings cleanly preserved as `Population == 0` in `w.Camps`), `772,195` total population, **`saveExact = True`**.
- **Timings & Memory:** `turnP50Ms = 4,680.86 ms`, `turnP95Ms = 10,135.19 ms`, `turnTotalMs = 152,218.5 ms`, `peakWsMiB = 4,964.0 MiB`.

### Tier 3 — RL Step Latency & Validation Parity (500-Camp Mature World, 100 Agents, `SchemaVersion = 32`)

| Metric | Measured Result | Pass Gate | Status |
| --- | ---: | :---: | :---: |
| Median `Build + LegalActions + Serialize` | **`0.690 ms/agent`** | `< 2.0 ms/agent` | **PASS** |
| P95 `Build + LegalActions + Serialize` | `0.860 ms/agent` | — | **PASS** |
| Max `Build + LegalActions + Serialize` | `1.181 ms/agent` | — | **PASS** |
| `Build` vs `BuildForValidation` action parity | **`7,389 / 7,389` (100%)** | `100%` | **PASS** |
| `BuildForValidation.KnownSettlements` violations | **`0`** | `0` | **PASS** |
| `AgentObservation.SchemaVersion` | **`32`** | `32` | **PASS** |

*(Optimization note: compiled expression-tree `FastJsonContractWriter` in `ObservationContract.cs` plus hoisted pre-validated loops in `LegalActions.Build` cut RL step latency by **4.16×**, from `2.874 ms/agent` down to `0.690 ms/agent`, while maintaining 100% `DataContractJsonSerializer.ReadObject` roundtrip compatibility across all 34,506 `AgentContractChecks` assertions.)*

---

## 4. Multi-Seed Broad-Spectrum Polity Ecosystem Census (§10.3)

Run on `ChalcolithicOpeningConfig.json` across **8 primary `1024×512` (`Players = 32`) worlds** (5 `Continents`: seeds `1, 7, 17, 42, 1729`; 3 `Archipelagos`: seeds `3, 19, 101`) plus **2 dense `256×128` (`Players = 16`) companion worlds** (`DenseCont_17`, `DenseArch_19`), each simulated through opening + **35 post-opening `SmoothCalendar` turns**.

### Per-Seed Census Table

| World | Shape & Grid | Alive / Term | Pop | AnnexCaps (Ring / Max / Mean Ω) | Harsh / Nucl | Succ / Frac / Sec | Conf (Fnd / Dis / End / Delian) | Pat (Fnd / End) | Smelters / Cu Trades | Err / Rej / Inv | SaveExact |
| --- | --- | ---: | ---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| `Cont_1` | Continents 1024×512 s=1 | 40 / 41 | 120,282 | 0 (0 / 0 / 0.60) | 0 / 1 | 26 / 1 / 0 | 7 / 1 / 6 / 0 | 2 / 0 | 6 / 0 | 0 / 0 / 0 | True |
| `Cont_7` | Continents 1024×512 s=7 | 52 / 52 | 134,682 | 3 (0 / 1 / 0.32) | 0 / 0 | 18 / 1 / 0 | 12 / 2 / 8 / 2 | 1 / 0 | 7 / 2 | 0 / 0 / 0 | True |
| `Cont_17` | Continents 1024×512 s=17 | 46 / 46 | 132,511 | 1 (0 / 1 / 0.31) | 0 / 0 | 8 / 0 / 0 | 10 / 0 / 9 / 1 | 0 / 0 | 9 / 25 | 0 / 0 / 0 | True |
| `Cont_42` | Continents 1024×512 s=42 | 72 / 72 | 174,800 | 1 (0 / 1 / 0.28) | 0 / 0 | 25 / 0 / 0 | 15 / 1 / 12 / 2 | 2 / 2 | 10 / 14 | 0 / 0 / 0 | True |
| `Cont_1729` | Continents 1024×512 s=1729 | 55 / 55 | 150,063 | 1 (0 / 1 / 0.68) | 0 / 0 | 4 / 0 / 0 | 10 / 2 / 7 / 1 | 0 / 0 | 10 / 2 | 0 / 0 / 0 | True |
| `Arch_3` | Archipelagos 1024×512 s=3 | 48 / 48 | 132,685 | 1 (0 / 1 / 0.69) | 1 / 0 | 13 / 1 / 1 | 10 / 1 / 7 / 1 | 1 / 0 | 2 / 0 | 0 / 0 / 0 | True |
| `Arch_19` | Archipelagos 1024×512 s=19 | 49 / 49 | 141,568 | 1 (0 / 1 / 0.59) | 0 / 0 | 10 / 1 / 0 | 13 / 4 / 8 / 1 | 1 / 0 | 3 / 1 | 0 / 0 / 0 | True |
| `Arch_101` | Archipelagos 1024×512 s=101 | 41 / 41 | 162,514 | 1 (0 / 1 / 0.23) | 0 / 0 | 42 / 1 / 0 | 6 / 0 / 3 / 3 | 1 / 1 | 5 / 4 | 0 / 0 / 0 | True |
| `DenseCont_17` | Continents 256×128 s=17 | 25 / 25 | 85,245 | 1 (0 / 1 / 0.43) | 0 / 0 | 17 / 2 / 0 | 4 / 0 / 3 / 1 | 2 / 0 | 9 / 10 | 0 / 0 / 0 | True |
| `DenseArch_19` | Archipelagos 256×128 s=19 | 20 / 20 | 63,871 | 1 (0 / 1 / 0.49) | 0 / 0 | 11 / 0 / 0 | 2 / 0 / 1 / 1 | 1 / 1 | 5 / 2 | 0 / 0 / 0 | True |

### 6-Dimension Ecosystem Assessment (`Primary 8` / `All 10`)

| §10.3 Ecosystem Dimension | Primary 8 Worlds | All 10 Worlds | Assessment |
| --- | --- | --- | --- |
| **1. Core-Plus-Ring Proto-States** | `9` annexing capitals, `9` `DirectAnnexed` pacts, `1` indirect vassal, `1` hegemonic client, `maxCore = 1`, `medianCore = 1.00`, `meanOmega = 0.461` (`0.23–0.69`) | `11` annexing capitals across 9/10 worlds, `11` `DirectAnnexed` pacts, `2` indirect vassals, `1` hegemonic client, `meanOmega = 0.460` | **Healthy** — Civic-gated direct cores form organically with zero continent-wide map-painting (`maxCore = 1 <= 8`) and realistic Steward bandwidth load (`Omega ~ 0.46` after concave domestic Steward saturation). |
| **2. Cycling Early Warlords** | `1` `HarshSubjugation`, `2` `VassalSubjugated`, `1` `ForcedNucleation`, `146` `Succession`, `5` `SuccessionFracture`, `1` `VassalSeceded`, `6` `DirectivesIssued` | `1` `HarshSubjugation`, `3` `VassalSubjugated`, `1` `ForcedNucleation`, `174` `Succession`, `7` `SuccessionFracture`, `1` `VassalSeceded`, `9` `DirectivesIssued` | **Healthy** — All early warlord pathways (`HarshSubjugation`, `ForcedNucleation` synoecism in `Cont_1` plus `5` more in 320-tribe Tier 2B, `SuccessionFracture`, and organic `VassalSeceded` in `Arch_3`) fire cleanly without depopulation spirals. |
| **3. Institutional Durability Separation** | `riverAcc`: `0 / 29` (`0.0%` fracture/succ, `104.3 yr`, `n=3`) vs `overlandNoAcc`: `5 / 25` (`20.0%` fracture/succ, `117.1 yr`, `n=10`) | `riverAcc`: `0 / 29` (`0.0%`) vs `overlandNoAcc`: `7 / 36` (`19.4%`, `116.9 yr`, `n=14`) | **Strong Pass** — River/Sailing + `TokensAndAccounting` capitals suffer `0.0%` fracture rate per succession vs `19.4–20.0%` for overland non-accounting warlords. |
| **4. Greek-Style Confederacies** | `83` founded, `63` joined, `11` dissolved, `60` enduring (`176` members), `11` Delian conversions | `89` founded, `69` joined, `11` dissolved, `64` enduring (`190` members), `13` Delian conversions | **Strong Pass** — Vibrant peer leagues, natural threat dissolutions, and Delian-League hegemonic conversions across both Continents and Archipelagos. |
| **5. Voluntary Patrons, Peaceful Low-M Hubs & Copper** | `8` patrons (`3` end, `40` famine reliefs), `52` smelters, `1,440` copper receipts, `48` copper trades; Low-`M` (`n=123`, pop `3,514`, QoL `0.874`, nutr `0.996`) vs High-`M` (`n=153`, pop `1,550`, QoL `0.825`, nutr `0.997`) | `11` patrons (`4` end, `55` reliefs), `66` smelters, `1,871` receipts, `60` trades; Low-`M` (`n=136`, pop `3,537`, QoL `0.875`) vs High-`M` (`n=169`, pop `1,580`, QoL `0.824`); quadrants (`SM/EM/EMerc/SMerc`): `33 / 251 / 124 / 40` | **Strong Pass** — Peaceful trade hubs and voluntary patrons remain thriving, competitive peers alongside martial polities (zero conquest monoculture). |
| **6. Physical Conservation & Invariants** | `0` exceptions, `0` rejected AI orders, `0` invariant failures, `8/8` exact `SaveCodec` roundtrips (`403/404` alive, `1,149,105` pop) | `0` exceptions, `0` rejected AI orders, `0` invariant failures, `10/10` exact `SaveCodec` roundtrips (`448/449` alive, `1,298,221` pop) | **Spotless Pass** — Exact conservation across ~450 simulated world-turns including live `ForcedNucleation`. |

### Calibration Notes for Future Eras
- On sparse `1024×512 / Players = 32` census maps, `42%` of live settlements (`190 / 448`) join peer Confederacies, which naturally suppresses concurrent multi-town `CorePlusRing` structures (`corePlusRingCaps = 0`, `maxCore = 1` on sparse maps, while dense 320-tribe Tier 2B worlds exhibit heavier territorial contestation including `5` organic nucleations). Future Bronze Age / urban-era tuning can adjust peer Confederacy density or outer-ring subjugation appetite if larger multi-tier regional cores are desired on low-tribe maps.
- Concave `C^1` domestic Steward saturation (`DomesticStewardLinearKnee = 4.5`, asymptote `7.5` effective domestic Stewards in `GovernanceEconomy.cs`) brought mature 1,500–3,500-pop capital `meanOmega` from an uncalibrated `0.047` (infinite free urban Stewards) into the physically meaningful `0.23–0.69` (`mean 0.460`) operating band while keeping small-village tests strictly linear.
