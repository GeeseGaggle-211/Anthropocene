# 5 · Action and execution contract

[Interface](Common_Simulator_Decision_Interface.md) · [Family evidence and exact rules](Economic_Agency_Matrix.md) · [Worked cases](Validation_and_Implementation_Roadmap.md)

## Proposed decision vocabulary

Use a registry of typed components. Each definition specifies subject type, ordered argument roles and units, cardinality, enabling public predicate, dependency predecessors, exclusive slot, budget keys, legal lifetime, default, execution phase, compiler, failure policy and receipt schema. Definitions are append-only within a negotiated profile. A model can reuse one decoder per argument type conditioned on family and subject. The native interface accepts quantities and choices, never distributions.

`component = (id, subject, family, targets[], values[], rank?, fill?, effective, expiry?, dependencies[])`. A command addresses one owned subject or its known relationship. Target pointers bind a frame and typed tuple, including path and recipe when material. Rank 0 first, unique within a shared priority list. `fill` means divisible up to cap or an indivisible native lot. An optional minimum for planning applies only to private grants, never to reversal of a lawful partial settlement. Resolve repeated requests against residual deficits exactly once. Reject duplicate component keys and undeclared fields. Missing required slots are errors. Explicitly encode Keep, Clear, Off, Abstain or Delegate where legal. A disabled mechanic is absent, a forced singleton is deterministic, and zero effort is a real request. No implicit switch to an optimizing planner on an empty head.

Modes are **native parity**, **legacy manual**, and **explicit**. The first two preserve N semantics. All added authority below is proposed in explicit mode, behind reviewed flags. Bindings to changed gameplay start disabled. Preserve one ordinary camp slot (including Economy vs Move vs Dispatch) and existing concurrent policy slots. A structured Economy contains multiple compatible decisions. A camp acting outside Economy retains its previously legal settings or its explicitly delegated automation under native movement/abandonment rules. Persist only native settings with defined lifetimes. Per-turn explicit quantities expire after this transition, including on a pause. Carry real installed work and obligations forward. Unsupported combinations fail negotiation.

| Family | Requested parameters and public dependencies | Native binding and retained restrictions |
|---|---|---|
| Workforce and activity | Integer counts or a sampled simplex over eligible professions and free people. Per staffed role, split time among enabled activities, sites, intermediates and idle. Optional rank list within a pooled activity | Unique roles, resident and technology checks. Crew, idle, dispatch, seasonal travel, stewardship, management and craft cannot reuse time. Keep explicit Gatherer distinct from unassigned |
| Extraction and subsistence | Local source/material choice, extraction and food effort, resource caps, priorities ≥0, optional named alternatives. Typed food reserve goals, protected clothing commitment, no direct population setting | Visible local source access, known edible tiles and finite shared pools. Units by ingredient. Constrain clothing by actual recipe output and feedstock. Keep native need, safety and export commitments. Reserve goals can steer work only |
| Fields | Operate/expand fractions, focus none or visible eligible radius-one tile, site-specific farmer and equipment budgets | Keep cultivability, settlement, operator, tool and plough service, area, maintenance, retained capital, herd competition and native yields. Only legal bridge work during abandonment |
| Craft and storage | Recipe output caps, replacement targets, stock goals, method, production rank, generalist fallback opt-in. Pots, hand, farm, fishing, herding and specialist tools, cloth, animal fabric, housing inputs, fixed/portable shelter, kiln firing | Gates per recipe and productivity, paid fuel, tools, labor, input timing, depreciation and pool-wide storage. No direct practice unlock or stock write. Exports and intermediate debits occupy their own entries |
| Capital | Start/continue/pause, target site, construction amount, maintenance amount, explicit priority. Canal path and source, civic and sanitation work, kiln, weir, shelter and fishery work | Pay the [family-specific costs](Economic_Agency_Matrix.md). Conserve shared trunks, throughput, personnel, materials and service. Only supported divisibility. Commission at native phase. Maintenance may be independent of new work |
| Resident fishing | Set of known accessible grounds, work and investment split per ground, rest, tool allocation | Preserve valid incumbent, slot and claim rules, gear, netmaking and finite stocks. Rank any legal grounds up to N's three selected slots. No requirement to pick the planner's top three |
| Access and sharing | Fish and pasture home reservations 0–100 integer percent, overuse flags, manual/automatic | Preserve renewal, lawful and excess use, detection, grievances and host consent. No generic donation or power to edit rights balances |
| Herds | Species/herd pointer, care, optional integer target ≥0, breeding intensity [0,1], eligible dairy and draft allocations | Preserve herd labor ladder constraints where physical, post-breeding cull semantics, animal-time, forage, tool and care limits. Product, reproduction and traction share paid animal time |
| Seasonal pasture | Home, Automatic or Destination on a known route, away 0–80 integer percent, paid consent and finite nonnegative food price limit | Travel, expiration, negotiated allowance, home work, water and actual forage payment. A policy constrains the next quote, with current execution rechecks |
| Livestock | Configured species, buy/sell/traction/automatic flags, integer target 0–1,000,000, sale ceiling 0–100%, nonnegative price bounds | Live seller stock, minimum retention, escrow, partial delivery and refund. Quote from prior commitment. Purchased animals cannot supply work until next turn |
| Barter and valuation | Curve per named group, reserve floor, give/want, stock/make limits, price, acceptance, ranked known partners and refusal | [`N/Trade.cs:46-95`][src1] bands have increasing ends, nonincreasing nonnegative values or exponential V ≥0, N,K >0. Keep terms finite, one per curve. Lagged quote only. Retain population, contact, range, margins, storage, escrow, reciprocal and export rules. Player-zero participation needs separate approval |
| Civic and mobility policies | Auto/Communal/Centralized, Neutral/Open/Restricted with civic flag. Fission Neutral/Discourage/Encourage independent of site presence. Optional preferences for known sites, admission and sizes | Separate persistent orders, same-turn application. Community consent, thresholds, viability, maturity, transfer arithmetic, migration exclusion and collision rules remain. No setting of institutional state or forced migration |
| Spatial orders | NoOp, visible reachable Move, dispatch integer 1…min(free Gatherers, residents − minimum), reintegrate at source, Hunt, Fish, Prospect with permitted movement | Respect sight, spacing, terrain, supply, recall, adjacency and established groups. Newly dispatched groups wait. In parity label Hunt target advisory. Binding selection or abstaining from incidental hunt needs a rule switch. Do not expose an ineffective policy head as binding |
| Scouting and extraction trips | Legal route steps and Prospect, scout permission, Off/Automatic/Target with known tile × material and integer crew percent 0…configured limit | Separate spatial scouting from horizon extraction. Recheck legal path, capability, reserve, actual crew, travel and loss, local precedence and later cancellations. No cross-turn teleportation or repeated charges |

The matrix supplies exact source checks, disabled defaults and receipts for these rows. Explicit bindings distinguish currently writable settings from new project, ground, trade and site selectors. Restrict current single-project, single-species and ground slots in compatibility profiles. Introduce repeated slots only where the native allocator supports them or through separately tested changes. No fixed network-wide head count. If two components contend and the actor has no exposed tie-break, register the native rule or require a rank. Do not inherit an accidental order from a map.

## Seven records, two identities

| Stage | Captured evidence | Owner |
|---|---|---|
| Distribution | Policy, transform and normalizer versions, public masks, logits or density parameters, recurrent checkpoint and randomness key | Learner, protected training stream |
| Sample | Ordered conditional events, support IDs, underlying continuous values, stop tokens, attempt, old log probabilities | Learner |
| Canonical request | Typed arguments in native units, integer apportionment, causal dependencies, exact sampled order where strategic | Adapter verified by native |
| Validated | Same request with public eligibility, accepted components and rule versions, no hidden grants | Native public validator |
| Repaired or rejected | Adjustments at private compilation, reservation, joint adjudication and delivery, original and reduced quantities, delegated origin and reason | Native audit, safe projection afterward |
| Executed | Commands actually applied, effective settings, accepted work and real resource debits with timestamps | Resolver |
| Realized | Actual output, idle time, waste, transfers, service, deprivation, growth and persistent successor | Ledger and next observation |

The **sample key** identifies a stochastic path. The **request key** is a digest of the full canonical typed request bound to a root, including omitted-vs-zero meaning, effective phases and controller. Do not use `Order.ToString`, `EconomicIntent.Stamp` or rounded critic features as a request hash. The stamp excludes labor prices and trade curves ([`N/EconomicIntents.cs:9-36`][src2], [`N/EconomicIntents.cs:59-60`][src3]). For deduplication also check full canonical bytes. Same economic request may have many samples. Different requests may produce the same immediate output and different memory or obligations.

### Sampling and apportionment

Build a public dependency DAG, e.g. camp slot → economic control → professions → staffed activities → eligible site → effort or quantity → priority. Policy slots can remain independent. For unordered selection either sample an ordered sequence without replacement including STOP and keep that path, or use a distribution with exact set probability. Removing duplicates after sampling does not create a categorical likelihood. Empty support gets an explicit typed null if optional, otherwise a contract error. Disallow fallback that reopens forbidden actions.

For a budget of B people, sample nonnegative shares including residual free labor. Use deterministic binary64-to-integer apportionment. The adapter retains sampled latents and original shares. For lower-precision outputs, promote each to f64 and normalize once in canonical key order before transmission (e.g. float32 0.2 and 0.8 promoted separately miss unity by about 1.49e−8). Preserve exact wire bits in replay. Interpret each finite f64 as its exact dyadic rational, reject negative or all-zero vectors, require the sum within `1e-9` of one for simplex inputs, divide by that exact sum, then floor `B p_i`. Assign remaining seats in descending exact fractional remainder, ties by semantic profession code, then viewer-safe target key. Use a wide-integer reference implementation for fixtures. A faster path must match it even near ties. Example B=7, shares (0.5,0.25,0.25) in ascending role code give (3,2,2). For B=2 they give (1,1,0). Apply known lower bounds before apportioning residual seats. Saturate known upper bounds and recompute with remaining weights until feasible, leftover goes to designated free capacity. Reject unsatisfiable minima. Recompute and verify counts in native validation. If a budget changes during resolution log adjustment, never reconstruct the actor sample from new counts.

Free Gatherers remain eligible for automatic food gathering. Explicit idle is a separate nonproductive time reservation. Subtract it at every native consumer including passive harvest and any unassigned fallback. Reject that feature in profiles without an end-to-end idle binding.

Use worker-years for continuous activity allocations after integer staffing. Choose either disjoint fractions summing to one including idle **or** one bounded pool consumed in rank order by eligible capped work (example 4). Never allocate both encodings to the same budget. Omitted explicit outputs have zero cap including intermediates unless named through a recipe dependency. Construct the full transitive bill, debit each intermediate once, charge its production, respect native access and production phases. Reject circular unpaid credits. Explicit recipe dependencies authorize necessary inputs up to the parent's cap. Independent export or stock-building demand must have its own authorization.

### Proposed compiler invariant

Allocate each pool once. Reserve already binding obligations at their native phase. In private previews follow actor ranks within each stage. For linear activities on residual stock `b_j` with positive input rates `c_ji`, grant at most `min(request_i, min_j b_j/c_ji)`. Round indivisible lots down. Charge actual quantities times coefficients. Use native nonlinear, coupled, shared-pool and mortality kernels where applicable. For simultaneous external conflicts the existing joint rule wins over local priority. A production forecast may provisionally depend on later delivery. Reconcile shortfalls when source, escrow and actual work are known. Release unused reservations once and only redirect them along explicit permitted alternatives still open in that pass. Never rewind earlier passes or use newborn labor.

At preparation create the same production, capital, equipment, expedition and fishing structures expected downstream, without DemandControl selecting strategy. Example canal candidate generation bypasses `FertileGate`, economic gap and score filters **only after approval**. Check physical route and operator, compute remaining segments, charge labor, Housing Materials and tools, then revalidate `TurnNeeds`, cap production and apply `IrrigationEconomy.Produce`. Maintain the current aggregate funding rule. Preserve source priority, physical completion and subsequent service. See [`N/TurnPlanning.cs:571-588`][src4] and [`N/IrrigationEconomy.cs:521-584`][src5]. Missing stock is usually a partial grant, not a reason to hide a project.

### Receipt example

Simplified readable rendering for the third ranked cap in validation case 4. The command uses the existing single route slot. Earlier components in the same joint request spent five of ten Builder-years. Fractions below are displayed in decimal.

```json
{
  "frame":"case4","component":"c3","origin":"explicit","attempt":0,
  "family":"canal.build","target":"f","rank":2,"unit":"segment",
  "requested":1,"validated":1,"authorized":0.6666666666666666,
  "prepared":0.6666666666666666,"executed":0.6666666666666666,
  "status":"Partial","adjustments":[{"phase":"allocate","reason":"labor.builder"}],
  "debits":[["builder","worker.year",5],["housing_material","good.housing_material",7.333333333333333],
            ["hand_tool","good.hand_tool",0.6666666666666666]],
  "result":{"progress":0.6666666666666666,"commissioning_years":6.666666666666667,
            "water_delivered":0,"active":false},
  "outstanding":[["construction_remaining","segment",0.3333333333333333]]
}
```

Per-stage quantities use the same dimension or include a conversion record. Distinguish deferred intent from actual debt. Unbuilt work is a remaining opportunity unless a contract binds it. Track unpaid need and supply separately. Log accepted zero, no eligible work, idle, explicitly paused, replaced, capacity, missing input, delivery failure, contention, consent, lost eligibility, expired right and hidden aggregate denial. Link each consuming command to debit and credit event IDs without duplicating shared expenses. Carry positive, negative and zero examples. Store the public receipt that the policy actually receives alongside the private resolution.

## Likelihood and retries

For active sampled events `e` in order (including any public retry), define

```text
log πθ(τ|h,o) = Σ_e log pθ(x_e | h,o,public_prefix_e,support_e)
r = exp(log πθ(τ|h,o) − log πold(τ|h_old,o))
objective = E[min(r A, clip(r, 1−ε, 1+ε) A)]
```

This is a trajectory within one decision, with one external advantage for the composite controller action. Freeze supports, behavior evidence and action transform. Recompute current-policy history from the same raw prefix. A per-camp ratio is a different objective when multiple settlements share a joint controller. Declare the decision unit. Do not mix a joint numerator with a per-head denominator. Other players' stochastic decisions belong to their own records. Keep the on-policy data population separate from search-selected samples.

* Categorical logits normalize over the recorded mask. Deterministic inactive or singleton heads contribute zero. A head sampled before physical failure still counts. If a zero-seat role was skipped during generation, skip it identically at rescore. Record any sampled STOP. Entropy uses the same conditional support.
* For continuous values either score the recorded base Gaussian or the transformed density with its log absolute Jacobian subtracted. For a K-way logistic-normal simplex use K−1 Gaussian coordinates and one fixed semantic reference, then softmax with reference logit zero. In simplex coordinates subtract `Σ log p_i`. A bounded sigmoid transform subtracts `log((hi−lo)s(1−s))`. Store preimages for numerical stability. Exact boundary points require explicit atoms, e.g. Off. Use the same measure in old and new scores. If a many-to-one clip, quantization or rejection is part of the map, retain the latent path or integrate all preimages. Never evaluate an ordinary continuous density on rounded counts.
* Default explicit mode performs one sample. Optional bounded retry uses a fixed public protocol, e.g. one resample of only rejected labor components given the frozen nonlabor prefix and public reason. Recompute all affected descendants. Record both attempts and any newly sampled events exactly once, including initial rejected draws. Deterministic validation adds no probability. A randomized retry decision requires its own term. Never retry based on private outcomes. Independent rejection sampling until acceptance without traces requires a parameter-dependent normalizer.
* On exhausted retries apply the predeclared legal safe controller (e.g. persistent settings with no new projects), log its origin, score only actor-sampled events and keep the resulting transition. A predetermined native takeover before any sample has no actor likelihood. Transport or schema faults abort, never masquerade as rejection rewards. No silent resampling from a more favorable world. The R5 attempt-level estimator in the [audit](Current_System_Audit.md) is a separate legacy protocol. Do not apply its clipping and composite clipping together.
* For example a first public rejection with sampled probability 0.20 and a retry of conditional probability 0.30 has path mass 0.06. New probabilities 0.25 and 0.24 give ratio 1. Comparing only final attempts gives 0.8 incorrectly for the composite objective. Synthetic check, independent of whether current N can reach that rejection.
* Designate the factual proposal by a precommitted independent key before generating candidates. Other draws are analysis only. Best-of-K or rejection by a learned score changes the behavior law. Never let a privileged critic choose the factual action. Keep such interventions outside PPO. Vary K, critic values and chunk order while verifying the designated trace is identical.
* Counterfactual evaluation accepts deterministic requested actions without pretending a policy sampled them. A critic can condition on public state plus canonical request before resolution. Post-grant information belongs to targets or explicitly post-decision critics. Compare continuation-adjusted outcomes even when two trials' rounded requests coincide if previous requested actions can change memory.

[src1]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Trade.cs#L46-L95
[src2]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/EconomicIntents.cs#L9-L36
[src3]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/EconomicIntents.cs#L59-L60
[src4]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/TurnPlanning.cs#L571-L588
[src5]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/IrrigationEconomy.cs#L521-L584
