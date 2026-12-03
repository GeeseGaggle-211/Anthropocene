using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;

internal static class ExpeditionAudit
{
    private static readonly JsonSerializerOptions JsonPretty = new JsonSerializerOptions { WriteIndented = true };

    private static DepositBody MakeDepositBody(long id, int tile, MaterialId mat, double accessibleQty, BurialDepth burial, ushort exposure)
    {
        var comp = new DepositComponent
        {
            Material = mat,
            PartsPerTenThousand = 10000,
            InitialAccessibleQuantity = accessibleQty,
            AccessibleQuantity = accessibleQty,
            InitialDeepQuantity = accessibleQty * 5.0,
            DeepQuantity = accessibleQty * 5.0
        };
        var site = new DepositSite
        {
            Tile = tile,
            Share = 10000,
            Exposure = exposure,
            Burial = burial,
            Setting = MarineSetting.Land
        };
        double initQty = Math.Max(1000.0, accessibleQty * 4.0);
        return new DepositBody
        {
            Id = id,
            Profile = GeologicalProfiles.All[0].Id,
            OriginTile = tile,
            Quantity = initQty,
            InitialQuantity = initQty,
            Concentration = MineralConcentration.Deposit,
            Shape = DepositShape.Lens,
            Components = new[] { comp },
            Sites = new[] { site },
            SiteExposureWeightTotal = Math.Max(1.0, (double)site.Share * Math.Max((ushort)1, site.Exposure)),
            TransportPath = Array.Empty<int>()
        };
    }

    private static WorldResourceState CreateResources(WorldState w)
    {
        int count = w.Tiles.Length;
        var r = new WorldResourceState
        {
            Version = WorldResourceState.CurrentVersion,
            GenerationVersion = WorldResourceState.CurrentGenerationVersion,
            CoreGeneratorVersion = WorldState.GeneratorVersion,
            MaximumQuantity = WorldResourceState.LegacyMaximumQuantity,
            SurfaceUnit = WorldResourceState.SurfaceUnitFor(WorldResourceState.LegacyMaximumQuantity),
            WoodRecoveryPerYear = 0.05,
            DeepReserveMultiplier = 5.0,
            DeepMiningTechnology = "AdvancedMining",
            CatalogHash = ResourceCatalog.Hash,
            ProfileHash = GeologicalProfiles.Hash,
            ConfigurationHash = SaveCodec.ConfigurationHash(w.Config),
            Provinces = new[]
            {
                new GeologicalProvince
                {
                    Id = 1,
                    X = 0.5f,
                    Y = 0.5f,
                    RadiusX = 0.5f,
                    RadiusY = 0.5f,
                    Angle = 0f,
                    Host = HostRock.Granite
                }
            },
            Province = new ushort[count],
            History = new ushort[count],
            Host = new byte[count],
            Marine = new byte[count],
            Stone = new ushort[count],
            Clay = new ushort[count],
            Wood = new ushort[count],
            DeepStone = new ushort[count],
            DeepClay = new ushort[count],
            Concentrations = Enumerable.Repeat(1.0, 69).ToArray(),
            Bodies = Array.Empty<DepositBody>()
        };
        r.AccessibleParts[(int)MaterialId.Stone] = 10000;
        r.AccessibleParts[(int)MaterialId.Clay] = 10000;
        r.AccessibleParts[(int)MaterialId.Wood] = 10000;
        r.AccessibleParts[(int)MaterialId.Copper] = 10000;
        for (int i = 0; i < count; i++)
        {
            r.Province[i] = 1;
            r.Host[i] = (byte)HostRock.Granite;
            r.Marine[i] = (byte)(w.Tiles[i].Land ? MarineSetting.Land : MarineSetting.AbyssalPlain);
        }
        return r;
    }

    private static WorldState BuildScaleWorld(int side, double years, bool automatic,
        out List<Order> prospectOrders, out Dictionary<int, int> hunterTilesBeforeMove)
    {
        var cfg = SimulationConfig.Small(1);
        cfg.Width = side * 4;
        cfg.Height = side * 5;
        cfg.Players = side * side * 5 / 4;
        cfg.TurnDays = years * cfg.DaysPerYear;
        cfg.AnnualLandFoodEnabled = true;
        cfg.Expeditions = new ExpeditionSettings();
        cfg.Subsistence = new SubsistenceSettings();

        var w = new WorldState
        {
            Seed = 11,
            Config = cfg,
            PlayerCount = cfg.Players,
            Generation = new GenerationReport { GeneratorVersion = WorldState.GeneratorVersion },
            Tiles = new Tile[cfg.Width * cfg.Height]
        };
        for (int i = 0; i < w.Tiles.Length; i++)
        {
            var t = new Tile
            {
                Id = i,
                Terrain = Terrain.Grassland,
                Environment = EnvironmentKind.Grassland,
                NaturalVegetationPotential = VegetationTier.Medium,
                CurrentVegetation = VegetationTier.Medium,
                Elevation = 0.52f + ((i % 5) * 0.01f),
                ElevationLevel = 2,
                Relief = Relief.Lowland,
                WaterBody = WaterKind.None,
                FreshwaterSource = FreshwaterSource.River,
                Food = 100,
                PotentialFood = 10000,
                Freshwater = 10000,
                LandCondition = 1,
                AquaticCondition = 1
            };
            for (int j = 0; j < 4; j++)
            {
                t.Seasons[j] = new SeasonData
                {
                    Temperature = 18,
                    Rain = 0.4f,
                    Moisture = 0.5f,
                    RegionalMoisture = 0.5f,
                    AccessibleFreshwater = 10000,
                    MaxFood = 100,
                    MaxPotentialFood = 10000,
                    MaxFreshwater = 10000,
                    FoodRecoveryPerDay = 0.02f,
                    BiomassRecoveryPerDay = 0.02f,
                    WaterRecoveryPerDay = 0.2f,
                    Habitat = 0.8f
                };
            }
            w.Tiles[i] = t;
        }

        var resources = CreateResources(w);
        var bodies = new List<DepositBody>();
        long nextBodyId = 1;
        prospectOrders = new List<Order>();
        hunterTilesBeforeMove = new Dictionary<int, int>();

        int rows = side * 5 / 4;
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < side; x++)
            {
                int id = w.Camps.Count + 1;
                int campTile = w.Map.At(x * 4, y * 4);
                int bridgeTile = w.Map.At(x * 4 + 1, y * 4);
                int stoneTile = w.Map.At(x * 4 + 2, y * 4);
                int prospectTile = w.Map.At(x * 4, y * 4 + 2);
                int deepTile = w.Map.At(x * 4 + 1, y * 4 + 2);

                // Distant Stone/Clay at distance 2; zero local Stone/Clay around campTile
                resources.Stone[stoneTile] = 50000;
                resources.Clay[stoneTile] = 50000;
                if (id % 2 == 0)
                {
                    bodies.Add(MakeDepositBody(nextBodyId++, prospectTile, MaterialId.Stone, 2000.0, BurialDepth.Surface, 10000));
                    bodies.Add(MakeDepositBody(nextBodyId++, deepTile, MaterialId.Copper, 2000.0, BurialDepth.Deep, 0));
                }

                var society = new Society
                {
                    Id = id,
                    Player = id - 1,
                    Technology = Technology.Cultivation,
                    Memory = new ContactMemory(cfg.Width),
                    SurveyMemory = new List<TileSurveySnapshot>()
                };
                society.Technologies[(int)Technology.Cultivation] = true;
                society.Progression.Era = Era.Neolithic;
                society.NeolithicTechnologies.Add(NeolithicTech.Pottery);
                foreach (int nt in w.Map.Radius(campTile, 1)) society.Memory.Explored.Add(nt);
                society.Memory.Explored.Add(bridgeTile);
                society.Memory.Explored.Add(stoneTile);
                society.Memory.Explored.Add(prospectTile);
                w.Societies.Add(society);

                var camp = new Camp
                {
                    Id = id,
                    Player = id - 1,
                    SocietyId = id,
                    Tile = campTile,
                    Population = 100,
                    IsVillage = true,
                    PlantFood = 1000000,
                    AnimalFood = 1000,
                    AquaticFood = 1000,
                    ExpeditionPolicy = automatic
                        ? new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = true }
                        : new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = stoneTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = true }
                };
                camp.Inventory.Pots = 10;
                camp.Workforce.Assign(WorkforceRoles.Farmer, 10, 100);
                camp.Workforce.Assign(WorkforceRoles.Craftsperson, 10, 100);
                w.Camps.Add(camp);

                w.MaterialKnowledge.Add(new MaterialKnowledge
                {
                    Society = society.Id,
                    Source = "surface:" + stoneTile + ":1",
                    Tile = stoneTile,
                    Material = MaterialId.Stone,
                    DiscoveredDays = 0,
                    SurveyedDays = 0,
                    ObservedBand = 4
                });

                var hunter = new Hunter
                {
                    Id = 100000 + id,
                    SourceCamp = id,
                    SocietyId = id,
                    Player = id - 1,
                    Population = 6,
                    Tile = prospectTile,
                    CarriedFood = 200,
                    ScoutObjective = ScoutObjective.MaterialSearch,
                    ScoutTargetTile = prospectTile
                };
                w.Hunters.Add(hunter);
                prospectOrders.Add(new Order(OrderKind.Prospect, hunter.Id));
                hunterTilesBeforeMove[hunter.Id] = campTile;
            }
        }

        resources.Bodies = bodies.ToArray();
        w.Resources = resources;
        w.NextId = 200000;
        Ownership.Bind(w);
        return w;
    }

    private static object MeasureScaleCase(int side, double years, bool automatic)
    {
        var w = BuildScaleWorld(side, years, automatic, out var prospectOrders, out var beforeTiles);
        var cfg = w.Config;

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Phase 1: InformationNeeds
        var idx1 = new PlanningIndex(w);
        long alloc1 = GC.GetTotalAllocatedBytes(true);
        var sw = Stopwatch.StartNew();
        int infoNeedsCount = 0;
        foreach (var c in w.Camps)
            infoNeedsCount += ExpeditionEconomy.ObserveInformationNeeds(w, c, idx1).Length;
        double infoNeedsSeconds = sw.Elapsed.TotalSeconds;
        long infoNeedsAllocatedBytes = GC.GetTotalAllocatedBytes(true) - alloc1;

        // Phase 2: Prospecting + SurveyMemory pruning
        var prospectRecord = new TurnRecord { Turn = 1, StartDays = w.Days, Duration = cfg.TurnDays };
        long alloc2 = GC.GetTotalAllocatedBytes(true);
        sw.Restart();
        ExpeditionEconomy.ResolveProspecting(w, prospectOrders, beforeTiles, prospectRecord);
        ExpeditionEconomy.PruneSurveyMemory(w);
        double prospectSeconds = sw.Elapsed.TotalSeconds;
        long prospectAllocatedBytes = GC.GetTotalAllocatedBytes(true) - alloc2;

        // Assert zero pre-tech Copper and zero BurialDepth.Deep leakage, and LRU bound respected
        if (w.MaterialKnowledge.Any(k => k != null && k.Material == MaterialId.Copper))
            throw new Exception("Scale probe leaked pre-tech/deep Copper into MaterialKnowledge");
        int maxSurveyPerSoc = w.Societies.Max(s => s.SurveyMemory?.Count ?? 0);
        if (maxSurveyPerSoc > cfg.Expeditions.MaxSurveyEntriesPerSociety)
            throw new Exception("Scale probe exceeded MaxSurveyEntriesPerSociety");
        int materialKnowledgeCount = w.MaterialKnowledge.Count;
        int surveyMemoryCount = w.Societies.Sum(s => s.SurveyMemory?.Count ?? 0);

        // Phase 3: ExpeditionPlan (PreparePlans + Open)
        var prepared = new PreparedTurn(w);
        prepared.Placement = CampPlacement.Resolve(w, Array.Empty<Order>());
        var emptyOrders = new Dictionary<int, Order>();
        var policies = w.Camps.ToDictionary(c => c.Id, CampPolicies.From);
        var huntersByCamp = w.Hunters.GroupBy(h => h.SourceCamp).ToDictionary(g => g.Key, g => g.ToArray());
        Func<Camp, int, TradePlan, CampPolicies?, Camp> planningCampAt = (c, _, __, ___) => c;
        var expRecord = new TurnRecord { Turn = 1, StartDays = w.Days, Duration = cfg.TurnDays };
        var planIdx = new PlanningIndex(w);
        double gatherRate = cfg.GatherPerPerson * prepared.Horizon.ReferenceIntervals;
        double perYearFood = PhysicalDemography.FoodPerPersonYear(cfg);

        long alloc3 = GC.GetTotalAllocatedBytes(true);
        sw.Restart();
        Dictionary<int, ExpeditionPlan> automatedPlans = null;
        if (automatic)
        {
            automatedPlans = new Dictionary<int, ExpeditionPlan>(w.Camps.Count);
            foreach (var c in w.Camps)
            {
                var candidates = ExpeditionEconomy.ReachableAutomaticCandidates(w, c, 50.0, 0.0, 0.0, planIdx);
                if (candidates.Count == 0) continue;
                var best = candidates[0];
                int maxCrew = Math.Min(80, Math.Max(1, (int)Math.Floor(c.Population * cfg.Expeditions.MaxExpeditionCrewFraction)));
                var plan = ExpeditionEconomy.PlanForCamp(
                    w, c, best.Site, best.Route, maxCrew, 50.0, c.Food, 0.0, 10000.0, 80, gatherRate,
                    c.Population * perYearFood * prepared.Horizon.Years, 0.0, 0.0, prepared.Horizon.Years, out _);
                if (plan != null && plan.Crew > 0)
                    automatedPlans[c.Id] = plan;
            }
        }
        ExpeditionEconomy.PreparePlans(w, prepared, emptyOrders, emptyOrders, policies, automatedPlans, huntersByCamp, planningCampAt, planIdx);
        ExpeditionEconomy.Open(w, prepared, expRecord);
        double planSeconds = sw.Elapsed.TotalSeconds;
        long planAllocatedBytes = GC.GetTotalAllocatedBytes(true) - alloc3;
        int plannedExpeditions = prepared.ExpeditionPlans.Count;

        // Phase 4: ExpeditionResolve + Conservation assertions
        double stoneInvBefore = w.Camps.Sum(c => c.Inventory.Stone);
        long alloc4 = GC.GetTotalAllocatedBytes(true);
        sw.Restart();
        ExpeditionEconomy.Resolve(w, expRecord, prepared.Horizon, null);
        ExpeditionEconomy.CanonicalizeReports(expRecord);
        double resolveSeconds = sw.Elapsed.TotalSeconds;
        long resolveAllocatedBytes = GC.GetTotalAllocatedBytes(true) - alloc4;

        double totalRealizedGross = expRecord.ExpeditionReports.Sum(r => r.RealizedGross);
        double totalDelivered = expRecord.ExpeditionReports.Sum(r => r.Delivered);
        double totalTransitLoss = expRecord.ExpeditionReports.Sum(r => r.TransitLoss);
        double totalProvisionFood = expRecord.ExpeditionReports.Sum(r => r.ProvisionFood);
        double totalSourceDebited = w.MaterialSources.Sum(s => s.Initial - s.Remaining);
        double stoneInvDelta = w.Camps.Sum(c => c.Inventory.Stone) - stoneInvBefore;
        int completedExpeditions = expRecord.ExpeditionReports.Count(r => r.Status == "Completed" || r.Status == "Contested");

        if (completedExpeditions != w.Camps.Count)
            throw new Exception($"Scale probe expected {w.Camps.Count} completed expeditions, got {completedExpeditions}");
        if (Math.Abs(totalRealizedGross - totalSourceDebited) > 1e-4)
            throw new Exception($"Finite stock conservation failed: realizedGross={totalRealizedGross} debited={totalSourceDebited}");
        if (Math.Abs(stoneInvDelta - totalDelivered) > 1e-4)
            throw new Exception($"Delivery conservation failed: invDelta={stoneInvDelta} delivered={totalDelivered}");
        if (Math.Abs(totalRealizedGross - (totalDelivered + totalTransitLoss)) > 1e-4)
            throw new Exception($"Transit loss conservation failed: gross={totalRealizedGross} del+loss={totalDelivered + totalTransitLoss}");

        foreach (var c in w.Camps) c.ExpeditionRuntime = null;
        ExpeditionEconomy.Validate(w);

        long managedHeapBytes = GC.GetTotalMemory(true);
        double totalSeconds = infoNeedsSeconds + prospectSeconds + planSeconds + resolveSeconds;

        return new
        {
            mode = automatic ? "automatic" : "target",
            camps = w.Camps.Count,
            tiles = w.Tiles.Length,
            years,
            infoNeedsSeconds,
            infoNeedsAllocatedBytes,
            infoNeedsCount,
            prospectSeconds,
            prospectAllocatedBytes,
            materialKnowledgeCount,
            surveyMemoryCount,
            maxSurveyPerSociety = maxSurveyPerSoc,
            planSeconds,
            planAllocatedBytes,
            plannedExpeditions,
            resolveSeconds,
            resolveAllocatedBytes,
            totalSeconds,
            totalAllocatedBytes = infoNeedsAllocatedBytes + prospectAllocatedBytes + planAllocatedBytes + resolveAllocatedBytes,
            completedExpeditions,
            totalDelivered,
            totalTransitLoss,
            totalProvisionFood,
            managedHeapBytes
        };
    }

    private static object RunLruMemoryBoundCheck()
    {
        var cfg = SimulationConfig.Small(1);
        cfg.Width = 32;
        cfg.Height = 20;
        cfg.Players = 1;
        cfg.Expeditions = new ExpeditionSettings();
        var w = new WorldState
        {
            Seed = 7,
            Config = cfg,
            PlayerCount = 1,
            Generation = new GenerationReport { GeneratorVersion = WorldState.GeneratorVersion },
            Tiles = new Tile[cfg.Width * cfg.Height]
        };
        for (int i = 0; i < w.Tiles.Length; i++)
        {
            var t = new Tile
            {
                Id = i,
                Terrain = Terrain.Grassland,
                Environment = EnvironmentKind.Grassland,
                NaturalVegetationPotential = VegetationTier.Medium,
                CurrentVegetation = VegetationTier.Medium,
                Elevation = 0.52f,
                ElevationLevel = 2,
                Relief = Relief.Lowland,
                FreshwaterSource = FreshwaterSource.River,
                Food = 80,
                PotentialFood = 160,
                Freshwater = 80,
                LandCondition = 1,
                AquaticCondition = 1
            };
            for (int j = 0; j < 4; j++)
                t.Seasons[j] = new SeasonData { Temperature = 16, Moisture = 0.5f, MaxFood = 80, MaxPotentialFood = 160, MaxFreshwater = 80, AccessibleFreshwater = 80 };
            w.Tiles[i] = t;
        }
        w.Resources = CreateResources(w);
        var soc = new Society { Id = 1, Player = 0, Technology = Technology.Cultivation, Memory = new ContactMemory(cfg.Width), SurveyMemory = new List<TileSurveySnapshot>() };
        soc.Technologies[(int)Technology.Cultivation] = true;
        w.Societies.Add(soc);
        var camp = new Camp { Id = 1, Player = 0, SocietyId = 1, Tile = w.Map.At(0, 0), Population = 50, IsVillage = true, PlantFood = 50000 };
        w.Camps.Add(camp);
        var hunter = new Hunter { Id = 500, Player = 0, SocietyId = 1, SourceCamp = 1, Tile = w.Map.At(3, 0), Population = 6, CarriedFood = 200 };
        w.Hunters.Add(hunter);
        w.NextId = 1000;
        Ownership.Bind(w);

        int cap = cfg.Expeditions.MaxSurveyEntriesPerSociety;
        int pushed = cap + 64;
        var emptyOrders = new List<Order>();
        var before = new Dictionary<int, int>();
        var rec = new TurnRecord { Turn = 1, StartDays = 0, Duration = cfg.TurnDays };
        for (int i = 0; i < pushed; i++)
        {
            int tileId = w.Map.At(i % cfg.Width, 2 + (i / cfg.Width));
            w.Days = i * 10.0;
            before[hunter.Id] = camp.Tile;
            hunter.Tile = tileId;
            ExpeditionEconomy.ResolveProspecting(w, emptyOrders, before, rec);
        }
        ExpeditionEconomy.PruneSurveyMemory(w);
        int countAfterPush = soc.SurveyMemory.Count;
        if (countAfterPush != cap)
            throw new Exception($"LRU cap check failed: pushed {pushed} tiles, expected {cap}, got {countAfterPush}");

        w.Days += (cfg.Expeditions.SurveyMemoryYears + 1.0) * cfg.DaysPerYear;
        ExpeditionEconomy.PruneSurveyMemory(w);
        int countAfterExpiry = soc.SurveyMemory.Count;
        if (countAfterExpiry != 0)
            throw new Exception($"SurveyMemory expiry check failed: expected 0 after {cfg.Expeditions.SurveyMemoryYears + 1} yr, got {countAfterExpiry}");

        return new
        {
            maxSurveyEntriesCap = cap,
            surveyMemoryYears = cfg.Expeditions.SurveyMemoryYears,
            tilesPushed = pushed,
            countAfterPush,
            countAfterExpiry,
            passed = true
        };
    }

    internal static void Run(string[] args)
    {
        string Arg(string name) => args.FirstOrDefault(a => a.StartsWith(name + "=", StringComparison.Ordinal))?.Substring(name.Length + 1);
        string input = Arg("--input");
        string output = Arg("--output") ?? throw new ArgumentException("--output is required");
        string outDir = Path.GetDirectoryName(output);
        if (!string.IsNullOrEmpty(outDir)) Directory.CreateDirectory(outDir);

        if (input != null)
        {
            // Mode B: Mature native-world whole-turn timing (4 pure repeats per arm) + 1 dedicated scalar PhaseProfile pass per arm
            var saved = File.ReadAllBytes(input);
            var timingRows = new List<object>();
            var profileArms = new Dictionary<string, object>();

            foreach (bool enabled in new[] { false, true })
            {
                for (int repeat = 0; repeat < 4; repeat++)
                {
                    var w = SaveCodec.Load(saved);
                    w.Config.Expeditions = enabled ? new ExpeditionSettings() : null;
                    PhaseProfile.Enabled = false;
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();

                    long bytesBefore = GC.GetTotalAllocatedBytes(true);
                    var timer = Stopwatch.StartNew();
                    var prepared = SubsistencePlaythrough.Prepare(w, "full");
                    double prepareSeconds = timer.Elapsed.TotalSeconds;
                    var r = new TurnResolver().Resolve(w, prepared);
                    timer.Stop();
                    double totalSeconds = timer.Elapsed.TotalSeconds;
                    double resolveSeconds = totalSeconds - prepareSeconds;
                    long allocatedBytes = GC.GetTotalAllocatedBytes(true) - bytesBefore;
                    long managedHeapBytes = GC.GetTotalMemory(true);

                    var expReports = r.ExpeditionReports ?? new List<ExpeditionReport>();
                    timingRows.Add(new
                    {
                        enabled,
                        repeat,
                        seed = w.Seed,
                        turn = w.Turn,
                        camps = w.Camps.Count,
                        hunters = w.Hunters.Count,
                        activeScouts = w.Hunters.Count(h => h.Population > 0 && h.ScoutObjective != ScoutObjective.None),
                        prepareSeconds,
                        resolveSeconds,
                        totalSeconds,
                        allocatedBytes,
                        managedHeapBytes,
                        rejectedOrders = prepared.Rejections.Count,
                        expeditionPlans = prepared.ExpeditionPlans?.Count ?? 0,
                        expeditionReports = expReports.Count,
                        expeditionCompleted = expReports.Count(e => e.Status == "Completed" || e.Status == "Contested"),
                        expeditionDelivered = expReports.Sum(e => e.Delivered),
                        materialKnowledge = w.MaterialKnowledge?.Count ?? 0,
                        surveyMemory = w.Societies.Sum(s => s.SurveyMemory?.Count ?? 0)
                    });
                }

                // Dedicated scalar PhaseProfile pass (never mixed into pure timing repeats)
                {
                    var w = SaveCodec.Load(saved);
                    w.Config.Expeditions = enabled ? new ExpeditionSettings() : null;
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();

                    PhaseProfile.Reset();
                    PhaseProfile.Enabled = true;
                    var scalar = new PhaseExecution(1);
                    var prepared = SubsistencePlaythrough.Prepare(w, "full", scalar);
                    new TurnResolver(scalar).Resolve(w, prepared);
                    PhaseProfile.Enabled = false;

                    var allRows = PhaseProfile.Rows();
                    var keyRows = allRows.Where(row =>
                        row.Path == "Prepare" || row.Path == "Resolve" || row.Path == "Resolve/Economy"
                        || row.Path == "Resolve/ContactKnowledge" || row.Path.Contains("Expedition")
                        || row.Path.Contains("Prospecting") || row.Path.Contains("InformationNeeds"))
                        .Select(row => new { path = row.Path, inclusiveMs = row.InclusiveMs, exclusiveMs = row.ExclusiveMs, calls = row.Calls })
                        .ToArray();
                    profileArms[enabled ? "enabled" : "disabled"] = new
                    {
                        scalarPhaseRows = keyRows,
                        totalScalarRows = allRows.Length
                    };
                }
            }

            var payload = new
            {
                input,
                createdUtc = DateTime.UtcNow,
                repeats = timingRows,
                phaseProfile = profileArms
            };
            File.WriteAllText(output, JsonSerializer.Serialize(payload, JsonPretty) + "\n");
            Console.WriteLine($"PASS ExpeditionAudit Mode B (timing): wrote {output} ({timingRows.Count} repeats)");
            return;
        }

        // Mode A: Synthetic 80 / 320 / 1,280 scaling & memory probe + LRU cap verification
        // Warmup both Target and Automatic codepaths before timing
        _ = MeasureScaleCase(8, 20.0, false);
        _ = MeasureScaleCase(8, 20.0, true);

        var scaleRows = new List<object>();
        foreach (int side in new[] { 8, 16, 32 })
        {
            foreach (double years in new[] { 20.0, 100.0 })
            {
                foreach (bool automatic in new[] { false, true })
                {
                    var row = MeasureScaleCase(side, years, automatic);
                    scaleRows.Add(row);
                    Console.WriteLine($"SCALE camps={side * side * 5 / 4} years={years} mode={(automatic ? "automatic" : "target")} ok");
                }
            }
        }

        var lruCheck = RunLruMemoryBoundCheck();
        var scalePayload = new
        {
            createdUtc = DateTime.UtcNow,
            rows = scaleRows,
            lruCapCheck = lruCheck
        };
        File.WriteAllText(output, JsonSerializer.Serialize(scalePayload, JsonPretty) + "\n");
        Console.WriteLine($"PASS ExpeditionAudit Mode A (scale + LRU): wrote {output} ({scaleRows.Count} cases)");
    }
}
