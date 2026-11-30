# Seasonal pasture validation (#55)

Seasonal herding runs on the shared-food relocation fix (#62), with kiln and
weir capital enabled. Native AI selects local pasture using visible geography
and its own herd/service forecast. No foreign private staffing or stores enter
that choice. Paid access remains a bilateral host decision.

## Controlled acceptance

All 79 fixed headless suites pass; the final focused pasture suite has 54
assertions. It covers pure preparation, saved continuation with reversed workers,
policy validation, private observations, consent/refusal, payment failure,
missing crew, shared home/common/contract stock, expiry inside a horizon,
analytical duration subdivision and partial-delivery typed-food refunds.

One-year matched villages retain 20 assigned Farmers and four Potters; only six
Herders accompany the visitor's ten goats. Host farmland produces 1.44 crop food
in all three cases. Growth is disabled to isolate the herd service comparison.

| Outcome | Home | Open pasture | Paid pasture |
| --- | ---: | ---: | ---: |
| Animal food | 0 | 18.5 | 18.5 |
| Herd nutrition | 0 | 0.4562 | 0.4562 |
| Realized forage | 0 | 4.625 | 4.625 |
| Travel Herder-years | 0 | 0.2630 | 0.2630 |
| Home Herder-years forgone, including travel | 0 | 3 | 3 |
| Food paid | 0 | 0 | 0.04625 |

This is a depleted-home service comparison, not a claim that half-year pasture
fully feeds the herd. Existing starvation grace is unchanged. Travel lowers
care/milking capacity; staff cannot also work at home. Crew drinking is shifted
rather than duplicated. Contract forage draws the existing home reservation;
common forage earns no payment. In the simultaneous-contract fixture two
50-unit requests share 70 reserved forage, pay seven food and refund three,
conserving Plant, Animal and Aquatic Food separately.

## Native evidence

Matched seeds 11, 47 and 1729 start from the same native 80-founder checkpoints
and run at least 2,000 physical years. Policies, technologies and geography are
not forced. The controls retain the shared-food fix. Seed 47 is rerun with the
final pasture executable disabled and exactly matches every published fix total
and endpoint population; seeds 11 and 1729 reuse those complete fix controls.
An earlier exploratory seed-47 run was stopped and is excluded.

The machine-readable [paired summary](Experiments/SeasonalPasture80-20261130.json)
and [CSV](Experiments/SeasonalPasture80-20261130.csv) preserve manifests, checkpoint
hashes, timing, food, herds, travel and demographic totals. The reducer rejects
unfinished runs, mismatched checkpoints, rejected orders or failed continuation.


| Seed | Home population | Pasture population | Home starvation | Pasture starvation | Trips |
| --- | ---: | ---: | ---: | ---: | ---: |
| 11 | 306,815 | 406,415 | 635.7 | 950.8 | 5,415 |
| 47 | 387,588 | 481,366 | 1,192.5 | 1,164.3 | 6,365 |
| 1729 | 529,831 | 676,857 | 1,588.1 | 2,856.5 | 6,465 |

All 80 founders survive in each arm and seed, with no rejected orders and exact
save continuation. All native trips use open pasture: zero paid agreements and
zero payment. Controlled tests demonstrate negotiated delivery, but these worlds
do not establish organic paid-access adoption. Across the pairs, final population rises 27.8%, animal food rises 46.1%,
and herd starvation deaths fall 14.9%. Human starvation rises from 3,416.3
to 4,971.6 (+45.5%), while person-years rise 21.5%; deaths per 100,000
person-years rise from 0.1908 to 0.2286 (+19.8%). This is an adverse
food-security tradeoff despite better pastoral output. The relocation fix
remains enabled: these results do not establish that all other hunger causes
are solved, or attribute the additional deaths to one specific cause.

## Cost and limits

The [component probe](Experiments/SeasonalPastureScale-20261130.json) evaluates
80, 320 and 1,280 eligible villages. Allocations are 12.8, 51.8 and 208.6 MB,
respectively, and essentially unchanged from 20 to 100 years. The homogeneous
probe exercises candidate comparison but selects no trips; it is not evidence
of contract settlement throughput. Recorded times are noisy (0.09–0.34 seconds),
not a p95 training guarantee.

At a mature native boundary with 183 camps, [whole-turn measurements](Experiments/SeasonalPastureTiming-20261130.json)
are 2.28 seconds disabled and 2.15 enabled (median of three warmed samples).
Allocations rise from 1,069.6 to 1,103.4 MB. Treat the timing difference as noise,
not a speed improvement. Local bounded candidate forecasts avoid duration loops;
no complete 1,280-village RL rollout has been established.

The Unity inspector source was updated, but this environment has no Unity editor;
its layout and assembly have not been compiled or visually verified here.

## Reproduction

Build `Tools/Headless` and run its executable with `0` for fixed suites, or
`--only=PastureChecks 0` for acceptance. Build `Tools/CivicGovernanceSweep` and use
`--subsistence-playthrough --fresh-tribes=80 --seeds=11,47,1729 --arms=full
--revision=revised --years=2000 --kilns=1 --weirs=1 --shared-food=1 --pastures=1`,
with `--baseline` pointing to the pinned checkpoint directory and `--output` to
a new directory. `SummarizePasture.py` reduces complete paired results.
`--pasture-audit --output=...` runs the component probe; adding `--input=...`
measures a saved native whole-turn continuation.
