using System;
using System.Collections.Generic;
using System.Linq;
using Anthropocene.Simulation;

namespace Anthropocene.ExpeditionE2E
{
    internal static class Tier3PairwiseTests
    {
        public static List<E2ETestCase> All()
        {
            return new List<E2ETestCase>
            {
                new E2ETestCase("T3-01", 3, "F08+F10", "Prospect + Fission Inheritance: daughter executes paid Perform Expedition on inherited Stone", T3_01),
                new E2ETestCase("T3-02", 3, "F09+F10", "Pottery + Ruggedness + Perform Expedition: expands range, lowers loss and provisions", T3_02),
                new E2ETestCase("T3-03", 3, "F04+F10", "Watercraft Shallows + Known-Tile Pathing: island Stone gated on Watercraft & explored Shallows", T3_03),
                new E2ETestCase("T3-04", 3, "F11", "Local Gather + 2 Competing Distant Expeditions + Immediate Pot Crafting", T3_04),
                new E2ETestCase("T3-05", 3, "F10+F11", "GoodsStorage + Perform Expedition + Immediate Crafting respects storage caps cleanly", T3_05),
                new E2ETestCase("T3-06", 3, "F08+F09", "SmoothCalendar + SurveyMemory Expiry + Pottery Endurance consistency across 20yr vs 2x10yr", T3_06),
                new E2ETestCase("T3-07", 3, "F06", "EconomicTransition Tech Unlock + Active Scout Hunter: scout not recalled, prospects and returns", T3_07),
                new E2ETestCase("T3-08", 3, "F05", "CivicGovernance + Sanitation + ContactRouteSearch + WaterSearch emission", T3_08),
                new E2ETestCase("T3-09", 3, "F05+F08", "AnnualLandFood + TileSurveySnapshot.SiteSupportBand + PastureSearch emission", T3_09),
                new E2ETestCase("T3-10", 3, "F11+F15", "Scalar vs 4-Worker Reversed Determinism with active prospecting, pruning, and contention", T3_10),
                new E2ETestCase("T3-11", 3, "F02+F15", "Save/Load Mid-Expedition & Mid-Scout Continuation matches uninterrupted execution", T3_11),
                new E2ETestCase("T3-12", 3, "F04+F15", "Draft -> Prepare(draft) -> Resolve Parity with active scouting and automatic expeditions", T3_12),
                new E2ETestCase("T3-13", 3, "F06+F08", "Prospect + Wild Herd / Fishery records herd in SurveyMemory while suppressing hunt/fish", T3_13),
                new E2ETestCase("T3-14", 3, "F08+F14", "SubsistenceClaims + SurveyMemory.HasObservedClaim + HoverDetails rendering", T3_14),
                new E2ETestCase("T3-15", 3, "F06+F15", "Trade + Hunter Scouting Contact Expansion discovers distant village cleanly", T3_15),
                new E2ETestCase("T3-16", 3, "F10", "ExpeditionHazardRatePerYear > 0 + PhysicalDemography adds mortality with exact conservation", T3_16),
                new E2ETestCase("T3-17", 3, "F07+F14", "CopperWorking + Fission + HoverDetails: daughter inherits Copper, hover shows band, expedition rejects", T3_17),
                new E2ETestCase("T3-18", 3, "F01+F15", "Disabled Expeditions + Full Neolithic Stack (Civic+AnnualLandFood+SmoothCalendar+Trade) parity", T3_18)
            };
        }

        private static void T3_01()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: true);
            cfg.DemographicModel = DemographicModel.LegacyQoLNetGrowth;
            cfg.FissionGainThreshold = 0.0;
            cfg.FissionGainDiscourage = 0.0;
            cfg.FissionGainEncourage = 0.0;
            cfg.FissionHousingRelief = 1.0;
            cfg.FissionDaughterMargin = 1.0;
            var w = WorldFixtures.CreateEmptyWorld(cfg, 3001);
            w.Turn = 3;
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            int stoneTile = w.Map.At(11, 8); // d=3 from home
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 4000);
            WorldFixtures.SetSurfaceAccessible(w, stoneTile, MaterialId.Stone, 6000);

            var parent = WorldFixtures.AddVillage(w, 0, home, population: 400, stone: 300, clay: 300, wood: 300, pots: 80, tools: 100, housingCoverage: 0.25, foodYears: 18.0, exploreRadius: 5);
            WorldFixtures.CultivateFootprint(w, parent, capital: 0.7);
            parent.FissionPolicy = FissionPolicy.Encourage;
            parent.FissionEligibleTurn = 1;
            parent.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            var scout = WorldFixtures.AddHunter(w, parent, stoneTile, 20, objective: ScoutObjective.MaterialSearch);
            WorldFixtures.ValidateWorld(w);

            // Turn 1: parent scout prospects stoneTile -> discovers Stone
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, scout.Id) } });
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == parent.SocietyId && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone),
                "Parent scout must discover distant Stone.");

            // Step until fission fires
            FissionReport fission = null;
            for (int t = 0; t < 5 && fission == null; t++)
            {
                var rec = WorldFixtures.StepTurn(w);
                fission = rec.Fissions?.FirstOrDefault(f => f.ParentCamp == parent.Id);
            }
            Assert.NotNull(fission, "Parent village must undergo Fission.");

            var daughter = w.Camps.First(c => c.Id == fission.DaughterCamp);
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == daughter.SocietyId && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone),
                "Daughter society must inherit parent Stone MaterialKnowledge on Fission.");
            int dist = w.Map.Distance(daughter.Tile, stoneTile);
            Assert.True(dist >= 2 && dist <= 6,
                $"Daughter tile {daughter.Tile} must land within expedition range [2, 6] of inherited stoneTile {stoneTile} (got dist={dist}).");

            WorldFixtures.ExploreRadius(w, daughter, 6);
            daughter.Inventory.Stone = 0.0;
            daughter.Inventory.Tools = 0.0;
            daughter.Inventory.Pots = Math.Max(daughter.Inventory.Pots, daughter.Population * 0.2);
            daughter.PlantFood = daughter.Population * PhysicalDemography.FoodPerPersonYear(w.Config) * 15.0;
            WorldFixtures.ValidateWorld(w);

            var recExp = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
            {
                [daughter.Player] = new List<Order>
                {
                    WorldFixtures.EconomyOrder(daughter, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false })
                }
            });
            var rep = recExp.ExpeditionReports?.FirstOrDefault(r => r.Camp == daughter.Id && r.Material == MaterialId.Stone);
            Assert.NotNull(rep, "Daughter society must execute paid Perform Expedition on inherited Stone source.");
            Assert.Greater(rep.Delivered, 0.0, "Daughter expedition must deliver Stone > 0.");
        }

        private static void T3_02()
        {
            WorldState MakeRuggedWorld(double pots, int offset, out Camp camp, out int stoneTile)
            {
                var w = WorldFixtures.BuildScarcityWorld(out camp, out stoneTile, out _, distantHexOffset: offset, startingStone: 0, startingTools: 0, startingPots: pots, grantPottery: true);
                for (int y = 6; y <= 10; y++)
                {
                    int t1 = w.Map.At(9, y);
                    int t2 = w.Map.At(10, y);
                    w.Tiles[t1] = WorldFixtures.MakeHighlandTile(t1, w.Config, elevation: 0.85f, elevationLevel: 7);
                    w.Tiles[t2] = WorldFixtures.MakeFertileTile(t2, w.Config, elevation: 0.10f, elevationLevel: 1);
                }
                WorldFixtures.ValidateWorld(w);
                return w;
            }

            // Range expansion: d=5 is illegal without Pots, legal with Pots
            var wRangeNo = MakeRuggedWorld(0.0, 5, out var cRNo, out int sRNo);
            var wRangeYes = MakeRuggedWorld(80.0, 5, out var cRYes, out int sRYes);
            Assert.False(ExpeditionEconomy.LegalSites(wRangeNo, cRNo).Any(s => s.Tile == sRNo), "d=5 must be out of range without Pots.");
            Assert.True(ExpeditionEconomy.LegalSites(wRangeYes, cRYes).Any(s => s.Tile == sRYes), "d=5 must become legal with Pottery coverage.");

            // At d=3 rugged terrain: Pottery lowers loss rate and provision food per crew
            var wNo = MakeRuggedWorld(0.0, 3, out var cNo, out int sNo);
            var wYes = MakeRuggedWorld(80.0, 3, out var cYes, out int sYes);
            var rNo = WorldFixtures.StepTurn(wNo, new Dictionary<int, List<Order>> { [0] = new List<Order> { WorldFixtures.EconomyOrder(cNo, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sNo, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 15, AllowScouting = false }) } }).ExpeditionReports?.FirstOrDefault(r => r.Camp == cNo.Id);
            var rYes = WorldFixtures.StepTurn(wYes, new Dictionary<int, List<Order>> { [0] = new List<Order> { WorldFixtures.EconomyOrder(cYes, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sYes, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 15, AllowScouting = false }) } }).ExpeditionReports?.FirstOrDefault(r => r.Camp == cYes.Id);

            Assert.NotNull(rNo, "Non-Pottery rugged report must exist.");
            Assert.NotNull(rYes, "Pottery rugged report must exist.");
            Assert.Greater(rNo.TransitLoss / Math.Max(1e-9, rNo.RealizedGross), rYes.TransitLoss / Math.Max(1e-9, rYes.RealizedGross),
                "Pottery coverage must reduce transit loss fraction on rugged route.");
            Assert.Greater(rNo.ProvisionFood / Math.Max(1, rNo.Crew), rYes.ProvisionFood / Math.Max(1, rYes.Crew),
                "Pottery coverage must reduce provision food per crew on rugged route.");
        }

        private static void T3_03()
        {
            WorldState BuildIsland(bool watercraft, bool exploreShallows, out Camp camp, out int islandStone)
            {
                var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: false);
                var w = WorldFixtures.CreateEmptyWorld(cfg, 3003);
                // Home at (5,8), Shallows at cols 7 & 8 (col 8 is d=3 > VisionRadius=2), islandStone at (9,8) (d=4 <= BaseRange=4)
                int home = w.Map.At(5, 8);
                islandStone = w.Map.At(9, 8);
                for (int y = 0; y < cfg.Height; y++)
                {
                    int col7 = w.Map.At(7, y);
                    int col8 = w.Map.At(8, y);
                    if (col7 >= 0) w.Tiles[col7] = WorldFixtures.MakeShallowsTile(col7, cfg);
                    if (col8 >= 0) w.Tiles[col8] = WorldFixtures.MakeShallowsTile(col8, cfg);
                    int col0 = w.Map.At(0, y);
                    int col13 = w.Map.At(13, y);
                    if (col0 >= 0) w.Tiles[col0] = WorldFixtures.MakeOceanTile(col0, cfg);
                    if (col13 >= 0) w.Tiles[col13] = WorldFixtures.MakeOceanTile(col13, cfg);
                }

                WorldFixtures.CreateResourceState(w);
                WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 4000.0);
                WorldFixtures.SetSurfaceAccessible(w, islandStone, MaterialId.Stone, 5000.0);

                camp = WorldFixtures.AddVillage(w, 0, home, population: 350, grantWatercraft: watercraft, stone: 0, tools: 0, pots: 80.0, grantPottery: true, exploreLocal: false);
                camp.People.Memory = new ContactMemory(cfg.Width);
                foreach (int t in w.Map.Radius(home, 2)) camp.People.Memory.Explored.Add(t, w.Turn);
                camp.People.Memory.Explored.Add(islandStone, w.Turn);
                if (exploreShallows)
                {
                    camp.People.Memory.Explored.Add(w.Map.At(7, 8), w.Turn);
                    camp.People.Memory.Explored.Add(w.Map.At(8, 8), w.Turn);
                }
                WorldFixtures.AddKnowledge(w, camp.People, islandStone, MaterialId.Stone, observedBand: 4);
                WorldFixtures.ValidateWorld(w);
                return w;
            }

            var wNoBoat = BuildIsland(watercraft: false, exploreShallows: true, out var cNoBoat, out int sNoBoat);
            Assert.False(ExpeditionEconomy.LegalSites(wNoBoat, cNoBoat).Any(s => s.Tile == sNoBoat),
                "Island Stone across Shallows must be illegal without Technology.Watercraft.");

            var wUnexplored = BuildIsland(watercraft: true, exploreShallows: false, out var cUnexp, out int sUnexp);
            Assert.False(ExpeditionEconomy.LegalSites(wUnexplored, cUnexp).Any(s => s.Tile == sUnexp),
                "Island Stone across UNEXPLORED Shallows must be illegal even with Watercraft.");

            var wBoat = BuildIsland(watercraft: true, exploreShallows: true, out var cBoat, out int sBoat);
            Assert.True(ExpeditionEconomy.LegalSites(wBoat, cBoat).Any(s => s.Tile == sBoat),
                "Island Stone across explored Shallows MUST be legal with Watercraft.");
            var rec = WorldFixtures.StepTurn(wBoat, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(cBoat, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sBoat, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20, AllowScouting = false }) }
            });
            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == cBoat.Id && r.Tile == sBoat);
            Assert.NotNull(rep, "Watercraft Shallows expedition must execute.");
            Assert.Greater(rep.Delivered, 0.0, "Watercraft Shallows expedition must deliver Stone > 0.");
        }

        private static void T3_04()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 3, expeditionsEnabled: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 3004);
            WorldFixtures.CreateResourceState(w);
            int sharedClay = w.Map.At(10, 8);
            int tLocal = w.Map.At(9, 8);
            int tDist1 = w.Map.At(13, 8);
            int tDist2 = w.Map.At(10, 11);
            // 280.0 Clay so cLocal takes ~193 in Step 4a, leaving ~87 for cD1 and cD2 to split proportionally and craft Pots
            WorldFixtures.SetSurfaceAccessible(w, sharedClay, MaterialId.Clay, 280.0);
            WorldFixtures.SetSurfaceAccessible(w, tLocal, MaterialId.Wood, 4000.0);
            WorldFixtures.SetSurfaceAccessible(w, tDist1, MaterialId.Wood, 4000.0);
            WorldFixtures.SetSurfaceAccessible(w, tDist2, MaterialId.Wood, 4000.0);

            var cLocal = WorldFixtures.AddVillage(w, 0, tLocal, population: 300, clay: 0, pots: 0, stone: 200, tools: 80, exploreRadius: 5);
            var cD1 = WorldFixtures.AddVillage(w, 1, tDist1, population: 350, clay: 0, pots: 0, stone: 200, tools: 80, exploreRadius: 5);
            var cD2 = WorldFixtures.AddVillage(w, 2, tDist2, population: 350, clay: 0, pots: 0, stone: 200, tools: 80, exploreRadius: 5);
            WorldFixtures.CultivateFootprint(w, cLocal);
            WorldFixtures.CultivateFootprint(w, cD1);
            WorldFixtures.CultivateFootprint(w, cD2);
            WorldFixtures.AddKnowledge(w, cD1.People, sharedClay, MaterialId.Clay, 3);
            WorldFixtures.AddKnowledge(w, cD2.People, sharedClay, MaterialId.Clay, 3);
            WorldFixtures.ValidateWorld(w);

            double opening = w.Resources.SurfaceAccessible(sharedClay, MaterialId.Clay);
            var orders = new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(cLocal, new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false }) },
                [1] = new List<Order> { WorldFixtures.EconomyOrder(cD1, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sharedClay, TargetMaterial = MaterialId.Clay, MaxCrewPercent = 25, AllowScouting = false }) },
                [2] = new List<Order> { WorldFixtures.EconomyOrder(cD2, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sharedClay, TargetMaterial = MaterialId.Clay, MaxCrewPercent = 25, AllowScouting = false }) }
            };
            var rec = WorldFixtures.StepTurn(w, orders);

            double localGathered = rec.MaterialTransfers?.Where(m => m.Camp == cLocal.Id && m.Tile == sharedClay && m.Material == MaterialId.Clay).Sum(m => m.Amount) ?? 0.0;
            Assert.Greater(localGathered, 0.0, "Local camp must gather Clay first in Step 4a.");
            Assert.Less(localGathered, opening, "Local gather must leave positive Clay remainder for distant camps.");

            var r1 = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == cD1.Id && r.Material == MaterialId.Clay);
            var r2 = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == cD2.Id && r.Material == MaterialId.Clay);
            Assert.NotNull(r1, "Distant camp 1 Clay report must exist.");
            Assert.NotNull(r2, "Distant camp 2 Clay report must exist.");
            Assert.Greater(r1.Delivered, 0.0, "Distant camp 1 must receive Clay.");
            Assert.Greater(r2.Delivered, 0.0, "Distant camp 2 must receive Clay.");
            Assert.NearAbs(
                r1.RealizedGross / Math.Max(1e-9, r1.RequestedGross),
                r2.RealizedGross / Math.Max(1e-9, r2.RequestedGross),
                1e-6,
                "Competing distant camps must receive identical proportional share of remaining Clay.");
            var claySrc = w.MaterialSources.FirstOrDefault(s => s.Id == WorldFixtures.SurfaceSourceId(sharedClay, MaterialId.Clay));
            double remaining = claySrc != null ? claySrc.Remaining : opening;
            Assert.NearAbs(remaining + localGathered + r1.RealizedGross + r2.RealizedGross, opening, 1e-3,
                "Clay finite stock must be strictly conserved across Step 4a local gather and Step 4b distant expeditions.");
            bool crafted1 = rec.Production != null && rec.Production.Any(p => p.Camp == cD1.Id && p.Good == CraftGood.Pots && p.Output > 0);
            bool crafted2 = rec.Production != null && rec.Production.Any(p => p.Camp == cD2.Id && p.Good == CraftGood.Pots && p.Output > 0);
            Assert.True(crafted1 && crafted2, "Both distant villages must craft Pots on the same turn from expedition-delivered Clay.");
        }

        private static void T3_05()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out _, out int clayTile, distantHexOffset: 3, startingClay: 0.0, startingPots: 5.0, startingStone: 100.0, goodsStorage: true);
            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = clayTile, TargetMaterial = MaterialId.Clay, MaxCrewPercent = 20, AllowScouting = false }) }
            });
            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id && r.Material == MaterialId.Clay);
            Assert.NotNull(rep, "GoodsStorage Clay expedition report must exist.");
            Assert.Greater(rep.Delivered, 0.0, "GoodsStorage Clay expedition must deliver Clay.");
            bool craftedPots = rec.Production != null && rec.Production.Any(p => p.Camp == camp.Id && p.Good == CraftGood.Pots && p.Output > 0);
            Assert.True(craftedPots, "Village with GoodsStorageEnabled must craft Pots from delivered Clay without blocking/destroying goods.");
            TurnResolver.Invariants(w);
        }

        private static void T3_06()
        {
            WorldState Build(double stepYears, double startingPots, out Camp camp, out Hunter hunter, out int surveyTile)
            {
                var w = WorldFixtures.BuildScarcityWorld(out camp, out surveyTile, out _, distantHexOffset: 4, startingPots: startingPots, grantPottery: true);
                w.Config.Expeditions.SurveyMemoryYears = 60.0;
                camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
                camp.People.SurveyMemory = new List<TileSurveySnapshot>
                {
                    new TileSurveySnapshot { Tile = surveyTile, SurveyedDays = 1.0 * w.Config.DaysPerYear, FreshwaterBand = 3, PastureForageBand = 3, SiteSupportBand = 3 }
                };
                hunter = WorldFixtures.AddHunter(w, camp, w.Map.At(10, 8), 20);
                WorldFixtures.ConfigureSmoothCalendar(w, startDays: 0.0, fixedTurnYears: stepYears);
                WorldFixtures.ValidateWorld(w);
                return w;
            }

            // Part A: Fixed 20yr vs 2x10yr subdivision parity with matched 0-Pot controls
            var w20 = Build(20.0, 40.0, out var c20, out var h20, out int t20);
            var w20No = Build(20.0, 0.0, out _, out var h20No, out _);
            var w10 = Build(10.0, 40.0, out var c10, out var h10, out int t10);
            var w10No = Build(10.0, 0.0, out _, out var h10No, out _);

            double cap20 = Supply.Capacity(w20, h20), cap20No = Supply.Capacity(w20No, h20No);
            double cap10 = Supply.Capacity(w10, h10), cap10No = Supply.Capacity(w10No, h10No);
            Assert.Greater(cap20, cap20No, "20yr Pottery Supply.Capacity must strictly exceed 0-Pot control.");
            Assert.Greater(cap10, cap10No, "10yr Pottery Supply.Capacity must strictly exceed 0-Pot control.");
            Assert.NearRelative(cap20 / cap20No, cap10 / cap10No, 1e-6, "Pottery carry scaling ratio must match across 20yr and 10yr steps.");

            // Step 40 physical years -> age 39 <= 60 (retained in both)
            for (int i = 0; i < 2; i++) WorldFixtures.StepTurn(w20);
            for (int i = 0; i < 4; i++) WorldFixtures.StepTurn(w10);
            Assert.True(c20.People.SurveyMemory.Any(s => s.Tile == t20), "20yr: survey retained at 39yr.");
            Assert.True(c10.People.SurveyMemory.Any(s => s.Tile == t10), "10yr: survey retained at 39yr.");

            // Step +40 physical years -> age 79 > 60 (expired in both)
            for (int i = 0; i < 2; i++) WorldFixtures.StepTurn(w20);
            for (int i = 0; i < 4; i++) WorldFixtures.StepTurn(w10);
            Assert.False(c20.People.SurveyMemory.Any(s => s.Tile == t20), "20yr: survey expired at 79yr.");
            Assert.False(c10.People.SurveyMemory.Any(s => s.Tile == t10), "10yr: survey expired at 79yr.");
            TurnResolver.Invariants(w20);
            TurnResolver.Invariants(w10);

            // Part B: Real SmoothCalendarSettings (variable exponential turn length) preserves Pottery scaling & physical-year expiry
            var wSm = Build(0.0, 40.0, out var cSm, out var hSm, out int tSm);
            var wSmNo = Build(0.0, 0.0, out _, out var hSmNo, out _);
            Assert.NotNull(wSm.Config.SmoothCalendar, "Part B must exercise real SmoothCalendarSettings.");
            double capSm = Supply.Capacity(wSm, hSm), capSmNo = Supply.Capacity(wSmNo, hSmNo);
            Assert.Greater(capSm, capSmNo, "Real SmoothCalendar Pottery Supply.Capacity must strictly exceed 0-Pot control.");
            Assert.NearRelative(capSm / capSmNo, cap20 / cap20No, 1e-6, "Real SmoothCalendar Pottery scaling ratio must match.");
            wSm.Config.Expeditions.SurveyMemoryYears = 30.0;
            cSm.People.SurveyMemory[0].SurveyedDays = 0.0;
            bool sawExpired = false;
            for (int step = 0; step < 12; step++)
            {
                WorldFixtures.StepTurn(wSm);
                double ageYears = wSm.Days / wSm.Config.DaysPerYear;
                bool present = cSm.People.SurveyMemory != null && cSm.People.SurveyMemory.Any(s => s.Tile == tSm);
                if (ageYears <= 30.0 + 1e-9)
                    Assert.True(present, $"Real SmoothCalendar: survey must remain at physical age {ageYears:F2}yr <= 30yr.");
                else
                {
                    Assert.False(present, $"Real SmoothCalendar: survey must expire at physical age {ageYears:F2}yr > 30yr.");
                    sawExpired = true;
                    break;
                }
            }
            Assert.True(sawExpired, "Real SmoothCalendar loop must advance past 30 physical years and observe expiry.");
        }

        private static void T3_07()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, exploreDistant: true, discoverDistant: false);
            var scout = WorldFixtures.AddHunter(w, camp, stoneTile, 20, objective: ScoutObjective.MaterialSearch, scoutTargetTile: stoneTile);
            WorldFixtures.ValidateWorld(w);

            // Trigger EconomicTransition.Begin while scout is afield
            EconomicTransition.Begin(w, camp.People);
            Assert.False(scout.EconomicTransitionRecall, "Active scout must NOT be tagged with EconomicTransitionRecall.");

            // Scout completes Prospecting cleanly on turn 1
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, scout.Id) } });
            Assert.True(w.MaterialKnowledge.Any(k => k.Society == camp.SocietyId && k.Tile == stoneTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone),
                "Scout must complete prospecting cleanly after EconomicTransition.Begin.");

            // Scout moves home and reintegrates cleanly
            int mid = w.Map.At(9, 8);
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Move, scout.Id, destination: mid) } });
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Move, scout.Id, destination: camp.Tile) } });
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Reintegrate, scout.Id, target: camp.Id) } });
            Assert.False(w.Hunters.Any(h => h.Id == scout.Id), "Scout must reintegrate cleanly.");
        }

        private static void T3_08()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, civicEnabled: true, sanitationEnabled: true, trade: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 3008);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            // Neighbors have zero freshwater; home has a RainPool large enough for drinking water (WaterNeedsMetRatio >= 0.95)
            // while strictly insufficient for combined drinking + active civic sanitation demand.
            foreach (int t in w.Map.Radius(home, 2))
                w.Tiles[t] = WorldFixtures.MakeFertileTile(t, cfg, moisture: 0.45f, waterSource: FreshwaterSource.None, maxFreshwater: 0.0f);
            w.Tiles[home] = WorldFixtures.MakeFertileTile(home, cfg, moisture: 0.55f, waterSource: FreshwaterSource.RainPool, maxFreshwater: 80.0f);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Stone, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Clay, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 4000);

            var camp = WorldFixtures.AddVillage(w, 0, home, population: 600, stone: 300, clay: 300, wood: 300, pots: 80, tools: 80, exploreRadius: 2);
            WorldFixtures.CultivateFootprint(w, camp, capital: 0.7);
            camp.CivicComplexity = 0.85;
            camp.People.CivicPrecedents = new List<string>
            {
                CivicPrecedents.CeremonialIntegration,
                CivicPrecedents.CivicOrganization,
                CivicPrecedents.PlannedQuartersAndDrainage
            };
            camp.SanitationCapital = CivicGovernance.RequiredSanitationCapital(cfg, camp.Population);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            // Scale sanitation water demand so drinking is 100% met while sanitation water is strictly rationed (< 0.95)
            cfg.Civic.SanitationWaterPerPersonYear = 1.5;
            cfg.Validate();
            WorldFixtures.ValidateWorld(w);
            Assert.Greater(FreshwaterAccess.Available(w, home), 0.0, "Home tile must start with a real positive drinking freshwater source.");

            WorldFixtures.StepTurn(w);
            Assert.AtLeast(camp.WaterNeedsMetRatio, 0.95, "Drinking water must be satisfied (>= 0.95) so WaterSearch is driven by Sanitation.");
            Assert.Greater(camp.SanitationWaterRatio, 0.0, "Positive residual freshwater must reach active sanitation after drinking.");
            Assert.Less(camp.SanitationWaterRatio, 0.95, "Active sanitation must experience a genuine sanitation water deficit (< 0.95).");

            var obs = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            var needs = obs.Settlements[0].InformationNeeds;
            var waterNeed = needs.FirstOrDefault(n => n.Kind == InformationNeedKind.WaterSearch && n.Urgency > 0);
            Assert.NotNull(waterNeed, "CivicGovernance with SanitationEnabled under sanitation water deficit must emit WaterSearch.");
            Assert.Contains(waterNeed.Reason, "Sanitation", "WaterSearch Reason must specifically cite Sanitation water deficit.");
            Assert.True(needs.Any(n => n.Kind == InformationNeedKind.ContactRouteSearch && n.Urgency > 0),
                "Isolated CivicGovernance village must emit ContactRouteSearch.");
        }

        private static void T3_09()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, annualLandFood: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 3009);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            int surveyTile = w.Map.At(12, 8);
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
            w.Tiles[surveyTile] = WorldFixtures.MakeFertileTile(surveyTile, cfg, moisture: 0.75f, waterSource: FreshwaterSource.River, maxFreshwater: 60.0f, env: EnvironmentKind.Temperate, veg: VegetationTier.High);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Stone, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Clay, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 4000);

            var camp = WorldFixtures.AddVillage(w, 0, home, population: 250, stone: 300, clay: 300, wood: 300, pots: 50, tools: 80, exploreRadius: 2);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            camp.HerdTargetSet = true;
            camp.HerdTarget = 900;
            WorldFixtures.AddManagedHerd(w, camp, "goat", animals: 900);
            WorldFixtures.ValidateWorld(w);

            // Observe while all known radius-2 tiles are low-forage desert -> emits PastureSearch
            var obsBefore = WorldFixtures.Observe(w, camp.Player, recommendEconomy: true);
            Assert.True(obsBefore.Settlements[0].InformationNeeds.Any(n => n.Kind == InformationNeedKind.PastureSearch && n.Urgency > 0),
                "AnnualLandFood overgrazed village must emit PastureSearch.");

            // Now prospect fertile surveyTile at d=4 -> TileSurveySnapshot.SiteSupportBand > 0
            var h = WorldFixtures.AddHunter(w, camp, surveyTile, 20);
            WorldFixtures.ExploreTiles(w, camp.People, new[] { surveyTile });
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            var snap = camp.People.SurveyMemory?.FirstOrDefault(s => s.Tile == surveyTile);
            Assert.NotNull(snap, "AnnualLandFood prospecting must record TileSurveySnapshot.");
            Assert.True(snap.SiteSupportBand > 0, "TileSurveySnapshot.SiteSupportBand must reflect fertile site support under AnnualLandFood.");
        }

        private static void T3_10()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 2, expeditionsEnabled: true, fission: false);
            cfg.Expeditions.SurveyMemoryYears = 30.0;
            var wS = WorldFixtures.CreateEmptyWorld(cfg, 3010);
            WorldFixtures.CreateResourceState(wS);
            int sharedStone = wS.Map.At(10, 8);
            int c0Tile = wS.Map.At(7, 8);
            int c1Tile = wS.Map.At(13, 8);
            WorldFixtures.SetSurfaceAccessible(wS, sharedStone, MaterialId.Stone, 80.0);
            WorldFixtures.SetSurfaceAccessible(wS, c0Tile, MaterialId.Wood, 4000.0);
            WorldFixtures.SetSurfaceAccessible(wS, c1Tile, MaterialId.Wood, 4000.0);

            var c0 = WorldFixtures.AddVillage(wS, 0, c0Tile, population: 360, stone: 0, tools: 0, exploreRadius: 5);
            var c1 = WorldFixtures.AddVillage(wS, 1, c1Tile, population: 360, stone: 0, tools: 0, exploreRadius: 5);
            WorldFixtures.CultivateFootprint(wS, c0);
            WorldFixtures.CultivateFootprint(wS, c1);
            WorldFixtures.AddKnowledge(wS, c0.People, sharedStone, MaterialId.Stone, 3);
            WorldFixtures.AddKnowledge(wS, c1.People, sharedStone, MaterialId.Stone, 3);
            int oldSurveyTile = wS.Map.At(5, 5);
            c0.People.SurveyMemory = new List<TileSurveySnapshot> { new TileSurveySnapshot { Tile = oldSurveyTile, SurveyedDays = 0.0, FreshwaterBand = 2, PastureForageBand = 2, SiteSupportBand = 2 } };
            var h0 = WorldFixtures.AddHunter(wS, c0, wS.Map.At(6, 6), 20);
            var h1 = WorldFixtures.AddHunter(wS, c1, wS.Map.At(14, 10), 20);
            WorldFixtures.ValidateWorld(wS);

            var wP = SaveRoundTrip.Clone(wS);
            var orders = new Dictionary<int, List<Order>>
            {
                [0] = new List<Order>
                {
                    WorldFixtures.EconomyOrder(c0, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sharedStone, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }),
                    new Order(OrderKind.Prospect, h0.Id)
                },
                [1] = new List<Order>
                {
                    WorldFixtures.EconomyOrder(c1, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = sharedStone, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20, AllowScouting = false }),
                    new Order(OrderKind.Prospect, h1.Id)
                }
            };

            var exec1 = new PhaseExecution(1);
            var exec4 = new PhaseExecution(4, 1, true, 1);
            var r1S = WorldFixtures.StepTurn(wS, orders, exec1);
            WorldFixtures.StepTurn(wP, orders, exec4);
            // Step a 2nd turn so SurveyMemory pruning triggers too
            WorldFixtures.StepTurn(wS, null, exec1);
            WorldFixtures.StepTurn(wP, null, exec4);

            int deliveredCompeting = r1S.ExpeditionReports?.Count(r => r.Tile == sharedStone && r.Delivered > 0) ?? 0;
            Assert.Equal(deliveredCompeting, 2, "Both competing distant camps must execute delivered Perform Expeditions on turn 1.");
            Assert.True(c0.People.SurveyMemory != null && c0.People.SurveyMemory.Count > 0, "Prospecting must populate SurveyMemory.");
            Assert.False(c0.People.SurveyMemory.Any(s => s.Tile == oldSurveyTile), "Expired old SurveyMemory entry must be pruned after turn 2.");
            Assert.Equal(SaveCodec.Fingerprint(wP), SaveCodec.Fingerprint(wS),
                "4-worker reversed replay with active prospecting, pruning, and competing expeditions must match scalar bit-for-bit.");
        }

        private static void T3_11()
        {
            // Calibrate BaseHaulPerWorkerYear=1.0 & MaxCrewPercent=5 so Stone shortfall persists across pre-save and post-reload turns
            var wFull = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0);
            wFull.Config.Expeditions.BaseHaulPerWorkerYear = 1.0;
            wFull.Config.Validate();
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 5, AllowScouting = true };
            int scoutInitTile = wFull.Map.At(10, 8);
            var scout = WorldFixtures.AddHunter(wFull, camp, scoutInitTile, 20, objective: ScoutObjective.MaterialSearch, scoutTargetTile: stoneTile);
            WorldFixtures.ValidateWorld(wFull);

            bool scoutActed = false;
            Action<PlanningResult> trackScout = ai =>
            {
                if (ai.Orders.TryGetValue(camp.Player, out var list) &&
                    list.Any(o => o.Entity == scout.Id && (o.Kind == OrderKind.Move || o.Kind == OrderKind.Prospect || o.Kind == OrderKind.Reintegrate)))
                    scoutActed = true;
            };

            var wSplit = SaveRoundTrip.Clone(wFull);
            var recPreFull = WorldFixtures.StepAiTurn(wFull, onPlan: trackScout);
            var recPreSplit = WorldFixtures.StepAiTurn(wSplit);
            bool deliveredBeforeSave = recPreFull.ExpeditionReports != null && recPreFull.ExpeditionReports.Any(r => r.Camp == camp.Id && r.Delivered > 0);
            Assert.True(deliveredBeforeSave, "At least one delivered ExpeditionReport must execute BEFORE mid-run save.");
            Assert.True(recPreSplit.ExpeditionReports != null && recPreSplit.ExpeditionReports.Any(r => r.Camp == camp.Id && r.Delivered > 0),
                "Split run must also execute a delivered ExpeditionReport before save.");

            wSplit = SaveRoundTrip.Clone(wSplit);
            bool deliveredAfterReload = false;
            for (int t = 0; t < 3; t++)
            {
                var rFull = WorldFixtures.StepAiTurn(wFull, onPlan: trackScout);
                var rSplit = WorldFixtures.StepAiTurn(wSplit);
                if (rSplit.ExpeditionReports != null && rSplit.ExpeditionReports.Any(r => r.Camp == camp.Id && r.Delivered > 0))
                    deliveredAfterReload = true;
                if (!wFull.Hunters.Any(h => h.Id == scout.Id) || wFull.Hunters.Any(h => h.Id == scout.Id && h.Tile != scoutInitTile))
                    scoutActed = true;
                Assert.NotNull(rFull, "Uninterrupted run turn record must exist.");
            }
            Assert.True(deliveredAfterReload, "At least one delivered ExpeditionReport must execute AFTER save/load continuation.");
            Assert.True(scoutActed, "Active scout Hunter must act (move/prospect/reintegrate) rather than remaining permanently inert.");
            Assert.Equal(SaveCodec.Fingerprint(wSplit), SaveCodec.Fingerprint(wFull),
                "Save/load mid-expedition & mid-scout continuation must match uninterrupted run bit-for-bit.");
        }

        private static void T3_12()
        {
            var wDirect = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, startingStone: 0, startingTools: 0);
            camp.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = true };
            int c1Tile = wDirect.Map.At(18, 8);
            WorldFixtures.SetSurfaceAccessible(wDirect, c1Tile, MaterialId.Wood, 4000.0);
            var c1 = WorldFixtures.AddVillage(wDirect, 1, c1Tile, population: 300, stone: 0, clay: 0, tools: 0, exploreRadius: 3);
            WorldFixtures.CultivateFootprint(wDirect, c1);
            c1.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = true };
            WorldFixtures.ValidateWorld(wDirect);

            var wDraft = SaveRoundTrip.Clone(wDirect);
            var playerOrder = new List<Order>
            {
                WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20, AllowScouting = false })
            };

            var ai = AiPlanning.Decide(wDirect, null, excludedPlayer: 0);
            var submitted = ai.Orders.ToDictionary(k => k.Key, k => k.Value.Select(o => o.Copy()).ToList());
            submitted[0] = playerOrder.Select(o => o.Copy()).ToList();
            var prep = TurnPlanner.Prepare(wDirect, submitted, ai.Traces, null);
            var recDirect = new TurnResolver().Resolve(wDirect, prep);
            TurnResolver.Invariants(wDirect);

            WorldFixtures.StepDraftTurn(wDraft, excludedPlayer: 0, playerOrders: playerOrder);

            Assert.True(recDirect.ExpeditionReports != null && recDirect.ExpeditionReports.Any(r => r.Camp == camp.Id && r.Tile == stoneTile && r.Delivered > 0),
                "Player 0 Target Perform Expedition must execute and deliver Stone > 0.");
            bool c1Acted = wDirect.Hunters.Any(h => h.SourceCamp == c1.Id && h.ScoutObjective != ScoutObjective.None)
                || (recDirect.ExpeditionReports != null && recDirect.ExpeditionReports.Any(r => r.Camp == c1.Id && r.Delivered > 0));
            Assert.True(c1Acted, "AI Player 1 village must either dispatch a scout Hunter or run an automatic expedition during Draft/Prepare.");
            Assert.Equal(SaveCodec.Fingerprint(wDraft), SaveCodec.Fingerprint(wDirect),
                "Draft -> Prepare(draft) -> Resolve must match direct Prepare -> Resolve with active scouting & expeditions.");
        }

        private static void T3_13()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fishing: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 3013);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            int targetTile = w.Map.At(11, 8);
            int fishTile = w.Map.At(12, 8);
            w.Tiles[fishTile] = WorldFixtures.MakeShallowsTile(fishTile, cfg);
            w.Tiles[fishTile].Fishery = true;

            var camp = WorldFixtures.AddVillage(w, 0, home, grantWatercraft: true, exploreRadius: 5);
            WorldFixtures.AddWildHerd(w, targetTile, "bison", animals: 70);
            var h = WorldFixtures.AddHunter(w, camp, targetTile, 25);
            WorldFixtures.ValidateWorld(w);

            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            bool harvested = rec.Transfers != null && rec.Transfers.Any(t => t.Entity == h.Id && (t.Kind == "hunt" || t.Kind == "fish") && t.Food > 0);
            Assert.False(harvested, "Prospect must suppress hunt and fish harvest on that turn.");
            var snap = camp.People.SurveyMemory?.FirstOrDefault(s => s.WildHerdSpecies == "bison" && s.WildHerdBand > 0);
            Assert.NotNull(snap, "Radius-1 Prospect must record WildHerdSpecies='bison' and WildHerdBand > 0 in SurveyMemory.");
        }

        private static void T3_14()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 2, expeditionsEnabled: true, subsistenceClaims: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 3014);
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(6, 8);
            int claimTile = w.Map.At(10, 8); // d=4 from home
            int rivalTile = w.Map.At(11, 8);

            var camp = WorldFixtures.AddVillage(w, 0, home, exploreRadius: 5);
            var rival = WorldFixtures.AddVillage(w, 1, rivalTile, exploreRadius: 3);
            w.SubsistenceClaims = new List<SubsistenceClaim>
            {
                new SubsistenceClaim { Tile = claimTile, Camp = rival.Id, Percent = 70, Resource = SubsistenceResource.Pasture, Home = 100.0, Common = 40.0, Stock = 140.0, Days = w.Days }
            };
            var h = WorldFixtures.AddHunter(w, camp, claimTile, 20);
            WorldFixtures.ValidateWorld(w);

            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, h.Id) } });
            var snap = camp.People.SurveyMemory?.FirstOrDefault(s => s.Tile == claimTile);
            Assert.NotNull(snap, "Prospecting claimed tile must record TileSurveySnapshot.");
            Assert.True(snap.HasObservedClaim, "TileSurveySnapshot.HasObservedClaim must be true when tile has active SubsistenceClaim.");

            // Move hunter away so claimTile becomes remembered outside live vision
            w.Hunters.Clear();
            var obs = WorldFixtures.Observe(w, camp.Player);
            Assert.True(TileDetails.IsRemembered(obs, claimTile), "Claimed tile must be remembered outside vision.");
            string desc = TileDetails.DescribeRemembered(obs, claimTile);
            Assert.Contains(desc, "claim", "TileDetails.DescribeRemembered must surface observed claim cleanly.");
        }

        private static void T3_15()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 2, expeditionsEnabled: true, trade: true, fission: false);
            var w = WorldFixtures.CreateEmptyWorld(cfg, 3015);
            WorldFixtures.CreateResourceState(w);
            int p0Tile = w.Map.At(4, 8);
            int p1Tile = w.Map.At(12, 8); // d=8, initially outside vision/explored
            int prospectDest = w.Map.At(10, 8); // d=2 from p1Tile -> brings p1Tile into vision while Prospecting!
            WorldFixtures.SetSurfaceAccessible(w, prospectDest, MaterialId.Stone, 4000.0);
            var c0 = WorldFixtures.AddVillage(w, 0, p0Tile, exploreRadius: 2);
            var c1 = WorldFixtures.AddVillage(w, 1, p1Tile, exploreRadius: 2);
            var scout = WorldFixtures.AddHunter(w, c0, w.Map.At(9, 8), 20, objective: ScoutObjective.ContactRouteSearch);
            WorldFixtures.ValidateWorld(w);

            // Pre-contact zero-omniscience check: mutating unseen rival c1's stores leaves Player 0's observation bit-identical
            var obsBefore = WorldFixtures.Observe(w, 0, recommendEconomy: true);
            Assert.Equal(obsBefore.KnownSettlements.Count, 0, "Before scouting, distant rival village must be unknown.");
            var wMut = SaveRoundTrip.Clone(w);
            var c1Mut = wMut.Camps.First(c => c.Id == c1.Id);
            c1Mut.Inventory.Stone = 9999.0;
            c1Mut.PlantFood *= 4.0;
            string j0 = ObservationContract.Serialize(obsBefore, c0.Mandate);
            string jMut = ObservationContract.Serialize(WorldFixtures.Observe(wMut, 0, recommendEconomy: true), wMut.Camps.First(c => c.Id == c0.Id).Mandate);
            Assert.Equal(jMut, j0, "Pre-contact zero-omniscience: mutating unseen rival stores must not alter Player 0 observation.");

            // Scout moves to prospectDest and actively executes OrderKind.Prospect -> surveys tiles AND discovers c1 via live vision
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, scout.Id, destination: prospectDest) } });
            var obsAfter = WorldFixtures.Observe(w, 0, recommendEconomy: true);
            Assert.True(obsAfter.KnownSettlements.Any(k => k.Camp == c1.Id),
                "Scouting Hunter executing OrderKind.Prospect within vision must expand ContactKnowledge and expose distant village in KnownSettlements.");
            Assert.True(c0.People.SurveyMemory != null && c0.People.SurveyMemory.Any(s => s.Tile == prospectDest),
                "OrderKind.Prospect must record SurveyMemory on the prospected destination tile.");
            Assert.True(ContactKnowledge.MemoryOf(w, c0.People).Contacts.Any(c => c.Camp == c1.Id),
                "Discovered rival village must be recorded in ContactMemory for downstream Trade eligibility.");
        }

        private static void T3_16()
        {
            var w = WorldFixtures.BuildScarcityWorld(out var camp, out int stoneTile, out _, distantHexOffset: 3, population: 400, startingStone: 0, startingTools: 0);
            w.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
            w.Config.Expeditions.ExpeditionHazardRatePerYear = 0.08;
            WorldFixtures.ValidateWorld(w);

            int popBefore = camp.Population;
            var rec = WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { WorldFixtures.EconomyOrder(camp, new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }) }
            });
            var rep = rec.ExpeditionReports?.FirstOrDefault(r => r.Camp == camp.Id);
            Assert.NotNull(rep, "Hazard expedition report must exist.");
            Assert.Greater(rep.HazardMortalityAdded, 0.0, "Positive hazard rate must add positive HazardMortalityAdded.");
            Assert.Equal(camp.Population, popBefore + rec.Growth - rec.Deaths, "Integer population ledger must remain exactly conserved.");
            TurnResolver.Invariants(w);
        }

        private static void T3_17()
        {
            var cfg = WorldFixtures.BaseConfig(width: 24, height: 16, players: 1, expeditionsEnabled: true, fission: true);
            cfg.DemographicModel = DemographicModel.LegacyQoLNetGrowth;
            cfg.FissionGainThreshold = 0.0;
            cfg.FissionGainDiscourage = 0.0;
            cfg.FissionGainEncourage = 0.0;
            cfg.FissionHousingRelief = 1.0;
            cfg.FissionDaughterMargin = 1.0;
            var w = WorldFixtures.CreateEmptyWorld(cfg, 3017);
            w.Turn = 3;
            WorldFixtures.CreateResourceState(w);
            int home = w.Map.At(8, 8);
            int copperTile = w.Map.At(12, 8); // d=4
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Stone, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Clay, 4000);
            WorldFixtures.SetSurfaceAccessible(w, home, MaterialId.Wood, 4000);
            WorldFixtures.AddDepositBody(w, id: 30171, tile: copperTile, material: MaterialId.Copper, quantity: 4000.0, exposure: 10000, burial: BurialDepth.Shallow);
            WorldFixtures.AddDepositBody(w, id: 30172, tile: copperTile, material: MaterialId.Copper, quantity: 4000.0, exposure: 10000, burial: BurialDepth.Deep);

            var parent = WorldFixtures.AddVillage(w, 0, home, population: 400, grantCopper: true, stone: 300, clay: 300, wood: 300, pots: 80, tools: 100, housingCoverage: 0.25, foodYears: 18.0, exploreRadius: 5);
            WorldFixtures.CultivateFootprint(w, parent, capital: 0.7);
            parent.FissionPolicy = FissionPolicy.Encourage;
            parent.FissionEligibleTurn = 1;
            parent.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            var scout = WorldFixtures.AddHunter(w, parent, copperTile, 20);
            WorldFixtures.ValidateWorld(w);

            // Prospect copperTile: shallow discovered, deep hidden
            WorldFixtures.StepTurn(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, scout.Id) } });
            var parentCopper = w.MaterialKnowledge.Where(k => k.Society == parent.SocietyId && k.Tile == copperTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Copper).ToList();
            Assert.Equal(parentCopper.Count, 1, "Only the shallow Copper deposit must be discovered.");
            Assert.Contains(parentCopper[0].Source, "30171", "Shallow Copper body 30171 must be the discovered source.");

            // Remove hunter so copperTile becomes remembered, trigger fission
            w.Hunters.Clear();
            FissionReport fission = null;
            for (int t = 0; t < 5 && fission == null; t++)
            {
                var rec = WorldFixtures.StepTurn(w);
                fission = rec.Fissions?.FirstOrDefault(f => f.ParentCamp == parent.Id);
            }
            Assert.NotNull(fission, "Parent must fission.");
            var daughter = w.Camps.First(c => c.Id == fission.DaughterCamp);
            WorldFixtures.ExploreTiles(w, daughter.People, new[] { copperTile });

            Assert.True(w.MaterialKnowledge.Any(k => k.Society == daughter.SocietyId && k.Tile == copperTile && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Copper),
                "Daughter must inherit Copper MaterialKnowledge.");
            Assert.False(ExpeditionEconomy.LegalSites(w, daughter).Any(s => s.Material == MaterialId.Copper),
                "Perform Expedition must still reject Copper as a target.");

            // Observe from parent (where copperTile at d=4 is remembered outside vision)
            var obsParent = WorldFixtures.Observe(w, parent.Player);
            Assert.True(TileDetails.IsRemembered(obsParent, copperTile), "Copper tile at d=4 must be remembered.");
            string desc = TileDetails.DescribeRemembered(obsParent, copperTile);
            Assert.Contains(desc, "Copper", "TileDetails.DescribeRemembered must display inherited/discovered Copper band.");
        }

        private static void T3_18()
        {
            var cfg = WorldFixtures.BaseConfig(width: 32, height: 18, players: 2,
                expeditionsEnabled: false, civicEnabled: true, sanitationEnabled: true,
                smoothCalendar: true, fission: true, trade: true, annualLandFood: true);
            var res = ConfigLoader.LoadResourceOptions();
            var w = new WorldGenerator().Generate(47, cfg, res);
            TurnResolver.Invariants(w);

            for (int t = 0; t < 2; t++)
            {
                var obs0 = WorldFixtures.Observe(w, 0);
                Assert.False(obs0.ExpeditionsEnabled, "ExpeditionsEnabled must be false when Expeditions == null.");
                var masks = LegalActions.Build(obs0);
                Assert.False(masks.Any(m => m.Actions.Any(a => a.Kind == OrderKind.Prospect)),
                    "Disabled full Neolithic stack must emit zero Prospect legal actions.");
                var rec = WorldFixtures.StepAiTurn(w);
                Assert.True(rec.ExpeditionReports == null || rec.ExpeditionReports.Count == 0,
                    "Disabled full Neolithic stack must emit zero ExpeditionReports.");
            }
        }
    }
}
