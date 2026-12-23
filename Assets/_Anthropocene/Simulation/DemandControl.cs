using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    // The automatic economic allocation strategy (Docs/EconomicControlContract.md §15): one dispatch point for
    // TurnPlanner.AutomaticIntent and EconomicIntents.Automatic. "Legacy" is the Value/Uniform planner exactly as before.
    public static class EconomicAllocationStrategy
    {
        public const string Legacy = "Legacy", DemandControl = "DemandControl";
        public static bool IsKnown(string name) => name == Legacy || name == DemandControl;
        public static bool IsDemandControl(SimulationConfig cfg) => cfg != null && cfg.EconomicAllocation == DemandControl;
        // Human previews use the same strategy and settings as authoritative preparation.
        public static EconomicIntent Preview(WorldState w, Camp c, EconomicIntent settings)
            => Plan(w, c, settings, out _);
        public static EconomicIntent Plan(WorldState w, Camp c, EconomicIntent settings, out ProductionOrder production)
            => Plan(w, c, settings, null, out production);

        // TurnPlanning may supply the access plan it already built for this accepted destination. The normal path keeps
        // the same single physical-demand pass, which creates the access plan only when no reusable one was supplied.
        internal static EconomicIntent Plan(WorldState w, Camp c, EconomicIntent settings, FishingAccessPlan fishingAccess, out ProductionOrder production)
            => Plan(w, c, settings, fishingAccess, out production, out _);
        internal static EconomicIntent Plan(WorldState w, Camp c, EconomicIntent settings, out ProductionOrder production,
            out DemandController.Allocation allocation)
            => Plan(w, c, settings, null, out production, out allocation);
        internal static EconomicIntent Plan(WorldState w, Camp c, EconomicIntent settings, FishingAccessPlan fishingAccess,
            out ProductionOrder production, out DemandController.Allocation allocation, PlanningIndex index = null,
            bool allowExpeditionPlan = true)
        {
            allocation = null;
            if (SubsistenceClaims.Enabled(w))
            {
                settings = settings.Copy();
                var policy = settings.Subsistence ?? new SubsistencePolicy { Automatic = c.Player != 0 };
                settings.Subsistence = SubsistenceClaims.ChoosePolicy(w, c, policy, index);
            }
            if (IsDemandControl(w.Config)) return DemandController.Plan(w, c, settings, fishingAccess, out production, out allocation, index, allowExpeditionPlan);
            return EconomicPlanner.Plan(w, c, settings, EconomicPlanner.ConfiguredRule(w.Config), out _, out production);
        }
    }

    // DemandControl v0.1, slice 1 (Docs/EconomicControlContract.md with Addendum A).
    //
    // Pure and per camp: it reads the committed camp (a planning view) and returns a legal EconomicIntent plus a production
    // order whose ceilings the forecast and resolver honour. Single-service controllers make requests:
    //   Survival     food for the prepared cohort through the supervisor's retained field/herd portfolio and a shared
    //                gatherer/Fisher frontier;
    //   Continuity   this turn's clothing consumption, retained shelter replacement, and the field/herd/equipment work
    //                authorized by that portfolio, including Fishing Tools for staffed Fishers;
    //   Recovery     the clothing reserve, the shelter deficit, Pots for the storage gap.
    // Development covers explicitly authorized field and herd increments. With the kernel-scored Elder split
    // (SimulationConfig.ElderKernelSplit, Docs/ClothingCoverageAndSurplusBirths.md) the current clothing and part of the
    // shelter backlog become a Protected class ahead of every other class: the Elder scores a grid of clothing and shelter
    // levels with the demographic kernel and commits the best. Each request is a complete bundle:
    // craft time, made intermediates (Animal Fabric for tents, Housing Material for Housing), raw extraction beyond stock,
    // feedstock and its gathering, and tool service (toolmaking at the urgency of the work it enables). The Elder grants
    // Continuity and Recovery use bounded equal fulfilment; Development admits
    // complete marginal increments in a common finite-horizon return order. Then
    // integer staffing is compiled per role with at most one repair pass. Cost is
    // O(requests x bisection) per camp, one physical demand pass, and no Value search.
    internal static class DemandController
    {        // Protected holds the kernel-scored clothing and shelter split; it is arbitrated before Continuity.
        internal enum ServiceClass { Protected = 0, Survival = 1, Continuity = 2, Recovery = 3, Development = 4 }
        private const double Epsilon = 1e-9;
        private const double MartialAusterityMaxDefenseShare = 0.45;
        // Scalar headless root-cause ablations only; ordinary planning leaves these false.
        [ThreadStatic] internal static bool ConsumptionFirstDiagnostic;
        [ThreadStatic] internal static bool ExcludeGrowthFromSurvivalDiagnostic;
        [ThreadStatic] internal static bool NoFieldDevelopmentDiagnostic;
        [ThreadStatic] internal static bool KernelExactScoringThreadDiagnostic;
        // Diagnostic overrides of the configured Elder split (headless probes). They can only switch the split on; the
        // authoritative setting is SimulationConfig.ElderKernelSplit / ElderSplitObjective / ElderSplitLexTolerance /
        // ElderMixedRoutes. Process-wide so parallel preparation sees them. Objectives: 0 person-years, 1 QoL-weighted
        // person-years, 2 lexicographic (person-years within the tolerance of the best, then QoL; the default), 3 terminal-
        // population welfare, 4 deaths averted.
        internal static volatile bool KernelSplitDiagnostic;
        internal static volatile int KernelSplitObjective = 2;
        internal static double KernelLexTolerance = .05;
        // Hybrid counterfactual: score and commit only the shelter split; clothing keeps the ordinary requests.
        internal static volatile bool KernelShelterOnlyDiagnostic;
        internal static long KernelSplitCalls, KernelSplitTicks, KernelSplitCamps;
        internal static long KernelServiceIterations;
        // Candidates are scored with PhysicalDemography.PlanningBudget (the fast solver). Exact scoring uses the
        // authoritative AdvanceBudget instead; verify scores both and counts decisions whose winner differs.
        internal static volatile bool KernelExactScoringDiagnostic, KernelVerifyDiagnostic;
        internal static readonly object KernelVerifyLock = new object();
        internal static long KernelVerifyDecisions, KernelVerifyMismatches;
        internal static double KernelVerifyMaxPersonYearsError, KernelVerifyMaxQoLError;
        internal static string KernelVerifyWorst = "";
        internal static readonly double[] KernelClothingGrid = { 0, .25, .5, .75, 1 };
        internal static readonly double[] KernelShelterGrid = { 0, .5, 1 };
        internal static readonly long[] KernelChosenClothing = new long[5], KernelChosenShelter = new long[3];
        // Mixed-use routes: a farming and herding camp also scores the other clothing route (Cloth / Animal Fabric) and
        // the other shelter route (fixed Housing / Light Housing). Herd-versus-field investment is the settlement
        // portfolio supervisor's decision; the earlier kernel posture search lost population and is retired, so
        // KernelPostureMode is kept only for source compatibility and must stay 0.
        internal static volatile bool KernelMixedDiagnostic;
        internal static volatile int KernelPostureMode;
        internal static long KernelMixedCamps, KernelMixedOtherClothing, KernelMixedOtherShelter;
        internal static readonly long[] KernelChosenPosture = new long[3];
        internal static void ResetKernelSplitCounters()
        {
            KernelMixedCamps = KernelMixedOtherClothing = KernelMixedOtherShelter = 0;
            Array.Clear(KernelChosenPosture, 0, KernelChosenPosture.Length);
            KernelSplitCalls = KernelSplitTicks = KernelSplitCamps = KernelServiceIterations = 0;
            KernelVerifyDecisions = KernelVerifyMismatches = 0; KernelVerifyMaxPersonYearsError = KernelVerifyMaxQoLError = 0; KernelVerifyWorst = "";
            Array.Clear(KernelChosenClothing, 0, KernelChosenClothing.Length);
            Array.Clear(KernelChosenShelter, 0, KernelChosenShelter.Length);
        }
        internal static bool KernelSplitOn(SimulationConfig cfg) => KernelSplitDiagnostic || cfg.ElderKernelSplit;
        private static int SplitObjective(SimulationConfig cfg) => KernelSplitDiagnostic ? KernelSplitObjective : cfg.ElderSplitObjective;
        private static double SplitTolerance(SimulationConfig cfg) => KernelSplitDiagnostic ? KernelLexTolerance : cfg.ElderSplitLexTolerance;
        private static bool MixedRoutesOn(SimulationConfig cfg) => KernelMixedDiagnostic || cfg.ElderMixedRoutes;

        // Retained for source compatibility of diagnostics; only HerdFirst (the class order) is ever committed.
        internal enum LabourPosture { HerdFirst = 0, FieldFirst = 1, NoInvestment = 2 }

        // The Elder's committed labour/food split for one camp-turn: the action a Village Elder policy would emit (routes
        // and grid levels are discrete; units/people are the levels' physical amounts), plus the kernel's score of it.
        // Transient diagnostics, never saved.
        internal sealed class ElderAction
        {
            public CraftGood ClothingRoute, ShelterRoute;
            public int ClothingLevel, ShelterLevel;
            public double ClothingUnits, ShelterPeople;
            public LabourPosture Posture;
            public double PersonYears, QoL;
        }

        // Complete per-unit cost of one clothing or shelter route (shelter per person sheltered).
        private sealed class RouteCost { public CraftGood Good; public double Persons, Food, Plant, Animal, Stone, WoodOrClay; }

        // One scored (clothing, shelter) split.
        private sealed class KernelCandidate
        {
            public CraftGood ClothingRoute, ShelterRoute;
            public int ClothingLevel, ShelterLevel;
            public double ClothingUnits, ShelterPeople, Persons, ProtectedFood, Food;
            public DemographicResult Result;
            public double PersonYears, QoL, Value;
        }

        // Per-unit requirements of a request's complete bundle.
        internal sealed class Bundle
        {
            public readonly Dictionary<string, double> RoleYears = new Dictionary<string, double>();   // craft worker-years per unit, by role
            public readonly Dictionary<CraftGood, double> Outputs = new Dictionary<CraftGood, double>(); // goods made per unit, intermediates included
            public double ToolOutputs, Stone, Clay, Wood, Construction, Plant,
                Animal, Fabric, Material, FoodService, CopperOre, CopperIngots, CorveeYears;
            public void Add(Bundle b, double scale)
            {
                foreach (var p in b.RoleYears) RoleYears[p.Key] = (RoleYears.TryGetValue(p.Key, out double v) ? v : 0) + p.Value * scale;
                foreach (var p in b.Outputs) Outputs[p.Key] = (Outputs.TryGetValue(p.Key, out double v) ? v : 0) + p.Value * scale;
                ToolOutputs += b.ToolOutputs * scale; Stone += b.Stone * scale; Clay += b.Clay * scale; Wood += b.Wood * scale; Construction += b.Construction * scale;
                Plant += b.Plant * scale; Animal += b.Animal * scale;
                Fabric += b.Fabric * scale; Material += b.Material * scale;
                FoodService += b.FoodService * scale;
                CopperOre += b.CopperOre * scale; CopperIngots += b.CopperIngots * scale;
                CorveeYears += b.CorveeYears * scale;
            }
        }
        // One service request and what the Elder granted (transient diagnostics, never saved).
        internal sealed class Request
        {
            // A goods request names its Good; a labour request (herd growth, field expansion) its Role, in persons.
            public string Service; public ServiceClass Class; public CraftGood? Good; public string Role; public double Units, Granted; public string Unmet = "";
            public double GrantedBeforeProduction;
            // Development requests are ordered by physical retained food per
            // recurring worker-year. WholeUnits marks livestock heads; a
            // fractional grant is not an economic authorization to breed.
            internal Bundle Bundle; internal bool Frozen, WholeUnits,
                DevelopmentPlant, DevelopmentAnimal, HerdDevelopment;
            internal double PriorityScore, DevelopmentFood,
                DevelopmentFoodPerUnit, TypedDevelopmentNeed,
                SubstitutionFood, PolicyDevelopmentUnits;
            // Opening intermediates this request's bundle drew from stock, returned if the request is withdrawn.
            internal double ReservedFabric, ReservedMaterial;
            public double Fraction => Units > Epsilon ? Granted / Units : 1;
            internal Request CopyForPreparation() => (Request)MemberwiseClone();
        }
        internal sealed class Allocation
        {
            public List<Request> Requests { get; private set; } = new List<Request>();
            // Preparation changes only request commitments. Bundle, staffing
            // and cost ledgers remain immutable after compilation.
            internal Allocation CopyForPreparation()
            {
                var copy = (Allocation)MemberwiseClone();
                copy.Requests = Requests.Select(r => r.CopyForPreparation()).ToList();
                copy.ExpeditionPlan = ExpeditionPlan?.Copy();
                return copy;
            }
            public readonly Dictionary<string, int> Staff = new Dictionary<string, int>();
            public int Herders, Farmers, Fishers, FoodGatherers;
            public double FishingFood, FeedstockGatherers,
                MaterialGatherers, ToolsMade;
            public double HCurrent, HSustainable, HAbsolute, HGrown, HRetained;
            public double RetainedFoodSupply, DevelopmentFoodGap;
            public double IrrigationFoodGapPerYear;
            public double RetainedFarmerPlantService,
                RetainedFarmerFoodService;
            public double SelectedFieldOperation, SelectedPortfolioValue,
                SelectedPortfolioUnmet;
            public int PortfolioAlternatives;
            public readonly Dictionary<CraftGood, double> Ceilings = new Dictionary<CraftGood, double>();
            public string FoodUnmet = ""; public int RepairPasses, TrimPasses;
            // Prepared-boundary diagnostics (transient).
            public double ResidentGoodsBudget, FinalCompiledPersons;
            public double ExpectedSupply, Meals, OperatingReserve;
            public double ExpectedForageAfterHerds, ExpectedManagedAnimalFood;
            public double ConsumptionIncomeTarget, ReserveFillTarget, MaximumGrowthFood;
            public int ConsumptionOnlyFoodGatherers, ConsumptionReserveFoodGatherers, ConsumptionGrowthFoodGatherers;
            public int FieldExpansionSteps;
            public double FieldExpansionGapPerYear, FieldExpansionGainPerYear;
            public double FieldExpansionWorkerYears, FieldExpansionMinimumScore = double.PositiveInfinity;
            // Diagnostic only (CaptureDemandAllocations): the uncapped ladder — all positive steps from the committed state.
            public double FieldPotentialGainPerYear, FieldPotentialWorkerYears; public int FieldPotentialSteps = -1;
            public bool FieldExpansionEligible;
            public bool HusbandryEnabled;
            public double PlantEnvelope, AnimalEnvelope, FoodRoomEnvelope;
            public double PlantEnvelopeClothing, AnimalEnvelopeClothing, FoodRoomEnvelopeClothing;
            public double AccessibleStone, AccessibleClay, AccessibleWood, AccessibleCopper;
            public double PlannedStoneExtraction, PlannedClayExtraction, PlannedWoodExtraction, PlannedCopperExtraction;
            // The committed Elder split and (CaptureDemandAllocations) every scored split.
            public ElderAction ElderAction;
            public List<ElderAction> KernelCandidates;
            public InformationNeed[] InformationNeeds = Array.Empty<InformationNeed>();
            internal ExpeditionPlan ExpeditionPlan;
        }

        private sealed class PhaseResult
        {
            public Allocation Alloc;
            public double HerdTarget;
            public List<Request> HerdDevelopment;
            public List<Request> ReserveFoodRequests;
            public Request KilnBuild, WeirBuild, SmelterBuild, CanalBuild, CanalUpkeep, CivicBuild, CivicUpkeep, SanitBuild, SanitUpkeep, FortBuild, FortDirectiveCont, FortUpkeep;
            public bool FortUpgradeToTier2;
            public int CorveeWorkers;
            public double ExportCopperOreTarget;
            public WeirInvestment WeirInvestment;
            public IrrigationProject IrrigationProject;
            public bool ProtectedSplit;
            public double ProtectedClothingUnits;
            public bool KernelRan, KernelMixed, KernelOtherClothing, KernelOtherShelter;
            public int KernelCalls, KernelBestCi, KernelBestHi;
            public long KernelTicks, KernelServiceIters;
        }

        private static Allocation ClonePrePhaseAllocation(Allocation src)
        {
            return new Allocation
            {
                Herders = src.Herders,
                Farmers = src.Farmers,
                Fishers = src.Fishers,
                FoodGatherers = src.FoodGatherers,
                FishingFood = src.FishingFood,
                HCurrent = src.HCurrent,
                HSustainable = src.HSustainable,
                HAbsolute = src.HAbsolute,
                HGrown = src.HGrown,
                HRetained = src.HRetained,
                RetainedFoodSupply = src.RetainedFoodSupply,
                DevelopmentFoodGap = src.DevelopmentFoodGap,
                RetainedFarmerPlantService = src.RetainedFarmerPlantService,
                RetainedFarmerFoodService = src.RetainedFarmerFoodService,
                SelectedFieldOperation = src.SelectedFieldOperation,
                SelectedPortfolioValue = src.SelectedPortfolioValue,
                SelectedPortfolioUnmet = src.SelectedPortfolioUnmet,
                PortfolioAlternatives = src.PortfolioAlternatives,
                FoodUnmet = src.FoodUnmet,
                ResidentGoodsBudget = src.ResidentGoodsBudget,
                ExpectedSupply = src.ExpectedSupply,
                Meals = src.Meals,
                OperatingReserve = src.OperatingReserve,
                ExpectedForageAfterHerds = src.ExpectedForageAfterHerds,
                ExpectedManagedAnimalFood = src.ExpectedManagedAnimalFood,
                ConsumptionIncomeTarget = src.ConsumptionIncomeTarget,
                ReserveFillTarget = src.ReserveFillTarget,
                MaximumGrowthFood = src.MaximumGrowthFood,
                ConsumptionOnlyFoodGatherers = src.ConsumptionOnlyFoodGatherers,
                ConsumptionReserveFoodGatherers = src.ConsumptionReserveFoodGatherers,
                ConsumptionGrowthFoodGatherers = src.ConsumptionGrowthFoodGatherers,
                HusbandryEnabled = src.HusbandryEnabled,
                PlantEnvelope = src.PlantEnvelope,
                AnimalEnvelope = src.AnimalEnvelope,
                FoodRoomEnvelope = src.FoodRoomEnvelope,
                PlantEnvelopeClothing = src.PlantEnvelopeClothing,
                AnimalEnvelopeClothing = src.AnimalEnvelopeClothing,
                FoodRoomEnvelopeClothing = src.FoodRoomEnvelopeClothing,
                AccessibleStone = src.AccessibleStone,
                AccessibleClay = src.AccessibleClay,
                AccessibleWood = src.AccessibleWood,
                AccessibleCopper = src.AccessibleCopper
            };
        }

        internal static EconomicIntent Plan(WorldState w, Camp c, EconomicIntent settings, out ProductionOrder production, out Allocation allocation)
            => Plan(w, c, settings, null, out production, out allocation, null);

        internal static EconomicIntent Plan(WorldState w, Camp c, EconomicIntent settings, FishingAccessPlan fishingAccess,
            out ProductionOrder production, out Allocation allocation, PlanningIndex index = null,
            bool allowExpeditionPlan = true)
        {
            production = null; var alloc = new Allocation(); allocation = alloc;
            var e = settings.Copy(); e.Assignments.Clear(); e.Labor = null;
            if (c.Population <= 0 || !CultivationEconomy.EconomyEnabled(w, c))
            {
                e.AutomationTurns = 0;
                if (c.Population > 0 && ExpeditionEconomy.Enabled(w))
                    alloc.InformationNeeds = ExpeditionEconomy.ComputeInformationNeeds(w, c, alloc, null, index);
                return e;
            }
            var cfg = w.Config; var n = cfg.Neolithic;
            double years = cfg.TurnDays / cfg.DaysPerYear, intervals = cfg.GenerationIntervals, perYear = cfg.DaysPerYear / cfg.BaseDays;
            int residents = c.Population;
            // Start without an automatic current-herd reservation. The
            // settlement supervisor selects a retained physical portfolio from
            // fields, local support and bounded labour; only then is the herd
            // forecast applied to the shared food ledger.
            var d = CampProductionDemand.BuildPhysical(w, c, e, false, true,
                0, fishingAccess);
            var herdProfile = HerdConsumptionProfile.Owned(w, c);
            var site = SettlementSiteEvaluation.Evaluate(w, c, c.Tile,
                residents, herdProfile);
            var portfolio = SettlementPortfolioSupervisor.Select(w, c, d, e, site);
            d.ApplyManagedHerd(w, c, portfolio.HerdHerders);
            alloc.HCurrent = portfolio.HCurrent;
            alloc.HSustainable = portfolio.HSustainable;
            alloc.HAbsolute = portfolio.HAbsolute;
            alloc.HGrown = portfolio.HGrown;
            alloc.HRetained = portfolio.HRetained;
            alloc.SelectedFieldOperation = portfolio.SelectedFieldOperation;
            alloc.SelectedPortfolioValue = portfolio.SelectedPortfolioValue;
            alloc.SelectedPortfolioUnmet = portfolio.SelectedPortfolioUnmet;
            alloc.PortfolioAlternatives = portfolio.AlternativesEvaluated;
            var recipes = d.Recipes; var byGood = recipes.ToDictionary(r => r.Good);
            double gatherRate = cfg.GatherPerPerson * intervals;  // food one gatherer brings in over the turn
            TurnResolver.FoodBucketTargets(w, c, intervals, years,
                d.Meals, c.Food, out double survivalFood, out _,
                out double reserveFood, out double growthFood);
            // ResolveNeeds protects typed manufacturing stock that fits after
            // meals. Credit that same inventory exactly once when pricing and
            // staffing plant-feedstock routes; only the remaining deficit has
            // to be gathered from the local plant envelope.
            double availablePlantInventory = Math.Min(Math.Max(0, c.PlantFood),
                Math.Max(0, c.Food - d.Meals));

            // ---- Retained portfolio and current food work (no expansion) ----
            int farmers = Math.Min(residents, AgriculturalTechnology.FixedFieldStaffingDiagnostic?.Invoke(w, c) ?? portfolio.FieldFarmers);
            int herders = Math.Min(Math.Max(0, residents - farmers),
                portfolio.HerdHerders);
            double animalReceipts = d.ManagedFood.AnimalFood +
                portfolio.SlaughterFood;
            double animalEnvelope = Math.Max(d.AnimalEnvelope,
                d.AnimalEnvelopeClothing) + portfolio.SlaughterFood;
            double foodNeed = Math.Max(0, survivalFood - animalReceipts);
            double terrestrial = Math.Min(d.TerrestrialAfterHerds, foodNeed);
            bool plough = AgriculturalTechnology.Plough(w, c);
            bool ploughHarvestActive = plough && cfg.Agriculture.PloughHarvest > 1 + 1e-9;
            double toolWorkers = years > 0 ? Math.Max(0, c.Inventory.FarmTools) * n.FarmToolFarmerYearsPerUnit / years : 0;
            CultivationEconomy.HarvestProductivityRates(w, c, d.Footprint, out double uncoveredFarmProd, out double coveredFarmProd);
            double farmRate = d.HarvestProductivity * cfg.GatherPerPerson * intervals;
            double FarmCapacity(double count)
            {
                if (count <= 0) return 0;
                if (!ploughHarvestActive) return count * uncoveredFarmProd * gatherRate;
                double cov = Math.Min(count, toolWorkers);
                return (cov * coveredFarmProd + Math.Max(0, count - cov) * uncoveredFarmProd) * gatherRate;
            }
            bool matureFields = c.IsVillage || d.Operated.All(id => CultivationEconomy.Intensity(cfg, w.Tiles[id].CultivationCapital) >= cfg.GathererBridgeCeiling - 1e-6);
            bool harvestStaffing = cfg.Agriculture != null && d.Established && farmers > 0 &&
                matureFields && AgriculturalTechnology.FixedFieldStaffingDiagnostic == null;
            // On mature fields in the agriculture profile, staff operating Farmers
            // for remaining survival terrestrial food while marginal Farmer harvest
            // exceeds 1.0x gathering so higher maintenance efficiency cannot replace
            // equipped crop harvesters with base-rate Gatherers.
            if (harvestStaffing)
            {
                int maxSurvivalFarmers = Math.Max(farmers, residents - herders);
                double missingTerrestrial = Math.Max(0, terrestrial - FarmCapacity(farmers));
                if (missingTerrestrial > Epsilon && farmers < maxSurvivalFarmers && gatherRate > Epsilon)
                {
                    double coveredHeadroom = ploughHarvestActive ? Math.Max(0, toolWorkers - farmers) : 0;
                    double coveredYield = ploughHarvestActive && coveredFarmProd > 1 + Epsilon ? coveredHeadroom * coveredFarmProd * gatherRate : 0;
                    double neededExtra = 0;
                    if (coveredYield > Epsilon)
                    {
                        double takeCovered = Math.Min(missingTerrestrial, coveredYield);
                        neededExtra += takeCovered / (coveredFarmProd * gatherRate);
                        missingTerrestrial -= takeCovered;
                    }
                    if (missingTerrestrial > Epsilon && uncoveredFarmProd > 1 + Epsilon)
                        neededExtra += missingTerrestrial / (uncoveredFarmProd * gatherRate);
                    int extra = Math.Min(maxSurvivalFarmers - farmers, Math.Max(0, (int)Math.Ceiling(neededExtra - Epsilon)));
                    while (extra > 0 && FarmCapacity(farmers + extra) - FarmCapacity(farmers + extra - 1) <= gatherRate + Epsilon)
                        extra--;
                    farmers += extra;
                }
            }
            double effectiveFarmProd = farmers > 0 && gatherRate > Epsilon
                ? FarmCapacity(farmers) / (farmers * gatherRate)
                : (ploughHarvestActive && toolWorkers > Epsilon ? coveredFarmProd : d.HarvestProductivity);
            // Operating farmers keep the fields up (and harvest while they do); the rest of the food is gathered. Gathering on
            // the footprint also builds field capital through the resolver's gatherer bridge (up to GathererBridgeCeiling),
            // which harvesting farmers do not, so non-Plough food beyond the upkeep crew is staffed as gathering (slice 2).
            double harvest = Math.Min(terrestrial, FarmCapacity(farmers));
            int foodLabor = Math.Max(0, residents - herders - farmers);
            double selectedPassive = Math.Min(d.SelectedFishingPassiveSupply, d.AquaticAfterHerds);
            double fishingTools = Math.Max(0, c.Inventory.FishingTools);
            double Catch(int fishers) => d.FishingEnabled && d.FishingAccess != null && fishers > 0
                ? d.FishingAccess.CatchEnvelope(fishers, fishingTools) : 0;
            double marginalAt(int fishers) => d.FishingEnabled && d.FishingAccess != null && fishers > 0
                ? d.FishingAccess.MarginalCatchPerFisher(fishers, fishingTools) : 0;
            (int Fishers, int Gatherers, int WantedGatherers, double Catch, double Target, double Food) bestFood = default;
            bool hasBestFood = false;
            void ConsiderFoodStaffing(int fishers)
            {
                fishers = Math.Max(0, Math.Min(foodLabor, fishers));
                double catchFood = Catch(fishers);
                // Selected coastal tiles are already in the passive-gathering envelope. Fishing only adds food beyond
                // that overlapping stock; the same fish cannot satisfy both channels in the physical-demand forecast.
                double target = Math.Min(foodNeed, d.ForageAfterHerds + Math.Max(0, catchFood - selectedPassive));
                int wanted = gatherRate > 0
                    ? (int)Math.Ceiling(Math.Max(0, target - harvest - catchFood) / gatherRate - Epsilon) : 0;
                int gatherers = Math.Min(Math.Max(0, foodLabor - fishers), wanted);
                double gatherable = Math.Max(0, d.ForageAfterHerds - Math.Min(catchFood, selectedPassive) - harvest);
                double food = Math.Min(target, harvest + catchFood + Math.Min(gatherers * gatherRate, gatherable));
                if (!hasBestFood || food > bestFood.Food + Epsilon ||
                    Math.Abs(food - bestFood.Food) <= Epsilon && (fishers + gatherers < bestFood.Fishers + bestFood.Gatherers ||
                        fishers + gatherers == bestFood.Fishers + bestFood.Gatherers && fishers < bestFood.Fishers))
                {
                    bestFood = (fishers, gatherers, wanted, catchFood, target, food);
                    hasBestFood = true;
                }
            }
            ConsiderFoodStaffing(0);
            if (d.FishingEnabled && d.FishingAccess != null && d.FishingAccess.Grounds.Length > 0 && foodLabor > 0)
            {
                // The survival frontier has diminishing catch. Its optimum against the flat gatherer rate is at the
                // Fisher count where marginal catch crosses one gatherer's turn yield, at the food-cap crossing, or an
                // endpoint. Search those bounded breakpoints instead of scanning the resident population.
                var counts = new SortedSet<int> { 0, foodLabor };
                int lo = 0, hi = foodLabor;
                while (lo < hi)
                {
                    int mid = lo + (int)(((long)hi - lo + 1) / 2);
                    if (marginalAt(mid) >= gatherRate - Epsilon) lo = mid; else hi = mid - 1;
                }
                void Around(int value)
                {
                    for (int delta = -2; delta <= 2; delta++)
                    {
                        long count = (long)value + delta;
                        if (count >= 0 && count <= foodLabor) counts.Add((int)count);
                    }
                }
                Around(lo); Around(Math.Min(foodLabor, lo + 1));
                void AroundCatch(double targetCatch)
                {
                    if (!(targetCatch > 0) || Catch(foodLabor) < targetCatch - Epsilon) return;
                    lo = 0; hi = foodLabor;
                    for (int i = 0; i < 32 && lo < hi; i++)
                    {
                        int mid = lo + (hi - lo) / 2;
                        if (Catch(mid) >= targetCatch - Epsilon) hi = mid; else lo = mid + 1;
                    }
                    Around(lo);
                }
                // Catch changes both the mixed foraging envelope and the direct
                // meal receipts. Search both discontinuities: filling the
                // envelope and meeting the meal target after farm harvest.
                AroundCatch(selectedPassive + Math.Max(0, foodNeed - d.ForageAfterHerds));
                AroundCatch(Math.Max(0, foodNeed - harvest));
                foreach (int count in counts) if (count > 0) ConsiderFoodStaffing(count);
            }
            int fishers = bestFood.Fishers, foodGatherers = bestFood.Gatherers;
            double fishingFood = bestFood.Catch;
            double gatheredFood = Math.Min(foodGatherers * gatherRate,
                Math.Max(0, d.ForageAfterHerds -
                    Math.Min(fishingFood, selectedPassive) - harvest));
            if (foodGatherers < bestFood.WantedGatherers ||
                bestFood.Food + Epsilon < bestFood.Target)
                alloc.FoodUnmet = "labor rationing";
            alloc.Herders = herders; alloc.Farmers = farmers; alloc.Fishers = fishers;
            alloc.FoodGatherers = foodGatherers; alloc.FishingFood = fishingFood;
            d.Supply = d.ForageAfterHerds +
                Math.Max(0, fishingFood - selectedPassive) +
                d.ManagedFood.AnimalFood;
            double budget = Math.Max(0, residents - herders - farmers - fishers - foodGatherers);   // persons left for goods
            alloc.ResidentGoodsBudget = budget;
            alloc.ExpectedSupply = d.Supply; alloc.Meals = d.Meals; alloc.OperatingReserve = d.OperatingReserve;
            alloc.ExpectedForageAfterHerds = d.ForageAfterHerds; alloc.ExpectedManagedAnimalFood = d.ManagedFood.AnimalFood;
            alloc.ConsumptionIncomeTarget = survivalFood; alloc.ReserveFillTarget = reserveFood; alloc.MaximumGrowthFood = growthFood;
            alloc.HusbandryEnabled = d.HusbandryEnabled;
            alloc.PlantEnvelope = d.PlantEnvelope; alloc.AnimalEnvelope = d.AnimalEnvelope; alloc.FoodRoomEnvelope = d.FoodRoomEnvelope;
            alloc.PlantEnvelopeClothing = d.PlantEnvelopeClothing; alloc.AnimalEnvelopeClothing = d.AnimalEnvelopeClothing;
            alloc.FoodRoomEnvelopeClothing = d.FoodRoomEnvelopeClothing;
            alloc.AccessibleStone = d.Accessible.TryGetValue(MaterialId.Stone, out double accessibleStone) ? accessibleStone : 0;
            alloc.AccessibleClay = d.Accessible.TryGetValue(MaterialId.Clay, out double accessibleClay) ? accessibleClay : 0;
            alloc.AccessibleWood = d.Accessible.TryGetValue(MaterialId.Wood, out double accessibleWood) ? accessibleWood : 0;
            bool chalcolithic = CopperEconomy.Enabled(cfg);
            bool copperEnabled = CopperEconomy.Enabled(w, c);
            double accessibleCopper = 0;
            if (copperEnabled && n.SpecialistMaterialExtractionRate > 0 && d.Sources != null)
            {
                for (int si = 0; si < d.Sources.Length; si++)
                    if (d.Sources[si].Material == MaterialId.Copper && d.Sources[si].Available > 0)
                        accessibleCopper += d.Sources[si].Available;
            }
            alloc.AccessibleCopper = accessibleCopper;

            // The resolver-shaped candidate the tool demands read (herders and farmers staffed).
            var staffed = e.Copy();
            staffed.Labor = new EconomicLaborPlan { ExpansionFarmers = 0 };
            if (herders > 0) staffed.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.Herder, Population = herders });
            if (farmers > 0) staffed.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.Farmer, Population = farmers });
            if (fishers > 0) staffed.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.Fisher, Population = fishers });
            var candidate = EconomicPlanner.Preview(c, staffed, residents);
            NeolithicProduction.DepreciateHousing(w, candidate, years);

            // ---- Bundles ----
            string Role(CraftRecipe r) => c.People.HasTech(r.Track) ? r.Specialist : WorkforceRoles.Craftsperson;
            bool Usable(CraftRecipe r)
                => r != null && NeolithicProduction.RecipeAvailable(w, c, r)
                   && !(r.SpecialistOnly && !c.People.HasTech(r.Track))
                   && SpecialistProductivity.CraftRate(w, c, r, Role(r)) > 0;
            double craftMultiplier = d.HousingMultiplier;
            Bundle Craft(CraftGood good)
            {
                var r = byGood[good]; var b = new Bundle();
                double rate = SpecialistProductivity.CraftRate(w, c, r, Role(r));
                double m = ToolCoverageBudget.IsHousingWork(good)
                    ? craftMultiplier
                    : (chalcolithic ? CopperEconomy.ToolSpeedMultiplier(w, c, good) : 1);
                if (!(rate > 0) || !(m > 0)) return null;
                b.RoleYears[Role(r)] = 1 / (rate * perYear * m);
                b.Outputs[good] = 1;
                if (r.Equipment) b.ToolOutputs = 1;
                b.Stone = r.Stone; b.Clay = r.Clay; b.Wood = r.Wood; b.Construction = r.ConstructionMaterial;
                b.Plant = r.PlantFood; b.Animal = r.AnimalFood;
                b.CopperOre = r.CopperOre; b.CopperIngots = r.CopperIngots;
                return b;
            }
            // Stock of made intermediates credited once, before any is made.
            double freeFabric = Math.Max(0, c.Inventory.AnimalFabric - c.TradeExport(CraftGood.AnimalFabric));
            double freeMaterial = Math.Max(0, c.Inventory.HousingMaterial - c.TradeExport(CraftGood.HousingMaterial));
            Bundle WithInput(Bundle b, double perUnit, CraftGood input, double units, ref double stock, bool fabric, out double reserved)
            {
                reserved = 0;
                if (b == null || !(perUnit > 0)) return b;
                double need = units * perUnit, fromStock = Math.Min(stock, need); stock -= fromStock;
                double madeShare = need > Epsilon ? (need - fromStock) / need : 0;
                if (fabric) b.Fabric += perUnit * (1 - madeShare); else b.Material += perUnit * (1 - madeShare);
                if (madeShare > Epsilon)
                {
                    var made = Usable(byGood[input]) ? Craft(input) : null;
                    if (made == null) { stock += fromStock; return null; }
                    b.Add(made, perUnit * madeShare);
                }
                reserved = fromStock;
                return b;
            }
            // Clothing is one service with capability-gated routes. Compare
            // complete feasible bundles against the actual typed envelope after
            // meals; a newly learned recipe with no usable feedstock is inert.
            bool fixedCapital = site.FixedHousing > Epsilon || farmers > 0;
            bool plantTextileCapital = farmers > 0 ||
                c.Inventory.Cloth > Epsilon;
            bool portableCapital = c.Inventory.LightHousingUnits > Epsilon ||
                c.Inventory.AnimalFabric > Epsilon || portfolio.HCurrent > 0;
            bool politiesEnabled = PolityEconomy.Enabled(cfg);
            bool governanceEnabled = GovernanceEconomy.Enabled(cfg);
            var polityObl = politiesEnabled ? c.PolityObligation : null;
            var directiveSpec = governanceEnabled ? PolityEconomy.ActiveDirectiveFor(w, c) : GovernanceDirectiveSpec.None;
            double corveeCreditYears = politiesEnabled && c.CorveeBuilderYears > Epsilon ? c.CorveeBuilderYears : 0;
            string corveeCreditRole = corveeCreditYears > Epsilon
                ? (c.People != null && c.People.HasTech(NeolithicTech.Construction) ? WorkforceRoles.Builder : WorkforceRoles.Craftsperson)
                : null;
            (bool feasible, double units, double labor) ClothingRoutePlan(
                CraftGood good)
            {
                if (!byGood.TryGetValue(good, out var recipe) || !Usable(recipe) ||
                    NeolithicProduction.Priority(candidate, good) <= 0)
                    return (false, 0, double.PositiveInfinity);
                double units = Math.Max(0, NeolithicProduction.Demand(w,
                    candidate, good, years, residents, false, false, d.Sources) - (politiesEnabled ? c.TributeExport(good) : 0));
                if (!(units > Epsilon)) return (true, 0, 0);
                var bundle = Craft(good);
                if (bundle == null) return (false, units, double.PositiveInfinity);
                double plant = units * bundle.Plant;
                double animal = units * bundle.Animal;
                double foodRoom = Math.Max(0, c.Food + d.Supply +
                    portfolio.SlaughterFood - d.Meals);
                double plantEnvelope = Math.Max(d.PlantEnvelope,
                    d.PlantEnvelopeClothing);
                double plantFromLand = Math.Max(0, plant -
                    availablePlantInventory);
                bool feasible = plantFromLand <= Math.Max(0, plantEnvelope -
                        availablePlantInventory) + Epsilon &&
                    animal <= animalEnvelope + Epsilon &&
                    plant + animal <= foodRoom + Epsilon;
                double labor = units * bundle.RoleYears.Values.Sum() / years;
                labor += gatherRate > 0 ? plantFromLand / gatherRate :
                    plantFromLand > Epsilon ? double.PositiveInfinity : 0;
                return (feasible, units, labor);
            }
            var clothPlan = ClothingRoutePlan(CraftGood.Cloth);
            var animalPlan = ClothingRoutePlan(CraftGood.AnimalFabric);
            bool clothPossible = clothPlan.feasible;
            bool animalFabricPossible = animalPlan.feasible;
            CraftGood clothingRoute;
            // Preserve an operating material chain when it remains feasible.
            // This preference follows retained field/fixed or portable capital,
            // not the technology that happened to expose the other recipe.
            if (plantTextileCapital && clothPossible)
                clothingRoute = CraftGood.Cloth;
            else if (portableCapital && animalFabricPossible)
                clothingRoute = CraftGood.AnimalFabric;
            else if (clothPossible && animalFabricPossible)
            {
                if (animalPlan.labor < clothPlan.labor - Epsilon)
                    clothingRoute = CraftGood.AnimalFabric;
                else if (clothPlan.labor < animalPlan.labor - Epsilon)
                    clothingRoute = CraftGood.Cloth;
                else clothingRoute = c.Inventory.AnimalFabric > c.Inventory.Cloth
                    ? CraftGood.AnimalFabric : CraftGood.Cloth;
            }
            else clothingRoute = clothPossible ? CraftGood.Cloth :
                animalFabricPossible ? CraftGood.AnimalFabric :
                Usable(byGood[CraftGood.Cloth]) ? CraftGood.Cloth :
                CraftGood.AnimalFabric;
            double clothingUseful = clothingRoute == CraftGood.Cloth
                ? clothPlan.units : animalPlan.units;
            if (!(clothingUseful > Epsilon))
                clothingUseful = Math.Max(0, NeolithicProduction.Demand(w,
                    candidate, clothingRoute, years, residents, false, false,
                    d.Sources) - (politiesEnabled ? c.TributeExport(clothingRoute) : 0));
            double clothingNow = Math.Min(clothingUseful, Math.Max(0, d.ClothingNeedUnits));
            double plantFeedstock = clothingRoute == CraftGood.Cloth
                ? clothingUseful * n.PlantFoodPerFabricUnit : 0;

            // Operating farmers are already paid for retained field service.
            // Resolution uses their complete harvest capacity for typed plant
            // input first and then biological food.  Account for that capacity
            // once here: survival remains the staffing priority above, while
            // the unused capacity can supply the higher service buckets without
            // summoning a second set of Gatherers for the same physical work.
            double farmerSpareCapacity = Math.Min(
                Math.Max(0, d.TerrestrialAfterHerds - harvest),
                Math.Max(0, FarmCapacity(farmers) - harvest));
            double plannedPlantFromLand = Math.Max(0,
                plantFeedstock - availablePlantInventory);
            double farmerPlantService = Math.Min(farmerSpareCapacity,
                plannedPlantFromLand);
            double farmerBiologicalCapacity = Math.Max(0,
                farmerSpareCapacity - farmerPlantService);
            double farmerFoodService = Math.Min(farmerBiologicalCapacity,
                Math.Max(0, survivalFood + reserveFood + growthFood -
                    animalReceipts - harvest - fishingFood - gatheredFood));
            alloc.RetainedFarmerPlantService = farmerPlantService;
            alloc.RetainedFarmerFoodService = farmerFoodService;
            double retainedFoodSupply = animalReceipts + harvest + fishingFood +
                gatheredFood + farmerFoodService;
            alloc.RetainedFoodSupply = retainedFoodSupply;
            double retainedSurplus = Math.Max(0,
                retainedFoodSupply - survivalFood);
            double survivalFoodGap = Math.Max(0,
                survivalFood - retainedFoodSupply);
            double reserveFoodGap = Math.Max(0, reserveFood - retainedSurplus);
            retainedSurplus = Math.Max(0, retainedSurplus - reserveFood);
            double growthFoodGap = Math.Max(0, growthFood - retainedSurplus);
            double remainingForage = Math.Max(0,
                d.ForageAfterHerds - Math.Min(fishingFood, selectedPassive) -
                harvest - gatheredFood - farmerFoodService -
                plannedPlantFromLand);
            double terrestrialGathered = Math.Max(0, gatheredFood -
                Math.Max(0, d.AquaticAfterHerds - Math.Min(fishingFood, selectedPassive)));
            double remainingTerrestrial = Math.Max(0,
                d.TerrestrialAfterHerds - harvest - terrestrialGathered -
                plannedPlantFromLand - farmerFoodService);
            double reserveGatherFood = Math.Min(reserveFoodGap,
                remainingForage);
            double growthGatherFood = Math.Min(growthFoodGap,
                Math.Max(0, remainingForage - reserveGatherFood));
            // These are current-turn receipt gaps. Future field stock and
            // newborn-herd output are tracked separately below and cannot erase
            // them before the resolver actually receives food.
            double currentDevelopmentFoodGap = survivalFoodGap + reserveFoodGap +
                growthFoodGap;
            alloc.DevelopmentFoodGap = currentDevelopmentFoodGap;
            // Fabric this turn's clothing consumption will use (beyond the Cloth held) is not free for tents.
            double consumption = residents * n.FabricConsumptionPerPersonTurn * years / n.ReferenceTurnYears;
            freeFabric = Math.Max(0, freeFabric - Math.Max(0, consumption - Math.Max(0, c.Inventory.Cloth - c.TradeExport(CraftGood.Cloth))));
            // Shelter is one service. Retained fixed and portable capital each
            // request their own replacement; the remaining deficit follows the
            // settlement's retained physical policy, with one bounded feasible
            // fallback. Husbandry only exposes the portable recipe.
            double endDays = w.Days + years * cfg.DaysPerYear;
            double gapPeople = NeolithicProduction.HousingGapPeople(w, candidate, residents, endDays);
            double totalGapPeople = gapPeople;
            bool fixedPossible = Usable(byGood[CraftGood.Housing]) && NeolithicProduction.Priority(candidate, CraftGood.Housing) > 0;
            bool tentsPossible = CultivationEconomy.HusbandryEnabled(c) && Usable(byGood[CraftGood.LightHousing]) && NeolithicProduction.Priority(candidate, CraftGood.LightHousing) > 0;
            double PerUnit(CraftGood g) => g == CraftGood.Housing ? n.HousingPeoplePerUnit : n.LightHousingPeoplePerUnit;
            // Animal textile need (SimulationConfig.AnimalTextileNeedFirst): the food for the tent fabric the residents
            // need, which the resolver pays with the clothing after meals and ahead of the reserve refill.
            bool tentTextileNeed = tentsPossible && NeolithicProduction.AnimalTextileNeedApplies(w, c) &&
                byGood.ContainsKey(CraftGood.AnimalFabric) && Usable(byGood[CraftGood.AnimalFabric]);
            double tentAnimalNeed = tentTextileNeed
                ? NeolithicProduction.PortableShelterFabricNeed(w, candidate, residents, years, endDays) * byGood[CraftGood.AnimalFabric].AnimalFood : 0;
            // ---- Toolmaking: the route with the least labour per tool output (invariant across expedition passes) ----
            Bundle toolmaking = null; CraftGood toolGood = CraftGood.HandTools; double outputsPerTool = ToolCoverageBudget.OutputsPerHandTool;
            foreach (var (good, outputs) in new[] { (CraftGood.Tools, ToolCoverageBudget.OutputsPerTool), (CraftGood.HandTools, ToolCoverageBudget.OutputsPerHandTool) })
            {
                if (!Usable(byGood[good])) continue;
                var b = Craft(good); if (b == null) continue;
                double years1 = b.RoleYears.Values.Sum() / outputs;
                if (toolmaking == null || years1 < toolmaking.RoleYears.Values.Sum() / outputsPerTool) { toolmaking = b; toolGood = good; outputsPerTool = outputs; }
            }
            double coverage = Math.Max(0, c.Inventory.HandTools) * ToolCoverageBudget.OutputsPerHandTool + Math.Max(0, c.Inventory.Tools) * ToolCoverageBudget.OutputsPerTool;
            if (chalcolithic)
                coverage += Math.Max(0, c.Inventory.CopperTools) * CopperEconomy.OutputsPerCopperTool(w, c);
            double Accessible(MaterialId m)
                => m == MaterialId.Copper ? accessibleCopper
                : (d.Accessible.TryGetValue(m, out double a) ? Math.Max(0, a) : 0);
            string ExtractionRole(MaterialId m)
            {
                string role = MaterialEconomy.Specialist(m);
                return c.People.HasTech(EconomicIntents.RequiredTechnology(role)) ? role : WorkforceRoles.Gatherer;
            }
            double ExtractionYears(MaterialId m, double amount)
            {
                if (!(amount > Epsilon)) return 0;
                double rate = n.SpecialistMaterialExtractionRate > 0 ? SpecialistProductivity.ExtractionRate(w, c, m, ExtractionRole(m)) * perYear : 0;
                return rate > 0 ? amount / rate : double.PositiveInfinity;
            }
            void CopperToolEconomics(out double grossToolSaveYears, out double costPerIngot, out double netSavedPerIngot, out double woodAndCraftPerTool)
            {
                grossToolSaveYears = 0; costPerIngot = double.PositiveInfinity; netSavedPerIngot = 0; woodAndCraftPerTool = double.PositiveInfinity;
                if (!chalcolithic) return;
                var chCfg = cfg.Chalcolithic;
                double outputsPerCopper = CopperEconomy.OutputsPerCopperTool(w, c);
                if (!(outputsPerCopper > Epsilon)) return;
                double stonePerOut = 0.35;
                if (toolmaking != null)
                {
                    double sY = ExtractionYears(MaterialId.Stone, toolmaking.Stone);
                    double wY = ExtractionYears(MaterialId.Wood, toolmaking.Wood);
                    double sCost = double.IsInfinity(sY) ? 0.5 * toolmaking.Stone : sY;
                    double wCost = double.IsInfinity(wY) ? 0.5 * toolmaking.Wood : wY;
                    stonePerOut = Math.Min(1.0, (toolmaking.RoleYears.Values.Sum() + sCost + wCost) / outputsPerTool);
                }
                double builderSaveFrac = 1.0 - 1.0 / Math.Max(1.0, chCfg.CopperBuilderMultiplier);
                double craftSaveFrac = 1.0 - 1.0 / Math.Max(1.0, chCfg.CopperCraftMultiplier);
                double speedSavePerOut = 0.25 * (builderSaveFrac + craftSaveFrac);
                double recastCycles = 1.0 / Math.Max(0.25, 1.0 - 0.5 * chCfg.RecastRecoveryFraction);
                grossToolSaveYears = outputsPerCopper * (stonePerOut + speedSavePerOut) * recastCycles;

                double fallbackExtRate = Math.Max(Epsilon, n.SpecialistMaterialExtractionRate * n.GeneralistTaskEfficiency * perYear);
                double oreYears = ExtractionYears(MaterialId.Copper, chCfg.OrePerIngot);
                if (double.IsInfinity(oreYears)) oreYears = chCfg.OrePerIngot / fallbackExtRate;
                double woodYears = ExtractionYears(MaterialId.Wood, chCfg.WoodFuelPerIngot);
                if (double.IsInfinity(woodYears)) woodYears = chCfg.WoodFuelPerIngot / fallbackExtRate;
                var smeltB = byGood.TryGetValue(CraftGood.CopperSmelting, out var sr) && Usable(sr) ? Craft(CraftGood.CopperSmelting) : null;
                var castB = byGood.TryGetValue(CraftGood.CopperTools, out var tr) && Usable(tr) ? Craft(CraftGood.CopperTools) : null;
                double smeltCraftYears = smeltB != null ? smeltB.RoleYears.Values.Sum() : double.PositiveInfinity;
                double castCraftYears = castB != null ? castB.RoleYears.Values.Sum() : double.PositiveInfinity;
                double toolsPerIngot = 1.0 / Math.Max(Epsilon, chCfg.IngotsPerCopperTool);
                costPerIngot = oreYears + woodYears + smeltCraftYears + toolsPerIngot * castCraftYears;
                netSavedPerIngot = double.IsInfinity(costPerIngot) ? 0 : toolsPerIngot * grossToolSaveYears - costPerIngot;
                woodAndCraftPerTool = (woodYears + smeltCraftYears) * chCfg.IngotsPerCopperTool + castCraftYears;
            }

            // Snapshot Phase-1 invariants so ExecutePhase can run once (disabled/Off/Target) or at most twice (Automatic).
            bool warfareEnabled = WarfareEconomy.Enabled(w);
            int freeResidents = warfareEnabled ? Math.Max(0, residents - Math.Max(0, c.Captives)) : residents;
            int maxRetinue = warfareEnabled
                ? Math.Min(freeResidents, (int)Math.Floor(residents * WarfareEconomy.MaxRetinueFractionFor(cfg, c.SecurityPosture) + 1e-9))
                : 0;
            bool hasPredatorContact = false, hasNearbyForeign = false;
            double threatSignal = 0;
            double fortCapitalOpen = 0; int fortTierOpen = 0;
            if (warfareEnabled)
            {
                var chWar = cfg.Chalcolithic;
                fortCapitalOpen = WarfareEconomy.FortificationCapital(w, c, w.Days, out fortTierOpen);
                int maxScanHex = chWar.BaseRaidRange + Math.Max(chWar.RiverRaidRangeBonus, chWar.SailingRaidRangeBonus);
                var contacts = c.People?.Memory?.Contacts;
                if (contacts != null)
                {
                    for (int ci = 0; ci < contacts.Count; ci++)
                    {
                        var k = contacts[ci];
                        if (k == null || k.Moved || k.Tile < 0 || k.Tile >= w.Tiles.Length || k.Owner == c.Player || k.Camp == c.Id) continue;
                        if (w.Map.Distance(c.Tile, k.Tile) <= maxScanHex)
                        {
                            hasNearbyForeign = true;
                            if (k.PredatorBand >= 1) hasPredatorContact = true;
                        }
                    }
                }
                double exposureSignal = Numbers.Clamp(c.RecentRaidExposure / 0.15, 0, 1);
                double postureSignal = c.SecurityPosture == SecurityPosture.MartialAusterity ? 1.0
                    : c.SecurityPosture == SecurityPosture.Alert ? 0.65 : 0.0;
                threatSignal = Numbers.Clamp(Math.Max(postureSignal, Math.Max(exposureSignal, hasPredatorContact ? 0.55 : 0.0)), 0, 1);
            }
            double baseBudget = budget;
            double baseFreeFabric = freeFabric;
            double baseFreeMaterial = freeMaterial;
            double baseRemainingTerrestrial = remainingTerrestrial;
            double baseGapPeople = gapPeople;
            double expNonGathererFood = animalReceipts + harvest + fishingFood;
            double expAvailGatherable = Math.Max(0, d.ForageAfterHerds - Math.Min(fishingFood, selectedPassive) - harvest);
            int expTotalGatherers = foodGatherers + (int)Math.Floor(baseBudget + Epsilon);

            void EstimateProtectedFood(out double estProtPlant, out double estProtAnimal, out double estProtClothing)
            {
                double clothingStockEst = Math.Max(0, c.Inventory.Cloth - c.TradeExport(CraftGood.Cloth))
                    + Math.Max(0, c.Inventory.AnimalFabric - c.TradeExport(CraftGood.AnimalFabric));
                double estClothingUnits = clothingNow;
                if (KernelSplitOn(cfg) && PhysicalDemography.Enabled(cfg))
                {
                    double effEst = Math.Max(0, c.Population + c.GrowthRemainder - c.DeathRemainder + (d.Consumers - c.Population));
                    double maxYearsEst = PhysicalDemography.BirthOnlyPersonYears(effEst, cfg.BaseBirthRate * PhysicalDemography.FertilityFactor(w, c), years);
                    double kernelClothMax = Math.Min(clothingUseful,
                        Math.Max(0, PhysicalDemography.ClothingPerPersonYear(cfg) * maxYearsEst - clothingStockEst));
                    estClothingUnits = Math.Max(estClothingUnits, kernelClothMax);
                }
                estProtPlant = 0; estProtAnimal = 0;
                if (estClothingUnits > Epsilon)
                {
                    if (clothingRoute == CraftGood.Cloth && byGood.TryGetValue(CraftGood.Cloth, out var cr) && Usable(cr) && NeolithicProduction.Priority(candidate, CraftGood.Cloth) > 0)
                        estProtPlant = estClothingUnits * n.PlantFoodPerFabricUnit;
                    else if (clothingRoute == CraftGood.AnimalFabric && byGood.TryGetValue(CraftGood.AnimalFabric, out var ar) && Usable(ar) && NeolithicProduction.Priority(candidate, CraftGood.AnimalFabric) > 0)
                        estProtAnimal = estClothingUnits * ar.AnimalFood;
                }
                if (tentAnimalNeed > Epsilon)
                    estProtAnimal += tentAnimalNeed;
                estProtClothing = estProtPlant + estProtAnimal;
            }

            PhaseResult ExecutePhase(Allocation passAlloc, ExpeditionPlan passExp, bool recordKernelCounters)
            {
                double phaseBudget = baseBudget;
                double phaseFreeFabric = baseFreeFabric;
                double phaseFreeMaterial = baseFreeMaterial;
                double phaseRemainingTerrestrial = baseRemainingTerrestrial;
                double phaseGapPeople = baseGapPeople;
                double expStone = 0, expClay = 0, expWood = 0, expCopper = 0, expProvisionFood = 0;
                int expCrew = 0;
                bool protectedSplit = false, kernelEnacted = false;
                double kernelBudgetBase = 0, kernelCommittedPersons = 0; int kernelWorkers = 0;
                double protectedClothingUnits = -1;
                bool pKernelRan = false, pKernelMixed = false, pKernelOtherClothing = false, pKernelOtherShelter = false;
                int pKernelCalls = 0, pKernelBestCi = 0, pKernelBestHi = 0;
                long pKernelTicks = 0, pKernelServiceIters = 0;
                var ch = (copperEnabled || warfareEnabled) ? cfg.Chalcolithic : null;
                double openingFreeIngots = copperEnabled ? Math.Max(0, c.Inventory.CopperIngots - c.TradeExport(CraftGood.CopperSmelting)) : 0;
                double phaseFreeIngots = openingFreeIngots;
                double smelterService = copperEnabled ? CopperEconomy.SmelterService(w, c, years) : 0;
                Request smelterBuild = null, exportSmeltReq = null, exportOreReq = null;
                Request fortUpkeep = null, fortBuild = null, fortDirectiveCont = null, retinueBaseReq = null, retinueDevReq = null, wepRecastReq = null, wepBuildReq = null, exportWepReq = null;
                Request tributeSmeltReq = null, corveeReq = null;
                double fortDirectiveContUnits = 0;
                bool fortUpgradeToTier2 = false;
                bool survivalFoodSafe = string.IsNullOrEmpty(passAlloc.FoodUnmet) && survivalFoodGap <= Epsilon;
                bool martialAusterity = warfareEnabled && c.SecurityPosture == SecurityPosture.MartialAusterity && survivalFoodSafe && baseBudget > Epsilon;
                double austerityDefenseCap = martialAusterity ? MartialAusterityMaxDefenseShare * baseBudget : 0;
                var austerityDefenseRequests = martialAusterity ? new HashSet<Request>() : null;
                int targetRetinue = 0, baseRetinue = 0;
                if (warfareEnabled && survivalFoodSafe && maxRetinue > 0)
                {
                    int guardReq = c.Captives > 0 ? (int)Math.Ceiling(WarfareEconomy.RequiredGuardRetinue(w, c) - Epsilon) : 0;
                    if (c.SecurityPosture == SecurityPosture.MartialAusterity)
                    {
                        targetRetinue = Math.Min(maxRetinue, Math.Max(guardReq, Math.Max(1, (int)Math.Floor(Math.Min(maxRetinue, austerityDefenseCap * 0.55) + Epsilon))));
                        baseRetinue = targetRetinue;
                    }
                    else if (c.SecurityPosture == SecurityPosture.Alert)
                    {
                        int desired = Math.Max(1, (int)Math.Round(maxRetinue * (0.60 + 0.40 * Math.Max(0, c.CivicMartialEthos))));
                        targetRetinue = Math.Min(maxRetinue, Math.Max(guardReq, desired));
                        baseRetinue = Math.Min(targetRetinue, Math.Max(guardReq, Math.Max(1, (int)Math.Ceiling(targetRetinue * 0.5))));
                    }
                    else
                    {
                        double exposureSig = Numbers.Clamp(c.RecentRaidExposure / 0.15, 0, 1);
                        if (guardReq > 0 || c.RecentRaidExposure > 0.02 || c.CivicMartialEthos > 0.15 || (hasPredatorContact && residents >= 40))
                        {
                            double frac = Numbers.Clamp(0.20 + 0.55 * Math.Max(0, c.CivicMartialEthos) + 0.60 * exposureSig + (hasPredatorContact ? 0.25 : 0.0), 0, 1);
                            targetRetinue = Math.Min(maxRetinue, Math.Max(guardReq, (int)Math.Floor(maxRetinue * frac + 0.5)));
                            if (guardReq > 0 || c.RecentRaidExposure > 0.02 || c.CivicMartialEthos > 0.25)
                                baseRetinue = Math.Min(targetRetinue, Math.Max(guardReq, (int)Math.Ceiling(targetRetinue * 0.5)));
                        }
                    }
                }

                passAlloc.ExpeditionPlan = passExp;
                if (passExp != null && passExp.Crew > 0)
                {
                    expCrew = passExp.Crew;
                    expProvisionFood = passExp.ProvisionFood;
                    if (passExp.Material == MaterialId.Stone) expStone = passExp.PlannedDelivered;
                    else if (passExp.Material == MaterialId.Clay) expClay = passExp.PlannedDelivered;
                    else if (passExp.Material == MaterialId.Wood) expWood = passExp.PlannedDelivered;
                    else if (passExp.Material == MaterialId.Copper) expCopper = passExp.PlannedDelivered;
                    phaseBudget = Math.Max(0, phaseBudget - expCrew);
                    passAlloc.ResidentGoodsBudget = phaseBudget;
                }

                double Inventory(MaterialId m) => Math.Max(0, MaterialEconomy.Inventory(c, m))
                    + (m == MaterialId.Stone ? expStone : m == MaterialId.Clay ? expClay : m == MaterialId.Wood ? expWood : m == MaterialId.Copper ? expCopper : 0);

                // ---- Requests ----
                Request Request(string service, ServiceClass cls, CraftGood good, double units)
                {
                    if (!(units > Epsilon) || !byGood.ContainsKey(good)) return null;
                    var r = byGood[good];
                    var req = new Request { Service = service, Class = cls, Good = good, Units = units };
                    if (!Usable(r) || NeolithicProduction.Priority(candidate, good) <= 0) { req.Unmet = "missing capability"; passAlloc.Requests.Add(req); return req; }
                    var b = Craft(good);
                    if (r.AnimalFabric > 0) b = WithInput(b, r.AnimalFabric, CraftGood.AnimalFabric, units, ref phaseFreeFabric, true, out req.ReservedFabric);
                    if (b != null && r.HousingMaterial > 0) b = WithInput(b, r.HousingMaterial, CraftGood.HousingMaterial, units, ref phaseFreeMaterial, false, out req.ReservedMaterial);
                    if (b == null)
                    {
                        phaseFreeFabric += req.ReservedFabric; phaseFreeMaterial += req.ReservedMaterial;
                        req.ReservedFabric = req.ReservedMaterial = 0;
                        req.Unmet = "missing capability"; passAlloc.Requests.Add(req); return req;
                    }
                    req.Bundle = b; passAlloc.Requests.Add(req); return req;
                }

                Request("clothing", ServiceClass.Continuity, clothingRoute, clothingNow);
                Request("clothing reserve", ServiceClass.Recovery, clothingRoute, Math.Max(0, clothingUseful - clothingNow));

            bool RouteFeasible(CraftGood good, double people)
            {
                if (!(people > Epsilon)) return true;
                if (good == CraftGood.Housing)
                {
                    if (!fixedPossible) return false;
                    double units = people / n.HousingPeoplePerUnit;
                    double missing = Math.Max(0, units * byGood[CraftGood.Housing].HousingMaterial - phaseFreeMaterial);
                    if (!(missing > Epsilon)) return true;
                    if (!Usable(byGood[CraftGood.HousingMaterial])) return false;
                    double construction = missing * byGood[CraftGood.HousingMaterial].ConstructionMaterial;
                    return construction <= Inventory(MaterialId.Wood) + Accessible(MaterialId.Wood) +
                        Inventory(MaterialId.Clay) + Accessible(MaterialId.Clay) + Epsilon;
                }
                if (!tentsPossible) return false;
                double lightUnits = people / n.LightHousingPeoplePerUnit;
                double missingFabric = Math.Max(0,
                    lightUnits * byGood[CraftGood.LightHousing].AnimalFabric - phaseFreeFabric);
                if (!(missingFabric > Epsilon)) return true;
                return Usable(byGood[CraftGood.AnimalFabric]) &&
                    missingFabric *
                    byGood[CraftGood.AnimalFabric].AnimalFood <=
                    animalEnvelope + Epsilon;
            }
            CraftGood ShelterRoute(CraftGood preferred, double people)
            {
                CraftGood fallback = preferred == CraftGood.Housing
                    ? CraftGood.LightHousing : CraftGood.Housing;
                if (RouteFeasible(preferred, people)) return preferred;
                return RouteFeasible(fallback, people) ? fallback : preferred;
            }
            Request ShelterRequest(string service, ServiceClass cls,
                CraftGood preferred, double people)
            {
                if (!(people > Epsilon)) return null;
                var route = ShelterRoute(preferred, people);
                return Request(service, cls, route, people / PerUnit(route));
            }
            double fixedNow = NeolithicProduction.FixedHousingAt(w, c, w.Days);
            double fixedEnd = NeolithicProduction.FixedHousingAt(w, c, endDays);
            double fixedReplacementPeople = Math.Min(phaseGapPeople,
                Math.Max(0, fixedNow - fixedEnd) * n.HousingPeoplePerUnit);
            ShelterRequest("shelter replacement", ServiceClass.Continuity,
                CraftGood.Housing, fixedReplacementPeople);
            phaseGapPeople -= fixedReplacementPeople;
            double lightNow = Math.Max(0, c.Inventory.LightHousingUnits);
            double lightEnd = Math.Max(0, candidate.Inventory.LightHousingUnits);
            double lightReplacementPeople = Math.Min(phaseGapPeople,
                Math.Max(0, lightNow - lightEnd) * n.LightHousingPeoplePerUnit);
            ShelterRequest("portable shelter replacement", ServiceClass.Continuity,
                CraftGood.LightHousing, lightReplacementPeople);
            phaseGapPeople -= lightReplacementPeople;
            bool mobilePolicy = !fixedCapital && portableCapital &&
                (c.StationaryTurns == 0 || c.Moves > 0);
            CraftGood deficitPreferred = mobilePolicy ? CraftGood.LightHousing : CraftGood.Housing;
            var shelterDeficit = ShelterRequest("shelter deficit", ServiceClass.Recovery, deficitPreferred, phaseGapPeople);
            double shelterDeficitPeople = phaseGapPeople;
            // Field and herd equipment for the work staffed (continuity of retained assets).
            var farmToolCandidate = candidate;
            if (ploughHarvestActive && d.Established && AgriculturalTechnology.FixedFieldStaffingDiagnostic == null)
            {
                int priorOperating = Math.Min(Math.Max(0, residents - herders - fishers), (int)Math.Round(AgriculturalTechnology.OperatingFarmers(c)));
                if (priorOperating > farmers)
                {
                    var expanded = staffed.Copy();
                    var farmerSlot = expanded.Assignments.FirstOrDefault(a => a.Role == WorkforceRoles.Farmer);
                    if (farmerSlot != null) farmerSlot.Population = priorOperating;
                    else expanded.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.Farmer, Population = priorOperating });
                    farmToolCandidate = EconomicPlanner.Preview(c, expanded, residents);
                }
            }
            Request("farm tools", ServiceClass.Continuity, CraftGood.FarmTools, Math.Max(0, NeolithicProduction.Demand(w, farmToolCandidate, CraftGood.FarmTools, years, residents, false, false, d.Sources)));
            Request("herding tools", ServiceClass.Continuity, CraftGood.HerdingTools, Math.Max(0, NeolithicProduction.Demand(w, candidate, CraftGood.HerdingTools, years, residents, false, false, d.Sources)));
            // Fishing Tools continuity is sized only after the shared survival frontier fixes Fisher staffing.
            Request("fishing tools", ServiceClass.Continuity, CraftGood.FishingTools,
                fishers > 0 ? Math.Max(0, NeolithicProduction.FishingToolDemand(w, candidate, years)) : 0);
            // Copper tool recasting (Continuity): fast Toolmaker recasting of circulating scrap/stock ingots.
            double targetCopperTools = 0, missingCopperTools = 0, fromStockIngots = 0;
            if (copperEnabled && byGood.TryGetValue(CraftGood.CopperTools, out var copperToolsRec)
                && Usable(copperToolsRec) && NeolithicProduction.Priority(candidate, CraftGood.CopperTools) > 0)
            {
                targetCopperTools = CopperEconomy.TargetCopperTools(w, c, years, residents);
                double netCopperTools = Math.Max(0, c.Inventory.CopperTools) - c.TradeExport(CraftGood.CopperTools);
                missingCopperTools = Math.Max(0, targetCopperTools - netCopperTools);
                fromStockIngots = ch.IngotsPerCopperTool > Epsilon
                    ? Math.Min(missingCopperTools, phaseFreeIngots / ch.IngotsPerCopperTool)
                    : 0;
                if (fromStockIngots > Epsilon)
                {
                    var recastReq = Request("copper tool recasting", ServiceClass.Continuity, CraftGood.CopperTools, fromStockIngots);
                    if (recastReq != null && recastReq.Bundle != null)
                        phaseFreeIngots = Math.Max(0, phaseFreeIngots - fromStockIngots * ch.IngotsPerCopperTool);
                }
            }
            // Storage: the Pots the food reserve needs beyond natural storage.
            double potNeed = Math.Max(0, NeolithicProduction.PotDemand(w, c, years, residents));
            double kilnPots = KilnEconomy.FiringDemand(w, c, years, potNeed, d.Sources, planStaffing: true, extraWood: expWood);
            Request("kiln storage", ServiceClass.Recovery, CraftGood.KilnPots, kilnPots);
            Request("storage", ServiceClass.Recovery, CraftGood.Pots, potNeed - kilnPots);
            Request LabourRequest(string service, ServiceClass cls, string role, double persons)
            {
                if (!(persons > Epsilon)) return null;
                var b = new Bundle(); b.RoleYears[role] = years;
                var request = new Request { Service = service, Class = cls,
                    Role = role, Units = persons, Bundle = b };
                passAlloc.Requests.Add(request); return request;
            }
            // Consumption labour is the frozen Survival work above. Reserve
            // refill is Recovery; food for maximum cohort growth is
            // Development and competes on the same physical-return scale as
            // herd and field increments. This prevents the biological maximum
            // from being silently promoted to mandatory field continuity.
            var reserveFoodRequests = new List<Request>();
            bool ploughHarvestStaffing = harvestStaffing && gatherRate > Epsilon &&
                ((ploughHarvestActive && coveredFarmProd > 1 + Epsilon) || uncoveredFarmProd > 1 + Epsilon);
            double remainingToolFarmers = ploughHarvestActive ? Math.Max(0, toolWorkers - farmers) : 0;
            void AddFoodChannel(string harvestService, string gatherService, ServiceClass cls, double totalFood, ref double availTerrestrial)
            {
                if (!(totalFood > Epsilon) || !(gatherRate > Epsilon)) return;
                double left = totalFood;
                if (ploughHarvestStaffing && availTerrestrial > Epsilon)
                {
                    double terr = Math.Min(left, availTerrestrial);
                    if (ploughHarvestActive && coveredFarmProd > 1 + Epsilon && remainingToolFarmers > Epsilon && terr > Epsilon)
                    {
                        double rate = coveredFarmProd * gatherRate;
                        double covFood = Math.Min(terr, remainingToolFarmers * rate);
                        double covPersons = covFood / rate;
                        var req = LabourRequest(harvestService, cls, WorkforceRoles.Farmer, covPersons);
                        if (req != null)
                        {
                            req.Bundle.FoodService = rate;
                            if (cls == ServiceClass.Recovery) reserveFoodRequests.Add(req);
                            else if (cls == ServiceClass.Development) { req.PriorityScore = rate / Math.Max(Epsilon, years); req.DevelopmentFood = covFood; req.DevelopmentFoodPerUnit = rate; }
                        }
                        remainingToolFarmers = Math.Max(0, remainingToolFarmers - covPersons);
                        terr -= covFood; left -= covFood; availTerrestrial -= covFood;
                    }
                    if (uncoveredFarmProd > 1 + Epsilon && terr > Epsilon)
                    {
                        double rate = uncoveredFarmProd * gatherRate;
                        double uncovPersons = terr / rate;
                        var req = LabourRequest(harvestService, cls, WorkforceRoles.Farmer, uncovPersons);
                        if (req != null)
                        {
                            req.Bundle.FoodService = rate;
                            if (cls == ServiceClass.Recovery) reserveFoodRequests.Add(req);
                            else if (cls == ServiceClass.Development) { req.PriorityScore = rate / Math.Max(Epsilon, years); req.DevelopmentFood = terr; req.DevelopmentFoodPerUnit = rate; }
                        }
                        left -= terr; availTerrestrial -= terr;
                    }
                }
                if (left > Epsilon)
                {
                    var req = LabourRequest(gatherService, cls, WorkforceRoles.Gatherer, left / gatherRate);
                    if (req != null)
                    {
                        req.Bundle.FoodService = gatherRate;
                        if (cls == ServiceClass.Recovery) reserveFoodRequests.Add(req);
                        else if (cls == ServiceClass.Development) { req.PriorityScore = gatherRate / Math.Max(Epsilon, years); req.DevelopmentFood = left; req.DevelopmentFoodPerUnit = gatherRate; }
                    }
                }
            }
            double tributeGatherFood = 0;
            if (politiesEnabled && polityObl != null && !polityObl.FamineWaived && polityObl.StapleFoodTarget > Epsilon && survivalFoodSafe)
            {
                double postMealAboveReserve = Math.Max(0, c.Food + retainedFoodSupply - d.Meals - d.OperatingReserve);
                double tributeFoodGap = Math.Max(0, polityObl.StapleFoodTarget - postMealAboveReserve);
                tributeGatherFood = Math.Min(tributeFoodGap, remainingForage);
            }
            if (tributeGatherFood > Epsilon)
                AddFoodChannel("tribute food harvest", "tribute food gathering", ServiceClass.Continuity, tributeGatherFood, ref phaseRemainingTerrestrial);
            double phaseReserveGatherFood = tributeGatherFood > Epsilon
                ? Math.Min(reserveFoodGap, Math.Max(0, remainingForage - tributeGatherFood))
                : reserveGatherFood;
            double phaseGrowthGatherFood = tributeGatherFood > Epsilon
                ? Math.Min(growthFoodGap, Math.Max(0, remainingForage - tributeGatherFood - phaseReserveGatherFood))
                : growthGatherFood;
            AddFoodChannel("food reserve harvest", "food reserve recovery", ServiceClass.Recovery, phaseReserveGatherFood, ref phaseRemainingTerrestrial);
            AddFoodChannel("food growth harvest", "food growth gathering", ServiceClass.Development, phaseGrowthGatherFood, ref phaseRemainingTerrestrial);
            // These commitments were selected by the settlement supervisor
            // before bundle arbitration and already removed from `budget`.
            // Record them as frozen continuity requests so the allocation
            // ledger does not misdescribe retained capital as an unclassified
            // survival mandate or charge the labour a second time.
            void RetainedLabour(string service, string role, int persons)
            {
                if (persons <= 0) return;
                passAlloc.Requests.Add(new Request
                {
                    Service = service, Class = ServiceClass.Continuity,
                    Role = role, Units = persons, Granted = persons,
                    Frozen = true
                });
            }
            RetainedLabour("retained field operation", WorkforceRoles.Farmer,
                farmers);
            RetainedLabour("retained herd management", WorkforceRoles.Herder,
                herders);
            // Herd continuity is only the supervisor-selected retained herd.
            // A larger end-of-turn target is Development even when an assigned
            // herder has spare integer capacity. Crop and herd increments use
            // the same useful-food ledger and are ordered below by their local
            // retained return, rather than privileging a capability identity.
            double herdTarget = portfolio.HCurrent > 0
                ? Math.Floor(portfolio.HRetained + Epsilon) : -1;
            var herdDevelopment = new List<Request>();
            double integerGrowthCeiling = Math.Floor(portfolio.HGrowthCeiling + Epsilon);
            double animalFeedstock = clothingRoute == CraftGood.AnimalFabric &&
                byGood.ContainsKey(CraftGood.AnimalFabric)
                ? clothingUseful * byGood[CraftGood.AnimalFabric].AnimalFood : 0;
            // Animal textile need: where Animal Fabric is the only textile, the
            // tents the residents need are typed animal demand like clothing.
            animalFeedstock += tentAnimalNeed;
            double animalFeedstockShortfall = Math.Max(0, animalFeedstock -
                animalEnvelope);
            double plantFeedstockShortfall = Math.Max(0, plantFeedstock -
                Math.Max(d.PlantEnvelope, d.PlantEnvelopeClothing));
            // An unresolved authorized food service after accounting for the
            // retained farmers' complete harvest capacity is a continuation
            // demand signal. It may authorize Development alternatives, but it
            // is not itself a current receipt and spare labor alone creates no
            // such signal.
            double strategicDevelopmentFoodGap = currentDevelopmentFoodGap;
            double fieldGapPerYear = years > 0
                ? (strategicDevelopmentFoodGap + plantFeedstockShortfall) /
                    years : 0;
            passAlloc.IrrigationFoodGapPerYear = fieldGapPerYear;
            var fieldLadder = CultivationEconomy.Enabled(c) &&
                d.Footprint.Length > 0 && fieldGapPerYear > Epsilon
                ? CultivationEconomy.ExpansionLadder(w, c, years,
                    d.Footprint, fieldGapPerYear)
                : Array.Empty<CultivationEconomy.ExpansionStep>();
            // Value only the authoritative next-boundary retained-food change.
            // Multiplying that single-transition gain through the full planning
            // horizon invented repeated harvests on marginal land. Charge its
            // build work plus one bounded transition of recurring maintenance
            // and harvest work, preserving the resolver's maintenance/harvest
            // overlap.
            double ComparableFieldReturn(CultivationEconomy.ExpansionStep step)
            {
                double food = Math.Max(0, step.AnnualGain * years);
                double annualHarvest = effectiveFarmProd *
                    cfg.GatherPerPerson * perYear;
                double harvestWork = annualHarvest > Epsilon
                    ? food / annualHarvest : double.PositiveInfinity;
                double recurringWork = Math.Max(
                    Math.Max(0, step.MaintenancePerYear * years),
                    harvestWork);
                double work = Math.Max(0, step.WorkerYears) + recurringWork;
                return work > Epsilon && !double.IsInfinity(work)
                    ? food / work : 0;
            }
            double nextFieldReturn = fieldLadder
                .Where(step => step.AnnualGain > 0 && step.WorkerYears > 0)
                .Select(ComparableFieldReturn)
                .DefaultIfEmpty(double.PositiveInfinity)
                .First();
            double currentFieldReceipts = harvest + farmerPlantService +
                farmerFoodService;
            double currentFieldReturn = farmers > 0 &&
                currentFieldReceipts > Epsilon
                ? currentFieldReceipts / (farmers * years)
                : double.PositiveInfinity;
            double currentGatherReturn = foodGatherers > 0 && gatheredFood > Epsilon
                ? gatheredFood / (foodGatherers * years) : double.PositiveInfinity;
            double alternativeFoodReturn = Math.Min(nextFieldReturn,
                Math.Min(currentFieldReturn, currentGatherReturn));
            double substitutableHumanFood = currentFieldReceipts + gatheredFood;
            if (portfolio.HCurrent > 0 &&
                integerGrowthCeiling > herdTarget + Epsilon)
            {
                double remainingNeed = strategicDevelopmentFoodGap +
                    animalFeedstockShortfall;
                double remainingSubstitutionAuthorization =
                    substitutableHumanFood;
                int startTarget = Math.Max(0,
                    (int)Math.Floor(herdTarget + Epsilon));
                int endTarget = Math.Max(startTarget,
                    (int)Math.Floor(integerGrowthCeiling + Epsilon));
                double zero = site.Herd.ZeroDisplacementCapacity;
                var edges = new SortedSet<int> { startTarget, endTarget,
                    Math.Max(startTarget, Math.Min(endTarget,
                        (int)Math.Floor(zero + Epsilon))),
                    Math.Max(startTarget, Math.Min(endTarget,
                        (int)Math.Ceiling(zero - Epsilon))),
                    Math.Max(startTarget, Math.Min(endTarget,
                        (int)Math.Floor(portfolio.HSustainable + Epsilon))),
                    Math.Max(startTarget, Math.Min(endTarget,
                        (int)Math.Ceiling(portfolio.HSustainable - Epsilon))) };
                int prior = startTarget;
                foreach (int edge in edges.Where(x => x > startTarget)
                    .OrderBy(x => x))
                {
                    int bandAnimals = edge - prior;
                    if (bandAnimals <= 0) { prior = edge; continue; }
                    double Displaced(int animals) => Math.Max(0,
                        animals * herdProfile.FoodPerAnimal * intervals -
                        site.Survey.NonhumanFood);
                    double netFood = Math.Max(0,
                        bandAnimals * portfolio.ManagedFoodPerAnimal -
                        (Displaced(edge) - Displaced(prior)));
                    double foodPerAnimal = netFood / bandAnimals;
                    int bandHerders = HerdingTooling.RequiredHerdersFor(w, c,
                        years, edge);
                    int priorHerders = HerdingTooling.RequiredHerdersFor(w, c,
                        years, prior);
                    int addedHerdersForBand = Math.Max(0,
                        bandHerders - priorHerders);
                    double score = addedHerdersForBand > 0
                        ? netFood / (addedHerdersForBand * years)
                        : netFood > Epsilon ? double.PositiveInfinity : 0;
                    int directAnimals = foodPerAnimal > Epsilon
                        ? Math.Min(bandAnimals, Math.Max(0,
                            (int)Math.Ceiling(remainingNeed / foodPerAnimal -
                                Epsilon))) : 0;
                    remainingNeed = Math.Max(0, remainingNeed -
                        directAnimals * foodPerAnimal);
                    int substitutionAnimals = 0;
                    if (foodPerAnimal > Epsilon &&
                        score > alternativeFoodReturn + Epsilon &&
                        remainingSubstitutionAuthorization > Epsilon)
                    {
                        substitutionAnimals = Math.Min(
                            bandAnimals - directAnimals, Math.Max(0,
                                (int)Math.Ceiling(
                                    remainingSubstitutionAuthorization /
                                    foodPerAnimal - Epsilon)));
                        remainingSubstitutionAuthorization = Math.Max(0,
                            remainingSubstitutionAuthorization -
                            substitutionAnimals * foodPerAnimal);
                    }
                    // Natural growth inside the supervisor's retained,
                    // zero-displacement envelope is an explicit Development
                    // demand even when this turn's food buckets are already
                    // full. It still competes in return order and must fit the
                    // real staffing bundle; spare labor by itself creates no
                    // request. Beyond that envelope, only direct or genuine
                    // substitution demand authorizes expansion.
                    int sustainableAnimals = foodPerAnimal > Epsilon
                        ? Math.Max(0, Math.Min(edge,
                            (int)Math.Floor(portfolio.HSustainable + Epsilon)) -
                            prior) : 0;
                    int usefulAnimals = Math.Max(sustainableAnimals,
                        directAnimals + substitutionAnimals);
                    if (usefulAnimals > 0)
                    {
                        int authorizedEnd = prior + usefulAnimals;
                        int authorizedHerders = HerdingTooling.RequiredHerdersFor(
                            w, c, years, authorizedEnd);
                        int addedHerders = Math.Max(0,
                            authorizedHerders - priorHerders);
                        var b = new Bundle();
                        b.RoleYears[WorkforceRoles.Herder] = years *
                            addedHerders / usefulAnimals;
                        var request = new Request
                        {
                            Service = "herd development",
                            Class = ServiceClass.Development,
                            Role = WorkforceRoles.Herder,
                            Units = usefulAnimals,
                            Bundle = b,
                            WholeUnits = true,
                            HerdDevelopment = true,
                            DevelopmentAnimal = true,
                            PriorityScore = addedHerders > 0
                                ? usefulAnimals * foodPerAnimal /
                                    (addedHerders * years)
                                : double.PositiveInfinity,
                            DevelopmentFood = usefulAnimals * foodPerAnimal,
                            DevelopmentFoodPerUnit = foodPerAnimal,
                            TypedDevelopmentNeed = animalFeedstockShortfall,
                            SubstitutionFood = substitutionAnimals *
                                foodPerAnimal,
                            PolicyDevelopmentUnits = sustainableAnimals
                        };
                        herdDevelopment.Add(request);
                        passAlloc.Requests.Add(request);
                    }
                    prior = edge;
                }
            }
            // The Elder alone creates an infrastructure order. The ordinary
            // complete-bundle allocator pays Builders, intermediate materials,
            // extraction and generic tool service alongside housing.
            IrrigationProject irrigationProject = null;
            Request canalBuild = null, canalUpkeep = null;
            if (IrrigationEconomy.Enabled(w) && c.IsVillage &&
                c.People.HasTech(NeolithicTech.Irrigation))
            {
                double upkeep = IrrigationEconomy.UpkeepDemand(w, c, years);
                if (upkeep > Epsilon) canalUpkeep = Request("canal maintenance", ServiceClass.Continuity, CraftGood.CanalMaintenance, upkeep);
                if (fieldGapPerYear > Epsilon && IrrigationEconomy.FertileGate(w, c))
                {
                    irrigationProject = IrrigationEconomy.Opportunity(w, c);
                    if (irrigationProject != null)
                    {
                        canalBuild = Request("irrigation development", ServiceClass.Development, CraftGood.CanalConstruction, irrigationProject.Remaining);
                        canalBuild.DevelopmentPlant = true;
                        canalBuild.DevelopmentFood = irrigationProject.AnnualFoodGain * years;
                        canalBuild.DevelopmentFoodPerUnit = canalBuild.DevelopmentFood / irrigationProject.Remaining;
                        canalBuild.TypedDevelopmentNeed = plantFeedstockShortfall;
                        double constructionYears = canalBuild.Bundle?.RoleYears.Values.Sum() ?? double.PositiveInfinity;
                        double annualHarvest = irrigationProject.AnnualFoodGain / Math.Max(Epsilon, effectiveFarmProd * cfg.GatherPerPerson * perYear);
                        canalBuild.PriorityScore = irrigationProject.AnnualFoodGain * years /
                            Math.Max(Epsilon, constructionYears * irrigationProject.Remaining + annualHarvest * years);
                    }
                }
            }
            Request weirBuild = null; var weirInvestment = new WeirInvestment(-1,0,0);
            if (w.Config.Weirs != null && WeirEconomy.Enabled(w,c) && Usable(byGood[CraftGood.WeirConstruction]))
            {
                double woodRate = SpecialistProductivity.ExtractionRate(w,c,MaterialId.Wood,
                    c.People.HasTech(EconomicIntents.RequiredTechnology(MaterialEconomy.Specialist(MaterialId.Wood))) ? MaterialEconomy.Specialist(MaterialId.Wood) : WorkforceRoles.Gatherer)*perYear;
                double cost = RecurringBundleRoleYears(CraftGood.WeirConstruction)+w.Config.Weirs.Wood/Math.Max(Epsilon,woodRate);
                // Charge replacement of the construction tool even when opening
                // inventory covers it. Hand Tools are the conservative service path.
                double stoneRate = SpecialistProductivity.ExtractionRate(w,c,MaterialId.Stone,
                    c.People.HasTech(NeolithicTech.Toolmaking) ? MaterialEconomy.Specialist(MaterialId.Stone) : WorkforceRoles.Gatherer)*perYear;
                cost += RecurringBundleRoleYears(CraftGood.HandTools)+byGood[CraftGood.HandTools].Stone/Math.Max(Epsilon,stoneRate);
                weirInvestment = WeirEconomy.Investment(w,c,d.FishingAccess,fishers,cost);
                if (weirInvestment.Amount > Epsilon)
                {
                    weirBuild = Request("river-lake weir",ServiceClass.Development,CraftGood.WeirConstruction,weirInvestment.Amount);
                    if(weirBuild!=null)weirBuild.PriorityScore=weirInvestment.Score;
                }
            }
            Request kilnBuild = null;
            double kilnDemand = KilnEconomy.BuildDemand(w, c, years);
            if (kilnDemand > Epsilon && Usable(byGood[CraftGood.KilnConstruction]) && Usable(byGood[CraftGood.KilnPots]))
            {
                double woodRate = SpecialistProductivity.ExtractionRate(w, c, MaterialId.Wood,
                    c.People.HasTech(EconomicIntents.RequiredTechnology(MaterialEconomy.Specialist(MaterialId.Wood))) ? MaterialEconomy.Specialist(MaterialId.Wood) : WorkforceRoles.Gatherer) * perYear;
                double saved = Craft(CraftGood.Pots).RoleYears.Values.Sum() - Craft(CraftGood.KilnPots).RoleYears.Values.Sum()
                    - w.Config.Kilns.FuelPerPot / Math.Max(Epsilon, woodRate);
                double buildCost = RecurringBundleRoleYears(CraftGood.KilnConstruction)
                    + w.Config.Kilns.HousingMaterials * byGood[CraftGood.HousingMaterial].ConstructionMaterial / Math.Max(Epsilon, woodRate);
                double k = Math.Log(2) / w.Config.Kilns.HalfLifeYears;
                double saving = saved * (1 - Math.Exp(-k * w.Config.Kilns.PaybackYears)) / k;
                if (saving > buildCost && (Inventory(MaterialId.Wood) + passAlloc.AccessibleWood) > Epsilon)
                {
                    kilnBuild = Request("kiln capacity", ServiceClass.Development, CraftGood.KilnConstruction, kilnDemand);
                    if (kilnBuild != null) kilnBuild.PriorityScore = saving / Math.Max(Epsilon, buildCost);
                }
            }
            Request civicUpkeep = null, civicBuild = null, civicStewards = null;
            Request sanitUpkeep = null, sanitBuild = null;
            double coreStewards = 0, civicReqCapNow = 0, civicReqStewardsNow = 0;
            bool civicActive = CivicGovernance.Enabled(cfg) && c.IsVillage;
            double civicTAmort = 0, civicCPlan = 0, civicDeltaEff = 0, civicReqCapPlan = 0;
            bool civicRecipes = false;
            if (civicActive)
            {
                double cMax = CivicGovernance.MaxComplexity(w, c);
                civicTAmort = Math.Max(years, n.ReferenceTurnYears);
                civicCPlan = Math.Min(cMax, Math.Max(c.CivicComplexity, CivicGovernance.NextComplexity(w, c, civicTAmort)));
                civicDeltaEff = CivicGovernance.EffectiveCivicDecayRate(w, c);
                civicRecipes = CivicGovernance.CivicRecipesAvailable(w, c);
                civicReqCapNow = CivicGovernance.RequiredCivicCapital(w, c, residents);
                civicReqStewardsNow = CivicGovernance.RequiredStewards(w, c, residents);
                civicReqCapPlan = CivicGovernance.RequiredCivicCapital(cfg, residents, civicCPlan, c.CivicStratification);
            }
            if (governanceEnabled && warfareEnabled && survivalFoodSafe && maxRetinue > 0
                && directiveSpec.Directive == SubordinateDirective.LevyMobilization
                && directiveSpec.LevyRetinueTargetFraction > Epsilon)
            {
                double estCoreStewards = civicActive && CivicGovernance.StewardAvailable(w, c)
                    && c.CivicCapital > Epsilon && c.CivicComplexity > 1e-12
                    && civicReqCapNow > 1e-12 && civicReqStewardsNow > 1e-12
                    ? Math.Min(1.0, c.CivicCapital / civicReqCapNow) * civicReqStewardsNow
                    : 0.0;
                int freeAfterStewards = Math.Max(0, freeResidents - (int)Math.Ceiling(estCoreStewards - Epsilon));
                int levyTarget = (int)Math.Floor(freeResidents * directiveSpec.LevyRetinueTargetFraction + 1e-9);
                if (levyTarget <= 0 && freeAfterStewards > 0) levyTarget = 1;
                levyTarget = Math.Min(maxRetinue, Math.Min(freeAfterStewards, levyTarget));
                if (levyTarget > baseRetinue) baseRetinue = levyTarget;
                if (levyTarget > targetRetinue) targetRetinue = levyTarget;
            }
            double RecurringBundleRoleYears(CraftGood good)
            {
                if (!byGood.TryGetValue(good, out var r) || !Usable(r)) return double.PositiveInfinity;
                var b = Craft(good);
                if (b == null) return double.PositiveInfinity;
                double ry = b.RoleYears.Values.Sum();
                if (r.HousingMaterial > 0)
                {
                    var hm = byGood.TryGetValue(CraftGood.HousingMaterial, out var hmr) && Usable(hmr)
                        ? Craft(CraftGood.HousingMaterial) : null;
                    if (hm == null) return double.PositiveInfinity;
                    ry += r.HousingMaterial * hm.RoleYears.Values.Sum();
                }
                return ry;
            }
            void AddCivicContinuity()
            {
                if (!civicActive) return;
                // Continuity 1: civic maintenance (capped to ReqCap(N, C_plan, P) so bootstrapped
                // SmoothCalendar capital is maintained while abandoned ruins decay naturally).
                if (c.CivicCapital > Epsilon && civicRecipes && civicReqCapPlan > 1e-12)
                {
                    double upkeep = CivicGovernance.CivicMaintenanceTarget(w, c, years, civicCPlan, residents);
                    if (upkeep > Epsilon)
                        civicUpkeep = Request("civic maintenance", ServiceClass.Continuity, CraftGood.CivicMaintenance, upkeep);
                }

                // Continuity 2: core stewards (WholeUnits = false, pure labour -> immune to material shortages).
                if (CivicGovernance.StewardAvailable(w, c) && c.CivicCapital > Epsilon && c.CivicComplexity > 1e-12 &&
                    civicReqCapNow > 1e-12 && civicReqStewardsNow > 1e-12)
                {
                    coreStewards = Math.Min(1.0, c.CivicCapital / civicReqCapNow) * civicReqStewardsNow;
                    if (coreStewards > Epsilon)
                        LabourRequest("core stewards", ServiceClass.Continuity, WorkforceRoles.Steward, coreStewards);
                }

                // Continuity 3 (Phase 2): sanitation maintenance, capped to ReqSanitCap(N).
                if (CivicGovernance.SanitationEnabled(cfg) && c.SanitationCapital > Epsilon && CivicGovernance.SanitationRecipesAvailable(w, c))
                {
                    double upkeep = CivicGovernance.SanitationMaintenanceTarget(w, c, years, residents);
                    if (upkeep > Epsilon)
                        sanitUpkeep = Request("sanitation maintenance", ServiceClass.Continuity, CraftGood.SanitationMaintenance, upkeep);
                }
            }
            void AddCivicDevelopment()
            {
                if (!civicActive) return;
                var cs = cfg.Civic;
                // Development 1: civic development (competes in PriorityScore order without requiring a food gap).
                if (civicRecipes && residents >= cs.DevelopmentMinPopulation && civicReqCapPlan > 1e-12)
                {
                    double deltaK = Math.Max(0, civicReqCapPlan - c.CivicCapital);
                    if (deltaK > Epsilon)
                    {
                        civicBuild = Request("civic development", ServiceClass.Development, CraftGood.CivicConstruction, deltaK);
                        if (civicBuild != null && civicBuild.Bundle != null)
                        {
                            bool has3A = c.People != null && c.People.HasCivicPrecedent(CivicPrecedents.TokensAndAccounting);
                            double deltaI = deltaK / civicReqCapPlan;
                            double reqStewardsPlan = CivicGovernance.RequiredStewards(cfg, residents, civicCPlan,
                                c.CivicStratification, has3A, c.LastEnvironmentalStratification);
                            // Marginal Steward cost matched to deltaI so deltaI cancels algebraically in all states
                            // (including SmoothCalendar Turn 2+ when K_open > ReqCap(N, C, P) and post-dip over-capitalization).
                            double deltaSScore = deltaI * reqStewardsPlan;
                            double buildRoleYears = civicBuild.Bundle.RoleYears.Values.Sum();
                            double maintRoleYears = RecurringBundleRoleYears(CraftGood.CivicMaintenance);
                            double wCivicYr = buildRoleYears * deltaK / Math.Max(Epsilon, civicTAmort)
                                + deltaSScore
                                + maintRoleYears * deltaK * civicDeltaEff;
                            double dCrowd = PhysicalDemography.CrowdingMortalityRate(cfg, residents);
                            double alphaC = CivicGovernance.CrowdingMitigationAlpha(cfg, civicCPlan, c.CivicStratification);
                            double foodPerDeath = cs.CivicDeathFoodYears * PhysicalDemography.FoodPerPersonYear(cfg);
                            double numerator = residents * dCrowd * alphaC * deltaI * foodPerDeath;
                            civicBuild.PriorityScore = wCivicYr > Epsilon && !double.IsInfinity(wCivicYr)
                                ? Math.Max(0, numerator / wCivicYr) : 0;
                        }

                        // Development 2: civic stewards (placed immediately after civic development with identical
                        // PriorityScore; sized strictly to opening C so Turn 1 at C == 0 staffs 0 idle Stewards).
                        if (civicBuild != null && civicBuild.Bundle != null &&
                            c.CivicComplexity > 1e-12 && CivicGovernance.StewardAvailable(w, c) &&
                            civicReqCapNow > 1e-12 && civicReqStewardsNow > 1e-12 &&
                            c.CivicCapital < civicReqCapNow - Epsilon)
                        {
                            double devStewards = Math.Max(0, civicReqStewardsNow - coreStewards);
                            if (devStewards > Epsilon)
                            {
                                civicStewards = LabourRequest("civic stewards", ServiceClass.Development,
                                    WorkforceRoles.Steward, devStewards);
                                if (civicStewards != null)
                                    civicStewards.PriorityScore = civicBuild.PriorityScore;
                            }
                        }
                    }
                }

                // Development 3 (Phase 2): sanitation development, only where local freshwater can carry the drains.
                if (CivicGovernance.SanitationEnabled(cfg) && CivicGovernance.SanitationRecipesAvailable(w, c) &&
                    residents >= cs.SanitationDevelopmentMinPopulation)
                {
                    double reqSanit = CivicGovernance.RequiredSanitationCapital(cfg, residents);
                    double wAvail = reqSanit > 1e-12 ? CivicGovernance.ForecastSanitationWaterFraction(w, c, years, residents) : 0;
                    if (wAvail > 0.05)
                    {
                        double deltaKs = Math.Max(0, reqSanit * wAvail - c.SanitationCapital);
                        if (deltaKs > Epsilon)
                        {
                            sanitBuild = Request("sanitation development", ServiceClass.Development, CraftGood.SanitationConstruction, deltaKs);
                            if (sanitBuild != null && sanitBuild.Bundle != null)
                            {
                                double deltaIs = deltaKs / reqSanit;
                                double buildRoleYears = sanitBuild.Bundle.RoleYears.Values.Sum();
                                double maintRoleYears = RecurringBundleRoleYears(CraftGood.SanitationMaintenance);
                                double wSanitYr = buildRoleYears * deltaKs / Math.Max(Epsilon, civicTAmort)
                                    + maintRoleYears * deltaKs * CivicGovernance.SanitationDecayRate(cfg);
                                double dDisease = PhysicalDemography.DiseaseMortalityRate(cfg, residents);
                                double alphaD = 1 - CivicGovernance.DiseaseMitigationFor(cfg, civicCPlan, c.CivicStratification, 1.0);
                                double foodPerDeath = cs.SanitationDeathFoodYears * PhysicalDemography.FoodPerPersonYear(cfg);
                                double numerator = residents * dDisease * alphaD * deltaIs * foodPerDeath;
                                sanitBuild.PriorityScore = wSanitYr > Epsilon && !double.IsInfinity(wSanitYr)
                                    ? Math.Max(0, numerator / wSanitYr) : 0;
                            }
                        }
                    }
                }
            }
            double ActiveCivicStewardDevelopmentTarget()
            {
                if (civicStewards == null || c.CivicComplexity <= 1e-12 || !(civicReqCapNow > 1e-12) || !(civicReqStewardsNow > 1e-12))
                    return 0;
                double activeTarget = Math.Min(1.0, (c.CivicCapital + (civicBuild?.Granted ?? 0)) / civicReqCapNow) * civicReqStewardsNow;
                return Math.Min(civicStewards.Units, Math.Max(0, activeTarget - coreStewards));
            }
            double missingCopperWeapons = 0, weaponsFromStockIngots = 0;
            void AddWarfareContinuity(bool asAusterityProtected)
            {
                if (!warfareEnabled || !survivalFoodSafe) return;
                ServiceClass cls = asAusterityProtected ? ServiceClass.Protected : ServiceClass.Continuity;
                if (fortTierOpen > 0 && fortCapitalOpen > Epsilon
                    && byGood.TryGetValue(CraftGood.FortificationMaintenance, out var fmRec) && Usable(fmRec)
                    && NeolithicProduction.Priority(candidate, CraftGood.FortificationMaintenance) > 0)
                {
                    double fortMaint = WarfareEconomy.FortificationMaintenanceTarget(w, c, years, residents);
                    if (fortMaint > Epsilon)
                    {
                        fortUpkeep = Request("fortification maintenance", cls, CraftGood.FortificationMaintenance, fortMaint);
                        if (asAusterityProtected && fortUpkeep != null && fortUpkeep.Bundle != null)
                            austerityDefenseRequests.Add(fortUpkeep);
                    }
                }
                if (survivalFoodSafe && baseRetinue > 0)
                {
                    retinueBaseReq = LabourRequest("retinue", cls, WorkforceRoles.Retinue, baseRetinue);
                    if (asAusterityProtected && retinueBaseReq != null && retinueBaseReq.Bundle != null)
                        austerityDefenseRequests.Add(retinueBaseReq);
                }
                if (survivalFoodSafe && copperEnabled && targetRetinue > 0
                    && byGood.TryGetValue(CraftGood.CopperWeapons, out var cwRec) && Usable(cwRec)
                    && NeolithicProduction.Priority(candidate, CraftGood.CopperWeapons) > 0)
                {
                    double targetWeapons = targetRetinue * ch.WeaponsPerRetinue;
                    double netWeapons = Math.Max(0, c.Inventory.CopperWeapons) - c.TradeExport(CraftGood.CopperWeapons);
                    missingCopperWeapons = Math.Max(0, targetWeapons - netWeapons);
                    weaponsFromStockIngots = ch.IngotsPerCopperWeapon > Epsilon
                        ? Math.Min(missingCopperWeapons, phaseFreeIngots / ch.IngotsPerCopperWeapon)
                        : 0;
                    if (weaponsFromStockIngots > Epsilon)
                    {
                        wepRecastReq = Request("copper weapon recasting", cls, CraftGood.CopperWeapons, weaponsFromStockIngots);
                        if (wepRecastReq != null && wepRecastReq.Bundle != null)
                        {
                            phaseFreeIngots = Math.Max(0, phaseFreeIngots - weaponsFromStockIngots * ch.IngotsPerCopperWeapon);
                            if (asAusterityProtected) austerityDefenseRequests.Add(wepRecastReq);
                        }
                    }
                }
            }
            void AddPolityContinuity()
            {
                if (!politiesEnabled || !survivalFoodSafe) return;
                if (c.TributeExports != null)
                {
                    var goods = PolityEconomy.PortableWealthGoods;
                    for (int gi = 0; gi < goods.Length; gi++)
                    {
                        var good = goods[gi];
                        double tribUnits = c.TributeExport(good);
                        if (!(tribUnits > Epsilon) || !byGood.ContainsKey(good)) continue;
                        if (good == CraftGood.CopperTools)
                        {
                            if (!copperEnabled || ch == null || !Usable(byGood[CraftGood.CopperTools]) || NeolithicProduction.Priority(candidate, CraftGood.CopperTools) <= 0)
                                continue;
                            double fromStock = ch.IngotsPerCopperTool > Epsilon
                                ? Math.Min(tribUnits, phaseFreeIngots / ch.IngotsPerCopperTool)
                                : 0;
                            if (fromStock > Epsilon)
                            {
                                var reqStock = Request("tribute copper tools", ServiceClass.Continuity, CraftGood.CopperTools, fromStock);
                                if (reqStock != null && reqStock.Bundle != null)
                                    phaseFreeIngots = Math.Max(0, phaseFreeIngots - fromStock * ch.IngotsPerCopperTool);
                            }
                            double remCast = Math.Max(0, tribUnits - fromStock);
                            if (remCast > Epsilon && smelterService > Epsilon && ch.IngotsPerCopperTool > Epsilon
                                && byGood.TryGetValue(CraftGood.CopperSmelting, out var csRecTrib) && Usable(csRecTrib))
                            {
                                double cap = Math.Min(remCast, smelterService / ch.IngotsPerCopperTool);
                                var castB = Craft(CraftGood.CopperTools);
                                var smeltB = Craft(CraftGood.CopperSmelting);
                                if (cap > Epsilon && castB != null && smeltB != null)
                                {
                                    castB.Add(smeltB, ch.IngotsPerCopperTool);
                                    passAlloc.Requests.Add(new Request
                                    {
                                        Service = "tribute copper tools",
                                        Class = ServiceClass.Continuity,
                                        Good = CraftGood.CopperTools,
                                        Units = cap,
                                        Bundle = castB
                                    });
                                }
                            }
                            continue;
                        }
                        double reqUnits = good == CraftGood.CopperSmelting ? Math.Min(tribUnits, smelterService) : tribUnits;
                        if (!(reqUnits > Epsilon)) continue;
                        var tribReq = Request("tribute " + good, ServiceClass.Continuity, good, reqUnits);
                        if (good == CraftGood.CopperSmelting && tribReq != null && tribReq.Bundle != null)
                            tributeSmeltReq = tribReq;
                    }
                }
                if (polityObl != null && polityObl.CorveeWorkersRequested > Epsilon)
                {
                    double corveePersons = Math.Floor(polityObl.CorveeWorkersRequested + Epsilon);
                    if (corveePersons > Epsilon)
                    {
                        var cb = new Bundle { CorveeYears = years };
                        corveeReq = new Request
                        {
                            Service = "corvee labor",
                            Class = ServiceClass.Continuity,
                            Units = corveePersons,
                            Bundle = cb
                        };
                        passAlloc.Requests.Add(corveeReq);
                    }
                }
                if (governanceEnabled && polityObl != null && polityObl.DesiredPoliticalStewards > 0
                    && CivicGovernance.StewardAvailable(w, c))
                {
                    int maxPolStewards = (int)Math.Floor(freeResidents * ch.MaxPoliticalStewardFraction + 1e-9);
                    int freeRoomAfterCore = Math.Max(0, freeResidents - (int)Math.Ceiling(coreStewards - Epsilon));
                    int wantPolStewards = Math.Min(polityObl.DesiredPoliticalStewards, Math.Min(maxPolStewards, freeRoomAfterCore));
                    if (wantPolStewards > 0)
                        LabourRequest("polity stewards", ServiceClass.Continuity, WorkforceRoles.Steward, wantPolStewards);
                }
                if (governanceEnabled && warfareEnabled && !martialAusterity
                    && directiveSpec.Directive == SubordinateDirective.FortifyPriority
                    && directiveSpec.FortifyContinuityGapShare > Epsilon
                    && WarfareEconomy.FortificationTier1Unlocked(w, c)
                    && byGood.TryGetValue(CraftGood.FortificationConstruction, out var fcRecDir) && Usable(fcRecDir)
                    && NeolithicProduction.Priority(candidate, CraftGood.FortificationConstruction) > 0)
                {
                    double reqT1Dir = WarfareEconomy.RequiredFortificationCapital(cfg, 1, residents);
                    bool tier1ReadyDir = fortTierOpen == 0 || fortCapitalOpen >= 0.85 * reqT1Dir;
                    bool allowTier2Dir = tier1ReadyDir && WarfareEconomy.FortificationTier2Unlocked(w, c);
                    double deltaFortDir = WarfareEconomy.FortificationBuildDemand(w, c, years, out int targetTierDir, out bool isUpgradeDir, residents, allowTier2Dir);
                    double contUnits = deltaFortDir * Numbers.Clamp(directiveSpec.FortifyContinuityGapShare, 0.0, 0.50);
                    if (contUnits > Epsilon)
                    {
                        fortDirectiveCont = Request("fortification directive", ServiceClass.Continuity, CraftGood.FortificationConstruction, contUnits);
                        if (fortDirectiveCont != null && fortDirectiveCont.Bundle != null)
                        {
                            fortDirectiveContUnits = contUnits;
                            if (isUpgradeDir && targetTierDir >= 2)
                                fortUpgradeToTier2 = true;
                        }
                    }
                }
            }
            void AddWarfareDevelopment(bool asAusterityProtected)
            {
                if (!warfareEnabled || !survivalFoodSafe) return;
                ServiceClass cls = asAusterityProtected ? ServiceClass.Protected : ServiceClass.Development;
                double foodPerWorkerYear = cfg.GatherPerPerson * perYear;
                // Fortification Construction / Tier-2 Upgrade
                if (WarfareEconomy.FortificationTier1Unlocked(w, c)
                    && byGood.TryGetValue(CraftGood.FortificationConstruction, out var fcRec) && Usable(fcRec)
                    && NeolithicProduction.Priority(candidate, CraftGood.FortificationConstruction) > 0)
                {
                    bool fortifyDirective = governanceEnabled
                        && directiveSpec.Directive == SubordinateDirective.FortifyPriority
                        && directiveSpec.FortifyPriorityMultiplier > 1.0 + Epsilon;
                    bool wantsWalls = fortifyDirective || threatSignal > 0.15 || fortCapitalOpen > Epsilon || (c.IsVillage && residents >= 80 && hasNearbyForeign);
                    if (wantsWalls)
                    {
                        double reqT1 = WarfareEconomy.RequiredFortificationCapital(cfg, 1, residents);
                        bool tier1ReadyForUpgrade = fortTierOpen == 0 || fortCapitalOpen >= 0.85 * reqT1;
                        bool allowTier2 = tier1ReadyForUpgrade && WarfareEconomy.FortificationTier2Unlocked(w, c)
                            && (fortifyDirective || threatSignal >= 0.35 || (residents >= 150 && hasNearbyForeign && c.CivicMartialEthos >= -0.30));
                        double deltaFort = WarfareEconomy.FortificationBuildDemand(w, c, years, out int targetTier, out bool isUpgrade, residents, allowTier2);
                        if (!asAusterityProtected && fortDirectiveContUnits > Epsilon)
                            deltaFort = Math.Max(0.0, deltaFort - fortDirectiveContUnits);
                        if (deltaFort > Epsilon)
                        {
                            fortBuild = Request("fortification development", cls, CraftGood.FortificationConstruction, deltaFort);
                            if (fortBuild != null && fortBuild.Bundle != null)
                            {
                                fortUpgradeToTier2 = isUpgrade && targetTier >= 2;
                                double baseFortScore = (1.2 + 3.5 * threatSignal + (c.IsVillage ? 0.5 : 0.0)) * foodPerWorkerYear;
                                fortBuild.PriorityScore = fortifyDirective
                                    ? baseFortScore * directiveSpec.FortifyPriorityMultiplier
                                    : baseFortScore;
                                if (asAusterityProtected) austerityDefenseRequests.Add(fortBuild);
                            }
                        }
                    }
                }
                // Standing Retinue Expansion (beyond Continuity baseline)
                if (!asAusterityProtected && targetRetinue > baseRetinue)
                {
                    retinueDevReq = LabourRequest("retinue expansion", ServiceClass.Development, WorkforceRoles.Retinue, targetRetinue - baseRetinue);
                    if (retinueDevReq != null)
                        retinueDevReq.PriorityScore = (1.0 + 3.2 * threatSignal + 1.2 * Math.Max(0, c.CivicMartialEthos)) * foodPerWorkerYear;
                }
                // Smelt-and-Cast New Copper Weapons (capped strictly at Retinue * WeaponsPerRetinue)
                double newWeaponsNeed = Math.Max(0, missingCopperWeapons - weaponsFromStockIngots);
                if (copperEnabled && targetRetinue > 0 && newWeaponsNeed > Epsilon && smelterService > Epsilon
                    && byGood.TryGetValue(CraftGood.CopperWeapons, out var cwRec2) && Usable(cwRec2) && NeolithicProduction.Priority(candidate, CraftGood.CopperWeapons) > 0
                    && byGood.TryGetValue(CraftGood.CopperSmelting, out var csRecW) && Usable(csRecW) && NeolithicProduction.Priority(candidate, CraftGood.CopperSmelting) > 0)
                {
                    double maxWepBySmelter = ch.IngotsPerCopperWeapon > Epsilon ? smelterService / ch.IngotsPerCopperWeapon : 0;
                    double reqWepUnits = Math.Min(newWeaponsNeed, maxWepBySmelter);
                    if (reqWepUnits > Epsilon)
                    {
                        var castB = Craft(CraftGood.CopperWeapons);
                        var smeltB = Craft(CraftGood.CopperSmelting);
                        if (castB != null && smeltB != null)
                        {
                            castB.Add(smeltB, ch.IngotsPerCopperWeapon);
                            wepBuildReq = new Request
                            {
                                Service = "copper weapons",
                                Class = cls,
                                Good = CraftGood.CopperWeapons,
                                Units = reqWepUnits,
                                Bundle = castB,
                                PriorityScore = (1.4 + 3.0 * threatSignal + 1.0 * Math.Max(0, c.CivicMartialEthos)) * foodPerWorkerYear
                            };
                            passAlloc.Requests.Add(wepBuildReq);
                            if (asAusterityProtected) austerityDefenseRequests.Add(wepBuildReq);
                        }
                    }
                }
                // Bounded Export Surplus Copper Weapons (smelter hubs with active contacts, strictly lower priority than domestic tools/weapons).
                if (!asAusterityProtected && copperEnabled && smelterService > Epsilon && CopperEconomy.HasActiveContact(c)
                    && (Inventory(MaterialId.Wood) + Accessible(MaterialId.Wood)) > ch.WoodFuelPerIngot
                    && (Inventory(MaterialId.Copper) + Accessible(MaterialId.Copper)) > Epsilon
                    && byGood.TryGetValue(CraftGood.CopperWeapons, out var cwRecE) && Usable(cwRecE) && NeolithicProduction.Priority(candidate, CraftGood.CopperWeapons) > 0
                    && byGood.TryGetValue(CraftGood.CopperSmelting, out var csRecE) && Usable(csRecE) && NeolithicProduction.Priority(candidate, CraftGood.CopperSmelting) > 0)
                {
                    const double MaxExportWeaponSurplus = 6.0;
                    const double MaxExportWeaponPerTurn = 4.0;
                    double domesticTargetWep = targetRetinue * ch.WeaponsPerRetinue;
                    double netHeldWep = Math.Max(0, c.Inventory.CopperWeapons) - c.TradeExport(CraftGood.CopperWeapons);
                    double plannedDomesticWep = Math.Max(0, weaponsFromStockIngots + (wepBuildReq?.Units ?? 0));
                    double exportWepRoom = Math.Max(0, domesticTargetWep + MaxExportWeaponSurplus - (netHeldWep + plannedDomesticWep));
                    double maxWepBySmelt = ch.IngotsPerCopperWeapon > Epsilon ? smelterService / ch.IngotsPerCopperWeapon : 0;
                    double reqExportWep = Math.Min(MaxExportWeaponPerTurn, Math.Min(exportWepRoom, maxWepBySmelt));
                    if (reqExportWep > Epsilon)
                    {
                        var castB = Craft(CraftGood.CopperWeapons);
                        var smeltB = Craft(CraftGood.CopperSmelting);
                        if (castB != null && smeltB != null)
                        {
                            castB.Add(smeltB, ch.IngotsPerCopperWeapon);
                            exportWepReq = new Request
                            {
                                Service = "export copper weapons",
                                Class = ServiceClass.Development,
                                Good = CraftGood.CopperWeapons,
                                Units = reqExportWep,
                                Bundle = castB,
                                PriorityScore = 0.65 * foodPerWorkerYear
                            };
                            passAlloc.Requests.Add(exportWepReq);
                        }
                    }
                }
            }
            // Field development is authorized by the same projected food gap,
            // plus only the typed plant-feedstock shortfall that current stock
            // and receipts cannot cover. Counting the whole textile input on
            // top of d.Supply was the marginal-grassland ratchet: it requested
            // new fields even while the existing plant envelope covered Cloth.
            if (!NoFieldDevelopmentDiagnostic && CultivationEconomy.Enabled(c) && d.Footprint.Length > 0)
            {
                if (ResolutionMetrics.CaptureDemandAllocations)
                {
                    passAlloc.FieldExpansionEligible = true;
                    passAlloc.FieldPotentialSteps = 0;
                    foreach (var step in CultivationEconomy.ExpansionLadder(w, c, years, d.Footprint))
                    {
                        if (!(step.AnnualGain > 0) || !(step.WorkerYears > 0)) continue;
                        passAlloc.FieldPotentialSteps++; passAlloc.FieldPotentialGainPerYear += step.AnnualGain; passAlloc.FieldPotentialWorkerYears += step.WorkerYears;
                    }
                }
                if (fieldGapPerYear > Epsilon)
                {
                    double gain = 0, buildYears = 0;
                    double marginalScore = double.PositiveInfinity;
                    foreach (var step in fieldLadder)
                    {
                        if (gain >= fieldGapPerYear - Epsilon) break;
                        if (!(step.AnnualGain > 0) || !(step.WorkerYears > 0)) continue;
                        gain += step.AnnualGain; buildYears += step.WorkerYears;
                        marginalScore = Math.Min(marginalScore,
                            ComparableFieldReturn(step));
                        if (ResolutionMetrics.CaptureDemandAllocations)
                        {
                            passAlloc.FieldExpansionSteps++;
                            passAlloc.FieldExpansionMinimumScore = Math.Min(passAlloc.FieldExpansionMinimumScore, ComparableFieldReturn(step));
                        }
                    }
                    passAlloc.FieldExpansionGapPerYear = fieldGapPerYear; passAlloc.FieldExpansionGainPerYear = gain; passAlloc.FieldExpansionWorkerYears = buildYears;
                    var fieldDevelopment = LabourRequest("field expansion",
                        ServiceClass.Development, WorkforceRoles.Farmer,
                        buildYears / years);
                    if (fieldDevelopment != null)
                    {
                        fieldDevelopment.PriorityScore = double.IsInfinity(marginalScore)
                            ? 0 : Math.Max(0, marginalScore);
                        fieldDevelopment.DevelopmentFood = Math.Max(0, gain * years);
                        fieldDevelopment.DevelopmentFoodPerUnit =
                            fieldDevelopment.Units > Epsilon
                                ? fieldDevelopment.DevelopmentFood /
                                    fieldDevelopment.Units : 0;
                        fieldDevelopment.TypedDevelopmentNeed =
                            plantFeedstockShortfall;
                        fieldDevelopment.DevelopmentPlant = true;
                    }
                }
            }

            // Food the committed Protected clothing may draw before meals.
            double protectedPlantRoom = Math.Min(d.TerrestrialAfterHerds + Math.Max(0, c.PlantFood), Math.Max(0, c.Food + d.Supply));
            double protectedAnimalRoom = d.HusbandryEnabled
                ? Math.Min(Math.Max(0, c.AnimalFood) + d.ManagedFood.AnimalFood + portfolio.SlaughterFood,
                    Math.Max(0, c.Food + d.Supply + portfolio.SlaughterFood)) : 0;
            void ProtectedFeedstock(Func<Request, double> grant, out double plant, out double animal)
            {
                plant = animal = 0;
                if (!protectedSplit) return;
                foreach (var q in passAlloc.Requests)
                    if (q.Class == ServiceClass.Protected && q.Service == "clothing" && q.Bundle != null)
                    { double g = grant(q); plant += q.Bundle.Plant * g; animal += q.Bundle.Animal * g; }
            }

            // Totals for a set of grants: role worker-years (extraction and gathering included), and the binding check.
            string Binding(Func<Request, double> grant)
            {
                var total = new Bundle();
                foreach (var q in passAlloc.Requests) if (q.Bundle != null) total.Add(q.Bundle, grant(q));
                // Herd-development requests carry average role years for
                // diagnostics, but integer heads have a nonlinear exact staffing
                // boundary. Replace their approximation with the authoritative
                // tooling requirement before every feasibility test.
                double approximateDevelopmentHerderYears = passAlloc.Requests
                    .Where(q => q.HerdDevelopment && q.Bundle != null &&
                        q.Bundle.RoleYears.TryGetValue(WorkforceRoles.Herder,
                            out _))
                    .Sum(q => q.Bundle.RoleYears[WorkforceRoles.Herder] * grant(q));
                if (approximateDevelopmentHerderYears > 0 &&
                    total.RoleYears.TryGetValue(WorkforceRoles.Herder,
                        out double totalHerderYears))
                    total.RoleYears[WorkforceRoles.Herder] = Math.Max(0,
                        totalHerderYears - approximateDevelopmentHerderYears);
                if (herdDevelopment.Count > 0)
                {
                    double authorized = Math.Min(portfolio.HGrowthCeiling,
                        herdTarget + herdDevelopment.Sum(grant));
                    int exactAdded = Math.Max(0,
                        HerdingTooling.RequiredHerdersFor(w, c, years,
                            authorized) - herders);
                    if (exactAdded > 0)
                        total.RoleYears[WorkforceRoles.Herder] =
                            (total.RoleYears.TryGetValue(
                                WorkforceRoles.Herder, out double existing)
                                ? existing : 0) + exactAdded * years;
                }
                // Tool service beyond start coverage is made, at its own labour and stone/wood.
                double shortfall = Math.Max(0, total.ToolOutputs - coverage);
                if (shortfall > Epsilon) { if (toolmaking == null) return "equipment"; total.Add(toolmaking, shortfall / outputsPerTool); }
                // Construction material for Housing Material: Wood first, then Clay.
                double wood = total.Wood, clay = total.Clay;
                double woodRoom = Inventory(MaterialId.Wood) + Accessible(MaterialId.Wood);
                double constructionWood = Math.Min(total.Construction, Math.Max(0, woodRoom - wood));
                wood += constructionWood; clay += total.Construction - constructionWood;
                if (chalcolithic)
                {
                    double smeltOut = total.Outputs.TryGetValue(CraftGood.CopperSmelting, out double so) ? so : 0;
                    if (smeltOut > smelterService + Epsilon) return "smelter capacity";
                    double tributeSmelt = tributeSmeltReq != null ? grant(tributeSmeltReq) : 0;
                    if (total.CopperIngots > openingFreeIngots + Math.Max(0, smeltOut - tributeSmelt) + Epsilon) return "copper ingots";
                }
                var raw = new Dictionary<MaterialId, double> { [MaterialId.Stone] = total.Stone, [MaterialId.Clay] = clay, [MaterialId.Wood] = wood };
                if (chalcolithic) raw[MaterialId.Copper] = total.CopperOre;
                double persons = 0, gathererYears = 0;
                if (!chalcolithic)
                {
                    foreach (var m in MaterialEconomy.Materials)
                    {
                        double extract = Math.Max(0, raw[m] - Inventory(m));
                        if (extract > Accessible(m) + Epsilon) return "material " + m;
                        double y = ExtractionYears(m, extract);
                        if (double.IsInfinity(y)) return "material " + m;
                        if (ExtractionRole(m) == WorkforceRoles.Gatherer) gathererYears += y; else persons += Math.Ceiling(y / years - Epsilon);
                    }
                }
                else
                {
                    double exportCopper = exportOreReq != null ? grant(exportOreReq) : 0;
                    Dictionary<string, double> extractByRole = null;
                    foreach (var m in MaterialEconomy.ActiveMaterials(cfg))
                    {
                        double extract = m == MaterialId.Copper
                            ? Math.Max(0, Math.Max(0, raw[m] - exportCopper) - Inventory(m)) + exportCopper
                            : Math.Max(0, raw[m] - Inventory(m));
                        if (extract > Accessible(m) + Epsilon) return "material " + m;
                        double y = ExtractionYears(m, extract);
                        if (double.IsInfinity(y)) return "material " + m;
                        if (!(y > 0)) continue;
                        string exRole = ExtractionRole(m);
                        if (exRole == WorkforceRoles.Gatherer) gathererYears += y;
                        else
                        {
                            extractByRole ??= new Dictionary<string, double>(3);
                            extractByRole[exRole] = (extractByRole.TryGetValue(exRole, out double prevY) ? prevY : 0) + y;
                        }
                    }
                    if (extractByRole != null)
                        foreach (var pair in extractByRole)
                            persons += Math.Ceiling(pair.Value / years - Epsilon);
                }
                foreach (var role in total.RoleYears)
                {
                    double ry = role.Value;
                    if (corveeCreditYears > Epsilon && role.Key == corveeCreditRole)
                        ry = Math.Max(0, ry - corveeCreditYears);
                    persons += Math.Ceiling(ry / years - Epsilon);
                }
                if (total.CorveeYears > Epsilon)
                    persons += Math.Ceiling(total.CorveeYears / years - Epsilon);
                if (warfareEnabled)
                {
                    int retinueStaff = total.RoleYears.TryGetValue(WorkforceRoles.Retinue, out double retY) && retY > Epsilon
                        ? (int)Math.Ceiling(retY / years - Epsilon) : 0;
                    if (retinueStaff > maxRetinue) return "retinue cap";
                    if (c.Captives > 0)
                    {
                        int stewardStaff = total.RoleYears.TryGetValue(WorkforceRoles.Steward, out double stewY) && stewY > Epsilon
                            ? (int)Math.Ceiling(stewY / years - Epsilon) : 0;
                        if (retinueStaff + stewardStaff > freeResidents) return "retinue cap";
                    }
                }
                bool anyAusterityDefGranted = false;
                if (martialAusterity && austerityDefenseRequests != null && austerityDefenseRequests.Count > 0)
                {
                    var defBundle = new Bundle();
                    foreach (var q in passAlloc.Requests)
                        if (q.Bundle != null && austerityDefenseRequests.Contains(q))
                        {
                            double g = grant(q);
                            if (g > Epsilon) { anyAusterityDefGranted = true; defBundle.Add(q.Bundle, g); }
                        }
                    if (anyAusterityDefGranted)
                    {
                        double defPersons = 0, defGatherYears = 0;
                        foreach (var role in defBundle.RoleYears)
                            defPersons += Math.Ceiling(role.Value / years - Epsilon);
                        double defWood = defBundle.Wood, defClay = defBundle.Clay;
                        double defConstWood = Math.Min(defBundle.Construction, Math.Max(0, woodRoom - defWood));
                        defWood += defConstWood; defClay += defBundle.Construction - defConstWood;
                        var defRaw = new Dictionary<MaterialId, double> { [MaterialId.Stone] = defBundle.Stone, [MaterialId.Clay] = defClay, [MaterialId.Wood] = defWood };
                        if (chalcolithic) defRaw[MaterialId.Copper] = defBundle.CopperOre;
                        foreach (var pair in defRaw)
                        {
                            double ex = Math.Max(0, pair.Value - Inventory(pair.Key));
                            if (!(ex > Epsilon)) continue;
                            double ey = ExtractionYears(pair.Key, ex);
                            if (double.IsInfinity(ey)) return "material " + pair.Key;
                            if (ExtractionRole(pair.Key) == WorkforceRoles.Gatherer) defGatherYears += ey;
                            else defPersons += Math.Ceiling(ey / years - Epsilon);
                        }
                        defPersons += defGatherYears / years;
                        double capLimit = Math.Min(austerityDefenseCap, Math.Max(0, baseBudget - expCrew));
                        if (defPersons > capLimit + Epsilon) return "austerity defense cap";
                    }
                }
                // All food uses one finite post-meal ledger. Typed recipe input,
                // granted reserve refill and granted growth food cannot each
                // spend the same accessible stock.
                // The committed Protected clothing is paid before meals (the
                // resolver honours ProtectedClothingUnits), bounded by the food
                // that can exist this turn; it reserves no gatherer time because
                // the kernel already debited it from the meal budget.
                ProtectedFeedstock(grant, out double protectedPlant, out double protectedAnimal);
                // Only this cohort's current clothing input may displace the
                // reserve refill. Recovery clothing and tent feedstock remain
                // ordinary manufacturing: using max(normal, clothing) for the
                // aggregate bundle would let an unrelated input borrow the
                // clothing exception and promise work the resolver cannot fund.
                double currentPlant = 0, currentAnimal = 0;
                foreach (var q in passAlloc.Requests)
                    if ((q.Service == "clothing" || (politiesEnabled && (q.Service == "tribute Cloth" || q.Service == "tribute AnimalFabric"))) && q.Bundle != null)
                    { double g = grant(q); currentPlant += q.Bundle.Plant * g; currentAnimal += q.Bundle.Animal * g; }
                // The animal textile need extends the same exception to tents, up to the residents' need.
                if (tentAnimalNeed > 0)
                {
                    double tentAnimal = 0;
                    foreach (var q in passAlloc.Requests)
                        if (q.Good == CraftGood.LightHousing && q.Bundle != null) tentAnimal += q.Bundle.Animal * grant(q);
                    currentAnimal += Math.Min(tentAnimal, tentAnimalNeed);
                }
                double plantClothingEnvelope = protectedSplit ? Math.Max(d.PlantEnvelopeClothing, protectedPlantRoom) : d.PlantEnvelopeClothing;
                double animalClothingEnvelope = (protectedSplit ? Math.Max(d.AnimalEnvelopeClothing, protectedAnimalRoom) : d.AnimalEnvelopeClothing)
                    + portfolio.SlaughterFood;
                double plantLimit = Math.Min(plantClothingEnvelope, d.PlantEnvelope + currentPlant);
                double animalLimit = Math.Min(animalClothingEnvelope, d.AnimalEnvelope + portfolio.SlaughterFood + currentAnimal);
                if (total.Plant > plantLimit + Epsilon) return "plant feedstock";
                if (total.Animal > animalLimit + Epsilon) return "animal feedstock";
                double effectiveCampFood = expProvisionFood > 0 ? Math.Max(0, c.Food - expProvisionFood) : c.Food;
                double foodRoom = Math.Max(0, effectiveCampFood + d.Supply +
                    portfolio.SlaughterFood - d.Meals);
                if (protectedSplit)
                    foodRoom = Math.Min(Math.Max(0, effectiveCampFood + d.Supply + portfolio.SlaughterFood),
                        foodRoom + protectedPlant + protectedAnimal);
                if (total.Plant + total.Animal + total.FoodService >
                    foodRoom + Epsilon) return "food room";
                if (total.Fabric > Math.Max(0, c.Inventory.AnimalFabric) + Epsilon) return "fabric";
                if (total.Material > Math.Max(0, c.Inventory.HousingMaterial) + Epsilon) return "housing material";
                double plantFromLand = Math.Max(0, total.Plant - protectedPlant -
                    availablePlantInventory);
                // Retained operating farmers and explicit Gatherers draw from
                // one land-food work budget.  The farmer capacity left after
                // Survival is available to the resolver's feedstock-first
                // claim order and must not be charged again as gathering.
                double plantAfterFarmers = Math.Max(0,
                    plantFromLand - farmerSpareCapacity);
                double feedstockGatherers = gatherRate > 0
                    ? plantAfterFarmers / gatherRate : 0;
                persons += gathererYears / years + feedstockGatherers;
                if (anyAusterityDefGranted && persons > Math.Max(0, baseBudget - expCrew) + Epsilon) return "labor";
                return persons > phaseBudget + Epsilon ? "labor" : null;
            }

            // ---- Kernel-scored Elder split (Docs/ClothingCoverageAndSurplusBirths.md) ----
            // Score a grid of (clothing, shelter) levels with the demographic kernel over the turn and commit the best as
            // the Protected class. Mixed farming/herding camps also score the other clothing and shelter route.
            if (KernelSplitOn(cfg) && PhysicalDemography.Enabled(cfg))
            {
                long started = System.Diagnostics.Stopwatch.GetTimestamp();
                int calls = 0;
                int objective = SplitObjective(cfg); double tolerance = SplitTolerance(cfg);
                CraftGood durable = ShelterRoute(deficitPreferred, totalGapPeople);
                double clothingStock = Math.Max(0, c.Inventory.Cloth - c.TradeExport(CraftGood.Cloth))
                    + Math.Max(0, c.Inventory.AnimalFabric - c.TradeExport(CraftGood.AnimalFabric));
                double crowdingMitigation = PhysicalDemography.CrowdingMitigation(w, c);
                double diseaseMitigation = PhysicalDemography.DiseaseMitigation(w, c);
                double fertilityFactor = PhysicalDemography.FertilityFactor(w, c);
                double additionalMortality = PhysicalDemography.AdditionalMortality(w, c);
                bool civicEnabled = CivicGovernance.Enabled(cfg);
                double civicCohesionMult = civicEnabled ? CivicGovernance.CohesionMultiplier(w, c) : 1;
                if (warfareEnabled) civicCohesionMult *= WarfareEconomy.CohesionMultiplier(w, c);
                double civicQoLMult = civicEnabled ? CivicGovernance.QoLEqualityMultiplier(w, c) : 1;
                double effective = Math.Max(0, c.Population + c.GrowthRemainder - c.DeathRemainder + (d.Consumers - c.Population));
                double maximumYears = PhysicalDemography.BirthOnlyPersonYears(effective, cfg.BaseBirthRate * fertilityFactor, years);
                RouteCost ClothingCost(CraftGood good)
                {
                    if (!byGood.ContainsKey(good) || !Usable(byGood[good]) || !(NeolithicProduction.Priority(candidate, good) > 0)) return null;
                    var b = Craft(good);
                    return b == null ? null : new RouteCost { Good = good, Persons = b.RoleYears.Values.Sum() / years, Food = b.Plant + b.Animal, Plant = b.Plant, Animal = b.Animal,
                        Stone = b.Stone, WoodOrClay = b.Wood + b.Clay + b.Construction };
                }
                RouteCost ShelterCost(CraftGood good)
                {
                    if (!byGood.ContainsKey(good) || !Usable(byGood[good]) || !(NeolithicProduction.Priority(candidate, good) > 0)) return null;
                    if (good == CraftGood.LightHousing && !tentsPossible) return null;
                    var r = byGood[good]; var b = Craft(good);
                    if (b == null) return null;
                    double persons = b.RoleYears.Values.Sum() / years, food = b.Plant + b.Animal, plant = b.Plant, animal = b.Animal;
                    double wood = b.Wood + b.Construction, clay = b.Clay, stone = b.Stone;
                    foreach (var (input, perUnit) in new[] { (CraftGood.HousingMaterial, r.HousingMaterial), (CraftGood.AnimalFabric, r.AnimalFabric) })
                    {
                        if (!(perUnit > 0)) continue;
                        var m = Usable(byGood[input]) ? Craft(input) : null;
                        if (m == null) return null;
                        persons += perUnit * m.RoleYears.Values.Sum() / years; food += perUnit * (m.Plant + m.Animal);
                        plant += perUnit * m.Plant; animal += perUnit * m.Animal;
                        wood += perUnit * (m.Wood + m.Construction); clay += perUnit * m.Clay; stone += perUnit * m.Stone;
                    }
                    double extraction = ExtractionYears(MaterialId.Wood, wood) + ExtractionYears(MaterialId.Clay, clay) + ExtractionYears(MaterialId.Stone, stone);
                    if (double.IsInfinity(extraction)) return null;
                    persons += extraction / years;
                    double per = PerUnit(good);
                    return new RouteCost { Good = good, Persons = persons / per, Food = food / per, Plant = plant / per, Animal = animal / per,
                        Stone = stone / per, WoodOrClay = (wood + clay) / per };
                }
                // Clothing is sized against the birth-only person-year envelope (not the opening count), capped at useful demand.
                double ClothingMax(RouteCost cost, double useful) => cost == null ? 0 : Math.Min(useful,
                    Math.Max(0, PhysicalDemography.ClothingPerPersonYear(cfg) * maximumYears - clothingStock));
                var clothCost = ClothingCost(clothingRoute);
                var shelterCost = ShelterCost(durable);
                double clothingMax = ClothingMax(clothCost, clothingUseful);
                double shelterMax = shelterCost == null ? 0 : totalGapPeople;
                var capacityNow = NeolithicProduction.HousingCapacity(w, candidate, endDays);
                double capacityEnd = capacityNow.Total;
                int workers = Math.Max(0, residents - herders - farmers - fishers - expCrew);
                double terrestrialRoom = Math.Max(0, d.ForageAfterHerds - Math.Min(fishingFood, selectedPassive));
                bool mixed = MixedRoutesOn(cfg) && d.CultivationEnabled && d.HusbandryEnabled;
                double stoneRoom = Inventory(MaterialId.Stone) + Accessible(MaterialId.Stone);
                double woodClayRoom = Inventory(MaterialId.Wood) + Accessible(MaterialId.Wood) + Inventory(MaterialId.Clay) + Accessible(MaterialId.Clay);
                double Use(double qc, RouteCost cloth, double qh, RouteCost shelter, Func<RouteCost, double> per)
                    => (qc > 0 ? qc * per(cloth) : 0) + (qh > 0 ? qh * per(shelter) : 0);
                KernelCandidate Candidate(int ci, int hi, double qc, double qh, RouteCost cloth, RouteCost shelter)
                {
                    double persons = (qc > 0 ? qc * cloth.Persons : 0) + (qh > 0 ? qh * shelter.Persons : 0);
                    if (persons > workers + Epsilon) return null;
                    if (mixed && (Use(qc, cloth, qh, shelter, r => r.Plant) > protectedPlantRoom + Epsilon || Use(qc, cloth, qh, shelter, r => r.Animal) > protectedAnimalRoom + Epsilon
                        || Use(qc, cloth, qh, shelter, r => r.Stone) > stoneRoom + Epsilon || Use(qc, cloth, qh, shelter, r => r.WoodOrClay) > woodClayRoom + Epsilon)) return null;
                    double gatherers = Math.Max(0, workers - persons);
                    double income = animalReceipts + fishingFood + Math.Min(terrestrialRoom, harvest + farmerSpareCapacity + gatherers * gatherRate);
                    // Only clothing feedstock is paid before meals (ProtectedClothingUnits); shelter feedstock is ordinary
                    // manufacturing that may reduce newborn food but never current meals.
                    double protectedFood = qc * (cloth?.Food ?? 0), shelterFood = qh * (shelter?.Food ?? 0);
                    double effectiveKernelCampFood = expProvisionFood > 0 ? Math.Max(0, c.Food - expProvisionFood) : c.Food;
                    double totalFood = Math.Max(0, effectiveKernelCampFood) + income, afterClothing = Math.Max(0, totalFood - protectedFood);
                    return new KernelCandidate
                    {
                        ClothingLevel = ci, ShelterLevel = hi, ClothingUnits = qc, ShelterPeople = qh, Persons = persons, ProtectedFood = protectedFood,
                        ClothingRoute = cloth?.Good ?? clothingRoute, ShelterRoute = shelter?.Good ?? durable,
                        Food = Math.Min(TurnResolver.PhysicalDemographicFoodBudget(totalFood, d.Meals, growthFood, protectedFood), Math.Max(Math.Min(Math.Max(0, d.Meals), afterClothing), afterClothing - shelterFood))
                    };
                }
                DemographicResult Kernel(bool exact, double population, double food, double clothing, double capacity, double deficit)
                {
                    calls++;
                    var result = exact
                        ? PhysicalDemography.AdvanceBudget(cfg, population, years, food, clothing, capacity, deficit, true, 0,
                            crowdingMitigation, diseaseMitigation, fertilityFactor, additionalMortality)
                        : PhysicalDemography.PlanningBudget(cfg, population, years, food, clothing, capacity, deficit, true, 0,
                            crowdingMitigation, diseaseMitigation, fertilityFactor, additionalMortality);
                    if (recordKernelCounters) System.Threading.Interlocked.Add(ref KernelServiceIterations, result.ServiceIterations);
                    else pKernelServiceIters += result.ServiceIterations;
                    return result;
                }
                double BaseQoL(DemographicResult result, CraftGood shelterRoute, double qh)
                {
                    double people = years > 0 ? result.PersonYears / years : effective;
                    double clothingTerm = 1 - c.RudimentaryExpectation * (1 - result.ClothingCoverage);
                    double housingTerm = 1 - c.RudimentaryExpectation * (1 - result.AverageHousingCoverage);
                    var shelter = new NeolithicProduction.ShelterCapacity(capacityNow.Fixed + (shelterRoute == CraftGood.Housing ? qh : 0), capacityNow.Light + (shelterRoute == CraftGood.Housing ? 0 : qh));
                    return result.Nutrition * c.WaterNeedsMetRatio * (n.RudimentaryWeightClothing * clothingTerm + n.RudimentaryWeightHousing * housingTerm)
                        * NeolithicProduction.SocialCohesion(n, NeolithicProduction.HousingShare(n, shelter, people), people, civicCohesionMult);
                }
                // Objectives: 0 person-years; 1 QoL-weighted person-years; 2 lexicographic (person-years within the
                // tolerance of the best, then QoL; the default); 3 terminal-population welfare; 4 deaths averted.
                double Value(double py, double qol, double end, double deaths)
                    => objective == 2 ? qol
                    : objective == 1 ? py * qol
                    : objective == 3 ? (py + years * end) * qol
                    : objective == 4 ? py - years * deaths
                    : py;
                var scoredInputs = new Dictionary<(double, double, double, bool), DemographicResult>();
                void Score(KernelCandidate k, bool exact)
                {
                    if (k.Result != null) return;
                    var key = (k.Food, k.ClothingUnits, k.ShelterPeople, exact);
                    if (!scoredInputs.TryGetValue(key, out k.Result))
                        scoredInputs[key] = k.Result = Kernel(exact, effective, k.Food, clothingStock + k.ClothingUnits, capacityEnd + k.ShelterPeople, c.FoodDeficitYears);
                    k.PersonYears = k.Result.PersonYears;
                    double baseQoL = BaseQoL(k.Result, k.ShelterRoute, k.ShelterPeople);
                    // Rank candidates strictly by unclamped baseQoL (retaining civicCohesionMult to prevent N=10,000
                    // tie-collapse while excluding welfare-only civicQoLMult so QoLEqualityLinear/Quadratic has zero
                    // effect on ElderAction selection or physical demography and cannot clamp upper-tail ties to 1.0).
                    k.QoL = civicEnabled ? Numbers.Clamp(baseQoL * civicQoLMult, 0, 1) : baseQoL;
                    k.Value = Value(k.PersonYears, baseQoL, k.Result.FinalPopulation, k.Result.Deaths);
                }
                // The winner in list order; ties keep the earlier (cheaper) option.
                KernelCandidate Best(List<KernelCandidate> pool)
                {
                    double maxPersonYears = pool.Count > 0 ? pool.Max(k => k.PersonYears) : 0;
                    double bestScore = double.NegativeInfinity; KernelCandidate best = null;
                    foreach (var k in pool)
                    {
                        double score = objective == 2
                            ? (k.PersonYears >= maxPersonYears * (1 - tolerance) - 1e-12 ? k.Value : double.MinValue)
                            : k.Value;
                        if (best == null || score > bestScore + Math.Abs(bestScore) * 1e-9 + 1e-12) { bestScore = score; best = k; }
                    }
                    return best;
                }
                (KernelCandidate split, List<KernelCandidate> pool) Decide(bool exact)
                {
                    // Stage 1: the (clothing, shelter) grid on the default routes, in grid order.
                    var pool = new List<KernelCandidate>();
                    for (int ci = 0; ci < KernelClothingGrid.Length; ci++)
                    {
                        if (KernelShelterOnlyDiagnostic && ci > 0) break;
                        double qc = clothingMax * KernelClothingGrid[ci];
                        if (ci > 0 && !(qc > Epsilon)) continue;
                        for (int hi = 0; hi < KernelShelterGrid.Length; hi++)
                        {
                            double qh = shelterMax * KernelShelterGrid[hi];
                            if (hi > 0 && !(qh > Epsilon)) continue;
                            var k = Candidate(ci, hi, qc, qh, clothCost, shelterCost);
                            if (k != null) { Score(k, exact); pool.Add(k); }
                        }
                    }
                    var best = Best(pool);
                    if (!mixed || best == null) return (best, pool);
                    // Stage 2: the other clothing route at the chosen shelter.
                    var otherCloth = KernelShelterOnlyDiagnostic ? null : ClothingCost(clothingRoute == CraftGood.Cloth ? CraftGood.AnimalFabric : CraftGood.Cloth);
                    if (otherCloth != null)
                    {
                        double otherMax = ClothingMax(otherCloth, Math.Max(0, NeolithicProduction.Demand(w, candidate, otherCloth.Good, years, residents, false, false, d.Sources)));
                        var shelterOf = best.ShelterPeople > 0 ? ShelterCost(best.ShelterRoute) : shelterCost;
                        for (int ci = 1; ci < KernelClothingGrid.Length && otherMax > Epsilon; ci++)
                        {
                            var k = Candidate(ci, best.ShelterLevel, otherMax * KernelClothingGrid[ci], best.ShelterPeople, otherCloth, shelterOf);
                            if (k != null) { Score(k, exact); pool.Add(k); }
                        }
                        best = Best(pool);
                    }
                    // Stage 3: the other shelter route at the chosen clothing.
                    // The alternative shelter route stays inside the settlement policy: a mobile camp without retained fixed
                    // or field capital does not acquire fixed Housing merely because a capability exposes the recipe.
                    var otherShelter = durable == CraftGood.LightHousing && mobilePolicy ? null
                        : ShelterCost(durable == CraftGood.Housing ? CraftGood.LightHousing : CraftGood.Housing);
                    if (otherShelter != null && totalGapPeople > Epsilon)
                    {
                        var clothOf = best.ClothingUnits > 0 ? ClothingCost(best.ClothingRoute) : clothCost;
                        for (int hi = 1; hi < KernelShelterGrid.Length; hi++)
                        {
                            var k = Candidate(best.ClothingLevel, hi, best.ClothingUnits, totalGapPeople * KernelShelterGrid[hi], clothOf, otherShelter);
                            if (k != null) { Score(k, exact); pool.Add(k); }
                        }
                        best = Best(pool);
                    }
                    return (best, pool);
                }
                bool exactScoring = KernelExactScoringDiagnostic || KernelExactScoringThreadDiagnostic;
                var decision = Decide(exactScoring);
                if (recordKernelCounters && KernelVerifyDiagnostic && !exactScoring && decision.split != null)
                {
                    var exactDecision = Decide(true);
                    lock (KernelVerifyLock)
                    {
                        KernelVerifyDecisions++;
                        var a = decision.split; var b = exactDecision.split;
                        if (b == null || a.ClothingRoute != b.ClothingRoute || a.ClothingLevel != b.ClothingLevel || a.ShelterRoute != b.ShelterRoute
                            || a.ShelterLevel != b.ShelterLevel) KernelVerifyMismatches++;
                        foreach (var fastK in decision.pool)
                        {
                            var exactK = exactDecision.pool.FirstOrDefault(k => k.ClothingRoute == fastK.ClothingRoute && k.ClothingLevel == fastK.ClothingLevel && k.ShelterRoute == fastK.ShelterRoute && k.ShelterLevel == fastK.ShelterLevel);
                            if (exactK == null) continue;
                            double err = Math.Abs(fastK.PersonYears - exactK.PersonYears) / Math.Max(1, exactK.PersonYears);
                            if (err > KernelVerifyMaxPersonYearsError)
                                KernelVerifyWorst = string.Join(",", new[] { effective, years, fastK.Food, clothingStock + fastK.ClothingUnits, capacityEnd + fastK.ShelterPeople, c.FoodDeficitYears, fastK.PersonYears, exactK.PersonYears }.Select(v => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture)));
                            KernelVerifyMaxPersonYearsError = Math.Max(KernelVerifyMaxPersonYearsError, err);
                            KernelVerifyMaxQoLError = Math.Max(KernelVerifyMaxQoLError, Math.Abs(fastK.QoL - exactK.QoL));
                        }
                    }
                }
                var chosenSplit = decision.split;
                double bestC = chosenSplit?.ClothingUnits ?? 0, bestH = chosenSplit?.ShelterPeople ?? 0;
                int bestCi = chosenSplit?.ClothingLevel ?? 0, bestHi = chosenSplit?.ShelterLevel ?? 0;
                CraftGood chosenClothing = chosenSplit?.ClothingRoute ?? clothingRoute, chosenShelter = chosenSplit?.ShelterRoute ?? durable;
                long elapsedKernelTicks = System.Diagnostics.Stopwatch.GetTimestamp() - started;
                if (recordKernelCounters)
                {
                    System.Threading.Interlocked.Add(ref KernelSplitCalls, calls);
                    System.Threading.Interlocked.Add(ref KernelSplitTicks, elapsedKernelTicks);
                    System.Threading.Interlocked.Increment(ref KernelSplitCamps);
                    System.Threading.Interlocked.Increment(ref KernelChosenClothing[bestCi]);
                    System.Threading.Interlocked.Increment(ref KernelChosenShelter[bestHi]);
                    if (mixed)
                    {
                        System.Threading.Interlocked.Increment(ref KernelMixedCamps);
                        if (chosenClothing != clothingRoute) System.Threading.Interlocked.Increment(ref KernelMixedOtherClothing);
                        if (chosenShelter != durable) System.Threading.Interlocked.Increment(ref KernelMixedOtherShelter);
                    }
                }
                else
                {
                    pKernelRan = true;
                    pKernelCalls = calls;
                    pKernelTicks = elapsedKernelTicks;
                    pKernelBestCi = bestCi;
                    pKernelBestHi = bestHi;
                    pKernelMixed = mixed;
                    pKernelOtherClothing = mixed && chosenClothing != clothingRoute;
                    pKernelOtherShelter = mixed && chosenShelter != durable;
                }
                // The committed action (the shape a Village Elder policy would emit).
                passAlloc.ElderAction = new ElderAction
                {
                    ClothingRoute = chosenClothing, ClothingLevel = bestCi, ClothingUnits = bestC,
                    ShelterRoute = chosenShelter, ShelterLevel = bestHi, ShelterPeople = bestH,
                    Posture = LabourPosture.HerdFirst, PersonYears = chosenSplit?.PersonYears ?? 0, QoL = chosenSplit?.QoL ?? 0
                };
                if (ResolutionMetrics.CaptureDemandAllocations)
                    passAlloc.KernelCandidates = decision.pool.Select(k => new ElderAction
                    {
                        ClothingRoute = k.ClothingRoute, ClothingLevel = k.ClothingLevel, ClothingUnits = k.ClothingUnits,
                        ShelterRoute = k.ShelterRoute, ShelterLevel = k.ShelterLevel, ShelterPeople = k.ShelterPeople,
                        PersonYears = k.PersonYears, QoL = k.QoL
                    }).ToList();

                // Enact: replace the clothing and shelter requests with the committed Protected split.
                var replaced = new HashSet<string> { "shelter replacement", "portable shelter replacement", "shelter deficit" };
                if (!KernelShelterOnlyDiagnostic) { replaced.Add("clothing"); replaced.Add("clothing reserve"); }
                foreach (var q in passAlloc.Requests.Where(q => replaced.Contains(q.Service)).ToList())
                {
                    phaseFreeFabric += q.ReservedFabric; phaseFreeMaterial += q.ReservedMaterial;
                    passAlloc.Requests.Remove(q);
                }
                protectedSplit = !KernelShelterOnlyDiagnostic; kernelEnacted = true;
                Request protectedClothing = null;
                if (!KernelShelterOnlyDiagnostic)
                {
                    double usefulOfChosen = chosenClothing == clothingRoute ? clothingUseful
                        : Math.Max(0, NeolithicProduction.Demand(w, candidate, chosenClothing, years, residents, false, false, d.Sources));
                    protectedClothing = Request("clothing", ServiceClass.Protected, chosenClothing, bestC);
                    Request("clothing reserve", ServiceClass.Recovery, chosenClothing, Math.Max(0, usefulOfChosen - bestC));
                }
                if (martialAusterity)
                {
                    // Under MartialAusterity, defense claims up to MartialAusterityMaxDefenseShare of post-survival labor
                    // strictly after Survival Food and minimum/Protected clothing, ahead of discretionary shelter and Development.
                    AddWarfareContinuity(asAusterityProtected: true);
                    AddWarfareDevelopment(asAusterityProtected: true);
                }
                if (bestH > Epsilon) Request("shelter protected", ServiceClass.Protected, chosenShelter, bestH / PerUnit(chosenShelter));
                // Protected shelter serves fixed replacement first, then portable replacement, then the deficit; the
                // remainders keep their ordinary classes and routes.
                double protectedLeft = bestH;
                double Serve(double people) { double s = Math.Min(people, protectedLeft); protectedLeft -= s; return people - s; }
                ShelterRequest("shelter replacement", ServiceClass.Continuity, CraftGood.Housing, Serve(fixedReplacementPeople));
                ShelterRequest("portable shelter replacement", ServiceClass.Continuity, CraftGood.LightHousing, Serve(lightReplacementPeople));
                // Civic Continuity claims stock HousingMaterial strictly after Protected shelter and Continuity
                // shelter replacement, and strictly before Recovery shelter deficit.
                AddCivicContinuity();
                if (warfareEnabled && !martialAusterity) AddWarfareContinuity(asAusterityProtected: false);
                if (politiesEnabled) AddPolityContinuity();
                shelterDeficitPeople = Serve(shelterDeficitPeople);
                ShelterRequest("shelter deficit", ServiceClass.Recovery, deficitPreferred, shelterDeficitPeople);
                // The committed persons may come out of the gatherer reservation; lower classes keep only the original slack.
                double committedPersons = chosenSplit?.Persons ?? 0;
                kernelBudgetBase = phaseBudget; kernelCommittedPersons = committedPersons; kernelWorkers = workers;
                phaseBudget = Math.Max(phaseBudget, Math.Min(workers, committedPersons));
                passAlloc.ResidentGoodsBudget = phaseBudget;
                protectedClothingUnits = protectedClothing != null ? 0 : -1;
            }
            if (!kernelEnacted && (civicActive || warfareEnabled || politiesEnabled))
            {
                if (martialAusterity)
                {
                    foreach (var q in passAlloc.Requests)
                        if (q.Service == "clothing" && q.Bundle != null)
                            q.Class = ServiceClass.Protected;
                    AddWarfareContinuity(asAusterityProtected: true);
                    AddWarfareDevelopment(asAusterityProtected: true);
                }
                if (civicActive || (warfareEnabled && !martialAusterity) || politiesEnabled)
                {
                    // Preserve strict Continuity -> Recovery freeMaterial priority when KernelSplit is disabled.
                    if (shelterDeficit != null)
                    {
                        phaseFreeFabric += shelterDeficit.ReservedFabric;
                        phaseFreeMaterial += shelterDeficit.ReservedMaterial;
                        passAlloc.Requests.Remove(shelterDeficit);
                    }
                    if (civicActive) AddCivicContinuity();
                    if (warfareEnabled && !martialAusterity) AddWarfareContinuity(asAusterityProtected: false);
                    if (politiesEnabled) AddPolityContinuity();
                    if (shelterDeficit != null)
                        ShelterRequest("shelter deficit", ServiceClass.Recovery, deficitPreferred, shelterDeficitPeople);
                }
            }
            if (civicActive)
            {
                // Civic Development claims stock HousingMaterial only after Protected, Continuity and Recovery.
                AddCivicDevelopment();
            }
            bool exportDirective = governanceEnabled
                && directiveSpec.Directive == SubordinateDirective.ExportCopperOrCraft
                && directiveSpec.ExportPriorityMultiplier > 1.0 + Epsilon;
            double exportPriorityMult = exportDirective ? directiveSpec.ExportPriorityMultiplier : 1.0;
            if (copperEnabled)
            {
                CopperToolEconomics(out double grossToolSaveYears, out double costPerIngot, out double netSavedPerIngot, out _);
                double foodPerWorkerYear = cfg.GatherPerPerson * perYear;
                double toolCostYears = costPerIngot * ch.IngotsPerCopperTool;
                double castScore = toolCostYears > Epsilon && !double.IsInfinity(toolCostYears) && grossToolSaveYears > toolCostYears
                    ? (grossToolSaveYears / toolCostYears) * foodPerWorkerYear
                    : 0;

                // Request 2 — Smelter Construction (Development, mirroring kilnBuild).
                double smelterDemand = CopperEconomy.SmelterBuildDemand(w, c, years, d.Sources, expCopper, expWood);
                if (smelterDemand > Epsilon
                    && byGood.TryGetValue(CraftGood.SmelterConstruction, out var smRec) && Usable(smRec) && NeolithicProduction.Priority(candidate, CraftGood.SmelterConstruction) > 0
                    && byGood.TryGetValue(CraftGood.CopperSmelting, out var csRec2) && Usable(csRec2)
                    && byGood.TryGetValue(CraftGood.CopperTools, out var ctRec2) && Usable(ctRec2))
                {
                    double woodRate = SpecialistProductivity.ExtractionRate(w, c, MaterialId.Wood, ExtractionRole(MaterialId.Wood)) * perYear;
                    double clayRate = SpecialistProductivity.ExtractionRate(w, c, MaterialId.Clay, ExtractionRole(MaterialId.Clay)) * perYear;
                    double constrRate = (Inventory(MaterialId.Wood) + Accessible(MaterialId.Wood)) > Epsilon ? woodRate : clayRate;
                    double buildCost = RecurringBundleRoleYears(CraftGood.SmelterConstruction)
                        + (constrRate > Epsilon && byGood.TryGetValue(CraftGood.HousingMaterial, out var hmRec)
                            ? ch.SmelterHousingMaterials * hmRec.ConstructionMaterial / constrRate
                            : 0);
                    double kSmelt = Math.Log(2) / ch.SmelterHalfLifeYears;
                    double saving = netSavedPerIngot * (1.0 - Math.Exp(-kSmelt * ch.SmelterPaybackYears)) / kSmelt;
                    if (saving > buildCost && (Inventory(MaterialId.Copper) + Accessible(MaterialId.Copper)) > Epsilon
                        && (Inventory(MaterialId.Wood) + Accessible(MaterialId.Wood)) > ch.WoodFuelPerIngot)
                    {
                        smelterBuild = Request("smelter capacity", ServiceClass.Development, CraftGood.SmelterConstruction, smelterDemand);
                        if (smelterBuild != null && smelterBuild.Bundle != null)
                            smelterBuild.PriorityScore = (saving / Math.Max(Epsilon, buildCost)) * exportPriorityMult;
                    }
                }

                // Request 3 — Smelt-and-Cast New Copper Tools (Development, complete bundle).
                double newToolsNeed = Math.Max(0, missingCopperTools - fromStockIngots);
                if (newToolsNeed > Epsilon && smelterService > Epsilon && castScore > Epsilon
                    && byGood.TryGetValue(CraftGood.CopperTools, out var ctRec3) && Usable(ctRec3) && NeolithicProduction.Priority(candidate, CraftGood.CopperTools) > 0
                    && byGood.TryGetValue(CraftGood.CopperSmelting, out var csRec3) && Usable(csRec3) && NeolithicProduction.Priority(candidate, CraftGood.CopperSmelting) > 0)
                {
                    double maxBySmelter = ch.IngotsPerCopperTool > Epsilon ? smelterService / ch.IngotsPerCopperTool : 0;
                    double req3Units = Math.Min(newToolsNeed, maxBySmelter);
                    if (req3Units > Epsilon)
                    {
                        var castB = Craft(CraftGood.CopperTools);
                        var smeltB = Craft(CraftGood.CopperSmelting);
                        if (castB != null && smeltB != null)
                        {
                            castB.Add(smeltB, ch.IngotsPerCopperTool);
                            passAlloc.Requests.Add(new Request
                            {
                                Service = "copper tools",
                                Class = ServiceClass.Development,
                                Good = CraftGood.CopperTools,
                                Units = req3Units,
                                Bundle = castB,
                                PriorityScore = castScore * exportPriorityMult
                            });
                        }
                    }
                }

                // Request 4 — Export Surplus Ingot Smelting (Development, strictly lower priority than Request 3).
                double exportSmeltScore = castScore > Epsilon ? castScore * 0.55 : 0.5 * foodPerWorkerYear;
                double netIngots = Math.Max(0, c.Inventory.CopperIngots) - c.TradeExport(CraftGood.CopperSmelting);
                double ownIngotTarget = Math.Max(targetCopperTools, CopperEconomy.TargetCopperTools(w, c, years, residents));
                double ownIngotNeed = Math.Max(missingCopperTools, ownIngotTarget) * ch.IngotsPerCopperTool * 1.5;
                double exportIngotCeiling = ownIngotNeed + ch.MaxExportIngotStock;
                if (smelterService > Epsilon && ch.ExportIngotCapPerTurn > Epsilon && (CopperEconomy.HasActiveContact(c) || exportDirective)
                    && netIngots < exportIngotCeiling - Epsilon
                    && (Inventory(MaterialId.Wood) + Accessible(MaterialId.Wood)) > ch.WoodFuelPerIngot
                    && (Inventory(MaterialId.Copper) + Accessible(MaterialId.Copper)) > Epsilon
                    && byGood.TryGetValue(CraftGood.CopperSmelting, out var csRec4) && Usable(csRec4) && NeolithicProduction.Priority(candidate, CraftGood.CopperSmelting) > 0)
                {
                    double exportIngotUnits = Math.Min(ch.ExportIngotCapPerTurn, Math.Min(exportIngotCeiling - netIngots, smelterService));
                    if (exportIngotUnits > Epsilon)
                    {
                        exportSmeltReq = Request("export copper ingots", ServiceClass.Development, CraftGood.CopperSmelting, exportIngotUnits);
                        if (exportSmeltReq != null && exportSmeltReq.Bundle != null)
                            exportSmeltReq.PriorityScore = exportSmeltScore * exportPriorityMult;
                    }
                }

                // Request 5 — Export Surplus Ore Mining (Development, for arid/smelter-less ore districts).
                if (Accessible(MaterialId.Copper) > Epsilon && (CopperEconomy.HasActiveContact(c) || exportDirective)
                    && c.Inventory.CopperOre < ch.MaxExportOreStock - Epsilon)
                {
                    double oreExtYears = ExtractionYears(MaterialId.Copper, 1.0);
                    double exportOreUnits = Math.Min(ch.MaxExportOreStock - c.Inventory.CopperOre, Accessible(MaterialId.Copper) * 0.05);
                    if (exportOreUnits > Epsilon && !double.IsInfinity(oreExtYears) && oreExtYears > 0)
                    {
                        exportOreReq = new Request
                        {
                            Service = "export copper ore",
                            Class = ServiceClass.Development,
                            Role = ExtractionRole(MaterialId.Copper),
                            Units = exportOreUnits,
                            Bundle = new Bundle { CopperOre = 1.0 },
                            PriorityScore = exportSmeltScore * 0.72 * exportPriorityMult
                        };
                        passAlloc.Requests.Add(exportOreReq);
                    }
                }
            }
            if (exportDirective && survivalFoodSafe
                && byGood.TryGetValue(CraftGood.Cloth, out var exportClothRec) && Usable(exportClothRec)
                && NeolithicProduction.Priority(candidate, CraftGood.Cloth) > 0)
            {
                double netCloth = Math.Max(0, c.Inventory.Cloth - c.TradeExport(CraftGood.Cloth) - c.TributeExport(CraftGood.Cloth));
                double clothTarget = Math.Max(4.0, residents * 0.15 * years / Math.Max(1.0, n.ReferenceTurnYears));
                double exportClothUnits = Math.Min(Math.Max(8.0, residents * 0.25), Math.Max(0, clothingUseful + clothTarget - netCloth));
                if (exportClothUnits > Epsilon)
                {
                    var exportClothReq = Request("export cloth", ServiceClass.Development, CraftGood.Cloth, exportClothUnits);
                    if (exportClothReq != null && exportClothReq.Bundle != null)
                        exportClothReq.PriorityScore = 0.60 * (cfg.GatherPerPerson * perYear) * exportPriorityMult;
                }
            }
            if (warfareEnabled && !martialAusterity)
                AddWarfareDevelopment(asAusterityProtected: false);
            double ExportSmeltWoodCap()
            {
                if (exportSmeltReq == null || !copperEnabled || !(ch.WoodFuelPerIngot > Epsilon)) return 0;
                var dom = new Bundle();
                foreach (var q in passAlloc.Requests)
                    if (q != exportSmeltReq && q.Bundle != null && q.Granted > Epsilon)
                        dom.Add(q.Bundle, q.Granted);
                double domToolShort = Math.Max(0, dom.ToolOutputs - coverage);
                if (domToolShort > Epsilon && toolmaking != null)
                    dom.Add(toolmaking, domToolShort / outputsPerTool);
                double woodRoom = Inventory(MaterialId.Wood) + Accessible(MaterialId.Wood);
                double constrWood = Math.Min(dom.Construction, Math.Max(0, woodRoom - dom.Wood));
                double domWood = dom.Wood + constrWood;
                double domWoodExtracted = Math.Max(0, domWood - Inventory(MaterialId.Wood));
                double spareAccessibleWood = Math.Max(0, Accessible(MaterialId.Wood) - domWoodExtracted);
                double spareInventoryWood = Math.Max(0, Inventory(MaterialId.Wood) - domWood);
                double allowedWood = spareInventoryWood + spareAccessibleWood * ch.WoodFuelSafetyReserveFraction;
                return Math.Min(exportSmeltReq.Units, Math.Max(0, allowedWood / ch.WoodFuelPerIngot));
            }
            double ExportWeaponWoodCap()
            {
                if (exportWepReq == null || !copperEnabled || !(ch.WoodFuelPerIngot > Epsilon) || !(ch.IngotsPerCopperWeapon > Epsilon)) return 0;
                var dom = new Bundle();
                foreach (var q in passAlloc.Requests)
                    if (q != exportWepReq && q.Bundle != null && q.Granted > Epsilon)
                        dom.Add(q.Bundle, q.Granted);
                double domToolShort = Math.Max(0, dom.ToolOutputs - coverage);
                if (domToolShort > Epsilon && toolmaking != null)
                    dom.Add(toolmaking, domToolShort / outputsPerTool);
                double woodRoom = Inventory(MaterialId.Wood) + Accessible(MaterialId.Wood);
                double constrWood = Math.Min(dom.Construction, Math.Max(0, woodRoom - dom.Wood));
                double domWood = dom.Wood + constrWood;
                double domWoodExtracted = Math.Max(0, domWood - Inventory(MaterialId.Wood));
                double spareAccessibleWood = Math.Max(0, Accessible(MaterialId.Wood) - domWoodExtracted);
                double spareInventoryWood = Math.Max(0, Inventory(MaterialId.Wood) - domWood);
                double allowedWood = spareInventoryWood + spareAccessibleWood * ch.WoodFuelSafetyReserveFraction;
                double woodPerWeapon = ch.WoodFuelPerIngot * ch.IngotsPerCopperWeapon;
                return Math.Min(exportWepReq.Units, Math.Max(0, allowedWood / woodPerWeapon));
            }

            // ---- Elder arbitration ----
            // Protected (when a kernel split is committed), Continuity and Recovery
            // retain capped equal fulfilment. Development is different: complete
            // marginal increments are admitted in physical retained-return order,
            // and both channels debit one shared food gap.
            // Animal textile need: herd growth that supplies the clothing and tent feedstock a camp can make only from
            // animals is granted after Continuity and before Recovery, so the reserve refill cannot starve it of the
            // herders it needs. Whole animals, the typed shortfall and the growth ceiling bound it; Binding decides.
            var textileHerdFloor = new Dictionary<Request, double>();
            void TextileHerdFloor()
            {
                if (!tentTextileNeed || herdDevelopment.Count == 0 || !(animalFeedstockShortfall > Epsilon)) return;
                double need = animalFeedstockShortfall;
                foreach (var request in herdDevelopment)
                {
                    if (!(need > Epsilon) || !(request.DevelopmentFoodPerUnit > Epsilon)) break;
                    int wanted = (int)Math.Min(Math.Floor(request.Units + Epsilon), Math.Ceiling(need / request.DevelopmentFoodPerUnit - Epsilon));
                    int low = 0, high = wanted + 1;
                    while (low + 1 < high)
                    {
                        int middle = low + (high - low) / 2;
                        if (Binding(q => q == request ? middle : q.Granted) == null) low = middle; else high = middle;
                    }
                    if (low <= 0) break;
                    request.Granted = low; textileHerdFloor[request] = low;
                    need -= low * request.DevelopmentFoodPerUnit;
                    if (low < wanted) break;
                }
            }
            foreach (ServiceClass cls in (kernelEnacted || martialAusterity)
                ? new[] { ServiceClass.Protected, ServiceClass.Continuity, ServiceClass.Recovery }
                : new[] { ServiceClass.Continuity, ServiceClass.Recovery })
            {
                if (cls == ServiceClass.Recovery) TextileHerdFloor();
                // Protected requests are arbitrated one at a time in request order (clothing before shelter), so an
                // infeasible shelter route cannot freeze the clothing the kernel committed.
                var classRequests = passAlloc.Requests.Where(q => q.Class == cls && q.Bundle != null).ToList();
                foreach (var group in cls == ServiceClass.Protected ? classRequests.Select(q => new List<Request> { q }).ToList() : new List<List<Request>> { classRequests })
                {
                var active = group;
                for (int pass = 0; pass < 8 && active.Count > 0; pass++)
                {
                    double Grant(Request q, double f) => active.Contains(q) ? q.Units * f : q.Granted;
                    if (Binding(q => Grant(q, 1)) == null) { foreach (var q in active) q.Granted = q.Units; break; }
                    double lo = 0, hi = 1;
                    for (int i = 0; i < 40; i++) { double mid = (lo + hi) / 2; if (Binding(q => Grant(q, mid)) == null) lo = mid; else hi = mid; }
                    string binding = Binding(q => Grant(q, hi)) ?? "labor";
                    foreach (var q in active) q.Granted = q.Units * lo;
                    // Labour binds every request alike; equipment and inputs bind only requests that use them.
                    if (binding == "labor") { foreach (var q in active) q.Unmet = "labor rationing"; break; }
                    if (binding == "equipment")
                    {
                        var equipUsers = active.Where(q => q.Bundle.ToolOutputs > 0).ToList();
                        if (equipUsers.Count == 0 || equipUsers.Count == active.Count) { foreach (var q in active) q.Unmet = "equipment shortage"; break; }
                        foreach (var q in equipUsers) { q.Unmet = "equipment shortage"; active.Remove(q); }
                        continue;
                    }
                    var users = active.Where(q => Uses(q.Bundle, binding)).ToList();
                    if (users.Count == 0 && toolmaking != null && Uses(toolmaking, binding))
                        users = active.Where(q => q.Bundle.ToolOutputs > 0).ToList();
                    if (users.Count == 0) users = active.ToList();
                    foreach (var q in users) { q.Unmet = binding.StartsWith("material") ? "material shortage" : binding; active.Remove(q); }
                }
                }
                if (cls == ServiceClass.Protected && kernelEnacted)
                {
                    // An ungranted protected split must not leave its labour as slack for Development.
                    double requested = 0, granted = 0;
                    foreach (var q in passAlloc.Requests.Where(q => q.Class == ServiceClass.Protected && q.Bundle != null && (austerityDefenseRequests == null || !austerityDefenseRequests.Contains(q))))
                    { double perUnit = q.Bundle.RoleYears.Values.Sum(); requested += q.Units * perUnit; granted += q.Granted * perUnit; }
                    double fraction = requested > Epsilon ? Numbers.Clamp(granted / requested, 0, 1) : 0;
                    phaseBudget = Math.Max(kernelBudgetBase, Math.Min(kernelWorkers, kernelCommittedPersons * fraction));
                    passAlloc.ResidentGoodsBudget = phaseBudget;
                }
            }

            string UnmetCause(string binding)
                => binding == "labor" ? "labor rationing"
                    : binding == "equipment" ? "equipment shortage"
                    : binding != null && binding.StartsWith("material")
                        ? "material shortage" : binding ?? "labor rationing";
            double MaximumDevelopmentGrant(Request request, double wanted,
                out string binding)
            {
                binding = null;
                wanted = Math.Max(0, Math.Min(request.Units, wanted));
                if (!(wanted > Epsilon)) return 0;
                string FullBinding() => Binding(q => q == request ? wanted : q.Granted);
                binding = FullBinding();
                if (binding == null) return wanted;
                if (request.WholeUnits)
                {
                    int low = 0, high = Math.Max(0,
                        (int)Math.Floor(wanted + Epsilon)) + 1;
                    while (low + 1 < high)
                    {
                        int middle = low + (high - low) / 2;
                        if (Binding(q => q == request ? middle : q.Granted) == null)
                            low = middle;
                        else high = middle;
                    }
                    return low;
                }
                double lo = 0, hi = wanted;
                for (int i = 0; i < 40; i++)
                {
                    double middle = (lo + hi) / 2;
                    if (Binding(q => q == request ? middle : q.Granted) == null)
                        lo = middle;
                    else hi = middle;
                }
                return lo;
            }

            double grantedReserveFood = reserveFoodRequests.Sum(q => q.Granted * q.Bundle.FoodService);
            double remainingCurrentDevelopmentFood = survivalFoodGap + growthFoodGap +
                Math.Max(0, reserveFoodGap - grantedReserveFood);
            // Strategic investment may answer a future production deficit, but
            // it cannot satisfy this turn's food buckets. A granted current
            // gathering route can serve both ledgers; a field or newborn-herd
            // return debits only the continuation ledger.
            double remainingStrategicDevelopmentFood =
                strategicDevelopmentFoodGap;
            passAlloc.DevelopmentFoodGap = remainingCurrentDevelopmentFood;
            double remainingPlantDevelopment = plantFeedstockShortfall;
            double remainingAnimalDevelopment = animalFeedstockShortfall;
            double remainingSubstitutionFood = substitutableHumanFood;
            var development = passAlloc.Requests
                .Where(q => q.Class == ServiceClass.Development && q.Bundle != null)
                .OrderByDescending(q => q.PriorityScore)
                .ThenBy(q => passAlloc.Requests.IndexOf(q)).ToList();
            bool tributeFocusThrottle = governanceEnabled
                && directiveSpec.Directive == SubordinateDirective.TributeFocus
                && directiveSpec.DevelopmentThrottleFactor < 1.0 - Epsilon;
            foreach (var request in development)
            {
                double typedNeed = request.DevelopmentPlant
                    ? remainingPlantDevelopment : request.DevelopmentAnimal
                        ? remainingAnimalDevelopment : 0;
                double substitutionNeed = Math.Min(remainingSubstitutionFood,
                    request.SubstitutionFood);
                bool currentFoodService = request.Bundle.FoodService > Epsilon;
                double usefulFood = (currentFoodService
                        ? remainingCurrentDevelopmentFood
                        : remainingStrategicDevelopmentFood) + typedNeed +
                    substitutionNeed;
                double wanted = request.Units;
                // A canal yields zero water until completed; request full remaining
                // construction whenever food demand justifies it (bounded below by
                // real Builder/material budgets) so fractional grants cannot stall.
                if (request.Good == CraftGood.CanalConstruction)
                {
                    double minimumUseful = Math.Max(Epsilon, Math.Min(gatherRate * 0.25, request.DevelopmentFood * 0.1));
                    wanted = usefulFood >= minimumUseful ? request.Units : 0;
                }
                else if (request.DevelopmentFoodPerUnit > Epsilon)
                {
                    double usefulUnits = usefulFood /
                        request.DevelopmentFoodPerUnit;
                    wanted = request.WholeUnits
                        ? Math.Ceiling(usefulUnits - Epsilon) : usefulUnits;
                    wanted = Math.Min(request.Units, Math.Max(0, wanted));
                }
                wanted = Math.Max(wanted, Math.Min(request.Units,
                    request.PolicyDevelopmentUnits));
                if (request == civicStewards)
                    wanted = ActiveCivicStewardDevelopmentTarget();
                if (request == exportSmeltReq)
                    wanted = ExportSmeltWoodCap();
                if (request == exportWepReq)
                    wanted = ExportWeaponWoodCap();
                bool isFoodDevelopment = currentFoodService
                    || request.DevelopmentFood > Epsilon
                    || request.HerdDevelopment
                    || request.Good == CraftGood.CanalConstruction
                    || request.Good == CraftGood.WeirConstruction
                    || request.Service == "field expansion";
                bool throttledByTributeFocus = tributeFocusThrottle && !isFoodDevelopment;
                if (throttledByTributeFocus)
                    wanted *= directiveSpec.DevelopmentThrottleFactor;
                request.Granted = MaximumDevelopmentGrant(request, wanted,
                    out string binding);
                if (request == retinueDevReq && request.Granted > Epsilon)
                    request.Granted = Math.Floor(request.Granted + Epsilon);
                if (textileHerdFloor.TryGetValue(request, out double textileFloor) && request.Granted < textileFloor)
                    request.Granted = textileFloor;
                double food = request.Granted *
                    request.DevelopmentFoodPerUnit;
                double typed = Math.Min(typedNeed, food);
                if (request.DevelopmentPlant)
                    remainingPlantDevelopment = Math.Max(0,
                        remainingPlantDevelopment - typed);
                if (request.DevelopmentAnimal)
                    remainingAnimalDevelopment = Math.Max(0,
                        remainingAnimalDevelopment - typed);
                food -= typed;
                double service;
                if (currentFoodService)
                {
                    double currentFood = request.Granted *
                        request.Bundle.FoodService;
                    service = Math.Min(remainingCurrentDevelopmentFood,
                        currentFood);
                    remainingCurrentDevelopmentFood = Math.Max(0,
                        remainingCurrentDevelopmentFood - service);
                    // Current gathering is also a demonstrated recurring route,
                    // so it removes the same amount of strategic need.  Future
                    // investments deliberately do not perform the inverse.
                    remainingStrategicDevelopmentFood = Math.Max(0,
                        remainingStrategicDevelopmentFood - service);
                    food = Math.Max(0, food - service);
                }
                else
                {
                    service = Math.Min(remainingStrategicDevelopmentFood, food);
                    remainingStrategicDevelopmentFood = Math.Max(0,
                        remainingStrategicDevelopmentFood - service);
                    food -= service;
                }
                double substitution = Math.Min(substitutionNeed, food);
                remainingSubstitutionFood = Math.Max(0,
                    remainingSubstitutionFood - substitution);
                if (request.Granted < request.Units - Epsilon)
                    request.Unmet = binding == null
                        ? (request == civicStewards ? "civic capital"
                            : request == exportSmeltReq ? "wood fuel safety reserve"
                            : throttledByTributeFocus ? "tribute focus" : "service filled") : UnmetCause(binding);
            }
            passAlloc.DevelopmentFoodGap = remainingCurrentDevelopmentFood;

            // Livestock heads are indivisible. A fractional class-4 grant that
            // cannot raise the integer target is not a meaningful expansion
            // authorization and must not summon an extra whole herder.
            void QuantizeHerdDevelopment()
            {
                if (herdDevelopment.Count == 0) return;
                int retainedTarget = (int)Math.Floor(Math.Max(0, herdTarget) + Epsilon);
                double granted = herdDevelopment.Sum(q => q.Granted);
                int authorizedTarget = (int)Math.Floor(Math.Min(
                    herdTarget + granted,
                    portfolio.HGrowthCeiling) + Epsilon);
                int remaining = Math.Max(0, authorizedTarget - retainedTarget);
                foreach (var request in herdDevelopment
                    .OrderByDescending(q => q.PriorityScore)
                    .ThenBy(q => passAlloc.Requests.IndexOf(q)))
                {
                    double kept = Math.Min(Math.Floor(request.Granted + Epsilon),
                        remaining);
                    request.Granted = kept;
                    remaining -= (int)kept;
                    if (!(kept > Epsilon) && request.Units > Epsilon)
                        request.Unmet = "integer target";
                }
            }
            QuantizeHerdDevelopment();

            // ---- Integer staffing, compiled per role after aggregation; at most one repair pass ----
            // Pass 2 only recompiles staffing, extraction and ceilings from grants trimmed in pass 1.
            for (int repair = 0; repair < 3; repair++)
            {
                QuantizeHerdDevelopment();
                if (civicStewards != null && civicStewards.Granted > Epsilon)
                {
                    double cap = ActiveCivicStewardDevelopmentTarget();
                    if (civicStewards.Granted > cap + Epsilon)
                    {
                        civicStewards.Granted = cap;
                        if (string.IsNullOrEmpty(civicStewards.Unmet)) civicStewards.Unmet = "civic capital";
                    }
                }
                var total = new Bundle();
                foreach (var q in passAlloc.Requests) if (q.Bundle != null) total.Add(q.Bundle, q.Granted);
                double approximateDevelopmentHerderYears = herdDevelopment
                    .Where(q => q.Bundle != null && q.Bundle.RoleYears
                        .ContainsKey(WorkforceRoles.Herder))
                    .Sum(q => q.Bundle.RoleYears[WorkforceRoles.Herder] *
                        q.Granted);
                if (approximateDevelopmentHerderYears > 0 &&
                    total.RoleYears.TryGetValue(WorkforceRoles.Herder,
                        out double totalHerderYears))
                    total.RoleYears[WorkforceRoles.Herder] = Math.Max(0,
                        totalHerderYears - approximateDevelopmentHerderYears);
                if (herdDevelopment.Count > 0)
                {
                    double authorized = Math.Min(portfolio.HGrowthCeiling,
                        herdTarget + herdDevelopment.Sum(q => q.Granted));
                    int exactAdded = Math.Max(0,
                        HerdingTooling.RequiredHerdersFor(w, c, years,
                            authorized) - herders);
                    if (exactAdded > 0)
                        total.RoleYears[WorkforceRoles.Herder] =
                            (total.RoleYears.TryGetValue(
                                WorkforceRoles.Herder, out double existing)
                                ? existing : 0) + exactAdded * years;
                }
                double shortfall = Math.Max(0, total.ToolOutputs - coverage);
                double toolsMade = shortfall > Epsilon && toolmaking != null ? shortfall / outputsPerTool : 0;
                if (toolsMade > 0) total.Add(toolmaking, toolsMade);
                double wood = total.Wood, clay = total.Clay;
                double constructionWood = Math.Min(total.Construction, Math.Max(0, Inventory(MaterialId.Wood) + Accessible(MaterialId.Wood) - wood));
                wood += constructionWood; clay += total.Construction - constructionWood;
                var raw = new Dictionary<MaterialId, double> { [MaterialId.Stone] = total.Stone, [MaterialId.Clay] = clay, [MaterialId.Wood] = wood };
                if (chalcolithic) raw[MaterialId.Copper] = total.CopperOre;
                var staff = new Dictionary<string, int>(); double materialGatherers = 0;
                foreach (var role in total.RoleYears.OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    double ry = role.Value;
                    if (corveeCreditYears > Epsilon && role.Key == corveeCreditRole)
                        ry = Math.Max(0, ry - corveeCreditYears);
                    int people = (int)Math.Ceiling(ry / years - Epsilon);
                    if (people > 0) staff[role.Key] = (staff.TryGetValue(role.Key, out int s) ? s : 0) + people;
                }
                double plannedCopperExtract = 0;
                if (!chalcolithic)
                {
                    foreach (var m in MaterialEconomy.Materials)
                    {
                        double y = ExtractionYears(m, Math.Max(0, raw[m] - Inventory(m)));
                        if (!(y > 0) || double.IsInfinity(y)) continue;
                        if (ExtractionRole(m) == WorkforceRoles.Gatherer) materialGatherers += y / years;
                        else { int people = (int)Math.Ceiling(y / years - Epsilon); if (people > 0) staff[ExtractionRole(m)] = (staff.TryGetValue(ExtractionRole(m), out int s) ? s : 0) + people; }
                    }
                }
                else
                {
                    double exportCopper = exportOreReq != null ? exportOreReq.Granted : 0;
                    Dictionary<string, double> extractByRole = null;
                    foreach (var m in MaterialEconomy.ActiveMaterials(cfg))
                    {
                        double extract = m == MaterialId.Copper
                            ? Math.Max(0, Math.Max(0, raw[m] - exportCopper) - Inventory(m)) + exportCopper
                            : Math.Max(0, raw[m] - Inventory(m));
                        if (m == MaterialId.Copper) plannedCopperExtract = extract;
                        double y = ExtractionYears(m, extract);
                        if (!(y > 0) || double.IsInfinity(y)) continue;
                        string exRole = ExtractionRole(m);
                        if (exRole == WorkforceRoles.Gatherer) materialGatherers += y / years;
                        else
                        {
                            extractByRole ??= new Dictionary<string, double>(3);
                            extractByRole[exRole] = (extractByRole.TryGetValue(exRole, out double prevY) ? prevY : 0) + y;
                        }
                    }
                    if (extractByRole != null)
                        foreach (var pair in extractByRole.OrderBy(p => p.Key, StringComparer.Ordinal))
                        {
                            int people = (int)Math.Ceiling(pair.Value / years - Epsilon);
                            if (people > 0) staff[pair.Key] = (staff.TryGetValue(pair.Key, out int s) ? s : 0) + people;
                        }
                }
                ProtectedFeedstock(q => q.Granted, out double protectedPlant, out _);
                double plantFromLand = Math.Max(0, total.Plant - protectedPlant -
                    availablePlantInventory);
                double feedstockGatherers = gatherRate > 0
                    ? plantFromLand / gatherRate : 0;
                int corveeStaff = total.CorveeYears > Epsilon ? (int)Math.Ceiling(total.CorveeYears / years - Epsilon) : 0;
                double needed = staff.Values.Sum() + corveeStaff + materialGatherers + feedstockGatherers;
                passAlloc.FinalCompiledPersons = needed;
                if (needed <= phaseBudget + Epsilon || repair >= 1)
                {
                    passAlloc.Staff.Clear(); passAlloc.Ceilings.Clear();
                    passAlloc.PlannedStoneExtraction = Math.Max(0, raw[MaterialId.Stone] - Inventory(MaterialId.Stone));
                    passAlloc.PlannedClayExtraction = Math.Max(0, raw[MaterialId.Clay] - Inventory(MaterialId.Clay));
                    passAlloc.PlannedWoodExtraction = Math.Max(0, raw[MaterialId.Wood] - Inventory(MaterialId.Wood));
                    passAlloc.PlannedCopperExtraction = plannedCopperExtract;
                    foreach (var p in staff) passAlloc.Staff[p.Key] = p.Value;
                    passAlloc.MaterialGatherers = materialGatherers; passAlloc.FeedstockGatherers = feedstockGatherers; passAlloc.ToolsMade = toolsMade;
                    foreach (var p in total.Outputs) passAlloc.Ceilings[p.Key] = p.Value;
                    // total.Add(toolmaking, toolsMade) already includes this output.
                    // Adding it again permits unfunded Tools to consume other jobs' inputs.
                    // A final over-budget (rounding after the repair) drops the lowest-class work in stable order.
                    if (repair == 1 && needed > phaseBudget + Epsilon)
                    {
                        Func<Request, double> extraTrim = (chalcolithic && exportOreReq != null) || corveeReq != null
                            ? (Func<Request, double>)(r =>
                                (chalcolithic && r == exportOreReq ? ExtractionYears(MaterialId.Copper, r.Granted) / years : 0)
                                + (r.Bundle != null && r.Bundle.CorveeYears > Epsilon ? Math.Ceiling(r.Granted * r.Bundle.CorveeYears / Math.Max(Epsilon, years) - Epsilon) : 0))
                            : null;
                        passAlloc.TrimPasses++; TrimToBudget(passAlloc, phaseBudget, needed, years, extraTrim, corveeCreditRole, corveeCreditYears);
                        continue; // recompile from the trimmed grants so no trimmed request keeps idle staff
                    }
                    break;
                }
                // Repair integer rounding from the lowest service class. Within
                // Development, remove the lowest-return increment first; never
                // fractionally erase a higher-return whole-animal grant while a
                // lower-return field increment remains.
                passAlloc.RepairPasses++;
                double excess = needed - phaseBudget;
                foreach (var cls in new[] { ServiceClass.Development, ServiceClass.Recovery, ServiceClass.Continuity })
                {
                    var group = passAlloc.Requests.Where(q => q.Class == cls &&
                        !q.Frozen && q.Bundle != null && q.Granted > Epsilon)
                        .OrderBy(q => cls == ServiceClass.Development
                            ? q.PriorityScore : 0)
                        .ThenByDescending(q => passAlloc.Requests.IndexOf(q)).ToList();
                    foreach (var q in group)
                    {
                        if (excess <= Epsilon) break;
                        if (q.WholeUnits && q.HerdDevelopment)
                        {
                            int before = Math.Max(0,
                                HerdingTooling.RequiredHerdersFor(w, c, years,
                                    herdTarget + herdDevelopment.Sum(r =>
                                        r.Granted)) - herders);
                            int wanted = Math.Max(0, before -
                                (int)Math.Ceiling(excess - Epsilon));
                            int otherAnimals = (int)Math.Floor(
                                herdDevelopment.Where(r => r != q).Sum(r =>
                                    r.Granted) + Epsilon);
                            int low = 0, high = (int)Math.Floor(q.Granted +
                                Epsilon) + 1;
                            while (low + 1 < high)
                            {
                                int middle = low + (high - low) / 2;
                                int workers = Math.Max(0,
                                    HerdingTooling.RequiredHerdersFor(w, c,
                                        years, herdTarget + otherAnimals +
                                        middle) - herders);
                                if (workers <= wanted) low = middle;
                                else high = middle;
                            }
                            if (low < q.Granted - Epsilon)
                                q.Unmet = "integer staffing";
                            q.Granted = low;
                            int after = Math.Max(0,
                                HerdingTooling.RequiredHerdersFor(w, c, years,
                                    herdTarget + otherAnimals + low) - herders);
                            excess -= Math.Max(0, before - after);
                            continue;
                        }
                        if (q.WholeUnits) continue;
                        double persons = q.Granted *
                            (q.Bundle.RoleYears.Values.Sum() + q.Bundle.CorveeYears) / years;
                        if (chalcolithic && q == exportOreReq)
                            persons += ExtractionYears(MaterialId.Copper, q.Granted) / years;
                        if (!(persons > Epsilon)) continue;
                        double remove = Math.Min(persons,
                            Math.Max(1, Math.Ceiling(excess - Epsilon)));
                        q.Granted *= Math.Max(0, 1 - remove / persons);
                        q.Unmet = "integer staffing";
                        excess -= remove;
                        if (excess <= 0) break;
                    }
                    if (excess <= 0) break;
                }
            }

            return new PhaseResult
            {
                Alloc = passAlloc,
                HerdTarget = herdTarget,
                HerdDevelopment = herdDevelopment,
                ReserveFoodRequests = reserveFoodRequests,
                KilnBuild = kilnBuild,
                WeirBuild = weirBuild,
                SmelterBuild = smelterBuild,
                ExportCopperOreTarget = exportOreReq?.Granted ?? 0,
                WeirInvestment = weirInvestment,
                CanalBuild = canalBuild,
                CanalUpkeep = canalUpkeep,
                IrrigationProject = irrigationProject,
                CivicBuild = civicBuild,
                CivicUpkeep = civicUpkeep,
                SanitBuild = sanitBuild,
                SanitUpkeep = sanitUpkeep,
                FortBuild = fortBuild,
                FortDirectiveCont = fortDirectiveCont,
                FortUpkeep = fortUpkeep,
                FortUpgradeToTier2 = fortUpgradeToTier2,
                CorveeWorkers = corveeReq != null && corveeReq.Granted > Epsilon ? (int)Math.Floor(corveeReq.Granted + Epsilon) : 0,
                ProtectedSplit = protectedSplit,
                ProtectedClothingUnits = protectedClothingUnits,
                KernelRan = pKernelRan,
                KernelMixed = pKernelMixed,
                KernelOtherClothing = pKernelOtherClothing,
                KernelOtherShelter = pKernelOtherShelter,
                KernelCalls = pKernelCalls,
                KernelBestCi = pKernelBestCi,
                KernelBestHi = pKernelBestHi,
                KernelTicks = pKernelTicks,
                KernelServiceIters = pKernelServiceIters
            };
            } // end ExecutePhase

            void CommitKernelCounters(PhaseResult chosen)
            {
                if (chosen == null || !chosen.KernelRan) return;
                if (chosen.KernelServiceIters > 0)
                    System.Threading.Interlocked.Add(ref KernelServiceIterations, chosen.KernelServiceIters);
                System.Threading.Interlocked.Add(ref KernelSplitCalls, chosen.KernelCalls);
                System.Threading.Interlocked.Add(ref KernelSplitTicks, chosen.KernelTicks);
                System.Threading.Interlocked.Increment(ref KernelSplitCamps);
                System.Threading.Interlocked.Increment(ref KernelChosenClothing[chosen.KernelBestCi]);
                System.Threading.Interlocked.Increment(ref KernelChosenShelter[chosen.KernelBestHi]);
                if (chosen.KernelMixed)
                {
                    System.Threading.Interlocked.Increment(ref KernelMixedCamps);
                    if (chosen.KernelOtherClothing) System.Threading.Interlocked.Increment(ref KernelMixedOtherClothing);
                    if (chosen.KernelOtherShelter) System.Threading.Interlocked.Increment(ref KernelMixedOtherShelter);
                }
            }

            // ---- Execute single-pass (disabled / Off / Target) or bounded 2-pass (Automatic) ----
            bool expEnabled = allowExpeditionPlan && ExpeditionEconomy.Enabled(w);
            var expPolicy = expEnabled ? (e.Expedition ?? ExpeditionEconomy.DefaultPolicy(w)) : null;
            PhaseResult chosenPhase;
            if (!expEnabled || expPolicy == null || expPolicy.Mode == ExpeditionMode.Off)
            {
                chosenPhase = ExecutePhase(alloc, null, recordKernelCounters: true);
            }
            else if (expPolicy.Mode == ExpeditionMode.Target)
            {
                var expCfg = cfg.Expeditions;
                int maxExpCrew = Math.Min(
                    (int)Math.Floor(baseBudget + Epsilon),
                    Math.Min(Math.Max(0, residents - cfg.MinimumCamp),
                        (int)Math.Floor(residents * Math.Min(expCfg.MaxExpeditionCrewFraction, expPolicy.MaxCrewPercent / 100.0) + 1e-9)));
                EstimateProtectedFood(out double estProtPlant, out double estProtAnimal, out double estProtClothing);
                var targetPlan = ExpeditionEconomy.PlanTarget(w, c, expPolicy, maxExpCrew, double.PositiveInfinity,
                    c.Food, expNonGathererFood, expAvailGatherable, expTotalGatherers, gatherRate,
                    d.Meals + estProtClothing, estProtPlant, estProtAnimal, years, index);
                chosenPhase = ExecutePhase(alloc, targetPlan, recordKernelCounters: true);
            }
            else
            {
                var res1 = ExecutePhase(alloc, null, recordKernelCounters: false);
                chosenPhase = res1;

                // F13 fast-path gates (zero BFS / zero Pass 2 when survival food unmet, no crew room, no PCR material bottleneck, or no known distant source).
                var expCfg = cfg.Expeditions;
                int maxAutoCrew = expPolicy.MaxCrewPercent > 0 && residents > cfg.MinimumCamp
                    ? Math.Min(
                        Math.Max(0, (int)Math.Floor(baseBudget + Epsilon) - 1),
                        Math.Min(Math.Max(0, residents - cfg.MinimumCamp),
                            (int)Math.Floor(residents * Math.Min(expCfg.MaxExpeditionCrewFraction, expPolicy.MaxCrewPercent / 100.0) + 1e-9)))
                    : 0;
                bool hasPcrMaterialBlock = false;
                if (string.IsNullOrEmpty(res1.Alloc.FoodUnmet) && survivalFoodGap <= Epsilon && maxAutoCrew >= 1)
                {
                    foreach (var q in res1.Alloc.Requests)
                    {
                        if (q.Bundle != null
                            && (q.Class == ServiceClass.Protected || q.Class == ServiceClass.Continuity || q.Class == ServiceClass.Recovery)
                            && q.Unmet == "material shortage"
                            && q.Granted + Epsilon < q.Units)
                        {
                            hasPcrMaterialBlock = true;
                            break;
                        }
                    }
                }

                bool hasCopperBlock = false;
                double copperShortfallAuto = 0;
                bool copperNeedsSmelterBootstrap = false;
                if (copperEnabled && string.IsNullOrEmpty(res1.Alloc.FoodUnmet) && survivalFoodGap <= Epsilon && maxAutoCrew >= 1)
                {
                    var chAuto = cfg.Chalcolithic;
                    double localCopper0 = Math.Max(0, MaterialEconomy.Inventory(c, MaterialId.Copper)) + Accessible(MaterialId.Copper);
                    double localWood0 = Math.Max(0, MaterialEconomy.Inventory(c, MaterialId.Wood)) + Accessible(MaterialId.Wood);
                    double openIngots0 = Math.Max(0, c.Inventory.CopperIngots - c.TradeExport(CraftGood.CopperSmelting));
                    double targetCuTools0 = CopperEconomy.TargetCopperTools(w, c, years, residents);
                    double netCuTools0 = Math.Max(0, c.Inventory.CopperTools) - c.TradeExport(CraftGood.CopperTools);
                    double missingCuTools0 = Math.Max(0, targetCuTools0 - netCuTools0);
                    double neededNewTools0 = Math.Max(0, missingCuTools0 - (chAuto.IngotsPerCopperTool > Epsilon ? openIngots0 / chAuto.IngotsPerCopperTool : 0));
                    double smelterServ0 = CopperEconomy.SmelterService(w, c, years);

                    double reqOreBlocked = 0, reqOreGranted = 0;
                    foreach (var q in res1.Alloc.Requests)
                    {
                        if (q.Bundle == null || !(q.Bundle.CopperOre > Epsilon)) continue;
                        if (q.Service == "export copper ore" || q.Service == "export copper ingots") continue;
                        reqOreGranted += q.Granted * q.Bundle.CopperOre;
                        if (q.Unmet == "material shortage" && q.Granted + Epsilon < q.Units)
                            reqOreBlocked += Math.Max(0, q.Units - q.Granted) * q.Bundle.CopperOre;
                    }
                    if (reqOreBlocked > Epsilon && localWood0 > chAuto.WoodFuelPerIngot)
                    {
                        double freeLocalCopper0 = Math.Max(0, localCopper0 - reqOreGranted);
                        copperShortfallAuto = Math.Max(0, reqOreBlocked - freeLocalCopper0);
                    }
                    else if (localCopper0 <= Epsilon && neededNewTools0 > Epsilon && localWood0 > chAuto.WoodFuelPerIngot)
                    {
                        if (smelterServ0 > Epsilon)
                        {
                            double smeltToolsCap = Math.Min(neededNewTools0, smelterServ0 / Math.Max(Epsilon, chAuto.IngotsPerCopperTool));
                            copperShortfallAuto = smeltToolsCap * chAuto.IngotsPerCopperTool * chAuto.OrePerIngot;
                        }
                        else if (c.IsVillage && byGood.TryGetValue(CraftGood.SmelterConstruction, out var smRecAuto) && Usable(smRecAuto)
                            && NeolithicProduction.Priority(candidate, CraftGood.SmelterConstruction) > 0)
                        {
                            double maxByWood = Math.Max(0, localWood0 - chAuto.WoodFuelPerIngot) / Math.Max(Epsilon, chAuto.WoodFuelPerIngot * chAuto.IngotsPerCopperTool);
                            double toolsPlan = Math.Min(neededNewTools0, Math.Max(1.0, maxByWood));
                            copperShortfallAuto = toolsPlan * chAuto.IngotsPerCopperTool * chAuto.OrePerIngot;
                            copperNeedsSmelterBootstrap = true;
                        }
                    }
                    hasCopperBlock = copperShortfallAuto > Epsilon;
                }

                if ((hasPcrMaterialBlock || hasCopperBlock) && ExpeditionEconomy.HasKnownDistantMaterial(w, c))
                {
                    // Exact blocked-bundle usefulShortfall subtracting local Inventory + Accessible (zero double-counting, strict d <= 1 dominance).
                    var pcrNeed = new Bundle();
                    double pass1KilnPots = 0;
                    foreach (var q in res1.Alloc.Requests)
                    {
                        if (q.Bundle == null || !(q.Units > Epsilon)) continue;
                        if (q.Class != ServiceClass.Protected && q.Class != ServiceClass.Continuity && q.Class != ServiceClass.Recovery) continue;
                        bool matBlocked = q.Unmet == "material shortage" && q.Granted + Epsilon < q.Units;
                        double targetUnits = matBlocked ? q.Units : q.Granted;
                        if (targetUnits > Epsilon)
                        {
                            pcrNeed.Add(q.Bundle, targetUnits);
                            if (q.Good == CraftGood.KilnPots) pass1KilnPots += targetUnits;
                        }
                    }
                    double pcrToolShortfall = Math.Max(0, pcrNeed.ToolOutputs - coverage);
                    if (pcrToolShortfall > Epsilon && toolmaking != null)
                        pcrNeed.Add(toolmaking, pcrToolShortfall / outputsPerTool);

                    double localStone = Math.Max(0, MaterialEconomy.Inventory(c, MaterialId.Stone)) + Accessible(MaterialId.Stone);
                    double localClay = Math.Max(0, MaterialEconomy.Inventory(c, MaterialId.Clay)) + Accessible(MaterialId.Clay);
                    double localWood = Math.Max(0, MaterialEconomy.Inventory(c, MaterialId.Wood)) + Accessible(MaterialId.Wood);

                    double IncrementalKilnWood(double includedKilnPots)
                    {
                        if (cfg.Kilns == null || !(cfg.Kilns.FuelPerPot > Epsilon) || !(KilnEconomy.Capacity(w, c, w.Days) > Epsilon))
                            return 0;
                        if (!byGood.TryGetValue(CraftGood.KilnPots, out var kpRec) || !Usable(kpRec)
                            || NeolithicProduction.Priority(candidate, CraftGood.KilnPots) <= 0)
                            return 0;
                        double potNeedAuto = Math.Max(0, NeolithicProduction.PotDemand(w, c, years, residents));
                        if (n.ClayPerPot > Epsilon) potNeedAuto = Math.Min(potNeedAuto, localClay / n.ClayPerPot);
                        if (!(potNeedAuto > Epsilon)) return 0;
                        double maxKilnPots = KilnEconomy.FiringDemand(w, c, years, potNeedAuto, d.Sources, planStaffing: true, extraWood: potNeedAuto * cfg.Kilns.FuelPerPot);
                        return maxKilnPots > includedKilnPots + Epsilon ? (maxKilnPots - includedKilnPots) * cfg.Kilns.FuelPerPot : 0;
                    }

                    double directStone = Math.Max(0, pcrNeed.Stone - localStone);
                    double directClay = Math.Max(0, pcrNeed.Clay - localClay);
                    double directWood = Math.Max(0, pcrNeed.Wood - localWood);
                    double spareLocalWood = Math.Max(0, localWood - pcrNeed.Wood);
                    double spareLocalClay = Math.Max(0, localClay - pcrNeed.Clay);
                    double constructionShortfall = Math.Max(0, pcrNeed.Construction - (spareLocalWood + spareLocalClay));

                    double shortStone = directStone;
                    double shortClay = directClay + constructionShortfall;
                    double shortWood = directWood + constructionShortfall;
                    if (shortWood > Epsilon) shortWood += IncrementalKilnWood(pass1KilnPots);
                    double shortCopper = hasCopperBlock ? copperShortfallAuto : 0;

                    var candidates = ExpeditionEconomy.ReachableAutomaticCandidates(w, c, shortStone, shortClay, shortWood, index, shortCopper);
                    if (candidates.Count > 0)
                    {
                        // Grounded ClaimValuation + ExpansionValuation numeraire (person-QoL-years, dt-invariant).
                        double vFood = Math.Max(0.05 / Math.Max(1e-6, cfg.Consumption * perYear), ExpansionValuation.FoodValue(cfg, c));
                        double wFull = vFood * cfg.GatherPerPerson * perYear;
                        double copperToolSavedValue = 0, copperValuePerOre = 0;
                        if (hasCopperBlock)
                        {
                            var chAuto = cfg.Chalcolithic;
                            CopperToolEconomics(out double grossCuSave, out _, out _, out double woodAndCraftPerTool);
                            double netCuToolSavedYears = !double.IsInfinity(woodAndCraftPerTool) ? Math.Max(0, grossCuSave - woodAndCraftPerTool) : 0;
                            double orePerTool = Math.Max(Epsilon, chAuto.OrePerIngot * chAuto.IngotsPerCopperTool);
                            copperToolSavedValue = netCuToolSavedYears * 0.80 * wFull;
                            copperValuePerOre = (netCuToolSavedYears * (copperNeedsSmelterBootstrap ? 0.50 : 0.80) * wFull) / orePerTool;
                        }
                        double idleLaborRate = 0.02 * wFull;
                        double devLaborRate = 0.05 * wFull;
                        double busyLaborRate = 0.50 * wFull;
                        ClaimValuation.CampTerms(w, c, out double eTerm, out double bTerm, out double sTerm);
                        bTerm = Math.Max(0.25, bTerm);
                        sTerm = Math.Max(0.25, sTerm);
                        double clothingV = n.RudimentaryWeightClothing * eTerm * bTerm * sTerm * (n.ReferenceTurnYears / n.FabricConsumptionPerPersonTurn);
                        double housingPerPersonV = n.RudimentaryWeightHousing * eTerm * bTerm * sTerm * ClaimValuation.HousingLife(n, CraftGood.Housing);
                        double potV = ClaimValuation.PotValue(n, vFood);
                        double lambda = n.ValueCurveSteepness;
                        double clothingNeedRef = Math.Max(1e-6, residents * n.FabricConsumptionPerPersonTurn * years / n.ReferenceTurnYears);
                        double shelterNeedRef = Math.Max(1e-6, residents);
                        double rawPotTarget = NeolithicProduction.TargetPots(w, candidate, years, residents);
                        double potTargetRef = Math.Max(1e-6, rawPotTarget);
                        double openClothStock = Math.Max(0, c.Inventory.Cloth - c.TradeExport(CraftGood.Cloth))
                            + Math.Max(0, c.Inventory.AnimalFabric - c.TradeExport(CraftGood.AnimalFabric));
                        double openShelterPeople = NeolithicProduction.HousingCapacity(w, candidate, endDays).Total;
                        double openRetainedPots = Math.Max(0, c.Inventory.Pots) * Math.Pow(1 - n.PotDecayPerReferenceTurn, years / n.ReferenceTurnYears);

                        double NeedCurveDelta(double V, double S, double D, double delta)
                        {
                            if (Math.Abs(delta) <= Epsilon || !(V > 0) || !(D > Epsilon)) return 0;
                            double x0 = Math.Max(0, S), x1 = Math.Max(0, S + delta);
                            if (!(lambda > Epsilon)) return V * (x1 - x0);
                            return V * (D / lambda) * (Math.Exp(-lambda * x0 / D) - Math.Exp(-lambda * x1 / D));
                        }

                        // Precompute Pass-1 granted PCR channel totals for marginal curve base points and Pass 2 comparison.
                        void SumPcrChannels(Allocation a, out double cloth, out double shelterPeople, out double pots,
                            out double farmTools, out double herdingTools, out double fishingTools, out double maintRoleYears)
                        {
                            cloth = shelterPeople = pots = farmTools = herdingTools = fishingTools = maintRoleYears = 0;
                            foreach (var q in a.Requests)
                            {
                                if (q.Bundle == null || !q.Good.HasValue || !(q.Granted > Epsilon)) continue;
                                if (q.Class != ServiceClass.Protected && q.Class != ServiceClass.Continuity && q.Class != ServiceClass.Recovery) continue;
                                var g = q.Good.Value;
                                if (g == CraftGood.Cloth || g == CraftGood.AnimalFabric) cloth += q.Granted;
                                else if (g == CraftGood.Housing || g == CraftGood.LightHousing) shelterPeople += q.Granted * PerUnit(g);
                                else if (g == CraftGood.Pots || g == CraftGood.KilnPots) pots += q.Granted;
                                else if (g == CraftGood.FarmTools) farmTools += q.Granted;
                                else if (g == CraftGood.HerdingTools) herdingTools += q.Granted;
                                else if (g == CraftGood.FishingTools) fishingTools += q.Granted;
                                else if (g == CraftGood.CanalMaintenance || g == CraftGood.CivicMaintenance || g == CraftGood.SanitationMaintenance || g == CraftGood.FortificationMaintenance)
                                    maintRoleYears += q.Granted * q.Bundle.RoleYears.Values.Sum();
                            }
                        }

                        SumPcrChannels(res1.Alloc, out double pcrCloth1, out double pcrShelter1, out double pcrPots1,
                            out double pcrFarm1, out double pcrHerd1, out double pcrFish1, out double pcrMaint1);
                        double grantedToolOutputs1 = 0;
                        double grantedStone1 = 0, grantedWood1 = 0, grantedClay1 = 0, grantedConst1 = 0;
                        foreach (var q in res1.Alloc.Requests)
                        {
                            if (q.Bundle == null || !(q.Granted > Epsilon)) continue;
                            if (q.Class != ServiceClass.Protected && q.Class != ServiceClass.Continuity && q.Class != ServiceClass.Recovery) continue;
                            grantedToolOutputs1 += q.Bundle.ToolOutputs * q.Granted;
                            grantedStone1 += q.Bundle.Stone * q.Granted;
                            grantedWood1 += q.Bundle.Wood * q.Granted;
                            grantedClay1 += q.Bundle.Clay * q.Granted;
                            grantedConst1 += q.Bundle.Construction * q.Granted;
                        }
                        double grantedToolShort1 = Math.Max(0, grantedToolOutputs1 - coverage);
                        if (grantedToolShort1 > Epsilon && toolmaking != null)
                        {
                            grantedStone1 += (grantedToolShort1 / outputsPerTool) * toolmaking.Stone;
                            grantedWood1 += (grantedToolShort1 / outputsPerTool) * toolmaking.Wood;
                        }
                        double remainingBaseCoverage = Math.Max(0, coverage - grantedToolOutputs1);
                        double freeLocalStone1 = Math.Max(0, localStone - grantedStone1);
                        double freeLocalWood1 = Math.Max(0, localWood - grantedWood1);
                        double freeLocalClay1 = Math.Max(0, localClay - grantedClay1);
                        double pass1WoodConst = Math.Max(0, grantedConst1 - freeLocalClay1);
                        double baseFreeWoodNoDisp = Math.Max(0, freeLocalWood1 - pass1WoodConst);

                        EstimateProtectedFood(out double estProtPlant, out double estProtAnimal, out double estProtClothing);
                        double idleWorkers1 = Math.Max(0, baseBudget - res1.Alloc.FinalCompiledPersons);
                        double devWorkers1 = res1.Alloc.Requests.Where(q => q.Class == ServiceClass.Development && q.Bundle != null).Sum(q => q.Granted * q.Bundle.RoleYears.Values.Sum()) / Math.Max(Epsilon, years);
                        double postMealFreeFood = Math.Max(0, c.Food + retainedFoodSupply - (d.Meals + estProtClothing));

                        var pcrBlockedOrdered = res1.Alloc.Requests
                            .Select((q, idx) => (Req: q, Index: idx))
                            .Where(x => x.Req.Bundle != null
                                && (x.Req.Class == ServiceClass.Protected || x.Req.Class == ServiceClass.Continuity || x.Req.Class == ServiceClass.Recovery)
                                && x.Req.Unmet == "material shortage"
                                && x.Req.Granted + Epsilon < x.Req.Units)
                            .OrderBy(x => (int)x.Req.Class)
                            .ThenBy(x => x.Index)
                            .Select(x => x.Req)
                            .ToList();

                        bool RequestDependsOn(Request q, MaterialId m)
                        {
                            var b = q.Bundle;
                            if (m == MaterialId.Stone && b.Stone > Epsilon) return true;
                            if (m == MaterialId.Clay && (b.Clay > Epsilon || (b.Construction > Epsilon && constructionShortfall > Epsilon))) return true;
                            if (m == MaterialId.Wood && (b.Wood > Epsilon || (b.Construction > Epsilon && constructionShortfall > Epsilon))) return true;
                            if (b.ToolOutputs > Epsilon && pcrToolShortfall > Epsilon && toolmaking != null)
                            {
                                if (m == MaterialId.Stone && toolmaking.Stone > Epsilon) return true;
                                if (m == MaterialId.Wood && toolmaking.Wood > Epsilon) return true;
                            }
                            return false;
                        }

                        bool HardBlockedByOtherMaterial(Request q, MaterialId m)
                        {
                            var b = q.Bundle;
                            if (m != MaterialId.Stone && b.Stone > Epsilon && localStone <= Epsilon) return true;
                            if (m != MaterialId.Clay && b.Clay > Epsilon && localClay <= Epsilon) return true;
                            if (m != MaterialId.Wood && b.Wood > Epsilon && localWood <= Epsilon) return true;
                            if (b.Construction > Epsilon && m == MaterialId.Stone && localWood + localClay <= Epsilon) return true;
                            if (b.ToolOutputs > Epsilon && remainingBaseCoverage <= Epsilon && toolmaking != null)
                            {
                                if (toolmaking.Stone > Epsilon && m != MaterialId.Stone && freeLocalStone1 <= Epsilon) return true;
                                if (toolmaking.Wood > Epsilon && m != MaterialId.Wood && freeLocalWood1 <= Epsilon) return true;
                            }
                            return false;
                        }

                        double CapUnitsByLocalWood(double units, double directWoodPerUnit, double toolOutputsPerUnit, double toolWoodPerUnit, double availWood, double remCov)
                        {
                            if (!(units > Epsilon)) return 0;
                            if (!(directWoodPerUnit > Epsilon) && !(toolWoodPerUnit > Epsilon)) return units;
                            double covCap = toolOutputsPerUnit > Epsilon ? Math.Min(units, remCov / toolOutputsPerUnit) : units;
                            double covTake = directWoodPerUnit > Epsilon ? Math.Min(covCap, Math.Max(0, availWood) / directWoodPerUnit) : covCap;
                            double woodAfterCov = Math.Max(0, availWood - covTake * directWoodPerUnit);
                            double uncovRem = Math.Max(0, units - covTake);
                            double uncovTake = 0;
                            if (covTake >= covCap - Epsilon && uncovRem > Epsilon && woodAfterCov > Epsilon)
                            {
                                double uncovRate = directWoodPerUnit + toolWoodPerUnit;
                                uncovTake = uncovRate > Epsilon ? Math.Min(uncovRem, woodAfterCov / uncovRate) : uncovRem;
                            }
                            return covTake + uncovTake;
                        }

                        double CapUnitsByLocalConstructionPool(double units, Bundle b, double remCovPool, double remWoodPool, double remClayPool, double usedConstPool)
                        {
                            double remConstPool = Math.Max(0, remWoodPool + remClayPool - usedConstPool);
                            double directWC = b.Wood + b.Clay + b.Construction;
                            double toolWoodPerUnit = (b.ToolOutputs > Epsilon && toolmaking != null && toolmaking.Wood > Epsilon)
                                ? (b.ToolOutputs / outputsPerTool) * toolmaking.Wood
                                : 0;
                            return CapUnitsByLocalWood(units, directWC, b.ToolOutputs, toolWoodPerUnit, remConstPool, remCovPool);
                        }

                        double CapRequestUnitsByOtherMaterials(MaterialId mat, Bundle b, double units,
                            double remCovPool, double remStonePool, double remWoodPool, double remClayPool, double usedConstPool)
                        {
                            if (!(units > Epsilon)) return 0;
                            double toolStonePerUnit = (b.ToolOutputs > Epsilon && toolmaking != null && toolmaking.Stone > Epsilon)
                                ? (b.ToolOutputs / outputsPerTool) * toolmaking.Stone
                                : 0;
                            double toolWoodPerUnit = (b.ToolOutputs > Epsilon && toolmaking != null && toolmaking.Wood > Epsilon)
                                ? (b.ToolOutputs / outputsPerTool) * toolmaking.Wood
                                : 0;

                            double availWood = remWoodPool;
                            double availClay = remClayPool;
                            if (mat == MaterialId.Stone)
                            {
                                double availConstPool = Math.Max(0, remWoodPool + remClayPool - usedConstPool);
                                availWood = Math.Min(remWoodPool, availConstPool);
                                availClay = Math.Min(remClayPool, availConstPool);
                            }

                            if (mat != MaterialId.Stone && (b.Stone > Epsilon || toolStonePerUnit > Epsilon))
                                units = Math.Min(units, CapUnitsByLocalWood(units, b.Stone, b.ToolOutputs, toolStonePerUnit, remStonePool, remCovPool));
                            if (mat != MaterialId.Clay && b.Clay > Epsilon)
                                units = Math.Min(units, availClay / b.Clay);
                            if (mat != MaterialId.Wood && (b.Wood > Epsilon || toolWoodPerUnit > Epsilon))
                                units = Math.Min(units, CapUnitsByLocalWood(units, b.Wood, b.ToolOutputs, toolWoodPerUnit, availWood, remCovPool));
                            if (mat == MaterialId.Stone && (b.Construction > Epsilon || usedConstPool > Epsilon))
                                units = Math.Min(units, CapUnitsByLocalConstructionPool(units, b, remCovPool, remWoodPool, remClayPool, usedConstPool));
                            return units;
                        }

                        // Exact finite 1.0x shortfall for Pass-1 granted PCR requests + a specific subset of unlocked requests.
                        double ComputeShortfallForRequests(MaterialId mat, List<Request> unlockedRequests, bool ignoreOtherMaterialCaps = false)
                        {
                            var matNeed = new Bundle();
                            double includedKilnPots = 0;
                            foreach (var q in res1.Alloc.Requests)
                            {
                                if (q.Bundle == null || !(q.Granted > Epsilon)) continue;
                                if (q.Class != ServiceClass.Protected && q.Class != ServiceClass.Continuity && q.Class != ServiceClass.Recovery) continue;
                                matNeed.Add(q.Bundle, q.Granted);
                                if (q.Good == CraftGood.KilnPots) includedKilnPots += q.Granted;
                            }
                            double remCovForShort = remainingBaseCoverage;
                            double remStoneForShort = freeLocalStone1;
                            double remWoodForShort = freeLocalWood1;
                            double remClayForShort = Math.Max(0, localClay - matNeed.Clay);
                            double usedConstForShort = matNeed.Construction;
                            for (int ri = 0; ri < unlockedRequests.Count; ri++)
                            {
                                var q = unlockedRequests[ri];
                                double addUnits = Math.Max(0, q.Units - q.Granted);
                                if (!(addUnits > Epsilon)) continue;
                                var b = q.Bundle;
                                if (!ignoreOtherMaterialCaps)
                                    addUnits = CapRequestUnitsByOtherMaterials(mat, b, addUnits, remCovForShort, remStoneForShort, remWoodForShort, remClayForShort, usedConstForShort);
                                if (!(addUnits > Epsilon)) continue;
                                matNeed.Add(b, addUnits);
                                if (q.Good == CraftGood.KilnPots) includedKilnPots += addUnits;
                                if (!ignoreOtherMaterialCaps)
                                {
                                    if (mat != MaterialId.Stone && b.Stone > Epsilon)
                                        remStoneForShort = Math.Max(0, remStoneForShort - addUnits * b.Stone);
                                    if (mat != MaterialId.Clay && b.Clay > Epsilon)
                                        remClayForShort = Math.Max(0, remClayForShort - addUnits * b.Clay);
                                    if (mat != MaterialId.Wood && b.Wood > Epsilon)
                                        remWoodForShort = Math.Max(0, remWoodForShort - addUnits * b.Wood);
                                    if (b.Construction > Epsilon)
                                        usedConstForShort += addUnits * b.Construction;
                                    if (b.ToolOutputs > Epsilon)
                                    {
                                        double usedCov = Math.Min(remCovForShort, addUnits * b.ToolOutputs);
                                        remCovForShort = Math.Max(0, remCovForShort - usedCov);
                                        double remToolOut = Math.Max(0, addUnits * b.ToolOutputs - usedCov);
                                        if (remToolOut > Epsilon && toolmaking != null)
                                        {
                                            double extraTools = remToolOut / outputsPerTool;
                                            if (mat != MaterialId.Stone) remStoneForShort = Math.Max(0, remStoneForShort - extraTools * toolmaking.Stone);
                                            if (mat != MaterialId.Wood) remWoodForShort = Math.Max(0, remWoodForShort - extraTools * toolmaking.Wood);
                                        }
                                    }
                                }
                            }
                            double matToolShortfall = Math.Max(0, matNeed.ToolOutputs - coverage);
                            if (matToolShortfall > Epsilon && toolmaking != null)
                                matNeed.Add(toolmaking, matToolShortfall / outputsPerTool);

                            double matDirectStone = Math.Max(0, matNeed.Stone - localStone);
                            double matDirectClay = Math.Max(0, matNeed.Clay - localClay);
                            double matDirectWood = Math.Max(0, matNeed.Wood - localWood);
                            double matSpareWood = Math.Max(0, localWood - matNeed.Wood);
                            double matSpareClay = Math.Max(0, localClay - matNeed.Clay);
                            double matConstructionShort = Math.Max(0, matNeed.Construction - (matSpareWood + matSpareClay));

                            if (mat == MaterialId.Stone) return matDirectStone;
                            if (mat == MaterialId.Clay) return matDirectClay + matConstructionShort;
                            double woodShort = matDirectWood + matConstructionShort;
                            if (woodShort > Epsilon) woodShort += IncrementalKilnWood(includedKilnPots);
                            return woodShort;
                        }

                        double ConsumeClaySlice(double sliceUnits, double directClayPerUnit, double woodPerUnit,
                            ref double remDeliv, ref double remFreeWoodNoDisp, ref double remDisplaceableWood,
                            out double freeUnits, out double woodUsed)
                        {
                            freeUnits = 0;
                            woodUsed = 0;
                            if (!(sliceUnits > Epsilon)) return 0;
                            double remSlice = sliceUnits;
                            double unlockedUnits = 0;

                            // Segment 1: Wood drawn from remFreeWoodNoDisp (0 Clay displacement cost -> rate = directClayPerUnit).
                            double cap1 = woodPerUnit > Epsilon ? Math.Min(remSlice, remFreeWoodNoDisp / woodPerUnit) : remSlice;
                            if (cap1 > Epsilon)
                            {
                                if (directClayPerUnit > Epsilon)
                                {
                                    double take1 = Math.Min(cap1, remDeliv / directClayPerUnit);
                                    unlockedUnits += take1;
                                    remDeliv = Math.Max(0, remDeliv - take1 * directClayPerUnit);
                                    double w1 = take1 * woodPerUnit;
                                    remFreeWoodNoDisp = Math.Max(0, remFreeWoodNoDisp - w1);
                                    woodUsed += w1;
                                    remSlice = Math.Max(0, remSlice - take1);
                                    if (take1 < cap1 - Epsilon) return unlockedUnits;
                                }
                                else
                                {
                                    freeUnits += cap1;
                                    double w1 = cap1 * woodPerUnit;
                                    remFreeWoodNoDisp = Math.Max(0, remFreeWoodNoDisp - w1);
                                    woodUsed += w1;
                                    remSlice = Math.Max(0, remSlice - cap1);
                                }
                            }

                            // Segment 2: Wood drawn from remDisplaceableWood (1.0 Clay per 1.0 Wood displaced -> rate = directClayPerUnit + woodPerUnit).
                            if (remSlice > Epsilon && woodPerUnit > Epsilon && remDisplaceableWood > Epsilon && remDeliv > Epsilon)
                            {
                                double cap2 = Math.Min(remSlice, remDisplaceableWood / woodPerUnit);
                                if (cap2 > Epsilon)
                                {
                                    double rate2 = directClayPerUnit + woodPerUnit;
                                    double take2 = Math.Min(cap2, remDeliv / rate2);
                                    unlockedUnits += take2;
                                    remDeliv = Math.Max(0, remDeliv - take2 * rate2);
                                    double w2 = take2 * woodPerUnit;
                                    remDisplaceableWood = Math.Max(0, remDisplaceableWood - w2);
                                    woodUsed += w2;
                                    remSlice = Math.Max(0, remSlice - take2);
                                    if (take2 < cap2 - Epsilon) return unlockedUnits;
                                }
                            }

                            // Segment 3 (only reachable when ignoreOtherMaterialCaps == true and remDisplaceableWood is exhausted).
                            if (remSlice > Epsilon && directClayPerUnit > Epsilon && remDeliv > Epsilon)
                            {
                                double take3 = Math.Min(remSlice, remDeliv / directClayPerUnit);
                                unlockedUnits += take3;
                                remDeliv = Math.Max(0, remDeliv - take3 * directClayPerUnit);
                                woodUsed += take3 * woodPerUnit;
                            }

                            return unlockedUnits;
                        }

                        double AdvanceClaySliceKinks(double sliceUnits, double directClayPerUnit, double woodPerUnit,
                            ref double remFreeWoodNoDispK, ref double remDisplaceableWoodK, ref double cumMat, Action<double> recordCumKink)
                        {
                            if (!(sliceUnits > Epsilon)) return 0;
                            double remSlice = sliceUnits;
                            double woodUsed = 0;

                            double cap1 = woodPerUnit > Epsilon ? Math.Min(remSlice, remFreeWoodNoDispK / woodPerUnit) : remSlice;
                            if (cap1 > Epsilon)
                            {
                                cumMat += cap1 * directClayPerUnit;
                                double w1 = cap1 * woodPerUnit;
                                remFreeWoodNoDispK = Math.Max(0, remFreeWoodNoDispK - w1);
                                woodUsed += w1;
                                remSlice = Math.Max(0, remSlice - cap1);
                                if (remSlice > Epsilon) recordCumKink(cumMat);
                            }

                            if (remSlice > Epsilon && woodPerUnit > Epsilon && remDisplaceableWoodK > Epsilon)
                            {
                                double cap2 = Math.Min(remSlice, remDisplaceableWoodK / woodPerUnit);
                                if (cap2 > Epsilon)
                                {
                                    cumMat += cap2 * (directClayPerUnit + woodPerUnit);
                                    double w2 = cap2 * woodPerUnit;
                                    remDisplaceableWoodK = Math.Max(0, remDisplaceableWoodK - w2);
                                    woodUsed += w2;
                                    remSlice = Math.Max(0, remSlice - cap2);
                                    if (remSlice > Epsilon) recordCumKink(cumMat);
                                }
                            }

                            if (remSlice > Epsilon)
                            {
                                cumMat += remSlice * directClayPerUnit;
                                woodUsed += remSlice * woodPerUnit;
                            }

                            return woodUsed;
                        }

                        double EvaluateUnlockedMarginalValue(MaterialId mat, List<Request> unlockedRequests, double plannedDelivered, bool ignoreOtherMaterialCaps = false)
                        {
                            double remDelivered = plannedDelivered;
                            double remCov = remainingBaseCoverage;
                            double remFreeStone = freeLocalStone1;
                            double remFreeWood = freeLocalWood1;
                            double remFreeWoodNoDisp = baseFreeWoodNoDisp;
                            double remDisplaceableWood = pass1WoodConst;
                            double remFreeClay = freeLocalClay1;
                            double usedConst = grantedConst1;
                            double remCloth = openClothStock + pcrCloth1;
                            double remShelter = openShelterPeople + pcrShelter1;
                            double remPots = openRetainedPots + pcrPots1;
                            double marginalValue = 0;

                            for (int ri = 0; ri < unlockedRequests.Count && remDelivered > Epsilon; ri++)
                            {
                                var q = unlockedRequests[ri];
                                double missingUnits = Math.Max(0, q.Units - q.Granted);
                                if (!(missingUnits > Epsilon)) continue;
                                var b = q.Bundle;

                                // Mirror finite local material & construction-pool caps identically to ComputeShortfallForRequests.
                                if (!ignoreOtherMaterialCaps)
                                    missingUnits = CapRequestUnitsByOtherMaterials(mat, b, missingUnits, remCov, remFreeStone, remFreeWood, remFreeClay, usedConst);
                                if (!(missingUnits > Epsilon)) continue;

                                double directPerUnit = mat == MaterialId.Stone ? b.Stone
                                    : mat == MaterialId.Clay ? b.Clay + (constructionShortfall > Epsilon ? b.Construction : 0)
                                    : b.Wood + (constructionShortfall > Epsilon ? b.Construction : 0);
                                double unlocked = 0;

                                if (mat == MaterialId.Clay)
                                {
                                    double toolWoodPerUnit = (b.ToolOutputs > Epsilon && toolmaking != null && toolmaking.Wood > Epsilon)
                                        ? (b.ToolOutputs / outputsPerTool) * toolmaking.Wood
                                        : 0;
                                    double toolStonePerUnit = (b.ToolOutputs > Epsilon && toolmaking != null && toolmaking.Stone > Epsilon)
                                        ? (b.ToolOutputs / outputsPerTool) * toolmaking.Stone
                                        : 0;
                                    double covCap = b.ToolOutputs > Epsilon ? Math.Min(missingUnits, remCov / b.ToolOutputs) : missingUnits;
                                    double covTaken = 0;
                                    double uncovTaken = 0;
                                    double totalWoodUsed = 0;
                                    if (covCap > Epsilon)
                                    {
                                        double u1 = ConsumeClaySlice(covCap, directPerUnit, b.Wood, ref remDelivered, ref remFreeWoodNoDisp, ref remDisplaceableWood, out double free1, out double w1);
                                        unlocked += u1;
                                        covTaken = u1 + free1;
                                        totalWoodUsed += w1;
                                        if (b.ToolOutputs > Epsilon)
                                            remCov = Math.Max(0, remCov - covTaken * b.ToolOutputs);
                                    }
                                    double remAfterCov = Math.Max(0, missingUnits - covTaken);
                                    if (covTaken >= covCap - Epsilon && remAfterCov > Epsilon && remDelivered > Epsilon)
                                    {
                                        double u2 = ConsumeClaySlice(remAfterCov, directPerUnit, b.Wood + toolWoodPerUnit, ref remDelivered, ref remFreeWoodNoDisp, ref remDisplaceableWood, out double free2, out double w2);
                                        unlocked += u2;
                                        uncovTaken = u2 + free2;
                                        totalWoodUsed += w2;
                                    }
                                    double totalTaken = covTaken + uncovTaken;
                                    if (!ignoreOtherMaterialCaps && totalTaken > Epsilon)
                                    {
                                        if (b.Stone > Epsilon || (uncovTaken > Epsilon && toolStonePerUnit > Epsilon))
                                            remFreeStone = Math.Max(0, remFreeStone - totalTaken * b.Stone - uncovTaken * toolStonePerUnit);
                                        if (totalWoodUsed > Epsilon)
                                            remFreeWood = Math.Max(0, remFreeWood - totalWoodUsed);
                                        if (b.Construction > Epsilon)
                                            usedConst += totalTaken * b.Construction;
                                    }
                                }
                                else
                                {
                                    double toolMatPerUnit = 0;
                                    if (b.ToolOutputs > Epsilon && toolmaking != null)
                                    {
                                        double toolMat = mat == MaterialId.Stone ? toolmaking.Stone : mat == MaterialId.Wood ? toolmaking.Wood : 0;
                                        if (toolMat > Epsilon)
                                            toolMatPerUnit = (b.ToolOutputs / outputsPerTool) * toolMat;
                                    }

                                    double coveredUnits = b.ToolOutputs > Epsilon ? Math.Min(missingUnits, remCov / b.ToolOutputs) : 0;
                                    double coveredConsumed = 0;
                                    if (coveredUnits > Epsilon)
                                    {
                                        if (directPerUnit > Epsilon)
                                        {
                                            double take = Math.Min(coveredUnits, remDelivered / directPerUnit);
                                            unlocked += take;
                                            remDelivered = Math.Max(0, remDelivered - take * directPerUnit);
                                            remCov = Math.Max(0, remCov - take * b.ToolOutputs);
                                            missingUnits = Math.Max(0, missingUnits - take);
                                        }
                                        else
                                        {
                                            // Already covered by existing tools with zero direct `mat` requirement: consume coverage without crediting `mat`.
                                            coveredConsumed = coveredUnits;
                                            remCov = Math.Max(0, remCov - coveredUnits * b.ToolOutputs);
                                            missingUnits = Math.Max(0, missingUnits - coveredUnits);
                                        }
                                    }
                                    if (missingUnits > Epsilon && remDelivered > Epsilon)
                                    {
                                        double perUnit = directPerUnit + toolMatPerUnit;
                                        if (perUnit > Epsilon)
                                        {
                                            double take = Math.Min(missingUnits, remDelivered / perUnit);
                                            unlocked += take;
                                            remDelivered = Math.Max(0, remDelivered - take * perUnit);
                                            if (!ignoreOtherMaterialCaps && b.ToolOutputs > Epsilon && toolmaking != null)
                                            {
                                                double extraTools = take * b.ToolOutputs / outputsPerTool;
                                                if (mat != MaterialId.Stone) remFreeStone = Math.Max(0, remFreeStone - extraTools * toolmaking.Stone);
                                                if (mat != MaterialId.Wood) remFreeWood = Math.Max(0, remFreeWood - extraTools * toolmaking.Wood);
                                            }
                                        }
                                    }
                                    double consumedNonMat = unlocked + coveredConsumed;
                                    if (!ignoreOtherMaterialCaps && consumedNonMat > Epsilon)
                                    {
                                        if (mat != MaterialId.Stone && b.Stone > Epsilon)
                                            remFreeStone = Math.Max(0, remFreeStone - consumedNonMat * b.Stone);
                                        if (mat != MaterialId.Clay && b.Clay > Epsilon)
                                            remFreeClay = Math.Max(0, remFreeClay - consumedNonMat * b.Clay);
                                        if (mat != MaterialId.Wood && b.Wood > Epsilon)
                                            remFreeWood = Math.Max(0, remFreeWood - consumedNonMat * b.Wood);
                                        if (b.Construction > Epsilon)
                                            usedConst += consumedNonMat * b.Construction;
                                    }
                                }
                                if (!(unlocked > Epsilon) || !q.Good.HasValue) continue;

                                var g = q.Good.Value;
                                if (g == CraftGood.Cloth || g == CraftGood.AnimalFabric)
                                {
                                    marginalValue += NeedCurveDelta(clothingV, remCloth, clothingNeedRef, unlocked);
                                    remCloth += unlocked;
                                }
                                else if (g == CraftGood.Housing || g == CraftGood.LightHousing)
                                {
                                    double peopleUnlocked = unlocked * PerUnit(g);
                                    marginalValue += NeedCurveDelta(housingPerPersonV, remShelter, shelterNeedRef, peopleUnlocked);
                                    remShelter += peopleUnlocked;
                                }
                                else if (g == CraftGood.Pots || g == CraftGood.KilnPots)
                                {
                                    marginalValue += NeedCurveDelta(potV, remPots, potTargetRef, unlocked);
                                    remPots += unlocked;
                                }
                                else if (g == CraftGood.FarmTools)
                                    marginalValue += unlocked * ClaimValuation.FarmToolSavedYears(n) * 0.5 * wFull;
                                else if (g == CraftGood.HerdingTools)
                                    marginalValue += unlocked * ClaimValuation.HerdingToolSavedYears(cfg) * 0.5 * wFull;
                                else if (g == CraftGood.FishingTools)
                                    marginalValue += unlocked * ClaimValuation.FarmToolSavedYears(n) * 0.5 * wFull;
                                else if (g == CraftGood.CanalMaintenance || g == CraftGood.CivicMaintenance || g == CraftGood.SanitationMaintenance || g == CraftGood.FortificationMaintenance)
                                    marginalValue += unlocked * b.RoleYears.Values.Sum() * 1.5 * wFull;
                            }
                            return marginalValue;
                        }

                        ExpeditionPlan bestAutoPlan = null;
                        double bestNetBenefit = double.NegativeInfinity;
                        double bestActualYield = double.NegativeInfinity;
                        double bestEffDist = double.PositiveInfinity;
                        double bestFoodCost = 0, bestIdleCrew = 0, bestDevCrew = 0, bestPcrBusyCrew = 0;
                        bool bestIsBootstrap = false;
                        double bestBootstrapDiscountedVal = 0;

                        double EvaluatePlanNetBenefit(ExpeditionPlan candPlan, double benefitValue,
                            out double foodCost, out double idleCrew, out double devCrew, out double pcrBusyCrew)
                        {
                            idleCrew = Math.Min(candPlan.Crew, idleWorkers1);
                            double remCrewAfterIdle = Math.Max(0, candPlan.Crew - idleCrew);
                            devCrew = Math.Min(remCrewAfterIdle, devWorkers1);
                            pcrBusyCrew = Math.Max(0, remCrewAfterIdle - devCrew);
                            double freeAboveReserve = Math.Max(0, postMealFreeFood - d.OperatingReserve);
                            double cheapFood = Math.Min(candPlan.ProvisionFood, freeAboveReserve);
                            double scarceFood = Math.Max(0, candPlan.ProvisionFood - cheapFood);
                            foodCost = (cheapFood + 2.0 * scarceFood) * vFood;
                            double laborCost = (idleCrew * idleLaborRate + devCrew * devLaborRate + pcrBusyCrew * busyLaborRate) * years;
                            return benefitValue - (laborCost + foodCost);
                        }

                        ExpeditionPlan OptimizeCrewPlan(ExpeditionSiteCandidate cand, int crewCap, double planShortfall,
                            List<Request> targetRequests, double valueDiscount, bool ignoreOtherMaterialCaps,
                            out double bestBenefit)
                        {
                            bestBenefit = 0;
                            var fullPlan = ExpeditionEconomy.PlanForCamp(w, c, cand.Site, cand.Route, crewCap, planShortfall,
                                c.Food, expNonGathererFood, expAvailGatherable, expTotalGatherers, gatherRate,
                                d.Meals + estProtClothing, estProtPlant, estProtAnimal, years, out _);
                            if (fullPlan == null || fullPlan.Crew <= 0 || !(fullPlan.PlannedDelivered > Epsilon))
                                return null;
                            if (fullPlan.Crew == 1)
                            {
                                bestBenefit = valueDiscount * EvaluateUnlockedMarginalValue(cand.Site.Material, targetRequests, fullPlan.PlannedDelivered, ignoreOtherMaterialCaps);
                                return fullPlan;
                            }

                            var cache = new Dictionary<int, (ExpeditionPlan Plan, double Benefit, double Net)>();
                            (ExpeditionPlan Plan, double Benefit, double Net) EvalAt(int k)
                            {
                                if (cache.TryGetValue(k, out var hit)) return hit;
                                var p = k == fullPlan.Crew
                                    ? fullPlan
                                    : ExpeditionEconomy.PlanForCamp(w, c, cand.Site, cand.Route, k, planShortfall,
                                        c.Food, expNonGathererFood, expAvailGatherable, expTotalGatherers, gatherRate,
                                        d.Meals + estProtClothing, estProtPlant, estProtAnimal, years, out _);
                                if (p == null || p.Crew <= 0 || !(p.PlannedDelivered > Epsilon))
                                {
                                    var empty = ((ExpeditionPlan)null, 0.0, double.NegativeInfinity);
                                    cache[k] = empty;
                                    return empty;
                                }
                                double bVal = valueDiscount * EvaluateUnlockedMarginalValue(cand.Site.Material, targetRequests, p.PlannedDelivered, ignoreOtherMaterialCaps);
                                double net = EvaluatePlanNetBenefit(p, bVal, out _, out _, out _, out _);
                                var res = (p, bVal, net);
                                cache[k] = res;
                                return res;
                            }

                            (ExpeditionPlan Plan, double Benefit, double Net) bestOpt = (null, 0.0, double.NegativeInfinity);
                            void ConsiderOpt((ExpeditionPlan Plan, double Benefit, double Net) cur)
                            {
                                if (cur.Plan == null) return;
                                if (bestOpt.Plan == null
                                    || cur.Net > bestOpt.Net + 1e-9
                                    || (Math.Abs(cur.Net - bestOpt.Net) <= 1e-9 && cur.Plan.Crew < bestOpt.Plan.Crew))
                                    bestOpt = cur;
                            }

                            // Exact linear scan for crew <= 32 (guarantees global optimum over any multi-request non-unimodality).
                            if (fullPlan.Crew <= 32)
                            {
                                for (int k = 1; k <= fullPlan.Crew; k++)
                                    ConsiderOpt(EvalAt(k));
                                bestBenefit = bestOpt.Benefit;
                                return bestOpt.Plan;
                            }

                            // For large mature-empire crews (> 32), partition [1..fullPlan.Crew] at every discrete kink
                            // (request material completions, labor-tier transitions, food-reserve threshold) so each
                            // open subinterval is strictly concave and exact unimodal search finds the global optimum.
                            var kinkSet = new SortedSet<int> { 1, fullPlan.Crew };
                            void AddKink(int k)
                            {
                                if (k >= 1 && k <= fullPlan.Crew) kinkSet.Add(k);
                            }
                            AddKink((int)Math.Floor(idleWorkers1));
                            AddKink((int)Math.Ceiling(idleWorkers1));
                            AddKink((int)Math.Floor(idleWorkers1 + devWorkers1));
                            AddKink((int)Math.Ceiling(idleWorkers1 + devWorkers1));

                            double provPerCrew = fullPlan.ProvisionFood / Math.Max(1, fullPlan.Crew);
                            double freeAboveReserveK = Math.Max(0, postMealFreeFood - d.OperatingReserve);
                            if (provPerCrew > Epsilon)
                            {
                                int reserveK = (int)Math.Floor(freeAboveReserveK / provPerCrew);
                                AddKink(reserveK);
                                AddKink(reserveK + 1);
                            }

                            var unitRes = EvalAt(1);
                            ConsiderOpt(unitRes);
                            double delivPerCrew = unitRes.Plan != null && unitRes.Plan.Crew > 0
                                ? unitRes.Plan.PlannedDelivered / unitRes.Plan.Crew
                                : fullPlan.PlannedDelivered / Math.Max(1, fullPlan.Crew);
                            if (delivPerCrew > Epsilon)
                            {
                                void RecordCumKink(double matAmt)
                                {
                                    int ck = (int)Math.Floor(matAmt / delivPerCrew);
                                    AddKink(ck);
                                    AddKink(ck + 1);
                                }
                                var mat = cand.Site.Material;
                                double remCovK = remainingBaseCoverage;
                                double remStoneK = freeLocalStone1;
                                double remWoodK = freeLocalWood1;
                                double remFreeWoodNoDispK = baseFreeWoodNoDisp;
                                double remDisplaceableWoodK = pass1WoodConst;
                                double remClayK = freeLocalClay1;
                                double usedConstK = grantedConst1;
                                double cumMat = 0;
                                for (int ri = 0; ri < targetRequests.Count; ri++)
                                {
                                    var q = targetRequests[ri];
                                    double reqUnits = Math.Max(0, q.Units - q.Granted);
                                    if (!(reqUnits > Epsilon)) continue;
                                    var b = q.Bundle;
                                    if (!ignoreOtherMaterialCaps)
                                        reqUnits = CapRequestUnitsByOtherMaterials(mat, b, reqUnits, remCovK, remStoneK, remWoodK, remClayK, usedConstK);
                                    if (!(reqUnits > Epsilon)) continue;

                                    double directPerUnit = mat == MaterialId.Stone ? b.Stone
                                        : mat == MaterialId.Clay ? b.Clay + (constructionShortfall > Epsilon ? b.Construction : 0)
                                        : b.Wood + (constructionShortfall > Epsilon ? b.Construction : 0);
                                    if (mat == MaterialId.Clay)
                                    {
                                        double toolWoodPerUnit = (b.ToolOutputs > Epsilon && toolmaking != null && toolmaking.Wood > Epsilon)
                                            ? (b.ToolOutputs / outputsPerTool) * toolmaking.Wood
                                            : 0;
                                        double toolStonePerUnit = (b.ToolOutputs > Epsilon && toolmaking != null && toolmaking.Stone > Epsilon)
                                            ? (b.ToolOutputs / outputsPerTool) * toolmaking.Stone
                                            : 0;
                                        double covU = b.ToolOutputs > Epsilon ? Math.Min(reqUnits, remCovK / b.ToolOutputs) : reqUnits;
                                        double uncovU = Math.Max(0, reqUnits - covU);
                                        double woodUsedK = 0;
                                        if (covU > Epsilon)
                                        {
                                            woodUsedK += AdvanceClaySliceKinks(covU, directPerUnit, b.Wood, ref remFreeWoodNoDispK, ref remDisplaceableWoodK, ref cumMat, RecordCumKink);
                                            if (b.ToolOutputs > Epsilon)
                                                remCovK = Math.Max(0, remCovK - covU * b.ToolOutputs);
                                            if (uncovU > Epsilon)
                                                RecordCumKink(cumMat);
                                        }
                                        if (uncovU > Epsilon)
                                            woodUsedK += AdvanceClaySliceKinks(uncovU, directPerUnit, b.Wood + toolWoodPerUnit, ref remFreeWoodNoDispK, ref remDisplaceableWoodK, ref cumMat, RecordCumKink);
                                        if (!ignoreOtherMaterialCaps)
                                        {
                                            if (b.Stone > Epsilon || (uncovU > Epsilon && toolStonePerUnit > Epsilon))
                                                remStoneK = Math.Max(0, remStoneK - reqUnits * b.Stone - uncovU * toolStonePerUnit);
                                            if (woodUsedK > Epsilon)
                                                remWoodK = Math.Max(0, remWoodK - woodUsedK);
                                            if (b.Construction > Epsilon)
                                                usedConstK += reqUnits * b.Construction;
                                        }
                                    }
                                    else
                                    {
                                        double toolMatPerUnit = 0;
                                        if (b.ToolOutputs > Epsilon && toolmaking != null)
                                        {
                                            double toolMat = mat == MaterialId.Stone ? toolmaking.Stone : mat == MaterialId.Wood ? toolmaking.Wood : 0;
                                            if (toolMat > Epsilon)
                                                toolMatPerUnit = (b.ToolOutputs / outputsPerTool) * toolMat;
                                        }
                                        double covU = b.ToolOutputs > Epsilon ? Math.Min(reqUnits, remCovK / b.ToolOutputs) : 0;
                                        double uncovU = Math.Max(0, reqUnits - covU);
                                        cumMat += covU * directPerUnit + uncovU * (directPerUnit + toolMatPerUnit);
                                        remCovK = Math.Max(0, remCovK - covU * b.ToolOutputs);
                                        if (!ignoreOtherMaterialCaps)
                                        {
                                            if (mat != MaterialId.Stone && b.Stone > Epsilon) remStoneK = Math.Max(0, remStoneK - reqUnits * b.Stone);
                                            if (mat != MaterialId.Clay && b.Clay > Epsilon) remClayK = Math.Max(0, remClayK - reqUnits * b.Clay);
                                            if (mat != MaterialId.Wood && b.Wood > Epsilon) remWoodK = Math.Max(0, remWoodK - reqUnits * b.Wood);
                                            if (b.Construction > Epsilon) usedConstK += reqUnits * b.Construction;
                                            if (uncovU > Epsilon && b.ToolOutputs > Epsilon && toolmaking != null)
                                            {
                                                double extraTools = uncovU * b.ToolOutputs / outputsPerTool;
                                                if (mat != MaterialId.Stone) remStoneK = Math.Max(0, remStoneK - extraTools * toolmaking.Stone);
                                                if (mat != MaterialId.Wood) remWoodK = Math.Max(0, remWoodK - extraTools * toolmaking.Wood);
                                            }
                                        }
                                    }
                                    RecordCumKink(cumMat);
                                }
                            }

                            var kinks = new List<int>(kinkSet);
                            for (int ki = 0; ki < kinks.Count; ki++)
                                ConsiderOpt(EvalAt(kinks[ki]));
                            for (int ki = 0; ki + 1 < kinks.Count; ki++)
                            {
                                int lo = kinks[ki] + 1;
                                int hi = kinks[ki + 1] - 1;
                                if (lo > hi) continue;
                                while (lo < hi)
                                {
                                    int mid = lo + ((hi - lo) >> 1);
                                    var left = EvalAt(mid);
                                    var right = EvalAt(mid + 1);
                                    if (right.Net > left.Net + 1e-9) lo = mid + 1;
                                    else hi = mid;
                                }
                                ConsiderOpt(EvalAt(lo));
                            }
                            bestBenefit = bestOpt.Benefit;
                            return bestOpt.Plan;
                        }

                        void TryConsiderCandidate(ExpeditionSiteCandidate cand, ExpeditionPlan candPlan, double benefitValue, bool isBootstrap)
                        {
                            double netBenefit = EvaluatePlanNetBenefit(candPlan, benefitValue,
                                out double foodCost, out double idleCrew, out double devCrew, out double pcrBusyCrew);
                            if (!(netBenefit > Epsilon)) return;

                            double actualYield = candPlan.PlannedDelivered / Math.Max(Epsilon, candPlan.Crew * years);
                            bool better = bestAutoPlan == null
                                || netBenefit > bestNetBenefit + 1e-9
                                || (Math.Abs(netBenefit - bestNetBenefit) <= 1e-9 && (actualYield > bestActualYield + 1e-9
                                    || (Math.Abs(actualYield - bestActualYield) <= 1e-9 && (cand.Route.EffectiveDistance < bestEffDist - 1e-9
                                        || (Math.Abs(cand.Route.EffectiveDistance - bestEffDist) <= 1e-9 && (cand.Site.Tile < bestAutoPlan.Tile
                                            || (cand.Site.Tile == bestAutoPlan.Tile && ((int)cand.Site.Material < (int)bestAutoPlan.Material
                                                || ((int)cand.Site.Material == (int)bestAutoPlan.Material
                                                    && string.Compare(cand.Site.Source, bestAutoPlan.SourceId, StringComparison.Ordinal) < 0)))))))));
                            if (better)
                            {
                                bestAutoPlan = candPlan;
                                bestNetBenefit = netBenefit;
                                bestActualYield = actualYield;
                                bestEffDist = cand.Route.EffectiveDistance;
                                bestFoodCost = foodCost;
                                bestIdleCrew = idleCrew;
                                bestDevCrew = devCrew;
                                bestPcrBusyCrew = pcrBusyCrew;
                                bestIsBootstrap = isBootstrap;
                                bestBootstrapDiscountedVal = isBootstrap ? benefitValue : 0;
                            }
                        }

                        bool bestUnlocksClothing = false;
                        bool bestUnlocksMaintenance = false;
                        for (int ci = 0; ci < candidates.Count; ci++)
                        {
                            var cand = candidates[ci];
                            var mat = cand.Site.Material;
                            double shortfallForMat = mat == MaterialId.Stone ? shortStone : mat == MaterialId.Clay ? shortClay : mat == MaterialId.Wood ? shortWood : shortCopper;
                            if (!(shortfallForMat > Epsilon)) continue;

                            // Net-yield efficiency floor (uneconomic distance/ruggedness guard).
                            double localGatherRate = SpecialistProductivity.ExtractionRate(w, c, mat, WorkforceRoles.Gatherer) * perYear;
                            double routeYield = ExpeditionEconomy.FullCapacityYieldPerCrewYear(w, c, mat, cand.Route);
                            if (!(localGatherRate > Epsilon) || routeYield < 0.15 * localGatherRate) continue;

                            if (mat == MaterialId.Copper)
                            {
                                if (!(copperValuePerOre > Epsilon)) continue;
                                int cuCrewCap = Math.Min(maxAutoCrew, Math.Max(0, (int)Math.Floor(baseBudget + Epsilon) - 1));
                                if (cuCrewCap <= 0) continue;
                                var fullCuPlan = ExpeditionEconomy.PlanForCamp(w, c, cand.Site, cand.Route, cuCrewCap, shortCopper,
                                    c.Food, expNonGathererFood, expAvailGatherable, expTotalGatherers, gatherRate,
                                    d.Meals + estProtClothing, estProtPlant, estProtAnimal, years, out _);
                                if (fullCuPlan == null || fullCuPlan.Crew <= 0 || !(fullCuPlan.PlannedDelivered > Epsilon)) continue;

                                ExpeditionPlan bestCuPlan = null;
                                double bestCuBenefit = 0, bestCuNet = double.NegativeInfinity;
                                void ConsiderCuCrew(int k)
                                {
                                    if (k < 1 || k > fullCuPlan.Crew) return;
                                    var p = k == fullCuPlan.Crew
                                        ? fullCuPlan
                                        : ExpeditionEconomy.PlanForCamp(w, c, cand.Site, cand.Route, k, shortCopper,
                                            c.Food, expNonGathererFood, expAvailGatherable, expTotalGatherers, gatherRate,
                                            d.Meals + estProtClothing, estProtPlant, estProtAnimal, years, out _);
                                    if (p == null || p.Crew <= 0 || !(p.PlannedDelivered > Epsilon)) return;
                                    double bVal = Math.Min(p.PlannedDelivered, shortCopper) * copperValuePerOre;
                                    double net = EvaluatePlanNetBenefit(p, bVal, out _, out _, out _, out _);
                                    if (bestCuPlan == null || net > bestCuNet + 1e-9 || (Math.Abs(net - bestCuNet) <= 1e-9 && p.Crew < bestCuPlan.Crew))
                                    {
                                        bestCuPlan = p;
                                        bestCuBenefit = bVal;
                                        bestCuNet = net;
                                    }
                                }
                                if (fullCuPlan.Crew <= 32)
                                {
                                    for (int ck = 1; ck <= fullCuPlan.Crew; ck++) ConsiderCuCrew(ck);
                                }
                                else
                                {
                                    var cuKinks = new SortedSet<int> { 1, fullCuPlan.Crew };
                                    void AddCuKink(int ck) { if (ck >= 1 && ck <= fullCuPlan.Crew) cuKinks.Add(ck); }
                                    AddCuKink((int)Math.Floor(idleWorkers1));
                                    AddCuKink((int)Math.Ceiling(idleWorkers1));
                                    AddCuKink((int)Math.Floor(idleWorkers1 + devWorkers1));
                                    AddCuKink((int)Math.Ceiling(idleWorkers1 + devWorkers1));
                                    double provPerCrewCu = fullCuPlan.ProvisionFood / Math.Max(1, fullCuPlan.Crew);
                                    if (provPerCrewCu > Epsilon)
                                    {
                                        int rk = (int)Math.Floor(Math.Max(0, postMealFreeFood - d.OperatingReserve) / provPerCrewCu);
                                        AddCuKink(rk); AddCuKink(rk + 1);
                                    }
                                    foreach (int ck in cuKinks) ConsiderCuCrew(ck);
                                }
                                if (bestCuPlan != null)
                                    TryConsiderCandidate(cand, bestCuPlan, bestCuBenefit, isBootstrap: copperNeedsSmelterBootstrap);
                                continue;
                            }

                            // Multi-material hard-block check (including Wood-consuming PCR requests unlocked via Clay-for-Wood Construction displacement).
                            var unblockable = new List<Request>();
                            for (int ri = 0; ri < pcrBlockedOrdered.Count; ri++)
                            {
                                var q = pcrBlockedOrdered[ri];
                                bool dependsOnMat = RequestDependsOn(q, mat);
                                if (!dependsOnMat && mat == MaterialId.Clay && pass1WoodConst > Epsilon)
                                {
                                    var qb = q.Bundle;
                                    dependsOnMat = qb.Wood > Epsilon
                                        || (qb.ToolOutputs > Epsilon && pcrToolShortfall > Epsilon && toolmaking != null && toolmaking.Wood > Epsilon);
                                }
                                if (dependsOnMat && !HardBlockedByOtherMaterial(q, mat))
                                    unblockable.Add(q);
                            }
                            if (unblockable.Count == 0) continue;

                            // Preserve minimum crafting staff for the highest-priority unblockable request.
                            var distinctRoles = new HashSet<string>(StringComparer.Ordinal);
                            var firstTop = unblockable[0];
                            foreach (var roleKey in firstTop.Bundle.RoleYears.Keys)
                                if (firstTop.Bundle.RoleYears[roleKey] > Epsilon) distinctRoles.Add(roleKey);
                            if (pcrToolShortfall > Epsilon && firstTop.Bundle.ToolOutputs > Epsilon && toolmaking != null)
                                foreach (var roleKey in toolmaking.RoleYears.Keys)
                                    if (toolmaking.RoleYears[roleKey] > Epsilon) distinctRoles.Add(roleKey);
                            int minCraftStaff = Math.Max(1, distinctRoles.Count);
                            int crewCap = Math.Min(maxAutoCrew, Math.Max(0, (int)Math.Floor(baseBudget + Epsilon) - minCraftStaff));
                            if (crewCap <= 0) continue;

                            // Strict F13.3 exact finite 1.0x shortfall for Pass-1 granted + unblockable PCR requests only.
                            double planShortfall = ComputeShortfallForRequests(mat, unblockable);
                            if (!(planShortfall > Epsilon)) continue;

                            var candPlan = OptimizeCrewPlan(cand, crewCap, planShortfall, unblockable, 1.0, ignoreOtherMaterialCaps: false, out double marginalValue);
                            if (candPlan == null) continue;

                            var prevBest = bestAutoPlan;
                            TryConsiderCandidate(cand, candPlan, marginalValue, isBootstrap: false);
                            if (!ReferenceEquals(bestAutoPlan, prevBest))
                            {
                                bestUnlocksClothing = unblockable.Any(u => u.Service == "clothing");
                                bestUnlocksMaintenance = unblockable.Any(u => u.Good == CraftGood.CanalMaintenance
                                    || u.Good == CraftGood.CivicMaintenance
                                    || u.Good == CraftGood.SanitationMaintenance
                                    || u.Good == CraftGood.FortificationMaintenance);
                            }
                        }

                        // F13-2: Prerequisite dual-material bootstrap (strict 1.0x shortfall, 0.5x multi-turn discount):
                        // (A) When no immediate single-turn expedition won (`bestAutoPlan == null`), fetch exact remaining 1.0x Stone
                        //     into Inventory.Stone for tool-blocked PCR bundles whose complementary missing material is also reachable
                        //     above the 15% yield floor (resolves both zero-Stone and tiny residual Stone/HandTools deadlocks).
                        // (B) When an immediate expedition won without unlocking clothing or civic/canal/sanitation maintenance and
                        //     both Clothing (>=70%) and Shelter (>=70%) are already healthy while Pottery is unlocked and Pots are
                        //     severely starved (<25%), allow banking exact 1.0x Clay strictly for Pots/KilnPots when its discounted
                        //     net benefit exceeds the 1-turn deferral cost `(1 - exp(-r * dt)) * savedNet`, preserving savedBest as Pass-2 fallback.
                        ExpeditionPlan fallbackPlan = null;
                        double fallbackFoodCost = 0, fallbackIdleCrew = 0, fallbackDevCrew = 0, fallbackPcrBusyCrew = 0;
                        if (toolmaking != null && toolmaking.Stone > Epsilon)
                        {
                            double localStoneRate = SpecialistProductivity.ExtractionRate(w, c, MaterialId.Stone, WorkforceRoles.Gatherer) * perYear;
                            double localClayRate = SpecialistProductivity.ExtractionRate(w, c, MaterialId.Clay, WorkforceRoles.Gatherer) * perYear;
                            double localWoodRate = SpecialistProductivity.ExtractionRate(w, c, MaterialId.Wood, WorkforceRoles.Gatherer) * perYear;
                            bool candHasStone = false, candHasClay = false, candHasWood = false;
                            for (int ci = 0; ci < candidates.Count; ci++)
                            {
                                var cand = candidates[ci];
                                var cm = cand.Site.Material;
                                if (cm == MaterialId.Copper) continue;
                                double lRate = cm == MaterialId.Stone ? localStoneRate : cm == MaterialId.Clay ? localClayRate : localWoodRate;
                                if (!(lRate > Epsilon)) continue;
                                if (ExpeditionEconomy.FullCapacityYieldPerCrewYear(w, c, cm, cand.Route) < 0.15 * lRate) continue;
                                if (cm == MaterialId.Stone) candHasStone = true;
                                else if (cm == MaterialId.Clay) candHasClay = true;
                                else if (cm == MaterialId.Wood) candHasWood = true;
                            }
                            if (candHasStone)
                            {
                                if (bestAutoPlan == null)
                                {
                                    var bootstrapRequests = new List<Request>();
                                    double availConstPool0 = Math.Max(0, freeLocalWood1 + freeLocalClay1 - grantedConst1);
                                    double availWood0 = Math.Min(freeLocalWood1, availConstPool0);
                                    double availClay0 = Math.Min(freeLocalClay1, availConstPool0);
                                    for (int ri = 0; ri < pcrBlockedOrdered.Count; ri++)
                                    {
                                        var q = pcrBlockedOrdered[ri];
                                        var b = q.Bundle;
                                        if (!(b.ToolOutputs > Epsilon)) continue;
                                        double reqRem = Math.Max(0, q.Units - q.Granted);
                                        bool clayShort = b.Clay > Epsilon && availClay0 + Epsilon < reqRem * b.Clay;
                                        double toolWoodNeed = (toolmaking.Wood > Epsilon)
                                            ? Math.Max(0, reqRem * b.ToolOutputs - remainingBaseCoverage) / outputsPerTool * toolmaking.Wood
                                            : 0;
                                        bool woodShort = (b.Wood > Epsilon || toolWoodNeed > Epsilon)
                                            && availWood0 + Epsilon < reqRem * b.Wood + toolWoodNeed;
                                        bool constrShort = (b.Construction > Epsilon || grantedConst1 > Epsilon)
                                            && availConstPool0 + Epsilon < reqRem * (b.Wood + b.Clay + b.Construction) + toolWoodNeed;
                                        if (!HardBlockedByOtherMaterial(q, MaterialId.Stone) && !clayShort && !woodShort && !constrShort)
                                            continue;
                                        bool clayOk = !clayShort || candHasClay;
                                        bool woodOk = !woodShort || candHasWood;
                                        bool constrOk = !constrShort || candHasWood || candHasClay;
                                        if (clayOk && woodOk && constrOk)
                                            bootstrapRequests.Add(q);
                                    }
                                    if (bootstrapRequests.Count > 0)
                                    {
                                        double bootShortfall = ComputeShortfallForRequests(MaterialId.Stone, bootstrapRequests, ignoreOtherMaterialCaps: true);
                                        if (bootShortfall > Epsilon)
                                        {
                                            for (int ci = 0; ci < candidates.Count; ci++)
                                            {
                                                var cand = candidates[ci];
                                                if (cand.Site.Material != MaterialId.Stone) continue;
                                                double routeYield = ExpeditionEconomy.FullCapacityYieldPerCrewYear(w, c, MaterialId.Stone, cand.Route);
                                                if (!(localStoneRate > Epsilon) || routeYield < 0.15 * localStoneRate) continue;

                                                var candPlan = OptimizeCrewPlan(cand, maxAutoCrew, bootShortfall, bootstrapRequests, 0.5, ignoreOtherMaterialCaps: true, out double discVal);
                                                if (candPlan == null) continue;
                                                TryConsiderCandidate(cand, candPlan, discVal, isBootstrap: true);
                                            }
                                        }
                                    }
                                }
                                else if (!bestUnlocksClothing
                                    && !bestUnlocksMaintenance
                                    && openClothStock >= 0.70 * clothingNeedRef
                                    && openShelterPeople >= 0.70 * shelterNeedRef
                                    && rawPotTarget > Epsilon
                                    && openRetainedPots < 0.25 * rawPotTarget
                                    && candHasClay
                                    && localClay <= Epsilon)
                                {
                                    var bootReqs = new List<Request>();
                                    for (int ri = 0; ri < pcrBlockedOrdered.Count; ri++)
                                    {
                                        var q = pcrBlockedOrdered[ri];
                                        if (!q.Good.HasValue || (q.Good.Value != CraftGood.Pots && q.Good.Value != CraftGood.KilnPots)) continue;
                                        var b = q.Bundle;
                                        if (!(b.ToolOutputs > Epsilon)) continue;
                                        if (!RequestDependsOn(q, MaterialId.Clay)) continue;
                                        if (!HardBlockedByOtherMaterial(q, MaterialId.Clay)) continue;
                                        bool woodOk = !(b.Wood > Epsilon) || localWood > Epsilon;
                                        bool toolWoodOk = !(toolmaking.Wood > Epsilon) || freeLocalWood1 > Epsilon;
                                        if (woodOk && toolWoodOk)
                                            bootReqs.Add(q);
                                    }
                                    if (bootReqs.Count > 0)
                                    {
                                        double bootShortfall = ComputeShortfallForRequests(MaterialId.Clay, bootReqs, ignoreOtherMaterialCaps: true);
                                        if (bootShortfall > Epsilon)
                                        {
                                            double deferRate = Math.Max(0.05, 1.0 - Math.Exp(-Math.Max(0.0, n.DiscountRatePerYear) * years));
                                            double minRequiredBootNet = deferRate * bestNetBenefit;
                                            ExpeditionPlan bootBestPlan = null;
                                            double bootBestNet = double.NegativeInfinity;
                                            double bootBestYield = double.NegativeInfinity;
                                            double bootBestEffDist = double.PositiveInfinity;
                                            double bootFoodCost = 0, bootIdle = 0, bootDev = 0, bootBusy = 0, bootDiscVal = 0;

                                            for (int ci = 0; ci < candidates.Count; ci++)
                                            {
                                                var cand = candidates[ci];
                                                if (cand.Site.Material != MaterialId.Clay) continue;
                                                double routeYield = ExpeditionEconomy.FullCapacityYieldPerCrewYear(w, c, MaterialId.Clay, cand.Route);
                                                if (!(localClayRate > Epsilon) || routeYield < 0.15 * localClayRate) continue;

                                                var candPlan = OptimizeCrewPlan(cand, maxAutoCrew, bootShortfall, bootReqs, 0.5, ignoreOtherMaterialCaps: true, out double discVal);
                                                if (candPlan == null) continue;
                                                double netBenefit = EvaluatePlanNetBenefit(candPlan, discVal,
                                                    out double fCost, out double iCrew, out double dCrew, out double bCrew);
                                                if (!(netBenefit > minRequiredBootNet + 1e-9)) continue;

                                                double actualYield = candPlan.PlannedDelivered / Math.Max(Epsilon, candPlan.Crew * years);
                                                bool better = bootBestPlan == null
                                                    || netBenefit > bootBestNet + 1e-9
                                                    || (Math.Abs(netBenefit - bootBestNet) <= 1e-9 && (actualYield > bootBestYield + 1e-9
                                                        || (Math.Abs(actualYield - bootBestYield) <= 1e-9 && (cand.Route.EffectiveDistance < bootBestEffDist - 1e-9
                                                            || (Math.Abs(cand.Route.EffectiveDistance - bootBestEffDist) <= 1e-9 && (cand.Site.Tile < bootBestPlan.Tile
                                                                || (cand.Site.Tile == bootBestPlan.Tile && string.Compare(cand.Site.Source, bootBestPlan.SourceId, StringComparison.Ordinal) < 0)))))));
                                                if (better)
                                                {
                                                    bootBestPlan = candPlan;
                                                    bootBestNet = netBenefit;
                                                    bootBestYield = actualYield;
                                                    bootBestEffDist = cand.Route.EffectiveDistance;
                                                    bootFoodCost = fCost;
                                                    bootIdle = iCrew;
                                                    bootDev = dCrew;
                                                    bootBusy = bCrew;
                                                    bootDiscVal = discVal;
                                                }
                                            }
                                            if (bootBestPlan != null)
                                            {
                                                fallbackPlan = bestAutoPlan;
                                                fallbackFoodCost = bestFoodCost;
                                                fallbackIdleCrew = bestIdleCrew;
                                                fallbackDevCrew = bestDevCrew;
                                                fallbackPcrBusyCrew = bestPcrBusyCrew;

                                                bestAutoPlan = bootBestPlan;
                                                bestNetBenefit = bootBestNet;
                                                bestActualYield = bootBestYield;
                                                bestEffDist = bootBestEffDist;
                                                bestFoodCost = bootFoodCost;
                                                bestIdleCrew = bootIdle;
                                                bestDevCrew = bootDev;
                                                bestPcrBusyCrew = bootBusy;
                                                bestIsBootstrap = true;
                                                bestBootstrapDiscountedVal = bootDiscVal;
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        bool TryVerifyPass2(ExpeditionPlan plan, double planFoodCost, double planIdleCrew, double planDevCrew, double planPcrBusyCrew,
                            bool planIsBootstrap, double planBootstrapDiscountedVal, out PhaseResult verifiedPhase)
                        {
                            verifiedPhase = default;
                            if (plan == null || plan.Crew <= 0) return false;
                            var alloc2 = ClonePrePhaseAllocation(alloc);
                            var res2 = ExecutePhase(alloc2, plan, recordKernelCounters: false);

                            // Pass 2 realized verification gate: survival food, Protected clothing non-degradation, KernelSplit person-years, positive PCR craft unlock (or non-degrading prerequisite bootstrap) + net economic gain.
                            bool survivalOk = string.IsNullOrEmpty(res2.Alloc.FoodUnmet);
                            double protCloth1 = res1.Alloc.Requests.Where(q => q.Class == ServiceClass.Protected && q.Service == "clothing").Sum(q => q.Granted);
                            double protCloth2 = res2.Alloc.Requests.Where(q => q.Class == ServiceClass.Protected && q.Service == "clothing").Sum(q => q.Granted);
                            bool protClothOk = protCloth2 + 1e-6 >= protCloth1;
                            bool kernelOk = true;
                            if (res1.Alloc.ElderAction != null && res2.Alloc.ElderAction != null && res1.Alloc.ElderAction.PersonYears > Epsilon)
                                kernelOk = res2.Alloc.ElderAction.PersonYears >= res1.Alloc.ElderAction.PersonYears * (1.0 - SplitTolerance(cfg)) - 1e-6;

                            if (!(survivalOk && protClothOk && kernelOk)) return false;

                            SumPcrChannels(res2.Alloc, out double pcrCloth2, out double pcrShelter2, out double pcrPots2,
                                out double pcrFarm2, out double pcrHerd2, out double pcrFish2, out double pcrMaint2);
                            double reserveFood1 = res1.ReserveFoodRequests.Sum(q => q.Granted * q.Bundle.FoodService);
                            double reserveFood2 = res2.ReserveFoodRequests.Sum(q => q.Granted * q.Bundle.FoodService);
                            double devPersons2 = res2.Alloc.Requests.Where(q => q.Class == ServiceClass.Development && q.Bundle != null).Sum(q => q.Granted * q.Bundle.RoleYears.Values.Sum()) / Math.Max(Epsilon, years);
                            double displacedDevCrew = Math.Min(planDevCrew + planPcrBusyCrew, Math.Max(0, devWorkers1 - devPersons2));
                            double pass2Cost = planFoodCost + (planIdleCrew * idleLaborRate + displacedDevCrew * devLaborRate + planPcrBusyCrew * busyLaborRate) * years;

                            double realizedVal = 0;
                            realizedVal += NeedCurveDelta(clothingV, openClothStock + pcrCloth1, clothingNeedRef, pcrCloth2 - pcrCloth1);
                            realizedVal += NeedCurveDelta(housingPerPersonV, openShelterPeople + pcrShelter1, shelterNeedRef, pcrShelter2 - pcrShelter1);
                            realizedVal += NeedCurveDelta(potV, openRetainedPots + pcrPots1, potTargetRef, pcrPots2 - pcrPots1);
                            realizedVal += (pcrFarm2 - pcrFarm1) * ClaimValuation.FarmToolSavedYears(n) * 0.5 * wFull;
                            realizedVal += (pcrHerd2 - pcrHerd1) * ClaimValuation.HerdingToolSavedYears(cfg) * 0.5 * wFull;
                            realizedVal += (pcrFish2 - pcrFish1) * ClaimValuation.FarmToolSavedYears(n) * 0.5 * wFull;
                            realizedVal += (pcrMaint2 - pcrMaint1) * 1.5 * wFull;
                            realizedVal += (reserveFood2 - reserveFood1) * n.FoodRiskWeight * vFood;

                            bool noPcrDegradation = (pcrCloth2 + 1e-6 >= pcrCloth1)
                                && (pcrShelter2 + 1e-6 >= pcrShelter1)
                                && (pcrPots2 + 1e-6 >= pcrPots1)
                                && (pcrFarm2 + 1e-6 >= pcrFarm1)
                                && (pcrHerd2 + 1e-6 >= pcrHerd1)
                                && (pcrFish2 + 1e-6 >= pcrFish1)
                                && (pcrMaint2 + 1e-6 >= pcrMaint1);

                            if (plan.Material == MaterialId.Copper)
                            {
                                double cuTools1 = res1.Alloc.Requests.Where(q => q.Good == CraftGood.CopperTools).Sum(q => q.Granted);
                                double cuTools2 = res2.Alloc.Requests.Where(q => q.Good == CraftGood.CopperTools).Sum(q => q.Granted);
                                double deltaCuTools = Math.Max(0, cuTools2 - cuTools1);
                                double cuSmelt1 = res1.Alloc.Ceilings.TryGetValue(CraftGood.CopperSmelting, out double cs1) ? cs1 : 0;
                                double cuSmelt2 = res2.Alloc.Ceilings.TryGetValue(CraftGood.CopperSmelting, out double cs2) ? cs2 : 0;
                                double deltaSmelt = Math.Max(0, cuSmelt2 - cuSmelt1);
                                double deltaSmelterBuild = Math.Max(0, (res2.SmelterBuild?.Granted ?? 0) - (res1.SmelterBuild?.Granted ?? 0));
                                realizedVal += deltaCuTools * copperToolSavedValue;
                                if (!planIsBootstrap)
                                {
                                    if (noPcrDegradation && (deltaCuTools > 1e-6 || deltaSmelt > 1e-6) && realizedVal > pass2Cost + Epsilon)
                                    {
                                        verifiedPhase = res2;
                                        return true;
                                    }
                                    return false;
                                }
                                if (noPcrDegradation && (deltaSmelterBuild > 1e-6 || deltaCuTools > 1e-6 || plan.PlannedDelivered > 1e-6)
                                    && (planBootstrapDiscountedVal + realizedVal) > pass2Cost + Epsilon)
                                {
                                    verifiedPhase = res2;
                                    return true;
                                }
                                return false;
                            }

                            if (!planIsBootstrap)
                            {
                                bool anyCraftUnlock = (pcrCloth2 - pcrCloth1 > 1e-6)
                                    || (pcrShelter2 - pcrShelter1 > 1e-6)
                                    || (pcrPots2 - pcrPots1 > 1e-6)
                                    || (pcrFarm2 - pcrFarm1 > 1e-6)
                                    || (pcrHerd2 - pcrHerd1 > 1e-6)
                                    || (pcrFish2 - pcrFish1 > 1e-6)
                                    || (pcrMaint2 - pcrMaint1 > 1e-6);
                                if (anyCraftUnlock && realizedVal > pass2Cost + Epsilon)
                                {
                                    verifiedPhase = res2;
                                    return true;
                                }
                                return false;
                            }

                            if (noPcrDegradation && (planBootstrapDiscountedVal + realizedVal) > pass2Cost + Epsilon)
                            {
                                verifiedPhase = res2;
                                return true;
                            }
                            return false;
                        }

                        if (bestAutoPlan != null && bestAutoPlan.Crew > 0)
                        {
                            if (TryVerifyPass2(bestAutoPlan, bestFoodCost, bestIdleCrew, bestDevCrew, bestPcrBusyCrew,
                                bestIsBootstrap, bestBootstrapDiscountedVal, out var verifiedPhase))
                            {
                                chosenPhase = verifiedPhase;
                            }
                            else if (fallbackPlan != null && fallbackPlan.Crew > 0
                                && TryVerifyPass2(fallbackPlan, fallbackFoodCost, fallbackIdleCrew, fallbackDevCrew, fallbackPcrBusyCrew,
                                    planIsBootstrap: false, planBootstrapDiscountedVal: 0, out var fallbackVerified))
                            {
                                chosenPhase = fallbackVerified;
                            }
                        }
                    }
                }
                CommitKernelCounters(chosenPhase);
            }

            alloc = chosenPhase.Alloc;
            allocation = alloc;
            double herdTarget = chosenPhase.HerdTarget;
            var herdDevelopment = chosenPhase.HerdDevelopment;
            var kilnBuild = chosenPhase.KilnBuild;
            var weirBuild = chosenPhase.WeirBuild;
            var smelterBuild = chosenPhase.SmelterBuild;
            double exportCopperOreTarget = chosenPhase.ExportCopperOreTarget;
            var weirInvestment = chosenPhase.WeirInvestment;
            var canalBuild = chosenPhase.CanalBuild;
            var canalUpkeep = chosenPhase.CanalUpkeep;
            var irrigationProject = chosenPhase.IrrigationProject;
            var civicBuild = chosenPhase.CivicBuild;
            var civicUpkeep = chosenPhase.CivicUpkeep;
            var sanitBuild = chosenPhase.SanitBuild;
            var sanitUpkeep = chosenPhase.SanitUpkeep;
            var fortBuild = chosenPhase.FortBuild;
            var fortDirectiveCont = chosenPhase.FortDirectiveCont;
            var fortUpkeep = chosenPhase.FortUpkeep;
            bool fortUpgradeToTier2 = chosenPhase.FortUpgradeToTier2;
            bool protectedSplit = chosenPhase.ProtectedSplit;
            double protectedClothingUnits = chosenPhase.ProtectedClothingUnits;

            // ---- Compile the intent ----
            if (warfareEnabled && alloc.Staff.TryGetValue(WorkforceRoles.Retinue, out int compiledRetinue))
            {
                int staffedStewards = alloc.Staff.TryGetValue(WorkforceRoles.Steward, out int st) ? st : 0;
                int allowedRetinue = Math.Min(maxRetinue, c.Captives > 0 ? Math.Max(0, freeResidents - staffedStewards) : freeResidents);
                if (compiledRetinue > allowedRetinue)
                {
                    if (allowedRetinue > 0) alloc.Staff[WorkforceRoles.Retinue] = allowedRetinue;
                    else alloc.Staff.Remove(WorkforceRoles.Retinue);
                }
            }
            var intent = e;
            intent.Labor = new EconomicLaborPlan();
            if (herders > 0) intent.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.Herder, Population = herders });
            if (farmers > 0) intent.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.Farmer, Population = farmers });
            if (fishers > 0) intent.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.Fisher, Population = fishers });
            foreach (var p in alloc.Staff.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                var existing = intent.Assignments.FirstOrDefault(a => a.Role == p.Key);
                if (existing != null) existing.Population += p.Value; else intent.Assignments.Add(new PopulationAssignment { Role = p.Key, Population = p.Value });
            }
            intent.Assignments = intent.Assignments.Where(a => a.Population > 0).OrderBy(a => a.Role, StringComparer.Ordinal).ToList();
            int nonGatherers = intent.Assignments.Sum(a => a.Population);
            intent.Labor.MaterialGatherers = Math.Min(Math.Max(0, residents - nonGatherers), alloc.MaterialGatherers);
            intent.Labor.EquipmentTarget = Math.Min(residents, alloc.Staff.Where(p => !WorkforceRoles.Extractors.Contains(p.Key) && p.Key != WorkforceRoles.Herder && p.Key != WorkforceRoles.Farmer && p.Key != WorkforceRoles.Steward && p.Key != WorkforceRoles.Retinue).Sum(p => p.Value));
            // Build farmers are the field-expansion staff, on top of the operating farmers.
            // Plough reserve/growth harvest Farmers remain operating Farmers, not expansion.
            int staffedFarmers = alloc.Staff.TryGetValue(WorkforceRoles.Farmer, out int builders) ? builders : 0;
            double expansionFarmerYears = alloc.Requests
                .Where(q => q.Service == "field expansion" && q.Bundle != null &&
                    q.Bundle.RoleYears.TryGetValue(WorkforceRoles.Farmer, out double ry) && ry > 0)
                .Sum(q => q.Granted * q.Bundle.RoleYears[WorkforceRoles.Farmer]);
            double harvestFarmerYears = alloc.Requests
                .Where(q => (q.Service == "food reserve harvest" || q.Service == "food growth harvest" || q.Service == "tribute food harvest") &&
                    q.Bundle != null && q.Bundle.RoleYears.TryGetValue(WorkforceRoles.Farmer, out double ry) && ry > 0)
                .Sum(q => q.Granted * q.Bundle.RoleYears[WorkforceRoles.Farmer]);
            double expansionFarmers = expansionFarmerYears > Epsilon ? expansionFarmerYears / Math.Max(Epsilon, years) : 0;
            double harvestFarmers = harvestFarmerYears > Epsilon ? harvestFarmerYears / Math.Max(Epsilon, years) : 0;
            intent.Labor.ExpansionFarmers = harvestFarmerYears > Epsilon
                ? Math.Min(Math.Max(0, staffedFarmers - harvestFarmers), Math.Max(0, expansionFarmers))
                : staffedFarmers;
            // The herd is held at what the staffed herders manage, within the policy's target; breeding is capped to it.
            if (herdTarget >= 0)
            {
                int staffedHerders = intent.Assignments.Where(a => a.Role == WorkforceRoles.Herder).Sum(a => a.Population);
                double authorized = herdTarget +
                    herdDevelopment.Sum(q => q.Granted);
                authorized = Math.Min(authorized, portfolio.HGrowthCeiling);
                int target = (int)Math.Floor(Math.Min(authorized,
                    HerdingTooling.AnimalsManagedBy(w, c, years, staffedHerders)) + Epsilon);
                intent.HerdTargetSet = true; intent.HerdTarget = Math.Max(0, target);
                intent.ManagedBreedingIntensity = HerdLabour.CapBreeding(w, c, intent.ManagedBreedingIntensity, intent.HerdTarget, years);
            }
            // Trade's labour price (Addendum A §A2), lagged like the Value planner's: the value of a spare resident's
            // gathering. The marginal-bundle price under binding labour is a later slice.
            if (cfg.TradeEnabled)
            {
                double w0 = Math.Max(0, ExpansionValuation.FoodValue(cfg, c)) * cfg.GatherPerPerson * perYear;
                if (w0 > 0 && !double.IsInfinity(w0)) { intent.Labor.LabourPriceSet = true; intent.Labor.LabourPrice = w0; }
            }
            // Production order: toolmaking, then continuity and recovery goods with intermediates before their consumers.
            var order = chalcolithic
                ? new List<CraftGood> { CraftGood.CopperSmelting, CraftGood.CopperTools, CraftGood.Tools, CraftGood.HandTools }
                : new List<CraftGood> { CraftGood.Tools, CraftGood.HandTools };
            foreach (var q in alloc.Requests.OrderBy(q => q.Class))
            {
                if (q.Bundle == null) continue;
                if (!q.Good.HasValue) continue;
                foreach (var g in new[] { CraftGood.AnimalFabric, CraftGood.HousingMaterial, q.Good.Value })
                    if (q.Bundle.Outputs.ContainsKey(g) && !order.Contains(g)) order.Add(g);
            }
            foreach (var r in recipes) if (!order.Contains(r.Good)) order.Add(r.Good);
            foreach (var r in recipes) if (!alloc.Ceilings.ContainsKey(r.Good)) alloc.Ceilings[r.Good] = 0;
            production = new ProductionOrder(order.ToArray(), alloc.Ceilings);
            production.KilnConstruction = kilnBuild?.Granted ?? 0;
            production.WeirConstruction = weirBuild?.Granted ?? 0; production.WeirTile = weirInvestment.Tile;
            if (chalcolithic)
            {
                production.SmelterConstruction = smelterBuild?.Granted ?? 0;
                production.ExportCopperOreTarget = exportCopperOreTarget;
            }
            if (warfareEnabled)
            {
                double fortBuiltGranted = (fortBuild?.Granted ?? 0) + (fortDirectiveCont?.Granted ?? 0);
                production.FortificationConstruction = fortBuiltGranted;
                production.FortificationMaintenance = fortUpkeep?.Granted ?? 0;
                production.FortificationUpgradeToTier2 = fortUpgradeToTier2
                    && fortBuiltGranted > Epsilon
                    && (fortTierOpen == 0 || fortBuiltGranted >= 0.50 * fortCapitalOpen - Epsilon);
            }
            if (politiesEnabled)
                production.CorveeWorkers = chosenPhase.CorveeWorkers;
            if ((canalBuild?.Granted ?? 0) > Epsilon || (canalUpkeep?.Granted ?? 0) > Epsilon)
                production.Irrigation = new IrrigationOrder { Project = irrigationProject,
                    Construction = canalBuild?.Granted ?? 0, Upkeep = canalUpkeep?.Granted ?? 0 };
            if ((civicBuild?.Granted ?? 0) > Epsilon || (civicUpkeep?.Granted ?? 0) > Epsilon)
                production.Civic = new CivicOrder {
                    Construction = civicBuild?.Granted ?? 0, Upkeep = civicUpkeep?.Granted ?? 0 };
            if ((sanitBuild?.Granted ?? 0) > Epsilon || (sanitUpkeep?.Granted ?? 0) > Epsilon)
                production.Sanitation = new CivicOrder {
                    Construction = sanitBuild?.Granted ?? 0, Upkeep = sanitUpkeep?.Granted ?? 0 };
            if (protectedSplit && protectedClothingUnits >= 0)
                production.ProtectedClothingUnits = alloc.Requests.Where(q => q.Service == "clothing" && q.Class == ServiceClass.Protected).Sum(q => q.Granted);
            foreach (var request in alloc.Requests) request.GrantedBeforeProduction = request.Granted;
            alloc.InformationNeeds = ExpeditionEconomy.Enabled(w)
                ? ExpeditionEconomy.ComputeInformationNeeds(w, c, alloc, d, index)
                : Array.Empty<InformationNeed>();
            return intent;
        }

        private static bool Uses(Bundle b, string binding)
        {
            if (b == null) return false;
            switch (binding)
            {
                case "plant feedstock": return b.Plant > 0;
                case "animal feedstock": return b.Animal > 0;
                case "food room": return b.Plant + b.Animal + b.FoodService > 0;
                case "fabric": return b.Fabric > 0;
                case "housing material": return b.Material > 0;
                case "material Stone": return b.Stone > 0;
                case "material Clay": return b.Clay > 0 || b.Construction > 0;
                case "material Wood": return b.Wood > 0 || b.Construction > 0;
                case "material Copper": return b.CopperOre > 0;
                case "smelter capacity": return b.Outputs.TryGetValue(CraftGood.CopperSmelting, out double s) && s > 0;
                case "copper ingots": return b.CopperIngots > 0;
                case "retinue cap": return b.RoleYears.ContainsKey(WorkforceRoles.Retinue) || b.RoleYears.ContainsKey(WorkforceRoles.Steward);
                case "austerity defense cap": return true;
                default: return true;
            }
        }

        // Removes the lowest-class granted work, last request first, until the compiled staffing fits.
        private static void TrimToBudget(Allocation a, double budget, double needed, double years, Func<Request, double> extraExtractionPersons = null, string corveeCreditRole = null, double corveeCreditYears = 0)
        {
            foreach (var q in a.Requests.Where(q => !q.Frozen && q.Bundle != null &&
                q.Granted > Epsilon).OrderByDescending(q => q.Class)
                .ThenBy(q => q.Class == ServiceClass.Development
                    ? q.PriorityScore : double.PositiveInfinity)
                .ThenByDescending(q => a.Requests.IndexOf(q)))
            {
                if (needed <= budget + Epsilon) break;
                double extra = extraExtractionPersons != null ? extraExtractionPersons(q) : 0;
                double priorGranted = q.Granted;
                foreach (var g in q.Bundle.Outputs) if (a.Ceilings.ContainsKey(g.Key)) a.Ceilings[g.Key] = Math.Max(0, a.Ceilings[g.Key] - g.Value * priorGranted);
                q.Granted = 0; q.Unmet = "integer staffing";
                if (extra > Epsilon) needed = Math.Max(0, needed - extra);
                // Release only the integer workers genuinely freed after accounting for other
                // remaining requests sharing the same role (e.g., Farmer harvest + expansion).
                foreach (var role in q.Bundle.RoleYears)
                    if (a.Staff.TryGetValue(role.Key, out int s) && s > 0)
                    {
                        double remainingRoleYears = a.Requests
                            .Where(r => !r.Frozen && r.Bundle != null && r.Granted > Epsilon && r.Bundle.RoleYears.ContainsKey(role.Key))
                            .Sum(r => r.Granted * r.Bundle.RoleYears[role.Key]);
                        if (corveeCreditYears > Epsilon && role.Key == corveeCreditRole)
                            remainingRoleYears = Math.Max(0, remainingRoleYears - corveeCreditYears);
                        int neededAfter = remainingRoleYears > Epsilon
                            ? (int)Math.Ceiling(remainingRoleYears / Math.Max(Epsilon, years) - Epsilon) : 0;
                        int release = Math.Max(0, s - neededAfter);
                        if (release > 0)
                        {
                            a.Staff[role.Key] = s - release; needed -= release;
                            if (a.Staff[role.Key] == 0) a.Staff.Remove(role.Key);
                        }
                    }
            }
        }
    }
}
