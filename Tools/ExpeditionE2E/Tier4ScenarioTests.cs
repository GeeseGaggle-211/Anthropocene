using System;
using System.Collections.Generic;
using System.Linq;
using Anthropocene.Simulation;

namespace Anthropocene.ExpeditionE2E
{
    internal static class Tier4ScenarioTests
    {
        public static List<E2ETestCase> All()
        {
            return new List<E2ETestCase>
            {
                new E2ETestCase("T4-01", 4, "F12+F13", "Controlled Scarcity Witness (E20): zero local Stone/Clay -> scout -> discover -> paid expedition -> craft", T4_01),
                new E2ETestCase("T4-02", 4, "F11", "Multi-Camp Scarce Outcrop Contention across 6 turns until depletion with conservation", T4_02),
                new E2ETestCase("T4-03", 4, "F09+F10", "Archipelago Watercraft & Rugged Highland Expedition with Pottery progression", T4_03),
                new E2ETestCase("T4-04", 4, "F08+F10", "Multi-Generation Fission Frontier Expansion with inherited knowledge and expeditions", T4_04),
                new E2ETestCase("T4-05", 4, "F07", "Copper Age Transition Readiness: pre/post CopperWorking, deep hidden, expedition scope", T4_05),
                new E2ETestCase("T4-06", 4, "F08+F10", "SmoothCalendar Subdivision Consistency across 40yr and 120yr (20yr vs 2x10yr)", T4_06),
                new E2ETestCase("T4-07", 4, "F12+F15", "Native AI Full-Settlement Lifecycle Stress (48x24, 6 tribes, 14 turns, zero-omniscience)", T4_07),
                new E2ETestCase("T4-08", 4, "F01+F02", "Disabled-Config Legacy Compatibility & Rollout Parity on untouched OpeningConfig.json", T4_08),
                new E2ETestCase("T4-09", 4, "F09+F10", "Pottery Range & Endurance Expansion Lifecycle unlocking d=5 Stone expedition", T4_09),
                new E2ETestCase("T4-10", 4, "F02+F15", "Mid-Campaign Save/Load + 4-Worker Parallel Determinism Replay (turn 3 save + 4 turns)", T4_10)
            };
        }

        private static void T4_01()
        {
            // Zero local Stone/Clay (d<=1 empty), distant Stone/Clay outcrops at d=3..4 hidden in fog, zero grants
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: false, trade: false);
            cfg.VisionRadius = 2;
            var w = WorldFixtures.CreateEmptyWorld(cfg, 4001);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 6000.0);
            // Place distant Stone/Clay outcrops in a ring at d=3 (outside VisionRadius=2 -> hidden in fog!)
            foreach (int t in w.Map.Radius(home, 4))
            {
                int d = w.Map.Distance(home, t);
                if (d == 3)
                {
                    WorldFixtures.SetSurfaceAccessible(w, t, MaterialId.Stone, 4000.0);
                    WorldFixtures.SetSurfaceAccessible(w, t, MaterialId.Clay, 4000.0);
                }
            }

            var village = WorldFixtures.AddVillage(w, 0, home, population: 360, stone: 0.0, clay: 0.0, wood: 250.0, pots: 0.0, tools: 0.0, foodYears: 18.0, exploreRadius: 2);
            village.Inventory.HandTools = 0.0;
            village.Inventory.FarmTools = 0.0;
            village.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = true };
            WorldFixtures.CultivateFootprint(w, village, capital: 0.7);
            WorldFixtures.ValidateWorld(w);

            Assert.Equal(w.MaterialKnowledge.Count, 0, "Village must start with zero discovered distant outcrops.");

            bool dispatchedScout = false;
            bool discoveredDistant = false;
            bool ranPaidExpedition = false;
            bool craftedFromExpedition = false;

            for (int t = 0; t < 12; t++)
            {
                int huntersBefore = w.Hunters.Count;
                var rec = WorldFixtures.StepAiTurn(w);
                if (w.Hunters.Count > huntersBefore || w.Hunters.Any(h => h.ScoutObjective != ScoutObjective.None))
                    dispatchedScout = true;
                if (w.MaterialKnowledge.Any(k => k.Society == village.SocietyId && w.Map.Distance(village.Tile, k.Tile) >= 2 &&
                    (ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone || ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Clay)))
                    discoveredDistant = true;

                var exp = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == village.Id && r.Delivered > 0 && r.Crew > 0 && r.ProvisionFood > 0 && r.TransitLoss > 0);
                if (exp != null)
                {
                    ranPaidExpedition = true;
                    if (rec.Production != null && rec.Production.Any(p => p.Camp == village.Id && p.Output > 0 &&
                        (p.Good == CraftGood.Tools || p.Good == CraftGood.HandTools || p.Good == CraftGood.FarmTools || p.Good == CraftGood.Pots)))
                        craftedFromExpedition = true;
                }
                if (dispatchedScout && discoveredDistant && ranPaidExpedition && craftedFromExpedition)
                    break;
            }

            Assert.True(dispatchedScout, "Scarcity Witness: Native AI must dispatch a scout Hunter.");
            Assert.True(discoveredDistant, "Scarcity Witness: Scout must traverse fog and discover distant Stone/Clay.");
            Assert.True(ranPaidExpedition, "Scarcity Witness: DemandControl must execute paid Perform Expedition (Crew>0, ProvisionFood>0, TransitLoss>0, Delivered>0).");
            Assert.True(craftedFromExpedition, "Scarcity Witness: Village must craft tools/pots on expedition turn with zero grants.");
        }

        private static void T4_02()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 3, expeditionsEnabled: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 4002);
            WorldFixtures.CreateResourceState(w);
            int sharedRidge = w.Map.At(10, 8);
            int tLocal = w.Map.At(9, 8);
            int tDist1 = w.Map.At(13, 8);
            int tDist2 = w.Map.At(10, 11);
            WorldFixtures.SetSurfaceAccessible(w, sharedRidge, MaterialId.Stone, 220.0);
            WorldFixtures.SetSurfaceAccessible(w, tLocal, MaterialId.Wood, 6000.0);
            WorldFixtures.SetSurfaceAccessible(w, tDist1, MaterialId.Wood, 6000.0);
            WorldFixtures.SetSurfaceAccessible(w, tDist2, MaterialId.Wood, 6000.0);

            var cLocal = WorldFixtures.AddVillage(w, 0, tLocal, population: 300, stone: 0, tools: 0, exploreRadius: 5);
            var cD1 = WorldFixtures.AddVillage(w, 1, tDist1, population: 360, stone: 0, tools: 0, exploreRadius: 5);
            var cD2 = WorldFixtures.AddVillage(w, 2, tDist2, population: 360, stone: 0, tools: 0, exploreRadius: 5);
            WorldFixtures.CultivateFootprint(w, cLocal);
            WorldFixtures.CultivateFootprint(w, cD1);
            WorldFixtures.CultivateFootprint(w, cD2);
            WorldFixtures.AddKnowledge(w, cD1.People, sharedRidge, MaterialId.Stone, 3);
            WorldFixtures.AddKnowledge(w, cD2.People, sharedRidge, MaterialId.Stone, 3);
            WorldFixtures.ValidateWorld(w);

            double opening = w.Resources.SurfaceAccessible(sharedRidge, MaterialId.Stone);
            double totalLocalGathered = 0.0;
            double totalDistantDebited = 0.0;
            bool sawContention = false;

            for (int t = 0; t < 6; t++)
            {
                var orders = new Dictionary<int, List<Order>>
                {
                    [0] = new List<Order> { WorldFixtures.EconomyOrder(cLocal, new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false }) },
                    [1] = new List<Order> { WorldFixtures.EconomyOrder(cD1, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sharedRidge, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }) },
                    [2] = new List<Order> { WorldFixtures.EconomyOrder(cD2, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sharedRidge, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }) }
                };
                var rec = WorldFixtures.StepTurn(w, orders);
                totalLocalGathered += rec.MaterialTransfers?.Where(m => m.Camp == cLocal.Id && m.Tile == sharedRidge && m.Material == MaterialId.Stone).Sum(m => m.Amount) ?? 0.0;
                var r1 = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == cD1.Id && r.Tile == sharedRidge);
                var r2 = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == cD2.Id && r.Tile == sharedRidge);
                if (r1 != null) totalDistantDebited += r1.RealizedGross;
                if (r2 != null) totalDistantDebited += r2.RealizedGross;
                if (r1 != null && r2 != null && r1.RealizedGross > 0 && r2.RealizedGross > 0 &&
                    r1.RealizedGross < r1.RequestedGross - 1e-4)
                {
                    sawContention = true;
                    Assert.NearAbs(r1.RealizedGross / Math.Max(1e-9, r1.RequestedGross),
                        r2.RealizedGross / Math.Max(1e-9, r2.RequestedGross), 1e-4,
                        "Proportional contention share must match across equal-priority distant villages.");
                }
            }

            var src = w.MaterialSources.FirstOrDefault(s => s.Id == WorldFixtures.SurfaceSourceId(sharedRidge, MaterialId.Stone));
            double remaining = src != null ? src.Remaining : opening;
            Assert.Greater(totalLocalGathered, 0.0, "Local camp must gather from shared ridge.");
            Assert.Greater(totalDistantDebited, 0.0, "Distant camps must extract from shared ridge.");
            Assert.True(sawContention || remaining <= 1e-3, "Ridge must reach contention or full depletion across 6 turns.");
            Assert.NearAbs(remaining + totalLocalGathered + totalDistantDebited, opening, 1e-3, "Cumulative conservation must hold across all 6 turns.");
        }

        private static void T4_03()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: false);
            cfg.VisionRadius = 2;
            var w = WorldFixtures.CreateEmptyWorld(cfg, 4003);
            int home = w.Map.At(5, 8);
            int shallowsTile = w.Map.At(6, 8);
            int highlandTile = w.Map.At(7, 8);
            int stoneTile = w.Map.At(8, 8); // d=3 across Shallows + rugged highland

            for (int y = 0; y < cfg.Height; y++)
            {
                int col6 = w.Map.At(6, y);
                int col0 = w.Map.At(0, y);
                int col11 = w.Map.At(11, y);
                if (col6 >= 0) w.Tiles[col6] = WorldFixtures.MakeShallowsTile(col6, cfg);
                if (col0 >= 0) w.Tiles[col0] = WorldFixtures.MakeOceanTile(col0, cfg);
                if (col11 >= 0) w.Tiles[col11] = WorldFixtures.MakeOceanTile(col11, cfg);
                int col7 = w.Map.At(7, y);
                if (col7 >= 0) w.Tiles[col7] = WorldFixtures.MakeHighlandTile(col7, cfg, elevation: 0.85f, elevationLevel: 7);
            }

            WorldFixtures.CreateResourceState(w);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 5000.0);
            WorldFixtures.SetSurfaceAccessible(w, stoneTile, MaterialId.Stone, 5000.0);

            var camp = WorldFixtures.AddVillage(w, 0, home, population: 360, grantWatercraft: true, grantPottery: true, stone: 0, clay: 0, tools: 0, pots: 0, exploreRadius: 2);
            var scout = WorldFixtures.AddHunter(w, camp, home, 20, objective: ScoutObjective.MaterialSearch);
            WorldFixtures.ValidateWorld(w);

            // Turn 1: scout crosses Shallows -> highlandTile
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Move, scout.Id, destination: shallowsTile) } });
            // Turn 2: scout moves to stoneTile and prospects
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, scout.Id, destination: stoneTile) } });

            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone),
                "Scout crossing Shallows + Highland must discover island Stone.");

            // Turn 3: run Target expedition without Pots
            var recNoPots = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20, AllowScouting = false }) }
            });
            var repNoPots = recNoPots.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id && r.Tile == stoneTile);
            Assert.NotNull(repNoPots, "Archipelago expedition without Pots must execute.");
            Assert.Greater(repNoPots.EffectiveDistance, 3.0, "Shallows + rugged highland must push EffectiveDistance strictly above hex distance 3.");
            Assert.Greater(repNoPots.Delivered, 0.0, "Archipelago expedition must deliver Stone.");

            // Turn 4: equip full Pots -> loss rate must improve
            camp.Inventory.Pots = camp.Population * 0.25;
            camp.Inventory.Stone = 0.0;
            camp.Inventory.Tools = 0.0;
            var recPots = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20, AllowScouting = false }) }
            });
            var repPots = recPots.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id && r.Tile == stoneTile);
            Assert.NotNull(repPots, "Archipelago expedition with Pots must execute.");
            Assert.Greater(repNoPots.TransitLoss / Math.Max(1e-9, repNoPots.RealizedGross),
                repPots.TransitLoss / Math.Max(1e-9, repPots.RealizedGross),
                "Pottery progression must lower transit loss fraction across archipelago route.");
        }

        private static void T4_04()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: true);
            cfg.DemographicModel = DemographicModel.LegacyQoLNetGrowth;
            cfg.FissionGainThreshold = 0.0;
            cfg.FissionGainDiscourage = 0.0;
            cfg.FissionGainEncourage = 0.0;
            cfg.FissionHousingRelief = 1.0;
            cfg.FissionDaughterMargin = 1.0;
            var w = WorldFixtures.CreateEmptyWorld(cfg, 4004);
            w.Turn = 3;
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            int stoneTile = w.Map.At(11, 8);
            int clayTile = w.Map.At(8, 11);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 6000.0);
            WorldFixtures.SetSurfaceAccessible(w, stoneTile, MaterialId.Stone, 6000.0);
            WorldFixtures.SetSurfaceAccessible(w, clayTile, MaterialId.Clay, 6000.0);

            var parent = WorldFixtures.AddVillage(w, 0, home, population: 400, stone: 300, clay: 300, wood: 300, pots: 80, tools: 100, housingCoverage: 0.25, foodYears: 18.0, exploreRadius: 5);
            WorldFixtures.CultivateFootprint(w, parent, capital: 0.7);
            parent.FissionPolicy = FissionPolicy.Encourage;
            parent.FissionEligibleTurn = 1;
            parent.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            var scout = WorldFixtures.AddHunter(w, parent, stoneTile, 20, objective: ScoutObjective.MaterialSearch);
            WorldFixtures.ValidateWorld(w);

            // Turn 1: scout prospects Stone & records survey snapshot
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, scout.Id) } });
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == parent.SocietyId && k.Tile == stoneTile), "Parent discovered Stone.");
            Assert.True(parent.People.SurveyMemory != null && parent.People.SurveyMemory.Any(s => s.Tile == stoneTile), "Parent recorded SurveyMemory.");

            // Trigger fission
            FissionReport fission = null;
            for (int t = 0; t < 5 && fission == null; t++)
            {
                var rec = WorldFixtures.StepTurn(w);
                fission = rec.Fissions?.FirstOrDefault(f => f.ParentCamp == parent.Id);
            }
            Assert.NotNull(fission, "Parent village must fission.");
            var daughter = w.Camps.First(c => c.Id == fission.DaughterCamp);
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == daughter.SocietyId && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone),
                "Daughter society must inherit Stone MaterialKnowledge on Fission.");
            Assert.True(daughter.People.SurveyMemory != null && daughter.People.SurveyMemory.Any(s => s.Tile == stoneTile),
                "Daughter society must inherit SurveyMemory on Fission.");
            int dist = w.Map.Distance(daughter.Tile, stoneTile);
            Assert.True(dist >= 2 && dist <= 6,
                $"Daughter tile {daughter.Tile} must land within expedition range [2, 6] of inherited stoneTile {stoneTile} (got dist={dist}).");

            // Prepare daughter for independent expedition strictly on inherited stoneTile
            WorldFixtures.ExploreRadius(w, daughter, 6);
            daughter.Inventory.Stone = 0.0;
            daughter.Inventory.Tools = 0.0;
            daughter.Inventory.Pots = Math.Max(daughter.Inventory.Pots, daughter.Population * 0.25);
            daughter.PlantFood = daughter.Population * PhysicalDemography.FoodPerPersonYear(w.Config) * 15.0;
            WorldFixtures.ValidateWorld(w);

            // Run 2 consecutive independent daughter expeditions on inherited stoneTile
            int completed = 0;
            for (int t = 0; t < 2; t++)
            {
                var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
                {
                    [daughter.Player] = new List<Order> { WorldFixtures.EconomyOrder(daughter, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }) }
                });
                var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == daughter.Id && r.Delivered > 0);
                if (rep != null) completed++;
                daughter.Inventory.Stone = 0.0;
            }
            Assert.Equal(completed, 2, "Daughter society must independently execute 2 consecutive paid expeditions on inherited Stone.");
        }

        private static void T4_05()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int targetTile, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false, distantStoneAccessible: 4000.0, distantClayAccessible: 0.0);
            WorldFixtures.AddDepositBody(w, id: 40051, tile: targetTile, material: MaterialId.Copper, quantity: 4000.0, exposure: 10000, burial: BurialDepth.Shallow);
            WorldFixtures.AddDepositBody(w, id: 40052, tile: targetTile, material: MaterialId.Copper, quantity: 4000.0, exposure: 10000, burial: BurialDepth.Deep);
            var h = WorldFixtures.AddHunter(w, camp, targetTile, 20);
            WorldFixtures.ValidateWorld(w);

            // Phase 1: pre-CopperWorking -> discovers Stone only
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == targetTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone),
                "Pre-CopperWorking prospecting must discover Stone.");
            Assert.False(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == targetTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Copper),
                "Pre-CopperWorking prospecting must NOT discover Copper.");

            // Phase 2: unlock CopperWorking + re-prospect -> discovers shallow Copper ONLY; deep Copper remains permanently hidden
            WorldFixtures.AddTech(camp.People, NeolithicTech.CopperWorking);
            h.CarriedFood = Supply.Capacity(w, h);
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });

            var coppers = w.MaterialKnowledge.Where(k => k.Society == camp.SocietyId && k.Tile == targetTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Copper).ToList();
            Assert.Equal(coppers.Count, 1, "Post-CopperWorking prospecting must discover exactly 1 shallow Copper source.");
            Assert.Contains(coppers[0].Source, "40051", "Shallow Copper body 40051 must be discovered, NOT deep 40052.");

            // Phase 3: Perform Expedition remains scoped to {Stone, Clay, Wood}
            var legal = ExpeditionEconomy.LegalSites(w, camp);
            Assert.True(legal.Any(s => s.Tile == targetTile && s.Material == MaterialId.Stone), "Stone remains a legal expedition target.");
            Assert.False(legal.Any(s => s.Material == MaterialId.Copper), "Copper must remain excluded from Perform Expedition targets.");
        }

        private static void T4_06()
        {
            WorldState Build(double stepYears, out Camp camp, out int stoneTile)
            {
                var w = WorldFixtures.BuildScarcityWorld(out camp, out stoneTile, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0, startingPots: 40.0, grantPottery: true);
                w.Config.Expeditions.SurveyMemoryYears = 100.0;
                w.Config.Expeditions.BaseHaulPerWorkerYear = 0.5;
                camp.People.SurveyMemory = new List<TileSurveySnapshot>
                {
                    new TileSurveySnapshot { Tile = stoneTile, SurveyedDays = 1.0 * w.Config.DaysPerYear, FreshwaterBand = 3, PastureForageBand = 3, SiteSupportBand = 3 }
                };
                WorldFixtures.ConfigureSmoothCalendar(w, startDays: 0.0, fixedTurnYears: stepYears);
                WorldFixtures.ValidateWorld(w);
                return w;
            }

            var w20 = Build(20.0, out var c20, out int s20);
            var w10 = Build(10.0, out var c10, out int s10);
            var pol20 = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = s20, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 2, AllowScouting = false };
            var pol10 = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = s10, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 2, AllowScouting = false };

            double deliv20_40yr = 0.0, deliv10_40yr = 0.0;
            double prov20_40yr = 0.0, prov10_40yr = 0.0;
            // First 40 physical years (2 turns of 20yr vs 4 turns of 10yr)
            for (int i = 0; i < 2; i++)
            {
                var rec = WorldFixtures.StepTurn(w20, new Dictionary<int, List<Order>> { [0] = new List<Order> { WorldFixtures.EconomyOrder(c20, pol20) } });
                var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == c20.Id);
                Assert.NotNull(rep, "20yr expedition report must exist.");
                deliv20_40yr += rep.Delivered;
                prov20_40yr += rep.ProvisionFood;
                c20.Inventory.Stone = 0.0;
            }
            for (int i = 0; i < 4; i++)
            {
                var rec = WorldFixtures.StepTurn(w10, new Dictionary<int, List<Order>> { [0] = new List<Order> { WorldFixtures.EconomyOrder(c10, pol10) } });
                var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == c10.Id);
                Assert.NotNull(rep, "10yr expedition report must exist.");
                deliv10_40yr += rep.Delivered;
                prov10_40yr += rep.ProvisionFood;
                c10.Inventory.Stone = 0.0;
            }

            Assert.Greater(deliv20_40yr, 0.0, "40yr 20-yr-step Delivered > 0.");
            Assert.Greater(deliv10_40yr, 0.0, "40yr 10-yr-step Delivered > 0.");
            Assert.NearRelative(deliv10_40yr, deliv20_40yr, 0.35, "40yr cumulative deliveries should stay consistent across 20yr vs 10yr steps.");
            Assert.NearRelative(prov10_40yr, prov20_40yr, 0.35, "40yr cumulative provisions should stay consistent across 20yr vs 10yr steps.");
            Assert.True(c20.People.SurveyMemory.Any(s => s.Tile == s20), "At 40yr (<100yr), 20yr SurveyMemory retained.");
            Assert.True(c10.People.SurveyMemory.Any(s => s.Tile == s10), "At 40yr (<100yr), 10yr SurveyMemory retained.");

            // Continue to 120 physical years (+80 years) -> SurveyMemory expired in both while MaterialKnowledge persists
            for (int i = 0; i < 4; i++) WorldFixtures.StepTurn(w20);
            for (int i = 0; i < 8; i++) WorldFixtures.StepTurn(w10);
            Assert.False(c20.People.SurveyMemory.Any(s => s.Tile == s20), "At 120yr (>100yr), 20yr SurveyMemory must expire.");
            Assert.False(c10.People.SurveyMemory.Any(s => s.Tile == s10), "At 120yr (>100yr), 10yr SurveyMemory must expire.");
            Assert.True(w20.MaterialKnowledge.Any(k => k.Tile == s20), "At 120yr, 20yr MaterialKnowledge persists.");
            Assert.True(w10.MaterialKnowledge.Any(k => k.Tile == s10), "At 120yr, 10yr MaterialKnowledge persists.");
        }

        private static void T4_07()
        {
            var w = WorldFixtures.BuildCompactGeneratedWorld("CivicGovernanceOpeningConfig.json", seed: 11, width: 48, height: 24, players: 6);
            var seenScoutIds = new HashSet<int>();
            int totalScoutProspects = 0;
            int totalScoutReturns = 0;
            bool checkedHiddenMap = false;

            for (int t = 0; t < 14; t++)
            {
                var ai = AiPlanning.Decide(w);
                foreach (var kv in ai.Orders)
                {
                    var obs = WorldFixtures.Observe(w, kv.Key);
                    foreach (var o in kv.Value)
                    {
                        Assert.Null(OrderRules.Validate(obs, o), $"Turn {w.Turn} player {kv.Key} AI order {o} must be legal.");
                        if (o.Kind == OrderKind.Prospect) totalScoutProspects++;
                        if (o.Kind == OrderKind.Reintegrate && seenScoutIds.Contains(o.Entity)) totalScoutReturns++;
                    }
                }
                WorldFixtures.StepTurn(w, ai.Orders.ToDictionary(k => k.Key, k => k.Value.Select(o => o.Copy()).ToList()));

                // Enforce <= 1 active scout per camp and zero EconomicTransitionRecall on active scouts
                foreach (var camp in w.Camps)
                {
                    var scouts = w.Hunters.Where(h => h.SourceCamp == camp.Id && h.ScoutObjective != ScoutObjective.None).ToList();
                    Assert.AtMost(scouts.Count, 1, $"Camp {camp.Id} on turn {w.Turn} must have <= 1 active scout.");
                    foreach (var sc in scouts)
                    {
                        seenScoutIds.Add(sc.Id);
                        Assert.False(sc.EconomicTransitionRecall, $"Active scout {sc.Id} must never have EconomicTransitionRecall.");
                    }
                }

                // Paired-hidden-map zero-omniscience spot check at turn 5 (observations + AI orders)
                if (t == 4 && w.Camps.Count > 0)
                {
                    int p = w.Camps[0].Player;
                    var vis = Knowledge.Visible(w, p);
                    var mem = ContactKnowledge.MemoryOf(w, w.Camps[0].People);
                    int hidden = -1;
                    for (int i = 0; i < w.Tiles.Length; i++)
                    {
                        if (w.Tiles[i].Land && !vis.Contains(i) && !mem.Explored.Contains(i)) { hidden = i; break; }
                    }
                    Assert.AtLeast(hidden, 0, "Paired-hidden-map spot check at turn 5 must find at least one unseen land tile.");
                    var clone = SaveRoundTrip.Clone(w);
                    WorldFixtures.SetSurfaceAccessible(clone, hidden, MaterialId.Stone, 9500.0);
                    string j1 = ObservationContract.Serialize(WorldFixtures.Observe(w, p, true), w.Camps[0].Mandate);
                    string j2 = ObservationContract.Serialize(WorldFixtures.Observe(clone, p, true), clone.Camps[0].Mandate);
                    Assert.Equal(j2, j1, "Paired-hidden-map observation spot check at turn 5 must remain bit-identical.");

                    var ai1 = AiPlanning.Decide(w);
                    var ai2 = AiPlanning.Decide(clone);
                    string o1 = ai1.Orders.TryGetValue(p, out var l1) ? string.Join(";", l1.Select(o => o.ToString())) : "";
                    string o2 = ai2.Orders.TryGetValue(p, out var l2) ? string.Join(";", l2.Select(o => o.ToString())) : "";
                    Assert.Equal(o2, o1, "Paired-hidden-map AI orders for player 0 at turn 5 must remain bit-identical.");
                    checkedHiddenMap = true;
                }
            }

            Assert.True(checkedHiddenMap, "Paired-hidden-map spot check must have executed.");
            Assert.Greater(seenScoutIds.Count, 0, "Native AI 14-turn stress run must dispatch at least one active scout Hunter.");
            Assert.True(totalScoutProspects > 0 || totalScoutReturns > 0,
                "Dispatched Native AI scouts must actively prospect or return/reintegrate during the 14-turn lifecycle.");
        }

        private static void T4_08()
        {
            var w1 = WorldFixtures.BuildCompactGeneratedWorld("OpeningConfig.json", seed: 47, width: 36, height: 20, players: 3);
            Assert.Null(w1.Config.Expeditions, "OpeningConfig.json must keep Expeditions == null.");
            var w2 = SaveRoundTrip.Clone(w1);

            for (int t = 0; t < 4; t++)
            {
                var obs = WorldFixtures.Observe(w1, 0);
                Assert.False(obs.ExpeditionsEnabled, "ExpeditionsEnabled must remain false.");
                Assert.False(LegalActions.Build(obs).Any(m => m.Actions.Any(a => a.Kind == OrderKind.Prospect)),
                    "Disabled world must emit zero Prospect actions.");

                var r1 = WorldFixtures.StepAiTurn(w1);
                WorldFixtures.StepAiTurn(w2);
                Assert.True(r1.ExpeditionReports == null || r1.ExpeditionReports.Count == 0,
                    "Disabled world must emit zero ExpeditionReports.");
                if (t == 1) w2 = SaveRoundTrip.Clone(w2);
            }
            Assert.Equal(SaveCodec.Fingerprint(w2), SaveCodec.Fingerprint(w1),
                "Disabled-config replay with mid-run save/load must match uninterrupted execution bit-for-bit.");
        }

        private static void T4_09()
        {
            // Village starts with 0 Pots and discovered distant Stone at d=5 (BaseExpeditionRange=4 -> initially out of range)
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneAt5, out _, distantHexOffset: 5, startingStone: 0.0, startingClay: 200.0, startingPots: 0.0, startingTools: 50.0, grantPottery: true);
            WorldFixtures.SetSurfaceAccessible(w, camp.Tile, MaterialId.Clay, 5000.0);
            var h = WorldFixtures.AddHunter(w, camp, w.Map.At(9, 8), 20);
            WorldFixtures.ValidateWorld(w);

            double capBeforePots = Supply.Capacity(w, h);
            Assert.False(ExpeditionEconomy.LegalSites(w, camp).Any(s => s.Tile == stoneAt5),
                "Before crafting Pots, d=5 Stone must be outside EffectiveRange=4.");

            // Step 1-3 turns so village crafts Pots from local Clay with Pottery tech
            for (int t = 0; t < 3 && camp.Inventory.Pots < camp.Population * w.Config.Expeditions.PotsPerResident * 0.6; t++)
                WorldFixtures.StepTurn(w);

            Assert.Greater(camp.Inventory.Pots, 0.0, "Village must craft Pots from local Clay.");
            double capAfterPots = Supply.Capacity(w, h);
            Assert.Greater(capAfterPots, capBeforePots, "Crafted Pots must increase detached Hunter Supply.Capacity.");
            Assert.True(ExpeditionEconomy.LegalSites(w, camp).Any(s => s.Tile == stoneAt5),
                "Crafted Pots must expand EffectiveRange to unlock d=5 Stone site.");

            // Now execute paid Perform Expedition at d=5
            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneAt5, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }) }
            });
            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id && r.Tile == stoneAt5);
            Assert.NotNull(rep, "Expedition at d=5 must execute once Pottery expands EffectiveRange.");
            Assert.Greater(rep.Delivered, 0.0, "Expedition at d=5 must deliver Stone > 0.");
        }

        private static void T4_10()
        {
            var cfg = WorldFixtures.BaseConfig(width: 28, height: 18, players: 2, expeditionsEnabled: true, fission: false);
            // Keep per-turn haul modest and stock sufficient so both camps run competing Stone expeditions before AND after turn-3 save/load,
            // and keep SurveyMemoryYears > 140yr so Turn 1-2 scout surveys stay comfortably live through Turn 7.
            cfg.Expeditions.BaseHaulPerWorkerYear = 1.5;
            cfg.Expeditions.SurveyMemoryYears = 200.0;
            var wScalar = WorldFixtures.CreateEmptyWorld(cfg, 4010);
            WorldFixtures.CreateResourceState(wScalar);
            int sharedStone = wScalar.Map.At(10, 8);
            int c0Tile = wScalar.Map.At(7, 8);
            int c1Tile = wScalar.Map.At(13, 8);
            WorldFixtures.SetSurfaceAccessible(wScalar, sharedStone, MaterialId.Stone, 3500.0);
            WorldFixtures.SetSurfaceAccessible(wScalar, c0Tile, MaterialId.Wood, 6000.0);
            WorldFixtures.SetSurfaceAccessible(wScalar, c1Tile, MaterialId.Wood, 6000.0);

            var c0 = WorldFixtures.AddVillage(wScalar, 0, c0Tile, population: 360, stone: 0, tools: 0, exploreRadius: 5);
            var c1 = WorldFixtures.AddVillage(wScalar, 1, c1Tile, population: 360, stone: 0, tools: 0, exploreRadius: 5);
            WorldFixtures.CultivateFootprint(wScalar, c0);
            WorldFixtures.CultivateFootprint(wScalar, c1);
            WorldFixtures.AddKnowledge(wScalar, c0.People, sharedStone, MaterialId.Stone, 4);
            WorldFixtures.AddKnowledge(wScalar, c1.People, sharedStone, MaterialId.Stone, 4);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sharedStone, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 5, AllowScouting = true };
            c1.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sharedStone, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 5, AllowScouting = true };
            WorldFixtures.AddHunter(wScalar, c0, wScalar.Map.At(6, 6), 20, objective: ScoutObjective.MaterialSearch);
            WorldFixtures.AddHunter(wScalar, c1, wScalar.Map.At(14, 10), 20, objective: ScoutObjective.MaterialSearch);
            WorldFixtures.ValidateWorld(wScalar);

            var wPar = SaveRoundTrip.Clone(wScalar);
            var exec1 = new PhaseExecution(1);
            var exec4 = new PhaseExecution(4, partitionSize: 1, reversePartitions: true, parallelThreshold: 1);

            double preC0 = 0.0, preC1 = 0.0, postC0 = 0.0, postC1 = 0.0;
            for (int t = 0; t < 3; t++)
            {
                var recS = WorldFixtures.StepAiTurn(wScalar, exec1);
                WorldFixtures.StepAiTurn(wPar, exec1);
                preC0 += recS.ExpeditionReports?.Where(r => r.Camp == c0.Id).Sum(r => r.Delivered) ?? 0.0;
                preC1 += recS.ExpeditionReports?.Where(r => r.Camp == c1.Id).Sum(r => r.Delivered) ?? 0.0;
            }
            // Save & reload at turn 3, then step 4 more turns with 4-worker reversed execution
            wPar = SaveRoundTrip.Clone(wPar);
            for (int t = 0; t < 4; t++)
            {
                var recS = WorldFixtures.StepAiTurn(wScalar, exec1);
                WorldFixtures.StepAiTurn(wPar, exec4);
                postC0 += recS.ExpeditionReports?.Where(r => r.Camp == c0.Id).Sum(r => r.Delivered) ?? 0.0;
                postC1 += recS.ExpeditionReports?.Where(r => r.Camp == c1.Id).Sum(r => r.Delivered) ?? 0.0;
            }

            Assert.Greater(preC0, 0.0, "Camp 0 must execute delivered competing expedition during turns 1..3 (pre-save).");
            Assert.Greater(preC1, 0.0, "Camp 1 must execute delivered competing expedition during turns 1..3 (pre-save).");
            Assert.Greater(postC0, 0.0, "Camp 0 must execute delivered competing expedition during turns 4..7 (post-reload).");
            Assert.Greater(postC1, 0.0, "Camp 1 must execute delivered competing expedition during turns 4..7 (post-reload).");
            Assert.True(c0.People.SurveyMemory != null && c0.People.SurveyMemory.Count > 0, "Camp 0 must populate SurveyMemory.");
            Assert.True(c1.People.SurveyMemory != null && c1.People.SurveyMemory.Count > 0, "Camp 1 must populate SurveyMemory.");
            Assert.Equal(SaveCodec.Fingerprint(wPar), SaveCodec.Fingerprint(wScalar),
                "Mid-campaign Save/Load at turn 3 + 4 turns of 4-worker reversed replay must match uninterrupted scalar execution bit-for-bit.");
        }
    }
}
