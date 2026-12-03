using System;
using System.Collections.Generic;
using System.Linq;
using Anthropocene.Simulation;

namespace Anthropocene.ExpeditionE2E
{
    internal static class Tier1FeatureTests
    {
        public static List<E2ETestCase> All()
        {
            return new List<E2ETestCase>
            {
                // F01 — Nullable SimulationConfig.Expeditions & Profiles
                new E2ETestCase("T1-F01-01", 1, "F01", "Default ExpeditionSettings exposes all 18 plan defaults and validates", T1_F01_01),
                new E2ETestCase("T1-F01-02", 1, "F01", "OpeningConfig.json loads with Expeditions null and Enabled false", T1_F01_02),
                new E2ETestCase("T1-F01-03", 1, "F01", "CivicGovernanceOpeningConfig.json loads with Expeditions matching defaults", T1_F01_03),
                new E2ETestCase("T1-F01-04", 1, "F01", "AnnualLandFoodOpeningConfig.json loads with Expeditions matching defaults", T1_F01_04),
                new E2ETestCase("T1-F01-05", 1, "F01", "Disabled world produces bit-identical fingerprint vs baseline turn resolution", T1_F01_05),

                // F02 — SaveCodec Persistence & Canonical Fingerprinting
                new E2ETestCase("T1-F02-01", 1, "F02", "Save/load round-trip preserves all 18 custom ExpeditionSettings and Fingerprint", T1_F02_01),
                new E2ETestCase("T1-F02-02", 1, "F02", "Save/load round-trip preserves extended MaterialKnowledge fields", T1_F02_02),
                new E2ETestCase("T1-F02-03", 1, "F02", "Save/load round-trip preserves SurveyMemory snapshots and ExpeditionPolicy", T1_F02_03),
                new E2ETestCase("T1-F02-04", 1, "F02", "Save/load round-trip preserves Hunter scout metadata and ExpeditionReports", T1_F02_04),
                new E2ETestCase("T1-F02-05", 1, "F02", "Reordering MaterialKnowledge/SurveyMemory yields identical canonical Fingerprint", T1_F02_05),

                // F03 — Observation Schema 32 & Privacy
                new E2ETestCase("T1-F03-01", 1, "F03", "AgentObservation SchemaVersion is 32 and ObservationContract round-trips 32", T1_F03_01),
                new E2ETestCase("T1-F03-02", 1, "F03", "Enabled world populates expedition observation and per-camp fields", T1_F03_02),
                new E2ETestCase("T1-F03-03", 1, "F03", "Owner Hunter observation exposes scout fields in UnitObservation and DTO", T1_F03_03),
                new E2ETestCase("T1-F03-04", 1, "F03", "DiscoveredDistantSources exposes dated band only without unseen stock quantity", T1_F03_04),
                new E2ETestCase("T1-F03-05", 1, "F03", "Foreign player observation redacts all rival private expedition and scout data", T1_F03_05),

                // F04 — OrderKind.Prospect & EconomicIntent.Expedition
                new E2ETestCase("T1-F04-01", 1, "F04", "LegalActions emits Prospect for Hunter and OrderRules validates stationary/moving", T1_F04_01),
                new E2ETestCase("T1-F04-02", 1, "F04", "EconomicIntent From/Copy/Apply preserves full ExpeditionPolicy", T1_F04_02),
                new E2ETestCase("T1-F04-03", 1, "F04", "EconomicIntent.Stamp unchanged when null and changes deterministically per field", T1_F04_03),
                new E2ETestCase("T1-F04-04", 1, "F04", "EconomicIntents.Constraints populates ExpeditionEnabled, MaxCrewPercent, Sites", T1_F04_04),
                new E2ETestCase("T1-F04-05", 1, "F04", "OrderKind.Economy applies Automatic/Target/Off policies through Prepare/Resolve", T1_F04_05),

                // F05 — DemandControl 5-Category InformationNeed Emission
                new E2ETestCase("T1-F05-01", 1, "F05", "Village lacking local Stone/Clay/Wood emits MaterialSearch with positive urgency", T1_F05_01),
                new E2ETestCase("T1-F05-02", 1, "F05", "Village with overgrazed managed herds emits PastureSearch", T1_F05_02),
                new E2ETestCase("T1-F05-03", 1, "F05", "Village with water deficit emits WaterSearch", T1_F05_03),
                new E2ETestCase("T1-F05-04", 1, "F05", "Crowded village lacking cached FissionDestination emits SettlementSiteSearch", T1_F05_04),
                new E2ETestCase("T1-F05-05", 1, "F05", "Isolated post-breakthrough village emits ContactRouteSearch", T1_F05_05),

                // F06 — Spatial Hunter Active (Prospect) & Passive Survey
                new E2ETestCase("T1-F06-01", 1, "F06", "OrderKind.Prospect actively surveys traversable radius-1 tiles into knowledge/survey", T1_F06_01),
                new E2ETestCase("T1-F06-02", 1, "F06", "OrderKind.Prospect with Destination moves first then prospects around destination", T1_F06_02),
                new E2ETestCase("T1-F06-03", 1, "F06", "Moving Hunter without Prospect passively surveys radius 0 only", T1_F06_03),
                new E2ETestCase("T1-F06-04", 1, "F06", "OrderKind.Prospect on wild herd tile prospects instead of hunting", T1_F06_04),
                new E2ETestCase("T1-F06-05", 1, "F06", "EconomicTransition.Begin does not tag active scouting Hunter with recall", T1_F06_05),

                // F07 — Copper-Ready Permanent MaterialKnowledge
                new E2ETestCase("T1-F07-01", 1, "F07", "Prospecting discovers accessible surface Stone, Clay, Wood with accurate metadata", T1_F07_01),
                new E2ETestCase("T1-F07-02", 1, "F07", "MaterialKnowledge persists permanently well beyond fog and survey expiry", T1_F07_02),
                new E2ETestCase("T1-F07-03", 1, "F07", "Re-prospecting refreshes SurveyedDays and ObservedBand while keeping DiscoveredDays", T1_F07_03),
                new E2ETestCase("T1-F07-04", 1, "F07", "Prospecting discovers exposed shallow Copper once CopperWorking is unlocked", T1_F07_04),
                new E2ETestCase("T1-F07-05", 1, "F07", "KnownSites/LegalSites expose in-range Stone/Clay/Wood and exclude Copper", T1_F07_05),

                // F08 — Physical-Year SurveyMemory & Fission Inheritance
                new E2ETestCase("T1-F08-01", 1, "F08", "Prospecting populates TileSurveySnapshot with water, forage, and support bands", T1_F08_01),
                new E2ETestCase("T1-F08-02", 1, "F08", "Prospecting wild herd tile records WildHerdSpecies and positive WildHerdBand", T1_F08_02),
                new E2ETestCase("T1-F08-03", 1, "F08", "SurveyMemory retains entries within SurveyMemoryYears and prunes older entries", T1_F08_03),
                new E2ETestCase("T1-F08-04", 1, "F08", "SurveyMemory never exceeds MaxSurveyEntriesPerSociety", T1_F08_04),
                new E2ETestCase("T1-F08-05", 1, "F08", "Fission copies parent MaterialKnowledge and SurveyMemory to daughter society", T1_F08_05),

                // F09 — Detached Hunter Pottery Carry Endurance
                new E2ETestCase("T1-F09-01", 1, "F09", "Pottery tech with full Pots increases detached Hunter Supply.Capacity", T1_F09_01),
                new E2ETestCase("T1-F09-02", 1, "F09", "Departing Hunter loads extra Pottery-scaled provisions conserving real camp food", T1_F09_02),
                new E2ETestCase("T1-F09-03", 1, "F09", "Partial Pottery coverage scales Supply.Capacity proportionally", T1_F09_03),
                new E2ETestCase("T1-F09-04", 1, "F09", "Without Pottery tech, Pots in inventory grant zero carry bonus", T1_F09_04),
                new E2ETestCase("T1-F09-05", 1, "F09", "Returning Hunter deposits unused carried food back into camp cleanly", T1_F09_05),

                // F10 — ExpeditionEconomy Routing & Analytical Perform Expedition
                new E2ETestCase("T1-F10-01", 1, "F10", "Target mode on distant Stone executes analytical Perform Expedition with report", T1_F10_01),
                new E2ETestCase("T1-F10-02", 1, "F10", "Perform Expedition escrows ProvisionFood, allocates Crew, and incurs TransitLoss", T1_F10_02),
                new E2ETestCase("T1-F10-03", 1, "F10", "Distant Clay and Wood sources extract, debit stock, and credit Camp.Inventory", T1_F10_03),
                new E2ETestCase("T1-F10-04", 1, "F10", "Increasing distance reduces WorkFraction/yield per crew and raises loss/provisions", T1_F10_04),
                new E2ETestCase("T1-F10-05", 1, "F10", "Rugged terrain yields larger EffectiveDistance and lower delivered yield than flat", T1_F10_05),

                // F11 — 3-Step Material Barrier & Proportional Contention
                new E2ETestCase("T1-F11-01", 1, "F11", "Perform Expedition delivers raw materials before Produce for same-turn crafting", T1_F11_01),
                new E2ETestCase("T1-F11-02", 1, "F11", "Local radius-1 camp debits shared finite deposit before distant expeditions", T1_F11_02),
                new E2ETestCase("T1-F11-03", 1, "F11", "Two competing distant expeditions share remaining finite stock proportionally", T1_F11_03),
                new E2ETestCase("T1-F11-04", 1, "F11", "Active expedition refreshes MaterialKnowledge SurveyedDays and ObservedBand", T1_F11_04),
                new E2ETestCase("T1-F11-05", 1, "F11", "Enabled world with zero active expedition plans stays bit-identical to Off baseline", T1_F11_05),

                // F12 — Native AI Bounded Frontier Scouting
                new E2ETestCase("T1-F12-01", 1, "F12", "Native AI dispatches scout Hunter for acute MaterialSearch when AllowScouting true", T1_F12_01),
                new E2ETestCase("T1-F12-02", 1, "F12", "Native AI dispatches scout Hunter for acute SettlementSiteSearch", T1_F12_02),
                new E2ETestCase("T1-F12-03", 1, "F12", "Native AI scout issues legal Move and Prospect orders across frontier tiles", T1_F12_03),
                new E2ETestCase("T1-F12-04", 1, "F12", "Native AI scout returns to home camp and issues Reintegrate when done/low food", T1_F12_04),
                new E2ETestCase("T1-F12-05", 1, "F12", "Native AI emits zero scout dispatches when AllowScouting is false", T1_F12_05),

                // F13 — Automatic Perform Expedition Valuation
                new E2ETestCase("T1-F13-01", 1, "F13", "Automatic mode runs paid Perform Expedition when local Stone/Clay missing", T1_F13_01),
                new E2ETestCase("T1-F13-02", 1, "F13", "Automatic mode avoids distant expedition when abundant local material exists", T1_F13_02),
                new E2ETestCase("T1-F13-03", 1, "F13", "Automatic mode never extracts from an undiscovered distant source", T1_F13_03),
                new E2ETestCase("T1-F13-04", 1, "F13", "Automatic mode does not starve survival meals or Protected clothing for expedition", T1_F13_04),
                new E2ETestCase("T1-F13-05", 1, "F13", "Off mode executes zero expeditions despite shortfall and discovered distant source", T1_F13_05),

                // F14 — Hover & Inspection Surfaces (TileDetails / HoverDetails)
                new E2ETestCase("T1-F14-01", 1, "F14", "TileDetails.IsRemembered true for explored unseen tiles and false for fog", T1_F14_01),
                new E2ETestCase("T1-F14-02", 1, "F14", "TileDetails.DescribeRemembered renders discovered material band without live stock", T1_F14_02),
                new E2ETestCase("T1-F14-03", 1, "F14", "TileDetails.DescribeRemembered renders dated SurveyMemory snapshot summary", T1_F14_03),
                new E2ETestCase("T1-F14-04", 1, "F14", "TileDetails.Describe renders QUEUED line for OrderKind.Prospect", T1_F14_04),
                new E2ETestCase("T1-F14-05", 1, "F14", "TileDetails.Describe shows discovered visible materials without leaking deep/unseen", T1_F14_05),

                // F15 — Rollout Parity, Determinism & End-to-End Readiness
                new E2ETestCase("T1-F15-01", 1, "F15", "Multi-turn enabled world passes TurnResolver.Invariants with zero rejected AI orders", T1_F15_01),
                new E2ETestCase("T1-F15-02", 1, "F15", "Scalar vs 4-worker reversed PhaseExecution yields identical Fingerprint", T1_F15_02),
                new E2ETestCase("T1-F15-03", 1, "F15", "Save/load mid-run continuation yields identical Fingerprint to uninterrupted run", T1_F15_03),
                new E2ETestCase("T1-F15-04", 1, "F15", "TurnPlanner.Draft -> Prepare(draft) -> Resolve matches direct Prepare -> Resolve", T1_F15_04),
                new E2ETestCase("T1-F15-05", 1, "F15", "All 3 shipped profiles generate valid worlds passing TurnResolver.Invariants", T1_F15_05)
            };
        }

        private static void AssertPlanDefaults(ExpeditionSettings s, string context)
        {
            Assert.NotNull(s, context + ": ExpeditionSettings must not be null.");
            Assert.Equal(s.ProspectRadius, 1, context + ": ProspectRadius");
            Assert.NearAbs(s.SurveyMemoryYears, 100.0, 1e-9, context + ": SurveyMemoryYears");
            Assert.Equal(s.MaxSurveyEntriesPerSociety, 256, context + ": MaxSurveyEntriesPerSociety");
            Assert.Equal(s.BaseExpeditionRange, 4, context + ": BaseExpeditionRange");
            Assert.Equal(s.PotteryRangeBonus, 2, context + ": PotteryRangeBonus");
            Assert.Equal(s.HardMaxRange, 8, context + ": HardMaxRange");
            Assert.NearAbs(s.TravelDaysPerHex, 4.0, 1e-9, context + ": TravelDaysPerHex");
            Assert.NearAbs(s.RuggednessTravelScale, 0.5, 1e-9, context + ": RuggednessTravelScale");
            Assert.NearAbs(s.TripCycleDays, 91.25, 1e-9, context + ": TripCycleDays");
            Assert.NearAbs(s.BaseHaulPerWorkerYear, 8.0, 1e-9, context + ": BaseHaulPerWorkerYear");
            Assert.NearAbs(s.LossPerExtraHex, 0.08, 1e-9, context + ": LossPerExtraHex");
            Assert.NearAbs(s.MaxTransitLoss, 0.60, 1e-9, context + ": MaxTransitLoss");
            Assert.NearAbs(s.PotteryCarryBonus, 0.50, 1e-9, context + ": PotteryCarryBonus");
            Assert.NearAbs(s.PotsPerResident, 0.10, 1e-9, context + ": PotsPerResident");
            Assert.NearAbs(s.ExtraProvisionFoodPerWorkerYear, 0.15, 1e-9, context + ": ExtraProvisionFoodPerWorkerYear");
            Assert.NearAbs(s.MaxExpeditionCrewFraction, 0.25, 1e-9, context + ": MaxExpeditionCrewFraction");
            Assert.NearAbs(s.ExpeditionHazardRatePerYear, 0.0, 1e-9, context + ": ExpeditionHazardRatePerYear");
            Assert.NearAbs(s.ScoutUrgencyThreshold, 0.25, 1e-9, context + ": ScoutUrgencyThreshold");
            s.Validate();
        }

        // ==================== F01 ====================

        private static void T1_F01_01()
        {
            var s = new ExpeditionSettings();
            AssertPlanDefaults(s, "new ExpeditionSettings()");
        }

        private static void T1_F01_02()
        {
            var cfg = ConfigLoader.LoadProfile("OpeningConfig.json");
            Assert.Null(cfg.Expeditions, "OpeningConfig.json must keep Expeditions == null.");
            var w = WorldFixtures.CreateEmptyWorld(cfg, 101);
            WorldFixtures.AddPaleolithicCamp(w, 0, w.Map.At(4, 4));
            WorldFixtures.ValidateWorld(w);
            Assert.False(ExpeditionEconomy.Enabled(w), "ExpeditionEconomy.Enabled must be false when Expeditions == null.");
            Assert.Equal(ExpeditionEconomy.MaxCrewPercent(w), 0, "MaxCrewPercent must be 0 when disabled.");
        }

        private static void T1_F01_03()
        {
            var cfg = ConfigLoader.LoadProfile("CivicGovernanceOpeningConfig.json");
            AssertPlanDefaults(cfg.Expeditions, "CivicGovernanceOpeningConfig.json");
        }

        private static void T1_F01_04()
        {
            var cfg = ConfigLoader.LoadProfile("AnnualLandFoodOpeningConfig.json");
            AssertPlanDefaults(cfg.Expeditions, "AnnualLandFoodOpeningConfig.json");
        }

        private static void T1_F01_05()
        {
            var w1 = WorldFixtures.BuildCompactGeneratedWorld("OpeningConfig.json", seed: 19, width: 32, height: 18, players: 2);
            var w2 = SaveRoundTrip.Clone(w1);
            Assert.Null(w1.Config.Expeditions, "OpeningConfig world must have Expeditions == null.");
            Assert.False(ExpeditionEconomy.Enabled(w1), "ExpeditionEconomy.Enabled must be false.");

            TurnRecord r1 = null, r2 = null;
            for (int t = 0; t < 2; t++)
            {
                r1 = WorldFixtures.StepAiTurn(w1);
                r2 = WorldFixtures.StepAiTurn(w2);
                Assert.True(r1.ExpeditionReports == null || r1.ExpeditionReports.Count == 0, "Disabled world must emit zero ExpeditionReports.");
            }
            Assert.Equal(SaveCodec.Fingerprint(w1), SaveCodec.Fingerprint(w2), "Disabled replay fingerprints must match bit-for-bit.");
            Assert.Equal(r1.Growth, r2.Growth, "Turn growth must match.");
            Assert.Equal(r1.Deaths, r2.Deaths, "Turn deaths must match.");
        }

        // ==================== F02 ====================

        private static void T1_F02_01()
        {
            var cfg = WorldFixtures.BaseConfig(expeditionsEnabled: true);
            cfg.Expeditions = new ExpeditionSettings
            {
                ProspectRadius = 2,
                SurveyMemoryYears = 140.5,
                MaxSurveyEntriesPerSociety = 128,
                BaseExpeditionRange = 3,
                PotteryRangeBonus = 3,
                HardMaxRange = 10,
                TravelDaysPerHex = 5.25,
                RuggednessTravelScale = 0.75,
                TripCycleDays = 120.0,
                BaseHaulPerWorkerYear = 6.5,
                LossPerExtraHex = 0.11,
                MaxTransitLoss = 0.55,
                PotteryCarryBonus = 0.65,
                PotsPerResident = 0.15,
                ExtraProvisionFoodPerWorkerYear = 0.22,
                MaxExpeditionCrewFraction = 0.30,
                ExpeditionHazardRatePerYear = 0.03,
                ScoutUrgencyThreshold = 0.35
            };
            cfg.Validate();
            var w = WorldFixtures.CreateEmptyWorld(cfg, 201);
            WorldFixtures.AddVillage(w, 0, w.Map.At(6, 6));
            WorldFixtures.ValidateWorld(w);

            string fpBefore = SaveCodec.Fingerprint(w);
            var loaded = SaveRoundTrip.Clone(w);
            string fpAfter = SaveCodec.Fingerprint(loaded);

            Assert.Equal(fpAfter, fpBefore, "Fingerprint must survive save/load round-trip.");
            var e = loaded.Config.Expeditions;
            Assert.NotNull(e, "Loaded Expeditions must not be null.");
            Assert.Equal(e.ProspectRadius, 2, "ProspectRadius");
            Assert.NearAbs(e.SurveyMemoryYears, 140.5, 1e-9, "SurveyMemoryYears");
            Assert.Equal(e.MaxSurveyEntriesPerSociety, 128, "MaxSurveyEntriesPerSociety");
            Assert.Equal(e.BaseExpeditionRange, 3, "BaseExpeditionRange");
            Assert.Equal(e.PotteryRangeBonus, 3, "PotteryRangeBonus");
            Assert.Equal(e.HardMaxRange, 10, "HardMaxRange");
            Assert.NearAbs(e.TravelDaysPerHex, 5.25, 1e-9, "TravelDaysPerHex");
            Assert.NearAbs(e.RuggednessTravelScale, 0.75, 1e-9, "RuggednessTravelScale");
            Assert.NearAbs(e.TripCycleDays, 120.0, 1e-9, "TripCycleDays");
            Assert.NearAbs(e.BaseHaulPerWorkerYear, 6.5, 1e-9, "BaseHaulPerWorkerYear");
            Assert.NearAbs(e.LossPerExtraHex, 0.11, 1e-9, "LossPerExtraHex");
            Assert.NearAbs(e.MaxTransitLoss, 0.55, 1e-9, "MaxTransitLoss");
            Assert.NearAbs(e.PotteryCarryBonus, 0.65, 1e-9, "PotteryCarryBonus");
            Assert.NearAbs(e.PotsPerResident, 0.15, 1e-9, "PotsPerResident");
            Assert.NearAbs(e.ExtraProvisionFoodPerWorkerYear, 0.22, 1e-9, "ExtraProvisionFoodPerWorkerYear");
            Assert.NearAbs(e.MaxExpeditionCrewFraction, 0.30, 1e-9, "MaxExpeditionCrewFraction");
            Assert.NearAbs(e.ExpeditionHazardRatePerYear, 0.03, 1e-9, "ExpeditionHazardRatePerYear");
            Assert.NearAbs(e.ScoutUrgencyThreshold, 0.35, 1e-9, "ScoutUrgencyThreshold");
        }

        private static void T1_F02_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out int clayTile, discoverDistant: false);
            WorldFixtures.AddKnowledge(w, camp.People, stoneTile, MaterialId.Stone, observedBand: 4, discoveredDays: 365.0, surveyedDays: 1460.0);
            WorldFixtures.AddKnowledge(w, camp.People, clayTile, MaterialId.Clay, observedBand: 2, discoveredDays: 730.0, surveyedDays: 2190.0);
            WorldFixtures.ValidateWorld(w);

            var loaded = SaveRoundTrip.Clone(w);
            Assert.Equal(loaded.MaterialKnowledge.Count, 2, "Loaded MaterialKnowledge count must be 2.");
            var mkStone = loaded.MaterialKnowledge.First(k => k.Tile == stoneTile && k.Material == MaterialId.Stone);
            Assert.Equal(mkStone.ObservedBand, 4, "Stone ObservedBand");
            Assert.NearAbs(mkStone.DiscoveredDays, 365.0, 1e-9, "Stone DiscoveredDays");
            Assert.NearAbs(mkStone.SurveyedDays, 1460.0, 1e-9, "Stone SurveyedDays");
            Assert.Equal(ExpeditionEconomy.ResolveMaterial(mkStone), MaterialId.Stone, "ResolvedMaterial Stone");

            var mkClay = loaded.MaterialKnowledge.First(k => k.Tile == clayTile && k.Material == MaterialId.Clay);
            Assert.Equal(mkClay.ObservedBand, 2, "Clay ObservedBand");
            Assert.NearAbs(mkClay.DiscoveredDays, 730.0, 1e-9, "Clay DiscoveredDays");
            Assert.NearAbs(mkClay.SurveyedDays, 2190.0, 1e-9, "Clay SurveyedDays");
        }

        private static void T1_F02_03()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _);
            camp.ExpeditionPolicy = new ExpeditionPolicy
            {
                Mode = ExpeditionMode.Target,
                TargetTile = stoneTile,
                TargetMaterial = MaterialId.Stone,
                MaxCrewPercent = 18,
                AllowScouting = false
            };
            camp.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot
                {
                    Tile = stoneTile,
                    SurveyedDays = 7300.0,
                    FreshwaterSource = FreshwaterSource.River,
                    FreshwaterBand = 3,
                    PastureForageBand = 4,
                    WildHerdSpecies = "antelope",
                    WildHerdBand = 2,
                    SiteSupportBand = 3,
                    HasObservedClaim = true
                }
            };
            WorldFixtures.ValidateWorld(w);

            var loaded = SaveRoundTrip.Clone(w);
            var lc = loaded.Camps[0];
            Assert.NotNull(lc.ExpeditionPolicy, "Loaded ExpeditionPolicy must not be null.");
            Assert.Equal(lc.ExpeditionPolicy.Mode, ExpeditionMode.Target, "Mode");
            Assert.Equal(lc.ExpeditionPolicy.TargetTile, stoneTile, "TargetTile");
            Assert.Equal(lc.ExpeditionPolicy.TargetMaterial, MaterialId.Stone, "TargetMaterial");
            Assert.Equal(lc.ExpeditionPolicy.MaxCrewPercent, 18, "MaxCrewPercent");
            Assert.False(lc.ExpeditionPolicy.AllowScouting, "AllowScouting");

            Assert.NotNull(lc.People.SurveyMemory, "Loaded SurveyMemory must not be null.");
            Assert.Equal(lc.People.SurveyMemory.Count, 1, "SurveyMemory count");
            var snap = lc.People.SurveyMemory[0];
            Assert.Equal(snap.Tile, stoneTile, "Snapshot Tile");
            Assert.NearAbs(snap.SurveyedDays, 7300.0, 1e-9, "Snapshot SurveyedDays");
            Assert.Equal(snap.FreshwaterSource, FreshwaterSource.River, "Snapshot FreshwaterSource");
            Assert.Equal(snap.FreshwaterBand, 3, "Snapshot FreshwaterBand");
            Assert.Equal(snap.PastureForageBand, 4, "Snapshot PastureForageBand");
            Assert.Equal(snap.WildHerdSpecies, "antelope", "Snapshot WildHerdSpecies");
            Assert.Equal(snap.WildHerdBand, 2, "Snapshot WildHerdBand");
            Assert.Equal(snap.SiteSupportBand, 3, "Snapshot SiteSupportBand");
            Assert.True(snap.HasObservedClaim, "Snapshot HasObservedClaim");
        }

        private static void T1_F02_04()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _);
            var hunter = WorldFixtures.AddHunter(w, camp, w.Map.At(9, 8), 20,
                objective: ScoutObjective.MaterialSearch, scoutTargetTile: stoneTile, scoutHomeReturn: true);
            w.History.Add(new TurnRecord
            {
                Turn = 1,
                Seed = w.Seed,
                StartDays = 0,
                Duration = w.Config.TurnDays,
                ExpeditionReports = new List<ExpeditionReport>
                {
                    new ExpeditionReport
                    {
                        Camp = camp.Id,
                        Source = WorldFixtures.SurfaceSourceId(stoneTile, MaterialId.Stone),
                        Tile = stoneTile,
                        Material = MaterialId.Stone,
                        Distance = 3,
                        EffectiveDistance = 3.4,
                        Crew = 16,
                        Status = "Completed",
                        Reason = "Delivered",
                        RequestedGross = 120.0,
                        RealizedGross = 110.0,
                        Delivered = 92.4,
                        TransitLoss = 17.6,
                        ProvisionFood = 144.0,
                        RefundedFood = 12.0,
                        WorkFraction = 0.72,
                        HazardMortalityAdded = 0.002
                    }
                }
            });
            WorldFixtures.ValidateWorld(w);

            var loaded = SaveRoundTrip.Clone(w);
            var lh = loaded.Hunters.First(h => h.Id == hunter.Id);
            Assert.Equal(lh.ScoutObjective, ScoutObjective.MaterialSearch, "ScoutObjective");
            Assert.Equal(lh.ScoutTargetTile, stoneTile, "ScoutTargetTile");
            Assert.True(lh.ScoutHomeReturn, "ScoutHomeReturn");

            Assert.Equal(loaded.History.Count, 1, "History count");
            Assert.NotNull(loaded.History[0].ExpeditionReports, "ExpeditionReports");
            Assert.Equal(loaded.History[0].ExpeditionReports.Count, 1, "ExpeditionReports count");
            var rep = loaded.History[0].ExpeditionReports[0];
            Assert.Equal(rep.Camp, camp.Id, "Report Camp");
            Assert.Equal(rep.Tile, stoneTile, "Report Tile");
            Assert.Equal(rep.Material, MaterialId.Stone, "Report Material");
            Assert.Equal(rep.Crew, 16, "Report Crew");
            Assert.NearAbs(rep.Delivered, 92.4, 1e-9, "Report Delivered");
            Assert.NearAbs(rep.TransitLoss, 17.6, 1e-9, "Report TransitLoss");
            Assert.NearAbs(rep.ProvisionFood, 144.0, 1e-9, "Report ProvisionFood");
            Assert.NearAbs(rep.HazardMortalityAdded, 0.002, 1e-9, "Report HazardMortalityAdded");
        }

        private static void T1_F02_05()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out int clayTile, discoverDistant: false);
            WorldFixtures.AddKnowledge(w, camp.People, stoneTile, MaterialId.Stone, 4, 100, 200);
            WorldFixtures.AddKnowledge(w, camp.People, clayTile, MaterialId.Clay, 3, 150, 250);
            camp.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot { Tile = stoneTile, SurveyedDays = 200, FreshwaterBand = 2, PastureForageBand = 2, SiteSupportBand = 2 },
                new TileSurveySnapshot { Tile = clayTile, SurveyedDays = 300, FreshwaterBand = 3, PastureForageBand = 3, SiteSupportBand = 3 }
            };
            WorldFixtures.ValidateWorld(w);

            string fp1 = SaveCodec.Fingerprint(w);
            string lfp1 = SaveCodec.LegacyFingerprint(w);

            w.MaterialKnowledge.Reverse();
            camp.People.SurveyMemory.Reverse();
            string fp2 = SaveCodec.Fingerprint(w);
            string lfp2 = SaveCodec.LegacyFingerprint(w);
            Assert.Equal(fp2, fp1, "Reordering MaterialKnowledge/SurveyMemory must produce identical canonical Fingerprint.");
            Assert.Equal(lfp2, lfp1, "Reordering MaterialKnowledge/SurveyMemory must produce identical LegacyFingerprint.");

            // On a pre-overlay world (Resources == null), LegacyFingerprint equals Fingerprint exactly.
            w.Resources = null;
            Assert.Equal(SaveCodec.LegacyFingerprint(w), SaveCodec.Fingerprint(w),
                "Pre-overlay LegacyFingerprint must equal Fingerprint.");
        }

        // ==================== F03 ====================

        private static void T1_F03_01()
        {
            Assert.Equal(AgentObservation.SchemaVersion, 32, "AgentObservation.SchemaVersion must be 32.");
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _);
            var obs = WorldFixtures.Observe(w, camp.Player);
            string json = ObservationContract.Serialize(obs, camp.Mandate);
            var dto = ObservationContract.Deserialize(json);
            Assert.Equal(dto.Schema, 32, "Deserialized ObservationDto.Schema must be 32.");
            Assert.Equal(dto.Player, camp.Player, "Deserialized Player must match.");
        }

        private static void T1_F03_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 20, AllowScouting = true };
            camp.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot { Tile = stoneTile, SurveyedDays = 730.0, FreshwaterSource = FreshwaterSource.RainPool, FreshwaterBand = 2, PastureForageBand = 3, SiteSupportBand = 3 }
            };
            w.History.Add(new TurnRecord
            {
                Turn = 1,
                Seed = w.Seed,
                StartDays = 0,
                Duration = w.Config.TurnDays,
                ExpeditionReports = new List<ExpeditionReport>
                {
                    new ExpeditionReport { Camp = camp.Id, Source = WorldFixtures.SurfaceSourceId(stoneTile, MaterialId.Stone), Tile = stoneTile, Material = MaterialId.Stone, Distance = 3, EffectiveDistance = 3.0, Crew = 10, Status = "Completed", Delivered = 50.0 }
                }
            });
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player);
            Assert.True(obs.ExpeditionsEnabled, "obs.ExpeditionsEnabled must be true.");
            Assert.AtLeast(obs.DiscoveredDistantSources.Length, 2, "DiscoveredDistantSources should include both discovered distant sites.");
            Assert.Equal(obs.SurveyedTiles.Length, 1, "SurveyedTiles should contain the 1 survey snapshot.");
            var s = obs.Settlements.First(x => x.Id == camp.Id);
            Assert.True(s.ExpeditionEnabled, "SettlementObservation.ExpeditionEnabled must be true.");
            Assert.Equal(s.MaxExpeditionCrewPercent, 25, "MaxExpeditionCrewPercent default should be 25.");
            Assert.NotNull(s.ExpeditionPolicy, "SettlementObservation.ExpeditionPolicy must be populated.");
            Assert.Equal(s.ExpeditionPolicy.MaxCrewPercent, 20, "ExpeditionPolicy.MaxCrewPercent");
            Assert.AtLeast(s.ExpeditionSites.Length, 1, "ExpeditionSites must list known in-range sites.");
            Assert.NotNull(s.InformationNeeds, "InformationNeeds must be non-null array.");
            Assert.Equal(s.ExpeditionReports.Length, 1, "ExpeditionReports should surface prior turn report.");

            var dto = ObservationContract.Deserialize(ObservationContract.Serialize(obs, camp.Mandate));
            Assert.True(dto.ExpeditionsEnabled, "dto.ExpeditionsEnabled");
            Assert.Equal(dto.SurveyedTiles.Length, 1, "dto.SurveyedTiles");
            Assert.AtLeast(dto.DiscoveredDistantSources.Length, 2, "dto.DiscoveredDistantSources");
            Assert.Equal(dto.Settlements[0].ExpeditionReports.Length, 1, "dto.Settlements[0].ExpeditionReports");
        }

        private static void T1_F03_03()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _);
            var h = WorldFixtures.AddHunter(w, camp, w.Map.At(9, 8), 20,
                objective: ScoutObjective.WaterSearch, scoutTargetTile: stoneTile, scoutHomeReturn: true);
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player);
            var u = obs.Hunters.First(x => x.Id == h.Id);
            Assert.Equal(u.ScoutObjective, ScoutObjective.WaterSearch, "UnitObservation.ScoutObjective");
            Assert.Equal(u.ScoutTargetTile, stoneTile, "UnitObservation.ScoutTargetTile");
            Assert.True(u.ScoutHomeReturn, "UnitObservation.ScoutHomeReturn");

            var dto = ObservationContract.Deserialize(ObservationContract.Serialize(obs, camp.Mandate));
            var du = dto.Hunters.First(x => x.Id == h.Id);
            Assert.Equal(du.ScoutObjective, ScoutObjective.WaterSearch, "ObservedUnitDto.ScoutObjective");
            Assert.Equal(du.ScoutTargetTile, stoneTile, "ObservedUnitDto.ScoutTargetTile");
            Assert.True(du.ScoutHomeReturn, "ObservedUnitDto.ScoutHomeReturn");
        }

        private static void T1_F03_04()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 4, exploreDistant: true, discoverDistant: false);
            double uniqueStock = 13579.0;
            WorldFixtures.SetSurfaceAccessible(w, stoneTile, MaterialId.Stone, uniqueStock);
            WorldFixtures.AddKnowledge(w, camp.People, stoneTile, MaterialId.Stone, observedBand: 3, discoveredDays: 100.0, surveyedDays: 500.0);
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player);
            Assert.False(obs.Tiles.ContainsKey(stoneTile), "Distant tile at d=4 must be outside live vision.");
            var dm = obs.DiscoveredDistantSources.First(d => d.Tile == stoneTile && d.Material == MaterialId.Stone);
            Assert.Equal(dm.ObservedBand, 3, "ObservedBand must equal dated survey band.");
            Assert.NearAbs(dm.SurveyedDays, 500.0, 1e-9, "SurveyedDays must equal dated survey timestamp.");

            string json = ObservationContract.Serialize(obs, camp.Mandate);
            double actualAccessible = w.Resources.SurfaceAccessible(stoneTile, MaterialId.Stone);
            Assert.False(ObservationInspector.ContainsExactNumber(json, actualAccessible, 1e-6),
                "Observation JSON must never leak live unseen stock quantity.");
        }

        private static void T1_F03_05()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 2, expeditionsEnabled: true);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 305);
            WorldFixtures.CreateResourceState(w);
            int p0Tile = w.Map.At(4, 4);
            int p1Tile = w.Map.At(7, 4);
            int distantTile = w.Map.At(4, 7);
            WorldFixtures.SetSurfaceAccessible(w, distantTile, MaterialId.Stone, 4000.0);

            var c0 = WorldFixtures.AddVillage(w, 0, p0Tile, exploreRadius: 4);
            var c1 = WorldFixtures.AddVillage(w, 1, p1Tile, exploreRadius: 4);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = distantTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 17, AllowScouting = false };
            WorldFixtures.AddKnowledge(w, c0.People, distantTile, MaterialId.Stone, observedBand: 4);
            c0.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot { Tile = distantTile, SurveyedDays = 365.0, FreshwaterBand = 3, PastureForageBand = 3, SiteSupportBand = 4 }
            };
            var h0 = WorldFixtures.AddHunter(w, c0, w.Map.At(6, 4), 20, objective: ScoutObjective.MaterialSearch, scoutTargetTile: distantTile, scoutHomeReturn: true);
            w.History.Add(new TurnRecord
            {
                Turn = 1,
                Seed = w.Seed,
                StartDays = 0,
                Duration = w.Config.TurnDays,
                ExpeditionReports = new List<ExpeditionReport>
                {
                    new ExpeditionReport { Camp = c0.Id, Source = WorldFixtures.SurfaceSourceId(distantTile, MaterialId.Stone), Tile = distantTile, Material = MaterialId.Stone, Distance = 3, Crew = 12, Status = "Completed", Delivered = 77.7 }
                }
            });
            WorldFixtures.ValidateWorld(w);

            var obs1 = WorldFixtures.Observe(w, c1.Player);
            Assert.Equal(obs1.DiscoveredDistantSources.Length, 0, "Foreign player must not see rival DiscoveredDistantSources.");
            Assert.Equal(obs1.SurveyedTiles.Length, 0, "Foreign player must not see rival SurveyedTiles.");
            var fh = obs1.ForeignHunters.FirstOrDefault(x => x.Id == h0.Id);
            Assert.NotNull(fh, "Rival hunter within vision should appear in ForeignHunters.");
            Assert.Equal(fh.ScoutObjective, ScoutObjective.None, "ForeignHunter ScoutObjective must be redacted.");
            Assert.Equal(fh.ScoutTargetTile, -1, "ForeignHunter ScoutTargetTile must be redacted to -1.");
            Assert.False(fh.ScoutHomeReturn, "ForeignHunter ScoutHomeReturn must be redacted to false.");
            foreach (var s1 in obs1.Settlements)
                Assert.True(s1.ExpeditionReports.All(r => r.Camp != c0.Id), "Rival ExpeditionReports must never appear in foreign player's settlements.");

            string json1 = ObservationContract.Serialize(obs1, c1.Mandate);
            Assert.False(ObservationInspector.ContainsExactNumber(json1, 77.7, 1e-6), "Foreign observation JSON must not leak rival expedition delivery.");
        }

        // ==================== F04 ====================

        private static void T1_F04_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _);
            var h = WorldFixtures.AddHunter(w, camp, w.Map.At(9, 8), 20);
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player);
            var masks = LegalActions.Build(obs);
            var hMask = masks.First(m => m.Entity == h.Id);
            Assert.True(hMask.Actions.Any(a => a.Kind == OrderKind.Prospect && a.Destination == -1),
                "LegalActions must emit stationary OrderKind.Prospect for living Hunter.");
            Assert.True(hMask.Actions.Any(a => a.Kind == OrderKind.Prospect && a.Destination >= 0),
                "LegalActions must emit moving OrderKind.Prospect for living Hunter.");

            var stationary = new Order(OrderKind.Prospect, h.Id);
            Assert.Null(OrderRules.Validate(obs, stationary), "Stationary Prospect order must validate.");
            int dest = w.Map.Neighbors(h.Tile).First(n => w.Tiles[n].TraversableLand);
            var moving = new Order(OrderKind.Prospect, h.Id, destination: dest);
            Assert.Null(OrderRules.Validate(obs, moving), "Reachable moving Prospect order must validate.");
        }

        private static void T1_F04_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _);
            camp.ExpeditionPolicy = new ExpeditionPolicy
            {
                Mode = ExpeditionMode.Target,
                TargetTile = stoneTile,
                TargetMaterial = MaterialId.Stone,
                MaxCrewPercent = 14,
                AllowScouting = false
            };

            var intent = EconomicIntent.From(camp);
            Assert.NotNull(intent.Expedition, "EconomicIntent.From must copy ExpeditionPolicy.");
            Assert.Equal(intent.Expedition.Mode, ExpeditionMode.Target, "From Mode");
            Assert.Equal(intent.Expedition.TargetTile, stoneTile, "From TargetTile");
            Assert.Equal(intent.Expedition.TargetMaterial, MaterialId.Stone, "From TargetMaterial");
            Assert.Equal(intent.Expedition.MaxCrewPercent, 14, "From MaxCrewPercent");
            Assert.False(intent.Expedition.AllowScouting, "From AllowScouting");

            var copy = intent.Copy();
            copy.Expedition.MaxCrewPercent = 22;
            Assert.Equal(intent.Expedition.MaxCrewPercent, 14, "Copy must be detached from original.");

            EconomicIntents.Apply(camp, copy);
            Assert.Equal(camp.ExpeditionPolicy.MaxCrewPercent, 22, "Apply must write updated ExpeditionPolicy to Camp.");
        }

        private static void T1_F04_03()
        {
            var baseIntent = new EconomicIntent();
            baseIntent.Expedition = null;
            string sNull = baseIntent.Stamp;
            Assert.NotContains(sNull, "expedition=", "Stamp must omit expedition suffix when Expedition == null.");

            var p1 = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = true };
            var i1 = baseIntent.Copy(); i1.Expedition = p1.Copy();
            string st1 = i1.Stamp;
            Assert.NotEqual(st1, sNull, "Non-null Expedition must change Stamp.");

            var i2 = i1.Copy(); i2.Expedition.MaxCrewPercent = 15;
            Assert.NotEqual(i2.Stamp, st1, "Changing MaxCrewPercent must change Stamp.");

            var i3 = i1.Copy(); i3.Expedition.AllowScouting = false;
            Assert.NotEqual(i3.Stamp, st1, "Changing AllowScouting must change Stamp.");

            var i4 = i1.Copy(); i4.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 25, AllowScouting = true };
            Assert.NotEqual(i4.Stamp, st1, "Changing Mode must change Stamp.");

            var i5 = i1.Copy(); i5.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = 12, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = true };
            var i6 = i5.Copy(); i6.Expedition.TargetTile = 13;
            var i7 = i5.Copy(); i7.Expedition.TargetMaterial = MaterialId.Clay;
            Assert.NotEqual(i6.Stamp, i5.Stamp, "Changing TargetTile must change Stamp.");
            Assert.NotEqual(i7.Stamp, i5.Stamp, "Changing TargetMaterial must change Stamp.");
        }

        private static void T1_F04_04()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out int clayTile, distantHexOffset: 3);
            var obs = WorldFixtures.Observe(w, camp.Player);
            var settlement = obs.Settlements.First(s => s.Id == camp.Id);
            var constraints = EconomicIntents.Constraints(obs, settlement);

            Assert.True(constraints.ExpeditionEnabled, "Constraints.ExpeditionEnabled must be true.");
            Assert.Equal(constraints.MaxExpeditionCrewPercent, 25, "Constraints.MaxExpeditionCrewPercent must be 25.");
            Assert.True(constraints.ExpeditionSites.Any(s => s.Tile == stoneTile && s.Material == MaterialId.Stone),
                "Constraints.ExpeditionSites must include discovered distant Stone site.");
            Assert.True(constraints.ExpeditionSites.Any(s => s.Tile == clayTile && s.Material == MaterialId.Clay),
                "Constraints.ExpeditionSites must include discovered distant Clay site.");
        }

        private static void T1_F04_05()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _);
            var policies = new[]
            {
                new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 20, AllowScouting = true },
                new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 15, AllowScouting = false },
                new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 10, AllowScouting = false }
            };

            foreach (var pol in policies)
            {
                var obs = WorldFixtures.Observe(w, camp.Player);
                var order = WorldFixtures.EconomyOrder(camp, pol, automationTurns: -1);
                string err = OrderRules.Validate(obs, order);
                Assert.Null(err, $"OrderKind.Economy with Mode={pol.Mode} must validate (err={err}).");

                var orders = new Dictionary<int, List<Order>> { [camp.Player] = new List<Order> { order } };
                WorldFixtures.StepTurn(w, orders);
                Assert.NotNull(camp.ExpeditionPolicy, "Camp.ExpeditionPolicy must be set after turn.");
                Assert.Equal(camp.ExpeditionPolicy.Mode, pol.Mode, "Applied ExpeditionPolicy.Mode");
                Assert.Equal(camp.ExpeditionPolicy.MaxCrewPercent, pol.MaxCrewPercent, "Applied MaxCrewPercent");
                Assert.Equal(camp.ExpeditionPolicy.AllowScouting, pol.AllowScouting, "Applied AllowScouting");
            }
        }

        // ==================== F05 ====================

        private static void T1_F05_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, discoverDistant: false, startingStone: 0, startingClay: 0, startingTools: 0, startingPots: 0);
            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var s = obs.Settlements.First(x => x.Id == camp.Id);
            Assert.True(s.InformationNeeds != null && s.InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && (n.Material == MaterialId.Stone || n.Material == MaterialId.Clay) && n.Urgency > 0),
                "Village lacking local Stone/Clay for blocked production/upkeep must emit MaterialSearch with positive Urgency.");
        }

        private static void T1_F05_02()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 502);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            // Make all tiles within vision/explored barren low-forage desert so managed herd genuinely exceeds forage with no better known pasture.
            foreach (int t in w.Map.Radius(home, 3))
            {
                var dt = WorldFixtures.MakeFertileTile(t, cfg, moisture: 0.06f, temperature: 26.0f, waterSource: FreshwaterSource.River, maxFreshwater: 60.0f, env: EnvironmentKind.Desert, veg: VegetationTier.Low);
                for (int sIdx = 0; sIdx < 4; sIdx++)
                {
                    dt.Seasons[sIdx].MaxPotentialFood = 5.0f;
                    dt.Seasons[sIdx].MaxFood = 2.0f;
                    dt.Seasons[sIdx].BiomassRecoveryPerDay = 0.0001f;
                }
                dt.PotentialFood = 5.0;
                dt.Food = 2.0;
                w.Tiles[t] = dt;
            }
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Stone, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Clay, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 4000);

            var camp = WorldFixtures.AddVillage(w, 0, home, population: 250, stone: 300, clay: 300, wood: 300, pots: 50, tools: 80, exploreRadius: 2);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            camp.HerdTargetSet = true;
            camp.HerdTarget = 900;
            WorldFixtures.AddManagedHerd(w, camp, "goat", animals: 900);
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var s = obs.Settlements.First(x => x.Id == camp.Id);
            Assert.True(s.InformationNeeds != null && s.InformationNeeds.Any(n => n.Kind == InformationNeedKind.PastureSearch && n.Urgency > 0),
                "Village with overgrazed / forage-limited managed herds must emit PastureSearch.");
        }

        private static void T1_F05_03()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 503);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            foreach (int t in w.Map.Radius(home, 2))
                w.Tiles[t] = WorldFixtures.MakeFertileTile(t, cfg, moisture: 0.25f, temperature: 24.0f, waterSource: FreshwaterSource.None, maxFreshwater: 0.0f);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Stone, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Clay, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 4000);

            var camp = WorldFixtures.AddVillage(w, 0, home, population: 600, stone: 300, clay: 300, wood: 300, pots: 60, tools: 80, exploreRadius: 2);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w);
            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var s = obs.Settlements.First(x => x.Id == camp.Id);
            Assert.True(s.InformationNeeds != null && s.InformationNeeds.Any(n => n.Kind == InformationNeedKind.WaterSearch && n.Urgency > 0),
                "Village with drinking water deficit must emit WaterSearch.");
        }

        private static void T1_F05_04()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: true);
            cfg.FissionGainThreshold = 0.02;
            cfg.FissionGainEncourage = 0.01;
            var w = WorldFixtures.CreateEmptyWorld(cfg, 504);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Stone, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Clay, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 4000);
            // Surround outside radius 1 with arid desert so there is no cached valid FissionDestination.
            for (int i = 0; i < w.Tiles.Length; i++)
                if (w.Map.Distance(home, i) > 1) w.Tiles[i] = WorldFixtures.MakeAridTile(i, cfg);

            var camp = WorldFixtures.AddVillage(w, 0, home, population: 750, stone: 300, clay: 300, wood: 300, pots: 80, tools: 100, housingCoverage: 0.3, exploreRadius: 2);
            camp.FissionPolicy = FissionPolicy.Encourage;
            camp.FissionEligibleTurn = 1;
            camp.FissionDestination = null;
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var s = obs.Settlements.First(x => x.Id == camp.Id);
            Assert.True(s.InformationNeeds != null && s.InformationNeeds.Any(n => n.Kind == InformationNeedKind.SettlementSiteSearch && n.Urgency > 0),
                "Crowded/fission-pushed village without valid FissionDestination must emit SettlementSiteSearch.");
        }

        private static void T1_F05_05()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, trade: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 505);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Stone, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Clay, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 4000);
            var camp = WorldFixtures.AddVillage(w, 0, home, population: 300, stone: 300, clay: 300, wood: 300, pots: 50, tools: 80, exploreRadius: 2);
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var s = obs.Settlements.First(x => x.Id == camp.Id);
            Assert.True(s.InformationNeeds != null && s.InformationNeeds.Any(n => n.Kind == InformationNeedKind.ContactRouteSearch && n.Urgency > 0),
                "Isolated post-breakthrough village with zero known partners must emit ContactRouteSearch.");
        }

        // ==================== F06 ====================

        private static void T1_F06_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 4, exploreDistant: true, discoverDistant: false);
            int adjTile = w.Map.Neighbors(stoneTile).First(n => w.Tiles[n].TraversableLand && w.Map.Distance(camp.Tile, n) >= 3);
            WorldFixtures.SetSurfaceAccessible(w, adjTile, MaterialId.Clay, 3000.0);
            var h = WorldFixtures.AddHunter(w, camp, stoneTile, 20);
            WorldFixtures.ValidateWorld(w);

            var orders = new Dictionary<int, List<Order>> { [camp.Player] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } };
            WorldFixtures.StepTurn(w, orders);

            var rad = w.Map.Radius(stoneTile, 1).Where(t => w.Tiles[t].TraversableLand).ToList();
            Assert.NotNull(camp.People.SurveyMemory, "SurveyMemory must be populated after Prospect.");
            foreach (int t in rad)
                Assert.True(camp.People.SurveyMemory.Any(s => s.Tile == t), $"Prospect radius-1 tile {t} must be in SurveyMemory.");
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone),
                "Stone on center tile must be discovered.");
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == adjTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Clay),
                "Clay on adjacent radius-1 tile must be discovered by active Prospect.");
        }

        private static void T1_F06_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 4, exploreDistant: true, discoverDistant: false);
            int startTile = w.Map.At(10, 8);
            int destTile = stoneTile; // distance 2 from startTile (10,8)->(12,8)
            int farAdj = w.Map.At(13, 8); // distance 1 from destTile, distance 3 from startTile
            WorldFixtures.SetSurfaceAccessible(w, farAdj, MaterialId.Clay, 3000.0);
            WorldFixtures.ExploreRadius(w, camp, 6);
            var h = WorldFixtures.AddHunter(w, camp, startTile, 20);
            WorldFixtures.ValidateWorld(w);

            var orders = new Dictionary<int, List<Order>>
            {
                [camp.Player] = new List<Order> { new Order(OrderKind.Prospect, h.Id, destination: destTile) }
            };
            WorldFixtures.StepTurn(w, orders);

            Assert.Equal(h.Tile, destTile, "Hunter must move to Destination before prospecting.");
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == farAdj && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Clay),
                "Moving Prospect must survey radius-1 around destination tile.");
        }

        private static void T1_F06_03()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 4, exploreDistant: true, discoverDistant: false);
            int startTile = w.Map.At(10, 8);
            int destTile = stoneTile; // (12,8)
            int adjOnly = w.Map.At(13, 8); // adjacent to destTile, NOT stepped on
            WorldFixtures.SetSurfaceAccessible(w, adjOnly, MaterialId.Clay, 3000.0);
            WorldFixtures.ExploreRadius(w, camp, 6);
            var h = WorldFixtures.AddHunter(w, camp, startTile, 20);
            WorldFixtures.ValidateWorld(w);

            var orders = new Dictionary<int, List<Order>>
            {
                [camp.Player] = new List<Order> { new Order(OrderKind.Move, h.Id, destination: destTile) }
            };
            WorldFixtures.StepTurn(w, orders);

            Assert.Equal(h.Tile, destTile, "Hunter must move to destTile.");
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == destTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone),
                "Passive move survey must discover material on hunter.Tile (radius 0).");
            Assert.False(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == adjOnly && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Clay),
                "Passive move without OrderKind.Prospect must NOT discover adjacent radius-1 tiles.");
        }

        private static void T1_F06_04()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false);
            var herd = WorldFixtures.AddWildHerd(w, stoneTile, "antelope", animals: 50);
            var h = WorldFixtures.AddHunter(w, camp, stoneTile, 25);
            WorldFixtures.ValidateWorld(w);

            var orders = new Dictionary<int, List<Order>> { [camp.Player] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } };
            var rec = WorldFixtures.StepTurn(w, orders);

            bool anyHunt = rec.Transfers != null && rec.Transfers.Any(t => t.Entity == h.Id && t.Kind == "hunt" && t.Food > 0);
            Assert.False(anyHunt, "OrderKind.Prospect on a wild herd tile must not produce hunt harvest.");
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone),
                "OrderKind.Prospect on a wild herd tile must still discover Stone.");
            Assert.NotNull(herd, "Herd reference retained.");
        }

        private static void T1_F06_05()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 605);
            WorldFixtures.CreateResourceState(w);
            var camp = WorldFixtures.AddVillage(w, 0, w.Map.At(8, 8), population: 200);
            var scout = WorldFixtures.AddHunter(w, camp, w.Map.At(11, 8), 20, objective: ScoutObjective.MaterialSearch, scoutTargetTile: w.Map.At(13, 8));
            var normal = WorldFixtures.AddHunter(w, camp, w.Map.At(6, 8), 20, objective: ScoutObjective.None);
            WorldFixtures.ValidateWorld(w);

            int marked = EconomicTransition.Begin(w, camp.People);
            Assert.False(scout.EconomicTransitionRecall, "Active scouting Hunter must NOT be tagged with EconomicTransitionRecall.");
            Assert.True(normal.EconomicTransitionRecall, "Non-scouting Hunter should still be tagged with EconomicTransitionRecall.");
            Assert.Equal(marked, 1, "Only the 1 non-scouting Hunter should be marked.");
        }

        // ==================== F07 ====================

        private static void T1_F07_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 4, exploreDistant: true, discoverDistant: false);
            int clayTile = w.Map.At(13, 8);
            int woodTile = w.Map.At(12, 9);
            WorldFixtures.SetSurfaceAccessible(w, clayTile, MaterialId.Clay, 4000.0);
            WorldFixtures.SetSurfaceAccessible(w, woodTile, MaterialId.Wood, 4000.0);
            var h = WorldFixtures.AddHunter(w, camp, stoneTile, 20);
            WorldFixtures.ValidateWorld(w);

            var orders = new Dictionary<int, List<Order>> { [camp.Player] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } };
            WorldFixtures.StepTurn(w, orders);

            var stoneK = w.MaterialKnowledge.FirstOrDefault(k => k.Society == camp.SocietyId && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone);
            var clayK = w.MaterialKnowledge.FirstOrDefault(k => k.Society == camp.SocietyId && k.Tile == clayTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Clay);
            var woodK = w.MaterialKnowledge.FirstOrDefault(k => k.Society == camp.SocietyId && k.Tile == woodTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Wood);
            Assert.NotNull(stoneK, "Stone must be discovered.");
            Assert.NotNull(clayK, "Clay must be discovered.");
            Assert.NotNull(woodK, "Wood must be discovered.");
            Assert.True(stoneK.ObservedBand > 0 && stoneK.DiscoveredDays > 0 && stoneK.SurveyedDays == stoneK.DiscoveredDays,
                "Discovered Stone must record positive ObservedBand, DiscoveredDays, and matching SurveyedDays.");
        }

        private static void T1_F07_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 4, exploreDistant: true, discoverDistant: false);
            w.Config.Expeditions.SurveyMemoryYears = 25.0; // expire surveys quickly
            var h = WorldFixtures.AddHunter(w, camp, stoneTile, 20);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            WorldFixtures.ValidateWorld(w);

            // Turn 1: prospect then return hunter to camp and step 6 turns (120 years > 25 year SurveyMemoryYears)
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [camp.Player] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == stoneTile), "Initial Stone discovery must exist.");

            w.Hunters.Clear();
            for (int t = 0; t < 6; t++) WorldFixtures.StepTurn(w);

            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone),
                "MaterialKnowledge must persist permanently across many turns beyond survey expiry.");
        }

        private static void T1_F07_03()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 4, exploreDistant: true, discoverDistant: false);
            var h = WorldFixtures.AddHunter(w, camp, stoneTile, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [camp.Player] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            var first = w.MaterialKnowledge.FirstOrDefault(k => k.Society == camp.SocietyId && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone);
            Assert.NotNull(first, "First prospect must discover Stone.");
            double origDiscovered = first.DiscoveredDays;
            double firstSurveyed = first.SurveyedDays;
            int firstBand = first.ObservedBand;

            // Deplete surface stock drastically and re-prospect on next turn
            WorldFixtures.SetSurfaceAccessible(w, stoneTile, MaterialId.Stone, 50.0);
            h.CarriedFood = Supply.Capacity(w, h);
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [camp.Player] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });

            var refreshed = w.MaterialKnowledge.First(k => k.Society == camp.SocietyId && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone);
            Assert.NearAbs(refreshed.DiscoveredDays, origDiscovered, 1e-9, "Re-prospecting must preserve original DiscoveredDays.");
            Assert.Greater(refreshed.SurveyedDays, firstSurveyed, "Re-prospecting must advance SurveyedDays.");
            Assert.Less(refreshed.ObservedBand, firstBand, "Re-prospecting depleted Stone (5000 -> 50) must lower ObservedBand.");
        }

        private static void T1_F07_04()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int copperTile, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false, distantStoneAccessible: 0, distantClayAccessible: 0);
            WorldFixtures.AddTech(camp.People, NeolithicTech.CopperWorking);
            WorldFixtures.AddDepositBody(w, id: 7004, tile: copperTile, material: MaterialId.Copper, quantity: 4000.0, exposure: 10000, burial: BurialDepth.Shallow);
            var h = WorldFixtures.AddHunter(w, camp, copperTile, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [camp.Player] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });

            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == copperTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Copper),
                "Exposed shallow Copper must be discovered when Society has CopperWorking.");
        }

        private static void T1_F07_05()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out int clayTile, distantHexOffset: 3);
            int copperTile = w.Map.At(8, 5); // distance 3
            WorldFixtures.AddTech(camp.People, NeolithicTech.CopperWorking);
            WorldFixtures.AddDepositBody(w, id: 7005, tile: copperTile, material: MaterialId.Copper, quantity: 3000.0, exposure: 10000, burial: BurialDepth.Shallow);
            WorldFixtures.AddKnowledge(w, camp.People, copperTile, MaterialId.Copper, observedBand: 4, source: "deposit:7005:" + copperTile + ":" + (int)MaterialId.Copper);
            WorldFixtures.ValidateWorld(w);

            var known = ExpeditionEconomy.KnownSites(w, camp);
            var legal = ExpeditionEconomy.LegalSites(w, camp);
            Assert.True(known.Any(s => s.Tile == stoneTile && s.Material == MaterialId.Stone), "KnownSites must include Stone.");
            Assert.True(known.Any(s => s.Tile == clayTile && s.Material == MaterialId.Clay), "KnownSites must include Clay.");
            Assert.False(known.Any(s => s.Material == MaterialId.Copper), "KnownSites must exclude Copper.");
            Assert.False(legal.Any(s => s.Material == MaterialId.Copper), "LegalSites must exclude Copper.");
        }

        // ==================== F08 ====================

        private static void T1_F08_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int targetTile, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false);
            w.Tiles[targetTile] = WorldFixtures.MakeFertileTile(targetTile, w.Config, moisture: 0.7f, waterSource: FreshwaterSource.River, maxFreshwater: 50.0f);
            var h = WorldFixtures.AddHunter(w, camp, targetTile, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [camp.Player] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            var snap = camp.People.SurveyMemory?.FirstOrDefault(s => s.Tile == targetTile);
            Assert.NotNull(snap, "TileSurveySnapshot must be recorded for prospected tile.");
            Assert.Equal(snap.FreshwaterSource, FreshwaterSource.River, "Snapshot FreshwaterSource must match River.");
            Assert.True(snap.FreshwaterBand > 0, "Snapshot FreshwaterBand must be > 0.");
            Assert.True(snap.PastureForageBand >= 0 && snap.PastureForageBand <= 4, "Snapshot PastureForageBand must be valid band.");
            Assert.True(snap.SiteSupportBand > 0, "Snapshot SiteSupportBand must be > 0 on fertile tile.");
            Assert.Greater(snap.SurveyedDays, 0.0, "Snapshot SurveyedDays must be recorded.");
        }

        private static void T1_F08_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int targetTile, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false);
            WorldFixtures.AddWildHerd(w, targetTile, "antelope", animals: 60);
            var h = WorldFixtures.AddHunter(w, camp, targetTile, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [camp.Player] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            var snap = camp.People.SurveyMemory?.FirstOrDefault(s => s.WildHerdSpecies == "antelope" && s.WildHerdBand > 0);
            Assert.NotNull(snap, "Radius-1 Prospect on wild herd tile must record WildHerdSpecies='antelope' and WildHerdBand > 0 in SurveyMemory.");
        }

        private static void T1_F08_03()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int tOld, out int tFresh, distantHexOffset: 4, exploreDistant: true, discoverDistant: false);
            w.Config.Expeditions.SurveyMemoryYears = 50.0; // 50 physical years
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            camp.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot { Tile = tOld, SurveyedDays = 0.0, FreshwaterBand = 2, PastureForageBand = 2, SiteSupportBand = 2 },
                new TileSurveySnapshot { Tile = tFresh, SurveyedDays = 40.0 * w.Config.DaysPerYear, FreshwaterBand = 2, PastureForageBand = 2, SiteSupportBand = 2 }
            };
            WorldFixtures.ValidateWorld(w);

            // Step 3 turns = 60 years: tOld age = 60 > 50 (pruned), tFresh age = 20 <= 50 (retained)
            for (int t = 0; t < 3; t++) WorldFixtures.StepTurn(w);

            Assert.False(camp.People.SurveyMemory != null && camp.People.SurveyMemory.Any(s => s.Tile == tOld),
                "Survey entry older than SurveyMemoryYears (60 > 50 yrs) must be pruned.");
            Assert.True(camp.People.SurveyMemory != null && camp.People.SurveyMemory.Any(s => s.Tile == tFresh),
                "Survey entry younger than SurveyMemoryYears (20 <= 50 yrs) must be retained.");
        }

        private static void T1_F08_04()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false);
            w.Config.Expeditions.MaxSurveyEntriesPerSociety = 5;
            var h = WorldFixtures.AddHunter(w, camp, w.Map.At(11, 8), 20);
            WorldFixtures.ValidateWorld(w);

            // Radius-1 prospect covers 7 tiles > cap of 5
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [camp.Player] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            Assert.NotNull(camp.People.SurveyMemory, "SurveyMemory must exist.");
            Assert.AtMost(camp.People.SurveyMemory.Count, 5, "SurveyMemory count must never exceed MaxSurveyEntriesPerSociety.");
        }

        private static void T1_F08_05()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: true);
            cfg.DemographicModel = DemographicModel.LegacyQoLNetGrowth;
            cfg.FissionGainThreshold = 0.0;
            cfg.FissionGainDiscourage = 0.0;
            cfg.FissionGainEncourage = 0.0;
            cfg.FissionHousingRelief = 1.0;
            cfg.FissionDaughterMargin = 1.0;
            var w = WorldFixtures.CreateEmptyWorld(cfg, 805);
            w.Turn = 3;
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            int stoneTile = w.Map.At(11, 8);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Stone, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Clay, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 4000);
            WorldFixtures.SetSurfaceAccessible(w, stoneTile, MaterialId.Stone, 4000);

            var camp = WorldFixtures.AddVillage(w, 0, home, population: 400, stone: 300, clay: 300, wood: 300, pots: 80, tools: 100, housingCoverage: 0.25, foodYears: 18.0, exploreRadius: 5);
            WorldFixtures.CultivateFootprint(w, camp, capital: 0.7);
            camp.FissionPolicy = FissionPolicy.Encourage;
            camp.FissionEligibleTurn = 1;
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            WorldFixtures.AddKnowledge(w, camp.People, stoneTile, MaterialId.Stone, observedBand: 4, discoveredDays: 365.0, surveyedDays: 730.0);
            camp.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot { Tile = stoneTile, SurveyedDays = 730.0, FreshwaterSource = FreshwaterSource.River, FreshwaterBand = 3, PastureForageBand = 3, SiteSupportBand = 4 }
            };
            WorldFixtures.ValidateWorld(w);

            FissionReport fission = null;
            for (int t = 0; t < 5 && fission == null; t++)
            {
                var rec = WorldFixtures.StepTurn(w);
                fission = rec.Fissions?.FirstOrDefault(f => f.ParentCamp == camp.Id);
            }
            Assert.NotNull(fission, "Fixture must trigger a genuine Fission event.");

            var daughterSoc = w.Societies.First(s => s.Id == fission.DaughterSociety);
            var inheritedMk = w.MaterialKnowledge.FirstOrDefault(k => k.Society == daughterSoc.Id && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone);
            Assert.NotNull(inheritedMk, "Daughter society must inherit parent MaterialKnowledge.");
            Assert.Equal(inheritedMk.ObservedBand, 4, "Inherited MaterialKnowledge.ObservedBand must match parent.");
            Assert.NearAbs(inheritedMk.DiscoveredDays, 365.0, 1e-9, "Inherited MaterialKnowledge.DiscoveredDays must match parent.");
            Assert.NearAbs(inheritedMk.SurveyedDays, 730.0, 1e-9, "Inherited MaterialKnowledge.SurveyedDays must match parent.");
            Assert.True(daughterSoc.SurveyMemory != null && daughterSoc.SurveyMemory.Any(s => s.Tile == stoneTile && s.FreshwaterBand == 3),
                "Daughter society must inherit parent SurveyMemory.");
        }

        // ==================== F09 ====================

        private static void T1_F09_01()
        {
            var wNoPots = WorldFixtures.BuildScarcityWorld(out var cNoPots, out _, out _, population: 200, startingPots: 0.0, grantPottery: true);
            var hNoPots = WorldFixtures.AddHunter(wNoPots, cNoPots, wNoPots.Map.At(9, 8), 20);

            var wFullPots = WorldFixtures.BuildScarcityWorld(out var cFullPots, out _, out _, population: 200, startingPots: 40.0, grantPottery: true);
            var hFullPots = WorldFixtures.AddHunter(wFullPots, cFullPots, wFullPots.Map.At(9, 8), 20);

            double capNo = Supply.Capacity(wNoPots, hNoPots);
            double capFull = Supply.Capacity(wFullPots, hFullPots);
            double expected = capNo * (1.0 + wFullPots.Config.Expeditions.PotteryCarryBonus);
            Assert.NearRelative(capFull, expected, 1e-6, "Full Pottery coverage must scale Supply.Capacity by 1 + PotteryCarryBonus.");
        }

        private static void T1_F09_02()
        {
            WorldState BuildDepartureWorld(double startingPots, out Camp camp, out Hunter hunter)
            {
                var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: false);
                var w = WorldFixtures.CreateEmptyWorld(cfg, 902);
                WorldFixtures.CreateResourceState(w);
                int home = w.Map.At(8, 8);
                WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 5000.0);
                // Keep camp uncultivated with food above CampProvisionReserveTurns while strictly below FoodCapacity (no storage-cap clipping)
                camp = WorldFixtures.AddVillage(w, 0, home, population: 200, grantPottery: true, pots: startingPots, foodYears: 35.0, exploreRadius: 6);
                camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
                hunter = WorldFixtures.AddHunter(w, camp, home, 20, carriedFood: 0.0);
                WorldFixtures.ValidateWorld(w);
                return w;
            }

            var wNoPots = BuildDepartureWorld(0.0, out var cNoPots, out var hNo);
            var wFullPots = BuildDepartureWorld(40.0, out var cFullPots, out var hFull);

            // Move both hunters out of SupplyRange (distance 4 from home) so departure provisioning triggers.
            int step1 = wNoPots.Map.At(10, 8);
            int step2 = wNoPots.Map.At(12, 8);

            WorldFixtures.StepTurn(wNoPots, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Move, hNo.Id, destination: step1) } });
            WorldFixtures.StepTurn(wFullPots, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Move, hFull.Id, destination: step1) } });

            // Ensure both camps start Turn 2 with generous surplus above CampProvisionReserveTurns yet below granary cap
            double foodPerYear = PhysicalDemography.FoodPerPersonYear(wFullPots.Config);
            double turnYears = wFullPots.Config.TurnDays / wFullPots.Config.DaysPerYear;
            double reserve = cFullPots.Population * foodPerYear * turnYears * wFullPots.Config.CampProvisionReserveTurns;
            double capFull = Supply.Capacity(wFullPots, hFull);
            double targetPreDepartFood = reserve + capFull * 1.25;
            cNoPots.PlantFood = targetPreDepartFood;
            cNoPots.AnimalFood = 0.0;
            cNoPots.AquaticFood = 0.0;
            cFullPots.PlantFood = targetPreDepartFood;
            cFullPots.AnimalFood = 0.0;
            cFullPots.AquaticFood = 0.0;

            // Clone exact Pottery world right before departure to isolate real camp food debit from storage/spoilage
            var wFullStay = SaveRoundTrip.Clone(wFullPots);
            var cFullStay = wFullStay.Camps.First(c => c.Id == cFullPots.Id);

            double campFoodNoBefore = cNoPots.Food;
            double campFoodFullBefore = cFullPots.Food;
            var recNo = WorldFixtures.StepTurn(wNoPots, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Move, hNo.Id, destination: step2) } });
            var recFull = WorldFixtures.StepTurn(wFullPots, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Move, hFull.Id, destination: step2) } });
            WorldFixtures.StepTurn(wFullStay); // hunter stays at step1 (inside SupplyRange) -> zero departure load

            double loadedNo = recNo.Logistics?.Where(l => l.Hunter == hNo.Id).Sum(l => l.ProvisionsLoaded) ?? 0.0;
            double loadedFull = recFull.Logistics?.Where(l => l.Hunter == hFull.Id).Sum(l => l.ProvisionsLoaded) ?? 0.0;
            Assert.Greater(loadedFull, loadedNo, "Pottery-equipped camp must load strictly more departure provisions than camp without Pots.");
            Assert.Greater(campFoodFullBefore, 0.0, "Camp had real surplus food before departure.");
            Assert.Greater(campFoodNoBefore, 0.0, "Control camp had real surplus food before departure.");
            Assert.Greater(cFullStay.Food, cFullPots.Food, "Departing Pottery-equipped Hunter must debit real food from home camp stores.");
            double campDebit = cFullStay.Food - cFullPots.Food;
            Assert.Greater(campDebit, loadedNo * 0.5, "Real camp food debit on Pottery departure must reflect extra carried provisions.");
        }

        private static void T1_F09_03()
        {
            // residents = 200, PotsPerResident = 0.10 => full Pots = 20; 10 Pots => 50% coverage => 1 + 0.5 * 0.5 = 1.25x
            var wZero = WorldFixtures.BuildScarcityWorld(out var cZero, out _, out _, population: 200, startingPots: 0.0, grantPottery: true);
            var hZero = WorldFixtures.AddHunter(wZero, cZero, wZero.Map.At(9, 8), 20);
            var wHalf = WorldFixtures.BuildScarcityWorld(out var cHalf, out _, out _, population: 200, startingPots: 10.0, grantPottery: true);
            var hHalf = WorldFixtures.AddHunter(wHalf, cHalf, wHalf.Map.At(9, 8), 20);
            var wFull = WorldFixtures.BuildScarcityWorld(out var cFull, out _, out _, population: 200, startingPots: 20.0, grantPottery: true);
            var hFull = WorldFixtures.AddHunter(wFull, cFull, wFull.Map.At(9, 8), 20);

            double c0 = Supply.Capacity(wZero, hZero);
            double c50 = Supply.Capacity(wHalf, hHalf);
            double c100 = Supply.Capacity(wFull, hFull);
            Assert.Greater(c50, c0, "Partial Pottery capacity must exceed zero-Pot capacity.");
            Assert.Greater(c100, c50, "Full Pottery capacity must exceed partial-Pot capacity.");
            Assert.NearRelative(c50, (c0 + c100) * 0.5, 1e-6, "50% Pottery coverage must sit midway between 0% and 100%.");
        }

        private static void T1_F09_04()
        {
            var wNoTech = WorldFixtures.BuildScarcityWorld(out var cNoTech, out _, out _, population: 200, startingPots: 40.0, grantPottery: false);
            var hNoTech = WorldFixtures.AddHunter(wNoTech, cNoTech, wNoTech.Map.At(9, 8), 20);
            var wZero = WorldFixtures.BuildScarcityWorld(out var cZero, out _, out _, population: 200, startingPots: 0.0, grantPottery: false);
            var hZero = WorldFixtures.AddHunter(wZero, cZero, wZero.Map.At(9, 8), 20);

            Assert.NearRelative(Supply.Capacity(wNoTech, hNoTech), Supply.Capacity(wZero, hZero), 1e-9,
                "Without Pottery tech, Pots in inventory must grant zero carry bonus.");
        }

        private static void T1_F09_05()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, population: 200, startingPots: 40.0, grantPottery: true);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            WorldFixtures.ExploreRadius(w, camp, 6);
            int outsideSupply = w.Map.At(12, 8); // distance 4 > SupplyRange=3
            int insideSupply = w.Map.At(10, 8);  // distance 2 <= SupplyRange=3
            var h = WorldFixtures.AddHunter(w, camp, outsideSupply, 20);
            h.CarriedFood = Supply.Capacity(w, h) * 0.9;
            WorldFixtures.ValidateWorld(w);

            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { new Order(OrderKind.Move, h.Id, destination: insideSupply) }
            });
            double deposited = rec.Logistics?.Where(l => l.Hunter == h.Id).Sum(l => l.Deposited) ?? 0.0;
            Assert.Greater(deposited, 0.0, "Returning Hunter inside SupplyRange must deposit unused carried food into camp stores.");
            Assert.NearAbs(h.CarriedFood, 0.0, 1e-6, "Returned Hunter CarriedFood should be deposited to 0.");
        }

        // ==================== F10 ====================

        private static void T1_F10_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0);
            double stoneBefore = camp.Inventory.Stone;
            var order = WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy
            {
                Mode = ExpeditionMode.Target,
                TargetTile = stoneTile,
                TargetMaterial = MaterialId.Stone,
                MaxCrewPercent = 25,
                AllowScouting = false
            });
            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { order } });

            Assert.NotNull(rec.ExpeditionReports, "TurnRecord.ExpeditionReports must be populated.");
            var rep = rec.ExpeditionReports.FirstOrDefault(r => r.Camp == camp.Id && r.Tile == stoneTile && r.Material == MaterialId.Stone);
            Assert.NotNull(rep, "ExpeditionReport must be emitted for targeted Stone expedition.");
            Assert.Greater(rep.Delivered, 0.0, "Targeted Stone expedition must deliver positive Stone.");
            Assert.True(camp.Inventory.Stone > stoneBefore || rec.Production.Any(p => p.Camp == camp.Id && p.Output > 0),
                "Delivered Stone must enter Camp.Inventory (or be consumed into same-turn crafting).");
        }

        private static void T1_F10_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0);
            var order = WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy
            {
                Mode = ExpeditionMode.Target,
                TargetTile = stoneTile,
                TargetMaterial = MaterialId.Stone,
                MaxCrewPercent = 25,
                AllowScouting = false
            });
            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { order } });
            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id && r.Material == MaterialId.Stone);
            Assert.NotNull(rep, "ExpeditionReport must exist.");
            Assert.True(rep.Crew > 0, "Perform Expedition must allocate Crew > 0.");
            Assert.Greater(rep.ProvisionFood, 0.0, "Perform Expedition must pay positive ProvisionFood.");
            Assert.Greater(rep.TransitLoss, 0.0, "Perform Expedition at d=3 must incur positive TransitLoss.");
            Assert.NearAbs(rep.Delivered, rep.RealizedGross - rep.TransitLoss, 1e-6, "Delivered must equal RealizedGross - TransitLoss.");
        }

        private static void T1_F10_03()
        {
            // Clay expedition
            var wClay = WorldFixtures.BuildScarcityWorld(out var cClay, out _, out int clayTile, distantHexOffset: 3, startingClay: 0, startingPots: 0);
            double clayStockBefore = wClay.Resources.SurfaceAccessible(clayTile, MaterialId.Clay);
            var recClay = WorldFixtures.StepTurn(wClay, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order>
                {
                    WorldFixtures.EconomyOrder(cClay, new ExpeditionPolicy
                    {
                        Mode = ExpeditionMode.Target, TargetTile = clayTile, TargetMaterial = MaterialId.Clay, MaxCrewPercent = 25, AllowScouting = false
                    })
                }
            });
            var repClay = recClay.ExpeditionReports?.FirstOrDefault(r => r.Camp == cClay.Id && r.Material == MaterialId.Clay);
            Assert.NotNull(repClay, "Clay ExpeditionReport must exist.");
            Assert.Greater(repClay.Delivered, 0.0, "Clay expedition must deliver > 0.");
            Assert.Greater(clayStockBefore, 0.0, "Clay source had accessible stock.");
            var claySrc = wClay.MaterialSources.FirstOrDefault(s => s.Id == WorldFixtures.SurfaceSourceId(clayTile, MaterialId.Clay));
            Assert.NotNull(claySrc, "Clay MaterialSourceState must record source debit.");
            Assert.Less(claySrc.Remaining, clayStockBefore, "Clay MaterialSources stock must be debited.");
            Assert.True(cClay.Inventory.Clay > 0.0 || (recClay.Production != null && recClay.Production.Any(p => p.Camp == cClay.Id && p.Good == CraftGood.Pots && p.Output > 0)),
                "Delivered Clay must enter Camp.Inventory or be consumed into same-turn Pot crafting.");

            // Wood expedition
            var wWood = WorldFixtures.BuildScarcityWorld(out var cWood, out _, out _, distantHexOffset: 3, localWoodAccessible: 0, startingStone: 100, startingClay: 100);
            int woodTile = wWood.Map.At(11, 8);
            WorldFixtures.SetSurfaceAccessible(wWood, woodTile, MaterialId.Wood, 5000.0);
            WorldFixtures.AddKnowledge(wWood, cWood.People, woodTile, MaterialId.Wood, observedBand: 4);
            cWood.Inventory.Wood = 0.0;
            cWood.Inventory.HousingMaterial = 0.0;
            WorldFixtures.ValidateWorld(wWood);
            double woodStockBefore = wWood.Resources.SurfaceAccessible(woodTile, MaterialId.Wood);

            var recWood = WorldFixtures.StepTurn(wWood, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order>
                {
                    WorldFixtures.EconomyOrder(cWood, new ExpeditionPolicy
                    {
                        Mode = ExpeditionMode.Target, TargetTile = woodTile, TargetMaterial = MaterialId.Wood, MaxCrewPercent = 25, AllowScouting = false
                    })
                }
            });
            var repWood = recWood.ExpeditionReports?.FirstOrDefault(r => r.Camp == cWood.Id && r.Material == MaterialId.Wood);
            Assert.NotNull(repWood, "Wood ExpeditionReport must exist.");
            Assert.Greater(repWood.Delivered, 0.0, "Wood expedition must deliver > 0.");
            var woodSrc = wWood.MaterialSources.FirstOrDefault(s => s.Id == WorldFixtures.SurfaceSourceId(woodTile, MaterialId.Wood));
            Assert.NotNull(woodSrc, "Wood MaterialSourceState must record source debit.");
            Assert.Less(woodSrc.Remaining, woodStockBefore, "Wood MaterialSources stock must be debited.");
            Assert.True(cWood.Inventory.Wood > 0.0 || (recWood.Production != null && recWood.Production.Any(p => p.Camp == cWood.Id && p.Output > 0)),
                "Delivered Wood must enter Camp.Inventory or be consumed into same-turn crafting.");
        }

        private static void T1_F10_04()
        {
            // Calibrate BaseHaulPerWorkerYear=0.5 & MaxCrewPercent=2 so haulCap strictly binds below usefulShortfall at both d=2 and d=4
            var w2 = WorldFixtures.BuildScarcityWorld(out var c2, out int s2, out _, distantHexOffset: 2, startingStone: 0, startingTools: 0);
            w2.Config.Expeditions.BaseHaulPerWorkerYear = 0.5;
            w2.Config.Validate();
            var w4 = WorldFixtures.BuildScarcityWorld(out var c4, out int s4, out _, distantHexOffset: 4, startingStone: 0, startingTools: 0);
            w4.Config.Expeditions.BaseHaulPerWorkerYear = 0.5;
            w4.Config.Validate();

            var r2 = WorldFixtures.StepTurn(w2, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(c2, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = s2, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 2, AllowScouting = false }) }
            }).ExpeditionReports?.FirstOrDefault(r => r.Camp == c2.Id);

            var r4 = WorldFixtures.StepTurn(w4, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(c4, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = s4, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 2, AllowScouting = false }) }
            }).ExpeditionReports?.FirstOrDefault(r => r.Camp == c4.Id);

            Assert.NotNull(r2, "d=2 report must exist.");
            Assert.NotNull(r4, "d=4 report must exist.");
            Assert.Greater(r2.WorkFraction, r4.WorkFraction, "WorkFraction at d=2 must exceed d=4.");
            Assert.Greater(r2.Delivered / Math.Max(1, r2.Crew), r4.Delivered / Math.Max(1, r4.Crew), "Delivered per crew at d=2 must exceed d=4.");
            Assert.Greater(r4.TransitLoss / Math.Max(1e-9, r4.RealizedGross), r2.TransitLoss / Math.Max(1e-9, r2.RealizedGross), "Loss rate at d=4 must exceed d=2.");
            Assert.Greater(r4.ProvisionFood / Math.Max(1, r4.Crew), r2.ProvisionFood / Math.Max(1, r2.Crew), "ProvisionFood per crew at d=4 must exceed d=2.");
        }

        private static void T1_F10_05()
        {
            // Calibrate BaseHaulPerWorkerYear=0.5 & MaxCrewPercent=2 so haulCap strictly binds below usefulShortfall on both flat and rugged terrain
            var wFlat = WorldFixtures.BuildScarcityWorld(out var cFlat, out int sFlat, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0);
            wFlat.Config.Expeditions.BaseHaulPerWorkerYear = 0.5;
            wFlat.Config.Validate();
            var wRug = WorldFixtures.BuildScarcityWorld(out var cRug, out int sRug, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0);
            wRug.Config.Expeditions.BaseHaulPerWorkerYear = 0.5;
            wRug.Config.Validate();

            // Create steep rugged ridge along intermediate tiles between (8,8) and (11,8)
            for (int y = 6; y <= 10; y++)
            {
                int t1 = wRug.Map.At(9, y);
                int t2 = wRug.Map.At(10, y);
                wRug.Tiles[t1] = WorldFixtures.MakeHighlandTile(t1, wRug.Config, elevation: 0.90f, elevationLevel: 8);
                wRug.Tiles[t2] = WorldFixtures.MakeFertileTile(t2, wRug.Config, elevation: 0.05f, elevationLevel: 1);
            }
            WorldFixtures.ValidateWorld(wRug);

            var rFlat = WorldFixtures.StepTurn(wFlat, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(cFlat, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sFlat, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 2, AllowScouting = false }) }
            }).ExpeditionReports?.FirstOrDefault(r => r.Camp == cFlat.Id);

            var rRug = WorldFixtures.StepTurn(wRug, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(cRug, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sRug, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 2, AllowScouting = false }) }
            }).ExpeditionReports?.FirstOrDefault(r => r.Camp == cRug.Id);

            Assert.NotNull(rFlat, "Flat terrain report must exist.");
            Assert.NotNull(rRug, "Rugged terrain report must exist.");
            Assert.Greater(rRug.EffectiveDistance, rFlat.EffectiveDistance, "Rugged terrain must increase EffectiveDistance.");
            Assert.Greater(rFlat.Delivered / Math.Max(1, rFlat.Crew), rRug.Delivered / Math.Max(1, rRug.Crew), "Flat terrain must yield more delivered material per crew than rugged.");
        }

        // ==================== F11 ====================

        private static void T1_F11_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, startingStone: 0.0, startingTools: 0.0, startingPots: 20.0);
            camp.Inventory.HandTools = 0.0;
            camp.Inventory.FarmTools = 0.0;
            var order = WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy
            {
                Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false
            });
            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { order } });

            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id && r.Material == MaterialId.Stone);
            Assert.NotNull(rep, "Stone expedition must execute.");
            Assert.Greater(rep.Delivered, 0.0, "Stone expedition must deliver Stone.");
            bool craftedStoneGood = rec.Production != null && rec.Production.Any(p => p.Camp == camp.Id && p.Output > 0 &&
                (p.Good == CraftGood.Tools || p.Good == CraftGood.HandTools || p.Good == CraftGood.FarmTools));
            Assert.True(craftedStoneGood, "NeolithicProduction.Produce must craft stone tools on the same turn from expedition-delivered Stone.");
        }

        private static void T1_F11_02()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 2, expeditionsEnabled: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 1102);
            WorldFixtures.CreateResourceState(w);
            int sharedStone = w.Map.At(10, 8);
            int localCampTile = w.Map.At(9, 8);   // d=1 from sharedStone
            int distantCampTile = w.Map.At(13, 8); // d=3 from sharedStone
            // Calibrate opening stock so local Step 4a takes ~80 Stone and leaves ~40 Stone for distant Step 4b
            WorldFixtures.SetSurfaceAccessible(w, sharedStone, MaterialId.Stone, 120.0);
            WorldFixtures.SetSurfaceAccessible(w, localCampTile, MaterialId.Wood, 4000.0);
            WorldFixtures.SetSurfaceAccessible(w, distantCampTile, MaterialId.Wood, 4000.0);

            var cLocal = WorldFixtures.AddVillage(w, 0, localCampTile, population: 350, stone: 0, tools: 0, exploreRadius: 4);
            var cDistant = WorldFixtures.AddVillage(w, 1, distantCampTile, population: 350, stone: 0, tools: 0, exploreRadius: 4);
            WorldFixtures.CultivateFootprint(w, cLocal);
            WorldFixtures.CultivateFootprint(w, cDistant);
            WorldFixtures.AddKnowledge(w, cDistant.People, sharedStone, MaterialId.Stone, observedBand: 3);
            WorldFixtures.ValidateWorld(w);

            double opening = w.Resources.SurfaceAccessible(sharedStone, MaterialId.Stone);
            var orders = new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(cLocal, new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false }) },
                [1] = new List<Order> { WorldFixtures.EconomyOrder(cDistant, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sharedStone, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }) }
            };
            var rec = WorldFixtures.StepTurn(w, orders);

            double localGathered = rec.MaterialTransfers?.Where(m => m.Camp == cLocal.Id && m.Tile == sharedStone && m.Material == MaterialId.Stone).Sum(m => m.Amount) ?? 0.0;
            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == cDistant.Id && r.Tile == sharedStone);
            Assert.NotNull(rep, "Distant camp must emit an ExpeditionReport.");
            Assert.Greater(localGathered, 0.0, "Local radius-1 camp must gather from shared deposit first.");
            Assert.Less(localGathered, opening, "Local gather must leave positive remainder for distant camp.");
            Assert.Greater(rep.Delivered, 0.0, "Distant camp must extract and deliver from post-local remainder.");
            var srcState = w.MaterialSources.FirstOrDefault(s => s.Id == WorldFixtures.SurfaceSourceId(sharedStone, MaterialId.Stone));
            double remaining = srcState != null ? srcState.Remaining : opening;
            Assert.NearAbs(remaining + localGathered + rep.RealizedGross, opening, 1e-4, "Finite stock must be strictly conserved across local gather and distant expedition.");
            Assert.AtMost(rep.RealizedGross, Math.Max(0.0, opening - localGathered) + 1e-4, "Distant expedition may only take from remainder after local gather.");
        }

        private static void T1_F11_03()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 2, expeditionsEnabled: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 1103);
            WorldFixtures.CreateResourceState(w);
            int sharedStone = w.Map.At(10, 8);
            int c0Tile = w.Map.At(7, 8);  // d=3
            int c1Tile = w.Map.At(13, 8); // d=3
            WorldFixtures.SetSurfaceAccessible(w, sharedStone, MaterialId.Stone, 60.0);
            WorldFixtures.SetSurfaceAccessible(w, c0Tile, MaterialId.Wood, 4000.0);
            WorldFixtures.SetSurfaceAccessible(w, c1Tile, MaterialId.Wood, 4000.0);

            var c0 = WorldFixtures.AddVillage(w, 0, c0Tile, population: 400, stone: 0, tools: 0, exploreRadius: 5);
            var c1 = WorldFixtures.AddVillage(w, 1, c1Tile, population: 400, stone: 0, tools: 0, exploreRadius: 5);
            WorldFixtures.CultivateFootprint(w, c0);
            WorldFixtures.CultivateFootprint(w, c1);
            WorldFixtures.AddKnowledge(w, c0.People, sharedStone, MaterialId.Stone, observedBand: 3);
            WorldFixtures.AddKnowledge(w, c1.People, sharedStone, MaterialId.Stone, observedBand: 3);
            WorldFixtures.ValidateWorld(w);

            double opening = w.Resources.SurfaceAccessible(sharedStone, MaterialId.Stone);
            var orders = new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(c0, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sharedStone, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }) },
                [1] = new List<Order> { WorldFixtures.EconomyOrder(c1, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sharedStone, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 10, AllowScouting = false }) }
            };
            var rec = WorldFixtures.StepTurn(w, orders);

            var r0 = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == c0.Id);
            var r1 = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == c1.Id);
            Assert.NotNull(r0, "Camp 0 report must exist.");
            Assert.NotNull(r1, "Camp 1 report must exist.");
            Assert.Greater(r0.RequestedGross + r1.RequestedGross, opening, "Combined request must exceed finite stock to trigger contention.");

            double ratio0 = r0.RealizedGross / Math.Max(1e-9, r0.RequestedGross);
            double ratio1 = r1.RealizedGross / Math.Max(1e-9, r1.RequestedGross);
            Assert.NearAbs(ratio0, ratio1, 1e-4, "Competing distant expeditions must receive equal proportional share of RequestedGross.");
            var srcState = w.MaterialSources.FirstOrDefault(s => s.Id == WorldFixtures.SurfaceSourceId(sharedStone, MaterialId.Stone));
            double remaining = srcState != null ? srcState.Remaining : opening;
            Assert.NearAbs(remaining + r0.RealizedGross + r1.RealizedGross, opening, 1e-4, "Remaining + totalDebited must equal opening stock.");
        }

        private static void T1_F11_04()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, discoverDistant: false, startingStone: 0, startingTools: 0);
            WorldFixtures.AddKnowledge(w, camp.People, stoneTile, MaterialId.Stone, observedBand: 4, discoveredDays: 0.0, surveyedDays: 0.0);
            WorldFixtures.ValidateWorld(w);

            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20, AllowScouting = false }) }
            });
            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id);
            Assert.NotNull(rep, "Expedition must execute.");
            Assert.Greater(rep.RealizedGross, 0.0, "Expedition must extract stock.");

            var mk = w.MaterialKnowledge.First(k => k.Society == camp.SocietyId && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone);
            Assert.NearAbs(mk.DiscoveredDays, 0.0, 1e-9, "DiscoveredDays must remain unchanged.");
            Assert.Greater(mk.SurveyedDays, 0.0, "Active expedition must refresh SurveyedDays.");
        }

        private static void T1_F11_05()
        {
            var wDisabled = WorldFixtures.BuildScarcityWorld(out var cDis, out _, out _, expeditionsEnabled: false);
            var wEnabled = WorldFixtures.BuildScarcityWorld(out var cEn, out _, out _, expeditionsEnabled: true);
            cEn.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            WorldFixtures.ValidateWorld(wDisabled);
            WorldFixtures.ValidateWorld(wEnabled);

            var recDis = WorldFixtures.StepTurn(wDisabled);
            var recEn = WorldFixtures.StepTurn(wEnabled);

            Assert.True(recDis.ExpeditionReports == null || recDis.ExpeditionReports.Count == 0, "Disabled world must emit zero ExpeditionReports.");
            Assert.True(recEn.ExpeditionReports == null || recEn.ExpeditionReports.Count == 0, "Mode=Off enabled world must emit zero ExpeditionReports.");
            Assert.Equal(cEn.Population, cDis.Population, "Population must match disabled baseline.");
            Assert.NearAbs(cEn.Food, cDis.Food, 1e-9, "Camp Food must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.Stone, cDis.Inventory.Stone, 1e-9, "Stone inventory must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.Clay, cDis.Inventory.Clay, 1e-9, "Clay inventory must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.Wood, cDis.Inventory.Wood, 1e-9, "Wood inventory must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.Tools, cDis.Inventory.Tools, 1e-9, "Tools inventory must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.Pots, cDis.Inventory.Pots, 1e-9, "Pots inventory must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.Cloth, cDis.Inventory.Cloth, 1e-9, "Cloth inventory must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.HousingMaterial, cDis.Inventory.HousingMaterial, 1e-9, "HousingMaterial inventory must match disabled baseline.");
            Assert.Equal(recEn.Growth, recDis.Growth, "Turn Growth must match disabled baseline.");
            Assert.Equal(recEn.Deaths, recDis.Deaths, "Turn Deaths must match disabled baseline.");
            Assert.Equal(recEn.Production.Count, recDis.Production.Count, "Production receipt count must match disabled baseline.");
            Assert.Equal(recEn.MaterialTransfers.Count, recDis.MaterialTransfers.Count, "MaterialTransfers count must match disabled baseline.");

            Assert.Equal(recEn.Orders.Count, recDis.Orders.Count, "Validated order count must match disabled baseline.");
            for (int i = 0; i < recDis.Orders.Count; i++)
            {
                string stripped = recEn.Orders[i].Replace(":expedition=" + cEn.ExpeditionPolicy.Stamp, "");
                Assert.Equal(stripped, recDis.Orders[i], "TurnRecord.Orders must match disabled baseline aside from ExpeditionPolicy stamp.");
            }
            recEn.Orders.Clear();
            recDis.Orders.Clear();
            wEnabled.Config.Expeditions = null;
            cEn.ExpeditionPolicy = null;
            if (cDis.People.SurveyMemory == null && cEn.People.SurveyMemory != null && cEn.People.SurveyMemory.Count == 0)
                cEn.People.SurveyMemory = null;
            Assert.Equal(SaveCodec.Fingerprint(wEnabled), SaveCodec.Fingerprint(wDisabled),
                "Enabled Mode=Off zero-plan turn resolution must be bit-identical to Expeditions == null baseline.");
        }

        // ==================== F12 ====================

        private static void T1_F12_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, distantHexOffset: 4, exploreDistant: false, discoverDistant: false, startingStone: 0, startingClay: 0, startingTools: 0, startingPots: 0);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = true };
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var decision = new HeuristicTribePolicy().Decide(obs, camp.Mandate);
            Assert.True(decision.Orders.Any(o => o.Kind == OrderKind.Dispatch && o.Entity == camp.Id),
                "HeuristicTribePolicy must dispatch a scout Hunter for acute MaterialSearch when AllowScouting == true.");
        }

        private static void T1_F12_02()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: true);
            cfg.FissionGainThreshold = 0.02;
            cfg.FissionGainEncourage = 0.01;
            var w = WorldFixtures.CreateEmptyWorld(cfg, 1202);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Stone, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Clay, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 4000);
            for (int i = 0; i < w.Tiles.Length; i++)
                if (w.Map.Distance(home, i) > 1 && w.Map.Distance(home, i) <= 3) w.Tiles[i] = WorldFixtures.MakeAridTile(i, cfg);

            var camp = WorldFixtures.AddVillage(w, 0, home, population: 750, stone: 300, clay: 300, wood: 300, pots: 80, tools: 100, housingCoverage: 0.25, foodYears: 18.0, exploreRadius: 2);
            camp.FissionPolicy = FissionPolicy.Encourage;
            camp.FissionEligibleTurn = 1;
            camp.FissionDestination = null;
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true };
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var decision = new HeuristicTribePolicy().Decide(obs, camp.Mandate);
            Assert.True(decision.Orders.Any(o => o.Kind == OrderKind.Dispatch && o.Entity == camp.Id),
                "HeuristicTribePolicy must dispatch a scout Hunter for acute SettlementSiteSearch.");
        }

        private static void T1_F12_03()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, distantHexOffset: 4, exploreDistant: false, discoverDistant: false, startingStone: 0, startingClay: 0, startingTools: 0);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true };
            var scout = WorldFixtures.AddHunter(w, camp, w.Map.At(10, 8), 20, objective: ScoutObjective.MaterialSearch);
            WorldFixtures.ValidateWorld(w);

            var initObs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            int initialKnownTiles = initObs.Tiles.Count + initObs.RememberedTiles.Count;

            bool sawProspect = false;
            for (int t = 0; t < 4; t++)
            {
                var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
                var decision = new HeuristicTribePolicy().Decide(obs, camp.Mandate);
                foreach (var o in decision.Orders)
                    Assert.Null(OrderRules.Validate(obs, o), $"Native AI scout order {o} must be strictly legal.");
                if (decision.Orders.Any(o => o.Entity == scout.Id && o.Kind == OrderKind.Prospect))
                    sawProspect = true;
                WorldFixtures.StepAiTurn(w);
            }
            var finalObs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            int finalKnownTiles = finalObs.Tiles.Count + finalObs.RememberedTiles.Count;
            int surveyCount = camp.People.SurveyMemory?.Count ?? 0;

            Assert.True(sawProspect, "Native AI scout must emit at least one OrderKind.Prospect across frontier tiles.");
            Assert.True(finalKnownTiles > initialKnownTiles || surveyCount > 0,
                "Native AI scout must expand frontier exploration or SurveyMemory beyond initial explored tiles.");
        }

        private static void T1_F12_04()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: true);
            // Already has discovered Stone & Clay and local ample material so need is met; give scout enough carried food to reach home safely while marked for return.
            WorldFixtures.SetSurfaceAccessible(w, camp.Tile, MaterialId.Stone, 4000);
            WorldFixtures.SetSurfaceAccessible(w, camp.Tile, MaterialId.Clay, 4000);
            camp.Inventory.Stone = 300;
            camp.Inventory.Clay = 300;
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true };
            var scout = WorldFixtures.AddHunter(w, camp, stoneTile, 20, objective: ScoutObjective.MaterialSearch, scoutHomeReturn: true);
            scout.CarriedFood = Supply.Capacity(w, scout) * 0.40;
            WorldFixtures.ValidateWorld(w);

            bool sawReintegrate = false;
            bool reintegrated = false;
            for (int t = 0; t < 6; t++)
            {
                bool plannedReintegrateThisTurn = false;
                WorldFixtures.StepAiTurn(w, onPlan: ai =>
                {
                    if (ai.Orders.TryGetValue(camp.Player, out var orders) &&
                        orders.Any(o => o.Entity == scout.Id && o.Kind == OrderKind.Reintegrate))
                    {
                        plannedReintegrateThisTurn = true;
                        sawReintegrate = true;
                    }
                });
                if (!w.Hunters.Any(h => h.Id == scout.Id))
                {
                    Assert.True(plannedReintegrateThisTurn || sawReintegrate,
                        "Scout vanished without issuing OrderKind.Reintegrate (starved instead of reintegrating).");
                    reintegrated = true;
                    break;
                }
            }
            Assert.True(sawReintegrate, "Native AI returning scout must explicitly emit OrderKind.Reintegrate.");
            Assert.True(reintegrated, "Native AI returning scout must walk home and Reintegrate cleanly without starving.");
        }

        private static void T1_F12_05()
        {
            // Positive control: AllowScouting == true dispatches a scout on acute MaterialSearch
            var wAllow = WorldFixtures.BuildScarcityWorld(out var cAllow, out _, out _, distantHexOffset: 4, exploreDistant: false, discoverDistant: false, startingStone: 0, startingClay: 0, startingTools: 0);
            cAllow.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = true };
            WorldFixtures.ValidateWorld(wAllow);
            var obsAllow = WorldFixtures.Observe(wAllow, cAllow.Player, recommendEconomy: true);
            Assert.True(obsAllow.Settlements[0].InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Urgency >= wAllow.Config.Expeditions.ScoutUrgencyThreshold),
                "Fixture precondition: acute MaterialSearch >= ScoutUrgencyThreshold must be emitted.");
            var decAllow = new HeuristicTribePolicy().Decide(obsAllow, cAllow.Mandate);
            Assert.True(decAllow.Orders.Any(o => o.Kind == OrderKind.Dispatch && o.Entity == cAllow.Id),
                "Positive control: AllowScouting == true must dispatch a scout on acute MaterialSearch.");

            // Negative case: identical world with AllowScouting == false emits zero scout dispatches
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, distantHexOffset: 4, exploreDistant: false, discoverDistant: false, startingStone: 0, startingClay: 0, startingTools: 0);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = false };
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            Assert.True(obs.Settlements[0].InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Urgency >= w.Config.Expeditions.ScoutUrgencyThreshold),
                "Negative test precondition: acute MaterialSearch >= ScoutUrgencyThreshold must be emitted.");
            var decision = new HeuristicTribePolicy().Decide(obs, camp.Mandate);
            Assert.False(decision.Orders.Any(o => o.Kind == OrderKind.Dispatch && o.Entity == camp.Id),
                "Native AI must emit zero scout dispatches when AllowScouting == false.");
        }

        // ==================== F13 ====================

        private static void T1_F13_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: true, startingStone: 0, startingClay: 0, startingTools: 0, startingPots: 0);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = false };
            WorldFixtures.ValidateWorld(w);

            var rec = WorldFixtures.StepTurn(w);
            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id && r.Delivered > 0);
            Assert.NotNull(rep, "Automatic mode must automatically plan and execute a paid Perform Expedition when local Stone/Clay is missing.");
            Assert.Greater(rep.ProvisionFood, 0.0, "Automatic expedition must pay real ProvisionFood.");
            Assert.True(rep.Crew > 0, "Automatic expedition must allocate Crew > 0.");
        }

        private static void T1_F13_02()
        {
            // Positive control: scarce local material under Mode=Automatic runs a delivered expedition
            var wScarce = WorldFixtures.BuildScarcityWorld(out var cScarce, out _, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: true, startingStone: 0, startingClay: 0, startingTools: 0, startingPots: 0);
            cScarce.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = false };
            WorldFixtures.ValidateWorld(wScarce);
            Assert.Greater(ExpeditionEconomy.LegalSites(wScarce, cScarce).Length, 0, "Positive control precondition: LegalSites > 0.");
            var recScarce = WorldFixtures.StepTurn(wScarce);
            Assert.True(recScarce.ExpeditionReports != null && recScarce.ExpeditionReports.Any(r => r.Camp == cScarce.Id && r.Delivered > 0),
                "Positive control: scarce local village under Mode=Automatic must execute a delivered expedition.");

            // Negative case: abundant local material with discovered LegalSites > 0 must NOT run a distant expedition
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: true, startingStone: 100, startingClay: 100, startingTools: 50, startingPots: 50);
            WorldFixtures.SetSurfaceAccessible(w, camp.Tile, MaterialId.Stone, 8000.0);
            WorldFixtures.SetSurfaceAccessible(w, camp.Tile, MaterialId.Clay, 8000.0);
            WorldFixtures.SetSurfaceAccessible(w, camp.Tile, MaterialId.Wood, 8000.0);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = false };
            WorldFixtures.ValidateWorld(w);
            Assert.Greater(ExpeditionEconomy.LegalSites(w, camp).Length, 0, "Precondition: distant discovered LegalSites must exist.");

            var rec = WorldFixtures.StepTurn(w);
            bool ran = rec.ExpeditionReports != null && rec.ExpeditionReports.Any(r => r.Camp == camp.Id && r.Crew > 0);
            Assert.False(ran, "Automatic mode must NOT waste crew/food on a distant expedition when abundant local material exists.");
        }

        private static void T1_F13_03()
        {
            // Positive control: discovered distant source under Mode=Automatic runs a delivered expedition
            var wDisc = WorldFixtures.BuildScarcityWorld(out var cDisc, out _, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: true, startingStone: 0, startingClay: 0, startingTools: 0, startingPots: 0);
            cDisc.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = false };
            WorldFixtures.ValidateWorld(wDisc);
            var recDisc = WorldFixtures.StepTurn(wDisc);
            Assert.True(recDisc.ExpeditionReports != null && recDisc.ExpeditionReports.Any(r => r.Camp == cDisc.Id && r.Delivered > 0),
                "Positive control: discovered distant source under Mode=Automatic must run a delivered expedition.");

            // Negative case: undiscovered distant source (LegalSites == 0, acute MaterialSearch) must NOT run an expedition
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false, startingStone: 0, startingClay: 0, startingTools: 0, startingPots: 0);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = false };
            WorldFixtures.ValidateWorld(w);
            Assert.Equal(ExpeditionEconomy.LegalSites(w, camp).Length, 0, "Precondition: undiscovered distant sources yield LegalSites == 0.");
            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            Assert.True(obs.Settlements[0].InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Urgency >= w.Config.Expeditions.ScoutUrgencyThreshold),
                "Precondition: acute MaterialSearch must be emitted.");

            var rec = WorldFixtures.StepTurn(w);
            bool ran = rec.ExpeditionReports != null && rec.ExpeditionReports.Any(r => r.Camp == camp.Id && r.Delivered > 0);
            Assert.False(ran, "Automatic mode must NEVER extract from an undiscovered distant source.");
        }

        private static void T1_F13_04()
        {
            // Positive control: surplus-food village under Mode=Automatic MUST run a delivered expedition
            var wSurplus = WorldFixtures.BuildScarcityWorld(out var cSurplus, out _, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: true, startingStone: 0, startingClay: 0, startingTools: 0, startingPots: 0);
            cSurplus.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = false };
            WorldFixtures.ValidateWorld(wSurplus);
            var recSurplus = WorldFixtures.StepTurn(wSurplus);
            Assert.True(recSurplus.ExpeditionReports != null && recSurplus.ExpeditionReports.Any(r => r.Camp == cSurplus.Id && r.Delivered > 0),
                "Positive control: surplus-food village under Mode=Automatic must execute a delivered expedition.");

            // Scarce-food pair: arid uncultivated tiles with genuinely tight food where meals & Protected clothing bind
            var wAuto = WorldFixtures.BuildFoodScarceWorld(out var cAuto, out _, distantHexOffset: 3, population: 350, foodYears: 0.4);
            cAuto.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = false };
            WorldFixtures.ValidateWorld(wAuto);

            Assert.Greater(ExpeditionEconomy.LegalSites(wAuto, cAuto).Length, 0, "Scarce-food precondition: LegalSites > 0.");
            var obsPre = WorldFixtures.Observe(wAuto, cAuto.Player, recommendEconomy: true);
            Assert.True(obsPre.Settlements[0].InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Urgency >= wAuto.Config.Expeditions.ScoutUrgencyThreshold),
                "Scarce-food precondition: acute MaterialSearch must be emitted.");

            var wOff = SaveRoundTrip.Clone(wAuto);
            var cOff = wOff.Camps.First(c => c.Id == cAuto.Id);
            cOff.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 25, AllowScouting = false };

            var recAuto = WorldFixtures.StepTurn(wAuto);
            WorldFixtures.StepTurn(wOff);

            Assert.Less(cOff.FoodNeedsMetRatio, 0.95, "Fixture sanity: scarce-food arid baseline must genuinely experience food scarcity.");
            double provFood = recAuto.ExpeditionReports?.Where(r => r.Camp == cAuto.Id).Sum(r => r.ProvisionFood) ?? 0.0;
            Assert.AtMost(provFood, 1e-6, "Automatic mode must not spend expedition ProvisionFood when survival meals and Protected clothing are food-scarce.");
            Assert.AtLeast(cAuto.FoodNeedsMetRatio, cOff.FoodNeedsMetRatio - 1e-6, "Automatic mode must not degrade FoodNeedsMetRatio vs Mode=Off.");
            Assert.AtLeast(cAuto.ClothPerCapita, cOff.ClothPerCapita - 1e-6, "Automatic mode must not starve Protected clothing coverage vs Mode=Off.");
            Assert.AtLeast(cAuto.Inventory.Cloth, cOff.Inventory.Cloth - 1e-6, "Automatic mode must not starve Cloth inventory vs Mode=Off.");
        }

        private static void T1_F13_05()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: true, startingStone: 0, startingClay: 0, startingTools: 0, startingPots: 0);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 25, AllowScouting = false };
            WorldFixtures.ValidateWorld(w);

            Assert.Greater(ExpeditionEconomy.LegalSites(w, camp).Length, 0, "Precondition: LegalSites > 0.");
            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            Assert.True(obs.Settlements[0].InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Urgency >= w.Config.Expeditions.ScoutUrgencyThreshold),
                "Precondition: acute MaterialSearch must be emitted.");

            var rec = WorldFixtures.StepTurn(w);
            Assert.True(rec.ExpeditionReports == null || rec.ExpeditionReports.Count == 0,
                "Mode=Off must execute zero expeditions even with acute material shortfall and discovered distant sources.");
        }

        // ==================== F14 ====================

        private static void T1_F14_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int rememberedTile, out _, distantHexOffset: 4, exploreDistant: true, discoverDistant: false);
            int fogTile = w.Map.At(20, 14);
            var obs = WorldFixtures.Observe(w, camp.Player);
            Assert.True(TileDetails.IsRemembered(obs, rememberedTile), "Explored tile outside live vision must return IsRemembered == true.");
            Assert.False(TileDetails.IsRemembered(obs, fogTile), "Never-seen fog tile must return IsRemembered == false.");
            Assert.False(TileDetails.IsRemembered(obs, camp.Tile), "Live visible camp tile must return IsRemembered == false.");
        }

        private static void T1_F14_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 4, exploreDistant: true, discoverDistant: false);
            WorldFixtures.SetSurfaceAccessible(w, stoneTile, MaterialId.Stone, 7654.0);
            WorldFixtures.AddKnowledge(w, camp.People, stoneTile, MaterialId.Stone, observedBand: 4, discoveredDays: 0.0, surveyedDays: 365.0);
            w.Days = 1095.0; // 2 years old
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player);
            string desc = TileDetails.DescribeRemembered(obs, stoneTile);
            Assert.Contains(desc, "Stone", "DescribeRemembered must display discovered Stone material.");
            Assert.Contains(desc, Knowledge.Bands[4], "DescribeRemembered must display ObservedBand label.");
            double actualStock = w.Resources.SurfaceAccessible(stoneTile, MaterialId.Stone);
            Assert.NotContains(desc, Math.Round(actualStock).ToString(System.Globalization.CultureInfo.InvariantCulture),
                "DescribeRemembered must not expose live unseen stock numbers.");
        }

        private static void T1_F14_03()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 4, exploreDistant: true, discoverDistant: false);
            camp.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot
                {
                    Tile = stoneTile,
                    SurveyedDays = 365.0,
                    FreshwaterSource = FreshwaterSource.River,
                    FreshwaterBand = 3,
                    PastureForageBand = 4,
                    WildHerdSpecies = "antelope",
                    WildHerdBand = 2,
                    SiteSupportBand = 3,
                    HasObservedClaim = false
                }
            };
            w.Days = 730.0;
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player);
            string desc = TileDetails.DescribeRemembered(obs, stoneTile);
            Assert.Contains(desc, "SURVEY", "DescribeRemembered must render dated SurveyMemory summary.");
            Assert.Contains(desc, "River", "DescribeRemembered survey summary must reflect FreshwaterSource.");
        }

        private static void T1_F14_04()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _);
            var h = WorldFixtures.AddHunter(w, camp, w.Map.At(9, 8), 20);
            int dest = w.Map.At(10, 8);
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player);
            var q = new[] { new Order(OrderKind.Prospect, h.Id, destination: dest) };
            string descOrigin = TileDetails.Describe(obs, h.Tile, q);
            string descDest = TileDetails.Describe(obs, dest, q);
            Assert.Contains(descOrigin, "QUEUED", "Origin tile must show QUEUED Prospect.");
            Assert.Contains(descOrigin, "Prospect", "Origin tile must name Prospect.");
            Assert.Contains(descDest, "QUEUED", "Destination tile must show QUEUED Prospect.");
            Assert.Contains(descDest, "Prospect", "Destination tile must name Prospect.");
        }

        private static void T1_F14_05()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, exploreDistant: true, discoverDistant: false);
            int visTile = w.Map.At(9, 8); // distance 1 -> visible
            WorldFixtures.SetSurfaceAccessible(w, visTile, MaterialId.Stone, 4000.0);
            WorldFixtures.AddDepositBody(w, id: 1405, tile: visTile, material: MaterialId.Copper, quantity: 4000.0, exposure: 10000, burial: BurialDepth.Deep);
            WorldFixtures.AddKnowledge(w, camp.People, visTile, MaterialId.Stone, observedBand: 4);
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player);
            string desc = TileDetails.Describe(obs, visTile, null);
            Assert.Contains(desc, "Stone", "Visible tile with discovered Stone must show Stone.");
            Assert.NotContains(desc, "Copper", "Visible tile must never leak deep/undiscovered Copper.");
        }

        // ==================== F15 ====================

        private static void T1_F15_01()
        {
            var w = WorldFixtures.BuildCompactGeneratedWorld("CivicGovernanceOpeningConfig.json", seed: 11, width: 36, height: 20, players: 3);
            for (int t = 0; t < 4; t++)
            {
                var ai = AiPlanning.Decide(w);
                foreach (var kv in ai.Orders)
                {
                    var obs = WorldFixtures.Observe(w, kv.Key);
                    foreach (var o in kv.Value)
                        Assert.Null(OrderRules.Validate(obs, o), $"AI order {o} for player {kv.Key} on turn {w.Turn} must be valid.");
                }
                WorldFixtures.StepTurn(w, ai.Orders.ToDictionary(k => k.Key, k => k.Value.Select(o => o.Copy()).ToList()));
            }
        }

        private static void T1_F15_02()
        {
            var wScalar = WorldFixtures.BuildCompactGeneratedWorld("CivicGovernanceOpeningConfig.json", seed: 17, width: 36, height: 20, players: 3);
            var wPar = SaveRoundTrip.Clone(wScalar);
            var exec1 = new PhaseExecution(1);
            var exec4 = new PhaseExecution(4, partitionSize: 1, reversePartitions: true, parallelThreshold: 1);

            for (int t = 0; t < 3; t++)
            {
                WorldFixtures.StepAiTurn(wScalar, exec1);
                WorldFixtures.StepAiTurn(wPar, exec4);
            }
            Assert.Equal(SaveCodec.Fingerprint(wPar), SaveCodec.Fingerprint(wScalar),
                "4-worker reversed PhaseExecution must produce bit-identical Fingerprint to scalar.");
        }

        private static void T1_F15_03()
        {
            var wFull = WorldFixtures.BuildCompactGeneratedWorld("CivicGovernanceOpeningConfig.json", seed: 23, width: 36, height: 20, players: 3);
            var wSplit = SaveRoundTrip.Clone(wFull);

            for (int t = 0; t < 2; t++)
            {
                WorldFixtures.StepAiTurn(wFull);
                WorldFixtures.StepAiTurn(wSplit);
            }
            wSplit = SaveRoundTrip.Clone(wSplit);
            for (int t = 0; t < 2; t++)
            {
                WorldFixtures.StepAiTurn(wFull);
                WorldFixtures.StepAiTurn(wSplit);
            }
            Assert.Equal(SaveCodec.Fingerprint(wSplit), SaveCodec.Fingerprint(wFull),
                "Save/load continuation mid-run must match uninterrupted execution bit-for-bit.");
        }

        private static void T1_F15_04()
        {
            var wDirect = WorldFixtures.BuildCompactGeneratedWorld("CivicGovernanceOpeningConfig.json", seed: 29, width: 36, height: 20, players: 3);
            var wDraft = SaveRoundTrip.Clone(wDirect);

            for (int t = 0; t < 2; t++)
            {
                var ai = AiPlanning.Decide(wDirect, null, excludedPlayer: 0);
                var submitted = ai.Orders.ToDictionary(k => k.Key, k => k.Value.Select(o => o.Copy()).ToList());
                submitted[0] = new List<Order>();
                var prep = TurnPlanner.Prepare(wDirect, submitted, ai.Traces, null);
                new TurnResolver().Resolve(wDirect, prep);
                TurnResolver.Invariants(wDirect);

                WorldFixtures.StepDraftTurn(wDraft, excludedPlayer: 0, playerOrders: new List<Order>());
            }
            Assert.Equal(SaveCodec.Fingerprint(wDraft), SaveCodec.Fingerprint(wDirect),
                "Draft -> Prepare(draft) -> Resolve must match direct Prepare -> Resolve bit-for-bit.");
        }

        private static void T1_F15_05()
        {
            string[] profiles = { "OpeningConfig.json", "CivicGovernanceOpeningConfig.json", "AnnualLandFoodOpeningConfig.json" };
            foreach (string profile in profiles)
            {
                var w = WorldFixtures.BuildCompactGeneratedWorld(profile, seed: 31, width: 36, height: 20, players: 2);
                WorldFixtures.StepAiTurn(w);
                TurnResolver.Invariants(w);
            }
        }
    }
}
