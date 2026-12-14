using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Anthropocene.Simulation
{
    // Append only. These codes describe the public graph, independent of save enums.
    public enum ElderEntityKind
    {
        Society = 1, Settlement = 2, Cohort = 3, Profession = 4, Activity = 5,
        Technology = 6, Tile = 7, Source = 8, Pool = 9, Commodity = 10, Account = 11,
        Recipe = 12, Field = 13, Segment = 14, Facility = 15, Project = 16, Herd = 17,
        Ground = 18, Claim = 19, Contact = 20, Institution = 21, Party = 22, Survey = 23,
        Expedition = 24, Agreement = 25, Obligation = 26, Flow = 27, Opportunity = 28
    }
    public enum ElderRelation
    {
        Owns = 1, Resides = 2, Assigned = 3, Eligible = 4, Requires = 5,
        Consumes = 6, Yields = 7, Substitutes = 8, At = 9, Draws = 10,
        Connected = 11, Supplies = 12, Operates = 13, Claims = 14, Contests = 15,
        Knows = 16, Neighbors = 17, Kin = 18, Inherited = 19, Party = 20, Owes = 21,
        Reserves = 22, Settles = 23, Uses = 24, Unlocks = 25, Governs = 26,
        Realizes = 27, Targets = 28
    }

    // Sparse presence: an absent field has no value. A present zero is a measurement.
    [Serializable] public sealed class ElderQuantity
    {
        public string Name, Unit;
        public double Value;
    }
    [Serializable] public sealed class ElderEntity
    {
        public string Key, Concept, Provenance;
        public ElderEntityKind Kind;
        public ElderQuantity[] Fields;
    }
    [Serializable] public sealed class ElderEdge
    {
        public string From, To;
        public ElderRelation Kind;
        public ElderQuantity[] Fields;
    }
    [Serializable] public sealed class ElderCandidate
    {
        // Public request support only. No ranking, acceptance prediction or grant.
        public string Subject, Family, Target;
        public string[] Route;
        public ElderQuantity[] Fields;
    }

    // Detached reference projection. Keys are scoped routing addresses for the host,
    // never numerical features. The session owns world, revision and branch identity.
    [Serializable]
    public sealed class ElderObservation
    {
        public int Major = 1, Minor = 1, Turn;
        public double StartDays, ScheduledDays, DaysPerYear, BaseDays, PreviousStartDays, PreviousDays;
        public bool HasPrevious;
        public ElderEntity[] Entities;
        public ElderEdge[] Edges;
        public ElderCandidate[] Candidates;

        public static ElderObservation Build(WorldState world, int player, PlanningIndex index = null)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            index ??= new PlanningIndex(world);
            if (!ReferenceEquals(index.World, world)) throw new ArgumentException("Index belongs to another world.", nameof(index));
            if (index.OwnCamps(player).Length == 0) throw new ArgumentOutOfRangeException(nameof(player));
            SmoothCalendar.RequireCurrentBoundary(world);
            return new Projection(world, player, index).Read();
        }

        private static ElderQuantity Q(string name, string unit, double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) throw new InvalidOperationException("Invalid quantity " + name);
            return new ElderQuantity { Name = name, Unit = unit, Value = value };
        }
        private static ElderQuantity Flag(string name, bool value) => Q(name, "bool", value ? 1 : 0);
        private static string Id(int id) => id.ToString(CultureInfo.InvariantCulture);
        private static string Home(int id) => "settlement:" + Id(id);
        private static string TileKey(int id) => "tile:" + Id(id);
        private static string Party(int id) => "party:" + Id(id);
        private static string HerdKey(int id) => "herd:" + Id(id);

        private sealed class Projection
        {
            private readonly WorldState world;
            private readonly PlanningIndex index;
            private readonly AgentObservation view;
            private readonly HashSet<int> visible, own;
            private readonly TurnRecord last;
            private readonly Dictionary<string, ElderEntity> entities = new Dictionary<string, ElderEntity>(StringComparer.Ordinal);
            private readonly List<ElderEdge> edges = new List<ElderEdge>();
            private readonly List<ElderCandidate> candidates = new List<ElderCandidate>();
            private readonly double yearsPerInterval;

            internal Projection(WorldState world, int player, PlanningIndex index)
            {
                this.world = world;
                this.index = index;
                // This view omits the planner's recommendations, opportunity scores and forecasts.
                view = new AgentObservationBuilder().BuildForValidation(world, player, index);
                visible = index.VisibleCached(player);
                own = new HashSet<int>(index.OwnCamps(player).Select(c => c.Id));
                last = world.History.LastOrDefault();
                yearsPerInterval = world.Config.BaseDays / world.Config.DaysPerYear;
            }

            private string Add(string key, ElderEntityKind kind, string concept, string provenance, params ElderQuantity[] fields)
            {
                entities.Add(key, new ElderEntity { Key = key, Kind = kind, Concept = concept, Provenance = provenance, Fields = fields });
                return key;
            }
            private void Link(string from, ElderRelation kind, string to, params ElderQuantity[] fields)
                => edges.Add(new ElderEdge { From = from, Kind = kind, To = to, Fields = fields });
            private void Offer(string subject, string family, string target, string[] route = null, params ElderQuantity[] fields)
                => candidates.Add(new ElderCandidate { Subject = subject, Family = family, Target = target,
                    Route = route ?? Array.Empty<string>(), Fields = fields });

            internal ElderObservation Read()
            {
                var camps = index.OwnCamps(view.Player);
                var people = camps[0].People;
                Add("society", ElderEntityKind.Society, people.Progression.Era.ToString(), "owned",
                    Flag("civic", view.CivicGovernanceEnabled), Flag("sanitation", view.SanitationEnabled),
                    Flag("irrigation", IrrigationEconomy.Enabled(world)), Flag("trade", world.Config.TradeEnabled),
                    Flag("fission", world.Config.FissionEnabled), Flag("immigration", world.Config.ImmigrationEnabled),
                    Flag("expeditions", view.ExpeditionsEnabled), Flag("subsistence", SubsistenceClaims.Enabled(world)),
                    Flag("pasture", PastureEconomy.Enabled(world)), Flag("livestock", LivestockEconomy.Enabled(world)),
                    Q("minimumCamp", "people", view.MinimumCamp), Q("spacing", "hex", view.MobileCampSpacing),
                    Q("consumption", "food/person/turn", view.ConsumptionPerTurn));
                Geography(people);
                var settlements = view.Settlements.ToDictionary(x => x.Id);
                foreach (var c in camps) Settlement(c, settlements[c.Id]);
                PartiesAndHerds();
                Orders();
                History();
                if (edges.Any(e => !entities.ContainsKey(e.From) || !entities.ContainsKey(e.To)) ||
                    candidates.Any(c => !entities.ContainsKey(c.Subject) || !entities.ContainsKey(c.Target) ||
                        c.Route.Any(k => !entities.ContainsKey(k))))
                    throw new InvalidOperationException("Unresolved Elder observation reference.");
                return new ElderObservation
                {
                    Turn = world.Turn, StartDays = world.Days, ScheduledDays = world.Config.TurnDays,
                    DaysPerYear = world.Config.DaysPerYear, BaseDays = world.Config.BaseDays,
                    HasPrevious = last != null, PreviousStartDays = last?.StartDays ?? 0, PreviousDays = last?.Duration ?? 0,
                    Entities = entities.Values.OrderBy(x => x.Key, StringComparer.Ordinal).ToArray(),
                    Edges = edges.OrderBy(e => e.From, StringComparer.Ordinal).ThenBy(e => e.Kind).ThenBy(e => e.To, StringComparer.Ordinal).ToArray(),
                    Candidates = candidates.OrderBy(c => c.Subject, StringComparer.Ordinal).ThenBy(c => c.Family, StringComparer.Ordinal)
                        .ThenBy(c => c.Target, StringComparer.Ordinal).ThenBy(c => string.Join("/", c.Route), StringComparer.Ordinal).ToArray()
                };
            }

            private void Geography(Society people)
            {
                foreach (var t in view.Tiles.Values)
                    Add(TileKey(t.Id), ElderEntityKind.Tile, t.Environment.ToString(), "visible",
                        Q("food", "band.food", t.Food), Q("biomass", "band.biomass", t.PotentialFood),
                        Q("water", "band.water", t.Freshwater), Q("moisture", "band.moisture", t.Moisture),
                        Q("productivity", "band.productivity", t.Productivity), Q("condition", "band.condition", t.Condition),
                        Q("elevation", "height.native", t.Elevation), Q("level", "level", t.ElevationLevel),
                        Q("ridge", "mask.Ridge", t.RidgeMask), Q("relief", "ordinal.Relief", (int)t.Relief),
                        Q("waterBody", "ordinal.WaterKind", (int)t.WaterBody), Q("intake", "ordinal.FreshwaterSource", (int)t.FreshwaterSource),
                        Flag("river", t.River), Flag("aquatic", t.Aquatic), Flag("cultivable", t.Cultivable),
                        Q("cultivation", "ratio", t.Cultivation), Flag("irrigated", t.Irrigated));
                foreach (var t in index.Remembered(people, view.Player))
                    if (!visible.Contains(t.Id))
                        Add(TileKey(t.Id), ElderEntityKind.Tile, t.Environment.ToString(), "remembered",
                            Q("elevation", "height.native", t.Elevation), Q("level", "level", t.ElevationLevel),
                            Flag("river", t.River), Flag("aquatic", t.Aquatic));
                foreach (var t in view.Tiles.Values)
                    for (int direction = 0; direction < 6; direction++)
                    {
                        int n = world.Map.Neighbor(t.Id, direction);
                        if (!visible.Contains(n)) continue;
                        Link(TileKey(t.Id), ElderRelation.Neighbors, TileKey(n),
                            Q("direction", "ordinal.hexDirection", direction),
                            Q("hunterCost", "movement", view.Tiles[n].Aquatic ? view.WaterMovementCost : 1));
                    }
                if (view.ExpeditionsEnabled && people.SurveyMemory != null)
                    foreach (var survey in people.SurveyMemory)
                    {
                        string surveyKey = Add("survey:" + Id(survey.Tile), ElderEntityKind.Survey,
                            survey.FreshwaterSource.ToString(), "remembered", Q("surveyed", "day", survey.SurveyedDays),
                            Q("water", "band.water", survey.FreshwaterBand), Q("forage", "band.forage", survey.PastureForageBand),
                            Q("wild", "band.animals", survey.WildHerdBand), Flag("claim", survey.HasObservedClaim));
                        Link("society", ElderRelation.Knows, surveyKey);
                        Link(surveyKey, ElderRelation.At, Location(survey.Tile));
                    }
                foreach (var contact in ContactKnowledge.Contacts(people))
                {
                    string key = Add("contact:" + Id(contact.Camp), ElderEntityKind.Contact, contact.Source.ToString(), "remembered",
                        Q("seen", "turn", contact.Turn), Flag("moved", contact.Moved));
                    Link("society", ElderRelation.Knows, key);
                    if (contact.Tile >= 0)
                    {
                        string tile = TileKey(contact.Tile);
                        if (!entities.ContainsKey(tile)) Add(tile, ElderEntityKind.Tile, "location", "remembered");
                        Link(key, ElderRelation.At, tile);
                    }
                }
                foreach (var rival in view.Rivals)
                {
                    string key = Add(Home(rival.Id), ElderEntityKind.Settlement, "foreign", "visible");
                    Link(key, ElderRelation.At, TileKey(rival.Tile));
                    if (entities.ContainsKey("contact:" + Id(rival.Id))) Link("contact:" + Id(rival.Id), ElderRelation.Targets, key);
                }
                foreach (var claim in view.SubsistenceClaims)
                {
                    string key = Add("claim:" + Id(claim.Tile) + ":" + claim.Resource, ElderEntityKind.Claim, claim.Resource.ToString(),
                        own.Contains(claim.Camp) ? "owned" : "visible", Q("home", "percent", claim.Percent));
                    Link(key, ElderRelation.Claims, TileKey(claim.Tile));
                    if (own.Contains(claim.Camp) || entities.ContainsKey(Home(claim.Camp))) Link(Home(claim.Camp), ElderRelation.Owns, key);
                }
            }

            private void PartiesAndHerds()
            {
                foreach (var h in index.OwnHunters(view.Player))
                {
                    string key = Add(Party(h.Id), ElderEntityKind.Party, "hunters", "owned",
                        Q("population", "people", h.Population), Q("carried", "food", h.CarriedFood),
                        Flag("connected", view.Hunters.Single(x => x.Id == h.Id).InSupply), Flag("recall", h.EconomicTransitionRecall));
                    Link(key, ElderRelation.Resides, Home(h.SourceCamp));
                    if (visible.Contains(h.Tile)) Link(key, ElderRelation.At, TileKey(h.Tile));
                }
                foreach (var h in view.ForeignHunters)
                    Link(Add(Party(h.Id), ElderEntityKind.Party, "foreign", "visible"), ElderRelation.At, TileKey(h.Tile));
                foreach (var h in view.Herds)
                {
                    string key = Add(HerdKey(h.Id), ElderEntityKind.Herd, h.Species, h.OwnedDomestic ? "owned" : "visible",
                        h.OwnedDomestic ? new[] { Flag("domestic", true), Q("count", "animals", h.Count.Representative),
                            Q("nutrition", "ratio", h.Nutrition), Q("management", "ratio", h.ManagementFulfillment) }
                        : new[] { Flag("domestic", h.Domestic), Q("estimate", "animals.estimate", h.Count.Representative) });
                    if (h.OwnedDomestic) Link(Home(h.DomesticCamp), ElderRelation.Owns, key);
                    Link(key, ElderRelation.At, TileKey(h.Tile));
                }
            }

            private void Orders()
            {
                foreach (var mask in LegalActions.Build(view))
                {
                    string subject = own.Contains(mask.Entity) ? Home(mask.Entity) : Party(mask.Entity);
                    if (mask.MaximumDispatch > 0)
                        Offer(subject, "Dispatch", subject, null, Q("min", "people", mask.MinimumDispatch), Q("max", "people", mask.MaximumDispatch));
                    foreach (var order in mask.Actions)
                    {
                        if (order.Kind == OrderKind.Economy) continue; // current saved plan validity is not capability
                        string target = order.Kind switch
                        {
                            OrderKind.Move => TileKey(order.Destination),
                            OrderKind.Hunt => HerdKey(order.Target),
                            OrderKind.Fish => TileKey(order.Target),
                            OrderKind.Reintegrate => Home(order.Target),
                            _ => subject
                        };
                        string[] route = order.Destination >= 0 && order.Kind != OrderKind.Move ? new[] { TileKey(order.Destination) } : null;
                        if (TurnPlanner.IsPolicyOrder(order.Kind))
                            Offer(subject, order.Kind.ToString(), target, route, Q("choice", "ordinal." + order.Kind, order.Target));
                        else Offer(subject, order.Kind.ToString(), target, route);
                    }
                }
            }

            // Only this owner's already committed schedule. No provisional curve or peer bid.
            private void Terms(string home, string trade, TradeValueSchedule schedule)
            {
                string key = home + "/terms/" + Trade.Descriptor(schedule.Good).Curve;
                if (entities.ContainsKey(key))
                {
                    Link(key, ElderRelation.Targets, trade);
                    return;
                }
                string quantity = "trade." + schedule.Good;
                string price = "person.QoL.year/" + quantity;
                var fields = new List<ElderQuantity> {
                    Q("offset", quantity, schedule.Offset), Q("floor", quantity, schedule.Floor),
                    Flag("exponential", schedule.Exponential)
                };
                if (schedule.MakeCostSet) fields.Add(Q("makeCost", price, schedule.MakeCost));
                if (schedule.Exponential)
                {
                    fields.Add(Q("V", price, schedule.V));
                    fields.Add(Q("K", "ratio", schedule.K));
                    fields.Add(Q("N", quantity, schedule.N));
                }
                Add(key, ElderEntityKind.Agreement, "valuation", "owned", fields.ToArray());
                Link(key, ElderRelation.Targets, trade);
                if (!schedule.Exponential)
                    for (int i = 0; i < schedule.Ends.Length; i++)
                        Link(key, ElderRelation.Uses, Add(key + "/" + Id(i), ElderEntityKind.Agreement, "band", "owned",
                            Q("end", quantity, schedule.Ends[i]), Q("price", price, schedule.Values[i])));
            }

            private void Settlement(Camp c, SettlementObservation s)
            {
                // Fission seeds QoL from the native social forecast and some
                // rates from the parent. They are not experienced outcomes.
                bool founding = last?.Fissions?.Any(f => f.DaughterCamp == c.Id) == true;
                var state = new List<ElderQuantity>
                {
                    Q("population", "people", c.Population), Q("linked", "people", s.LinkedPopulation),
                    Q("free", "people", s.Gatherers), Q("stationary", "year", c.StationaryYears),
                    Q("fissionPolicy", "ordinal.FissionPolicy", (int)c.FissionPolicy), Q("maturity", "turn", c.FissionEligibleTurn),
                    Q("breeding", "ratio", c.ManagedBreedingIntensity), Flag("agriculture", s.Agriculture),
                    Flag("husbandry", s.Husbandry), Flag("fishing", s.FishingEnabled), Flag("steward", s.StewardEnabled),
                    Flag("newDaughter", founding), Q("deficit", "year", c.FoodDeficitYears)
                };
                if (!founding) state.AddRange(new[] {
                    Q("welfare", "ratio", c.QoL), Q("nutrition", "ratio", c.FoodNeedsMetRatio),
                    Q("water", "ratio", c.WaterNeedsMetRatio), Q("clothing", "ratio", c.ClothPerCapita),
                    Q("housing", "ratio", c.HousingPerCapita),
                    Q("fertility", "1/year", c.EffectiveFertilityRate), Q("mortality", "1/year", c.EffectiveMortalityRate),
                    Q("exposure", "1/year", c.ExposureMortalityRate), Q("crowding", "1/year", c.CrowdingMortalityRate),
                    Q("disease", "1/year", c.DiseaseMortalityRate), Q("starvation", "1/year", c.StarvationMortalityRate)
                });
                string home = Add(Home(c.Id), ElderEntityKind.Settlement, c.IsVillage ? "village" : "camp", "owned", state.ToArray());
                Link("society", ElderRelation.Owns, home);
                if (visible.Contains(c.Tile)) Link(home, ElderRelation.At, TileKey(c.Tile));
                string cohort = Add(home + "/resident", ElderEntityKind.Cohort, "resident", "owned",
                    Q("population", "people", c.Population), Q("birthProgress", "people", c.GrowthRemainder),
                    Q("deathProgress", "people", c.DeathRemainder));
                Link(cohort, ElderRelation.Resides, home);
                if (view.CivicGovernanceEnabled)
                {
                    string institution = Add(home + "/civic", ElderEntityKind.Institution, "governance", "owned",
                        Q("complexity", "ratio", c.CivicComplexity), Q("stratification", "signed.ratio", c.CivicStratification),
                        Q("coverage", "ratio", s.CivicCoverage), Q("sanitationCoverage", "ratio", s.SanitationCoverage),
                        Q("sanitationWater", "ratio", s.SanitationWaterRatio),
                        Q("admission", "ordinal.ImmigrationPolicy", (int)c.ImmigrationPolicy),
                        Q("focus", "ordinal.CivicFocus", (int)c.CivicFocus), Q("recentTrade", "person.year/year", c.RecentTradeVolume));
                    Link(institution, ElderRelation.Governs, home);
                    foreach (var precedent in s.CivicPrecedents)
                        Link(institution, ElderRelation.Knows, Add(home + "/precedent/" + precedent,
                            ElderEntityKind.Institution, precedent, "owned"));
                }

                void Stock(string good, string unit, double balance, bool fixedSite = false)
                {
                    var key = Add(home + "/account/" + good, fixedSite ? ElderEntityKind.Facility : ElderEntityKind.Account,
                        good, "owned", Q("balance", unit, balance));
                    Link(home, fixedSite ? ElderRelation.Operates : ElderRelation.Owns, key);
                    if (fixedSite && visible.Contains(c.Tile)) Link(key, ElderRelation.At, TileKey(c.Tile));
                }
                Stock("PlantFood", "food.plant", c.PlantFood);
                Stock("AnimalFood", "food.animal", c.AnimalFood);
                Stock("AquaticFood", "food.aquatic", c.AquaticFood);
                foreach (var material in MaterialEconomy.Materials)
                    Stock(material.ToString(), "material." + material, MaterialEconomy.Inventory(c, material));
                foreach (CraftGood good in Enum.GetValues(typeof(CraftGood)))
                    if (!NeolithicProduction.IsInfrastructureGood(good) && good != CraftGood.KilnPots && good != CraftGood.Housing)
                        Stock(good.ToString(), "good." + good, NeolithicProduction.Stock(c, good));
                Stock("CopperTools", "good.CopperTools", c.Inventory.CopperTools);
                Stock("Housing", "good.Housing", NeolithicProduction.FixedHousingAt(world, c, world.Days), true);
                if (world.Config.Kilns != null) Stock("Kiln", "capacity.kiln", s.KilnCapacity, true);
                if (view.CivicGovernanceEnabled) Stock("Civic", "capacity.civic", c.CivicCapital, true);
                if (view.SanitationEnabled) Stock("Sanitation", "capacity.sanitation", c.SanitationCapital, true);

                bool economy = c.Population > 0 && (s.Agriculture || s.Husbandry || s.FishingEnabled);
                if (economy)
                {
                    Offer(home, "Economy", home);
                    var published = world.Config.TradeEnabled ? Trade.Published(c) : null;
                    if (world.Config.TradeEnabled)
                        foreach (TradeGood good in Enum.GetValues(typeof(TradeGood)))
                        {
                            if (!Trade.Descriptor(good).Active(world.Config)) continue;
                            string trade = Add(home + "/trade/" + good, ElderEntityKind.Commodity, good.ToString(), "rule");
                            Offer(home, "value", trade);
                            if (published != null && published.TryGetValue(Trade.Descriptor(good).Curve, out var terms))
                                Terms(home, trade, terms);
                            if (good == TradeGood.Food)
                                foreach (string type in new[] { "PlantFood", "AnimalFood", "AquaticFood" })
                                    Link(trade, ElderRelation.Draws, home + "/account/" + type);
                            else Link(trade, ElderRelation.Draws, home + "/account/" + good);
                        }
                    if (s.LivestockEnabled && s.Husbandry)
                        foreach (string species in s.LivestockSpecies)
                            Offer(home, "livestock", Add(home + "/livestock/" + species, ElderEntityKind.Commodity, species, "rule"));
                    if (s.ExpeditionEnabled)
                    {
                        var p = s.ExpeditionPolicy;
                        string policy = Add(home + "/policy/expedition", ElderEntityKind.Institution, "expedition", "owned",
                            Q("mode", "ordinal.ExpeditionMode", (int)p.Mode), Q("crew", "percent", p.MaxCrewPercent),
                            Q("limit", "percent", s.MaxExpeditionCrewPercent), Flag("scouting", p.AllowScouting));
                        Link(policy, ElderRelation.Governs, home);
                    }
                }
                string Tech(string tech) => home + "/technology/" + tech;
                foreach (var tech in NeolithicTech.FirstTier.Concat(NeolithicTech.SecondTier).Concat(s.Technologies)
                    .Concat(new[] { "Cultivation", "AnimalHusbandry", "Watercraft" }).Distinct(StringComparer.Ordinal))
                {
                    bool mastered = tech switch
                    {
                        "Cultivation" => s.Agriculture, "AnimalHusbandry" => s.Husbandry,
                        "Watercraft" => c.Technologies[(int)Technology.Watercraft], _ => c.People.HasTech(tech)
                    };
                    double practice = 0;
                    c.People.CraftExperience?.TryGetValue(tech, out practice);
                    Link("society", ElderRelation.Knows, Add(Tech(tech), ElderEntityKind.Technology, tech, "owned",
                        Flag("mastered", mastered), Q("craftPractice", "practice", practice)));
                }
                string Role(string role) => home + "/role/" + role;
                var enabled = new HashSet<string>();
                foreach (var role in WorkforceRoles.All)
                {
                    var tech = EconomicIntents.RequiredTechnology(role);
                    bool active = economy && (tech == null || c.People.HasTech(tech))
                        && (role != WorkforceRoles.Farmer || s.Agriculture)
                        && (role != WorkforceRoles.Herder || s.Husbandry)
                        && (role != WorkforceRoles.Fisher || s.FishingEnabled)
                        && (role != WorkforceRoles.Steward || s.StewardEnabled);
                    int assigned = CultivationEconomy.Workers(c, role);
                    string key = Add(Role(role), ElderEntityKind.Profession, role, "owned",
                        Flag("enabled", active), Q("assigned", "people", assigned));
                    Link(cohort, ElderRelation.Assigned, key, Q("count", "people", assigned));
                    if (tech != null) Link(key, ElderRelation.Requires, Tech(tech));
                    if (active) { enabled.Add(role); Offer(home, "assign", key, null, Q("max", "people", c.Population)); }
                }
                void Task(string name, string role)
                {
                    if (!enabled.Contains(role)) return;
                    string task = Add(home + "/task/" + name, ElderEntityKind.Activity, name, "rule");
                    Link(Role(role), ElderRelation.Eligible, task);
                    Offer(home, "activity", task);
                }
                Task("gather", WorkforceRoles.Gatherer);
                Task("cultivate", WorkforceRoles.Farmer);
                Task("expand", WorkforceRoles.Farmer);
                Task("fish", WorkforceRoles.Fisher);
                Task("herd", WorkforceRoles.Herder);
                Task("administer", WorkforceRoles.Steward);

                foreach (var r in NeolithicProduction.Recipes(world.Config))
                {
                    bool capital = NeolithicProduction.IsInfrastructureGood(r.Good);
                    // FishingTools use the public known-route test below. Do not inspect hidden yields.
                    bool eligible = economy && (!capital || c.IsVillage) && (!r.SpecialistOnly || enabled.Contains(r.Specialist))
                        && NeolithicProduction.RecipeAvailable(world, c, r);
                    if (!eligible) continue;
                    string activity = Add(home + "/craft/" + r.Good, ElderEntityKind.Activity, r.Good.ToString(), "rule",
                        Q("baseRate", "output/worker.year", r.Rate / yearsPerInterval), Flag("equipment", r.Equipment),
                        Flag("specialistOnly", r.SpecialistOnly));
                    if (enabled.Contains(r.Specialist)) Link(Role(r.Specialist), ElderRelation.Eligible, activity);
                    if (!r.SpecialistOnly) Link(Role(WorkforceRoles.Craftsperson), ElderRelation.Eligible, activity);
                    if (r.SpecialistOnly) Link(activity, ElderRelation.Requires, Tech(r.Track));
                    if (IrrigationEconomy.InfrastructureGood(r.Good)) Link(activity, ElderRelation.Requires, Tech(NeolithicTech.Irrigation));
                    if (r.Good == CraftGood.KilnConstruction || r.Good == CraftGood.KilnPots)
                        Link(activity, ElderRelation.Requires, Tech(NeolithicTech.KilnFiring));
                    if (r.Good == CraftGood.WeirConstruction) Link(activity, ElderRelation.Requires, Tech(WeirEconomy.Technology));
                    void Input(string name, double quantity, bool alternative = false)
                    {
                        if (quantity > 0) Link(activity, ElderRelation.Consumes, home + "/account/" + name,
                            Q("coefficient", name + "/output", quantity), Q("alternativeGroup", "group", alternative ? 1 : 0));
                    }
                    Input("Stone", r.Stone); Input("Wood", r.Wood); Input("Clay", r.Clay);
                    Input("Wood", r.ConstructionMaterial, true); Input("Clay", r.ConstructionMaterial, true);
                    Input("PlantFood", r.PlantFood); Input("AnimalFood", r.AnimalFood);
                    Input("AnimalFabric", r.AnimalFabric); Input("HousingMaterial", r.HousingMaterial);
                    string output = r.Good switch
                    {
                        CraftGood.KilnPots => "Pots", CraftGood.KilnConstruction => "Kiln",
                        CraftGood.CivicConstruction or CraftGood.CivicMaintenance => "Civic",
                        CraftGood.SanitationConstruction or CraftGood.SanitationMaintenance => "Sanitation",
                        _ => r.Good.ToString()
                    };
                    string account = home + "/account/" + output;
                    if (entities.ContainsKey(account)) Link(activity,
                        r.Good == CraftGood.CivicMaintenance || r.Good == CraftGood.SanitationMaintenance
                            ? ElderRelation.Targets : ElderRelation.Yields, account);
                    if (r.Good == CraftGood.KilnPots) Link(activity, ElderRelation.Uses, home + "/account/Kiln");
                    if (r.Good != CraftGood.WeirConstruction && r.Good != CraftGood.CanalConstruction)
                        Offer(home, "craft", activity);
                }
                Sites(c, s, economy);
                Agreements(c);
            }

            private string Location(int tile)
            {
                string key = TileKey(tile);
                if (!entities.ContainsKey(key)) Add(key, ElderEntityKind.Tile, "location", "remembered");
                return key;
            }

            private void Sites(Camp c, SettlementObservation s, bool economy)
            {
                string home = Home(c.Id);
                if (economy)
                {
                    foreach (var x in MaterialEconomy.Observe(world, c, world.Days))
                    {
                        if (!visible.Contains(x.Tile)) continue;
                        string pool = "pool:" + x.Id;
                        if (!entities.ContainsKey(pool)) Add(pool, ElderEntityKind.Pool, x.Material.ToString(), "visible");
                        string source = Add(home + "/source/" + Id(x.Tile) + "/" + x.Id, ElderEntityKind.Source,
                            x.Material.ToString(), "visible", Q("distance", "hex", x.Distance));
                        Link(source, ElderRelation.Draws, pool);
                        Link(source, ElderRelation.At, TileKey(x.Tile));
                        Link(source, ElderRelation.Yields, home + "/account/" + x.Material);
                        Link(home + "/role/" + WorkforceRoles.Gatherer, ElderRelation.Eligible, source);
                        string role = home + "/role/" + MaterialEconomy.Specialist(x.Material);
                        if (entities.ContainsKey(role)) Link(role, ElderRelation.Eligible, source);
                        Offer(home, "extract", source);
                    }
                    foreach (var x in s.ExpeditionSites)
                    {
                        string site = Add(home + "/expedition/" + Id(x.Tile) + "/" + x.Source, ElderEntityKind.Expedition,
                            x.Material.ToString(), "remembered", Q("distance", "hex", x.Distance),
                            Q("surveyed", "day", x.SurveyedDays), Q("observed", "band.material", x.ObservedBand));
                        Link(site, ElderRelation.At, Location(x.Tile));
                        Offer(home, "expedition", site);
                    }
                    if (s.PastureEnabled && s.Husbandry)
                        foreach (int tile in PastureEconomy.KnownDestinations(view, s)) Offer(home, "pasture", TileKey(tile));
                }

                if (s.FishingEnabled && economy)
                {
                    var cache = new FishingAccessCache(world);
                    var seen = new HashSet<int>();
                    foreach (var route in new[] { FishingRoute.Lake, FishingRoute.Shallows })
                    foreach (var pair in cache.Distances(c, c.Tile, route, visible, cache.Remembered(c.People)))
                    {
                        int tile = pair.Key;
                        if (!seen.Add(tile)) continue;
                        var snap = c.People.FishingGroundKnowledge?.FirstOrDefault(x => x.TileId == tile);
                        if (!visible.Contains(tile) && snap == null) continue;
                        var fields = new List<ElderQuantity> { Q("distance", "hex", pair.Value) };
                        if (snap != null) fields.Add(Q("surveyed", "day", snap.ObservedDays));
                        if (visible.Contains(tile) && cache.TrySite(tile, out var fishery) && fishery.OperatorCampId == c.Id)
                            fields.Add(Q("operated", "capacity.fishery", fishery.Capital));
                        string ground = Add(home + "/ground/" + Id(tile), ElderEntityKind.Ground, route.ToString(),
                            visible.Contains(tile) ? "visible" : "remembered", fields.ToArray());
                        Link(ground, ElderRelation.At, Location(tile));
                        Offer(home, "fish", ground);
                        if (world.Weirs != null && world.Weirs.TryGetValue(tile, out var weir) && weir.Camp == c.Id)
                        {
                            string facility = Add(home + "/weir/" + Id(tile), ElderEntityKind.Facility, "Weir", "owned",
                                Q("balance", "capacity.weir", WeirEconomy.Capacity(world, c, tile, world.Days)));
                            Link(home, ElderRelation.Operates, facility);
                            Link(facility, ElderRelation.At, TileKey(tile));
                        }
                        if (entities.ContainsKey(home + "/craft/WeirConstruction") && visible.Contains(tile)
                            && ElderCapital.WeirAllowed(world, c, tile, cache))
                            Offer(home, "WeirConstruction", TileKey(tile));
                    }
                }
                if (!s.Agriculture) return;
                string Segment(int id) => "segment:" + Id(id);
                foreach (var segment in IrrigationEconomy.Owned(world, c))
                {
                    string key = Add(Segment(segment.Id), ElderEntityKind.Segment, "canal", "owned",
                        Q("construction", "segment", segment.Construction), Q("condition", "ratio", segment.Condition),
                        Q("funded", "year", segment.FundedYears), Q("commissioning", "year", segment.CommissioningYears));
                    Link(home, ElderRelation.Operates, key);
                    Link(key, ElderRelation.At, Location(segment.Tile));
                    Link(key, ElderRelation.Draws, Location(segment.Source));
                    if (segment.Parent >= 0) Link(Segment(segment.Parent), ElderRelation.Connected, key);
                }
                var area = new HashSet<int>(CultivationEconomy.Footprint(world, c).Where(visible.Contains));
                foreach (int tile in area)
                {
                    var field = IrrigationEconomy.Field(world, tile);
                    if (world.Tiles[tile].CultivationOperator != c.Id && field?.Operator != c.Id) continue;
                    var data = new List<ElderQuantity> { Q("cultivation", "ratio", view.Tiles[tile].Cultivation) };
                    if (field?.Operator == c.Id)
                    {
                        data.Add(Q("soil", "ratio", field.Soil));
                        data.Add(Q("area", "field", field.Area));
                        data.Add(Q("service", "ratio", field.WaterService));
                    }
                    string key = Add(home + "/field/" + Id(tile), ElderEntityKind.Field, "cultivation", "owned", data.ToArray());
                    Link(home, ElderRelation.Operates, key);
                    Link(key, ElderRelation.At, TileKey(tile));
                    if (field?.Operator == c.Id) Link(Segment(field.Endpoint), ElderRelation.Supplies, key);
                }
                if (!entities.ContainsKey(home + "/craft/CanalConstruction")) return;
                var sites = new ElderCapital.CanalSites(world, c, visible);
                // Exhaustive simple paths inside the seven-hex footprint. No food-shortage gate or ranking.
                foreach (int source in area.SelectMany(t => world.Map.Neighbors(t)).Where(visible.Contains).Distinct())
                {
                    void Visit(int prior, int[] path)
                    {
                        foreach (int next in world.Map.Neighbors(prior).Where(area.Contains))
                        {
                            var hops = path.Append(next).ToArray();
                            if (!IrrigationEconomy.RouteValid(world, source, hops)) continue;
                            var project = sites.Project(source, next, hops);
                            if (project != null)
                                Offer(home, "CanalConstruction", TileKey(next), hops.Prepend(source).Select(TileKey).ToArray(),
                                    Q("remaining", "segment", project.Remaining));
                            if (hops.Length < area.Count) Visit(next, hops);
                        }
                    }
                    Visit(source, Array.Empty<int>());
                }
            }

            private void Agreements(Camp c)
            {
                string home = Home(c.Id);
                void Policy(string name, params ElderQuantity[] fields)
                    => Link(Add(home + "/policy/" + name, ElderEntityKind.Institution, name, "owned", fields), ElderRelation.Governs, home);
                if (SubsistenceClaims.Enabled(world))
                {
                    var p = SubsistenceClaims.Policy(c);
                    Policy("subsistence", Q("fish", "percent", p.FishHomePercent), Q("pasture", "percent", p.PastureHomePercent),
                        Flag("overuseFish", p.OveruseFish), Flag("overusePasture", p.OverusePasture));
                }
                if (LivestockEconomy.Enabled(world))
                {
                    var p = LivestockEconomy.Policy(c);
                    Policy("livestock." + p.Species, Q("target", "animals", p.TargetAnimals), Flag("buy", p.Buy),
                        Flag("sell", p.Sell), Flag("traction", p.UseTraction), Q("maximumSale", "percent", p.MaximumSalePercent),
                        Q("ask", "food/animal", p.MinimumFoodPerAnimal), Q("bid", "food/animal", p.MaximumFoodPerAnimal));
                }
                if (PastureEconomy.Enabled(world))
                {
                    var p = PastureEconomy.Policy(c);
                    Policy("pasture", Q("mode", "ordinal.PastureMode", (int)p.Mode), Q("away", "percent", p.AwayPercent),
                        Flag("paid", p.AcceptPaidAccess), Q("bid", "food/forage", p.MaximumFoodPerForage));
                    foreach (var a in index.PastureAgreements(c.Id))
                    {
                        string key = "agreement:" + Id(a.Id);
                        if (!entities.ContainsKey(key))
                        {
                            Add(key, ElderEntityKind.Agreement, "pasture", "owned", Q("start", "day", a.StartDays),
                                Q("end", "day", a.EndDays), Q("allowed", "forage", a.ForageAllowance),
                                Q("used", "forage", a.UsedForage), Q("price", "food/forage", a.FoodPerForage), Q("paid", "food", a.PaidFood));
                            Link(key, ElderRelation.At, Location(a.Tile));
                        }
                        Link(home, ElderRelation.Party, key, Flag("host", a.Host == c.Id));
                    }
                }
            }

            private void History()
            {
                if (last == null) return;
                // Index after filtering. A hidden receipt cannot renumber any of these addresses.
                int ordinal = 0;
                string Flow(int camp, string concept, params ElderQuantity[] fields)
                {
                    string key = Home(camp) + "/flow/" + Id(last.Turn) + "/" + Id(ordinal++);
                    Link(Home(camp), ElderRelation.Realizes, Add(key, ElderEntityKind.Flow, concept, "receipt", fields));
                    return key;
                }
                foreach (var x in last.Demographics.Where(x => own.Contains(x.Camp)))
                    Flow(x.Camp, "demography", Q("required", "food", x.FoodRequired), Q("consumed", "food", x.FoodConsumed),
                        Q("produced", "food", x.FoodProduced), Q("received", "food", x.FoodReceived),
                        Q("exposure", "person.year", x.PersonYears), Q("births", "people", x.GrossBirths), Q("deaths", "people", x.GrossDeaths));
                foreach (var x in last.Production ?? new List<ProductionReceipt>())
                    if (own.Contains(x.Camp)) Flow(x.Camp, "production." + x.Good, Q("output", "output." + x.Good, x.Output),
                        Q("labor", "worker.year", x.WorkerIntervals * yearsPerInterval), Q("stone", "material.Stone", x.Stone),
                        Q("wood", "material.Wood", x.Wood), Q("clay", "material.Clay", x.Clay), Q("plant", "food.plant", x.PlantFood),
                        Q("animal", "food.animal", x.AnimalFood), Q("material", "good.HousingMaterial", x.HousingMaterial));
                foreach (var x in last.MaterialTransfers ?? new List<MaterialReceipt>())
                    if (own.Contains(x.Camp)) Flow(x.Camp, "extraction." + x.Material, Q("amount", "material." + x.Material, x.Amount),
                        Q("labor", "worker.year", x.WorkerIntervals * yearsPerInterval));
                foreach (var x in last.Trades ?? new List<TradeRecord>())
                    foreach (int party in new[] { x.Requester, x.Responder }.Where(own.Contains))
                    {
                        string receipt = Flow(party, "trade", Flag("requester", party == x.Requester), Q("want", "trade." + x.Want, x.WantQuantity),
                            Q("give", "trade." + x.Give, x.GiveQuantity));
                        string contact = "contact:" + Id(party == x.Requester ? x.Responder : x.Requester);
                        if (entities.ContainsKey(contact)) Link(receipt, ElderRelation.Party, contact);
                        foreach (var good in new[] { x.Want, x.Give })
                        {
                            string item = Home(party) + "/trade/" + good;
                            if (entities.ContainsKey(item)) Link(receipt, ElderRelation.Settles, item);
                        }
                    }
                foreach (var x in last.IrrigationWater ?? new List<IrrigationWaterReceipt>())
                    if (own.Contains(x.Operator)) Flow(x.Operator, "irrigation", Q("withdrawal", "water", x.Withdrawal),
                        Q("delivery", "water", x.Delivery), Q("loss", "water", x.Loss),
                        Q("soilBefore", "ratio", x.SoilBefore), Q("soilAfter", "ratio", x.SoilAfter));
                foreach (var x in last.ExpeditionReports ?? new List<ExpeditionReport>())
                    if (own.Contains(x.Camp)) Flow(x.Camp, "expedition." + x.Material, Q("crew", "people", x.Crew),
                        Q("requested", "material." + x.Material, x.RequestedGross), Q("delivered", "material." + x.Material, x.Delivered),
                        Q("provisions", "food", x.ProvisionFood), Q("refund", "food", x.RefundedFood));
                foreach (var x in last.Traction ?? new List<TractionReceipt>())
                    if (own.Contains(x.Camp)) Flow(x.Camp, "traction", Q("work", "animal.year", x.AnimalYears),
                        Q("water", "water", x.Water), Q("feed", "forage", x.Feed), Q("care", "worker.year", x.CareWorkerYears));
                foreach (var x in last.Livestock ?? new List<LivestockReceipt>())
                    foreach (int party in new[] { x.Seller, x.Buyer }.Where(own.Contains))
                        Flow(party, "livestock." + x.Species, Flag("buyer", party == x.Buyer), Q("ordered", "animals", x.Ordered),
                            Q("delivered", "animals", x.Delivered), Q("payment", "food", x.Payment), Q("refund", "food", x.Refund));
                foreach (var x in last.ManagedHerds ?? new List<ManagedHerdReport>())
                    if (own.Contains(x.Camp)) Flow(x.Camp, "herding." + x.Species, Q("newborn", "animals", x.NewbornAnimals),
                        Q("slaughter", "animals", x.Slaughtered), Q("carcass", "food.animal", x.SlaughterFood),
                        Q("milk", "food.animal", x.DairyFood), Q("milking", "worker.year", x.MilkingWorkerYears));
                foreach (var x in last.Pastures ?? new List<PastureReport>())
                    if (own.Contains(x.Camp)) Flow(x.Camp, "pasture", Q("travel", "worker.year", x.TravelWorkerYears),
                        Q("away", "worker.year", x.AwayHerderYears), Q("payment", "food", x.Payment),
                        Q("refund", "food", x.RefundedFood), Q("forage", "forage", x.Forage));
                foreach (var x in last.Migrations ?? new List<MigrationReport>())
                    foreach (int party in new[] { x.SourceCamp, x.DestinationCamp }.Where(own.Contains))
                        Flow(party, "migration", Flag("incoming", party == x.DestinationCamp), Q("count", "people", x.Migrants),
                            Q("plant", "food.plant", x.Plant), Q("animal", "food.animal", x.Animal), Q("aquatic", "food.aquatic", x.Aquatic));
                foreach (var x in last.Fissions ?? new List<FissionReport>())
                    foreach (int party in new[] { x.ParentCamp, x.DaughterCamp }.Where(own.Contains))
                        Flow(party, "fission", Flag("daughter", party == x.DaughterCamp), Q("count", "people", x.Daughter),
                            Q("moved", "animals", x.AnimalsMoved));
                foreach (var x in SubsistenceClaims.ObserveReceipts(world, view.Player, index))
                    if (own.Contains(x.Visitor)) Flow(x.Visitor, "subsistence." + x.Resource,
                        Q("requested", "resource." + x.Resource, x.Requested), Q("authorized", "resource." + x.Resource, x.Authorized),
                        Q("realized", "resource." + x.Resource, x.Realized));
            }
        }
    }
}
