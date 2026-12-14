using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    [Serializable]
    public sealed class ElderWork
    {
        public CraftGood Good;
        public double Quantity;
        public int Source = -1, Target = -1;
        public int[] Route = Array.Empty<int>();
    }

    [Serializable]
    public sealed class ElderExtraction
    {
        public MaterialId Material;
        public string Role, Source;
        public int Tile;
        public double WorkerYears;
        internal ElderExtraction Copy() => (ElderExtraction)MemberwiseClone();
    }

    [Serializable]
    public sealed class ElderPlan
    {
        public int Camp, Idle;
        public EconomicIntent Intent;
        public ElderWork[] Work = Array.Empty<ElderWork>();
        // Null delegates site selection. An empty list explicitly abstains.
        public ElderExtraction[] Extraction;
        public ElderForaging.GroundRequest[] Grounds;
    }

    public sealed class ElderWorkResult
    {
        public CraftGood Good;
        public double Requested, Ceiling, Output, WorkerIntervals, ExportOutput;
        public string Status;
    }

    public sealed class ElderExtractionResult
    {
        public int Tile;
        public string Source, Role;
        public MaterialId Material;
        public double Amount, WorkerIntervals;
    }

    public sealed class ElderReceipt
    {
        public int Camp, Idle, Turn;
        public double FoodGatherersBeforeExpedition;
        public double Days;
        public EconomicIntent Accepted;
        public ElderWorkResult[] Work;
        public ProductionReceipt[] Production;
        public ElderExtractionResult[] Extraction;
        public IrrigationWaterReceipt[] Water;
    }

    // Explicit orders join the ordinary simultaneous validation and resolution passes.
    // No optimizer is permitted to choose or repair a submitted workforce.
    public static class ElderDecision
    {
        public static PreparedTurn Prepare(WorldState world, IReadOnlyDictionary<int, List<Order>> orders,
            IReadOnlyDictionary<int, ElderPlan[]> plans, PhaseExecution execution = null,
            IReadOnlyDictionary<int, ElderForaging.HuntMode> hunts = null,
            IReadOnlyCollection<int> controlledPlayers = null)
        {
            if (world == null || orders == null || plans == null) throw new ArgumentNullException();
            var submitted = orders.ToDictionary(p => p.Key, p => p.Value?.ToList() ?? throw new ArgumentException("Missing orders."));
            var camps = world.Camps.ToDictionary(c => c.Id);
            var direct = new Dictionary<int, ElderPlan>();
            foreach (var pair in plans.OrderBy(p => p.Key))
            {
                if (pair.Value == null) throw new ArgumentException("Missing plans.");
                if (!submitted.TryGetValue(pair.Key, out var list)) submitted.Add(pair.Key, list = new List<Order>());
                foreach (var request in pair.Value)
                {
                    if (request == null || !camps.TryGetValue(request.Camp, out var c) ||
                        c.Player != pair.Key || c.Population <= 0 || direct.ContainsKey(c.Id))
                        throw new ArgumentException("Expected one plan per owned living settlement.");
                    var plan = Freeze(request);
                    direct.Add(c.Id, plan);
                    list.Add(new Order(OrderKind.Economy, c.Id) { Economy = plan.Intent });
                }
            }
            // Controller membership is fixed before joint settlement. A move or
            // dispatch retains the prior workforce without summoning automation.
            var manual = controlledPlayers == null ? plans.Keys.ToHashSet() : controlledPlayers.ToHashSet();
            if (plans.Keys.Any(p => !manual.Contains(p))) throw new ArgumentException("Plan outside controller roster.");
            if (manual.Any(owner => orders.TryGetValue(owner, out var list) && list.Any(o => o?.Kind == OrderKind.Economy)))
                throw new ArgumentException("Direct controllers must use plans for economic orders.");
            if (hunts != null && hunts.Count > 0)
            {
                var parties = world.Hunters.ToDictionary(h => h.Id);
                foreach (var id in hunts.Keys)
                    if (!parties.TryGetValue(id, out var h) || controlledPlayers != null && !manual.Contains(h.Player) ||
                        !orders.TryGetValue(h.Player, out var list) || !list.Any(o => o?.Entity == id))
                        throw new ArgumentException("Hunt requires the party owner's order.");
            }
            var prepared = TurnPlanner.Prepare(world, submitted, null, execution, null, direct, hunts, manual);
            ElderForaging.ValidateHunts(prepared);
            return prepared;
        }

        private static ElderPlan Freeze(ElderPlan request)
        {
            if (request.Intent == null || request.Intent.AutomationTurns != 0 || request.Work == null ||
                request.Idle < 0 || request.Intent.Assignments == null || request.Intent.Assignments.Any(a => a == null))
                throw new ArgumentException("A direct plan requires manual assignments, work and nonnegative idle labor.");
            var intent = request.Intent.Copy();
            intent.Assignments.Sort((a,b) => string.CompareOrdinal(a.Role, b.Role));
            var labor = intent.Labor ??= new EconomicLaborPlan();
            if (!Finite(labor.FulfilmentPosition) || labor.FulfilmentPosition > 1 ||
                !Finite(labor.LabourPrice) || !Finite(labor.FarmLabourPrice))
                throw new ArgumentException("Invalid published economic values.");
            var seen = new HashSet<CraftGood>();
            var work = new List<ElderWork>();
            foreach (var item in request.Work)
            {
                if (item == null || !Enum.IsDefined(typeof(CraftGood), item.Good) || !seen.Add(item.Good) ||
                    !Finite(item.Quantity) || item.Quantity == 0 || item.Route == null)
                    throw new ArgumentException("Expected unique positive work requests.");
                work.Add(new ElderWork { Good = item.Good, Quantity = item.Quantity, Source = item.Source,
                    Target = item.Target, Route = (int[])item.Route.Clone() });
            }
            return new ElderPlan { Camp = request.Camp, Idle = request.Idle, Intent = intent, Work = work.ToArray(),
                Extraction = request.Extraction?.Select(x => x?.Copy()).ToArray(),
                Grounds = request.Grounds?.Select(g => g == null ? null : new ElderForaging.GroundRequest {
                    Tile = g.Tile, ToolRank = g.ToolRank, Effort = g.Effort, HarvestFraction = g.HarvestFraction }).ToArray() };
        }

        private static bool Finite(double x) => x >= 0 && !double.IsInfinity(x);

        // Called only after the normal ownership, workforce, technology and policy checks.
        internal static ProductionOrder Bind(WorldState w, Camp c, ElderPlan plan)
        {
            var assignments = plan.Intent.Assignments;
            var labor = plan.Intent.Labor;
            int free = c.Population - assignments.Where(a => a.Role != WorkforceRoles.Gatherer).Sum(a => a.Population);
            if (plan.Idle > free || labor.MaterialGatherers > free - plan.Idle ||
                plan.Grounds?.Length > 0 && !FishingEconomy.FeatureEnabled(w, c))
                throw new ArgumentException("Infeasible labor reservation or fishing request.");
            if (plan.Extraction != null && plan.Extraction.Length > 0)
            {
                var sources = MaterialEconomy.KnownSources(w, c, w.Days).Select(s => (s.Id, s.Tile, s.Material)).ToHashSet();
                var spent = new Dictionary<string, double>();
                foreach (var x in plan.Extraction)
                {
                    if (x == null || !Finite(x.WorkerYears) || x.WorkerYears == 0 || x.Role == null ||
                        x.Role != WorkforceRoles.Gatherer && x.Role != MaterialEconomy.Specialist(x.Material) ||
                        !sources.Contains((x.Source, x.Tile, x.Material)))
                        throw new ArgumentException("Invalid local extraction request.");
                    double workers = x.Role == WorkforceRoles.Gatherer ? labor.MaterialGatherers :
                        assignments.FirstOrDefault(a => a.Role == x.Role)?.Population ?? 0;
                    spent.TryGetValue(x.Role, out double used);
                    spent[x.Role] = used + x.WorkerYears;
                    if (spent[x.Role] > workers * TurnHorizon.Next(w).Years + 1e-9)
                        throw new ArgumentException("Extraction exceeds assigned worker-years.");
                }
            }
            var caps = Enum.GetValues(typeof(CraftGood)).Cast<CraftGood>().ToDictionary(g => g, g => 0d);
            var recipes = NeolithicProduction.Recipes(w.Config);
            foreach (var item in plan.Work)
            {
                var recipe = recipes.FirstOrDefault(r => r.Good == item.Good);
                if (!NeolithicProduction.IsInfrastructureGood(item.Good) &&
                    (item.Source != -1 || item.Target != -1 || item.Route.Length != 0 ||
                     !NeolithicProduction.RecipeAvailable(w, c, recipe) ||
                     recipe.SpecialistOnly && !c.People.HasTech(recipe.Track)))
                    throw new ArgumentException("Unavailable recipe or unexpected site.");
                caps[item.Good] = item.Quantity;
            }
            var order = new ProductionOrder(plan.Work.Select(x => x.Good).ToArray(), (IReadOnlyDictionary<CraftGood, double>)caps);
            order.Direct = true;
            ElderCapital.Configure(w, c, order, plan.Work);
            return order;
        }

        public static ElderReceipt[] Receipt(PreparedTurn prepared, TurnRecord record, int player)
            => Receipts(prepared, record, new[] { player })[player];

        internal static Dictionary<int, ElderReceipt[]> Receipts(PreparedTurn prepared, TurnRecord record,
            IEnumerable<int> players)
        {
            if (record == null || !ReferenceEquals(prepared?.ResolvedRecord, record))
                throw new ArgumentException("Receipt requires the record returned by this resolution.");
            var recipients = players.ToDictionary(player => player, player => new List<ElderReceipt>());
            if (prepared.ElderPlans.Count == 0) return recipients.ToDictionary(p => p.Key, p => p.Value.ToArray());
            var products = record.Production.ToLookup(x => x.Camp);
            var extractions = record.MaterialTransfers.ToLookup(x => x.Camp);
            var water = record.IrrigationWater?.ToLookup(x => x.Operator);
            foreach (var plan in prepared.ElderPlans.Values.OrderBy(p => p.Camp))
            {
                var need = prepared.Needs[plan.Camp];
                if (!recipients.TryGetValue(need.ElderPlayer, out var receipts)) continue;
                var production = products[plan.Camp].Select(x => x.Copy()).ToArray();
                var byGood = production.ToLookup(x => x.Good);
                receipts.Add(new ElderReceipt {
                    Camp = plan.Camp, Idle = plan.Idle, Turn = prepared.Turn, Days = record.Duration,
                    Accepted = plan.Intent.Copy(),
                    FoodGatherersBeforeExpedition = need.Residents - plan.Idle -
                        plan.Intent.Assignments.Where(a => a.Role != WorkforceRoles.Gatherer).Sum(a => a.Population) -
                        plan.Intent.Labor.MaterialGatherers,
                    Production = production,
                    Extraction = extractions[plan.Camp]
                        .Select(x => new ElderExtractionResult { Tile = x.Tile, Source = x.Source, Role = x.Role,
                            Material = x.Material, Amount = x.Amount, WorkerIntervals = x.WorkerIntervals }).ToArray(),
                    Water = water?[plan.Camp].Select(x => x.Copy()).ToArray() ?? Array.Empty<IrrigationWaterReceipt>(),
                    Work = plan.Work.Select(item => {
                        var made = byGood[item.Good];
                        double output = made.Sum(x => x.Output);
                        double export = Math.Min(output, need.Exports?[(int)item.Good] ?? 0);
                        return new ElderWorkResult { Good = item.Good, Requested = item.Quantity, Output = output,
                            Ceiling = need.Order.Ceiling(item.Good), ExportOutput = export,
                            WorkerIntervals = made.Sum(x => x.WorkerIntervals),
                            Status = output <= 0 ? "Unfilled" : output >= item.Quantity * (1 - 1e-9) ? "Filled" : "Partial" };
                    }).ToArray()
                });
            }
            return recipients.ToDictionary(p => p.Key, p => p.Value.ToArray());
        }
    }
}
