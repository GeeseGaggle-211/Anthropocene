# Hunter scouting, prospecting, and expeditions validation (#11)

The implementation stacks directly on PR #64 (`LivestockTraction`, `SharedRelocationFood`,
`SeasonalPasture`, `WeirCapital`, `KilnCapital`, observation schema 31) and introduces
observation schema **32**. Experimental profiles (`CivicGovernanceOpeningConfig.json`,
`AnnualLandFoodOpeningConfig.json`) enable optional `Expeditions` settings; general
`OpeningConfig.json` and older saves leave `Expeditions` absent (`null`), preserving
bit-identical PR #64 behavior.

## Controlled acceptance

All `81` fixed headless suites pass (`Tools/Headless`), and the standalone opaque-box
`Tools/ExpeditionE2E/` suite passes `163/163` tests across Tiers 1–4 with bit-identical
`--jobs=1` vs `--jobs=4` parity. The focused `ExpeditionChecks` suite
(`--expeditions-only`) passes `1,349` assertions covering:

- **Compatibility, schema & persistence (WP0):** absent-config bit-identity against PR #64,
  `ExpeditionSettings.Validate()` bounds, save/load round-trip of `MaterialKnowledge`,
  `SurveyMemory`, `Hunter` scout metadata, `Camp.ExpeditionPolicy`, and
  `TurnRecord.ExpeditionReports`, plus Observation Schema 32 owner-only projection and
  rival redaction.
- **Zero-omniscience `InformationNeeds` (WP1):** paired hidden-map tests verifying all five
  categories (`MaterialSearch`, `PastureSearch`, `WaterSearch`, `SettlementSiteSearch`,
  `ContactRouteSearch`) read only owner state and memory, never unseen tiles, deposits,
  herds, or foreign state.
- **Tiered prospecting, Copper-readiness & Pottery endurance (WP2):** active radius-1
  `OrderKind.Prospect` (optional move within `HunterMovement`, mutually exclusive with
  `Hunt`/`Fish`) vs passive radius-0 survey; full `ResourceCatalog.Discoverable` filtering
  with zero pre-tech Copper or `BurialDepth.Deep`/`DeepQuantity` leakage; permanent
  `MaterialKnowledge` and physical-year-decaying, LRU-bounded `SurveyMemory` both copied
  at `Fission.Found`; `Logistics.cs` Pottery carry endurance (`1 + PotteryCarryBonus * PotteryCoverage`)
  bounded by real camp food above `CampProvisionReserveTurns`, with `Supply.CommittedCapacity`
  preserving loaded jar legality across shrinking `SmoothCalendar` turn durations.
- **Analytical `Perform Expedition` & 3-step contention barrier (WP3):** strict local
  `d <= 1` dominance over distant `d >= 2` extraction; fog-safe `TerrainAnalysis`
  ruggedness-weighted known-tile routing (land + `Watercraft` Shallows); local radius-1
  priority followed by proportional multi-camp finite-stock debit with `DepositBody`
  opening snapshots and ascending-sum ID-swap invariance; typed post-meal /
  post-`ProtectedClothing` food escrow and post-harvest `VerifyFoodMargin` refunds;
  `20 yr` vs `2 x 10 yr` duration subdivision; sweepable `ExpeditionHazardRatePerYear`
  mortality wiring (`PhysicalDemography.AdditionalMortality`, default `0.0`); and scalar
  vs 4-worker determinism.
- **Native AI scouting & controlled scarcity witness (WP4):** bounded `<= 1` scout per
  camp steering strictly on `Tiles U RememberedTiles` static geography clues and returning
  to `Reintegrate`; automatic `Perform Expedition` valuation; and the controlled scarcity
  witness where a village with zero local Stone/Clay dispatches a native scout, discovers
  a distant deposit, returns, runs a paid `Perform Expedition`, and manufactures tools/pots
  with zero technology, workforce, or stock grants.
- **Presentation & inspection surfaces (WP5):** `HoverDetails` (`TileDetails.Describe` /
  `DescribeRemembered`) formatting for permanent `DISCOVERED MATERIALS` (rendering
  unsurveyed local-gather records as `known, unsurveyed` while surveyed records show dated
  bands and survey age) and dated `SURVEY` snapshots with owner-only redaction, plus
  `ExpeditionPolicy` inspector/order validation. (The UI-only sentinel formatting fix in
  `HoverDetails.cs` and `OpeningVillageInspector.cs` does not alter simulation or Sweep
  experiment logic.)
- **M6 E2E & Tier 5 white-box adversarial hardening:** The standalone opaque-box
  `Tools/ExpeditionE2E/` suite passes `163/163` tests across Tiers 1–4 with bit-identical
  `--jobs=1` vs `--jobs=4` parity and zero `CS0122` two-assembly compliance violations,
  alongside `10` appended Tier 5 white-box regression suites (`+136` assertions in
  `ExpeditionChecks.cs`). M6 hardening applied `6` surgical post-native-run edge-case and
  validation fixes: (1) explicit `OrderKind.Economy { Expedition = null }` clears stale
  `Camp.ExpeditionPolicy` (`ExpeditionEconomy.cs`, `DemandControl.cs`); (2)
  `Logistics.Supply.MaxCapacity`/`CommittedCapacity` gate the Pottery carry bonus on
  `NeolithicTech.Pottery` (`Logistics.cs`); (3) sub-`1e-12` per-camp contention remainders
  are zeroed before debiting `MaterialSourceState` (`ExpeditionEconomy.cs`); and (4–6)
  `ExpeditionEconomy.Validate` rejects duplicate `(Society, Source, Tile)` entries in
  `MaterialKnowledge`, enforces `MaxSurveyEntriesPerSociety`, and validates
  `TurnRecord.ExpeditionReports`. The six matched 80-founder 2,000-year native runs in
  `HunterExpeditions80-20261203.{json,csv}` executed on the frozen M5 binary
  `dbc49ede5891aa465e6396c65b1842391498df51bf1ffd9a3005f33b801cf383` prior to these six
  edge-case/validation fixes; disabled-config PR #64 parity (`Expeditions == null`, full
  85-suite Headless run plus 20-seed benchmark `survivors=80/80 starvationDeaths=24217
  netGrowth=30353 illegalOrders=0 techs=0,17,48,15`) remains exact after all M6 fixes.

The synthetic [scale and conservation probe](Experiments/HunterExpeditionsScale-20261203.json)
exercises `80`, `320`, and `1,280` camps at `20`- and `100`-year horizons in both `target`
and `automatic` modes (`12` cases). Every case completes `100%` of planned expeditions
(`80` / `320` / `1,280`), verifies finite-stock debit, delivery, and transit-loss
conservation within `1e-4`, confirms zero pre-tech Copper or `BurialDepth.Deep` leakage,
and passes `lruCapCheck` (`320` tiles pushed into one Society -> capped at `256` -> `0`
after advancing `101` physical years).

## Native evidence

Seeds `11`, `47`, and `1729` run from the identical pinned 80-founder Standard `1024 x 512`
Continents native checkpoints with the full PR #64 stack enabled (`--kilns=1 --weirs=1
--shared-food=1 --pastures=1 --livestock=1 --revision=revised`) for at least `2,000`
physical years (`172` turns / `2,003.72` years on seeds `11` and `47`; `174` turns /
`2,004.32` years on seed `1729`). Control runs set `--expeditions=0`; treatment runs set
`--expeditions=1`. All six runs execute with the frozen Release binary
`dbc49ede5891aa465e6396c65b1842391498df51bf1ffd9a3005f33b801cf383`, with zero resource,
workforce, or technology grants.

The paired [summary JSON](Experiments/HunterExpeditions80-20261203.json) and
[CSV](Experiments/HunterExpeditions80-20261203.csv) retain full manifests, matched
`checkpointSha256` hashes, continuation/purity verification flags, demographic aggregates,
and expedition telemetry:

- **Exact disabled parity (`disabledMatchesPublishedPr64 = true`):** All three control
  runs (`control-11`, `control-47`, `control-1729`) reproduce every final population,
  surviving founder count, and cumulative total of published PR #64
  ([LivestockTraction80-20261130.json](Experiments/LivestockTraction80-20261130.json))
  with zero differences.
- **Zero rejections & full invariants:** Across all six runs, `80/80` founders survive,
  `rejectedOrders = 0`, `saveContinuation = true`, `workerContinuation = true`, and
  `censusPure = true`.
- **Matched checkpoint hashes:**
  - Seed `11`: `80bee1df4fe5f5798de8a17eaeb040042830742c5998d4befd9df1917f4a761a`
  - Seed `47`: `6b0f77370a4bed6b7f5fa91ff75373e6bf6f74963ed432177acaa17b10c0055c`
  - Seed `1729`: `3c814f887e3b73a8db3a507a1207238f04d15b58029819851521c7163210ff64`

| Seed | Arm | Final pop | Villages | Starv / 100k PY | Scouts | Prospects | Distant disc. | Exp. done | Delivered (S / C / W) | Transit loss | Net food paid |
| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 11 | control | 405,821 | 91 | 0.1613 | 0 | 0 | 0 | 0 | 0.0 (0.0 / 0.0 / 0.0) | 0.0 | 0.0 |
| 11 | expeditions | 494,995 | 115 | 0.4477 | 382 | 527 | 4,016 | 1,102 | 222,195.0 (136,864.9 / 85,330.1 / 0.0) | 47,117.7 | 162,305.8 |
| 47 | control | 481,690 | 107 | 0.1729 | 0 | 0 | 0 | 0 | 0.0 (0.0 / 0.0 / 0.0) | 0.0 | 0.0 |
| 47 | expeditions | 536,234 | 110 | 0.1745 | 483 | 607 | 3,488 | 1,557 | 337,216.5 (266,822.8 / 70,393.7 / 0.0) | 40,651.6 | 145,299.4 |
| 1729 | control | 677,503 | 119 | 0.3206 | 0 | 0 | 0 | 0 | 0.0 (0.0 / 0.0 / 0.0) | 0.0 | 0.0 |
| 1729 | expeditions | 678,383 | 113 | 0.2041 | 590 | 632 | 4,176 | 1,419 | 243,546.6 (192,608.1 / 50,938.5 / 0.0) | 21,373.8 | 79,936.1 |

Across the three matched treatment runs:

- **Organic adoption:** Native AI dispatches `1,455` bounded scouts (`382` / `483` / `590`),
  executes `1,766` active `OrderKind.Prospect` actions (`527` / `607` / `632`), surveys
  `19,488` tiles (`5,957` / `6,220` / `7,311`), records `14,541` material discoveries
  (`11,680` distant), and plans `4,154` distant expeditions (`4,078` completed, `4`
  contested, `0` exhausted, `76` cancelled) totaling `1,143,791.1` crew-years. Expeditions
  deliver `802,958.1` raw material units (`596,295.8` Stone, `206,662.2` Clay, `0.0` Wood),
  incurring `109,143.1` units of transit loss and paying `387,541.3` net food (`390,202.0`
  escrowed minus `2,660.7` refunded).
- **Demographic outcomes and tradeoffs:** Pooled final population rises `+9.24%`
  (`1,565,014` -> `1,709,612`; `+21.97%` on seed `11`, `+11.32%` on seed `47`, `+0.13%`
  on seed `1729`), villages rise `317` -> `338`, fissions `272` -> `295`, migrants
  `225,611` -> `283,442`, and cumulative person-years `2.175B` -> `2.326B`
  (`2,175,315,454` -> `2,325,960,681`). Pooled starvation deaths rise from `5,041.0` to
  `6,216.0` (`0.2317` -> `0.2672` per `100,000` person-years), driven by seed `11`
  (`0.1613` -> `0.4477` alongside `+21.97%` higher population and `80,558` vs `30,891`
  migrants), while seed `47` is nearly unchanged (`0.1729` -> `0.1745`) and seed `1729`
  improves (`0.3206` -> `0.2041`). Scouting and distant extraction alleviate local material
  bottlenecks and accelerate settlement growth, but faster-growing denser settlements can
  also encounter sharper local food shocks; this is reported plainly without claiming
  uniformly lower starvation.
- **Material mix and bounded memory:** Zero distant Wood (`0.0`) is hauled because settled
  villages in these Continents starts already have accessible local radius-1 Wood; distant
  expeditions organically target Stone (`74.3%`) and Clay (`25.7%`). Endpoint `SurveyMemory`
  stays well below `MaxSurveyEntriesPerSociety = 256` (`maxSurveyMemoryPerSocietyEnd = 25` /
  `54` / `29` across seeds `11` / `47` / `1729`; `174` / `237` / `231` total entries).

## Cost and limitations

### Component scaling (`80` / `320` / `1,280` camps)

The [Mode A scaling probe](Experiments/HunterExpeditionsScale-20261203.json) measures
`InformationNeeds`, `ResolveProspecting + PruneSurveyMemory`, `PreparePlans + Open`, and
`Resolve` across `80` (`1,280` tiles), `320` (`5,120` tiles), and `1,280` (`20,480` tiles)
active camps at `20`- and `100`-year horizons (full 12-row breakdown in
[HunterExpeditions.md](HunterExpeditions.md#active-state-scaling-and-memory-bounds)):

- **Linear active-state scaling:** At `20 yr` in `automatic` mode, total component wall
  time is `72.7 ms` (`80` camps), `123.3 ms` (`320` camps), and `608.6 ms` (`1,280` camps),
  allocating `2.43` / `10.12` / `40.29 MiB` with `1.73` / `5.29` / `19.39 MiB` managed heap.
- **`O(1)` duration invariance:** Total allocations between `20 yr` and `100 yr` turns are
  bit-identical in `automatic` mode (`2.43` / `10.12` / `40.29 MiB`) and within `<= 0.09%`
  (exact 320-camp spread `0.0835%`) in `target` mode (`5.90` / `24.10–24.12` / `96.41 MiB`);
  no yearly loop exists.

### Mature native whole-turn timing & `PhaseProfile`

The [Mode B timing probe](Experiments/HunterExpeditionsTiming-20261203.json) reloads the
mature seed-`47` 2,000-year boundary (`seed-47-full-final.anthro`, turn `174`; post-step
disabled repeat counts from `HunterExpeditionsTiming-20261203.json`: `166` camps, `11`
hunters, `5` active scouts, `8,561` `MaterialKnowledge` entries, `237` `SurveyMemory`
entries) for `4` uninstrumented repeats per arm (`repeat 0` warmup, `repeats 1..3` warmed)
plus `1` dedicated scalar `PhaseProfile` pass per arm:

| Arm | Warmed median total (s) | Prepare (s) | Resolve (s) | Warmed median alloc (MB) | Active exp. done | Delivered | Rejected |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Disabled (`Expeditions = null`) | 2.8863 | 0.9765 | 1.9290 | 820.72 | 0 | 0.00 | 0 |
| Enabled (`Expeditions = default`) | 2.9536 | 1.0275 | 1.9260 | 842.57 | 12 | 2,413.13 | 0 |

In the dedicated scalar `PhaseProfile` pass (`enabled`), explicit Issue #11 scopes sum to
`27.95 ms` (`< 1%` of `3,143.12 ms` combined `Prepare` `920.01 ms` + `Resolve` `2,223.11 ms`):

- `Decide/Observation/Settlements/InformationNeeds`: `11.80 ms` (`166` calls)
- `Prepare/Intents/Intent/Allocator/InformationNeeds`: `4.79 ms` (`166` calls)
- `Prepare/Expedition.Prepare`: `0.10 ms` (`1` call)
- `Resolve/Expedition.Open`: `0.10 ms` (`1` call)
- `Resolve/Economy/Expedition.Resolve`: `1.92 ms` (`1` call)
- `Resolve/Prospecting`: `9.25 ms` (`1` call)

Across the full 2,000-year runs (`HunterExpeditions80-20261203.csv`), wall times are
`459.2 -> 604.5 s` (seed `11`, where population grows `+21.97%` and villages `+26.4%`),
`623.3 -> 608.8 s` (seed `47`), and `673.5 -> 703.0 s` (seed `1729`), with peak working
set rising `+0.02` to `+0.16 GiB` (`2.64 -> 2.80`, `2.52 -> 2.54`, `2.72 -> 2.74 GiB`).
In Mode B, `managedHeapBytes` increases from `862.19 MB` (disabled) to `1,563.46 MB`
(enabled) because ruggedness routing lazily populates the per-world `TerrainAnalysis` cache
on the `524,288`-tile `1024 x 512` map when enabled on a freshly loaded save. Wall-time
differences between single mature samples remain subject to host noise.

### Limitations

- `ExpeditionHazardRatePerYear` defaults to `0.0`: the hook into
  `PhysicalDemography.AdditionalMortality` is wired and unit-tested, but nonzero hazard
  calibration is deferred until sweep tuning.
- `PastureEconomy`'s live-vision rule is intentionally unchanged in Issue #11 to isolate
  regressions.
- Pack animals are deferred to Issue #13 regional logistics; Copper extraction awaits
  Issue #10 (`CopperWorking` discovery filtering is already active and verified).
- Unity inspector and presentation C# files (`OpeningVillageInspector.cs`, `OpeningGame.cs`,
  `OpeningPlanning.cs`, `OpeningDetails.cs`) were updated, but this environment has no
  Unity Editor, so Unity compilation and visual layout inspection remain to be verified
  in Unity.

## Reproduction

```bash
# 1. Build and run Headless focused + full fixed suites
dotnet build Tools/Headless/Anthropocene.Headless.csproj -c Release --no-incremental --nologo
dotnet run --project Tools/Headless/Anthropocene.Headless.csproj -c Release --no-build -- --expeditions-only
dotnet run --project Tools/Headless/Anthropocene.Headless.csproj -c Release --no-build

# 2. Build Sweep harness and run Mode A scaling + LRU probe
dotnet build Tools/CivicGovernanceSweep/Anthropocene.CivicGovernanceSweep.csproj -c Release --no-incremental --nologo
dotnet run --project Tools/CivicGovernanceSweep/Anthropocene.CivicGovernanceSweep.csproj -c Release --no-build -- \
  --expedition-audit --output=Docs/Experiments/HunterExpeditionsScale-20261203.json

# 3. Matched 80-founder 2,000-year native runs (per seed: 11, 47, 1729; arm: --expeditions=0 or 1)
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll \
  --subsistence-playthrough --baseline=TestResults/HunterExpeditions/checkpoints \
  --output=TestResults/HunterExpeditions/expeditions-47 --seeds=47 --arms=full --years=2000 \
  --revision=revised --fresh-tribes=80 --kilns=1 --weirs=1 --shared-food=1 --pastures=1 \
  --livestock=1 --expeditions=1

# 4. Mode B mature whole-turn timing + PhaseProfile probe
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll \
  --expedition-audit --input=TestResults/HunterExpeditions/expeditions-47/seed-47-full-final.anthro \
  --output=Docs/Experiments/HunterExpeditionsTiming-20261203.json

# 5. Reduce paired runs and verify PR #64 disabled parity + contract index
python3 Tools/CivicGovernanceSweep/SummarizeExpeditions.py \
  TestResults/HunterExpeditions Docs/Experiments/HunterExpeditions80-20261203 \
  --pr64-reference Docs/Experiments/LivestockTraction80-20261130.json
python3 Tools/Docs/Check-CurrentContract.py

# 6. Build and run standalone opaque-box ExpeditionE2E suite (Tiers 1-4, determinism check)
dotnet build Tools/ExpeditionE2E/Anthropocene.ExpeditionE2E.csproj -c Release --no-incremental --nologo
dotnet run --project Tools/ExpeditionE2E/Anthropocene.ExpeditionE2E.csproj -c Release --no-build -- --tier=all --jobs=1
dotnet run --project Tools/ExpeditionE2E/Anthropocene.ExpeditionE2E.csproj -c Release --no-build -- --tier=all --jobs=4
```
