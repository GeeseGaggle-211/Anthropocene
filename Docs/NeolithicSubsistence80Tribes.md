# Native 80-tribe playthroughs

This audit starts with **80 independent tribes**, rather than the four-founder
histories used in the earlier PR54 audits. Each Standard-sized Continents world
is 1024×512 tiles, with normal start separation 12, 80 founding societies and
1,920 people. Seeds 11, 47 and 1729 each have two 2,000-year native continuations:
the original PR54 rules and the combined camp-spacing, fishing-attribution and
net-recipe revision. A seventh, spacing-only seed-11 playthrough isolates the
placement/civic-exit change after the paired run revealed sharply reduced
settlement expansion.

## Completed outcomes

The combined revision reduces aggregate endpoint population from **43,431,103 to 1,797,637 (-95.86%)** across the three matched worlds. This is a large balance effect. The earlier four-founder, mature-checkpoint result of −5.14% does not describe these turn-one 80-tribe histories.

| Seed | Original population | Revised population | Change | Original villages / mobile | Revised villages / mobile |
|---|---:|---:|---:|---:|---:|
| 11 | 8,281,111 | 375,685 | -95.46% | 2,116 / 5 | 108 / 54 |
| 47 | 14,050,883 | 568,386 | -95.95% | 3,624 / 14 | 137 / 124 |
| 1729 | 21,099,109 | 853,566 | -95.95% | 4,840 / 68 | 167 / 203 |

Cumulative fissions fall from 10,427 to 557. All seven runs retain descendants of all 80 founding societies. Population-weighted camp stratification changes from +0.6045 to -0.2514. These are realized demographic and civic outcomes, not forecasts.

![Population and settlement trajectories](Experiments/NeolithicSubsistence80-20261129-trajectories.svg)

| Realized three-world total | Original | Revised |
|---|---:|---:|
| Resident fish | 23,936,690 | 1,243,271 |
| Fisher worker-years | 2,256,230 | 116,015 |
| Visitor fish on claimed grounds | 446,366 | 217 |
| Identified visitor fish | 27,440 | 217 |
| Visitor pasture forage | 0 | 2,488,981 |
| Dairy food | 238,303,303 | 127,607,999 |
| Positive-catch net users | 186 | 7 |
| Dairy-producing camps | 882 | 303 |

Resident fish per Fisher-year is 10.609 → 10.716; animal food per Herder-year is 5.300 → 5.489. These ratios compare different population, settlement and technology histories and do not isolate a recipe or Dairying treatment effect. Both arms already enable Dairying.

The revised seed-1729 world does not discover Netmaking during the run and makes no fishing gear; discovery is not guaranteed by enabling the feature. Revised seeds 11 and 47 discover it naturally, and all three revised worlds discover Dairying. Only seed 47 exercises visitor fishing under the revision: all 216.70 units of compliant visitor catch are identified. Every recorded ordinary-AI harvest respects authorization; excess harvest and grievances remain zero. These runs validate ordinary compliance, attribution of a visible fishing crew and new pasture encounters. They do not exercise deliberate fishing violations or excess-grievance creation.

## Isolating the seed-11 expansion effect

The additional spacing-only playthrough changes camp placement, village
promotion and civic exit opportunities, while retaining the original net recipe
and fishing attribution. At 2,003.72 years it has 375,684 people, 108 villages,
54 mobile camps and 84 cumulative fissions. The full revision has 375,685 people
and exactly the same settlement and fission counts. This isolates the large
seed-11 expansion effect to that spacing switch. It does not yet distinguish
site selection, promotion eligibility and the civic exit feedback from one another.
Population-weighted village/camp stratification changes from +0.58783 in the
original to −0.19120 in the revision. Median village headcount is much closer:
3,105.5 versus 3,016 people. The principal endpoint difference is the number of
villages, not a comparable reduction in the size of each surviving village.

The production receipts make the crafting change particularly clear in this
matched comparison: almost exactly 74.0284 gear units are made in each run.
The full revision consumes 18.5071 fiber and 14.8057 crafting worker-years;
spacing alone consumes 37.0142 fiber and 18.5071 worker-years. Wood and stone each fall from 1 to 0.5 per gear unit in the actual receipts.
The per-unit savings are the intended 50% material and 20% crafting labor.
The fiber debit is the PlantFood charged for fiber, not a separate inventory stock. This is a
manufacturing saving, not evidence of a population gain or of lower total
Fisher employment across different settlement histories.

Both seed-11 runs realize 73,673.48 units of visitor pasture forage, but no
visitor fish and no excess harvesting. The ordinary AI does not deliberately
violate permissions in these runs. The seed-47 revised run exercises visible attribution; closed access
and deliberate overuse still require the explicit-policy native
encounters in [the earlier revision audit](NeolithicSubsistenceRevision.md).
An absent encounter is not a passing demonstration of the permission fix.

## Why settlement expansion stalls

Follow-up: [camp growth planning and eight native playthroughs](CampGrowthMobilityValidation.md)
implements the visible sharing-versus-relocation comparison. It reduces return
trips but does not resolve clustering or recover expansion; it remains opt-in.

A follow-up reads the saved native histories and runs one ordinary AI → Prepare →
Resolve turn from each seed-11 endpoint. No gameplay rules are changed. Camp
positions are reconstructed from committed movement events and fission records;
they match every surviving camp's saved endpoint position. The resulting
[diagnostic counts](Experiments/NeolithicSubsistence80-20261129-settlement-diagnosis.json)
support a placement/relocation mismatch, while leaving the contribution of civic
feedback to the full population difference unresolved.

| Seed | Revised mobile camps | Within two tiles of a village |
|---|---:|---:|
| 11 | 54 | 46 |
| 47 | 124 | 88 |
| 1729 | 203 | 157 |

Across the three endpoints, 291 of 381 mobile camps lie inside a village's
three-tile exclusion distance. In revised seed 11, 39 of 84 daughters were
founded one or two tiles from their parent; none of the original 2,041 daughters
were founded that close. Only 30 surviving revised daughters are villages,
versus 2,036 original daughters. All 54 remaining revised mobile camps know
Agriculture: this label does not imply a pastoral or nomadic economic strategy.
Thirty have never moved. Eleven already meet the agricultural intensity
qualification for village promotion but fail its spacing gate. The other 43
cannot be described as blocked *only* by village spacing.

The movement policy in `Agents.cs` compares one-step food/herd support against
retained fields, fixed housing and relocation inertia. It has no explicit value
for reaching a village-eligible site and no multi-step migration plan. In the
diagnostic next turn, none of these 54 camps chooses to move. For example, camp
2225 has 755 residents, cultivation intensity 0.442, and sits two tiles from its
parent without having moved since founding. Its best available movement score
is −8.93, versus zero for staying. Relaxing spacing permits adjacent settlement
without teaching this policy how to disperse later; the previous spacing rule
implicitly supplied that initial separation. Fission site ranking prioritizes
ecological support and only uses shorter distance as a tie-breaker, so this is
not an explicit preference for kin proximity.

Further fission also stalls. In the revised endpoint's next native turn, 59 camps
reject their candidate because the movers' welfare gain is insufficient, 45 fail
the optimistic mover bound before site evaluation, 56 are excluded because of
immigration, and two fail minimum size. No fission commits. Of 162 surviving
camps, 161 retain cached targets and 151 targets are at least 100 turns old.
`Fission.cs` keeps a cached site while it is physically habitable, even when its
welfare evaluation fails; the active ecological-selection mode does not then
try another site. This identifies a reconsideration limitation, not proof that
another destination would pass. The original endpoint also has rejected cached
sites and no next-turn fissions, so this behavior is not unique to the revision.

The spacing switch additionally changes the civic estimate of available exit
land, with downstream welfare and fission incentives. The spacing-only
2,000-year playthrough reproduces the population reduction, but does not separate
that feedback from placement and promotion. The evidence supports suppressed
settlement expansion and persistent nearby camps; it does not establish that
promotion blockage alone causes the entire 95.86% population difference. A
follow-up correction should preserve legal mobile camps and village separation,
value viable destinations and migration paths, and reconsider failed fission
targets. Its demographic effect still requires matched native playthroughs.

## Validation and scale

All **seven native playthroughs / 1,208 turns** reach their endpoints with resolver invariants, zero rejected orders and census/Prepare purity. Six original live-versus-saved next-turn checks pass. The original seed-1729 check runs out of managed memory after writing its completed save; its endpoint is recovered and independently replayed in two one-world processes with identical next-turn fingerprints. This establishes deterministic saved-state replay, but the original pre-save live comparator was not persisted and remains unverified. The three pairs share identical starting bytes. Revised and spacing-only runs retain village separation and unique occupied sites at every turn boundary. The summarizer also reconciles every raw turn total, checks every material debit and verifies `Realized ≤ Authorized ≤ Requested` (relative tolerance `1e-8`) for all ordinary-AI permission receipts.

| Seed | Original planning + resolution / turn | Revised / turn | Original peak RSS | Revised peak RSS |
|---|---:|---:|---:|---:|
| 11 | 13.16 s | 1.61 s | 6.76 GiB | 2.57 GiB |
| 47 | 23.86 s | 2.44 s | 10.16 GiB | 2.46 GiB |
| 1729 | Unavailable (OOM) | 2.85 s | Unavailable (OOM) | 3.12 GiB |

The original seed-1729 phase timings and process peak were lost when validation aborted, and are reported as null rather than reconstructed. The harness now records pending measurements and the live comparator before reloading, releases the first world and compares sequentially. [Recovery evidence](Experiments/NeolithicSubsistence80-20261129-recovery.json) records both independent saved replays and the failure. The original worlds grow into thousands of settlements and millions of people. Their higher execution cost is measured on those larger active states; the table is not a fixed-state speedup claim. Runs share four CPUs and 16 GiB RAM and use scalar phase execution. The full raw saves are retained locally under `TestResults`, including the larger control histories.

All 74 registered headless suites pass locally (198.9 seconds). The occupied-site automation test now checks the earlier order-validation rejection and separately checks direct placement arbitration; this fixes a stale expectation without changing the engine. Both GitHub workflows passed on `540f54b`. The fishing inspector now obtains input costs from the actual recipe. Unity compilation and interactive UI layout remain unverified in this environment.

Evidence: [summary and provenance](Experiments/NeolithicSubsistence80-20261129-summary.json), [run metrics](Experiments/NeolithicSubsistence80-20261129-runs.csv), [100-year census trajectories](Experiments/NeolithicSubsistence80-20261129-trajectories.csv), [per-turn flows](Experiments/NeolithicSubsistence80-20261129-turns.csv), and [endpoint camp census](Experiments/NeolithicSubsistence80-20261129-camps.csv). The JSON records input-save, final-save, executable and raw-result hashes.


## Method and provenance

Both members of each pair load identical turn-one save bytes. The driver uses
normal AI → validated Prepare → Resolve decisions from the Paleolithic opening
onward. There is no 600-year historical checkpoint, no Plough/Irrigation grant,
and no added population, animals, materials, equipment, workforce or technique
knowledge. The civic experimental profile supplies annual land food, resident
fishing, claims, Netmaking, Dairying, civic feedback and cooperation in both arms.
Only the three revision switches differ. No policy overrides are injected.

The engine remains unchanged during this audit. The harness adds a generated
native-start mode, verifies the requested independent founding population and
map size, and records planning/resolution time separately from census work.
Each run retains actual resource/production receipts, discoveries, staffing and
100-year censuses. It checks zero rejected orders, resolver invariants, endpoint
census/Prepare purity and attempts exact live-versus-saved next-turn replay.
The largest control exhausts memory during that final check; its distinct saved-state
recovery validation and missing timing data are documented above. Revised runs
also check occupied sites and village separation at every turn boundary.

Timing is diagnostic, from concurrent processes on a shared four-CPU environment,
not an isolated performance benchmark. Planning and resolution timings exclude
generation, census, receipt serialization and save/replay validation. The total
audit timer includes the playthrough and endpoint checks, but starts after initial
world loading/configuration. Process peak memory includes the whole audit, including loaded save copies. Global stock
censuses traverse the map; they are read-only instrumentation, not production
simulation work.

The earlier four-founder audit applied the revisions after a mature historical
checkpoint. This audit activates them from turn one and uses a larger map.
Differences from the earlier aggregate percentage therefore cannot be attributed
to the number of founding tribes alone. The original/revised comparisons within
this audit do use identical starts.

## Reproduce

Build `Tools/CivicGovernanceSweep` in Release with .NET 8. The summarizer uses
Python 3 and Matplotlib. Use fresh output directories:

```bash
for seed in 11 47 1729; do
  for revision in original revised; do
    dotnet run --no-build --project Tools/CivicGovernanceSweep -c Release -- \
      --subsistence-playthrough --fresh-tribes=80 --seeds=$seed --arms=full \
      --revision=$revision --years=2000 --progress-every=20 \
      --baseline=TestResults/Subsistence80/starts \
      --output=TestResults/Subsistence80/seed-$seed-$revision
  done
done
dotnet run --no-build --project Tools/CivicGovernanceSweep -c Release -- \
  --subsistence-playthrough --fresh-tribes=80 --seeds=11 --arms=full \
  --revision=spacing --years=2000 --progress-every=20 \
  --baseline=TestResults/Subsistence80/starts \
  --output=TestResults/Subsistence80/seed-11-spacing
python Tools/CivicGovernanceSweep/SummarizeSubsistence80.py \
  TestResults/Subsistence80/seed-11-original \
  TestResults/Subsistence80/seed-11-revised \
  TestResults/Subsistence80/seed-47-original \
  TestResults/Subsistence80/seed-47-revised \
  TestResults/Subsistence80/seed-1729-original \
  TestResults/Subsistence80/seed-1729-revised \
  TestResults/Subsistence80/seed-11-spacing \
  --output TestResults/Subsistence80/report
```

The summary checks matching initial-save hashes, 80 distinct founding societies,
1,920 opening people, complete histories, reconciliation of raw per-turn receipts
with accumulated totals, and all run-level validation flags. Generated saves and
raw logs remain under ignored `TestResults`; committed evidence records their
hashes and the measured outcomes.

To repeat the largest saved-state replay without holding two worlds at once,
use fresh result paths and the retained endpoint:

```bash
mkdir -p TestResults/Subsistence80/recheck
for replay in a b; do
  dotnet run --project Tools/NativeSaveReplay -c Release -- \
    TestResults/Subsistence80/seed-1729-original-early/seed-1729-full-final.anthro \
    TestResults/Subsistence80/recheck/$replay.json
done
```

Compare `inputSha256`, `initialFingerprint` and `nextFingerprint` between the
two outputs. `RecoverSubsistence80.py` reconstructs the missing run result from
the original census and receipts only after those checks agree; it refuses to
overwrite an existing result. It explicitly leaves the original live/save check
false and lost timing fields null. The updated playthrough harness stores pending
metrics and the live fingerprint before reloading, then releases the first world
and its serialized buffer before continuing the saved copy. A saved-start check
on the completed seed-11 revised world passes this sequential comparison with
the pending fingerprint preserved (51.6 seconds; 1.97 GiB process peak).
