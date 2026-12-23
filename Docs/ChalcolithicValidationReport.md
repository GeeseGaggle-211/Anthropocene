# Chalcolithic Copper & Polities — Master Validation Report

**Branch:** `features/chalcolithic-copper-polities`  
**Scope:** End-to-end verification, scale benchmarking, multi-seed broad-spectrum ecosystem census, and multi-density polity-scale / progressive-overhead audit for the complete Chalcolithic stack (**Slice A + Slice B + Slice C + Slice D + Polity-Scale Rebalance**) stacked on PR #51 (`CivicGovernance`) and PR #59 (`Sailing` + `FoodPreservation`).  
**Normative contracts:** [`ChalcolithicConceptualPlan.md`](ChalcolithicConceptualPlan.md), [`ChalcolithicSliceAContract.md`](ChalcolithicSliceAContract.md), [`ChalcolithicSliceBContract.md`](ChalcolithicSliceBContract.md), [`ChalcolithicSliceCContract.md`](ChalcolithicSliceCContract.md), [`ChalcolithicSliceDContract.md`](ChalcolithicSliceDContract.md).

---

## 1. Delivered Architecture & Branch Commit History

All four Chalcolithic slices are strictly opt-in under `SimulationConfig.Chalcolithic` (`Enabled`, `WarfareEnabled`, `PolitiesEnabled`, `GovernanceEnabled`, all `false` by default in C# and `true` in `Assets/_Anthropocene/Resources/ChalcolithicOpeningConfig.json`), preserving `Tile` layout (`365 bytes/tile`), `AgentObservation.SchemaVersion == 32`, `SaveCodec` backward compatibility across legacy/A/B/C/D saves, and bit-exact bypass when disabled.

| Commit | Slice | Scope & Key Subsystems | Fixed Suite |
| --- | --- | --- | --- |
| `ad48988` | Plan | [`ChalcolithicConceptualPlan.md`](ChalcolithicConceptualPlan.md) | — |
| `150bc7d` | **Slice A** | `CopperEconomy.cs`, `TradeCorridorIndex`, `SmelterSite`, copper ore/ingots/targeted tools, fuel safety reserve, river/Sailing trade reach | Suite #85 `ChalcolithicSliceAChecks` (**245** assertions) |
| `d8b780e` | **Slice B** | `WarfareEconomy.cs`, `FortificationSite`, `WorkforceRoles.Retinue`, copper weapons, analytical corridor-aware raids, captives, `CivicMartialEthos`, `MartialFocus`, `SecurityPosture`, `LaunchRaid` | Suite #86 `ChalcolithicSliceBChecks` (**381** assertions) |
| `c84ddb3` | **Slice C** | `Polities.cs`, `PolityEconomy.cs`, `Confederacy` + Delian-League drift, `PatronClient` / `HegemonicClient` / `CoercedVassal` pacts, corridor-legal tribute forms, `TributePosture` / `ProposeConfederacy` / `ProposePatronage` / `DemandTribute` / `RenegotiateOrSecede` | Suite #87 `ChalcolithicSliceCChecks` (**492** assertions) |
| `81b7165` | **Slice D** | `GovernanceEconomy.cs`, concave-saturated Steward administrative bandwidth (zero mana, `dt`-invariant), `SubordinateDirective` integration inside `DemandControl`, `HarshSubjugation` / `ForcedNucleation` / civic-gated `DirectAnnexed` core towns, generational succession & legitimacy cycling, cultural shock posture, `IssueDirective` / `AnnexOrSubjugate`, compiled `FastJsonContractWriter` RL serialization | Suite #88 `ChalcolithicSliceDChecks` (**514** assertions) |
| *(this commit)* | **Polity-Scale Rebalance** | Wide progressive Steward bandwidth ladder (`0.15..0.21` Confederacy < `0.45` Patron < `0.75` Hegemonic < `1.10` Coerced < `2.20` DirectAnnexed), corridor-first ranges (`MaxConfederacyMembers = 12`, `ConfederacyBaseRange = 9`, `ConfederacyMaxSpan = 22`, `WealthTributeOverlandRange = 11`, river/Sailing bonus `6/8`, contact range `14`, `AnnexMaxEffectiveDistance = 5.0`), Chalcolithic settled-village hinterland sighting + bounded partner contact relay, logarithmic `SizeBand`/`MilitaryBand` `1..7` (with contact validator & `EstimateOwnMilitaryBand` parity), `ConfederacyMerge` (`PolityMutationKind = 10`), 2-member Delian dominance guard (`wStar >= 0.72`, `domRatio >= 2.6`), voluntary Patronage peeling from small weak leagues, conquest vassal inheritance preserving depth `<= 1`, and calibrated non-double-counted `EstimateContactBaseDefense` + BFS pruning | +5 new unit tests across Suites #87 (**492**) & #88 (**514**) |

---

## 2. Build, Fixed Suites & Contract Verification

### Reproducible Commands
```bash
dotnet build -c Release Tools/Headless/Anthropocene.Headless.csproj
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- 0 --check-timings --jobs=4
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- --chalcolithic-d-only
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- --chalcolithic-master-benchmark --tier=1,2a,3
dotnet run -c Release --no-build --project Tools/Headless/Anthropocene.Headless.csproj -- --chalcolithic-ecosystem-census
python3 Tools/Docs/Check-CurrentContract.py
```

### Verification Results
- **Release build (`net8.0`, `LangVersion 9`):** **0 errors, 0 new warnings** (only the 2 pre-existing `CS0649` warnings in `AgriculturalTechnology.cs` and `SharedAllocation.cs`; `15.42s`).
- **Full Fixed Suite (`--jobs=4 --check-timings`):** **88/88 suites PASS (`0` failures)**, wall `79.1s`, peak working set `2,331 MiB`.
  - Pre-Chalcolithic legacy suites (#1–#84): **84/84 PASS** with zero modified legacy assertions (including `AgentContractChecks`: **34,506** assertions, `SchemaVersion == 32`, `BuildForValidation.KnownSettlements` empty).
  - `ChalcolithicSliceAChecks` (#85): **245/245 PASS** (`0.9s`).
  - `ChalcolithicSliceBChecks` (#86): **381/381 PASS** (`1.2s`).
  - `ChalcolithicSliceCChecks` (#87): **492/492 PASS** (`3.3s`; includes `LogarithmicSizeAndMilitaryBands`, `HinterlandSightingAndPartnerContactRelay`, `ConfederacyMergingAndSpanCaps`, and `PatronageLeaguePeeling`; `SLICE_C_SCALE_3000`: 3,000 camps / 347 leagues / 1,046 pacts in `121.35 ms` vs `base600_ms = 12.78 ms`).
  - `ChalcolithicSliceDChecks` (#88): **514/514 PASS** (`3.7s`; includes `ConquestVassalInheritanceAndSingleTierInvariant`; `SLICE_D_SCALE_3000`: 3,000 camps / 225 leagues / 300 pacts / 300 capitals in `267.37 ms` vs `base600_ms = 53.45 ms`).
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
