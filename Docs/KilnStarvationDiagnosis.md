# Why recorded starvation increased in the kiln playthroughs

The additional mortality is concentrated in crowded daughter settlements that
never operated kilns. The clearest failure is an immigration forecast that
credits a settlement with food from a shared catchment without subtracting
neighbors' harvest. The authoritative economy correctly shares finite food;
the forecast then continues attracting migrants to a settlement it incorrectly
expects to feed. Kilns change the surrounding economy and subsequent settlement
choices, exposing this pre-existing forecast weakness more severely in seed 47.
This is a planning defect, not an intended cost of learning pottery technology.

## Where the difference occurs

These are continuous demographic cause-attribution totals, rounded below;
integer total deaths are committed separately by the demographic model.

| Seed | Control starvation | Kiln starvation | Difference | Control / kiln per 100,000 person-years |
|---|---:|---:|---:|---:|
| 11 | 5,131.05 | 5,164.40 | +33.35 | 0.92275 / 0.92567 |
| 47 | 3,130.50 | 4,328.18 | +1,197.68 | 0.39860 / 0.55732 |
| 1729 | 6,733.11 | 6,811.01 | +77.90 | 0.60122 / 0.59761 |

Seed 47 accounts for **91.5%** of the additional 1,308.93 deaths. Its difference
is not explained by more population exposure: person-years fall from 785.38 to
776.60 million. Seed 1729's absolute count rises with exposure, while its rate
falls. No starvation difference appears in seed 47 before year 500; it accumulates
later, after the settlement histories diverge.

Across the kiln runs, 16,301.80 of 16,303.59 recorded starvation deaths occur in
camps that never build or fire a kiln in their saved history. In seed 47,
4,327.45 of 4,328.18 occur in such camps. Only 0.060 starvation deaths overlap
same-turn kiln construction there. This rules out direct diversion of Builders
or fuel at the worst-affected settlements as the main explanation. It does not
rule out indirect effects through neighbors, trade, settlement choices or migration.

## A concrete repeated failure: camp 1830, seed 47

This daughter settlement is founded at the same time in both arms. It never
builds or operates a kiln. Its total recorded starvation rises from **66.98 to
601.79**, and time below half nutrition rises from **45.7 to 276.0 years**.
Gross immigration rises from **5,370 to 9,215**, while emigration falls from
892 to 161. The settlement remains mobile at the endpoint, at different sites
in the two histories.

The saved history supplies a next-turn forecast/receipt comparison:

1. At the close of turn 171 (year 1,996.80), immigration forecasts **19,849.42
   plant food** for the destination, full nutrition and zero starvation hazard.
   It accepts 21 migrants from camps 1656 and 1730.
2. In turn 172, the camp actually receives **1,486.74 food** from its catchment,
   versus the forecast's 19,849.42. Nutrition is **0.1341**, and the demographic
   report attributes **22.10 deaths** to starvation. It has 40.91 opening food
   reserves and spends 128.89 food on manufacturing; that manufacturing cost
   cannot explain the roughly 18,363-food forecast gap.
3. Other camps harvest about 65,570 food from the same seven tiles. Camp 1830
   receives zero on six of them and essentially all its harvest from one tile.
4. At that close, immigration again forecasts full nutrition, now with
   **21,528.03 plant food**, and accepts **112 more migrants**. Actual poor
   service is therefore not correcting the optimistic capacity estimate.

Camp 1919 provides another example: it never operates a kiln, but starvation
rises from 61.35 to 465.11. Camp 1098 and its daughter settlements account for
838.01 of seed 47's increase. These are jurisdictional daughter-settlement
groups; immigration means they are not fixed ancestral population cohorts.

## Code path and implication

`SocialRelocationForecastCache.Build` in `SocialRelocation.cs` obtains an existing
settlement's food capacity through `CampProductionDemand.BuildPhysical`.
`ProductionDemand.cs` explicitly constructs a **no-contention supply envelope**:
`FoodHorizonForecast.Tile` receives only that camp's claim. `Food` then limits
this supply by the destination's workforce, but does not insert neighboring
claims. The resulting estimate is used by the shared social-relocation evaluator
and the immigration decision. In contrast, authoritative resource resolution
combines simultaneous claims against one physical tile stock.

Sustained inadequate nutrition eventually incurs the model's existing starvation
hazard after its physical-time grace period (40 years in this configuration).
Incoming population and carried food can temporarily mask the shortage; repeated
optimistic admissions sustain exposure rather than resolving the inadequate
catchment. No kiln-specific starvation coefficient exists.

The required AI correction is to evaluate accessible food **after local competing
claims**, with matching ownership/harvest rules, and to reconcile accepted arrivals
against that shared budget. Relocation and fission forecasts need the same check.
Simply changing kiln prices, disabling migration, or granting food would not
repair the forecast/receipt mismatch. A correction needs matched forecast-versus-
receipt regressions, visibility and conservation checks, plus native reruns.
This audit has not yet replayed a corrected planner, so it does not establish how
many of the additional deaths a particular fix would prevent.

## Evidence and reproduction

[Compact attribution and the final two detailed turns](Experiments/KilnStarvation-20261129.json)
come from all six original final saves, without changing or replaying world state.
`KilnStarvationAudit` exports saved demographic/production history, fission links,
and (with `--camp=1830`) migration forecasts and shared-tile receipts. The reducer
checks extracted mortality against the saved-history totals. The six totals also
match the original playthrough report.

```sh
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll \
  --kiln-starvation-audit \
  --input=TestResults/KilnCapital/final-kiln-47/seed-47-full-final.anthro \
  --output=TestResults/KilnStarvation/final-kiln-47.jsonl
# Repeat for controls and kiln candidates, seeds 11/47/1729.
# Repeat the seed-47 pair with --camp=1830 and output detail-ARM-47-1830.jsonl.
python Tools/CivicGovernanceSweep/SummarizeKilnStarvation.py TestResults/KilnStarvation \
  Docs/Experiments/KilnStarvation-20261129.json
```

The subsequent fix and matched 80-founder results are now recorded in
[SharedRelocationFoodPlaythroughs.md](SharedRelocationFoodPlaythroughs.md).
It corrects the optimistic terrestrial-food relocation forecast, while retaining
physical harvesting and mortality. The report includes the lower-starvation /
lower-population tradeoff and the conservative treatment of unknown rival labor.
