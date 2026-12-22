using System;

namespace Anthropocene.Simulation
{
    // One O(1), deterministic concentration rule for every specialist forecast
    // and authoritative receipt. It never applies to Gatherers or
    // Craftspersons, and a specialist qualifies only on the matching task.
    public static class SpecialistProductivity
    {
        public static double Multiplier(NeolithicConfig config, double residentPopulation)
        {
            double aboveOnset = Math.Max(0, residentPopulation - config.SpecialistScaleOnsetPopulation);
            if (!(aboveOnset > 0) || !(config.SpecialistScaleMaxBonus > 0)) return 1;
            return 1 + config.SpecialistScaleMaxBonus * (1 - Math.Exp(-aboveOnset / config.SpecialistScalePopulation));
        }

        public static double CraftRate(WorldState world, Camp camp, CraftRecipe recipe, string role, double residentPopulation = -1)
        {
            bool specialist = role == recipe.Specialist && camp.People.HasTech(recipe.Track);
            double rate;
            if (specialist)
            {
                rate = recipe.Rate * Multiplier(world.Config.Neolithic, residentPopulation < 0 ? camp.Population : residentPopulation);
                if (role == WorkforceRoles.Builder && NeolithicProduction.IsInfrastructureGood(recipe.Good) && CivicGovernance.Enabled(world.Config))
                    rate *= CivicGovernance.PublicWorksMobilizationMultiplier(world, camp);
            }
            else if (role == WorkforceRoles.Craftsperson && !recipe.SpecialistOnly)
            {
                rate = recipe.Rate * world.Config.Neolithic.GeneralistTaskEfficiency;
            }
            else
            {
                return 0;
            }
            if (CopperEconomy.Enabled(world.Config) && (recipe.Good == CraftGood.HandTools || recipe.Good == CraftGood.Tools))
                rate *= CopperEconomy.ToolmakingMultiplier(world, camp, residentPopulation);
            return rate;
        }

        public static double ExtractionRate(WorldState world, Camp camp, MaterialId material, string role, double residentPopulation = -1)
        {
            var config = world.Config.Neolithic;
            bool specialist = role == MaterialEconomy.Specialist(material) &&
                camp.People.HasTech(EconomicIntents.RequiredTechnology(role));
            double rate;
            if (specialist)
                rate = config.SpecialistMaterialExtractionRate * Multiplier(config, residentPopulation < 0 ? camp.Population : residentPopulation);
            else if (role == WorkforceRoles.Gatherer)
                rate = config.SpecialistMaterialExtractionRate * config.GeneralistTaskEfficiency;
            else
                return 0;
            if (material == MaterialId.Wood && CopperEconomy.Enabled(world.Config))
                rate *= CopperEconomy.WoodcuttingMultiplier(world, camp, residentPopulation);
            return rate;
        }

        // Pure estimator form for a not-yet-founded daughter. The caller has
        // already proved that the inherited Society owns the matching task.
        internal static double SpecialistRate(NeolithicConfig config, double baseRate, double residentPopulation)
            => baseRate * Multiplier(config, residentPopulation);
    }
}
