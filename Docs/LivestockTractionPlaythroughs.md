# Livestock exchange and traction validation (#56)

The implementation builds on #63's seasonal herding and #62's shared-food fix.
Experimental profiles enable `Livestock`; absent settings preserve prior
behavior. Cattle are the first draft species; live-animal exchange can transfer
other configured domestic species under manual policies.

## Controlled behavior

All 80 fixed headless suites pass. The final focused acceptance suite has 63 assertions and covers source
reservation across simultaneous offers, partial delivery after depletion, failed
payment/ownership, typed-food refunds, fractional demographic conservation,
seller refusal, beneficial/unprofitable native buying, real draft provisioning,
partial service, duration subdivision, scarce feed/water, plough and care gates,
competing animal products, next-turn use and saved/reversed-worker continuation.
It also rejects invalid policy in both orders and loaded saves. Savings tests
cover zero opening stores, real post-meal retention, next-turn funded work,
unaffordable beneficial offers, no saving under a physical food deficit, and
saved continuation.

A pastoral village delivers cattle at Close. The buyer has no draft service in
that delivery turn, then feeds and waters the purchased cattle for field work
in its next prepared turn. Ordinary mortality, reproduction and slaughter run
before delivery; animals already consumed cannot also be sold. Payment follows
the surviving delivered quantity, and empty transferred groups are removed.

Matched authoritative one-year turns both harvest exactly 109.5 crop food.
The controlled comparison uses an established crop footprint,
working Plough and four owned cattle (two suitable adults). At 109.5 crop food:

| Cost | Human Plough | Cattle Plough |
| --- | ---: | ---: |
| Farmer-years | 8 | 4 |
| Whole-herd care-years | 0 | 2 |
| Field + herd labor | 8 | 6 |
| Stored Plant Food spent on draft feed | 0 | 6.5903 |
| Of which work surcharge | 0 | 1.3181 |
| Water provisioned for draft share | 0 | 5.6778 |
| Draft animal-years | 0 | 2 |
| Plough service units | 0.4 | 0.2 |
| Potential animal product forgone | 0 | 8.1111 |

Replacing the draft feed at this fixture's gatherer productivity adds 0.9028
worker-years, bringing field/care/feed replacement to 6.9028 versus eight. The
remaining animals still graze and drink through ordinary herd claims; the full
two assigned Herders are counted above. Animal product and breeding time forgone
are charged by the same draft share. Purchase price, ecology, tool replacement
labor and the value of those foregone products remain relevant economic costs;
this is not a claim of universal net benefit. Prices and marginal local values
enter native purchase decisions over a calibrated 40-year payback horizon.

The poor mixed-field fixture is affordable but the AI refuses it. A crop-focused
farmer accepts a beneficial offer, including a starter herd before it staffs
care in the following turn. Scarce fodder or water reduces/cancels draft service;
the existing human-powered Plough remains available.

## Native evidence

Seeds 11, 47 and 1729 use the pinned native 80-founder checkpoints, with kiln,
weir, shared-food and seasonal-pasture features enabled, for at least 2,000
physical years. `--livestock=1` enables exchange and traction. The disabled
seed-47 control is rerun with the experiment executable; the other controls
reuse the complete #55 runs after exact control-total comparison.

The [paired artifact](Experiments/LivestockTraction80-20261130.json) and
[CSV](Experiments/LivestockTraction80-20261130.csv) retain manifests, checkpoint
and executable hashes, continuation/purity checks, food, mortality and uptake.
The disabled seed-47 rerun reproduces every published #55 aggregate exactly.
`draftUses` includes numerical-scale services; `materialDraftUses` counts
receipts with at least 0.01 Farmer-year. Total Farmer-years report the magnitude
independently of either receipt count.
Earlier experiments without the final saving and water-quote policy are
excluded from the final comparison. The final executable is frozen in
`TestResults/LivestockTraction/release-bin`; manifests record its SHA-256.

All 80 founders survive in every seed and arm. No orders are rejected; all
continuation and pure-census checks pass. Native traction is used, while native
live-animal trading remains unproven: there are zero offers and deliveries.

| Seed | Final population: #55 → #56 | Starvation / 100,000 person-years: #55 → #56 | Draft uses ≥ 0.01 Farmer-year | Draft Farmer-years |
| --- | ---: | ---: | ---: | ---: |
| 11 | 406,415 → 405,821 | 0.1613 → 0.1613 | 199 | 8,582.3 |
| 47 | 481,366 → 481,690 | 0.1730 → 0.1729 | 18 | 811.5 |
| 1729 | 676,857 → 677,503 | 0.3130 → 0.3206 | 227 | 13,599.0 |

Across the three runs, 1,134 camp-turns retain food toward livestock goals.
There are 1,168 draft receipts, of which 444 meet the stated magnitude threshold,
providing 22,992.8 Farmer-years of service. They consume 42,967.8 stored Plant
Food and 32,190.0 opening freshwater; receipts attribute 67,431.6 potential
animal food forgone to draft time. Final population rises 0.024%, animal food
falls 0.090%, and dairy food falls 0.102%. Human starvation rises from 4,971.6
to 5,041.0; the exposure-normalized rate rises 1.37% (0.2286 → 0.2317 per
100,000 person-years), driven by seed 1729. This is neither a demonstrated
human-food improvement nor evidence of a functioning organic livestock market.

Final opportunity audits for [11](Experiments/LivestockOpportunity-11-20261130.json),
[47](Experiments/LivestockOpportunity-47-20261130.json) and
[1729](Experiments/LivestockOpportunity-1729-20261130.json) distinguish cattle
availability, Plough access and local field value from accepted offers. Cattle
and Plough farms are present; absence of sales is not evidence that cattle
failed to spawn. Controlled tests establish successful exchange and subsequent
use; native prices, retained-income valuation and local opportunities still
need balance work before claiming market adoption.

A separate [three-turn mature-world witness](Experiments/LivestockNativeFundingWitness-20261130.json)
starts from the unmodified #55 seed-47 endpoint and grants no resources or
workers. It finds no profitable draft plan or funded purchase in those turns.
This is a late-world opportunity check, not a substitute for full native
playthroughs: a mechanic can be useful earlier and uneconomic at that endpoint.

## Cost and limitations

The [scale probe](Experiments/LivestockTractionScale-20261130.json) covers 80, 320
and 1,280 villages at 20- and 100-year horizons. Manual cases exercise actual
provisioning and simultaneous animal settlement: 40/160/640 draft bundles and
40/160/640 offers deliver 80/320/1,280 animals, conserving animals and food after
fodder consumption. Allocations are 0.71/2.74/11.01 MB. Automatic valuation
exercises the same local decision path and refuses this mixed-field stress
fixture, allocating 1.99/7.94/31.86 MB. Allocations barely change with duration;
no yearly loop is introduced. These are component measurements, not full
1,280-village RL rollout throughput or robust p95 timings.

At a mature native boundary, [whole-turn timings](Experiments/LivestockTractionTiming-20261130.json)
are 2.54 seconds disabled and 2.27 enabled (medians of three warmed samples),
with allocations 1,104.1 and 1,109.6 MB. Treat the timing difference as noise,
not a speed gain. Measurements ran alongside independent native experiments,
so wall-time comparisons are particularly noisy. The sample has no active cattle traction.

Opening draft water is an explicit priority withdrawal. Quotes bound draft water
to its proportional share of actual opening stock against the owner's reference
human demand. Remaining animals and humans share the residual horizon pool;
future recharge does not fund guaranteed draft work.
This conservative provisioning model and local valuation heuristic may miss
profitable opportunities. Native absence is reported separately from controlled
capability. Unity inspector source is updated but could not be compiled or
visually verified because this environment has no Unity editor.

## Reproduction

Build `Tools/Headless`, then run with `0` for fixed suites or
`--only=LivestockChecks 0` for focused acceptance. Build
`Tools/CivicGovernanceSweep`; native flags are `--subsistence-playthrough
--fresh-tribes=80 --seeds=11,47,1729 --arms=full --revision=revised --years=2000
--kilns=1 --weirs=1 --shared-food=1 --pastures=1 --livestock=1`, with fresh output
and the pinned checkpoint directory as `--baseline`. `SummarizeLivestock.py`
reduces complete paired results. `--livestock-audit --output=...` runs the
component probe; `--input=...` measures a mature turn, and adding
`--opportunities` reports cattle, Plough availability and read-only native
quote economics from a saved history. `--witness --input=... --output=...`
runs three full AI turns from that save with livestock enabled and no grants.
