# Food preservation

Food preservation follows the Sailing/Archipelagos investigation on PR59. Known
upwelling grounds often lost to adjacent fishing because the existing catch per
Fisher ceiling made extra stocks less valuable than shorter trips. This change
implements the requested preservation technology; it does not raise that labor
ceiling or alter aquatic stocks, discovery visibility, range or ground limits.

## State and turn contract

`SimulationConfig.Preservation` is a nullable `FoodPreservationSettings` object.
Absent settings keep the previous economy, including in older saves. The native
playthrough harness enables it with `--preservation`. Society knowledge and
partial progress reuse `NeolithicTechnologies` / `CraftExperience`, including
their existing save and daughter-society inheritance. No new food pool exists.

Discovery commits in Close after completed production, needs, storage and
demography, alongside the other second-tier acquisitions. It cannot improve
the fishing claims or storage cutoff already resolved in that turn. The next
Prepare reads the learned state and current pottery inventory. Fishing plans
retain their immutable opening distance factors throughout resolution.

Progress is receipt-based food handling in a surviving village that knows
Pottery. Food pressure and harvest surplus are alternative motives, rather than
requiring simultaneous hunger and abundance. For each completed demographic
receipt:

- `coverage = clamp(Pots / (residents × PotsPerResident), 0, 1)`.
- `pressure` is the larger fractional shortfall in meals or the desired reserve.
- `surplus` is new received food, including net trade, minus food consumed,
  manufacturing and separately paid growth food, divided by required food and
  clamped to [0, 1]. Opening inventory is not new harvest surplus; discarded
  food is not added again.
- `handling = clamp(FoodReceived / FoodRequired, 0, 1)`.
- Practice added is `years × PracticePerYear × coverage × handling ×
  max(pressure, surplus)`; zero required/received food grants nothing.

Practice reaches the shared `CraftMasteryThreshold` (400 by default). At full
coverage, handling and motive, the default rate is one point per year. This
uses actual food handling with existing pots, not idle pot ownership or a
requirement to continually manufacture unnecessary pots. Shortening a turn does
not itself multiply practice; changed realized outcomes may change it.

## Benefits and starting calibration

| Setting | Default | Meaning |
| --- | ---: | --- |
| `StorageMultiplier` | 2 | Food capacity per pot after learning |
| `DistancePenaltyReduction` | 0.5 | Fraction of each extra fishing step's loss avoided at full pottery coverage |
| `PotsPerResident` | 0.1 | One pot per ten residents gives full village coverage |
| `PracticePerYear` | 1 | Maximum practice per village-year at full coverage and motive |

Learned food capacity is 160 per pot at the existing base of 80. Natural storage
is unchanged. Pot demand, depreciation-aware food acceptance, reserve valuation,
actual storage, civic storage evidence and the inspector use the same capacity.
Food and goods still share pots: preservation changes food density, not the
volume of tools or clothing. Goods occupancy is deducted in physical pot space;
food reserve protection converts through the learned density.

The fishing benefit requires a village with learned preservation and scales
continuously with available pots. Per-extra-step retention is
`base + (1 − base) × DistancePenaltyReduction × coverage`: 0.875 without
Sailing and 0.95 with Sailing at full coverage, versus 0.75 and 0.90 before
preservation. Multiple steps still compound that retention. No pots means no
distance improvement; adjacent fishing remains unchanged. The learned storage
technique can travel with a mobile successor, but the fishing logistics benefit
requires village status.

Extra reserve capacity can reduce overflow waste and buffer subsequent food
shortfalls. There is no separate nutrition, fertility, mortality, transport or
trade bonus. These are starting coefficients, not a claim of historical calibration.

## Scaling, observation and validation

The Close pass builds one camp index and visits completed demographic receipts
in canonical order: O(camps + reports log reports), O(camps) transient memory.
Benefit queries are O(1). There is no map scan, time subdivision or population-
sized iteration; mature settlement count remains the cost driver. Existing
owner-only technology arrays expose learned status; no action or reward changes
and no RL branch/checkpoint changes. The village inspector shows progress,
effective food per pot and pottery coverage/retention.

Focused `--preservation-only` checks cover pressure/surplus routes, pottery and
village prerequisites, no idle-stock progress, exposure scaling, thresholds,
save/config persistence, Sailing composition, partial/absent pottery, unchanged
range, storage/demand/depreciation agreement, shared goods space, pure reads,
real Prepare/Resolve discovery and scalar/four-worker saved continuation.
The comparison below keeps Sailing enabled in both arms and changes only
preservation; no food, pottery, workforce or technologies are granted.

All **78 registered headless suites** pass, including **39 preservation
assertions**, on engine source `4295282`. A final focused extension also checks
the actual access-plan factor, immutable prepared factors after stock changes
and recalculation at the next preparation (42 focused assertions total).
Release builds of Headless and the
native harness pass with five and 24 existing warnings respectively, zero
errors. The headless run takes 89.9 seconds with two lanes, peak working set
2,068 MiB on the shared four-CPU host. Contract/link and whitespace checks pass.
Unity is not installed on this host; inspector compilation and interactive
layout remain unverified.

## Matched native playthroughs — 30 November 2026

Six runs use the same native 80-founder, 1,920-person Standard 1024×512
Archipelagos starts as the preceding audit, seeds 11/47/1729, to the first
boundary after 2,000 years. They share one frozen executable
(`4d72b17cc8e7b0538654ab7fc51ec6b1e30566a1cb47479bc26992e34297cae7`).
The simulation and harness sources match `4295282`; later changes are only
documentation and the offline reducer. Each pair shares identical starting-save
bytes and dates. Growth-aware mobility, subsistence and Sailing are on in both.

The reducer verifies every recorded total and access receipt, route and ground
limits, final-save hashes, matching inputs/binaries/dates, and exact economic
agreement through the first preservation-mastery turn. It also verifies that
disabled controls reproduce the preceding Sailing-on population, village/camp
counts, fish and Fisher-years exactly. Runs perform census/Prepare purity,
invariants, zero rejected orders, occupancy/village spacing and exact live/save
next-turn continuation checks. All findings are descriptive across three seeds.

All six runs pass, totaling **1,020 measured turns**. All 80 founding societies
remain represented in each endpoint. Preservation appears without grants in
every world, around years 712–834, and is known by **119 endpoint settlements**.
Thirteen are fishing villages with positive pottery coverage. These counts
include inherited knowledge and do not imply 119 independent inventions.

| Seed | Population off | Population on | First preservation year | Endpoint settlements knowing preservation |
| --- | ---: | ---: | ---: | ---: |
| 11 | 439,426 | 439,369 | 833.92 | 40 |
| 47 | 383,359 | 383,142 | 717.38 | 48 |
| 1729 | 385,047 | 385,137 | 712.21 | 31 |
| Total | 1,207,832 | 1,207,648 | — | 119 |

| Pooled measure | Preservation off | Preservation on | Change |
| --- | ---: | ---: | ---: |
| Population | 1,207,832 | 1,207,648 | −0.0152% |
| Villages / mobile camps | 312 / 84 | 312 / 84 | unchanged |
| Active fishing villages | 56 | 56 | unchanged |
| Cumulative resident fish | 49,352,971.89 | 49,361,090.81 | +0.0165% |
| Endpoint pot stock | 275,257.27 | 210,713.41 | −23.4486% |
| Endpoint stored food | 72,897,921.95 | 73,401,717.69 | +0.6911% |
| Cumulative offshore fish | 55,069.97 | 53,557.04 | −2.75% |
| Distance-four/five catch | 0 | 0 | unused |

The strongest observed effect is retaining slightly more food with substantially
fewer pots. Endpoint stock is not cumulative pottery output or a measured
labor saving. The initial calibration does not materially change fishing or
population balance in this cohort. Preservation does not remove the per-Fisher
catch ceiling identified in the upwelling investigation, and only 13 of 56
endpoint fishing villages have adopted it. No automatic balance retuning was
performed to force a larger effect.

### Current livelihood and civic distributions

Groups use current activity, not original technology route, and overlap. Each
entry is settlement resident population; world totals also include hunters.

| Current livelihood | N off → on | P25 off → on | Median off → on | P75 off → on |
| --- | ---: | ---: | ---: | ---: |
| Fishing villages | 56 → 56 | 1,375.25 → 1,375.25 | 1,955.5 → 1,955.5 | 2,738.75 → 2,737.5 |
| Agricultural villages | 312 → 312 | 2,428.5 → 2,428.5 | 3,052 → 3,052 | 4,329.25 → 4,201.75 |
| Mobile pastoral camps | 16 → 16 | 127.25 → 127.25 | 714.5 → 714.5 | 889 → 902.5 |

Village complexity P25/median/P75 changes **0.7500/0.7500/0.9557 →
0.7500/0.7500/0.9546**. Stratification changes **−0.9147/−0.6139/+0.3164 →
−0.9145/−0.6059/+0.3164**. Descriptive civic bands (≤−0.2, between −0.2/+0.2,
≥+0.2) remain **215 egalitarian / 3 middle / 94 stratified** villages.

Artifacts: [summary, distributions and hashes](Experiments/FoodPreservation-20261130-summary.json),
[run metrics](Experiments/FoodPreservation-20261130-runs.csv),
[pairs](Experiments/FoodPreservation-20261130-pairs.csv),
[livelihoods](Experiments/FoodPreservation-20261130-livelihoods.csv), and
[trajectories](Experiments/FoodPreservation-20261130-trajectories.csv).
Raw saves, manifests, receipts, frozen binary and build/test logs are retained
under ignored `TestResults/FoodPreservation/`.

Preservation-on planning averages 0.33–0.43 seconds per turn, resolution
0.35–0.50 seconds, with peak process memory 1.49–1.56 GiB. Runs overlap on a
shared four-CPU host; these are scale observations, not isolated speed claims.

## Reproduction

With .NET 8 available, build once and use one binary for all pairs. Output
directories must be fresh. The retained starting saves live under ignored
`TestResults/SailingArchipelagos/starts`; absent starts are generated natively.

```bash
set -e
dotnet build Tools/CivicGovernanceSweep/Anthropocene.CivicGovernanceSweep.csproj -c Release
for seed in 11 47 1729; do
  for mode in off on; do
    preservation_flag=()
    if [ "$mode" = on ]; then preservation_flag=(--preservation); fi
    dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll \
      --subsistence-playthrough --fresh-tribes=80 --shape=Archipelagos \
      --seeds="$seed" --arms=full --revision=revised --growth-aware-mobility \
      --sailing "${preservation_flag[@]}" --years=2000 --progress-every=25 \
      --baseline=TestResults/SailingArchipelagos/starts \
      --output="TestResults/FoodPreservation/$mode/seed-$seed"
  done
done
python -B Tools/CivicGovernanceSweep/SummarizeFoodPreservation.py
```
