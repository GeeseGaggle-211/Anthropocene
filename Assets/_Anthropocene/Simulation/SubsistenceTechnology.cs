using System;
using System.Linq;

namespace Anthropocene.Simulation
{
    // These are refinements of existing production, never a second animal-food
    // receipt or a second fishing stock. Newly learned techniques start next turn.
    public static class SubsistenceTechnology
    {
        public const string Netmaking = "Netmaking", Dairying = "Dairying";
        public static bool DairySpecies(string species) => species == "goat" || species == "cattle" || species == "camel" || species == "horse";
        public static bool Dairy(WorldState w, Camp c) => w.Config.Subsistence?.DairyingEnabled == true && c != null && c.People.HasTech(Dairying);
        public static double NetMultiplier(WorldState w, Camp c) => w.Config.Neolithic.FishingToolHarvestMultiplier *
            (w.Config.Subsistence?.NetmakingEnabled == true && c.People.HasTech(Netmaking) ? w.Config.Subsistence.NetHarvestMultiplier : 1);
        public static double HerdWorkFraction(WorldState w, Camp c)
            => Dairy(w, c) && w.Herds.Any(h => h.DomesticCamp == c.Id && h.Animals > 0 && DairySpecies(h.Species))
                ? 1 - w.Config.Subsistence.MilkingLaborShare : 1;
        public static double ForageMultiplier(WorldState w, Camp c, string species)
            => Dairy(w, c) && DairySpecies(species) ? w.Config.Subsistence.DairyForageMultiplier : 1;
        public static double FoodMultiplier(WorldState w, Camp c, string species)
            => Dairy(w, c) && DairySpecies(species) ? w.Config.Subsistence.DairyFoodMultiplier : 1;
        internal static void RecordCraft(WorldState w, Camp c, CraftRecipe recipe, string role, double usefulWork)
        {
            if (w.Config.Subsistence?.NetmakingEnabled != true || usefulWork <= 0 ||
                recipe.Specialist != WorkforceRoles.Weaver || !c.People.HasTech(NeolithicTech.Weaving) || !FishingEconomy.FeatureEnabled(w, c) ||
                CultivationEconomy.Workers(c, WorkforceRoles.Fisher) <= 0) return;
            Add(c, Netmaking, usefulWork);
        }
        internal static void RecordDairy(WorldState w, Camp c, string species, double acceptedFood, double herderYears)
        {
            if (w.Config.Subsistence?.DairyingEnabled != true || !DairySpecies(species) || acceptedFood <= 0 || herderYears <= 0) return;
            // Useful managed work, bounded by actually accepted food. No progress
            // from starving, unstaffed, dead animals or surplus discarded output.
            Add(c, Dairying, Math.Min(herderYears, acceptedFood / Math.Max(1e-12, w.Config.Consumption)));
        }
        private static void Add(Camp c, string tech, double work)
        {
            if (c.People.HasTech(tech)) return;
            c.People.CraftExperience.TryGetValue(tech, out double prior);
            c.People.CraftExperience[tech] = prior + work;
        }
        internal static void Close(WorldState w, TurnRecord record)
        {
            if (w.Config.Subsistence == null) return;
            foreach (var s in w.Societies.OrderBy(s => s.Id))
                foreach (string tech in new[] { Netmaking, Dairying })
                    if ((tech == Netmaking ? w.Config.Subsistence.NetmakingEnabled : w.Config.Subsistence.DairyingEnabled) &&
                        !s.HasTech(tech) && s.CraftExperience.TryGetValue(tech, out double work) && work >= w.Config.Neolithic.CraftMasteryThreshold)
                    { s.NeolithicTechnologies.Add(tech); record.Log("Society " + s.Id + " attained " + tech + " through useful subsistence work."); }
        }
    }
}
