# Builder-made kilns: native 80-tribe playthroughs

Implementation: [#60](https://github.com/GeeseGaggle-211/Anthropocene/pull/60),
stacked on #54 at `44eac4129c39964bdac4f7f88c619762bae57442`.
The final simulation source is `a6fd2db`; subsequent changes record evidence.
The [kiln contract](KilnCapital.md) explains calibration, fixed storage-demand
witnesses and how useful Potter work completes the Kiln Firing path in #9.

## Method and limits

Three paired Standard 1024×512 Continents worlds start with 80 independent tribes
and 1,920 people, using seeds 11, 47 and 1729. Each pair loads identical generated
save bytes and runs normal AI → Prepare → Resolve for at least 2,000 years.
There are no technology, workforce, population or resource grants. Annual land
food, full civic cooperation/feedback and revised #54 subsistence rules are
enabled in both arms; growth-aware camp mobility is disabled. Only the optional
`Kilns` block differs. Controls leave it null, retaining the pre-kiln rules. All three controls reproduce
PR #54's published endpoint populations exactly (375,685 / 568,386 / 853,566);
this is published-outcome parity, not a claim of byte equality with historic saves.

The final candidates include the manual-workforce fallback correction: an
installed kiln cannot reserve all ordinary pot demand when no Potter is staffed.
Earlier exploratory candidate runs are excluded from the reported pairs. The
control simulation is unchanged by that correction. Binary hashes, checkpoint
hashes and accumulated production receipts accompany the
[machine-readable results](Experiments/KilnCapital80-20261129.json); the
[complete endpoint census](Experiments/KilnCapital80-20261129-camps.csv) retains
every camp's population, technology, capacity and production-related state.

Native histories are useful for adoption and economy behavior, but populations,
herds, targets and staffing diverge. Their aggregate ratios are not fixed-output
causal estimates. The separate matched ten-Pot witness holds output and storage
constant and measures a 50% reduction in operating Potter labor, with the same
clay and tools plus paid fuel. Construction, intermediate materials, extraction
and deterioration remain additional costs.

Each run verifies endpoint census purity, invariant validity, zero rejected
orders and exact next-turn continuation after save/load. The final source also
passes all 76 registered headless suites, including 42 focused kiln assertions,
and the contract/whitespace checks. The earlier 20-seed opening benchmark retained
80/80 societies with zero illegal orders. Unity compilation and mouse interaction
were unavailable in this Linux workspace.

Recorded phase times and peak working sets are descriptive: these runs overlapped
on the same machine, so they do not establish a controlled speed comparison.
The sparse service microbenchmark separately covers 80–10,000 sites and
0.25–2,000-year horizons with zero allocation per query. It does not substitute
for whole-game mature-empire or RL-throughput profiling.

## Results

All 80 founding societies survive in every arm. Villages and daughter camps can
change; this is society survival, not survival of every original settlement.
Population totals include residents and people in hunter groups; the summary
records both components separately.

| Seed | Control population | Kiln population | Change | First Kiln Firing (year) | Camps with installed kilns | Potter labor per Pot change |
|---|---:|---:|---:|---:|---:|---:|
| 11 | 375,685 | 377,193 | +0.40% | 350.26 | 62 | −25.82% |
| 47 | 568,386 | 555,052 | −2.35% | 350.26 | 95 | −22.07% |
| 1729 | 853,566 | 877,365 | +2.79% | 348.17 | 126 | −20.31% |

The runs end after 172/172/174 turns, at 2,003.72/2,003.72/2,004.32 years respectively.
The original 2,000-year target is crossed at a normal turn boundary.

Across the three kiln worlds, **283 endpoint camps own installed kilns**, and 588
know Kiln Firing. Ordinary AI produces **2,289,513 kiln-fired Pots**, alongside
2,107,633 ordinarily fired Pots. The unchanged ordinary path remains substantial;
knowledge alone does not guarantee a useful installation.

| Accumulated measure | Control | Kilns |
|---|---:|---:|
| Pots produced | 4,368,575 | 4,397,146 |
| Pottery worker-years | 1,296,717 | 1,018,472 |
| Pots per pottery worker-year | 3.369 | 4.317 |
| Direct kiln Builder-years | 0 | 11,374 |
| Housing Materials used for kilns | 0 | 5,976 |
| Kiln fuel Wood | 0 | 228,951 |
| Pottery Clay | 4,368,575 | 4,397,146 |
| Endpoint population | 1,797,637 | 1,809,610 |
| Recorded starvation deaths | 14,995 | 16,304 |

Pot output rises 0.65%, while pottery labor falls 21.46%; labor per Pot falls
about 22%. This demonstrates organic operating-productivity improvement.
The Builder figure is direct assembly/repair labor: it excludes intermediate
Housing Material production and shared raw-material extraction. Those costs are
charged by the normal economy but are not all separately attributed to kilns in
these aggregate counters. The totals therefore do not establish a complete net
labor saving across every upstream activity.

AI pays for 23,903 cumulative Pot/year units of installed or repaired capacity;
1,989 units remain usable at occupied owner sites at the endpoint. These are
capacity units, not counts of physical buildings. Positive production, fuel and
Builder/material receipts establish actual use rather than discovery alone.

Population rises 0.67% in aggregate, but seed 47 falls and recorded starvation
increases. Starvation is 0.609 versus 0.659 deaths per 100,000 recorded person-years.
The changes in allocation, settlement growth and competing work warrant further
balance review; these runs do not demonstrate a universal population benefit.
No coefficients were retuned to remove that adverse outcome. The follow-up
[starvation diagnosis](KilnStarvationDiagnosis.md) traces most of the increase to
seed 47 and demonstrates a migration forecast that ignores competing harvest.

## Reproduction

Build `Tools/CivicGovernanceSweep` in Release with .NET 8. For each seed and each
flag 0/1, use a fresh output directory named `control-SEED`/`final-kiln-SEED`:

```sh
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll \
  --subsistence-playthrough --fresh-tribes=80 --seeds=11 --arms=full \
  --revision=revised --years=2000 --kilns=1 \
  --baseline=TestResults/KilnCapital/checkpoints \
  --output=TestResults/KilnCapital/final-kiln-11 --progress-every=20

python Tools/CivicGovernanceSweep/SummarizeKilns.py TestResults/KilnCapital \
  Docs/Experiments/KilnCapital80-20261129
```

The reducer rejects missing/incomplete runs, different pair checkpoints, wrong
feature flags, failed continuation/purity checks or rejected orders. Large raw
saves and binaries stay under ignored `TestResults`; compact evidence is committed.
