using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    // Planning observations only. No projected resources become world state.
    [Serializable]
    public sealed class CampGrowthProspect
    {
        public int Tile, FirstStep, Steps;
        public double KnownFraction, FoodSupport, GrowthSupport, PastureSupport,
            WaterSupport, Sharing, RebuildCost, HousingLoss,
            AbsolutePastureSupport, FoodAfterHerd, GrowthAfterHerd,
            ExpectedFoodSupport, ExpectedGrowthSupport, ExpectedPastureSupport,
            ExpectedWaterSupport, ExpectedAbsolutePastureSupport,
            ExpectedFoodAfterHerd, ExpectedGrowthAfterHerd;
    }

    internal static class CampGrowthMobility
    {
        internal const int LookAheadSteps = 2;
        private static double Q(double x, double cap = 3)
            => Math.Round(Numbers.Clamp(x, 0, cap) * 20,
                MidpointRounding.AwayFromZero) / 20;

        internal static CampGrowthProspect[] Build(WorldState w, Camp camp,
            PlanningIndex index, AgentObservation o, HashSet<int> visible,
            HerdConsumptionProfile herd)
        {
            var cfg = w.Config;
            double years = cfg.TurnDays / cfg.DaysPerYear;
            double horizon = Math.Max(years, cfg.Neolithic.PlanningHorizonYears);
            double need = Math.Max(1, o.LinkedPopulation * cfg.Consumption * cfg.GenerationIntervals);
            var camps = new Dictionary<int, int>();
            var forage = new Dictionary<int, double>();
            var water = new Dictionary<int, double>();
            foreach (var other in o.Rivals)
                foreach (int tile in w.Map.Radius(other.Tile, 1))
                    if (visible.Contains(tile)) camps[tile] = camps.GetValueOrDefault(tile) + 1;
            foreach (var other in o.Herds.Where(h => !h.OwnedDomestic))
            {
                var species = cfg.GetSpecies(other.Species);
                foreach (int tile in w.Map.Radius(other.Tile, 1))
                {
                    if (!visible.Contains(tile)) continue;
                    forage[tile] = forage.GetValueOrDefault(tile) + other.Count.Representative * species.FoodConsumption / 7;
                    water[tile] = water.GetValueOrDefault(tile) + other.Count.Representative * species.FreshwaterConsumption / 7;
                }
            }
            var claims = o.SubsistenceClaims.Where(c => c.Resource == SubsistenceResource.Pasture)
                .GroupBy(c => c.Tile).ToDictionary(g => g.Key, g => g.First());
            var fishClaims = o.SubsistenceClaims.Where(c => c.Resource == SubsistenceResource.Fish)
                .GroupBy(c => c.Tile).ToDictionary(g => g.Key, g => g.First());
            double Share(int tile, Dictionary<int, double> pressure, double own, bool reserved)
            {
                double other = pressure.GetValueOrDefault(tile);
                double commonShare = own > 0 ? own / Math.Max(own, own + other) : 1;
                if (!reserved || !claims.TryGetValue(tile, out var claim)) return commonShare;
                double home = Numbers.Clamp(claim.Percent / 100.0, 0, 1);
                return (claim.Camp == camp.Id ? home : 0) + (1 - home) * commonShare;
            }

            // One projected/public resource row per visible tile, reused by all sites.
            var rows = new Dictionary<int, (double food, double renewable, double aquatic, double managed, double forage, double edibleForage,
                double water, double build, double maintenance, double shared)>();
            var ownedFields = w.Map.Radius(camp.Tile, 1).Where(visible.Contains)
                .Where(t => w.Tiles[t].CultivationOperator == camp.Id).ToArray();
            double targetCapital = ownedFields.Length == 0 ? 0 : ownedFields
                .Average(t => Math.Max(0, index.Ecology(t).CultivationCapital));
            double primitive = cfg.Neolithic.PrimitiveAgricultureSupportedIntensity / Math.Max(1e-9, cfg.ReferenceIntensity);
            targetCapital = Math.Max(primitive * primitive, targetCapital);
            int farmers = CultivationEconomy.Enabled(camp)
                ? CultivationEconomy.Workers(camp, WorkforceRoles.Farmer) : 0;
            var exposure = new SeasonExposure(w.Days, cfg.TurnDays, cfg.BaseDays);
            foreach (int tile in w.Map.Radius(camp.Tile, LookAheadSteps + 1).Where(visible.Contains))
            {
                var t = w.Tiles[tile]; var stock = index.Ecology(tile);
                double humanShare = 1.0 / (1 + camps.GetValueOrDefault(tile));
                double foodShare = humanShare;
                if (t.Terrain == Terrain.Shallows && fishClaims.TryGetValue(tile, out var fishClaim))
                {
                    double home = Numbers.Clamp(fishClaim.Percent / 100.0, 0, 1);
                    foodShare = (fishClaim.Camp == camp.Id ? home : 0) + (1 - home) * humanShare;
                }
                double pastureShare = Share(tile, forage, herd.Animals * herd.FoodPerAnimal / 7, true);
                double waterShare = Share(tile, water, herd.Animals * herd.WaterPerAnimal / 7, false);
                bool ownField = t.CultivationOperator == camp.Id;
                // Visible developed land is not permission to operate another
                // camp's fields. Ownership of our own fields is known exactly;
                // foreign owner identity is deliberately never inspected.
                bool developable = ownField || stock.CultivationCapital <= 1e-9;
                double fieldShare = ownField ? 1 : humanShare;
                double plannedCapital = Math.Max(targetCapital, ownField ? stock.CultivationCapital : 0);
                double targetQ = CultivationEconomy.Intensity(cfg, plannedCapital);
                double effort = NeolithicCapital.EffortForCapital(cfg, plannedCapital);
                double food = t.TraversableLand || t.Terrain == Terrain.Shallows ? Math.Max(0, stock.Food) * foodShare : 0;
                double biomass = t.TraversableLand ? Math.Max(0, stock.PotentialFood - stock.Food) * pastureShare : 0;
                double fresh = t.WaterBody != WaterKind.Saltwater && t.FreshwaterSource != FreshwaterSource.None
                    ? Math.Max(0, stock.Freshwater) : 0;
                double renewable = 0, managed = 0;
                for (int s = 0; s < 4; s++)
                {
                    var season = t.Seasons[s]; double days = exposure.At(s);
                    var capacity = new EcologyCapacity(w, t, stock, s);
                    if (t.TraversableLand || t.Terrain == Terrain.Shallows)
                        renewable += capacity.Food * Math.Max(0, season.FoodRecoveryPerDay) * days;
                    if (farmers > 0 && developable && CultivationEconomy.Cultivable(t))
                        managed += EcologyMath.ManagedRegenerationFlow(cfg, targetQ,
                            capacity.Biomass, season.BiomassRecoveryPerDay, 1, season.Moisture) * days;
                    if (t.WaterBody != WaterKind.Saltwater && t.FreshwaterSource != FreshwaterSource.None)
                        fresh += Math.Max(0, season.MaxFreshwater * season.WaterRecoveryPerDay) * days;
                }
                double build = 0, maintenance = 0;
                if (managed > 0)
                {
                    double existing = ownField ? Math.Max(0, stock.CultivationCapital) : 0;
                    CultivationEconomy.Factors(cfg, t, out double buildFactor, out double maintFactor);
                    build = cfg.Neolithic.BuildWorkerYearsPerTileE * buildFactor *
                        Math.Max(0, effort - NeolithicCapital.EffortForCapital(cfg, existing));
                    maintenance = cfg.Neolithic.MaintenanceWorkersPerTileE(cfg.MaintenanceCoefficient) * maintFactor * effort;
                }
                // Field yield is a costed development prospect, never borrowed
                // foreign capital. The whole footprint's labor budget caps it below.
                rows[tile] = (food, t.TraversableLand ? renewable * foodShare : 0,
                    t.Terrain == Terrain.Shallows ? renewable * foodShare : 0, managed * fieldShare, biomass,
                    t.TraversableLand ? Math.Max(0, stock.Food) * pastureShare * humanShare : 0,
                    fresh * waterShare, build * fieldShare, maintenance * fieldShare,
                    1 - (herd.Exists ? Math.Min(foodShare, pastureShare) : foodShare));
            }

            var paths = new Dictionary<int, (int first, int steps)> { [camp.Tile] = (camp.Tile, 0) };
            var queue = new Queue<int>(); queue.Enqueue(camp.Tile);
            while (queue.Count > 0)
            {
                int from = queue.Dequeue(); var path = paths[from];
                if (path.steps >= LookAheadSteps) continue;
                foreach (int to in w.Map.Neighbors(from).OrderBy(t => t))
                {
                    if (paths.ContainsKey(to) || !o.Tiles.TryGetValue(to, out var tile) || (!tile.Land || tile.ElevationLevel >= 10) ||
                        o.Rivals.Any(r => r.Tile == to) || OrderRules.CampSpacingBlocked(o, camp.Id, camp.Tile, to)) continue;
                    paths[to] = (path.steps == 0 ? to : path.first, path.steps + 1); queue.Enqueue(to);
                }
            }
            var result = new List<CampGrowthProspect>();
            double fixedAtHome = NeolithicProduction.FixedHousingAt(w, camp, w.Days);
            foreach (var pair in paths.OrderBy(p => p.Key))
            {
                int site = pair.Key; var footprint = w.Map.Radius(site, 1).ToArray();
                var known = footprint.Where(rows.ContainsKey).Select(t => rows[t]).ToArray();
                double build = known.Sum(r => r.build), maintenance = known.Sum(r => r.maintenance);
                double fieldBudget = farmers * horizon;
                double funding = farmers > 0 ? Math.Min(1, fieldBudget / Math.Max(1e-9, build + maintenance * horizon)) : 1;
                // Two food channels share gatherer time; terrestrial farmers
                // and equipped fishers cannot become interchangeable workers.
                double gatherLimit = camp.GathererPopulation * cfg.GatherPerPerson * cfg.GenerationIntervals;
                double farmLimit = farmers * cfg.FarmerProductivity * cfg.GatherPerPerson * cfg.GenerationIntervals;
                double fishLimit = o.FishingEnabled ? CultivationEconomy.Workers(camp, WorkforceRoles.Fisher) * cfg.FishPerPerson * cfg.GenerationIntervals : 0;
                double Harvest(double land, double aquatic) => Math.Min(gatherLimit + farmLimit + fishLimit,
                    Math.Min(land, gatherLimit + farmLimit) + Math.Min(aquatic, gatherLimit + fishLimit));
                double recurring = Harvest(known.Sum(r => r.renewable + r.managed * funding), known.Sum(r => r.aquatic));
                double pasture = herd.Exists ? known.Sum(r => r.forage) / Math.Max(1e-9, herd.Animals * herd.FoodPerAnimal * cfg.GenerationIntervals) : 3;
                double waterSupport = herd.Exists ? known.Sum(r => r.water) / Math.Max(1e-9, herd.Animals * herd.WaterPerAnimal * cfg.GenerationIntervals) : 3;
                double animalNeed = herd.Animals * herd.FoodPerAnimal * cfg.GenerationIntervals;
                double absolutePasture = herd.Exists ? (known.Sum(r => r.forage + r.edibleForage)) / Math.Max(1e-9, animalNeed) : 3;
                double displaced = herd.Exists ? Math.Min(known.Sum(r => r.edibleForage),
                    Math.Max(0, Math.Min(3, Math.Min(absolutePasture, waterSupport)) * animalNeed - known.Sum(r => r.forage))) : 0;
                // Local prior for unseen parts of a visible destination's
                // footprint: visible mean natural service, discounted by the
                // surveyed fraction. A missing survey supplies no prior. Never
                // extrapolate carried food, fields, housing or infrastructure.
                double knownFraction = known.Length / (double)footprint.Length;
                double expansion = 1 + (footprint.Length - known.Length) * knownFraction / Math.Max(1, known.Length);
                double expectedRecurring = Harvest(known.Sum(r => r.renewable) * expansion + known.Sum(r => r.managed) * funding,
                    known.Sum(r => r.aquatic) * expansion);
                double expectedPasture = pasture * expansion, expectedWater = waterSupport * expansion;
                double expectedAbsolute = absolutePasture * expansion;
                double expectedDisplaced = herd.Exists ? Math.Min(known.Sum(r => r.edibleForage) * expansion,
                    Math.Max(0, Math.Min(3, Math.Min(expectedAbsolute, expectedWater)) * animalNeed - known.Sum(r => r.forage) * expansion)) : 0;
                result.Add(new CampGrowthProspect {
                    Tile = site, FirstStep = pair.Value.first, Steps = pair.Value.steps,
                    KnownFraction = Q(known.Length / (double)footprint.Length, 1),
                    FoodSupport = Q((camp.Food + known.Sum(r => r.food)) / need),
                    GrowthSupport = Q(recurring / need), PastureSupport = Q(pasture), WaterSupport = Q(waterSupport),
                    AbsolutePastureSupport = Q(absolutePasture),
                    FoodAfterHerd = Q((camp.Food + known.Sum(r => r.food) - displaced) / need),
                    GrowthAfterHerd = Q((recurring - displaced) / need),
                    ExpectedFoodSupport = Q((camp.Food + known.Sum(r => r.food) * expansion) / need),
                    ExpectedGrowthSupport = Q(expectedRecurring / need), ExpectedPastureSupport = Q(expectedPasture),
                    ExpectedWaterSupport = Q(expectedWater), ExpectedAbsolutePastureSupport = Q(expectedAbsolute),
                    ExpectedFoodAfterHerd = Q((camp.Food + known.Sum(r => r.food) * expansion - expectedDisplaced) / need),
                    ExpectedGrowthAfterHerd = Q((expectedRecurring - expectedDisplaced) / need),
                    Sharing = Q(known.Length == 0 ? 0 : known.Average(r => r.shared), 1),
                    RebuildCost = Q(build / Math.Max(1, camp.Population * years), 10),
                    HousingLoss = Q(Math.Max(0, fixedAtHome - NeolithicProduction.FixedHousingAt(w, camp, site, w.Days)) * cfg.Neolithic.HousingPeoplePerUnit / Math.Max(1, camp.Population))
                });
            }
            return result.ToArray();
        }

        internal static double Value(CampGrowthProspect p, bool herds)
        {
            // Capacity above present need matters; no hard cap at today's herd.
            double Portfolio(double food, double growth, double pasture)
                => Math.Min(1, Math.Max(food, growth)) + Math.Log(1 + growth) +
                    (herds ? Math.Min(1, Math.Min(pasture, p.ExpectedWaterSupport)) + Math.Log(1 + Math.Min(pasture, p.ExpectedWaterSupport)) : 0);
            double value = Portfolio(p.ExpectedFoodSupport, p.ExpectedGrowthSupport, p.ExpectedPastureSupport);
            if (herds) value = Math.Max(value, Portfolio(p.ExpectedFoodAfterHerd, p.ExpectedGrowthAfterHerd, p.ExpectedAbsolutePastureSupport));
            // An incomplete survey is not a promise of unobserved resources.
            return value - (1 - p.KnownFraction);
        }

        internal static double Score(AgentObservation o, CampGrowthProspect destination, bool herds)
        {
            var home = o.GrowthProspects.First(p => p.Tile == o.CampTile);
            if (destination.Steps == 0) return 0;
            var first = o.GrowthProspects.First(p => p.Tile == destination.FirstStep);
            double travelFraction = Math.Min(1, destination.Steps * o.MobilityTurnFraction);
            double value = (1 - travelFraction) * Value(destination, herds) + travelFraction * Value(first, herds);
            // Construction/housing are finite resource costs. Inertia is the
            // established decision margin against uncertain relocation, not a
            // stock of goods to amortize away over a long planning horizon.
            double cost = Math.Max(0, destination.RebuildCost - home.RebuildCost + destination.HousingLoss) * o.MobilityTurnFraction
                + destination.Steps * o.Inertia;
            // Near-term food loss is paid during travel, not hidden by a rich terminal tile.
            double travelFoodLoss = Math.Max(0, Math.Min(1, home.FoodSupport) - Math.Min(1, first.FoodSupport)) * travelFraction;
            return value - Value(home, herds) - Math.Max(0, cost) - travelFoodLoss;
        }
    }
}
