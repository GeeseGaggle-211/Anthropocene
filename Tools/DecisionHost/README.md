# DecisionHost

This .NET 8 reference host runs one world per trusted local coordinator. It links the same simulation sources and embeds the checked-in opening profiles. Build from the simulator repository root.

```sh
dotnet build Tools/DecisionHost/DecisionHost.csproj -c Release
dotnet Tools/DecisionHost/bin/Release/net8.0/DecisionHost.dll --self-test
dotnet Tools/DecisionHost/bin/Release/net8.0/DecisionHost.dll
```

Supply one UTF-8 JSON object per line. Read one complete reply before sending the next request. Every reply includes `ok`. Failure includes a stable `error` code and leaves the current turn available. The host keeps detailed exception text off the wire. Send EOF to stop.

## First turn

Capture the `frame` from reset and the `snapshot` from capture. Substitute these opaque strings for `F` and `S`. The last two requests demonstrate an independent paired comparison against the same initial village.

```jsonl
{"op":"hello"}
{"op":"reset","profile":"fixture","seed":11}
{"op":"capture","frame":"F"}
{"op":"observe","frame":"F","player":0}
{"op":"project","frame":"F","player":0,"plan":{"Camp":1,"Intent":{"Assignments":[{"Role":"Gatherer","Population":100}]},"Work":[],"Grounds":[]}}
{"op":"step","frame":"F","nonce":"elder-1","plans":{"0":[{"Camp":1,"Intent":{"Assignments":[{"Role":"Gatherer","Population":100}]},"Work":[],"Grounds":[]}]}}
{"op":"fork","snapshot":"S"}
{"op":"step","frame":"NEW_FRAME_FROM_FORK","nonce":"native-1","native":[0]}
```

`hello` returns protocol `version` 1, assembly `build` and `privileged`. Reset defaults to profile `opening`, seed 1 and two players. Profiles `opening`, `annual`, `civic` and `smooth` use a 96 × 48 map with separation 9 and accept `players`. The synthetic 24 × 16 `fixture` has one cultivated village with irrigation knowledge and materials. It is for contract tests. Real profile generation and placement may reject invalid settings. The host refuses confirmation seeds 3000–3059 at reset and checkpoint import in line with the research partition.

## Authority and timing

Only the coordinator can handle the command stream. It can address **every** player, reset, fork and submit policies. Even a default process has no user authentication. Restrict actor input to the selected `observation`, owner `outlook` and the owner's own receipt rows. Keep the roster, control handles, other owners' views and branch comparisons outside actor data. Treat fingerprints strictly as audit metadata and exclude them from all network inputs. A privileged host can additionally export all physical state. Run it with trusted inputs only.

- `reset`, `load`, `restore`, `fork` and `step` issue a fresh `frame`, with active `players`, `turn`, elapsed `days`, scheduled `turnDays` and `daysPerYear`. Active players have residents or surviving linked hunters. Re-read this roster after fission. Only step resolves time. Store its `duration` alongside the opening decision even when the next turn's duration changes.
- `observe` and `project` require a current `frame` and active `player`. Observation graph kinds are numeric codes. Project takes a single `plan` and returns rough conditional bands. No submitted peer action, grant or next-state oracle is available. Repeat these queries without advancing simulator or learner time.
- `step` requires a nonempty string `nonce` and complete simultaneous coverage. Every active player belongs to `native` or supplies `orders`, `plans` or both. The latter two are maps of decimal player IDs to lists. Native AI retains internal proposal metadata and decision traces. A byte-identical retry of the most recent successful step returns its cached reply. Reusing that frame and nonce with a changed line fails. Other stale frames fail. Retries after a process crash require a retained checkpoint and input log.
- Simulation DTOs use PascalCase fields and named enum strings. `orders` contains ordinary and policy orders. Use `plans` for each controlled, resident, economy-enabled camp. Move and Dispatch are exclusive camp actions. They retain staffing and suppress stored automatic workforce planning. A manually controlled player zero participates in ordinary trade under the usual economy, contact and stock rules. Native player zero keeps the original exemption. Each plan names `Camp`, an `Intent` with explicit workforce choices, `Idle` and ordered `Work` rows. Null `Grounds` or `Extraction` delegates selection. An empty list abstains. The simulator validates labor, tech and competition. A rejected order aborts the batch before resolution.
- Optional `hunts` maps manually controlled hunter IDs to modes. Hunt defaults to `NamedOnly`. Move and NoOp default to `Abstain` and permit `Opportunistic`. Omitting a controlled hunter means NoOp and Abstain. Fish, Reintegrate and Prospect preclude hunting. Native owners retain their own behavior.
- `receipts`, `orderReceipts`, `huntReceipts` and `fishingReceipts` map manual player IDs to lists. Order evidence includes the final tile when the entity survives and whether economic automation ran. Store original requests separately. The committed work and realized outcomes cannot reconstruct the probability of a sampled action.

## Replay

`capture` pins the current immutable save bytes under a process-local `snapshot` handle. Use `fork` or `restore` with that handle to make a new current frame, leaving the image intact. Pin the active tip before switching to another branch if you need to return. Release pins via `drop` with `snapshot`. Parent and children share no live world or planning cache. Identical initial snapshots preserve the simulator's keyed random streams. Roll each branch forward with its own policy state and actions, accumulating actual duration in physical years.

With `--privileged`, `critic` accepts `frame` and returns a global settlement view and authoritative world fingerprint. `history` takes `frame` and `turn` and returns a committed summary. `save` takes `frame` and returns a portable `checkpoint`. `load` takes that string and validates version, producing assembly and SHA-256 before native SaveCodec decoding. The checksum detects accidental corruption. It provides no authentication. Checkpoints contain the simulator and committed history only. For historical intervention retain the opening checkpoint, build, action lines, owner receipts, learner memory and policy versions separately. Replace frame handles when replaying. Compare receipt rows and world fingerprints. Generated timing metadata can differ across resets.

## Cost and limits

Capture and drop take expected constant time. Each distinct pinned root retains one compressed world. Restore decodes one world. A commit decodes a private world, resolves, saves, then decodes the new read view before publication. Cost includes all tiles and retained history on each step. Repeated observations reuse a boundary planning index. JSON encoding scales with emitted records. This correctness path has no high-throughput claim. Measure cold and warm query time, serialized bytes, commit latency and peak memory at increasing map sizes and history lengths before using this transport for scale experiments.

The self-test runs real JSON requests, replay and rollback checks, verifies privilege denial and compares generated profiles against uninterrupted native turns. No training runs.

## Measure the reference observation path

Run `dotnet Tools/DecisionHost/bin/Release/net8.0/DecisionHost.dll --measure` for a one-village warmup and three synthetic sweeps. Each sweep builds one shared planning index, projects all 64 owners in order and converts each view to an independent UTF-8 byte array. It reports aggregate counts, payload bytes, managed allocation, clock times and process peak working set. The peak includes prior sweeps. These are cultivated villages with known irrigation and short routes on a uniform grid. Generation, save/restore, actual resolution, framing, pipe transfer, Python conversion and model inference are outside the timed sweep. See the [profile and measurement notes](../../Docs/DecisionInterface/Direct_Elder_v1.md).

## Three-Graph Elder projection

The JSON session protocol stays at 1. The public observation is now 1.1. Use the matching Python decoder, which accepts both 1.0 and 1.1. Older strict decoders reject 1.1.

* Directed visible-neighbor edges carry the HexMap direction from 0 through 5. They wrap with the map. Remembered tiles acquire no new connectivity.
* An owner sees the already committed valuation curves on its own active goods. A curve has exponential terms or explicit band endpoints and prices. One Clothing curve links to both Cloth and AnimalFabric. A missing curve leaves the provisional valuation private. A proposed schedule cannot change the opening handshake. The next direct plan must republish terms to continue them.
* A trade receipt can link to its goods and an already known contact. No new partner, inventory, rival schedule, pending order or ranking is revealed. Native eligibility, consent, transport, matching and payment remain authoritative. This projection adds no bilateral transfer verb.
* Only the privileged coordinator may query the opening society, parent, population and QoL through `critic` or the closed interval's demographic report through `history`. Join by camp in the opening frame. Integrate person-years once. Reported QoL is an interval proxy. Never train on the world fingerprint or pass this stream to an actor.

The read path adds work proportional to visible adjacency, active goods, published bands and matching receipt links. History already scans the last turn. Private summaries cost one pass over camps or reported outcomes. There is no per-year loop, save change or gameplay change. Multisettlement scale still depends on JSON materialization and global scans.

On .NET 8 the self-test passes 74 checks including schedule visibility, mutation isolation, shared curves, disabled Food, save/restore and next-boundary publication. The five Elder suites in the headless runner also pass. No new claim about trade prices increasing welfare or guaranteeing fulfillment follows from the schedule test.
