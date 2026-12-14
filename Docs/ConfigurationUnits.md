# Configuration units

## Opt-in food preservation

`SimulationConfig.Preservation` defaults to null, including absent-field saves.
When supplied, `StorageMultiplier=2` is a dimensionless food-per-pot multiplier;
`DistancePenaltyReduction=0.5` is the avoided fraction of each extra fishing
step's loss at full pottery coverage; `PotsPerResident=0.1` is the full-coverage
stock per resident; and `PracticePerYear=1` is the maximum village practice
per physical year under full coverage, handling and motive. All must be finite;
storage is at least one, loss reduction lies in [0,1], and the two rate/coverage
denominators are positive. Progress uses the existing craft mastery threshold.
See [FoodPreservation.md](FoodPreservation.md) for the exact signals and stacking.

## Opt-in subsistence settings

`SimulationConfig.Subsistence` defaults to null. The annual-food and civic
experimental presets supply a block and enable both resident-Fishing prerequisites
(`NeolithicFishingEnabled`, `CorrectedAquaticSeasonalPressureEnabled`); the general opening and absent-field saves
do not. Its defaults are:

| Field | Default | Units and effect |
|---|---:|---|
| `ClaimsEnabled`, `NetmakingEnabled`, `DairyingEnabled` | true | Independent booleans within an explicitly supplied block. |
| `RelaxMobileCampSpacing` | false | Experimental profiles set true: mobile distance 1, village distance remains `MinimumCampSpacing` (3). |
| `IdentifyVisibleFishingCrews` | false | Experimental profiles set true: actual fish catch at visible grounds identifies the source without home visibility. |
| `EfficientNetCrafting` | false | Experimental profiles set true: half fiber/stone/wood per net, 1.25 times craft output rate. |
| `NetHarvestMultiplier` | 1.5 | Additional equipped catch multiplier after Netmaking; no effect on bare Fisher work. |
| `NetFiber` | 0.5 | Fabric-equivalent plant feedstock per Fishing Tool, multiplied by `PlantFoodPerFabricUnit` and halved under `EfficientNetCrafting`; wood/stone/labor and service wear still apply. |
| `DairyFoodMultiplier` | 1.5 | Multiplier on the existing eligible living-animal food receipt after Dairying. |
| `MilkingLaborShare` | 0.2 | Fraction of assigned Herder time reserved for milking when eligible dairy animals are owned. |
| `DairyForageMultiplier` | 1.15 | Multiplier on eligible managed animals' physical forage requirements and forecasts. |

Camp `FishHomePercent` and `PastureHomePercent` are independent integer percentages
in [0,100], initially 70. `Automatic` allows the Elder to adjust them using owner-local
nutrition, own resource shortfall and PR #53 civic/cooperation signals. New automated
non-player camps enable it; the human camp defaults to manual. `OveruseFish` and
`OverusePasture` are explicit visitor decisions, initially false. A changed percentage
redistributes existing rights deliberately; unchanged policy never resets a quota.
[NeolithicSubsistence.md](NeolithicSubsistence.md) defines the stock-backed ledger.

The September 20 Neolithic recipe, absolute worker-time, Housing, Fabric and
expectation constants/sweeps are listed in
[NeolithicRealignment.md](NeolithicRealignment.md#centralized-calibration-and-sweeps).
Both recipe coefficients are 1.0; Housing uses one total Wood/Clay unit.

The HV1 animal-unit derivation and provisional productivity/growth proposals
are in [HerdValuationGrounding.md](HerdValuationGrounding.md). At the shipped
consumption and interval units, a fully managed animal unit supplies four food
per year (one person's meals). It is an aggregate production unit, not one
livestock head. Source verification is pending proxy access; none of the
proposed ranges has changed the shipped configuration.

Current contract: `SimulationConfig` and `OpeningConfig.json` version 7. Serialized defaults must match the C# defaults. [EcologyFoundation.md](EcologyFoundation.md) describes the equations and [Validation.md](Validation.md) records the tests. The prototype uses abstract food/water quantities, not kilograms or litres.

Resident Fishing remains opt-in: `NeolithicFishingEnabled` and
`CorrectedAquaticSeasonalPressureEnabled` are both false in the general
opening and in legacy saves where either field is absent. Fishing-enabled
worlds require both gates and DemandControl. Feature-enabled Watercraft opens
the shared goods economy; a legal Shallows/Lake source is separately required
for resident fishing preparation. Fishing Tools cover 20 harvest-Fisher-years
per unit and apply a 1.5x multiplier to covered catch only. The Fishing Tools
production priority defaults to 0.10. See
[NeolithicFishingImplementationPlan.md](NeolithicFishingImplementationPlan.md)
for the full feature boundary and validation gates.

| Fields | Meaning and units |
|---|---|
| `BaseDays` (91.25) | Days in one climate/profile interval; four ordered seasons per cycle. Also the reference duration for legacy consumption/production tuning. |
| `TurnDays` (7,300), `MinDays`, `MaxDays` | Player-decision duration and allowed limits, in days. Resolution captures its duration once. |
| `DaysPerYear` (365) | Converts days to annual rates. |
| `PracticeDays` (7,300) | Reference days for one unit of lifestyle/practice exposure. Changing player-turn duration does not change this reference. |
| `Neolithic.MaterialReserveHorizonYears` (20), `UsefulFinishedGoodsReserveYears` (20) | Physical reserve durations in years. Current-turn material demand adds `MaterialReserveHorizonYears` at the current turn rate; Cloth adds the finished-goods duration to current consumption. The defaults equal one 20-year reference turn, while legacy `*Turns` fields migrate at load. |
| `MajorityEligibilityYears` (200), `ForcedTransitionYears` (240) | Society-era durations in years, converted to persisted day thresholds when ownership is created. |
| `StarvationGraceTurns` (2) | Legacy mode counts player turns. `PhysicalMortalityV1` converts this compatibility setting against `Neolithic.ReferenceTurnYears`, so the default grace is 40 physical years and can expire at an event boundary inside an arbitrary turn. |
| `Food`, `PotentialFood`, `Freshwater`, `CarriedFood`, camp `Food` | Stocks. Human-gatherable Food is part of PotentialFood, not an extra stock. |
| Season `MaxFood`, `MaxPotentialFood`, `MaxFreshwater` | Generated seasonal capacity targets before current condition/accessibility and the optional opening adapter. |
| Season `FoodRecoveryPerDay`, `BiomassRecoveryPerDay`, `WaterRecoveryPerDay` | Daily exponential relaxation rates. These are authoritative generated/saved rates; the resolver never treats them as per-turn fractions. |
| `FoodRegeneration`, `LandFoodRegeneration`, `WaterRecovery`, `OasisFoodRegeneration`, `OasisWaterRecovery` | Generated recovery inputs: dimensionless fractions over `BaseDays`, converted once using `-ln(1-f)/BaseDays`. `LandFoodRegeneration=0.03` controls ordinary generated land; the legacy `FoodRegeneration=0.4` still controls lakes. Oasis and other aquatic rates remain separate. Land climate modifies the land input before conversion. Stored seasonal daily rates, not these generator inputs, govern loaded worlds. |
| `LandBiomassMultiplier` (63), `LandSafeUseRatio` (0.5) | One generated-land stock multiplier applied before deriving total biomass and initial `G`/`B`, and a retained land pressure diagnostic threshold. The multiplier does not alter each habitat's natural human-accessible fraction. Current land use does not write `LandCondition`. |
| `Neolithic.CultivationMarginalEffortMultiplierPerTenth` (16) | Multiplies marginal field-building and maintenance effort above the soft `q=0.4` Neolithic threshold. It increases cost without imposing a hard intensity cap; existing saves retain their stored setting. |
| `CultivationRegenFlux` (0.65) | Dimensionless multiplier for operated managed food recovery, proportional to field intensity `q`, total biomass, the stored biomass daily rate and operating fraction. Potential input can overflow the bounded tile; it is not guaranteed realized food. |
| `FishingToolFisherYearsPerUnit` (20), `FishingToolHarvestMultiplier` (1.5) | Harvest-Fisher-years of tool service per unit and the covered-catch multiplier. Tools affect resident harvest only, not maintenance, biology or ecology; saves missing these values load the defaults. |
| `CropMoistureReference` (0.50), `CropMoistureExponent` (2) | Branch crop suitability is `s = min(1, (local soil Moisture / reference)^exponent)`. It multiplies the cultivated accessibility increment and managed renewal, preserving biomass, natural food and wet-site capacity/renewal. Reference zero disables the response; saves lacking these fields load reference zero and exponent two. Validate reference in [0,1] and finite positive exponent. |
| `CropHarvestingOnly` (true for new worlds) | Branch farmer productivity applies only to the inferred crop share of the current finite food pool; wild gathering retains its base rate. Uses a stock-weighted harmonic work rate shared by planning, forecasts and claims. Also selects fission support without unbuilt daughter fields. Saves lacking the field load false, preserving the flat farmer bonus and legacy fission estimate. See [CropHerdBalanceValidation.md](CropHerdBalanceValidation.md). |


| Aquatic productivity and upwelling | See [AquaticFoodWeb.md](AquaticFoodWeb.md): Shallows G/B=0.25; lakes G/B=0.5; Ocean=0.1. Ordinary Shallows G=45P. Land-adjacent Shallows cannot upwell; on outer-shelf Shallows, upwelling multiplies capacity by 1+4u and renewal by 1+u. Renewal inputs are 0.65/Shallows, 0.08/Ocean and FoodRegeneration/lakes, converted to daily rates before multiplying by P. |
| Aquatic condition recovery | Generator 11 uses 0.1 times the mean saved daily biomass-renewal rate, independent of terrestrial vegetation. Generator 7–10 retains its original recovery. |
| `LandCondition`, `AquaticCondition` | Stored normalized values, 0 to 1. Current land mechanics preserve `LandCondition` exactly, including quiet projection and timber extraction; aquatic condition still follows its own turnover and use rules. |
| `ConditionRecoveryPerYear` (0.003093770185904377) | Retained historical annual land-condition relaxation coefficient, exactly `-ln(0.94)/20`. It is inactive for current land mechanics and remains serialized for compatibility. |
| `LowPotentialRecoveryMultiplier` (0.5), `HighPotentialRecoveryMultiplier` (1.5) | Retained land-condition recovery multipliers; current land mechanics do not apply them. |
| `SafeUseRatio` (1), `SustainableProductionFraction` (0.5), `PressureExponent` (2) | Dimensionless safe-use threshold, conservative fraction of natural renewal, and overshoot exponent. Managed cultivation flow is added once after applying the natural-production fraction. Current land pressure does not change `LandCondition`. |
| `CultivationVegetationDisplacementStart` (0.5) | Physical cultivation intensity q at which standing natural vegetation services begin to decline; retention falls linearly to zero at q=1. It does not reduce total biomass capacity or LandCondition. |
| `LandUseDamagePerYear`, `AquaticUseDamagePerYear` (both 0.03) | The land coefficient is retained but inactive in current Neolithic mechanics. The aquatic coefficient applies to realized aquatic overshoot. Drinking and unmet demand contribute zero damage. |
| `GatherFraction` | Dimensionless fraction over `BaseDays`; duration conversion is `1-(1-f)^(duration/BaseDays)`. |
| `GatherPerPerson`, `HunterForagePerPerson`, `FishPerPerson` | Abstract food per participating person per `BaseDays`. Land and passive aquatic gathering share one labor ceiling. |
| `PopulationScale` | Person-count normalization in the preserved gathering claim formula. |
| `RichGatherableFraction` (0.125), `GrasslandGatherableFraction` (0.05), `AridGatherableFraction` (0.025), `TundraGatherableFraction` (0.04) | Dimensionless natural human-accessible shares of total biomass, all uniformly halved from the earlier profile. Grazers retain access to all biomass; cultivation reaches full biomass at `q=1` only with full crop suitability (or the legacy neutral response). Rivers/oasis influence can raise the natural share. |
| `Consumption` | Abstract food per person per `BaseDays`; named roles do not change consumption. |
| `DemographicModel`, `BaseBirthRate` (0.045), `QoLMortalityElasticity` (1), `QoLMortalityEnabled` (OpeningConfig false) | New worlds select `PhysicalMortalityV1`, where the annual crude birth rate is `b = BaseBirthRate * realized food satisfaction` and QoL fields are not read by demography. `LegacyQoLNetGrowth` retains the dimensionless elasticity and optional `d(Q) = (b0 - AnnualHumanGrowthRate) Q^-a` ceiling for old saves and controlled comparisons. An absent selector loads the legacy model; see [DemographyQoLContract-v1.1.md](DemographyQoLContract-v1.1.md) and [QoLMortality.md](QoLMortality.md). |
| `Neolithic.LightHousingDecayPerReferenceTurn` (0.10), `AnimalFabricPerLightHousing` (1), `LightHousingBuilderOutputPerBaseDays` (0.03125) | Independent portable-shelter decay per 20-year reference turn, Animal Fabric units per tent, and fully efficient Builder output per `BaseDays`. Retention over `y` years is `(1-decay)^(y/ReferenceTurnYears)`. Craftspersons retain their generalist route. Missing old-save fields reproduce the historical shared fixed-Housing values. |
| `Neolithic.SpecialistScaleMaxBonus` (0), `SpecialistScaleOnsetPopulation` (100), `SpecialistScalePopulation` (400) | Bounded specialist-only concentration multiplier `1 + Bmax(1-exp(-max(0,N-N0)/Nscale))`, using local residents `N`. It applies only to the matching craft or material-extraction specialist task; Gatherers, Craftspersons and raw food production are unchanged. The bonus remains disabled in new worlds because the demographic sweep rejected every tested nonzero calibration; old saves lacking the fields also use no bonus. See [DemographicStructureCalibration.md](DemographicStructureCalibration.md). |
| `HerdLabourEnabled` (false, opt-in), `MinimumHerdHerders` (1) | Herd-labour coupling ([HerdLabour.md](HerdLabour.md)). The lever makes the Value planner staff herders on the labour price like any other claim, choose a herd size `HerdTarget` (animals) and slaughter the animals above it after breeding (carcass food = `SpeciesDefinition.FoodYield` food units per animal). `MinimumHerdHerders` is the seed herd in herders (each manages `AnimalsPerHerder` animals, or `StoneHerdingToolAnimalsPerHerder` when tool-covered) that stays managed whatever its value. Validation: `0 <= MinimumHerdHerders <= 1000`. Older saves load the lever off (unconditional herder reservation, no slaughter) and the seed at its default. |
| `SharedCropHerdAllocationEnabled` (false, opt-in) | The Value planner uses one food ledger and a bounded local field-operation/herd portfolio ([SharedAllocationValidation.md](SharedAllocationValidation.md)). This enables joint retention, breeding and controlled slaughter even when `HerdLabourEnabled` is off. Current spare work may be free; discounted future maintenance, harvesting and covered-tool replacement keep the selected labour price. Explicit expansion work is reserved before existing-field upkeep, allowing partial operation and decay. Primary technology does not select the portfolio. Missing saved fields load false; Uniform and manual plans keep their existing valuation rules. Animal units, yields, rates and the minimum seed floor are unchanged. |
| `AnnualHumanGrowthRate` | Legacy annual net-growth ceiling and the preserved N=24 calibration anchor. It is not a runtime birth/death input under `PhysicalMortalityV1`. |
| `DemographicGrowthMultiplier` | Dimensionless local modifier retained only by `LegacyQoLNetGrowth`; it cannot alter the specified physical birth law or negative net growth. |
| `GrowthSurplusRatio` | Legacy serialized surplus-support setting retained for save/config compatibility; ordered food allocation no longer uses it. |
| `GrowthReserveYears` (30) | Physical duration of the full operating-food reserve. Its stock target is `population × Consumption / BaseDays × DaysPerYear × GrowthReserveYears`; it is refilled before growth food and bounded by natural plus Pot storage. |
| `Mortality` | Dimensionless legacy-starvation attrition fraction per reference interval. Legacy mode keeps the discrete rule. Physical mode uses the mutually exclusive named continuous compatibility hazard `-ln(1 - Mortality * (1-F)) / Neolithic.ReferenceTurnYears` after its physical grace boundary. |
| `MinimumStorageYears` (20), `MaximumStorageYears` (80) | Physical natural-food retention capacity, interpolated by the existing climate profile. Capacity is `population × Consumption / BaseDays × DaysPerYear × storage years`; it does not shrink when player turns shorten. It is a capacity rule, not a spoilage model. |
| `GrowthReserveTurns`, `MinimumStorageGenerations`, `MaximumStorageGenerations` | Legacy save/configuration inputs retained for compatibility. When physical-year fields are absent, they convert against `Neolithic.ReferenceTurnYears` (20 years), independent of the saved `TurnDays`; loaded physical inventories are unchanged. New runtime targets use the physical-year fields. An explicit zero legacy GrowthReserveTurns maps to a zero-year target. |
| `StartingReserveGenerations`, `HunterCarryGenerations`, `ExpeditionProvisionTurns`, `CampProvisionReserveTurns` | Existing starting-stock and logistics policies remain measured in their current player-turn/reference intervals; Issue #28 does not migrate these values. |
| `PotStorageFoodPerUnit` (80) | Absolute food capacity per Pot. It is never multiplied by turn duration. Pot depreciation continues to integrate over actual elapsed years. |
| `StartingFood` | Legacy nominal stock; generated camps receive the calculated complete starting reserve. |
| `CarryingCapacityPerHunter` | Minimum abstract food capacity per hunter. |
| `HunterCarryGenerations`, `ExpeditionProvisionTurns`, `CampProvisionReserveTurns` | Planning-horizon multiples of current interval consumption in departure/carry/reserve formulas. They deliberately remain gameplay abstractions. |
| `SupplyRange`, `CampMovement`, `HunterMovement`, `HerdMovement`, `WaterMovement` | Hex/path allowances per strategic decision. Camp/hunter/herd movement is 1/2/1, resolved once regardless of elapsed years. |
| `MinimumCampSpacing` (3) | Minimum hex distance between resolved camp destinations; a camp may always stay. Enforced at resolution and in order legality for observed camps. Older saves load 3. |
| `ContactExpiryTurns` (5) | Player turns after which a settlement contact that was not refreshed by a sighting, trade or kin event is dropped. A turn count, not years, because contacts are refreshed once per resolved turn. Older saves load 5. |
| `HinterlandReferencePopulation` (24), `HinterlandRingsPerTurn` (1), `HinterlandMaxRadius` (6), `ExploredMemoryTurns` (5) | Hinterland knowledge and decaying memory ([ContactKnowledge.md](ContactKnowledge.md)). A camp that has stayed `k` turns marks every tile within `R_h = min(HinterlandMaxRadius, VisionRadius + k * HinterlandRingsPerTurn, VisionRadius sqrt(N / HinterlandReferencePopulation))` hexes (radii in hexes, rounded down, never below `VisionRadius`; the reference population is in people, the area worked being proportional to people). `ExploredMemoryTurns` is a turn count, not years, because memory is refreshed once per resolved turn. `HinterlandMaxRadius` is validated at most 8 (217 tiles per camp per turn). Older saves load the defaults. |
| `ImmigrationEnabled` (true for new worlds; false when absent from an older save), `ImmigrationRadius` (4), `ImmigrationQualityWeight` (1), `ImmigrationDistanceCost` (0.01), `ImmigrationAttachmentCost` (0.02), `ImmigrationToSedentaryCost` (0.05), `ImmigrationToNomadicCost` (0.15), `ImmigrationDeadband` (0.075), `ImmigrationMaxFraction` (0.10), `ImmigrationMinimumGroup` (4), `ImmigrationSourceFloor` (12), `ImmigrationReturnCooldownTurns` (3), `ImmigrationReturnPenalty` (0.10) | Immigration levers (WP10b, [Immigration.md](Immigration.md)): utilities are dimensionless QoL differences (QoL is a 0 to 1 ratio); the distance cost is per hex; the radius is in hexes; the deadband theta is both the utility a move must exceed and the width of the size ramp (a group of `floor(N * max fraction * clamp((dU - theta) / theta, 0, 1))` people, dimensionless fractions of residents); the minimum group and the source floor are people. Although the configured minimum group is 4, the default 10 percent cap means the smallest effective source is 40 residents (`min(floor(0.1 N), N - 12) >= 4`). A Physical-v1 daughter may receive immediately but may not initiate an outflow before its saved fission-eligibility turn. The return cooldown is in turns (0 disables hysteresis) and the return penalty is a dimensionless utility, added to the deadband for a flow back to a camp that just sent people and decaying linearly to zero over the cooldown. Per-turn evaluations, not years. Older saves load with `ImmigrationEnabled = false` and the defaults. |
| `FissionEnabled` (true), `FissionGainThreshold` (0.113), `FissionGainDiscourage` (0.080), `FissionGainEncourage` (0.0955), `FissionSearchFraction` (0.8), `FissionDaughterMargin` (0.05), `FissionHousingRelief` (0), `FissionDaughterBuilderShare` (0.05), `FissionRadius` (4), `FissionMinimumDaughter` (12), `FissionDaughterCooldownTurns` (1), `FissionSiteSelection` (`EcologicalSupport`) | Fission levers (WP10a, recalibrated WP10c, [Fission.md](Fission.md)): the expected-gain thresholds G* are the dimensionless relative rise of the stayers' QoL (a ratio, `Q_after / Q_now - 1`) a split must deliver, one per policy (they are not monotone in policy because the policy also sets the daughter fraction, 15/30/40 percent); the fraction of G* at which a camp without a cached destination searches (dimensionless); the QoL the daughter may fall below the parent's (dimensionless QoL); the weight (0 to 1) of the stayers' housing relief in the gain; the share (0 to 1) of a daughter's people counted as Builders in her first-turn shelter estimate; hex radius of the destination ring; the smallest daughter cohort in people; and the additional complete post-founding turns before a Physical-v1 daughter may either fission or initiate immigration. Cooldown 1 means first eligibility at the close of the second full daughter turn; it does not block immigration into the daughter. Zero restores next-turn eligibility. Existing camps and older camp saves have an absolute eligibility boundary of 0, and the gate is not applied to the exact legacy-demography path. `FissionSiteSelection` is a save-stable enum: the shipped `EcologicalSupport` keeps historical single-site ordering; `AcceptedRenewableFood` and `AcceptedAggregateWelfare` are unpromoted calibration modes that evaluate a bounded four-site shortlist through the unchanged common acceptance gate. Under the unified Physical-v1 candidate, G* is provisionally mapped to the common absolute mover threshold and `FissionSearchFraction` lowers only a physically valid optimistic upper-bound request; it is not a separate acceptance gate. Per-turn evaluations, not years. Older saves load with `FissionEnabled = false` and the defaults. The daughter fractions (15/30/40 percent) and affinities (0.5/0.9/1.0) are fixed design constants in `Kinship`. |
| `HuntEfficiency` | Expected animals harvested per participating hunter per `BaseDays`, before variance, contact, breeding protection and fieldcraft. |
| `HuntVariance`, `HuntBreedingReserveFraction`, `SustainableHerdGrowthRetention` | Dimensionless harvest variance and animal protection fractions. |
| `SustainableHuntPopulation` | Person threshold for preserving part of the herd's growth. Opening balance scaffolding. |
| Species `FoodConsumption`, `FreshwaterConsumption` | Abstract food/water per animal per `BaseDays`; managed animals use the same source ledgers as human ecological claims. |
| Species `GrowthRate` | Annual exponential reproduction rate. Managed reproduction uses current-generation realized nutrition after starvation; wild reproduction retains the existing capacity/fission rules. Managed herds have no domestic capacity clamp. |
| Species `FoodYield`, `MaximumHerdSize`, `MinimumAnimals`, `MaximumAnimals` | Food per killed animal; herd ceiling and generation/placement count bounds. |
| `AnimalsPerHerder` (2), `AnimalFoodPerManagedAnimal` (1) | Managed baseline capacity in animals per Herder and dimensionless renewable AnimalFood support per fully fed/managed animal. Actual food multiplies live `Consumption` by elapsed `BaseDays` intervals; AnimalFood enters the common useful-food budget. |
| `AnimalFoodNutritionExponent`, `AnimalManagementExponent` (both 1) | Dimensionless exponents applied to renewable output only. They do not alter biological reproduction nutrition. |
| `ManagedHerdDefaultsInitialized` | Optional save migration marker. Missing legacy managed-herd tuning fields receive current defaults; a present marker preserves legitimate zero values and rejects non-finite values. |
| Species environment/relief/oasis affinities, `MovementHabitatWeight` | Dimensionless habitat preferences. They do not alter elapsed movement allowance. |
| `ExperienceThreshold`, `CarryoverFloor` | Practice-point thresholds. Carryover multiplier is dimensionless. |
| `SecondaryTechnologyThreshold` (225) | Practice points of post-breakthrough (Neolithic) practice that grant a secondary technology. Practice credits are population-sized (a camp credits about its resident count per 20-year turn), so a fixed 225 is reached within one to three turns by any camp of a few hundred people; see `HusbandrySettling.md` for the measured effect and sensitivity. Older saves load 225. |
| `TradePracticePerValue` (0) | Practice points per unit of traded goods value credited to the receiving Society's domain (`TechnologyDiscovery.RecordTradePractice`). 0 keeps the hook inert until trade exists. Older saves load 0. |
| `SettledHerdGrowthPenalty` (0.35) | Dimensionless fraction of a husbandry-primary camp's forecast herd food that settling forfeits (Value rule; measured stationary-to-mobile support 1/1.6 gives about 0.375). 0 disables the settling cost. Older saves load 0.35. |
| Proficiency thresholds, impact reductions, yield/practice multipliers, passive aquatic practice share | Dimensionless task effects, separate from the society-owned practice histories that drive them. No independent specialist proficiency is active yet. |
| `PassiveAquaticFishingPracticeShare` (0.5) | Fraction of passive aquatic food's practice weight credited to Fishing; the remainder goes to Gathering. Does not scale harvested food. |
| `HuntingPracticeMultiplier` (3.25) | Hunting experience intensity after food-share normalization. Successful retained harvest and unsuccessful practice both use this base weight; no additional successful-hunt multiplier applies. It does not change carcass food. |
| Temperature thresholds, climate temperatures/amplitude/latitude gradient | Degrees Celsius or temperature contrasts over normalized latitude. Climate is an approximate generator, not a weather forecast. |
| `ElevationMetersPerUnit` (12000), `LapseRateCPerKm` (6.5) | New-world altitude is `(Elevation - SeaLevel) × metres/unit`; cooling is positive altitude in km × C/km. The conversion is game calibration; the lapse rate is a standard-atmosphere approximation. Final hydrological heights correct temperature and the conserved rain/snow partition before ecology. See [TerrainClimateAudit.md](TerrainClimateAudit.md). |
| `LapseRate` (28), legacy altitude mode | C per normalized height unit above sea level, used only when `ElevationMetersPerUnit=0`. Older saves missing the physical fields load this mode and retain their stored climate. |
| `DrainageTerrainEnabled` (true for new worlds) | Generation-only ancient-margin erosion and river-bank incision, followed by final-height climate correction. Missing in older saves: false, with saved terrain unchanged. Height cuts use normalized elevation; at the default physical scale 0.005 is 60 m. See [DrainageTerrain.md](DrainageTerrain.md) for bounded age/flow proxies, graph constraints and lake-bank grading. |
| Rain, moisture, runoff, evaporation, moisture decay, wind, soil and oasis influence inputs | Dimensionless generator fields/transport coefficients. They create fixed seasonal profiles and are not per-turn ecology changes. |
| Season `RegionalMoisture` / `Moisture` | Normalized 0–1 climate water balance excluding local subsidy / local soil water including river, lake and oasis subsidy. Environment and climatic vegetation use the former; land productivity, habitat and observed moisture use the latter. Aquatic food uses separate profiles. Both are saved. |
| `OasisVegetationMoisture` (0.45) | Local soil-moisture floor multiplied by oasis influence; never changes regional moisture. |
| Hydrologic vegetation reference (70), river/lake soil subsidy (0.65) | Provisional generation constants: abstract seasonal freshwater capacity for full vegetation uplift, and normalized local soil subsidy. Uplift can reach Medium; High requires climatic support. |
| `VegetationWarmthRange`, `VegetationMoistureRange`, potential thresholds and hysteresis | Temperature range, normalized moisture range and dimensionless classification/condition thresholds. Natural potential is generated once. |
| `HillsProductivity`, `HighlandProductivity`, `MountainProductivity` | Dimensionless generated productivity modifiers. Vegetation does not apply a second total-biomass productivity bonus. |
| `OasisFood`, `OasisFreshwater` | Abstract resource capacities. |
| `StartViability` (85) | Eligibility score as percent of starting food need. Land credit is the lesser of generated opening `G` and the stock recovered over one turn after opening `G` is fully taken; this avoids a one-time land bonanza. Aquatic credit uses the existing four seasonal renewal profiles. Both share the starting workforce and land/coastal labor ceiling. Herd-only biomass is excluded. |
| `StartFreshwaterMinimum` (6) | Minimum accessible freshwater capacity in every season and minimum mean renewable freshwater per BaseDays; nonsaline sources only. Start placement now tests both, rather than initial stock alone. |
| Herd/oasis density, regional variation, spacing, initial-herd guarantees | Generator density/region/hex/count controls. Guaranteed nearby prey and disabled wild fission are explicit opening scaffolds. |
| `OpeningFoodMultiplier`, `InitialDomesticAnimals`, `CultivationMoisture` | Optional opening-adapter reward multiplier, animal count and placement threshold. They are not the future cultivation/domestication model. |
| `GenerationBudgetSeconds`, `GenerationBudgetMegabytes`, hover times | Diagnostics/UI budgets; they cannot influence authoritative simulation outcomes. |
| `SocialCohesionExponent` (2), `CohesionBandScale` (220), `CohesionHousingGain` (7.1), `LightHousingPermanence` (0.21), `LightHousingPeoplePerUnit` (3) | Dimensionless exponent beta, the cohesion scale of a camp with no housing N_band in people, the dimensionless housing gain k, the dimensionless share p_tent (0 to 1) of a tent-sheltered person that counts towards cohesion, and people sheltered per Light Housing unit (fixed Housing shelters `HousingPeoplePerUnit` = 4). QoL is `F · W · R · S(N)` with `S(N) = exp(-(N / N_s)^beta)`, `N_s = N_band (1 + k H)` and `H = min(1, (fixed people + p_tent · tent people) / N)` for the co-resident cohort; no technology selects the scale. Exponent, N_band and tent capacity must be positive, k non-negative, p_tent in [0, 1]. The retired `CohesionScalePaleolithic`/`Nomadic`/`Agricultural` fields are ignored in older saves and configs, which load these defaults (see Docs/SocialCohesion.md). Growth does not read QoL. |
| `PlannerFulfilment` (`"Value"`), `ValueCurveSteepness` (3), `DiscountRatePerYear` (0.01) | WP3 local value rule. `PlannerFulfilment` is a string, `"Value"` (default for new worlds and the code/`OpeningConfig.json` defaults: Cloth, Animal Fabric, Housing and Light Housing bought at a labour price `w`, with the value-driven production order for shared scarce inputs; Pots and tools keep the uniform share in the claim shares) or `"Uniform"` (every claim pursued to the same share of its useful demand, crafting-priority order). `ValueCurveSteepness` is the dimensionless λ in `v(c) = V·exp(-λ c)` (> 0); `DiscountRatePerYear` is the per-year rate r in the discounted housing life `L = 1/(k + r)` (>= 0; k = -ln(1 - HousingDecayPerTurn)/ReferenceTurnYears). Validated. Saves written before the field existed carry no value and load as `"Uniform"` (the `OnDeserializing` hook) so they continue exactly; the curve values load as these defaults. Serialized with the config, so part of `ConfigurationHash`. Selecting `"Uniform"` reproduces the pre-value-rule outcomes bit for bit. See ValueModelDesign.md. |

The authoritative food stocks remain the camp's PlantFood, AnimalFood and AquaticFood plus saved Pot inventory. `GrowthReserveYears`, `MinimumStorageYears` and `MaximumStorageYears` are physical target durations; a turn's actual meals still use its captured `TurnHorizon.ReferenceIntervals`, and Pot decay uses its actual elapsed years. This preserves one decision boundary and does not introduce daily economic passes.

The shared physical-food conversion is constant work per population request. It adds no map scan or planner pass; existing food budgeting still scales with active camps and their connected hunters, while site capacity reads the already selected tile's climate. At mature-empire and RL-training scales the extra state is three scalar config values, and saved physical inventories remain authoritative. Validation compares the exact 20-year receipts, reserve/storage/Pots targets under 20-year, 5-year, 1-year and 7-day turns, actual resolved meals and Pot decay, plus absent/custom/zero/repeated-save migrations and connected/remote hunter cohorts.

The time-invariance tests hold forcing and integrated claims constant. They do not require two separate player decisions to reproduce one combined decision: relocation, starvation grace, dispatch and policy reconsideration are deliberately decision-level events.

## Generator 10 spatial units

TerrainGeneration uses continuous longitude-periodic fields; lengths are normalized planetary distances, with local rasterization for hotspot cones. PlateCount controls tectonic provinces, not the number of continents. Archipelagos uses 30 narrow crustal ribbons with varied widths, branching and transverse rift gaps. Continents/Pangaea retain their generator-9 base crust fields.

Hotspots is the active-track budget; generation also attempts two extinct tracks per active track, or five for Archipelagos. Zero disables both populations. HotspotChainLength controls trajectory duration: four movement samples per configured unit, or ten for Archipelagos; extinct trajectories add zero to three units. It is no longer an exact island count. A moving Gaussian uplift window along a correlated two-dimensional drift path creates intermittent island groups. Radius/stride scale with map width; deviations use deterministic bounded normal samples. Relative age increases by 0.18 per movement sample, with extinct tracks starting at age 2–6. Signed subsidence allows older peaks to lie below sea level; only the youngest active window adds activity. These are dimensionless procedural chronology proxies, not years, measured plate velocities or literal volcanic lifetimes. SeaLevel, Uplift, ElevationNoise and Erosion remain dimensionless elevation/smoothing inputs.

ClimateGeneration limits its atmospheric grid to 256 x 128 and advects over 48 normalized travel steps per longitude circuit, with 240 spin-up iterations per season. MoistureDecay enters a per-transport-step retention proxy as pow(MoistureDecay,0.2), not once per gameplay tile. Evaporation, OrographicRain and Monsoon modulate ocean recharge, uplift extraction and seasonal winds. Rain/Snow/Runoff remain dimensionless forcing; they are not millimetres of precipitation.

Drainage retains supplied connected depressions from 0.008 normalized depth and screens basin area against max(6,worldTileCount*0.0007). This represents limited basin retention plus geologic spillway erosion, not an arbitrary replacement of large blue lakes with dry raised plateaus. The inflow/evaporation screen uses calibrated dimensionless annual precipitation/temperature proxies. Residual filled land is audited independently. See [WorldGeneration.md](WorldGeneration.md) for exact scope and limits.

## Field contact (#12)

`FieldDetectionRadius` is a bounded shortest-land-path length (default 12 steps).
`FieldContactRadius` is the corresponding contact path length (default 6 steps,
no greater than detection). Paths use traversable land only, including cylindrical
longitude wrapping; water and impassable mountains cannot be crossed. Contact is
independent of the unchanged two-hex player vision radius. A missing saved contact
radius loads as 2 for saves from the original implementation.
`FieldContactTurns` counts consecutive committed turn boundaries for a wild
herd and Society (default 6, or 120 years at the default twenty-year turn),
not annual or seasonal substeps. `SpeciesDefinition.CultivationAffinity` is
binary and distinct from `Domesticable`; goats, cattle, horses and camels opt in
for new worlds. Owned field intensity q supplies the
whole movement-score amplitude. `FieldDomesticationEnabled` is true for new
worlds and false when absent from a save. See [FieldDomestication.md](FieldDomestication.md).

## Opt-in Plough and irrigation

`Agriculture == null` preserves prior behavior. The explicit
`AgriculturalTechnologyOpeningConfig.json` profile uses the smoothed calendar.
`PloughMaintenance=1.50` is an absolute equipped maintenance tier;
`PloughHarvest=1.25` multiplies crop productivity only. Farm Tools retain their
existing 20 Farmer-year service life and production inputs.

`DevelopmentQ=.30`, `FertileMoisture=.50`, and `TargetMoisture=.50` are dimensionless.
`CanalBuilderYears=5` and `CanalHousingMaterials=10` are per completed segment;
commissioning also prepays one construction-horizon service period.
`UpkeepBuilderYears=.25` and `UpkeepHousingMaterials=.10` are per segment-year.
`AnnualDrinkingPerPerson=.10`, `AnnualApplication=1000` per full serviced tile,
and `AnnualThroughput=5000` per segment use abstract water units per physical
year. `Retention=.80` is the delivered fraction per segment. `SoilYears=500`,
`SoilReferenceQ=.40`, and `SoilCapacityGain=.50` define the capped soil clock and
maximum additive capacity advantage. `HydraulicTolerance=.00001` uses the
existing normalized elevation scale. These are provisional engineering
coefficients, not measured historical quantities. The [mechanics and save
contract](AgriculturalTechnology.md) and [smoothed-calendar validation](AgriculturalTechnologyValidation.md)
record their interpretation and evidence.
