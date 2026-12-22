using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    public static class NeolithicCapabilities
    {
        // Crafting eligibility follows the feature + Watercraft gate; a nearby
        // legal ground is a separate resident-harvest capability.
        public static bool FeatureFishingEnabled(WorldState world, Camp camp)
            => FishingEconomy.FeatureEnabled(world, camp);

        public static bool ResidentFishingEnabled(WorldState world, Camp camp)
            => FeatureFishingEnabled(world, camp) && FishingEconomy.HasLegalSource(world, camp);
    }

    /// <summary>
    /// Shared conversions for food stocks whose target is a physical duration.
    /// Actual turn consumption still uses the captured TurnHorizon intervals.
    /// </summary>
    public static class PhysicalFoodTimebase
    {
        public static double DailyPerPerson(WorldState world)
            => world.Config.Consumption / world.Config.BaseDays;

        public static double StockForYears(WorldState world, double population, double years)
        {
            var config = world.Config;
            double referenceTurns = Math.Max(0, years) / config.Neolithic.ReferenceTurnYears;
            // Keep the established multiplication order at the shipped 20-year
            // settings so receipts remain numerically identical to the old rule.
            return StockForReferenceHorizon(world, population, referenceTurns);
        }

        public static double StockForReferenceHorizon(WorldState world, double population, double referenceTurns)
        {
            var config = world.Config;
            double referenceIntervals = config.Neolithic.ReferenceTurnYears * config.DaysPerYear / config.BaseDays;
            return Math.Max(0, population) * config.Consumption * referenceIntervals * Math.Max(0, referenceTurns);
        }

        public static double NaturalStorageYears(WorldState world, int tile)
            => TurnResolver.StorageGenerations(world, tile) * world.Config.Neolithic.ReferenceTurnYears;
    }

    public static class NeolithicTech
    {
        public const string Toolmaking = "Toolmaking", Pottery = "Pottery", Weaving = "Weaving", Carpentry = "Carpentry", Construction = "Construction";
        public const string KilnFiring = "KilnFiring", Plough = "Plough", Irrigation = "Irrigation", Sailing = "Sailing", WheelAndAxle = "WheelAndAxle", CopperWorking = "CopperWorking";
        public static readonly string[] FirstTier = { Toolmaking, Pottery, Weaving, Carpentry, Construction };
        public const string FoodPreservation = "FoodPreservation";
        public static readonly string[] SecondTier = { KilnFiring, Plough, Irrigation, Sailing, SubsistenceTechnology.Netmaking, SubsistenceTechnology.Dairying, WeirEconomy.Technology, FoodPreservation };
        public static readonly string[] Convergence = { WheelAndAxle, CopperWorking };
    }
    // Append new values so existing saved/history enum ordinals remain stable.
    public enum CraftGood { HandTools, Pots, Cloth, FarmTools, Housing, Tools, AnimalFabric, LightHousing, HerdingTools, HousingMaterial, FishingTools, CanalConstruction, CanalMaintenance, CivicConstruction, CivicMaintenance, SanitationConstruction, SanitationMaintenance, KilnConstruction, KilnPots, WeirConstruction, SmelterConstruction, CopperSmelting, CopperTools, FortificationConstruction, FortificationMaintenance, CopperWeapons }
    public sealed class CraftRecipe
    {
        public CraftGood Good;
        public string Specialist, Track;
        public double Rate, Stone, Clay, Wood, PlantFood, AnimalFood, AnimalFabric, ConstructionMaterial, HousingMaterial, CopperOre, CopperIngots;
        public bool Equipment, SpecialistOnly, HusbandryOnly, AgricultureOnly, AgricultureOrFishing, FishingOnly;
    }
    [Serializable]
    public sealed class ProductionReceipt
    {
        public int Camp;
        public CraftGood Good;
        public string Role;
        public double Output, WorkerIntervals, Stone, Clay, Wood, PlantFood, EquipmentWorkerIntervals;
        [System.Runtime.Serialization.OptionalField] public double HandToolsConsumed, ToolsConsumed, CopperToolsConsumed;
        [System.Runtime.Serialization.OptionalField] public double AnimalFood, AnimalFabric;
        // Portable Housing Material consumed by a Housing assembly receipt.
        [System.Runtime.Serialization.OptionalField] public double HousingMaterial;
        [System.Runtime.Serialization.OptionalField] public double CopperOre, CopperIngots, CopperIngotsRecovered;
    }
    // Opt-in, transient explanation of one production attempt. It is populated
    // only with ResolutionMetrics.CaptureCraftWorkDiagnostics and never saved.
    public sealed class ProductionLimitDiagnostic
    {
        public int Camp;
        public CraftGood Good;
        public string Role;
        public double Requested, LaborToolLimit, MaterialLimit, FoodLimit, DependencyLimit, StorageLimit;
        public double OpeningPlantFood, OpeningAnimalFood, StorageRoomUnits;
        public double OpeningStone, OpeningClay, OpeningWood;
    }
    public sealed class ManufacturingFoodPlan
    {
        public double PlantFood, AnimalFood;
        public double Total => PlantFood + AnimalFood;
    }
    public sealed class ToolCoverageBudget
    {
        private static readonly int[] HighFirst = { 2, 1, 0 };
        private static readonly int[] LowFirst = { 0, 1, 2 };
        // Hand and regular tools are consumable output capacity. Under Chalcolithic,
        // CopperTools also use consumable output capacity with targeted multipliers;
        // legacy worlds retain the pre-Slice-A worker-coverage hook bit-for-bit.
        private readonly double[] remaining, housingMultipliers, consumed;
        private readonly bool chalcolithic;
        private readonly double outputsPerCopper, copperBuilderMultiplier, copperCraftMultiplier;
        // Equipment outputs one Hand Tool or one Regular Tool covers.
        public const double OutputsPerHandTool = 1, OutputsPerTool = 4;
        public double Remaining => remaining[0] + remaining[1] + remaining[2];
        public double HandToolsConsumed => consumed[0];
        public double ToolsConsumed => consumed[1];
        public double CopperToolsConsumed => consumed[2];
        public ToolCoverageBudget(WorldState w, Camp c, double intervals, double limit = double.PositiveInfinity)
        {
            var n = w.Config.Neolithic;
            if (CopperEconomy.Enabled(w.Config))
            {
                var ch = w.Config.Chalcolithic;
                chalcolithic = true;
                outputsPerCopper = CopperEconomy.OutputsPerCopperTool(w, c);
                copperBuilderMultiplier = ch.CopperBuilderMultiplier;
                copperCraftMultiplier = ch.CopperCraftMultiplier;
                remaining = new[] { Math.Max(0, c.Inventory.HandTools), Math.Max(0, c.Inventory.Tools) * OutputsPerTool, Math.Max(0, c.Inventory.CopperTools) * outputsPerCopper };
                consumed = new double[3];
                housingMultipliers = new[] { n.HandToolsHousingMultiplier, n.ImprovedToolsHousingMultiplier, ch.CopperBuilderMultiplier };
            }
            else
            {
                chalcolithic = false;
                outputsPerCopper = 0;
                copperBuilderMultiplier = n.CopperToolsHousingMultiplier;
                copperCraftMultiplier = 1;
                remaining = new[] { c.Inventory.HandTools, c.Inventory.Tools * OutputsPerTool, c.People.HasTech(NeolithicTech.CopperWorking) ? c.Inventory.CopperTools * intervals / n.ToolCoveragePerWorker : 0 }.ToArray();
                consumed = new double[3];
                // The old argument was a worker-time ceiling.  Physical inventory is
                // now the authoritative budget; callers keep the argument only for
                // source compatibility and it must not reintroduce worker-count wear.
                housingMultipliers = new[] { n.HandToolsHousingMultiplier, n.ImprovedToolsHousingMultiplier, n.CopperToolsHousingMultiplier };
            }
        }
        // A budget over explicit remaining capacities (Hand Tool outputs, Regular Tool outputs, Copper worker time), for pure estimators
        // that price work a camp does not yet own (Fission.DaughterShelter). Same grade multipliers and waterfall as the camp form.
        internal ToolCoverageBudget(NeolithicConfig n, double handOutputs, double toolOutputs, double copperWorkerTime)
        {
            chalcolithic = false;
            outputsPerCopper = 0;
            copperBuilderMultiplier = n.CopperToolsHousingMultiplier;
            copperCraftMultiplier = 1;
            remaining = new[] { Math.Max(0, handOutputs), Math.Max(0, toolOutputs), Math.Max(0, copperWorkerTime) };
            consumed = new double[3];
            housingMultipliers = new[] { n.HandToolsHousingMultiplier, n.ImprovedToolsHousingMultiplier, n.CopperToolsHousingMultiplier };
        }
        // Chalcolithic pure-estimator form where copperOutputs are consumable output units (Fission.DaughterShelter).
        internal ToolCoverageBudget(SimulationConfig cfg, double handOutputs, double toolOutputs, double copperOutputs, double outputsPerCopperTool)
        {
            var n = cfg.Neolithic;
            chalcolithic = CopperEconomy.Enabled(cfg);
            outputsPerCopper = Math.Max(1e-12, outputsPerCopperTool);
            copperBuilderMultiplier = chalcolithic ? cfg.Chalcolithic.CopperBuilderMultiplier : n.CopperToolsHousingMultiplier;
            copperCraftMultiplier = chalcolithic ? cfg.Chalcolithic.CopperCraftMultiplier : 1;
            remaining = new[] { Math.Max(0, handOutputs), Math.Max(0, toolOutputs), Math.Max(0, copperOutputs) };
            consumed = new double[3];
            housingMultipliers = new[] { n.HandToolsHousingMultiplier, n.ImprovedToolsHousingMultiplier, copperBuilderMultiplier };
        }
        public ToolCoverageBudget(WorldState w, Camp c, TurnHorizon horizon, double limit = double.PositiveInfinity)
            : this(w, c, horizon.ReferenceIntervals, limit) { }
        // Toolmaking is a non-equipment input to the same turn's aggregate
        // manufacturing balance. Credit only realized output; Spend later debits
        // the shared capacity ledger and the camp's physical inventory.
        public void Credit(CraftGood good, double output)
        {
            if (output <= 0) return;
            if (good == CraftGood.HandTools) remaining[0] += output;
            else if (good == CraftGood.Tools) remaining[1] += output * OutputsPerTool;
            else if (chalcolithic && good == CraftGood.CopperTools) remaining[2] += output * outputsPerCopper;
        }
        internal void SyncCopperTools(double inventoryCopperTools)
        {
            if (!chalcolithic) return;
            remaining[2] = Math.Max(0, inventoryCopperTools) * outputsPerCopper;
        }
        internal void DebitCopperTools(double wornTools)
        {
            if (!chalcolithic || !(wornTools > 0)) return;
            remaining[2] = Math.Max(0, remaining[2] - wornTools * outputsPerCopper);
        }
        // Housing Material and the assembly steps share the Builder tool multiplier.
        internal static bool IsHousingWork(CraftGood good) => good == CraftGood.Housing || good == CraftGood.LightHousing || good == CraftGood.HousingMaterial;
        private double GradeMultiplier(CraftGood good, int grade)
        {
            if (!chalcolithic) return IsHousingWork(good) ? housingMultipliers[grade] : 1;
            if (grade == 2)
                return CopperEconomy.IsBuilderConstructionWork(good) ? copperBuilderMultiplier
                    : CopperEconomy.IsCopperCraftWork(good) ? copperCraftMultiplier : 1.0;
            return IsHousingWork(good) ? housingMultipliers[grade] : 1.0;
        }
        private int[] WaterfallOrder(CraftGood good)
        {
            if (!chalcolithic) return IsHousingWork(good) ? HighFirst : LowFirst;
            return GradeMultiplier(good, 2) > 1.0 || IsHousingWork(good) ? HighFirst : LowFirst;
        }
        // Pure: the worker time Spend would charge for `output`, without debiting
        // tools. Housing Material takes the time its assembly step would take.
        public double Time(CraftGood good, double rate, double output)
        {
            double used = 0; output = Math.Max(0, output);
            foreach (int grade in WaterfallOrder(good))
            {
                double multiplier = GradeMultiplier(good, grade);
                if (multiplier <= 0 || output <= 0) continue;
                double covered = !chalcolithic && grade == 2 ? Math.Min(remaining[grade] * rate * multiplier, output) : Math.Min(remaining[grade], output);
                used += covered / (rate * multiplier); output -= covered;
            }
            return used;
        }
        public double Capacity(CraftGood good, double rate, double labor)
        {
            double output = 0;
            foreach (int grade in WaterfallOrder(good))
            {
                double multiplier = GradeMultiplier(good, grade);
                if (multiplier <= 0) continue;
                double time;
                if (!chalcolithic && grade == 2)
                {
                    time = Math.Min(remaining[grade], labor);
                    output += time * rate * multiplier;
                }
                else
                {
                    double amount = Math.Min(remaining[grade], labor * rate * multiplier);
                    output += amount;
                    time = amount <= 0 ? 0 : amount / (rate * multiplier);
                }
                labor -= time;
            }
            return output;
        }
        // Non-equipment Housing Material under shared housing+infrastructure orders
        // uses the remaining-weighted Builder tool-grade multiplier without capping
        // output to the assembly step's remaining consumable tool-output count.
        internal double HousingMaterialMultiplier()
        {
            double weighted = 0, total = 0;
            for (int grade = 0; grade < 3; grade++)
            {
                double r = Math.Max(0, remaining[grade]);
                if (r > 1e-12 && housingMultipliers[grade] > 0)
                {
                    weighted += r * housingMultipliers[grade];
                    total += r;
                }
            }
            return total > 1e-12 ? weighted / total : 0;
        }
        public double HousingMaterialCapacity(double rate, double labor)
        {
            double m = HousingMaterialMultiplier();
            return m > 0 && rate > 0 && labor > 0 ? labor * rate * m : 0;
        }
        public double HousingMaterialTime(double rate, double output)
        {
            double m = HousingMaterialMultiplier();
            return m > 0 && rate > 0 && output > 0 ? output / (rate * m) : 0;
        }
        public double Spend(CraftGood good, double rate, double output)
        {
            double used = 0;
            foreach (int grade in WaterfallOrder(good))
            {
                double multiplier = GradeMultiplier(good, grade);
                if (multiplier <= 0) continue;
                if (!chalcolithic && grade == 2)
                {
                    double time = Math.Min(remaining[grade], Math.Max(0, output) / (rate * multiplier));
                    remaining[grade] = Math.Max(0, remaining[grade] - time); output -= time * rate * multiplier; used += time;
                }
                else
                {
                    double units = Math.Min(remaining[grade], Math.Max(0, output));
                    remaining[grade] = Math.Max(0, remaining[grade] - units); output -= units;
                    double perTool = grade == 0 ? OutputsPerHandTool : grade == 1 ? OutputsPerTool : outputsPerCopper;
                    consumed[grade] += perTool > 0 ? units / perTool : 0;
                    used += units / (rate * multiplier);
                }
            }
            return used;
        }
    }
    public sealed class HerdingManagementPlan
    {
        public int Herders;
        public double Animals, HerderYears, CoveredHerderYears, Capacity, Fulfillment, ToolsConsumed;
        public double ToolServiceDemandYears, ToolServiceSupplyYears, ToolCoverage;
    }
    public static class HerdingTooling
    {
        public static double DomesticAnimals(WorldState w, Camp c)
        {
            // Integer counts sum exactly in any order; this runs inside planner loops.
            int animals = 0;
            foreach (var h in w.Herds)
                if (h.DomesticCamp == c.Id && h.Animals > 0) animals = checked(animals + h.Animals);
            return animals;
        }
        public static int RequiredHerders(WorldState w, Camp c, double years) => RequiredHerdersFor(w, c, years, DomesticAnimals(w, c));
        // The same requirement for a hypothetical herd size (the planner's grown-herd forecast). Pure.
        internal static int RequiredHerdersFor(WorldState w, Camp c, double years, double animals)
        {
            if (animals <= 0 || years <= 0) return 0;
            var n = w.Config.Neolithic;
            double availableCoveredHerders = Math.Max(0, c.Inventory.HerdingTools) * n.HerdingToolCoverageYearsPerUnit / years;
            double covered = Math.Min(availableCoveredHerders, animals / n.StoneHerdingToolAnimalsPerHerder);
            double requiredHerders = covered + Math.Max(0, animals - covered * n.StoneHerdingToolAnimalsPerHerder) / Math.Max(1e-12, w.Config.AnimalsPerHerder);
            requiredHerders /= Math.Max(1e-12,SubsistenceTechnology.HerdWorkFraction(w, c)*PastureEconomy.WorkFraction(c));
            return Math.Min(c.Population, Math.Max(0, (int)Math.Ceiling(requiredHerders - 1e-10)));
        }
        // Animals `herders` herders manage at full fulfilment (the inverse of RequiredHerdersFor for a herd at least that large): tool-covered
        // herders look after StoneHerdingToolAnimalsPerHerder animals each, the rest AnimalsPerHerder. Pure and O(1).
        internal static double AnimalsManagedBy(WorldState w, Camp c, double years, int herders)
        {
            if (herders <= 0 || years <= 0) return 0;
            var n = w.Config.Neolithic;
            double workingHerders = herders * SubsistenceTechnology.HerdWorkFraction(w, c)*PastureEconomy.WorkFraction(c);
            double coveredHerders = Math.Min(workingHerders, Math.Max(0, c.Inventory.HerdingTools) * n.HerdingToolCoverageYearsPerUnit / years);
            return coveredHerders * n.StoneHerdingToolAnimalsPerHerder + (workingHerders - coveredHerders) * w.Config.AnimalsPerHerder;
        }
        public static int RequiredHerders(WorldState w, Camp c, TurnHorizon horizon)
            => RequiredHerders(w, c, horizon.Years);
        public static HerdingManagementPlan Plan(WorldState w, Camp c, TurnHorizon horizon, int herders = -1)
            => Plan(w, c, horizon.Years, herders);
        public static HerdingManagementPlan Plan(WorldState w, Camp c, double years, int herders = -1, double animalsOverride = -1)
        {
            var n = w.Config.Neolithic;
            int assigned = herders < 0 ? c.Workforce.Assignments.Where(a => a.Role == WorkforceRoles.Herder).Sum(a => a.Population) : herders;
            double animals = animalsOverride >= 0 ? animalsOverride : DomesticAnimals(w, c), herderYears = Math.Max(0, assigned * years);
            // A tool provides a fixed number of herder-years over the whole
            // horizon. The ratio is average coverage, never a breakage date.
            double herdingWorkers = Math.Max(0, assigned) * SubsistenceTechnology.HerdWorkFraction(w, c)*PastureEconomy.WorkFraction(c);
            double serviceDemand = Math.Min(herdingWorkers, animals / n.StoneHerdingToolAnimalsPerHerder) * Math.Max(0, years);
            double serviceSupply = Math.Max(0, c.Inventory.HerdingTools) * n.HerdingToolCoverageYearsPerUnit;
            double coveredHerderYears = Math.Min(serviceDemand, serviceSupply);
            if (years <= 0) return new HerdingManagementPlan
            {
                Herders = assigned, Animals = animals, Capacity = animals, Fulfillment = 1,
                ToolServiceSupplyYears = serviceSupply, ToolCoverage = 1
            };
            double coveredHerders = coveredHerderYears / years;
            double uncoveredHerders = Math.Min(Math.Max(0, herdingWorkers - coveredHerders), Math.Max(0, animals - coveredHerders * n.StoneHerdingToolAnimalsPerHerder) / Math.Max(1e-12, w.Config.AnimalsPerHerder));
            double capacity = coveredHerders * n.StoneHerdingToolAnimalsPerHerder + uncoveredHerders * w.Config.AnimalsPerHerder;
            return new HerdingManagementPlan
            {
                Herders = assigned, Animals = animals, HerderYears = herderYears, CoveredHerderYears = coveredHerderYears,
                Capacity = capacity, Fulfillment = animals <= 0 ? 1 : Numbers.Clamp(capacity / animals, 0, 1),
                ToolsConsumed = coveredHerderYears / n.HerdingToolCoverageYearsPerUnit,
                ToolServiceDemandYears = serviceDemand, ToolServiceSupplyYears = serviceSupply,
                ToolCoverage = serviceDemand <= 0 ? 1 : coveredHerderYears / serviceDemand
            };
        }
    }
    public static class NeolithicProduction
    {
        public static readonly CraftGood[] InfrastructureGoods =
        {
            CraftGood.CanalConstruction, CraftGood.CanalMaintenance,
            CraftGood.CivicConstruction, CraftGood.CivicMaintenance,
            CraftGood.SanitationConstruction, CraftGood.SanitationMaintenance, CraftGood.KilnConstruction, CraftGood.WeirConstruction,
            CraftGood.SmelterConstruction,
            CraftGood.FortificationConstruction, CraftGood.FortificationMaintenance
        };
        public static bool IsInfrastructureGood(CraftGood good)
            => good == CraftGood.WeirConstruction || good == CraftGood.FortificationConstruction || good == CraftGood.FortificationMaintenance || KilnEconomy.Infrastructure(good) || CopperEconomy.Infrastructure(good) || IrrigationEconomy.InfrastructureGood(good) || CivicGovernance.IsCivicGood(good) || CivicGovernance.IsSanitationGood(good);
        internal static double InfrastructureDemand(ProductionOrder order, CraftGood good)
            => good == CraftGood.WeirConstruction ? order?.WeirConstruction ?? 0 : good == CraftGood.FortificationConstruction ? order?.FortificationConstruction ?? 0 : good == CraftGood.FortificationMaintenance ? order?.FortificationMaintenance ?? 0 : KilnEconomy.Infrastructure(good) ? order?.KilnConstruction ?? 0 : CopperEconomy.Infrastructure(good) ? order?.SmelterConstruction ?? 0 : IrrigationEconomy.InfrastructureGood(good) ? IrrigationEconomy.Demand(order, good)
                : CivicGovernance.IsCivicGood(good) || CivicGovernance.IsSanitationGood(good) ? CivicGovernance.Demand(order, good) : 0;
        internal static void SetInfrastructureDemand(ProductionOrder order, CraftGood good, double amount)
        {
            if (order == null) return;
            double value = Math.Max(0, amount);
            if (good == CraftGood.WeirConstruction) order.WeirConstruction = value;
            else if (good == CraftGood.KilnConstruction) order.KilnConstruction = value;
            else if (good == CraftGood.SmelterConstruction) order.SmelterConstruction = value;
            else if (good == CraftGood.FortificationConstruction) order.FortificationConstruction = value;
            else if (good == CraftGood.FortificationMaintenance) order.FortificationMaintenance = value;
            else if (good == CraftGood.CanalConstruction && order.Irrigation != null) order.Irrigation.Construction = value;
            else if (good == CraftGood.CanalMaintenance && order.Irrigation != null) order.Irrigation.Upkeep = value;
            else if (good == CraftGood.CivicConstruction && order.Civic != null) order.Civic.Construction = value;
            else if (good == CraftGood.CivicMaintenance && order.Civic != null) order.Civic.Upkeep = value;
            else if (good == CraftGood.SanitationConstruction && order.Sanitation != null) order.Sanitation.Construction = value;
            else if (good == CraftGood.SanitationMaintenance && order.Sanitation != null) order.Sanitation.Upkeep = value;
        }
        // A new segment includes its first operating period. Manufacturing demand
        // and the assembly recipe must price that same commissioning bundle.
        private static double CanalConstructionMaterials(SimulationConfig config)
            => config.Agriculture.CanalHousingMaterials + config.Agriculture.UpkeepHousingMaterials * config.TurnDays / config.DaysPerYear;

        public static CraftRecipe[] Recipes(SimulationConfig config)
        {
            var n = config.Neolithic;
            var recipes = new[] {
                new CraftRecipe { Good = CraftGood.HandTools, Specialist = WorkforceRoles.Toolmaker, Track = NeolithicTech.Toolmaking, Rate = n.HandToolsOutput, Stone = n.StonePerHandTool },
                new CraftRecipe { Good = CraftGood.Pots, Specialist = WorkforceRoles.Potter, Track = NeolithicTech.Pottery, Rate = n.PotsOutput, Clay = n.ClayPerPot, Equipment = true },
                new CraftRecipe { Good = CraftGood.Cloth, Specialist = WorkforceRoles.Weaver, Track = NeolithicTech.Weaving, Rate = n.WeaverFabricOutputPerBaseDays, PlantFood = n.PlantFoodPerFabricUnit, Equipment = true, AgricultureOrFishing = true },
                new CraftRecipe { Good = CraftGood.FarmTools, Specialist = WorkforceRoles.Carpenter, Track = NeolithicTech.Carpentry, Rate = n.FarmToolsOutput, Wood = n.WoodPerFarmTool, Equipment = true, AgricultureOnly = true },
                // Housing is split into two Builder steps at twice today's rate each, so
                // labour, tool wear (assembly only) and material per Housing are unchanged.
                new CraftRecipe { Good = CraftGood.Housing, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction, Rate = 2 * n.BuilderHousingOutputPerBaseDays, HousingMaterial = 1, Equipment = true, AgricultureOrFishing = true },
                new CraftRecipe { Good = CraftGood.Tools, Specialist = WorkforceRoles.Toolmaker, Track = NeolithicTech.Toolmaking, Rate = n.ToolsOutput, Stone = n.StonePerTool, Wood = n.WoodPerTool, SpecialistOnly = true },
                new CraftRecipe { Good = CraftGood.AnimalFabric, Specialist = WorkforceRoles.Weaver, Track = NeolithicTech.Weaving, Rate = n.WeaverFabricOutputPerBaseDays, AnimalFood = 1, Equipment = true, HusbandryOnly = true },
                new CraftRecipe { Good = CraftGood.LightHousing, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction, Rate = n.LightHousingBuilderOutputPerBaseDays, AnimalFabric = n.AnimalFabricPerLightHousing, Equipment = true, HusbandryOnly = true },
                new CraftRecipe { Good = CraftGood.HerdingTools, Specialist = WorkforceRoles.Carpenter, Track = NeolithicTech.Carpentry, Rate = n.FarmToolsOutput, Wood = 1, Stone = 1, Equipment = true, HusbandryOnly = true },
                new CraftRecipe { Good = CraftGood.HousingMaterial, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction, Rate = 2 * n.BuilderHousingOutputPerBaseDays, ConstructionMaterial = n.HousingMaterialUnitsPerHousing, AgricultureOrFishing = true }
            };
            if (config.Agriculture?.IrrigationEnabled == true)
            {
                var a = config.Agriculture;
                recipes = recipes.Concat(new[] {
                    new CraftRecipe { Good = CraftGood.CanalConstruction, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction,
                        Rate = config.BaseDays / config.DaysPerYear / (a.CanalBuilderYears + a.UpkeepBuilderYears * config.TurnDays / config.DaysPerYear), HousingMaterial = CanalConstructionMaterials(config), Equipment = true, SpecialistOnly = true, AgricultureOnly = true },
                    new CraftRecipe { Good = CraftGood.CanalMaintenance, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction,
                        Rate = config.BaseDays / config.DaysPerYear / a.UpkeepBuilderYears, HousingMaterial = a.UpkeepHousingMaterials, Equipment = true, SpecialistOnly = true, AgricultureOnly = true }
                }).ToArray();
            }
            if (config.NeolithicFishingEnabled)
            {
                bool efficientNets = config.Subsistence?.NetmakingEnabled == true && config.Subsistence.EfficientNetCrafting;
                recipes = recipes.Concat(new[] {
                    new CraftRecipe { Good = CraftGood.FishingTools, Specialist = config.Subsistence?.NetmakingEnabled == true ? WorkforceRoles.Weaver : WorkforceRoles.Carpenter, Track = config.Subsistence?.NetmakingEnabled == true ? NeolithicTech.Weaving : NeolithicTech.Carpentry, Rate = n.FarmToolsOutput * (efficientNets ? 1.25 : 1), PlantFood = config.Subsistence?.NetmakingEnabled == true ? config.Subsistence.NetFiber * n.PlantFoodPerFabricUnit * (efficientNets ? .5 : 1) : 0, Stone = efficientNets ? .5 : 1, Wood = efficientNets ? .5 : 1, Equipment = true, FishingOnly = true }
                }).ToArray();
            }
            if (CivicGovernance.Enabled(config))
            {
                var cv = config.Civic;
                double intervalYears = config.BaseDays / config.DaysPerYear;
                recipes = recipes.Concat(new[] {
                    new CraftRecipe { Good = CraftGood.CivicConstruction, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction,
                        Rate = intervalYears / cv.CivicBuildBuilderYears, HousingMaterial = cv.CivicBuildHousingMaterials, Equipment = true, SpecialistOnly = false, AgricultureOrFishing = true },
                    new CraftRecipe { Good = CraftGood.CivicMaintenance, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction,
                        Rate = intervalYears / cv.CivicMaintainBuilderYears, HousingMaterial = cv.CivicMaintainHousingMaterials, Equipment = true, SpecialistOnly = false, AgricultureOrFishing = true }
                }).ToArray();
                // Phase 2 (Docs/CivicGovernance.md §5 Choice #3.4): drains and planned quarters need trained Builders.
                if (CivicGovernance.SanitationEnabled(config))
                    recipes = recipes.Concat(new[] {
                        new CraftRecipe { Good = CraftGood.SanitationConstruction, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction,
                            Rate = intervalYears / cv.SanitationBuildBuilderYears, HousingMaterial = cv.SanitationBuildHousingMaterials, Equipment = true, SpecialistOnly = true, AgricultureOrFishing = true },
                        new CraftRecipe { Good = CraftGood.SanitationMaintenance, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction,
                            Rate = intervalYears / cv.SanitationMaintainBuilderYears, HousingMaterial = cv.SanitationMaintainHousingMaterials, Equipment = true, SpecialistOnly = true, AgricultureOrFishing = true }
                    }).ToArray();
            }
            if (config.Weirs != null)
                recipes = recipes.Concat(new[] { new CraftRecipe { Good=CraftGood.WeirConstruction, Specialist=WorkforceRoles.Builder, Track=NeolithicTech.Construction,
                    Rate=config.BaseDays/config.DaysPerYear/config.Weirs.BuilderYears, Wood=config.Weirs.Wood, Equipment=true, SpecialistOnly=true, AgricultureOrFishing=true } }).ToArray();
            if (config.Kilns != null)
                recipes = recipes.Concat(new[] {
                    new CraftRecipe { Good = CraftGood.KilnConstruction, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction,
                        Rate = config.BaseDays / config.DaysPerYear / config.Kilns.BuilderYears, HousingMaterial = config.Kilns.HousingMaterials, Equipment = true, SpecialistOnly = true },
                    new CraftRecipe { Good = CraftGood.KilnPots, Specialist = WorkforceRoles.Potter, Track = NeolithicTech.Pottery,
                        Rate = n.PotsOutput * config.Kilns.OutputMultiplier, Clay = n.ClayPerPot, Wood = config.Kilns.FuelPerPot, Equipment = true, SpecialistOnly = true }
                }).ToArray();
            if (CopperEconomy.Enabled(config))
            {
                var ch = config.Chalcolithic;
                recipes = recipes.Concat(new[] {
                    new CraftRecipe { Good = CraftGood.SmelterConstruction, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction,
                        Rate = config.BaseDays / config.DaysPerYear / ch.SmelterBuilderYears, HousingMaterial = ch.SmelterHousingMaterials, Equipment = true, SpecialistOnly = false },
                    new CraftRecipe { Good = CraftGood.CopperSmelting, Specialist = WorkforceRoles.Toolmaker, Track = NeolithicTech.Toolmaking,
                        Rate = ch.SmeltingOutputPerBaseDays, CopperOre = ch.OrePerIngot, Wood = ch.WoodFuelPerIngot, Equipment = false, SpecialistOnly = false },
                    new CraftRecipe { Good = CraftGood.CopperTools, Specialist = WorkforceRoles.Toolmaker, Track = NeolithicTech.Toolmaking,
                        Rate = ch.CopperToolOutputPerBaseDays, CopperIngots = ch.IngotsPerCopperTool, Equipment = false, SpecialistOnly = false }
                }).ToArray();
            }
            if (WarfareEconomy.Enabled(config))
            {
                var ch = config.Chalcolithic;
                double intervalYears = config.BaseDays / config.DaysPerYear;
                recipes = recipes.Concat(new[] {
                    new CraftRecipe { Good = CraftGood.FortificationConstruction, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction,
                        Rate = intervalYears / ch.FortificationBuildBuilderYears, HousingMaterial = ch.FortificationBuildHousingMaterials, Equipment = true, SpecialistOnly = false },
                    new CraftRecipe { Good = CraftGood.FortificationMaintenance, Specialist = WorkforceRoles.Builder, Track = NeolithicTech.Construction,
                        Rate = intervalYears / ch.FortificationMaintainBuilderYears, HousingMaterial = ch.FortificationMaintainHousingMaterials, Equipment = true, SpecialistOnly = false },
                    new CraftRecipe { Good = CraftGood.CopperWeapons, Specialist = WorkforceRoles.Toolmaker, Track = NeolithicTech.Toolmaking,
                        Rate = ch.CopperWeaponOutputPerBaseDays, CopperIngots = ch.IngotsPerCopperWeapon, Equipment = false, SpecialistOnly = false }
                }).ToArray();
            }
            return recipes;
        }
        public static double Stock(Camp c, CraftGood good)
        {
            switch (good)
            {
                case CraftGood.HandTools: return c.Inventory.HandTools;
                case CraftGood.Pots: case CraftGood.KilnPots: return c.Inventory.Pots;
                case CraftGood.Cloth: return c.Inventory.Cloth;
                case CraftGood.FarmTools: return c.Inventory.FarmTools;
                case CraftGood.Housing: return c.Inventory.HousingUnits;
                case CraftGood.Tools: return c.Inventory.Tools;
                case CraftGood.AnimalFabric: return c.Inventory.AnimalFabric;
                case CraftGood.LightHousing: return c.Inventory.LightHousingUnits;
                case CraftGood.HerdingTools: return c.Inventory.HerdingTools;
                case CraftGood.HousingMaterial: return c.Inventory.HousingMaterial;
                case CraftGood.FishingTools: return c.Inventory.FishingTools;
                case CraftGood.CopperSmelting: return c.Inventory.CopperIngots;
                case CraftGood.CopperTools: return c.Inventory.CopperTools;
                case CraftGood.CopperWeapons: return c.Inventory.CopperWeapons;
                case CraftGood.CanalConstruction: case CraftGood.CanalMaintenance:
                case CraftGood.CivicConstruction: case CraftGood.CivicMaintenance:
                case CraftGood.SanitationConstruction: case CraftGood.SanitationMaintenance: case CraftGood.KilnConstruction: case CraftGood.WeirConstruction: case CraftGood.SmelterConstruction:
                case CraftGood.FortificationConstruction: case CraftGood.FortificationMaintenance: return 0;
                default: throw new ArgumentOutOfRangeException(nameof(good), good, "Unknown craft good.");
            }
        }
        public static double Priority(Camp c, CraftGood good)
        {
            switch (good)
            {
                case CraftGood.HandTools: return c.CraftingPriorities.HandTools;
                case CraftGood.Pots: case CraftGood.KilnPots: case CraftGood.KilnConstruction: return c.CraftingPriorities.Pots;
                case CraftGood.Cloth: return c.CraftingPriorities.Cloth;
                case CraftGood.FarmTools: return c.CraftingPriorities.FarmTools;
                case CraftGood.Housing: return c.CraftingPriorities.Housing;
                case CraftGood.Tools:
                case CraftGood.SmelterConstruction:
                case CraftGood.CopperSmelting:
                case CraftGood.CopperTools:
                case CraftGood.CopperWeapons: return c.CraftingPriorities.Tools;
                case CraftGood.AnimalFabric: return c.CraftingPriorities.AnimalFabric;
                case CraftGood.LightHousing: return c.CraftingPriorities.LightHousing;
                case CraftGood.HerdingTools: return c.CraftingPriorities.HerdingTools;
                case CraftGood.HousingMaterial: return c.CraftingPriorities.Housing;
                case CraftGood.WeirConstruction: case CraftGood.FishingTools: return c.CraftingPriorities.FishingTools;
                case CraftGood.CanalConstruction: case CraftGood.CanalMaintenance:
                case CraftGood.CivicConstruction: case CraftGood.CivicMaintenance:
                case CraftGood.SanitationConstruction: case CraftGood.SanitationMaintenance:
                case CraftGood.FortificationConstruction: case CraftGood.FortificationMaintenance: return 1;
                default: throw new ArgumentOutOfRangeException(nameof(good), good, "Unknown craft good.");
            }
        }
        public static bool RecipeAvailable(WorldState w, Camp c, CraftRecipe recipe)
        {
            if (recipe == null) return false;
            if (CopperEconomy.IsCopperRecipe(recipe.Good) && !CopperEconomy.Enabled(w, c)) return false;
            if (recipe.Good == CraftGood.CopperWeapons && !WarfareEconomy.Enabled(w)) return false;
            if ((recipe.Good == CraftGood.FortificationConstruction || recipe.Good == CraftGood.FortificationMaintenance)
                && !WarfareEconomy.FortificationTier1Unlocked(w, c)) return false;
            if (recipe.Good == CraftGood.WeirConstruction && !WeirEconomy.Enabled(w,c)) return false;
            if ((recipe.Good == CraftGood.KilnPots || recipe.Good == CraftGood.KilnConstruction) && !KilnEconomy.Enabled(w, c)) return false;
            if (IrrigationEconomy.InfrastructureGood(recipe.Good) && (!IrrigationEconomy.Enabled(w) || !c.People.HasTech(NeolithicTech.Irrigation))) return false;
            if (CivicGovernance.IsCivicGood(recipe.Good) && !CivicGovernance.CivicRecipesAvailable(w, c)) return false;
            if (CivicGovernance.IsSanitationGood(recipe.Good) && !CivicGovernance.SanitationRecipesAvailable(w, c)) return false;
            if (recipe.AgricultureOnly && !CultivationEconomy.Enabled(c)) return false;
            if (recipe.HusbandryOnly && !CultivationEconomy.HusbandryEnabled(c)) return false;
            if (recipe.AgricultureOrFishing && !CultivationEconomy.Enabled(c) &&
                !NeolithicCapabilities.FeatureFishingEnabled(w, c)) return false;
            // Only the Fishing Tools recipe needs the local-source check. Keep
            // it behind the recipe gate so unrelated eligibility reads do not
            // pay Fishing visibility/access costs.
            if (recipe.FishingOnly && !NeolithicCapabilities.ResidentFishingEnabled(w, c)) return false;
            return true;
        }
        internal static bool IsSupplyLayerGood(CraftGood good)
            => good == CraftGood.HandTools || good == CraftGood.Tools
               || good == CraftGood.CopperSmelting || good == CraftGood.CopperTools;
        // Schedule position: CopperSmelting precedes CopperTools ahead of lithic toolmaking; Housing Material sits immediately before Housing.
        internal static double ScheduleKey(CraftGood good)
            => good == CraftGood.CopperSmelting ? -2
            : good == CraftGood.CopperTools ? -1
            : good == CraftGood.HousingMaterial ? (int)CraftGood.Housing - .5
            : (int)good;
        // One Builder pool makes Housing Material and assembles it in the same turn.
        // Largest material amount m <= demand whose making plus the assembly of
        // min(m + stock, tool capacity) fits in `labor`. Both steps have the same
        // rate and tool multiplier, so with no stock this is half of today's
        // single-step Housing capacity. Pure and deterministic.
        // Housing Material still owed for export (Docs/Trade.md: the made-to-order part not yet made) is not assembled
        // here, so it is made first, limited only by labour and tool coverage; own material (`stock`, excluding what is
        // already held for export) is then limited by the assembly as before. With nothing owed this is HousingMaterialLimit.
        internal static double ExportedHousingMaterialLimit(ToolCoverageBudget coverage, double rate, double labor, double demand, double stock, double owed)
        {
            if (!(owed > 0)) return HousingMaterialLimit(coverage, rate, labor, demand, stock);
            double made = !(rate > 0) || !(labor > 0) ? 0 : Math.Min(Math.Min(owed, Math.Max(0, demand)), coverage.Capacity(CraftGood.HousingMaterial, rate, labor));
            double left = Math.Max(0, labor - coverage.Time(CraftGood.HousingMaterial, rate, made));
            return made + HousingMaterialLimit(coverage, rate, left, Math.Max(0, demand - made), Math.Max(0, stock));
        }
        internal static double HousingMaterialLimit(ToolCoverageBudget coverage, double rate, double labor, double demand, double stock)
        {
            if (!(demand > 0) || !(labor > 0) || !(rate > 0)) return 0;
            double ceiling = coverage.Capacity(CraftGood.Housing, rate, double.PositiveInfinity);
            stock = Math.Max(0, stock);
            double hi = Math.Min(demand, ceiling - stock);
            if (!(hi > 0)) return 0;
            if (stock <= 0) return Math.Min(hi, coverage.Capacity(CraftGood.Housing, rate, labor / 2));
            double Need(double m) => coverage.Time(CraftGood.Housing, rate, m) + coverage.Time(CraftGood.Housing, rate, Math.Min(m + stock, ceiling));
            if (Need(hi) <= labor) return hi;
            double lo = 0;
            for (int i = 0; i < 48; i++) { double mid = (lo + hi) / 2; if (Need(mid) <= labor) lo = mid; else hi = mid; }
            return lo;
        }
        // The same limit for schedules that use a flat rate (no tool-grade waterfall).
        internal static double FlatHousingMaterialLimit(double rate, double labor, double demand, double stock)
            => Math.Max(0, Math.Min(demand, (labor * rate - Math.Max(0, stock)) / 2));
        public static double FixedHousingAt(WorldState w, int campId, int tile, double days)
        {
            using var profile = PhaseProfile.Scope("Housing.FixedAt");
            var positions = FixedHousingIndex.Positions(w, campId, tile); double units = 0;
            foreach (int p in positions) units += ProjectFixedHousing(w, w.FixedHousing[p], days);
            // Legacy carried HousingUnits (old-save migration only) count only where no fixed stock is recorded.
            if (positions.Length > 0) return units;
            var legacy = w.Camps.FirstOrDefault(c => c.Id == campId);
            if (legacy != null && legacy.Tile == tile && legacy.Inventory != null && legacy.Inventory.HousingUnits > 0)
                units += legacy.Inventory.HousingUnits * Math.Pow(1 - w.Config.Neolithic.HousingDecayPerTurn,
                    Math.Max(0, days - w.Days) / (w.Config.DaysPerYear * w.Config.Neolithic.ReferenceTurnYears));
            return units;
        }
        // Allocation-free form for the hot cohesion and coverage reads: one pass over the stock list, no camp lookup. The legacy carried
        // HousingUnits (old-save migration only) is read from the camp passed in, which is the authoritative camp or an exact copy of it.
        public static double FixedHousingAt(WorldState w, Camp c, double days)
            => FixedHousingAt(w, c, c.Tile, days);

        // Candidate-site read with a known owner. Avoid the legacy global camp
        // lookup for empty sites while retaining exactly the same save fallback.
        internal static double FixedHousingAt(WorldState w, Camp c, int tile, double days)
        {
            using var profile = PhaseProfile.Scope("Housing.FixedAt");
            var positions = FixedHousingIndex.Positions(w, c.Id, tile); double units = 0; bool found = positions.Length > 0;
            foreach (int p in positions) units += ProjectFixedHousing(w, w.FixedHousing[p], days);
            if (!found && c.Tile == tile && c.Inventory != null && c.Inventory.HousingUnits > 0)
                units += c.Inventory.HousingUnits * Math.Pow(1 - w.Config.Neolithic.HousingDecayPerTurn, Math.Max(0, days - w.Days) / (w.Config.DaysPerYear * w.Config.Neolithic.ReferenceTurnYears));
            return units;
        }
        private static double ProjectFixedHousing(WorldState w, FixedHousingStock stock, double days)
        {
            var n = w.Config.Neolithic;
            double elapsedYears = Math.Max(0, days - stock.LastUpdatedDays) / w.Config.DaysPerYear;
            return Math.Max(0, stock.Units) * Math.Pow(1 - n.HousingDecayPerTurn, elapsedYears / n.ReferenceTurnYears);
        }
        // Call after editing WorldState.FixedHousing directly in a way that keeps its count (removing one record and adding
        // another, or changing a record's camp or tile). The simulation's own writers never need it (FixedHousingIndex).
        public static void FixedHousingChanged(WorldState w) => w.HousingIndex = null;
        public static double HousingSupply(WorldState w, Camp c, double days)
            => FixedHousingAt(w, c, days) + Math.Max(0, c.Inventory.LightHousingUnits);

        // People sheltered by the camp's housing at a clock time (Docs/SocialCohesion.md): fixed units shelter HousingPeoplePerUnit
        // each, portable Light Housing units LightHousingPeoplePerUnit each. The one helper behind housing coverage, the cohesion
        // housing share, light-housing demand, fission and immigration estimators, and inspector text.
        public readonly struct ShelterCapacity
        {
            public readonly double Fixed, Light;
            public ShelterCapacity(double fixedPeople, double lightPeople) { Fixed = Math.Max(0, fixedPeople); Light = Math.Max(0, lightPeople); }
            public double Total => Fixed + Light;
        }
        public static ShelterCapacity HousingCapacity(WorldState w, Camp c, double days)
        {
            var n = w.Config.Neolithic;
            return new ShelterCapacity(FixedHousingAt(w, c, days) * n.HousingPeoplePerUnit, Math.Max(0, c.Inventory?.LightHousingUnits ?? 0) * n.LightHousingPeoplePerUnit);
        }
        // Share of a cohort that is sheltered at all: min(1, capacity / people); 1 for an empty cohort.
        public static double HousingCoverage(ShelterCapacity capacity, double people)
            => people > 0 ? Math.Min(1, capacity.Total / people) : 1;
        // Cohesion housing share H = min(1, (fixed + p_tent * light) / N): portable shelter counts LightHousingPermanence as much as fixed.
        public static double HousingShare(NeolithicConfig n, ShelterCapacity capacity, double people)
            => people > 0 ? Math.Min(1, (capacity.Fixed + n.LightHousingPermanence * capacity.Light) / people) : (capacity.Total > 0 ? 1 : 0);
        // People still to be sheltered at a clock time, never negative.
        public static double HousingGapPeople(WorldState w, Camp c, double residents, double days)
            => Math.Max(0, residents - HousingCapacity(w, c, days).Total);
        public static void MigrateLegacyFixedHousing(WorldState w, Camp c)
        {
            w.FixedHousing ??= new List<FixedHousingStock>();
            if (c.Inventory == null) c.Inventory = new CampInventory();
            if (c.Inventory.HousingUnits <= 0) return;
            var stock = w.FixedHousing.FirstOrDefault(s => s.CampId == c.Id && s.Tile == c.Tile);
            if (stock == null) w.FixedHousing.Add(new FixedHousingStock { CampId = c.Id, Tile = c.Tile, Units = c.Inventory.HousingUnits, LastUpdatedDays = w.Days });
            else stock.Units += c.Inventory.HousingUnits;
            c.Inventory.HousingUnits = 0;
        }
        public static void AddFixedHousing(WorldState w, Camp c, double amount, double atDays)
        {
            if (amount <= 0) return;
            MigrateLegacyFixedHousing(w, c);
            w.FixedHousing ??= new List<FixedHousingStock>();
            var stock = w.FixedHousing.FirstOrDefault(s => s.CampId == c.Id && s.Tile == c.Tile);
            if (stock == null) w.FixedHousing.Add(new FixedHousingStock { CampId = c.Id, Tile = c.Tile, Units = amount, LastUpdatedDays = atDays });
            else { stock.Units = ProjectFixedHousing(w, stock, atDays) + amount; stock.LastUpdatedDays = atDays; }
        }
        public static void NormalizeFixedHousing(WorldState w)
        {
            w.FixedHousing ??= new List<FixedHousingStock>();
            if (w.FixedHousing.Any(s => s == null || s.CampId < 0 || !w.Camps.Any(c => c.Id == s.CampId) || s.Tile < 0 || w.Tiles == null || s.Tile >= w.Tiles.Length ||
                double.IsNaN(s.Units) || double.IsInfinity(s.Units) || s.Units < 0 || double.IsNaN(s.LastUpdatedDays) || double.IsInfinity(s.LastUpdatedDays) || s.LastUpdatedDays < 0 || s.LastUpdatedDays > w.Days + 1e-8))
                throw new InvalidOperationException("Invalid fixed housing stock.");
            if (w.FixedHousing.GroupBy(s => (s.CampId, s.Tile)).Any(g => g.Count() > 1))
                throw new InvalidOperationException("Duplicate fixed housing stock for a camp site.");
            w.FixedHousing = w.FixedHousing.OrderBy(s => s.CampId).ThenBy(s => s.Tile).ToList();
        }
        // Compatibility wrapper for callers that resolve both agricultural work
        // and pot depreciation before forecasting production.
        public static double Demand(WorldState w, Camp c, CraftGood good, double years, double residentPopulation = -1, bool postAgriculturalResolution = false)
            => Demand(w, c, good, years, residentPopulation, postAgriculturalResolution, postAgriculturalResolution);

        // Field work is resolved before growth planning, while Pots depreciate
        // later in ResolveCampNeolithic. Keep those chronology boundaries separate.
        // Agreed exports (Docs/Trade.md): the made-to-order part of a good owed after production is added to its
        // demand (Cloth, Animal Fabric and Housing Material net it against stock below, Hand Tools in
        // ToolReplacementDemands); stock delivered from escrow has already left the camp's stock.
        public static double Demand(WorldState w, Camp c, CraftGood good, double years, double residentPopulation, bool fieldWorkAlreadyResolved, bool potsAlreadyDecayed, KnownMaterialSource[] knownSources = null, ProductionOrder order = null)
            => OwnDemand(w, c, good, years, residentPopulation, fieldWorkAlreadyResolved, potsAlreadyDecayed, knownSources, order) + AddedExport(c, good);
        private static double AddedExport(Camp c, CraftGood good)
            => (good == CraftGood.LightHousing || good == CraftGood.Pots || good == CraftGood.FarmTools ? c.TradeExport(good) : 0)
               + (good == CraftGood.Pots ? c.TributeExport(good) : 0);
        private static double OwnDemand(WorldState w, Camp c, CraftGood good, double years, double residentPopulation, bool fieldWorkAlreadyResolved, bool potsAlreadyDecayed, KnownMaterialSource[] knownSources, ProductionOrder order)
        {
            var n = w.Config.Neolithic;
            double residents = residentPopulation < 0 ? c.Population : residentPopulation;
            // Manufacture against housing and authorized infrastructure, net of shared stock/exports.
            if (IsInfrastructureGood(good)) return InfrastructureDemand(order, good);
            if (good == CraftGood.HousingMaterial)
                return Math.Max(0, Demand(w, c, CraftGood.Housing, years, residentPopulation, fieldWorkAlreadyResolved, potsAlreadyDecayed, knownSources, order) +
                    (w.Config.Agriculture == null ? 0 : IrrigationEconomy.Demand(order, CraftGood.CanalConstruction) * CanalConstructionMaterials(w.Config) + IrrigationEconomy.Demand(order, CraftGood.CanalMaintenance) * w.Config.Agriculture.UpkeepHousingMaterials) +
                    CivicGovernance.InfrastructureHousingMaterials(w.Config, order) + (order?.KilnConstruction ?? 0) * (w.Config.Kilns?.HousingMaterials ?? 0) + (order?.SmelterConstruction ?? 0) * (w.Config.Chalcolithic?.SmelterHousingMaterials ?? 0) +
                    (WarfareEconomy.Enabled(w.Config) ? (order?.FortificationConstruction ?? 0) * w.Config.Chalcolithic.FortificationBuildHousingMaterials + (order?.FortificationMaintenance ?? 0) * w.Config.Chalcolithic.FortificationMaintainHousingMaterials : 0) -
                    (Math.Max(0, c.Inventory.HousingMaterial) - c.TradeExport(CraftGood.HousingMaterial)));
            if (good == CraftGood.CopperTools)
            {
                if (!CopperEconomy.Enabled(w, c)) return 0;
                if (order != null && order.HasCeilings) return Math.Max(0, order.Ceiling(CraftGood.CopperTools));
                return Math.Max(0, CopperEconomy.TargetCopperTools(w, c, years, residents) - Math.Max(0, c.Inventory.CopperTools - c.TradeExport(CraftGood.CopperTools)))
                    + c.TributeExport(CraftGood.CopperTools);
            }
            if (good == CraftGood.CopperWeapons)
            {
                if (!WarfareEconomy.Enabled(w) || !CopperEconomy.Enabled(w, c)) return 0;
                if (order != null && order.HasCeilings) return Math.Max(0, order.Ceiling(CraftGood.CopperWeapons));
                int retinue = c.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Retinue)) : 0;
                double targetWeapons = retinue * w.Config.Chalcolithic.WeaponsPerRetinue;
                return Math.Max(0, targetWeapons - Math.Max(0, c.Inventory.CopperWeapons - c.TradeExport(CraftGood.CopperWeapons)));
            }
            if (good == CraftGood.CopperSmelting)
            {
                if (!CopperEconomy.Enabled(w, c)) return 0;
                if (order != null && order.HasCeilings) return Math.Max(0, order.Ceiling(CraftGood.CopperSmelting));
                double toolsMissing = Math.Max(0, CopperEconomy.TargetCopperTools(w, c, years, residents) - Math.Max(0, c.Inventory.CopperTools - c.TradeExport(CraftGood.CopperTools)))
                    + c.TributeExport(CraftGood.CopperTools);
                double ingotNeed = toolsMissing * w.Config.Chalcolithic.IngotsPerCopperTool;
                if (WarfareEconomy.Enabled(w))
                {
                    int retinue = c.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Retinue)) : 0;
                    double wepMissing = Math.Max(0, retinue * w.Config.Chalcolithic.WeaponsPerRetinue - Math.Max(0, c.Inventory.CopperWeapons - c.TradeExport(CraftGood.CopperWeapons)));
                    ingotNeed += wepMissing * w.Config.Chalcolithic.IngotsPerCopperWeapon;
                }
                double freeIngots = Math.Max(0, c.Inventory.CopperIngots - c.TradeExport(CraftGood.CopperSmelting));
                return Math.Min(CopperEconomy.SmelterService(w, c, years), Math.Max(0, ingotNeed - freeIngots) + c.TributeExport(CraftGood.CopperSmelting));
            }
            if (good == CraftGood.HandTools || good == CraftGood.Tools)
            {
                var tools = ToolReplacementDemands(w, c, years, residents, fieldWorkAlreadyResolved, potsAlreadyDecayed, knownSources, order);
                return good == CraftGood.HandTools ? tools.HandTools : tools.Tools;
            }
            if (good == CraftGood.Pots || good == CraftGood.KilnPots)
            {
                double total = potsAlreadyDecayed ? PotDemandFromCurrentStock(w, c, years, residents) : PotDemand(w, c, years, residents);
                double fired = KilnEconomy.FiringDemand(w, c, years, total, knownSources);
                return good == CraftGood.KilnPots ? fired : Math.Max(0, total - fired);
            }
            double clothingTarget = residents * n.FabricConsumptionPerPersonTurn * ((years + n.UsefulFinishedGoodsReserveYears) / n.ReferenceTurnYears);
            // Stock net of agreed exports: the other clothing good counts only what is left, a good's own netting carries its deficit.
            double cloth = Math.Max(0, c.Inventory.Cloth) - c.TradeExport(CraftGood.Cloth) - c.TributeExport(CraftGood.Cloth), fabric = Math.Max(0, c.Inventory.AnimalFabric) - c.TradeExport(CraftGood.AnimalFabric) - c.TributeExport(CraftGood.AnimalFabric);
            double clothGap = Math.Max(0, clothingTarget - Math.Max(0, cloth) - Math.Max(0, fabric));
            double housingGapPeople = HousingGapPeople(w, c, residents, w.Days + years * w.Config.DaysPerYear);
            double lightHousingTarget = housingGapPeople / n.LightHousingPeoplePerUnit;
            bool lightHousingUseful = Priority(c, CraftGood.LightHousing) > 0 && CultivationEconomy.Workers(c, WorkforceRoles.Builder) + CultivationEconomy.Workers(c, WorkforceRoles.Craftsperson) > 0;
            double target;
            switch (good)
            {
                case CraftGood.Cloth: target = Math.Max(0, clothingTarget - Math.Max(0, fabric)); break;
                case CraftGood.AnimalFabric: target = Math.Max(0, clothingTarget - Math.Max(0, cloth)) + (lightHousingUseful ? lightHousingTarget : 0); break;
                case CraftGood.Housing:
                case CraftGood.LightHousing: target = 0; break;
                case CraftGood.FarmTools: target = FarmToolDemand(w, c, years, fieldWorkAlreadyResolved) + Stock(c, good); break;
                case CraftGood.HerdingTools: target = HerdingToolDemand(w, c, years, fieldWorkAlreadyResolved) + Stock(c, good); break;
                case CraftGood.FishingTools: target = FishingToolDemand(w, c, years, fieldWorkAlreadyResolved) + Stock(c, good); break;
                default: throw new ArgumentOutOfRangeException(nameof(good), good, "Demand is not defined for this craft good.");
            }
            // Housing demand is the unsheltered people divided by what one unit of that good shelters (tents shelter fewer than houses).
            if (good == CraftGood.Housing) return housingGapPeople / n.HousingPeoplePerUnit;
            if (good == CraftGood.LightHousing) return lightHousingTarget;
            if (good == CraftGood.AnimalFabric) return Math.Max(0, target - fabric);
            if (good == CraftGood.Cloth) return Math.Max(0, target - (Stock(c, good) - c.TradeExport(CraftGood.Cloth) - c.TributeExport(CraftGood.Cloth)));
            return Math.Max(0, target - Stock(c, good));
        }
        private static double HerdingToolDemand(WorldState w, Camp c, double years, bool managementAlreadyResolved)
        {
            double animals = HerdingTooling.DomesticAnimals(w, c);
            if (animals <= 0) return 0;
            double stock = Math.Max(0, c.Inventory.HerdingTools);
            var n = w.Config.Neolithic;
            double assigned = Math.Max(0, c.Workforce.Assignments.Where(a => a.Role == WorkforceRoles.Herder).Sum(a => a.Population));
            double usefulNextPeriod = Math.Min(assigned, animals / Math.Max(1e-12, n.StoneHerdingToolAnimalsPerHerder)) * Math.Max(0, years) / n.HerdingToolCoverageYearsPerUnit;
            double expectedUse = managementAlreadyResolved ? 0 : HerdingTooling.Plan(w, c, years).ToolsConsumed;
            double availableAfterUse = Math.Max(0, stock - expectedUse);
            return Math.Max(0, usefulNextPeriod - availableAfterUse);
        }
        public static double FishingToolDemand(WorldState w, Camp c, double years, bool fishingAlreadyResolved = false)
        {
            if (!FishingEconomy.CanFish(w, c) || !(years > 0)) return 0;
            double fishers = Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Fisher));
            if (!(fishers > 0)) return 0;
            var n = w.Config.Neolithic;
            double usefulNextPeriod = fishers * years / n.FishingToolFisherYearsPerUnit;
            double stock = Math.Max(0, c.Inventory.FishingTools);
            double expectedUse = fishingAlreadyResolved ? 0 : Math.Min(fishers * years, stock * n.FishingToolFisherYearsPerUnit) / n.FishingToolFisherYearsPerUnit;
            return Math.Max(0, usefulNextPeriod - Math.Max(0, stock - expectedUse));
        }
        public static double FarmToolDemand(WorldState w, Camp c, double years, bool fieldWorkAlreadyResolved = false)
        {
            double forecast = CultivationEconomy.ForecastFarmToolWorkerYears(w, c, years) / w.Config.Neolithic.FarmToolFarmerYearsPerUnit;
            double stock = Math.Max(0, c.Inventory.FarmTools);
            if (fieldWorkAlreadyResolved) return Math.Max(0, forecast - stock);
            double expectedUse = Math.Min(stock, forecast);
            return Math.Max(0, forecast - Math.Max(0, stock - expectedUse));
        }
        // Hand and Regular Tool replacement share one equipment schedule; one run
        // answers both goods for the same camp state.
        // Hand Tools owed for export (their made-to-order part, Docs/Trade.md) are added to the Hand Tool demand.
        internal static (double HandTools, double Tools) ToolReplacementDemands(WorldState w, Camp c, double years, double residents, bool fieldWorkAlreadyResolved, bool potsAlreadyDecayed, KnownMaterialSource[] knownSources, ProductionOrder order = null)
        {
            var own = OwnToolReplacementDemands(w, c, years, residents, fieldWorkAlreadyResolved, potsAlreadyDecayed, knownSources, order);
            return (own.HandTools + c.TradeExport(CraftGood.HandTools), own.Tools);
        }
        private static (double HandTools, double Tools) OwnToolReplacementDemands(WorldState w, Camp c, double years, double residents, bool fieldWorkAlreadyResolved, bool potsAlreadyDecayed, KnownMaterialSource[] knownSources, ProductionOrder order)
        {
            var n = w.Config.Neolithic;
            // Both schedule passes read the same unmodified camp, so each recipe's
            // pure useful demand is evaluated at most once per call.
            var baseDemand = new Dictionary<CraftGood, double>();
            double BaseDemand(CraftGood good)
            {
                if (!baseDemand.TryGetValue(good, out double value))
                    baseDemand[good] = value = DemandWithoutToolReplacement(w, c, good, years, residents, fieldWorkAlreadyResolved, potsAlreadyDecayed, order);
                return value;
            }
            var recipes = ProductionOrder.Sort(Recipes(w.Config).Where(r => (r.Equipment || r.Good == CraftGood.HousingMaterial) && RecipeAvailable(w, c, r)),
                good => Priority(c, good), order);
            // Under the Value order every recipe claims coverage and material in value
            // order across roles; otherwise the roles run in turn.
            var steps = ProductionOrder.Steps(recipes, order != null).ToArray();
            double MaterialPriority(MaterialId material) => material == MaterialId.Stone ? c.StonePriority : material == MaterialId.Clay ? c.ClayPriority : c.WoodPriority;
            var sources = knownSources ?? MaterialEconomy.KnownSources(w, c, w.Days);
            var room = MaterialEconomy.Materials.ToDictionary(m => m, m => MaterialEconomy.Inventory(c, m) +
                (MaterialPriority(m) > 0 && n.SpecialistMaterialExtractionRate > 0 ? sources.Where(s => s.Material == m).Sum(s => s.Available) : 0));
            double plant = c.PlantFood, animalFood = c.AnimalFood, animalFabric = c.Inventory.AnimalFabric, housingMaterial = Math.Max(0, c.Inventory.HousingMaterial), useful = 0, copperOutput = 0;
            double generalistUseful = 0, generalistEffort = 0;
            double referenceIntervals = IntervalsForYears(w, years);
            bool chalcolithic = CopperEconomy.Enabled(w.Config);
            double copperLabor = !chalcolithic && c.People.HasTech(NeolithicTech.CopperWorking) ? c.Inventory.CopperTools * referenceIntervals / n.ToolCoveragePerWorker : 0;
            var labor = WorkforceRoles.Specialists.Concat(new[] { WorkforceRoles.Craftsperson }).ToDictionary(role => role, role => c.Workforce.Assignments.Where(a => a.Role == role).Sum(a => a.Population) * referenceIntervals);
            // Automation persists EquipmentTarget as the number of workers
            // reserved for the next feasible equipment plan.  A depleted camp
            // may temporarily have only Toolmakers assigned, so retain that
            // reservation as prospective Craftsperson labor while sizing the
            // replacement budget.  It is a worker count, never tool capacity.
            if (c.EconomicLabor != null && c.EconomicLabor.EquipmentTarget > 0)
            {
                var equipmentRoles = new HashSet<string>(recipes.Select(r => r.Specialist).Where(role => c.People.HasTech(EconomicIntents.RequiredTechnology(role))));
                equipmentRoles.Add(WorkforceRoles.Craftsperson);
                double assignedEquipmentWorkers = c.Workforce.Assignments.Where(a => equipmentRoles.Contains(a.Role)).Sum(a => a.Population);
                double missingEquipmentWorkers = Math.Max(0, Math.Min(c.Population, c.EconomicLabor.EquipmentTarget) - assignedEquipmentWorkers);
                labor[WorkforceRoles.Craftsperson] += missingEquipmentWorkers * referenceIntervals;
            }
            // First find the direct work the normal priority-ordered workforce
            // schedule can actually use.  This is a planning pass only: it does not
            // reorder workers.  The plan built from it gives Housing Material its
            // ordinary place in the material-access order (direct work ranked above
            // it keeps its inputs; work ranked below is only softly reserved and
            // must leave Housing Material's claim), then the same schedule runs
            // with that plan, as the resolver does.
            var probeRoom = new Dictionary<MaterialId, double>(room);
            var probePlant = plant;
            var probeAnimalFood = animalFood;
            var probeAnimalFabric = animalFabric;
            var probeHousingMaterial = housingMaterial;
            var probePlanned = recipes.ToDictionary(r => r.Good, r => 0d);
            var probeLabor = labor.ToDictionary(p => p.Key, p => p.Value);
            foreach (var (role, recipe) in steps)
            {
                if (!probeLabor.TryGetValue(role, out double availableLabor)) continue;
                if (Priority(c, recipe.Good) <= 0) continue;
                bool specialist = c.People.HasTech(recipe.Track);
                if (role != WorkforceRoles.Craftsperson && (!specialist || role != recipe.Specialist)) continue;
                if (role == WorkforceRoles.Craftsperson && recipe.SpecialistOnly) continue;
                double rate = SpecialistProductivity.CraftRate(w, c, recipe, role);
                double wanted = Math.Max(0, BaseDemand(recipe.Good) - probePlanned[recipe.Good]);
                double amount = Math.Min(wanted, availableLabor * rate);
                if (recipe.Stone > 0) amount = Math.Min(amount, probeRoom[MaterialId.Stone] / recipe.Stone);
                if (recipe.Clay > 0) amount = Math.Min(amount, probeRoom[MaterialId.Clay] / recipe.Clay);
                if (recipe.Wood > 0) amount = Math.Min(amount, probeRoom[MaterialId.Wood] / recipe.Wood);
                if (recipe.PlantFood > 0) amount = Math.Min(amount, probePlant / recipe.PlantFood);
                if (recipe.AnimalFood > 0) amount = Math.Min(amount, probeAnimalFood / recipe.AnimalFood);
                if (recipe.AnimalFabric > 0) amount = Math.Min(amount, probeAnimalFabric / recipe.AnimalFabric);
                if (recipe.HousingMaterial > 0) amount = Math.Min(amount, probeHousingMaterial / recipe.HousingMaterial);
                if (recipe.Good == CraftGood.HousingMaterial && order?.HasInfrastructure != true) amount = Math.Min(wanted, FlatHousingMaterialLimit(rate, availableLabor, wanted, probeHousingMaterial));
                if (amount <= 1e-12) continue;
                availableLabor -= amount / rate;
                probeLabor[role] = availableLabor;
                probePlanned[recipe.Good] += amount;
                probeRoom[MaterialId.Stone] -= amount * recipe.Stone;
                probeRoom[MaterialId.Clay] -= amount * recipe.Clay;
                probeRoom[MaterialId.Wood] -= amount * recipe.Wood;
                probePlant -= amount * recipe.PlantFood;
                probeAnimalFood -= amount * recipe.AnimalFood;
                probeAnimalFabric += recipe.Good == CraftGood.AnimalFabric ? amount : 0;
                probeAnimalFabric -= amount * recipe.AnimalFabric;
                probeHousingMaterial += recipe.Good == CraftGood.HousingMaterial ? amount : 0;
                probeHousingMaterial -= amount * recipe.HousingMaterial;
            }

            var planned = recipes.ToDictionary(r => r.Good, r => 0d);
            double housingWoodDrawn = 0;
            var housingPlan = MaterialEconomy.BuildHousingPlan(recipes, good => Priority(c, good), probePlanned, room[MaterialId.Stone], room[MaterialId.Clay], room[MaterialId.Wood], order);
            foreach (var (role, recipe) in steps)
            {
                if (!labor.TryGetValue(role, out double availableLabor)) continue;
                if (Priority(c, recipe.Good) <= 0) continue;
                bool specialist = c.People.HasTech(recipe.Track);
                if (role != WorkforceRoles.Craftsperson && (!specialist || role != recipe.Specialist)) continue;
                if (role == WorkforceRoles.Craftsperson && recipe.SpecialistOnly) continue;
                double rate = SpecialistProductivity.CraftRate(w, c, recipe, role);
                double wanted = Math.Max(0, BaseDemand(recipe.Good) - planned[recipe.Good]);
                double amount = Math.Min(wanted, availableLabor * rate);
                if (recipe.Stone > 0) amount = Math.Min(amount, room[MaterialId.Stone] / recipe.Stone);
                if (recipe.Clay > 0) amount = Math.Min(amount, room[MaterialId.Clay] / recipe.Clay);
                if (recipe.Wood > 0) amount = Math.Min(amount, room[MaterialId.Wood] / recipe.Wood);
                if (recipe.ConstructionMaterial <= 0 && (recipe.Wood > 0 || recipe.Clay > 0))
                    amount = housingPlan.LimitDirect(room[MaterialId.Wood], room[MaterialId.Clay], recipe, amount);
                if (recipe.ConstructionMaterial > 0)
                    amount = housingPlan.LimitHousing(room[MaterialId.Wood], room[MaterialId.Clay], amount, recipe.ConstructionMaterial, out _, out _);
                if (recipe.PlantFood > 0) amount = Math.Min(amount, plant / recipe.PlantFood);
                if (recipe.AnimalFood > 0) amount = Math.Min(amount, animalFood / recipe.AnimalFood);
                if (recipe.AnimalFabric > 0) amount = Math.Min(amount, animalFabric / recipe.AnimalFabric);
                if (recipe.HousingMaterial > 0) amount = Math.Min(amount, housingMaterial / recipe.HousingMaterial);
                if (recipe.Good == CraftGood.HousingMaterial && order?.HasInfrastructure != true) amount = Math.Min(amount, FlatHousingMaterialLimit(rate, availableLabor, wanted, housingMaterial));
                if (amount <= 1e-12) { housingPlan.Settle(recipe, role); continue; }
                availableLabor -= amount / rate;
                labor[role] = availableLabor;
                planned[recipe.Good] += amount;
                // Material making is labour, not equipment output: it adds no
                // useful output but is part of the generalist's effort.
                if (recipe.Equipment) useful += amount;
                if (role == WorkforceRoles.Craftsperson)
                {
                    if (recipe.Equipment) generalistUseful += amount;
                    generalistEffort += amount / rate;
                }
                if (!chalcolithic && recipe.Equipment)
                {
                    double copperRate = rate * (recipe.Good == CraftGood.Housing || recipe.Good == CraftGood.LightHousing ? n.CopperToolsHousingMultiplier : 1);
                    double copperAmount = Math.Min(amount, copperLabor * copperRate);
                    copperOutput += copperAmount;
                    copperLabor -= copperRate > 0 ? copperAmount / copperRate : 0;
                }
                room[MaterialId.Stone] -= amount * recipe.Stone; room[MaterialId.Clay] -= amount * recipe.Clay; room[MaterialId.Wood] -= amount * recipe.Wood;
                if (recipe.ConstructionMaterial > 0)
                {
                    housingPlan.LimitHousing(room[MaterialId.Wood], room[MaterialId.Clay], amount, recipe.ConstructionMaterial, out double wood, out double clay);
                    room[MaterialId.Wood] -= wood; room[MaterialId.Clay] -= clay; housingWoodDrawn += wood;
                }
                housingPlan.CompleteDirect(recipe, amount);
                plant -= amount * recipe.PlantFood;
                animalFood -= amount * recipe.AnimalFood;
                animalFabric += recipe.Good == CraftGood.AnimalFabric ? amount : 0;
                animalFabric -= amount * recipe.AnimalFabric;
                housingMaterial += recipe.Good == CraftGood.HousingMaterial ? amount : 0;
                housingMaterial -= amount * recipe.HousingMaterial;
                housingPlan.Settle(recipe, role);
            }
            double capacity = c.Inventory.HandTools + c.Inventory.Tools * ToolCoverageBudget.OutputsPerTool;
            if (chalcolithic)
                capacity += Math.Max(0, c.Inventory.CopperTools) * CopperEconomy.OutputsPerCopperTool(w, c);
            else
                capacity += copperOutput;
            double deficit = Math.Max(0, useful - capacity);
            var regularRecipe = Recipes(w.Config).Single(r => r.Good == CraftGood.Tools);
            // Regular Tools hold their place in the same access order: Wood that
            // Housing Material drew is unavailable to them only if it outranks them.
            bool toolsOutrankHousing = order != null ? order.Outranks(CraftGood.Tools, CraftGood.HousingMaterial) :
                Priority(c, CraftGood.Tools) > Priority(c, CraftGood.HousingMaterial) ||
                Priority(c, CraftGood.Tools) == Priority(c, CraftGood.HousingMaterial) && ScheduleKey(CraftGood.Tools) < ScheduleKey(CraftGood.HousingMaterial);
            double toolWoodRoom = room[MaterialId.Wood] + (toolsOutrankHousing ? housingWoodDrawn : 0);
            bool regularFeasible = c.People.HasTech(NeolithicTech.Toolmaking) && c.CraftingPriorities.Tools > 0 &&
                (regularRecipe.Stone <= 0 || room[MaterialId.Stone] > 1e-12) &&
                (regularRecipe.Wood <= 0 || toolWoodRoom > 1e-12);
            // Feasible Regular Tools carry the whole deficit; otherwise Hand Tools do.
            if (regularFeasible) return (0, deficit / ToolCoverageBudget.OutputsPerTool);
            var handRecipe = Recipes(w.Config).Single(r => r.Good == CraftGood.HandTools);
            double specialistSupply = c.People.HasTech(NeolithicTech.Toolmaking)
                ? CultivationEconomy.Workers(c, WorkforceRoles.Toolmaker) * referenceIntervals *
                    SpecialistProductivity.CraftRate(w, c, handRecipe, WorkforceRoles.Toolmaker)
                : 0;
            double specialistOutput = Math.Min(deficit, specialistSupply);
            double generalistRate = n.HandToolsOutput * n.GeneralistTaskEfficiency;
            double competingRate = generalistEffort <= 0 ? 0 : generalistUseful / generalistEffort;
            double spareGeneralistLabor = labor.TryGetValue(WorkforceRoles.Craftsperson, out double remainingLabor)
                ? Math.Max(0, remainingLabor) : 0;
            // When one Craftsperson allocation makes both tools and goods,
            // use spare labor first. Only further tool output displaces
            // equipment output. Solve that one linear service balance.
            double residual = Math.Max(0, deficit - specialistOutput);
            double freeOutput = Math.Min(residual, spareGeneralistLabor * generalistRate);
            double generalistOutput = freeOutput + (residual - freeOutput) /
                (1 + competingRate / Math.Max(1e-12, generalistRate));
            return (specialistOutput + generalistOutput, 0);
        }
        private static double DemandWithoutToolReplacement(WorldState w, Camp c, CraftGood good, double years, double residents, bool fieldWorkAlreadyResolved, bool potsAlreadyDecayed, ProductionOrder order = null)
        {
            if (good == CraftGood.FarmTools) return Math.Max(0, FarmToolDemand(w, c, years, fieldWorkAlreadyResolved)) + c.TradeExport(good);
            if (good == CraftGood.FishingTools) return FishingToolDemand(w, c, years, fieldWorkAlreadyResolved);
            return Demand(w, c, good, years, residents, fieldWorkAlreadyResolved, potsAlreadyDecayed, null, order);
        }
        private static double IntervalsForYears(WorldState w, double years) => Math.Max(0, years) * w.Config.DaysPerYear / w.Config.BaseDays;
        private static double BaseNaturalStorageCapacity(WorldState w, Camp c, double residents = -1)
        {
            double population = NaturalStoragePopulation(w, c, residents);
            return PhysicalFoodTimebase.StockForReferenceHorizon(w, population, TurnResolver.StorageGenerations(w, c.Tile));
        }
        // `intervals` remains in the signature for existing callers; the stored
        // capacity is fixed by site and physical storage years, never this turn.
        public static double NaturalStorageCapacity(WorldState w, Camp c, double intervals, double residents = -1)
        {
            double baseCap = BaseNaturalStorageCapacity(w, c, residents);
            double mult = CivicGovernance.GranaryStorageMultiplier(w, c);
            return mult == 1 ? baseCap : baseCap * mult;
        }
        public static double NaturalStoragePopulation(WorldState w, Camp c, double residents = -1)
        {
            double projectedDelta = residents < 0 ? 0 : residents - c.Population;
            return Math.Max(0, w.LinkedPopulation(c) + projectedDelta);
        }
        public static double ReservePopulation(WorldState w, Camp c, double residents = -1)
            => Math.Max(0, (residents < 0 ? c.Population : residents) + w.Hunters.Where(h => h.SourceCamp == c.Id && Supply.Connected(w, h)).Sum(h => h.Population));
        // Compatibility overload; reserve stock is a physical-year target.
        public static double DesiredReserveFood(WorldState w, double population, double intervals)
            => PhysicalFoodTimebase.StockForYears(w, population, w.Config.GrowthReserveYears);
        public static double DesiredReserveFood(WorldState w, double population)
            => PhysicalFoodTimebase.StockForYears(w, population, w.Config.GrowthReserveYears);
        public static double TargetPots(WorldState w, Camp c, double years, double residents = -1)
        {
            double reservePopulation = ReservePopulation(w, c, residents);
            double natural = NaturalStorageCapacity(w, c, 0, residents);
            double desired = DesiredReserveFood(w, reservePopulation);
            return Math.Max(0, desired - natural) / FoodPreservation.FoodPerPot(w, c);
        }
        public static double PotDemand(WorldState w, Camp c, double years, double residents = -1)
        {
            var n = w.Config.Neolithic;
            double retained = Math.Max(0, c.Inventory.Pots) * Math.Pow(1 - n.PotDecayPerReferenceTurn, Math.Max(0, years) / n.ReferenceTurnYears);
            return Math.Max(0, TargetPots(w, c, years, residents) - retained);
        }
        public static double PotDemandFromCurrentStock(WorldState w, Camp c, double years, double residents = -1)
            => Math.Max(0, TargetPots(w, c, years, residents) - Math.Max(0, c.Inventory.Pots));
        public static void DepreciatePots(WorldState w, Camp c, double years)
        {
            var n = w.Config.Neolithic;
            c.Inventory.Pots = Math.Max(0, c.Inventory.Pots) * Math.Pow(1 - n.PotDecayPerReferenceTurn, Math.Max(0, years) / n.ReferenceTurnYears);
        }
        public static double StorageCapacity(WorldState w, Camp c, double intervals)
            => NaturalStorageCapacity(w, c, intervals) + Math.Max(0, c.Inventory.Pots) * FoodPreservation.FoodPerPot(w, c);
        // Managed AnimalFood is received before ResolveCampNeolithic depreciates
        // existing Pots.  Project that one scheduled depreciation without mutating
        // the camp so the common food budget cannot accept inventory that will be
        // discarded at the end of the same generation.
        public static double StorageCapacityAfterPotDepreciation(WorldState w, Camp c, double intervals, double years)
        {
            var n = w.Config.Neolithic;
            double retainedPots = Math.Max(0, c.Inventory.Pots) * Math.Pow(1 - n.PotDecayPerReferenceTurn, Math.Max(0, years) / n.ReferenceTurnYears);
            double baseNatural = BaseNaturalStorageCapacity(w, c);
            double mult = CivicGovernance.GranaryStorageMultiplierLowerBound(w, c, years);
            double natural = mult == 1 ? baseNatural : baseNatural * mult;
            return natural + retainedPots * FoodPreservation.FoodPerPot(w, c);
        }
        public static double FabricFeedstockNeed(WorldState w, Camp c, double intervals, double years, double residentPopulation = -1, bool fieldWorkAlreadyResolved = false, bool potsAlreadyDecayed = false)
        {
            return FabricFeedstockInputs(w, c, intervals, years, residentPopulation, fieldWorkAlreadyResolved, potsAlreadyDecayed).Total;
        }
        public static ManufacturingFoodPlan FabricFeedstockInputs(WorldState w, Camp c, double intervals, double years, double residentPopulation = -1, bool fieldWorkAlreadyResolved = false, bool potsAlreadyDecayed = false, double plantFoodBudget = -1, double animalFoodBudget = -1, ProductionOrder order = null)
        {
            var result = new ManufacturingFoodPlan();
            if (!CultivationEconomy.EconomyEnabled(w, c) || c.Population <= 0) return result;
            var coverage = new ToolCoverageBudget(w, c, intervals);
            var recipes = Recipes(w.Config);
            var planned = MaterialEconomy.Forecast(w, c, recipes, intervals, years, coverage.Remaining, true, residentPopulation, fieldWorkAlreadyResolved, potsAlreadyDecayed, plantFoodBudget, animalFoodBudget, null, order);
            result.PlantFood = planned[CraftGood.Cloth] * w.Config.Neolithic.PlantFoodPerFabricUnit;
            if (w.Config.Subsistence?.NetmakingEnabled == true && planned.TryGetValue(CraftGood.FishingTools, out double fishingGear))
                result.PlantFood += fishingGear * recipes.Single(r => r.Good == CraftGood.FishingTools).PlantFood;
            result.AnimalFood = planned[CraftGood.AnimalFabric];
            return result;
        }
        // The food input of the fabric that covers this turn's clothing requirement.
        // Requirement units are what ResolveNeeds consumes, less existing Cloth and
        // Animal Fabric; planned output meets them in consumption order (Cloth, then
        // Animal Fabric) and caps the result. This single definition is shared by the
        // planner's envelopes and the resolver's needs, harvest claims and growth plan:
        // it is paid after consumption and ahead of the operating-reserve refill.
        public struct ClothingFeedstock
        {
            public double Plant, Animal;
            public double Total => Plant + Animal;
        }
        public static double ClothingNeedUnits(NeolithicConfig n, double residents, double years, double clothStock, double animalFabricStock)
            => Math.Max(0, residents * n.FabricConsumptionPerPersonTurn * years / n.ReferenceTurnYears
                - Math.Max(0, clothStock) - Math.Max(0, animalFabricStock));
        public static ClothingFeedstock ClothingNeedFeedstock(NeolithicConfig n, double residents, double years,
            double clothStock, double animalFabricStock, double plannedPlantFeedstock, double plannedAnimalFeedstock)
        {
            double units = ClothingNeedUnits(n, residents, years, clothStock, animalFabricStock);
            double perCloth = n.PlantFoodPerFabricUnit;
            double clothUnits = perCloth > 0 ? Math.Min(units, Math.Max(0, plannedPlantFeedstock) / perCloth) : 0;
            double animalUnits = Math.Min(units - clothUnits, Math.Max(0, plannedAnimalFeedstock));
            return new ClothingFeedstock { Plant = clothUnits * perCloth, Animal = animalUnits };
        }
        // Animal textile need (SimulationConfig.AnimalTextileNeedFirst): a husbandry camp living in portable shelter
        // (not a village, no fixed housing) whose only textile is Animal Fabric (it cannot make Cloth) pays its
        // residents' tent fabric with the clothing feedstock. Camps that can make Cloth keep tents behind the reserve:
        // on main's mixed worlds, protecting their tents cost 11-15% population on three of six seeds.
        public static bool AnimalTextileNeedApplies(WorldState w, Camp c)
        {
            if (!w.Config.AnimalTextileNeedFirst || !CultivationEconomy.HusbandryEnabled(c) || c.IsVillage ||
                FixedHousingAt(w, c, w.Days) > 0) return false;
            var cloth = Recipes(w.Config).FirstOrDefault(r => r.Good == CraftGood.Cloth);
            return !(cloth != null && Priority(c, CraftGood.Cloth) > 0 && RecipeAvailable(w, c, cloth));
        }
        // Fabric units the residents' portable shelter gap needs beyond the fabric left after this turn's clothing
        // consumption, at the turn's end housing (fixed stock depreciated; tents at their current units).
        public static double PortableShelterFabricNeed(WorldState w, Camp c, double residents, double years, double endDays)
        {
            var n = w.Config.Neolithic;
            if (!(n.LightHousingPeoplePerUnit > 0)) return 0;
            double gap = HousingGapPeople(w, c, residents, endDays);
            double clothingUse = residents * n.FabricConsumptionPerPersonTurn * years / n.ReferenceTurnYears;
            double spareFabric = Math.Max(0, Math.Max(0, c.Inventory.AnimalFabric - c.TradeExport(CraftGood.AnimalFabric) - c.TributeExport(CraftGood.AnimalFabric))
                - Math.Max(0, clothingUse - Math.Max(0, c.Inventory.Cloth - c.TradeExport(CraftGood.Cloth) - c.TributeExport(CraftGood.Cloth))));
            return Math.Max(0, gap / n.LightHousingPeoplePerUnit * n.AnimalFabricPerLightHousing - spareFabric);
        }
        // Harvest still required for the planned feedstock. Clothing feedstock may
        // draw on inventory beyond this turn's meals; every other feedstock only on
        // inventory beyond meals, the clothing already paid and the operating reserve.
        public static void FeedstockGaps(double food, double plantStock, double animalStock, double meals, double reserve,
            double plantFeedstock, double animalFeedstock, ClothingFeedstock clothing, out double plantGap, out double animalGap)
        {
            plantStock = Math.Max(0, plantStock); animalStock = Math.Max(0, animalStock);
            double afterMeals = Math.Max(0, food - meals);
            double plantInventory = Math.Min(plantStock, afterMeals);
            double animalInventory = Math.Min(animalStock, Math.Max(0, afterMeals - plantInventory));
            double clothingPlantInventory = Math.Min(clothing.Plant, plantInventory);
            double clothingAnimalInventory = Math.Min(clothing.Animal, animalInventory);
            double spareFood = Math.Max(0, food - meals - clothingPlantInventory - clothingAnimalInventory - reserve);
            double sparePlant = Math.Min(plantStock - clothingPlantInventory, spareFood);
            double spareAnimal = Math.Min(animalStock - clothingAnimalInventory, Math.Max(0, spareFood - sparePlant));
            plantGap = Math.Max(0, clothing.Plant - clothingPlantInventory)
                + Math.Max(0, plantFeedstock - clothing.Plant - sparePlant);
            animalGap = Math.Max(0, clothing.Animal - clothingAnimalInventory)
                + Math.Max(0, animalFeedstock - clothing.Animal - spareAnimal);
        }
        public static double FarmerMaintenanceMultiplier(Camp c) => 1;
        public static double DomesticExpectationFactor(Camp c) => c.RudimentaryExpectation;
        public static bool CanIrrigateTile(WorldState w, Camp c, int tile, out string reason)
        {
            if (!IrrigationEconomy.Enabled(w)) { reason = "Irrigation is disabled in this configuration."; return false; }
            if (c == null || !c.IsVillage || !c.People.HasTech(NeolithicTech.Irrigation)) { reason = "Requires a village with Irrigation knowledge."; return false; }
            reason = "Irrigation is planned automatically by the Elder when development food capacity is needed.";
            return IrrigationEconomy.FertileGate(w, c) && IrrigationEconomy.Opportunity(w, c) != null;
        }
        public static double HousingMultiplier(WorldState w, Camp c, double workers)
        {
            var n = w.Config.Neolithic;
            if (CopperEconomy.Enabled(w.Config))
            {
                double copperOut = Math.Max(0, c.Inventory.CopperTools) * CopperEconomy.OutputsPerCopperTool(w, c);
                double toolOut = Math.Max(0, c.Inventory.Tools) * ToolCoverageBudget.OutputsPerTool;
                double handOut = Math.Max(0, c.Inventory.HandTools);
                double totalOut = copperOut + toolOut + handOut;
                if (totalOut <= 0) return n.HandToolsHousingMultiplier;
                double needOut = Math.Max(1.0, workers);
                double useCopper = Math.Min(needOut, copperOut);
                double useTool = Math.Min(needOut - useCopper, toolOut);
                double useHand = Math.Min(needOut - useCopper - useTool, handOut);
                double used = useCopper + useTool + useHand;
                if (used <= 0) return n.HandToolsHousingMultiplier;
                return (useCopper * w.Config.Chalcolithic.CopperBuilderMultiplier
                    + useTool * n.ImprovedToolsHousingMultiplier
                    + useHand * n.HandToolsHousingMultiplier) / used;
            }
            double covered = Math.Min(workers, (c.Inventory.HandTools + c.Inventory.Tools + (c.People.HasTech(NeolithicTech.CopperWorking) ? c.Inventory.CopperTools : 0)) / n.ToolCoveragePerWorker);
            if (covered <= 0) return n.HandToolsHousingMultiplier;
            double copper = c.People.HasTech(NeolithicTech.CopperWorking) ? Math.Min(covered, c.Inventory.CopperTools / n.ToolCoveragePerWorker) : 0;
            double improved = Math.Min(covered - copper, c.Inventory.Tools / n.ToolCoveragePerWorker);
            return (copper * n.CopperToolsHousingMultiplier + improved * n.ImprovedToolsHousingMultiplier + (covered - copper - improved) * n.HandToolsHousingMultiplier) / covered;
        }
        public static void DepreciateHousing(WorldState w, Camp c, double years, int residents = -1)
        {
            var n = w.Config.Neolithic;
            double endDays = w.Days + Math.Max(0, years) * w.Config.DaysPerYear;
            double before = HousingCapacity(w, c, w.Days).Total;
            bool authoritativeCamp = ReferenceEquals(w.Camps.FirstOrDefault(x => x.Id == c.Id), c);
            if (authoritativeCamp)
            {
                MigrateLegacyFixedHousing(w, c);
                foreach (var stock in (w.FixedHousing ?? new List<FixedHousingStock>()).Where(s => s.CampId == c.Id && s.Tile == c.Tile).OrderBy(s => s.Tile))
                {
                    stock.Units = ProjectFixedHousing(w, stock, endDays); stock.LastUpdatedDays = endDays;
                }
            }
            c.Inventory.LightHousingUnits = Math.Max(0, c.Inventory.LightHousingUnits) * Math.Pow(1 - n.LightHousingDecayPerReferenceTurn, Math.Max(0, years) / n.ReferenceTurnYears);
            double after = HousingCapacity(w, c, endDays).Total;
            // Demand ledger in fixed-housing-unit equivalents of the unsheltered (and decayed) people.
            c.HousingDemand = Math.Max(0, (residents < 0 ? c.Population : residents) - after) / n.HousingPeoplePerUnit;
            c.HousingReplacementDemand = Math.Min(Math.Max(0, before - after) / n.HousingPeoplePerUnit, c.HousingDemand);
            c.HousingGrowthDemand = Math.Max(0, c.HousingDemand - c.HousingReplacementDemand);
        }
        public static double Produce(WorldState w, Camp c, CraftRecipe recipe, string role, double workerIntervals, double intervals, double usefulDemand, ref double equipmentIntervals, TurnRecord record, ToolCoverageBudget coverage = null, HousingMaterialPlan housing = null, ProductionOrder order = null)
        {
            if (!CultivationEconomy.EconomyEnabled(w, c) || !RecipeAvailable(w, c, recipe) || workerIntervals <= 0 || recipe.Rate <= 0 || usefulDemand <= 0 || intervals <= 0) return 0;
            bool specialist = role == recipe.Specialist && c.People.HasTech(recipe.Track);
            if (!specialist && (role != WorkforceRoles.Craftsperson || recipe.SpecialistOnly)) return 0;
            double rate = SpecialistProductivity.CraftRate(w, c, recipe, role);
            if (rate <= 0) return 0;
            coverage = coverage ?? new ToolCoverageBudget(w, c, intervals, equipmentIntervals);
            // Direct callers retain the public production entry point.  Give a
            // standalone Housing receipt the same source-aware policy; the
            // resolver supplies one shared plan so sequential role calls do not
            // recompute it after stock changes.
            if (recipe.ConstructionMaterial > 0 && housing == null)
            {
                var planned = Recipes(w.Config).ToDictionary(r => r.Good, r => 0d);
                planned[recipe.Good] = Math.Min(usefulDemand, recipe.Equipment
                    ? coverage.Capacity(recipe.Good, rate, workerIntervals)
                    : recipe.Good == CraftGood.HousingMaterial
                        ? (order?.HasInfrastructure == true ? coverage.HousingMaterialCapacity(rate, workerIntervals) : coverage.Capacity(recipe.Good, rate, workerIntervals))
                        : workerIntervals * rate);
                housing = MaterialEconomy.PlanHousingMaterials(w, c, Recipes(w.Config), planned, intervals * w.Config.BaseDays / w.Config.DaysPerYear, w.Days, null, order);
            }
            // The shared budget limits finished output.  The legacy equipment
            // interval argument is retained for callers but is no longer a
            // second, worker-count capacity gate.
            double labor = workerIntervals;
            // Housing Material shares its Builder pool with the assembly that will
            // consume it, so it never takes labour the assembly needs this turn.
            double amount = recipe.Good == CraftGood.HousingMaterial && order?.HasInfrastructure != true
                ? ExportedHousingMaterialLimit(coverage, rate, labor, usefulDemand, c.Inventory.HousingMaterial - c.TradeHeldForExport(CraftGood.HousingMaterial) - c.TributeHeldForExport(CraftGood.HousingMaterial), c.TradeOutstanding(CraftGood.HousingMaterial) + c.TributeOutstanding(CraftGood.HousingMaterial))
                : Math.Min(usefulDemand, recipe.Equipment
                    ? coverage.Capacity(recipe.Good, rate, labor)
                    : recipe.Good == CraftGood.HousingMaterial
                        ? coverage.HousingMaterialCapacity(rate, labor)
                        : labor * rate);
            if (recipe.Good == CraftGood.WeirConstruction)
                amount = Math.Min(amount, WeirEconomy.ConstructionLimit(w,c,order,record.StartDays+record.Duration));
            if (recipe.Good == CraftGood.KilnPots)
                amount = Math.Min(amount, Math.Max(0, KilnEconomy.Service(w, c, intervals * w.Config.BaseDays / w.Config.DaysPerYear) - c.KilnServiceUsed));
            if (recipe.Good == CraftGood.CopperSmelting)
                amount = Math.Min(amount, Math.Max(0, CopperEconomy.SmelterService(w, c, intervals * w.Config.BaseDays / w.Config.DaysPerYear) - c.SmelterServiceUsed));
            if (w.Config.Kilns != null && (recipe.Good == CraftGood.Pots || recipe.Good == CraftGood.KilnPots))
                amount = Math.Min(amount, PotDemandFromCurrentStock(w, c, intervals * w.Config.BaseDays / w.Config.DaysPerYear) + c.TradeOutstanding(CraftGood.Pots) + c.TributeOutstanding(CraftGood.Pots));
            double laborToolLimit = amount;
            var inv = c.Inventory;
            if (recipe.Stone > 0) amount = Math.Min(amount, inv.Stone / recipe.Stone);
            if (recipe.Clay > 0) amount = Math.Min(amount, inv.Clay / recipe.Clay);
            if (recipe.Wood > 0) amount = Math.Min(amount, inv.Wood / recipe.Wood);
            if (recipe.CopperOre > 0) amount = Math.Min(amount, inv.CopperOre / recipe.CopperOre);
            double materialLimit = amount;
            double openingPlantFood = c.PlantFood, openingAnimalFood = c.AnimalFood;
            if (recipe.PlantFood > 0) amount = Math.Min(amount, c.PlantFood / recipe.PlantFood);
            if (recipe.AnimalFood > 0) amount = Math.Min(amount, c.AnimalFood / recipe.AnimalFood);
            double foodLimit = amount;
            // Goods already made for export or tribute after production are not inputs.
            if (IsInfrastructureGood(recipe.Good)) amount = Math.Min(amount, InfrastructureDemand(order, recipe.Good));
            if (recipe.AnimalFabric > 0) amount = Math.Min(amount, Math.Max(0, inv.AnimalFabric - c.TradeHeldForExport(CraftGood.AnimalFabric) - c.TributeHeldForExport(CraftGood.AnimalFabric)) / recipe.AnimalFabric);
            if (recipe.HousingMaterial > 0) amount = Math.Min(amount, Math.Max(0, inv.HousingMaterial - c.TradeHeldForExport(CraftGood.HousingMaterial) - c.TributeHeldForExport(CraftGood.HousingMaterial)) / recipe.HousingMaterial);
            if (recipe.CopperIngots > 0) amount = Math.Min(amount, Math.Max(0, inv.CopperIngots - c.TradeHeldForExport(CraftGood.CopperSmelting) - c.TributeHeldForExport(CraftGood.CopperSmelting)) / recipe.CopperIngots);
            // A recipe ranked below Housing Material leaves the Wood/Clay its
            // unfinished claim needs, whichever role happens to run first.
            if (housing != null && recipe.ConstructionMaterial <= 0 && (recipe.Wood > 0 || recipe.Clay > 0))
                amount = housing.LimitDirect(inv.Wood, inv.Clay, recipe, amount);
            if (recipe.ConstructionMaterial > 0)
            {
                if (housing == null) amount = Math.Min(amount, (inv.Wood + inv.Clay) / recipe.ConstructionMaterial);
                else amount = housing.LimitHousing(c, amount, recipe.ConstructionMaterial, out _, out _);
            }
            double dependencyLimit = amount;
            // Goods storage (Docs/PlannerTradeStorageDesign.md §3): an addition is cut to what fits; nothing is destroyed.
            double storageRoom = c.GoodsStorage?.RoomUnits(c) ?? double.PositiveInfinity;
            if (c.GoodsStorage != null) amount = c.GoodsStorage.Limit(c, recipe.Good, amount, recipe.AnimalFabric, recipe.HousingMaterial);
            if (ResolutionMetrics.CaptureCraftWorkDiagnostics)
                record.ProductionLimits.Add(new ProductionLimitDiagnostic
                {
                    Camp = c.Id, Good = recipe.Good, Role = role, Requested = usefulDemand,
                    LaborToolLimit = laborToolLimit, MaterialLimit = materialLimit,
                    FoodLimit = foodLimit, DependencyLimit = dependencyLimit, StorageLimit = amount,
                    OpeningPlantFood = openingPlantFood, OpeningAnimalFood = openingAnimalFood,
                    OpeningStone = inv.Stone, OpeningClay = inv.Clay, OpeningWood = inv.Wood,
                    StorageRoomUnits = storageRoom
                });
            if (amount <= 1e-12) return 0;
            double wood = amount * recipe.Wood, clay = amount * recipe.Clay;
            if (recipe.ConstructionMaterial > 0)
            {
                if (housing == null)
                {
                    double materials = amount * recipe.ConstructionMaterial;
                    wood += Math.Min(inv.Wood, materials); clay += materials - Math.Min(inv.Wood, materials);
                }
                else housing.LimitHousing(c, amount, recipe.ConstructionMaterial, out wood, out clay);
            }
            double handBeforeBudget = recipe.Equipment ? coverage.HandToolsConsumed : 0;
            double toolsBeforeBudget = recipe.Equipment ? coverage.ToolsConsumed : 0;
            double copperBeforeBudget = recipe.Equipment ? coverage.CopperToolsConsumed : 0;
            bool chalcolithic = CopperEconomy.Enabled(w.Config);
            double lithicCov = chalcolithic && (recipe.Good == CraftGood.HandTools || recipe.Good == CraftGood.Tools)
                ? CopperEconomy.ToolmakingCoverage(w, c) : 0;
            double used = recipe.Equipment ? coverage.Spend(recipe.Good, rate, amount)
                : recipe.Good == CraftGood.HousingMaterial
                    ? (order?.HasInfrastructure == true ? coverage.HousingMaterialTime(rate, amount) : coverage.Time(recipe.Good, rate, amount))
                    : amount / rate;
            // Spend reports cumulative budget use. Debit only this receipt's
            // delta while keeping the budget shared across all production calls.
            double consumedHand = recipe.Equipment ? coverage.HandToolsConsumed - handBeforeBudget : 0;
            double consumedTools = recipe.Equipment ? coverage.ToolsConsumed - toolsBeforeBudget : 0;
            double consumedCopper = recipe.Equipment ? coverage.CopperToolsConsumed - copperBeforeBudget : 0;
            inv.HandTools -= consumedHand; inv.Tools -= consumedTools;
            double actualCopperWorn = 0, recoveredIngots = 0;
            if (chalcolithic)
            {
                if (consumedCopper > 0)
                {
                    recoveredIngots += CopperEconomy.ApplyToolWear(w, c, consumedCopper, out double eqWorn);
                    actualCopperWorn += eqWorn;
                }
                if (lithicCov > 0)
                {
                    double outPerTool = CopperEconomy.OutputsPerCopperTool(w, c);
                    if (outPerTool > 0)
                    {
                        double lithicWear = lithicCov * used / (outPerTool * 4.0);
                        recoveredIngots += CopperEconomy.ApplyToolWear(w, c, lithicWear, out double lithWorn);
                        actualCopperWorn += lithWorn;
                        coverage.DebitCopperTools(lithWorn);
                    }
                }
            }
            double copperOreUsed = amount * recipe.CopperOre, copperIngotsUsed = amount * recipe.CopperIngots;
            inv.Stone -= amount * recipe.Stone; inv.Wood -= wood; inv.Clay -= clay; c.PlantFood -= amount * recipe.PlantFood; c.AnimalFood -= amount * recipe.AnimalFood; inv.AnimalFabric -= amount * recipe.AnimalFabric; inv.HousingMaterial -= amount * recipe.HousingMaterial;
            if (copperOreUsed > 0) { inv.CopperOre -= copperOreUsed; if (inv.CopperOre < 0 && inv.CopperOre > -1e-12) inv.CopperOre = 0; }
            if (copperIngotsUsed > 0) { inv.CopperIngots -= copperIngotsUsed; if (inv.CopperIngots < 0 && inv.CopperIngots > -1e-12) inv.CopperIngots = 0; }
            if (housing != null) housing.CompleteDirect(recipe, amount);
            switch (recipe.Good) { case CraftGood.HandTools: inv.HandTools += amount; break; case CraftGood.Pots: inv.Pots += amount; break; case CraftGood.KilnPots: inv.Pots += amount; c.KilnServiceUsed += amount; break; case CraftGood.KilnConstruction: case CraftGood.WeirConstruction: case CraftGood.SmelterConstruction: case CraftGood.FortificationConstruction: case CraftGood.FortificationMaintenance: break; case CraftGood.CopperSmelting: inv.CopperIngots += amount; c.SmelterServiceUsed += amount; break; case CraftGood.CopperTools: inv.CopperTools += amount; break; case CraftGood.CopperWeapons: inv.CopperWeapons += amount; break; case CraftGood.Cloth: inv.Cloth += amount; break; case CraftGood.FarmTools: inv.FarmTools += amount; break; case CraftGood.Housing: AddFixedHousing(w, c, amount, record.Duration > 0 ? record.StartDays + record.Duration : w.Days + intervals * w.Config.BaseDays); break; case CraftGood.Tools: inv.Tools += amount; break; case CraftGood.AnimalFabric: inv.AnimalFabric += amount; break; case CraftGood.LightHousing: inv.LightHousingUnits += amount; break; case CraftGood.HerdingTools: inv.HerdingTools += amount; break; case CraftGood.HousingMaterial: inv.HousingMaterial += amount; break; case CraftGood.FishingTools: inv.FishingTools += amount; break; case CraftGood.CanalConstruction: case CraftGood.CanalMaintenance: IrrigationEconomy.Produce(w, c, recipe.Good, amount, order, record.StartDays + record.Duration); break; case CraftGood.CivicConstruction: case CraftGood.CivicMaintenance: case CraftGood.SanitationConstruction: case CraftGood.SanitationMaintenance: break; default: throw new ArgumentOutOfRangeException(nameof(recipe.Good), recipe.Good, "Unknown craft good."); }
            // Output first fills what this camp still owes for export/tribute; tools made for export/tribute are not this turn's coverage.
            double forExport = c.TradeOwed == null ? 0 : Math.Min(amount, Math.Max(0, c.TradeOwed[(int)recipe.Good]));
            if (forExport > 0) c.TradeOwed[(int)recipe.Good] -= forExport;
            double forTribute = c.TributeOwed == null ? 0 : Math.Min(Math.Max(0, amount - forExport), Math.Max(0, c.TributeOwed[(int)recipe.Good]));
            if (forTribute > 0) c.TributeOwed[(int)recipe.Good] -= forTribute;
            coverage.Credit(recipe.Good, Math.Max(0, amount - forExport - forTribute));
            record.Production.Add(new ProductionReceipt { Camp = c.Id, Good = recipe.Good, Role = role, Output = amount, WorkerIntervals = used, Stone = amount * recipe.Stone, Clay = clay, Wood = wood, PlantFood = amount * recipe.PlantFood, AnimalFood = amount * recipe.AnimalFood, AnimalFabric = amount * recipe.AnimalFabric, HousingMaterial = amount * recipe.HousingMaterial, CopperOre = copperOreUsed, CopperIngots = copperIngotsUsed, CopperIngotsRecovered = recoveredIngots, EquipmentWorkerIntervals = recipe.Equipment ? used : 0, HandToolsConsumed = consumedHand, ToolsConsumed = consumedTools, CopperToolsConsumed = actualCopperWorn });
            double foodUsed = amount * (recipe.PlantFood + recipe.AnimalFood);
            if (foodUsed > 0)
            {
                var demographic = FindDemographic(record, c.Id);
                if (demographic != null) demographic.ManufacturingFood += foodUsed;
            }
            double work = amount / recipe.Rate;
            KilnEconomy.Record(w, c, recipe, role, work);
            CopperEconomy.RecordCraft(w, c, recipe, role, work);
            AgriculturalTechnology.RecordCraft(w, c, recipe, role, work);
            SubsistenceTechnology.RecordCraft(w, c, recipe, role, work);
            c.People.CraftExperience.TryGetValue(recipe.Track, out double experience); c.People.CraftExperience[recipe.Track] = experience + work;
            if (experience + work >= w.Config.Neolithic.CraftMasteryThreshold && !c.People.HasTech(recipe.Track))
            {
                c.People.NeolithicTechnologies.Add(recipe.Track);
                foreach (string unlocked in WorkforceRoles.All.Where(role => EconomicIntents.RequiredTechnology(role) == recipe.Track))
                    if (!c.People.UnlockedSpecialists.Contains(unlocked)) c.People.UnlockedSpecialists.Add(unlocked);
            }
            return used;
        }
        private static DemographicReport FindDemographic(TurnRecord record, int campId)
        {
            var list = record?.Demographics;
            if (list == null || list.Count == 0) return null;
            int lo = 0, hi = list.Count - 1;
            while (lo <= hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                int id = list[mid].Camp;
                if (id == campId) return list[mid];
                if (id < campId) lo = mid + 1; else hi = mid - 1;
            }
            for (int i = 0; i < list.Count; i++)
                if (list[i].Camp == campId) return list[i];
            return null;
        }
        // The roles that may make a recipe owed for export, best first: its specialist when the camp has the technology,
        // then a Craftsperson unless the recipe is specialist-only (Docs/PlannerTradeStorageDesign.md §2 P4).
        internal static IEnumerable<string> ExportRoles(Camp c, CraftRecipe recipe)
        {
            if (c.People.HasTech(recipe.Track)) yield return recipe.Specialist;
            if (!recipe.SpecialistOnly) yield return WorkforceRoles.Craftsperson;
        }
        // resolveNeeds = false leaves needs to the caller, which settles after-production trade first (Docs/Trade.md).
        public static void ResolveCampNeolithic(WorldState w, Camp c, TurnHorizon horizon, TurnRecord record, double gatheringWorkerIntervals = 0, TurnNeeds needs = null, bool resolveNeeds = true)
            => ResolveCampNeolithic(w, c, horizon.ReferenceIntervals, horizon.Years, record, gatheringWorkerIntervals, needs, resolveNeeds);
        public static void ResolveCampNeolithic(WorldState w, Camp c, double intervals, double years, TurnRecord record, double gatheringWorkerIntervals = 0, TurnNeeds needs = null, bool resolveNeeds = true)
        {
            if (c.Population <= 0) return;
            int residents = needs?.Residents ?? c.Population;
            // Goods this camp makes for export are held back from its recipes while it produces; the reserve is
            // transient and cleared before needs (Docs/Trade.md).
            c.TradeExports = (double[])needs?.Exports?.Clone(); c.TradeOwed = (double[])c.TradeExports?.Clone();
            DepreciateHousing(w, c, years, residents);
            DepreciatePots(w, c, years);
            double civicMaintPaid = 0, civicBuilt = 0, sanitMaintPaid = 0, sanitBuilt = 0, kilnBuilt = 0, weirBuilt = 0, smelterBuilt = 0, fortMaintPaid = 0, fortBuilt = 0;
            c.KilnServiceUsed = 0;
            c.SmelterServiceUsed = 0;
            if (CultivationEconomy.EconomyEnabled(w, c))
            {
                var recipes = Recipes(w.Config);
                double equipment = (c.Inventory.HandTools + c.Inventory.Tools + (c.People.HasTech(NeolithicTech.CopperWorking) ? c.Inventory.CopperTools : 0)) * intervals / w.Config.Neolithic.ToolCoveragePerWorker;
                var coverage = new ToolCoverageBudget(w, c, intervals);
                var housing = MaterialEconomy.Gather(w, c, recipes, intervals, years, gatheringWorkerIntervals, ref equipment, record, true, true, needs);
                if (CopperEconomy.Enabled(w.Config)) coverage.SyncCopperTools(c.Inventory.CopperTools);
                var produced = new Dictionary<CraftGood, double>();
                var roles = WorkforceRoles.Specialists.Concat(new[] { WorkforceRoles.Craftsperson }).ToArray();
                var laborByRole = roles.ToDictionary(role => role, role => CultivationEconomy.Workers(c, role) * intervals);
                if (PolityEconomy.Enabled(w) && c.CorveeBuilderYears > 1e-12 && years > 1e-12)
                {
                    string corveeRole = c.People != null && c.People.HasTech(NeolithicTech.Construction)
                        ? WorkforceRoles.Builder : WorkforceRoles.Craftsperson;
                    laborByRole[corveeRole] += c.CorveeBuilderYears * (intervals / years);
                }
                // The Value order (when this camp has one) fixes the order in which
                // recipes claim shared tool coverage and material; the planner and
                // forecast walk the same sequence.
                var order = needs?.Order;
                var orderedRecipes = ProductionOrder.Sort(recipes, good => Priority(c, good), order);
                var steps = ProductionOrder.Steps(orderedRecipes, order != null).ToArray();
                // Resolve an acyclic aggregate input balance: non-equipment
                // toolmaking supplies the same turn's equipment service ledger.
                // The two sweeps are dependency order, not production dates.
                for (int balanceLayer = 0; balanceLayer < 2; balanceLayer++)
                {
                    // Agreed exports and made-to-order tribute first (claim-first, Docs/PlannerTradeStorageDesign.md §2 P4):
                    // in recipe order, each owed good takes labour, tool time and inputs before this turn's own recipes.
                    if (c.TradeOwed != null || c.TributeOwed != null)
                        foreach (var recipe in recipes)
                        {
                            bool toolGood = IsSupplyLayerGood(recipe.Good);
                            if (toolGood != (balanceLayer == 0)) continue;
                            if (!RecipeAvailable(w, c, recipe)) continue;
                            foreach (var role in ExportRoles(c, recipe))
                            {
                                double owed = (c.TradeOwed != null ? Math.Max(0, c.TradeOwed[(int)recipe.Good]) : 0)
                                    + (c.TributeOwed != null ? Math.Max(0, c.TributeOwed[(int)recipe.Good]) : 0);
                                if (!(owed > 1e-12)) break;
                                int before = record.Production.Count;
                                laborByRole[role] -= Produce(w, c, recipe, role, laborByRole[role], intervals, owed, ref equipment, record, coverage, null, order);
                                if (record.Production.Count <= before) continue;
                                double output = record.Production[record.Production.Count - 1].Output;
                                housing?.CompleteDirect(recipe, output);
                                produced[recipe.Good] = (produced.TryGetValue(recipe.Good, out double prior) ? prior : 0) + output;
                            }
                        }
                    foreach (var (role, recipe) in steps)
                    {
                        bool toolInput = IsSupplyLayerGood(recipe.Good);
                        if (toolInput != (balanceLayer == 0)) continue;
                        if (!RecipeAvailable(w, c, recipe)) continue;
                        if (Priority(c, recipe.Good) <= 0) continue;
                        double labor = laborByRole[role];
                        double target = needs?.Production != null
                            ? Math.Max(0, (needs.Production.TryGetValue(recipe.Good, out double plannedTarget) ? plannedTarget : 0) - (produced.TryGetValue(recipe.Good, out double made) ? made : 0))
                            : Demand(w, c, recipe.Good, years, -1, true, true, null, order);
                        int before = record.Production.Count;
                        labor -= Produce(w, c, recipe, role, labor, intervals, target, ref equipment, record, coverage, housing, order);
                        laborByRole[role] = labor;
                        housing?.Settle(recipe, role);
                        if (record.Production.Count > before)
                            produced[recipe.Good] = (produced.TryGetValue(recipe.Good, out double prior) ? prior : 0) + record.Production[record.Production.Count - 1].Output;
                    }
                }
                produced.TryGetValue(CraftGood.KilnConstruction, out kilnBuilt);
                produced.TryGetValue(CraftGood.WeirConstruction, out weirBuilt);
                produced.TryGetValue(CraftGood.SmelterConstruction, out smelterBuilt);
                produced.TryGetValue(CraftGood.FortificationMaintenance, out fortMaintPaid);
                produced.TryGetValue(CraftGood.FortificationConstruction, out fortBuilt);
                produced.TryGetValue(CraftGood.CivicMaintenance, out civicMaintPaid);
                produced.TryGetValue(CraftGood.CivicConstruction, out civicBuilt);
                produced.TryGetValue(CraftGood.SanitationMaintenance, out sanitMaintPaid);
                produced.TryGetValue(CraftGood.SanitationConstruction, out sanitBuilt);
            }
            // Atomic post-Layer-1 commit outside EconomyEnabled so existing CivicCapital still decays analytically.
            CivicGovernance.CommitCapitals(w, c, years, civicMaintPaid, civicBuilt, sanitMaintPaid, sanitBuilt);
            KilnEconomy.Commit(w, c, kilnBuilt, record.StartDays + record.Duration);
            CopperEconomy.CommitSmelter(w, c, smelterBuilt, record.StartDays + record.Duration);
            WeirEconomy.Commit(w,c,needs?.Order,weirBuilt,record.StartDays+record.Duration);
            WarfareEconomy.CommitFortification(w, c, years, fortMaintPaid, fortBuilt, needs?.Order?.FortificationUpgradeToTier2 == true, record.StartDays + record.Duration);
            c.TradeExports = null; c.TradeOwed = null;
            if (resolveNeeds) ResolveNeeds(w, c, years, residents);
        }

        internal sealed class CampNeolithicStage
        {
            internal Camp Camp;
            internal int Residents;
            internal bool EconomyEnabled;
            internal CraftRecipe[] Recipes;
            internal double Equipment;
            internal ToolCoverageBudget Coverage;
            internal HousingMaterialPlan Housing;
            internal TurnNeeds Needs;
        }

        // Step 4a of the 3-step material barrier (Docs/TurnResolutionPasses.md): run depreciation and
        // local radius-1 MaterialEconomy.Gather before Step 4b distant Perform Expedition extraction.
        internal static CampNeolithicStage BeginCampNeolithic(WorldState w, Camp c, TurnHorizon horizon, TurnRecord record,
            double gatheringWorkerIntervals = 0, TurnNeeds needs = null)
        {
            if (c.Population <= 0) return null;
            double intervals = horizon.ReferenceIntervals, years = horizon.Years;
            int residents = needs?.Residents ?? c.Population;
            c.TradeExports = (double[])needs?.Exports?.Clone(); c.TradeOwed = (double[])c.TradeExports?.Clone();
            DepreciateHousing(w, c, years, residents);
            DepreciatePots(w, c, years);
            c.KilnServiceUsed = 0;
            c.SmelterServiceUsed = 0;
            var stage = new CampNeolithicStage
            {
                Camp = c,
                Residents = residents,
                EconomyEnabled = CultivationEconomy.EconomyEnabled(w, c),
                Needs = needs
            };
            if (stage.EconomyEnabled)
            {
                stage.Recipes = Recipes(w.Config);
                double equipment = (c.Inventory.HandTools + c.Inventory.Tools + (c.People.HasTech(NeolithicTech.CopperWorking) ? c.Inventory.CopperTools : 0)) * intervals / w.Config.Neolithic.ToolCoveragePerWorker;
                stage.Coverage = new ToolCoverageBudget(w, c, intervals);
                stage.Housing = MaterialEconomy.Gather(w, c, stage.Recipes, intervals, years, gatheringWorkerIntervals, ref equipment, record, true, true, needs);
                if (CopperEconomy.Enabled(w.Config)) stage.Coverage.SyncCopperTools(c.Inventory.CopperTools);
                stage.Equipment = equipment;
            }
            return stage;
        }

        // Step 4c of the 3-step material barrier: refresh HousingMaterialPlan if Clay or Wood was delivered
        // by Step 4b Perform Expedition, then run crafting, capital commits, and ResolveNeeds.
        internal static void FinishCampNeolithic(WorldState w, CampNeolithicStage stage, TurnHorizon horizon, TurnRecord record,
            bool resolveNeeds, bool refreshHousing)
        {
            if (stage == null || stage.Camp == null || stage.Camp.Population <= 0) return;
            var c = stage.Camp;
            double intervals = horizon.ReferenceIntervals, years = horizon.Years;
            double civicMaintPaid = 0, civicBuilt = 0, sanitMaintPaid = 0, sanitBuilt = 0, kilnBuilt = 0, weirBuilt = 0, smelterBuilt = 0, fortMaintPaid = 0, fortBuilt = 0;
            if (stage.EconomyEnabled)
            {
                var recipes = stage.Recipes;
                double equipment = stage.Equipment;
                var coverage = stage.Coverage;
                if (CopperEconomy.Enabled(w.Config)) coverage.SyncCopperTools(c.Inventory.CopperTools);
                var needs = stage.Needs;
                var order = needs?.Order;
                var housing = stage.Housing;
                if (refreshHousing)
                {
                    double endDays = record.StartDays + record.Duration;
                    var plannedForHousing = needs?.Production
                        ?? MaterialEconomy.Forecast(w, c, recipes, intervals, years, equipment, false, -1, true, true, order: order);
                    housing = MaterialEconomy.PlanHousingMaterials(w, c, recipes, plannedForHousing, years, endDays, Array.Empty<KnownMaterialSource>(), order);
                }
                var produced = new Dictionary<CraftGood, double>();
                var roles = WorkforceRoles.Specialists.Concat(new[] { WorkforceRoles.Craftsperson }).ToArray();
                var laborByRole = roles.ToDictionary(role => role, role => CultivationEconomy.Workers(c, role) * intervals);
                if (PolityEconomy.Enabled(w) && c.CorveeBuilderYears > 1e-12 && years > 1e-12)
                {
                    string corveeRole = c.People != null && c.People.HasTech(NeolithicTech.Construction)
                        ? WorkforceRoles.Builder : WorkforceRoles.Craftsperson;
                    laborByRole[corveeRole] += c.CorveeBuilderYears * (intervals / years);
                }
                var orderedRecipes = ProductionOrder.Sort(recipes, good => Priority(c, good), order);
                var steps = ProductionOrder.Steps(orderedRecipes, order != null).ToArray();
                for (int balanceLayer = 0; balanceLayer < 2; balanceLayer++)
                {
                    if (c.TradeOwed != null || c.TributeOwed != null)
                        foreach (var recipe in recipes)
                        {
                            bool toolGood = IsSupplyLayerGood(recipe.Good);
                            if (toolGood != (balanceLayer == 0)) continue;
                            if (!RecipeAvailable(w, c, recipe)) continue;
                            foreach (var role in ExportRoles(c, recipe))
                            {
                                double owed = (c.TradeOwed != null ? Math.Max(0, c.TradeOwed[(int)recipe.Good]) : 0)
                                    + (c.TributeOwed != null ? Math.Max(0, c.TributeOwed[(int)recipe.Good]) : 0);
                                if (!(owed > 1e-12)) break;
                                int before = record.Production.Count;
                                laborByRole[role] -= Produce(w, c, recipe, role, laborByRole[role], intervals, owed, ref equipment, record, coverage, null, order);
                                if (record.Production.Count <= before) continue;
                                double output = record.Production[record.Production.Count - 1].Output;
                                housing?.CompleteDirect(recipe, output);
                                produced[recipe.Good] = (produced.TryGetValue(recipe.Good, out double prior) ? prior : 0) + output;
                            }
                        }
                    foreach (var (role, recipe) in steps)
                    {
                        bool toolInput = IsSupplyLayerGood(recipe.Good);
                        if (toolInput != (balanceLayer == 0)) continue;
                        if (!RecipeAvailable(w, c, recipe)) continue;
                        if (Priority(c, recipe.Good) <= 0) continue;
                        double labor = laborByRole[role];
                        double target = needs?.Production != null
                            ? Math.Max(0, (needs.Production.TryGetValue(recipe.Good, out double plannedTarget) ? plannedTarget : 0) - (produced.TryGetValue(recipe.Good, out double made) ? made : 0))
                            : Demand(w, c, recipe.Good, years, -1, true, true, null, order);
                        int before = record.Production.Count;
                        labor -= Produce(w, c, recipe, role, labor, intervals, target, ref equipment, record, coverage, housing, order);
                        laborByRole[role] = labor;
                        housing?.Settle(recipe, role);
                        if (record.Production.Count > before)
                            produced[recipe.Good] = (produced.TryGetValue(recipe.Good, out double prior) ? prior : 0) + record.Production[record.Production.Count - 1].Output;
                    }
                }
                produced.TryGetValue(CraftGood.KilnConstruction, out kilnBuilt);
                produced.TryGetValue(CraftGood.WeirConstruction, out weirBuilt);
                produced.TryGetValue(CraftGood.SmelterConstruction, out smelterBuilt);
                produced.TryGetValue(CraftGood.FortificationMaintenance, out fortMaintPaid);
                produced.TryGetValue(CraftGood.FortificationConstruction, out fortBuilt);
                produced.TryGetValue(CraftGood.CivicMaintenance, out civicMaintPaid);
                produced.TryGetValue(CraftGood.CivicConstruction, out civicBuilt);
                produced.TryGetValue(CraftGood.SanitationMaintenance, out sanitMaintPaid);
                produced.TryGetValue(CraftGood.SanitationConstruction, out sanitBuilt);
            }
            CivicGovernance.CommitCapitals(w, c, years, civicMaintPaid, civicBuilt, sanitMaintPaid, sanitBuilt);
            KilnEconomy.Commit(w, c, kilnBuilt, record.StartDays + record.Duration);
            CopperEconomy.CommitSmelter(w, c, smelterBuilt, record.StartDays + record.Duration);
            WeirEconomy.Commit(w, c, stage.Needs?.Order, weirBuilt, record.StartDays + record.Duration);
            WarfareEconomy.CommitFortification(w, c, years, fortMaintPaid, fortBuilt, stage.Needs?.Order?.FortificationUpgradeToTier2 == true, record.StartDays + record.Duration);
            c.TradeExports = null; c.TradeOwed = null;
            if (resolveNeeds) ResolveNeeds(w, c, years, stage.Residents);
        }
        private static double CombinedCohesionMultiplier(WorldState w, Camp c)
        {
            double civic = CivicGovernance.CohesionMultiplier(w, c);
            return WarfareEconomy.Enabled(w) ? civic * WarfareEconomy.CohesionMultiplier(w, c) : civic;
        }
        // Derived social-cohesion scale (Docs/SocialCohesion.md): N_s = N_band (1 + k H) * civicMultiplier.
        public static double CohesionScale(NeolithicConfig n, double housingShare, double civicMultiplier = 1)
        {
            double baseScale = n.CohesionBandScale * (1 + n.CohesionHousingGain * Numbers.Clamp(housingShare, 0, 1));
            return civicMultiplier == 1 ? baseScale : baseScale * Math.Max(1e-12, civicMultiplier);
        }
        // S(N) = exp(-(N / N_s)^beta): the single shared social-cohesion multiplier at an explicit housing share.
        public static double SocialCohesion(NeolithicConfig n, double housingShare, double population, double civicMultiplier = 1)
            => Math.Exp(-Math.Pow(Math.Max(0, population) / CohesionScale(n, housingShare, civicMultiplier), n.SocialCohesionExponent));
        // Pure: the camp's committed housing capacity at the present clock, evaluated at the cohort size N.
        public static double CohesionScale(WorldState w, Camp c, double population)
            => CohesionScale(w.Config.Neolithic, HousingShare(w.Config.Neolithic, HousingCapacity(w, c, w.Days), population), CombinedCohesionMultiplier(w, c));
        public static double SocialCohesion(WorldState w, Camp c, double population)
        {
            var n = w.Config.Neolithic;
            return SocialCohesion(n, HousingShare(n, HousingCapacity(w, c, w.Days), population), population, CombinedCohesionMultiplier(w, c));
        }
        public static void ResolveNeeds(WorldState w, Camp c, double years, int residents = -1)
        {
            var n = w.Config.Neolithic;
            int cohort = residents < 0 ? c.Population : residents;
            double required = cohort * n.FabricConsumptionPerPersonTurn * years / n.ReferenceTurnYears;
            double cloth = Math.Min(required, c.Inventory.Cloth); c.Inventory.Cloth -= cloth;
            double animal = Math.Min(Math.Max(0, required - cloth), c.Inventory.AnimalFabric); c.Inventory.AnimalFabric -= animal;
            c.ResolvedClothConsumed = cloth; c.ResolvedAnimalFabricConsumed = animal;
            c.FabricConsumed = cloth + animal;
            c.ClothPerCapita = required > 0 ? c.FabricConsumed / required : 1;
            // The resolver calls this after DepreciateHousing has already aged
            // existing fixed and portable shelter through the generation.
            var shelter = HousingCapacity(w, c, w.Days);
            c.HousingPerCapita = HousingCoverage(shelter, cohort);
            c.StationaryYears += years;
            c.RudimentaryExpectation = n.RudimentaryExpectationFloor + (1 - n.RudimentaryExpectationFloor) * Numbers.Clamp(c.StationaryYears / n.RudimentaryExpectationRampYears, 0, 1);
            double clothing = 1 - c.RudimentaryExpectation * (1 - c.ClothPerCapita), housing = 1 - c.RudimentaryExpectation * (1 - c.HousingPerCapita);
            double baseQoL = c.FoodNeedsMetRatio * c.WaterNeedsMetRatio * (n.RudimentaryWeightClothing * clothing + n.RudimentaryWeightHousing * housing)
                * SocialCohesion(n, HousingShare(n, shelter, cohort), cohort, CombinedCohesionMultiplier(w, c));
            double qol = CivicGovernance.Enabled(w.Config)
                ? Numbers.Clamp(baseQoL * CivicGovernance.QoLEqualityMultiplier(w, c), 0, 1)
                : baseQoL;
            if (WarfareEconomy.Enabled(w))
                qol = Numbers.Clamp(qol * WarfareEconomy.AusterityQoLMultiplier(w, c), 0, 1);
            c.QoL = qol;
        }

        // Reconcile the existing composite experienced-welfare signal with the physical coverage that the demographic
        // integrator actually realized. This changes no utility weights or reward definition: QoL remains food * water *
        // expected clothing/housing coverage * social cohesion, and is never read back into birth or death hazards.
        public static void CommitExperiencedWelfare(WorldState w, Camp c, double experiencedPopulation,
            double nutrition, double clothingCoverage, double housingCoverage)
        {
            var n = w.Config.Neolithic;
            double people = Math.Max(0, experiencedPopulation);
            var shelter = HousingCapacity(w, c, w.Days);
            c.FoodNeedsMetRatio = Numbers.Clamp(nutrition, 0, 1);
            c.ClothPerCapita = Numbers.Clamp(clothingCoverage, 0, 1);
            c.HousingPerCapita = Numbers.Clamp(housingCoverage, 0, 1);
            double clothing = 1 - c.RudimentaryExpectation * (1 - c.ClothPerCapita);
            double housing = 1 - c.RudimentaryExpectation * (1 - c.HousingPerCapita);
            double baseQoL = c.FoodNeedsMetRatio * c.WaterNeedsMetRatio
                * (n.RudimentaryWeightClothing * clothing + n.RudimentaryWeightHousing * housing)
                * SocialCohesion(n, HousingShare(n, shelter, people), people, CombinedCohesionMultiplier(w, c));
            double qol = CivicGovernance.Enabled(w.Config)
                ? Numbers.Clamp(baseQoL * CivicGovernance.QoLEqualityMultiplier(w, c), 0, 1)
                : baseQoL;
            if (WarfareEconomy.Enabled(w))
                qol = Numbers.Clamp(qol * WarfareEconomy.AusterityQoLMultiplier(w, c), 0, 1);
            c.QoL = qol;
        }
    }
}
