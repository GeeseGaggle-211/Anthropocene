using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    // Bind the Elder's named projects to a fresh, capped production order. The
    // resolver still owns labor, material debits, commissioning and water service.
    internal static class ElderCapital
    {
        internal static void Configure(WorldState w, Camp c, ProductionOrder order, ElderWork[] work)
        {
            var horizon = TurnHorizon.Next(w);
            CraftRecipe[] recipes = null;
            foreach (var item in work)
            {
                var good = item.Good;
                if (!NeolithicProduction.IsInfrastructureGood(good) || item.Quantity == 0) continue;
                recipes ??= NeolithicProduction.Recipes(w.Config);
                var recipe = recipes.FirstOrDefault(r => r.Good == good);
                if (!c.IsVillage || c.Population <= 0 || !NeolithicProduction.RecipeAvailable(w, c, recipe) ||
                    (recipe.SpecialistOnly && !c.People.HasTech(recipe.Track)))
                    throw new ArgumentException("Capital recipe unavailable.");
                if (item.Route == null || (good != CraftGood.CanalConstruction &&
                    (item.Source != -1 || item.Route.Length != 0 || (good != CraftGood.WeirConstruction && item.Target != -1))))
                    throw new ArgumentException("Invalid capital site arguments.");

                double amount = Math.Min(item.Quantity, order.Ceiling(good));
                switch (good)
                {
                    case CraftGood.CanalConstruction:
                        var project = new CanalSites(w, c).Project(item.Source, item.Target, item.Route)
                            ?? throw new ArgumentException("Invalid canal project.");
                        order.Irrigation ??= new IrrigationOrder();
                        order.Irrigation.Project = project;
                        amount = CanFundCanal(w, c, project) ? Math.Min(amount, project.Remaining) : 0;
                        break;
                    case CraftGood.CanalMaintenance:
                        order.Irrigation ??= new IrrigationOrder();
                        amount = Math.Min(amount, IrrigationEconomy.UpkeepDemand(w, c, horizon.Years));
                        break;
                    case CraftGood.CivicConstruction:
                    case CraftGood.CivicMaintenance:
                        order.Civic ??= new CivicOrder();
                        // RetainCapital can protect the entire opening stock, including
                        // surplus above today's population-dependent planner target.
                        if (good == CraftGood.CivicMaintenance)
                            amount = Math.Min(amount, c.CivicCapital * CivicGovernance.EffectiveCivicDecayRate(w, c) * horizon.Years);
                        break;
                    case CraftGood.SanitationConstruction:
                    case CraftGood.SanitationMaintenance:
                        order.Sanitation ??= new CivicOrder();
                        if (good == CraftGood.SanitationMaintenance)
                            amount = Math.Min(amount, c.SanitationCapital * CivicGovernance.SanitationDecayRate(w.Config) * horizon.Years);
                        break;
                    case CraftGood.KilnConstruction:
                        if (w.Kilns != null && w.Kilns.TryGetValue(c.Tile, out var kiln) && kiln.Camp != c.Id)
                            amount = 0;
                        break;
                    case CraftGood.WeirConstruction:
                        if (!WeirAllowed(w, c, item.Target)) throw new ArgumentException("Weir site unavailable.");
                        order.WeirTile = item.Target;
                        order.WeirConstruction = amount;
                        amount = WeirEconomy.ConstructionLimit(w, c, order, horizon.EndDays);
                        break;
                    default:
                        throw new ArgumentException("Unknown capital recipe.");
                }
                NeolithicProduction.SetInfrastructureDemand(order, good, amount);
                order.Cap(good, amount);
            }
        }

        // One transient index per village, shared across all public path candidates.
        // No crop deficit, fertile development, route ranking or food return tests.
        internal sealed class CanalSites
        {
            private readonly WorldState world;
            private readonly int camp;
            private readonly int[] footprint;
            private readonly HashSet<int> visible;
            private readonly Dictionary<(int Source, int Tile), CanalSegment> owned;

            internal CanalSites(WorldState w, Camp c, HashSet<int> visible = null)
            {
                world = w;
                camp = c.Id;
                footprint = CultivationEconomy.Footprint(w, c);
                // Every hop is in the radius-one footprint. The intake borders the first hop.
                this.visible = visible ?? (w.Config.VisionRadius >= 2 ? null : Knowledge.Visible(w, c.Player));
                owned = IrrigationEconomy.OwnedRouteIndex(w, c);
            }

            internal IrrigationProject Project(int source, int target, int[] route)
            {
                if (!IrrigationEconomy.RouteValid(world, source, route) || target != route[route.Length - 1] ||
                    (visible != null && !visible.Contains(source))) return null;
                foreach (int id in route)
                    if (!footprint.Contains(id) || (visible != null && !visible.Contains(id))) return null;
                if (IrrigationEconomy.Field(world, target)?.Operator == camp ||
                    !IrrigationEconomy.CompatibleRoute(owned, source, route)) return null;
                double remaining = 0;
                foreach (int tile in route)
                    remaining += Math.Max(0, 1 - (owned.TryGetValue((source, tile), out var segment) ? segment.Construction : 0));
                if (remaining <= 1e-9) return null;
                return new IrrigationProject { Source = source, Target = target, Route = (int[])route.Clone(), Remaining = remaining };
            }
        }

        // Never use private seasonal profiles, precise ecology or another
        // operator's rights to enumerate candidates or reject a submission.
        // An infeasible request gets no paid work and an ordinary unfilled receipt.
        private static bool CanFundCanal(WorldState w, Camp c, IrrigationProject p)
        {
            foreach (int id in p.Route)
            {
                int owner = w.Tiles[id].CultivationOperator;
                if (owner >= 0 && owner != c.Id) return false;
            }
            return IrrigationEconomy.Field(w, p.Target) == null &&
                w.Tiles[p.Source].Seasons.Any(s => s.MaxFreshwater > 0 && s.WaterRecoveryPerDay > 0) &&
                w.Tiles[p.Target].Seasons.Any(s => s.Moisture < w.Config.Agriculture.TargetMoisture - 1e-9) &&
                LazyEcology.ProjectEcology(w, p.Target, w.Days).CultivationCapital > 0;
        }

        internal static bool WeirAllowed(WorldState w, Camp c, int tile, FishingAccessCache cache = null)
        {
            if (!FishingEconomy.FeatureEnabled(w, c) || !WeirEconomy.Suitable(w, tile)) return false;
            cache ??= new FishingAccessCache(w);
            var visible = cache.Visible(c.Player);
            if (!cache.Distances(c, c.Tile, FishingRoute.Lake, visible, cache.Remembered(c.People)).ContainsKey(tile))
                return false;
            if (w.Weirs != null && w.Weirs.TryGetValue(tile, out var existing) && existing.Camp == c.Id) return true;
            // A visible fishery operator can request construction. A foreign
            // weir, if present, blocks funding in ConstructionLimit.
            return visible.Contains(tile) && cache.TrySite(tile, out var site) && site.OperatorCampId == c.Id;
        }
    }
}
