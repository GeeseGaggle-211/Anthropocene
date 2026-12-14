using System;
using System.Linq;
using System.Collections.Generic;
using Anthropocene.Simulation;

internal static class ElderDecisionChecks
{
    private static ElderPlan Plan(Camp c) => new ElderPlan { Camp = c.Id, Intent = new EconomicIntent {
        Labor = new EconomicLaborPlan(), Assignments = new List<PopulationAssignment> {
            new PopulationAssignment { Role = WorkforceRoles.Gatherer, Population = c.Population }
        }
    } };

    private static PreparedTurn Submit(WorldState w, ElderPlan p, int owner = 0, params Order[] orders) =>
        ElderDecision.Prepare(w, new Dictionary<int, List<Order>> { [owner] = orders.ToList() },
            new Dictionary<int, ElderPlan[]> { [owner] = new[] { p } });

    public static int Run()
    {
        int checks = 0;
        void Check(bool value, string why)
        {
            if (!value) throw new Exception("Elder decision: " + why);
            checks++;
        }
        void Reject(Action invalid, string why)
        {
            try { invalid(); }
            catch (ArgumentException) { checks++; return; }
            throw new Exception("Expected rejection: " + why);
        }

        var w = KilnChecks.Fixture();
        var c = w.Camps[0];
        var p = Plan(c);
        string start = SaveCodec.Fingerprint(w);
        Reject(() => Submit(w, p, 1), "foreign request");
        Reject(() => Submit(w, p, 0, new Order(OrderKind.NoOp, c.Id)), "ordinary slot collision");
        p.Intent.AutomationTurns = -1;
        Reject(() => Submit(w, p), "planner delegation");
        p.Intent.AutomationTurns = 0;
        p.Intent.Assignments[0].Population++;
        Reject(() => Submit(w, p), "overstaffing");
        p.Intent.Assignments[0].Population--;
        p.Idle = c.Population;
        p.Intent.Labor.MaterialGatherers = .5;
        Reject(() => Submit(w, p), "overlapping material and idle time");
        p.Intent.Labor.MaterialGatherers = 0;
        p.Work = new[] { new ElderWork { Good = CraftGood.Pots, Quantity = double.PositiveInfinity } };
        Reject(() => Submit(w, p), "non-finite work");
        p.Work[0].Quantity = 4;
        p.Work = new[] { p.Work[0], p.Work[0] };
        Reject(() => Submit(w, p), "duplicate output");
        p.Work = new[] { p.Work[0] };
        p.Intent.Priorities.Pots = 0;
        // Work is authoritative even when the pre-existing priority is zero.
        var prepared = Submit(w, p, 0, new Order(OrderKind.FissionPolicy, c.Id, (int)FissionPolicy.Discourage));
        Check(start == SaveCodec.Fingerprint(w), "failed and accepted preparation are pure");
        Check(!prepared.AutomatedCamps.Contains(c.Id) && !prepared.DemandAllocations.ContainsKey(c.Id), "no workforce compiler");
        p.Work[0].Quantity = 100;
        p.Intent.Assignments.Clear();
        var record = new TurnResolver().Resolve(w, prepared);
        var receipt = ElderDecision.Receipt(prepared, record, c.Player).Single();
        Check(receipt.Work.Single().Requested == 4 && receipt.Work.Single().Status == "Unfilled" &&
              receipt.Accepted.Assignments.Single().Population == 100, "frozen plan survives caller mutation");
        Check(receipt.Production.Length == 0 && receipt.Extraction.Length == 0 && receipt.FoodGatherersBeforeExpedition == 0,
            "idle camp has no production");
        Check(ElderDecision.Receipt(prepared, record, 1).Length == 0, "receipts are owner-scoped");
        Reject(() => ElderDecision.Receipt(prepared, new TurnRecord(), 0), "different branch record");

        double Harvest(bool farm, int idle, double reserved)
        {
            var world = NeolithicChecks.Fixture(farm);
            var home = world.Camps[0];
            if (!farm)
            {
                home.Technology = Technology.AnimalHusbandry;
                home.Technologies[(int)Technology.AnimalHusbandry] = true;
                home.People.Progression.Era = Era.Neolithic;
            }
            home.Food = 0;
            var plan = Plan(home);
            plan.Idle = idle;
            plan.Intent.Labor.MaterialGatherers = reserved;
            plan.Extraction = Array.Empty<ElderExtraction>();
            var result = new TurnResolver().Resolve(world, Submit(world, plan));
            return result.Transfers.Where(t => t.Entity == home.Id && t.Kind == "Gathering").Sum(t => t.Food);
        }
        foreach (bool farm in new[] { true, false })
        {
            Check(Harvest(farm, 0, 0) > 0, "unreserved gathering");
            Check(Harvest(farm, 100, 0) == 0, "idle cannot gather");
            Check(Harvest(farm, 0, 100) == 0, "reserved labor cannot gather");
        }

        var mine = NeolithicChecks.Fixture();
        NeolithicChecks.AddResources(mine);
        var camp = mine.Camps[0];
        var source = MaterialEconomy.KnownSources(mine, camp, mine.Days).First(s => s.Material == MaterialId.Stone);
        var dig = Plan(camp);
        dig.Intent.Labor.MaterialGatherers = .5;
        double years = TurnHorizon.Next(mine).Years;
        var req = new ElderExtraction { Material = source.Material, Tile = source.Tile, Source = source.Id,
            Role = WorkforceRoles.Gatherer, WorkerYears = years * .3 };
        dig.Extraction = new[] { req, req };
        Reject(() => Submit(mine, dig), "same labor spent twice");
        dig.Extraction = new[] { req };
        var ready = Submit(mine, dig);
        req.Source = "unknown";
        Reject(() => Submit(mine, dig), "unknown source");
        var paid = new TurnResolver().Resolve(mine, ready);
        var actual = ElderDecision.Receipt(ready, paid, 0).Single().Extraction.Single();
        Check(actual.Source == source.Id && actual.Amount > 0 &&
            actual.WorkerIntervals <= .3 * ready.Horizon.ReferenceIntervals + 1e-9, "named extraction paid once");
        Check(Math.Abs(paid.MaterialTransfers.Single().Before - paid.MaterialTransfers.Single().After - actual.Amount) < 1e-8,
            "stock debit equals delivered volume");

        foreach (var good in new[] { CraftGood.Pots, CraftGood.HousingMaterial, CraftGood.Cloth })
        {
            var stock = KilnChecks.Fixture(false);
            var home = stock.Camps.Single();
            home.Inventory.Pots = home.Inventory.Cloth = home.Inventory.HousingMaterial = 10000;
            if (good == CraftGood.HousingMaterial) home.Inventory.HandTools = 1;
            var job = Plan(home);
            job.Intent.Priorities.Pots = job.Intent.Priorities.Housing = job.Intent.Priorities.Cloth = 0;
            job.Intent.Assignments.Single().Role = good == CraftGood.Pots ? WorkforceRoles.Potter :
                good == CraftGood.Cloth ? WorkforceRoles.Weaver : WorkforceRoles.Builder;
            job.Work = new[] { new ElderWork { Good = good, Quantity = 1 } };
            var staged = Submit(stock, job);
            var completed = new TurnResolver().Resolve(stock, staged);
            var result = ElderDecision.Receipt(staged, completed, 0).Single();
            Check(result.Work.Single().Status == "Filled" && result.Production.Single().Good == good &&
                Math.Abs(result.Production.Single().Output - 1) < 1e-8, "direct stockpiling " + good);
            Check(!home.People.CraftExperience.ContainsKey(NeolithicTech.KilnFiring) &&
                !home.People.CraftExperience.ContainsKey(NeolithicTech.Weaving), "no surplus discovery " + good);
            result.Production[0].Output = -1;
            Check(completed.Production.Single().Output > 0, "detached receipt " + good);
        }

        var trade = TradeChecks.Complementary();
        var manual = Submit(trade, Plan(trade.Camps[0]));
        Check(manual.Trade.Summary.Eligible == 3 && Trade.Plan(trade).Summary.Eligible == 2,
            "player zero participates only in controlled trade");
        var a = KilnChecks.Fixture();
        var b = SaveCodec.Load(SaveCodec.Save(a));
        var empty = new Dictionary<int, List<Order>>();
        new TurnResolver().Resolve(a, empty);
        new TurnResolver().Resolve(b, ElderDecision.Prepare(b, empty, new Dictionary<int, ElderPlan[]>()));
        Check(SaveCodec.Fingerprint(a) == SaveCodec.Fingerprint(b), "native fallback parity");
        Console.WriteLine("PASS: " + checks + " Elder decision assertions");
        return checks;
    }
}
