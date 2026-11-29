# Neolithic access, netmaking and dairying

Implementation on PR #53 (`035e159`), following its 28 November request.

The subsequent [native playthrough audit](NeolithicSubsistencePlaythrough.md)
measures five matched worlds over 2,000 years. It finds organic technique use,
a native Netmaking labor-efficiency regression and no reachable visitor grazing
under the original settlement/forage radii. The [revision playthroughs](NeolithicSubsistenceRevision.md) test the subsequent camp-spacing, crew-attribution and crafting changes. These findings qualify the controlled
fixtures below. The two experimental presets now enable resident Fishing and
its corrected aquatic-pressure prerequisite; general-opening defaults stay off.

## Abstraction and authority

Tiles retain the only physical fish and edible-biomass stocks. Sparse recognized
claims and carried home/common credits are rights, never inventories. Domestic
animals remain owned by their camps. Existing field/fishery operators maintain
capital; neither was a general territorial authority. This slice adds one
recognized village per tile/resource, retaining an eligible incumbent, otherwise
choosing the nearest village with camp ID as the final recognition tie-break.
Recognition is separate from proportional harvest allocation.

Pasture is radius-one traversable land; waters are adjacent harvestable water
and the village's selected resident fishing grounds. Departed or dead villages
lose recognition. A village's separate fish/pasture percentages reserve home
rights; the remainder is one common allowance across its whole territory,
shared by visitors and home demand exceeding its reservation. Unclaimed sites
are open. Wild animals have no political entitlement and remain physical
competitors. Crop/wild/forage accounting is unchanged.

Turn boundaries remain authoritative. Initial stock is assigned rights once;
unspent rights carry forward. Positive stock changes and realized net renewal add rights in proportion to
the reservation. A bounded search (one upper probe and at most 24 bisections)
uses the existing pure ecology forecast to ensure credited in-horizon renewal
does not exceed actual recharge minus overflow under the allowed requests.
Gross potential forcing is only the search bound; granting it directly could
spend reserved opening stock that never actually regrows. If opening rights
already fund the plan, the renewal search is skipped. There is no per-turn quota
reset. Closing credits are bounded by the remaining physical stock, so overflow
cannot be banked forever. Changing the reservation deliberately redistributes
existing stock rights. Legacy harvest-first land renews rights at Close;
annual land and fish can use their existing horizon renewal during the turn.
These are rights to the kernel's harvestable flow, not independent fish or
pasture regeneration. The ecology kernel still commits each tile once.

Allocation uses locally feasible proportional demands, then territory-wide
home/common budgets, followed by the same physical kernel. Deliberate overuse
keeps its feasible request but receives no extra physical stock. Breaches are
attributed from actual receipts over the lawful allocation. Detection requires
both the harvesting tile and the responsible visitor's camp to be visible to
the claimant at the opening boundary. This conservative identity rule does not
reveal private foreign herd ownership. Only the actor and observing claimant
receive the event; foreign planning requests and authorization amounts are
redacted from the claimant view. Bounded grievance memory has no diplomatic response.

Netmaking upgrades equipped Fishing Tool productivity. In this profile fishing
gear is a Weaver recipe with plant-fiber feedstock, wood, stone and craft labor;
the existing tool service wear funds upkeep. Useful weaving while fishing
advances Netmaking. Dairying extends the existing Animal Product receipt for
eligible living goats/cattle/camels/horses. A reserved portion of Herder time
performs milking, and additional forage is charged through ordinary herd
claims. Useful nourished managed animal production advances the technology.
Agricultural societies use the same secondary subsistence/craft discovery paths.

## Scaling and validation

For C villages, T recognized/active local tiles and D demands, preparation uses
local radius-one/selected-ground neighborhoods and dictionaries,
O((C + T + D) log(C + T + D)) work and O(C + T + D) transient storage.
The logarithmic factor covers canonical sorting; visibility is cached by player
and automatic policy reuses the phase receipt index. Bounded tile forecasts add a constant number of analytical kernel
evaluations; there are no year, population, map-area or history-length loops.
The same work-count bounds apply at mature empire and RL scales; constants and
allocations still matter and are measured below. Observation schema adds
filtered claims/outcomes and ordinary economic controls; the reward and ML
architecture do not change. Compatibility is an optional null settings block.

The `SubsistenceChecks` suite passes 219 assertions: fish and pasture both cover
100 stock / 70% home / two visitors requesting 20 => 15 each; zero, closed and
unclaimed access; unused home rights; territory sharing and incumbency; actual
breaches, attribution and hidden-visitor privacy; finite-stock conservation;
unchanged-policy cadence; renewing-stock credit backing; exact save continuation;
pure observations and Prepare; scalar versus reversed four-worker replay; ordinary
action validation; useful craft/animal discovery at Close; and fixed-target output.
The stock-backed ledger prevents cadence from recreating access rights. It does
not promise identical ecological endpoints when different decision boundaries
change the existing seasonal/horizon ecology and production model.

Netmaking: two equipped Fishers yield 11.7 versus 7.8 without the technique,
and match three ordinary equipped Fishers; bare workers gain nothing. Actual
production debits fiber and craft work. Dairying: the fixed target is 81.11 food
from 20 animals/eight Herders; 14 animals/seven dairy Herders deliver 85.17,
including 1.4 milking worker-years and zero slaughter in both arms. This is a
labor-saving witness, not a claim that slaughter was reduced from a positive rate.

### Controlled mixed playthrough

Three neighboring villages combine Cultivation, resident Fishing, managed herds,
Plough/Irrigation and PR #53 civic feedback/cooperation. The comparison uses the
same developed synthetic geography and manual workforce through ordinary
`TurnPlanner.Prepare` and `TurnResolver.Resolve`. Seeds 11/23/47 are deterministic
replay variants, not three independently generated worlds. Four arms run eight
one-year turns each plus exact save continuation. The table gives seed 11 totals
and ending stocks; complete per-turn output and all variants are in the
[machine-readable evidence](Experiments/NeolithicSubsistence-20261129-summary.json).

| Measure | Open | 70% reserved | Reserved + visitor overuse | Reserved + techniques |
|---|---:|---:|---:|---:|
| Realized fish | 2635.18 | 1828.69 | 2642.18 | 2559.64 |
| Realized forage | 811.11 | 811.11 | 811.11 | 932.78 |
| Visitor fish | 2537.16 | 893.05 | 2543.24 | 1013.81 |
| Visitor forage | 253.79 | 253.80 | 253.79 | 291.78 |
| Animal food | 3244.44 | 3244.44 | 3244.44 | 4866.67 |
| Dairy portion of animal food | 0 | 0 | 0 | 1622.22 |
| Milking worker-years | 0 | 0 | 0 | 80 |
| Slaughter | 0 | 0 | 0 | 0 |
| Ending fish | 0.66 | 251.18 | 0.44 | 73.94 |
| Ending claimed pasture biomass | 32841.46 | 33098.37 | 32841.26 | 32893.34 |
| Observed excess / ending grievance amount | 0 | 0 | 1382.68 | 0 |

All arms end at 360 residents. Fixed assignments are 40 Fishers and 50 Herders
across the three villages; the technique arm includes milking within those Herders.
Pasture is abundant in this fixture, so access differences do not constrain its
forage; the focused scarce-pasture witnesses independently exercise that limit.
Opening fields, technologies, gear and herds are controlled assumptions. Organic
village emergence, long natural-world balance and autonomous policy optimization
are not established by these comparisons.

### Preparation cost

The synthetic scale harness supplies already prepared local demands and measures
recognition, indexed visibility, actual ecological capacity previews and rights
allocation only. It does not measure whole-world planning/resolution or training.
Two demands per village cover 80/320/10,000 villages and 560/2,240/70,000 recognized
local sites. Each active site needs one preview with sufficient opening rights,
or at most 26 previews under deliberately extreme renewable scarcity. Both
one-year and 2,000-year horizons have identical work counts.

| Villages | Opening-rights time, 1y / 2000y | Renewable stress time, 1y / 2000y | Allocated bytes, opening / renewable |
|---:|---:|---:|---:|
| 80 | 125.02 / 4.79 ms | 46.42 / 39.52 ms | 1.96 / 9.84 MB |
| 320 | 20.88 / 28.65 ms | 152.56 / 167.33 ms | 7.87 / 39.42 MB |
| 10000 | 520.11 / 303.21 ms | 1132.37 / 1098.67 ms | 243.14 / 1229.22 MB |

These are single Release observations including first-case JIT, not statistical
throughput claims. Allocations are cumulative thread allocations, not resident
memory. The high renewable-stress allocation at 10,000 villages is a remaining
cost to profile before large RL batches; the implementation adds no elapsed-year
loop, background policy loop or new reward architecture.

### Reproduction and remaining checks

With .NET 8 on PATH, from the repository root:

```sh
dotnet build -c Release Tools/Headless/Anthropocene.Headless.csproj
dotnet Tools/Headless/bin/Release/net8.0/Anthropocene.Headless.dll --subsistence-only
dotnet Tools/Headless/bin/Release/net8.0/Anthropocene.Headless.dll --subsistence-playthrough=TestResults/SubsistenceFinal
dotnet Tools/Headless/bin/Release/net8.0/Anthropocene.Headless.dll --subsistence-scale
dotnet Tools/Headless/bin/Release/net8.0/Anthropocene.Headless.dll --seeds=0 --jobs=3 --only=AnnualLandFoodChecks,CivicCooperationChecks,CivicGovernanceChecks,FishingResourceChecks,FishingEconomyChecks,FishingStateChecks,FishingObservationChecks,PastoralCraftChecks,HerdLabourChecks,PlanningDraftChecks,AgentContractChecks,SaveCodecChecks,DemographicStructureChecks,ContactKnowledgeChecks,DemographyChecks,EconomicTransitionChecks,HousingMaterialRecipeChecks
python Tools/Docs/Check-CurrentContract.py
git diff --check
```

The 17 named existing regression suites pass; counts are in the evidence file.
The build has five pre-existing unassigned-field warnings. The new UI exposes
separate reservation sliders, automatic policy, deliberate visitor overuse,
visible recognition, realized/authorized receipts and dairy work/food. Unity
import/compilation and interactive UI checks remain unverified: this Linux
workspace has no Unity editor. Diplomacy, retaliation and war are outside this
slice. New state is additive optional save metadata; absent settings preserve the
old behavior, and general-opening defaults are unchanged. Experimental presets
enable the feature. Observation schema 25 exposes visible recognition and only
owned or observed receipts, never internal rights balances or hidden foreign
herd ownership.

### Camp proximity and witnessed fishing revision (PR54)

The revised experimental profiles permit mobile camps on any unoccupied land
site, including next to a village. Villages retain `MinimumCampSpacing` (three).
Relocation abandons village status, so placement and movement masks use the
mobile distance. Village promotion is a Close decision: an indexed set of
existing villages plus earlier promotions in camp-ID order blocks promotion
inside the village distance. Existing village status is not revoked. Fission
founds mobile camps and uses the same mobile spacing, including simultaneous
proposals. No extra sub-turn clock or ecological integration is introduced.

Authoritative state remains camp position/status and saved settings. The three
revision switches default false when absent, preserving old saves and allowing
matched native continuations. New experimental profiles enable them. Placement
and promotion use sparse tile occupancy and bounded map neighborhoods: O(C R²)
for camps C and configured radius R, with canonical conflict handling; no work
scales with population or turn duration. The existing movement observation gains
the effective mobile distance (schema 26), so AI/RL masks match the resolver.

A fishing party on a tile visible to the claimant identifies its source
settlement through its actual catch receipt. The claimant need not also see its
home. Zero-catch attempts, hidden grounds, foreign requested/authorized amounts,
and private herd ownership remain hidden. Detection creates the existing bounded
grievance; it does not itself add sanctions or change resource ownership.
Validation covers movement, fission, promotion, visibility/redaction, recipe
conservation and save replay, followed by matched native AI playthroughs with
separate spacing, detection and crafting arms and the combined revision.

`EfficientNetCrafting` retains weaving and shared tool coverage, but changes a
unit's recipe from 0.5 to 0.25 fiber-equivalents, one to half a unit each of Stone
and Wood, and 1.0 to 1.25 times the ordinary fishing-gear craft rate. These are
multipliers on the existing configured rates; fiber still consumes typed plant
input. The forecast reads the recipe's actual plant requirement, so reserve and
manufacturing accounting use the same debit as production. Equipped catch and
net wear are unchanged. Civic circumscription uses the effective mobile spacing
when evaluating legally available exit sites.
