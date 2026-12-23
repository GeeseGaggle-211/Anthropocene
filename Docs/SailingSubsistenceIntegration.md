# Sailing with subsistence and camp growth

This integration joins PR47 (`b3d265a`) to PR54 (`44eac41`) on
`features/subsistence-sailing-integration`, stacked above PR54. PR54 remains
published above PR53; neither source PR is merged into main by this work.

The subsequent [food preservation implementation and audit](FoodPreservation.md)
adds pottery-supported village discovery, doubled food capacity per pot and
reduced fishing distance loss. Six further matched Archipelagos playthroughs
keep Sailing on and isolate preservation; the historical Sailing-only results
below remain separate.

The completed [Archipelagos follow-up](SailingArchipelagosValidation.md) adds six
matched native playthroughs: 56 active fishing villages per arm versus five on
Continents, population −0.071%, resident fish +0.510%, and fish per Fisher-year
+0.781%. Civic distributions remain close. Roughly 95% of catch is adjacent
and no catch uses distance four/five. The Continents evidence below is retained
as its own geography cohort; the integration now has 12 runs / 2,056 turns.

PR47 also repairs fishing-ground incumbent selection and the debit of material
gathering from non-agricultural passive food labor. Those repairs are part of
both integrated test arms. A comparison only against old PR54 would mix their
effects with Sailing. The matched experiment therefore switches only
`NeolithicSailingEnabled` within one integrated executable; the already tested
`Subsistence.GrowthAwareCampMobility` is enabled in both arms.

## Integration contract

Sailing retains PR47's useful-Weaver-work discovery, range five, 0.90 distance
retention and at most one terminal Ocean ground within three total grounds.
Ocean cannot provide a transit shortcut, managed fishery capital or village
qualification. Nets and fishing rights continue to use the shared physical
catch, tools and resource ledger. The existing local camp-growth estimate is
unchanged; it does not forecast a complete remote Sailing fishing plan for each
possible camp destination.

Authoritative state is still society technology/practice, camp workforce/stores,
saved grounds and finite aquatic resources. Progression commits at Close after
first-tier discovery, before the existing agricultural, subsistence and civic
Close passes. No same-turn unlock changes prepared routes. Work follows bounded
water-route searches and actual production/harvest receipts, not sub-turns or
population-sized simulation. Owner-filtered observations retain schema 27; no
reward, action encoding, RL branch or training checkpoint changes.

Merge resolutions preserve the public economic planner API, expose PR47's shared
preview wrapper, retain all civic and subsistence panels, and append the measured
Fishing inspector below them. Fixed panel positions do not depend on the dynamic
Fishing section's bottom, preventing a repaint-driven growing scroll region.
Tool-material quantities and the missing-specialist warning use the active
recipe, including the efficient net inputs and Weaver specialist.
The material reservation is subtracted once at the passive-claim caller and
once in the separate forecast path, never again inside the common claim helper.

Sailing and camp growth remain explicit saved opt-ins. PR47's named Fishing
validation profile enables Sailing; existing civic/general profiles are not
silently switched. The native test CLI explicitly enables the intended combined
configuration. No geography, stocks, staffing, technologies or population are
granted to these worlds.

## Native balance experiment

Three matched pairs use the retained turn-one Standard 1024×512 Continents
saves, seeds 11/47/1729, each with 80 independent founders and 1,920 people.
Ordinary AI → Prepare → Resolve runs to the first boundary after 2,000 years.
The final reducer verifies matching starting bytes, executable hashes and dates,
every recorded total, every ordinary access receipt, route/ground limits and
exact economic agreement before first Sailing mastery. Every run also checks
occupancy/village spacing, invariants, zero rejected orders, census/Prepare
purity and live/save next-turn agreement.

Measurements include total population, village/camp counts, fissions, fish and
Fisher work, actual offshore/extended-range catches, Sailing adoption, current
livelihood population quartiles and civic distributions. The earlier PR54
growth-enabled endpoints separately measure the aggregate effect of PR47's
other changes. Three seeds establish descriptive effects, not universal
statistical significance.

## Completed results — 29 November 2026

All six playthroughs completed **1,036 ordinary turns**, with all 80 founding
societies represented in each endpoint. Seeds 11/47 finish at 2,003.72 years
(172 turns per arm); seed 1729 at 2,004.32 years (174 turns per arm).

**Sailing has a modest aggregate effect in these Continents worlds, concentrated
in one seed.** It does not produce a large, consistent shift in population or
civic distribution. The seed-47 difference is material for that world; three
seeds do not establish statistical significance or universal balance.

| Seed | Sailing off | Sailing on | Population change |
| --- | ---: | ---: | ---: |
| 11 | 358,896 | 358,910 | +14 (+0.0039%) |
| 47 | 438,413 | 425,974 | −12,439 (−2.8373%) |
| 1729 | 623,381 | 623,384 | +3 (+0.0005%) |
| Total | 1,420,690 | 1,408,268 | −12,422 (−0.8744%) |

Villages change **349 → 348**, mobile camps **210 → 203**, and cumulative
fissions **328 → 321**. The population curves initially coincide; in seed 47,
the Sailing world first grows somewhat larger and later settles below its
control. This is an indirect history-dependent balance outcome, not a direct
change to agricultural yields or demographic law. Its downstream mechanisms
are not individually isolated by this comparison.

![Matched population trajectories and differences](Experiments/SailingIntegration-20261129-trajectories.svg)

### Separating Sailing from the other PR47 changes

The previously accepted PR54 growth-enabled worlds had 1,449,439 people. Adding
PR47 while keeping Sailing off yields 1,420,690 (**−1.9835%**). Enabling Sailing
then yields 1,408,268 (**−0.8744%** against that integrated control). Comparing
the final combined result directly with old PR54 gives **−2.8405%**, but that
whole difference must not be attributed to Sailing.

| Seed | Previous PR54 | Integrated, Sailing off | Other PR47 changes |
| --- | ---: | ---: | ---: |
| 11 | 361,016 | 358,896 | −0.59% |
| 47 | 475,682 | 438,413 | −7.83% |
| 1729 | 612,741 | 623,381 | +1.74% |

### Fishing activity

Sailing emerges naturally at approximately year 239 in all three worlds.
Twenty-nine endpoint settlements know it, including inherited knowledge; ten
settlements actually catch fish while Sailing-enabled over the histories.
Three settlements make positive offshore catches. No grants were used to
exercise any of these paths.

| Pooled measure | Sailing off | Sailing on |
| --- | ---: | ---: |
| Resident fish harvested | 5,450,483 | 5,449,174 |
| Fisher-years | 519,836 | 517,796 |
| Fish per Fisher-year | 10.4850 | 10.5238 |
| Offshore catch | 0 | 1,429.15 |
| Actual catch at distance four or five | 0 | 0 |
| Active Fisher settlements at endpoint | 5 | 5 |

Fish per Fisher-year rises **0.37%**, while total catch is nearly unchanged
(−0.024%) and Fisher work falls 0.39%. Offshore catch is only **0.026%** of
Sailing-on resident fish. The five-step route is supported and exercised in
focused checks, but these native worlds do not harvest beyond distance three.
This limits how much this sample says about distant-water-heavy economies.

### Current livelihood population distributions

Resident populations exclude detached hunters. Each settlement counts once
within a group, pooled across all three seeds; groups can overlap. Agriculture
means positive owned cultivation capital, fishing means active Fisher staffing,
and mobile pastoral means a non-village camp with live domestic animals. A mobile
camp need not move regularly. Quartiles linearly interpolate rank `(N−1)×p`.

| Livelihood | Off count | Off P25 / median / P75 | On count | On P25 / median / P75 |
| --- | ---: | ---: | ---: | ---: |
| Fishing | 5 | 802 / 1,558 / 3,051 | 5 | 815 / 1,558 / 3,052 |
| Agriculture, all | 548 | 847 / 1,943 / 3,161.75 | 544 | 852.75 / 1,920 / 3,161.75 |
| Agricultural villages | 349 | 2,213 / 3,061 / 4,287 | 348 | 2,209.25 / 3,060 / 4,248 |
| Agricultural mobile camps | 199 | 610 / 829 / 1,000 | 196 | 612 / 832.5 / 1,000 |
| Mobile pastoral camps | 19 | 320 / 764 / 1,000 | 17 | 410 / 800 / 1,000 |

Fishing's endpoint sample is particularly small. Changes in group membership
mean these quartiles do not describe a fixed cohort's individual gains.

### Civic distribution

Village complexity is effectively unchanged. On the −1 egalitarian to +1
stratified axis, the village median changes −0.6305 → −0.6287 and its
population-weighted mean −0.1252 → −0.1325. These are different weightings, not
contradictory statements about one distribution.

| Village civic measure | Off P25 / median / P75 | On P25 / median / P75 |
| --- | ---: | ---: |
| Complexity | 0.7500 / 0.9413 / 0.9994 | 0.7500 / 0.9413 / 0.9994 |
| Stratification | −0.9332 / −0.6305 / +0.2825 | −0.9341 / −0.6287 / +0.2708 |

Using −0.2/+0.2 as descriptive boundaries, egalitarian villages stay **246**,
middle villages change **11 → 12**, and stratified villages **92 → 90**
(26.36% → 25.86% of villages). All mobile camps remain on the egalitarian side;
their median stratification is −0.7284 → −0.7242 and median complexity remains
0.3000. These are endpoint distributions, not a tracked political-transition
count for identical settlements.

## Validation and limits

- All **77 registered headless suites** pass on the integrated engine: 140.9
  seconds, 2,269 MiB peak, two test lanes sharing the machine with native runs.
  Sailing has 35 assertions, including the progression/offshore/save/worker
  sequence repeated with subsistence, efficient nets and growth-aware mobility.
- The final inspector recipe/warning correction passes a focused follow-up:
  47 Fishing-inspection, 35 Sailing and 259 subsistence assertions. Release
  builds also pass for Headless, CivicGovernanceSweep, FishingRegressionAudit
  and PerformanceAudit. Native Unity compilation and interactive layout remain
  unverified.
- All six native runs pass invariants, zero rejected orders, census/Prepare
  purity and exact live-versus-saved next-turn continuation. Occupancy and
  village separation hold every turn. The reducer reconciles every per-turn
  total and ordinary access receipt, and checks one-of-three Ocean selection,
  range limits, common input bytes/executable/dates and exact economic equality
  through the first Sailing-mastery turn.
- Sailing-on planning averages **0.70–0.84 seconds/turn**, resolution
  **0.78–1.08 seconds/turn**, peak working set **1.94–2.11 GiB**. The native
  simulations share a four-CPU, 16-GiB environment; these are scale observations,
  not an isolated speed comparison or an RL throughput benchmark.
- All six arms use the same frozen executable. The later inspector-only recipe
  warning change is read solely by the player inspection path and is absent
  from AI/Prepare/Resolve; it does not change these measured histories. Input,
  executable, result, save and live next-turn hashes are retained in the summary.
- This is a three-seed Continents result. It does not establish Archipelagos
  balance, frequent distant-water use, universal heuristic optimality, or a
  statistically significant population effect. No balance coefficients were
  retuned to improve the measured result.

## Reproduction and evidence

Use .NET 8 and Python 3.11+, from the repository root. The exact paired audit
uses the retained PR54 starting saves under `TestResults/Subsistence80/starts`.
The reducer deliberately verifies their hashes against the committed earlier
summary. Regenerated saves may have different serialized bytes after optional
fields are added; do not describe them as the retained matched inputs.

```sh
dotnet build Tools/Headless -c Release
dotnet Tools/Headless/bin/Release/net8.0/Anthropocene.Headless.dll 0 --jobs=2 --check-timings
dotnet build Tools/CivicGovernanceSweep -c Release -o TestResults/SailingIntegration/frozen-bin

# Fresh output directories are required. Repeat for seeds 47 and 1729.
dotnet TestResults/SailingIntegration/frozen-bin/Anthropocene.CivicGovernanceSweep.dll --subsistence-playthrough --fresh-tribes=80 --seeds=11 --arms=full --revision=revised --growth-aware-mobility --years=2000 --baseline=TestResults/Subsistence80/starts --output=TestResults/SailingIntegration/off/seed-11
dotnet TestResults/SailingIntegration/frozen-bin/Anthropocene.CivicGovernanceSweep.dll --subsistence-playthrough --fresh-tribes=80 --seeds=11 --arms=full --revision=revised --growth-aware-mobility --sailing --years=2000 --baseline=TestResults/Subsistence80/starts --output=TestResults/SailingIntegration/on/seed-11
python Tools/CivicGovernanceSweep/SummarizeSailingIntegration.py --plot
```

Raw saves, per-turn receipts and census files remain ignored local artifacts.
Retained review evidence:

- [Summary, hashes and civic distributions](Experiments/SailingIntegration-20261129-summary.json)
- [Per-run measures](Experiments/SailingIntegration-20261129-runs.csv)
- [Matched comparisons](Experiments/SailingIntegration-20261129-pairs.csv)
- [Livelihood quartiles](Experiments/SailingIntegration-20261129-livelihoods.csv)
- [Trajectory data](Experiments/SailingIntegration-20261129-trajectories.csv)
