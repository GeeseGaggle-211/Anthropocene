using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Anthropocene.Simulation
{
    // Critic-only Privileged v2 view (PrivilegedSchemaVersion = 2, 9 families / 71 rows = 63 base + 8 overflow).
    // Aligned 1-to-1 with anthropocene_rl.r6.r6_privileged.PRIVILEGED_LAYOUT_V2.
    // Never enters ElderObservation, ElderModel9Tensor, ElderModel9TensorV14, ElderActorLaborCatalog, or any player view.
    public static class ElderModel9Privileged
    {
        public const string SemanticsV2 = "model9-r6-critic-only-privileged-view-v2";

        public sealed class Family
        {
            public readonly string Name;
            public readonly int Cap;
            public readonly bool Overflow;
            public readonly string[] Features;
            public readonly string[] Aggregations;
            public readonly bool[] IsSum;
            internal Family(string name, int cap, bool overflow, string[] features, HashSet<string> sumFeatures)
            {
                Name = name; Cap = cap; Overflow = overflow; Features = features;
                Aggregations = features.Select(f => sumFeatures.Contains(f) ? "sum" : "weighted_mean").ToArray();
                IsSum = features.Select(f => sumFeatures.Contains(f)).ToArray();
            }
            public int Rows => Cap + (Overflow ? 1 : 0);
            public int Width => Features.Length;
        }

        static readonly string[] Domains = { "hunting", "gathering", "fishing" };
        static readonly string[] Technologies = { "husbandry", "cultivation", "watercraft" };
        static readonly CraftGood[] Goods = (CraftGood[])Enum.GetValues(typeof(CraftGood));
        static readonly string[] SecondTierOrder =
        {
            "Plough", "Irrigation", "KilnFiring", "Netmaking", "Dairying", "FishWeirs", "Sailing", "FoodPreservation"
        };
        static readonly string[] ConvergenceOrder = { "WheelAndAxle", "CopperWorking" };

        public static readonly string[] CoreFeatures = ElderModel9Contract.PrivilegedFeatures.Concat(new[]
        {
            "elapsed_episode_years", "dt_next_years", "smooth_calendar_phase", "total_world_camps",
            "incoming_migration_pressure", "outgoing_fission_pressure", "hidden_rival_food_pressure_radius2",
            "total_camp_civic_sanit_capital"
        }).ToArray();

        public static readonly string[] FieldFeatures =
        {
            "row-count", "distance-hex", "operated-by-camp", "foreign-operated", "access", "capital-E", "intensity-q",
            "operating-fraction", "food-stock", "biomass-stock", "land-condition", "vegetation-tier",
            "mean-soil-moisture", "mean-max-food", "mean-food-recovery-per-day", "crop-suitability", "expansion-available",
            "maintenance-farmers", "farm-tool-demand",
            "is_irrigated", "irrigated_soil", "irrigated_water_service", "canal_construction_frac"
        };

        public static readonly string[] HerdFeatures =
        {
            "row-count", "animals", "species-index", "growth-rate-per-year", "food-per-animal-interval",
            "water-per-animal-interval", "starvation-mortality", "growth-remainder", "death-remainder", "food-nutrition",
            "water-nutrition", "nutrition", "unmet-forage", "unmet-water", "deficit-turns", "deficit-severity", "managed",
            "management-fulfilment", "breeding-intensity", "shared-zero-displacement-forage-capacity",
            "shared-absolute-forage-capacity", "shared-water-capacity", "animal-food-potential", "animal-food-produced",
            "is_dairy_species", "is_cattle", "draft_animal_fraction", "seasonal_pasture_away_frac"
        };

        public static readonly string[] UnlockFeatures = new[] { "row-count", "era-neolithic" }
            .Concat(Technologies.Select(t => "first-technology-" + t))
            .Concat(Technologies.Select(t => "acquired-" + t))
            .Concat(Domains.Select(d => "lifetime-practice-" + d))
            .Concat(Domains.Select(d => "neolithic-practice-" + d))
            .Concat(Domains.Select(d => "exposure-" + d))
            .Concat(Domains.Select(d => "progress-over-threshold-" + d))
            .Concat(Technologies.Select(t => "withheld-" + t))
            .Concat(new[] { "forced-transition", "secondary-domain-plus-one", "era-elapsed-years", "neolithic-technologies", "unlocked-specialists" })
            .Concat(SecondTierOrder.Select(t => "acquired-second-tier-" + t))
            .Concat(SecondTierOrder.Select(t => "progress-second-tier-" + t))
            .Concat(CivicPrecedents.All.Select(p => "precedent-flag-" + p))
            .Concat(CivicPrecedents.All.Select(p => "precedent-exp-" + p))
            .Concat(ConvergenceOrder.Select(c => "acquired-convergence-" + c))
            .ToArray();

        public static readonly string[] EconomyFeatures = new[] { "row-count", "residents", "linked-population", "food", "plant-food", "animal-food", "aquatic-food" }
            .Concat(Goods.Select(g => "stock-" + g))
            .Concat(new[] { "stone", "clay", "wood" })
            .Concat(Goods.Select(g => "recipe-available-" + g))
            .Concat(new[] { "farm-tool-farmer-years", "meals-per-turn", "clothing-need-units", "housing-capacity-people", "cloth-per-capita", "housing-per-capita" })
            .Concat(WorkforceRoles.All.Select(r => "workers-" + r))
            .Concat(new[] { "trade-partners", "partner-food" })
            .Concat(Goods.Select(g => "partner-stock-" + g))
            .Concat(new[]
            {
                "plant_food_savings_target", "kiln_capacity", "total_weir_capacity", "civic_capital",
                "sanitation_capital", "sanitation_water_ratio", "civic_complexity", "civic_stratification",
                "last_circumscription", "recent_trade_volume"
            }).ToArray();

        public static readonly string[] NeighborsInflowFeatures =
        {
            "distance", "same_society", "is_kin", "rival_population", "rival_qol", "rival_crowding_mortality",
            "rival_food_needs_met", "rival_immigration_policy", "rival_stratification", "rival_surplus_food_ratio",
            "shared_tile_overlap_count", "shared_pasture_claim_pct", "shared_fish_claim_pct", "migration_attractiveness_delta"
        };

        public static readonly string[] CanalsInfraFeatures =
        {
            "kind_id", "distance", "construction", "condition", "funded_years", "commissioning_years",
            "throughput", "source_water_stock", "rival_water_claim_ratio", "active_flag"
        };

        public static readonly string[] DepositsHiddenFeatures =
        {
            "material_id", "distance", "exposed_remaining", "buried_remaining", "deep_remaining",
            "society_known", "observed_band", "survey_age_years", "competing_camps_within_range", "rugged_effective_dist"
        };

        public static readonly string[] ContractsWildFeatures =
        {
            "entry_kind_id", "distance", "pasture_host_spare_allowance", "pasture_remaining_years",
            "livestock_seller_surplus_cattle", "livestock_offer_price", "wild_herd_animals",
            "wild_herd_species_id", "domestication_contact_streak", "active_flag"
        };

        private static HashSet<string> Set(params string[] items) => new HashSet<string>(items, StringComparer.Ordinal);

        public static readonly Family[] Families =
        {
            new Family("core", 1, false, CoreFeatures, Set("daughters", "total_world_camps", "total_camp_civic_sanit_capital")),
            new Family("fields", 16, true, FieldFeatures, Set("row-count", "capital-E", "food-stock", "biomass-stock", "maintenance-farmers", "farm-tool-demand")),
            new Family("herds", 8, true, HerdFeatures, Set("row-count", "animals", "growth-remainder", "death-remainder", "unmet-forage", "unmet-water", "shared-zero-displacement-forage-capacity", "shared-absolute-forage-capacity", "shared-water-capacity", "animal-food-potential", "animal-food-produced")),
            new Family("unlocks", 1, true, UnlockFeatures, Set("row-count")),
            new Family("economy", 1, true, EconomyFeatures, new HashSet<string>(
                new[] { "row-count", "residents", "linked-population", "food", "plant-food", "animal-food", "aquatic-food",
                    "stone", "clay", "wood", "farm-tool-farmer-years", "meals-per-turn", "clothing-need-units",
                    "housing-capacity-people", "trade-partners", "partner-food", "plant_food_savings_target",
                    "kiln_capacity", "total_weir_capacity", "civic_capital", "sanitation_capital", "recent_trade_volume" }
                .Concat(Goods.Select(g => "stock-" + g))
                .Concat(WorkforceRoles.All.Select(r => "workers-" + r))
                .Concat(Goods.Select(g => "partner-stock-" + g)), StringComparer.Ordinal)),
            new Family("neighbors_inflow", 8, true, NeighborsInflowFeatures, Set("rival_population", "shared_tile_overlap_count")),
            new Family("canals_infra", 8, true, CanalsInfraFeatures, Set("funded_years", "throughput", "source_water_stock")),
            new Family("deposits_hidden", 12, true, DepositsHiddenFeatures, Set("exposed_remaining", "buried_remaining", "deep_remaining", "competing_camps_within_range")),
            new Family("contracts_wild", 8, true, ContractsWildFeatures, Set("pasture_host_spare_allowance", "livestock_seller_surplus_cattle", "wild_herd_animals"))
        };

        public const int Core = 0, Fields = 1, Herds = 2, Unlocks = 3, Economy = 4,
            NeighborsInflow = 5, CanalsInfra = 6, DepositsHidden = 7, ContractsWild = 8;

        public static int BaseRows => Families.Sum(f => f.Cap);
        public static int OverflowRows => Families.Count(f => f.Overflow);
        public static int TotalRows => Families.Sum(f => f.Rows);

        public static readonly string LayoutDigest = ComputeLayoutDigest();

        internal sealed class Index
        {
            internal readonly Dictionary<int, List<Herd>> HerdsByCamp = new Dictionary<int, List<Herd>>();
            internal readonly List<Herd> WildHerds = new List<Herd>();
            internal readonly Dictionary<int, int> DaughtersBySociety = new Dictionary<int, int>();
            internal readonly Dictionary<int, int> HunterPopulation = new Dictionary<int, int>();
            internal readonly Dictionary<int, Camp> Camps = new Dictionary<int, Camp>();
            internal readonly List<Camp> LivingCamps = new List<Camp>();
            internal readonly Dictionary<(int Camp, int Tile), IrrigatedField> IrrigatedByCampTile = new Dictionary<(int, int), IrrigatedField>();
            internal readonly Dictionary<(int Camp, int Tile), CanalSegment> CanalByCampTile = new Dictionary<(int, int), CanalSegment>();
            internal readonly Dictionary<int, List<CanalSegment>> CanalsByCamp = new Dictionary<int, List<CanalSegment>>();
            internal readonly Dictionary<int, List<WeirSite>> WeirsByCamp = new Dictionary<int, List<WeirSite>>();
            internal readonly Dictionary<int, List<SubsistenceClaim>> ClaimsByCamp = new Dictionary<int, List<SubsistenceClaim>>();
            internal readonly Dictionary<(int Society, string Source), MaterialKnowledge> KnowledgeBySocietySource = new Dictionary<(int, string), MaterialKnowledge>();

            internal Index(WorldState w)
            {
                foreach (var herd in w.Herds.OrderBy(h => h.Id))
                {
                    if (herd.DomesticCamp >= 0)
                    {
                        if (!HerdsByCamp.TryGetValue(herd.DomesticCamp, out var list)) HerdsByCamp[herd.DomesticCamp] = list = new List<Herd>();
                        list.Add(herd);
                    }
                    else if (herd.Animals > 0) WildHerds.Add(herd);
                }
                foreach (var s in w.Societies) DaughtersBySociety[s.ParentSociety] = (DaughtersBySociety.TryGetValue(s.ParentSociety, out int n) ? n : 0) + 1;
                foreach (var h in w.Hunters) HunterPopulation[h.SourceCamp] = (HunterPopulation.TryGetValue(h.SourceCamp, out int n) ? n : 0) + h.Population;
                foreach (var c in w.Camps.OrderBy(c => c.Id))
                {
                    Camps[c.Id] = c;
                    if (c.Population > 0) LivingCamps.Add(c);
                }
                if (w.IrrigatedFields != null)
                    foreach (var f in w.IrrigatedFields)
                        if (f != null) IrrigatedByCampTile[(f.Operator, f.Tile)] = f;
                if (w.Canals != null)
                    foreach (var s in w.Canals)
                    {
                        if (s == null) continue;
                        CanalByCampTile[(s.Operator, s.Tile)] = s;
                        if (!CanalsByCamp.TryGetValue(s.Operator, out var cl)) CanalsByCamp[s.Operator] = cl = new List<CanalSegment>();
                        cl.Add(s);
                    }
                if (w.Weirs != null)
                    foreach (var ws in w.Weirs.Values)
                    {
                        if (ws == null) continue;
                        if (!WeirsByCamp.TryGetValue(ws.Camp, out var wl)) WeirsByCamp[ws.Camp] = wl = new List<WeirSite>();
                        wl.Add(ws);
                    }
                if (w.SubsistenceClaims != null)
                    foreach (var sc in w.SubsistenceClaims)
                    {
                        if (sc == null) continue;
                        if (!ClaimsByCamp.TryGetValue(sc.Camp, out var scl)) ClaimsByCamp[sc.Camp] = scl = new List<SubsistenceClaim>();
                        scl.Add(sc);
                    }
                if (w.MaterialKnowledge != null)
                    foreach (var mk in w.MaterialKnowledge)
                        if (mk != null && !string.IsNullOrEmpty(mk.Source))
                            KnowledgeBySocietySource[(mk.Society, mk.Source)] = mk;
            }
            internal List<Herd> Owned(int camp) => HerdsByCamp.TryGetValue(camp, out var list) ? list : new List<Herd>();
        }

        // Legacy 10-float prefix + 8 v2 continuous-time/macro critic-only features = 18 floats.
        internal static float[] CoreVector(WorldState w, Camp camp, int priorPopulation, int age, Index index,
            out SettlementSiteEvaluation site, double elapsedEpisodeYears = 0)
        {
            var cfg = w.Config;
            double meals = Math.Max(1e-9, Math.Max(1, camp.Population) * cfg.Consumption * cfg.GenerationIntervals);
            var profile = HerdConsumptionProfile.FromHerds(w, index.Owned(camp.Id));
            site = SettlementSiteEvaluation.Evaluate(w, camp, camp.Tile, camp.Population, profile);
            double potential = 0, food = 0;
            foreach (int tile in w.Map.Radius(camp.Tile, 1))
            {
                var ecology = LazyEcology.ProjectEcology(w, tile, w.Days);
                potential += Math.Max(0, ecology.PotentialFood); food += Math.Max(0, ecology.Food);
            }
            double animals = Math.Max(1, profile.Animals);
            int daughters = index.DaughtersBySociety.TryGetValue(camp.SocietyId, out int d) ? d : 0;
            double housing = NeolithicProduction.FixedHousingAt(w, camp, w.Days) * cfg.Neolithic.HousingPeoplePerUnit / Math.Max(1, camp.Population);
            double growth = priorPopulation > 0 ? camp.Population / (double)priorPopulation - 1 : 0;

            double dtNext = cfg.TurnDays / Math.Max(1e-9, cfg.DaysPerYear);
            double seasonPhase = ((w.Days / Math.Max(1e-9, cfg.BaseDays)) % 4.0) / 4.0;
            if (seasonPhase < 0) seasonPhase += 1.0;
            double incomingMig = 0, rivalFoodPressureR2 = 0;
            foreach (var other in index.LivingCamps)
            {
                if (other.Id == camp.Id) continue;
                int dist = w.Map.Distance(camp.Tile, other.Tile);
                if (dist <= 6 && other.QoL < camp.QoL)
                    incomingMig += (camp.QoL - other.QoL) * other.Population / Math.Max(1, dist);
                if (dist <= 2)
                    rivalFoodPressureR2 += other.Population * cfg.Consumption * cfg.GenerationIntervals;
            }
            double outgoingFission = camp.Population > 0 && camp.FoodNeedsMetRatio > 0 ? Math.Max(0, camp.QoL - 0.5) * Math.Log(1 + camp.Population) : 0;
            double totalCivicSanit = Math.Max(0, camp.CivicCapital) + Math.Max(0, camp.SanitationCapital);

            var vals = new double[]
            {
                // Original 10 (Privileged v1, bit-exact)
                Math.Log(1 + Math.Max(0, camp.Population)), age, site.HumanFood / meals, potential / meals, food / meals,
                site.SustainableHerdCapacity / animals, site.AbsoluteHerdCapacity / animals, growth, daughters, housing,
                // Added 8 (Privileged v2)
                elapsedEpisodeYears, dtNext, seasonPhase, index.LivingCamps.Count,
                incomingMig, outgoingFission, rivalFoodPressureR2 / meals, totalCivicSanit
            };
            return vals.Select(v => (float)(ElderRLContract.Finite(v) ? v : 0)).ToArray();
        }

        internal static ElderModel9PrivilegedView Build(WorldState w, Camp camp, int priorPopulation, int age, Index index,
            double elapsedEpisodeYears = 0)
        {
            var view = ElderModel9PrivilegedView.Empty();
            var core = CoreVector(w, camp, priorPopulation, age, index, out var site, elapsedEpisodeYears);
            Array.Copy(core, view.Rows[Core], core.Length); view.Present[Core][0] = true;
            FillRows(view, Fields, FieldRows(w, camp, index));
            FillRows(view, Herds, HerdRows(w, camp, index, site));
            FillRows(view, Unlocks, new[] { UnlockRow(w, camp) });
            FillRows(view, Economy, new[] { EconomyRow(w, camp, index) });
            FillRows(view, NeighborsInflow, NeighborRows(w, camp, index));
            FillRows(view, CanalsInfra, CanalInfraRows(w, camp, index));
            FillRows(view, DepositsHidden, HiddenDepositRows(w, camp, index));
            FillRows(view, ContractsWild, ContractWildRows(w, camp, index));
            return view;
        }

        static void FillRows(ElderModel9PrivilegedView view, int family, IEnumerable<double[]> rows)
        {
            var f = Families[family]; int r = 0;
            var overflow = new double[f.Width];
            int overflowCount = 0;
            foreach (var row in rows)
            {
                if (row.Length != f.Width) throw new InvalidOperationException("Privileged " + f.Name + " row width " + row.Length + " != " + f.Width);
                if (r < f.Cap)
                {
                    for (int c = 0; c < f.Width; c++) view.Rows[family][r * f.Width + c] = (float)(ElderRLContract.Finite(row[c]) ? row[c] : 0);
                    view.Present[family][r] = true;
                }
                else
                {
                    overflowCount++;
                    for (int c = 0; c < f.Width; c++) overflow[c] += ElderRLContract.Finite(row[c]) ? row[c] : 0;
                }
                r++;
            }
            if (!f.Overflow || overflowCount == 0) return;
            for (int c = 0; c < f.Width; c++)
            {
                double aggregated = f.IsSum[c] ? overflow[c] : overflow[c] / overflowCount;
                view.Rows[family][f.Cap * f.Width + c] = (float)(ElderRLContract.Finite(aggregated) ? aggregated : 0);
            }
            view.Present[family][f.Cap] = true;
        }

        static IEnumerable<double[]> FieldRows(WorldState w, Camp camp, Index index)
        {
            var cfg = w.Config; var n = cfg.Neolithic;
            double years = cfg.TurnDays / cfg.DaysPerYear;
            double efficiency = CultivationEconomy.FarmToolFieldWorkEfficiency(n);
            double required = CultivationEconomy.Enabled(camp) ? CultivationEconomy.MaintenanceFarmersForPlanning(w, camp, years) : 0;
            int farmers = camp.Workforce.Assignments.Where(a => a.Role == WorkforceRoles.Farmer).Sum(a => a.Population);
            double operation = required > 1e-9 ? Numbers.Clamp(farmers / required, 0, 1) : 0;
            double ceiling = 1 / (cfg.ReferenceIntensity * cfg.ReferenceIntensity);
            var tiles = w.Map.Radius(camp.Tile, 2)
                .Where(t => w.Map.Distance(camp.Tile, t) <= 1 ? CultivationEconomy.Cultivable(w.Tiles[t]) : w.Tiles[t].CultivationOperator == camp.Id && w.Tiles[t].TraversableLand)
                .OrderBy(t => w.Map.Distance(camp.Tile, t)).ThenBy(t => t);
            foreach (int id in tiles)
            {
                var t = w.Tiles[id];
                var ecology = LazyEcology.ProjectEcology(w, id, w.Days);
                double capital = Math.Max(0, ecology.CultivationCapital);
                bool operated = t.CultivationOperator == camp.Id, foreign = t.CultivationOperator >= 0 && !operated;
                int distance = w.Map.Distance(camp.Tile, id);
                bool access = !foreign && distance <= 1;
                double moisture = t.Seasons.Average(s => (double)s.Moisture);
                double maintenance = operated || access
                    ? n.MaintenanceWorkersPerTileE(cfg.MaintenanceCoefficient) * CultivationEconomy.MaintenanceMultiplier(cfg, t, ecology.CurrentVegetation)
                        * CultivationEconomy.EffortForCapital(w, camp, capital) : 0;
                index.IrrigatedByCampTile.TryGetValue((camp.Id, id), out var irr);
                index.CanalByCampTile.TryGetValue((camp.Id, id), out var canal);
                yield return new double[]
                {
                    1, distance, operated ? 1 : 0, foreign ? 1 : 0, access ? 1 : 0, capital, CultivationEconomy.Intensity(cfg, capital),
                    operated ? operation : 0, Math.Max(0, ecology.Food), Math.Max(0, ecology.PotentialFood), ecology.LandCondition, (int)ecology.CurrentVegetation,
                    moisture, t.Seasons.Average(s => (double)s.MaxFood), t.Seasons.Average(s => (double)s.FoodRecoveryPerDay),
                    EcologyMath.CropSuitability(cfg, moisture), access && capital < ceiling - 1e-12 ? 1 : 0,
                    maintenance, maintenance / Math.Max(1e-12, efficiency) * years / Math.Max(1e-12, n.FarmToolFarmerYearsPerUnit),
                    irr != null ? 1 : 0, irr?.Soil ?? 0, irr?.WaterService ?? 0, canal?.Construction ?? 0
                };
            }
        }

        static IEnumerable<double[]> HerdRows(WorldState w, Camp camp, Index index, SettlementSiteEvaluation site)
        {
            var cfg = w.Config;
            double awayFrac = camp.PastureRuntime?.AwayFraction ?? 0;
            foreach (var herd in index.Owned(camp.Id))
            {
                var species = cfg.GetSpecies(herd.Species);
                bool isCattle = string.Equals(herd.Species, "cattle", StringComparison.OrdinalIgnoreCase);
                bool isDairy = isCattle || string.Equals(herd.Species, "goat", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(herd.Species, "camel", StringComparison.OrdinalIgnoreCase);
                double draftFrac = 0;
                if (camp.DraftRuntime != null && camp.DraftRuntime.HerdAnimals.TryGetValue(herd.Id, out double da) && herd.Animals > 0)
                    draftFrac = Numbers.Clamp(da / herd.Animals, 0, 1);
                yield return new double[]
                {
                    1, herd.Animals, cfg.Species.IndexOf(species), species.GrowthRate, species.FoodConsumption, species.FreshwaterConsumption,
                    cfg.Mortality, herd.GrowthRemainder, herd.DeathRemainder, herd.LastFoodNutrition, herd.LastWaterNutrition, herd.LastNutrition,
                    Math.Max(0, herd.UnmetFood), Math.Max(0, herd.UnmetFreshwater), herd.DeficitTurns, herd.DeficitSeverity, 1,
                    herd.ManagementFulfillment, camp.ManagedBreedingIntensity,
                    site.Herd.ZeroDisplacementForageCapacity, site.Herd.AbsoluteForageCapacity, site.Herd.WaterCapacity,
                    herd.AnimalFoodPotential, herd.AnimalFoodProduced,
                    isDairy ? 1 : 0, isCattle ? 1 : 0, draftFrac, awayFrac
                };
            }
        }

        static double[] UnlockRow(WorldState w, Camp camp)
        {
            var cfg = w.Config; var s = camp.People; var row = new List<double>(54) { 1 };
            bool neolithic = s.Progression.Era == Era.Neolithic;
            row.Add(neolithic ? 1 : 0);
            for (int i = 0; i < 3; i++) row.Add(s.Technology == (Technology)(i + 1) ? 1 : 0);
            for (int i = 0; i < 3; i++) row.Add(s.Technologies[i + 1] || neolithic && s.Technology == (Technology)(i + 1) ? 1 : 0);
            for (int i = 0; i < 3; i++) row.Add(s.Experience[i]);
            for (int i = 0; i < 3; i++) row.Add(s.NeolithicPractice((Domain)i));
            for (int i = 0; i < 3; i++) row.Add(s.KnowledgeExposure((Domain)i));
            double threshold = neolithic ? cfg.SecondaryTechnologyThreshold : cfg.ExperienceThreshold;
            for (int i = 0; i < 3; i++) row.Add(TechnologyDiscovery.EffectiveProgress(s, (Domain)i, cfg) / Math.Max(1e-12, threshold));
            for (int i = 0; i < 3; i++) row.Add(cfg.TrainingWithheld((Technology)(i + 1)) ? 1 : 0);
            row.Add(s.ForcedTransition ? 1 : 0); row.Add(s.SecondaryDomain + 1);
            row.Add(Math.Max(0, w.Days - s.Progression.EraStartDays) / cfg.DaysPerYear);
            row.Add(s.NeolithicTechnologies?.Count ?? 0); row.Add(s.UnlockedSpecialists?.Count ?? 0);
            // 8 active second-tier techs (flags + normalized progress)
            double craftThresh = Math.Max(1e-9, cfg.Neolithic.CraftMasteryThreshold);
            foreach (string t in SecondTierOrder) row.Add(s.HasTech(t) ? 1 : 0);
            foreach (string t in SecondTierOrder)
            {
                double exp = 0;
                if (s.CraftExperience != null) s.CraftExperience.TryGetValue(t, out exp);
                row.Add(s.HasTech(t) ? 1 : Numbers.Clamp(exp / craftThresh, 0, 1));
            }
            // 4 civic precedents (flags + experience ratios)
            double civicThresh = Math.Max(1e-9, cfg.Civic?.Tier1PracticeThreshold ?? 100);
            foreach (string p in CivicPrecedents.All) row.Add(s.HasCivicPrecedent(p) ? 1 : 0);
            foreach (string p in CivicPrecedents.All)
            {
                double exp = 0;
                if (s.CivicExperience != null) s.CivicExperience.TryGetValue(p, out exp);
                row.Add(s.HasCivicPrecedent(p) ? 1 : Numbers.Clamp(exp / civicThresh, 0, 1));
            }
            // 2 convergence techs
            foreach (string c in ConvergenceOrder) row.Add(s.HasTech(c) ? 1 : 0);
            return row.ToArray();
        }

        static double[] EconomyRow(WorldState w, Camp camp, Index index)
        {
            var cfg = w.Config; var n = cfg.Neolithic; double years = cfg.TurnDays / cfg.DaysPerYear;
            int hunters = index.HunterPopulation.TryGetValue(camp.Id, out int away) ? away : 0;
            var row = new List<double>(102) { 1, camp.Population, camp.Population + hunters, camp.Food, camp.PlantFood, camp.AnimalFood, camp.AquaticFood };
            foreach (var g in Goods) row.Add(GoodStock(w, camp, g));
            row.Add(camp.Inventory.Stone); row.Add(camp.Inventory.Clay); row.Add(camp.Inventory.Wood);
            var recipes = NeolithicProduction.Recipes(w, camp);
            foreach (var g in Goods) row.Add(recipes.Any(r => r.Good == g && NeolithicProduction.RecipeAvailable(w, camp, r)) ? 1 : 0);
            row.Add(Math.Max(0, camp.Inventory.FarmTools) * n.FarmToolFarmerYearsPerUnit);
            row.Add(Math.Max(1, camp.Population) * cfg.Consumption * cfg.GenerationIntervals);
            row.Add(NeolithicProduction.ClothingNeedUnits(n, camp.Population, years, camp.Inventory.Cloth, camp.Inventory.AnimalFabric));
            row.Add(NeolithicProduction.HousingCapacity(w, camp, w.Days).Total);
            row.Add(camp.ClothPerCapita); row.Add(camp.HousingPerCapita);
            foreach (string role in WorkforceRoles.All) row.Add(camp.Workforce.Assignments.Where(a => a.Role == role).Sum(a => a.Population));
            var partners = TradePartners(w, camp, index);
            row.Add(partners.Count); row.Add(partners.Sum(p => p.Food));
            foreach (var g in Goods) row.Add(partners.Sum(p => GoodStock(w, p, g)));
            // Added 10 (Privileged v2)
            row.Add(Math.Max(0, camp.LivestockSavingsTarget));
            row.Add(KilnEconomy.Enabled(w, camp) ? KilnEconomy.Capacity(w, camp, w.Days) : 0);
            double totalWeir = index.WeirsByCamp.TryGetValue(camp.Id, out var weirs) ? weirs.Sum(ws => WeirEconomy.Capacity(w, camp, ws.Tile, w.Days)) : 0;
            row.Add(totalWeir);
            row.Add(Math.Max(0, camp.CivicCapital));
            row.Add(Math.Max(0, camp.SanitationCapital));
            row.Add(camp.SanitationWaterRatio);
            row.Add(camp.CivicComplexity);
            row.Add(camp.CivicStratification);
            row.Add(camp.LastCircumscription);
            row.Add(camp.RecentTradeVolume);
            return row.ToArray();
        }

        static IEnumerable<double[]> NeighborRows(WorldState w, Camp camp, Index index)
        {
            var ownFootprint = new HashSet<int>(w.Map.Radius(camp.Tile, Math.Max(1, w.Config.GatherRadius)));
            var others = index.LivingCamps.Where(o => o.Id != camp.Id)
                .Select(o => (Camp: o, Dist: w.Map.Distance(camp.Tile, o.Tile)))
                .OrderBy(x => x.Dist).ThenBy(x => x.Camp.Id);
            foreach (var item in others)
            {
                var o = item.Camp;
                bool sameSoc = o.SocietyId == camp.SocietyId;
                bool isKin = sameSoc || o.People.ParentSociety == camp.SocietyId || camp.People.ParentSociety == o.SocietyId;
                int overlap = w.Map.Radius(o.Tile, Math.Max(1, w.Config.GatherRadius)).Count(ownFootprint.Contains);
                double rivalMeals = Math.Max(1e-9, Math.Max(1, o.Population) * w.Config.Consumption * w.Config.GenerationIntervals);
                double surplusRatio = Math.Max(0, o.Food - rivalMeals) / rivalMeals;
                double pasturePct = 0, fishPct = 0;
                if (index.ClaimsByCamp.TryGetValue(o.Id, out var claims))
                {
                    var pClaim = claims.FirstOrDefault(c => c.Resource == SubsistenceResource.Pasture);
                    var fClaim = claims.FirstOrDefault(c => c.Resource == SubsistenceResource.Fish);
                    if (pClaim != null) pasturePct = pClaim.Percent / 100.0;
                    if (fClaim != null) fishPct = fClaim.Percent / 100.0;
                }
                double rivalCrowd = o.Population / Math.Max(1.0, w.Config.Neolithic.ReferencePopulation);
                yield return new double[]
                {
                    item.Dist, sameSoc ? 1 : 0, isKin ? 1 : 0, o.Population, o.QoL, rivalCrowd,
                    o.FoodNeedsMetRatio, (int)o.ImmigrationPolicy, o.CivicStratification, surplusRatio,
                    overlap, pasturePct, fishPct, camp.QoL - o.QoL
                };
            }
        }

        static IEnumerable<double[]> CanalInfraRows(WorldState w, Camp camp, Index index)
        {
            if (index.CanalsByCamp.TryGetValue(camp.Id, out var canals))
            {
                foreach (var c in canals.OrderBy(s => w.Map.Distance(camp.Tile, s.Tile)).ThenBy(s => s.Id))
                {
                    double srcWater = c.Source >= 0 && c.Source < w.Tiles.Length ? LazyEcology.ProjectEcology(w, c.Source, w.Days).Freshwater : 0;
                    yield return new double[]
                    {
                        0, w.Map.Distance(camp.Tile, c.Tile), c.Construction, c.Condition, c.FundedYears,
                        c.CommissioningYears, c.Throughput, Math.Max(0, srcWater), 0, c.Construction >= 1 - 1e-9 ? 1 : 0
                    };
                }
            }
            if (index.WeirsByCamp.TryGetValue(camp.Id, out var weirs))
            {
                foreach (var ws in weirs.OrderBy(s => w.Map.Distance(camp.Tile, s.Tile)).ThenBy(s => s.Tile))
                {
                    double cap = WeirEconomy.Capacity(w, camp, ws.Tile, w.Days);
                    yield return new double[]
                    {
                        1, w.Map.Distance(camp.Tile, ws.Tile), 1, cap > 0 ? 1 : 0, 0, 0, cap, 0, 0, cap > 1e-9 ? 1 : 0
                    };
                }
            }
            if (KilnEconomy.Enabled(w, camp) && w.Kilns != null && w.Kilns.TryGetValue(camp.Tile, out var kiln) && kiln.Camp == camp.Id)
            {
                double cap = KilnEconomy.Capacity(w, camp, w.Days);
                yield return new double[] { 2, 0, 1, cap > 0 ? 1 : 0, 0, 0, cap, 0, 0, cap > 1e-9 ? 1 : 0 };
            }
        }

        static IEnumerable<double[]> HiddenDepositRows(WorldState w, Camp camp, Index index)
        {
            if (w.MaterialSources == null || w.MaterialSources.Count == 0) yield break;
            int maxDist = Math.Max(6, ExpeditionEconomy.Enabled(w) ? w.Config.Expeditions.HardMaxRange : 6);
            var candidates = new List<(MaterialSourceState State, int Tile, int Dist)>();
            foreach (var src in w.MaterialSources)
            {
                if (src == null || string.IsNullOrEmpty(src.Id)) continue;
                int tile = ParseSourceTile(src.Id);
                if (tile < 0 || tile >= w.Tiles.Length) continue;
                int dist = w.Map.Distance(camp.Tile, tile);
                if (dist > maxDist) continue;
                candidates.Add((src, tile, dist));
            }
            foreach (var item in candidates.OrderBy(x => x.Dist).ThenBy(x => x.State.Id, StringComparer.Ordinal))
            {
                int tile = item.Tile;
                double exposed = Math.Max(0, item.State.Remaining);
                double buried = 0, deep = 0;
                if (w.Resources != null)
                {
                    if (item.State.Material == MaterialId.Stone)
                    {
                        if (w.Resources.Stone != null && tile < w.Resources.Stone.Length) exposed = Math.Max(exposed, w.Resources.Stone[tile]);
                        if (w.Resources.DeepStone != null && tile < w.Resources.DeepStone.Length) deep = w.Resources.DeepStone[tile];
                    }
                    else if (item.State.Material == MaterialId.Clay)
                    {
                        if (w.Resources.Clay != null && tile < w.Resources.Clay.Length) exposed = Math.Max(exposed, w.Resources.Clay[tile]);
                        if (w.Resources.DeepClay != null && tile < w.Resources.DeepClay.Length) deep = w.Resources.DeepClay[tile];
                    }
                    else
                    {
                        if (w.Resources.Wood != null && tile < w.Resources.Wood.Length) exposed = Math.Max(exposed, w.Resources.Wood[tile]);
                    }
                }
                bool known = index.KnowledgeBySocietySource.TryGetValue((camp.SocietyId, item.State.Id), out var mk);
                double obsBand = known ? 1 : 0;
                double surveyAge = known ? Math.Max(0, w.Days - item.State.LastDays) / Math.Max(1e-9, w.Config.DaysPerYear) : 0;
                int competing = index.LivingCamps.Count(o => o.Id != camp.Id && w.Map.Distance(o.Tile, tile) <= maxDist);
                yield return new double[]
                {
                    (int)item.State.Material, item.Dist, exposed, buried, deep, known ? 1 : 0,
                    obsBand, surveyAge, competing, item.Dist
                };
            }
        }

        static int ParseSourceTile(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            int idx = id.LastIndexOf(':');
            if (idx >= 0 && int.TryParse(id.Substring(idx + 1), out int t)) return t;
            int idx2 = id.LastIndexOf('-');
            if (idx2 >= 0 && int.TryParse(id.Substring(idx2 + 1), out int t2)) return t2;
            return -1;
        }

        static IEnumerable<double[]> ContractWildRows(WorldState w, Camp camp, Index index)
        {
            if (w.PastureAgreements != null)
            {
                foreach (var ag in w.PastureAgreements.Where(a => a != null && (a.Host == camp.Id || a.Visitor == camp.Id))
                    .OrderBy(a => a.Id))
                {
                    double remYears = Math.Max(0, ag.EndDays - w.Days) / Math.Max(1e-9, w.Config.DaysPerYear);
                    double spare = Math.Max(0, ag.ForageAllowance - ag.UsedForage);
                    yield return new double[]
                    {
                        0, w.Map.Distance(camp.Tile, ag.Tile), spare, remYears, 0, ag.FoodPerForage,
                        0, 0, 0, remYears > 0 ? 1 : 0
                    };
                }
            }
            if (LivestockEconomy.Enabled(w))
            {
                foreach (var other in index.LivingCamps.Where(o => o.Id != camp.Id && o.SocietyId != camp.SocietyId))
                {
                    int dist = w.Map.Distance(camp.Tile, other.Tile);
                    if (dist > w.Config.TradeRange + 4) continue;
                    int cattle = index.Owned(other.Id).Where(h => string.Equals(h.Species, "cattle", StringComparison.OrdinalIgnoreCase)).Sum(h => h.Animals);
                    if (cattle <= 0) continue;
                    var lp = LivestockEconomy.Policy(other);
                    yield return new double[]
                    {
                        1, dist, 0, 0, cattle, lp.MinimumFoodPerAnimal, 0, 3, 0, lp.Sell ? 1 : 0
                    };
                }
            }
            foreach (var wild in index.WildHerds.Select(h => (Herd: h, Dist: w.Map.Distance(camp.Tile, h.Tile)))
                .Where(x => x.Dist <= 6).OrderBy(x => x.Dist).ThenBy(x => x.Herd.Id))
            {
                int spIdx = Array.IndexOf(ElderActorLaborContract.LivestockSpeciesIds, wild.Herd.Species);
                yield return new double[]
                {
                    2, wild.Dist, 0, 0, 0, 0, wild.Herd.Animals, spIdx >= 0 ? spIdx : 0, 0, 1
                };
            }
        }

        static double GoodStock(WorldState w, Camp c, CraftGood g)
            => g == CraftGood.Housing ? NeolithicProduction.FixedHousingAt(w, c, w.Days) : NeolithicProduction.Stock(c, g);

        static List<Camp> TradePartners(WorldState w, Camp camp, Index index)
        {
            var cfg = w.Config;
            if (!Trade.Eligible(w, camp)) return new List<Camp>();
            return camp.People.Memory.Contacts
                .Where(k => !k.Moved && k.Tile >= 0 && index.Camps.TryGetValue(k.Camp, out var other) && Trade.Eligible(w, other) && other.SocietyId != camp.SocietyId)
                .Select(k => (k.Camp, Distance: w.Map.Distance(camp.Tile, k.Tile)))
                .Where(p => p.Distance <= cfg.TradeRange)
                .OrderBy(p => p.Distance).ThenBy(p => p.Camp).Take(cfg.TradeRequisitionsPerCamp)
                .Select(p => index.Camps[p.Camp]).ToList();
        }

        public static Dictionary<string, object> Layout() => new Dictionary<string, object>
        {
            ["semantics"] = SemanticsV2,
            ["schemaVersion"] = ElderModel9Contract.PrivilegedSchemaVersion,
            ["rowSchemaVersion"] = ElderModel9ContractV14.RowSchemaVersion,
            ["baseRows"] = BaseRows,
            ["overflowRows"] = OverflowRows,
            ["totalRows"] = TotalRows,
            ["families"] = Families.Select(f => new Dictionary<string, object>
            {
                ["name"] = f.Name,
                ["cap"] = f.Cap,
                ["overflowRow"] = f.Overflow,
                ["rows"] = f.Rows,
                ["width"] = f.Width,
                ["features"] = f.Features,
                ["aggregations"] = f.Aggregations
            }).ToArray()
        };

        private static string ComputeLayoutDigest()
        {
            // Canonical sorted-key compact JSON matching Python json.dumps(state_dict, sort_keys=True, separators=(",", ":"))
            var sb = new StringBuilder();
            sb.Append("{\"baseRows\":").Append(BaseRows)
              .Append(",\"families\":[");
            for (int i = 0; i < Families.Length; i++)
            {
                if (i > 0) sb.Append(',');
                var f = Families[i];
                sb.Append("{\"aggregations\":[");
                for (int j = 0; j < f.Aggregations.Length; j++) { if (j > 0) sb.Append(','); sb.Append('"').Append(f.Aggregations[j]).Append('"'); }
                sb.Append("],\"cap\":").Append(f.Cap)
                  .Append(",\"features\":[");
                for (int j = 0; j < f.Features.Length; j++) { if (j > 0) sb.Append(','); sb.Append('"').Append(f.Features[j]).Append('"'); }
                sb.Append("],\"name\":\"").Append(f.Name)
                  .Append("\",\"overflowRow\":").Append(f.Overflow ? "true" : "false")
                  .Append(",\"rows\":").Append(f.Rows)
                  .Append(",\"width\":").Append(f.Width).Append('}');
            }
            sb.Append("],\"overflowRows\":").Append(OverflowRows)
              .Append(",\"rowSchemaVersion\":").Append(ElderModel9ContractV14.RowSchemaVersion)
              .Append(",\"schemaVersion\":").Append(ElderModel9Contract.PrivilegedSchemaVersion)
              .Append(",\"semantics\":\"").Append(SemanticsV2)
              .Append("\",\"totalRows\":").Append(TotalRows).Append('}');
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()))).Replace("-", "").ToLowerInvariant();
        }
    }

    // The emitted critic-only view: per family, Rows x Width floats (row-major) and a per-row presence mask.
    [Serializable]
    public sealed class ElderModel9PrivilegedView
    {
        public int SchemaVersion = ElderModel9Contract.PrivilegedSchemaVersion;
        public float[][] Rows;
        public bool[][] Present;
        public static ElderModel9PrivilegedView Empty() => new ElderModel9PrivilegedView
        {
            Rows = ElderModel9Privileged.Families.Select(f => new float[f.Rows * f.Width]).ToArray(),
            Present = ElderModel9Privileged.Families.Select(f => new bool[f.Rows]).ToArray()
        };
        public ElderModel9PrivilegedView Copy() => new ElderModel9PrivilegedView
        { SchemaVersion = SchemaVersion, Rows = Rows.Select(r => (float[])r.Clone()).ToArray(), Present = Present.Select(p => (bool[])p.Clone()).ToArray() };
    }
}
