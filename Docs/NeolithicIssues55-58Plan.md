# Issues 55–58: implementation sequence

The agreed push order is **#57 → #58 → #55 → #56**, stacked on PR #54.
Each mechanic includes ordinary AI use, conservation and persistence checks, then
matched native 80-founder playthroughs. A synthetic paid-work witness establishes
the mechanism; native histories establish adoption and show broader effects.

## 1. Kiln capital — #57

Implemented in [PR #60](https://github.com/GeeseGaggle-211/Anthropocene/pull/60).
Builders manufacture fixed capital, useful Potter work unlocks Kiln Firing, and
Potters pay fuel/material/tool costs to operate finite capacity. Ordinary firing
remains available. See [contract](KilnCapital.md) and
[native evidence](KilnCapitalPlaythroughs.md).

## 2. Weir evaluation — #58

Source audit establishes a distinct potential choice. `FishingEconomy.BuildAccess`
caps annual catch per Fisher; `PreparePlan` uses the same assignment for harvest
and capital work. `AllocateCapital` first maintains existing capital, then builds
with remaining work. `FishingEconomyChecks.SelectionAndCapital` explicitly
verifies that two assigned Fisher-years count as two harvest years and two
capital years even when catch saturates at one food unit. Existing capital raises
accessibility/recovery but does not charge separate construction materials or
provide a separately costed tending-labor reduction.

There is a resource-scope decision before implementation: resident fishing routes
are Lake and Shallows, while terrestrial river edges have no separate aquatic
stock. The recommendation is a first implementation at river-connected lake
sites, drawing from the existing lake stock. The alternative adds river-fish
stocks and ecology and therefore requires a wider resource-model change. The user approved the river-connected lake scope on 29 November 2026.
Implemented in [PR #61](https://github.com/GeeseGaggle-211/Anthropocene/pull/61).
All 77 headless suites pass, including 56 focused weir assertions. Six paired
80-founder runs pass but show no adoption because no eligible sites receive
resident fishing; see [the contract](WeirCapital.md) and
[native evidence and limitation](WeirCapitalPlaythroughs.md).

The accepted validation compares ordinary improved fishing with a
practice-unlocked fixed weir at equal edible catch. Charge construction,
materials, upkeep, tending and replacement; share the original finite stock
and territorial home/common budgets with a neighbor. New capital operates only
after the authoritative construction boundary. Run productive and marginal-site
witnesses, depletion/recovery, subdivision, owner-filtered knowledge, save and
parallel replay checks before native AI adoption measurements.

## 3. Seasonal herding and access — #55

Implemented in [PR #63](https://github.com/GeeseGaggle-211/Anthropocene/pull/63),
on starvation fix [PR #62](https://github.com/GeeseGaggle-211/Anthropocene/pull/62).
See [the contract](SeasonalPasture.md) and [paired evidence](SeasonalPasturePlaythroughs.md).

Represent recurring seasonal use as one sparse camp-owned pasture plan, with
herds, destination, assigned Herder labor and an agreement reference. Keep the
settled village and home Farmer/craft assignments in place. Charge annualized
outward/return travel analytically; the remaining Herder time supports husbandry.
Do not create authoritative per-year or per-animal journeys inside a long turn.
Forage and water claims use the actual pasture site, including the absent crew's
needs, and all production shares the existing finite tile integration.

Add paid access first through the existing trade/claims path. Store counterparties,
start/end days, forage allowance and consideration; show offer, acceptance,
refusal and expiry. Reserve consideration once, settle against realized access,
and handle rationing/failed delivery consistently. Rights must debit the host's
existing reservation rather than create another resource pool. Ordinary visitors,
home users and contracted visitors contend for the same stock; existing breach
observation rules remain authoritative.

AI selection compares known reachable home/open/contract pasture after travel,
herder opportunity cost and payment. Hosts evaluate their own subsistence pressure
and civic disposition without revealing hidden state to visitors. Test matched
home/open/negotiated cases, refusal, expiry partway through a long horizon,
simultaneous contracts, withheld payment, scarce water/forage, saved continuation
and elapsed-time subdivision. Report home labor forgone, food, herd outcomes,
physical forage removal and transfers.

## 4. Animals and traction — #56 (implemented)

Live-animal exchange reserves owned herd quantities canonically across offers.
It escrows typed Food at Open and settles ownership and payment at Close, with
partial delivery and refunds. Incoming animals become available in the buyer's
next work plan. Existing reproduction, mortality and slaughter run before
delivery; splitting conserves species, ownership, animals and fractional
demographic remainders.

Cattle are eligible for draft work; goats remain ineligible. Traction requires
Plough knowledge, suitable cattle, care, equipment service and eligible field
labor, with the same animal time withheld from products and breeding. The [implemented contract](LivestockTraction.md)
funds the work bundle from stored Plant Food and opening local freshwater, then
subtracts that paid share from ordinary herd claims. This refines the proposed
claim placement: provisioning makes service depend on actual available resources
before field claims lock, while retaining one horizon integration. Shortages
reduce or cancel the funded bundle. Preserve the human-powered
Plough path when traction is absent or uneconomic.

The AI handles both sides: sellers value replacement and foregone herd income;
buyers compare useful field work and animal income with price and recurring
care/feed. It saves real post-meal Plant Food for beneficial future fodder or
animal purchases. The [validation report](LivestockTractionPlaythroughs.md)
covers delivery and next-turn use, simultaneous/partial/failed commitments,
fixed crop output with upkeep, scarce feed/water, conservation, save replay
and native 80-founder comparisons.

## Scaling and review gates

Pasture work should scale with active plans, bounded reachable candidates and
current claims; trade with indexed contacts and current commitments; traction
with managed herd groups and active fields. None should scan the full map per
camp or scale with population, individual animals or elapsed-year count. Add
owner-filtered observations and ordinary validated controls for player/AI/RL
parity, with no privileged AI resources or new rewards. Measure current and
mature active-state probes, allocations and deterministic scalar/parallel
continuation. Exact state fields and pass placement must be finalized against
the preceding implementation before coding each foundational mechanic.
