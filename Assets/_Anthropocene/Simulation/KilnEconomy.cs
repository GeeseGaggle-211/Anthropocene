using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    [Serializable]
    public sealed class KilnSettings
    {
        public double OutputMultiplier = 2, FuelPerPot = .1, BuilderYears = .5, HousingMaterials = .25;
        public double HalfLifeYears = 80, PaybackYears = 40;
        public void Validate()
        {
            foreach (double x in new[] { OutputMultiplier, FuelPerPot, BuilderYears, HousingMaterials, HalfLifeYears, PaybackYears })
                if (double.IsNaN(x) || double.IsInfinity(x) || x <= 0) throw new ArgumentException("Invalid kiln setting.");
            if (OutputMultiplier <= 1) throw new ArgumentException("Kiln output multiplier must exceed one.");
        }
    }
    [Serializable]
    public sealed class KilnSite
    {
        public int Camp, Tile;
        public double Capacity, LastUpdatedDays;
    }
    public static class KilnEconomy
    {
        public static bool Enabled(WorldState w, Camp c) => w.Config.Kilns != null && c != null && c.People.HasTech(NeolithicTech.KilnFiring);
        public static bool Infrastructure(CraftGood g) => g == CraftGood.KilnConstruction;
        public static double Capacity(WorldState w, Camp c, double days)
        {
            if (w.Config.Kilns == null || c == null || w.Kilns == null || !w.Kilns.TryGetValue(c.Tile, out var s) || s.Camp != c.Id) return 0;
            return s.Capacity * Math.Exp(-Math.Log(2) / w.Config.Kilns.HalfLifeYears * Math.Max(0, days - s.LastUpdatedDays) / w.Config.DaysPerYear);
        }
        public static double Service(WorldState w, Camp c, double years)
        {
            if (!Enabled(w, c) || years <= 0) return 0;
            double k = Math.Log(2) / w.Config.Kilns.HalfLifeYears;
            return Capacity(w, c, w.Days) * (1 - Math.Exp(-k * years)) / k;
        }
        internal static double FiringDemand(WorldState w, Camp c, double years, double total, KnownMaterialSource[] sources = null, bool planStaffing = false, double extraWood = 0)
        {
            if (!planStaffing && CultivationEconomy.Workers(c, WorkforceRoles.Potter) <= 0) return 0;
            double limit = Math.Min(total, Service(w, c, years));
            if (!(limit > 0)) return 0;
            double fuel = Math.Max(0, c.Inventory.Wood) + Math.Max(0, extraWood);
            if (c.WoodPriority > 0)
                fuel += (sources ?? MaterialEconomy.KnownSources(w, c, w.Days)).Where(s => s.Material == MaterialId.Wood).Sum(s => s.Available);
            return Math.Min(limit, fuel / w.Config.Kilns.FuelPerPot);
        }
        // DemandControl compares full recipe bundles separately; this bounds the
        // long-lived investment by recurring useful replacement, never stockpiling.
        internal static double BuildDemand(WorldState w, Camp c, double years)
        {
            if (!Enabled(w, c) || !c.IsVillage || years <= 0 || c.CraftingPriorities.Pots <= 0) return 0;
            if (w.Kilns != null && w.Kilns.TryGetValue(c.Tile, out var other) && other.Camp != c.Id) return 0;
            var n = w.Config.Neolithic;
            double replacement = NeolithicProduction.TargetPots(w, c, years) * -Math.Log(1 - n.PotDecayPerReferenceTurn) / n.ReferenceTurnYears;
            double useful = NeolithicProduction.PotDemand(w, c, w.Config.Kilns.PaybackYears) / w.Config.Kilns.PaybackYears;
            replacement = Math.Min(replacement, useful);
            return Math.Max(0, replacement - Capacity(w, c, w.Days + years * w.Config.DaysPerYear));
        }
        internal static void Commit(WorldState w, Camp c, double amount, double endDays)
        {
            if (!(amount > 0) || !Enabled(w, c)) return;
            w.Kilns ??= new Dictionary<int, KilnSite>();
            double retained = Capacity(w, c, endDays);
            if (w.Kilns.TryGetValue(c.Tile, out var s) && s.Camp != c.Id) throw new InvalidOperationException("Foreign kiln construction.");
            w.Kilns[c.Tile] = new KilnSite { Camp = c.Id, Tile = c.Tile, Capacity = retained + amount, LastUpdatedDays = endDays };
        }
        internal static void Record(WorldState w, Camp c, CraftRecipe recipe, string role, double work)
        {
            if (w.Config.Kilns == null || recipe.Good != CraftGood.Pots || role != WorkforceRoles.Potter ||
                !c.People.HasTech(NeolithicTech.Pottery) || c.People.HasTech(NeolithicTech.KilnFiring) || work <= 0) return;
            c.People.CraftExperience.TryGetValue(NeolithicTech.KilnFiring, out double prior);
            c.People.CraftExperience[NeolithicTech.KilnFiring] = prior + work;
        }
        internal static void Close(WorldState w, TurnRecord r)
        {
            if (w.Config.Kilns == null) return;
            foreach (var s in w.Societies.OrderBy(s => s.Id))
                if (!s.HasTech(NeolithicTech.KilnFiring) && s.CraftExperience.TryGetValue(NeolithicTech.KilnFiring, out double p) && p >= w.Config.Neolithic.CraftMasteryThreshold)
                { s.NeolithicTechnologies.Add(NeolithicTech.KilnFiring); r.Log("Society " + s.Id + " attained Kiln Firing through useful Potter work."); }
        }
        internal static void Validate(WorldState w)
        {
            if (w.Kilns == null) return;
            foreach (var pair in w.Kilns)
            {
                var s = pair.Value;
                if (s == null || pair.Key != s.Tile || s.Tile < 0 || s.Tile >= w.Config.Width * w.Config.Height || s.Camp < 0 ||
                    double.IsNaN(s.Capacity) || double.IsInfinity(s.Capacity) || s.Capacity < 0 ||
                    double.IsNaN(s.LastUpdatedDays) || double.IsInfinity(s.LastUpdatedDays) || s.LastUpdatedDays < 0 || s.LastUpdatedDays > w.Days + 1e-6)
                    throw new ArgumentException("Invalid kiln site.");
            }
        }
    }
}
