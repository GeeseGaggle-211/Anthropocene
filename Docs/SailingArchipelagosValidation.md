# Sailing balance on Archipelagos — 29 November 2026

This follows the [Continents integration audit](SailingSubsistenceIntegration.md)
on PR59. The user asked whether the small Sailing effect was caused by too few
fishing villages. The follow-up changes the map type to Archipelagos and measures
fishing-village activity as well as the same population and civic outcomes.
It does not tune the economy or grant fishing/Sailing technology.

## Method

Six native AI → Prepare → Resolve playthroughs start with 80 independent
societies and 1,920 people on Standard 1024×512 Archipelagos, seeds 11/47/1729.
Each runs to the first boundary after 2,000 years. Every off/on pair shares
identical turn-one save bytes and one frozen executable; only
`NeolithicSailingEnabled` differs. Growth-aware camp mobility, annual land food,
civic cooperation/feedback and the complete subsistence revision remain enabled
in both arms. No workforce, population, resources or technologies are added,
and no policy override is submitted.

The harness now accepts `--shape=Archipelagos` for fresh native starts, separates
cached starts by shape, and rejects a cached world with the wrong shape or seed.
Manifests and result files record shape. The reducer checks it rather than
assuming Continents. Production simulation code and calibration are unchanged
from `4234a41`; changes here are confined to the audit harness, reducer and docs.

Within each world, the Sailing contrast is paired. Comparing Archipelagos with
the earlier Continents worlds describes geography-dependent behavior across
different generated maps, not identical-site counterfactuals.

Fishing villages are villages with positive Fisher staffing at the endpoint;
the report also verifies positive final-turn catches. Lifetime users count
settlements with actual positive resident catch, even if they later stop fishing.
Agriculture and pastoral groups can overlap with fishing. Population quartiles
count each extant settlement once and exclude detached hunters; world totals
include them. Quartiles interpolate rank `(N−1)×p`.

## Completed results

Archipelagos supplies substantially more fishing villages: **56 in each arm,
versus five in each earlier Continents arm**. Nevertheless, the measured Sailing
effect remains small: **−0.071% population, +0.510% resident fish, +0.781% fish
per Fisher-year**. This supports the premise that Continents underrepresented
fishing villages, but does not show a larger balance effect when more are present.

| Seed | Sailing off population | Sailing on population | Change | Fishing villages off → on |
| --- | ---: | ---: | ---: | ---: |
| 11 | 439,128 | 439,426 | +0.0679% | 26 → 28 |
| 47 | 383,584 | 383,359 | −0.0587% | 11 → 10 |
| 1729 | 385,973 | 385,047 | −0.2399% | 19 → 18 |
| Total | 1,208,685 | 1,207,832 | −0.0706% | 56 → 56 |

All 80 founding societies remain represented in every endpoint. Villages change
310 → 312, mobile camps 87 → 84 and cumulative fissions 158 → 157. Village
residents change 1,147,008 → 1,148,615. These are pooled endpoints of three
independent worlds, not one world with 240 founders.

![Matched Archipelagos population trajectories](Experiments/SailingArchipelagos-20261129-trajectories.svg)

### Fishing exposure and distance

| Measure, pooled over three worlds | Sailing off | Sailing on |
| --- | ---: | ---: |
| Active fishing settlements at endpoint | 66 | 66 |
| Active fishing villages at endpoint | 56 | 56 |
| Villages with positive final-turn catch | 56 | 56 |
| Active fishing mobile camps at endpoint | 10 | 10 |
| Lifetime resident-fishing users | 101 | 100 |
| Endpoint settlements knowing Sailing | 0 | 124 |
| Lifetime actual Sailing-enabled fishers | 0 | 100 |
| Lifetime offshore users | 0 | 15 |
| Cumulative resident fish | 49,102,498.69 | 49,352,971.89 |
| Cumulative Fisher-years | 4,714,517.14 | 4,701,864.15 |
| Fish per Fisher-year | 10.41517 | 10.49647 |
| Offshore fish | 0 | 55,069.97 |
| Distance-four/five fish | 0 | 0 |

Sailing first appears at years 219.32, 239.77 and 219.77 for seeds 11, 47 and
1729 respectively. Actual use is widespread among fishing settlements; the
small effect cannot simply be explained by lack of adoption. Knowledge counts
include inheritance, whereas user counts require a positive realized catch.

| Ground distance | Sailing off catch | Sailing on catch |
| --- | ---: | ---: |
| 1 | 46,567,483.21 | 46,892,527.20 |
| 2 | 2,535,015.48 | 2,459,194.01 |
| 3 | 0 | 1,250.67 |
| 4–5 | 0 | 0 |

Adjacent grounds provide **95.015%** of Sailing-on catch (94.837% off).
Their distance retention is already one: changing the per-extra-step factor
from 0.75 to 0.90 does not improve an adjacent catch. Offshore harvest supplies
only **0.112%** of Sailing-on resident fish, and the extended range is unused.
Thus the observed economy gives Sailing little distant-water work to improve,
despite roughly nine times the resident catch of the Continents controls.
This audit does not isolate whether unused distant grounds reflect known-stock
availability, route selection, capacity or labor; it does not establish that
long-range fishing is intrinsically uncompetitive.

### Current livelihood populations

Groups use endpoint activity, not original technology route. All villages in
these endpoints also have fields, including the fishing villages. Groups
overlap and cannot be added. Each row shows resident population per settlement.

| Current livelihood | N off → on | P25 off → on | Median off → on | P75 off → on |
| --- | ---: | ---: | ---: | ---: |
| Fishing, all active Fishers | 66 → 66 | 1,008.50 → 978.50 | 1,773.50 → 1,721.50 | 2,578.25 → 2,586.50 |
| Fishing villages | 56 → 56 | 1,508.50 → 1,375.25 | 1,993.50 → 1,955.50 | 2,742.75 → 2,738.75 |
| Fishing mobile camps | 10 → 10 | 209 → 149 | 351.50 → 271.50 | 576 → 600 |
| Agriculture, all settlements with fields | 391 → 390 | 1,015 → 1,047.75 | 2,983 → 2,982.50 | 3,222.50 → 3,226.25 |
| Agricultural villages | 310 → 312 | 2,447.50 → 2,428.50 | 3,053 → 3,052 | 4,371.75 → 4,329.25 |
| Agricultural mobile camps | 81 → 78 | 277 → 265.75 | 806 → 811 | 1,000 → 996.75 |
| Mobile pastoral camps | 17 → 16 | 143 → 127.25 | 720 → 714.50 | 1,000 → 889 |

Membership can change between arms, so a change in a group quartile is not a
matched effect on a fixed set of settlements. Agricultural village sizes remain
close; there is no repeat of the earlier large camp-growth population collapse.

### Civic distribution

| Endpoint cohort / variable | N off → on | P25 off → on | Median off → on | P75 off → on |
| --- | ---: | ---: | ---: | ---: |
| Villages: complexity | 310 → 312 | 0.7500 → 0.7500 | 0.7500 → 0.7500 | 0.9564 → 0.9557 |
| Villages: stratification | 310 → 312 | −0.9068 → −0.9147 | −0.5997 → −0.6139 | +0.3175 → +0.3164 |
| Mobile: complexity | 87 → 84 | 0.0599 → 0.0458 | 0.3000 → 0.3000 | 0.3000 → 0.3000 |
| Mobile: stratification | 87 → 84 | −0.7725 → −0.7738 | −0.6975 → −0.7146 | −0.6062 → −0.5964 |

Using descriptive stratification bands ≤−0.2, between −0.2/+0.2, and ≥+0.2,
villages split **213/3/94 → 215/3/94**. The stratified village share changes
30.32% → 30.13%; all mobile camps remain in the egalitarian band. Village
population-weighted stratification changes −0.1259 → −0.1273. These are
distribution descriptions, not new government-type classifications.

## Validation, scale and limits

All six playthroughs complete: 172, 168 and 170 measured turns per arm,
**1,020 ordinary turns** total, ending at 2,003.72, 2,001.77 and 2,002.87 years.
Every run passes invariants, zero rejected orders, occupancy/village spacing,
census/Prepare purity and exact live-versus-saved next-turn continuation.
The reducer reconciles cumulative totals and catch-distance totals, validates
ordinary `Realized ≤ Authorized ≤ Requested` access receipts, checks the
three-ground/one-Ocean/range-five limits and forbids offshore use before Sailing.
Starting-save bytes, executable hashes and dates match within every pair;
economic statistics agree exactly through first Sailing mastery.

The frozen executable SHA-256 is
`45e480543b5d47260ef82879496f5483b6e814cb71f0089dc3c85ac6f24c733f`.
Starting, final and result hashes and continuation fingerprints are committed
in the summary. After freezing, only metadata handling for non-fresh saved
continuations changed in the harness; it does not alter these fresh runs.
The final harness Release build passes with 24 existing warnings and zero
errors. The updated reducer reproduces the previously committed Continents
metrics, livelihood quartiles and civic distributions. Current-contract and
whitespace checks pass. The existing integration's 77-suite engine validation
remains applicable; those suites were not rerun for this harness/docs-only
follow-up. Unity validation remains unperformed.

On the shared four-CPU host, Sailing-on planning averages 0.45–0.51 seconds per
turn, resolution 0.49–0.63 seconds and peak process memory 1.49–1.56 GiB. Runs
overlapped, so these are scale observations, not isolated speed comparisons.
The simulation's bounded searches, authoritative state and RL interface are
unchanged; the reducer processes recorded receipts offline.

Three paired seeds establish a small observed effect in this cohort, not a
statistically established universal absence of effects. Native distance-four/
five behavior remains unexercised; focused integration tests cover route
support. No production balance coefficients or feature defaults changed.

## Artifacts and reproduction

Committed: [summary and hashes](Experiments/SailingArchipelagos-20261129-summary.json),
[per-run metrics](Experiments/SailingArchipelagos-20261129-runs.csv),
[paired comparisons](Experiments/SailingArchipelagos-20261129-pairs.csv),
[current livelihoods](Experiments/SailingArchipelagos-20261129-livelihoods.csv),
[trajectory data](Experiments/SailingArchipelagos-20261129-trajectories.csv)
and the SVG above. Raw saves, manifests and turn/census receipts remain under
ignored `TestResults/SailingArchipelagos/`.

From the repository root with .NET 8 available, build once and use one binary
for all pairs. Use fresh output directories; the harness refuses to overwrite
an existing manifest. The baseline directory caches identical starts by shape
and seed. The recorded run used a frozen copy of the Release output.

```bash
set -e
dotnet build Tools/CivicGovernanceSweep/Anthropocene.CivicGovernanceSweep.csproj -c Release
for seed in 11 47 1729; do
  for mode in off on; do
    sailing_flag=()
    if [ "$mode" = on ]; then sailing_flag=(--sailing); fi
    dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll \
      --subsistence-playthrough --fresh-tribes=80 --shape=Archipelagos \
      --seeds="$seed" --arms=full --revision=revised --growth-aware-mobility \
      "${sailing_flag[@]}" --years=2000 --progress-every=25 \
      --baseline=TestResults/SailingArchipelagos/starts \
      --output="TestResults/SailingArchipelagos/$mode/seed-$seed"
  done
done
python Tools/CivicGovernanceSweep/SummarizeSailingIntegration.py \
  --shape=Archipelagos --root=TestResults/SailingArchipelagos \
  --output=Docs/Experiments/SailingArchipelagos-20261129 --plot
```
