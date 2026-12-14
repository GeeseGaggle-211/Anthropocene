using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    [Serializable]
    public sealed class ElderBand
    {
        public double Low, High;

        // Bucket a public estimate. These are orders of magnitude, not confidence
        // limits on the eventual harvest. Zero is a separate, known outcome.
        internal static ElderBand Of(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentException("Outlook quantity must be finite.");
            if (value <= 0) return new ElderBand();
            if (value < 1.0 / 1024) return new ElderBand { High = 1.0 / 1024 };
            double low = Math.Pow(2, Math.Min(1023, Math.Floor(Math.Log(value, 2))));
            if (low > value) low *= .5;
            if (low * 2 <= value) low *= 2;
            return new ElderBand { Low = low, High = Math.Min(double.MaxValue, 2 * low) };
        }
    }

    [Serializable]
    public sealed class ElderOutlookRow
    {
        public string Item, Unit;
        public double Opening;
        public ElderBand Produced, Demand, Shortfall, Closing;
        public string[] Hints;
    }

    // One-turn owner estimate for a proposed staffing and ordered production list.
    // No trial Prepare, demand controller, route validation, rival decisions or
    // next-state sampling. Estimate only current-site work and current residents.
    // Food is a roll-up. Clothing and Shelter are service views, not extra stocks.
    public static class ElderOutlook
    {
        private sealed class Balance
        {
            internal readonly string Name, Unit;
            internal readonly SortedSet<string> Hints = new SortedSet<string>(StringComparer.Ordinal);
            internal double Opening, Made, Used, Need, Requested;
            internal double Left => Math.Max(0, Opening + Made - Used);
            internal Balance(string name, string unit, double opening = 0)
            {
                Name = name; Unit = unit; Opening = opening;
            }
            internal ElderOutlookRow Row()
            {
                // A requested output is a production goal. Existing stock can
                // satisfy consumption, but cannot count as work just performed.
                double gap = Math.Max(Requested - Made, Need - Opening - Made);
                return new ElderOutlookRow
                {
                    Item = Name, Unit = Unit, Opening = Opening, Produced = ElderBand.Of(Made),
                    Demand = ElderBand.Of(Math.Max(Requested, Need)), Shortfall = ElderBand.Of(gap),
                    Closing = ElderBand.Of(Left), Hints = Hints.ToArray()
                };
            }
        }

        public static ElderOutlookRow[] Project(WorldState w, int player, int campId,
            EconomicIntent intent, ElderWork[] work)
            => Project(w, player, new ElderPlan { Camp = campId, Intent = intent, Work = work });

        public static ElderOutlookRow[] Project(WorldState w, int player, ElderPlan plan,
            PlanningIndex index = null)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (plan?.Intent == null) throw new ArgumentNullException(nameof(plan));
            index ??= new PlanningIndex(w);
            if (!ReferenceEquals(index.World, w) || !index.Camps.TryGetValue(plan.Camp, out var c) ||
                c.Player != player || c.Population <= 0)
                throw new ArgumentException("A resident settlement of this player is required.");
            var view = new AgentObservationBuilder().BuildForValidation(w, player, index);
            var intent = plan.Intent;
            var work = plan.Work;
            var home = view.Settlements.Single(s => s.Id == c.Id);
            string error = EconomicIntents.Validate(view, home, intent);
            if (error != null) throw new ArgumentException(error, nameof(intent));
            work ??= Array.Empty<ElderWork>();
            var horizon = TurnHorizon.Next(w);
            double intervals = horizon.ReferenceIntervals;
            var cfg = w.Config;
            var n = cfg.Neolithic;
            var staff = intent.Assignments.ToDictionary(a => a.Role, a => a.Population);
            int Count(string role) => staff.TryGetValue(role, out int count) ? count : 0;
            double gatherers = c.Population - staff.Values.Sum() + Count(WorkforceRoles.Gatherer);
            double materialWork = intent.Labor?.MaterialGatherers ?? 0;
            if (plan.Idle < 0 || plan.Idle + materialWork > gatherers)
                throw new ArgumentException("Idle and material work exceed available gatherers.");
            gatherers -= plan.Idle;
            double farmers = Count(WorkforceRoles.Farmer) - (intent.Labor?.ExpansionFarmers ?? 0);

            // Use only the public bands, even within sight. An actor can query
            // many hypothetical staffing levels against this same observation.
            double Mid(int band)
            {
                var cut = cfg.BandThresholds;
                double low = band == 0 ? 0 : cut[band - 1];
                double high = band < cut.Length ? cut[band] : Math.Max(1, low);
                return (low + high) * .5;
            }
            // Invert the two public normalization scales in TileObservation (Agents.cs).
            double Available(TileObservation t) => 70 * Mid(t.Food) + 30 * Mid(t.Productivity) * intervals;
            var local = view.Tiles.Values.Where(t => view.Map.Distance(c.Tile, t.Id) <= 1).OrderBy(t => t.Id).ToArray();
            var land = local.Where(t => t.Land).ToArray();
            double farmWork = land.Any(t => t.Cultivation > 0) ? Math.Max(0, farmers) * cfg.FarmerProductivity : 0;
            var plants = new Balance("PlantFood", "food.plant", c.PlantFood);
            var animals = new Balance("AnimalFood", "food.animal", c.AnimalFood);
            var fish = new Balance("AquaticFood", "food.aquatic", c.AquaticFood);
            plants.Made = Math.Min(land.Sum(Available), (gatherers - materialWork + farmWork) * cfg.GatherPerPerson * intervals);
            plants.Hints.Add("Gatherer"); if (home.Agriculture) plants.Hints.Add("Farmer");
            double herd = view.Herds.Where(h => h.OwnedDomestic && h.DomesticCamp == c.Id).Sum(h => (double)h.Count.Representative);
            animals.Made = Math.Min(herd, Count(WorkforceRoles.Herder) * cfg.AnimalsPerHerder)
                * cfg.AnimalFoodPerManagedAnimal * cfg.Consumption * intervals;
            animals.Hints.Add("Herder");
            double catchCapacity = Count(WorkforceRoles.Fisher) * cfg.FishPerPerson * intervals;
            if (plan.Grounds == null)
            {
                fish.Made = Math.Min(local.Where(t => t.Aquatic).Sum(Available), catchCapacity);
                fish.Hints.Add("adjacent-estimate");
            }
            else
            {
                if (plan.Grounds.Length > 3 || plan.Grounds.Length > 0 && Count(WorkforceRoles.Fisher) == 0)
                    throw new ArgumentException("Fishing requires staff and permits at most three sites.");
                var visited = new HashSet<int>();
                var ranks = new HashSet<int>();
                double effort = 0;
                foreach (var g in plan.Grounds)
                {
                    if (g == null || !visited.Add(g.Tile) || g.ToolRank < 0 || !ranks.Add(g.ToolRank) ||
                        !(g.Effort > 0 && g.Effort <= 1) ||
                        !(g.HarvestFraction >= 0 && g.HarvestFraction <= 1) || (effort += g.Effort) > 1 + 1e-12)
                        throw new ArgumentException("Invalid fishing effort.");
                    if (!view.Tiles.TryGetValue(g.Tile, out var tile) || !tile.Aquatic)
                    {
                        fish.Hints.Add("omits-unseen-grounds");
                        continue;
                    }
                    double distance = FishingEconomy.DistanceFactor(view.Map.Distance(c.Tile, g.Tile));
                    fish.Made += Math.Min(Available(tile), catchCapacity * g.Effort * g.HarvestFraction * distance);
                }
            }
            fish.Hints.Add("Fisher");
            var food = new[] { plants, animals, fish };
            double meals = c.Population * cfg.Consumption * intervals;
            double supplies = food.Sum(f => f.Left);
            foreach (var f in food)
            {
                double portion = supplies > 0 ? f.Left / supplies : 0;
                f.Need = meals * portion;
                f.Used = Math.Min(f.Need, f.Left);
            }

            var rows = new List<Balance>(food);
            var raw = new Dictionary<MaterialId, Balance>();
            // Only the identity and location of accessible deposits are public.
            // A query with varying effort must never reveal the hidden remaining balance.
            var localSources = MaterialEconomy.Observe(w, c, w.Days)
                .Where(s => view.Tiles.ContainsKey(s.Tile)).Select(s => (s.Id, s.Tile, s.Material)).ToHashSet();
            double Priority(MaterialId m) => m == MaterialId.Clay ? intent.ClayPriority :
                m == MaterialId.Wood ? intent.WoodPriority : intent.StonePriority;
            double total = MaterialEconomy.Materials.Sum(Priority);
            foreach (var m in MaterialEconomy.Materials)
            {
                var balance = new Balance(m.ToString(), "material." + m, MaterialEconomy.Inventory(c, m));
                string role = MaterialEconomy.Specialist(m);
                double rate = Count(role) * SpecialistProductivity.ExtractionRate(w, c, m, role);
                if (total > 0) rate += materialWork * (Priority(m) / total)
                    * SpecialistProductivity.ExtractionRate(w, c, m, WorkforceRoles.Gatherer);
                if (localSources.Any(s => s.Material == m))
                {
                    if (plan.Extraction == null && Priority(m) > 0) balance.Made = rate * intervals;
                    balance.Hints.Add(role);
                    balance.Hints.Add("subject-to-depletion");
                }
                else balance.Hints.Add("no-local-source");
                raw[m] = balance;
                rows.Add(balance);
            }
            if (plan.Extraction != null)
            {
                var spent = new Dictionary<string, double>();
                foreach (var x in plan.Extraction)
                {
                    if (x == null || !(x.WorkerYears > 0) || double.IsInfinity(x.WorkerYears) ||
                        x.Role == null || x.Role != WorkforceRoles.Gatherer && x.Role != MaterialEconomy.Specialist(x.Material) ||
                        !localSources.Contains((x.Source, x.Tile, x.Material)))
                        throw new ArgumentException("Invalid local extraction request.");
                    double workers = x.Role == WorkforceRoles.Gatherer ? materialWork : Count(x.Role);
                    spent.TryGetValue(x.Role, out double previous);
                    spent[x.Role] = previous + x.WorkerYears;
                    if (spent[x.Role] > workers * horizon.Years + 1e-9)
                        throw new ArgumentException("Extraction exceeds assigned worker-years.");
                    double rate = SpecialistProductivity.ExtractionRate(w, c, x.Material, x.Role);
                    raw[x.Material].Made += rate * x.WorkerYears * intervals / horizon.Years;
                }
            }
            var goods = new Dictionary<CraftGood, Balance>();
            foreach (CraftGood g in Enum.GetValues(typeof(CraftGood)))
            {
                if (g == CraftGood.KilnPots) continue; // kiln and ordinary firing share the Pots account
                double opening = g == CraftGood.Housing ? NeolithicProduction.FixedHousingAt(w, c, w.Days) : NeolithicProduction.Stock(c, g);
                var row = new Balance(g.ToString(), NeolithicProduction.IsInfrastructureGood(g) ? "work-output." + g : "good." + g, opening);
                goods[g] = row;
                rows.Add(row);
            }
            goods[CraftGood.KilnPots] = goods[CraftGood.Pots];
            rows.Add(new Balance("CopperTools", "good.CopperTools", c.Inventory.CopperTools));
            var recipes = NeolithicProduction.Recipes(cfg).ToDictionary(r => r.Good);
            var labor = staff.ToDictionary(p => p.Key, p => p.Value * intervals);
            var tools = new ToolCoverageBudget(w, c, intervals);
            double kiln = KilnEconomy.Service(w, c, horizon.Years);
            double equipment = 0;
            var seen = new HashSet<CraftGood>();
            // Native production settles tool inputs before equipment outputs,
            // preserving requested priority within each of these two layers.
            foreach (var job in work.OrderByDescending(j =>
                j?.Good == CraftGood.HandTools || j?.Good == CraftGood.Tools))
            {
                if (job == null || !(job.Quantity > 0) || double.IsInfinity(job.Quantity) ||
                    !seen.Add(job.Good) || !goods.TryGetValue(job.Good, out var output))
                    throw new ArgumentException("Invalid work request.");
                output.Requested += job.Quantity;
                if (!recipes.TryGetValue(job.Good, out var recipe) ||
                    NeolithicProduction.IsInfrastructureGood(job.Good) && !c.IsVillage ||
                    recipe.SpecialistOnly && !c.People.HasTech(recipe.Track) ||
                    !NeolithicProduction.RecipeAvailable(w, c, recipe))
                {
                    output.Hints.Add("recipe-unavailable");
                    continue;
                }
                if (NeolithicProduction.IsInfrastructureGood(job.Good)) output.Hints.Add("contingent");
                if (c.People.HasTech(recipe.Track)) output.Hints.Add(recipe.Specialist);
                if (!recipe.SpecialistOnly) output.Hints.Add(WorkforceRoles.Craftsperson);
                if (recipe.Equipment) equipment += job.Quantity;
                // Housing Material accepts wood or clay. Split the estimated
                // charge in proportion to available inputs, once per job.
                var wood = raw[MaterialId.Wood];
                var clay = raw[MaterialId.Clay];
                double share = wood.Left + clay.Left > 0 ? wood.Left / (wood.Left + clay.Left) : .5;
                var inputs = new (Balance Account, double Cost)[]
                {
                    (raw[MaterialId.Stone], recipe.Stone),
                    (wood, recipe.Wood + share * recipe.ConstructionMaterial),
                    (clay, recipe.Clay + (1-share) * recipe.ConstructionMaterial),
                    (plants, recipe.PlantFood), (animals, recipe.AnimalFood),
                    (goods[CraftGood.HousingMaterial], recipe.HousingMaterial),
                    (goods[CraftGood.AnimalFabric], recipe.AnimalFabric)
                };
                double limit = job.Good == CraftGood.KilnPots ? Math.Min(kiln, job.Quantity) : job.Quantity;
                foreach (var input in inputs.Where(i => i.Cost > 0))
                {
                    input.Account.Need += job.Quantity * input.Cost;
                    if (input.Account.Left < job.Quantity * input.Cost) output.Hints.Add("needs-" + input.Account.Name);
                    limit = Math.Min(limit, input.Account.Left / input.Cost);
                }
                foreach (string role in new[] { recipe.Specialist, WorkforceRoles.Craftsperson })
                {
                    if (!(limit > 0) || !labor.TryGetValue(role, out double time) || time <= 0) continue;
                    double rate = SpecialistProductivity.CraftRate(w, c, recipe, role);
                    if (rate <= 0) continue;
                    bool material = job.Good == CraftGood.HousingMaterial;
                    double capacity = recipe.Equipment ? tools.Capacity(job.Good, rate, time) :
                        material ? tools.HousingMaterialCapacity(rate, time) : rate * time;
                    if ((recipe.Equipment || material) && capacity <= 0) output.Hints.Add("needs-tools");
                    double made = Math.Min(limit, capacity);
                    if (!(made > 0)) continue;
                    labor[role] -= recipe.Equipment ? tools.Spend(job.Good, rate, made) :
                        material ? tools.HousingMaterialTime(rate, made) : made / rate;
                    tools.Credit(job.Good, made);
                    foreach (var input in inputs) input.Account.Used += made * input.Cost;
                    if (job.Good == CraftGood.KilnPots) kiln -= made;
                    output.Made += made;
                    limit -= made;
                }
            }
            goods[CraftGood.HandTools].Used = tools.HandToolsConsumed;
            goods[CraftGood.Tools].Used = tools.ToolsConsumed;
            var toolService = new Balance("ToolService", "equipment-output",
                c.Inventory.HandTools + c.Inventory.Tools * ToolCoverageBudget.OutputsPerTool)
            {
                Made = goods[CraftGood.HandTools].Made + goods[CraftGood.Tools].Made * ToolCoverageBudget.OutputsPerTool,
                Need = equipment, Used = tools.HandToolsConsumed + tools.ToolsConsumed * ToolCoverageBudget.OutputsPerTool
            };
            toolService.Hints.Add("HandTools"); toolService.Hints.Add("Tools");
            rows.Add(toolService);
            // Full coverage is optional. Approximate usage from the proposed
            // assignments, before harvest, pasture competition or tool breakage.
            void Coverage(CraftGood good, double workers, double workerYearsPerUnit)
            {
                if (workers <= 0) return;
                var account = goods[good];
                account.Hints.Add("full-coverage");
                account.Need += workers * horizon.Years / workerYearsPerUnit;
                account.Used += Math.Min(account.Left, account.Need);
            }
            Coverage(CraftGood.FarmTools, Count(WorkforceRoles.Farmer), n.FarmToolFarmerYearsPerUnit);
            Coverage(CraftGood.FishingTools, Count(WorkforceRoles.Fisher) *
                (plan.Grounds?.Sum(g => g.Effort * g.HarvestFraction) ?? 1), n.FishingToolFisherYearsPerUnit);
            Coverage(CraftGood.HerdingTools, Math.Min(Count(WorkforceRoles.Herder),
                herd / n.StoneHerdingToolAnimalsPerHerder), n.HerdingToolCoverageYearsPerUnit);
            var mealsRow = new Balance("Food", "food", c.Food)
            {
                Need = supplies > 0 ? food.Sum(f => f.Need) : meals + plants.Need + animals.Need,
                Made = food.Sum(f => f.Made), Used = food.Sum(f => f.Used)
            };
            mealsRow.Hints.Add("resident-meals"); rows.Insert(0, mealsRow);
            var cloth = goods[CraftGood.Cloth];
            var fabric = goods[CraftGood.AnimalFabric];
            var clothing = new Balance("Clothing", "fabric", cloth.Opening + fabric.Opening)
            {
                Made = cloth.Made + fabric.Made, Need = c.Population * n.FabricConsumptionPerPersonTurn
                    * horizon.Years / n.ReferenceTurnYears + fabric.Need, Used = fabric.Used
            };
            double discharge = Math.Min(clothing.Left, Math.Max(0, clothing.Need - fabric.Need));
            double fromCloth = Math.Min(cloth.Left, discharge);
            cloth.Used += fromCloth;
            fabric.Used += discharge - fromCloth;
            clothing.Used += discharge;
            clothing.Hints.Add("Cloth"); clothing.Hints.Add("AnimalFabric"); rows.Add(clothing);
            double Shelter(double fixedUnits, double portable) => fixedUnits * n.HousingPeoplePerUnit + portable * n.LightHousingPeoplePerUnit;
            var housing = goods[CraftGood.Housing];
            var tents = goods[CraftGood.LightHousing];
            var shelter = new Balance("Shelter", "people", Shelter(housing.Opening, tents.Opening))
            {
                Made = Shelter(housing.Made, tents.Made), Need = c.Population
            };
            shelter.Hints.Add("Housing"); shelter.Hints.Add("LightHousing"); rows.Add(shelter);
            return rows.Select(r => r.Row()).ToArray();
        }
    }
}
