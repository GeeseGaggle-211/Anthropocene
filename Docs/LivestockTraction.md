# Live animal exchange and traction (#56)

## Authority, time and costs

Implemented on #55 (PR #63), with optional `Livestock` settings enabled by the
experimental opening profiles. Absent settings preserve prior behavior.
Observation schema 31 exposes owner policy and bilateral receipts. Owned `Herd` groups remain the only live-animal
stock. Optional camp policy authorizes purchases/sales and draft use. Pure local
handshakes reserve source animals across all simultaneous commitments and typed
Food consideration. At Open, payment enters escrow. At Close, after the seller's
ordinary forage, reproduction and slaughter accounting, remaining source animals
are delivered canonically and payment follows actual delivery. Short delivery
refunds the buyer. No arriving animal works, breeds or feeds twice in one turn;
it joins the buyer's next prepared horizon. Partial groups preserve proportional
fractional demographic remainders and nutrition history.

Traction is a provisioned bundle, not forecast credit against future grazing.
Eligible cattle at home, assigned care, Farmers and existing FarmTool service
bound draft animal-years. Stored Plant Food funds their full base feed plus a
25% work surcharge; opening local freshwater funds their water. The funded
portion is removed from ordinary herd grazing/water requests and credited once
to actual nutrition. Provisioning is an explicit canonical Open withdrawal,
preceding the unchanged single horizon resource integration. It is deliberately
conservative: future renewal cannot fund a guaranteed opening work bundle.
Unfunded animals retain the human-powered farming path and ordinary grazing.

Cattle are the initial eligible species. Half of each group is treated as
suitable adults; one draft pair supports four Farmers over the field-work year (0.5
animal-year per Farmer-year), with at least two eligible adults present. Covered
Plough field service receives a 2x maintenance and 2x crop-work multiplier,
blended across the actual eligible Farmers and bounded by plough service. The
same draft animal-time is unavailable for animal products and reproduction.
Seasonal pasture/travel further bounds time at home. These are explicit
engineering calibrations, not claims of historical measurement.

## Scaling, privacy and validation

Offers use existing remembered local trade contacts, bounded partner count and
indexed owned groups. Host consent reads only the seller's private state; the
buyer sees offered terms. Native purchasing targets cattle for an established
Plough village and compares a 40-year marginal field-work/animal-income benefit
with the purchase price, care labor and funded feed. It requires visible local
nonhuman forage and water for the retained herd. Sellers compare the policy
floor, carcass value and a calibrated retained-income/replacement value. Native
draft use compares additional field service with feed, animal products and
breeding forgone. Field value uses the larger of maintenance labor saved and
harvest-equivalent labor saved, without adding both for the same workers.
Automatic draft feed is capped at 10% of the reference horizon's human meals;
automatic purchases spend at most 10% of available post-commitment Food stores. These are bounded local
valuation heuristics; they do not guarantee future harvest or optimal play. No per-year or per-person loop is introduced: cost follows
active camps, groups, local water sites and bounded offers. RL observations and
controls include only owned policies, groups and bilateral receipts.

The [validation report](LivestockTractionPlaythroughs.md) covers simultaneous/partial/failed delivery, typed payment and
animal conservation, unchanged disabled behavior, save continuation, a pastoral
seller supplying a farmer, fixed crop output with complete upkeep costs, scarce
feed/water, competing uses, native 80-founder behavior and active-state cost.


New policies enter the following committed preparation, matching existing trade.
Manual policies can request any configured domestic species; automatic buying
currently targets cattle. The inspector exposes buy/sell consent, species,
quantity, price bounds, sale fraction and draft use. All source offers are
bounded by the opening source quantity; ordinary reproduction, mortality and
slaughter still occur before the actual delivery. A depleted source may therefore
partially deliver or fail, with proportional typed-food refund. Empty transferred
groups are removed. No pending handshake or escrow is saved across boundaries.

Provisioning gives accepted draft bundles priority over subsequent horizon
water claims. The quote receives a proportional share of actual opening water,
weighted by desired draft water against the owner's reference human drinking
need. It is not a guarantee about later demographic demand or neighbors'
allocations. No future recharge is pre-spent for draft service. The
withdrawal is recorded as `Draft provisioning` and the remaining herd claims
receive only their unfunded share. Food paid as fodder is a real removal from
Plant Food; the work surcharge is consumed, not credited as extra herd nutrition.

Care remains in the existing Herder assignment. Traction receipts' care time is
an attributable estimate at the base care rate; full upkeep comparisons must
include all assigned Herders and the non-working animals' ordinary grazing.
Draft output and reproduction are reduced by the same funded animal-time share.
There are no invented oxen, births, future forage or extra field workers.

Automatic policy can retain real Plant Food toward a worthwhile next-turn
fodder bundle or a beneficial consenting animal offer it cannot yet afford.
Current meals and typed production inputs precede this saving; accumulation
beyond opening stores is capped at 10% of reference horizon meals. Savings
reduce food available for population growth and create no food or animals.
The purchase target accounts for the 10% spending cap. Goals are recalculated
each Prepare and are transient; only the actual remaining food is saved.
Owner-only receipts show target and food held at economy Close, before later
migration or fission may use those stocks.
