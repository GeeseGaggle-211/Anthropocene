# Shared-food relocation fix: 80-founder evidence

The isolated relocation forecast could promise the same terrestrial food to
several neighboring settlements. Actual harvesting then allocated that finite
stock in stable entity order. Immigration therefore admitted people on a surplus
that did not exist. Kilns exposed this weakness by changing settlement choices;
the affected camps generally had no kiln. The fix bounds relocation forecasts
with visible competing camp claims through the actual tile kernel. It changes
migration/fission decisions, not food stocks or mortality rules.

## Matched native worlds

Three Standard 1024×512 Continents seeds, each starting with 80 independent tribes
from identical checkpoint bytes, ran for at least 2,000 physical years. Full native
AI/Prepare/Resolve was used without technology, workforce or resource grants.
Both arms have kilns, lake weirs and the full subsistence/civic stack enabled.
The sole gameplay switch is `SharedRelocationFoodEnabled`.

Controls reuse the completed final weir runs on the preceding branch. Every run
preserved all 80 founding tribes, passed invariants and census purity, accepted
all generated orders, and reproduced its next turn after saving/loading.

| Seed | Final population: control → fix | Starvation deaths: control → fix | Deaths / 100k person-years: control → fix |
| --- | ---: | ---: | ---: |
| 11 | 377,193 → 306,815 | 5,164.40 → 635.69 | 0.9257 → 0.1342 |
| 47 | 555,052 → 387,588 | 4,328.18 → 1,192.47 | 0.5573 → 0.2103 |
| 1729 | 877,365 → 529,831 | 6,811.01 → 1,588.09 | 0.5976 → 0.2118 |

Across the three runs, starvation deaths fell 79.05%, person-years fell 27.63%,
and the exposure-normalized starvation rate fell about 71.04%. Final population
fell 32.35%. Migration fell from 767,407 to 352,311 people; fission commits fell
from 562 to 264. This is a substantial demographic/policy change, not a free
population improvement. Unknown neighboring labor is conservatively treated as
capable of consuming the visible accessible stock. That may reject productive
moves near idle neighbors. These three seeds do not establish optimal calibration.

## Direct check of the defect

In the saved seed-47 camp-1830 case, the old forecast predicted 21,442 plant food,
full nutrition and zero starvation. The shared-stock bound predicts zero plant
receipts and nutrition 0.271 from retained provisions. This removes the false
renewable surplus; it is a counterfactual forecast, not a claim of exact future
nutrition under unknown neighbor orders.

The complete seed-47 histories also show fewer arrivals followed by severe
underfeeding. Of arrivals with a following demographic record, the count entering
a destination with next-turn nutrition below 0.5 fell from 2,520/271,976 (0.93%)
to 564/130,902 (0.43%). Affected cohorts fell from 248 to 52. Neither arm had a
new daughter below that threshold on its first recorded turn. The final turn's
arrivals are excluded because their next-turn receipt is outside the run.

## Verification and cost

All 78 fixed headless suites passed. The final caching changes were then checked
with the shared-food, immigration, fission and social-relocation suites: 23, 385,
683 and 187 assertions respectively. These include actual daughter creation,
simultaneous arrivals, saved/reversed-worker replay, finite receipts, privacy,
fog and forecast purity. Current-contract documentation checks also pass.

The native experiment binary was frozen before visibility indexing, repeated-pair
caching and diagnostic accounting refinements. The final implementation reproduced
that binary's mature seed-11 continuation byte-for-byte, including the saved
world and its following-turn fingerprint. Binary hashes and exact comparisons
are retained in the audit artifact. Caching does not change physical decisions.

A 166-settlement mature control snapshot was replayed through full
AI/Prepare/Resolve four times per flag. After excluding the first warm-up,
whole-turn medians were 1.178 seconds (off) and 1.663 seconds (on), about 41% more.
The corresponding observed maxima were 1.435/1.961 seconds; three warm samples
are too few to claim a robust p95. Median allocations were 427.5/684.5 MB.
Caching reduced enabled forecast calls from 3,887 to 2,316. Timings were collected
on a shared machine and should not be read as a hardware-independent budget.

The separate bounded-food probe measures 80/320/1,280 settlements at 20/100-year
horizons. Its allocations are essentially unchanged across horizon lengths and scale
with active settlements. This is a component stress check, not a full 1,280-city RL workload.
Full mature-game cost remains a material limitation; the correction adds real
forecast work and should be included in subsequent planning-performance reviews.

## Reproduction and artifacts

Build `Tools/CivicGovernanceSweep/Anthropocene.CivicGovernanceSweep.csproj`, then run
`--subsistence-playthrough --fresh-tribes=80 --seeds=11,47,1729 --arms=full
--revision=revised --years=2000 --kilns=1 --weirs=1 --shared-food=1`, providing fresh
`--output` and the pinned native-start `--baseline`. Use `--shared-food=0` for the
matched control. The reducer rejects incomplete or mismatched checkpoints.

Compact receipts: [SharedRelocationFood80-20261130.json](Experiments/SharedRelocationFood80-20261130.json)
and [CSV](Experiments/SharedRelocationFood80-20261130.csv).
Saved-case, migration-outcome, timing, scale and binary-parity evidence:
[SharedRelocationFoodAudit-20261130.json](Experiments/SharedRelocationFoodAudit-20261130.json).
Raw saves and turn receipts are under ignored `TestResults/SharedRelocationFood`;
control saves are under `TestResults/WeirCapital/final-weir-{seed}`.
