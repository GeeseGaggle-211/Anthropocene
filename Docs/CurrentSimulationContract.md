# Current simulation contract index

## Hunter scouting, prospecting, and expeditions (#11)

[HunterExpeditions.md](HunterExpeditions.md) defines spatial `Hunter` scouting
and prospecting (`OrderKind.Prospect`, permanent Copper-ready `MaterialKnowledge`,
physical-year decaying `SurveyMemory`, Pottery carry endurance) paired with
analytical turn-horizon `Perform Expedition` extraction for discovered distant
Stone, Clay, and Wood. Distant extraction uses ruggedness-weighted known-tile
routes, escrowed post-meal food provisions, crew labor and water shifts, and a
three-step material barrier with proportional finite-stock contention after
local radius-one gathering. Experimental profiles (`CivicGovernanceOpeningConfig.json`,
`AnnualLandFoodOpeningConfig.json`) enable optional `Expeditions` settings;
general `OpeningConfig.json` and older saves leave it absent/disabled.
Observation schema **32** adds owner-only `InformationNeeds`,
`DiscoveredDistantSources`, `SurveyedTiles`, `ExpeditionPolicy`, legal
`ExpeditionSites`, and `ExpeditionReports`. See
[controlled and native validation](HunterExpeditionsPlaythroughs.md) and
`ExpeditionChecks` (`--expeditions-only`).

## Livestock exchange and traction (#56)

[LivestockTraction.md](LivestockTraction.md) defines conserved Close delivery of
owned animals, typed food payment/refund, and funded cattle/Plough field service.
Care, feed, water, tools and competing animal uses bound the service; the human
Plough path remains. Experimental profiles enable optional `Livestock` settings.
Observation schema **31** carries owner controls and bilateral receipts. See
[controlled and native validation](LivestockTractionPlaythroughs.md).

## Seasonal herding (#55)

[SeasonalPasture.md](SeasonalPasture.md) defines recurring home/remote herd exposure,
charged travel and crew water, paid host consent and shared physical forage.
Experimental profiles enable optional `Pastures`; old saves remain disabled.
Observation schema **30** adds owner policy and bilateral terms/receipts, with
foreign staffing redacted. [Validation](SeasonalPasturePlaythroughs.md) includes
home/open/paid comparisons and matched native 80-founder playthroughs.

## River-connected lake weirs (#58)

[WeirCapital.md](WeirCapital.md) defines the optional `Weirs` block: paid Builder
construction/repair, useful lake-fishing discovery, fixed owned ground capacity
and bounded tending efficiency. Existing lake stocks and home/common claims are
unchanged. Experimental profiles enable it; absent settings remain off.
Observation schema **29** adds owner-only weir capacity to known fishing grounds.
[Native evidence](WeirCapitalPlaythroughs.md): three matched 80-founder pairs
pass, with zero eligible resident fishing, no adoption and unchanged demographic
outcomes. This does not establish organic weir use or fix the migration forecast.

## Kiln capital (#57)

[KilnCapital.md](KilnCapital.md) defines optional fixed kiln capacity, Builder
investment, useful Potter discovery and fuel-paid firing. Experimental profiles
provide `Kilns`; absent settings keep older worlds unchanged. Observation schema
28 adds owner-only usable capacity. Kiln-fired and ordinary Pots share the same
storage target and inventory; #4's capacity and depreciation are unchanged.
[Six native 80-founder runs](KilnCapitalPlaythroughs.md) demonstrate AI investment
and lower pottery labor per Pot, with mixed population effects. The
[starvation audit](KilnStarvationDiagnosis.md) identifies a pre-existing shared-food
forecast defect in immigration, corrected by [the shared-food fix](SharedRelocationFood.md).
The [implementation sequence](NeolithicIssues55-58Plan.md) records the complete stack.

## Food preservation (November 2026)

[Food preservation](FoodPreservation.md) adds optional village discovery from
actual food handling, pottery supply and food/reserve pressure or harvest surplus.
Learned preservation doubles food storage per pot and halves per-step fishing
distance losses at full village pottery coverage, composing with Sailing.
`SimulationConfig.Preservation` is null by default and in older saves; the
native harness enables it with `--preservation`. Discovery commits at Close;
range, ecology and catch per Fisher ceilings are unchanged. Shared goods
storage retains its physical volume and converts food through learned density.
The six matched native Archipelagos playthroughs show natural acquisition in
119 endpoint settlements, population −0.0152%, pot stock −23.4486% and stored
food +0.6911%. All 78 engine suites and 42 final focused preservation assertions
pass; Unity presentation remains unverified.

## Neolithic subsistence claims and techniques (November 2026)

The follow-up to [PR #53's request](https://github.com/GeeseGaggle-211/Anthropocene/pull/53#issuecomment-7247384206)
is defined in [NeolithicSubsistence.md](NeolithicSubsistence.md). The optional
`Subsistence` block enables recognized fishing/pasture claims, carried home/common
rights, proportional fish/grazing scarcity, observable deliberate overuse,
Netmaking and Dairying. Annual-land-food and civic experimental profiles enable
it; general opening and older saves leave it disabled. Observation schema **29**
includes filtered claims, receipts, ordinary economy controls and effective mobile-camp spacing. Physical stocks,
ownership, crop/wild/forage accounting and the authoritative turn boundary remain
shared with the existing systems. This supersedes stable-ID priority only for
feature-enabled aquatic food and edible grazing biomass.
[Native playthrough findings](NeolithicSubsistencePlaythrough.md) distinguish
organic discovery/production from the unfulfilled native net labor advantage and
the original missing grazing encounters. The revised experimental profiles permit adjacent mobile camps, retain three-tile village spacing at promotion, identify visible fishing parties through actual catch, and use the more efficient net recipe. The three revision flags default false in older saves; see the linked design and revision playthrough evidence.
The [80-founder native audit](NeolithicSubsistence80Tribes.md) starts these rules
at turn one on Standard Continents worlds. It distinguishes the much larger
settlement-expansion effect from the earlier four-founder, mature-checkpoint
results, and records actual permission, crafting and scale evidence.

[Camp growth mobility](CampGrowthMobility.md) adds an optional, fog-filtered
two-step comparison of shared land, herd headroom, development and relocation
costs. `Subsistence.GrowthAwareCampMobility` is opt-in, including in experimental
profiles; absent saved switches retain the prior policy. Observation schema 29
exposes the same prospects to AI/RL. [Eight native playthroughs](CampGrowthMobilityValidation.md)
show fewer immediate return trips but 19.37% less population across the three
fresh pairs, with persistent clustering. This is an experimental decision model,
not a demonstrated expansion fix. Village spacing and physical demography are unchanged.

This index separates approved architecture from calibration evidence and work
that remains open. The integration baseline is `c519cd4f1d35520bb0788171f8fb3e9c851a6dcf`;
issues #26 and #28 are implemented at `5e34e7f`. The completed
[#33 craft audit](NeolithicCraftValidation.md) and
[integration measurements](Issues26-28-33-35Validation.md) record the tested
cohorts and unresolved policy outcomes for `features/neolithic-agricultural`.
Implementation evidence is not itself a new design approval. The index is a navigation
and conflict-resolution aid. The linked normative documents and accepted issue
contracts remain the rule sources.

## Opt-in annual land food (November 2026)

[AnnualLandFood.md](AnnualLandFood.md) defines the experimental
`AnnualLandFoodEnabled` mode and `AnnualLandFoodOpeningConfig.json`. Cultivated
renewal supplies finite harvest claims during the horizon; unmet demand draws
from the slower natural reserve, with analytical depletion and same-turn shortage.
Four annual-mean profiles replace the harvest-first boundary in this mode only.
Physical demography continues to debit actual person-years. Forecasts, planner
availability, passive recovery, capacities and invariants share the same model.
The follow-up [headless civic playthrough](CivicPlaythrough.md) compares both
models from civic onset, including civic divergence and irrigation eligibility
versus actual water delivery.
The saved flag defaults false, including in old saves; observation layouts and
the shipped opening remain unchanged. Validation: `AnnualLandFoodChecks`
(`--annual-land-food-only`) and the matched continuation experiment in that document.

## Opt-in civic governance (November 2026)

[CivicGovernance.md](CivicGovernance.md) implements the opt-in civic and
governance system for crowding beyond the ~1,000-resident Plough/irrigation
ceiling. Each village has a continuous Complexity x Stratification state that
relaxes toward an environmental attractor, steered by player policy. The experimental
profiles now enable bounded positive stratification feedback (CivicGovernance.md,
Choice #2): established leans reinforce themselves, while sufficiently changed
circumstances can reverse them. The saved strength defaults to zero for old worlds. Section 8 adds opt-in
cooperative institutions: bounded partner memory, confirmed relocation outcomes,
and nine owner-local policy comparisons. The new flag defaults false in old
saves; experimental profiles enable it. Observation schema 24 exports the
owner-only policy alternatives. Civic
capital and Stewards reduce crowding mortality (Phase 1, toward ~3,000), and
watered sanitation from Tier 3B reduces disease mortality (Phase 2, 5,000-10,000).
Sanitation water is a Tier-2 claim placed after drinking and herd water and
before irrigation. Composite QoL never enters physical birth or death rates.
`SimulationConfig.Civic` is null by default, so existing profiles, saves and
RL layouts are unchanged. Its section 6 records the measured gates.
[CivicGovernanceSweepReport.md](CivicGovernanceSweepReport.md) is the matched
5-world sweep. Phase 1 lifts the cap to 3,000-3,850. Phase 2 reaches 3,900-4,700,
at the original 1,000-year endpoint. The follow-up
[CivicIrrigationTrajectoryAudit.md](CivicIrrigationTrajectoryAudit.md) supersedes
the permanent farmland-ceiling interpretation: normal 2,000-year continuations
reach 6,937–8,130 in the largest endpoint villages, but freezing turn duration
after year 1,000 leaves them at 3,982–4,468. Fixed-claim probes identify the
harvest-first land boundary as a source of this calendar dependence. Irrigation
requests execute fully; observed local opportunities and early cultivation gates
explain sparse new adoption. No gameplay tuning accompanies the audit.

## Opt-in Plough and Elder irrigation (November 2026)

[AgriculturalTechnology.md](AgriculturalTechnology.md) implements the approved
Plough/Farm Tools and paid Elder irrigation contract using the versioned smoothed
calendar. It defines construction/continuity reservations, finite water,
persistent river-fed soil development, appended work IDs and optional save
records. [AgriculturalTechnologyValidation.md](AgriculturalTechnologyValidation.md)
separates measured smoothed-calendar evidence from numerical fixtures and
unperformed Unity interaction checks. Existing profiles, saves, RL observation
and action layouts, and demographic laws retain their prior behavior.

[ConstructionFix80.md](ConstructionFix80.md) records the subsequent construction
corrections and three Standard/80-tribe, 1,600-year smoothed-calendar reruns. The
generic paid-tool allowance correction applies to DemandControl production;
the agricultural technology effects remain opt-in. [SavePersistence.md](SavePersistence.md)
records the subsequent streaming codec and native large-save recovery. Unity
interaction acceptance remains open.

## Fishing Unity and opt-in Sailing (6 November 2026)

[NeolithicFishingUnityCompletion.md](NeolithicFishingUnityCompletion.md) records
shared human/AI economy control, the owner-only fishing inspector, the named
validation profile, a reproduced incumbent-selection correctness defect and
current regression evidence. General resident Fishing remains off. The profile
also enables `NeolithicSailingEnabled` (absent saves: false): useful Weaver work
with actual watercraft activity advances the shared craft mastery track at
Close. Sailing extends the water graph to five steps at 0.90 retention, with at
most one terminal Ocean ground and no offshore capital or village credit.
These explicit user-requested effects supersede earlier Sailing deferral prose;
Kiln remains deferred; Plough and Irrigation are implemented by the separate
agricultural technology integration above. PR47 records the accepted Fishing
balance investigation; native Unity verification remains unperformed.

[Sailing/subsistence integration](SailingSubsistenceIntegration.md) combines
PR47 with PR54 above PR53. It retains the existing profile gates and compares
native 80-founder Sailing-off/on worlds with growth-aware camp planning enabled
in both. PR47's ground-selection and material-labor corrections are common to
both arms, so they are not attributed to Sailing.
The [Archipelagos follow-up](SailingArchipelagosValidation.md) adds three matched
80-founder pairs with substantially more fishing villages: population
−0.071%, resident fish +0.510%, and little civic distribution change. These
three paired seeds leave native distance-four/five catches unexercised; no
production calibration or feature defaults change.

## Physical altitude for new worlds (6 November 2026)

The subsequent user-authorized generation-16 change makes boundary rivers carve
the saved terrain, reconciles raw-corner and tile-drainage descent, and removes
a larger fraction of ancient uplift at its outer margins. Climate/ecology and
resource placement follow the final heights. Older saves retain their generated
terrain. [DrainageTerrain.md](DrainageTerrain.md) is the current erosion contract,
including fixed-water bank grading, scaling, compatibility and measured limits.

The PR 45 generation-15 change, authorized on 6 November 2026, gives new worlds
a physical altitude scale of 12,000 metres per normalized height unit and
6.5 C/km cooling. Final hydrological height corrections precede ecology; old
saves keep their existing heights and profiles in legacy altitude mode.
[TerrainClimateAudit.md](TerrainClimateAudit.md) records the abstraction,
compatibility, habitat changes and scale evidence. The later erosion contract
supersedes its open river/dissection items; persistent snow cover remains open.

## Field contact and Husbandry (6 November 2026)

[FieldDomestication.md](FieldDomestication.md) records the user-approved #12
agricultural route: one eligible wild herd per village within twelve traversable-land
steps, binary species affinity for goats, wild cattle, camels and horses,
q-weighted attraction inside existing movement rules, and six consecutive peaceful
contact turns within six traversable-land steps. Player vision remains unchanged. Close converts
existing animals and unlocks Husbandry; normal managed production begins next
turn, including when Husbandry was already known. The matched five/six-turn
and old-range sweeps, legacy save behavior, species review and ecological limitations are
recorded there. This supersedes #12's historical "do not implement yet" gate
for these approved decisions only.

## Unified social relocation candidate (15 October 2026)

The feature branch rooted at demographic revision `bcf7f214` implements the
[v0.2 unified social-relocation contract](UnifiedSocialRelocationContract-v0.2.md).
For `PhysicalMortalityV1`, immigration, crowding fission and distress fission now
share one cached physical-service counterfactual. It forecasts realizable food,
clothing and shelter from retained workforce, stocks, infrastructure, trade and
the existing physical hazards; last-turn food/clothing satisfaction is not future
production capacity. The common admission rule checks movers, source stayers,
receiver incumbents and population-weighted experienced welfare. There is no
instantaneous net-growth veto. The neutral future-employment provider has zero
weight and creates no world state, reward or observation field.

Shared terrestrial-food relocation forecasts are enabled in the annual-land-food
and civic opening profiles. Absent saved `SharedRelocationFoodEnabled` remains
false. The pure local shared-stock bound, uncertainty policy, joint revalidation
and validation are described in [SharedRelocationFood.md](SharedRelocationFood.md).

QoL itself is unchanged and remains the experienced-welfare/economic/RL signal.
It does not determine births or deaths. Close-phase transfers conserve typed food,
workforce, demographic ledgers, histories, portable goods and herds; receiving
population enters the real economy and physical demography on the following turn.
Final immigration revalidation indexes population, provisions, workforce and
opportunities by endpoint, caches marginal forecasts and retries only flows
incident to a rejected batch (including overlapping food catchments when the
shared-food check is enabled). Physical-v1 fission's pre-site bound uses an exact
source envelope plus an optimistic full-service daughter; it does not read
historical coverage, and `FissionSearchFraction` only lowers that valid upper-
bound request threshold.
Old saves selecting `LegacyQoLNetGrowth` retain the exact former QoL-only social
law. Existing saves already selecting `PhysicalMortalityV1` use this feature
branch's unified social law; no second persisted selector provides old physical
decision parity. Where the older WP10a/WP10b summaries below conflict, they
describe the legacy path, not the Physical-v1 decision authority. Implementation
and current NO-GO evidence are in
[UnifiedSocialRelocationImplementation-v0.2.md](UnifiedSocialRelocationImplementation-v0.2.md)
and [UnifiedSocialRelocationValidation-v0.2.md](UnifiedSocialRelocationValidation-v0.2.md).

The follow-on [HV1/HV2 candidate](HerdValuationValidation.md) replaces the
opt-in herd ladder's one-turn yield/established-farmer shortcut with annualized
keep-minus-slaughter capital value and local marginal alternatives. Defaults
and calibration remain unchanged. External range grounding, the capital-life
cap/growth discrepancy, calibration acceptance and surplus-herd fission remain
open; historical herd-labour measurements below are baseline evidence.

The working candidate on `features/herd-ecology-retention` retains
the [biomass-first and finite-horizon corrections](HerdEcologyCorrectionProposal.md).
Following the [planner and crop-moisture audit](AgricultureMoisturePlannerAudit.md),
the user authorized the crop-only moisture response and identified planner
corrections on 1 October 2026. [CropHerdBalanceValidation.md](CropHerdBalanceValidation.md)
records the implementation, five paired worlds through 25/50 turns, matched
performance regressions, and remaining under-herding. New worlds use local
soil suitability `min(1, (Moisture/.50)^2)` for crop accessibility and managed
renewal, with the farmer bonus proportional to the crop share. Fission
support uses obtainable food without assuming unbuilt daughter fields.
Older saves missing these settings retain neutral suitability and the legacy
flat harvesting/fission rules. This is measured branch behavior, not a claim
that pastoral balance is complete.

The subsequent [pastoral planner follow-up](PastoralPlannerAudit.md) confirms
remaining spare-field-allocation and protected-inventory valuation discrepancies
in the corrected source, with a matched C1 replay and disclosed sensitivities.
The user authorized the [shared allocation design](PastoralPlannerCorrectionDesign.md)
on 2 October 2026. The opt-in implementation and matched 25/50-turn evidence
are in [SharedAllocationValidation.md](SharedAllocationValidation.md).
`SharedCropHerdAllocationEnabled=false` preserves the corrected control;
the enabled Value planner shares food accounting, prices future work and
compares reduced field operation with bounded herd alternatives. This does
not authorize changes to animal yields or fertile-land benchmarks.

## Authority classes

| Class | Meaning |
| --- | --- |
| Approved architecture | Current explicit user decisions, the engineering doctrine and the normative `TurnResolutionPasses.md` boundaries. An issue contract applies subject to explicit supersession; closed status alone is not design approval. |
| Shipped calibration | New-world configuration value and measured gameplay choice. Values can be changed by later calibration; they are not universal constants. |
| Inherited behavior | Compatibility or historical save behavior retained for existing worlds. It does not imply that old tuning is current. |
| Diagnostic evidence | Measurements from a stated revision, config, cohort and horizon. Evidence informs decisions but does not itself approve a rule. |
| Deferred / unresolved | No implementation rule is authorized yet. Keep the linked issue visible; do not fill the gap by extrapolation. |

## Rule traceability

| Topic / class | Intended current rule | Current implementation | Authority / section | Implementing revision / verified snapshot | Relevant check | Historical predecessor | Open discrepancy / ticket |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Turn and ecology horizon — approved architecture | One simultaneous player turn is one analytical horizon. The four seasonal profiles force the equations; they are not authoritative economic ticks. Work must remain bounded in elapsed duration. | Prepared prior-world orders and cohorts feed one resolution; active land integrates once with analytical seasonal composition. | [TurnResolutionPasses.md](TurnResolutionPasses.md), “Duration and work bound”; [EcologyFoundation.md](EcologyFoundation.md), recovery / turn sections | `44e30c3`; recovery parity `19cd328`/`c519cd4` | `--horizon-only`; `--issue27-ecology-only` | Seasonal segment stepping and 90-day turn prose are historical. | #29 remains open for cross-era harvest cadence. #26 forecast valuation and #28 physical reserve units are implemented at `5e34e7f`; both tickets remain open for review. |
| Demographic cohort — approved architecture | Consumption, reserve, growth, goods and QoL denominators use the prepared prior resident cohort. Births commit after production, needs and storage; they do not fund their own turn. | Prepared needs are computed before resolution; births are applied at the boundary. | [TurnResolutionPasses.md](TurnResolutionPasses.md), preparation and commit boundaries; [EcologyFoundation.md](EcologyFoundation.md), food allocation | `6ac3e69` | `--horizon-only`; `--economy-only`; `--issue26-forecast-only` | Issue #2's historical post-growth recipe exception is superseded: `TurnNeeds.Production`, feedstock, clothing, meals and growth budgeting all use the locked prior cohort. | #26 forecast valuation is implemented at `5e34e7f`; #31 distinguishes first breakthrough from later discoveries. |
| Tile claims / contested resources — approved architecture with open allocation policy | Current integrator evaluates all claims against shared finite tile ledgers and commits canonical results. This implementation detail does not decide whether entity-ID order is the intended entitlement policy. | Tile integration aggregates claims; outputs commit in tile order. | [TurnResolutionPasses.md](TurnResolutionPasses.md), shared tile ledger | `44e30c3` (shared horizon ledger) | `--issue27-ecology-only`; replay checks | Earlier individual-claim debits are superseded by the shared ledger. | #34 explicitly open: entitlement policy remains unresolved. |
| LandCondition — approved current scope | Current gathering, grazing, cultivation, timber and quiet projection neither damage nor recover stored LandCondition. Its retention as a saved capacity factor is deliberate present scope, not evidence of ecological equilibrium or a completed disturbance system. | LandCondition remains persisted and scales capacity; current land flows do not write it. Aquatic condition has separate behavior. | [EcologyFoundation.md](EcologyFoundation.md), “Land condition” / “Cultivation”; [TurnResolutionPasses.md](TurnResolutionPasses.md), boundary invariants | `2b17cb8` (frozen scope); `19cd328`/`c519cd4` (stock parity) | `--issue27-ecology-only`; `--land-food-only` | Older damage/recovery assertions and coefficients remain historical/compatibility data. | #27 implemented at `19cd328`/`c519cd4`, GitHub issue still open: reconciles active/passive recovery; future disturbance design is unresolved and outside current scope. |
| Land food calibration — shipped new worlds | Current opening profile uses land biomass multiplier `63`, land regeneration fraction `0.03`, land safe-use ratio `0.5`, managed cultivation flux `0.65`, and cultivation effort multiplier `16`. Land abundance/access fractions are configured separately. These are calibration, not universal historical constants. | `OpeningConfig.json`; loaded worlds retain saved rates/capacities and generator provenance. | [EcologyFoundation.md](EcologyFoundation.md), land food profile; [LandFoodRecoveryCalibration.md](LandFoodRecoveryCalibration.md); [CultivationSoftEffortSweep.md](CultivationSoftEffortSweep.md) | `8622750` shipped profile; prior calibrations retain their report SHAs | `--land-food-only`; `--cultivation-cache-only` | Candidate/opt-in reports with multiplier `1`, prior access fractions or other `m/R` settings are not production defaults. #26 forecast is implemented at `5e34e7f`; #27 code/checks are present, GitHub issue remains open. Candidate conclusions require their stated version and cohort. |
| Vegetation raw/effective — approved semantic split | Raw ecological vegetation remains the climate/succession and biome labor input. Cultivation derives a separate effective standing-cover retention for food and Wood service and presentation. | `CurrentVegetation` is retained; the cultivation overlay uses intensity and displacement configuration. | [EcologyFoundation.md](EcologyFoundation.md), “Cultivation land-cover overlay”; [TurnResolutionPasses.md](TurnResolutionPasses.md) | `add5628` | `--issue27-ecology-only`; Unity layer tests for presentation | Historical claims that cultivation rewrites the raw vegetation tier are superseded. | #25 closed ecology contract. No current request to add forest-maintenance discounts; do not reinstate one. |
| Field effort — shipped calibration with future anchors | Physical field capital `E` determines `q`; tool tiers affect field-work labor, not an instant change to physical `q` or a direct yield bonus. Shipped marginal effort multiplier is `16`; future supported-intensity anchors are not implemented technology effects. | Soft effort curve is configured; Stone Farm Tools provide the shipped supported-intensity tier. | [CultivationSoftEffortSweep.md](CultivationSoftEffortSweep.md), “Mechanic and cost”; issue #5 closed | `8cef01e` opt-in; `8622750` shipped | `--neolithic-only`; `--cultivation-cache-only` | `R=1` is the historical quadratic reference path, not the shipped new-world calibration. | #30 open separates physical capital from technology-supported curves; #9/#10 defer later effects. |
| Material/food reserve duration — approved migration + shipped values | New worlds use physical durations, preserving the 20-year reference behavior. Existing saves retain or migrate legacy generation/turn fields under documented rules. Food reserve and natural-storage horizons are physical time, not a new short-turn multiplier. | `GrowthReserveYears=30`, `MinimumStorageYears=20`, `MaximumStorageYears=80` from #28 implementation; Neolithic material and finished-goods horizons remain 20 years. | [ConfigurationUnits.md](ConfigurationUnits.md), reserve sections; [TurnResolutionPasses.md](TurnResolutionPasses.md) | `8a5001e` materials/textiles; #28 food-unit implementation `5e34e7f` | `--economy-only`; `--issue28-food-timebase-only`; configuration/save checks | Old generation/turn counts remain for compatibility. Historical formulas should not be rewritten as if they were physical-year values. | #28 implementation is available for review; GitHub ticket remains open. #29 remains open for cadence decision. |
| Tools / production chronology — approved architecture + inherited recipe contract | Tool consumption follows realized useful output and recipe receipts; blocked or idle work does not consume tools. Planner forecasts must agree with production. Copper tool wear remains undefined. | Output-capacity inventory and production receipts; toolmaking runs before equipment-using recipes in two fixed dependency layers within the same horizon. Materials gathered this horizon may supply manufacturing; no subturn dates or newborn labor are introduced. | Closed issue #3; [Implementation.md](Implementation.md), Neolithic production; [ConfigurationUnits.md](ConfigurationUnits.md) | `59d2251` wear; `44e30c3` dependency layers | `--economy-only`; tool-consumption checks | Permanent tool coverage is superseded by #3; pre-refactor manufacturing chronology is superseded by the analytical resolver. | #10 open defines Copper chain/wear; #33 measured validation is complete; policy limitations remain documented in [NeolithicCraftValidation.md](NeolithicCraftValidation.md). |
| Housing Material — approved architecture (WP5a recipe split; access order is WP5b) | Housing is two Builder steps: Housing Material (flexible Wood/Clay, portable stock, no decay, no tool wear) then the Housing assembly (consumes one material, wears one equipment output, adds fixed Housing). Labour, material and tool wear per Housing unit are unchanged; material demand is the Housing gap minus its stock; priority and scheduling position are Housing's, with material immediately before assembly. | `CraftGood.HousingMaterial` (appended), `CampInventory.HousingMaterial` (optional, absent = 0, `ANTHROPOCENE-11` unchanged), observation schema 16, shared by planner, forecast, gathering and resolver. | [ValueModelDesign.md](ValueModelDesign.md), “Housing Material”; [EconomicAutomation.md](EconomicAutomation.md), “Housing Material (WP5a)” | WP5a (working tree; not yet committed) | `HousingMaterialRecipeChecks` (`--only=HousingMaterialRecipeChecks`); `--neolithic-only` | Single-step Housing with a direct Wood/Clay input is superseded; WP3-era claim labour per Housing unit is unchanged. | WP5b (access order) and Housing Material trade are not implemented; Copper (legacy hook) covers assembly time only. |
| Village transition / departure — approved current behavior | A field-owning cultivation camp becomes a village at a turn boundary when its own radius-one traversable-land average reaches `q >= .25`. An accepted village move is abandonment: village becomes camp, old fields are released from operation and fixed housing stays behind. | Persisted `IsVillage` boundary decision; movement performs bounded local release. AI relocation may be conditional. | [TurnResolutionPasses.md](TurnResolutionPasses.md), movement and village boundary; [AgricultureHusbandryPlaytests.md](AgricultureHusbandryPlaytests.md), methodology | `52b31f9` | `--neolithic-only`; `--economy-only` | Statements that ordinary village departure is forbidden are superseded. | #15 open fission/daughter societies; abandonment does not create an independent society. |
| Craft/route outcomes — diagnostic evidence | Route shares and population distributions describe the sampled cohort, not quotas or guaranteed maturation. Always separate opening plus 25 post-discovery turns from 90-turn / 1,800-year continuation. | Reports carry their own sample setup; do not pool unmatched horizons. | [AgricultureHusbandryPlaytests.md](AgricultureHusbandryPlaytests.md); [Validation.md](Validation.md); [Performance.md](Performance.md) | Report-specific; see evidence ledger below | Report commands and focused suites listed in each source | Earlier 90-turn outcomes are stress/continuation evidence, not a 25-turn craft-chain acceptance result. | #33 evidence: 84 matched 25-turn windows and finite recipe witnesses; natural specialization is not guaranteed. #23/#24 open Camp Elder/husbandry planning. |
| Subsistence progression — approved current rule and tested routes | First breakthrough remains a once-only Paleolithic era transition, with its 200/240-year fallback and opening compatibility rewards. Thereafter each unowned Agriculture, Husbandry or Watercraft capability unlocks independently at `SecondaryTechnologyThreshold` (225) points of post-breakthrough practice (`Society.NeolithicExperience`; Paleolithic practice counts toward the first breakthrough only), except that the forced-transition Society's selected secondary domain keeps the catch-up rule on lifetime practice (`max(100, 1.25 × experience)`). All practice credits go through `TechnologyDiscovery.AddPractice`; the trade hook `RecordTradePractice` is inert (`TradePracticePerValue = 0`) until trade exists ([HusbandrySettling.md](HusbandrySettling.md)). Discovery is committed at Close and usable from the next Prepare; later discoveries never repeat opening grants. Watercraft-first societies can reach Agriculture through Gathering and Husbandry through Hunting. Agricultural villages also unlock Husbandry and acquire existing wild animals through six consecutive peaceful land-connected contact turns ([FieldDomestication.md](FieldDomestication.md)); this path does not add Hunting practice. | Society owns ongoing domain experience and technology flags. Close processes first transition, then secondary acquisitions; own-only progress/status is in observation schema 15 and the player sidebar. The initial Watercraft transition retains the existing eligible `FisherySeed` compatibility reward. Craft first-tier mastery retains its separate useful-output threshold. | [TurnResolutionPasses.md](TurnResolutionPasses.md); [Implementation.md](Implementation.md); [Issue32FishingCapability.md](Issue32FishingCapability.md) | #31 base `e8e1fa3d3fe68983adec06fc25a285b1c96996f3`; #32 tested candidate source `2375ce10143364503c7b4e92a9049cfb4a6780d5` | Before the test-only #31 follow-up: `--issue32-capability-only` (131 assertions), `--economy-only`, full fixed `Seeds=0` suite and docs checker on `c948300`. After the follow-up at `2375ce1`: `--foundation-only` (46 assertions), `--issue32-capability-only` (131 assertions), contract checker, scale checks and `./Tools/Test-Headless.ps1 -Seeds 30 -Standard -Geography` | Historical pre-resident-Fishing behavior: Watercraft enabled hunter traversal into Shallows; Fish orders remained available from shore; Watercraft alone did not open shared Economy or add an occupation/recipe or persistent fishery investment. The current feature-gated capability is described in the Resident Fishing entry below. The matched historical cost and scale evidence is in [Issue32FishingCapability.md](Issue32FishingCapability.md). | #12 implements peaceful field contact and real animal acquisition; the post-WP Fishing capability is no longer deferred; #9/#30 own second-tier effects. |
| Shared crop/herd allocation — plan of record (default since 5 October 2026) | Common food receipts credit protected inventory and typed inputs once. The Value planner compares reduced field operation and bounded herd retention/growth/slaughter; spare current work retains future upkeep/harvest/replacement costs. | `SharedCropHerdAllocationEnabled=true` for new worlds; absent saved fields load false. Field operation, capital decay and herd counts commit through the existing one-turn resolver. | [PastoralPlannerCorrectionDesign.md](PastoralPlannerCorrectionDesign.md); [SharedAllocationValidation.md](SharedAllocationValidation.md) | `features/herd-ecology-retention`, corrected control `03d1ed1` | `SharedAllocationChecks.Run`; full fixed suite; matched five-world census and C1 timing pairs | Opt-in behavior only; historical pastoral audit findings describe the corrected control. | HV3 animal-unit/rate grounding and calibration and HV4 remain open; #12 acquisition is now implemented; no default-on or runtime acceptance claim. The per-plan kernel cache, the need-capped ladder and one shared expansion ladder and herd ladder per plan (census-checked) leave 50-turn preparation roughly +35–60% per camp-turn over the control (*Planner cost*; scaling to a saturated board in *Planner scaling outlook*, [SharedAllocationValidation.md](SharedAllocationValidation.md)). |
| Unified settlement envelope — DemandControl architectural correction | First technology and capability flags do not choose economic, shelter or movement policy. One pure radius-one site evaluation distinguishes human harvest, zero-displacement herd support, absolute herd support, water, retained fields, fixed shelter and recurring labor. Retained field and sustainable herd work are Continuity; herd or field increments are Development. | `SettlementEconomy.cs` supplies the shared ecology/site envelope to actual herd claims, herd planning and movement. `DemandControl` selects one retained physical portfolio, uses `HerdTarget` for controlled liquidation, and routes one shelter service through retained-capital preference plus feasible fallback. Observation schema 21 carries the bounded site terms, including separate recurring labor for zero-displacement and absolute-herd alternatives so movement compares like portfolios. | [EconomicControlContract.md](EconomicControlContract.md); [PastoralPlannerCorrectionDesign.md](PastoralPlannerCorrectionDesign.md); [EconomicControlContractAddendumA.md](EconomicControlContractAddendumA.md); [EconomicSettlementEnvelopeValidation.md](EconomicSettlementEnvelopeValidation.md) | `refactor/economic-settlement-envelope` working branch | `EconomicSettlementChecks` A–I; `AgentContractChecks`; `DemandControlChecks`; `HerdLabourChecks`; deterministic save/replay checks | Technology-selected agricultural/pastoral movement, Husbandry-selected tents, all-`PotentialFood` pasture forecasts and automatic Continuity herd growth are superseded. | Husbandry diffusion, proximity taming and live-animal trade remain outside this correction. Calibration is unchanged. |

## Evidence ledger

Evidence is scoped to its source build and cohort. “Not a current-branch comparison” means the measurement may still be useful for its stated question, but must not be presented as a measured outcome of this integration revision.

| Report | Source/version and config | Cohort / horizon | Applies to current branch? |
| --- | --- | --- | --- |
| [AgricultureHusbandryPlaytests.md](AgricultureHusbandryPlaytests.md) | Report names `8622750`, husbandry change `2b17cb8`, config hash `5CE4E1EE9669FDF168052235B2E8B7824A4DBED7E12698FD52AD5D0D68088B76`; exact report provenance remains authoritative. | Three Standard/Continents/80 worlds; opening plus 80 twenty-year turns (90 turns total); residents exclude connected hunters. | Historical route snapshot only; not evidence for #33's 25-turn post-discovery threshold. |
| [CultivationSoftEffortSweep.md](CultivationSoftEffortSweep.md) | Opt-in `R=16`, `m=63`, access-scale `.5`; production config at report time retained `m=30`, original access and `R=1`. Report does not state a tested source SHA/config hash in its header. | Live/control sweeps include 120 turns; separate route checks continue after opening. | Candidate calibration only; exact tested SHA/config hash is a documentation gap. |
| [LandFoodRecoveryCalibration.md](LandFoodRecoveryCalibration.md) | Candidate branch `codex/land-food-population-sweep`; checkpoints `42cdc56` and `f3238eb`; `m=30`, land fraction `.03`, `LandSafeUseRatio=.5`, `CultivationRegenFlux=.65`, generator 13. | Controlled 8-turn and live 32-turn population lanes; separate fixed-site 25-turn pilots; distinct Standard/80 performance probes. | Candidate profile and diagnostic evidence; no claim of matched current-branch full-cohort equivalence. |
| [Performance.md](Performance.md) | Each subsection names its own candidate/revisions/runtime or config. Do not transfer reported timing to this baseline without a matched run. | Includes post-opening 25-turn performance pairs and other long-horizon/scale audits. | Historical baseline only where source/config match; inspect subsection provenance. |

The 90-turn result means 1,800 simulated years at twenty years per turn. It is
not interchangeable with an opening plus 25 post-discovery turns (500 years).
No historical sweep row should be silently relabeled with the current SHA.

## Explicit supersessions and unresolved edges

- **Seasonal authority:** four seasonal profiles remain forcing. Seasonal tick loops and 90-day player-turn claims are obsolete; see #29 for unresolved cross-era harvest cadence.
- **Need cohort:** prior-cohort resident needs are locked at preparation. Issue #2's old post-growth Fabric exception is superseded for both recipe demand and clothing saturation; `TurnNeeds.Production` locks the prior cohort for every recipe.
- **Clothing feedstock order:** food is allocated to consumption, then the clothing-need feedstock (`NeolithicProduction.ClothingNeedFeedstock`, shared by `EconomicPlanner`, `CampProductionDemand.Build`, `TurnPlanner` needs and `PlanGrowth`), then the operating-reserve refill, then growth with every other manufacturing input (user decision 30 September 2026; see the clothing collapse diagnosis in [ValueModelImplementationPlan.md](ValueModelImplementationPlan.md)). Validated by `ClothingFeedstockChecks.cs` (fixed suite).
- **Tool chronology:** the analytical resolver explicitly permits source extraction, then toolmaking, then equipment-using manufacture in the same horizon. The two fixed recipe layers are an acyclic input balance, not dated economic ticks. All targets and available labor remain locked to the prior cohort; #33 measures useful output and blocked paths without changing this chronology.
- **Land damage/recovery:** legacy land-condition coefficients can remain serialized/configurable for compatibility while current land flows leave `LandCondition` unchanged. This is deliberate current scope, not validated ecological equilibrium and not an approved future disturbance model.
- **Movement/economy:** one bounded settlement comparison now applies to every physical mixture of retained fields, fixed/portable shelter and owned livestock. Stay credits retained field and shelter capital plus the locally sustainable herd; Move credits human support and only the *additional* herd supported relative to Stay, then pays field/housing loss, recurring labor, relocation discontinuity and inertia. Technology and first breakthrough never choose a movement branch. Ordinary accepted village movement still abandons village status and releases the old footprint's operation; healthy established settlements require a material advantage to leave, while food/water collapse or a dominant site can still win. Daughter-society fission is implemented (WP10a, below); later Elder policy remains #23/#24.
- **Plan of record (17 October 2026):** new worlds retain the measured settlement economy and select the versioned physical demographic law with surplus-funded births and the kernel-scored Elder split:
  - fission, immigration and stock-only trade (`FissionEnabled`, `ImmigrationEnabled`, `TradeEnabled`, with `TradeExportLabourShare = 0`);
  - the DemandControl planner (`EconomicAllocation = "DemandControl"`; [DemandControlSlice1.md](DemandControlSlice1.md)), whose settlement supervisor retains physical field/herd capital before its one allocator admits Protected, Continuity, Recovery and Development work;
  - `DemographicModel = PhysicalMortalityV1` with `SurplusFundedBirths = true` (DemographyQoL v1.2), `QoLMortalityEnabled = false`, plus the existing `HerdLabourEnabled` and `SharedCropHerdAllocationEnabled` economy levers;
  - the kernel-scored Elder split (`ElderKernelSplit = true`, `ElderSplitObjective = 2`, `ElderSplitLexTolerance = 0.05`, `ElderMixedRoutes = true`; [ClothingCoverageAndSurplusBirths.md](ClothingCoverageAndSurplusBirths.md)).

  These are set in the `SimulationConfig` initializers and `OpeningConfig.json`. A save without `DemographicModel` loads `LegacyQoLNetGrowth`; conversion is explicit and fingerprinted. Saves without the surplus-birth or Elder-split fields load them off and continue exactly. Other absent feature fields retain their documented legacy/off defaults. `NeolithicChecks.MechanismBaseline` pins the pre-default levers for planner-mechanism fixtures. Legacy (`EconomicPlanner`) remains selectable and exact against its reference. The October 5 census remains historical evidence for the economy, not validation of the new population law.
- **Resident Fishing (WP0–WP9, compatibility-gated):** `NeolithicFishingEnabled` remains false in the general opening until the named Fishing validation profile is approved; old saves without the field load false. A Fishing world also requires `CorrectedAquaticSeasonalPressureEnabled` and `EconomicAllocation = "DemandControl"`. Feature-enabled Watercraft alone opens the shared goods Economy; a legal nearby source is a separate requirement for a resident `FishingPlan`, so source presence does not change the order schema or reveal hidden ecology. Watercraft outside the feature gate retains its historical FisherySeed and does not gain resident Fishing. Eligible camps share the resident workforce between Fisher, Gatherer, Farmer, Herder and production jobs and select up to three reachable Shallows/Lake grounds at Prepare. Sparse `FisherySite` capital and the site's maintaining camp are saved by tile; the camp's last-selected grounds and each Society's dated, sparse visited-ground snapshots are also persisted. An unsurveyed remembered source uses zero yield and zero capital. Current visible ecology and own snapshots can guide preparation; observations never receive hidden live aquatic stock. Resident, Hunter and passive aquatic claims share the same finite stock and a single per-tile integration. Resident Fishing Tools cover only harvest (20 harvest-Fisher-years per unit, 1.5x covered catch); the resident Fishing practice receipt uses `ActiveFishingPracticeMultiplier`. Fishery capital changes accessible food and managed aquatic renewal without raising biomass capacity or changing land ecology. Villages use a single boundary qualification update for Agriculture and Fishing; daughter camps inherit portable Fishing Tools and applicable knowledge, physical fishery capital stays in place, and immigration excludes those tools. Fishing is opt-in in production until both the corrected cold-water ecology suite and the two independent 50-turn system tests pass their contracts. Focused suites, schema 19, rollout and measurements are recorded in [NeolithicFishingImplementationPlan.md](NeolithicFishingImplementationPlan.md) and [Issue32FishingCapability.md](Issue32FishingCapability.md).
- **Mixed food/material work:** passive non-agricultural claims and their food forecasts honor the prepared `EconomicLabor.MaterialGatherers` reservation, just as agricultural `FoodGatherers` does. Callers subtract the reservation once before `AddPassiveCampClaims`, which accepts food-only labor and performs no material debit. A departing village releases its old reservation. The 7 November seed-23 correction restores raw extraction and manufacturing in Fishing-only camps without changing recipes or yields; see [the causal audit](NeolithicFishingUnityCompletion.md#7-november-cause-of-the-seed-23-regression) and [the RL merge boundary](NeolithicFishingUnityCompletion.md#pr-comment-rl-lineage-merge-boundary).
- **Opening-to-economy hunter recall:** the first permanent resident food capability (Agriculture, Husbandry, or feature-enabled Fishing) marks only hunter groups that already exist for that Society. The built-in policy holds each affected source camp, starts automatic resident-economy preparation, and explicitly reintegrates detachments at the camp. Each marked group performs a deterministic depth-first return using only owner-visible terrain: it takes a movement-bounded direct hop when the camp is visibly reachable, otherwise explores a locally visible unvisited tile and backtracks at a dead end. Observations expose only the owned group's next endpoint; unseen terrain cannot affect it. Later deliberate dispatches are not marked; an explicit non-return action, invalid path deviation, or source-camp move cancels stale automatic state. Feature-off Watercraft does not trigger the handoff; a later Agriculture/Husbandry secondary discovery does. The marker, visited set and path stack are optional saved authority (absent is false/null). Technology detection and cohort marking occur only at first/secondary unlock boundaries; active return work is bounded to the movement radius and local hex degree and shares order validation's water cost. Details and checks: [EconomicTransitionRecall.md](EconomicTransitionRecall.md), `EconomicTransitionChecks.cs`.
- **Contact knowledge (WP6):** a Society past its first breakthrough (`Era != Paleolithic` or `Technology != None`) keeps saved, optional `Society.Memory`: a sparse 8x8-block bitset of explored tiles and contacts (camp, owner, last-known tile, turn, `Sighting`/`Trade`/`Kin`, Moved) in camp-ID order. `ContactKnowledge.EndTurn` runs last in `TurnResolver.Resolve`, after movement and placement, from each Society's own post-turn vision: it marks visible tiles and each camp's hinterland (radius `VisionRadius` growing `HinterlandRingsPerTurn` per stationary turn up to `VisionRadius * sqrt(N / HinterlandReferencePopulation)` and `HinterlandMaxRadius`), forgets 8x8 blocks not refreshed for `ExploredMemoryTurns` (5), records or refreshes foreign camps in view (Sighting), marks a contact Moved (tile unknown) when its recorded tile is in view without it, and drops contacts unrefreshed for `ContactExpiryTurns` (5) turns. Paleolithic Societies keep live vision only. `RecordTrade` is called by trade settlement ([Trade.md](Trade.md)); `RecordKin` is an API hook; kin copies the parent's knowledge. **Remembered knowledge (explored static geography and known settlement snapshots) is a deliberate, labelled exception to the filtered-observation rule**: observation schema 17 adds `RememberedTiles` (terrain/environment, relief, elevation level, ridge links, water kind, rivers only) and `KnownSettlements`; remembered tiles never carry vegetation state, stocks, herds or occupants, and `TileDetails.Describe` labels them REMEMBERED. Unity map rendering of remembered tiles is not yet implemented. Design: [QoLFissionTradeDesign.md](QoLFissionTradeDesign.md) 3.7; details and measurements: [ContactKnowledge.md](ContactKnowledge.md). Checks: `ContactKnowledgeChecks.cs`.
- **Observation schema version:** the current schema is 22. It unifies the settlement-envelope fields and absolute-alternative recurring labor, resident-Fishing observations and owned hunter transition recall (schema 21) with the owner-only retained QoL and physical-demography diagnostics (schema 19). The historical subsystem paragraphs below identify the versions on their original development branches rather than the merged current version.
- **Fission (WP10a, push recalibrated in WP10c):** each camp has a saved, optional `FissionPolicy` (Neutral, the enum's zero, / Discourage / Encourage: expected-gain threshold `FissionGainThreshold` / `FissionGainDiscourage` / `FissionGainEncourage`, daughter 15 / 30 / 40 percent of residents as exact integer `floor(N * pct / 100)`, affinity 0.5 / 0.9 / 1.0), a saved optional cached `FissionDestination` (tile, regime at caching, turn), and a saved optional absolute `FissionEligibleTurn` (zero for existing/older camps). `Fission.Resolve` runs in the Close phase after demography, progression and breakthrough, before `ContactKnowledge.EndTurn`. The push is crowding plus expected gain: `Fission.EstimateSplit` computes, from the camp's committed terms and the `ResolveNeeds` formulas, the stayers' QoL after the daughter leaves (F, W and the expectation unchanged, clothing coverage unchanged, social cohesion at `N - N_d`, housing per head recomputed with all fixed Housing kept and portable Light Housing split in proportion) and the relative gain `G = Q_after / Q_now - 1` (when `Q_now = 0` the fallback is the cohesion gain `S_after / S_now - 1`). A camp searches lazily (ring of traversable land within `FissionRadius` that the Society knows: Paleolithic current vision only, later vision plus explored tiles; at least the effective mobile spacing from every camp) when `G >= FissionSearchFraction * G*(policy)` and no valid cache exists; sites are scored `D = clamp(SiteSupport(daughter cohort) / daughter need, 0, 1)` by the start-viability footprint evaluation per regime and ordered by `D` descending, then the uncapped ecological support ratio descending, then hex distance, then tile ID; the cache is invalidated when occupied, within spacing, no longer habitable or the regime changes. The shipped `FissionSiteSelection = EcologicalSupport` preserves that ordering. The opt-in `AcceptedRenewableFood` and `AcceptedAggregateWelfare` calibration modes evaluate at most the first four ecologically ranked sites through the unchanged common gate and rerank only accepted sites; they add no weight or threshold and do not rerank a valid cache. The Physical-v1 daughter forecast carries uncapped repeatable land, aquatic and managed-land supply separately, applies transferred workforce/accessibility once, and keeps herd forage/water separate from human food. A proposal needs `G >= G*(policy)`, a cached viable destination, a daughter of at least `FissionMinimumDaughter` that is smaller than the remaining parent, and the daughter check: the estimated daughter QoL (destination food plus carried food, unchanged clothing coverage, housing from its portable share, the parent's retained expectation) must be at least `Q_now - FissionDaughterMargin`. Proposals are evaluated on bounded workers from the frozen snapshot and committed in camp-ID order (a conflicting proposal is dropped, keeps its cache, and is never rerouted). The commit creates a new Society, AI player slot (`WorldState.PlayerCount`, never reused) and camp, and moves residents, typed food, all inventory, fractional gross-birth/death progress and domestic herds in the daughter's people fraction while the parent keeps site, fields and fixed Housing; knowledge, practice and opening status (era, technology, progression, transition state) are copied (kin contacts via `ContactKnowledge.RecordKin`), lineage is stored as `Society.ParentSociety` / `KinAffinity` (siblings take the lower affinity, derived), and the daughter runs continuous economic automation under Neutral policy. The daughter inherits expectation and physical deficit history rather than resetting either. In `PhysicalMortalityV1`, founding sets `FissionEligibleTurn = founding turn + 1 + FissionDaughterCooldownTurns`; the shipped cooldown 1 blocks the first complete post-founding Close and permits fission and immigration outflow at the second, while still allowing immediate immigration inflow; 0 reproduces next-turn eligibility. The exact legacy-demography path bypasses this gate, and `FissionCooldownBlocked` / `ImmigrationOutflowCooldownBlocked` expose excluded camp-turns. `WorldState.Finished` is decided by founding Societies only: a daughter (`ParentSociety > 0`) never delays the end of the opening. Fission fields were introduced in observation schema 18; the current schema is 22. `FissionPolicy` is a legal action (`OrderKind.FissionPolicy`). Older saves load with fission disabled and their fixed player count. Fission is on for new worlds (`FissionEnabled = true`, plan of record); saves without the field load it off. Fission is QoL-driven, not crowding alone (**distress fission**): the stayers' estimate includes food and water relief (`F_hat = min(1, F N / N_stay)`, `W_hat`), and a camp short of food or water (`F W < 1`) also splits when its leaving group, the `n_short = ceil(N (1 - F W))` people its land cannot carry (clamped to the legal daughter range), would gain at least `G*` at the viable destination (`G_d = Q_d / Q_now - 1` at the parent's expectation, destination support `F_d` from the site score); `FissionReport.Trigger` (Crowding / Distress) and `DaughterGain` record which. In `PhysicalMortalityV1`, those calibrated QoL decisions remain authoritative. Destination food, proportional clothing, projected shelter, population and inherited deficit age produce explicit daughter mortality and net-rate diagnostics; `FissionPhysicalDaughterNegativeNet` counts negative-net proposals but does not block, weight or rerank them. Reports carry projected `F/C/H`, mortality, net-rate sign, uncapped/typed food production, herd coverage and higher-QoL/worse-mortality diagnostics. Details, calibration and measurements: [Fission.md](Fission.md). Checks: `FissionChecks.cs`.
- **Immigration (WP10b, forward-looking since WP10b-2):** `Immigration.Resolve` runs in the Close phase immediately before `Fission.Resolve`, from the same frozen post-demography snapshot, and only when `ImmigrationEnabled` (true by default and in OpeningConfig, plan of record; saves without the field load it false; independent of `FissionEnabled`). A source with at least `ImmigrationSourceFloor + ImmigrationMinimumGroup` residents scores every known camp within `ImmigrationRadius` hexes (the Society's own camps, camps in current vision, and, after the first breakthrough, present unmoved contacts whose recorded tile is the camp's tile; Paleolithic Societies use vision only) by the forward utility `dU(M) = w_Q (Qhat_j(N_j + M) - Qhat_i(N_i - M)) - K_distance d - K_attachment - K_lifestyle - ReturnPenalty` evaluated at the largest group `M_max = min(floor(N ImmigrationMaxFraction), N - ImmigrationSourceFloor)` (`Qhat` is `Fission.QoLModel.ForwardAt`: the committed terms with clothing coverage, housing per head, cohesion, food `F_hat = min(1, (F N + carried) / N')` and water `W_hat = min(1, W N / N')` (only when `W < 1`) at the new headcount `N'`; `carried` is the migrants' per-head stored food over the per-head turn requirement `Consumption * TurnDays / BaseDays` times `M`, zero for the source; lifestyle barrier 0.05 nomadic camp to village, 0.15 village to nomadic camp). It emits at most one intent, for the best camp (ties: higher `dU`, nearer, lower camp ID), sized `floor(N * ImmigrationMaxFraction * clamp((dU(M_max) - theta) / theta, 0, 1))` and at least `ImmigrationMinimumGroup`, and only if `dU` re-evaluated at that size still exceeds `ImmigrationDeadband`. Hysteresis: each camp keeps sparse `RecentMigration` records (other camp, turn, direction), pruned at commit beyond `ImmigrationReturnCooldownTurns`; a flow back to a camp that sent people to the source `age` turns ago (1 to cooldown) pays `ImmigrationReturnPenalty * (cooldown - age + 1) / cooldown`. Intents reconcile once in destination-then-source camp-ID order: a destination accepts the largest group whose forward utility, at its inflow so far and the food already arriving, stays above `ImmigrationDeadband`; the excess stays home and is never rerouted. In `PhysicalMortalityV1`, the unchanged QoL-selected group also receives explicit receiver mortality and net-rate diagnostics from population, food, clothing, shelter and population-weighted deficit age, never QoL as mortality. `ImmigrationPhysicalDestinationNegativeNet` counts negative-net groups but does not block, shrink, reroute or alter destination ranking, utility, deadband, size or hysteresis. The commit moves all departures then all arrivals from frozen values: residents (workforce lost in proportion, arrivals gather), a per-capita share of typed Plant/Animal/Aquatic food and, in physical mode, proportional gross-event progress plus deficit history; no other goods move. Both Societies record a `ContactSource.Migration` contact and both camps a `RecentMigration` record. Sources with an intent and destinations with arrivals emit no fission intent that turn. Journal: `TurnRecord.Migrations` (with penalty, carried food, mortality/net-rate sign and higher-QoL/worse-mortality diagnostics), `DemographicReport.Emigrated`/`Immigrated`. Observations carry nothing new. Rules, scaling, rejected architectures and measurements: [Immigration.md](Immigration.md). Checks: `ImmigrationChecks.cs`.
- **Daughter immigration maturity and effective source minimum:** the configured minimum group is 4, but the default 10 percent cap makes 40 residents the smallest effective source (`min(floor(0.1 N), N - 12) >= 4`). In Physical-v1, a daughter may receive immigrants immediately but cannot initiate immigration before the same saved `FissionEligibleTurn` that controls daughter fission; the exact legacy path bypasses this gate. With the shipped cooldown 1, age-one outflow is blocked and eligibility begins at age two. `ImmigrationOutflowCooldownBlocked` reports the excluded source-camp turns.
- **Immigration turn boundary:** immigration commits after the current economy and demography. Arrivals therefore never change current-turn production, needs, births or deaths; the post-immigration population first enters economy and demography on the following turn. Same-Close welfare/contact diagnostics and fission destination occupancy can see the committed state. `ImmigrationChecks` and the matched calibration sweep assert both sides of the economy/demography boundary.
- **Trade (phase 1: WP7-WP9, AI-to-AI barter of goods and food):** only when `TradeEnabled` (true by default and in OpeningConfig, plan of record; false in saves without it). Goods are data: `Trade.Registry` holds one descriptor per `TradeGood` (Cloth, Animal Fabric, Housing Material, Food), giving its stock parts, its value-curve key and its activity; food is active unless `TradeFoodEnabled` is off. Curves, in the planner's units: clothing `V e^{-k x/N}` shared by Cloth and Animal Fabric; Housing Material on the fixed-Housing curve (zero without Construction and agriculture); food bands on `P = stock + last turn's FoodProduced`: consumption at `v_food`, then feedstock and reserve at `v_reserve` (protected, never given), then growth at `v_growth` (marginal welfare per birth; kept under `TradeFoodSafeOnly`), then surplus at 0. `Trade.Plan` is a pure same-turn handshake computed in `TurnPlanner.Prepare` (identically in `Draft`) from the committed boundary. Eligible AI camps (player != 0, residents, a goods economy, a remembering Society) send ranked want lists (recoverable utility up to target coverage) and give lists (lowest marginal loss), each of length `TradeListLength`, to at most `TradeRequisitionsPerCamp` remembered, unmoved foreign partners within `TradeRange` hexes. Each responder (camp-ID order, then its best gain) evaluates only the W x W listed pairs. It honours at 1:1, counters once at its floor `Gain (1 - t) = (1 + m) Loss` inside the requester's limit, halves the quantity up to three times, or ignores. Here `t = TradeDistanceCostPerHex · distance` and kin use `m (1 - affinity)`. Cost is `O(camps (G log W + contacts) + camps K W^2)`. The planner and prepared needs (`OpeningCampFood`, bucket targets, feedstock gaps) see post-trade goods and typed food. Goods with a recipe (Cloth, Animal Fabric, Housing Material) may be sold made to order. The cost is `LabourPerUnit · w_lagged + food inputs · v_food` (`EconomicLaborPlan.LabourPrice`, recorded only while trade is on); capacity is `TradeExportLabourShare` of residents' turn, bounded by spare typed food inputs; giving and receiving are both valued on the make-or-buy curve `W'` (use value shifted by remaining making capacity below the use-equals-cost point, the cost within capacity of it, use value above); a pair never moves one curve both ways in a turn. A seller's agreed deliveries are export claims on its planning view (`Camp.TradeExports`): the Value planner staffs their made-to-order part (`Camp.TradeMake`) first at any fulfilment position (reserving role labour, materials and food inputs), `Demand`/`Forecast` net them, `TurnNeeds.Exports` carries them and the resolver holds owed goods back from recipe inputs. Payment is on delivery: `Trade.Settle` moves food legs into escrow at the opening of resolution, before dispatch; `Trade.SettleAfterProduction` moves goods legs between all camps' production and all camps' needs, then pays each escrowed leg the delivered share and refunds the rest (`DemographicReport.TradeFood`); `Trade.Finish` records them. Food bought with goods therefore reaches the receiver only after this turn's growth plan. Goods legs moved together scale together, every part is conserved, `ContactSource.Trade` is recorded both ways and the inert `RecordTradePractice` is credited. Journal: `TurnRecord.Trades`/`TradeActivity`; nothing pending is saved, and there are no order kinds or observation fields yet. [Trade.md](Trade.md); checks: `TradeChecks.cs`.
- **Secondary technologies and the practice API (Husbandry settling, part A):** `TechnologyDiscovery.AddPractice(society, domain, amount, PracticeSource)` is the only writer of domain practice (sources `Gathering`, `Hunting`, `Fishing`, `Trade`; the call site in `GenerationalEconomy.AwardLifestyleProgress` keeps its amounts). It always credits `Society.Experience` (first breakthrough, practice bonuses) and, once the Society's era has left the Paleolithic, also the saved optional `Society.NeolithicExperience` (`double[3]` by `Domain`; absent in older saves, which load zeros; fission daughters copy it). `TechnologyDiscovery.EffectiveProgress`, `Statuses` and `Resolve` grant a secondary technology when Neolithic practice reaches `SecondaryTechnologyThreshold` (default 225 = `ExperienceThreshold`; an unacquired technology's status shows its Neolithic progress and that threshold). The forced-transition Society's `SecondaryDomain` keeps today's carryover `max(CarryoverFloor, CarryoverMultiplier x lifetime experience)`. `RecordTradePractice(config, receiver, domain, goodsValue)` credits `goodsValue x TradePracticePerValue` (0 = inert; no caller yet) through `AddPractice`. Checks: `SettlingChecks.cs`, `FoundationChecks.cs`.
- **Herds against fields (legacy Value rule):** the demand pass (`CampProductionDemand.Build`) forecasts the herd's next-turn growth (`TurnResolver.ForecastGrownManagedAnimalFood`: fully nourished herds grow by `exp(GrowthRate x ManagedBreedingIntensity x years)`, then the grown herd is run through the same forage/water forecast with the herders it needs) and credits the net added food (animal food less human forage displaced) against the food gap before the expansion ladder and the planner's expansion gate are evaluated (`HerdGrowthFood`). Any physically mobile, non-village, herd-bearing camp is charged the same settling cost on the ladder step at which its footprint-average field intensity reaches the village threshold (0.25), irrespective of first technology: `SettledHerdGrowthPenalty` (0.35) x the food value of its forecast grown-herd food over the capital life. If the crossing tail is worth less than the cost the ladder stops before the crossing step and the planner caps expansion farmers at the worker-years of the steps before it (`ExpansionEffortCap`). This paragraph describes the selectable legacy Value allocator; Uniform is unchanged. Checks: `SettlingChecks.cs`. Rules, measurements and limits: [HusbandrySettling.md](HusbandrySettling.md).
- **Herds against fields (current DemandControl rule):** the settlement supervisor distinguishes `H_current`, zero-displacement-and-labor-bounded `H_sustainable`, physical `H_absolute` and biological `H_grown`. It first retains established operated fields (subject to distress reduction), then livestock up to `H_sustainable`; excess livestock is not a labor mandate and lowers `HerdTarget` for the existing post-grazing `HerdLabour.Slaughter` path. Retained field and herd labor are Continuity. Any target increase toward `min(H_sustainable, H_grown)` is an indivisible Development request, admitted only against an actual food gap and in competition with field development. Present animals still make their current-turn forage/water claims before breeding and slaughter. The shared radius-one `LocalHerdEcology` survey supplies actual claims, `HerdLabour.Pasture`, movement and the planner, with nonhuman forage `max(0, PotentialFood - Food)` consumed before human-accessible biomass. Nothing new is saved. Checks: `EconomicSettlementChecks.cs`, `DemandControlChecks.cs`, `HerdLabourChecks.cs`.
- **QoL-dependent mortality (`Docs/QoLMortality.md`):** births stay fixed at `BaseBirthRate` times a fertility hook; deaths are `d0 * MortalityFactor * Q^-a` with `d0 = BaseBirthRate - AnnualHumanGrowthRate`, so the annual growth ceiling is `r = max(0, b0 F - d(Q))`, equals `AnnualHumanGrowthRate` at `Q = 1` and is zero at and below `Q* = (d0/b0)^(1/a)`. Food still limits growth below `r`; `DemographicGrowthMultiplier` and the `DeficitTurns > 0` rule still apply. `QoLMortality.MaximumRate` is the one ceiling shared by `PlanGrowth`, `FoodBucketTargets`, `PlanningResidentPopulation` and the Value rule's `FoodPerBirth`. It uses the camp's committed `Camp.QoL` and applies only to camps with Cultivation or Husbandry (a Paleolithic camp's QoL is capped near 0.75 by construction, so its growth is unchanged). Implied deaths are not recorded; the demographic explanation names the reduction. Lever `QoLMortalityEnabled` is on for new worlds; saves without it load off. A fission daughter now starts at its founding QoL estimate instead of the unset 1.0. Checks: `QoLMortalityChecks.cs`. On by default since 5 October 2026 at a = 1 (plan of record). At a = 2 it met the size targets but cut population by up to 92%.
- **Physical demography and retained QoL ([verbatim v1.1 contract](DemographyQoLContract-v1.1.md), [implementation notes](DemographyQoLImplementation-v1.1.md)):** new worlds use explicit gross births `0.045 F` and exposure/crowding/disease deaths from realized food, clothing, housing and population; the named legacy-starvation hook begins only after 40 physical deficit years. A deterministic equilibrium-rooted 0.05 log-population solver closes finite food/textile budgets against person-years, records every cause and commits one net workforce change after storage. Camp and expedition cohorts from one settlement share evolving total density: connected cohorts share service, detached expeditions keep local food pools, and heterogeneous service/history schedules use a bounded adaptive log-vector extension with exact scalar reduction where valid. A shared integer event ledger preserves dispatch conservation while completed events follow each cohort's own continuous burden. QoL remains the existing experienced-welfare, migration, fission and economic-value signal and never enters this survival law. Gross birth/death ledgers, deficit years, the explicit sub-half-person integer-extinction residual, observation schema 19 (current 22) and settlement/lineage welfare diagnostics persist. Old saves select `LegacyQoLNetGrowth` when the selector is absent and retain the former QoL-dependent net-growth behavior in [QoLMortality.md](QoLMortality.md); only the explicit migration API, with source-commit provenance, changes model. Validation and current NO-GO training gate: [DemographyQoLValidation-v1.1.md](DemographyQoLValidation-v1.1.md). **Surplus-funded births (v1.2, `SurplusFundedBirths`):** births occur at `BaseBirthRate x g`, where `g` in [0, 1] is the largest birth fraction whose newborn person-years the food left after the resident cohort's meals still feeds in full; when food cannot feed even a birthless cohort, `g = 0` and the ordinary nutrition closure and hunger hazards apply. Coupled cohorts take each pool's fraction from the scalar rule. Protected settlements therefore settle at their land capacity with `F = 1` instead of overshooting it. **Kernel-scored Elder split (`ElderKernelSplit`):** DemandControl scores clothing levels {0, .25, .5, .75, 1} x shelter levels {0, .5, 1} of the backlog with `PhysicalDemography.PlanningBudget` (the fast evaluation of the same law; exact `AdvanceBudget` scoring is a diagnostic), chooses lexicographically (person-years within `ElderSplitLexTolerance` of the best, then QoL) and commits the winner as a Protected class arbitrated before Continuity; the resolver funds the protected clothing feedstock before meals (`ProductionOrder.ProtectedClothingUnits`, `TurnNeeds.ProtectedClothing`). With `ElderMixedRoutes`, a farming and herding camp also scores the other clothing route and the other shelter route; herd-versus-field investment stays with the settlement supervisor. Measurements and rejected alternatives: [ClothingCoverageAndSurplusBirths.md](ClothingCoverageAndSurplusBirths.md).
- **Herd-labour coupling (`Docs/HerdLabour.md`):** a camp owns a chosen managed-herd size, `Camp.HerdTarget` (set by the selected automatic allocator, or by the player through the Economy order; unset means no slaughter). Under the legacy Value rule each herder is a step of a ladder valued in the `ExpansionValuation` food buckets (plus the gatherer- or farmer-years its food saves), with `MinimumHerdHerders` always kept. Under DemandControl, the settlement supervisor supplies the sustainable retained target and only an admitted Development request may increase it. Both routes cap breeding to the chosen target. After breeding, `HerdLabour.Slaughter` removes animals above the target (integer, herds in ID order, proportional) and credits `SpeciesDefinition.FoodYield` carcass food per animal to the camp's Animal Food as a realized flow with no ecology pressure (`ManagedHerdReport` and `DemographicReport` `Slaughtered`/`SlaughterFood`). Lever `HerdLabourEnabled` is on for new worlds (plan of record since 5 October 2026; false in saves without it). The candidate review and HV3 grounding in `Docs/HerdValuationValidation.md` remain open. Checks: `HerdLabourChecks.cs`; DemandControl coverage: `EconomicSettlementChecks.cs`.
- **Camp spacing:** `MinimumCampSpacing` (3 hexes, `SimulationConfig`, validated >= 1) governs legacy movement and village separation. In the revised subsistence profiles, `RelaxMobileCampSpacing` permits adjacent mobile camps (distance 1), including relocation and fission; qualified camps must meet the village distance before promotion. `CampPlacement.Resolve` rolls movers back to a fixed point, with a stayer winning and then the lower ID, until every pair of resolved camp destinations with at least one mover is at least the spacing apart (wrapping `HexMap.Distance`). Pre-existing closer pairs may stay; hunter groups are unaffected. `OrderRules.Validate`, `LegalActions` and the heuristic policy refuse destinations within spacing of camps in the actor's own observation (own camps and visible foreign camps); unseen camps are enforced only at resolution. Saves without the field load the default 3. Fission destinations (WP10a) reuse this rule. Checks: `CampSpacingChecks.cs`.
- **Vegetation:** raw `CurrentVegetation` and effective cultivation cover are separate. Cultivation retention must not be presented as rewriting the raw ecological tier. No forest-maintenance discount is authorized.
- **Resource entitlement:** canonical tile order is an implementation constraint, not an approved claim-priority rule. #34 remains open.
- **Social economy (cohesion multiplier implemented, derived from housing; fission, trade etc. remain design):** QoL is `Q = F · W · R · S(N)` in `NeolithicProduction.ResolveNeeds`, with `S(N) = exp(-(N / N_s)^β)` and the cohesion scale derived from the camp's housing, `N_s = N_band (1 + k H)`, `H = min(1, (fixed people + p_tent · tent people) / N)` (`NeolithicProduction.HousingCapacity`/`HousingShare`/`SocialCohesion`; no technology or regime label; tents shelter `LightHousingPeoplePerUnit` people, fixed Housing `HousingPeoplePerUnit`; [SocialCohesion.md](SocialCohesion.md) holds the rule, onset tables and calibration sweep); growth stays independent of QoL. Loaded older saves ignore the retired `CohesionScalePaleolithic/Nomadic/Agricultural` fields and continue under the derived rule. The rest is design: [QoLFissionTradeDesign.md](QoLFissionTradeDesign.md) sets the future QoL formula `Q = B · R · S(N)`, fission, immigration, food trade and proto-towns; [ValueModelDesign.md](ValueModelDesign.md) sets value-based fulfilment and trade; [ValueModelImplementationPlan.md](ValueModelImplementationPlan.md) orders the work. Value-based fulfilment (WP3) exists as `ValueFulfilment` in `ProductionDemand.cs`, selected by the string config `PlannerFulfilment` (`"Uniform"` default, `"Value"`); it prices Cloth, Animal Fabric, Housing and Light Housing only, orders the planner's material-access loops by marginal value, and leaves the resolver's production order unchanged. Fission, immigration and trade (phase 1, goods and food barter) are implemented and on by default (plan of record, see above); `B` in the design formula is the existing `F · W` product.
- **Planner fulfilment rule:** `NeolithicConfig.PlannerFulfilment` defaults to `"Value"` (code initializer and `OpeningConfig.json`): the labour-price fulfilment rule and value-driven production order in `EconomicPlanner.cs`/`ProductionDemand.cs` (`Docs/EconomicAutomation.md`, `Docs/ValueModelDesign.md`). Saves written before the field existed load as `"Uniform"` (the `OnDeserializing` hook) and continue exactly; `"Uniform"` remains selectable and is pinned by the planner-contract fixtures. Covered by `ValueFulfilmentChecks` and `ProductionOrderChecks`.
- **Unresolved queue:** #21 is closed; #26–#34 are open at this baseline. Existing open work also includes #23/#24/#9–#13/#15. Each implementation must follow its issue contract and the approved architecture above; code presence alone does not settle a disputed rule.

## Current new-world config values

The table below is generated from `OpeningConfig.json` by
`python Tools/Docs/Check-CurrentContract.py --write`. It records only selected
ecology and Neolithic values that commonly conflict across reports. Full config remains
the source for all other values. Values are shipped opening calibration unless
the status column says otherwise; legacy save migration is described separately
in `ConfigurationUnits.md` and the save-format contract.

<!-- CURRENT_CONFIG_TABLE:BEGIN -->
| Setting | OpeningConfig value | C# API default | Unit / interpretation | Status |
| --- | ---: | ---: | --- | --- |
| `FieldDomesticationEnabled` | true | true | boolean: cultivated-village attraction and sustained peaceful wild-herd acquisition | new worlds enabled; absent saved field stays false (Docs/FieldDomestication.md) |
| `FieldDetectionRadius` | 12 | 12 | shortest traversable-land steps from a village for selecting one eligible wild herd | default 12; unreachable herds excluded before selection; validated 1-12 |
| `FieldContactRadius` | 6 | 6 | shortest traversable-land steps from the village for peaceful contact | default 6; independent of player vision; missing saved value loads 2; validated 1-detection |
| `FieldContactTurns` | 6 | 6 | consecutive reachable peaceful turns for the same herd and Society | default 6 (120 years at the default horizon), selected against 5 by the issue-12 sweep; validated 2-100 |
| `SharedCropHerdAllocationEnabled` | true | true | boolean: joint food ledger, field-operation and bounded herd portfolio under the Value rule | plan of record since 5 October 2026: true for new worlds; saves without the field load false |
| `NeolithicSailingEnabled` | false | false | boolean: useful-work Sailing and bounded offshore resident Fishing | opt-in validation only; absent saves remain disabled |
| `NeolithicFishingEnabled` | false | false | boolean: resident Watercraft Fishing and its shared goods-economy capability | compatibility gate: false in the general opening and in saves missing the field |
| `CorrectedAquaticSeasonalPressureEnabled` | false | false | boolean: capped seasonal-pressure allocation for aquatic claims | separate compatibility gate: false in the general opening and in saves missing the field; required by resident Fishing |
| `ElderSplitObjective` | 2 | 2 | kernel-scored Elder split objective: 0 person-years, 1 QoL-weighted person-years, 2 lexicographic (person-years within tolerance, then QoL), 3 terminal-population welfare, 4 deaths averted | plan of record since 17 October 2026: 2 with `ElderKernelSplit`, `ElderMixedRoutes` and `SurplusFundedBirths` true (booleans, not listed); saves without the fields load the split and surplus births off (Docs/ClothingCoverageAndSurplusBirths.md) |
| `ElderSplitLexTolerance` | 0.05 | 0.05 | fraction of the best candidate person-years a lexicographic Elder split may give up for higher QoL | plan of record since 17 October 2026: 0.05, the measured best of the objective sweep |
| `ReferenceTurnYears` | 20 | 20 | years per Neolithic reference turn | reference scale |
| `MinimumCampSpacing` | 3 | 3 | hexes between resolved camp destinations | shipped placement rule (saves without the field load 3) |
| `ContactExpiryTurns` | 5 | 5 | turns before an unrefreshed settlement contact is forgotten | shipped contact-knowledge rule (saves without the field load 5) |
| `HinterlandReferencePopulation` | 24 | 24 | people at which a stationary camp's hinterland cap equals the vision radius (R_cap = VisionRadius sqrt(N / reference)) | shipped hinterland lever; equals StartingPopulation (area worked proportional to people); saves without it load 24 |
| `HinterlandRingsPerTurn` | 1 | 1 | rings of hinterland a camp gains per turn it stays on its tile (a move resets to VisionRadius) | shipped hinterland lever (Docs/ContactKnowledge.md); saves without it load 1 |
| `HinterlandMaxRadius` | 6 | 6 | largest hinterland radius in hexes, validated VisionRadius to 8 (at most 217 tiles marked per camp per turn) | shipped hinterland lever, performance-bounded; saves without it load 6 |
| `ExploredMemoryTurns` | 5 | 5 | turns after which an explored 8x8 block not refreshed by vision or a hinterland is forgotten | shipped decaying-memory rule, same order as ContactExpiryTurns (100 years); saves without it load 5 |
| `SecondaryTechnologyThreshold` | 225 | 225 | post-breakthrough (Neolithic) practice points that grant a secondary technology; Paleolithic practice counts toward the first breakthrough only | shipped discovery rule (Docs/HusbandrySettling.md); equals ExperienceThreshold; saves without it load 225 |
| `TradePracticePerValue` | 0 | 0 | practice points credited to the receiving Society per unit of traded goods value (TechnologyDiscovery.RecordTradePractice) | trade hook, called by food-trade settlement; 0 = inert; saves without it load 0 |
| `SettledHerdGrowthPenalty` | 0.35 | 0.35 | fraction of a physically mobile herd-bearing camp's forecast herd food forfeited by becoming a village (legacy Value rule's settling cost) | shipped settling lever from the measured 1.6x mobile-to-stationary herd support (Docs/MobileHusbandryValidation.md); first technology is irrelevant; saves without it load 0.35 |
| `FissionGainThreshold` | 0.113 | 0.113 | expected-gain threshold G*(Neutral): the relative rise of the stayers' QoL a split must deliver (WP10c) | shipped fission lever, analytically calibrated to the design onset sizes (Docs/Fission.md); saves without it load with fission disabled; `FissionEnabled` (plan of record: true by default and in OpeningConfig; saves without it load false) is a boolean, not listed |
| `FissionGainDiscourage` | 0.08 | 0.08 | expected-gain threshold G*(Discourage) | shipped fission lever, calibrated with the 15 percent daughter; not monotone in policy because the policy also sets the daughter fraction |
| `FissionGainEncourage` | 0.0955 | 0.0955 | expected-gain threshold G*(Encourage) | shipped fission lever, calibrated with the 40 percent daughter |
| `FissionSearchFraction` | 0.8 | 0.8 | fraction of G* at which a camp without a valid cached destination searches | retained fission lever; Physical-v1 applies it only to a valid optimistic upper-bound request, never as a separate acceptance gate |
| `FissionDaughterMargin` | 0.05 | 0.05 | QoL the daughter may fall below the parent's before the split is blocked | shipped fission lever |
| `FissionHousingRelief` | 0 | 0 | weight of the stayers' housing relief in the expected gain (1 = all, 0 = cohesion and clothing only) | shipped fission lever; 0 by user decision (onset near the design sizes), 1 counts all housing relief and splits housing-short villages at a median of 141 (Docs/Fission.md) |
| `FissionDaughterBuilderShare` | 0.05 | 0.05 | share of a daughter's people counted as Builders when estimating the shelter she assembles in her first turn (Fission.DaughterShelter) | shipped fission lever; 0.05 is a heavy but realistic crew against the measured planner Builder share (P90 4.5 percent; Docs/Fission.md); 0 credits carried shelter only; saves without it load the default |
| `FissionRadius` | 4 | 4 | hexes from the camp searched for a destination (r_fiss) | shipped fission lever; 4 by measurement (3 saw only the distance-3 ring; 5 costs 2.8x the candidates for little extra; Docs/Fission.md), performance-bounded (validated 1-5) |
| `FissionMinimumDaughter` | 12 | 12 | people in the smallest daughter cohort | shipped fission lever, uncalibrated |
| `FissionDaughterCooldownTurns` | 1 | 1 | additional complete post-founding turns before a Physical-v1 daughter may fission | shipped daughter-maturity guard; 1 makes the daughter first eligible at the close of her second full economic/demographic turn; 0 reproduces next-turn eligibility; legacy-demography daughters remain immediately eligible |
| `ImmigrationRadius` | 4 | 4 | hexes from the camp searched for known destination camps (r_imm) | shipped immigration lever, performance-bounded (validated 1-5); `ImmigrationEnabled` (plan of record: true by default and in OpeningConfig; saves without it load false) is a boolean, not listed |
| `ImmigrationQualityWeight` | 1 | 1 | weight w_Q on the destination-minus-source QoL gap | shipped immigration lever (Docs/Immigration.md); saves without it load with immigration disabled |
| `ImmigrationDistanceCost` | 0.01 | 0.01 | utility per hex between source and destination (K_distance) | shipped immigration lever, uncalibrated design baseline |
| `ImmigrationAttachmentCost` | 0.02 | 0.02 | utility lost by leaving the home camp (K_attachment) | shipped immigration lever, uncalibrated design baseline |
| `ImmigrationToSedentaryCost` | 0.05 | 0.05 | utility barrier for a nomadic camp moving to a village (K_lifestyle) | shipped immigration lever, design sweep 0 / 0.05 / 0.10 |
| `ImmigrationToNomadicCost` | 0.15 | 0.15 | utility barrier for a village moving to a nomadic camp (K_lifestyle) | shipped immigration lever, design sweep 0.10 / 0.15 / 0.25 |
| `ImmigrationDeadband` | 0.075 | 0.075 | utility a move must exceed, and the ramp width of the group size (theta_imm) | shipped immigration lever, design sweep 0.05 / 0.075 / 0.10 |
| `ImmigrationMaxFraction` | 0.1 | 0.1 | largest fraction of a source's residents that leaves in one turn | shipped immigration lever, uncalibrated |
| `ImmigrationMinimumGroup` | 4 | 4 | people in the smallest migrating group | shipped immigration lever, uncalibrated |
| `ImmigrationSourceFloor` | 12 | 12 | residents a source always keeps | shipped immigration lever, uncalibrated |
| `ImmigrationReturnCooldownTurns` | 3 | 3 | turns after a camp sends people during which a flow back to it pays the return penalty | shipped immigration hysteresis lever (WP10b-2), retained by the matched v1.1 calibration sweep; 0 disables |
| `ImmigrationReturnPenalty` | 0.1 | 0.1 | utility added to the deadband for a flow back to a camp that just sent people, decaying linearly to 0 over the cooldown | shipped immigration hysteresis lever (WP10b-2), retained after the matched v1.1 sweep; 0.20 remains exploratory pending counterfactual and held-out evidence; Docs/DemographyQoLValidation-v1.1.md |
| `TradeRange` | 6 | 6 | hexes between a camp and a remembered partner's recorded tile within which it may send a requisition | shipped trade lever (Docs/Trade.md), validated 1-20; `TradeEnabled` (plan of record: true by default and in OpeningConfig) is a boolean, not listed; saves without these fields load with trade disabled |
| `TradeRequisitionsPerCamp` | 3 | 3 | requisitions a camp sends per turn (K), nearest partners first | shipped trade lever, performance bound O(camps K) |
| `TradeListLength` | 3 | 3 | goods in a requisition's ranked want and give lists (W); the responder evaluates W x W pairs | shipped trade lever, performance bound O(camps K W^2); food levers `TradeFoodEnabled` (true) and `TradeFoodSafeOnly` (false) are booleans, not listed |
| `TradeExportLabourShare` | 0 | 0 | fraction of a seller's resident turn that goods made to order for export may take (capacity bound; also bounded by spare food inputs) | shipped 0 (stock-only trade until the planner prices tool time, Docs/PlannerTradeStorageDesign.md §3.11); 0.25 is the measured make-to-order setting |
| `GoodsBaseStoragePerResident` | 2 | 2 | goods units each resident stores without Pots | phase S storage lever (Docs/PlannerTradeStorageDesign.md), uncalibrated; only while GoodsStorageEnabled (false by default and in OpeningConfig; saves without it load off) |
| `GoodsStorageSpacePerUnit` | 20 | 20 | food units of Pot space one stored goods unit takes | phase S storage lever, uncalibrated; the same for every counted good |
| `TradeMargin` | 0.1 | 0.1 | gain over loss a side requires, (1 + m); kin use m (1 - affinity) | shipped trade lever, uncalibrated design baseline |
| `TradeDistanceCostPerHex` | 0.01 | 0.01 | fraction of the received good's value lost per hex of distance | shipped trade lever, uncalibrated design baseline |
| `BaseBirthRate` | 0.045 | 0.045 | annual continuous crude birth rate; `b = BaseBirthRate * realized food satisfaction` in the physical model | locked v1.1 coefficient; old saves use the same field in their legacy model |
| `QoLMortalityElasticity` | 1 | 1 | legacy-only exponent in `d(Q) = d0 Q^-a` | retained solely for `LegacyQoLNetGrowth`; it is not read by physical survival |
| `ExposureMortalityRate` | 0.0325550988811 | 0.0325550988811 | annual uncovered exposure hazard; clothing and housing each remove 45% linearly | physical v1.1 coefficient |
| `CrowdingMortalityRateAt1000` | 0.0313083675839 | 0.0313083675839 | annual crowding hazard at 1,000 before mitigation | physical v1.1 coefficient; exponential slope `CrowdingExponent = 0.00001` |
| `DiseaseMortalityRateAt1000` | 0.010436122528 | 0.010436122528 | annual disease hazard at 1,000 before mitigation | physical v1.1 coefficient; exponential slope `DiseaseExponent = 0.000027161883008306556` |
| `DemographicLogBandWidth` | 0.05 | 0.05 | deterministic global width in log population | v1.1 analytical propagator; nonconvergence fails explicitly |
| `MinimumHerdHerders` | 1 | 1 | herders the Value planner always keeps managed for a camp with animals (the seed herd, 1 herder = AnimalsPerHerder animals); the herd-labour lever `HerdLabourEnabled` (plan of record: true in OpeningConfig and the API default; saves without it load false) is a boolean, not listed | shipped herd-labour seed floor (Docs/HerdLabour.md); saves without it load the default |
| `PlanningHorizonYears` | 100 | 100 | years | shipped forecast horizon |
| `LandBiomassMultiplier` | 63 | 63 | relative land biomass multiplier | shipped new-world calibration |
| `LandFoodRegeneration` | 0.03 | 0.03 | fraction per legacy BaseDays profile | shipped land recovery input |
| `LandSafeUseRatio` | 0.5 | 0.5 | fraction of sustainable production | shipped land extraction threshold |
| `CropMoistureReference` | 0.5 | 0.5 | local soil moisture at which crop suitability reaches one | branch crop calibration; 0 disables the response in older saves |
| `CropMoistureExponent` | 2 | 2 | exponent in min(1, (soil moisture / reference)^exponent) | branch crop calibration; applies only to cultivated food and managed renewal |
| `RichGatherableFraction` | 0.125 | 0.125 | fraction | shipped new-world accessibility |
| `GrasslandGatherableFraction` | 0.05 | 0.05 | fraction | shipped new-world accessibility |
| `AridGatherableFraction` | 0.025 | 0.025 | fraction | shipped new-world accessibility |
| `TundraGatherableFraction` | 0.04 | 0.04 | fraction | shipped new-world accessibility |
| `MaterialReserveHorizonYears` | 20 | 20 | years | shipped new-world duration |
| `UsefulFinishedGoodsReserveYears` | 20 | 20 | years | shipped new-world duration |
| `GrowthReserveYears` | 30 | 30 | years | shipped physical reserve target |
| `MinimumStorageYears` | 20 | 20 | years | shipped physical storage floor |
| `MaximumStorageYears` | 80 | 80 | years | shipped physical storage ceiling |
| `DecayHalfLifeYears` | 80 | 80 | years | shipped cultivation capital half-life |
| `CultivationMarginalEffortMultiplierPerTenth` | 16 | 16 | multiplier per 0.1 q above baseline | shipped new-world calibration |
| `PrimitiveAgricultureSupportedIntensity` | 0.4 | 0.4 | q | shipped primitive intensity anchor |
| `StoneFarmToolsSupportedIntensity` | 0.45 | 0.45 | q | shipped Stone Farm Tool tier |
| `FarmToolFarmerYearsPerUnit` | 20 | 20 | Farmer-years per tool | shipped consumption calibration |
| `FishingToolFisherYearsPerUnit` | 20 | 20 | harvest-Fisher-years covered per Fishing Tool unit | Fishing Tool service; coverage affects harvest only; absent saves receive 20 |
| `FishingToolHarvestMultiplier` | 1.5 | 1.5 | catch multiplier for tool-covered harvest work | Fishing Tool benefit; covered catch is 1.5x and tool service has no biology effect |
| `PotStorageFoodPerUnit` | 80 | 80 | food units per Pot | shipped storage calibration |
| `PotDecayPerReferenceTurn` | 0.1 | 0.1 | fraction per 20-year reference turn | shipped decay calibration |
| `CultivationRegenFlux` | 0.65 | 0.65 | managed recovery coefficient | shipped cultivation calibration; API default (not serialized in OpeningConfig) |
| `StoneHerdingToolAnimalsPerHerder` | 2.69 | 2.69 | animals per Herder | shipped Husbandry calibration |
| `HerdingToolCoverageYearsPerUnit` | 20 | 20 | coverage years per tool unit | shipped duration calibration |
| `SocialCohesionExponent` | 2 | 2 | exponent beta in S(N) | shipped QoL cohesion calibration |
| `CohesionBandScale` | 220 | 220 | people (N_band: the cohesion scale of a camp with no housing) | shipped derived-cohesion calibration (Docs/SocialCohesion.md); replaces the technology-labelled CohesionScale* fields, which old saves carry and ignore |
| `CohesionHousingGain` | 7.1 | 7.1 | dimensionless k in N_s = N_band (1 + k H) | shipped derived-cohesion calibration (Docs/SocialCohesion.md); saves without it load the default |
| `LightHousingPermanence` | 0.21 | 0.21 | dimensionless p_tent: how much of a tent-sheltered person's housing counts in H (0 to 1) | shipped derived-cohesion calibration (Docs/SocialCohesion.md); saves without it load the default |
| `LightHousingPeoplePerUnit` | 3 | 3 | people sheltered per Light Housing unit (tent); fixed Housing shelters HousingPeoplePerUnit = 4 | shipped tent capacity (Docs/SocialCohesion.md); saves without it load the default |
| `ValueCurveSteepness` | 3 | 3 | dimensionless lambda in exp(-lambda c) | shipped value-rule calibration (used by the Value planner rule, the default PlannerFulfilment; ignored under Uniform) |
| `DiscountRatePerYear` | 0.01 | 0.01 | per year (r) | shipped value-rule calibration (used by the Value planner rule, the default PlannerFulfilment; ignored under Uniform) |
| `PersonLifeYears` | 30 | 30 | years (L_person = 1 / (1 / PersonLifeYears + r)) | shipped value-rule calibration (used only by the Value rule's expansion valuation; ignored under Uniform) |
| `FoodRiskWeight` | 0.1 | 0.1 | fraction of food-security value (rho) | risk placeholder (reserve-refill food in the expansion valuation; Pots in WP4a); Value rule only, calibration target once disasters exist |
<!-- CURRENT_CONFIG_TABLE:END -->

## Consistency check

Run `python Tools/Docs/Check-CurrentContract.py`. It checks the generated values
against the current JSON, validates links in this index, confirms cited test
files and CLI entry points exist, and confirms the named current source fields
remain available. It does not build or run the simulation.

This local index does not synchronize any external Google Drive authority.
`Docs/DesignSpec.txt` remains a historical source and was not rewritten.

## Related issue boundaries

Closed fixes [#1](https://github.com/GeeseGaggle-211/Anthropocene/issues/1)
(terrestrial Farmer claims), [#2](https://github.com/GeeseGaggle-211/Anthropocene/issues/2)
(historical feedstock alignment), [#3](https://github.com/GeeseGaggle-211/Anthropocene/issues/3)
(output-based tool consumption), [#4](https://github.com/GeeseGaggle-211/Anthropocene/issues/4)
(absolute Pot capacity/depreciation), [#5](https://github.com/GeeseGaggle-211/Anthropocene/issues/5)
(field tooling), [#6](https://github.com/GeeseGaggle-211/Anthropocene/issues/6)
(Wood coupling), [#7](https://github.com/GeeseGaggle-211/Anthropocene/issues/7)
(material/textile physical units), [#8](https://github.com/GeeseGaggle-211/Anthropocene/issues/8)
(Housing mix; its Wood/Clay input now belongs to the Housing Material recipe), and [#16–#19](https://github.com/GeeseGaggle-211/Anthropocene/issues/19)
(managed herds, breeding, historical validation and pastoral crafts) remain
implemented except where the normative prior-cohort/one-horizon contract
explicitly supersedes their earlier ordering. [#14](https://github.com/GeeseGaggle-211/Anthropocene/issues/14)
and #18 are historical validation cohorts, not #33 acceptance evidence.
[#20](https://github.com/GeeseGaggle-211/Anthropocene/issues/20) is a completed queue workflow.
[#21](https://github.com/GeeseGaggle-211/Anthropocene/issues/21) is implemented at
`8fa6e7c`; [#22](https://github.com/GeeseGaggle-211/Anthropocene/issues/22)
keeps accepted movement and economic preparation compatible;
[#25](https://github.com/GeeseGaggle-211/Anthropocene/issues/25) supplies the
vegetation split but its old land damage wording yields to the frozen scope.

The current work implements [#26](https://github.com/GeeseGaggle-211/Anthropocene/issues/26),
[#28](https://github.com/GeeseGaggle-211/Anthropocene/issues/28),
[#33](https://github.com/GeeseGaggle-211/Anthropocene/issues/33), and this index.
[#27](https://github.com/GeeseGaggle-211/Anthropocene/issues/27) has implementation
evidence but remains open on GitHub at this review. Remaining design choices:
[#29](https://github.com/GeeseGaggle-211/Anthropocene/issues/29) harvest cadence,
[#30](https://github.com/GeeseGaggle-211/Anthropocene/issues/30) capital/technology curves,
[#31](https://github.com/GeeseGaggle-211/Anthropocene/issues/31) subsequent discovery,
[#32](https://github.com/GeeseGaggle-211/Anthropocene/issues/32) Fishing capability,
[#34](https://github.com/GeeseGaggle-211/Anthropocene/issues/34) resource entitlement,
[#23](https://github.com/GeeseGaggle-211/Anthropocene/issues/23)/
[#24](https://github.com/GeeseGaggle-211/Anthropocene/issues/24) Elder policy,
[#9](https://github.com/GeeseGaggle-211/Anthropocene/issues/9)/
[#10](https://github.com/GeeseGaggle-211/Anthropocene/issues/10) later technologies,
[#11](https://github.com/GeeseGaggle-211/Anthropocene/issues/11) expeditions,
[#13](https://github.com/GeeseGaggle-211/Anthropocene/issues/13) logistics and
[#15](https://github.com/GeeseGaggle-211/Anthropocene/issues/15) daughter societies.
Ticket state is workflow metadata, not an override of the current user contract.


## Smooth calendar (opt-in integration)
See [SmoothCalendar.md](SmoothCalendar.md) for the explicit new-game profile, legacy-save boundary and one shared post-opening horizon. Demographic balance diagnosis is deferred; no mortality or planner objective is changed.
