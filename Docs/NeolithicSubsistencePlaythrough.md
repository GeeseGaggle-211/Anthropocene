# Native subsistence playthroughs — 29 November 2026

The results below describe the original PR54 rules. The follow-up
[revision playthroughs](NeolithicSubsistenceRevision.md) test relaxed mobile-camp
spacing, visible-crew attribution and the more efficient net chain.

These are full **AI → validated Prepare → Resolve playthroughs**, not analytical
parameter sweeps or fixed-workforce fixtures. They demonstrate organic discovery
and use of both techniques, but do **not** establish that every feature currently
has the intended gameplay effect. Dairying improves realized food efficiency;
Netmaking's native supply chain fails to deliver its theoretical labor advantage;
normal settlement geometry prevents inter-village grazing encounters; and
conservative identity visibility prevents observed grievances in these runs.

## Matched histories and controls

The original raw #53 checkpoints were absent from this workspace. The driver
recreates its 96×48, four-founder opening and 600-year native continuation for
seeds 11, 23, 47, 101 and 1729, with the same historical Plough/Irrigation knowledge
grant at the checkpoint. Each arm loads identical bytes for its seed. Annual
harvest and full #53 civic feedback/cooperation are enabled at this boundary.
There are no subsequent population, resource, equipment, workforce, Netmaking or
Dairying grants. Staffing, migration, breeding, slaughter and ordinary development
follow native decisions.

All five `prior` arms exactly reproduce #53's **published endpoint village IDs,
populations and stratification coordinates**, including its aggregate population
of 448,706. This is published-census parity, not byte parity with unavailable
historic saves. Each continuation completes 267 ordinary turns / 2,002.88988
physical years. The shared starting population is 70,349 including expeditions.

| Arm | Resident fishing | Access claims | Netmaking | Dairying |
|---|---|---|---|---|
| prior | off, as in #53 | off | off | off |
| fishing | on | off | off | off |
| claims | on | on, native policy | off | off |
| net | on | on, native policy | organic discovery | off |
| dairy | on | on, native policy | off | organic discovery |
| full | on | on, native policy | organic discovery | organic discovery |

The old experimental presets enabled the new subsistence block but left both
resident-fishing prerequisite flags false. This audit corrects those two flags
in `AnnualLandFoodOpeningConfig.json` and `CivicGovernanceOpeningConfig.json`.
The general opening and saved configurations are unchanged. Keeping the `prior`
and `fishing` arms separate prevents the effect of enabling the preceding Fishing
feature from being attributed to Netmaking.

## Five-world outcomes

Production and work are accumulated over the complete continuation; population,
animals and village counts are endpoints. Values below are rounded, while the
machine-readable evidence retains precision. Animal food includes the dairy
portion of the single existing receipt, not a second addition.

| Measure | prior | fishing | claims | net | dairy | full |
|---|---:|---:|---:|---:|---:|---:|
| Endpoint population | 448,706 | 447,854 | 446,393 | 452,864 | 461,046 | 466,391 |
| Endpoint villages | 105 | 105 | 105 | 106 | 107 | 108 |
| Resident fish, million food | 0 | 7.498 | 7.746 | 8.226 | 7.741 | 8.271 |
| All aquatic food, million | 19.219 | 22.282 | 21.967 | 22.484 | 21.940 | 22.460 |
| Fisher labor, million worker-years | 0 | 1.468 | 1.291 | 1.708 | 1.291 | 1.712 |
| Resident fish per Fisher-year | — | 5.106 | 5.998 | 4.817 | 5.996 | 4.830 |
| Living-animal food, million | 11.767 | 11.576 | 10.814 | 10.793 | 17.955 | 18.005 |
| Dairy portion, million food | 0 | 0 | 0 | 0 | 5.750 | 5.766 |
| Herder labor, million worker-years | 3.013 | 2.999 | 2.931 | 2.904 | 3.925 | 3.901 |
| Animal food per Herder-year | 3.906 | 3.860 | 3.689 | 3.717 | 4.574 | 4.615 |
| Managed forage, million biomass | 10.412 | 10.367 | 10.189 | 10.113 | 12.419 | 12.359 |
| Endpoint domestic animal units | 4,011 | 4,005 | 3,827 | 3,794 | 3,893 | 3,884 |
| Slaughtered animal units | 4,346 | 4,354 | 4,084 | 4,174 | 4,274 | 4,361 |
| Recorded visitor fish | not classified | not classified | 25,955 | 173,720 | 26,080 | 168,371 |
| Recorded visitor forage | not classified | not classified | 0 | 0 | 0 | 0 |

![Population, domestic animals and organic technique acquisition](Experiments/NeolithicSubsistenceNative-20261129-trajectories.svg)

### Dairying works, with more production rather than less total work

Relative to `claims`, the `dairy` arm produces **66.0% more living-animal food**,
uses **33.9% more Herder labor**, and delivers **24.0% more food per Herder-year**.
It consumes **21.9% more managed forage**. Milking uses 755,831 worker-years inside
the charged Herder total. Slaughter rises from 4,084 to 4,274: these native histories
show improved food efficiency, **not avoided slaughter or lower total labor**.
Changing herds, staffing, population and food targets prevents interpreting the
aggregate ratio as a fixed-target causal estimate.

All five worlds first discover Dairying at the first closing boundary, year 14.11,
after already established native husbandry earns useful production experience.
Across `full`, 36 camps actually receive positive dairy food during play. At the
endpoint, 21 agricultural villages still keep domestic animals. Thus useful
secondary husbandry in agricultural communities is exercised by normal play,
including its forage, milking, reproduction and slaughter paths.

### Netmaking is discovered and equipped, but its labor-saving claim fails here

All five worlds discover Netmaking naturally; first acquisition in `full` occurs
at years **402.40, 41.97, 149.15, 14.11 and 41.97** for seeds 11, 23, 47, 101 and
1729 respectively. At the endpoint 23 camps know it, and 22 camps have actually
fished with positive net-covered work during the run. Twelve agricultural
villages remain active Fishers in `full`.

Against `claims`, `net` raises resident catch **6.2%**, but Fisher labor rises
**32.3%**; food per Fisher-year falls **19.7%**. Fishing Tool production falls
from **25,971.51 to 1,577.12**, and covered harvest work from **516,983 to 31,456
Fisher-years**, a 93.9% decline. Native net crafting consumes 788.56 plant-food
units as fiber and 394.28 craft worker-years, and charges existing service wear. Equipping a
net still improves its covered catch, but the ordinary economy supplies far less
equipment under the Weaver/fiber recipe and changes staffing and ground use.
These observations identify a production/uptake limitation; they do not isolate
which planner/material/priority constraint caused each missed tool.

Outcomes vary by world: seed 11's catch falls from 93,456 to 88,951, while seeds
23, 47 and 101 increase catch. A successful synthetic equipped-worker witness is
therefore insufficient to claim a native net labor advantage. No tuning was
changed to force a favorable result.

## Access encounters and the grazing limitation

Native compliant play produces shared fishing grounds and visitor receipts in
seeds 23, 47, 101 and 1729. `full` records 168,371 visitor fish. All ordinary
native arms remain compliant: recorded excess and grievances are zero. They do
not establish spontaneous violation or retaliation; the design supplies explicit
overuse controls and excludes grievance responses.

**Visitor grazing is absent for a structural reason.** Managed herds use
`ManagedHerdLocalClaims.Append`, whose survey radius is one tile. Villages claim
that same radius, and `MinimumCampSpacing` is three tiles. Two radius-one land
footprints cannot intersect when their centers are at least three tiles apart.
The playthroughs accordingly record zero shared domestic-grazing tiles, zero
visitor forage and zero pasture breaches. Wild herds still compete physically
but are not political visitors. Changing proportional allocation can affect
managed-versus-wild outcomes even without inter-village grazing encounters.

Pasture permissions and violation bookkeeping pass controlled tests, but the
current normal movement/forage rules do **not** provide inter-village grazing
play. A future design must connect grazing reach and territorial recognition if
that behavior is required; this audit does not silently widen ranges or move
villages into otherwise illegal positions.

### Explicit policy playthroughs: fishing works, native detection does not

Eight additional 2,000-year continuations use seeds 11 and 101 with separate
fixed 70%, open (0%), closed (100%) and deliberate-overuse policies. These are
ordinary validated Economy orders requesting fresh **automated** staffing, not
fixed workforces. Native movement/dispatch orders are retained; access settings
are submitted at the next stationary economy decision. The four policy arms
share this intervention method and keep both new techniques off. Compare them
with one another, not as an isolated contrast against the different native
policy-selection path in `claims`. Every accepted final run has zero rejected
orders.

Seed 101 supplies the encounters:

| Measure over the native continuation | 70% home | Open | Closed | 70% + overuse |
|---|---:|---:|---:|---:|
| Resident fish | 1,816,994 | 1,914,382 | 1,819,758 | 1,944,681 |
| Visitor fish requested | 34,991 | 31,651 | 34,612 | 77,008 |
| Visitor fish actually taken | 14,142 | 29,227 | **0** | 42,553 |
| Actual excess over lawful allowance | 0 | 0 | 0 | **15,624** |
| Detected excess / ending grievances | 0 / 0 | 0 / 0 | 0 / 0 | **0 / 0** |
| Ending whole-map aquatic food | 31,178.13 | 31,178.09 | 31,184.63 | 31,178.67 |
| Ending claimed aquatic food | 424.14 | 373.72 | 411.60 | 424.03 |
| Ending population | 143,555 | 149,798 | 144,047 | 148,277 |

The stock figures are endpoints after elapsed-time regeneration; accumulated
harvest is not expected to equal opening stock minus ending stock over 2,000
years. Terrain, capital, fishery selection and populations adapt after each turn,
so visitor demand and territorial footprint differ across arms. Open access
increases realized visitor use, closed access rejects it, and deliberate overuse
spends actual stock beyond its lawful share. The overuse arm is an explicit
policy choice, not spontaneous AI aggression.

**Grievance creation is not demonstrated by these native runs.** All 15,624 units
of excess remain undetected. The code requires both the harvest tile and the
responsible visitor's home camp to be visible. The profile's `VisionRadius=2` is
smaller than `MinimumCampSpacing=3`. Without additional owned-unit visibility,
foreign villages therefore cannot satisfy that identity condition, even where
the harvesting waters are visible. This protects hidden ownership, but leaves
ordinary village encounters unable to produce attributed grievances. Controlled
close-neighbor tests do not establish that normal placement can do so. Detection
needs a reviewed observable-identity rule; no hidden ownership was exposed or
vision range widened to manufacture a successful result.

Seed 11 has no visitor encounters under any policy: visitor fish, visitor forage,
excess and grievances all remain zero. Its small population/harvest differences
are not evidence for inter-village access effects. No policy arm produces
visitor grazing, consistent with the radius limitation above.

## Evidence, reproduction and limits

Committed evidence: [summary and provenance](Experiments/NeolithicSubsistenceNative-20261129-summary.json),
[100-year trajectories](Experiments/NeolithicSubsistenceNative-20261129-trajectories.csv),
and [original-camp endpoints](Experiments/NeolithicSubsistenceNative-20261129-original-camps.csv).
Raw endpoint saves and every-turn receipts remain under `TestResults/SubsistenceNative`.
The 219 focused assertions and 6,679 related annual-food/civic/fishing assertions
also pass after the preset correction. Build, documentation contract and whitespace
checks pass. The previous CI simulation suites passed; its whitespace failure was
four inherited Markdown hard breaks, now expressed without trailing spaces.

The driver writes every turn's physical fish/forage receipts, authorized/realized
visitor flows, dairy and slaughter records, tool production, work and discovery
events. Census snapshots every approximately 100 years include projected stocks,
local policies, technologies, staffing and original camp identities. Shared
physical pools are sampled through pure ecology projection. Endpoint stocks
must be compared on the same footprint: whole-map aquatic/land stocks are in the
summary; claimed-stock totals can change when territory changes. Daughters are
not matched across divergent arms merely because their numeric IDs coincide.

All **38/38** retained runs (10,146 native turns) pass normal invariants, pure census/Prepare fingerprints
and exact live-versus-saved next-turn continuation. The native driver rejects any
invalid intervention order; the summarizer also rejects runs with rejected orders
or mismatched checkpoint hashes. Early policy-harness trials with rejected orders
were discarded and are not evidence for policy effects.

Reproduction requires .NET 8 and Python with Matplotlib. From the repository root:

```sh
dotnet build -c Release Tools/CivicGovernanceSweep/Anthropocene.CivicGovernanceSweep.csproj
# Each output directory must be fresh; missing checkpoints are generated normally.
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll --subsistence-playthrough --seeds=11,23,47 --arms=prior,fishing,claims,net,dairy,full --output=TestResults/SubsistenceNative/a
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll --subsistence-playthrough --seeds=101,1729 --arms=prior,fishing,claims,net,dairy,full --output=TestResults/SubsistenceNative/b
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll --subsistence-playthrough --seeds=11 --arms=reserved,open,closed,overuse --output=TestResults/SubsistenceNative/policy-11
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll --subsistence-playthrough --seeds=101 --arms=reserved,open,closed,overuse --output=TestResults/SubsistenceNative/policy-101
python Tools/CivicGovernanceSweep/SummarizeSubsistencePlaythrough.py TestResults/SubsistenceNative/a TestResults/SubsistenceNative/b TestResults/SubsistenceNative/policy-11 TestResults/SubsistenceNative/policy-101 --require-runs=38
```

The saved historical checkpoint grant, five worlds and finite horizon limit
calibration claims. These are headless native playthroughs; Unity UI interaction
has not been exercised. The earlier fixed-stock/cadence and fixed-food-target
regressions remain separate evidence in [NeolithicSubsistence.md](NeolithicSubsistence.md).
