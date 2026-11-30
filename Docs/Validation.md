# Validation - September 25, 2026

## Food preservation — 30 November 2026

[Food preservation](FoodPreservation.md) passes all **78 registered headless
suites**, including **39 new assertions**, plus six native 80-founder
Archipelagos playthroughs over 2,000 years (1,020 turns). Sailing and growth-aware
mobility stay enabled in both arms; only preservation differs. All runs pass
invariants, occupancy/village spacing, zero rejected orders, pure census/Prepare
and exact live/save continuation. The reducer verifies receipts, route limits,
input/binary/final-save hashes and pre-mastery agreement. Disabled controls
exactly reproduce preceding Sailing-on endpoints.

Preservation emerges naturally around years 712–834 and is known by 119 endpoint
settlements, including 13 fishing villages with pottery support. Population
changes **−0.0152%**, fish **+0.0165%**, pot stock **−23.4486%**, and stored food
**+0.6911%**. Villages/mobile camps remain 312/84; civic bands remain 215/3/94.
No catch occurs beyond range three. These are descriptive results from three
paired seeds. Both Release builds and contract/whitespace checks pass. Unity
is unavailable on this host, so the inspector changes remain unverified there.
The final focused extension passes **42 preservation assertions**, adding
actual access-plan retention and immutable/current-stock preparation checks.

## Sailing on Archipelagos — 29 November 2026

The [Archipelagos follow-up](SailingArchipelagosValidation.md) completes six
additional matched native 80-founder, 2,000-year playthroughs (1,020 turns).
Fishing villages increase from five per Continents arm to 56 per Archipelagos
arm. Sailing changes aggregate population **1,208,685 → 1,207,832 (−0.071%)**,
resident fish +0.510% and fish per Fisher-year +0.781%. Villages change 310 →
312; the stratified count stays 94, with little civic distribution change.
One hundred settlements actually use Sailing and 15 harvest offshore, but 95%
of catch remains adjacent, offshore contributes 0.112%, and distance four/five
is unused. All six runs pass invariants, zero rejected orders, ordinary access
and route limits, occupancy/village spacing, census/Prepare purity and exact
live/save continuation. The reducer verifies matching hashes/dates, reconciles
receipts and confirms pre-mastery equivalence. The final harness builds; its
reducer retains earlier Continents results. Production code is unchanged, so
the existing integration suite results below remain the engine validation.
Three seeds are descriptive evidence; distant-water native balance and Unity
remain unverified. Full integration evidence now comprises 12 runs/2,056 turns.

## Sailing above the subsistence integration — 29 November 2026

[The Sailing integration](SailingSubsistenceIntegration.md) combines PR47 with
PR54 and completes six matched native 80-founder, 2,000-year playthroughs
(1,036 turns). Both arms enable growth-aware mobility; only Sailing differs
within the same executable. All runs pass invariants, zero rejected orders,
ordinary access and route limits, occupancy/village spacing, census/Prepare
purity and live/save continuation. All 77 integrated headless suites pass;
the final inspector follow-up passes 341 focused assertions.

Sailing changes population **1,420,690 → 1,408,268 (−0.87%)**, almost entirely
seed 47 (−2.84%); the other seeds differ by +14 and +3 people. Village counts
change 349 → 348 and median residents 3,061 → 3,060. Fish per Fisher-year rises
0.37%, total fish is effectively unchanged, and three settlements actually
harvest 1,429 offshore food units. No native catch occurs beyond distance three.
Village civic complexity and stratification distributions change little.
PR47's other corrections separately change population −1.98% versus old PR54;
that must not be attributed to Sailing. This limited Continents sample does
not establish statistical significance or Archipelagos balance. Unity remains
unverified; feature gates stay opt-in.

## Optional camp growth planning — 29 November 2026

[The camp growth audit](CampGrowthMobilityValidation.md) completes three matched
80-founder, 2,000-year native pairs and one matched 200-year mature continuation:
eight playthroughs, 1,098 ordinary turns, with eight independent final-source
replays matching recorded live comparators. All pass invariants, zero rejected
orders, pure observation/planning and saved continuation. All 75 registered
headless suites pass, including 44 new camp-growth assertions.

The model compares shared food/pasture, visible two-step destinations, unknown
catchment priors and relocation costs. Aggregate fresh-world population falls
1,797,637 → 1,449,439 (−19.37%) against the already spacing-revised controls.
Immediate consecutive-turn returns fall 204 → 14, but the fraction of mobile
camps within two tiles of a village rises 76.38% → 78.22%. Most established
camps remain stationary in the mature continuation. It is an opt-in experiment,
off in opening profiles, not an expansion fix. Schema 27 exports the filtered
prospects. The report records executable provenance, scale timings and limits.

## Native 80-founder subsistence playthroughs — 29 November 2026

[The 80-founder audit](NeolithicSubsistence80Tribes.md) completes seven native
2,000-year AI → Prepare → Resolve playthroughs / 1,208 turns on Standard
1024×512 Continents: three identical-start original/revised pairs and a seed-11
spacing-only continuation. All begin at turn one with 80 independent societies
and 1,920 people, without historical checkpoints or added grants.

Aggregate endpoint population is **43,431,103 → 1,797,637 (−95.86%)**, with
10,427 → 557 fissions and all 80 founding societies represented in every run.
Spacing alone nearly reproduces the combined seed-11 endpoint, isolating that
world's expansion effect to placement, promotion and civic-exit changes.
Village separation holds throughout the revised histories. Visitor pasture
forage rises from zero to 2,488,981 units; all 216.70 units of revised visitor
fish are identified. Ordinary harvest stays within authorization, but no
deliberate breach occurs. Netmaking emerges in two of three revised worlds;
actual per-gear material costs halve, and matched seed-11 crafting labor falls
20%. Dairying emerges in all three.

All simulation endpoints pass invariants, zero rejected orders and census/Prepare
purity. Six original live/save continuation checks pass. The largest control
writes its completed save and then exhausts memory during two-world validation.
Two independent one-world replays recover the same next-turn fingerprint; the
original live comparator and timing totals remain unavailable. This is recorded
explicitly in the [recovery evidence](Experiments/NeolithicSubsistence80-20261129-recovery.json).
The harness now persists pending metrics and compares sequentially; its repaired
live/save path passes on a completed seed-11 save. All 74 registered headless
suites pass. Unity compilation and interactive layout remain unverified.

## Camp proximity, fishing attribution and net-chain revision — 29 November 2026

[The revised native audit](NeolithicSubsistenceRevision.md) records 37 additional
AI → Prepare → Resolve playthroughs (8,784 turns), with zero rejected orders,
invariants, pure observation/planning and exact saved continuation. Camps can
neighbor camps/villages, while village promotion retains three-tile spacing.
Actual visitor grazing reaches 144,858 units in the five-world combined histories;
combined population falls 5.14% to 442,401. Visible actual fishing-party harvest
now identifies resident, hunter and passive paths: all 15,624 units of excess in
the matched detection test become attributed without changing physical outcomes.
Five 201-year continuations of a naturally established grazing encounter show
closed access blocking all visitor forage, and an explicit closed-policy breach
producing 16,463 units of harvest and observed pasture grievance. Native net
production uses half the inputs and 20% less craft labor per unit, but the wider
supply chain still does not realize its theoretical Fisher labor saving.
Twenty relevant suites pass 57,452 assertions; Unity UI remains untested here.
The older results below describe the prior rules and remain historical evidence.


## Native subsistence playthroughs — 29 November 2026

[The native audit](NeolithicSubsistencePlaythrough.md) completes 38 matched
2,000-year AI playthroughs / 10,146 ordinary turns: six feature arms across five
worlds plus four policy arms in two worlds. All pass invariants, census/Prepare
purity, zero rejected orders and exact saved continuation. Five controls reproduce
PR #53's published village populations and civic coordinates. Dairying raises
food per Herder-year 24.0%; Netmaking raises catch 6.2% but raises Fisher labor
32.3%, lowering food per Fisher-year 19.7%. Native visitor fishing is exercised,
including zero harvest under closed access and 15,624 units of deliberate excess.
None of that excess is detected. Radius-one pasture versus three-tile camp spacing
prevents visitor grazing; two-tile vision plus required home-camp identification
prevents ordinary village detection without additional owned-unit visibility.
These are gameplay limitations, not validated successes. Both experimental
presets now enable the resident-Fishing prerequisites they need for Netmaking.


## Neolithic subsistence — 29 November 2026

[NeolithicSubsistence.md](NeolithicSubsistence.md) records the PR #53 follow-up:
219 focused assertions, 17 existing regression suites, 12 controlled eight-turn
mixed-village runs with exact save continuation, scalar/reversed-four-worker replay,
and 80/320/10,000-village preparation measurements. Fish and pasture both pass the
100-stock/70%-home/two-20-demand-visitors => 15-each witness, zero/closed/unclaimed
access, shared territory, actual overuse/detection, carried rights and renewing-stock
subdivision checks. Netmaking earns discovery through actual useful craft; dairy
through useful managed output at Close.

At fixed target, two equipped net Fishers match three ordinary equipped Fishers.
The dairy fixture produces 85.17 food with 14 animals/seven Herders versus 81.11
with 20 animals/eight Herders, charges 1.4 milking worker-years, and slaughters none.
Controlled reserved access leaves 251.18 fish after eight turns versus 0.66 under
open access; deliberate overuse leaves 0.44 and accumulates 1,382.68 observed excess.
These are synthetic comparisons, not natural-world balance evidence. Unity import,
compilation and interactive controls remain unverified because no editor is installed.
Machine-readable [evidence](Experiments/NeolithicSubsistence-20261129-summary.json)
includes complete per-turn receipts, workforce, stocks, grievances and scale results.

## Field domestication — 6 November 2026

The approved update uses detection/contact distances of 12/6 shortest
traversable-land steps and supports goats, wild cattle (aurochs), camels and
horses. The focused suite passes 114 assertions, including barriers, detours,
wrapping, saved ranges/species, conservation and scalar/four-worker replay.
All 64 fixed suites and the three-seed/Standard/80/geography checks passed.
The matched six-world, 96×48/8-founder/30-turn (600-year) sample acquired herds
for 16/48 agricultural village Societies at six contact turns, versus 10/48
with old 6/2 ranges on the same expanded-species worlds. Five contact turns
produced 19/47; village denominators can differ with later village formation.
The previous goat-only 9/47 result covered 29 completed turns / 580 years
(the earlier 600-year description was an off-by-one report), and is not a
matched comparison to changed herd generation. The harness now records actual
completed turns and elapsed years explicitly. Full mechanics, 480 controlled approach
runs, performance measurements and the wild-mortality limitation are in
[FieldDomestication.md](FieldDomestication.md). No manual Unity UI test is claimed.

> Current demographic annotation (15 October 2026): new worlds now use the
> versioned physical birth/death model while QoL remains welfare. Native kernel,
> conservation, migration/fission attribution and benchmark evidence—and the
> explicit NO-GO caused by unsustained endogenous textile recovery and missing
> learned-policy comparison—are in
> [DemographyQoLValidation-v1.1.md](DemographyQoLValidation-v1.1.md). Historical
> QoL-mortality results below apply only to `LegacyQoLNetGrowth`.

> Current-contract annotation (27 September 2026): Scope note: historical assertion counts, gameplay populations and test dispositions below apply to their named revision/configuration/cohort. They do not establish the new #33 25-post-discovery craft-chain requirement. Current accepted ordering locks all prior-cohort needs and uses one analytical horizon; historical post-growth Fabric, seasonal-economic and land-damage rules are superseded. See [CurrentSimulationContract.md](CurrentSimulationContract.md).

The current analytical turn-horizon validation and its known ecological
calibration gap are in [TurnHorizonPerformanceAudit.md](TurnHorizonPerformanceAudit.md).
The seasonal comparisons below document earlier checkpoints.
The destination-aware mobile-husbandry implementation, animal-growth water
diagnosis, agricultural-continuity sweep, and matched timing results are in
[MobileHusbandryValidation.md](MobileHusbandryValidation.md).
The shipped biomass/access/field-effort defaults and three Standard/80 route
population, herd, and specialty distributions are in
[AgricultureHusbandryPlaytests.md](AgricultureHusbandryPlaytests.md).

## Topography and ruggedness — 18 October 2026

The continuous-height player overlay and radius-four residual-RMS ruggedness
implementation, fog boundary, cache/storage contract, focused checks, measured
Standard/Continents/11 cost, capture route, and outstanding Unity visual gate are
recorded in [TopographyAndRuggedness.md](TopographyAndRuggedness.md). The derived
cache is absent from saves and fingerprints; no elevation, drainage, ecology,
placement, movement, or turn rule is changed.

Windows follow-up, 6 November 2026: code revision `5fa5a1b` fixes the Unity
capture compile error and clipped Ruggedness label, and uses biome ground art
at every relief. Unity 6000.5.10f1 build, 31 EditMode tests and all nine real
captures at 1280 x 800 passed. See the linked follow-up for provenance, partial
knowledge differences and the remaining acceptance limits; the PR stays draft.

## Demographic structure — 2 October 2026

The QoL correction, independent Light Housing parameters and bounded specialist-scale helper are covered by 678 QoL-mortality assertions and 22 focused demographic-structure assertions. The latter verify independent fixed/tent decay, configurable Animal Fabric and construction inputs, Craftsperson and Gatherer fallbacks, matching-task-only specialist qualification, monotonic saturation, material-extraction parity, forecast/resolver agreement, and missing-field migration. Nonzero specialist scaling is exercised explicitly; the rejected calibration remains disabled in new-world defaults.

The complete fixed headless suite passed with zero benchmark seeds and three lanes, including scalar/2/4-worker and reordered replay, 627 fission, 659 pastoral craft, 1,687 herd-labour, 747 shared-allocation, 86,746 value-fulfilment and 192 production-order assertions. The controlled 35-run, 50-turn sweep and its checked-in CSV/JSON/SVG artifacts are documented in [DemographicStructureCalibration.md](DemographicStructureCalibration.md). The sweep rejects the overall calibration even though the mechanisms and compatibility checks pass: pastoralism is sustainable, but the controlled agricultural settlement becomes goods/QoL limited before fission and does not acquire the intended population advantage. No ecological or yield constants were changed.

## Fission (WP10a) — 30 September 2026

`FissionChecks.cs` (490 assertions; 368 in WP10a) covers the policy levers (exact tables and integer daughter
sizes for 0-3,000 residents), the expected-gain push (closed-form cohesion gain per regime and policy, housing
relief and its weight, the Q = 0 fallback, daughter check and margin, per-policy thresholds, search fraction), the
analytic onset calibration per regime and policy against the design table, destination order, inheritance of
opening status and the opening ending on the same turn with fission on, the cached destination (lazy search, persistence without reranking,
regime/occupation/spacing invalidation), Paleolithic vision-only and Neolithic explored-tile knowledge,
every ledger conserved across a fission (people, typed food, all inventory fields, fractional progress,
herds, hunters, fixed Housing, fields), daughters smaller than parents, copied knowledge and practice,
lineage and derived sibling affinity, no site or no viability means no fission, spacing including
same-turn conflicts, bounded search counts, policy orders, owner-only observations, new player slots,
save continuation and older-save loading, and scalar versus reversed 4-worker replay with reordered
collections (crowded six-camp and sparse three-camp chains over six to nine turns, plus a generated
world). WP10a's seed-53 four-tribe fixtures moved the opening from turn 9 to 12 because Paleolithic daughters
held `Finished` open; since WP10c `Finished` ignores daughters and the opening ends on the same turn with
fission on and off (also in five Standard/80 worlds). Measured behaviour, including the finding that housing
relief keeps agricultural splits small under the specified rule: [Fission.md](Fission.md).

## Exact Neolithic cache validation

The Options 1/5 offshoot at `b5d98d7` preserves the seasonal model while reusing cultivation scores and seasonal preparation buffers. The full fixed headless suite passed, including 6,175 new differential allocator assertions. Scalar/two/four-worker fingerprints matched through 37 resolutions, with 25 post-opening turns, reversed collections/partitions and partial seasonal boundaries. The final focused economy suite also passed after adding midpoint save restoration for both worker worlds. The baseline and candidate completed all 20 quick transition cases with byte-identical trajectory files. Separate 80/320-tribe runs matched baseline fingerprints through all 25 post-opening turns; final scalar/four-worker opening scale audits passed 10/11 resolutions and initial/final save restoration. Unity 6000.5.10f1 EditMode passed 29/29. The throughput target was missed, and a repeatable final-turn slowdown remains unresolved; the measured evidence, scope and limitations are recorded in [NeolithicOptions15Validation.md](NeolithicOptions15Validation.md).

## Prepared turn and prior-cohort resolution

Turn preparation now fixes economic intents and food, material and goods needs from the population present at the boundary. Production, consumption, reserves and QoL use that cohort; starvation losses and births commit after production and storage. This is the accepted behavioral baseline and the normative phase order is in [TurnResolutionPasses.md](TurnResolutionPasses.md). The saved automation and recipe rules remain the same. This supersedes the historical post-growth Fabric description later in this document. Focused economy checks passed 101 demand automation, 275 Neolithic realignment, 210 husbandry and 539 pastoral craft assertions, alongside conservation checks and scalar/two-worker/four-worker/reordered replay. Standard/80 and benchmark-only 320 scale runs completed their natural openings with exact worker and save-continuation fingerprints; 320 final load required a bounded 512 MiB metadata allowance because its agricultural history exceeded the former 128 MiB guard. The save format is unchanged.

The paired 96×48/4-player Continents seeds 1, 2, 3, 11 and 42 pass the former relative ±2% population, prior-cohort-weighted QoL and realized-food comparison at each compared turn. Quick 20-case Neolithic transition traces match exactly when the planner search is reduced from twelve to six probes while retaining seasonal barriers. Isolated unmodified-branch comparisons exceeded ±2% where the former planner sized goods for predicted newborns and QoL used ending population. Those historical mismatches remain diagnostic evidence, not an acceptance gate for the chosen prior-cohort baseline. Annual and half-year agricultural outer barriers also failed the isolated comparison. Future parallel-only work must match this accepted baseline exactly. The exact mismatches and the still-open matched Standard performance failure are recorded in [Performance.md](Performance.md). No Unity player or EditMode run was part of this mechanics change.

## Issue #18 live husbandry matrix

[NeolithicHusbandryValidation.md](NeolithicHusbandryValidation.md) records the
25-generation live b=.40–.80 husbandry matrix, finite generated-range support
probes, fixed-forage and chronology controls, full conservation evidence, and
scalar/reversed/save replay. It measures live map and ecology limitations without
retuning the first-pass husbandry calibration.

## Issue #14 Paleo→Agriculture transition matrix

[NeolithicTransitionValidation.md](NeolithicTransitionValidation.md) records the
20-case, activity-driven Paleo→Agriculture matrix on the stabilized agricultural
branch. It distinguishes controlled generated-site/fixed-settlement fixtures from
ordinary mobile-policy rows, reports actual movement and finite eight-generation
Paleo-support estimates, and preserves raw food/material/ecology conservation
evidence. The report measures the observed late food-flow deficits and material
constraints without retuning production or ecology constants.

## Issue #6 ecological Wood support

Wood now follows the authoritative ecology timeline. Capacity is its generated
source quantity times LandCondition and the ordinal current/natural vegetation
fraction; recovery integrates toward that changing support, using the existing
recovery coefficient. Sparse source state commits beside existing ecology commits.
Queries remain pure and quiet-cycle ecological projection arithmetic is unchanged.
Instant conversion loss is reported separately from the extraction receipt.
Older sources behind the saved ecological clock are capped at that boundary;
unrecorded historical recovery is not reconstructed. Stone/Clay and save layouts
are unchanged.

Astra independently passed the full fixed headless suite (`Seeds=0`) on both the
pre-change baseline and final implementation, including 8,948 geology assertions,
all geography/aquatic/start/preset checks, 12-resolution scalar/2/4-worker replay,
and the affected economy suites: 21 Wood, 37 Housing, 271 Neolithic, 87 automation,
58 production-tool, 45 field-tool, 1,149 planner and 12 chronology assertions.
Separate probes passed 84 boundary, recovery, capacity, genuine old-save,
conversion-loss and active-source replay assertions. Eight actual extraction turns
matched scalar/four-worker/save continuation with reversed source order, normalized
for fingerprint comparison. Another 72 cases matched an independent numerical
integration, including zero/equal rates. The depleted-source 30-day recovery probe
measured 1.025289 Wood on healthy land versus 0.034176 on degraded Low vegetation;
Stone and Clay exactly matched the earlier finite-source baseline.

Review corrected the proposed recover-to-original-quantity clamp, equal-clock
capacity handling and quiet-cycle consistency before integration, and strengthened
nonzero conversion-loss coverage. No gameplay constants were retuned. Evidence is
retained under ignored `TestResults/Issue20/`, including the full before/after logs.

## Issue #8 residual Housing materials

Housing uses the residual inventory-plus-reachable-source Wood:Clay ratio after
current feasible non-substitutable recipe inputs are reserved. Gathering applies
the physical stockpile horizon afterward; it does not reserve future inputs a
second time. Housing consumes exactly one total material unit per output, with
fallback limited to unreserved inventory. The turn-local plan changes no saved
inventory or ecology authority.

Independent final verification passed 37 Housing, 271 Neolithic, 87 automation,
58 manufacturing-tool, 45 field-tool, 1,149 planner and 12 mixed-phase assertions,
plus 59/82 milestone, 25 ecology, 10 agent checks and 12-resolution scalar/2/4-worker
and reordered replay. Astra's separate probes cover source-aware ratios, atomic
debits, earlier/later direct recipes, priority-preserving replacement demand,
zero/partial residuals and planner/gatherer/resolver agreement. Sixteen resolved
Housing turns passed 48 material-ledger assertions and save/reordered continuation
comparisons (collection order normalized before fingerprint comparison).

The 1,944-case manufacturing matrix passed 11,725 assertions. The 576-case Fabric
sweep had zero continuation mismatches; maximum food-balance and discard residuals
were `2.201e-10` and `1.237e-10`. Review caught missing later-input reservations,
labor priority reordering, duplicate planner reservation, and loss of later-role
staffing. All were corrected before integration, including a regression requiring
two Craftspersons to realize 21 Pots after Housing. No balance constants changed.
Evidence is retained under ignored `TestResults/Issue20/`.

## Issue #7 physical reserve horizons

Material and finished-goods reserve horizons now use years, with 20-year defaults.
Material planning and gathering add the physical horizon at the current production
rate; Fabric adds its horizon to current-duration consumption. Astra's 24 paired
20-year economy cases exactly matched the pre-conversion outputs. Independent
gather/produce probes passed 100 assertions across five durations (1, 5, 10, 20,
40 years) and four reserve horizons (0, 7.5, 20, 40 years), conserving material and
leaving equal residual reserves at equal annual production rates.

Ten genuine pre-conversion saves passed 24 migration assertions: zero/fractional/
nondefault values survive, legacy material turns use the saved actual turn length,
and legacy Fabric turns use the saved reference length. The four initial fixtures
also passed exact save round trips and deterministic continuation. The independent
economy suite passed 271 Neolithic, 87 automation, 58 manufacturing-tool, 45 field,
1,149 planner and 12 phase assertions, plus 59/82 milestone, 25 ecology, 10 agent
checks and 12-resolution scalar/2/4-worker/reordered replay. The sweep project
compiled successfully; no balance sweep or Unity UI rerun was needed for this unit
conversion. Evidence is retained under ignored `TestResults/Issue20/`.

## Issue #5 Stone Farm Tool field work

Stone Farm Tools apply the `.45/.40` supported-intensity ratio squared
(`1.265625`) only to covered maintenance and expansion work. Maintenance has
first claim on the turn-start inventory. Consumption follows realized covered
farmer-years divided by 20; idle stock and blocked expansion consume nothing.
Physical cultivation capital remains authoritative. Tools can fund more actual
expansion and therefore higher persisted q, but do not directly multiply harvest
or ecological regeneration. Newly manufactured tools serve later work.

Independent final verification passed 257 Neolithic, 87 automation, 58 production
tool, 45 field-tool, 1,149 planner, and 12 production-phase assertions. The affected
economy suite also passed 59 milestone-two, 82 milestone-three, 25 ecology and 10
agent-contract assertions, plus scalar/2/4-worker and reordered replay through 12
resolutions. The planner checks cover 540 workforce/stock/material combinations,
useful replacement, priority ordering, scarce sources and an eight-turn bootstrap
with exact save continuation and food conservation.

Astra's separate probes passed 667 field-work assertions, eight replacement and
eight forecast/migration assertions, and the near-cap expansion case. All 64
zero-Farm-Tool scenarios exactly matched the pre-issue baseline. The 576-case
Fabric sweep had zero continuation mismatches; maximum food-balance and discard
residuals were respectively `2.201e-10` and `1.237e-10`. The mixed Farm Tool/Cloth
regression preserves the 8,000-food operating reserve after field wear, growth and
manufacturing; separate phase flags prevent forecasting field wear twice while
still accounting for the later Pot depreciation. The existing 1,944-case
manufacturing matrix also passed 11,725 assertions on the unchanged production
debit core. These are contract and conservation checks, not the natural-transition
balance matrix scheduled for issue #14. Evidence is in ignored
`TestResults/Issue20/`.

Unity 6000.5.10f1 EditMode passed 28/28 and the Windows build succeeded. The
five-frame Neolithic player smoke passed queued-intent purity, real E growth,
Fabric debit, exact isolated save/load and two-turn automation continuation.
Astra inspected the queued, restored and completed Economy captures: the Farm
Tool forecast, inventory and labor-effect explanation remain readable. This is
automated player verification, not a human usability test.

## Issue #4 additive Pot storage

Pots add `PotStorageFoodPerUnit=80` absolute food capacity to the existing natural
storage cap. The target uses the existing desired reserve policy and fills only the
gap beyond natural storage; natural capacity follows linked population, while the
desired camp reserve follows residents plus connected hunters. Pot inventory retains
`1-PotDecayPerReferenceTurn` exponentially over `ReferenceTurnYears` and generates
replacement demand once per resolved duration before useful material gathering and
production. Planned Pots do not raise the end-of-turn cap until they are realized.
The final focused run passed 257 Neolithic, 87 automation, and 58 tool-consumption
assertions. Tracked regressions cover the 250-person/125-Pot fixture, connected and
disconnected hunters, projected residents, additive capacity, duration partitioning,
once-only replacement/material demand, blocked production, fractional save/load,
legacy missing configuration fields, and legitimate zero decay. Independent Astra
probes passed 80 assertions, including a genuine pre-field save, realized new Pots
versus blocked production at the final storage cap, full food conservation, and
actual one-20-year versus two-10-year resolutions. The affected economy suite passed
59 milestone-two, 82 milestone-three, 25 ecology, 10 agent-contract assertions and
12-resolution scalar/2/4-worker and reordered replay. Unity EditMode passed 28/28.
The Windows build succeeded; its five-frame Neolithic player smoke passed queued
intent purity, real field expansion, needs accounting, exact save/load, and saved
two-turn automation continuation. Astra inspected queued, restored, and completed
inspector captures for the derived Pot target and actual storage display. This is
automated UI verification, not a human usability or natural-transition balance test.
Evidence is retained under ignored `TestResults/Issue20/`.

## Issue #3 realized-output tool consumption

The issue #3 implementation keeps `EconomicLaborPlan.EquipmentTarget` as a worker staffing reservation while replacing permanent worker-time coverage with physical output capacity. Hand Tools support one finished unit each, Regular/Improved Tools support four, and the shared planner/resolver budget debits only realized useful production. Production receipts record fractional Hand Tool and Regular Tool consumption; Copper remains a legacy coverage hook without an invented durability multiplier. Focused capacity, material, labor, blocked/idle, shared-grade, replacement-demand, lifecycle, determinism, and save-continuation probes passed. The final focused run passed 231 Neolithic and 87 automation assertions plus 58 named tool-consumption regressions; the broader economy run passed 59 milestone-two, 82 milestone-three, 25 ecology, 10 agent-contract, 12-resolution scalar/2/4-worker replay, and the same focused checks. Independent `ToolReview` passed 1,944 recipe/capacity/material/labor/demand/duration cases with 11,725 assertions, plus lifecycle conservation and exact save continuation for sourced and unsourced runs. Logs are retained under ignored `TestResults/Issue20/`.

## Saved Neolithic demand automation — September 22, 2026

Current behavior and reproducible measurements are in [EconomicAutomation.md](EconomicAutomation.md) and [NeolithicAutomationResults.md](NeolithicAutomationResults.md). The earlier automation measurements used revision `abe3e685ea17dda4ee3cf19b8e6c8fa837fe53b8`; the current focused validation uses Issue #2 revision `346281508a2777862b87bee657bf462f879041f5` after foundation commit `ab54ecf090ad89e56897cba2b4dbfc94b017f8e3`.

Issue #2 post-growth Fabric coupling is implemented in commit `346281508a2777862b87bee657bf462f879041f5`. Growth feasibility uses the resulting integer camp residents for Fabric demand, preserves the fractional growth remainder as progress, keeps current-turn connected-hunting income separate from pre-turn stock, and leaves Fabric plant feedstock outside the birth budget. The resolver still treats realized ecological receipts and stockpiles as authoritative when forecasts meet seasonal or shared-source contention.

- The terrestrial-farmer correction keeps `Cultivation` claims on land tiles while preserving passive Lake/Shallows gathering and zero discarded inventory. The focused Neolithic suite covers the three aquatic terrain cases and shared transfer accounting.

- Final focused headless pass after Issue #2: the build succeeded with the bundled .NET toolchain, then `Tools/Headless/bin/issue2-luna-doc/Anthropocene.Headless.dll --neolithic-only` exited 0 with **217 Neolithic and 87 automation assertions** (`TestResults/Issue20/luna-doc-build.log`, `luna-doc-neolithic.log`). `--economy-only` exited 0 with **59 milestone-two, 82 milestone-three, 25 ecology, 10 agent-contract, and 12-resolution scalar/2/4-worker replay assertions**, followed by the same 217/87 focused checks (`luna-doc-economy.log`). The new regressions cover zero-reserve positive growth, integer post-growth Fabric demand, connected hunters, fractional remainder, stale prior-turn income, stock buffers, no Fabric-funded births, conservation and deterministic continuation. No worldgen calibration changed.
- Pre-queue Unity evidence (not rerun for Issues #1/#2): 28/28 EditMode tests passed and the Windows player build succeeded. Automated player verification checked ordinary validated intent submission without live mutation, E growth, Fabric inventory debit, no Irrigation grant, exact isolated save/load and two-turn automation continuing through load without resubmission. All five captures exist and were visually inspected. This was not a human usability playtest; normal user save slots were not touched.
- Pre-queue automation measurements: 168 runs / 4,200 twenty-year generation records completed with zero resolver errors, source/recipe conservation failures or workforce violations. All 75 independently replayed baseline generation records match exactly. Baseline configuration hash matches the prior sweep. Four rows have numerical food-discard residuals above 1e-6, with maximum 1.6023550415411592e-6 Food (at most 2.1400654500575367e-11 of harvest); they remain explicitly reported diagnostic flags. These sweeps were not rerun for Issues #1/#2; Issue #14 will measure the integrated economy.
- Seed-11 river reference: population 250 to 942 over 500 years, zero deaths, full needs, 2.25% productive craft work, approximately 100% farmer food attribution, Weaving/Construction at year 40. Food-poor open fixtures remain constrained and can lose population. This is neither a random global sample nor historical validation.

Evidence: ignored `TestResults/NeolithicAutomation-Validated`, `NeolithicAutomation-Validated-Replay`, `Automation-Unity/tests-final.xml`, `Automation-Unity/build-final.log`, and `Automation-Unity/Player-final`. Raw JSON/JSONL, configuration snapshots, summaries and replay are packaged by `Tools/NeolithicSweeps/SummarizeAutomation.py`; generated evidence/builds are deliberately not committed. Global source-reservation optimization and all explicitly deferred later-era systems remain out of scope.

## Neolithic realignment — September 20, 2026

The subsequent [coupled sweep report](NeolithicSweepResults.md) separates recipe
contract checks from 500-year economy balance. Revised craft labor rates agree
with the design, but default allocation can starve tool bootstrap and does not
adopt unlocked specialists. A roughly 0.000160652-Food discard residual also
appears outside the original zero-waste fixture. No gameplay retuning was made
as part of that measurement pass.

See [NeolithicRealignment.md](NeolithicRealignment.md#verification-and-boundaries)
for the source hierarchy, replacement architecture, 202 focused acceptance
assertions, five-generation deterministic economic smoke, successful full
three-seed regression, 26/26 Unity EditMode tests, and explicit deferred systems.
The final focused economic regression includes scalar/2/4-worker comparisons
and exact save/reload continuation. Historical balance numbers below remain
Paleolithic measurements, not Neolithic balance claims.

Current mechanics: [EcologyFoundation.md](EcologyFoundation.md). Windows x64, Unity **6000.5.10f1**, bundled .NET **8.0.318**. Earlier results are preserved in [Validation-Milestone3.md](Validation-Milestone3.md); they are not current balance measurements.

Current production tuning now allocates food to current-population consumption, full operating-reserve refill and then growth; removes the additional successful-hunt experience bonus; and exposes 25% of newly generated Shallows biomass as Paleolithic human food while preserving total biomass and lake/Ocean shares. Land-adjacent Shallows cannot upwell; existing upwelling multipliers apply only to outer-shelf Shallows with no adjacent land. The experimental calibration harness and its additional reporting/tests were intentionally not promoted to `main`.

## Geological resource generation — September 18

### Richer early mineral pools and separate deep reserves

The production preset now supplies approximately **100× historical early-accessible mineral quantities**, plus **50× that enlarged amount in deep reserves**: about **1.96%** early accessible. Schema 4/resource generator 3 persist exact per-material pools; older saves retain their layouts. Five Standard worlds/400 tribes, all 37 global mineral pools, 40,046 geometry checks, 145,606 reference comparisons and all five exact save round trips pass. The focused suite passes **6,518 geology assertions** plus core and worker replay checks; the 2048×1024/80-tribe production round trip passes at 33.66 MiB packed resources. **26/26 Unity tests** and atlas accounting pass. The 44 accessible/geography/Wood map comparisons are identical with the deep multiplier toggled. Source `db69f0a` rebuilt successfully into `Builds/GeologicalResources`; all **78 actual player resource captures** passed state/fog preservation, and selected overlays were inspected. Results, limitations and reproduction are in [ResourceRichness.md](ResourceRichness.md). Stock increased; encounter geography did not.

### Resource access from spawned tribes

A read-only audit of **five Standard worlds × 80 tribes** (Continents 11/42/1729, Pangaea 42, Archipelagos 42; default 100,000 cap) retained all world fingerprints. Independent camp-origin checks passed **3,246 comparisons**. Nearby Stone/Clay/Wood are broadly available; Copper/Tin access is much less common, especially when excluding traces or requiring land connectivity. Methodology, all 13 materials, quantity thresholds, per-world results and reproduction commands are in [SpawnResourceAccess.md](SpawnResourceAccess.md). No simulation settings changed.

### Configurable quantity caps

`MaximumQuantity` now accepts 1,000 through the signed integer limit, with **100,000 unchanged as the default**. Player configuration and a command-line override expose it; the atlas exporter has the same option. Larger caps use resource schema 3 with a saved surface unit while keeping the existing two-byte surface rasters. Generator 2 and all discovery/access rules remain unchanged.

- **118 geology checks pass**. Added cases use caps 1,006, 250,000, 1,000,000 and 2,147,483,647, verifying bounded stocks, unchanged core geography and body placement, scaled Wood capacity and exact save/load. Invalid saved units and larger caps labelled as legacy schemas are rejected. The three original default resource fingerprints still match.
- Real schema-1 and schema-2 Continents/42 saves match their original export-manifest resource fingerprints before and after save/load.
- **25/25 Unity tests pass** (10.00 seconds), including JSON configuration/default preservation and resource heatmap scaling. A complete Continents/42/96×48/4 export at one million succeeds with schema 3 and a 16-unit surface quantum.
- The separate Windows build from **1d8efd8** succeeds. Its **Standard/Archipelagos/42/80** GUI run with `--anthropocene-resource-maximum 1000000` passes all six preview layers, unchanged state/fog and turn two (30 people). The inspected resource frame shows the one-million legend and 974,528 Stone units at the selected tile. All seven non-resource atlas/gameplay captures are byte-identical to the earlier 100,000-cap run. This is automated actual-player rendering and image review; no user save slot was used.

Evidence is ignored under `TestResults/ResourceLimits`: `headless.log`, `legacy.log`, `EditMode.xml`, `atlas.log`, `Atlas/`, `Build.log` and `PlayerAtlas/`. Previous full core/replay and large-world audits below remain the baseline; this change adds no terrain or economy behavior.

### Modular generation and tuning refactor

This refactor separates provinces, deposit creation, footprints/share allocation, surface stocks, placer transport and opportunity audits. `ResourceGenerationOptions` now contains four validated tuning groups. Default behavior, resource schema/generator 2 and core generator 11 remain unchanged.

- An independent runner compiled the pre-refactor source from **a18f964** and the revised source separately. All **27 cases** match exactly for full/core/resource fingerprints, every player's observation and saved-world restoration. The 24 smaller cases also match after one held-order turn and its save continuation. Cases cover six 96×48 seeds in each shape, one 1024×512/80-tribe world per shape, and six 256×128 variants of the existing resource options.
- An independent probe checks all **58 tuning fields** for configuration-hash coverage, invariant-culture formatting, independent defaults and rejection of nonfinite floating-point values. Two preserved version-1 Continents saves (42 and 1729) retain exact resource fingerprints through save/load.
- The **437 core assertions**, **89 geology assertions** and scalar-versus-2/4-worker replay across **12 resolutions** pass. Eighteen small-world resource audits and the **2048×1024 Archipelagos/42/80** resource audit pass. The large world retains 426 bodies and 25.63 MiB packed resource data; collected heap is 918.39 MiB, and its resource fingerprint survives the full save round trip. The measured overlay was 648 ms; concurrent validation makes this unsuitable for a speed comparison.
- **24/24 Unity EditMode tests pass** (11.64 seconds), including resource-preview accounting and state/observation purity.
- The separate Windows player was rebuilt from **afbc0c2** in `Builds/GeologicalResources`. The actual **Standard/Archipelagos/42/80** atlas check passed all six preview layers, unchanged fingerprint/fog (19 observed tiles), return to normal play and turn two with 30 people. Eight captures were produced; the resource overlay and turn-two view were inspected. This is automated player execution and image review, not physical mouse/keyboard testing. The normal save slot was not used.

Evidence is ignored under `TestResults/ResourceRefactor`: the preserved `BeforeSource`, comparison runner, `before.json`, `after.json`, `comparison.log`, `tuning-probe.log`, `headless.log`, `geology-final.log`, `audit.log`, `EditMode.xml`, `Build.log` and `PlayerAtlas/`. These checks establish default equivalence and extensibility; they are not a claim of faster generation or changed gameplay balance.

### Broader occurrences and rich cores — resource generator 2

The requested distribution change adds sparse low-quantity fields across eligible land geology, more primary copper/tin occurrences, centrally concentrated solid deposits and source-funded placer reaches. It applies to 23 land-solid profiles. Surface Stone/Clay/Wood, fuel/reservoir systems, discovery requirements, accessibility fractions and the opening economy are unchanged. Resource schema/generator are now 2; schema/generator-1 worlds preserve their original byte layout, quantities and fingerprint on save/load.

Six matched **Continents / 1024×512 / 80-tribe** seeds (**1, 2, 3, 11, 42, 1729**) give the following arithmetic means. Coverage counts land tiles with any positive material; totals include offshore deposits. Shared body/component stocks are counted once.

| Material | Previous land coverage | Revised land coverage | Previous mean world total | Revised mean world total | Revised mean accessible |
| --- | ---: | ---: | ---: | ---: | ---: |
| Copper | 1.375% | 6.50% | 467,885 | 649,982 | 36,782 |
| Tin | 0.064% | 1.16% | 94,363 | 282,820 | 17,160 |
| Clay | 32.35% | 32.67% | 4.089B | 4.089B | 4.089B |
| Stone | 83.93% | 83.93% | 11.494B | 11.494B | 11.494B |
| Wood | 94.04% | 94.04% | 8.732B | 8.732B | 2.183B |

Scattered fields hold **5.97% of copper** and **5.34% of tin** across this sample; deposits/placers retain the rest. For the three displayed seeds (11/42/1729), positive scattered tile medians are **2.74 copper** and **6.54 tin** units; P95 is 13.04/18.20. Rich local concentrations reach thousands of units. Clay's small increase is an associated component of scattered lithium-clay profiles, not changed surface generation. Quantities remain abstract tuning, not physical ore-grade measurements or validated economic throughput.

- **77 focused geology assertions pass**, including district extent, low local quantities, eligible land-only solids, independent scatter toggles, source-conserved connected placer reaches, rich/poor contrast, concentrated cores, version-1 byte compatibility and rejection of future resource generators. Existing base-state, observation, deterministic profile-order and profile-toggle checks still pass.
- The full regression passes the core suite, resource fixtures, scalar/2/4-worker replay over **12 resolutions**, **30 Small seeds / 120 survivors / zero starvation deaths or illegal orders**, a Standard/80 opening/save/load, and **36 geography worlds**. Eighteen additional small resource audits and the **2048×1024 Archipelagos/42/80** audit pass; the latter uses 25.63 MiB packed resource data, 918.40 MiB collected heap and a 230,773,224-byte round-tripping save.
- Two real original version-1 **Continents/42 and /1729** saves round-trip with identical resource fingerprints. Comparing them against the newly exported version-2 worlds confirms identical original geography, ecology, camp/herd state, IDs and gameplay fingerprint. Four exports (those two plus Archipelagos/42 and Pangaea/42) retain **20/20 byte-identical environment/elevation/volcanism/food/freshwater PNGs**. Resource maps and before/after Continents comparisons were inspected.
- **24/24 Unity EditMode tests pass**. The separate `Builds/GeologicalResources` Windows build succeeds. The actual Standard/Archipelagos/42/80 player captures **78 frames**, including both modes for all 37 materials, the selector, rich/scattered Copper close-ups and normal fog. Fingerprint and 19 observed tiles remain unchanged. Inspected captures show a 2.4-unit scattered copper tile and a 4,146-unit rich tile, with source type, burial and accessibility displayed. This is automated real-player rendering and image inspection, not a new physical-input usability test. No normal save slot was used.

Evidence is ignored under `TestResults/ResourceDistributionV2`: `distribution.json`, `distribution.csv`, the before/after PNGs and `report.md`, `regression.log`, `audit.log`, `legacy.log`, `Atlas/`, `EditMode.xml`, `Build.log`, and `Player/`. The original distribution data remains under `TestResults/ResourceDistribution`. The change is on `feature/geological-resource-generation`.

### World-generator GUI follow-up

- **24/24 Unity EditMode tests pass**, including four resource-preview tests. These cover shared-body/component mass accounting, saved access fractions and local exposure, Wood's 25% share, unchanged fingerprints/observations across every active material, explicit legacy absence and trace color visibility. A later maximum-value cache optimization compiled in the successful Windows development build and was exercised by the player captures.
- **Build Finished, Result: Success.** The actual player generated **Standard / Archipelagos / 42 / 80** and captured every one of the 37 active materials in total and accessible modes, plus a Copper close-up, material picker and normal fog: **77 PNGs**. Authoritative fingerprint and **19 observed tiles** remained unchanged. No user save slot was used. The player log has no managed exceptions.
- Inspected actual GUI captures include the complete selector, Copper deposit/zoom, Wood accessibility/renewal metadata, offshore Petroleum with overlapping shared reservoirs, Stone at 100,000 units, an absent Nitrate layer and normal fog. Labels and inspector content fit the captured 1600×1000 player. This is automated UI execution and rendered-image inspection. The native-control tool timed out waiting for app access, so physical mouse/keyboard interaction was not verified; no workaround was used. The resource smoke route leaves the preview open for interaction.
- Evidence is ignored under `TestResults/ResourceGUI`: `EditMode.xml`, `EditMode.log`, `Build.log`, `Player.log`, and `Player/result.txt` with its captures. The source work remains on `feature/geological-resource-generation`; main is unchanged.

### Generation and exported-map checks

The world-generation-only implementation is on `feature/geological-resource-generation`; the underlying checkout baseline is `e472cf7`. See [GeologicalResources.md](GeologicalResources.md) for units, compatibility and limitations.

- **63 new focused geology assertions pass** on the final source: original state/IDs and observations unchanged with the overlay enabled, repeat/profile-order determinism, offshore profile isolation, connected footprints, source mass conservation, technology gates, shared coast-crossing reservoirs, independent water/burial depth, barren ocean, distinct seabed profiles, new/legacy saves, retained depleted stocks/access tuning, continuation and future-schema rejection.
- The broader regression run passed the existing 437 assertions plus the initial 53 geology fixtures, scalar/2/4-worker replay over twelve resolutions, 30 Small opening seeds (**120/120 survivors**, no starvation deaths or illegal orders), a Standard/80 opening/save/load audit and 36 geography worlds. Subsequent resource-only footprint/catalog-persistence refinements were checked with the expanded final 63 fixtures and resource audits; the original terrain, ecology and gameplay code did not change.
- Final resource audits cover seeds **0, 1, 5, 42, 1729, 31415** in all three shapes at 96×48, plus **Archipelagos/42/80 at 2048×1024**. The large world contains 239 bodies, approximately **25.14 MiB packed resource payload**, **917.73 MiB managed heap after collection**, and **434 ms** overlay time. Total generation plus the measurement collection took 17.51 seconds. A **230,574,431-byte** full save restored the exact resource fingerprint. This 80-tribe memory sample is not a new 320-tribe performance claim, nor a peak-allocation measurement.
- Six final Standard/80 exports use seeds **42 and 1729 in every shape**. All **480/480** placed camps remain food/water viable. Each includes 82 resource PNGs plus the five original maps, a local map selector, resource report, manifest and isolated playable save: **522 maps** total. Resource payload ranges **6.24–6.88 MiB** and measured overlay time **153–284 ms**. No normal user save slot is used.
- All six manifests share simulation-source SHA256 `DB729CD08EDAF9F105A191FEB883F63535222C23AAFF3A90EEDF304AAECB3A2D`. Map presence and save checksums were verified. Ten original Continents maps across seeds 42/1729 are byte-identical between the initial and final resource revisions. Representative deposit, host, Wood, petroleum, marine and placer PNGs were inspected directly. The browser blocked local HTML URLs, so the map selector has not received a live browser interaction test. No Unity player rebuild or manual playtest is claimed for these exporter-only map additions.

Evidence is ignored under `TestResults/Geology/Final`, `TestResults/geology-headless.log`, and `TestResults/geology-audit-final.log`. Physical quantities, access fractions and density remain provisional generation tuning; these checks do not establish later-era economic balance or geological realism.

## Ordered allocation and offshore-upwelling tuning baseline

- The unchanged canonical suite passes **437 headless assertions** plus scalar/2/4-worker replay through opening completion at twelve resolutions. **20/20 Unity EditMode tests passed** in 8.44 seconds. Only existing fixtures and expectations were maintained for the new production semantics; the experimental calibration programs, switches and additional assertions remain outside `main`.
- Nine final-source Standard/80 worlds, seeds 1–3 in each shape, retained **720/720 tribes**. Continents unlocked 75 Husbandry / 164 Cultivation / 1 Watercraft; Pangaea 91 / 144 / 5; Archipelagos 75 / 136 / 29. The combined split is **241 / 444 / 35**.
- In the three Archipelago worlds, final population P25/median/P75 was Husbandry **72/106/142**, Cultivation **86/130/167** and Watercraft **110/138/199**. Under the preceding land-adjacent-upwelling rule, the matched-seed Watercraft result was 48 unlocks and **284/305/368**; the new cohort has 29 unlocks and **110/138/199**. Start-site selection is regenerated, so this is strong balance evidence rather than a fully site-matched causal estimate.
- No camp radius-one footprint had upwelling in any of the nine worlds. In Archipelagos, Watercraft tribes nevertheless obtained 63.6% of their cumulative food from aquatic harvest. Six of 29 later reached outer-shelf upwelling by active fishing after unlocking Watercraft: 91,486 food across 21 tribe-turns, 6.7% of Watercraft aquatic harvest and 4.3% of their total food. Pre-Watercraft upwelling harvest was zero. Their median population was already 93 at unlock, versus 62 for eventual Husbandry and 68 for eventual Cultivation; ordinary coastal productivity is therefore the main remaining advantage. The 1.4x opening fishery compatibility seed and post-unlock fishing contribute secondarily.
- Of aquatic food harvested by the final Archipelago Watercraft cohort, 91.1% came from coastal tiles that the old rule would have classified as upwelling. This explains the former runaway result: those recurring land-adjacent flows previously received up to fivefold capacity and twice renewal before Watercraft was unlocked. The diagnostic reporting code used for this attribution remains only in the uncommitted experimental worktree.

## Pre-tuning generator-11 aquatic food web baseline

This section records the preceding 50%-Shallows / 1.5x successful-hunt baseline and is historical. The current model is documented in [AquaticFoodWeb.md](AquaticFoodWeb.md).

- **437 fixed headless assertions passed**, including nine focused human food-acceptance checks and 37 aquatic checks, plus scalar/2/4-worker replay through opening completion at eight resolutions. The acceptance checks cover full stores, an exact reserve shortfall, preserved food-supported growth, connected and remote fishing, connected and remote whole-carcass hunting, extraction-to-consumption/reserve conservation, and reversed claim/entity/partition ordering. Aquatic coverage includes 50%/10% accessibility, graded Ocean adjacency and longitude wrapping, lake exclusion, sustained harvest, biomass conservation, pure recovery, plankton hysteresis, and saved-profile continuation for generators 7–10. Matched ordinary cool/warm/frozen shores have daily renewal 0.014266/0.007682/0.000571; sustained cool/warm harvest ratio is 3.42. A fully upwelled shore has ten times the recurring food potential of an otherwise identical ordinary shore.

- The Standard/Continents/11 Desert river valley hold-order replay preserved the prior population and consumption path through turn nine (93/117/147/185 people and 6,652.7/8,360.8/10,518.4/13,215.5 food consumed on turns six-nine). Human extraction fell from 10,656.0/13,392.0/16,848.0/21,168.0 before the fix to 8,172.7/10,280.8/12,918.4/16,255.5, exactly funding consumption plus reserve increases of 1,520/1,920/2,400/3,040; discarded inventory was zero. Footprint food ended those turns at 314.8/303.1/249.2/181.2 instead of 264.1/239.6/169.1/80.9. Stock still declines where genuine use exceeds renewal, but no longer because harvested food is thrown away.
- **20/20 Unity EditMode tests passed**, zero failures, in 8.49 seconds. The added presentation check verifies aquatic labels and absence of land trees on water at multiple zooms. Later sidebar sizing and player-capture changes compiled in the final successful Windows build and were checked in the running player.
- A dedicated eight-seed Standard/80 audit passed seasonal food/freshwater viability, reachable prey, peak/elevation rules and authoritative save restoration. The audit command returns before other benchmark modes; the broader run below was executed separately.
- Thirty Small worlds (seeds 1–30, four tribes each) retained **120/120 tribes**, with first unlocks **53 Husbandry / 32 Cultivation / 35 Watercraft**, net growth **10,572**, five individual starvation deaths and zero illegal orders. Standard/Continents/1729/80 completed its opening and save/load check. Twelve geography seeds per shape passed; mean land fraction / island count was 0.334 / 74.8 for Continents, 0.176 / 218.4 for Archipelagos and 0.261 / 87.4 for Pangaea.
- The rebuilt visible Windows player completed all three seed-11 presets, captured 24 frames, preserved preview fingerprints and normal fog, and reached turn 2 with 30 people in each case. The cold-coast screenshot was inspected: aquatic biomass, 50% accessibility, High plankton and undrinkable saltwater are readable without clipping or trees on water. This is automated gameplay and screenshot inspection, not a manual usability playtest. User saves were untouched.
- Standard atlases were exported for seeds 42, 1729 and 6 in all three shapes. Environment/elevation/volcanism maps for six representative worlds were checked by visual inspection or comparison with approved exports; all twelve compared geometry images were byte-identical. Food maps show productive coastal bands with Ocean excluded from opening harvest.
- Generator 11 adds no authoritative tile fields or save-format change. Generator-7 through generator-10 saves retain their stored profiles and earlier aquatic recovery. New fisheries require a newly generated world; future generator versions remain rejected.

Nine Standard/80 worlds, three per shape, used seeds **259491288, 421530206 and 770404656** with unchanged 1.5x hunt / 50% passive experience settings. All **720 tribes survived and unlocked**, with zero illegal orders; openings finished at 180–240 years. The same-seed regenerated cohorts retained 716/720 prior camp locations, so this is not a fully matched causal comparison.

| Shape (240 tribes each) | Husbandry | Cultivation | Watercraft |
|---|---:|---:|---:|
| Continents | 94 (39.2%) | 135 (56.3%) | 11 (4.6%) |
| Pangaea | 90 (37.5%) | 140 (58.3%) | 10 (4.2%) |
| Archipelagos | 105 (43.8%) | 91 (37.9%) | 44 (18.3%) |
| Total | 289 (40.1%) | 366 (50.8%) | 65 (9.0%) |

The preceding generator-10 sample with these experience settings had 276 Husbandry / 392 Cultivation / 52 Watercraft. Watercraft increased from 7.2% to 9.0% overall, and from 35 to 44 archipelago tribes. These are measured outcomes, not technology quotas.

Evidence is ignored under `TestResults`: `AquaticProductivity-Headless.log`, `AquaticProductivity-Broad.log` (the dedicated eight-world audit), `AquaticProductivity-GenerationBalance.log`, `AquaticProductivity-EditMode.xml`, `AquaticProductivity-Build.log`, `AquaticProductivity-Player/`, `AquaticProductivity-Atlas/` and `AquaticProductivity-Balance/Report.md`. The balance report's independent verification passed 152 checks and records source hashes, configuration, seeds and per-tribe results.

## Earlier validation history

The remaining sections preserve earlier revisions and measurements; their counts, profiles and balance figures are historical unless explicitly identified above.

- Pre-food-web 1.5x hunting revision: all 411 fixed assertions and scalar/2/4-worker replay through nine resolutions passed; the Windows player rebuilt successfully. Logs: ignored `TestResults/PracticeTuning-1_5x-Headless.log` and `TestResults/PracticeTuning-1_5x-Build.log`. Passive aquatic practice remained 50/50; harvest food and unsuccessful practice were unchanged. The subsequent nine-world sample is the generator-10 comparison recorded above.

- **411 fixed headless assertions** pass: 33 original, 59 milestone two, 73 milestone three, 24 ownership/progression/environment, 25 regional/local moisture, 15 atmospheric generation, 20 drainage/longitude, 20 world morphology, 51 archipelago/history, 20 aquatic productivity, 14 seasonal start viability, 22 preset/preview, 25 ecology and 10 observation/action-contract assertions. Seeded and geography audits add their own checks.
- The initial September 14 tuning used 50/50 passive aquatic practice and 2x successful-hunt experience. Its 411 checks passed, including fixed carcass food, unchanged failed-hunt practice, passive food/condition equality and eight-resolution worker replay (`TestResults/PracticeTuning-Headless.log`). A matched nine-world / 720-tribe sample then shifted first unlocks from 126/551/43 Husbandry/Cultivation/Watercraft to 360/308/52, with 720 survivors and zero illegal orders. Initial states matched after normalizing only the passive-share config field. See ignored `TestResults/LandmassBalance-20260914/Report.md`. The user rejected that hunting increase as excessive; the current successful-hunt reward is 1.5x the original, with passive practice still 50/50. The 2x sample and older balance tables are historical, not measurements of the 1.5x revision.
- The September 14 Windows development player was rebuilt successfully with Unity 6000.5.10f1 (`TestResults/PracticeTuning-Build-Retry.log`). The initial sandboxed editor stalled on licensing; the authenticated editor build completed. No presentation code changed, and Unity EditMode/UI smoke tests were not rerun for this tuning change.
- Aquatic checks cover cool/warm/frozen coastal profiles, hemispheric light seasonality, equatorial stability, seeded regional variation, soil-input independence, separate lake warmth/catchment/cold behavior, finite freshwater, Ocean exclusion, sustained harvest and lazy projection/materialization. Matched equatorial 4°C/28°C/-15°C tiles have food capacity 111.60/60.09/4.46 and daily renewal 0.006942/0.003738/0.000278. With equal sustained demand, cool water yields 3.39 times warm-water food over twenty years. Generator-8 saves round-trip; generator-7 saves preserve distinctive stored food profiles, and future generator versions are rejected.
- Start eligibility tests exercise actual generated coastal profiles and reject initial-stock windfalls, zero food renewal, first-season-only abundance, excessive single-season blooms, seasonal loss of freshwater, nonrenewing water, saltwater-only access, Ocean/peak food and herd-only biomass. Shared seasonal labor is capped once. Matched one-shore cool/warm/frozen starts support 147.3%/42.7%/0.2% of starting food need, against the default 85% threshold. Productive Desert profiles receive credit regardless of their climate label. The older freshwater fixture now supplies a real seasonal capacity/recharge profile instead of just assigning an initial water stock.
- The moisture correction exercises the actual generation stages for paired dry/Nile tiles, humid tropical and temperate rivers, cold/arctic rivers and wet taiga, dry savanna/grassland, weak flow, missing freshwater capacity, lakes and finite oases/margins. Generated classification, Desert potential caps, deterministic twin worlds, exact seasonal-moisture save/fingerprint round-trips and rejection of the old signature pass. In the controlled 30°C / 0.005-rain pair, regional moisture is 0 for both; dry/river soil is 0/0.961486, food capacity 10.8/97.33377 and freshwater capacity 0/70. River food renewal, biomass and habitat remain higher. The river stays Desert + Medium and is labelled Riparian vegetation.
- Scalar resolution matches two workers and four workers with changed/reversed partitions and reversed entity lists through opening completion (nine resolutions after the 1.5x experience revision). The earlier 80/320 audits additionally compare every turn and final save/load against scalar replay.
- Exact condition and renewable-stock updates, analytic depletion/recharge, zero/near-zero rates, seasonal exposure, requested/realized/unmet conservation, human/herd competition and finite source water pass. Twenty-year versus annual seasonal integrations and constant-capacity annual versus 52 equal weekly integrations agree within tolerance. The generic condition equation also passes subdivision checks. These hold forcing/intents fixed; they do not equate different player decision sequences.
- Three-century calibration keeps light productive-tile use near natural condition, permits extreme sustained grazing to collapse local condition, and restores condition after abandonment. Unmet demand and drinking cause no condition damage. Low/high natural-potential recovery modifiers are explicit.
- Pure projection, project/materialize agreement, century-long dormant recovery, multiple vegetation hysteresis crossings, query-order invariance and latent save/load continuation pass. Old signatures are explicitly rejected; save/fingerprint reads do not bind new ownership or allocate IDs.
- Multiple local camps can share one society's tradition while retaining separate stores/populations. Workforce assignment/reassignment/release, proportional named-role casualties, owned improvements, optional transition rewards and elapsed-time era gates pass. Mastery remains available before 200 years; ten-year turns do not trigger premature turn-number gates. Starvation still has two player turns of grace.
- Human and AI legal actions share a validator. Serializable masks/observations preserve exact own and estimated foreign/wild information. Hidden tiles, foreign private state, rival orders and changes within the same herd-count band cannot change the contract. Relabeling player identity cannot change policy choices. Existing continuity/depletion checks cover relocation inertia.
- Growth, food reports (including remote forage), finite expedition provisions, passive coastal gathering and source freshwater conservation remain covered. All seeded runs retain population/food/workforce conservation and zero illegal AI orders.
- **19/19 Unity EditMode tests passed**, zero failures/skips, in **7.26 seconds**, after the aquatic and start-viability correction. These include actual config/save integration, contour boundaries/fog, stack hit slots, hover layout/timing, planning/supply previews, all 29 sprite imports at 256 x 256 with zoom filtering, distinct prey silhouettes, preserved sprite colour, both semantic contrast sets/glyph fallbacks, vegetation/relief separation, sprite containment within hit slots at multiple zooms, and Desert + Medium + River retaining desert ground, one tree, its river edge and the riparian label.

The first Unity attempt exposed a missing Screen Capture module in the optional player-validation harness. The bundled module and its image-conversion dependency were added; subsequent tests and builds passed. The final source-text changes were also compiled by the final Windows build.

## Gameplay samples

Thirty Small / Continents worlds, seeds 1-30, four tribes each, rerun after aquatic productivity and seasonal start eligibility:

| Measure | Result |
|---|---:|
| Survivors | 120 / 120 |
| Husbandry / Cultivation / Watercraft first | 20 / 68 / 32 |
| Shares | 16.7% / 56.7% / 26.7% |
| Net additions / starvation deaths | 9,565 / 79 |
| End population: lower quartile / median / upper quartile | 69 / 97 / 138 |
| Maximum / at least 100 people | 263 / 58 of 120 |
| Pursuit commitments producing food | 839 / 1,905 (44.0%) |
| Responses to observed population increases | 715 / 765 |

All 30 games replayed without mismatch, including reversed entity/submission collections. Wild-herd entity count did not increase with fission disabled. Cold-steppe starts averaged 72.7 people, desert 96.7, grassland 143.7 and river/woodland 137.7. These approximate starting-habitat groups all survived. The cold-steppe group now contains 33 starts versus 14 before the aquatic/viability changes; placement changed, so this is not a matched-cohort estimate of the fisheries effect alone.

Representative Standard / Continents sample, 32 tribes per world:

| Seed | Husbandry | Cultivation | Watercraft | Survivors | Median people |
|---:|---:|---:|---:|---:|---:|
| 1 | 4 | 24 | 4 | 32 / 32 | 120 |
| 2 | 14 | 10 | 8 | 32 / 32 | 89 |
| 3 | 7 | 19 | 6 | 32 / 32 | 145 |
| Total | 25 | 53 | 18 | 96 / 96 | - |

Aggregate shares are 26.0% / 55.2% / 18.8%. All three paths occur without player-ID cohorts. Immediately before these aquatic/viability changes the Small split was 34/67/19 and the Standard split was 37/52/7; before the earlier moisture correction they were 35/67/18 and 29/59/8. All those samples also retained all tribes. The user specified **targets, not quotas**: these are measured balance findings, not guarantees or assertions of a required per-world split.

## Geography and scale

Twelve Small seeds per shape passed generation/topology/drainage/viable-start checks. Mean land fractions were 0.480 Continents, 0.245 Archipelagos and 0.480 Pangaea; mean island counts 10.9, 21.4 and 7.8. The 30-world habitat sample contained 15 river tiles adjacent to desert.

Eight Standard / Continents worlds, seeds 1-8, retained all elevation levels 0-10, 80 viable starts each, reachable opening prey, no peak placement, valid river/freshwater/coast/oasis topology and authoritative save/load. All 640 starts passed the new explicit audit of four-season recurring-food and freshwater eligibility.

[Performance.md](Performance.md) records the earlier full 80/320-tribe timing, active-tile counts, managed/process memory, saves and deterministic replay. At seed 1729 the 80-tribe twelve-turn resolution took 1.931 seconds plus 0.755 seconds AI; the benchmark-only 320-tribe case took 9.113 plus 1.795 seconds. The 320 single-world heap after generation was about 852 MiB; dense storage compaction remains a prerequisite for a public large preset. Those dedicated scale runs predate the moisture correction and were not repeated. The current Standard/80 seed-1729 smoke benchmark generated 524,288 tiles in 9.03 s (reported managed memory 338 MiB), completed the opening in 5.57 s, saved 40,118,224 bytes in 1.48 s and loaded in 2.60 s. These measurements include local test-run conditions and are not directly comparable to isolated phase timings. Regional moisture adds 8 MiB of seasonal payload on Standard; the aquatic/viability changes add no authoritative per-tile fields.

## Windows player and visual inspection

The aquatic/start-viability build reported **Build Finished, Result: Success**. Its visible player completed Standard/Continents/1729/32 with all nine captures, exact stack selection, both contrast sets, supply preview and an isolated save/load round-trip, again ending at turn three with 36 people. Opening and supply-warning captures were inspected; the map and new aquatic food markers remain legible. Six transparency probes and 2,431 changed camp-icon pixels passed. The unchanged demo location remains viable under the new seasonal rules. Current evidence is in ignored `TestResults/AquaticProductivity`: `final-regression.log`, `final-standard32.log`, `final-elevation-audit.log`, `final-tests.xml`, `build.log`, `player.log` and `Player/`. This is automated gameplay/capture inspection, not a manual usability playtest. Generator 8 changes new openings; generator-7 saves remain compatible and keep their previous profiles.

The following paragraphs preserve evidence from earlier revisions.

After the moisture correction, the rebuilt Windows player again completed the Standard/Continents/1729/32-tribe demonstration with all nine captures and matching save/load fingerprints, ending at turn three with 36 people. Opening and supply-warning frames were inspected: sparse desert stays treeless and the red tether/queued move remain legible. The PNG check passed six unchanged transparent map-space probes and 2,431 changed camp-icon pixels. This is automated gameplay and capture inspection, not a manual input playtest. Current evidence is in ignored `TestResults/ClimateMoisture`: `regression.log` (30 seeds, Standard and geography), `standard32.log`, `elevation-audit.log` (eight Standard worlds), `tests.xml` (19/19), `build.log` (Success), `player.log` and `Player/` (captures, isolated save, PASS result). Save compatibility is intentionally `ANTHROPOCENE-8`, world/config/generator 7, and `opening-v7.anthro`; earlier user files remain untouched.

The following art-validation notes preserve the earlier revision history.

The final Windows development build reported **Build Finished, Result: Success** and exited successfully. The opt-in automated player route exercised Standard / Continents / seed 1729 / 32 tribes with the real presentation helpers. It captured the opening, eight-person dispatch stack, both contrast sets, distant detail reduction, the eastward disconnection preview and a separate save/load restoration. It never wrote the user's normal save slot.

Captured frames were inspected: the opening shows 24 people and one generation of reserves; the dispatch resolves to 28 people, with camp and hunter in distinct selectable slots. The next eastward move resolves to 36 people. A further legal two-tile move displays the red supply tether and matching sidebar warning. Sprites now remain inside their click slots; distant zoom removes vegetation/food detail while keeping units and elevation boundaries. Terrain, vegetation, approximate herd badge and actor identity remain separate. Save/load preserves the authoritative fingerprint and restores turn three with 36 people; pending previews are cleared.

This is automated player execution plus visual inspection of captured frames, **not a manual mouse/keyboard usability playtest**. Hover behavior, slot geometry and hidden-information limits are covered by automated checks; this run did not physically exercise every input device or all possible map/vegetation combinations. The earlier art was rejected by the user: it followed the written style description without matching the embedded image, and its opaque occupant panels obscured terrain. The image was subsequently recovered and the artwork/rendering revised, as recorded in [ArtProvenance.md](ArtProvenance.md). Technical checks alone do not establish the user's acceptance of the art.

Local evidence lives in ignored `TestResults`: `EcologyFocusedFinal.txt`, `EcologyFinalHeadless.txt`, `EcologyStandard32.txt`, `EcologyElevationAudit.txt`, `EcologyUnity/final-results.xml`, `EcologyBuildFinal.log`, and the `EcologyPlayerFinal` captures/result/log. Generated builds, screenshots, logs and saves are deliberately not committed.

### Cartographic art revision, September 13

The final art build succeeded and the visible Windows player completed the same Standard / Continents / 1729 / 32-tribe demo, retaining turn-three population 36 and an identical save/load fingerprint. All nine requested captures exist. The source exporter verified 20 transparent overlays among 29 sprites; all 23 existing asset GUIDs were preserved. The production-render pixel check passed all six map-space probes and confirmed 2,431 changed pixels where the selected camp was actually drawn.

The final captures were visually inspected at 1600 × 1000: warm terrain, separate sparse desert brush, distinct prey silhouettes, tent/spear stacking, open selection corners, freshwater icons, food marks, known shores, merged contours and both contrast sets are visible. The illustrative gallery uses the normal 112-pixel tile height, includes low/medium/high vegetation, a six-occupant stack and a 40-pixel distant tile. The last zoom simplifies small actors to outlined glyphs. Gallery tiles are explicitly synthetic; gameplay screenshots retain the player's actual fog and observations. No simulation or tuning source changed, so the unchanged expensive ecology and scale benchmarks were not rerun.

Final evidence is `CartographicUnity/final-results.xml` (18/18, 6.60 s), `CartographicBuildFinal.log`, and `CartographicPlayerFinal` in ignored `TestResults`. Run `Tools/Art/Check-PlayerArt.cjs` with Node, the Sharp directory and that player-output directory to reproduce the PNG checks. Hidden-window capture attempts failed on this workstation; the smoke helper now refuses to report success if screenshots are absent. A visible player window produced the validated set. This remains automated gameplay with visual inspection, not a manual usability playtest or a claim of user approval of the style.

The vegetation-readability follow-up implements the user's 0/1/3 tree convention: Low keeps grass/brush without trees, Medium shows one tree and High three. The oasis marker no longer contains a decorative palm. All **18 Unity EditMode checks passed in 7.36 s**, including the tree-count and motif assertions for desert, grassland, temperate, tropical and cold land at tile heights 42, 64, 80 and 112. The rebuilt player's gallery was visually inspected: reserved top/side placements keep the three trees visible even around six occupants. All nine captures, six transparency probes and the Standard demo/save round trip passed, ending at turn three with 36 people. The opt-in screenshot run now continues when its visible window loses focus; normal game focus behaviour is unchanged. Evidence is under ignored `TestResults/VegetationReadability`: `tests.xml`, `build-verified.log` and `PlayerVerified`.

## Reproduce

```powershell
./Tools/Test-Headless.ps1 -Seeds 0
./Tools/Test-Headless.ps1 -Seeds 30 -Standard -BiomePaths -Geography
./Tools/Test-Headless.ps1 -Seeds 3 -NomadStandard
./Tools/Test-Headless.ps1 -Seeds 0 -Audit
./Tools/Test-Headless.ps1 -Seeds 0 -ScalePlayers 80
./Tools/Test-Headless.ps1 -Seeds 0 -ScalePlayers 320
```

Use Unity's EditMode Test Runner and **Anthropocene > Build Windows prototype**. The development player accepts `--anthropocene-smoke-output <absolute-output-directory>` for the isolated demo; see [AGENTS.md](../AGENTS.md) for the single-editor, save-preservation and Windows workflow requirements.

## Remaining scope

Paleolithic remains a coarse strategic chronology with approximate climate/habitats, generation-level storage/provision horizons and explicit opening prey/transition aids. Independent specialist proficiency, daughter-settlement gameplay, cultivation intensity, domestication management, later eras and RL training are deferred. The new ownership, time, pressure and filtered-action contracts provide their entry points. Performance is measured locally; the reports do not prove behavior for every seed or hardware configuration.

## Natural playtest presets and developer preview — September 13, 2026

- Focused suite: **300 headless assertions**, including 20 new preset/preview checks, plus unchanged scalar versus two/four-worker replay across ten resolutions. The new checks generate Standard / Continents / seed 1729 / 80 tribes, validate all three habitat/viability contracts, restore exact selected ownership through saves, prove selection changes only player labels, preserve filtered observations, and verify pure profile/stock reads and saltwater separation. Measured densities are in [Playtesting.md](Playtesting.md).
- **19/19 Unity EditMode tests passed**, zero failures. Windows player build succeeded. The opt-in preset smoke exercised all three menu choices, environment/food/freshwater previews, local zoom, return to normal play with 19 observed tiles, unchanged preview fingerprints, and one committed generation per start. Each reached turn 2 with 30 people using hold orders. This short smoke is UI/integration coverage, not a balance claim.
- Reviewed actual 1600 x 1000 player captures of the menu, full atlas, heatmaps, local preview and playable origins for readability. The harness uses real UI methods and rendering, not physical mouse/keyboard automation. Native drag/wheel/click input is implemented but was not manually exercised in this run. No art assets or simulation balance were changed.
- Evidence is ignored under TestResults/PlaytestPresets: headless-final.log, tests.xml, build-final.log, and FinalPlayer (18 PNGs and result.txt). Existing user saves were not touched. No save/generator version change.

## Generator 9 replacement — September 13, 2026

The current generator and visual evidence are described in [WorldGeneration.md](WorldGeneration.md). Old measured baselines above remain historical; loading old saves does not regenerate them.

- **357 fixed checks** and scalar versus 2/4-worker replay pass. New climate tests compare identical normalized 192/768-column geography (interior rainfall differs <1%), wet/dry/ridge/season behavior and determinism. Twenty drainage checks cover supplied/unsupplied, shallow/oversize/nested and seam-crossing basins, flow conservation, freshwater, acyclic downhill routing and noise periodicity. Twenty morphology checks protect representative continental shape, climate/vegetation coverage, lake size, filled-land patches, long straight coasts and varied islands from controlled hotspots. The old generator fails 10 of those 20 morphology checks.
- **30 Small-world openings**, **36 shape/seed geography worlds**, and an **80-tribe Standard opening/save/load** pass. Small-world results: 120/120 survivors; zero illegal orders; 13 starvation deaths over all generations; net growth 10,748; 16 Husbandry/84 Cultivation/20 Watercraft; population quartiles 92/116/136, maximum 233, 77/120 at least 100. Pursuit succeeded 596/1505 (39.6%). New cohorts are mostly river/woodland 103/120; there are 13 grassland, 3 desert and 1 cold-steppe starts. These are re-generated cohorts, not a matched causal balance experiment.
- **Eight Standard/Continents worlds with 80 tribes each** pass all 640 seasonal renewable-food/freshwater viability checks, reachable-prey/elevation placement, eleven elevation levels and exact save/load geography. All six separately exported full worlds also pass, 480/480 starts; no residual filled-land component deeper than 0.008. Their actual maps, snapshots, measured configurations and source fingerprints are packaged in the world export ZIP.
- **19/19 Unity EditMode tests pass**. The Windows build succeeds. The actual player preset run captures 24 PNGs across all three reselected origins: menu, all five preview layers, local zoom and normal play. Preview fingerprints and 19 observed tiles remain unchanged; all three hold-order openings reach turn 2 with 30 people. These captures were visually inspected. Automated invocation uses real game UI methods/rendering, not physical mouse/keyboard input.
- The real preserved generator-8 Standard seed 1729/80 save loads under generator 9, retains generator 8 metadata and exactly the same fingerprint, terrain and seasonal profiles after a new save/load. Original file hash unchanged. This confirms compatibility on an actual older world, not only a constructed fixture.
- Evidence: ignored TestResults/WorldGeneration/{regression.log,final-audit.log,legacy-save.log,tests.xml,build.log,PlayerPresets,After,Before,final-summary.json,archive-verification.json}. The full world exporter compiles actual simulation sources. Reported fast generation timings are Release export measurements; the ordinary Debug headless Standard generation took 10.50s.

- The rebuilt player also completed the normal Standard/Continents/1729/32 dispatch, stack selection, both tilesets, distant zoom, generated supply route 336386→334338→332290, and isolated save/load demonstration. Final turn 3 population 36. All nine gameplay screenshots exist, including the red disconnected tether. The image check passes six transparent map-space probes and 2,431 changed icon pixels. Evidence: PlayerGameplay/result.txt and its screenshots; no user save slot used.

## Generator 10 archipelagos and historical moving windows — September 13, 2026

[ArchipelagoRefinement.md](ArchipelagoRefinement.md) records the actual before/after geography, control worlds and three 80-tribe opening results. [Playtesting.md](Playtesting.md) records the reselected natural seed-11 presets. Generator-9 measurements above remain historical.

- **408 fixed headless assertions pass**, including 51 archipelago/history checks. The new tests independently measure fragmented/narrow land before hotspots, preserve exact quiet Continents/Pangaea elevation hashes, check Gaussian variation, active/extinct terrain/activity separation and repeatability, exercise long moving windows in x/y/diagonal directions, verify exact trajectory-prefix extension and longitude crossing, and inspect a resolved flat-ocean raster for smooth seabed blending. Maximum boundary uplift in that fixture was 0.008; the former shared raised shelf is absent.
- Scalar and two/four-worker results match across **12 resolutions** with reversed partitions and entity collections. The **30 Small-world openings** retain 120/120 surviving tribes with zero illegal orders, seven starvation deaths across all turns, net growth 10,089 and 22 Husbandry / 77 Cultivation / 21 Watercraft first breakthroughs. These are regenerated cohorts, not a controlled food-balance comparison.
- The **Standard/Continents/1729/80** opening and exact save/load round trip pass. Native Debug generation took 14.05 seconds, opening resolution 5.98 seconds over ten turns, save 2.65 seconds for 54.57 MB and load 3.32 seconds. The **36 shape/seed geography worlds** pass. Three additional Standard/Archipelagos/80 complete openings have 240/240 survivors, zero illegal orders and exact end-state save round trips; their path/population counts and different completion years are in the refinement report.
- **19/19 Unity EditMode tests pass**. The Windows build succeeds. The actual player Archipelagos/42/80 check captures seven frames, exercises all five preview layers and normal play, preserves the authoritative fingerprint and 19 observed tiles through preview, and reaches turn 2 with 30 people. Environment and activity frames were visually inspected. This invokes real UI methods/rendering; it is not physical mouse/keyboard automation or a usability study.
- A real generator-9 Archipelagos/42/80 save loads under generator 10, retains generator-9 metadata, and restores exact terrain, seasonal profiles and fingerprint through a new save/load. Its original SHA-256 remains unchanged. Save signature/world/config/observation formats are unchanged; no user save slot was touched.
- Evidence is ignored under `TestResults/ArchipelagoRefinement`: `regression-final.log`, `tests.xml`, `build.log`, `PlayerAtlas`, `OpeningAudit`, `PresetSearch`, `legacy-generator9-save.log`, `Before`, the intermediate iterations and `Final`. Final world manifests record configuration and simulation-source fingerprints. Release export timings are separate from Debug/Unity timings.
- The refreshed seed-11 player presets also pass: 24 captures across three menus, five-layer previews, local zoom and normal play; each preserves 19 observed tiles and the world fingerprint through inspection, then reaches turn 2 with 30 people. The cold-fisher playable view was inspected in the rebuilt player. Evidence: `PlayerPresets/result.txt` and its PNGs.

## Managed Husbandry core validation — September 23, 2026

Issue #16 adds managed livestock to the existing workforce, ecology and useful-food
budget. Astra independently reviewed implementation `4c1ba3b` and reran the affected
economy suite: 159 Husbandry assertions, 1,154 field-planner assertions, all existing
Neolithic/tool/Housing/Wood checks, and scalar versus two/four-worker replay with
reversed collections across twelve resolutions passed. The full fixed suite also
passed, including 8,948 geological assertions; its simulation sources were unchanged
by the subsequent regression-test additions. All 576 agricultural Fabric oracle
cases remained identical to the previously integrated baseline.

Independent fixtures checked current-nutrition chronology, newborn exclusions,
shared human/herd starvation and fractional remainders, split-species staffing,
5/10/20/40-year output scaling, real source and food ledgers, mixed Agriculture and
Husbandry workforce feasibility, owned/foreign observation privacy, and genuine
pre-change saves. Review caught and corrected phantom Fabric feedstock suppressing
births, frozen pre-birth feedstock projections, hypothetical recovery births, and
Animal Product accepted into capacity subsequently lost to scheduled Pot decay.
The final tests cover all four cases without wasted accepted food. No balance
constants were changed to obtain these results.

Unity 6000.5.10f1 passed 28/28 EditMode tests and built the Windows development
player successfully. The Husbandry-only player route passed normal Herder orders,
owned-herd diagnostics, isolated save/load, and two-turn automation continuation;
all five screenshots were captured, and the actual panel was visually inspected.
Runtime source hashes matched the tested commit. These synthetic fixtures establish
integration behavior, not natural-progression balance or native mouse usability.
The live breeding/ecology comparison remains the separate #18 validation task.
Evidence is ignored under `TestResults/Issue20`, including
`Issue16-Unity-20260923-024235`, the independent review harnesses, and regression logs.

The existing Agriculture player route also passed all five captures: queued plans,
normal field growth, recurring Fabric accounting, exact save/load, and saved
two-turn automation completion. Restored and final panels were visually inspected;
both player logs contained no gameplay exceptions.

## Managed breeding policy validation — September 23, 2026

Issue #17 stores one managed-breeding intensity per camp in the shared Economy
intent. New camps start at .55, the healthy default, and the checked range is 0–1. It scales only
the managed reproduction exponent; current realized nutrition remains the live
constraint. Historic saves without the field migrate to .55, a genuine saved zero
remains zero, and a present invalid value is rejected. The compatible
`ANTHROPOCENE-11` save envelope is unchanged; the observation DTO advances to
schema 10 for the policy and the owned recent-movement signal.

Focused checks cover b=0 with retained fractional remainder, monotonic 0.5/1.0
growth, current nutrition, 5/10/20/40-year exposure, split 10+10 versus 20-year
partitioning, old-save migration, zero round trip, rejection, replay, and
filtered-policy privacy. The heuristic uses the same validated Economy order:
.55 normally; .45 below .95 nutrition, .80 management, adequate occupied
pasture (band 2), three traversable adjacent adequate tiles, or above .60 Herder
share; and .65 only for at least 25% owned loss or a real recent move with .80
management, at most .60 Herder share, ample occupied pasture (band 3), and three
visible traversable adjacent adequate tiles.
These bands are first-pass policy choices; they do not add culling, herd caps,
new forage or demographic rules. The player smoke queues b=0 without live
mutation, verifies positive-nutrition zero births and its save/load, then verifies
b=.4 survives a two-turn automation sequence and its save/load. The live
husbandry ecology and breeding sweep remains Issue #18 validation.

Astra independently passed the complete fixed headless suite (including 8,948
geological assertions and twelve-resolution scalar/parallel/reversed replay),
then reran the final 183 Husbandry assertions. Another 221 independent checks
covered all requested breeding values and time partitions, partial nutrition,
actual validated AI orders, invalid saved values, and a genuine pre-policy save.
Unity passed 28/28 EditMode tests. The Windows build and five-frame Husbandry
player route passed zero-breeding births, exact save/load and preservation of
b=.4 through automation. Visual review caught a clipped breeding plus button;
the corrected build passed the full player route again, and restored/final
panels showed both controls inside the scroll area. Only that layout changed
after the Unity tests; simulation source hashes remained identical. Evidence is
ignored under `TestResults/Issue20/Issue17-Unity-20260923-032036` and the adjacent
headless/independent review logs. No native mouse usability or natural-balance
claim is made by this synthetic integration check.

## First-tier pastoral crafts and completed Neolithic queue — September 23, 2026

Issue #19 adds Animal Fabric, portable Light Housing and Stone Herding Tools to
the shared Economy, workforce, progression and useful-food ledger. Fixed Housing
is held by camp/site and migrated once from older saves. The first-pass recipe
rates, 2.69 animals per equipped Herder, and 20 Herder-years per tool are locked;
no balance constants were retuned. Owned inventory observations use schema 11.

Astra independently passed the full fixed headless suite (11,838 counted
assertions plus twelve-resolution scalar/parallel/reordered replay), 13,427
additional conservation/chronology/recipe/forecast assertions, 72 genuine legacy
save checks and 11 relocation checks. All 576 agricultural Fabric cases and
96 agricultural planner cases exactly match the pre-#19 baseline. The 536 tracked
pastoral checks include specialist/generalist zero-tool bootstrap for each
recipe and a stocked eight-generation shared-chain continuation.

Unity EditMode passed 28/28; the Windows build and both five-frame Husbandry and
Agriculture player routes passed normal resolution, isolated exact save/load and
two-turn automation after restoration. Rendered queued, resolved/restored and
completed panels were inspected. These synthetic fixtures do not claim natural
balance or native mouse usability. Full evidence and the measured mixed-priority
allocation limitation are in [NeolithicQueueIntegration.md](NeolithicQueueIntegration.md).
Ignored machine evidence is under `TestResults/Issue20/Issue19-Unity-Final` and the
adjacent final headless and independent review logs. The isolated headless output
avoided a pre-existing locked default apphost; source was unchanged.

## Cultivation ecology reconciliation — September 24, 2026

Issue #25 keeps managed regeneration condition dependent and adds it once to the natural sustainable-harvest rate used by pressure and cultivation forecasts. Cultivation above q=.50 displaces standing natural vegetation service without reducing total biomass capacity or directly damaging `LandCondition`. Wild food uses the retained ecological wild capacity before q-squared cultivated accessibility; Wood capacity uses the same retention. Raw ecological vegetation still drives forest build and maintenance labor. The observation schema is 12 so actual standing cover can be shown separately from raw ecological vegetation.

`Issue25EcologyChecks` runs a deterministic 567-row Low/Medium/High × seven-q × three-condition × three-operation × three-harvest matrix independently of economic automation. The focused run passed 7,594 assertions. At healthy q=.75 with full operation, Low/Medium/High ecological wild-food capacities 60/120/150 become 30/60/75; corresponding Wood caps are 37.5/75/125. All have biomass capacity 600, managed renewal 1.17/day, and corrected sustainable flow 2.37/day. A realized 1.25× safe harvest of 88.875 over 30 days reduced condition by about 0.000154. At q=1, healthy operated High vegetation had zero natural food and Wood service, full accessible food capacity 600, managed renewal 1.56/day and no condition damage without harvest. Ordinary forest expansion across q=.50 kept raw High vegetation and condition unchanged while logging zero-damage displacement.

One 20-year constant-forcing integration and twenty annual partitions had zero observed differences in Food, Biomass, condition, cultivation capital and Wood. A q=1 abandoned field crossed to q≈.5 after 160 years; single versus annual Wood projections also matched exactly, with no instant Wood at the starting zero cap. Save round-trip and continuation fingerprints matched. The CSV is regenerated at the ignored `Tools/Headless/bin/Debug/net8.0/Issue25EcologySweep.csv`; it is measurement output, not checked-in source. These controlled fixtures establish accounting and deterministic integration, not long-run natural-play balance or later erosion, nutrient, irrigation and pollution effects.

The separate Standard/80 full-opening audit generated its 524,288-tile world successfully but did not finish its opening-resolution phase after more than 20 minutes of active work; that run was stopped and is not counted as a pass. The fixed scalar/parallel replay and the 30-seed small-world deterministic benchmark provide the completed replay evidence; the longer Standard opening remains a performance and validation follow-up.

On the final source, `Test-Headless.ps1 -Seeds 30 -Geography` passed the fixed suites (19,435 explicitly counted assertions, plus the twelve-resolution replay), then completed 30 seeded worlds with 120/120 tribes surviving, zero illegal orders, and technology counts 38 Husbandry / 56 Cultivation / 26 Watercraft. Geography audits completed twelve seeds in each of Continents, Archipelagos and Pangaea. Unity 6000.5.10f1 EditMode passed 29/29, including the new q=.5/q=1 standing-cover renderer assertion. A separate Windows player build completed successfully at `Builds/Issue25CultivationEcology/Anthropocene.exe`, with rebuilt runtime and simulation assemblies. The player was not interactively smoke-tested, so native usability and actual rendered appearance remain unverified beyond EditMode renderer assertions.

### Issue #25 merge correctness stabilization

The RidgeMask observation constructor again copies the source tile value. A nonzero-mask fixture verifies the live observation, indexed snapshot, serialized DTO, saved tile and save/load observation replay. Ecological extraction pressure now compares realized human-plus-herd extraction per day with the shared sustainable rate per day, using only a `1e-12` daily-rate divide-by-zero guard. A zero-rate tile with realized stock extraction incurs strong damage; zero extraction incurs none. The pastoral craft fixture now has a tiny positive biomass recovery rate because its former zero-rate, billion-unit standing-stock setup was correctly classified as unsustainable by this fix. No production balance constant or allocation step changed.

Controlled human `Food` claims ran for 500 years at q=.40/.60/.80/1.00 under full operation. At both .75× and 1× of the physically usable sustainable allowance, all claims were realized, cumulative extraction damage was zero and ending `LandCondition` remained 1. At 1.25×, all four fields realized extraction above the safe allowance in all 500 years; cumulative pressure damage was about .944 and ending condition about .389. The q=1 safe field retained full cultivated biomass accessibility with zero natural food service. Degraded starts at condition .50/.75 and q=.60/1.00 recovered to about .951/.975 over 500 sustainable years; biomass and managed production both rose with condition and cultivation itself added no damage. Half operation initially halved managed flow and its contribution to the safe allowance exactly once; after 500 years q decayed from .80 to about .271 with no condition damage.

Mixed human `Food` and herd `PotentialFood` claims realized .9× and 1.3× of the combined safe flow from one biomass budget. The former caused no damage; the latter caused positive damage, and reversed claim submission produced the same result. A low-flow 20-year fixture matched annual and seasonal partitions to numerical precision. Seven-day partitions differed by about `5.98e-5` cumulative damage, `5.81e-5` condition, `0.00194` Food and `0.00252` PotentialFood, with no material extraction difference; each segment separately closed mass balance. A virgin forest/woodland Wood source was first materialized at reduced stock under cultivation, reached zero at q=1, remained zero at same-time abandonment and regrew at the configured duration-aware rate.

The full headless correctness path with zero benchmark seeds passed 55,884 counted assertions across 26 suites, including 43,979 issue-25 ecology assertions, 81 Wood assertions, 14 agent-contract assertions, 539 pastoral craft assertions, Farm Tool checks and twelve-resolution scalar/2/4-worker/reordered replay. Issue-25 save and continuation fingerprints matched. Unity 6000.5.10f1 EditMode also passed 29/29 on the stabilization source with `-batchmode -nographics`; the result XML is ignored under `TestResults/Issue25Stabilization/EditMode-Headless-Retry.xml`. The first sandboxed launch stalled before licensing initialization, while the elevated headless retry resolved entitlement and finished normally. Standard/80 turn-time work is deferred separately and is not part of this correctness pass.

## Issue #31 subsequent subsistence discovery — September 28, 2026

The first breakthrough still selects one primary route and applies its optional compatibility seed/reward once. At the same Close boundary and on later turns, independently qualified Society-owned Hunting, Gathering and Fishing practice can acquire Husbandry, Cultivation and Watercraft respectively at the configured 225 effective points. The existing selected secondary-domain carryover after a forced first transition applies without rewriting raw experience. Later acquisitions add only knowledge; no second opening herd, field, fishery or reserve is created. The next Prepare is the first opportunity to assign newly legal labor or use newly legal movement. Watercraft does not enable the shared Economy control in this change.

The focused progression checks cover same-Close dual acquisition, a real gathering receipt crossing the threshold without retroactive Farmer output, forced carryover, a future-time/subthreshold negative, once-only compatibility rewards, old completed Neolithic saves without transition seeds, legitimate false/zero new-save values, and own-only observation serialization that remains unchanged when rival knowledge changes. Existing 34-resolution scalar/2/4-worker, reordered-collection and save-continuation checks passed in the focused economy suite. The full fixed suite with zero seeded benchmark worlds is rerun on the final branch revision; natural multi-world secondary-discovery rates and native player interaction are not inferred from these fixtures.

## Opening-to-economy hunter recall — October 6, 2026

The event-driven transition marks only hunter detachments already present when
Agriculture, Husbandry, or feature-enabled Fishing first opens a resident food
economy. The built-in policy holds their source camp, returns and explicitly
reintegrates them, while later dispatches remain ordinary. Feature-off
Watercraft waits for a qualifying secondary unlock. The optional saved hunter
bit is absent/false in older saves and owner-visible in observation schema 21.

The 27 focused assertions, complete fixed zero-seed suite, documentation checker
and both registered 50-turn Fishing tests passed; the latter reproduced their
per-turn JSON and final fingerprints exactly. A larger paired census over
Continents 1–5 and Archipelagos 1–5 reduced the no-movement `<=50` resident tail
from 228 camps to 40 and the all-feature linked tail from 135/4,272 (3.16%) to
82/9,195 (0.89%). Turn-50 medians clear the 384 Agriculture and 306.4 Husbandry
population gates in both configurations. All residual `peak >= 100` to `final
<= 50` cases in the all-feature run were migration/fission dispersal, not
starvation. The all-feature cohort is much larger and therefore slower: the
result creates 8,395 post-checkpoint daughter camps versus 3,472 before. Full
statistics, scaling interpretation and ignored evidence paths are in
[EconomicTransitionRecall.md](EconomicTransitionRecall.md).

### PR 45 developer atlas follow-up (6 November 2026)

The full-world developer preview now includes biome-coloured Topography with
continuous contours/hillshade and an optional contour overlay on Ruggedness.
An eight-frame Standard/Continents/11/80 capture checks unchanged authoritative
state and player visibility, then leaves the interactive atlas open. The three
regional inspections use complete 61-cell ruggedness fits. See
[TopographyAndRuggedness.md](TopographyAndRuggedness.md#full-world-atlas-review--6-november-2026)
for scope, capture command and initial measured cache-build costs. This is a UI
validation, not a training comparison or an exact-site recreation of the chat
prototype.

### PR 45 terrain/climate inspection audit

See [TerrainClimateAudit.md](TerrainClimateAudit.md) for the seed-11 diagnostic
and the distinction between implemented atlas improvements and unimplemented
generation changes. The focused contour suite passes 984 assertions, including
retained player intervals and shallow relief resolved by the finer atlas lattice.

### PR 45 physical altitude climate (6 November 2026)

Generator 15 implements the user-authorized physical altitude scale for new
worlds: 12,000 metres per normalized height unit, with 6.5 C/km cooling and a
conservative final-height temperature/rain/snow correction before ecology.
Older saves retain legacy calibration and exact stored heights/profiles.
[TerrainClimateAudit.md](TerrainClimateAudit.md) records the design, seed-11
comparison, scale measurements and remaining river/dissection limitations.

The complete fixed headless suite, three-seed opening validation and 36 compact
geography cases passed (`3 --jobs=3 --geography`). Focused coverage includes
28 altitude/climate assertions, 15 climate, 20 drainage, 35 morphology and
984 topography assertions. Historical S24 fishing and geological payload
goldens explicitly use legacy altitude; physical defaults still exercise the
current generator, resource accounting, presets, determinism and saves.
Unity 6000.5.10f1 Development build succeeded and all 31 EditMode tests passed.
The current-contract document checker passed. These are deterministic
simulation/UI validations, not training-readiness evidence.

Standard seed 11 retained 80/80 viable camps (minimum 107.4%); 2048×1024 retained
160/160 (minimum 86.1%). The extra generation pass took 19.88 ms at that larger
scale, with an 8 MiB temporary height snapshot. New climate changes biomes,
resources and start distributions; [Playtesting.md](Playtesting.md) has the
remeasured presets. Evidence lives in ignored `TestResults/PR45Altitude/`.

The fourteen-frame 1920×1080 atlas route passed at source revision `28e221b`:
world, rolling region, rough coast, smooth uplands, river region, highest peak,
annual temperature and annual snowfall. World fingerprint and player-visible
tile IDs stayed unchanged. The peak inspector shows 5,647 m, -26.0 to -17.3 C,
Ice biome and snow in all four profiles. Full-world contour/river raster builds
took 636–659 ms; regional builds took 28–376 ms depending on contour density.
These are cache reconstruction costs, not steady-state frame measurements.

### PR 45 drainage-shaped terrain (6 November 2026)

Generator 16 implements the requested river incision and preferential ancient
uplift margin erosion. [DrainageTerrain.md](DrainageTerrain.md) records the
mechanism, scaling, bank grading, compatibility and matched seed-11 measures.
The complete fixed suite, three-seed opening validation and 36 compact geography
cases pass. New focused coverage has 37 river/margin assertions, and altitude
compatibility coverage now has 30 assertions. Both drainage graphs descend the
same final terrain; stored river endpoint surfaces equal raw corner means.
Standard seed 11 has zero uphill river edges and 80/80 viable starts; the
2048×1024 probe has 160/160 viable starts. Terrain, climate, biome/resource
generation and start placement change for new worlds; saved worlds do not rerun
generation. This is deterministic validation, not training-readiness evidence.
Ignored evidence: `TestResults/PR45Erosion/`.

The final checks include segment midpoints in the interpolated terrain, not
only corner endpoints. The full suite/geography matrix passed with those
constraints. A subsequent focused save check verifies the erosion rasters and
bank-grading diagnostics are transient and omitted from serialized worlds.
The final 2048×1024 run took 32.02 s overall, including terrain-metric warmup;
the valley pass took 2.725 s. Single-run timing and the deep-breach limit are
recorded in the design document.

Unity 6000.5.10f1 built source revision `0e58933` successfully and passed all
31 EditMode tests. The sixteen-frame 1920×1080 atlas route passed with unchanged
world fingerprint and player-visible tiles. Visual review covered full-world
Topography/Ruggedness, the desert-river valley and paired ancient-flank views:
contours show incised channels, the selected flank scores 69.27/100, biome
colour remains visible in Topography, and labels/legends fit. The live layer
switch preserves framing. Hex-derived angular channels and flat reaches remain
visible limitations, not a claim of fully naturalistic erosion or exact chat
prototype parity. The viewer is left open on full-world Topography with rivers.
Evidence: `Build-reviewed.log`, `EditMode-reviewed.xml`, `Captures/captures.txt`
and the sixteen PNGs under `TestResults/PR45Erosion/`.
