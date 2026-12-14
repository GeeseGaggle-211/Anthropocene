# 6 · Time, institutional memory and counterfactuals

[Interface](Common_Simulator_Decision_Interface.md) · [Action evidence](Action_and_Execution_Contract.md) · [Branch costs](Scalability_and_Performance.md)

## Three independent kinds of state

| State | Authority and clock | Checkpoint contents |
|---|---|---|
| Game | Native, one full transition per committed horizon. Includes physical institutions and game knowledge | World, configuration and provenance, next IDs, calendar, RNG scheme and state, latent ecology, material components, rights, capital and paid years, policy settings, histories and all causal remainders |
| Session | Host, changes at lifecycle and commit boundaries | Immutable journal prefix, decision and receipt IDs, controller assignments, capability manifest, previous requests, outcomes, audit counters needed for future behavior, owner handle maps, last sightings, pending input cursors |
| Neural | Per policy version, branch, controller, perspective, entity or relationship and generation. Never a game rule | Actor memory independent of each critic, model and normalization hashes, context clock and last consumed event, branch-local sample streams and lineage policy. Exact resume additionally needs rollout cursor, optimizer, scheduler and learner RNG state |

The physical settlement knows a paid segment and its soil even if a model is reset. Physical institutions retain precedents and their actual transfer rules even when an entity-level model forgets. Conversely a remembered plan cannot revive lost material, legally reveal a forgotten site or create a right. Preserve native knowledge expiry and candidate restrictions. If forgetting a public fact must erase neural recall too, require explicit state reset or replay from a permitted history. A mask alone cannot guarantee neural erasure.

### Lifecycle protocol

* Store a boundary join keyed by (run, branch, revision, owner, entity generation). At t encode the public observation together with **previous** authorized request, applied settings and origin, execution, resource deltas and flows, incident outcomes, rejected or failed work, remaining demand, commitments and the elapsed interval since its last input. First frame uses presence=false. Include a zero delivery, distinguish an absent attempt and an unmeasured work amount. Previous requests from a different controller enter only under the public disclosure rule.
* Compute one provisional context from pre-observation memory per stream. Freeze it for resampling, search candidates and repeated queries. Commit it on exactly one successfully resolved transition. Queue its receipt for the next encode. After abort discard it. Deliver the final receipt to the terminal training record even with no next observation. Entity and edge updates read old memories together and publish together. Reuse of a query cache requires matching projection, model, memory, root and prefix. Never let an intervention rewrite the parent cache.
* A zero-resident camp with surviving linked hunters may still have a decision ([`N/ActionContract.cs:13-35`][src1], [`N/Model.cs:980-981`][src2]). Compute eligibility per slot. If no decision is due, pause actor steps, retain chronological permitted events and accumulated physical delay, then resume from the same key. Continue applicable world and critic accounting. No fake sampled Wait. With no linked survivors close the entity sequence, release live memory after terminal accounting and retain a tombstone. A lineage can remain alive elsewhere. `WorldState.Finished` indicates opening completion, unsuitable as an episode end test.
* Movement preserves camp memory, changes site edges and leaves fixed capital according to native law. Transfer of residents does not transfer either private hidden state. Maintain source and recipient identities. For a persistent asset transfer, preserve the native asset but close access for the old owner and initialize the new owner's asset memory from disclosed state only. A survey expiry is distinct from physical destruction. Apply the same scoping to relationship memories, including agreement expiry, splitting and reacquisition.
* Fission queues a separate next-frame decision with fresh camp, society and player keys. Preserve the parent. Read actual transfer receipts for inherited skills, knowledge, policy resets, workforce and capital. The [daughter example](Validation_and_Implementation_Roadmap.md) is the acceptance fixture. Default neural initialization is fresh from the daughter's permitted observation. An experimental inheritance adapter may summarize only explicitly inherited public records. Never copy parent GRU, graph cache, undisclosed contacts, post-fork data or critic state. Compare reset and authorized summaries on held-out root families.
* Preserve behavior memory checkpoints for audit. At training time reconstruct current hidden states from full episode prefixes or exact same-parameter checkpoints, then truncate **gradients** at sequence cuts. A finite burn-in from stale hidden states is approximate. Report its discrepancy against full reconstruction before use. Recompute after parameter changes. Recurrent PPO must restore historical masks, normalization and sampled attempts, never concatenate across resets or shuffled entities. Independent critic windows track their own observation clocks.

## Physical time, objectives and credits

Use `(record.StartDays, record.Duration)` from the actual transition and `DaysPerYear` from its manifest. [`N/TurnResolver.cs:64-78`][src3], [`N/TurnResolver.cs:267-307`][src4] and [`N/SmoothCalendar.cs:75-125`][src5] commit next duration after the old turn. Calendar settings can change their stamp legitimately during the campaign. Hash immutable scenario definitions separately from dynamic boundary state. Record age in physical years as well as native turn counters for cooldowns. Never reinterpret a turn-based rule as a year-based rule.

For a stream of observed intervals define Δᵢ = durationᵢ / daysPerYear, γᵢ = exp(−ρΔᵢ), and optionally λᵢ = exp(−κΔᵢ) with declared annual rates. For a reward vector integrated once over the interval and booked at interval start by convention,

```text
δ_i = R_i + γ_i (1 − terminal_i) V(next_i) − V(i)
A_i = δ_i + γ_i λ_i continue_i A_(i+1)
G_0 = Σ_i exp(−ρ Σ_{j<i} Δ_j) R_i
```

Zero `continue` at rollout cuts and terminal events. Bootstrap a genuine truncation from its successor. Never bootstrap true terminal value for that objective. For skipped decision periods accumulate intervening discounted rewards and multiply interval discounts. Internal validation attempts have zero world time. If using a constant annual flow r with within-interval discount, substitute `r(1−exp(−ρΔ))/ρ` with limit `rΔ`, declared as an approximation for nonuniform flows. Never multiply a person-year integral by Δ twice. Recompute target bounds over actual intervals.

Capture paid person-years if instrumented, gross births and deaths, residence and linked counts, unmet service, endpoint QoL, opening and closing stocks, migrations, membership, exchange burden and environmental changes separately. Endpoint QoL × people is a proxy ([`N/WelfareDiagnostics.cs:8-58`][src6]). Match the historical R/L scalar only in its named replay profile. For comparison propose reporting living person-years and QoL-weighted person-years separately, plus scarcity, losses and intergroup distribution. Label interpolation and endpoint proxies. Keep policy feasibility penalties separate from physical reward. Do not select a welfare tradeoff by interface design.

Account for each cohort interval once, before end-boundary transfers. Roll up by settlement or founding lineage using recorded membership during service. Report migration effects and both per-capita and total values. Avoid paying for the same resident once to each jurisdiction. A parent may receive future lineage credit through a chosen value objective without a fabricated child action. Define control of new daughters, peer policies, objective terminal scope, discount and exposure to externalities before any paired comparison.

## Branch protocol

```mermaid
flowchart TD
    P[Immutable parent and learner checkpoint] --> F[Freeze all owners]
    F --> A[Recorded or sampled joint A]
    F --> B[Replace focal request for B]
    F --> C[Optional coalition C]
    A --> RA[Prepare and resolve A]
    B --> RB[Prepare and resolve B]
    C --> RC[Prepare and resolve C]
    RA --> T[Compare paired outcomes by physical age]
    RB --> T
    RC --> T
```

1. **Capture.** Snapshot before any sealed proposal with producer, schema, capability and configuration provenance, full game state, causal history, session and aligned pre-observation actor/critic memories for every policy. No pending draft. Validate against live continuation. Never guess producer from save magic. [`N/SaveCodec.cs:19-43`][src7], [`N/SaveCodec.cs:90-117`][src8], [`N/SaveCodec.cs:351-364`][src9] is a cold baseline. Its Save and Fingerprint calls normalize fisheries in place ([`N/SaveCodec.cs:30-34`][src10], [`N/SaveCodec.cs:360-364`][src11], [`N/Model.cs:845-883`][src12]). Use a private deep copy or a proven read-only canonical writer. Never hash or serialize the shared root through these mutating paths. Detach the prior record too, since [`N/TurnResolver.cs:264-266`][src13] clears its diagnostics. Inventory unsaved causal fields with path-by-path read audits and divergent-save probes. Retain prior history used by [`N/CivicCooperation.cs:111-139`][src14] and [`N/Trade.cs:666-681`][src15]. Start with all history. A reduced replay suffix requires independent equivalence evidence across all readers.
2. **Fork.** Use immutable parent references, branch-local journal tails and independent write ownership. Stable key = digest(parent, full joint request, intervention spec, continuation versions, randomization scheme and replicate). Include session and memory identity. Different action histories cannot be distinguished by length alone. No mutable globals shared across worlds. Restore by identity to a fresh session generation, release branches by reference count. Losing a handle never deletes a retained ancestor.
3. **Intervene.** At the root keep nonfocal orders, background AI metadata, disclosure histories, old memories and controller assignments identical. For an explicit coalition replace exactly the named subset. Rebind semantic references to the new, authorized sibling view. Require public-root equivalence at the common boundary. Never pass stale frame handles between sessions. Revalidate all orders together. Never retain baseline trade matches, draft plans, grant or allocation after changing an input. Freeze public retry rules. An infeasible intervention gets its specified denial or fallback. Never resample to get a success. Forced interventions annotate the affected action history even when requested by a different policy.
4. **Continue.** One-step deviations revert to a pinned controller mapping after the first turn. Multi-step policies can specify event-triggered requests (e.g. maintain if possible) or sustained alternatives. At every later boundary reobserve all owners and let peers react from branch-specific memories. Do not replay impossible future baseline actions. Initialize a different continuation model by re-encoding its permitted prefix or a declared cold reset in both arms. Create new agents and retire missing ones by the same rule. Branch A may be shared across multiple B requests only with identical roots, policies, randomization and baseline actions.
5. **Pair randomness.** Preserve native `Numbers.Hash(seed, stream, entity, turn)` ([`N/Model.cs:985-998`][src16]). Match exogenous draws for identical event keys. Neither candidate index nor thread ID may perturb them. Use separate keyed policy uniforms by parent replicate, logical event, owner, decision, semantic component and draw index, coupled across arms where supports allow. Independent streams for candidate sampling and continuation. Use correct inverse-CDF or common keyed noise per distribution. The same policy RNG key does not force identical actions under changed observations. Changed IDs after fission, different turn schedules and altered event sets weaken coupling. Record matched-key rates, never rename native identities to improve pairing. Changing simulator seed changes the experiment. Use independent generated worlds for environmental uncertainty and repeated stochastic policy paths for conditional uncertainty.
6. **Replay.** Journal all joint orders including internal nonserialized flags, policy and memory versions, attempts, masks, public frames or reproducible deltas, receipt IDs, calendar, state digests and terminal cause. Replay commands without the neural model to test simulation. Separately replay policy inference to verify log probabilities, memory and selection. Compare actor bytes, per-component receipts, current and next fingerprints, causal state and memory hashes. Report first differing boundary, projection, component, field and RNG key in privileged diagnostics. Unknown manifests, missing prefixes and unsupported producers fail closed. Exact replay requires a pinned deterministic runtime. Cross-device tolerance studies are separate.

```python
def compare(anchor: Checkpoint, joint: JointRequest, specs: list[Intervention],
            continuation: PolicyMap, horizon: Horizon, replicate: int) -> PairedPanel:
    arms = [baseline(), *specs]
    for arm in arms:
        sim, memory = restore_private(anchor, arm, replicate)
        first = True
        while True:
            frame = sim.freeze()
            contexts = encode_all(frame, memory)
            if first:
                requests = rebind_by_semantics(arm.replace_only_declared(joint), frame)
                first = False
            else:
                requests = propose_all(contexts, continuation, replicate)
            result = resolve_joint(sim, requests)
            memory.commit_once(contexts, result)
            record(arm, result, memory)
            if terminal_for_objective(result) or horizon.crossed(result):
                break
        return align_by_root_and_elapsed_time(arms)
```

## From three decisions to 600 years

Three decisions is the WP-B cap, not an engine constraint ([audit](Current_System_Audit.md)). At a fixed twenty years, 3 decisions cover 60 years and 30 cover 600. From smooth v1 epoch −5000 the early curve uses `Δ=20·2^(−elapsed/1200)`. Successive boundary addition yields about 59.316 years after 3, 502.415 after 29 and 604.521 after 36. A mature one-day cadence would require 219,000 decisions for 600 years. Never accelerate the physics for evaluation.

* Register target years, minimum treatment exposure, objective and total simulated-turn budget. Sample roots stratified by opportunities and failures including zero-gap sites, crowding, civic reversals, newly legal work and scarce inputs. Record inclusion probabilities, retain a random background stratum and group splits by world lineage. Hold out full-length continuations for calibration. Preserve matched no-action and native controls.
* At each selected root fork K alternatives once plus one baseline per replicate. Run paired short screens, e.g. 1 and 3 decisions. Randomly promote **pairs** with logged nonzero conditional probability to 100, 300, 500 and 600 years. Protect delayed investments and failures from early-return-only selection. Store every stage, including censored runs and drop reasons. Continue retained snapshots or replay from bounded checkpoints. Do not branch recursively at every decision.
* Estimate a full-horizon paired difference D over a defined frame of n eligible root/intervention units with `Σ I_i D_i / (n p_i)`, where p includes root, proposal and all promotion probabilities under the sampling design. Use the correct policy/proposal weight for a different target distribution. Require overlap, report effective sample size, weight tails and world-clustered intervals accounting for shared A. A deterministic shortlist only supports statements about that shortlist. Never impute an unobserved long result as zero. Separate adaptive discovery from preregistered evaluation.
* Define the endpoint as the first completed boundary at or beyond the target per arm, save actual elapsed age and overshoot. Report the preceding boundary too. Distinguish policy effects on cadence from investment effects. Compare matched cadence strata and horizon sensitivity. No fractional authoritative turns. For extinction use the prespecified absorbing contribution, report time to extinction and continue other villages for a world or lineage objective. Capacity cuts are censoring. A fitted continuation value or multiscale critic can prioritize probes but cannot certify century-scale payoff. Compare it to independent completed paths, bias by age, action ranking, false improvements and interval coverage.

Cost with M sampled roots, K alternatives, R replicates and mean H completed turns is `O(M R (K+1) H)` joint resolutions before promotion savings. With 100 roots, four alternatives, two replicas and 36 turns this is 36,000 world resolutions, not a tree of depth 36. Count full-world work, replay overhead and committed memory bytes. No short-horizon counterfactual is an on-policy PPO record merely because it starts at a factual observation.

[src1]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/ActionContract.cs#L13-L35
[src2]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Model.cs#L980-L981
[src3]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/TurnResolver.cs#L64-L78
[src4]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/TurnResolver.cs#L267-L307
[src5]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/SmoothCalendar.cs#L75-L125
[src6]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/WelfareDiagnostics.cs#L8-L58
[src7]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/SaveCodec.cs#L19-L43
[src8]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/SaveCodec.cs#L90-L117
[src9]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/SaveCodec.cs#L351-L364
[src10]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/SaveCodec.cs#L30-L34
[src11]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/SaveCodec.cs#L360-L364
[src12]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Model.cs#L845-L883
[src13]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/TurnResolver.cs#L264-L266
[src14]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/CivicCooperation.cs#L111-L139
[src15]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Trade.cs#L666-L681
[src16]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/Model.cs#L985-L998
