using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    public static class ElderModel9ContractV14
    {
        public const int NativeContractVersion = 14;
        public const int ActionSchemaVersion = 13;
        public const int ObservationSchemaVersion = 14;
        public const int EnvironmentSchemaVersion = 14;
        public const int ReplaySchemaVersion = 14;
        public const int AgentObservationSchemaVersion = 33;
        public const int PrivilegedSchemaVersion = 2;
        public const int RowSchemaVersion = 2;
        public const int ResumeContinuationVersion = 4;
        public const int CoreWidth = 138;
        public const int ActorGlobalTokenCap = 189;
        public const int CriticGlobalTokenCap = 260;

        public static readonly string[] CoreFeatureNames =
        {
            // Block 1: Time & season (9) — NO raw World.Days!
            "dt_prev_years", "dt_next_years", "sin_season", "cos_season", "sin_2season", "cos_2season",
            "smooth_calendar_active", "has_prev_interval", "elapsed_age_flag",
            // Block 2: Population, welfare & demography (28)
            "population", "connected_consumers", "gatherers", "is_village", "recently_moved",
            "qol", "food_needs_met", "water_needs_met", "clothing_coverage", "housing_coverage",
            "food_reserve_years", "plant_food_share", "animal_food_share", "aquatic_food_share",
            "food_deficit_years", "deficit_age_years", "movement_age_years", "fission_age_years",
            "birth_rate", "mortality_rate", "exposure_rate", "crowding_rate", "disease_rate",
            "starvation_rate", "birth_funding_fraction", "surplus_funded_births",
            "pottery_coverage", "scout_dispatch_population",
            // Block 3: Civic governance & infrastructure (28)
            "civic_enabled", "sanitation_enabled", "steward_enabled", "civic_complexity", "civic_stratification",
            "last_env_complexity", "last_env_stratification", "civic_capital", "civic_coverage",
            "sanitation_capital", "sanitation_coverage", "sanitation_water_ratio",
            "coop_activity", "coop_diversity", "coop_signal",
            "immigration_policy_neutral", "immigration_policy_open", "immigration_policy_restricted",
            "civic_focus_auto", "civic_focus_communal", "civic_focus_centralized",
            "fission_policy_neutral", "fission_policy_discourage", "fission_policy_encourage",
            "precedent_ceremonial_integration", "precedent_civic_organization",
            "precedent_tokens_and_accounting", "precedent_planned_quarters_and_drainage",
            // Block 4: Economy policies & specialized systems (33)
            "kiln_capacity", "dairy_food_ratio", "milking_worker_share",
            "subsistence_enabled", "fish_home_pct", "pasture_home_pct", "overuse_fish", "overuse_pasture",
            "pasture_enabled", "pasture_mode_home", "pasture_mode_automatic", "pasture_mode_destination",
            "pasture_away_pct", "pasture_accept_paid", "pasture_max_price",
            "livestock_enabled", "livestock_buy", "livestock_sell", "livestock_use_traction",
            "livestock_target_animals", "livestock_max_sale_pct", "livestock_min_price", "livestock_max_price",
            "livestock_savings_target",
            "expeditions_enabled", "expedition_mode_off", "expedition_mode_automatic", "expedition_mode_target",
            "expedition_max_crew_pct", "expedition_allow_scouting", "effective_expedition_range",
            "max_expedition_crew_cap", "food_preservation_pot_mult",
            // Block 5: Land, herds & fission summary (28)
            "field_count", "field_capital", "field_intensity", "field_operating_fraction",
            "field_food_stock", "field_biomass_stock", "field_land_condition", "field_expansion_potential",
            "herd_count", "herd_total_animals", "herd_managed_animals", "herd_mean_nutrition",
            "herd_mean_management_fulfillment", "herd_food_per_animal", "herd_water_per_animal",
            "herd_product_per_animal", "herd_birth_rate", "herd_mortality_rate",
            "herd_zero_displacement_capacity", "herd_absolute_capacity", "herd_water_capacity",
            "fission_eligible", "fission_pressure", "fission_daughter_count", "fission_recent_daughters",
            "fission_crowding_pressure", "fission_site_availability", "fission_kin_support",
            // Block 6: Previous execution summary (12)
            "has_previous", "movement_accepted", "intervention_count",
            "realized_migration_per_capita_yr", "realized_trade_utility_per_capita_yr", "realized_specialist_share",
            "pasture_forage_realized", "traction_farmer_years", "expedition_delivered_total",
            "expedition_crew_committed", "commitment_active", "commitment_remaining_years"
        };

        public static readonly (string Name, int Rows, int Width)[] WireSets =
        {
            ("local_sites", 7, 16),
            ("regional_prospects", 12, 28),
            ("fishing_grounds", 8, 18),
            ("herds", 12, 16),
            ("commodities", 23, 10),
            ("contacts", 12, 14),
            ("trade_groups", 7, 10),
            ("capabilities", 22, 5),
            ("civic_policy_options", 9, 10),
            ("irrigation_candidates", 7, 14),
            ("subsistence_claims", 12, 12),
            ("pasture_candidates", 8, 14),
            ("expedition_sites", 12, 14),
            ("information_needs", 7, 9),
            ("own_scouts_hunters", 6, 12),
            ("specialties", 15, 36),
            ("labor_resources", 28, 10),
            ("activities", 448, 84)
        };

        public static readonly string[] StepEnvelopeFields =
        {
            "turn", "worldDays", "nextIntervalYears", "season", "seasonPhase",
            "smoothCalendarActive", "cumulativeEpisodeYears", "horizonTruncated", "fingerprint"
        };
        public static readonly string[] ForkRestoreEnvelopeFields =
        {
            "forkDigest", "activeCampIds", "dormantCampIds"
        };
        public static readonly string[] VillageEnvelopeFields =
        {
            "campId", "parentCampId", "isDormant", "episodeStart",
            "dtPrevYears", "dtNextYears", "isZeroTimeRetry", "executedAction"
        };

        public static Dictionary<string, bool> FeatureFlags(SimulationConfig cfg) => new Dictionary<string, bool>(StringComparer.Ordinal)
        {
            ["smoothCalendar"] = cfg?.SmoothCalendar != null,
            ["plough"] = cfg?.Agriculture?.PloughEnabled == true,
            ["irrigation"] = cfg?.Agriculture?.IrrigationEnabled == true,
            ["civic"] = cfg?.Civic?.Enabled == true,
            ["sanitation"] = cfg?.Civic?.Enabled == true && cfg.Civic.SanitationEnabled,
            ["annualLandFood"] = cfg?.AnnualLandFoodEnabled == true,
            ["civicFeedback"] = cfg?.Civic?.Enabled == true,
            ["subsistence"] = cfg?.Subsistence?.ClaimsEnabled == true,
            ["kilns"] = cfg?.Kilns != null,
            ["weirs"] = cfg?.Weirs != null,
            ["pastures"] = cfg?.Pastures != null,
            ["livestock"] = cfg?.Livestock != null,
            ["expeditions"] = cfg?.Expeditions != null,
            ["sailing"] = cfg?.NeolithicSailingEnabled == true,
            ["foodPreservation"] = cfg?.Preservation != null
        };

        static ElderModel9ContractV14()
        {
            if (CoreFeatureNames.Length != CoreWidth)
                throw new InvalidOperationException("CoreFeatureNames length mismatch: " + CoreFeatureNames.Length);
        }
    }

    [Serializable]
    public sealed class ElderModel9TensorV14
    {
        public float[] Core = new float[ElderModel9ContractV14.CoreWidth];
        public bool[] CorePresent = new bool[ElderModel9ContractV14.CoreWidth];
        public Dictionary<string, float[]> Sets = new Dictionary<string, float[]>(StringComparer.Ordinal);
        public Dictionary<string, bool[]> RowPresent = new Dictionary<string, bool[]>(StringComparer.Ordinal);
        public float[] ResourcesHistory = new float[ElderActorLaborContract.ResourceRows * ElderActorLaborContract.ResourceHistoryWidth];
        public bool[] MovementMask = new bool[ElderModel9Contract.MovementSlots];
        public bool[] RegionMovementMask = new bool[ElderModel9Contract.RegionMovementSlots];

        public ElderModel9TensorV14 Copy() => new ElderModel9TensorV14
        {
            Core = (float[])Core.Clone(),
            CorePresent = (bool[])CorePresent.Clone(),
            Sets = Sets.ToDictionary(p => p.Key, p => (float[])p.Value.Clone(), StringComparer.Ordinal),
            RowPresent = RowPresent.ToDictionary(p => p.Key, p => (bool[])p.Value.Clone(), StringComparer.Ordinal),
            ResourcesHistory = (float[])ResourcesHistory.Clone(),
            MovementMask = (bool[])MovementMask.Clone(),
            RegionMovementMask = (bool[])RegionMovementMask.Clone()
        };
    }

    // Strict fog-safe Contract-14 / Schema-33 actor observation exporter.
    // Every actor feature is sourced exclusively from committed owner-local state, ElderObservation,
    // AgentObservation/SettlementObservation, and ElderActorLaborCatalog — zero hidden rival or world leaks.
    public static class ElderModel9EncoderV14
    {
        private static float F(double v) => (float)(ElderRLContract.Finite(v) ? v : 0);

        internal static ElderModel9TensorV14 Encode(
            WorldState world, Camp camp, ElderObservation obs, ElderObservationMetadata meta,
            ElderModel9Context context, ElderActorLaborCatalog catalog, ElderActorLaborFeedback previous,
            double dtPrevYears, double dtNextYears)
        {
            var tensor = new ElderModel9TensorV14();
            var cfg = world.Config;
            var index = new PlanningIndex(world);
            var gameObs = new AgentObservationBuilder().Build(world, camp.Player, index, false, true);
            var own = gameObs.Settlements.FirstOrDefault(s => s.Id == camp.Id);
            var map = world.Map;
            double years = Math.Max(1e-9, dtNextYears > 0 ? dtNextYears : cfg.TurnDays / Math.Max(1e-9, cfg.DaysPerYear));

            // 1. Core[138] — strictly NO raw World.Days
            EncodeCore(world, camp, obs, meta, context, own, gameObs, dtPrevYears, years, tensor.Core, tensor.CorePresent);

            // 2. All 18 Actor Wire Sets + resources_history[28x6]
            EncodeLocalSites(world, camp, obs, meta, tensor);
            EncodeRegionalProspects(obs, gameObs, meta, tensor);
            EncodeFishingGrounds(world, camp, obs, own, gameObs, tensor);
            EncodeHerds(world, camp, obs, gameObs, tensor);
            EncodeCommodities(world, camp, own, years, tensor);
            EncodeContacts(world, camp, obs, own, gameObs, tensor);
            EncodeTradeGroups(obs, tensor);
            EncodeCapabilities(world, camp, tensor);
            EncodeCivicPolicyOptions(own, camp, tensor);
            EncodeIrrigationCandidates(world, camp, meta, own, tensor);
            EncodeSubsistenceClaims(world, camp, own, gameObs, tensor);
            EncodePastureCandidates(world, camp, meta, own, gameObs, tensor);
            EncodeExpeditionSites(world, camp, meta, own, tensor);
            EncodeInformationNeeds(own, tensor);
            EncodeOwnScoutsHunters(world, camp, gameObs, tensor);
            EncodeLaborSets(catalog, previous, tensor);

            if (obs.Mask != null)
            {
                tensor.MovementMask[0] = obs.Mask.AllowsMovement(-1);
                for (int s = 0; s < ElderRLContract.MaxLocalSites; s++)
                    tensor.MovementMask[1 + s] = obs.Mask.AllowsMovement(s);
                tensor.RegionMovementMask[0] = true;
                tensor.RegionMovementMask[1] = obs.Mask.AllowsMovement(ElderMovement.KeepIntent);
                for (int r = 0; r < ElderMovement.MaxRegions; r++)
                    tensor.RegionMovementMask[2 + r] = obs.Mask.AllowsMovement(ElderMovement.RegionBase + r);
            }
            return tensor;
        }

        private static void EncodeCore(WorldState w, Camp camp, ElderObservation obs, ElderObservationMetadata meta,
            ElderModel9Context ctx, SettlementObservation own, AgentObservation gameObs,
            double dtPrevYears, double dtNextYears, float[] core, bool[] present)
        {
            int k = 0;
            void Put(double v, bool p = true) { core[k] = p ? F(v) : 0f; present[k] = p; k++; }

            var cfg = w.Config;
            double phase = ((w.Days / Math.Max(1e-9, cfg.BaseDays)) % 4.0) / 4.0;
            if (phase < 0) phase += 1.0;
            double theta = 2.0 * Math.PI * phase;

            // Block 1: Time & season (9)
            Put(dtPrevYears, obs.Core.HasPreviousInterval);
            Put(dtNextYears, true);
            Put(Math.Sin(theta), true);
            Put(Math.Cos(theta), true);
            Put(Math.Sin(2.0 * theta), true);
            Put(Math.Cos(2.0 * theta), true);
            Put(cfg.SmoothCalendar != null ? 1 : 0, true);
            Put(obs.Core.HasPreviousInterval ? 1 : 0, true);
            Put(camp.StationaryTurns > 0 ? 1 : 0, true);

            // Block 2: Population, welfare & demography (28)
            double totalFood = Math.Max(1e-9, camp.PlantFood + camp.AnimalFood + camp.AquaticFood);
            Put(obs.Core.Population, true);
            Put(obs.Core.ConnectedConsumers, true);
            Put(own?.Gatherers ?? camp.GathererPopulation, true);
            Put(obs.Core.IsVillage ? 1 : 0, true);
            Put(own?.RecentlyMoved == true ? 1 : 0, true);
            Put(obs.Core.QoL, true);
            Put(obs.Core.FoodNeedsMet, true);
            Put(obs.Core.WaterNeedsMet, true);
            Put(obs.Core.ClothingCoverage, true);
            Put(obs.Core.HousingCoverage, true);
            Put(obs.Core.FoodReserveYears, true);
            Put(Math.Max(0, camp.PlantFood) / totalFood, true);
            Put(Math.Max(0, camp.AnimalFood) / totalFood, true);
            Put(Math.Max(0, camp.AquaticFood) / totalFood, true);
            Put(own?.FoodDeficitYears ?? 0, true);
            Put(obs.Core.DeficitAgeYears, obs.Core.HasDeficitAge);
            Put(obs.Core.MovementAgeYears, obs.Core.HasMovementAge);
            Put(obs.Core.FissionAgeYears, obs.Core.HasFissionAge);
            Put(obs.Demography.BirthRate, true);
            Put(obs.Demography.MortalityRate, true);
            Put(obs.Demography.ExposureRate, true);
            Put(obs.Demography.CrowdingRate, true);
            Put(obs.Demography.DiseaseRate, true);
            Put(obs.Demography.StarvationRate, true);
            Put(obs.Demography.BirthFundingFraction, true);
            Put(obs.Demography.SurplusFundedBirths ? 1 : 0, true);
            Put(FoodPreservation.PotteryCoverage(w, camp), true);
            Put(meta?.ScoutDispatchPopulation ?? 0, true);

            // Block 3: Civic governance & infrastructure (28)
            bool civicOn = CivicGovernance.Enabled(cfg);
            bool sanitOn = CivicGovernance.SanitationEnabled(cfg);
            bool stewardOn = CivicGovernance.StewardAvailable(w, camp);
            Put(civicOn ? 1 : 0, true);
            Put(sanitOn ? 1 : 0, true);
            Put(stewardOn ? 1 : 0, true);
            Put(own?.CivicComplexity ?? camp.CivicComplexity, civicOn);
            Put(own?.CivicStratification ?? camp.CivicStratification, civicOn);
            Put(own?.LastEnvironmentalComplexity ?? camp.LastEnvironmentalComplexity, civicOn);
            Put(own?.LastEnvironmentalStratification ?? camp.LastEnvironmentalStratification, civicOn);
            Put(own?.CivicCapital ?? camp.CivicCapital, civicOn);
            Put(own?.CivicCoverage ?? 0, civicOn);
            Put(own?.SanitationCapital ?? camp.SanitationCapital, sanitOn);
            Put(own?.SanitationCoverage ?? 0, sanitOn);
            Put(own?.SanitationWaterRatio ?? camp.SanitationWaterRatio, sanitOn);
            double coopVol = (camp.CivicSocialMemory?.Partners?.Sum(p => Math.Max(0, p.AnnualVolume)) ?? 0) + Math.Max(0, camp.CivicSocialMemory?.OtherAnnualVolume ?? 0);
            double coopDiv = camp.CivicSocialMemory?.Partners?.Count ?? 0;
            double coopSig = camp.CivicSocialMemory != null ? camp.CivicSocialMemory.MigrationRate + camp.CivicSocialMemory.DaughterRate : 0;
            Put(coopVol, civicOn);
            Put(coopDiv, civicOn);
            Put(coopSig, civicOn);
            int imm = (int)camp.ImmigrationPolicy;
            Put(imm == 0 ? 1 : 0, true); Put(imm == 1 ? 1 : 0, true); Put(imm == 2 ? 1 : 0, true);
            int foc = (int)camp.CivicFocus;
            Put(foc == 0 ? 1 : 0, true); Put(foc == 1 ? 1 : 0, true); Put(foc == 2 ? 1 : 0, true);
            int fis = (int)camp.FissionPolicy;
            Put(fis == 0 ? 1 : 0, true); Put(fis == 1 ? 1 : 0, true); Put(fis == 2 ? 1 : 0, true);
            Put(camp.People.HasCivicPrecedent(CivicPrecedents.CeremonialIntegration) ? 1 : 0, true);
            Put(camp.People.HasCivicPrecedent(CivicPrecedents.CivicOrganization) ? 1 : 0, true);
            Put(camp.People.HasCivicPrecedent(CivicPrecedents.TokensAndAccounting) ? 1 : 0, true);
            Put(camp.People.HasCivicPrecedent(CivicPrecedents.PlannedQuartersAndDrainage) ? 1 : 0, true);

            // Block 4: Economy policies & specialized systems (33)
            double kilnCap = own?.KilnCapacity ?? (KilnEconomy.Enabled(w, camp) ? KilnEconomy.Capacity(w, camp, w.Days) : 0);
            double dairyFood = own?.DairyFood ?? 0;
            double milkWy = own?.MilkingWorkerYears ?? 0;
            double popDen = Math.Max(1.0, camp.Population);
            Put(kilnCap, KilnEconomy.Enabled(w, camp));
            Put(dairyFood / Math.Max(1e-9, totalFood), true);
            Put(milkWy / Math.Max(1e-9, popDen * dtNextYears), true);

            bool subOn = SubsistenceClaims.Enabled(w);
            var subP = SubsistenceClaims.Policy(camp);
            Put(subOn ? 1 : 0, true);
            Put(subP.FishHomePercent / 100.0, subOn);
            Put(subP.PastureHomePercent / 100.0, subOn);
            Put(subP.OveruseFish ? 1 : 0, subOn);
            Put(subP.OverusePasture ? 1 : 0, subOn);

            bool pasOn = PastureEconomy.Enabled(w);
            var pasP = camp.PasturePolicy ?? new PasturePolicy();
            Put(pasOn ? 1 : 0, true);
            Put(pasP.Mode == PastureMode.Home ? 1 : 0, pasOn);
            Put(pasP.Mode == PastureMode.Automatic ? 1 : 0, pasOn);
            Put(pasP.Mode == PastureMode.Destination ? 1 : 0, pasOn);
            Put(pasP.AwayPercent / 100.0, pasOn);
            Put(pasP.AcceptPaidAccess ? 1 : 0, pasOn);
            Put(pasP.MaximumFoodPerForage, pasOn);

            bool livOn = LivestockEconomy.Enabled(w);
            var livP = LivestockEconomy.Policy(camp);
            Put(livOn ? 1 : 0, true);
            Put(livP.Buy ? 1 : 0, livOn);
            Put(livP.Sell ? 1 : 0, livOn);
            Put(livP.UseTraction ? 1 : 0, livOn);
            Put(livP.TargetAnimals, livOn);
            Put(livP.MaximumSalePercent / 100.0, livOn);
            Put(livP.MinimumFoodPerAnimal, livOn);
            Put(livP.MaximumFoodPerAnimal, livOn);
            Put(Math.Max(0, camp.LivestockSavingsTarget), livOn);

            bool expOn = ExpeditionEconomy.Enabled(w);
            var expP = camp.ExpeditionPolicy ?? new ExpeditionPolicy();
            Put(expOn ? 1 : 0, true);
            Put(expP.Mode == ExpeditionMode.Off ? 1 : 0, expOn);
            Put(expP.Mode == ExpeditionMode.Automatic ? 1 : 0, expOn);
            Put(expP.Mode == ExpeditionMode.Target ? 1 : 0, expOn);
            Put(expP.MaxCrewPercent / 100.0, expOn);
            Put(expP.AllowScouting ? 1 : 0, expOn);
            Put(own?.EffectiveExpeditionRange ?? (expOn ? cfg.Expeditions.HardMaxRange : 0), expOn);
            Put(own?.MaxExpeditionCrewPercent ?? (expOn ? ExpeditionEconomy.MaxCrewPercent(w) : 0), expOn);
            Put(FoodPreservation.StorageMultiplier(w, camp), true);

            // Block 5: Land, herds & fission summary (28)
            Put(obs.Fields.RetainedTiles, true);
            Put(obs.Fields.RetainedCapitalService, true);
            Put(obs.Fields.CurrentIntensity, true);
            Put(obs.Fields.CurrentOperation, true);
            Put(obs.Fields.CurrentFoodSupport, true);
            Put(obs.Fields.FutureFoodSupport, true);
            Put(obs.Sites.Length > 0 ? obs.Sites[0].HumanFood : 0, obs.Sites.Length > 0);
            Put(obs.Fields.RebuildBurden, true);

            Put(obs.Herd.Groups, true);
            Put(obs.Herd.Animals, true);
            Put(obs.Herd.Animals, true);
            Put(obs.Herd.Nutrition, obs.Herd.Groups > 0);
            Put(obs.Herd.ManagementFulfilment, obs.Herd.Groups > 0);
            Put(obs.Herd.CurrentAnimalFood / Math.Max(1.0, obs.Herd.Animals), obs.Herd.Groups > 0);
            Put(obs.Herd.WaterCapacity / Math.Max(1.0, obs.Herd.Animals), obs.Herd.Groups > 0);
            Put(obs.Herd.CurrentAnimalFood, obs.Herd.Groups > 0);
            Put(obs.Herd.BirthTrend, obs.Herd.Groups > 0);
            Put(obs.Herd.MortalityTrend, obs.Herd.Groups > 0);
            Put(obs.Herd.ZeroDisplacementCapacity, obs.Herd.Groups > 0);
            Put(obs.Herd.AbsoluteCapacity, obs.Herd.Groups > 0);
            Put(obs.Herd.WaterCapacity, obs.Herd.Groups > 0);

            Put(obs.Fission.CandidatePresent ? 1 : 0, true);
            Put(obs.Fission.Pressure, true);
            Put(obs.Fission.RecentSplit ? 1 : 0, true);
            Put(obs.Fission.RecentDaughterPopulation, obs.Fission.RecentSplit);
            Put(obs.Fission.ExitOpportunityPressure, true);
            Put(obs.Fission.CandidatePresent ? 1 : 0, true);
            Put(obs.Fission.ExpectedDaughterQoL, obs.Fission.RecentSplit);

            // Block 6: Previous execution summary (12)
            double pasRealized = own?.PastureReports?.Sum(r => Math.Max(0, r.Forage)) ?? 0;
            double tracWy = own?.TractionReceipts?.Sum(r => Math.Max(0, r.FarmerYears)) ?? 0;
            double expDeliv = own?.ExpeditionReports?.Sum(r => Math.Max(0, r.Delivered)) ?? 0;
            double expCrew = own?.ExpeditionReports?.Sum(r => Math.Max(0, r.Crew)) ?? 0;
            bool commitAct = ctx?.Commitment != null;
            Put(obs.Previous.Present ? 1 : 0, true);
            Put(obs.Previous.MovementAccepted ? 1 : 0, obs.Previous.Present);
            Put(obs.Previous.InterventionCount, obs.Previous.Present);
            Put(obs.Core.RealizedMigrationPerCapitaYear, true);
            Put(obs.Core.RealizedTradeUtilityPerCapitaYear, true);
            Put(0, false);
            Put(pasRealized, pasOn);
            Put(tracWy, livOn);
            Put(expDeliv, expOn);
            Put(expCrew, expOn);
            Put(commitAct ? 1 : 0, true);
            Put(commitAct ? ctx.CommitmentRemaining * dtNextYears : 0, commitAct);

            if (k != ElderModel9ContractV14.CoreWidth)
                throw new InvalidOperationException("Core[138] encoder count drift: " + k);
        }

        private static (float[] Data, bool[] Present) Alloc(ElderModel9TensorV14 t, string name, int rows, int width)
        {
            var data = new float[rows * width];
            var pres = new bool[rows];
            t.Sets[name] = data;
            t.RowPresent[name] = pres;
            return (data, pres);
        }

        private static void WriteRow(float[] data, bool[] pres, int row, int width, params double[] values)
        {
            if (values.Length != width) throw new InvalidOperationException("Row width mismatch: " + values.Length + " != " + width);
            int off = row * width;
            for (int c = 0; c < width; c++) data[off + c] = F(values[c]);
            pres[row] = true;
        }

        private static void EncodeLocalSites(WorldState w, Camp camp, ElderObservation obs, ElderObservationMetadata meta, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "local_sites", 7, 16);
            int count = Math.Min(7, obs.Sites.Length);
            var irrTiles = new HashSet<int>((w.IrrigatedFields ?? new List<IrrigatedField>()).Where(f => f != null && f.Operator == camp.Id).Select(f => f.Tile));
            for (int i = 0; i < count; i++)
            {
                var s = obs.Sites[i];
                int tile = meta != null && i < meta.SiteTiles.Length ? meta.SiteTiles[i] : -1;
                bool hasRiver = tile >= 0 && tile < w.Tiles.Length && w.Tiles[tile].River;
                WriteRow(data, pres, i, 16,
                    s.Current ? 1 : 0, s.Known ? 1 : 0, s.HumanFood, s.HumanFoodAfterHerd,
                    s.HerdZeroDisplacement, s.HerdAbsolute, s.HerdWater,
                    s.FixedShelter, s.RecurringLabor, s.AbsoluteRecurringLabor,
                    s.RetainedFieldService, s.LostRebuildBurden,
                    s.FishingSource ? 1 : 0, s.FishingAccess,
                    irrTiles.Contains(tile) ? 1 : 0, hasRiver ? 1 : 0);
            }
        }

        private static void EncodeRegionalProspects(ElderObservation obs, AgentObservation gameObs, ElderObservationMetadata meta, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "regional_prospects", 12, 28);
            int count = Math.Min(12, obs.Regions?.Length ?? 0);
            for (int i = 0; i < count; i++)
            {
                var r = obs.Regions[i];
                var row = new double[28];
                row[0] = r.Current ? 1 : 0; row[1] = r.Intent ? 1 : 0; row[2] = r.Visible ? 1 : 0; row[3] = r.PathFeasible ? 1 : 0;
                row[4] = r.Distance; row[5] = r.PathTurns;
                if (r.EnvironmentGroup >= 0 && r.EnvironmentGroup < 5) row[6 + r.EnvironmentGroup] = 1;
                row[11] = r.River ? 1 : 0; row[12] = r.Freshwater ? 1 : 0; row[13] = r.Coast ? 1 : 0; row[14] = r.Relief;
                row[15] = r.HumanFood; row[16] = r.HerdForage; row[17] = r.HerdWater; row[18] = r.FarmingFood;
                row[19] = r.FieldEffort; row[20] = r.FishingAccess; row[21] = r.KnownForeign; row[22] = r.KnownKin;
                row[23] = r.PathFeasible && r.Distance > 0 ? 1 : 0;
                row[24] = r.Visible ? 1 : 0; row[25] = r.HumanFood; row[26] = r.KnownForeign + r.KnownKin; row[27] = r.FieldEffort;
                WriteRow(data, pres, i, 28, row);
            }
        }

        private static void EncodeFishingGrounds(WorldState w, Camp camp, ElderObservation obs, SettlementObservation own, AgentObservation gameObs, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "fishing_grounds", 8, 18);
            var access = FishingEconomy.FeatureEnabled(w, camp)
                ? FishingEconomy.BuildAccess(w, camp, camp.Tile, camp.Population, w.Days, w.Config.TurnDays)
                : null;
            var grounds = access?.Grounds ?? Array.Empty<FishingGroundPlan>();
            double fishHomePct = SubsistenceClaims.Policy(camp).FishHomePercent / 100.0;
            int count = Math.Min(8, grounds.Length);
            for (int i = 0; i < count; i++)
            {
                var g = grounds[i];
                var tile = w.Tiles[g.TileId];
                double weirCap = WeirEconomy.Enabled(w, camp) ? WeirEconomy.Capacity(w, camp, g.TileId, w.Days) : 0;
                bool weirSuit = WeirEconomy.Enabled(w, camp) && WeirEconomy.Suitable(w, g.TileId);
                double s0 = tile.Seasons.Length > 0 ? tile.Seasons[0].MaxFood : 0;
                double s1 = tile.Seasons.Length > 1 ? tile.Seasons[1].MaxFood : 0;
                double s2 = tile.Seasons.Length > 2 ? tile.Seasons[2].MaxFood : 0;
                double s3 = tile.Seasons.Length > 3 ? tile.Seasons[3].MaxFood : 0;
                WriteRow(data, pres, i, 18,
                    g.Distance, g.Incumbent ? 1 : 0, 1, g.YieldPerFisherYear,
                    g.FoodPotential, g.OpeningBiomass, g.OpeningCondition, g.OpeningCapital,
                    CultivationEconomy.Intensity(w.Config, g.OpeningCapital), g.DistanceFactor,
                    0, weirCap, weirSuit ? 1 : 0, s0, s1, s2, s3, fishHomePct);
            }
        }

        private static void EncodeHerds(WorldState w, Camp camp, ElderObservation obs, AgentObservation gameObs, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "herds", 12, 16);
            int row = 0;
            foreach (var h in (gameObs.Herds ?? Array.Empty<HerdObservation>()).OrderByDescending(x => x.DomesticCamp == camp.Id).ThenBy(x => x.Id))
            {
                if (row >= 12) break;
                bool owned = h.DomesticCamp == camp.Id;
                int spIdx = Array.IndexOf(ElderActorLaborContract.LivestockSpeciesIds, h.Species);
                bool isCattle = string.Equals(h.Species, "cattle", StringComparison.OrdinalIgnoreCase);
                bool isDairy = isCattle || string.Equals(h.Species, "goat", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(h.Species, "camel", StringComparison.OrdinalIgnoreCase);
                var sp = w.Config.GetSpecies(h.Species);
                var vals = new double[16];
                vals[0] = owned ? 1 : 0;
                vals[1] = h.Size;
                vals[2] = owned ? obs.Herd.Nutrition : 0;
                vals[3] = owned ? obs.Herd.ManagementFulfilment : 0;
                vals[4] = sp?.FoodConsumption ?? 0;
                vals[5] = sp?.FreshwaterConsumption ?? 0;
                vals[6] = sp?.FoodYield ?? 0;
                vals[7] = sp?.GrowthRate ?? 0;
                if (spIdx >= 0 && spIdx < 6) vals[8 + spIdx] = 1;
                vals[14] = isDairy ? 1 : 0;
                vals[15] = isCattle ? 1 : 0;
                WriteRow(data, pres, row++, 16, vals);
            }
        }

        private static void EncodeCommodities(WorldState w, Camp camp, SettlementObservation own, double years, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "commodities", 23, 10);
            var recipes = NeolithicProduction.Recipes(w, camp);
            var recipeMap = recipes.ToDictionary(r => r.Good);
            for (int i = 0; i < 20; i++)
            {
                var g = (CraftGood)i;
                double stock = g == CraftGood.Housing ? NeolithicProduction.FixedHousingAt(w, camp, w.Days) : NeolithicProduction.Stock(camp, g);
                bool canProd = recipeMap.TryGetValue(g, out var rec) && NeolithicProduction.RecipeAvailable(w, camp, rec);
                bool isInfra = NeolithicProduction.IsInfrastructureGood(g);
                bool canTrade = Trade.Eligible(w, camp) && !isInfra;
                WriteRow(data, pres, i, 10,
                    stock, 0, canProd ? rec.Rate * w.Config.DaysPerYear / w.Config.BaseDays : 0, 0,
                    camp.TradeImport(g), camp.TradeExport(g),
                    canProd ? 1 : 0, canTrade ? 1 : 0, isInfra ? 1 : 0, i / 22.0);
            }
            var mats = new[] { MaterialId.Stone, MaterialId.Clay, MaterialId.Wood };
            for (int m = 0; m < 3; m++)
            {
                double stock = MaterialEconomy.Inventory(camp, mats[m]);
                WriteRow(data, pres, 20 + m, 10,
                    stock, 0, 0, 0, 0, 0, 1, Trade.Eligible(w, camp) ? 1 : 0, 0, (20 + m) / 22.0);
            }
        }

        private static void EncodeContacts(WorldState w, Camp camp, ElderObservation obs, SettlementObservation own, AgentObservation gameObs, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "contacts", 12, 14);
            var contacts = obs.Contacts ?? Array.Empty<ElderContactObservation>();
            int count = Math.Min(12, contacts.Length);
            double tradeRange = w.Config.TradeRange + CivicGovernance.ExtraTradeRange(w, camp);
            double totalAg = own?.PastureAgreements?.Length ?? 0;
            double totalGriev = own?.SubsistenceGrievances?.Sum(g => Math.Max(0, g.Amount)) ?? 0;
            for (int i = 0; i < count; i++)
            {
                var c = contacts[i];
                bool withinTrade = c.Distance <= tradeRange;
                WriteRow(data, pres, i, 14,
                    c.Distance, c.AgeYears, c.Affinity, c.RecentTradeUtilityPerCapitaYear,
                    c.RecentTradeFlowPerCapitaYear, c.RecentMigrationPerCapitaYear, c.Kin ? 1 : 0, c.CurrentlyVisible ? 1 : 0,
                    c.PopulationBand, camp.RecentTradeVolume, totalAg > 0 ? 1 : 0, totalGriev,
                    LivestockEconomy.Enabled(w) && withinTrade ? 1 : 0, withinTrade ? 1 : 0);
            }
        }

        private static void EncodeTradeGroups(ElderObservation obs, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "trade_groups", 7, 10);
            var groups = obs.Trade ?? Array.Empty<ElderTradeObservation>();
            int count = Math.Min(7, groups.Length);
            for (int i = 0; i < count; i++)
            {
                var g = groups[i];
                WriteRow(data, pres, i, 10,
                    g.Held, g.Giveable, g.MakeCapacity, g.MakeCost, g.HasMakeCost ? 1 : 0,
                    g.UseValue, g.Imported, g.Exported, g.RealisedUtility, g.Active ? 1 : 0);
            }
        }

        private static void EncodeCapabilities(WorldState w, Camp camp, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "capabilities", 22, 5);
            var s = camp.People;
            double domThresh = Math.Max(1e-9, s.Progression.Era == Era.Neolithic ? w.Config.SecondaryTechnologyThreshold : w.Config.ExperienceThreshold);
            double craftThresh = Math.Max(1e-9, w.Config.Neolithic.CraftMasteryThreshold);
            double civicThresh = Math.Max(1e-9, w.Config.Civic?.Tier1PracticeThreshold ?? 100);

            for (int d = 0; d < 3; d++)
            {
                bool avail = s.Technologies[d + 1] || (s.Progression.Era == Era.Neolithic && s.Technology == (Technology)(d + 1));
                double exp = s.Experience[d];
                double prog = TechnologyDiscovery.EffectiveProgress(s, (Domain)d, w.Config) / domThresh;
                WriteRow(data, pres, d, 5, avail ? 1 : 0, exp, Numbers.Clamp(prog, 0, 1), 0, d);
            }
            string[] t1 = { NeolithicTech.Toolmaking, NeolithicTech.Pottery, NeolithicTech.Weaving, NeolithicTech.Carpentry, NeolithicTech.Construction };
            for (int i = 0; i < 5; i++)
            {
                bool avail = s.HasTech(t1[i]);
                double exp = 0; if (s.CraftExperience != null) s.CraftExperience.TryGetValue(t1[i], out exp);
                WriteRow(data, pres, 3 + i, 5, avail ? 1 : 0, exp, avail ? 1 : Numbers.Clamp(exp / craftThresh, 0, 1), 1, i);
            }
            string[] t2 = { NeolithicTech.KilnFiring, NeolithicTech.Plough, NeolithicTech.Irrigation, NeolithicTech.Sailing,
                            SubsistenceTechnology.Netmaking, SubsistenceTechnology.Dairying, WeirEconomy.Technology, NeolithicTech.FoodPreservation };
            for (int i = 0; i < 8; i++)
            {
                bool avail = s.HasTech(t2[i]);
                double exp = 0; if (s.CraftExperience != null) s.CraftExperience.TryGetValue(t2[i], out exp);
                WriteRow(data, pres, 8 + i, 5, avail ? 1 : 0, exp, avail ? 1 : Numbers.Clamp(exp / craftThresh, 0, 1), 2, i);
            }
            string[] conv = { NeolithicTech.WheelAndAxle, NeolithicTech.CopperWorking };
            for (int i = 0; i < 2; i++)
            {
                bool avail = s.HasTech(conv[i]);
                double exp = 0; if (s.CraftExperience != null) s.CraftExperience.TryGetValue(conv[i], out exp);
                WriteRow(data, pres, 16 + i, 5, avail ? 1 : 0, exp, avail ? 1 : Numbers.Clamp(exp / craftThresh, 0, 1), 3, i);
            }
            for (int i = 0; i < 4; i++)
            {
                string p = CivicPrecedents.All[i];
                bool avail = s.HasCivicPrecedent(p);
                double exp = 0; if (s.CivicExperience != null) s.CivicExperience.TryGetValue(p, out exp);
                WriteRow(data, pres, 18 + i, 5, avail ? 1 : 0, exp, avail ? 1 : Numbers.Clamp(exp / civicThresh, 0, 1), 4, i);
            }
        }

        private static void EncodeCivicPolicyOptions(SettlementObservation own, Camp camp, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "civic_policy_options", 9, 10);
            var opts = own?.CivicPolicyOptions ?? Array.Empty<CivicPolicyOption>();
            int count = Math.Min(9, opts.Length);
            for (int i = 0; i < count; i++)
            {
                var o = opts[i];
                WriteRow(data, pres, i, 10,
                    (int)o.Focus, (int)o.Immigration, o.Score, o.Stratification, o.StewardShare,
                    o.CrowdingRate, o.DiseaseRate, o.AdmissionValue,
                    o.Focus == camp.CivicFocus ? 1 : 0, o.Immigration == camp.ImmigrationPolicy ? 1 : 0);
            }
        }

        private static void EncodeIrrigationCandidates(WorldState w, Camp camp, ElderObservationMetadata meta, SettlementObservation own, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "irrigation_candidates", 7, 14);
            var cands = meta?.IrrigationCandidates ?? Array.Empty<IrrigationCandidateObservation>();
            var canals = (own?.OwnedCanals ?? Array.Empty<CanalObservation>()).ToDictionary(c => c.Tile);
            var fields = (own?.OwnedIrrigatedFields ?? Array.Empty<IrrigatedFieldObservation>()).ToDictionary(f => f.Tile);
            int count = Math.Min(7, cands.Length);
            for (int i = 0; i < count; i++)
            {
                var c = cands[i];
                canals.TryGetValue(c.Target, out var canal);
                fields.TryGetValue(c.Target, out var field);
                WriteRow(data, pres, i, 14,
                    canal != null ? 1 : 0, field != null ? 1 : 0, c.Route?.Length ?? 0, c.Remaining,
                    c.AnnualFoodGain, canal?.Construction ?? 0, canal?.Condition ?? 0, canal?.FundedYears ?? 0,
                    field?.Soil ?? 0, field?.WaterService ?? 0, c.SupplyFraction, c.FertileGateMet ? 1 : 0,
                    c.MoistureDeficit, w.Map.Distance(camp.Tile, c.Target));
            }
        }

        private static void EncodeSubsistenceClaims(WorldState w, Camp camp, SettlementObservation own, AgentObservation gameObs, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "subsistence_claims", 12, 12);
            var claims = (gameObs.SubsistenceClaims ?? Array.Empty<SubsistenceClaim>())
                .Where(c => c != null).OrderBy(c => w.Map.Distance(camp.Tile, c.Tile)).ThenBy(c => c.Tile).Take(12).ToArray();
            var receipts = gameObs.SubsistenceReceipts ?? Array.Empty<SubsistenceReceipt>();
            var grievances = own?.SubsistenceGrievances ?? Array.Empty<SubsistenceGrievance>();
            for (int i = 0; i < claims.Length; i++)
            {
                var c = claims[i];
                var rec = receipts.FirstOrDefault(r => r != null && r.Tile == c.Tile && r.Resource == c.Resource);
                double gTot = grievances.Where(g => g != null && g.Visitor == c.Camp).Sum(g => Math.Max(0, g.Amount));
                WriteRow(data, pres, i, 12,
                    c.Resource == SubsistenceResource.Fish ? 1 : 0, c.Camp == camp.Id ? 1 : 0,
                    c.Percent / 100.0, w.Map.Distance(camp.Tile, c.Tile),
                    rec?.Requested ?? 0, rec?.Authorized ?? 0, rec?.Realized ?? 0, rec?.Excess ?? 0,
                    rec?.Detected == true ? 1 : 0, rec?.SeasonalPasture == true ? 1 : 0,
                    rec?.ContractedForage ?? 0, gTot);
            }
        }

        private static void EncodePastureCandidates(WorldState w, Camp camp, ElderObservationMetadata meta, SettlementObservation own, AgentObservation gameObs, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "pasture_candidates", 8, 14);
            var tiles = meta?.PastureTiles ?? Array.Empty<int>();
            var agreements = own?.PastureAgreements ?? Array.Empty<PastureAgreement>();
            var reports = own?.PastureReports ?? Array.Empty<PastureReport>();
            var claims = gameObs.SubsistenceClaims ?? Array.Empty<SubsistenceClaim>();
            var pasP = camp.PasturePolicy;
            int count = Math.Min(8, tiles.Length);
            for (int i = 0; i < count; i++)
            {
                int tile = tiles[i];
                int dist = w.Map.Distance(camp.Tile, tile);
                var claim = claims.FirstOrDefault(c => c != null && c.Tile == tile && c.Resource == SubsistenceResource.Pasture);
                var ag = agreements.FirstOrDefault(a => a != null && a.Tile == tile);
                var rep = reports.LastOrDefault(r => r != null && r.Tile == tile);
                double remYears = ag != null ? Math.Max(0, ag.EndDays - w.Days) / Math.Max(1e-9, w.Config.DaysPerYear) : 0;
                double remAllow = ag != null ? Math.Max(0, ag.ForageAllowance - ag.UsedForage) : 0;
                double openRatio = claim != null ? Math.Max(0, 1.0 - claim.Percent / 100.0) : 1.0;
                bool hasWater = gameObs.Tiles.TryGetValue(tile, out var to) && to.Freshwater > 0;
                WriteRow(data, pres, i, 14,
                    dist, openRatio, claim != null && claim.Camp != camp.Id ? 1 : 0, claim != null && claim.Camp == camp.Id ? 1 : 0,
                    ag != null ? 1 : 0, remYears, remAllow, ag?.FoodPerForage ?? 0,
                    rep?.TravelWorkerYears ?? 0, rep?.Forage ?? 0, rep?.Payment ?? 0,
                    hasWater ? 1 : 0, rep?.Status == "Refused" ? 1 : 0,
                    pasP != null && pasP.Mode == PastureMode.Destination && pasP.Destination == tile ? 1 : 0);
            }
        }

        private static void EncodeExpeditionSites(WorldState w, Camp camp, ElderObservationMetadata meta, SettlementObservation own, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "expedition_sites", 12, 14);
            var sites = meta?.ExpeditionSites ?? Array.Empty<ExpeditionSite>();
            var reports = own?.ExpeditionReports ?? Array.Empty<ExpeditionReport>();
            var expP = camp.ExpeditionPolicy;
            int count = Math.Min(12, sites.Length);
            for (int i = 0; i < count; i++)
            {
                var s = sites[i];
                var rep = reports.LastOrDefault(r => r != null && r.Tile == s.Tile && r.Material == s.Material);
                double ageYrs = Math.Max(0, w.Days - s.SurveyedDays) / Math.Max(1e-9, w.Config.DaysPerYear);
                double baseHaul = ExpeditionEconomy.Enabled(w) ? w.Config.Expeditions.BaseHaulPerWorkerYear : 0;
                double travelPerHex = ExpeditionEconomy.Enabled(w) ? w.Config.Expeditions.TravelDaysPerHex : 0;
                bool isCur = expP != null && expP.Mode == ExpeditionMode.Target && expP.TargetTile == s.Tile && expP.TargetMaterial == s.Material;
                WriteRow(data, pres, i, 14,
                    s.Material == MaterialId.Stone ? 1 : 0, s.Material == MaterialId.Clay ? 1 : 0, s.Material == MaterialId.Wood ? 1 : 0,
                    s.Distance, rep?.EffectiveDistance ?? s.Distance, s.ObservedBand, ageYrs, baseHaul, travelPerHex,
                    1, isCur ? 1 : 0, rep?.Crew ?? 0, rep?.Delivered ?? 0,
                    rep != null && rep.RequestedGross > 1e-9 ? Numbers.Clamp(rep.Delivered / rep.RequestedGross, 0, 1) : 0);
            }
        }

        private static void EncodeInformationNeeds(SettlementObservation own, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "information_needs", 7, 9);
            var needs = own?.InformationNeeds ?? Array.Empty<InformationNeed>();
            int count = Math.Min(7, needs.Length);
            for (int i = 0; i < count; i++)
            {
                var n = needs[i];
                int kind = (int)n.Kind;
                WriteRow(data, pres, i, 9,
                    kind == 0 ? 1 : 0, kind == 1 ? 1 : 0, kind == 2 ? 1 : 0, kind == 3 ? 1 : 0, kind == 4 ? 1 : 0,
                    (int)n.Material, n.Urgency, n.Severity, n.TargetHintTile >= 0 ? 1 : 0);
            }
        }

        private static void EncodeOwnScoutsHunters(WorldState w, Camp camp, AgentObservation gameObs, ElderModel9TensorV14 t)
        {
            var (data, pres) = Alloc(t, "own_scouts_hunters", 6, 12);
            var units = (gameObs.Hunters ?? Array.Empty<UnitObservation>())
                .Where(u => u != null && u.SourceCamp == camp.Id)
                .OrderBy(u => u.Id).Take(6).ToArray();
            for (int i = 0; i < units.Length; i++)
            {
                var u = units[i];
                int dist = w.Map.Distance(camp.Tile, u.Tile);
                WriteRow(data, pres, i, 12,
                    u.Population, dist, u.InSupply ? 1 : 0, u.Provisions,
                    u.CarriedFoodTurns, u.DeficitTurns, u.EconomicTransitionRecall ? 1 : 0,
                    (int)u.ScoutObjective, u.ScoutTargetTile >= 0 ? 1 : 0,
                    u.ScoutHomeReturn ? 1 : 0, u.ScoutExcursionTurns, dist == 0 ? 1 : 0);
            }
        }

        private static void EncodeLaborSets(ElderActorLaborCatalog catalog, ElderActorLaborFeedback previous, ElderModel9TensorV14 t)
        {
            var (specData, specPres) = Alloc(t, "specialties", ElderActorLaborContract.SpecialtyRows, ElderActorLaborContract.SpecialtyFeatureWidth);
            var (resData, resPres) = Alloc(t, "labor_resources", ElderActorLaborContract.ResourceRows, ElderActorLaborContract.ResourceFeatureWidth);
            var (actData, actPres) = Alloc(t, "activities", ElderActorLaborContract.RoleRows * ElderActorLaborContract.ActivityRows, ElderActorLaborContract.ActivityFeatureWidth);
            if (catalog == null) return;

            for (int i = 0; i < catalog.SpecialtyRows.Length && i < ElderActorLaborContract.SpecialtyRows; i++)
            {
                var r = catalog.SpecialtyRows[i];
                int off = i * ElderActorLaborContract.SpecialtyFeatureWidth;
                for (int c = 0; c < r.Features.Length; c++) specData[off + c] = F(r.Features[c]);
                specPres[i] = r.Present;
            }
            for (int i = 0; i < catalog.Resources.Length && i < ElderActorLaborContract.ResourceRows; i++)
            {
                var r = catalog.Resources[i];
                int off = i * ElderActorLaborContract.ResourceFeatureWidth;
                for (int c = 0; c < r.Features.Length; c++) resData[off + c] = F(r.Features[c]);
                resPres[i] = r.Present;
                if (previous != null && i < previous.RealizedResourceReceipts.Length)
                {
                    int ho = i * ElderActorLaborContract.ResourceHistoryWidth;
                    t.ResourcesHistory[ho + 0] = previous.ResourceReceiptKnown[i] ? 1f : 0f;
                    t.ResourcesHistory[ho + 1] = F(previous.RealizedResourceReceipts[i] ?? 0);
                    t.ResourcesHistory[ho + 2] = F(r.Opening);
                    t.ResourcesHistory[ho + 3] = F(r.LocallyAccessible);
                    t.ResourcesHistory[ho + 4] = F(r.FixedReserved);
                    t.ResourcesHistory[ho + 5] = previous.Fallback ? 1f : 0f;
                }
            }
            for (int i = 0; i < catalog.ActivityRows.Length && i < ElderActorLaborContract.RoleRows * ElderActorLaborContract.ActivityRows; i++)
            {
                var r = catalog.ActivityRows[i];
                int off = i * ElderActorLaborContract.ActivityFeatureWidth;
                for (int c = 0; c < r.Features.Length; c++) actData[off + c] = F(r.Features[c]);
                actPres[i] = r.Present;
            }
        }
    }
}
