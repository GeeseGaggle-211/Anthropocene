# 3 · Common simulator decision interface

[Executive guide](README.md) · [Observation](Observation_and_Relationship_Schema.md) · [Action](Action_and_Execution_Contract.md) · [Time and replay](Temporal_Memory_and_Counterfactuals.md)

**Proposed CDI 1.0, for review.** The common unit is one decision for an authorized controller over its entities at one committed world boundary. Its transition is always a whole WEGO turn. A batch may mix many worlds at different physical dates. A village is never stepped in isolation inside a shared world.

## Responsibilities

| Owner | Owns | Forbidden |
|---|---|---|
| World and resolver | Saved capabilities, true identities, ecology, economic laws, uncertainty, institutions, commitments, adjudication, time and conserved transfers | Learned parameters, value rankings as feasibility rules, speculative reads of another current order by a policy |
| Observer and compiler in native assembly | Permission projection, legal supports, registry, pure public validation, plan translation, joint reconciliation and receipts | Actor logits, embeddings, recurrent state, reward shaping, hidden oracle exposed by validation |
| Session host | Handles, authenticated role, controller assignment, barrier, snapshot lineage, pinned build, replay, batching and limits | Mutating a frozen view or changing order ownership based on arrival time |
| Learner | Tensor layout, normalization, action distributions, memory, policy versions, credit assignment and curriculum | Writing economic state, advancing time on a query, passing privileged search results into a deployment actor |
| Evaluation runner | Candidate designs, continuation assignments, compare horizons, randomization and inference statistics | Converting selected or repaired plans to on-policy samples |

Native parity uses exactly N's heuristic controller, automation state, preparation, order metadata and resolver. Instrument from the side. **Explicit mode** is a proposed new controller, opt-in per supported rules profile. It replaces choices at their source, retaining shared physical kernels. Manual legacy orders remain available as a distinct adapter. Never run two controllers for the same budget. Record the controller map including neutral, human, dormant, new and uncontrolled owners. A missing controller blocks the barrier unless the scenario explicitly supplies a takeover rule. No timeout-dependent simulation.

```mermaid
sequenceDiagram
    participant W as World session
    participant P as Public projector
    participant A as Actor workers
    participant C as Training critic
    participant J as Joint resolver
    W->>P: Freeze committed boundary and catalogue
    P->>A: Per-owner observations and public supports
    W->>C: Separate role-authorized view
    loop Zero or more pure proposals
        A->>P: Validate against same public prefix
        P-->>A: Public diagnostics only
        C->>C: Evaluate against fixed memory
    end
    A->>W: Seal all controller requests
    W->>J: Prepare on private working state
    J->>J: Joint feasibility then one resolution
    J->>W: Atomic successor and receipt ledger
    W-->>A: Owner receipts and lifecycle
    W-->>C: Authorized outcomes
```

Let `S_t` include all causal history. For permission set `i`, `O_it = P_i(S_t)`, `M_it(p) = legal(O_it,p)` for already sampled **public** prefix p. Native controller calls may have existing planner privileges and must be labeled as such. With canonical requests `U_t` and keyed stochastic field `ξ`,

```text
(V_t, plan_t, adjustments_t) = PrepareJoint(S_t, U_t)
(S_next, executions_t, flows_t) = ResolveOnce(S_t, plan_t, ξ)
receipt_i = ProjectReceipt_i(U_t, V_t, adjustments_t, executions_t, flows_t)
```

Public validation is deterministic and total over bounded wire inputs. It cannot call joint preparation or reveal whether a rival won. Each public candidate has a semantic key and a legality class (known eligible, contingent, blocked by known rule). Internal grant reductions are recorded against the original component. No policy calls between preparation and resolution. Publish successor, event IDs, decision digest and idempotent result together. Deliver at least once with receipt deduplication. Replaying a history requires the entire joint submission.

## Integration seam

1. At the existing committed boundary verify calendar, ownership and loaded profile. Retain preparation and resolution stamp checks ([`N/TurnPlanning.cs:249-284`][src1], [`N/TurnResolver.cs:64-86`][src2]). Add a private content digest, session generation and immutable revision. A turn number alone is unsafe after a fork or an edited world. The actor receives only a scoped opaque routing handle.
2. Project owned/visible knowledge once, index sparse public candidates and batch by compatible registry. Validate transmitted actions with the same support function. Freeze all controllers before adjudication. Recompute legacy AI through its existing path when designated. A public actor may not peek at a draft.
3. Keep accepted placement, effective policies and lagged market commitments. Split strategy selection from common physical compilation where [`N/TurnPlanning.cs:288-361`][src3] currently creates automatic plans. At that seam compile direct intents plus a complete production order. Provide immutable per-site requests to fishing, fields, irrigation and expedition preparation. No automatic replacement in explicit mode. No edits to the committed camp to preview a choice. Bypass cached drafts unless every request, controller, placement, policy and resource dependency matches.
4. Preserve the needs lock and pass order ([`N/TurnPlanning.cs:367-411`][src4], [`N/TurnPlanning.cs:571-638`][src5], [`N/Docs/TurnResolutionPasses.md:50-60`][src6]). Reconcile shared resources **once** through the existing stage with authority over them. Intercept actual work, payments, transfers and resulting service there. Keep demography before social transfers, next-period maturity after Close, and calendar update last. See [`N/TurnResolver.cs:103-125`][src7], [`N/TurnResolver.cs:194-245`][src8], [`N/TurnResolver.cs:267-307`][src9].
5. Publish authorized deltas and a complete training sidecar. On malformed input, stale root, internal inconsistency, invariant failure or cancellation before commit, discard working state and pending neural updates. An economic shortfall is a valid transition. A crashed host recovers the last committed checkpoint and joint journal, never an in-progress draft.

## Proposed host signatures

Illustrative C# 9. Keep data definitions and native code Unity-independent. A lease carries the immutable revision, role, owner, schema and lifetime. Instance methods require a session capability. A public network route exposes only its owner's view, validation and submission. Fork and training methods are separate administrator capabilities.

```csharp
public interface IDecisionSession : IDisposable {
    Agreement Negotiate(ClientManifest client);
    RootLease Freeze(WorldHandle world);
    BatchLease Observe(RootLease root, ReadOnlySpan<OwnerKey> owners);
    PublicCheck Validate(ViewLease owner, Request request);
    SealResult Submit(RootLease root, OwnerKey owner, Request request, Nonce nonce);
    CommitResult Commit(RootLease root, JointSeal all, Nonce nonce);
}
public interface IAnalysisSession {
    BatchLease Critic(RootLease root, CriticGrant grant);
    SnapshotRef Capture(RootLease root);
    WorldHandle Restore(SnapshotRef snapshot, BuildManifest expected);
    WorldHandle Fork(SnapshotRef snapshot, BranchSpec spec);
    ReplayReport Replay(SnapshotRef anchor, JournalRange range);
}
```

```python
class Policy(Protocol):
    def encode(self, observation: PublicBatch, before: ActorMemory) -> Context: ...
    def propose(self, context: Context, keys: SampleKeys) -> SampleTrace: ...
    def rescore(self, context: Context, trace: SampleTrace) -> LogProb: ...
    def advance(self, context: Context, receipt: OwnerReceipt) -> ActorMemory: ...

class Critic(Protocol):
    def encode(self, view: CriticBatch, before: CriticMemory) -> ValueContext: ...
    def query(self, ctx: ValueContext, candidates: RequestBatch | None) -> Values: ...
    def advance(self, ctx: ValueContext, outcomes: OutcomeBatch) -> CriticMemory: ...

def step_ready(roots: Sequence[RootLease], bundles: Sequence[JointSeal],
               nonces: Sequence[Nonce]) -> Sequence[CommitResult]: ...
```

`None` asks for state value. Optional candidate arguments ask for action-conditioned estimates. Do not use an action-conditioned baseline as a plain PPO state baseline. `Context` can contain the provisional recurrent result computed once for this observation. `advance` commits that result once and queues authorized previous-step input for the next observation. No duplicate GRU step. A graph implementation may update many keyed memories under the same hook.

### Protocol and failure contract

* Hello includes major/minor versions by schema, registry digest, units, required field IDs, capability bits, bounds, supported transports and projection. Server replies with one exact manifest or typed incompatibility. Training manifests additionally pin authoritative build, profile, world generator, adapter, reward, memory and sampler. No unknown required action may be dropped. Replay demands its original semantics.
* Root state machine is `frozen → collecting → sealed → committed` or `aborted`. Public reads are stable until release. Submission envelope binds root, owner, request hash and nonce. One successful seal per controller. Exact retries return stored result, conflicting retries fail. All validation attempts before sealing are local to that owner. A new candidate after sealing needs an analysis fork. Compare-and-swap the parent revision at publish, invalidate stale leases on restore. Rate-limit transport separately from economics.
* `BadFrame`, `WrongSchema`, `StaleRevision`, `ForeignHandle`, `DuplicateSlot`, `MissingController`, `InvariantFailure` and `ResourceLimit` are transport or contract failures. Return no hidden details. Retry byte-identical transient failures with the same nonce. Move malformed episodes to quarantine. `Denied`, `Partial`, `Deferred` and `NoEffect` with domain reasons describe valid economic resolution. Keep the sampled policy evidence even on zero delivery.
* Reference parity requires byte-equivalent public data after canonical ordering and equal native successor fingerprints on the same supported build. A separate semantic digest includes otherwise transient causal state. Preserve existing save formats. Version new persistent identity, contract and policy data explicitly if later approved. Neural state is never necessary to load a game.

## Architecture neutrality checks

Neither ordering nor cardinality defines identity. Feed both adapters the same public fixture, candidate IDs, units, permissions, physical receipts and time. A transformer can attend to typed records and relation tokens. A graph can traverse the same typed incidences. Allow different memory layouts and distribution families behind the same requested action and response types. A random legal controller, scripted explicit investor and native parity provider must run without either neural stack. Do not require teacher scores, a fixed vector width, a global agent count, a graph runtime in C#, differentiable simulation or a value network at the game boundary.

[src1]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/TurnPlanning.cs#L249-L284
[src2]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/TurnResolver.cs#L64-L86
[src3]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/TurnPlanning.cs#L288-L361
[src4]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/TurnPlanning.cs#L367-L411
[src5]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/TurnPlanning.cs#L571-L638
[src6]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Docs/TurnResolutionPasses.md?plain=1#L50-L60
[src7]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/TurnResolver.cs#L103-L125
[src8]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/TurnResolver.cs#L194-L245
[src9]: https://github.com/GeeseGaggle-211/Anthropocene/blob/b39ce249ad1cf36586191748c8135770d32d4b38/Assets/_Anthropocene/Simulation/TurnResolver.cs#L267-L307
