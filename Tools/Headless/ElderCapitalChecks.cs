using System;
using System.Collections.Generic;
using System.Linq;
using Anthropocene.Simulation;

internal static class ElderCapitalChecks
{
    private static int checks;
    private static void Check(bool condition, string reason)
    {
        checks++;
        if (!condition) throw new Exception("Elder capital: " + reason);
    }
    private static void Near(double actual, double expected, string reason)
        => Check(Math.Abs(actual - expected) < 1e-8, reason + $" ({actual:R} vs {expected:R})");

    private static ProductionOrder Bind(WorldState w, params ElderWork[] work)
    {
        var order = new ProductionOrder(work.Select(x => x.Good).ToArray(), work.ToDictionary(x => x.Good, x => x.Quantity));
        ElderCapital.Configure(w, w.Camps[0], order, work);
        return order;
    }

    private static void Reject(WorldState w, ElderWork item, string reason)
    {
        try { Bind(w, item); }
        catch (ArgumentException) { Check(true, reason); return; }
        throw new Exception("Elder capital accepted " + reason);
    }

    private static WorldState CanalWorld(out ElderWork canal)
    {
        var w = AgriculturalTechnologyChecks.Fixture();
        var c = w.Camps[0];
        w.Config.TurnDays = 20 * w.Config.DaysPerYear;
        w.Config.EconomicAllocation = EconomicAllocationStrategy.DemandControl;
        c.PlantFood = 1e9;
        c.People.NeolithicTechnologies.Add(NeolithicTech.Irrigation);
        c.StationaryTurns = 5;
        c.StationaryYears = 100;
        canal = new ElderWork { Good = CraftGood.CanalConstruction, Quantity = 1,
            Source = w.Map.Neighbors(c.Tile).First(), Route = new[] { c.Tile }, Target = c.Tile };
        return w;
    }

    private static void CanalRights()
    {
        var w = CanalWorld(out var canal);
        var c = w.Camps[0];
        c.IsVillage = false;
        Reject(w, canal, "mobile canal");
        c.IsVillage = true;
        c.People.NeolithicTechnologies.Remove(NeolithicTech.Irrigation);
        Reject(w, canal, "missing irrigation technology");
        c.People.NeolithicTechnologies.Add(NeolithicTech.Irrigation);
        var t = w.Tiles[canal.Target];
        t.CultivationOperator = c.Id + 1;
        Near(Bind(w, canal).Ceiling(canal.Good), 0, "foreign field cannot be funded");
        t.CultivationOperator = c.Id;
        t.Elevation = 1;
        Reject(w, canal, "uphill intake");
        t.Elevation = .1f;
        canal.Target = canal.Source;
        Reject(w, canal, "mismatched endpoint");
        canal.Target = c.Tile;
        canal.Route = new[] { c.Tile, c.Tile };
        Reject(w, canal, "cycle");
        string before = SaveCodec.Fingerprint(w);
        try
        {
            Resolve(w, 1, canal);
            throw new Exception("Elder capital accepted a malformed path.");
        }
        catch (ArgumentException)
        {
            Check(SaveCodec.Fingerprint(w) == before, "rejected path leaves the frozen world untouched");
        }
        canal.Route = new[] { c.Tile };
        w.Config.VisionRadius = 0;
        Reject(w, canal, "hidden intake");
        w.Config.VisionRadius = 2;
        var source = w.Tiles[canal.Source];
        source.WaterBody = WaterKind.Saltwater;
        Reject(w, canal, "saline intake");
        source.WaterBody = WaterKind.Freshwater;
        for (int k = 0; k < 4; k++) source.Seasons[k].WaterRecoveryPerDay = 0;
        Check(new ElderCapital.CanalSites(w, c).Project(canal.Source, canal.Target, canal.Route) != null,
            "private recovery rate does not change candidates");
        Near(Bind(w, canal).Ceiling(canal.Good), 0, "nonrenewing source cannot be funded");
        var record = Resolve(w, 1, canal);
        Check(!record.Production.Any(r => r.Good == canal.Good && r.Output > 0) &&
            (w.Canals == null || w.Canals.Count == 0), "no paid work without renewable water");
    }

    private static TurnRecord Resolve(WorldState w, int builders, params ElderWork[] work)
    {
        var c = w.Camps[0];
        var intent = EconomicIntent.From(c);
        intent.AutomationTurns = 0;
        intent.Labor = new EconomicLaborPlan();
        intent.Assignments = new List<PopulationAssignment> {
            new PopulationAssignment { Role = WorkforceRoles.Farmer, Population = 40 },
            new PopulationAssignment { Role = WorkforceRoles.Gatherer, Population = c.Population - 40 - builders }
        };
        if (builders > 0)
            intent.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.Builder, Population = builders });
        var plan = new ElderPlan { Camp = c.Id, Intent = intent, Work = work };
        string before = SaveCodec.Fingerprint(w);
        var prepared = ElderDecision.Prepare(w, new Dictionary<int, List<Order>>(),
            new Dictionary<int, ElderPlan[]> { [c.Player] = new[] { plan } });
        Check(SaveCodec.Fingerprint(w) == before, "preparation is pure");
        var record = new TurnResolver().Resolve(w, prepared);
        var receipt = ElderDecision.Receipt(prepared, record, c.Player).Single();
        Check(receipt.Work.Select(r => r.Good).SequenceEqual(work.Select(r => r.Good)), "receipt preserves project rank");
        for (int i = 0; i < work.Length; i++)
        {
            var r = receipt.Work[i];
            Near(r.Requested, work[i].Quantity, "original request survives capping");
            Check(r.Output <= r.Ceiling + 1e-8 && r.Ceiling <= r.Requested + 1e-8, "paid output respects authorization");
            Near(r.Output, record.Production.Where(p => p.Camp == c.Id && p.Good == r.Good).Sum(p => p.Output),
                "receipt matches actual output");
        }
        return record;
    }

    private static void ProactiveCanal()
    {
        var w = CanalWorld(out var canal);
        var c = w.Camps[0];
        var fertile = w.Tiles[w.Map.Neighbors(c.Tile).First(i => i != canal.Source)];
        fertile.CultivationCapital = 0;
        fertile.Cultivated = false;
        fertile.Cultivation = 0;
        Check(!IrrigationEconomy.FertileGate(w, c), "undeveloped fertile alternative");
        DemandController.Plan(w, c, EconomicIntent.From(c), out _, out var allocation);
        Check(!allocation.Requests.Any(r => r.Good == canal.Good && r.Units > 0), "heuristic declines project");
        var order = Bind(w, canal);
        canal.Route[0] = -1;
        Check(order.Irrigation.Project.Route.Single() == c.Tile, "project owns its route");
        canal.Route[0] = c.Tile;
        var upkeep = new ElderWork { Good = CraftGood.CanalMaintenance, Quantity = 99 };
        Near(Bind(w, upkeep).Ceiling(upkeep.Good), 0, "no prepayment on nonexistent network");

        c.Inventory.HousingMaterial = 6;
        Resolve(w, 1, canal);
        var segment = w.Canals.Single();
        Near(segment.Construction, .5, "physical materials bind despite abundant food and labor");
        Near(c.Inventory.HousingMaterial, 0, "paid once");
        Near(segment.FundedYears, 0, "incomplete work supplies no service");
        Near(Bind(w, canal).Ceiling(canal.Good), .5, "residual construction cap");
        c.Inventory.HousingMaterial = 100;
        c.PlantFood = 1e9;
        Resolve(w, 1, canal);
        Near(w.Canals.Single().Construction, 1, "completed on resubmission");
        Near(w.Canals.Single().FundedYears, 20, "commissioning funded once");
        Check(w.IrrigatedFields.Single().Tile == c.Tile, "chosen field connected");
        Reject(w, canal, "duplicate irrigated field");
        Near(Bind(w, upkeep).Ceiling(upkeep.Good), 20, "one segment-year per year");
        w = CanalWorld(out canal);
        Resolve(w, 0, canal);
        Check(w.Canals == null || w.Canals.Count == 0, "no implicit builders");
    }

    private static void RankedProjects()
    {
        foreach (bool canalFirst in new[] { false, true })
        {
            var w = CanalWorld(out var canal);
            var c = w.Camps[0];
            w.Config.Kilns = new KilnSettings();
            w.Config.TurnDays = 10 * w.Config.DaysPerYear;
            c.People.NeolithicTechnologies.Add(NeolithicTech.KilnFiring);
            c.Inventory.HousingMaterial = 12;
            c.Inventory.Tools = 0;
            c.Inventory.HandTools = 4;
            var kiln = new ElderWork { Good = CraftGood.KilnConstruction, Quantity = 2 };
            var home = new ElderWork { Good = CraftGood.Housing, Quantity = 1 };
            var record = Resolve(w, 1, canalFirst ? new[] { canal, kiln, home } : new[] { kiln, home, canal });
            var jobs = record.Production.Where(r => r.Camp == c.Id && r.Role == WorkforceRoles.Builder).ToArray();
            Near(jobs.Sum(r => r.WorkerIntervals) * w.Config.BaseDays / w.Config.DaysPerYear, 10, "one Builder shared once");
            Near(jobs.Sum(r => r.HousingMaterial), canalFirst ? 11.875 : 53.0 / 6, "ranked material debits");
            Near(jobs.Sum(r => r.HandToolsConsumed), canalFirst ? 3.375 : 11.0 / 3, "ranked tool debits");
            Near(jobs.Where(r => r.Good == CraftGood.Housing).Sum(r => r.Output), canalFirst ? .375 : 1, "housing rank");
            Near(w.Canals.Single().Construction, canalFirst ? 1 : 2.0 / 3, "canal rank");
            Near(w.Kilns[c.Tile].Capacity, 2, "kiln site commission");
        }
    }

    // Controlled forcing. Keep food and inputs available, but pay the ordinary
    // recipes every interval. This checks the service clock, not self-sufficiency.
    private static void SoilTrajectory()
    {
        var w = CanalWorld(out var canal);
        var c = w.Camps[0];
        // The assigned farmers must be able to operate the entire footprint.
        foreach (int tile in CultivationEconomy.Footprint(w, c).Where(i => i != canal.Target))
        {
            w.Tiles[tile].Cultivated = false;
            w.Tiles[tile].CultivationCapital = w.Tiles[tile].Cultivation = 0;
            w.Tiles[tile].CultivationOperator = -1;
        }
        for (int k = 0; k < 4; k++)
        {
            w.Tiles[canal.Source].Seasons[k].MaxFreshwater = 10000;
            w.Tiles[canal.Target].Seasons[k].Moisture = .3f;
        }
        var upkeep = new ElderWork { Good = CraftGood.CanalMaintenance, Quantity = 20 };
        for (int turn = 0; turn < 30; turn++)
        {
            c.PlantFood = 1e9;
            c.Inventory.HousingMaterial = 12;
            c.Inventory.HandTools = 20;
            c.Inventory.Tools = 0;
            c.Inventory.FarmTools = 1000;
            var record = Resolve(w, 1, turn == 0 ? canal : upkeep);
            Near(w.IrrigatedFields.Single().Soil, Math.Min(1, turn * .04), "soil at year " + (turn + 1) * 20);
            Near(w.Canals.Single().FundedYears, 20, "paid service carried forward");
            if (turn == 0) continue;
            var receipt = record.IrrigationWater.Single();
            Near(receipt.SupplyFraction, 1, "water supplied");
            Near(receipt.Withdrawal, receipt.Loss + receipt.Delivery, "withdrawal balance");
            Near(receipt.Delivery, 20000 * (.5 - .3f) / .5, "annual application across 20 years");
            Near(record.Production.Where(r => r.Good == upkeep.Good).Sum(r => r.Output), 20, "maintenance service produced");
        }
        Near(w.Days / w.Config.DaysPerYear, 600, "physical horizon");
    }

    private static void CivicAndKiln()
    {
        var w = KilnChecks.Fixture();
        var c = w.Camps[0];
        w.Config.Civic = new CivicGovernanceSettings { Enabled = true, SanitationEnabled = true };
        var civic = new ElderWork { Good = CraftGood.CivicConstruction, Quantity = 10 };
        var drains = new ElderWork { Good = CraftGood.SanitationConstruction, Quantity = 11 };
        var civicRepair = new ElderWork { Good = CraftGood.CivicMaintenance, Quantity = 1e6 };
        var drainRepair = new ElderWork { Good = CraftGood.SanitationMaintenance, Quantity = 1e6 };
        var kiln = new ElderWork { Good = CraftGood.KilnConstruction, Quantity = 3 };
        Reject(w, civic, "missing civic precedent");
        c.People.CivicPrecedents.Add(CivicPrecedents.CeremonialIntegration);
        Reject(w, drains, "missing drainage precedent");
        c.People.CivicPrecedents.Add(CivicPrecedents.PlannedQuartersAndDrainage);
        c.CivicCapital = c.SanitationCapital = 500;
        c.Inventory.Pots = 1e8;
        var order = Bind(w, kiln, civicRepair, civic, drains, drainRepair);
        double years = TurnHorizon.Next(w).Years;
        Near(order.KilnConstruction, 3, "no pot shortage required");
        Near(order.Civic.Construction, 10, "no civic deficit required");
        Near(order.Sanitation.Construction, 11, "no drainage deficit required");
        Near(order.Civic.Upkeep, 500 * CivicGovernance.EffectiveCivicDecayRate(w, c) * years, "protect surplus civic capital");
        Near(order.Sanitation.Upkeep, 500 * CivicGovernance.SanitationDecayRate(w.Config) * years, "protect surplus drains");
        w.Kilns = new Dictionary<int, KilnSite> { [c.Tile] = new KilnSite { Tile = c.Tile, Camp = c.Id + 1 } };
        Near(Bind(w, kiln).Ceiling(kiln.Good), 0, "foreign kiln blocks payment");
        Reject(KilnChecks.Fixture(false), kiln, "missing kiln technology");
        c.People.NeolithicTechnologies.Remove(NeolithicTech.Construction);
        Reject(w, drains, "missing construction training");
        Near(Bind(w, civic).Civic.Construction, 10, "civic generalists permitted");
    }

    private static void Weir()
    {
        var w = WeirChecks.Fixture();
        var c = w.Camps[0];
        var tile = w.Tiles.Single(t => t.Aquatic).Id;
        var weir = new ElderWork { Good = CraftGood.WeirConstruction, Quantity = 3, Target = tile };
        var order = Bind(w, weir);
        Near(order.WeirConstruction, 1, "site capacity, no payback or fishing quota test");
        Check(order.WeirTile == tile, "named site retained");
        w.FisherySites.Single().OperatorCampId = c.Id + 1;
        Reject(w, weir, "foreign operator on new site");
        WeirEconomy.Commit(w, c, order, 1, w.Days);
        Near(Bind(w, weir).Ceiling(weir.Good), .5, "owner can repair only after accounting for decay");
        w.Weirs[tile].Camp++;
        w.FisherySites.Single().OperatorCampId = c.Id;
        Near(Bind(w, weir).Ceiling(weir.Good), 0, "foreign weir blocks payment even for the operator");
        weir.Target = c.Tile;
        Reject(w, weir, "inland weir");
    }

    public static int Run()
    {
        checks = 0;
        CanalRights();
        CivicAndKiln();
        Weir();
        ProactiveCanal();
        RankedProjects();
        SoilTrajectory();
        Console.WriteLine($"PASS: {checks} direct capital assertions");
        return checks;
    }
}
