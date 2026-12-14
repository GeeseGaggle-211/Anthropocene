# Anthropocene · Common simulator decision interface

**Implementation update · 14 December 2026**

The [direct Elder profile](Direct_Elder_v1.md) records the accepted decisions, implemented controls, paired tests and remaining gaps. Start there for the executable interface. The original design review below describes the pre-implementation revisions pinned in PR #67. Its remaining-choice column records the questions asked at review time.

The integration target is the open [Neolithic expedition PR #65](https://github.com/GeeseGaggle-211/Anthropocene/pull/65) at `b39ce249ad1cf36586191748c8135770d32d4b38`. The [audit](Current_System_Audit.md) pins the simulator and learner references and distinguishes stacked features from siblings. No branch was merged, no game rule or learner changed and no training or provisioning was performed.

## Recommendation

Build one versioned, permission-filtered record of the economy. Let each actor request a strategy against the same frozen boundary. Have the simulator settle every village together, with an itemized account of what it accepted, funded, spent and produced. Both a semantic transformer and a heterogeneous graph model can use these records. Start with a scripted investor and a native parity controller so the team can prove authority before judging a model.

The first test should be a village with ample food, a legal irrigation route and enough labor and materials. Today a **projected** gap can trigger investment before a shortage. With no gap, a staffed Builder and an accepted Economy order still cannot request a canal. The internal planner owns the production order and can replace automated submissions. Under the proposed explicit strategy mode, the Elder chooses the investment. Geography, technology, rights, complete payment, commissioning, water priority and soil response remain native. A failed or uneconomic investment must be possible and explainable.

Other consequential findings follow.

* The older labor path fixes 13 roles and 11 craft codes. The target has 14 and 20, including construction and service flows. More columns alone would leave project selection, contract timing and shared-resource conflicts unresolved.
* Public orders, masks and economic authority differ. A named hunt target can be ignored, and an accepted policy can affect a future quote. Keep the sampled path for PPO, including rejected attempts. Score counterfactuals from actual joint continuations.
* Save format names collide across simulator branches. Restoring a snapshot needs producer provenance, a complete causal history and separate actor and critic contexts. The three-decision cap is local to one collector. Evaluate investments with sparsely sampled paired paths measured in physical years.
* Historical diagnostics motivate tests, not a choice of architecture. The economic benefit of earlier construction, the best memory layout, the right objective and performance at scale remain open.

## Reading order

| Document | Review question |
|---|---|
| [1 · Current system audit](Current_System_Audit.md) | What actually landed, which contracts differ, and which historical results can be reused? |
| [2 · Economic agency matrix](Economic_Agency_Matrix.md) | Who controls each decision, which rules constrain it, and where can an action disappear? |
| [3 · Common simulator decision interface](Common_Simulator_Decision_Interface.md) | What does one simultaneous decision mean across both repositories? |
| [4 · Observation and relationship schema](Observation_and_Relationship_Schema.md) | Which entities, quantities, dependencies and information can each model see? |
| [5 · Action and execution contract](Action_and_Execution_Contract.md) | How do policy samples become bounded requests, paid work and receipts? |
| [6 · Temporal memory and counterfactuals](Temporal_Memory_and_Counterfactuals.md) | How are recurrence, institutional continuity, fission, forks and 600-year comparisons handled? |
| [7 · Scalability and performance](Scalability_and_Performance.md) | What are the costs, what has been measured and which benchmarks could disprove the design? |
| [8 · Validation and implementation roadmap](Validation_and_Implementation_Roadmap.md) | Which tests, eight worked cases, independent review findings and future PRs gate adoption? |

**Evidence convention.** N, R and L are immutable source keys defined in document 1. The audit and current-behavior columns describe verified source paths and attributed historical measurements. Proposed changes, worked arithmetic, interface signatures and performance thresholds are review material. No future acceptance gate is claimed to have passed.

## Decision register at design review

| ID and decision owner | Recommended starting position | Remaining choice and consequence |
|---|---|---|
| D1 · Game design, capital eligibility | Offer a reviewed explicit strategy profile. Preserve native automation unchanged | Approve lifting shortage, fertile-first, cutoff and payback tests for explicit investment. Decide which site and village conditions are gameplay. Moving them changes the legal strategy space |
| D2 · Game design, labor and timing | Preserve ordinary order exclusivity, quote lag and food protections. Test material reservations and incidental hunting separately | Decide whether manual materials reserve passive time, idle is a legal sink, targets bind hunts, trade includes player 0, and reserve or pre-meal diversion controls expand. Each needs a rule-specific review |
| D3 · Information policy | Expose owner balances, funded work, rights and service history subject to visibility approval. Keep scores and hidden forecasts out | Approve exact quantities vs bands, seasonal knowledge, imputed values, forgotten memory policy and critic grants. Until approved use contingent eligibility or withhold a capability |
| D4 · Social design | Influence via focus, admissions, fission policy, paid service and consent. Preserve automatic household responses | Decide how far invitations, preferred sites, cohort size and partner choice extend. Compulsory transfers and arbitrary gifts remain outside current rules |
| D5 · Evaluation | Retain separate population, welfare, risk, transfer and externality ledgers, local and founding-lineage reports | Choose the optimized objective, handling of extinction and migration, time discount, distributional weights and meaningful effect sizes before comparing policies |
| D6 · Research | Fresh daughter memory from lawful inheritance, one factual proposal, optional recorded public retry | Test reset vs public summary, per-controller vs joint likelihood and continuation policies. Freeze protocol before reporting PPO or policy improvement |
| D7 · Engineering | JSON reference, independent causal snapshots, binary and incremental variants behind parity gates | Choose throughput, memory ceiling, checkpoint stride, data retention and hardware budget from paired measurements. No scale guarantee yet |
| D8 · Release and research leads | Pin N and selective R/L ports. Treat Sailing/preservation and sibling sanitation as separate profiles | Recheck ancestry after upstream merges, choose supported rule profiles, paired learner baseline and formal gate version. Regenerate incompatible fixtures |

Review D1–D4 before changing gameplay or disclosure. D5–D8 govern subsequent research and release. Nothing in this design selects a neural architecture or authorizes a readiness experiment.
