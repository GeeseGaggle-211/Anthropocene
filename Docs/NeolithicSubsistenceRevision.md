# Native playthroughs of the camp, fishing-permission and net-chain revision

These are **four-founder histories continued from mature checkpoints**, not
80-tribe openings. The checkpoints include the earlier 600-year history and its
historical Plough/Irrigation grant; no further grants were made in these trials.
See the [80-founder audit](NeolithicSubsistence80Tribes.md) for Standard-world
playthroughs with the revisions active from turn one and no such historical grant.
The 5.14% population change below is specific to these mature histories.

This follow-up to PR54 implements the requested relaxation for camps while
retaining village spacing, fixes witnessed fishing attribution, and reduces net
crafting inputs. These are full AI → validated Prepare → Resolve continuations,
with native staffing and ordinary economic-policy orders. No population, animal,
resource, equipment or technology grants were added.

## Rules tested

- A mobile camp may occupy an empty neighboring tile, including beside a village.
  Relocating a village abandons its village status. Fission uses the same rule.
  A camp may become a village only at least three tiles from other villages;
  simultaneous qualifications use camp-ID order. Civic exit opportunities use
  the new legal camp destinations.
- A claimant can identify an observed fishing party from its actual
  catch on a visible ground, without also seeing its home. Hidden activity,
  zero-catch intentions, private herd ownership, and foreign requested/authorized
  quantities remain hidden. Actual overuse produces the existing grievance;
  this change adds no retaliation or sanctions.
- Nets take half the previous fiber, stone and wood per unit, and 20% less
  crafting time (25% higher output rate). They still require weaving and shared
  tools. Equipped fishing productivity and wear are unchanged. Manufacturing
  forecasts and actual debits both use the revised recipe.

All three switches are explicit in the two experimental opening profiles;
absent switches retain the older saved configuration. Observation schema 26
exposes the effective mobile distance alongside the village distance. See the
[mechanics and scaling contract](NeolithicSubsistence.md#camp-proximity-and-witnessed-fishing-revision-pr54).

## Method and provenance

Each seed (11, 23, 47, 101, 1729) loads the same checkpoint bytes used in the
[original native audit](NeolithicSubsistencePlaythrough.md). Each continuation
lasts 267 turns / 2,002.88988 years. The five original full-feature histories are
compared with five spacing-only, five net-recipe-only, and five combined revised
histories. Four seed-101 policy cases—70% reserved, open, closed, deliberate
overuse—are run under original, detection-only, and combined revised rules.
Policy cases disable both new techniques to isolate access effects. The four
revised policy cases also run in seed 47, where the ordinary playthrough produced
a grazing encounter, to test pasture permissions through native decisions.

A further original full-feature seed-101 replay verifies exact equality of all
aggregate receipts and endpoint camp rows with the previous audit. All four
recreated original policy cases also reproduce their previous receipts and camp
rows exactly. This gives 32 new retained full playthroughs (8,544 turns), plus
the five prior full-feature histories reused for comparison. Every retained new
run checks zero rejected orders, world invariants, census/Prepare purity and
exact live-versus-save next-turn replay. Five further 200-year native continuations
branch from the unmodified revised seed-47 endpoint, where village 88 and camp 92
already share pasture. These include a closed-access plus deliberate-overuse
case, retain both techniques, and change only ordinary
access policies. Their starting hash must match the parent playthrough’s final
save. Spacing-enabled runs additionally check
camp occupancy and village separation at every turn boundary.

The early `spacing` directory omitted the civic exit calculation update and is
excluded; only `spacing-final` is used. Early `revised`, `policy-detection` and
`policy-revised` trials identified resident fishers only and are also excluded.
Final detection/combined evidence comes from the `*-all` directories, which
cover resident, hunter and passive fishing parties. The 300-year diagnostic is
a production trace, not an outcome comparison. Different binary hashes reflect
these revisions; the net-only batch has both spacing and detection switches off,
so those corrections do not affect its equations. Original historical
fingerprints are not compared across the additive saved settings.

## Measured effects

Five-world totals after the same 2,003-year continuation:

| Measure | Original PR54 | Camp spacing only | Net recipe only | Combined revision |
|---|---:|---:|---:|---:|
| Population | 466,391 | 443,333 | 463,447 | 442,401 |
| Villages | 108 | 98 | 107 | 98 |
| Mobile camps | 0 | 8 | 0 | 8 |
| Resident fish harvested | 8,270,581 | 6,059,726 | 8,545,051 | 6,349,319 |
| Fisher worker-years | 1,712,293 | 1,273,691 | 1,777,909 | 1,320,607 |
| Fish per Fisher-year | 4.830 | 4.758 | 4.806 | 4.808 |
| Fishing gear made | 1,569.8 | 1,308.4 | 1,498.0 | 1,298.2 |
| Fiber input per gear unit | 0.50 | 0.50 | 0.25 | 0.25 |
| Crafting years per gear unit | 0.25 | 0.25 | 0.20 | 0.20 |
| Visitor forage | 0 | 144,858 | 0 | 144,858 |
| Population-weighted camp stratification | 0.513 | 0.226 | 0.504 | 0.220 |

**Camp proximity has a real gameplay effect, with a cost.** The full revised
histories include actual visitor grazing: 144,858 units, all from village 88's
claimed pasture used by mobile camp 92 in seed 47. No villages violate their
three-tile separation at any checked boundary. The endpoint has eight mobile
camps and 98 villages, compared with no mobile camps and 108 villages previously.
Combined population falls **5.14%**. Camp-weighted-by-population stratification
falls from **0.513 to 0.220**. Relocation, blocked village promotion and changed
civic exit opportunities all participate in these histories; this is not a
fixed-population estimate of grazing competition alone.

**The net recipe becomes cheaper, without solving the wider supply problem.**
Actual native production uses half the fiber, stone and wood and 20% less craft
labor per gear unit. The net-only arm increases catch **3.32%**, increases Fisher
work **3.83%**, and changes fish per Fisher-year **−0.49%**. Gear production falls
4.57%, despite the cheaper recipe. The original seed-101 full-feature replay
records 769 production attempts: 636 start with zero plant input; of 1,000.014
requested units, 785.940 are produced, with 214.074 cut at the food-input gate.
Other recorded gates cut essentially zero. This diagnoses attempted production,
not the planner orders it never requested. Native staffing and typed food supply
still matter; the recipe change is not evidence of the theoretical Fisher labor
saving. First organic Netmaking/Dairying discovery times are unchanged across
these matched worlds. Eighteen camps use equipped nets and 36 receive dairy food
in the combined revision.

**Fishing permissions now produce observable consequences.** In the seed-101
comparison, detection alone preserves every economic total and endpoint camp row
exactly, while attributed excess rises from zero to **15,624.370**, all of the
actual excess catch. The first resident-only attempt found just 447.620; tracing
the other paths exposed the missing hunter/passive-party attribution. The final
rule covers every actual fish harvest at a visible claimed tile. Hidden grounds,
zero-catch requests and private foreign planning remain hidden. Grievances still
have no automatic retaliation or economic penalty.

| Seed-101 visitor fish | Original / detection-only | Combined revision |
|---|---:|---:|
| 70% reserved | 14,142.382 | 6,952.674 |
| Open | 29,226.913 | 17,313.974 |
| Closed | 0 | 0 |
| Deliberate overuse, 70% reserved | 42,552.987 | 17,331.595 |
| Observed excess in overuse case | 15,624.370 with detection (original: 0) | 8,505.424 |

The early-checkpoint seed-47 policy cases, with techniques disabled, produce no
visitor grazing: changing the development path avoids the encounter. Those
negative results are retained. The saved-encounter continuations instead begin
from the unmodified combined seed-47 endpoint, with the same village, camp,
animals, techniques and resource stocks. They run **48 ordinary turns / 201.024
years** each:

| Pasture policy | Visitor forage | Observed excess | Total managed-animal food |
|---|---:|---:|---:|
| 70% reserved | 16,463.118 | 0 | 180,384.920 |
| Open | 16,463.118 | 0 | 180,384.920 |
| Closed | 0 | 0 | 113,747.814 |
| Deliberate overuse, 70% reserved | 16,463.118 | 0 | 180,384.920 |
| Deliberate overuse, closed | 16,463.118 | 16,463.118 | 180,384.920 |

The 30% common allowance is sufficient here, so open access and deliberate
overuse at 70% reservation do not increase harvest. Closing access blocks real
demand (9,684 forage units requested over the closed continuation) and reduces
managed-animal food **36.94%**. Deliberately violating the closed policy restores
the harvest and creates an equal observed pasture grievance. Slaughter remains
112 in every branch. This demonstrates normal camp–village grazing access and
violation through the native resolver; it does not establish that all maps or
policy shares will generate conflict.

## Validation and limits

- **37 new native playthroughs:** 32 long continuations plus five established-
  encounter continuations, **8,784 ordinary turns**. Every retained run has zero
  rejected orders, valid world invariants, pure census/Prepare and exact saved
  next-turn replay. The comparison also reuses five prior histories.
- **57,452 assertions across 20 relevant suites**, including 259 focused
  subsistence, 802 camp-spacing and 683 fission assertions. Tests cover all
  fishing-party paths, hidden activity, zero output, redaction, actual recipe
  debits, promotion, occupied-site conflicts, saving and worker-order replay.
- Release builds, current-contract checks and whitespace checks pass. Unity
  editor compilation and interactive UI are not exercised by this headless work.
- The five inherited-history worlds and one established grazing encounter are
  limited evidence, not robust balance calibration. In particular, the population
  reduction and remaining net-supply constraints should remain visible in review.

[Machine-readable results and hashes](Experiments/NeolithicSubsistenceRevision-20261129-summary.json),
[per-run comparison](Experiments/NeolithicSubsistenceRevision-20261129-runs.csv), and
[population/resource trajectories](Experiments/NeolithicSubsistenceRevision-20261129-trajectories.csv)
retain the measurements, counterfactuals, discovery times and provenance.

## Reproduce

From the repository root, build `Tools/CivicGovernanceSweep` in Release and run:

```bash
for revision in spacing nets revised; do
  dotnet run --no-build --project Tools/CivicGovernanceSweep -c Release -- \
    --subsistence-playthrough --revision=$revision --arms=full \
    --output=TestResults/NewSubsistenceRevision/$revision
done
for revision in original detection revised; do
  dotnet run --no-build --project Tools/CivicGovernanceSweep -c Release -- \
    --subsistence-playthrough --revision=$revision --seeds=101 \
    --arms=reserved,open,closed,overuse \
    --output=TestResults/NewSubsistenceRevision/policy-$revision
done
dotnet run --no-build --project Tools/CivicGovernanceSweep -c Release -- \
  --subsistence-playthrough --revision=revised --seeds=47 \
  --arms=reserved,open,closed,overuse \
  --output=TestResults/NewSubsistenceRevision/pasture-policy
dotnet run --no-build --project Tools/CivicGovernanceSweep -c Release -- \
  --subsistence-playthrough --revision=original --seeds=101 --arms=full \
  --craft-diagnostics --output=TestResults/NewSubsistenceRevision/original-check
```

To test the established encounter, continue the saved revised full-feature seed
47 with its techniques still enabled:

```bash
dotnet run --no-build --project Tools/CivicGovernanceSweep -c Release -- \
  --subsistence-playthrough --revision=revised --seeds=47 --years=200 \
  --arms=reserved,open,closed,overuse,closed-overuse --policy-techniques \
  --start=TestResults/NewSubsistenceRevision/revised/seed-47-full-final.anthro \
  --output=TestResults/NewSubsistenceRevision/encounter-policy
```

Use fresh output directories. The driver reuses or recreates the checkpoint
cache described in the original report. Add `--craft-diagnostics` to retain
actual production-limit traces. To reproduce all five original comparison
histories, run `--revision=original --arms=full` without `--seeds`.

```bash
python Tools/CivicGovernanceSweep/SummarizeSubsistenceRevision.py \
  --original TestResults/SubsistenceNative/a TestResults/SubsistenceNative/b \
  --revisions TestResults/SubsistenceRevision/spacing-final \
    TestResults/SubsistenceRevision/nets TestResults/SubsistenceRevision/revised-all \
    TestResults/SubsistenceRevision/policy-original \
    TestResults/SubsistenceRevision/policy-detection-all \
    TestResults/SubsistenceRevision/policy-revised-all \
    TestResults/SubsistenceRevision/pasture-policy-all \
  --replay TestResults/SubsistenceRevision/original-check \
  --encounters TestResults/SubsistenceRevision/encounter-policy \
    TestResults/SubsistenceRevision/encounter-overuse \
  --output TestResults/SubsistenceRevision/report
```
