# Camp growth planning: native playthroughs, 29 November 2026

The [new planner](CampGrowthMobility.md) compares the growth support of shared
land against visible alternatives, including uncertain catchments, herd water,
field development, travel and lost housing. It can select the first legal step
toward a site two moves away. It does not force camps to disperse.

**The tested policy is more conservative and does not repair the expansion
collapse.** Three matched 80-founder worlds finish with 19.37% fewer people than
the already spacing-revised controls. Immediate return trips fall, but the share
of mobile camps close to villages increases slightly. The feature therefore
remains opt-in through `Subsistence.GrowthAwareCampMobility`, off in all opening
profiles and old saves. Village spacing remains three tiles.

## Fresh native worlds

Each pair starts from identical saved turn-one bytes: Standard 1024×512
Continents, 80 independent founding societies and 1,920 people. Seeds are 11,
47 and 1729. Both arms use the existing full subsistence revision, annual food,
PR53 civic cooperation and feedback. Only the candidate enables the new mobility
policy. These are ordinary AI → validated Prepare → Resolve playthroughs, with
no stock, technology, equipment, population or workforce grants and no policy
overrides. Runs stop at the first turn boundary after 2,000 years: 172, 172 and
174 turns respectively, with identical ending dates within each pair.

| Seed | Control population | Growth planner | Change | Villages, control → planner | Mobile camps, control → planner |
| --- | ---: | ---: | ---: | ---: | ---: |
| 11 | 375,685 | 361,016 | −3.90% | 108 → 100 | 54 → 51 |
| 47 | 568,386 | 475,682 | −16.31% | 137 → 118 | 124 → 77 |
| 1729 | 853,566 | 612,741 | −28.21% | 167 → 131 | 203 → 97 |
| Total | 1,797,637 | 1,449,439 | −19.37% | 412 → 349 | 381 → 225 |

All 80 founding societies remain represented in every fresh run. These controls
are the spacing-revised worlds, **not** the much larger original-rule controls
in the [earlier audit](NeolithicSubsistence80Tribes.md). The earlier 95.86%
population gap and this additional 19.37% reduction have different denominators.

![Population and proximity trajectories](Experiments/CampGrowthMobility-20261129-trajectories.svg)

## Movement and remaining constraints

| Aggregate measure | Control | Growth planner |
| --- | ---: | ---: |
| Actual moves by camps mobile at turn opening | 1,339 | 339 |
| Immediate consecutive-turn returns, all camp histories | 204 | 14 |
| Fissions | 557 | 343 |
| Mobile camps within two tiles of a village at endpoint | 291 / 381 (76.38%) | 176 / 225 (78.22%) |
| Endpoint mobile camps with no lifetime moves | 171 / 381 (44.88%) | 193 / 225 (85.78%) |
| Mobile camps with cultivation intensity ≥0.25 inside village exclusion | 79 | 31 |

The lower absolute number of nearby camps is not evidence of successful
dispersal: there are fewer mobile camps overall, and their nearby share rises.
Return counts include all historical camp movement and may include legitimate
rotations; they are not a direct count of harmful oscillation. The candidate
selects one two-step destination in seed 11. That is evidence of a selected
look-ahead plan, not proof of a completed two-step journey.

The resource estimate now distinguishes adequate sharing from constrained
growth, and focused checks demonstrate a profitable departure through a worse
waypoint. In these native worlds, however, that mechanism rarely produces a
longer route. Only 19 endpoint mobile camps in the candidate worlds have herds;
most of the clustering problem concerns farming camps. Field ownership,
development and relocation costs matter alongside grazing. Village promotion,
the existing fission destination cache and civic incentives remain constraints;
this experiment does not isolate their individual causal contributions.

Endpoint population-weighted food coverage is 99.63–99.83% in the candidate
worlds, versus 99.80–99.92% in controls. Cumulative starvation deaths fall from
14,994.66 to 11,820.94, but exposure also falls from 2.461 billion to 2.050 billion
person-years. That is approximately 6.09 → 5.77 starvation deaths per million
person-years, not evidence that lower population is a recovered expansion path.

## Mature-world continuation

A further matched pair starts from the stalled seed-11 endpoint and runs 31
ordinary turns, 201.90 years. The starting world has 375,685 people, 108 villages
and 54 mobile camps. The control finishes at 371,661 people, 108 villages and
54 mobile camps; the candidate at 371,561, 108 and 56. Both record two actual
mobile moves. Candidate fissions are two versus zero; nearby mobile camps are
47 versus 46. The new policy does not unstick most established camps.

## Correctness, scale and provenance

All **75 registered headless suites pass** on final simulation source, including
44 new camp-growth assertions. Coverage includes profitable sharing and
departure, water and edible-forage accounting, closed fish access, field
ownership, separate land/aquatic labor caps, partial-survey priors, no hidden
resource/private-rival leakage, deterministic collection order, schema-27 DTO
round trips, legal next-step movement, old-policy/village compatibility and
indexed housing lookup equivalence. A regression check preserves the per-step
relocation margin rather than amortizing it away into repeated return trips.

The eight completed playthroughs contain **1,098 ordinary turns**. Every run
passes invariants, zero rejected orders, census/Prepare purity and live/save
continuation. Revised occupancy and village separation are checked each turn.
Eight independent final-source endpoint replays match their recorded live
next-turn fingerprints. Movement audits reverse committed events and fission
births, verify the movement chains and reconstruct all 80 founders.

Controls used an initial executable with the flag disabled; candidates used the
final frozen policy build. They are not described as identical executables.
Every common per-turn economic statistic in the three controls exactly
reproduces its retained pre-mobility native history. All eight final-source
next-turn fingerprints also match. The machine-readable summary retains input,
output, executable and result hashes. Opening-profile default changes after
these runs do not affect the explicitly configured arms or their saved worlds.

The planner bounds sites to radius two (at most 19) and caches their radius-one
resource footprints. It uses visible competitors and indexed housing, without
per-candidate global scans or sub-turn simulation. Candidate fresh-world
planning averages 0.84–1.13 seconds per turn, resolution 1.03–1.46 seconds, and
peak working sets 2.00–2.11 GiB. The mature candidate averages 1.22 seconds
planning and 1.34 seconds resolution, peaking at 2.14 GiB. All 75 suites finish
in 180.4 seconds with a 1,961 MiB peak. These measurements share a four-CPU,
16-GiB machine with other runs: they are scale evidence, not an isolated
performance comparison or a large-empire/RL throughput benchmark.

Three seeds provide limited balance evidence. The estimates are conservative
resource/cost proxies, not calibrated demographic probabilities. Unity editor
compilation and interactive UI were not tested for this simulation-only change.

## Reproduction and retained evidence

From the repository root with .NET 8 and Python 3.11 or later:

```sh
dotnet build Tools/CivicGovernanceSweep -c Release
dotnet build Tools/NativeSaveReplay -c Release
dotnet build Tools/Headless -c Release
dotnet Tools/Headless/bin/Release/net8.0/Anthropocene.Headless.dll 0 --jobs=2 --check-timings

# Use fresh output directories. Repeat the candidate command for 47 and 1729.
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll --subsistence-playthrough --fresh-tribes=80 --seeds=11,47,1729 --arms=full --revision=revised --years=2000 --baseline=TestResults/Subsistence80/checkpoints --output=TestResults/CampGrowthMobility/control
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll --subsistence-playthrough --fresh-tribes=80 --seeds=11 --arms=full --revision=revised --growth-aware-mobility --years=2000 --baseline=TestResults/Subsistence80/checkpoints --output=TestResults/CampGrowthMobility/candidate/seed-11

# Mature pair: same --start for both, add --growth-aware-mobility only to candidate.
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll --subsistence-playthrough --start=TestResults/CampGrowthMobility/control/seed-11-full-final.anthro --seeds=11 --arms=full --revision=revised --years=200 --output=TestResults/CampGrowthMobility/mature-control

# Replay every completed endpoint, naming outputs control-11.json,
# candidate-11.json, etc.; mature-control-11.json and mature-candidate-11.json.
dotnet Tools/NativeSaveReplay/bin/Release/net8.0/Anthropocene.NativeSaveReplay.dll TestResults/CampGrowthMobility/control/seed-11-full-final.anthro TestResults/CampGrowthMobility/replays/control-11.json --settlement-audit
python Tools/CivicGovernanceSweep/SummarizeCampGrowth.py --plot
```

The summarizer also requires the earlier spacing-revised per-turn histories
under `TestResults/Subsistence80` to verify exact control parity; it refuses
missing, partial or mismatched evidence. Raw saves, receipts and replay audits
remain ignored local artifacts. Retained review evidence:

- [Summary and hashes](Experiments/CampGrowthMobility-20261129-summary.json)
- [Fresh runs](Experiments/CampGrowthMobility-20261129-runs.csv)
- [Mature pair](Experiments/CampGrowthMobility-20261129-mature.csv)
- [Trajectories](Experiments/CampGrowthMobility-20261129-trajectories.csv)
