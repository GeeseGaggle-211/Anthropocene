using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    // Transient inputs for one simultaneous decision. No global switches or saved policy defaults.
    public static class ElderForaging
    {
        public enum HuntMode { Legacy, NamedOnly, Opportunistic, Abstain }
        public enum HuntStatus { Abstained, Missed, Attempted, Harvested, NoCapacity }

        // Owner evidence. Never include the results of other players' hunts in the actor view.
        public sealed class HuntReceipt
        {
            public int Player, Hunter, Target = -1, ActualHerd = -1, Kills;
            public HuntMode Mode;
            public HuntStatus Status;
            public double Food;
        }

        public sealed class FishingReceipt
        {
            public int Player, Camp, Tile;
            public bool Operator;
            public double AssignedFisherYears, HarvestWorkerYears, CoveredHarvestYears, CapitalWorkerYears, Food;
        }

        // Only committed work and transfers. Do not disclose the identity of a competing
        // operator, the estimator's stock projections or the unscaled catch envelope.
        internal static FishingReceipt[] FishingReceipts(PreparedTurn prepared, TurnRecord record,
            Func<int, int> operatorAt)
        {
            if (prepared.ElderPlans == null || prepared.ElderPlans.Count == 0 ||
                prepared.FishingPlans.Count == 0) return Array.Empty<FishingReceipt>();
            var food = new Dictionary<(int Camp, int Tile), double>();
            foreach (var transfer in record.Transfers)
            {
                if (transfer.Kind != "FisheryHarvest" || !prepared.ElderPlans.ContainsKey(transfer.Entity)) continue;
                var key = (transfer.Entity, transfer.Tile);
                food.TryGetValue(key, out double prior);
                food[key] = prior + transfer.Food;
            }
            var results = new List<FishingReceipt>();
            foreach (int camp in prepared.ElderPlans.Keys.OrderBy(id => id))
            {
                if (!prepared.FishingPlans.TryGetValue(camp, out var plan)) continue;
                foreach (var site in plan.Grounds)
                {
                    if (site.AssignedFisherYears <= 0) continue;
                    bool operated = operatorAt(site.TileId) == camp;
                    food.TryGetValue((camp, site.TileId), out double catchFood);
                    results.Add(new FishingReceipt {
                        Player = prepared.Needs[camp].ElderPlayer, Camp = camp, Tile = site.TileId,
                        Operator = operated, AssignedFisherYears = site.AssignedFisherYears,
                        HarvestWorkerYears = site.HarvestWorkerYears,
                        CoveredHarvestYears = site.ToolCoveredHarvestWorkerYears,
                        CapitalWorkerYears = operated ? site.CapitalWorkerYears : 0, Food = catchFood
                    });
                }
            }
            return results.ToArray();
        }

        // Rank zero receives tools first. Effort is a fraction of all assigned Fisher-years.
        // Unallocated effort rests. On a managed site, harvesting can coincide with tending.
        [Serializable]
        public sealed class GroundRequest
        {
            public int Tile, ToolRank;
            public double Effort;
            public double HarvestFraction = 1;
        }

        // Validate against accepted orders before the first authoritative write. A rejected
        // Hunt must not degrade to an incidental hunt. Preserve omitted native parties.
        internal static Dictionary<int, HuntReceipt> ValidateHunts(PreparedTurn prepared)
        {
            var modes = prepared.ElderHunts;
            if (modes == null || modes.Count == 0) return null;
            var hunters = prepared.World.Hunters.Where(h => h.Population > 0).ToDictionary(h => h.Id);
            var orders = prepared.Orders.Where(o => modes.ContainsKey(o.Entity) && hunters.ContainsKey(o.Entity))
                .ToDictionary(o => o.Entity);
            var results = new Dictionary<int, HuntReceipt>();
            foreach (var pair in modes.OrderBy(p => p.Key))
            {
                if (!hunters.TryGetValue(pair.Key, out var hunter))
                    throw new ArgumentException("Hunt mode requires an established Hunter.");
                if (pair.Value == HuntMode.Legacy) continue;
                if (!orders.TryGetValue(pair.Key, out var order) ||
                    !(pair.Value == HuntMode.NamedOnly && order.Kind == OrderKind.Hunt ||
                      (pair.Value == HuntMode.Opportunistic || pair.Value == HuntMode.Abstain) &&
                      (order.Kind == OrderKind.Move || order.Kind == OrderKind.NoOp)))
                    throw new ArgumentException("Hunt mode conflicts with the accepted Hunter order.");
                results.Add(pair.Key, new HuntReceipt
                {
                    Player = hunter.Player, Hunter = pair.Key, Mode = pair.Value, Target = order.Target,
                    Status = pair.Value == HuntMode.Abstain ? HuntStatus.Abstained : HuntStatus.Missed
                });
            }
            return results;
        }

        public static FishingPlan PreparePlan(WorldState world, Camp camp, FishingAccessPlan access,
            int fisherCount, double fishingTools, double horizonDays, bool departing, int residents,
            GroundRequest[] grounds)
        {
            if (grounds == null) throw new ArgumentNullException(nameof(grounds));
            if (!FishingEconomy.FeatureEnabled(world, camp) || access == null || access.CampId != camp.Id ||
                access.StartDays != world.Days || access.HorizonDays != horizonDays || !(horizonDays > 0) ||
                departing != (access.CampTile != camp.Tile) || residents < 0 || residents > camp.Population ||
                fisherCount < 0 || fisherCount > residents || !(fishingTools >= 0) || double.IsInfinity(fishingTools))
                throw new ArgumentException("Invalid resident Fishing context.");
            // The persisted LastSelectedFishingGrounds contract admits at most three sites.
            if (grounds.Length > 3 || grounds.Length > 0 && fisherCount == 0)
                throw new ArgumentException("Fishing requires staff and permits at most three sites.");

            var tiles = new HashSet<int>();
            var ranks = new HashSet<int>();
            foreach (var row in grounds)
            {
                if (row == null || !tiles.Add(row.Tile) || row.ToolRank < 0 || !ranks.Add(row.ToolRank) ||
                    !(row.Effort > 0 && row.Effort <= 1) || !(row.HarvestFraction >= 0 && row.HarvestFraction <= 1))
                    throw new ArgumentException("Fishing requires unique sites and ranks and valid effort fractions.");
            }
            var ordered = grounds.OrderBy(row => row.ToolRank).ToArray();
            if (ordered.Sum(row => row.Effort) > 1 + 1e-12)
                throw new ArgumentException("Fishing effort exceeds available Fisher-years.");

            // Use the full bounded known-route set. Never restrict the choice to the
            // heuristic shortlist or test availability against hidden live stocks.
            var sites = new FishingGroundPlan[ordered.Length];
            var assigned = new double[ordered.Length];
            var harvest = new double[ordered.Length];
            var covered = new double[ordered.Length];
            double total = fisherCount * access.HorizonYears, remaining = total;
            double tools = fishingTools * access.FishingToolFisherYearsPerUnit;
            for (int i = 0; i < ordered.Length; i++)
            {
                var row = ordered[i];
                var site = access.Candidates.FirstOrDefault(g => g.TileId == row.Tile);
                if (site == null || site.KnowledgeSource == FishingKnowledgeSource.ConservativePrior)
                    throw new ArgumentException("Fishing requires a reachable visible or surveyed ground.");
                sites[i] = site;
                assigned[i] = Math.Min(remaining, total * row.Effort);
                remaining -= assigned[i];
                harvest[i] = assigned[i] * row.HarvestFraction;
                if (site.YieldPerFisherYear > 0 && site.FoodPotential > 0)
                {
                    double toolLimit = site.FoodPotential / (site.YieldPerFisherYear * access.FishingToolHarvestMultiplier);
                    covered[i] = Math.Min(Math.Min(tools, harvest[i]), toolLimit);
                    tools -= covered[i];
                }
            }
            return FishingEconomy.FinishPlan(world, camp, access.CampTile, residents, fisherCount,
                horizonDays, access.HorizonYears, fishingTools, departing, access.Candidates, sites,
                assigned, harvest, covered, access.FishingToolHarvestMultiplier, explicitHarvest: true);
        }
    }
}
