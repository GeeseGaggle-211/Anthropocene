# Camp growth and visible relocation prospects

The requested decision is whether sharing the current catchment constrains future
food/herd support enough to justify moving toward visible alternatives. It is not
a requirement to disperse or to become a village. Village separation remains
unchanged.

Authoritative state remains camp location, workforce, livestock, fields, housing,
stocks and fog at turn boundaries. The optional `Subsistence.GrowthAwareCampMobility` setting enables
a pure planning observation and a receding two-step camp policy. Old saves retain
the previous policy unless enabled. The setting remains off in all opening
profiles pending balance work. No hypothetical food, animals or fields are
committed. Ordinary movement and economic resolution still determine outcomes.

Candidate paths use currently visible traversable tiles, at most two camp moves
away. Unknown footprint tiles contribute no guaranteed resources. A separate
expected estimate extrapolates the visible mean natural food, pasture and water
to the missing footprint, discounted by the surveyed fraction. It never invents
fields, infrastructure or carried provisions. The known fraction also supplies an
uncertainty penalty, and the immediate travel-food check uses surveyed resources.
This is a conservative planning prior, not a calibrated probability of births or
migration success. Sharing
estimates use visible camp positions, public pasture reservations and banded
foreign herd counts; they never inspect foreign population, stores, workforce or
hidden resources. Near-term food support, pasture/water headroom, affordable field
development, lost capital and travel all enter the comparison. Own cultivated
fields retain their owner's yield; visibly developed foreign fields supply no
assumed crop operation or free development. Livestock may use nonhuman forage
or edible plants, with the latter explicitly reducing human food support. Visible
fish reservations constrain advertised aquatic food. Land and aquatic harvest
have separate labor limits, with shared gatherer time counted once. Capacity above
today's needs has value; survival sufficiency alone no longer makes all pastures
equivalent. Sharing can still be optimal when its available resources suffice or
the visible alternatives do not repay the move.

The existing economic planning horizon provides the comparison time. Rebuilding
and lost housing are finite resource costs within that horizon. The existing
relocation inertia remains a decision margin per travel step; it is not amortized
away. Travel also charges for near-term food support lost on the first step.
The selected destination produces only its next legal step. All observations and
paths are recomputed next turn, so newly seen competition can change the plan.

Work is bounded by a radius-two candidate set and its radius-one footprints,
plus visible competing camps/herds. Tile calculations are cached per observation;
there is no world-wide camp scan, recursive economic planner or simulation over
historical years. Mature-world and RL cost is assessed with normal observation /
turn timings. The filtered DTO exposes the same prospects used by the heuristic.

Validation covers observation purity and hidden-state independence, profitable
sharing, crowded grazing, unknown terrain, legal multi-step movement, capital and
water constraints, plus matched native 80-founder playthroughs. Native outcomes
must distinguish a change in behavior from recovery of the earlier control's
population; the latter is not a calibration target. The completed
[native validation](CampGrowthMobilityValidation.md) records all three fresh
80-founder pairs and the mature-world continuation, including the remaining
clustering and lower population.
