# 8 · Validation and implementation roadmap

[Decision register](README.md) · [Audit](Current_System_Audit.md) · [Agency](Economic_Agency_Matrix.md) · [Execution](Action_and_Execution_Contract.md)

These are proposed acceptance conditions. Historical results in the audit give regression targets. No new simulator run, learner training, cloud experiment or implementation is part of this PR.

## Test strategy

Build a paired runner with immutable fixtures, canonical joint action journals, versioned public and private expected records and independently computed balances. Pair feature-off, old-save and current profiles. Each change must supply the smallest failing witness plus a live generated-world continuation. A synthetic probe can establish a rule, while adoption and welfare need representative opportunities. Retain negative results.

| Gate | Required checks | Pass condition |
|---|---|---|
| G1 Native parity | Run untouched N and instrumented native controllers on identical openings, mature campaigns and branches. Compare orders including AI flags, drafts vs uncached, every committed fingerprint, funding, consumption, settlement and terminal status | Zero differences in authoritative state and gameplay receipts on pinned build. No instrumentation-induced change even with observation disabled |
| G2 Schema | C# → JSON → Python → binary → C# for all types, unknown minor fields, retired enum, wrong units, absent vs zero, malformed lengths, duplicate or stale handles, invalid edges, delta loss and resync | Exact canonical semantic round trip including ordered route, version, f64 bits after defined normalization and masks. Unsupported mandatory changes reject before world mutation |
| G3 Isolation | Perturb unrevealed tiles, deep minerals, rival stocks/orders, foreign workers, private social inputs, exact within-band productivity, hidden deaths, seeds and critic grants under equal disclosures. Inspect public bytes, order, masks, shapes, reasons, memory, logits, keyed proposal and errors | Identical actor results modulo scoped relabeling. Positive control reveals a permitted changed fact. Critic can change only in granted fields. Repeated speculative validation cannot signal hidden feasibility |
| G4 Permutations | Randomly permute rows, group order, candidate pages, memory tables and unrelated world packing, remap every pointer. Include equal features with distinct neighbors and tied allocations | Canonical requests and physical results identical. Invariant scalar values and equivariant distributions after inverse permutation. Proposed numerical adapter tolerance 1e−6 absolute plus 1e−5 relative in f32, exact supported deterministic sampling replay |
| G5 Sampling | Enumerate tiny distributions and a retry tree, check total mass one, Jacobians, exact skipped heads, no seats, singleton, STOP, ties, precision, fallback, evaluation under identical weights and reconstructed history | Unchanged-policy log ratio zero within 1e−6 on reference fixtures. All conditional terms accounted once. No use of executed choices as labels for behavior likelihood. Compare analytical and enumerated gradients including failure |
| G6 Economic agency | For every proposed component compare zero, fully feasible positive, temporarily binding and illegal variants on the same root. Change only quantity, priority or target. Trace requested, grant, prepared cap, payment, execution, effect and future service | Every claimed direct lever changes the specified setting or work in a funded witness. No unexplained substitutions. Each binding constraint has a negative control. Zero immediate payoff is allowed. Heuristic suppression never removes a legal explicit option |
| G7 Conservation | Reconcile labor by cohort, role, activity and travel, animal headcounts/time, food types, materials, products, tools, waste, storage, water, natural renewal and obligations at every phase. Include death, transfer remainder, split, partial failure and simultaneous claims | Exact discrete counts and one debit per event. Continuous residual within the native kernel's tolerance, report both absolute and scaled error. Require an explicit rounding account for quantized stocks. Zero unaccounted creation, double spending or lost refund |
| G8 Clocks and lifecycle | Fixed, early and historical smooth curves, stale stamp, mixed horizons, zero residents with live hunters, migration intent rejection, return, extinction, capability gain/loss, daughter initialization, consent and institutional reversal | No extra recurrent update on retries, queries or dormancy. Elapsed intervals cover the observed span exactly within native tolerance. No wrong-owner state, synthetic child reward, expired right or premature service. Do not require identical outcomes across different decision cadences |
| G9 Replay | Live vs cold vs hot next transition and multistep histories, no-intervention pair, restore equal-depth cousins, A/B/A, release parent first, failed partial write, changing proposal order, actor → native → actor, new camp IDs and random streams | Equal same-build digests and receipts at every common prefix. Parent unchanged. Independent contexts and sibling histories, no lost or duplicated receipt. Every divergence attributable to explicit intervention, continuation or documented loss of random pairing |
| G10 Scale | [Benchmark matrix and gates](Scalability_and_Performance.md) across cadence, workers, contacts, growth, technology and forks. Include cold, tail, failure and backpressure | Correctness before speed. Meet stated time, memory and coverage targets or keep optimized paths disabled and scale claim on HOLD |
| G11 Research readiness | Check curricula, scenario frequencies, splits, teacher and native controls, paired effective sample sizes, episode censoring, action ranking, likelihood and value calibration by horizon, regime and opportunity | No missing family, accidental train/test kin overlap, privileged leak, bypass lineage or unverified manifest. Retain historical gates by version pending preregistration. Missing evidence is HOLD |

For G7 evaluate `open + production + inbound + refunds + regeneration = close + consumption + outbound + new holds + losses` **per account**, with escrow modeled as another account. Refunds return prior held quantities, never count escrow again as delivered stock. Balance transformed recipes by their typed coefficients. `opening linked people + births − deaths + inward − outward = closing linked people` with daughter transfers appearing once in each jurisdiction and canceling in joint totals. Budget assigned worker-years against native eligible time, not linked population multiplied indiscriminately by turn length. An unused worker-year is not production. Compare demand, direct consumption, stored balance and diagnostic summaries without adding the same flow twice.

### Existing test anchors

* Start with [`N/Tools/Headless/AgentContractChecks.cs:216-244`][src1], [`N/Tools/Headless/EconomicAutomationChecks.cs:172-219`][src2], [`N/Tools/Headless/DemandControlChecks.cs:246-267`][src3], [`N/Tools/Headless/DemandControlChecks.cs:400-428`][src4] and the family fixtures in the [matrix](Economic_Agency_Matrix.md). Preserve the normative [pass boundaries](../TurnResolutionPasses.md). Re-run focused native suites and the applicable wider replay and save checks before merging each behavioral change.
* Extend [`N/Tools/Headless/ExpeditionChecks.cs:475-512`][src5], [`N/Tools/Headless/ExpeditionChecks.cs:1950-2004`][src6], [`N/Tools/Headless/ExpeditionChecks.cs:3578-3620`][src7], [`N/Tools/Headless/ExpeditionChecks.cs:4597-4650`][src8], [`N/Tools/Headless/ExpeditionChecks.cs:8110-8150`][src9], [`N/Tools/Headless/ExpeditionChecks.cs:8653-8690`][src10] for privacy, physical-year expiry, worker order, hidden twins, simultaneous drinking and bad saves. Add positive unlock and loss-of-target tests. Compare full public support to validation-only support for every owner.
* Rebuild the R/L parity fixtures identified in the [compatibility tables](Current_System_Audit.md) on N. CI must verify actual assembly and schema handshake, invalid actions, history alignment, model replay and deterministic branch restore. Mock bridge tests alone cannot pass a native integration gate.

## Eight executable specifications

The cases below are conditional worked expectations, not measured outcomes. Switches, controlled stocks, unit multipliers, interventions and clean competing budgets are explicit fixture assumptions. For each case record the same complete decision envelope even where abbreviated below. A sampled factual action has behavior evidence. A forced comparison is identified as an intervention and carries no fabricated log probability.

```text
(run, branch, parent, revision, player, controlled IDs, start, duration, projection)
→ public observation + support + memory_before + policy/transform versions
→ attempts + latents + conditional logp + canonical request + controller origin
→ validation + adjustments + execution + linked flows + owner receipt
→ successor observation + lifecycle + reward vector + terminal/truncation + memory_after
```

Keep training-only grants, joint digest and full ledger behind separate permissions. Where an example uses a sequence, repeat this envelope at each decision and join the delayed economic events by commitment ID.


### 1. Proactive irrigation over 600 elapsed years

**Fixture and observation.** The proposed owner view for village V includes Agriculture, Construction and Irrigation, one eligible visible river intake R, one unobstructed downhill hop to an unserved non-river field F under V's control, intensity 0.4, seasonal moisture 0.30 throughout, and enough Farmers for full operation. Use fixed 20-year intervals, one Builder available, 12 unencumbered Housing Materials, a Hand Tool, unit productivity multipliers and a zero development gap. The profile explicitly enables irrigation. The ordinary automated control should issue no new canal request ([`N/Tools/Headless/AgriculturalTechnologyChecks.cs:205-216`][src11]).

**Action and validation.** In the proposed strategic mode, sample build, choose R → F and request one segment at rank 0. An abbreviated request is shown below. The local labels stand for typed references resolved in the frozen view.

```json
{"camp":"V","work":"CanalConstruction","source":"R","path":["F"],"target":"F",
 "quantity":1,"unit":"segment","rank":0}
```

Check route, knowledge, operator, site, remaining construction and all resource ledgers. At year 20 receive one completed segment, 10 Builder-years spent, 12 materials consumed, one tool consumed, 20 years funded, zero retrospective service. Require an explicit zero construction request in the comparison arm. Keep both arms' starting resources identical. Unused resources remain available under each arm's specified continuation.

**Execution and subsequent observations.** Fund upkeep each operating turn with five Builder-years, two materials and 20 Hand Tool output equivalents per 20 segment-years. Assume those inputs are actually replenished, with associated costs, and the village retains its rights. At full service each 20 years requires $1000 × (0.50-0.30)/0.50 × 20 = 8000$ delivered water units on area one. At retention 0.8 expect 10,000 withdrawn, 2,000 lost if residual source water and throughput suffice. Record the source balance once. These are conditional accounting checks for fixed forcing. In a live paired rollout use actual receipts even if either arm cannot sustain this schedule.

The soil rule for this qualifying field is

$$
a_{t+1}=\min(1,a_t+d_t I_t O_t\min(1,q_t/0.4)/500).
$$

Here $d_t$ is elapsed years, $I_t$ delivered fraction, $O_t$ operating fraction and $q_t$ opening intensity. Under those controlled assumptions the endpoint trajectory is

| Years since request | 0 | 20 | 40 | 120 | 320 | 520 | 600 |
|---|---|---|---|---|---|---|---|
| Soil | 0 | 0 | 0.04 | 0.20 | 0.60 | 1 | 1 |

Use capped mean soil during integration and retain endpoint soil. The first wet interval's mean is 0.02. Saturation takes 500 full-service years. Lake water or a river target produces no additional soil increment. The capacity term reaches 1.5 times watered biomass at full area. Measure harvest and population separately. See [`N/IrrigationEconomy.cs:585-593`][src12], [`N/IrrigationEconomy.cs:656-705`][src13], [`N/LazyEcology.cs:71-89`][src14] and [`N/Docs/AgriculturalTechnology.md:128-144`][src15].

**Training record.** Pair by root, intervention, continuation version and random stream. Store the actual sampled choices and their conditional log probabilities, request, grants, receipts, labor opportunity costs, physical durations, soil/water path, harvest, consumption, mortality and descendant outcomes. Treat 600 years as a reporting horizon, with survival, service and realized welfare separately reported. Under smooth cadence stop at the specified boundary rule, record overshoot and use actual durations. Never interpolate another physical state.

### 2. An interrupted project

**Observe and request.** Start the same one-hop project with five-year decisions, one Builder, ample tools, no free extraction and 5.25 available materials. Explicitly allow partial work. Assume the same trained village, rights and multipliers as in example 1. A request for one segment is structurally valid. Full work costs 10.5 materials and 6.25 nominal Builder-years. The feasible grant is 0.5. Debit 5.25 materials, 3.125 Builder-years and 0.5 Hand Tool. At year 5 observe fraction 0.5 and 2.5 commissioning years. No field receives service.

**Interrupt and resume.** At year 5 the owner sees an empty material stock. Reassign five Builders with 25 worker-years in total, enough to manufacture 5.25 materials in 21 Builder-years and complete the last half-segment in 3.125. Request the remaining 0.5 against expected Wood from a separately staffed expedition. In the scarcity witness local users exhaust the source before distant claims. The expedition delivers zero and no substitute is authorized. Cap actual output at zero. Report the failed input separately, unused assembly time and zero assembly debits. Preserve any costs already incurred acquiring inputs. If a controller instead explicitly pauses, the zero work must carry a different cause. At year 10, suppose the owner now has access to 5.25 Wood at a different known source with paid extraction before manufacture. Revalidate the same project, manufacture the intermediate, then grant the remaining 0.5. Year 15 closes with one segment, five prepaid years and no retroactive water. A changed operator or blocked route would require fresh eligibility, never automatic completion.

**Test continuity after commissioning too.** Spend the five funded years during years 15–20 and omit upkeep. The path is dry in years 20–25 even if maintenance is paid during that interval. Five paid segment-years then cost 1.25 nominal Builder-years, 0.5 materials and five Hand Tool equivalents, restoring service for years 25–30. Previously developed soil persists. See [`N/IrrigationEconomy.cs:516-583`][src16], [`N/IrrigationEconomy.cs:710-739`][src17] and [`N/Tools/Headless/AgriculturalTechnologyChecks.cs:160-190`][src18].

**Training record.** Keep one row per accepted world transition with the project reference, previous executed fraction, sampled continuation or pause, old conditional log probability, requested and prepared quantities, actual investment, blocking reason, remaining work and funded years. Tag the scarcity branch and retain a paired uninterrupted control. A failed delivery must never relabel the sample as a policy choice to pause.

### 3. Egalitarian and stratified paths

1. **Observe.** Fork one village with civic governance and cooperation enabled, CivicOrganization established, 500 residents, complexity 0.60, stratification 0, positive civic capital, known contact history and a ten-year horizon. Give both arms the same owned service and worker records. Withhold policy scores, rival data and environmental targets.
2. **Request and validate.** Sample Communal on the factual arm and intervene with Centralized on the paired arm. Hold Neutral admission and fission and the same paid plan in both, including 20 Stewards. Validate ownership, capabilities, unique orders and available workers. A third arm requesting an explicit stratification of +1 must fail at decoding.
3. **Execute.** Remove 20 residents from other work. Civic coverage can reach only the smaller of the staff and capital fractions. Debit actual Builder and maintenance inputs. Close records delivery and eligible prior social outcomes, accrues practice and updates coordinates. For a checkable numerical subcase, condition on a **computed** environmental stratification of zero at Close. The targets then equal ±0.45. With profile strength 0.20 and rate 0.020, the inner-region slope is `a = 0.11/0.15 − 1`. From zero, after 10 years expect `P = ±0.45 × expm1(0.02 × a × 10) / a ≈ ±0.0876421`. A separate zero-feedback fixture yields ±0.0815712. Never force either target in the world.
4. **Receive and continue.** Return applied focus, actual workers, capital maintenance paid, realized coverage, hazards and own coordinate change. This first shift leaves the long-run institutional outcome open. Continue with evolving local drivers. Compare sustained and reversed policy, full and short payments, concentrated and dispersed trade. In a control with a partial exchange, expect no cooperative partner reinforcement from it. A successful migration or split requires both ends to survive and reach nutrition ≥0.9 in the following turn plus positive mover and aggregate gains to count.
5. **Record and test.** Store factual focus sample, support, behavior log probability, pre-step memory reference, requested and executed labor, elapsed days and outcome vector. Store the alternative under the same root as an intervention with independent continuations. Compare person-years, welfare, service mortality, public works, partner concentration and maintenance burden at matched elapsed horizons. Report uncertainty and censoring. Historical peak comparisons were confounded by available land and calendar cadence and do not pick a winner.

Evidence includes [`N/CivicGovernance.cs:895-914`][src19], [`N/CivicGovernance.cs:944-989`][src20], [`N/CivicGovernance.cs:1354-1389`][src21], [`N/CivicCooperation.cs:93-139`][src22], [`N/Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json:563-580`][src23], [`N/Docs/CivicGovernanceSweepReport.md:143-150`][src24] and the subsequent PR #51 trajectory audit [`N/Docs/CivicIrrigationTrajectoryAudit.md:3-20`][src25].

### 4. Competing kiln, shelter and canal construction

**Observation and action.** A ten-year village turn has one trained Builder, 12 free Housing Materials, four Hand Tools and no other input route. Assume unit productivity multipliers, a shelter deficit of at least four people and valid kiln and canal sites and technologies. Request these divisible quantities in rank order with partial work allowed. Do not double-count labor by assigning ten years separately to each job. The caps compete for the same Builder.

| Rank | Requested output | Nominal Builder-years | Materials | Hand Tool equivalents |
|---|---|---:|---:|---:|
| 0 | Kiln +2 Pots/year | 1 | 0.5 | 2 |
| 1 | One fixed Housing unit | 4 | 1 | 1 |
| 2 | One canal segment | 7.5 | 11 | 1 |
| | Full demand | 12.5 | 12.5 | 4 |

The fixture uses four base intervals per year, assembly at twice 0.03125 Housing units per interval, with materials already made. See [`N/Model.cs:140-141`][src26], [`N/NeolithicConfig.cs:57-65`][src27], [`N/NeolithicProduction.cs:330-350`][src28], [`N/NeolithicProduction.cs:382-387`][src29], [`N/KilnEconomy.cs:8-38`][src30] and [`N/Tools/Headless/AgriculturalTechnologyChecks.cs:319-372`][src31].

**Validate, execute, observe.** Confirm all three structural choices, cost each against the shared balance and retain the requested caps. After kiln and housing, the Builder has five years left. The canal gets $5/7.5=2/3$. With no further shocks the three receipts total 10 Builder-years, $53/6$ materials and $11/3$ Hand Tools. Explain lost work as a binding labor limit. At Close shelter rises by four places, kiln capacity increases by two with no current firing benefit, and the segment has $20/3$ commissioning years but supplies no water.

**Training record and agency test.** Repeat with canal, kiln, housing in that order. The canal finishes, kiln adds two, housing receives $1.5/4=0.375$ units. Preserve both order samples, masks, conditional log probabilities, grants, actual debits, unused stock and next-turn service. Record each outcome under its own branch. Swapping only the serialization order with stable ranks must leave both grants and physical outcomes unchanged.

### 5. Shared fishing and pasture

1. **Observe.** Host H and visitor V know the same accessible lake and pasture. H sees its fish reservation of 60%. V sees that percentage and a funded-access opportunity under an existing grazing agreement. Both have Watercraft, assigned Fishers, positive effective ground work and current bands. V has a herd, H's pasture in sight, assigned Herders, reachable water and enough typed food. Keep exact territory balances in the test oracle.
2. **Request and validate.** H maintains 60% manually. V requests compliant use. Both select the lake through the proposed ground selector. V's already committed Destination policy specifies 50% away. Check known routes, unique ground slots, crew, agreement life, home work and payment. Set up a case where the paid trip wins the existing quote. Reserve 50 forage units at 0.01 food each from the agreement and escrow 0.50 food. The setting written today alone cannot guarantee today's trip.
3. **Execute.** Assume one fish site with 60 home and 40 common units after any backed renewal credit, and sufficient local supply. After native food-target scaling H requests 50 and V requests 60. H gets 50 home, V gets 40 common. For this fixture assume full physical delivery of those grants. H remains the working incumbent, so only its capital work commits. Suppose grazing actually delivers 30 contracted units. Transfer 0.30 food to H, refund 0.20 to V and decrement the remaining agreement allowance by 30. Do not count any ordinary common forage as paid.
4. **Receive and continue.** V sees fish requested/authorized/realized of 60/40/40 and the shortage of 20. H sees only permitted foreign use and shared contract terms, with visitor staffing absent. Recompute carrying rights against closing stock. Feed nutrition and travel work into the next horizon. In a paired overuse action retain the lawful grant as a separate quantity. Only realized excess can generate a detected grievance. Do not promise 60 fish.
5. **Record and test.** Write separate actor rows for H and V linked to one frozen decision, each with its own support, policy, sample, likelihood, requested work, executed service, receipt and elapsed interval. Keep joint claims in the protected audit. Replay with proposal and worker order reversed. Require identical allocation and balances. With no delivery require a full refund.

Compare [`N/SubsistenceClaims.cs:218-245`][src32], [`N/SubsistenceClaims.cs:340-400`][src33], [`N/PastureEconomy.cs:273-299`][src34], [`N/Tools/Headless/SubsistenceChecks.cs:253-297`][src35] and [`N/Tools/Headless/PastureChecks.cs:95-149`][src36].

### 6. Buying cattle and funding traction

1. **Observe and request.** Use the Civic coefficients with fixed 20-year turns. Buyer B has Husbandry, Plough, operated fields, four operating Farmers, two Herders, four Farm Tools and no cattle. B knows eligible seller S, whose actual herd of 20 is private. Both disable livestock automation. B sets a purchase target of four cattle with maximum price 150 and enables traction. S consents, sets a 20% sale ceiling and floor of 150. Validate species, finite terms, role budgets and ownership. Apply the policies in resolution and carry them into the next committed state.
2. **Quote and settle.** At the next Prepare, assume unchanged staffing and cattle count, a permitted contact and sufficient uncommitted food. Four head fit both the sale fraction and the two-head retention rule. Fund 600 food and prohibit reuse in other budgets. Neither the bid nor escrow supplies traction. If all 20 animals survive unchanged until delivery, S retains 16, B receives a new four-head herd and S receives 600. If only three survive, pay 450 and refund 150. In that case three × 0.5 falls below the two suitable-animal threshold.
3. **Fund work on the next boundary after full delivery.** Replenish spent Farm Tools through paid production so four are present at the draft opening ([`N/CultivationEconomy.cs:67-75`][src37], [`N/LivestockEconomy.cs:181-193`][src38]). With no away time, full management, no dairy, sufficient water share and plant stores, and unchanged workers, four cattle supply two draft equivalents. The horizon has 80 base intervals. Debit `2 × 0.65 × 80 × 1.25 = 130` plant food including 26 work feed and `2 × 0.7 × 80 = 112` water. Record 40 animal-years and 80 covered Farmer-years. At two animals per Herder, 20 care worker-years are attributable within the existing work. Exclude half the herd's time from ordinary products and breeding and remove funded claims from grazing. Eligible traction factors reach 2. Actual crop output still depends on fields and ecology.
4. **Receive and continue.** Join sale, new identity, delivered head count, transferred remainders, water debits, feed, field service and forgone products. A paired zero-plant-stock fixture must lose the draft bonus while retaining human-powered Plough eligibility.
5. **Training record.** Retain the purchasing sample and log probability at its original decision. Link later funding, transfer and draft receipts by commitment and herd IDs, with distinct time deltas and current actions. No extra action likelihood is earned merely because an earlier order settled.

Check [`N/Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json:88-92`][src39], [`N/Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json:411-416`][src40], [`N/Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json:642-643`][src41], [`N/LivestockEconomy.cs:179-217`][src42], [`N/LivestockEconomy.cs:234-284`][src43], [`N/Tools/Headless/LivestockChecks.cs:32-76`][src44].

### 7. Selecting and canceling a distant expedition

1. **Observe.** A previously dispatched Hunter used Prospect on an enterable route. Its Society now knows a dated Stone band two hops away. Reintegrating the Hunter is a separate decision. Use a stationary camp of 20, at least two available Gatherers above the minimum and outside local material reservations, no pottery bonus, flat land, a 20-year horizon and the Civic coefficients. Hidden depletion must leave the candidate and mask unchanged.
2. **Request and validate.** Sample Target, that tile and Stone, 10% crew ceiling with automation off. The cap is two. Validate the known route, site, ownership, meals, clothing and real provisions. Target can proceed without an immediate shortage. Effective distance two gives work fraction `1 − 16/91.25`, gross extraction capacity `2 × 20 × (1 − 16/91.25) ≈ 32.99` Stone, below haul capacity 160. Escrow 12 food. Preserve the crew as camp residents.
3. **Execute and receive.** Assume sufficient food after shared claims. If local work leaves only 20 Stone for this single distant request, debit 20, deliver 18.4 and lose 1.6 in transit. Refund `12 × (1 − 20/requestedGross)` food. Record actual gross, delivered, typed refund, crew and updated observed band. The native status can be Contested even with only one distant camp when demand exceeds supply. Subsequent production may consume the delivery.
4. **Cancellation branch.** From the same opening compare a different joint plan in which competing claims leave the camp at least 12 food short of protected needs after escrow. The margin recheck cancels both workers and returns all 12. No remote withdrawal, new source reading or retroactive local harvest. Distinguish this late loss of work from an invalid request, an exhausted source and a deliberate Off at the next decision.
5. **Training record.** Preserve the sampled mode, target, percentage, support and behavior likelihood, original crew cap, provisional reservation, final executed crew, refund, physical duration and next inventory. Mark the changed joint plan as a separate intervention. A native cancellation is an outcome of the sampled Target, never a sample of Off.

See [`N/Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json:18-19`][src45], [`N/Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json:640-642`][src46], [`N/SpecialistProductivity.cs:32-41`][src47], [`N/ExpeditionEconomy.cs:693-748`][src48], [`N/ExpeditionEconomy.cs:1425-1493`][src49], [`N/ExpeditionEconomy.cs:1711-1768`][src50], [`N/Tools/Headless/ExpeditionChecks.cs:2833-3032`][src51].

### 8. Fission and daughter initialization

1. **Observe and request.** At turn 20, an established physical-v1 parent sees its own services, known land, civic precedents and current policy. Sample Encourage. Under the proposed preference extension also rank one known site first. Legacy N accepts the policy alone and selects its own site. A preference is never a guarantee of founding.
2. **Validate and execute.** Lock the policy before Close. Suppose the parent has 100 residents after demography, no immigration exclusion, no distress and meets maturity. The proposed cohort is 40. It meets the default minimum 12 and is smaller than the 60 stayers. Require the known site within radius, water, support, spacing, mover, stayer and aggregate welfare checks to pass. Resolve in stable order and recheck shared food where enabled. A conflict drops the proposal without rerouting or allocating IDs. The policy remains applied in either branch.
3. **Balance a successful split.** Given 800/200/100 units of plant/animal/aquatic food at split, debit and credit 320/80/40. Allocate 40% of each portable inventory quantity and gross-event remainder. A five-animal domestic herd sends two. The native textile minimum can also move one where flooring would move zero. With 70 unassigned, 20 Farmers and 10 Stewards, the departing shares are 28/8/4. The latter two shares become free Gatherers for the new site. Stayers retain 42 unassigned, 12 Farmers and six Stewards. No fixed field or housing is duplicated.
4. **Receipt and next state.** Emit the policy result, actual site, split ledger, separate camp, society and player identities, and parent edge. Copy technologies, practice, precedents, surveys and eligible contact knowledge independently. Transfer physical deficit history. With enabled civic defaults and post-civic parent coordinates (0.60, 0.60), expect daughter (0.30, 0.15), zero civic and sanitation capital, no cooperation partner memory, Auto focus and Neutral admission and fission. Continuous economic automation is initialized. The learned adapter must explicitly take control or record delegation. With cooldown one the daughter can receive migrants next turn but cannot initiate outflow or fission before turn 22.
5. **Training record.** Store the sample and its probability on the parent only. Append the founding and transfer events at the boundary and open the daughter's sequence from her permitted observation with a fresh memory under the baseline reset policy. Flag the native starting QoL as estimated or inherited, suppress it as a fresh observation of welfare and count no experienced child service yet ([`N/Fission.cs:1093-1095`][src52]). No child action or reward-bearing child step occurred at the parent decision. Keep the parent's sequence live. Test that changing the daughter's copy leaves the parent intact, that aggregate population and stores balance and that removing the successful split in a sibling branch leaves no daughter memory there.

Verify against [`N/Fission.cs:63-71`][src53], [`N/Fission.cs:356-375`][src54], [`N/SocialRelocation.cs:395-424`][src55], [`N/Fission.cs:534-565`][src56], [`N/Fission.cs:692-709`][src57], [`N/Fission.cs:1046-1162`][src58], [`N/Fission.cs:1170-1213`][src59], [`N/ContactKnowledge.cs:268-286`][src60], [`N/CivicGovernance.cs:1015-1054`][src61], [`N/Immigration.cs:690-700`][src62] and [`N/Tools/Headless/CivicGovernanceChecks.cs:338-351`][src63].

## Dependency-ordered PR plan

Each row is a future review unit. N means a simulator PR based on the reviewed Neolithic line, L a learner PR based on the chosen clean learner baseline. Record paired hashes in every cross-repository manifest. Introduce new switches off. Keep native behavior available as a control. A thin vertical slice is a test milestone, never a substitute for the full economy.

| PR | Depends on | Change and evidence to merge |
|---|---|---|
| N01 | Design review | Freeze producer, capability and profile manifests, native controller fixtures, fiscal and work counters, calendar stamps and independent fingerprint oracle. G1 with unchanged native behavior |
| N02 | N01 | Versioned registry, identity and lifecycle events, projection allowlist and owner record builder. Include full capability matrix. G2, G3, G8 with protected negative fixtures |
| L01 | N02 | Standalone schema reader, negotiation, JSON oracle, golden round trips, privilege-separated adapters and pinned headless assembly handshake. G2 and build provenance. Reapply lint separately |
| N03 | N02 | Public supports, canonical requests, pure validation, role and controller ownership, joint seal and receipt journal around native and manual modes. G1–G3, G9, no new strategies |
| L02 | L01, N03 | Random legal and scripted providers, joint replay, distribution-independent evidence, apportionment, retry and rescore fixtures. G2–G5 independent of network |
| N04 | N03, L02 | Shared explicit role, idle, activity, tool, feedstock, service budget and finite bill compiler. Wire local harvest, materials, fields, crafts, housing and storage. Resolve passive reservation decision first. G6–G7 |
| N05 | N04 | Direct irrigation and upkeep, route validation, investment rule switch and causal soil receipts. G6–G9 and cases 1–2. Review each displaced filter explicitly |
| N06 | N04, N05 | Kiln, weir, civic works and sanitation as separate recipe bindings with documented timing. G6–G7 and shared-priority case 4 |
| N07 | N04, N06 | Fishing effort, fishery development, territorial sharing, grazing and negotiated pasture. G3, G6–G7 and case 5 |
| N08 | N07 | Livestock bid, sale, savings, traction, dairy, herd activity and breeding bindings. G6–G8 and case 6 |
| N09 | N04, N07 | Spatial movement, hunter targeting semantics, scouting and expedition intents with material barrier. G3, G6–G9 and case 7 |
| N10 | N04, N08 | Valuation, offer preferences, lagged terms, export budgets, settlement and fallback. G6–G7 with refusal, short delivery and delayed quote tests |
| N11 | N09, N10 | Civic, admission, migration, fission, parent/child initialization, transfers and knowledge redaction. G3, G6–G9 and cases 3 and 8 |
| N12 | N03 | Immutable snapshot handles, causal state audit, provenance rejection, same-registry joint fork and replay using full cold snapshots first. G1 and G9. Extend fixtures with each N04–N11 merge |
| L03 | L02, N12 | Session and memory journal, terminal/truncation rules, masked previous receipts, sequence replay and paired continuation scheduler using test doubles. G5, G8–G9 |
| N13 | N11, N12, L03 | Full-economy branch integration. Deterministic ownership, privacy, replay, conservation and agency acceptance on mixed worlds with all examples. G1–G9 together |
| N14 + L04 | N13 | First native binary writer/reader, then paired learner client under negotiation. Compare against JSON. Separate follow-ups for measured indexing, deltas and snapshot sharing. G2–G4, G9–G10 per optimization |
| L05 | L03, L04 | Dataset, coverage, frozen reward protocols, selection probabilities, uncertainty and withheld evaluation gates. G11 plus full sequence reconstruction |
| L06 | L05, human review | Two independent adapter prototypes and matched comparisons only after explicit research authorization. Same observations, action authority, profile and evaluation opportunities. Publish non-comparability when compute or information differ |

Do not strand a permanent partial implementation behind success on the first farming fixture. Maintain a manifest row for every agency family with enabled profile, legal support, funding witness, competing loss, blocked reason and next-state evidence. A missing row fails full acceptance. Run native parity on every PR. Roll back by disabling a new protocol and retaining legacy fixtures. Never reinterpret a new save or training shard through an old reader.

## Evaluation sequence and decision rule

1. Gate native invariants before imitation. Compare untreated native, round-tripped native, converted teacher, scripted explicit provider and initialized learner separately. Attribute mandate conversion, information loss, sampling and update effects in that order.
2. Preserve the historical [curriculum, seed boundaries and gate variants](Current_System_Audit.md). Augment full worlds with contact-rich and isolated, resource-rich and scarce, early and late, mixed livelihoods, all capital, both civic tendencies, departures, imperfect delivery, legal but unused action and daughter strata. Include full co-occurrence and interactions. Report opportunities → requests → legal → funded → delivered → used with denominators, elapsed age and receipt coverage. Never infer a valid negative example from a missing observation.
3. Hold out entire procedural root families including descendants, altered profiles and counterfactual siblings. Lock scoring and confidence methods before looking at held-out worlds. Evaluate population, realized welfare, calibrated action differences, false improvement, mortality, survival, scarcity, maintenance and external effects by regime. Require long-run paired evidence and uncertainty for century-scale claims. Track transition, inference and training cost under equal opportunity and separate equal-compute comparisons.
4. Keep confirmation seeds sealed. [`L/AGENTS.md:3-20`][src64] sets the workload restrictions and independent gate review. No authorization for training, VM use, or model selection follows from a documentation merge. Missing or conflicting evidence stays HOLD, including a performance win without G1–G9. A formal research review remains distinct from the design review below.

## Independent adversarial review and dispositions

An independent reviewer challenged the draft against N, R and L before publication. The following corrections are included. These are reviewed specifications, with runtime proof still required.

| Challenge | Resolution and regression required |
|---|---|
| Public gain filters and seasonal dryness can expose latent values even when features are hidden | Support contingent eligibility. Allow deterministic aging from disclosed snapshots. Test equal current views with different unseen seasons and survey truth |
| A daughter starts with forecast QoL | Mark imputation and withhold it as experienced actor input or reward until actual service. Test the first transition explicitly |
| Repeated proposal selection can leak critic preferences, and float32 shares can fail tight wire checks | Precommit factual draw. Isolate proposal RNG, preserve latents, normalize wire f64 in the adapter, test 0.2f/0.8f and changing K |
| Idle and unassigned Gatherers differ. Four Farm Tools can be exhausted before purchased cattle work | Require distinct idle sinks and account for replacement equipment at draft opening |
| Equal-depth restores, reusing old handles and skipping the root encode can corrupt histories | Immutable prefix references, sibling rebinding, encode once per boundary before intervention, commit once. Validate A/B/A and abort paths |
| Save and fingerprint normalize lists. Last-turn diagnostics are cleared. A full-history validation scan can dominate long horizons | Isolate mutable tails and canonicalization. Measure cumulative history scans. Preserve full validation until an equivalent replacement is proven |
| Sample route relation referenced the wrong type and an example reused a frame with another duration | Use an explicit activity-to-site target edge and distinct frame handles. Check schemas, units and clocks in golden payloads |

Remaining substantive disagreements concern the legitimacy of investment gates, expanded disclosure, actor control over social processes and reward scope. The [decision register](README.md) records conservative defaults and who must decide. This adversarial review does not grant formal learner architecture or training approval.

[src1]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/AgentContractChecks.cs#L216-L244
[src2]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/EconomicAutomationChecks.cs#L172-L219
[src3]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/DemandControlChecks.cs#L246-L267
[src4]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/DemandControlChecks.cs#L400-L428
[src5]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/ExpeditionChecks.cs#L475-L512
[src6]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/ExpeditionChecks.cs#L1950-L2004
[src7]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/ExpeditionChecks.cs#L3578-L3620
[src8]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/ExpeditionChecks.cs#L4597-L4650
[src9]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/ExpeditionChecks.cs#L8110-L8150
[src10]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/ExpeditionChecks.cs#L8653-L8690
[src11]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/AgriculturalTechnologyChecks.cs#L205-L216
[src12]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/IrrigationEconomy.cs#L585-L593
[src13]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/IrrigationEconomy.cs#L656-L705
[src14]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/LazyEcology.cs#L71-L89
[src15]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Docs/AgriculturalTechnology.md?plain=1#L128-L144
[src16]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/IrrigationEconomy.cs#L516-L583
[src17]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/IrrigationEconomy.cs#L710-L739
[src18]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/AgriculturalTechnologyChecks.cs#L160-L190
[src19]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/CivicGovernance.cs#L895-L914
[src20]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/CivicGovernance.cs#L944-L989
[src21]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/CivicGovernance.cs#L1354-L1389
[src22]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/CivicCooperation.cs#L93-L139
[src23]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json#L563-L580
[src24]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Docs/CivicGovernanceSweepReport.md?plain=1#L143-L150
[src25]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Docs/CivicIrrigationTrajectoryAudit.md?plain=1#L3-L20
[src26]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Model.cs#L140-L141
[src27]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/NeolithicConfig.cs#L57-L65
[src28]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/NeolithicProduction.cs#L330-L350
[src29]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/NeolithicProduction.cs#L382-L387
[src30]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/KilnEconomy.cs#L8-L38
[src31]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/AgriculturalTechnologyChecks.cs#L319-L372
[src32]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/SubsistenceClaims.cs#L218-L245
[src33]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/SubsistenceClaims.cs#L340-L400
[src34]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/PastureEconomy.cs#L273-L299
[src35]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/SubsistenceChecks.cs#L253-L297
[src36]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/PastureChecks.cs#L95-L149
[src37]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/CultivationEconomy.cs#L67-L75
[src38]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/LivestockEconomy.cs#L181-L193
[src39]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json#L88-L92
[src40]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json#L411-L416
[src41]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json#L642-L643
[src42]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/LivestockEconomy.cs#L179-L217
[src43]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/LivestockEconomy.cs#L234-L284
[src44]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/LivestockChecks.cs#L32-L76
[src45]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json#L18-L19
[src46]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json#L640-L642
[src47]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/SpecialistProductivity.cs#L32-L41
[src48]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/ExpeditionEconomy.cs#L693-L748
[src49]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/ExpeditionEconomy.cs#L1425-L1493
[src50]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/ExpeditionEconomy.cs#L1711-L1768
[src51]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/ExpeditionChecks.cs#L2833-L3032
[src52]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Fission.cs#L1093-L1095
[src53]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Fission.cs#L63-L71
[src54]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Fission.cs#L356-L375
[src55]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/SocialRelocation.cs#L395-L424
[src56]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Fission.cs#L534-L565
[src57]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Fission.cs#L692-L709
[src58]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Fission.cs#L1046-L1162
[src59]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Fission.cs#L1170-L1213
[src60]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/ContactKnowledge.cs#L268-L286
[src61]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/CivicGovernance.cs#L1015-L1054
[src62]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Immigration.cs#L690-L700
[src63]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Tools/Headless/CivicGovernanceChecks.cs#L338-L351
[src64]: https://github.com/GeeseGaggle-211/Anthropocene-RL/blob/b2786132beb2190de191abb9a4cac23d1d44f610/AGENTS.md?plain=1#L3-L20
