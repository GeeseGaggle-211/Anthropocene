# 4 · Observation and relationship schema

[Interface](Common_Simulator_Decision_Interface.md) · [Agency](Economic_Agency_Matrix.md) · [Performance](Scalability_and_Performance.md)

## Proposed CDI 1.0 record algebra

Every payload is scoped by world run, branch, decision revision, projection, controller and registry. Routing fields stay outside tensor features. A schema registry is immutable for an episode. Use append-only u32 codes for type, concept, relation, action, field, quantity dimension, unit and reason in separate namespaces. Never reuse retired codes. A stable qualified name (e.g. `role.builder`) and definition accompany the code. Native enum ordinals require an explicit table. For example, `CraftGood.KilnPots` is a process output routed to Pots, not a second stack of pots. [`N/NeolithicProduction.cs:49-56`][src1], [`N/Workforce.cs:6-36`][src2] and [`N/IrrigationEconomy.cs:7-53`][src3] illustrate why more than one ontology is needed.

| Record | Required members | Interpretation |
|---|---|---|
| Manifest | major, minor, registry and projection hashes, public capability flags, allowed unit conversions, public calendar parameters | Required/optional bits per column and action. No secret profile, seed or generation digest in actor features |
| Frame | revision handle, viewer, decision ordinal, start days, scheduled days, days/year, previous start and actual duration if present, status, static version, delta base | Absolute physical time, optional started epoch and curve. Explicit first-frame bit. One owner slice at a time |
| Definition | namespace, code, canonical name, documentation, introduction/deprecation, type constraints, static scalars | Public rules, available catalogue definitions and dependency templates. Unknown future or secret discoveries must not affect dictionary length |
| Entity | scoped handle, type, concept, generation, lifecycle, first-known and as-of days, provenance | Instance distinct from its concept. Provenance = owned, visible, remembered, received or derived. A stale sighting cannot assert survival |
| Attribute block | type, field, primitive, unit, values, presence bitmap, quality, as-of override | Dense columns within a common type or sparse overrides by handle. Quality includes exact, interval, band and stale. Absent != zero |
| Edge | scoped handle, relation, source, target, optional purpose/site key, start, known expiry, as-of, attribute block | Directed multigraph. Fields carry quantity, rate, phase, priority, reliability or legal scope. N-ary events use an incidence node |
| Candidate | owner/subject, family, target tuple, required prefix, timing, public support and bounds, reason code, dependency references | Action address. Pure function of public records. Same ID across reordering. Inputs include a defined no-choice route |
| Transition | component and event IDs, interval, command origin, obligations, quantities by stage, reason, lifecycle deltas | Owner-safe previous effects only. Retain full resolution in a separate ledger |

Use i64 for counts/physical integral keys, f64 for continuous native quantities, bitsets for flags and u32 references within an individual bounded block. Reject overflow, nonfinite values, invalid enums, unknown required units, dangling edges, duplicates or invalid interval order. Never encode unavailable information as distinguishable private reasons or residual bytes. Zero-fill masked payload bytes and padding. Activity availability, field presence, permission and batch padding are different masks. Prefer omission of whole private rows. Missing details within an otherwise permitted row use a single absent symbol unless the viewer can distinguish why. Exact zero stock is present.

### Identity rules

* Private stable key = (campaign, native kind, birth key, generation). Existing unique entity IDs map through a persisted table. Allocate missing keys in canonical event order, never from list index, Unity object identity or thread order. Stable geography uses original map identity and tile coordinate. A site installation adds kind, operator where ownership matters and creation generation. Retaining a structure through departure preserves its physical key. Rebuilding after destruction increments its generation.
* Aggregate accounts use (owner, concept, compartment). Keep through zero stock while the account exists. Cohorts represent actual modeled groups and flows, not simulated named individuals. An ephemeral production opportunity uses (subject, recipe, site, stage). A candidate is distinct from a funded commitment. Use a full canonical tuple as collision check even when a digest is indexed.
* Owner handles are opaque, scoped pseudonyms assigned from public encounter history. Global NextId gaps, future player numbers, hash seeds and privileged ID maps never reach the model. Persist mappings in session snapshots, maintain continuity across legal reacquisition, rotate on observation rules that preclude recognition. Where two sightings cannot be linked legitimately, create a new public instance. Dense local indices exist only inside a frame. Handle equality joins rows. Magnitudes carry no semantic features.
* Track create, update, lose-sight, remember, expire, reacquire, transfer, split, merge, retire and destroy separately. Loss of sight freezes the source observation. Allow deterministic aging of that snapshot from public rules, e.g. projected remembered fishery capital ([`N/Agents.cs:261-285`][src4]), with original and projection dates retained. A hidden death cannot cause an early tombstone. Issue visible destruction only on evidence. On forget, erase public links and invalidate targetability according to N knowledge rules. Visible ancestry uses explicit events. Do not leak an invisible parent via a missing edge count. Branches retain all pre-fork keys, namespace new keys privately and maintain distinct state even for equal numeric handles.
* Canonical wire ordering is for hashing and joins. Use viewer-local stable keys for public tie rules and deduplication. Neither features nor stochastic draws rely on received ordering. Include a public sequence attribute only when order has meaning, e.g. canal segments along a route.

## Entity registry seed

These are proposed semantic codes, independent of game save ordinals. “Own” denotes an intended owner projection subject to the disclosure decisions below. Actual N sources and missing observables are mapped in the [audit](Current_System_Audit.md) and [family matrix](Economic_Agency_Matrix.md). Quantities never imply permission to inspect a rival's stores.

| Code, type | Examples of fields and units | Visibility, time and identity |
|---|---|---|
| 1 Society, 2 Settlement, 3 Cohort | Era, mastery, affiliation, village/mobile, residents, linked, away, prior person-years, deficit years, QoL and hazards/year | Own by society, camp and role of group. Foreign settlement presence via contact only. Distinguish zero residents and extinction |
| 4 Profession, 5 Activity, 6 Technology | Definition IDs, assigned people, worker-years available/spent, eligibility, mastery, practice amount and threshold | Public rules plus own role stock and discovery. Derive specialization from roles and matching tasks |
| 7 Tile, 8 Source, 9 Pool | Coordinate, terrain, relief, visible moisture and food band, surveyed material, grade band, accessible quantity, renewable rate/year, freshwater class | Visible or dated knowledge. Separate shared deposit from exits. Never expose raw deep budgets or dynamic unknown ecology |
| 10 Commodity, 11 Account, 12 Recipe | Food by type, goods, materials, inventory, committed, inbound, reserve, space and service units, output coefficient | Public definitions and own or disclosed contract quantities. Separate plant, animal and aquatic food. Product, intermediate and service use different dimensions |
| 13 Field, 14 Segment, 15 Facility, 16 Project | Intensity, soil fraction, water fraction, source, paid years, condition, commissioning, throughput, progress and remaining segment-equivalents, kiln, shelter, weir, civic and sanitation stock | Own site and operation, dated as of committed boundary. A project proposal can exist without installed capacity |
| 17 Herd, 18 Ground, 19 Claim | Species, estimated band or own animals, nutrition, owned stock, traction service, fishery operation and weir, pasture right, shared entitlement units | Permitted estimates, own actuals and visible claims only. Model fishing ground and underlying aquatic pool once each |
| 20 Contact, 21 Institution | Last tile and sighting date, known kin, focus, precedents, cooperation signals, complexity, stratification, coverage | Society memory vs current settlement institution. Hide internal score inputs. Explicit as-of on every dated statistic |
| 22 Party, 23 Survey, 24 Expedition | Spatial hunter cohort, supplies, return status, surveyed tile and dated band, analytical crew, source, travel, escrow and delivery | Own or visible party. A recurring policy does not imply a persistent away party. Separate permanent discovery from expiring survey detail |
| 25 Agreement, 26 Obligation, 27 Flow, 28 Opportunity | Barter, pasture term, transfer due, quoted quantity, held/refundable parts, cost, failure, site proposal | Known counterparties and own side of the journal. Expiry in actual days or explicit turn clock as defined by mechanic. No synthetic outstanding balance for already settled agreements |

Use units `people`, `animals`, `worker.year`, `person.year`, `day`, `year`, `hex`, `food.<kind>`, `material.<kind>`, `water.native`, `good.<kind>`, `service.<kind>.year`, `capacity.<kind>`, `segment`, `bool`, `ratio`, `percent`, `band.<scheme>` and dimensioned rates. Store engine-native units and versioned conversion constants including base interval and days/year. A stock, capacity, flow over Δ and annual rate get different field IDs. Band thresholds have their own scheme. Percent to fraction divides by 100 once. Never treat grade, utility, QoL, historical reference interval or the four forcing profiles as interchangeable physical quantities.

### Relationships that must travel with records

| Codes | Directed endpoints | Required semantics |
|---|---|---|
| 1 owns, 2 resides, 3 assigned, 4 eligible | Society → settlement, cohort → settlement, cohort → profession, profession → activity | Interval, counts or worker-year coefficient, matching productivity, duration and active gate |
| 5 requires, 6 consumes, 7 yields, 8 substitutes | Activity or recipe → prerequisite, account or commodity, output, alternative | Quantity per activity unit, role, timing, AND group and alternative-group ID, substitution rate, service vs debit. Distinguish stock now and delivered later |
| 9 at, 10 draws, 11 connected, 12 supplies | Entity → tile, access → shared pool, segment → next segment, segment → field | Extraction share, route ordinal, direction, capacity, loss and commissioning. A shared pool constrains several distinct access points |
| 13 operates, 14 claims, 15 contests | Settlement → facility, right → pool, opportunity → same budget | Operator tenure, home/common share, unit and incidence. Represent competition through known pools, never a list of hidden co-users |
| 16 knows, 17 neighbors, 18 kin, 19 inherited | Society → contact, tile → tile, society → society, successor → predecessor | Sighting source and age, legal traversal cost and path step, affinity, visible lineage event. No edges through secret geography |
| 20 party, 21 owes, 22 reserves, 23 settles | Agreement → participant, obligation → recipient, obligation → account, flow → obligation | Side, validity window, due phase, consent, original units, escrow, paid, waived, returned |
| 24 uses, 25 unlocks, 26 governs, 27 realizes, 28 targets | Expedition → crew/site, practice → technology, institution → settlement, flow → component/opportunity, activity → site instance | Work, distance and returns, progress, precedence and service, cause and time |

A recipe repeated at many camps uses a static template plus an instance binding to actual accounts, role budgets and output targets. The compiler resolves every AND input and selects only declared alternatives. Aggregate costs through common pool identities. Prohibit cycles of same-phase credit unless the native rule explicitly resolves them. Inverse adjacency is derived after projection. Never count reverse edges as duplicate resources.

```mermaid
flowchart LR
    S[Settlement] -->|assigns| B[Builders]
    B -->|eligible| A[Canal build]
    A -->|requires| T[Technology]
    A -->|consumes| M[Material account]
    K[Kiln build] -->|consumes| M
    A -->|yields at Close| C[Canal segment]
    C -->|draws| W[Water source]
    C -->|supplies later| F[Field]
    F -->|at| L[Tile]
```

### Example public slice

Illustrative JSON rendering of selected columns, with short handles. Type and relation codes follow the tables. Definition `501` is the irrigation activity, `301` Builder, `601` Irrigation, `901` a qualifying field in this fixture. `201` is its settlement concept. Attribute names render field IDs. The absent annual gain is not supplied by the planner.

```json
{
  "schema":[1,0], "frame":"u7", "viewer":"own", "ordinal":17,
  "start_days":73000, "scheduled_days":7300, "days_per_year":365,
  "entities":[["s",2,201],["b",4,301],["a",5,501],["i",6,601],["f",13,901]],
  "columns":[
    {"key":"b","field":"assigned","unit":"people","present":true,"value":3},
    {"key":"i","field":"mastered","unit":"bool","present":true,"value":true},
    {"key":"f","field":"soil","unit":"ratio","present":true,"value":0.0},
    {"key":"a","field":"annual_gain","unit":"food.plant/year","present":false}
  ],
  "edges":[["e1",4,"b","a"],["e2",5,"a","i"],["e3",28,"a","f"]],
  "candidates":[{"family":"canal.build","subject":"s","target":"f","route":"p7","support":"contingent"}]
}
```

Here `p7` refers to the separately transmitted public route table. Each real frame must include all referenced entries and typed endpoint checks.

## Permission firewall

**Invariance criterion.** For equal authorized histories and equal present disclosures, any changes outside that information set must leave the actor's decoded input, proposal support, masked bytes, handles up to consistent relabeling, ordering, event counts and policy distribution unchanged. Legitimate, observed consequences of hidden causes may differ in the next frame. Compare worlds *conditional on the same disclosures*. Test after tensorization too.

1. Start from an allowlist. Use owner state, visible tiles, own discovered sources, legal remembered static geography, known contacts and owner-safe events ([`N/Agents.cs:356-399`][src5]). Public means accessible to this actor, not globally broadcast. Add complete own balances, local progress, funded service and receipts only under reviewed visibility rules. Without approval mark unavailable. Public metadata may describe universal rules, never a secret world's inventory of possible discoveries.
2. Rebuild support from the projection. Enumerate all publicly eligible sites before economic scoring. Hidden depletion, a rival bid or unknown spacing may block resolution, never candidate admission. If the existing discovery or route builder needs omniscient facts, generate a known-path attempt with contingent success or omit that capability until the permission rule is agreed. No hidden top-k, rank, entity count, indirect graph degree, padded dimensions, invalid-reason oracle or dependent iteration order. Filter before aggregating. For example, canal dryness tests any season ([`N/IrrigationEconomy.cs:229-233`][src6]). A current tile view alone does not license that predicate. Keep it contingent until the owner has approved seasonal knowledge. Avoid sending timings, private digests and shared-batch metadata to the actor.
3. Quarantine PolicySeed, RecommendedEconomy, trace scores, policy options, latent attraction terms, candidate forecasts, information urgency, cached fission destinations and planner-derived prices by default. [`N/PlanningIndex.cs:203-229`][src7] populates civic options, fission and recommendations. [`N/CivicGovernance.cs:1731-1774`][src8] and [`N/Fission.cs:775-804`][src9], [`N/Fission.cs:924-968`][src10] warrant specific provenance checks. A daughter’s initial QoL can be a split estimate or a parent fallback ([`N/Fission.cs:1093-1095`][src11]). Mark it imputed and exclude it from factual exposure and direct actor welfare until her first actual resolution. A visible fact such as actual realized coverage is distinct from its hidden cause. Admit a forecast only as a versioned pure function of public inputs with equivalent reference code and disclosure approval. Keep heuristic scores out of the common comparison.
4. Training-only critic extension may expose true stocks, unseen ecology and other settlements' committed state at the same boundary under an explicit grant. No future outcomes, current unsealed rival actions, reveal seeds or teacher targets in a state critic. Separate schemas, buffers, normalization fits, encoders and memory. A critic may join the public frame in its own address space. Never serialize private rows to a public client. No critic-to-actor recurrent copy, privileged action ranking at deployment, shared batch statistics or gradients from a private input path into an actor feature cache.
5. Project receipts again. Other parties' staffing, exact bids, hidden source balance, secret identity of a blocker and private validation predicates collapse to permitted aggregate causes. Record exact internal reasons in the audit stream. A public failure can say “unfulfilled” with authorized delivered quantity. Project previous requests from that actor's own history, redact takeover settings derived from privileged plans. Revalidate previous handles against their historical frame.

## Two lossless adapters and evolution

For each public instance use type and concept embeddings, tagged unit-aware values, masks, time and public relations. Transformer adapters can encode incidence tokens with endpoint gathers or use relation-aware attention biases. No absolute array positions, public numeric handles or implicit neighbor order. Graph adapters group nodes by type and edges by relation, with edge attributes and shared gather maps for targets. Both consume identical candidate tables, including valid zero values and inactive alternatives. Explicit ordering within paths is permitted. For permutation P, require `V(Px)=V(x)` and `logits(Px)=P logits(x)` after mapping pointers and memory together. An invariant pool alone cannot recover target-specific decisions. Preserve relation incidence even when two nodes have equal features.

Native emits raw physical quantities and factual units. Adapter owns deterministic unit conversion and versioned transforms (e.g. signed log for heavy tails, presence-aware scaling). Fit exclusively on training split, separately per field, unit, role and permission stream. Store fit digest, counts and clip rates. Freeze through collection, replay and PPO updates. Unknown unlocked fields cause an explicit compatibility decision. Constant training features need alarms on change. Keep inverse mapping and raw values for diagnostics. Reward transforms are separate.

Minor additions must be optional, default absent and independent of previous action meaning. Changed units, visibility, support, lifecycle, timing, required dependencies or altered rounding require a new compatible negotiation or major version. Pin catalogue hash even on minor changes. Fail closed for unknown mandatory capabilities. Migrations produce a new labeled dataset with tests for presence, units and action semantics, never synthesize unobserved facts from zero. A delta identifies its base revision and applies atomically with deletes, incident links and permission changes. On a gap require a full resynchronization. Verify a reconstructed frame equals a fresh projection.

[src1]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/NeolithicProduction.cs#L49-L56
[src2]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Workforce.cs#L6-L36
[src3]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/IrrigationEconomy.cs#L7-L53
[src4]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Agents.cs#L261-L285
[src5]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Agents.cs#L356-L399
[src6]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/IrrigationEconomy.cs#L229-L233
[src7]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/PlanningIndex.cs#L203-L229
[src8]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/CivicGovernance.cs#L1731-L1774
[src9]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Fission.cs#L775-L804
[src10]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Fission.cs#L924-L968
[src11]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Fission.cs#L1093-L1095
