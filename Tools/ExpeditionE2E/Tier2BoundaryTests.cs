using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Anthropocene.Simulation;

namespace Anthropocene.ExpeditionE2E
{
    internal static class Tier2BoundaryTests
    {
        public static List<E2ETestCase> All()
        {
            return new List<E2ETestCase>
            {
                // Config & Settings Validation Boundaries (F01 / E01, E02)
                new E2ETestCase("T2-E01-01", 2, "F01", "E01: Legacy save without Expeditions loads null and resolves bit-identically across 3 turns", T2_E01_01),
                new E2ETestCase("T2-E02-01", 2, "F01", "E02: Enabled world with zero active plans matches baseline single-loop resolution", T2_E02_01),
                new E2ETestCase("T2-F01-01", 2, "F01", "ExpeditionSettings.Validate rejects ProspectRadius < 0 and > 4", T2_F01_01),
                new E2ETestCase("T2-F01-02", 2, "F01", "ExpeditionSettings.Validate rejects invalid ranges and PotteryRangeBonus overflow", T2_F01_02),
                new E2ETestCase("T2-F01-03", 2, "F01", "ExpeditionSettings.Validate rejects invalid CrewFraction, MaxTransitLoss, HazardRate", T2_F01_03),
                new E2ETestCase("T2-F01-04", 2, "F01", "ExpeditionSettings.Validate rejects NaN/Infinity/non-positive physical scale params", T2_F01_04),
                new E2ETestCase("T2-F01-05", 2, "F01", "ExpeditionSettings.Validate rejects invalid MaxSurveyEntries, LossPerExtraHex, Urgency, negatives", T2_F01_05),

                // Persistence & Save Integrity Boundaries (F02 / E03)
                new E2ETestCase("T2-E03-01", 2, "F02", "E03: Corrupted save XML with MaxCrewPercent=150 throws InvalidOperationException on Load", T2_E03_01),
                new E2ETestCase("T2-E03-02", 2, "F02", "E03: Corrupted save XML with Target pointing to Copper throws InvalidOperationException on Load", T2_E03_02),
                new E2ETestCase("T2-F02-01", 2, "F02", "Corrupted save XML with Mode=Automatic and TargetTile=5 throws on Load", T2_F02_01),
                new E2ETestCase("T2-F02-02", 2, "F02", "Hunter ScoutTargetTile==0 survives save/load as 0 while legacy missing element loads -1", T2_F02_02),
                new E2ETestCase("T2-F02-03", 2, "F02", "Corrupted save XML with duplicate SurveyMemory tile throws InvalidOperationException on Load", T2_F02_03),

                // Observation Schema 32, Zero-Omniscience & Privacy Boundaries (F03, F05 / E04, E05, E06)
                new E2ETestCase("T2-E04-01", 2, "F03", "E04: Paired-hidden-map mutation yields bit-identical obs, InformationNeeds, JSON, AI orders", T2_E04_01),
                new E2ETestCase("T2-E05-01", 2, "F03", "E05: Foreign player receives zero rival expedition, survey, knowledge, or scout data", T2_E05_01),
                new E2ETestCase("T2-E06-01", 2, "F03", "E06: Mutating returned AgentObservation/DTO arrays leaves world Fingerprint untouched", T2_E06_01),
                new E2ETestCase("T2-F03-01", 2, "F03", "ObservationContract.Deserialize rejects Schema 31 and 33 with InvalidDataException", T2_F03_01),
                new E2ETestCase("T2-F03-02", 2, "F03", "ObservationDto JSON with Expeditions==null reports disabled and empty expedition arrays", T2_F03_02),

                // Action Contract & Policy Validation Boundaries (F04 / E07, E08)
                new E2ETestCase("T2-E07-01", 2, "F04", "E07: Prospect on wild herd + adjacent fishery yields zero hunt and zero fish harvest", T2_E07_01),
                new E2ETestCase("T2-E08-01", 2, "F04", "E08: OrderRules.Validate rejects Prospect for Camp, disabled, Pop!=0, Target>=0, unreachable", T2_E08_01),
                new E2ETestCase("T2-E08-02", 2, "F04", "E08: EconomicIntents.Validate rejects undiscovered, d=1, out-of-range, Copper, fog-blocked Target", T2_E08_02),
                new E2ETestCase("T2-F04-01", 2, "F04", "EconomicIntents.Validate rejects out-of-bounds MaxCrewPercent and custom cap clamps default", T2_F04_01),
                new E2ETestCase("T2-F04-02", 2, "F04", "EconomicIntents.Validate rejects non-Target modes carrying TargetTile!=-1 or TargetMaterial!=None", T2_F04_02),
                new E2ETestCase("T2-F04-03", 2, "F04", "Automated camp with stale saved Target policy sanitizes cleanly via TurnPlanner.Prepare", T2_F04_03),

                // InformationNeed Boundaries (F05)
                new E2ETestCase("T2-F05-01", 2, "F05", "Well-supplied camp with partners emits zero acute high-urgency InformationNeeds", T2_F05_01),
                new E2ETestCase("T2-F05-02", 2, "F05", "InformationNeeds remain empty when Expeditions == null", T2_F05_02),
                new E2ETestCase("T2-F05-03", 2, "F05", "InformationNeeds are deterministically ordered highest urgency first", T2_F05_03),
                new E2ETestCase("T2-F05-04", 2, "F05", "InformationNeed Urgency and Severity are finite and bounded in [0, 1]", T2_F05_04),
                new E2ETestCase("T2-F05-05", 2, "F05", "MaterialSearch not emitted when ample local stock or zero demand exists", T2_F05_05),

                // Prospecting & Copper/Deep Discovery Boundaries (F06, F07 / E09)
                new E2ETestCase("T2-E09-01", 2, "F07", "E09: BurialDepth.Deep deposit with Exposure>0 is never discovered on prospecting", T2_E09_01),
                new E2ETestCase("T2-E09-02", 2, "F07", "E09: Shallow/Surface deposit with Exposure==0 is never discovered on prospecting", T2_E09_02),
                new E2ETestCase("T2-E09-03", 2, "F07", "E09: Exposed shallow Copper hidden before CopperWorking and discovered immediately after", T2_E09_03),
                new E2ETestCase("T2-F06-01", 2, "F06", "Non-traversable Mountain/Ocean tiles in Prospect radius-1 are skipped cleanly", T2_F06_01),
                new E2ETestCase("T2-F06-02", 2, "F06", "ProspectRadius=0 restricts explicit OrderKind.Prospect to radius 0 only", T2_F06_02),
                new E2ETestCase("T2-F06-03", 2, "F06", "Reintegrated Hunter on that turn does not prospect", T2_F06_03),
                new E2ETestCase("T2-F07-01", 2, "F07", "ResourceCatalog.Discoverable(MaterialId.None, ...) returns false without throwing", T2_F07_01),
                new E2ETestCase("T2-F07-02", 2, "F07", "Tile with Deep body first and exposed Shallow body second discovers only Shallow body", T2_F07_02),

                // SurveyMemory LRU, Physical Expiry & Fission Boundaries (F08 / E10, E11)
                new E2ETestCase("T2-E10-01", 2, "F08", "E10: Surveying 257 distinct tiles caps SurveyMemory at 256 and evicts oldest deterministically", T2_E10_01),
                new E2ETestCase("T2-E10-02", 2, "F08", "E10: SmoothCalendar preserves SurveyMemory at 99yr and expires at >100yr while MaterialKnowledge persists", T2_E10_02),
                new E2ETestCase("T2-E11-01", 2, "F08", "E11: Fission daughter receives detached copies of MaterialKnowledge and SurveyMemory", T2_E11_01),
                new E2ETestCase("T2-F08-01", 2, "F08", "Re-surveying memorized tile updates snapshot in-place with zero duplicate tile entries", T2_F08_01),
                new E2ETestCase("T2-F08-02", 2, "F08", "MaxSurveyEntriesPerSociety=4 enforces exact LRU bound Count==4", T2_F08_02),

                // Pottery Carry Endurance & Invariants Boundaries (F09 / E12)
                new E2ETestCase("T2-E12-01", 2, "F09", "E12: Camp at CampProvisionReserveTurns floor creates zero imaginary departure provisions", T2_E12_01),
                new E2ETestCase("T2-E12-02", 2, "F09", "E12: Pottery depreciation during turn never trips Invariants under Legacy or Physical demography", T2_E12_02),
                new E2ETestCase("T2-F09-01", 2, "F09", "Excess Pots clamp potteryCoverage at 1.0 (never exceeding 1 + PotteryCarryBonus)", T2_F09_01),
                new E2ETestCase("T2-F09-02", 2, "F09", "Detached Hunter beyond SupplyRange consumes carried food and retains starvation risk", T2_F09_02),
                new E2ETestCase("T2-F09-03", 2, "F09", "With Expeditions==null, Pots grant zero Pottery carry bonus", T2_F09_03),

                // Analytical Expedition Physics, Routing, Storage & Hazards Boundaries (F10 / E13, E14, E15, E16)
                new E2ETestCase("T2-E13-01", 2, "F10", "E13: Local d<=1 extraction strictly dominates Perform Expedition at d=2,4,6 per worker-year", T2_E13_01),
                new E2ETestCase("T2-E14-01", 2, "F10", "E14: Insufficient post-meal food scales expedition crew down or cancels without starving meals", T2_E14_01),
                new E2ETestCase("T2-E14-02", 2, "F10", "E14: Camp near MinimumCamp with zero uncommitted Gatherers cancels expedition cleanly", T2_E14_02),
                new E2ETestCase("T2-E15-01", 2, "F10", "E15: GoodsStorageEnabled with tight Pot space respects room caps without destroying stock", T2_E15_01),
                new E2ETestCase("T2-E16-01", 2, "F10", "E16: HazardRate 0 adds 0 mortality while 0.05 adds positive mortality with conserved ledger", T2_E16_01),
                new E2ETestCase("T2-F10-01", 2, "F10", "Source at d=EffectiveRange is legal/extractable; d=EffectiveRange+1 is illegal/excluded", T2_F10_01),
                new E2ETestCase("T2-F10-02", 2, "F10", "HardMaxRange caps EffectiveRange when BaseExpeditionRange + PotteryRangeBonus > HardMaxRange", T2_F10_02),
                new E2ETestCase("T2-F10-03", 2, "F10", "Path blocked by unexplored fog is unreachable despite raw hex distance <= BaseExpeditionRange", T2_F10_03),

                // Contention, Subdivision & Native AI Boundaries (F11, F12, F14 / E17, E18, E19, E22)
                new E2ETestCase("T2-E17-01", 2, "F11", "E17: Local + 2 distant camps split finite 50 Stone with local priority and zero entity-ID bias", T2_E17_01),
                new E2ETestCase("T2-E18-01", 2, "F11", "E18: 20yr vs 2x10yr expedition yields scale with dt and scalar vs 4-worker reversed match", T2_E18_01),
                new E2ETestCase("T2-E19-01", 2, "F12", "E19: Camp at MinimumCamp+1 or food reserve floor does not dispatch scout despite MaterialSearch", T2_E19_01),
                new E2ETestCase("T2-E19-02", 2, "F12", "E19: Native AI never dispatches more than 1 active scout per camp under concurrent needs", T2_E19_02),
                new E2ETestCase("T2-E19-03", 2, "F12", "E19: Native AI does not dispatch dedicated scout solely for ContactRouteSearch", T2_E19_03),
                new E2ETestCase("T2-E22-01", 2, "F14", "E22: TileDetails.DescribeRemembered shows dated material/survey without unseen occupants/stock", T2_E22_01)
            };
        }

        // ==================== Config & Settings Validation ====================

        private static void T2_E01_01()
        {
            var wBase = WorldFixtures.BuildCompactGeneratedWorld("OpeningConfig.json", seed: 101, width: 32, height: 18, players: 2);
            byte[] stripped = SaveXmlTools.StripElements(SaveCodec.Save(wBase), SaveXmlTools.AllExpeditionElementNames);
            var wLegacy = SaveCodec.Load(stripped);
            Assert.Null(wLegacy.Config.Expeditions, "Legacy stripped save must load with Expeditions == null.");

            for (int t = 0; t < 3; t++)
            {
                WorldFixtures.StepAiTurn(wBase);
                WorldFixtures.StepAiTurn(wLegacy);
            }
            Assert.Equal(SaveCodec.Fingerprint(wLegacy), SaveCodec.Fingerprint(wBase),
                "Legacy save stripped of expedition elements must resolve bit-identically across 3 turns.");
        }

        private static void T2_E02_01()
        {
            var wDisabled = WorldFixtures.BuildScarcityWorld(out var cDis, out _, out _, expeditionsEnabled: false);
            var wEnabled = WorldFixtures.BuildScarcityWorld(out var cEn, out _, out _, expeditionsEnabled: true);
            cEn.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            WorldFixtures.ValidateWorld(wDisabled);
            WorldFixtures.ValidateWorld(wEnabled);

            var recDis = WorldFixtures.StepTurn(wDisabled);
            var recEn = WorldFixtures.StepTurn(wEnabled);

            Assert.True(recDis.ExpeditionReports == null || recDis.ExpeditionReports.Count == 0, "Disabled baseline must emit zero reports.");
            Assert.True(recEn.ExpeditionReports == null || recEn.ExpeditionReports.Count == 0, "Zero active plans must emit zero reports.");
            Assert.Equal(cEn.Population, cDis.Population, "Population must match disabled baseline.");
            Assert.NearAbs(cEn.Food, cDis.Food, 1e-9, "Camp Food must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.Stone, cDis.Inventory.Stone, 1e-9, "Stone inventory must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.Clay, cDis.Inventory.Clay, 1e-9, "Clay inventory must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.Wood, cDis.Inventory.Wood, 1e-9, "Wood inventory must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.Tools, cDis.Inventory.Tools, 1e-9, "Tools inventory must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.Pots, cDis.Inventory.Pots, 1e-9, "Pots inventory must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.Cloth, cDis.Inventory.Cloth, 1e-9, "Cloth inventory must match disabled baseline.");
            Assert.NearAbs(cEn.Inventory.HousingMaterial, cDis.Inventory.HousingMaterial, 1e-9, "HousingMaterial inventory must match disabled baseline.");
            Assert.Equal(recEn.Growth, recDis.Growth, "Growth must match disabled baseline.");
            Assert.Equal(recEn.Deaths, recDis.Deaths, "Deaths must match disabled baseline.");
            Assert.Equal(recEn.Production.Count, recDis.Production.Count, "Production receipts must match disabled baseline.");
            Assert.Equal(recEn.MaterialTransfers.Count, recDis.MaterialTransfers.Count, "MaterialTransfers must match disabled baseline.");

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
                "Enabled Mode=Off zero-plan resolution must produce identical fingerprint to disabled single-loop baseline.");
        }

        private static void T2_F01_01()
        {
            var sNeg = new ExpeditionSettings { ProspectRadius = -1 };
            Assert.Throws<InvalidOperationException>(() => sNeg.Validate(), "ProspectRadius = -1 must fail Validate().");
            var sHigh = new ExpeditionSettings { ProspectRadius = 5 };
            Assert.Throws<InvalidOperationException>(() => sHigh.Validate(), "ProspectRadius = 5 must fail Validate().");
            new ExpeditionSettings { ProspectRadius = 0 }.Validate();
            new ExpeditionSettings { ProspectRadius = 4 }.Validate();
        }

        private static void T2_F01_02()
        {
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { BaseExpeditionRange = 1 }.Validate(), "BaseExpeditionRange < 2");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { BaseExpeditionRange = 9, HardMaxRange = 8 }.Validate(), "BaseExpeditionRange > HardMaxRange");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { HardMaxRange = 17 }.Validate(), "HardMaxRange > 16");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { PotteryRangeBonus = -1 }.Validate(), "PotteryRangeBonus < 0");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { PotteryRangeBonus = 17 }.Validate(), "PotteryRangeBonus > 16");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { PotteryRangeBonus = int.MaxValue }.Validate(), "PotteryRangeBonus = int.MaxValue overflow guard");
        }

        private static void T2_F01_03()
        {
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { MaxExpeditionCrewFraction = 0.0 }.Validate(), "MaxExpeditionCrewFraction == 0");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { MaxExpeditionCrewFraction = -0.1 }.Validate(), "MaxExpeditionCrewFraction < 0");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { MaxExpeditionCrewFraction = 0.51 }.Validate(), "MaxExpeditionCrewFraction > 0.5");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { MaxTransitLoss = -0.01 }.Validate(), "MaxTransitLoss < 0");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { MaxTransitLoss = 1.0 }.Validate(), "MaxTransitLoss >= 1");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { ExpeditionHazardRatePerYear = -0.01 }.Validate(), "HazardRate < 0");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { ExpeditionHazardRatePerYear = 1.0 }.Validate(), "HazardRate >= 1");
        }

        private static void T2_F01_04()
        {
            double[] bads = { double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0.0, -1.0 };
            foreach (double b in bads)
            {
                Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { SurveyMemoryYears = b }.Validate(), "SurveyMemoryYears=" + b);
                Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { TravelDaysPerHex = b }.Validate(), "TravelDaysPerHex=" + b);
                Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { TripCycleDays = b }.Validate(), "TripCycleDays=" + b);
                Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { BaseHaulPerWorkerYear = b }.Validate(), "BaseHaulPerWorkerYear=" + b);
                Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { PotsPerResident = b }.Validate(), "PotsPerResident=" + b);
            }
        }

        private static void T2_F01_05()
        {
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { MaxSurveyEntriesPerSociety = 0 }.Validate(), "MaxSurveyEntriesPerSociety == 0");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { MaxSurveyEntriesPerSociety = -5 }.Validate(), "MaxSurveyEntriesPerSociety < 0");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { LossPerExtraHex = -0.01 }.Validate(), "LossPerExtraHex < 0");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { LossPerExtraHex = 1.01 }.Validate(), "LossPerExtraHex > 1");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { ScoutUrgencyThreshold = -0.01 }.Validate(), "ScoutUrgencyThreshold < 0");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { ScoutUrgencyThreshold = 1.01 }.Validate(), "ScoutUrgencyThreshold > 1");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { RuggednessTravelScale = -0.01 }.Validate(), "RuggednessTravelScale < 0");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { PotteryCarryBonus = -0.01 }.Validate(), "PotteryCarryBonus < 0");
            Assert.Throws<InvalidOperationException>(() => new ExpeditionSettings { ExtraProvisionFoodPerWorkerYear = -0.01 }.Validate(), "ExtraProvisionFoodPerWorkerYear < 0");
        }

        // ==================== Persistence & Save Integrity ====================

        private static void T2_E03_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 20, AllowScouting = true };
            WorldFixtures.ValidateWorld(w);

            byte[] corrupted = SaveXmlTools.TransformXml(SaveCodec.Save(w), doc =>
            {
                var pol = SaveXmlTools.FindFirst(doc, "ExpeditionPolicy");
                var el = pol.Elements().First(e => e.Name.LocalName == "MaxCrewPercent");
                el.Value = "150";
            });
            Assert.Throws<InvalidOperationException>(() => SaveCodec.Load(corrupted),
                "Save with MaxCrewPercent=150 must throw InvalidOperationException on SaveCodec.Load.");
        }

        private static void T2_E03_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20 };
            WorldFixtures.ValidateWorld(w);

            byte[] corrupted = SaveXmlTools.TransformXml(SaveCodec.Save(w), doc =>
            {
                var pol = SaveXmlTools.FindFirst(doc, "ExpeditionPolicy");
                var el = pol.Elements().First(e => e.Name.LocalName == "TargetMaterial");
                el.Value = "Copper";
            });
            Assert.Throws<InvalidOperationException>(() => SaveCodec.Load(corrupted),
                "Save with Target pointing to Copper must throw InvalidOperationException on SaveCodec.Load.");
        }

        private static void T2_F02_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 20 };
            WorldFixtures.ValidateWorld(w);

            byte[] corrupted = SaveXmlTools.TransformXml(SaveCodec.Save(w), doc =>
            {
                var pol = SaveXmlTools.FindFirst(doc, "ExpeditionPolicy");
                var el = pol.Elements().First(e => e.Name.LocalName == "TargetTile");
                el.Value = "5";
            });
            Assert.Throws<InvalidOperationException>(() => SaveCodec.Load(corrupted),
                "Save with Mode=Automatic and leftover TargetTile=5 must throw InvalidOperationException on Load.");
        }

        private static void T2_F02_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _);
            var h = WorldFixtures.AddHunter(w, camp, w.Map.At(9, 8), 20, objective: ScoutObjective.MaterialSearch, scoutTargetTile: 0, scoutHomeReturn: false);
            WorldFixtures.ValidateWorld(w);

            byte[] bytes = SaveCodec.Save(w);
            var loaded = SaveCodec.Load(bytes);
            Assert.Equal(loaded.Hunters.First(x => x.Id == h.Id).ScoutTargetTile, 0,
                "Valid ScoutTargetTile == 0 must survive save/load as 0.");

            byte[] legacyBytes = SaveXmlTools.TransformXml(bytes, doc =>
            {
                foreach (var el in doc.Descendants().Where(e => string.Equals(e.Name.LocalName, "ScoutTargetTile", StringComparison.Ordinal)).ToList())
                    el.Remove();
            });
            var legacyLoaded = SaveCodec.Load(legacyBytes);
            Assert.Equal(legacyLoaded.Hunters.First(x => x.Id == h.Id).ScoutTargetTile, -1,
                "Legacy save without <ScoutTargetTile> must load as -1.");
        }

        private static void T2_F02_03()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _);
            camp.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot { Tile = stoneTile, SurveyedDays = 365.0, FreshwaterBand = 2, PastureForageBand = 2, SiteSupportBand = 2 }
            };
            WorldFixtures.ValidateWorld(w);

            byte[] corrupted = SaveXmlTools.TransformXml(SaveCodec.Save(w), doc =>
            {
                var mem = SaveXmlTools.FindFirst(doc, "SurveyMemory");
                var first = mem.Elements().First();
                mem.Add(new XElement(first));
            });
            Assert.Throws<InvalidOperationException>(() => SaveCodec.Load(corrupted),
                "Save with duplicate Tile entries in SurveyMemory must throw InvalidOperationException on Load.");
        }

        // ==================== Zero-Omniscience & Privacy ====================

        private static void T2_E04_01()
        {
            var cfg = WorldFixtures.BaseConfig(width: 28, height: 18, players: 2, expeditionsEnabled: true, fission: false, trade: true);
            var wA = WorldFixtures.CreateEmptyWorld(cfg, 401);
            WorldFixtures.CreateResourceState(wA);
            int p0Tile = wA.Map.At(4, 8);
            int p1Tile = wA.Map.At(20, 8);
            int unseenTile = wA.Map.At(14, 8); // distance 10 from p0 — completely unseen
            WorldFixtures.SetSurfaceAccessible(wA, unseenTile, MaterialId.Stone, 2000.0);

            var c0A = WorldFixtures.AddVillage(wA, 0, p0Tile, population: 300, stone: 0, clay: 0, tools: 0, exploreRadius: 2);
            var c1A = WorldFixtures.AddVillage(wA, 1, p1Tile, population: 300, stone: 50, clay: 50, exploreRadius: 2);
            WorldFixtures.ValidateWorld(wA);

            var wB = SaveRoundTrip.Clone(wA);
            // Heavily mutate ONLY unseen tiles, unseen deposits, unseen wild herds, and rival stores in wB
            wB.Tiles[unseenTile].Food = 1.0;
            wB.Tiles[unseenTile].PotentialFood = 2.0;
            WorldFixtures.SetSurfaceAccessible(wB, unseenTile, MaterialId.Stone, 9000.0);
            WorldFixtures.SetSurfaceAccessible(wB, unseenTile, MaterialId.Clay, 8000.0);
            WorldFixtures.AddDepositBody(wB, id: 40101, tile: unseenTile, material: MaterialId.Copper, quantity: 6000.0, exposure: 10000, burial: BurialDepth.Shallow);
            WorldFixtures.AddWildHerd(wB, unseenTile, "antelope", animals: 90);
            var c1B = wB.Camps.First(c => c.Player == 1);
            c1B.PlantFood *= 3.0;
            c1B.Inventory.Stone = 999.0;
            WorldFixtures.ValidateWorld(wB);

            var obsA = WorldFixtures.Observe(wA, 0, recommendEconomy: true);
            var obsB = WorldFixtures.Observe(wB, 0, recommendEconomy: true);
            string jsonA = ObservationContract.Serialize(obsA, c0A.Mandate);
            string jsonB = ObservationContract.Serialize(obsB, wB.Camps.First(c => c.Player == 0).Mandate);
            Assert.Equal(jsonB, jsonA, "Mutating unseen map/deposits/herds/rival stores must produce bit-identical ObservationDto JSON.");

            var decA = new HeuristicTribePolicy().Decide(obsA, c0A.Mandate);
            var decB = new HeuristicTribePolicy().Decide(obsB, wB.Camps.First(c => c.Player == 0).Mandate);
            string ordA = string.Join(";", decA.Orders.Select(o => o.ToString()));
            string ordB = string.Join(";", decB.Orders.Select(o => o.ToString()));
            Assert.Equal(ordB, ordA, "Mutating unseen map must produce identical HeuristicTribePolicy orders.");
            Assert.NotNull(c1A, "Rival camp exists.");
        }

        private static void T2_E05_01()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 2, expeditionsEnabled: true);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 501);
            WorldFixtures.CreateResourceState(w);
            int p0Tile = w.Map.At(5, 8);
            int p1Tile = w.Map.At(8, 8);
            int stoneTile = w.Map.At(2, 8);
            WorldFixtures.SetSurfaceAccessible(w, stoneTile, MaterialId.Stone, 4000.0);
            var c0 = WorldFixtures.AddVillage(w, 0, p0Tile, stone: 0, clay: 0, tools: 0, exploreRadius: 4);
            var c1 = WorldFixtures.AddVillage(w, 1, p1Tile, stone: 300, clay: 300, tools: 100, exploreRadius: 4);
            WorldFixtures.AddKnowledge(w, c0.People, stoneTile, MaterialId.Stone, observedBand: 4);
            c0.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot { Tile = stoneTile, SurveyedDays = 100.0, FreshwaterBand = 3, PastureForageBand = 2, SiteSupportBand = 3 }
            };
            var h0 = WorldFixtures.AddHunter(w, c0, w.Map.At(7, 8), 20, objective: ScoutObjective.PastureSearch, scoutTargetTile: stoneTile, scoutHomeReturn: true);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 21, AllowScouting = false };
            WorldFixtures.ValidateWorld(w);

            var obs1 = WorldFixtures.Observe(w, c1.Player, recommendEconomy: true);
            Assert.Equal(obs1.DiscoveredDistantSources.Length, 0, "Foreign player must see 0 rival discovered distant sources.");
            Assert.Equal(obs1.SurveyedTiles.Length, 0, "Foreign player must see 0 rival surveyed tiles.");
            var fh = obs1.ForeignHunters.First(x => x.Id == h0.Id);
            Assert.Equal(fh.ScoutObjective, ScoutObjective.None, "ForeignHunter ScoutObjective redacted.");
            Assert.Equal(fh.ScoutTargetTile, -1, "ForeignHunter ScoutTargetTile redacted.");
            Assert.False(fh.ScoutHomeReturn, "ForeignHunter ScoutHomeReturn redacted.");
            Assert.True(obs1.Settlements.All(s => s.Id != c0.Id), "Rival settlement never exposed in owner Settlements.");
        }

        private static void T2_E06_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20 };
            camp.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot { Tile = stoneTile, SurveyedDays = 365.0, FreshwaterBand = 3, PastureForageBand = 3, SiteSupportBand = 3 }
            };
            w.History.Add(new TurnRecord
            {
                Turn = 1, Seed = w.Seed, StartDays = 0, Duration = w.Config.TurnDays,
                ExpeditionReports = new List<ExpeditionReport>
                {
                    new ExpeditionReport { Camp = camp.Id, Source = WorldFixtures.SurfaceSourceId(stoneTile, MaterialId.Stone), Tile = stoneTile, Material = MaterialId.Stone, Distance = 3, Crew = 10, Status = "Completed", Delivered = 42.0 }
                }
            });
            WorldFixtures.ValidateWorld(w);

            string fpBefore = SaveCodec.Fingerprint(w);
            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            if (obs.DiscoveredDistantSources.Length > 0) obs.DiscoveredDistantSources[0].ObservedBand = 0;
            if (obs.SurveyedTiles.Length > 0) obs.SurveyedTiles[0].FreshwaterBand = 0;
            var s = obs.Settlements[0];
            if (s.ExpeditionPolicy != null) s.ExpeditionPolicy.MaxCrewPercent = 1;
            if (s.ExpeditionSites.Length > 0) s.ExpeditionSites[0].Distance = 99;
            if (s.InformationNeeds.Length > 0) s.InformationNeeds[0].Urgency = 0.99;
            if (s.ExpeditionReports.Length > 0) s.ExpeditionReports[0].Delivered = 9999.0;

            var dto = ObservationDto.From(obs, camp.Mandate);
            if (dto.SurveyedTiles.Length > 0) dto.SurveyedTiles[0].SiteSupportBand = 0;
            if (dto.Settlements[0].ExpeditionPolicy != null) dto.Settlements[0].ExpeditionPolicy.AllowScouting = false;

            Assert.Equal(SaveCodec.Fingerprint(w), fpBefore, "Mutating returned AgentObservation and ObservationDto must never mutate WorldState.");
        }

        private static void T2_F03_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _);
            var obs = WorldFixtures.Observe(w, camp.Player);
            string json32 = ObservationContract.Serialize(obs, camp.Mandate);
            string json31 = json32.Replace("\"Schema\":32", "\"Schema\":31");
            string json33 = json32.Replace("\"Schema\":32", "\"Schema\":33");
            Assert.NotEqual(json31, json32, "Replacement must alter schema to 31.");
            Assert.Throws<InvalidDataException>(() => ObservationContract.Deserialize(json31), "Schema 31 must throw InvalidDataException.");
            Assert.Throws<InvalidDataException>(() => ObservationContract.Deserialize(json33), "Schema 33 must throw InvalidDataException.");
        }

        private static void T2_F03_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, expeditionsEnabled: false);
            var obs = WorldFixtures.Observe(w, camp.Player);
            var dto = ObservationContract.Deserialize(ObservationContract.Serialize(obs, camp.Mandate));
            Assert.False(dto.ExpeditionsEnabled, "ExpeditionsEnabled must be false when Expeditions == null.");
            Assert.Equal(dto.DiscoveredDistantSources.Length, 0, "DiscoveredDistantSources must be empty when disabled.");
            Assert.Equal(dto.SurveyedTiles.Length, 0, "SurveyedTiles must be empty when disabled.");
            Assert.False(dto.Settlements[0].ExpeditionEnabled, "Settlement ExpeditionEnabled must be false.");
            Assert.Equal(dto.Settlements[0].ExpeditionSites.Length, 0, "Settlement ExpeditionSites must be empty.");
            Assert.Equal(dto.Settlements[0].InformationNeeds.Length, 0, "Settlement InformationNeeds must be empty.");
            Assert.Equal(dto.Settlements[0].ExpeditionReports.Length, 0, "Settlement ExpeditionReports must be empty.");
        }

        // ==================== Action & Policy Validation Boundaries ====================

        private static void T2_E07_01()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fishing: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 701);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            int prospectTile = w.Map.At(11, 8);
            int waterTile = w.Map.At(12, 8);
            w.Tiles[waterTile] = WorldFixtures.MakeShallowsTile(waterTile, cfg);
            w.Tiles[waterTile].Fishery = true;
            WorldFixtures.SetSurfaceAccessible(w, prospectTile, MaterialId.Stone, 4000.0);

            var camp = WorldFixtures.AddVillage(w, 0, home, grantWatercraft: true, exploreRadius: 5);
            WorldFixtures.AddWildHerd(w, prospectTile, "antelope", animals: 50);
            var h = WorldFixtures.AddHunter(w, camp, prospectTile, 25);
            WorldFixtures.ValidateWorld(w);

            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            bool anyHunt = rec.Transfers != null && rec.Transfers.Any(t => t.Entity == h.Id && t.Kind == "hunt" && t.Food > 0);
            bool anyFish = rec.Transfers != null && rec.Transfers.Any(t => t.Entity == h.Id && t.Kind == "fish" && t.Food > 0);
            Assert.False(anyHunt, "Prospect on wild herd tile must produce zero hunt harvest.");
            Assert.False(anyFish, "Prospect adjacent to fishery must produce zero fish harvest.");
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == prospectTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone),
                "Prospect must still discover Stone on that tile.");
        }

        private static void T2_E08_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, exploreDistant: false);
            int mtn = w.Map.At(10, 8);
            w.Tiles[mtn] = WorldFixtures.MakeMountainTile(mtn, w.Config);
            var h = WorldFixtures.AddHunter(w, camp, w.Map.At(9, 8), 20);
            WorldFixtures.ValidateWorld(w);
            var obs = WorldFixtures.Observe(w, camp.Player);

            Assert.NotNull(OrderRules.Validate(obs, new Order(OrderKind.Prospect, camp.Id)), "Prospect issued to Camp must be rejected.");
            Assert.NotNull(OrderRules.Validate(obs, new Order(OrderKind.Prospect, h.Id, population: 5)), "Prospect with Population != 0 must be rejected.");
            Assert.NotNull(OrderRules.Validate(obs, new Order(OrderKind.Prospect, h.Id, target: 0)), "Prospect with Target >= 0 must be rejected.");
            Assert.NotNull(OrderRules.Validate(obs, new Order(OrderKind.Prospect, h.Id, destination: mtn)), "Prospect to impassable Mountain must be rejected.");
            Assert.NotNull(OrderRules.Validate(obs, new Order(OrderKind.Prospect, h.Id, destination: w.Map.At(20, 14))), "Prospect to unseen/unreachable tile must be rejected.");

            var wDis = WorldFixtures.BuildScarcityWorld(out var cDis, out _, out _, expeditionsEnabled: false);
            var hDis = WorldFixtures.AddHunter(wDis, cDis, wDis.Map.At(9, 8), 20);
            WorldFixtures.ValidateWorld(wDis);
            var obsDis = WorldFixtures.Observe(wDis, cDis.Player);
            Assert.NotNull(OrderRules.Validate(obsDis, new Order(OrderKind.Prospect, hDis.Id)), "Prospect when Expeditions == null must be rejected.");
        }

        private static void T2_E08_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false);
            int localTile = w.Map.At(9, 8);      // d=1
            int farTile = w.Map.At(14, 8);       // d=6 > BaseExpeditionRange=4 (no pots)
            int fogBlockedTile = w.Map.At(8, 11); // d=3, will keep intermediate tile unexplored
            WorldFixtures.SetSurfaceAccessible(w, localTile, MaterialId.Stone, 3000);
            WorldFixtures.SetSurfaceAccessible(w, farTile, MaterialId.Stone, 3000);
            WorldFixtures.SetSurfaceAccessible(w, fogBlockedTile, MaterialId.Stone, 3000);
            WorldFixtures.AddKnowledge(w, camp.People, localTile, MaterialId.Stone, 4);
            WorldFixtures.AddKnowledge(w, camp.People, farTile, MaterialId.Stone, 4);
            WorldFixtures.AddKnowledge(w, camp.People, fogBlockedTile, MaterialId.Stone, 4);
            WorldFixtures.ExploreTiles(w, camp.People, new[] { farTile, fogBlockedTile });
            // Build a fresh world where fog blocks a d=4 site (VisionRadius=2, ring 3 unexplored!)
            var wFog = WorldFixtures.BuildScarcityWorld(out var cFog, out int fogSite, out _, distantHexOffset: 4, exploreDistant: false, discoverDistant: false);
            cFog.People.Memory = new ContactMemory(wFog.Config.Width);
            foreach (int t in wFog.Map.Radius(cFog.Tile, 2)) cFog.People.Memory.Explored.Add(t, wFog.Turn);
            cFog.People.Memory.Explored.Add(fogSite, wFog.Turn);
            WorldFixtures.AddKnowledge(wFog, cFog.People, fogSite, MaterialId.Stone, 4);
            WorldFixtures.ValidateWorld(wFog);

            var obs = WorldFixtures.Observe(w, camp.Player);
            var s = obs.Settlements[0];
            string Check(ExpeditionPolicy p)
            {
                var intent = EconomicIntent.From(camp);
                intent.Expedition = p;
                return EconomicIntents.Validate(obs, s, intent);
            }

            Assert.NotNull(Check(new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone }), "Undiscovered tile must be rejected.");
            Assert.NotNull(Check(new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = localTile, TargetMaterial = MaterialId.Stone }), "Distance-1 tile must be rejected.");
            Assert.NotNull(Check(new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = farTile, TargetMaterial = MaterialId.Stone }), "Distance > EffectiveRange must be rejected.");
            Assert.NotNull(Check(new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Copper }), "Copper TargetMaterial must be rejected.");

            var obsFog = WorldFixtures.Observe(wFog, cFog.Player);
            var intentFog = EconomicIntent.From(cFog);
            intentFog.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = fogSite, TargetMaterial = MaterialId.Stone };
            Assert.NotNull(EconomicIntents.Validate(obsFog, obsFog.Settlements[0], intentFog), "Target unreachable across unexplored fog must be rejected.");
        }

        private static void T2_F04_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _);
            w.Config.Expeditions.MaxExpeditionCrewFraction = 0.12;
            w.Config.Validate();
            Assert.Equal(ExpeditionEconomy.MaxCrewPercent(w), 12, "MaxCrewPercent(w) must floor 0.12*100 == 12.");
            Assert.Equal(ExpeditionEconomy.Policy(w, camp).MaxCrewPercent, 12, "Default Policy(w, camp) must clamp MaxCrewPercent to 12.");

            var obs = WorldFixtures.Observe(w, camp.Player);
            var s = obs.Settlements[0];
            var badNeg = EconomicIntent.From(camp);
            badNeg.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = -1 };
            var badHigh = EconomicIntent.From(camp);
            badHigh.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 13 };
            Assert.NotNull(EconomicIntents.Validate(obs, s, badNeg), "Negative MaxCrewPercent must be rejected.");
            Assert.NotNull(EconomicIntents.Validate(obs, s, badHigh), "MaxCrewPercent > MaxCrewPercent(w) must be rejected.");
        }

        private static void T2_F04_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _);
            var obs = WorldFixtures.Observe(w, camp.Player);
            var s = obs.Settlements[0];

            var badAutoTile = EconomicIntent.From(camp);
            badAutoTile.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, TargetTile = stoneTile, TargetMaterial = MaterialId.None };
            var badOffMat = EconomicIntent.From(camp);
            badOffMat.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Off, TargetTile = -1, TargetMaterial = MaterialId.Stone };

            Assert.NotNull(EconomicIntents.Validate(obs, s, badAutoTile), "Automatic mode with TargetTile != -1 must be rejected.");
            Assert.NotNull(EconomicIntents.Validate(obs, s, badOffMat), "Off mode with TargetMaterial != None must be rejected.");
        }

        private static void T2_F04_03()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int farTile, out _, distantHexOffset: 5, startingPots: 50.0, grantPottery: true);
            // At d=5, valid with Pots (EffectiveRange = 4 + 2 = 6)
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = farTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20 };
            WorldFixtures.ValidateWorld(w);

            // Now remove Pots so EffectiveRange shrinks to 4 < 5, making the saved Target stale
            camp.Inventory.Pots = 0.0;
            var prepared = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>());
            Assert.NotNull(prepared, "TurnPlanner.Prepare must sanitize stale Target policy cleanly without crashing.");
            new TurnResolver().Resolve(w, prepared);
            TurnResolver.Invariants(w);
        }

        // ==================== InformationNeed Boundaries ====================

        private static void T2_F05_01()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 2, expeditionsEnabled: true, fission: false, trade: true);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 5010);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(6, 8);
            int partnerTile = w.Map.At(11, 8);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Stone, 8000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Clay, 8000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 8000);
            var camp = WorldFixtures.AddVillage(w, 0, home, population: 150, stone: 400, clay: 400, wood: 400, pots: 40, tools: 80, housingCoverage: 1.2, exploreRadius: 6);
            var partner = WorldFixtures.AddVillage(w, 1, partnerTile, population: 150, stone: 400, clay: 400, wood: 400, exploreRadius: 3);
            ContactKnowledge.RecordTrade(w, camp.People, partner);
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var s = obs.Settlements[0];
            double threshold = w.Config.Expeditions.ScoutUrgencyThreshold;
            bool anyAcute = s.InformationNeeds.Any(n => n.Urgency >= threshold);
            Assert.False(anyAcute, "Well-supplied camp with local resources, water, low crowding, and known partner must emit zero acute high-urgency needs.");
        }

        private static void T2_F05_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, expeditionsEnabled: false, startingStone: 0, startingClay: 0, startingTools: 0);
            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            Assert.Equal(obs.Settlements[0].InformationNeeds.Length, 0, "InformationNeeds must remain empty when Expeditions == null.");
        }

        private static void T2_F05_03()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, trade: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 5030);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            foreach (int t in w.Map.Radius(home, 1))
                w.Tiles[t] = WorldFixtures.MakeFertileTile(t, cfg, moisture: 0.25f, waterSource: FreshwaterSource.RainPool, maxFreshwater: 2.0f);
            var camp = WorldFixtures.AddVillage(w, 0, home, population: 500, stone: 0, clay: 0, wood: 0, pots: 0, tools: 0, exploreRadius: 2);
            WorldFixtures.ValidateWorld(w);

            var obs1 = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var obs2 = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var needs = obs1.Settlements[0].InformationNeeds;
            Assert.AtLeast(needs.Length, 2, "Multi-deficit camp must emit >= 2 InformationNeeds to test ordering.");
            for (int i = 1; i < needs.Length; i++)
                Assert.AtLeast(needs[i - 1].Urgency, needs[i].Urgency - 1e-12, "InformationNeeds must be ordered highest Urgency first.");
            string sig1 = string.Join("|", needs.Select(n => $"{n.Kind}:{n.Material}:{n.Urgency:R}"));
            string sig2 = string.Join("|", obs2.Settlements[0].InformationNeeds.Select(n => $"{n.Kind}:{n.Material}:{n.Urgency:R}"));
            Assert.Equal(sig2, sig1, "InformationNeeds ordering must be strictly deterministic.");
        }

        private static void T2_F05_04()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, trade: true, fission: true);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 5040);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            foreach (int t in w.Map.Radius(home, 1))
                w.Tiles[t] = WorldFixtures.MakeFertileTile(t, cfg, moisture: 0.2f, waterSource: FreshwaterSource.RainPool, maxFreshwater: 1.5f);
            var camp = WorldFixtures.AddVillage(w, 0, home, population: 500, stone: 0, clay: 0, wood: 0, pots: 0, tools: 0, exploreRadius: 2);
            WorldFixtures.AddManagedHerd(w, camp, "goat", animals: 700);
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var needs = obs.Settlements[0].InformationNeeds;
            Assert.AtLeast(needs.Length, 1, "Deficit camp must emit at least 1 InformationNeed.");
            foreach (var n in needs)
            {
                Assert.Finite(n.Urgency, "Urgency must be finite.");
                Assert.Finite(n.Severity, "Severity must be finite.");
                Assert.True(n.Urgency >= 0.0 && n.Urgency <= 1.0, $"Urgency {n.Urgency} must be in [0, 1].");
                Assert.True(n.Severity >= 0.0 && n.Severity <= 1.0, $"Severity {n.Severity} must be in [0, 1].");
            }
        }

        private static void T2_F05_05()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, distantHexOffset: 3, startingStone: 0, startingClay: 200, startingTools: 0, startingPots: 60);
            WorldFixtures.SetSurfaceAccessible(w, camp.Tile, MaterialId.Clay, 9000.0);
            WorldFixtures.SetSurfaceAccessible(w, camp.Tile, MaterialId.Wood, 9000.0);
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var needs = obs.Settlements[0].InformationNeeds;
            Assert.True(needs.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Material == MaterialId.Stone),
                "Missing Stone must still emit MaterialSearch(Stone).");
            Assert.False(needs.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Material == MaterialId.Clay),
                "Abundant local Clay must NOT emit MaterialSearch(Clay).");
            Assert.False(needs.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Material == MaterialId.Wood),
                "Abundant local Wood must NOT emit MaterialSearch(Wood).");
        }

        // ==================== Prospecting & Copper/Deep Discovery ====================

        private static void T2_E09_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int targetTile, out _, distantHexOffset: 3, discoverDistant: false, distantStoneAccessible: 0, distantClayAccessible: 0);
            WorldFixtures.AddTech(camp.People, NeolithicTech.CopperWorking);
            WorldFixtures.AddDepositBody(w, id: 9001, tile: targetTile, material: MaterialId.Copper, quantity: 5000.0, exposure: 10000, burial: BurialDepth.Deep);
            var h = WorldFixtures.AddHunter(w, camp, targetTile, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            Assert.False(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == targetTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Copper),
                "BurialDepth.Deep deposit must NEVER be discovered even with Exposure > 0 and CopperWorking.");
        }

        private static void T2_E09_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int targetTile, out _, distantHexOffset: 3, discoverDistant: false, distantStoneAccessible: 0, distantClayAccessible: 0);
            WorldFixtures.AddTech(camp.People, NeolithicTech.CopperWorking);
            WorldFixtures.AddDepositBody(w, id: 9002, tile: targetTile, material: MaterialId.Copper, quantity: 5000.0, exposure: 0, burial: BurialDepth.Shallow);
            var h = WorldFixtures.AddHunter(w, camp, targetTile, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            Assert.False(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == targetTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Copper),
                "Shallow deposit with Exposure == 0 must NEVER be discovered.");
        }

        private static void T2_E09_03()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int targetTile, out _, distantHexOffset: 3, discoverDistant: false, distantStoneAccessible: 0, distantClayAccessible: 0);
            WorldFixtures.AddDepositBody(w, id: 9003, tile: targetTile, material: MaterialId.Copper, quantity: 5000.0, exposure: 10000, burial: BurialDepth.Shallow);
            var h = WorldFixtures.AddHunter(w, camp, targetTile, 20);
            WorldFixtures.ValidateWorld(w);

            // Turn 1: without CopperWorking -> must NOT discover Copper
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            Assert.False(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == targetTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Copper),
                "Exposed shallow Copper must NOT be discovered before CopperWorking.");

            // Turn 2: unlock CopperWorking and re-prospect -> MUST discover Copper immediately
            WorldFixtures.AddTech(camp.People, NeolithicTech.CopperWorking);
            h.CarriedFood = Supply.Capacity(w, h);
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == targetTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Copper),
                "Exposed shallow Copper MUST be discovered immediately after unlocking CopperWorking.");
        }

        private static void T2_F06_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int centerTile, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false);
            var neighbors = w.Map.Neighbors(centerTile).ToList();
            int mtnTile = neighbors[0];
            int oceanTile = neighbors[1];
            w.Tiles[mtnTile] = WorldFixtures.MakeMountainTile(mtnTile, w.Config);
            w.Tiles[oceanTile] = WorldFixtures.MakeOceanTile(oceanTile, w.Config);
            var h = WorldFixtures.AddHunter(w, camp, centerTile, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            Assert.NotNull(camp.People.SurveyMemory, "SurveyMemory must be populated for traversable neighbors.");
            Assert.False(camp.People.SurveyMemory.Any(s => s.Tile == mtnTile), "Mountain tile must not create a survey snapshot.");
            Assert.False(camp.People.SurveyMemory.Any(s => s.Tile == oceanTile), "Ocean tile must not create a survey snapshot.");
            Assert.True(camp.People.SurveyMemory.Any(s => s.Tile == centerTile), "Center traversable tile must still be surveyed.");
        }

        private static void T2_F06_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int centerTile, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false);
            w.Config.Expeditions.ProspectRadius = 0;
            w.Config.Validate();
            int adjTile = w.Map.At(12, 8);
            WorldFixtures.SetSurfaceAccessible(w, adjTile, MaterialId.Clay, 4000.0);
            var h = WorldFixtures.AddHunter(w, camp, centerTile, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == centerTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone),
                "ProspectRadius=0 must still discover center tile.");
            Assert.False(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == adjTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Clay),
                "ProspectRadius=0 must NOT discover adjacent radius-1 tile.");
        }

        private static void T2_F06_03()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false);
            int adjTile = w.Map.At(9, 8);
            WorldFixtures.SetSurfaceAccessible(w, adjTile, MaterialId.Stone, 4000.0);
            var h = WorldFixtures.AddHunter(w, camp, camp.Tile, 20);
            WorldFixtures.ValidateWorld(w);

            // Reintegrate on camp tile: hunter ceases to exist before Close prospecting runs
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Reintegrate, h.Id, target: camp.Id) } });
            Assert.False(w.Hunters.Any(x => x.Id == h.Id), "Hunter must be reintegrated.");
            Assert.False(camp.People.SurveyMemory != null && camp.People.SurveyMemory.Any(s => s.Tile == adjTile),
                "Reintegrated Hunter must not prospect adjacent tiles.");
        }

        private static void T2_F07_01()
        {
            Assert.False(ResourceCatalog.Discoverable(MaterialId.None, null), "Discoverable(None, null) must return false.");
            Assert.False(ResourceCatalog.Discoverable(MaterialId.None, new HashSet<string> { NeolithicTech.CopperWorking }),
                "Discoverable(None, techs) must return false.");
        }

        private static void T2_F07_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int targetTile, out _, distantHexOffset: 3, discoverDistant: false, distantStoneAccessible: 0, distantClayAccessible: 0);
            WorldFixtures.AddTech(camp.People, NeolithicTech.CopperWorking);
            // Deep deposit FIRST, exposed Shallow deposit SECOND on the exact same tile
            WorldFixtures.AddDepositBody(w, id: 7021, tile: targetTile, material: MaterialId.Copper, quantity: 3000.0, exposure: 10000, burial: BurialDepth.Deep);
            WorldFixtures.AddDepositBody(w, id: 7022, tile: targetTile, material: MaterialId.Copper, quantity: 4000.0, exposure: 10000, burial: BurialDepth.Shallow);
            var h = WorldFixtures.AddHunter(w, camp, targetTile, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            var copperK = w.MaterialKnowledge.Where(k => k.Society == camp.SocietyId && k.Tile == targetTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Copper).ToList();
            Assert.Equal(copperK.Count, 1, "Must discover exactly 1 exposed Shallow Copper body on tile (no First() short-circuit bug).");
            Assert.Contains(copperK[0].Source, "7022", "Discovered body must be the Shallow body 7022, NOT Deep body 7021.");
        }

        // ==================== SurveyMemory LRU, Expiry & Fission ====================

        private static void T2_E10_01()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 1001);
            WorldFixtures.CreateResourceState(w);
            var camp = WorldFixtures.AddVillage(w, 0, w.Map.At(12, 8), exploreRadius: 6);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            camp.People.SurveyMemory = new List<TileSurveySnapshot>();
            // Preload 256 valid snapshots (tiles 0..255) with strictly increasing SurveyedDays; tile 0 is oldest
            for (int i = 0; i < 256; i++)
            {
                camp.People.SurveyMemory.Add(new TileSurveySnapshot
                {
                    Tile = i,
                    SurveyedDays = 1000.0 + i,
                    FreshwaterBand = 2,
                    PastureForageBand = 2,
                    SiteSupportBand = 2
                });
            }
            w.Days = 2000.0;
            // Place hunter on tile 260 (257th distinct tile) and prospect with ProspectRadius=0
            w.Config.Expeditions.ProspectRadius = 0;
            var h = WorldFixtures.AddHunter(w, camp, 260, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            Assert.Equal(camp.People.SurveyMemory.Count, 256, "SurveyMemory must enforce MaxSurveyEntriesPerSociety == 256.");
            Assert.True(camp.People.SurveyMemory.Any(s => s.Tile == 260), "Newly surveyed 257th tile must be retained.");
            Assert.False(camp.People.SurveyMemory.Any(s => s.Tile == 0), "Oldest entry (tile 0) must be evicted deterministically.");
        }

        private static void T2_E10_02()
        {
            // Compare 20-year steps vs 10-year steps across 99-year retain vs >100-year expiry under physical calendar
            WorldState Build(double stepYears, out int surveyTile)
            {
                var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: false);
                cfg.Expeditions.SurveyMemoryYears = 100.0;
                var w = WorldFixtures.CreateEmptyWorld(cfg, 1002);
                WorldFixtures.CreateResourceState(w);
                var camp = WorldFixtures.AddVillage(w, 0, w.Map.At(8, 8), exploreRadius: 5);
                camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
                surveyTile = w.Map.At(12, 8);
                WorldFixtures.SetSurfaceAccessible(w, surveyTile, MaterialId.Stone, 4000.0);
                WorldFixtures.AddKnowledge(w, camp.People, surveyTile, MaterialId.Stone, 4, discoveredDays: 0.0, surveyedDays: 0.0);
                camp.People.SurveyMemory = new List<TileSurveySnapshot>
                {
                    new TileSurveySnapshot { Tile = surveyTile, SurveyedDays = 1.0 * cfg.DaysPerYear, FreshwaterBand = 2, PastureForageBand = 2, SiteSupportBand = 2 }
                };
                WorldFixtures.ConfigureSmoothCalendar(w, startDays: 0.0, fixedTurnYears: stepYears);
                WorldFixtures.ValidateWorld(w);
                return w;
            }

            var w20 = Build(20.0, out int tile20);
            var w10 = Build(10.0, out int tile10);

            // Step both to exactly 100 years (age = 99 years <= 100 -> RETAINED)
            for (int i = 0; i < 5; i++) WorldFixtures.StepTurn(w20);
            for (int i = 0; i < 10; i++) WorldFixtures.StepTurn(w10);
            Assert.True(w20.Camps[0].People.SurveyMemory.Any(s => s.Tile == tile20), "20yr stepping: 99yr-old survey must be retained.");
            Assert.True(w10.Camps[0].People.SurveyMemory.Any(s => s.Tile == tile10), "10yr stepping: 99yr-old survey must be retained.");

            // Step both +20 more physical years (age = 119 years > 100 -> EXPIRED)
            WorldFixtures.StepTurn(w20);
            WorldFixtures.StepTurn(w10);
            WorldFixtures.StepTurn(w10);
            Assert.False(w20.Camps[0].People.SurveyMemory.Any(s => s.Tile == tile20), "20yr stepping: 119yr-old survey must expire.");
            Assert.False(w10.Camps[0].People.SurveyMemory.Any(s => s.Tile == tile10), "10yr stepping: 119yr-old survey must expire.");
            Assert.True(w20.MaterialKnowledge.Any(k => k.Tile == tile20), "20yr stepping: MaterialKnowledge must remain permanent.");
            Assert.True(w10.MaterialKnowledge.Any(k => k.Tile == tile10), "10yr stepping: MaterialKnowledge must remain permanent.");
        }

        private static void T2_E11_01()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: true);
            cfg.DemographicModel = DemographicModel.LegacyQoLNetGrowth;
            cfg.FissionGainThreshold = 0.0;
            cfg.FissionGainDiscourage = 0.0;
            cfg.FissionGainEncourage = 0.0;
            cfg.FissionHousingRelief = 1.0;
            cfg.FissionDaughterMargin = 1.0;
            var w = WorldFixtures.CreateEmptyWorld(cfg, 1101);
            w.Turn = 3;
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            int stoneTile = w.Map.At(11, 8);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Stone, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Clay, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 4000);
            WorldFixtures.SetSurfaceAccessible(w, stoneTile, MaterialId.Stone, 4000);

            var parent = WorldFixtures.AddVillage(w, 0, home, population: 400, stone: 300, clay: 300, wood: 300, pots: 80, tools: 100, housingCoverage: 0.25, foodYears: 18.0, exploreRadius: 5);
            WorldFixtures.CultivateFootprint(w, parent, capital: 0.7);
            parent.FissionPolicy = FissionPolicy.Encourage;
            parent.FissionEligibleTurn = 1;
            parent.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            WorldFixtures.AddKnowledge(w, parent.People, stoneTile, MaterialId.Stone, observedBand: 4, discoveredDays: 100.0, surveyedDays: 200.0);
            parent.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot { Tile = stoneTile, SurveyedDays = 200.0, FreshwaterBand = 3, PastureForageBand = 3, SiteSupportBand = 4 }
            };
            WorldFixtures.ValidateWorld(w);

            FissionReport fission = null;
            for (int t = 0; t < 5 && fission == null; t++)
            {
                var rec = WorldFixtures.StepTurn(w);
                fission = rec.Fissions?.FirstOrDefault(f => f.ParentCamp == parent.Id);
            }
            Assert.NotNull(fission, "Fixture must trigger Fission.");

            var daughterSoc = w.Societies.First(s => s.Id == fission.DaughterSociety);
            var dSnap = daughterSoc.SurveyMemory.First(s => s.Tile == stoneTile);
            dSnap.FreshwaterBand = 1;
            var dMk = w.MaterialKnowledge.First(k => k.Society == daughterSoc.Id && k.Tile == stoneTile);
            dMk.ObservedBand = 1;

            var pSnap = parent.People.SurveyMemory.First(s => s.Tile == stoneTile);
            var pMk = w.MaterialKnowledge.First(k => k.Society == parent.SocietyId && k.Tile == stoneTile);
            Assert.Equal(pSnap.FreshwaterBand, 3, "Mutating daughter SurveyMemory must NOT mutate parent SurveyMemory.");
            Assert.Equal(pMk.ObservedBand, 4, "Mutating daughter MaterialKnowledge must NOT mutate parent MaterialKnowledge.");
        }

        private static void T2_F08_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int targetTile, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false);
            w.Config.Expeditions.ProspectRadius = 0;
            camp.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot { Tile = targetTile, SurveyedDays = 0.0, FreshwaterBand = 1, PastureForageBand = 1, SiteSupportBand = 1 }
            };
            var h = WorldFixtures.AddHunter(w, camp, targetTile, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            var matches = camp.People.SurveyMemory.Where(s => s.Tile == targetTile).ToList();
            Assert.Equal(matches.Count, 1, "Re-surveying a memorized tile must update in-place with zero duplicate entries.");
            Assert.Greater(matches[0].SurveyedDays, 0.0, "Re-surveying must refresh SurveyedDays timestamp.");
        }

        private static void T2_F08_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int centerTile, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false);
            w.Config.Expeditions.MaxSurveyEntriesPerSociety = 4;
            var h = WorldFixtures.AddHunter(w, camp, centerTile, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            Assert.NotNull(camp.People.SurveyMemory, "SurveyMemory must exist.");
            Assert.Equal(camp.People.SurveyMemory.Count, 4, "MaxSurveyEntriesPerSociety=4 must enforce exact bound Count == 4.");
        }

        // ==================== Pottery Carry Endurance & Invariants ====================

        private static void T2_E12_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, population: 200, startingPots: 50.0, grantPottery: true);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            // Put camp food strictly at/below CampProvisionReserveTurns floor
            double reserve = camp.Population * PhysicalDemography.FoodPerPersonYear(w.Config) * (w.Config.TurnDays / w.Config.DaysPerYear) * w.Config.CampProvisionReserveTurns;
            camp.PlantFood = Math.Max(1.0, reserve * 0.5);
            WorldFixtures.ExploreRadius(w, camp, 6);
            var h = WorldFixtures.AddHunter(w, camp, w.Map.At(10, 8), 20, carriedFood: 0.0);
            WorldFixtures.ValidateWorld(w);

            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { new Order(OrderKind.Move, h.Id, destination: w.Map.At(12, 8)) }
            });
            double provisioned = rec.Logistics?.Where(l => l.Hunter == h.Id).Sum(l => l.ProvisionsLoaded) ?? 0.0;
            Assert.NearAbs(provisioned, 0.0, 1e-6, "Camp at/below CampProvisionReserveTurns floor must not create imaginary departure provisions.");
        }

        private static void T2_E12_02()
        {
            DemographicModel[] models = { DemographicModel.LegacyQoLNetGrowth, DemographicModel.PhysicalMortalityV1 };
            foreach (var model in models)
            {
                var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, population: 200, startingPots: 25.0, grantPottery: true);
                w.Config.DemographicModel = model;
                w.Config.Neolithic.PotDecayPerReferenceTurn = 0.50; // aggressive pot depreciation during turn
                camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
                WorldFixtures.ExploreRadius(w, camp, 6);
                // Place hunter outside SupplyRange with full Pottery-boosted CarriedFood
                var h = WorldFixtures.AddHunter(w, camp, w.Map.At(12, 8), 20);
                h.CarriedFood = Supply.Capacity(w, h);
                WorldFixtures.ValidateWorld(w);

                // Step turn while pots depreciate — TurnResolver.Invariants must NOT crash!
                WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
                {
                    [0] = new List<Order> { new Order(OrderKind.Move, h.Id, destination: w.Map.At(13, 8)) }
                });
                TurnResolver.Invariants(w);
            }
        }

        private static void T2_F09_01()
        {
            var w1x = WorldFixtures.BuildScarcityWorld(out var c1x, out _, out _, population: 200, startingPots: 20.0, grantPottery: true);
            var h1x = WorldFixtures.AddHunter(w1x, c1x, w1x.Map.At(9, 8), 20);
            var w10x = WorldFixtures.BuildScarcityWorld(out var c10x, out _, out _, population: 200, startingPots: 500.0, grantPottery: true);
            var h10x = WorldFixtures.AddHunter(w10x, c10x, w10x.Map.At(9, 8), 20);

            Assert.NearRelative(Supply.Capacity(w10x, h10x), Supply.Capacity(w1x, h1x), 1e-9,
                "Excess Pots must clamp potteryCoverage at 1.0.");
        }

        private static void T2_F09_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, population: 200, startingPots: 40.0, grantPottery: true);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            int farArid = w.Map.At(14, 8); // distance 6 > SupplyRange=3, desert so hunter cannot forage enough
            w.Tiles[farArid] = WorldFixtures.MakeAridTile(farArid, w.Config);
            w.Tiles[farArid].Food = 0.0;
            w.Tiles[farArid].PotentialFood = 0.0;
            WorldFixtures.ExploreRadius(w, camp, 7);
            var h = WorldFixtures.AddHunter(w, camp, farArid, 25, carriedFood: 5.0);
            WorldFixtures.ValidateWorld(w);

            int popBefore = h.Population;
            double foodBefore = h.CarriedFood;
            for (int t = 0; t < 2; t++) WorldFixtures.StepTurn(w);

            bool depletedOrStarved = !w.Hunters.Any(x => x.Id == h.Id) || h.Population < popBefore || h.CarriedFood < foodBefore || h.DeficitTurns > 0;
            Assert.True(depletedOrStarved, "Detached Hunter beyond SupplyRange must consume carried food and retain starvation risk.");
        }

        private static void T2_F09_03()
        {
            var wDisPots = WorldFixtures.BuildScarcityWorld(out var cDisPots, out _, out _, population: 200, startingPots: 50.0, grantPottery: true, expeditionsEnabled: false);
            var hDisPots = WorldFixtures.AddHunter(wDisPots, cDisPots, wDisPots.Map.At(9, 8), 20);
            var wDisZero = WorldFixtures.BuildScarcityWorld(out var cDisZero, out _, out _, population: 200, startingPots: 0.0, grantPottery: true, expeditionsEnabled: false);
            var hDisZero = WorldFixtures.AddHunter(wDisZero, cDisZero, wDisZero.Map.At(9, 8), 20);

            Assert.NearRelative(Supply.Capacity(wDisPots, hDisPots), Supply.Capacity(wDisZero, hDisZero), 1e-9,
                "When Expeditions == null, Pots must provide zero Pottery carry bonus.");
        }

        // ==================== Analytical Expedition Physics, Routing, Storage, Hazards ====================

        private static void T2_E13_01()
        {
            // Compare local d=1 extraction per worker-year vs distant d=2, 4, 6 Perform Expedition per worker-year
            var wLocal = WorldFixtures.BuildScarcityWorld(out var cLocal, out _, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0);
            int localStone = wLocal.Map.At(9, 8); // d=1
            WorldFixtures.SetSurfaceAccessible(wLocal, localStone, MaterialId.Stone, 8000.0);
            cLocal.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            WorldFixtures.ValidateWorld(wLocal);
            var recLocal = WorldFixtures.StepTurn(wLocal);
            var localReceipts = recLocal.MaterialTransfers?.Where(m => m.Camp == cLocal.Id && m.Material == MaterialId.Stone && m.WorkerIntervals > 0).ToList() ?? new List<MaterialReceipt>();
            double localAmt = localReceipts.Sum(m => m.Amount);
            double localWorkerYears = localReceipts.Sum(m => m.WorkerIntervals) * (wLocal.Config.BaseDays / wLocal.Config.DaysPerYear);
            Assert.Greater(localAmt, 0.0, "Local d=1 extraction must harvest Stone.");
            double localYieldPerWorkerYear = localAmt / Math.Max(1e-9, localWorkerYears);

            int[] dists = { 2, 4, 6 };
            double prevYield = localYieldPerWorkerYear;
            foreach (int d in dists)
            {
                // Calibrate BaseHaulPerWorkerYear=0.5 & MaxCrewPercent=2 so haulCap strictly binds below usefulShortfall at d=2,4,6
                var wDist = WorldFixtures.BuildScarcityWorld(out var cDist, out int sTile, out _, distantHexOffset: d, startingStone: 0, startingTools: 0, startingPots: 50.0, grantPottery: true);
                wDist.Config.Expeditions.BaseHaulPerWorkerYear = 0.5;
                wDist.Config.Validate();
                var recDist = WorldFixtures.StepTurn(wDist, new Dictionary<int, List<Order>>
                {
                    [0] = new List<Order> { WorldFixtures.EconomyOrder(cDist, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 2, AllowScouting = false }) }
                });
                var rep = recDist.ExpeditionReports?.FirstOrDefault(r => r.Camp == cDist.Id && r.Material == MaterialId.Stone);
                Assert.NotNull(rep, $"Expedition report at d={d} must exist.");
                Assert.Greater(rep.Delivered, 0.0, $"Expedition at d={d} must deliver > 0.");
                double years = wDist.Config.TurnDays / wDist.Config.DaysPerYear;
                double yieldPerWorkerYear = rep.Delivered / Math.Max(1e-9, rep.Crew * years);
                Assert.Greater(localYieldPerWorkerYear, yieldPerWorkerYear, $"Local d<=1 yield/wy ({localYieldPerWorkerYear:F2}) must strictly dominate d={d} ({yieldPerWorkerYear:F2}).");
                Assert.AtMost(yieldPerWorkerYear, prevYield + 1e-6, $"Yield per worker-year must decrease monotonically with distance d={d}.");
                prevYield = yieldPerWorkerYear;
            }
        }

        private static void T2_E14_01()
        {
            // Arid uncultivated world so post-meal & Protected-clothing food strictly constrains expedition provisions
            var w = WorldFixtures.BuildFoodScarceWorld(out var camp, out int stoneTile, distantHexOffset: 3, population: 350, foodYears: 0.4);
            var wOff = SaveRoundTrip.Clone(w);
            var campOff = wOff.Camps.First(c => c.Id == camp.Id);
            int fullCrewCap = (int)Math.Floor(camp.Population * 0.25);

            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }) }
            });
            WorldFixtures.StepTurn(wOff, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(campOff, new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 25, AllowScouting = false }) }
            });

            Assert.Less(campOff.FoodNeedsMetRatio, 0.95, "Fixture sanity: arid uncultivated baseline must genuinely constrain food.");
            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id);
            Assert.NotNull(rep, "Tight-food targeted expedition must emit a report (scaled or cancelled).");
            Assert.Less(rep.Crew, fullCrewCap, "Insufficient post-meal food must strictly scale crew below full 25% cap or cancel.");
            if (rep.Crew == 0)
            {
                Assert.False(string.IsNullOrEmpty(rep.Status), "Cancelled tight-food expedition must populate Status.");
                Assert.False(string.IsNullOrEmpty(rep.Reason), "Cancelled tight-food expedition must populate Reason.");
            }
            Assert.AtLeast(camp.FoodNeedsMetRatio, campOff.FoodNeedsMetRatio - 1e-6, "Expedition provisions must not degrade FoodNeedsMetRatio vs Mode=Off.");
            Assert.AtLeast(camp.ClothPerCapita, campOff.ClothPerCapita - 1e-6, "Expedition provisions must not starve Protected clothing vs Mode=Off.");
            Assert.AtLeast(camp.Food, -1e-6, "Camp food must stay non-negative.");
        }

        private static void T2_E14_02()
        {
            // Sub-case A: Camp at MinimumCamp -> must emit explicit cancelled report with Crew == 0 and non-empty Status & Reason
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, population: 8, startingStone: 0, startingTools: 0);
            camp.Population = w.Config.MinimumCamp;
            WorldFixtures.ValidateWorld(w);

            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }) }
            });
            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id);
            Assert.NotNull(rep, "Targeted expedition at MinimumCamp must emit an explicit cancelled ExpeditionReport.");
            Assert.Equal(rep.Crew, 0, "Camp at MinimumCamp with zero spare Gatherers must commit Crew == 0.");
            Assert.False(string.IsNullOrEmpty(rep.Status), "Cancelled MinimumCamp expedition must set non-empty Status.");
            Assert.False(string.IsNullOrEmpty(rep.Reason), "Cancelled MinimumCamp expedition must set non-empty Reason.");
            TurnResolver.Invariants(w);

            // Sub-case B: pop > MinimumCamp where ALL workers are locked as manual specialists (0 uncommitted Gatherers)
            var wSpec = WorldFixtures.BuildScarcityWorld(out var cSpec, out int stoneSpec, out _, distantHexOffset: 3, population: 20, startingStone: 0, startingTools: 0);
            cSpec.EconomyAutomationTurns = 0; // manual economy so specialists stay locked
            int lockedFarmers = cSpec.Population;
            cSpec.Workforce.Assign(WorkforceRoles.Farmer, lockedFarmers, cSpec.Population);
            WorldFixtures.ValidateWorld(wSpec);

            var obsSpec = new AgentObservationBuilder().Build(wSpec, cSpec.Player);
            Assert.Equal(obsSpec.Settlements[0].Gatherers, 0, "Sub-case B precondition: uncommitted Gatherers must be 0 when all workers are locked specialists.");

            var recSpec = WorldFixtures.StepTurn(wSpec, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(cSpec, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneSpec, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }, automationTurns: 0) }
            });
            var repSpec = recSpec.ExpeditionReports?.FirstOrDefault(r => r.Camp == cSpec.Id);
            Assert.NotNull(repSpec, "Targeted expedition with all workers locked as specialists must emit an explicit cancelled ExpeditionReport.");
            Assert.Equal(repSpec.Crew, 0, "Expedition must commit Crew == 0 when all workers are locked specialists.");
            Assert.False(string.IsNullOrEmpty(repSpec.Status), "Cancelled zero-gatherer expedition must set non-empty Status.");
            Assert.False(string.IsNullOrEmpty(repSpec.Reason), "Cancelled zero-gatherer expedition must set non-empty Reason.");
            Assert.AtLeast(cSpec.Population, wSpec.Config.MinimumCamp, "Camp population must remain >= MinimumCamp.");
            int farmersAfter = cSpec.Workforce.Assignments.FirstOrDefault(a => a.Role == WorkforceRoles.Farmer)?.Population ?? 0;
            Assert.Equal(farmersAfter, lockedFarmers, "Expedition must not steal locked specialist assignments.");
            TurnResolver.Invariants(wSpec);

            // Sub-case C: pop = 20, manual economy, 18 locked Farmers -> 2 uncommitted Gatherers (< policyCap = 5)
            var wPartial = WorldFixtures.BuildScarcityWorld(out var cPartial, out int stonePartial, out _, distantHexOffset: 3, population: 20, startingStone: 0, startingTools: 0);
            cPartial.EconomyAutomationTurns = 0;
            int lockedPartial = 18;
            cPartial.Workforce.Assign(WorkforceRoles.Farmer, lockedPartial, cPartial.Population);
            WorldFixtures.ValidateWorld(wPartial);

            var obsPartial = new AgentObservationBuilder().Build(wPartial, cPartial.Player);
            Assert.Equal(obsPartial.Settlements[0].Gatherers, 2, "Sub-case C precondition: uncommitted Gatherers must be 2.");

            var recPartial = WorldFixtures.StepTurn(wPartial, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(cPartial, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stonePartial, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }, automationTurns: 0) }
            });
            var repPartial = recPartial.ExpeditionReports?.FirstOrDefault(r => r.Camp == cPartial.Id);
            Assert.NotNull(repPartial, "Sub-case C: partial-gatherer expedition must emit an ExpeditionReport.");
            Assert.Equal(repPartial.Crew, 2, "Sub-case C: partial uncommitted Gatherers (2 < policyCap 5) must cap crew at 2.");
            Assert.AtLeast(cPartial.Population, wPartial.Config.MinimumCamp, "Sub-case C: camp population must remain >= MinimumCamp.");
            int farmersAfterPartial = cPartial.Workforce.Assignments.FirstOrDefault(a => a.Role == WorkforceRoles.Farmer)?.Population ?? 0;
            Assert.Equal(farmersAfterPartial, lockedPartial, "Sub-case C: partial-gatherer expedition must not steal locked specialist assignments.");
            TurnResolver.Invariants(wPartial);
        }

        private static void T2_E15_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0, startingPots: 5.0, goodsStorage: true);
            camp.Inventory.HandTools = 0.0;
            // Exceed Pot + base finished-goods capacity (RoomUnits < 0) so GoodsStorage is genuinely over capacity.
            camp.Inventory.Cloth = camp.Population * 4.0;
            double clothBefore = camp.Inventory.Cloth;
            double animalBefore = camp.Inventory.AnimalFabric;
            WorldFixtures.ValidateWorld(w);

            var wOff = SaveRoundTrip.Clone(w);
            var campOff = wOff.Camps.First(c => c.Id == camp.Id);

            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20, AllowScouting = false }) }
            });
            var recOff = WorldFixtures.StepTurn(wOff, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(campOff, new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 20, AllowScouting = false }) }
            });

            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id);
            Assert.NotNull(rep, "Expedition under GoodsStorageEnabled must emit a report.");
            Assert.Greater(rep.Delivered, 0.0, "Expedition under GoodsStorageEnabled must deliver Stone > 0.");
            Assert.AtLeast(camp.Inventory.Stone, 0.0, "Stone inventory non-negative.");
            Assert.True(camp.Inventory.Cloth >= 0.0 && clothBefore > 0.0, "GoodsStorage must never destroy existing stock into negative values.");

            double clothCrafted = rec.Production?.Where(p => p.Camp == camp.Id && p.Good == CraftGood.Cloth).Sum(p => p.Output) ?? 0.0;
            double animalCrafted = rec.Production?.Where(p => p.Camp == camp.Id && p.Good == CraftGood.AnimalFabric).Sum(p => p.Output) ?? 0.0;
            double animalUsedInCraft = rec.Production?.Where(p => p.Camp == camp.Id).Sum(p => p.AnimalFabric) ?? 0.0;
            Assert.NearAbs(
                camp.Inventory.Cloth + camp.Inventory.AnimalFabric + camp.FabricConsumed + animalUsedInCraft,
                clothBefore + animalBefore + clothCrafted + animalCrafted,
                1e-6,
                "Expedition under over-capacity GoodsStorage must conserve textiles exactly (zero pre-existing stock destroyed).");

            double stoneUsed = rec.Production?.Where(p => p.Camp == camp.Id).Sum(p => p.Stone) ?? 0.0;
            Assert.NearAbs(
                camp.Inventory.Stone + stoneUsed,
                rep.Delivered,
                1e-6,
                "GoodsStorage must conserve expedition-delivered raw Stone exactly.");

            double clothCraftedOff = recOff.Production?.Where(p => p.Camp == campOff.Id && p.Good == CraftGood.Cloth).Sum(p => p.Output) ?? 0.0;
            double animalCraftedOff = recOff.Production?.Where(p => p.Camp == campOff.Id && p.Good == CraftGood.AnimalFabric).Sum(p => p.Output) ?? 0.0;
            double animalUsedOff = recOff.Production?.Where(p => p.Camp == campOff.Id).Sum(p => p.AnimalFabric) ?? 0.0;
            Assert.NearAbs(
                campOff.Inventory.Cloth + campOff.Inventory.AnimalFabric + campOff.FabricConsumed + animalUsedOff,
                clothBefore + animalBefore + clothCraftedOff + animalCraftedOff,
                1e-6,
                "Mode=Off baseline under over-capacity GoodsStorage must conserve textiles exactly.");

            double finishedTools = camp.Inventory.Tools + camp.Inventory.HandTools + camp.Inventory.FarmTools;
            Assert.Finite(finishedTools, "Finished tools under GoodsStorage must remain finite.");
            Assert.AtLeast(finishedTools, 0.0, "Finished tools under GoodsStorage must remain non-negative.");
            TurnResolver.Invariants(w);
            TurnResolver.Invariants(wOff);
        }

        private static void T2_E16_01()
        {
            var wZero = WorldFixtures.BuildScarcityWorld(out var cZero, out int sZero, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0);
            wZero.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
            wZero.Config.Expeditions.ExpeditionHazardRatePerYear = 0.0;
            WorldFixtures.ValidateWorld(wZero);

            var wHaz = WorldFixtures.BuildScarcityWorld(out var cHaz, out int sHaz, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0);
            wHaz.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
            wHaz.Config.Expeditions.ExpeditionHazardRatePerYear = 0.05;
            WorldFixtures.ValidateWorld(wHaz);

            int popHazBefore = cHaz.Population;
            var recZero = WorldFixtures.StepTurn(wZero, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(cZero, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sZero, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }) }
            });
            var recHaz = WorldFixtures.StepTurn(wHaz, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(cHaz, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sHaz, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }) }
            });

            var repZero = recZero.ExpeditionReports?.FirstOrDefault(r => r.Camp == cZero.Id);
            var repHaz = recHaz.ExpeditionReports?.FirstOrDefault(r => r.Camp == cHaz.Id);
            Assert.NotNull(repZero, "Zero-hazard report must exist.");
            Assert.NotNull(repHaz, "Positive-hazard report must exist.");
            Assert.True(repHaz.Crew > 0, "Positive-hazard expedition must commit Crew > 0.");
            Assert.NearAbs(repZero.HazardMortalityAdded, 0.0, 1e-12, "HazardRate=0.0 must record HazardMortalityAdded == 0.");
            Assert.Greater(repHaz.HazardMortalityAdded, 0.0, "HazardRate=0.05 must record HazardMortalityAdded > 0.");
            Assert.Greater(cHaz.EffectiveMortalityRate, cZero.EffectiveMortalityRate,
                "Positive ExpeditionHazardRatePerYear must increase camp EffectiveMortalityRate via PhysicalDemography.");
            Assert.Equal(cHaz.Population, popHazBefore + recHaz.Growth - recHaz.Deaths,
                "Conserved integer demographic ledger must hold under hazard mortality.");
            TurnResolver.Invariants(wHaz);
        }

        private static void T2_F10_01()
        {
            // BaseExpeditionRange=4, no Pots => EffectiveRange = 4. d=4 legal/extractable, d=5 illegal/excluded
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int tileAt4, out _, distantHexOffset: 4, startingPots: 0.0, startingStone: 0, startingTools: 0);
            int tileAt5 = w.Map.At(13, 8); // d=5
            WorldFixtures.SetSurfaceAccessible(w, tileAt5, MaterialId.Stone, 5000.0);
            WorldFixtures.ExploreRadius(w, camp, 6);
            WorldFixtures.AddKnowledge(w, camp.People, tileAt5, MaterialId.Stone, observedBand: 4);
            WorldFixtures.ValidateWorld(w);

            var legal = ExpeditionEconomy.LegalSites(w, camp);
            Assert.True(legal.Any(s => s.Tile == tileAt4), "Site at exact EffectiveRange (d=4) must be in LegalSites.");
            Assert.False(legal.Any(s => s.Tile == tileAt5), "Site at EffectiveRange+1 (d=5) must be excluded from LegalSites.");

            var obs = WorldFixtures.Observe(w, camp.Player);
            var okOrder = WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = tileAt4, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20 });
            var badOrder = WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = tileAt5, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20 });
            Assert.Null(OrderRules.Validate(obs, okOrder), "Target at d=EffectiveRange must validate.");
            Assert.NotNull(OrderRules.Validate(obs, badOrder), "Target at d=EffectiveRange+1 must be rejected.");

            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { okOrder } });
            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id && r.Tile == tileAt4);
            Assert.NotNull(rep, "Site at d=EffectiveRange must be extractable.");
            Assert.Greater(rep.Delivered, 0.0, "Site at d=EffectiveRange must deliver > 0.");
        }

        private static void T2_F10_02()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out _, distantHexOffset: 5, startingPots: 100.0, grantPottery: true);
            w.Config.Expeditions.BaseExpeditionRange = 4;
            w.Config.Expeditions.PotteryRangeBonus = 6; // 4 + 6 = 10 > HardMaxRange=5
            w.Config.Expeditions.HardMaxRange = 5;
            w.Config.Validate();

            int tileAt5 = w.Map.At(13, 8);
            int tileAt6 = w.Map.At(14, 8);
            WorldFixtures.SetSurfaceAccessible(w, tileAt6, MaterialId.Stone, 5000.0);
            WorldFixtures.ExploreRadius(w, camp, 7);
            WorldFixtures.AddKnowledge(w, camp.People, tileAt6, MaterialId.Stone, observedBand: 4);
            WorldFixtures.ValidateWorld(w);

            var legal = ExpeditionEconomy.LegalSites(w, camp);
            Assert.True(legal.Any(s => s.Tile == tileAt5), "Site at HardMaxRange (d=5) must be legal.");
            Assert.False(legal.Any(s => s.Tile == tileAt6), "HardMaxRange must cap EffectiveRange so d=6 is excluded.");
        }

        private static void T2_F10_03()
        {
            // Site at d=4 <= BaseExpeditionRange=4, VisionRadius=2, ring 3 completely unexplored -> fog blocks path
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 4, exploreDistant: false, discoverDistant: false);
            camp.People.Memory = new ContactMemory(w.Config.Width);
            foreach (int t in w.Map.Radius(camp.Tile, 2)) camp.People.Memory.Explored.Add(t, w.Turn);
            camp.People.Memory.Explored.Add(stoneTile, w.Turn); // destination known, ring 3 unexplored!
            WorldFixtures.AddKnowledge(w, camp.People, stoneTile, MaterialId.Stone, observedBand: 4);
            WorldFixtures.ValidateWorld(w);

            var legal = ExpeditionEconomy.LegalSites(w, camp);
            Assert.False(legal.Any(s => s.Tile == stoneTile),
                "Path blocked by unexplored fog must be unreachable even when raw hex distance <= BaseExpeditionRange.");

            // Positive control: adding the single ring-3 bridge tile unblocks the known-tile path
            camp.People.Memory.Explored.Add(w.Map.At(11, 8), w.Turn);
            Assert.True(ExpeditionEconomy.LegalSites(w, camp).Any(s => s.Tile == stoneTile),
                "Adding the ring-3 bridge tile (11,8) to Memory.Explored must immediately make d=4 stoneTile reachable.");
        }

        // ==================== Contention, Subdivision & Native AI Boundaries ====================

        private static void T2_E17_01()
        {
            (double localAmt, double dAAmt, double dBAmt) RunContention(bool swapDistantIds)
            {
                var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 3, expeditionsEnabled: true, fission: false);
                var w = WorldFixtures.CreateEmptyWorld(cfg, 1701);
                WorldFixtures.CreateResourceState(w);
                int shared = w.Map.At(10, 8);
                int tLocal = w.Map.At(9, 8);  // d=1
                int tDistA = w.Map.At(13, 8); // d=3
                int tDistB = w.Map.At(10, 11); // d=3
                // Calibrate opening stock so local Step 4a takes ~70-80 Stone, leaving ~50-60 Stone (< combined distant RequestedGross)
                WorldFixtures.SetSurfaceAccessible(w, shared, MaterialId.Stone, 130.0);
                WorldFixtures.SetSurfaceAccessible(w, tLocal, MaterialId.Wood, 4000.0);
                WorldFixtures.SetSurfaceAccessible(w, tDistA, MaterialId.Wood, 4000.0);
                WorldFixtures.SetSurfaceAccessible(w, tDistB, MaterialId.Wood, 4000.0);

                var cLocal = WorldFixtures.AddVillage(w, 0, tLocal, population: 300, stone: 0, tools: 0, exploreRadius: 5);
                Camp cA, cB;
                if (!swapDistantIds)
                {
                    cA = WorldFixtures.AddVillage(w, 1, tDistA, population: 360, stone: 0, tools: 0, exploreRadius: 5);
                    cB = WorldFixtures.AddVillage(w, 2, tDistB, population: 360, stone: 0, tools: 0, exploreRadius: 5);
                }
                else
                {
                    cB = WorldFixtures.AddVillage(w, 1, tDistB, population: 360, stone: 0, tools: 0, exploreRadius: 5);
                    cA = WorldFixtures.AddVillage(w, 2, tDistA, population: 360, stone: 0, tools: 0, exploreRadius: 5);
                }
                WorldFixtures.CultivateFootprint(w, cLocal);
                WorldFixtures.CultivateFootprint(w, cA);
                WorldFixtures.CultivateFootprint(w, cB);
                WorldFixtures.AddKnowledge(w, cA.People, shared, MaterialId.Stone, 3);
                WorldFixtures.AddKnowledge(w, cB.People, shared, MaterialId.Stone, 3);
                WorldFixtures.ValidateWorld(w);

                double opening = w.Resources.SurfaceAccessible(shared, MaterialId.Stone);
                var orders = new Dictionary<int, List<Order>>
                {
                    [cLocal.Player] = new List<Order> { WorldFixtures.EconomyOrder(cLocal, new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false }) },
                    [cA.Player] = new List<Order> { WorldFixtures.EconomyOrder(cA, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = shared, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }) },
                    [cB.Player] = new List<Order> { WorldFixtures.EconomyOrder(cB, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = shared, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 15, AllowScouting = false }) }
                };
                var rec = WorldFixtures.StepTurn(w, orders);

                double loc = rec.MaterialTransfers?.Where(m => m.Camp == cLocal.Id && m.Tile == shared && m.Material == MaterialId.Stone).Sum(m => m.Amount) ?? 0.0;
                var repA = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == cA.Id);
                var repB = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == cB.Id);
                Assert.NotNull(repA, "Distant camp A report must exist.");
                Assert.NotNull(repB, "Distant camp B report must exist.");
                Assert.Greater(loc, 0.0, "Local camp must gather first in Step 4a.");
                Assert.Less(loc, opening, "Local camp must leave positive remainder for distant contention.");
                Assert.Greater(repA.RealizedGross, 0.0, "Distant camp A must extract positive remainder.");
                Assert.Greater(repB.RealizedGross, 0.0, "Distant camp B must extract positive remainder.");
                Assert.Greater(repA.RequestedGross + repB.RequestedGross, opening - loc, "Combined distant RequestedGross must exceed post-local remainder.");
                Assert.NearAbs(
                    repA.RealizedGross / Math.Max(1e-9, repA.RequestedGross),
                    repB.RealizedGross / Math.Max(1e-9, repB.RequestedGross),
                    1e-6,
                    "Competing distant camps must receive identical proportional ratio of RequestedGross.");
                var src = w.MaterialSources.FirstOrDefault(s => s.Id == WorldFixtures.SurfaceSourceId(shared, MaterialId.Stone));
                double rem = src != null ? src.Remaining : opening;
                Assert.NearAbs(rem + loc + repA.RealizedGross + repB.RealizedGross, opening, 1e-4, "Total stock must be conserved.");
                return (loc, repA.RealizedGross, repB.RealizedGross);
            }

            var run1 = RunContention(swapDistantIds: false);
            var run2 = RunContention(swapDistantIds: true);
            Assert.Greater(run1.localAmt, 0.0, "Local camp must gather first.");
            Assert.Greater(run1.dAAmt, 0.0, "Distant camp A must receive positive share.");
            Assert.Greater(run1.dBAmt, 0.0, "Distant camp B must receive positive share.");
            Assert.NearAbs(run1.dAAmt, run2.dAAmt, 1e-4, "Distant camp A realized gross must be invariant to swapping entity/player IDs.");
            Assert.NearAbs(run1.dBAmt, run2.dBAmt, 1e-4, "Distant camp B realized gross must be invariant to swapping entity/player IDs.");
        }

        private static void T2_E18_01()
        {
            // Calibrate BaseHaulPerWorkerYear=0.5 & MaxCrewPercent=2 so haulCap strictly binds below usefulShortfall across 20yr and 2x10yr
            var w20 = WorldFixtures.BuildScarcityWorld(out var c20, out int s20, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0);
            w20.Config.Expeditions.BaseHaulPerWorkerYear = 0.5;
            WorldFixtures.ConfigureSmoothCalendar(w20, startDays: 0.0, fixedTurnYears: 20.0);
            var w10 = WorldFixtures.BuildScarcityWorld(out var c10, out int s10, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0);
            w10.Config.Expeditions.BaseHaulPerWorkerYear = 0.5;
            WorldFixtures.ConfigureSmoothCalendar(w10, startDays: 0.0, fixedTurnYears: 10.0);

            var pol20 = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = s20, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 2, AllowScouting = false };
            var pol10 = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = s10, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 2, AllowScouting = false };

            var rec20 = WorldFixtures.StepTurn(w20, new Dictionary<int, List<Order>> { [0] = new List<Order> { WorldFixtures.EconomyOrder(c20, pol20) } });
            var rec10a = WorldFixtures.StepTurn(w10, new Dictionary<int, List<Order>> { [0] = new List<Order> { WorldFixtures.EconomyOrder(c10, pol10) } });
            var rec10b = WorldFixtures.StepTurn(w10, new Dictionary<int, List<Order>> { [0] = new List<Order> { WorldFixtures.EconomyOrder(c10, pol10) } });

            var r20 = rec20.ExpeditionReports?.FirstOrDefault(r => r.Camp == c20.Id);
            var r10a = rec10a.ExpeditionReports?.FirstOrDefault(r => r.Camp == c10.Id);
            var r10b = rec10b.ExpeditionReports?.FirstOrDefault(r => r.Camp == c10.Id);
            Assert.NotNull(r20, "20yr report must exist.");
            Assert.NotNull(r10a, "10yr turn 1 report must exist.");
            Assert.NotNull(r10b, "10yr turn 2 report must exist.");
            Assert.Greater(r20.Delivered, 0.0, "20yr Delivered > 0.");
            Assert.Greater(r10a.Delivered + r10b.Delivered, 0.0, "2x10yr Delivered > 0.");
            Assert.NearRelative(r10a.Delivered / Math.Max(1, r10a.Crew), (r20.Delivered / Math.Max(1, r20.Crew)) * 0.5, 0.25,
                "10yr per-crew delivery should scale proportionally (~0.5x) with physical turn duration.");

            // Also verify scalar vs 4-worker reversed replay parity on expedition world
            var wS = WorldFixtures.BuildScarcityWorld(out var cS, out int sS, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0);
            var wP = SaveRoundTrip.Clone(wS);
            var ord = new Dictionary<int, List<Order>> { [0] = new List<Order> { WorldFixtures.EconomyOrder(cS, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sS, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 15, AllowScouting = false }) } };
            WorldFixtures.StepTurn(wS, ord, new PhaseExecution(1));
            WorldFixtures.StepTurn(wP, ord, new PhaseExecution(4, 1, true, 1));
            Assert.Equal(SaveCodec.Fingerprint(wP), SaveCodec.Fingerprint(wS), "Scalar vs 4-worker reversed expedition resolution must match bit-for-bit.");
        }

        private static void T2_E19_01()
        {
            // Positive control: safe population & food margin dispatches a scout on acute MaterialSearch
            var wSafe = WorldFixtures.BuildScarcityWorld(out var cSafe, out _, out _, population: 350, exploreDistant: false, discoverDistant: false, startingStone: 0, startingClay: 0, startingTools: 0);
            cSafe.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true };
            WorldFixtures.ValidateWorld(wSafe);
            var obsSafe = WorldFixtures.Observe(wSafe, 0, true);
            Assert.True(obsSafe.Settlements[0].InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Urgency >= wSafe.Config.Expeditions.ScoutUrgencyThreshold),
                "Safe control precondition: acute MaterialSearch >= ScoutUrgencyThreshold.");
            var decSafe = new HeuristicTribePolicy().Decide(obsSafe, cSafe.Mandate);
            Assert.True(decSafe.Orders.Any(o => o.Kind == OrderKind.Dispatch && o.Entity == cSafe.Id),
                "Positive control: safe-margin camp with acute MaterialSearch must dispatch a scout.");

            // Case A: Population at MinimumCamp + 1
            var wLowPop = WorldFixtures.BuildScarcityWorld(out var cLowPop, out _, out _, population: 7, exploreDistant: false, discoverDistant: false, startingStone: 0, startingClay: 0, startingTools: 0);
            cLowPop.Population = wLowPop.Config.MinimumCamp + 1;
            cLowPop.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true };
            WorldFixtures.ValidateWorld(wLowPop);
            var obsLowPop = WorldFixtures.Observe(wLowPop, 0, true);
            Assert.True(obsLowPop.Settlements[0].InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Urgency >= wLowPop.Config.Expeditions.ScoutUrgencyThreshold),
                "Case A precondition: acute MaterialSearch >= ScoutUrgencyThreshold.");
            var decPop = new HeuristicTribePolicy().Decide(obsLowPop, cLowPop.Mandate);
            Assert.False(decPop.Orders.Any(o => o.Kind == OrderKind.Dispatch && o.Entity == cLowPop.Id),
                "Camp at MinimumCamp+1 must NOT dispatch a scout despite MaterialSearch.");

            // Case B: Food at reserve floor
            var wLowFood = WorldFixtures.BuildScarcityWorld(out var cLowFood, out _, out _, population: 200, exploreDistant: false, discoverDistant: false, startingStone: 0, startingClay: 0, startingTools: 0);
            double reserve = cLowFood.Population * PhysicalDemography.FoodPerPersonYear(wLowFood.Config) * (wLowFood.Config.TurnDays / wLowFood.Config.DaysPerYear) * wLowFood.Config.CampProvisionReserveTurns;
            cLowFood.PlantFood = Math.Max(1.0, reserve * 0.5);
            cLowFood.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true };
            WorldFixtures.ValidateWorld(wLowFood);
            var obsLowFood = WorldFixtures.Observe(wLowFood, 0, true);
            Assert.True(obsLowFood.Settlements[0].InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Urgency >= wLowFood.Config.Expeditions.ScoutUrgencyThreshold),
                "Case B precondition: acute MaterialSearch >= ScoutUrgencyThreshold.");
            var decFood = new HeuristicTribePolicy().Decide(obsLowFood, cLowFood.Mandate);
            Assert.False(decFood.Orders.Any(o => o.Kind == OrderKind.Dispatch && o.Entity == cLowFood.Id),
                "Camp at food reserve floor must NOT dispatch a scout despite MaterialSearch.");
        }

        private static void T2_E19_02()
        {
            WorldState BuildMultiNeed(bool addExistingScout, out Camp camp)
            {
                var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: true, trade: true);
                var w = WorldFixtures.CreateEmptyWorld(cfg, 1902);
                WorldFixtures.CreateResourceState(w);
                int home = w.Map.At(8, 8);
                foreach (int t in w.Map.Radius(home, 1))
                    w.Tiles[t] = WorldFixtures.MakeFertileTile(t, cfg, moisture: 0.25f, waterSource: FreshwaterSource.RainPool, maxFreshwater: 2.0f);
                camp = WorldFixtures.AddVillage(w, 0, home, population: 450, stone: 0, clay: 0, wood: 0, pots: 0, tools: 0, exploreRadius: 2);
                camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true };
                WorldFixtures.AddManagedHerd(w, camp, "goat", animals: 700);
                if (addExistingScout)
                    WorldFixtures.AddHunter(w, camp, w.Map.At(10, 8), 20, objective: ScoutObjective.MaterialSearch);
                WorldFixtures.ValidateWorld(w);
                return w;
            }

            // Positive control: 0 active scouts with >= 2 acute needs emits exactly 1 Dispatch
            var wZero = BuildMultiNeed(addExistingScout: false, out var cZero);
            var obsZero = WorldFixtures.Observe(wZero, cZero.Player, recommendEconomy: true);
            int acuteCountZero = obsZero.Settlements[0].InformationNeeds.Count(n => n.Urgency >= wZero.Config.Expeditions.ScoutUrgencyThreshold);
            Assert.AtLeast(acuteCountZero, 2, "Precondition: >= 2 concurrent acute InformationNeeds must meet ScoutUrgencyThreshold.");
            var decZero = new HeuristicTribePolicy().Decide(obsZero, cZero.Mandate);
            Assert.Equal(decZero.Orders.Count(o => o.Kind == OrderKind.Dispatch && o.Entity == cZero.Id), 1,
                "Positive control: 0-scout camp with >= 2 concurrent acute needs must dispatch exactly 1 scout.");

            // Negative case: identical world with 1 active scout emits 0 Dispatches
            var wOne = BuildMultiNeed(addExistingScout: true, out var cOne);
            var obsOne = WorldFixtures.Observe(wOne, cOne.Player, recommendEconomy: true);
            int acuteCountOne = obsOne.Settlements[0].InformationNeeds.Count(n => n.Urgency >= wOne.Config.Expeditions.ScoutUrgencyThreshold);
            Assert.AtLeast(acuteCountOne, 2, "Precondition: 1-scout camp must still have >= 2 concurrent acute needs.");
            var decOne = new HeuristicTribePolicy().Decide(obsOne, cOne.Mandate);
            Assert.False(decOne.Orders.Any(o => o.Kind == OrderKind.Dispatch && o.Entity == cOne.Id),
                "Native AI must NEVER dispatch a second active scout when camp already has 1 active scout.");
        }

        private static void T2_E19_03()
        {
            // Camp with ample local Stone/Clay/Wood/Water/Housing, zero known partners (only ContactRouteSearch active)
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: false, trade: true);
            // Lower ScoutUrgencyThreshold below ContactRouteSearch urgency (~0.22) so category exclusion (not urgency threshold) is genuinely tested!
            cfg.Expeditions.ScoutUrgencyThreshold = 0.10;
            var w = WorldFixtures.CreateEmptyWorld(cfg, 1903);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Stone, 8000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Clay, 8000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 8000);
            var camp = WorldFixtures.AddVillage(w, 0, home, population: 250, stone: 300, clay: 300, wood: 300, pots: 50, tools: 80, housingCoverage: 1.1, exploreRadius: 2);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true };
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var needs = obs.Settlements[0].InformationNeeds;
            var contactNeed = needs.FirstOrDefault(n => n.Kind == InformationNeedKind.ContactRouteSearch);
            Assert.NotNull(contactNeed, "Fixture must have ContactRouteSearch emitted.");
            Assert.AtLeast(contactNeed.Urgency, w.Config.Expeditions.ScoutUrgencyThreshold,
                "ContactRouteSearch urgency must meet or exceed ScoutUrgencyThreshold so category exclusion is genuinely tested.");
            Assert.False(needs.Any(n => n.Kind != InformationNeedKind.ContactRouteSearch && n.Urgency >= w.Config.Expeditions.ScoutUrgencyThreshold),
                "No non-ContactRouteSearch need may exceed ScoutUrgencyThreshold in this fixture.");
            var dec = new HeuristicTribePolicy().Decide(obs, camp.Mandate);
            Assert.False(dec.Orders.Any(o => o.Kind == OrderKind.Dispatch && o.Entity == camp.Id),
                "Native AI must NOT dispatch a dedicated scout solely for ContactRouteSearch.");
        }

        private static void T2_E22_01()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 4, exploreDistant: true, discoverDistant: false);
            WorldFixtures.SetSurfaceAccessible(w, stoneTile, MaterialId.Stone, 8765.0);
            WorldFixtures.AddKnowledge(w, camp.People, stoneTile, MaterialId.Stone, observedBand: 4, discoveredDays: 0.0, surveyedDays: 365.0);
            camp.People.SurveyMemory = new List<TileSurveySnapshot>
            {
                new TileSurveySnapshot
                {
                    Tile = stoneTile,
                    SurveyedDays = 365.0,
                    FreshwaterSource = FreshwaterSource.Oasis,
                    FreshwaterBand = 3,
                    PastureForageBand = 2,
                    WildHerdSpecies = "gazelle",
                    WildHerdBand = 2,
                    SiteSupportBand = 3,
                    HasObservedClaim = false
                }
            };
            // Place a live unseen rival camp & wild herd on stoneTile (outside vision!) — must NOT leak live occupants!
            WorldFixtures.AddVillage(w, 1, stoneTile, population: 200, exploreRadius: 1);
            w.Days = 1095.0;
            WorldFixtures.ValidateWorld(w);

            var obs = WorldFixtures.Observe(w, camp.Player);
            Assert.True(TileDetails.IsRemembered(obs, stoneTile), "Tile at d=4 must be remembered outside vision.");
            string desc = TileDetails.DescribeRemembered(obs, stoneTile);
            Assert.Contains(desc, "Stone", "DescribeRemembered must show discovered Stone.");
            Assert.Contains(desc, "SURVEY", "DescribeRemembered must show dated survey snapshot.");
            Assert.NotContains(desc, "200 people", "DescribeRemembered must never leak live unseen rival population.");
            double liveStock = w.Resources.SurfaceAccessible(stoneTile, MaterialId.Stone);
            Assert.NotContains(desc, Math.Round(liveStock).ToString(System.Globalization.CultureInfo.InvariantCulture),
                "DescribeRemembered must never expose live unseen stock quantity.");
        }
    }
}
