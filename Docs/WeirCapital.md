# River-connected lake weirs (#58)

Implementation: [PR #61](https://github.com/GeeseGaggle-211/Anthropocene/pull/61),
stacked on #60.

Approved scope: use existing lake fish stocks at river mouths. No new river-fish
stock, renewal equation or territorial entitlement is introduced. Existing fishery
capital raises accessibility/recovery; a weir adds a separately paid reduction in
tending labor at the same edible catch.

Authoritative state is a sparse tile-keyed, camp-owned `WeirSite` with capacity
and last-update day. Capacity is a bounded 0–1 improvement of one lake ground,
not an inventory item or a fish stock. River-mouth eligibility follows the
generated river endpoint touching a lake corner. Builders pay labor, Wood and
tool service to construct or replenish it. New construction serves the next turn.
Unmaintained capacity decays analytically; repairs restore paid capacity up to one.

The initial experimental calibration is five Builder-years and ten Wood per full
site, a 20-year capacity half-life, and at most double tending productivity at
full capacity. These are explicit game units, not historical construction-cost
claims. The horizon-average retained capacity sets the prepared fishing yield;
ordinary gear, finite stock, shared claims and actual receipt limits still apply.
Knowledge alone confers no production bonus. Useful resident fishing at eligible
lake grounds earns the practice; unlocks commit at Close and apply next turn.

The AI evaluates observed catch opportunities against paid construction, materials
and decaying labor savings over a 40-year horizon. Only the currently visible
ground operator can begin a new structure; an existing structure's owner can
repair it. This avoids simultaneous construction commitments to the same empty
site. Ownership of a structure does not confer additional fishing rights.

Planning uses the existing at-most-three selected grounds and bounded local river
geometry. Service queries are O(1); construction and validation scale with active
sites, not population, fish individuals, map area per camp or elapsed years.
Resolution remains one simultaneous physical-stock integration per active tile.
AI and players use the ordinary validated economy and Fisher controls; owner-only
observations expose installed capacity, and no RL reward changes.

Validation must compare equal catch and full construction/upkeep/tending/material
costs at productive and marginal sites; check ordinary improved capital, a neighbor
or visitor, finite-stock depletion/recovery, refusal of unconnected lakes,
practice/idle behavior, next-turn service, paid repair, saves, scalar/parallel
continuation, time subdivision and sparse-site scale. Native 80-founder runs must
measure organic discovery and use. The separate known immigration food-forecast
defect is documented in [the starvation diagnosis](KilnStarvationDiagnosis.md).

## Measured distinction and validation

The prior improved fishery uses the Fisher assignment for both harvest and
capital maintenance/construction. `FishingEconomyChecks.SelectionAndCapital`
measures two assigned worker-years recorded as two harvest years and two capital
years, even when the edible target saturates at one unit. Its overlay improves
accessibility and renewal. It does not provide the separately paid reduction in
tending labor tested here.

`WeirChecks` has 56 assertions. Its fixed-envelope witness holds the ordinary
improved ground, finite stock, 1,000-food target per 20 years and 300-food visitor
request constant. For this witness, ordinary tending productivity is fixed at
10 food per Fisher-year. Five ordinary Fishers and three weir Fishers each meet
the same target; the latter use the integrated capacity after decay. This is a
controlled labor/stock comparison, not a claim that every natural lake has that
productivity.

Over two such horizons, ordinary tending costs 200 Fisher-years. Weir tending
costs 120 Fisher-years, plus 7.5 Builder-years, 15 Wood and 1.5 Hand Tools for the
initial installation and the half-capacity replacement between periods. At the
fixture's actual extraction and Toolmaker rates, the wood extraction, toolmaking
and tool-stone extraction cost another 4.5 worker-years: **132 versus 200 total
worker-years**. Both endpoints retain exactly the same fish stock, both honor the
visitor's catch, and the weir retains half capacity at the end. Ordinary fishery
capital is common to the pair; the figure is not a whole-settlement labor total.
The witness uses no fishing gear, so it credits no net-making savings. The AI
comparison conservatively prices fully equipped ordinary tending and includes
tool replacement even when opening inventory can cover construction.

A site requiring only 0.1 ordinary Fisher per year cannot repay the complete
construction bundle over 40 years and is rejected. Tests also cover useful versus
idle practice, paid and unfunded construction, delayed service, repair, ownership,
analytical decay/service subdivision, saved discovery progress and installed
capital, and deterministic scalar versus reversed-worker continuation. The
ordinary AI test submits through Prepare and receives exactly its paid capacity.

The sparse dictionary service probe uses synthetic occupancies of 80, 1,000 and
10,000 sites at 20- and 2,000-year horizons, with 100,000 queries each and zero
query allocations. It measures lookup/service cost only; it does not construct
10,000 geographically valid installations or establish whole-game RL throughput.
The complete 77-suite regression and documentation checks pass. Unity compilation and interactive UI verification are unavailable here.
The [six native 80-founder runs](WeirCapitalPlaythroughs.md) pass their invariants
and exact save continuation. They show no adoption: no resident fishing uses an
eligible site in any saved history. Population and starvation remain identical
to kiln-only controls. They do not establish an organic tending-labor payoff.
