using System;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;

internal static class ElderOutlookChecks
{
    public static int Run()
    {
        int count = 0;
        void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException("Elder outlook: " + reason);
            count++;
        }
        var json = new JsonSerializerOptions { IncludeFields = true };
        var w = KilnChecks.Fixture();
        var c = w.Camps[0];
        c.Inventory.HandTools = 20;
        c.Inventory.Pots = 0;
        c.Inventory.Clay = 4;
        c.Food = 0;
        var intent = EconomicIntent.From(c);
        intent.AutomationTurns = 0;
        var work = new[] { new ElderWork { Good = CraftGood.Pots, Quantity = 9 } };
        ElderOutlookRow[] Query() => ElderOutlook.Project(w, c.Player, c.Id, intent, work);
        ElderOutlookRow Get(ElderOutlookRow[] rows, string item) => rows.Single(r => r.Item == item);
        string Snapshot() => JsonSerializer.Serialize(Query(), json);

        var unstaffed = Query();
        Check(Get(unstaffed, "Pots").Produced.High == 0, "no Potter or Craftsperson");
        Check(Get(unstaffed, "Clay").Demand.Low == 8 && Get(unstaffed, "Clay").Shortfall.Low == 4,
            "show input shortages even before the final job is staffed");
        intent.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.Potter, Population = 1 });
        string before = SaveCodec.Fingerprint(w);
        string plan = intent.Stamp;
        var staffed = Query();
        var pots = Get(staffed, "Pots");
        Check(pots.Produced.Low == 4 && pots.Produced.High == 8 && pots.Shortfall.Low == 4 &&
            pots.Hints.Contains("needs-Clay"), "staffing, material limit and coarse output");
        Check(Get(staffed, "Clay").Closing.High == 0 && Get(staffed, "HandTools").Closing.Low == 16,
            "projected debits use the shared balances");
        Check(staffed.Select(r => r.Item).Distinct().Count() == staffed.Length &&
            staffed.All(r => r.Hints != null && new[] { r.Demand, r.Produced, r.Shortfall, r.Closing }
                .All(b => double.IsFinite(b.Low) && double.IsFinite(b.High) && b.Low >= 0 &&
                    (b.High == 0 ? b.Low == 0 : b.Low < b.High))), "unique accounts and finite estimates");
        string baseline = Snapshot();
        pots.Hints[0] = "modified";
        pots.Produced.High = 0;
        Check(Snapshot() == baseline && SaveCodec.Fingerprint(w) == before && plan == intent.Stamp && work[0].Quantity == 9,
            "detached results, repeated queries and no authority or input mutation");
        int hidden = Enumerable.Range(0, w.Tiles.Length).First(t => !Knowledge.Visible(w, c.Player).Contains(t));
        w.Tiles[hidden].Food = 0;
        w.Tiles[hidden].Seasons[0].MaxFood = 0;
        w.Tiles[hidden].Freshwater = 0;
        Check(Snapshot() == baseline, "unobserved land and water cannot affect projections");
        w.Tiles[c.Tile].Food -= 0.01;
        Check(Snapshot() == baseline, "a within-band change cannot become a forecast oracle");
        bool denied = false;
        try { ElderOutlook.Project(w, c.Player + 1, c.Id, intent, work); }
        catch (ArgumentException) { denied = true; }
        Check(denied, "player cannot project another camp's stores");

        var rest = new ElderPlan { Camp = c.Id, Intent = intent, Work = work, Idle = c.Population - 1 };
        Check(Get(ElderOutlook.Project(w, c.Player, rest), "Food").Produced.High == 0,
            "idle residents cannot be counted as gatherers");
        var mine = KilnChecks.Fixture();
        var owner = mine.Camps[0];
        int size = mine.Tiles.Length;
        mine.Resources = new WorldResourceState
        {
            MaximumQuantity = 100000, CatalogHash = ResourceCatalog.Hash, ProfileHash = ResourceCatalog.Hash,
            ConfigurationHash = ResourceCatalog.Hash, Provinces = Array.Empty<GeologicalProvince>(),
            Province = new ushort[size], History = new ushort[size], Host = new byte[size], Marine = new byte[size],
            Stone = new ushort[size], Clay = new ushort[size], Wood = new ushort[size], WoodRecoveryPerYear = .05
        };
        mine.Resources.Clay[owner.Tile] = 100;
        var source = MaterialEconomy.Observe(mine, owner, mine.Days).First(s => s.Material == MaterialId.Clay);
        var mining = new ElderPlan { Camp = owner.Id, Intent = EconomicIntent.From(owner), Extraction = Array.Empty<ElderExtraction>() };
        mining.Intent.AutomationTurns = 0;
        mining.Intent.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.ClayMiner, Population = 1 });
        ElderOutlookRow Clay() => Get(ElderOutlook.Project(mine, owner.Player, mining), "Clay");
        Check(Clay().Produced.High == 0, "explicit abstention overrides mineral priorities");
        mining.Extraction = new[] { new ElderExtraction { Source = source.Id, Tile = source.Tile,
            Material = MaterialId.Clay, Role = WorkforceRoles.ClayMiner, WorkerYears = 1 } };
        Check(Clay().Produced.Low > 0 && mine.Resources.Clay[owner.Tile] == 100, "named extraction has a detached projection");
        mining.Extraction[0].WorkerYears = TurnHorizon.Next(mine).Years;
        string abundant = JsonSerializer.Serialize(Clay(), json);
        mine.Resources.Clay[owner.Tile] = 1;
        Check(abundant == JsonSerializer.Serialize(Clay(), json), "no oracle for hidden ore quantities");
        mining.Extraction[0].WorkerYears = TurnHorizon.Next(mine).Years + 1;
        bool overspent = false;
        try { Clay(); } catch (ArgumentException) { overspent = true; }
        Check(overspent, "extraction cannot reuse worker-years");

        var craft = KilnChecks.Fixture();
        var workshop = craft.Camps[0];
        workshop.Inventory.Clay = 10;
        workshop.Inventory.Stone = 10;
        workshop.Inventory.HandTools = workshop.Inventory.Tools = 0;
        var chain = new ElderPlan { Camp = workshop.Id, Intent = EconomicIntent.From(workshop),
            Work = new[] { new ElderWork { Good = CraftGood.Pots, Quantity = 4 },
                new ElderWork { Good = CraftGood.HandTools, Quantity = 2 } } };
        chain.Intent.AutomationTurns = 0;
        chain.Intent.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.Potter, Population = 1 });
        chain.Intent.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.Toolmaker, Population = 1 });
        var operation = ElderOutlook.Project(craft, workshop.Player, chain);
        Check(Get(operation, "Pots").Produced.Low == 2 && Get(operation, "HandTools").Closing.High == 0,
            "same-turn toolmaking supplies the work despite later rank");

        intent.Assignments[0].Population = c.Population;
        var idle = Query();
        Check(Get(idle, "Food").Produced.High == 0 && Get(idle, "Food").Shortfall.Low > 0 &&
            Get(staffed, "Food").Produced.Low > 0, "lost gathering and meal shortage");
        w.Config.TurnDays /= 2;
        Check(Get(Query(), "Food").Demand.Low * 2 == Get(idle, "Food").Demand.Low,
            "meal estimates use the current physical duration");
        work[0].Quantity = double.NaN;
        bool rejected = false;
        try { Query(); } catch (ArgumentException) { rejected = true; }
        Check(rejected, "invalid output request fails without inventing a band");
        return count;
    }
}
