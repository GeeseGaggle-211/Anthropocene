using System;
using System.Collections.Generic;
using System.Linq;
using Anthropocene.Simulation;
using Ground = Anthropocene.Simulation.ElderForaging.GroundRequest;
using Mode = Anthropocene.Simulation.ElderForaging.HuntMode;
using Status = Anthropocene.Simulation.ElderForaging.HuntStatus;

internal static class ElderForagingChecks
{
    public static int Run()
    {
        int checks = 0;
        void Check(bool ok, string message)
        {
            if (!ok) throw new Exception("Elder foraging: " + message);
            checks++;
        }
        void Reject(Action action)
        {
            try { action(); }
            catch (ArgumentException) { checks++; return; }
            throw new Exception("Elder foraging accepted an invalid request.");
        }
        bool Near(double a, double b) => Math.Abs(a - b) < 1e-9;

        var world = FishingEconomyChecks.Fixture();
        var camp = world.Camps.Single();
        foreach (int id in world.Map.Neighbors(camp.Tile).Take(4))
        {
            var tile = world.Tiles[id];
            tile.Terrain = Terrain.Shallows;
            tile.ElevationLevel = 0;
            tile.WaterBody = WaterKind.Saltwater;
            tile.FreshwaterSource = FreshwaterSource.None;
            tile.Freshwater = 0;
            tile.Food = tile.PotentialFood = 1000;
            tile.AquaticCondition = 1;
            for (int i = 0; i < tile.Seasons.Length; i++)
            {
                tile.Seasons[i].MaxFood = tile.Seasons[i].MaxPotentialFood = 1000;
                tile.Seasons[i].MaxFreshwater = 0;
            }
        }
        camp.Workforce.Assign(WorkforceRoles.Fisher, 4, camp.Population);
        camp.Inventory.FishingTools = .005;
        var access = FishingEconomy.BuildAccess(world, camp, camp.Tile, camp.Population, world.Days, world.Config.TurnDays);
        Check(access.Candidates.Length == 4 && access.Grounds.Length == 3, "fixture must have an excluded ground");
        int fourth = access.Candidates.Single(g => !access.GroundIds.Contains(g.TileId)).TileId;
        var first = new Ground { Tile = fourth, Effort = .5, ToolRank = 0 };
        var second = new Ground { Tile = access.GroundIds[0], Effort = .25, ToolRank = 1, HarvestFraction = .5 };
        FishingPlan Plan(params Ground[] rows) => ElderForaging.PreparePlan(world, camp, access,
            4, camp.Inventory.FishingTools, world.Config.TurnDays, false, camp.Population, rows);
        string opening = SaveCodec.Fingerprint(world);
        var plan = Plan(second, first);
        var a = plan.Grounds.Single(g => g.TileId == fourth);
        var b = plan.Grounds.Single(g => g.TileId == second.Tile);
        Check(Near(a.AssignedFisherYears, 2 * access.HorizonYears) &&
            Near(b.AssignedFisherYears, access.HorizonYears) && Near(b.HarvestWorkerYears, .5 * access.HorizonYears),
            "effort respects rest and partial harvesting");
        Check(Near(a.ToolCoveredHarvestWorkerYears, .1) && b.ToolCoveredHarvestWorkerYears == 0,
            "tool priority ignores both native ranking and input order");
        Check(Plan(first, second).Grounds.Select(g => g.RequestedCatch)
            .SequenceEqual(plan.Grounds.Select(g => g.RequestedCatch)), "row permutation");
        var tend = Plan(new Ground { Tile = fourth, Effort = 1, HarvestFraction = 0 }).Grounds.Single();
        Check(tend.RequestedCatch == 0 && tend.ToolCoveredHarvestWorkerYears == 0 && tend.CapitalWorkerYears > 0,
            "tending without catch does not use harvesting gear");
        Check(Plan().Grounds.Length == 0, "empty request rests");
        Reject(() => Plan(first, new Ground { Tile = second.Tile, Effort = .5 }));
        Reject(() => Plan(first, new Ground { Tile = fourth, Effort = .5, ToolRank = 1 }));
        Reject(() => Plan(first, new Ground { Tile = second.Tile, Effort = .6, ToolRank = 1 }));
        Reject(() => Plan(new Ground { Tile = camp.Tile, Effort = 1 }));
        Reject(() => Plan(new Ground { Tile = fourth, Effort = double.NaN }));
        Reject(() => Plan(new Ground { Tile = fourth, Effort = 1, HarvestFraction = 2 }));
        Reject(() => Plan(access.Candidates.Select((g, i) =>
            new Ground { Tile = g.TileId, Effort = .25, ToolRank = i }).ToArray()));
        var prior = new FishingGroundPlan(fourth, FishingRoute.Shallows, 1,
            FishingKnowledgeSource.ConservativePrior, false, 0, 0, 0, 0, 0, 0, 0, null, 0);
        var unsurveyed = new FishingAccessPlan(camp.Id, camp.Tile, camp.Population, world.Days,
            access.HorizonDays, access.HorizonYears, access.FishingToolFisherYearsPerUnit,
            access.FishingToolHarvestMultiplier, new[] { prior }, new[] { prior });
        Reject(() => ElderForaging.PreparePlan(world, camp, unsurveyed, 4, camp.Inventory.FishingTools,
            access.HorizonDays, false, camp.Population, new[] { first }));
        Check(SaveCodec.Fingerprint(world) == opening, "plan preparation changed world");
        var policy = new ElderPlan { Camp = camp.Id, Intent = EconomicIntent.From(camp), Grounds = new[] { second, first } };
        var prepared = ElderDecision.Prepare(world, new Dictionary<int, List<Order>>(),
            new Dictionary<int, ElderPlan[]> { [camp.Player] = new[] { policy } });
        first.Tile = camp.Tile; // The accepted request must no longer alias the caller.
        var fishResolver = new TurnResolver();
        var record = fishResolver.Resolve(world, prepared);
        var catches = record.Transfers.Where(t => t.Entity == camp.Id && t.Kind == "FisheryHarvest" && t.Food > 0);
        var selected = plan.Grounds.Select(g => g.TileId).ToArray();
        Check(selected.SequenceEqual(catches.Select(t => t.Tile).Distinct().OrderBy(id => id)) &&
            selected.SequenceEqual(camp.LastSelectedFishingGrounds), "resolution replaced selected grounds");
        Check(Near(camp.Inventory.FishingTools, 0), "gear debit");
        Check(fishResolver.LastFishing.Count == 2 && fishResolver.LastFishing.All(r =>
            r.Camp == camp.Id && r.Player == camp.Player && r.Operator && r.CapitalWorkerYears > 0 &&
            Near(r.Food, catches.Where(t => t.Tile == r.Tile).Sum(t => t.Food))), "fishing receipts");

        // Two trapped herds let us distinguish the named target from the most plentiful prey.
        (string fingerprint, ElderForaging.HuntReceipt receipt, int small, int large) Hunt(
            Mode? mode, OrderKind order, bool miss = false, bool reject = false)
        {
            var w = FishingEconomyChecks.Fixture(240);
            w.Config.FieldDomesticationEnabled = true;
            w.Config.HuntEfficiency = 1;
            w.Config.HuntVariance = 0;
            w.Config.SustainableHuntPopulation = 1;
            var home = w.Camps.Single();
            var hunter = new Hunter { Id = w.NextId++, Tile = home.Tile, Population = 8,
                Player = home.Player, SocietyId = home.SocietyId, SourceCamp = home.Id };
            home.Population -= hunter.Population;
            w.Hunters.Add(hunter);
            foreach (int id in w.Map.Neighbors(home.Tile)) w.Tiles[id].ElevationLevel = 10;
            var small = new Herd { Id = w.NextId++, Tile = home.Tile, Animals = 10 };
            var large = new Herd { Id = w.NextId++, Tile = home.Tile, Animals = 20 };
            var away = new Herd { Id = w.NextId++, Tile = w.Map.At(12, 8), Animals = 15 };
            w.Herds.AddRange(new[] { small, large, away });
            int target = order == OrderKind.Hunt ? (miss && reject ? -1 : miss ? away.Id : small.Id) : -1;
            var submitted = new Dictionary<int, List<Order>>
            {
                [home.Player] = new List<Order> { new Order(order, hunter.Id, target) }
            };
            var modes = mode.HasValue ? new Dictionary<int, Mode> { [hunter.Id] = mode.Value } : null;
            PreparedTurn Prepare() => modes == null ? TurnPlanner.Prepare(w, submitted) :
                ElderDecision.Prepare(w, submitted, new Dictionary<int, ElderPlan[]>(), hunts: modes);
            var resolver = new TurnResolver();
            if (reject)
            {
                string before = SaveCodec.Fingerprint(w);
                Reject(() => Prepare());
                Check(before == SaveCodec.Fingerprint(w), "rejected hunt advanced the world");
                return default;
            }
            var turn = Prepare();
            modes?.Clear();
            var result = resolver.Resolve(w, turn);
            var receipt = resolver.LastHunts.SingleOrDefault();
            if (receipt != null)
                Check(receipt.Player == hunter.Player && receipt.Hunter == hunter.Id && receipt.Target == target &&
                    Near(receipt.Food, result.Transfers.Where(t => t.Entity == hunter.Id && t.Kind == "Hunting").Sum(t => t.Food)),
                    "receipt disagrees with committed order or transfers");
            return (SaveCodec.Fingerprint(w), receipt, small.LastHostileTurnPlusOne, large.LastHostileTurnPlusOne);
        }
        var baseline = Hunt(null, OrderKind.Hunt);
        var legacy = Hunt(Mode.Legacy, OrderKind.Hunt);
        Check(legacy.fingerprint == baseline.fingerprint && legacy.receipt == null &&
            legacy.small == 0 && legacy.large > 0, "native parity");
        var named = Hunt(Mode.NamedOnly, OrderKind.Hunt);
        Check(named.small > 0 && named.large == 0 && named.receipt.ActualHerd == named.receipt.Target &&
            named.receipt.Status == Status.Harvested && named.receipt.Kills > 0, "named selection");
        var missed = Hunt(Mode.NamedOnly, OrderKind.Hunt, miss: true);
        Check(missed.small == 0 && missed.large == 0 && missed.receipt.Status == Status.Missed &&
            missed.receipt.ActualHerd == -1, "no fallback for a missed named target");
        var opportunistic = Hunt(Mode.Opportunistic, OrderKind.NoOp);
        Check(opportunistic.small == 0 && opportunistic.large > 0 && opportunistic.receipt.Kills > 0,
            "opportunistic hunt on wait");
        var abstain = Hunt(Mode.Abstain, OrderKind.NoOp);
        Check(abstain.small == 0 && abstain.large == 0 && abstain.receipt.Status == Status.Abstained,
            "abstention cannot trigger hostility");
        Hunt(Mode.NamedOnly, OrderKind.NoOp, reject: true);
        Hunt(Mode.NamedOnly, OrderKind.Hunt, miss: true, reject: true);
        Hunt(Mode.Abstain, OrderKind.Hunt, reject: true);
        Hunt((Mode)99, OrderKind.NoOp, reject: true);
        Console.WriteLine("PASS: " + checks + " Elder foraging assertions");
        return checks;
    }
}
