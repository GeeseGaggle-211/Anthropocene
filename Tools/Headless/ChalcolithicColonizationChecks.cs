using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;

// Deterministic verification suite (#89, --chalcolithic-colonization-only) for Chalcolithic
// Urban Fission & Deliberate Colonization:
// 1. Bit-exact bypass when ColonizationEnabled == false & legacy SaveCodec compatibility.
// 2. Config validation & SchemaVersion == 32 DTO roundtrip.
// 3. Bounded river/Sailing corridor reconnaissance with strict interior fog safety.
// 4. Organic mature-city fission (180-person cohort cap & river/Sailing corridor reach).
// 5. Deliberate FoundColony exact physical conservation (people, herds, food, goods, copper,
//    starter HousingMaterial/Wood, Steward/Retinue retention, Farmer->Gatherer conversion).
// 6. Both charters (PatronClient 0.85, ConfederacyMember, full/out-of-span fallback to PatronClient,
//    DirectAnnexed 0.88, StapleTributeRange-safe TributeForm, and civic/distance gate rejection).
// 7. Simultaneous contention determinism & SmoothCalendar cooldown invariance (1x20, 2x10, 4x5).
// 8. Unified Player-0/AI/RL agency, Build/BuildForValidation parity, ColonyTargets <= 4,
//    SaveCodec roundtrip exactness, and PhaseExecution(1) vs PhaseExecution(4, 64) BIT_EXACT.
internal static class ChalcolithicColonizationChecks
{
    private static int checks;

    private static void Check(bool ok, string why)
    {
        checks++;
        if (!ok) throw new Exception("ChalcolithicColonization: " + why);
    }

    private static void Near(double a, double b, string why, double tol = 1e-9)
        => Check(!double.IsNaN(a) && !double.IsInfinity(a) && Math.Abs(a - b) <= tol * Math.Max(1.0, Math.Abs(b)),
            why + " (" + a.ToString("R", CultureInfo.InvariantCulture) + " vs " + b.ToString("R", CultureInfo.InvariantCulture) + ")");

    private static void ExpectThrows<TException>(Action action, string why) where TException : Exception
    {
        checks++;
        try { action(); }
        catch (TException) { return; }
        throw new Exception("ChalcolithicColonization: expected " + typeof(TException).Name + " — " + why);
    }

    public static int Run()
    {
        checks = 0;
        LegacyBypassAndSaveCompatibility();
        ConfigValidationAndDtoRoundtrip();
        BoundedCorridorReconAndFogSafety();
        UrbanOrganicFissionCohortAndCorridorReach();
        DeliberateFoundColonyExactConservation();
        ChartersAndGateRejection();
        SimultaneousContentionAndSmoothCalendarCooldown();
        UnifiedAgencyParitySaveAndParallelDeterminism();
        CivicSpectrumPolityBalanceChecks();
        ImmigrationCulturalDilutionAndScalingChecks();
        Console.WriteLine("PASS: " + checks + " Chalcolithic Colonization assertions");
        return checks;
    }

    // ---- Shared deterministic fixture builders ----

    private static string FindResourceFile(string fileName)
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
        {
            string candidate = Path.Combine(d.FullName, "Assets", "_Anthropocene", "Resources", fileName);
            if (File.Exists(candidate)) return candidate;
        }
        string direct = Path.Combine("Assets", "_Anthropocene", "Resources", fileName);
        if (File.Exists(direct)) return direct;
        throw new FileNotFoundException(fileName);
    }

    private static SimulationConfig LoadConfigJson(string fileName)
    {
        string text = File.ReadAllText(FindResourceFile(fileName));
        var cfg = JsonSerializer.Deserialize<SimulationConfig>(text, new JsonSerializerOptions { IncludeFields = true });
        if (cfg == null) throw new InvalidOperationException("Failed to deserialize " + fileName);
        return cfg;
    }

    private static WorldState BuildWorld(
        bool colonization = true,
        bool polities = true,
        bool governance = true,
        bool fission = false,
        int players = 4,
        int width = 36,
        int height = 18,
        bool civic = true)
    {
        var cfg = SimulationConfig.Small(players);
        cfg.Width = width;
        cfg.Height = height;
        cfg.TurnDays = 7300;
        cfg.BaseDays = 91.25;
        cfg.DaysPerYear = 365;
        cfg.AnnualHumanGrowthRate = 0;
        cfg.LandUseDamagePerYear = 0;
        cfg.ConditionRecoveryPerYear = 0;
        cfg.FissionEnabled = fission;
        cfg.ImmigrationEnabled = false;
        cfg.TradeEnabled = false;
        cfg.ContactExpiryTurns = 50;
        cfg.EconomicAllocation = EconomicAllocationStrategy.DemandControl;
        cfg.NeolithicFishingEnabled = true;
        cfg.NeolithicSailingEnabled = true;
        cfg.CorrectedAquaticSeasonalPressureEnabled = true;
        cfg.DemographicModel = DemographicModel.PhysicalMortalityV1;
        cfg.QoLMortalityEnabled = false;
        cfg.Neolithic.SpecialistScaleMaxBonus = 0;
        cfg.Kilns = new KilnSettings();
        cfg.Preservation = new FoodPreservationSettings();
        cfg.Civic = civic
            ? new CivicGovernanceSettings
            {
                Enabled = true,
                SanitationEnabled = true,
                CooperativeInstitutionsEnabled = true,
                StratificationFeedbackStrength = 0.20
            }
            : null;
        cfg.Chalcolithic = new ChalcolithicSettings
        {
            Enabled = true,
            WarfareEnabled = true,
            PolitiesEnabled = polities,
            GovernanceEnabled = governance,
            ColonizationEnabled = colonization
        };

        var w = new WorldState
        {
            Seed = 1337,
            Turn = 5,
            Days = 36500,
            NextId = 100,
            PlayerCount = players,
            Config = cfg,
            Generation = new GenerationReport { GeneratorVersion = WorldState.GeneratorVersion },
            Tiles = new Tile[width * height]
        };

        for (int i = 0; i < w.Tiles.Length; i++)
        {
            var t = new Tile
            {
                Id = i,
                ElevationLevel = 2,
                Elevation = 0.52f,
                Relief = Relief.Lowland,
                Environment = EnvironmentKind.Temperate,
                Terrain = Terrain.Grassland,
                NaturalVegetationPotential = VegetationTier.Low,
                CurrentVegetation = VegetationTier.Low,
                WaterBody = WaterKind.None,
                FreshwaterSource = FreshwaterSource.RainPool,
                Food = 800,
                PotentialFood = 8000,
                Freshwater = 160,
                LandCondition = 1,
                AquaticCondition = 1,
                LastEcologyUpdateDays = w.Days
            };
            for (int s = 0; s < 4; s++)
            {
                t.Seasons[s] = new SeasonData
                {
                    Temperature = 16,
                    Rain = 0.45f,
                    Moisture = 0.55f,
                    RegionalMoisture = 0.50f,
                    AccessibleFreshwater = 160,
                    MaxFood = 800,
                    MaxPotentialFood = 8000,
                    MaxFreshwater = 160,
                    FoodRecoveryPerDay = 0.01f,
                    BiomassRecoveryPerDay = 0.01f,
                    WaterRecoveryPerDay = 0.05f,
                    Habitat = 0.7f
                };
            }
            w.Tiles[i] = t;
        }

        int n = w.Tiles.Length;
        w.Resources = new WorldResourceState
        {
            Version = 3,
            GenerationVersion = 2,
            CoreGeneratorVersion = WorldState.GeneratorVersion,
            MaximumQuantity = 100000,
            SurfaceUnit = WorldResourceState.SurfaceUnitFor(100000),
            WoodRecoveryPerYear = 0.05,
            CatalogHash = ResourceCatalog.Hash,
            ProfileHash = GeologicalProfiles.Hash,
            ConfigurationHash = new ResourceGenerationOptions().Hash,
            Provinces = Array.Empty<GeologicalProvince>(),
            Province = new ushort[n],
            History = new ushort[n],
            Host = new byte[n],
            Marine = new byte[n],
            Stone = new ushort[n],
            Clay = new ushort[n],
            Wood = new ushort[n],
            Bodies = Array.Empty<DepositBody>()
        };
        return w;
    }

    private static Camp AddVillage(
        WorldState w,
        int player,
        int x,
        int y,
        int population = 400,
        bool isVillage = true,
        bool copperWorking = true,
        bool sailing = false,
        bool husbandry = true,
        bool bindNow = true)
    {
        var camp = new Camp
        {
            Id = w.NextId++,
            Player = player,
            Tile = w.Map.At(x, y),
            Population = population,
            IsVillage = isVillage,
            StationaryTurns = isVillage ? 5 : 0,
            StationaryYears = isVillage ? 100 : 0,
            PlantFood = Math.Max(25000, population * 120.0),
            AnimalFood = Math.Max(5000, population * 25.0),
            AquaticFood = 2000,
            RudimentaryExpectation = 0.5,
            FoodNeedsMetRatio = 1.0,
            WaterNeedsMetRatio = 1.0,
            ClothPerCapita = 1.0,
            HousingPerCapita = 1.0,
            QoL = 0.72,
            EconomyAutomationTurns = -1
        };
        camp.Inventory.Cloth = population * 2.5;
        camp.Inventory.HandTools = 40;
        camp.Inventory.Tools = 20;
        camp.Inventory.Pots = 60;
        camp.Inventory.HousingMaterial = Math.Max(60, population * 0.25);
        camp.Inventory.Wood = Math.Max(60, population * 0.30);
        w.Camps.Add(camp);
        if (bindNow)
        {
            Ownership.Bind(w);
            InitSociety(w, camp, copperWorking, sailing, husbandry);
        }
        return camp;
    }

    private static void InitSociety(WorldState w, Camp camp, bool copperWorking, bool sailing, bool husbandry)
    {
        camp.Technology = Technology.Cultivation;
        camp.Technologies[(int)Technology.Cultivation] = true;
        if (husbandry) camp.Technologies[(int)Technology.AnimalHusbandry] = true;
        if (sailing) camp.Technologies[(int)Technology.Watercraft] = true;
        camp.People.Progression.Era = Era.Neolithic;
        camp.People.Policy = new PolicyState();
        foreach (string tech in NeolithicTech.FirstTier)
            if (!camp.People.NeolithicTechnologies.Contains(tech))
                camp.People.NeolithicTechnologies.Add(tech);
        if (!camp.People.NeolithicTechnologies.Contains(NeolithicTech.KilnFiring))
            camp.People.NeolithicTechnologies.Add(NeolithicTech.KilnFiring);
        if (copperWorking && !camp.People.NeolithicTechnologies.Contains(NeolithicTech.CopperWorking))
            camp.People.NeolithicTechnologies.Add(NeolithicTech.CopperWorking);
        if (sailing && !camp.People.NeolithicTechnologies.Contains(NeolithicTech.Sailing))
            camp.People.NeolithicTechnologies.Add(NeolithicTech.Sailing);
        if (camp.IsVillage)
            NeolithicProduction.AddFixedHousing(w, camp, Math.Max(1.0, camp.Population / Math.Max(1.0, w.Config.Neolithic.HousingPeoplePerUnit)), w.Days);
        var mem = ContactKnowledge.MemoryOf(w, camp.People);
        mem.Explored.StampUnstamped(w.Turn);
    }

    private static void GrantCivic(WorldState w, Camp camp, double complexity, bool accounting, int stewards, double stratification = 0.25)
    {
        camp.People.CivicPrecedents ??= new List<string>();
        void AddPrec(string name)
        {
            if (!camp.People.CivicPrecedents.Contains(name))
                camp.People.CivicPrecedents.Add(name);
        }
        AddPrec(CivicPrecedents.CeremonialIntegration);
        if (complexity >= 0.30) AddPrec(CivicPrecedents.CivicOrganization);
        if (accounting) AddPrec(CivicPrecedents.TokensAndAccounting);
        else camp.People.CivicPrecedents.Remove(CivicPrecedents.TokensAndAccounting);
        camp.CivicComplexity = complexity;
        camp.CivicStratification = stratification;
        if (CivicGovernance.Enabled(w.Config))
        {
            camp.CivicCapital = Math.Max(camp.CivicCapital, camp.Population * 0.5);
            camp.SanitationCapital = Math.Max(camp.SanitationCapital, camp.Population * 0.3);
        }
        if (stewards > 0) SetRole(camp, WorkforceRoles.Steward, stewards);
    }

    private static void SetRole(Camp camp, string role, int count)
    {
        if (camp?.Workforce == null) return;
        int cur = camp.Workforce.Assignments.Where(a => a != null && a.Role == role).Sum(a => a.Population);
        if (cur > 0) camp.Workforce.Release(role, cur, camp.Population);
        if (count > 0) camp.Workforce.Assign(role, Math.Min(count, camp.Workforce.Gatherers(camp.Population)), camp.Population);
    }

    private static void MarkExplored(WorldState w, Camp camp, int tile)
    {
        var mem = ContactKnowledge.MemoryOf(w, camp.People);
        mem.Explored.Add(tile, w.Turn);
    }

    private static void AddRiverChain(WorldState w, int startX, int y, int steps, int vertexBase = 500)
    {
        int nextEdgeId = w.Rivers.Count == 0 ? 1 : w.Rivers.Max(r => r.Id) + 1;
        for (int step = 0; step < steps; step++)
        {
            w.Rivers.Add(new RiverEdge
            {
                Id = nextEdgeId++,
                FromVertex = vertexBase + step,
                ToVertex = vertexBase + step + 1,
                TileA = w.Map.At(startX + step, y),
                TileB = w.Map.At(startX + step + 1, y),
                Flow = 15f
            });
        }
        w.TradeCorridors = null;
    }

    private static void MakeShallowsRow(WorldState w, int startX, int endX, int y)
    {
        for (int x = startX; x <= endX; x++)
        {
            var st = w.Tiles[w.Map.At(x, y)];
            st.ElevationLevel = 0;
            st.Elevation = 0.42f;
            st.Environment = EnvironmentKind.Shallows;
            st.Terrain = Terrain.Shallows;
            st.WaterBody = WaterKind.Saltwater;
            st.Freshwater = 0;
            st.FreshwaterSource = FreshwaterSource.None;
            for (int s = 0; s < 4; s++)
            {
                st.Seasons[s].AccessibleFreshwater = 0;
                st.Seasons[s].MaxFreshwater = 0;
            }
        }
        w.TradeCorridors = null;
    }

    private static double CampTotalFood(Camp c) => c.PlantFood + c.AnimalFood + c.AquaticFood;

    private static double WorldFoodMass(WorldState w) => w.Camps.Sum(c => c.PlantFood + c.AnimalFood + c.AquaticFood);

    private static double WorldCopperMass(WorldState w)
        => w.Camps.Sum(c => c.Inventory.CopperOre + c.Inventory.CopperIngots
            + c.Inventory.CopperTools + c.Inventory.CopperWeapons);

    private static double WorldGoodsMass(WorldState w, Func<CampInventory, double> selector)
        => w.Camps.Sum(c => selector(c.Inventory));

    private static int WorldAnimalCount(WorldState w)
        => w.Herds.Where(h => h.DomesticCamp >= 0).Sum(h => h.Animals);

    // ---- 1. LegacyBypassAndSaveCompatibility ----

    private static void LegacyBypassAndSaveCompatibility()
    {
        var wOffA = BuildWorld(colonization: false, players: 2, width: 24, height: 14);
        var wOffB = BuildWorld(colonization: false, players: 2, width: 24, height: 14);
        var cA0 = AddVillage(wOffA, 0, 5, 6, population: 500);
        var cA1 = AddVillage(wOffA, 1, 10, 6, population: 300);
        var cB0 = AddVillage(wOffB, 0, 5, 6, population: 500);
        var cB1 = AddVillage(wOffB, 1, 10, 6, population: 300);
        GrantCivic(wOffA, cA0, 0.65, true, 6);
        GrantCivic(wOffB, cB0, 0.65, true, 6);
        MarkExplored(wOffA, cA0, wOffA.Map.At(8, 6));
        MarkExplored(wOffB, cB0, wOffB.Map.At(8, 6));

        var exec = new PhaseExecution(1);
        var res = new TurnResolver(exec);
        for (int t = 0; t < 2; t++)
        {
            var pA = AiPlanning.Decide(wOffA, exec);
            res.Resolve(wOffA, TurnPlanner.Prepare(wOffA, pA.Orders, pA.Traces, exec));
            var pB = AiPlanning.Decide(wOffB, exec);
            res.Resolve(wOffB, TurnPlanner.Prepare(wOffB, pB.Orders, pB.Traces, exec));
        }
        Check(SaveCodec.Fingerprint(wOffA) == SaveCodec.Fingerprint(wOffB),
            "ColonizationEnabled=false runs deterministically bit-exact");

        var builder = new AgentObservationBuilder();
        var obs = builder.Build(wOffA, 0, new PlanningIndex(wOffA));
        Check(!obs.ColonizationEnabled, "Observation reports ColonizationEnabled=false when disabled");
        Check(obs.Settlements[0].ColonyTargets.Length == 0, "ColonyTargets empty when colonization disabled");
        int targetTile = wOffA.Map.At(8, 6);
        var badOrder = new Order(OrderKind.FoundColony, obs.Settlements[0].Id, target: targetTile, destination: -1, population: 0);
        Check(OrderRules.Validate(obs, badOrder) != null, "FoundColony rejected when ColonizationEnabled=false");

        // Legacy ChalcolithicSettings JSON omitting Colonization fields defaults to false / 0.
        string legacyJson = "{\"Enabled\":true,\"WarfareEnabled\":true,\"PolitiesEnabled\":true,\"GovernanceEnabled\":true}";
        var legacyCh = JsonSerializer.Deserialize<ChalcolithicSettings>(legacyJson, new JsonSerializerOptions { IncludeFields = true });
        Check(legacyCh != null && !legacyCh.ColonizationEnabled, "Legacy ChalcolithicSettings JSON defaults ColonizationEnabled=false");
        Check(legacyCh.ColonyMinFounderPopulation == 1100 && legacyCh.UrbanFissionCohortCap == 180,
            "Legacy ChalcolithicSettings JSON initializes numeric defaults cleanly");

        byte[] snap = SaveCodec.Save(wOffA);
        var loaded = SaveCodec.Load(snap);
        Check(loaded.Camps.All(c => c.ColonyCooldownUntilDays == 0.0), "Loaded camp defaults ColonyCooldownUntilDays=0");
        Check(!loaded.Config.Chalcolithic.ColonizationEnabled, "Loaded disabled config stays ColonizationEnabled=false");
    }

    // ---- 2. ConfigValidationAndDtoRoundtrip ----

    private static void ConfigValidationAndDtoRoundtrip()
    {
        var cfg = LoadConfigJson("ChalcolithicOpeningConfig.json");
        cfg.Validate(); checks++;
        Check(cfg.Chalcolithic != null && cfg.Chalcolithic.ColonizationEnabled && Colonization.Enabled(cfg),
            "ChalcolithicOpeningConfig.json enables ColonizationEnabled");
        Check(!new ChalcolithicSettings().ColonizationEnabled, "Default C# ChalcolithicSettings.ColonizationEnabled is false");

        var ch = cfg.Chalcolithic;
        Check(ch.UrbanFissionCohortCap == 180, "UrbanFissionCohortCap == 180");
        Check(ch.FissionRiverRange == 7 && ch.FissionSailingRange == 8, "Fission corridor ranges 7/8");
        Check(ch.ColonyReconRiverRange == 8 && ch.ColonyReconSailingRange == 10, "Recon corridor ranges 8/10");
        Check(ch.ColonyMinFounderPopulation == 1100 && ch.ColonyMinCohort == 60 && ch.ColonyMaxCohort == 180,
            "Colony population/cohort defaults");
        Near(ch.ColonyCooldownYears, 160.0, "ColonyCooldownYears");
        Near(ch.ColonyStarterHousingMaterialPerCapita, 0.15, "ColonyStarterHousingMaterialPerCapita");
        Near(ch.ColonyStarterWoodPerCapita, 0.20, "ColonyStarterWoodPerCapita");

        // Invalid levers must throw on Validate().
        var bad1 = LoadConfigJson("ChalcolithicOpeningConfig.json");
        bad1.Chalcolithic.ColonyMinCohort = 200;
        bad1.Chalcolithic.ColonyMaxCohort = 100;
        ExpectThrows<ArgumentException>(() => bad1.Validate(), "ColonyMaxCohort < ColonyMinCohort rejected");

        var bad2 = LoadConfigJson("ChalcolithicOpeningConfig.json");
        bad2.Chalcolithic.ColonyCooldownYears = -5.0;
        ExpectThrows<ArgumentException>(() => bad2.Validate(), "Negative ColonyCooldownYears rejected");

        var bad3 = LoadConfigJson("ChalcolithicOpeningConfig.json");
        bad3.Chalcolithic.ColonyStarterWoodPerCapita = -0.1;
        ExpectThrows<ArgumentException>(() => bad3.Validate(), "Negative ColonyStarterWoodPerCapita rejected");

        // SchemaVersion == 32 DTO JSON roundtrip preserves Colonization fields.
        var w = BuildWorld(colonization: true, players: 2, width: 28, height: 16);
        var founder = AddVillage(w, 0, 6, 8, population: 1200);
        GrantCivic(w, founder, 0.65, true, 6);
        founder.ColonyCooldownUntilDays = w.Days - 100.0;
        AddRiverChain(w, 6, 8, 8);
        for (int x = 6; x <= 14; x++) MarkExplored(w, founder, w.Map.At(x, 8));

        var obs = new AgentObservationBuilder().Build(w, 0, new PlanningIndex(w));
        Check(AgentObservation.SchemaVersion == 32, "AgentObservation.SchemaVersion remains 32");
        Check(obs.ColonizationEnabled, "AgentObservation.ColonizationEnabled true");
        Check(obs.Settlements[0].ColonyTargets.Length > 0 && obs.Settlements[0].ColonyTargets.Length <= 4,
            "Founder sees 1..4 ColonyTargets");
        Near(obs.Settlements[0].ColonyCooldownUntilDays, founder.ColonyCooldownUntilDays, "ColonyCooldownUntilDays observed");

        string json = ObservationContract.Serialize(obs, founder.Mandate);
        var dto = ObservationContract.Deserialize(json);
        Check(dto.Schema == 32 && dto.ColonizationEnabled, "DTO roundtrip preserves Schema=32 and ColonizationEnabled");
        var sDto = dto.Settlements[0];
        Check(sDto.ColonyTargets != null && sDto.ColonyTargets.Length == obs.Settlements[0].ColonyTargets.Length,
            "DTO roundtrip preserves ColonyTargets length");
        Near(sDto.ColonyCooldownUntilDays, obs.Settlements[0].ColonyCooldownUntilDays, "DTO roundtrip preserves ColonyCooldownUntilDays");
        Check(sDto.ColonyTargets[0].Tile == obs.Settlements[0].ColonyTargets[0].Tile
            && sDto.ColonyTargets[0].AllowedCharterMask == obs.Settlements[0].ColonyTargets[0].AllowedCharterMask,
            "DTO roundtrip preserves ColonySiteTarget fields");
    }

    // ---- 3. BoundedCorridorReconAndFogSafety ----

    private static void BoundedCorridorReconAndFogSafety()
    {
        var w = BuildWorld(colonization: true, players: 3, width: 44, height: 28);
        var riverVillage = AddVillage(w, 0, 5, 6, population: 350, isVillage: true, sailing: false);
        riverVillage.StationaryTurns = 2;
        var coastalVillage = AddVillage(w, 1, 5, 22, population: 350, isVillage: true, sailing: true);
        coastalVillage.StationaryTurns = 2;
        var mobileCamp = AddVillage(w, 2, 24, 6, population: 120, isVillage: false, sailing: false);

        int rivHr = ContactKnowledge.HinterlandRadius(w.Config, riverVillage.StationaryTurns, riverVillage.Population);
        int coastHr = ContactKnowledge.HinterlandRadius(w.Config, coastalVillage.StationaryTurns, coastalVillage.Population);

        AddRiverChain(w, 5, 6, 12, vertexBase: 100);
        MakeShallowsRow(w, 5, 18, 23);
        AddRiverChain(w, 24, 6, 10, vertexBase: 200);

        ContactKnowledge.EndTurn(w);

        var rivMem = ContactKnowledge.MemoryOf(w, riverVillage.People).Explored;
        int rivBeyondHr = w.Map.At(5 + Math.Min(7, Math.Max(rivHr + 1, 6)), 6); // <= ColonyReconRiverRange(8), > rivHr
        int interiorTile = w.Map.At(5, 6 + rivHr + 3); // off-corridor interior tile strictly outside hinterland
        Check(w.Map.Distance(riverVillage.Tile, rivBeyondHr) > rivHr && rivMem.Contains(rivBeyondHr),
            "Settled river village explores connected river-bank tiles strictly beyond HinterlandRadius");
        Check(!rivMem.Contains(interiorTile),
            "Distant interior off-corridor tile remains unexplored (fog preserved)");

        var coastMem = ContactKnowledge.MemoryOf(w, coastalVillage.People).Explored;
        int coastReachTile = w.Map.At(5 + Math.Min(9, Math.Max(coastHr + 2, 8)), 22); // along shallows row y=23, <= ColonyReconSailingRange(10)
        int coastInteriorTile = w.Map.At(5, 22 - coastHr - 3);
        Check(w.Map.Distance(coastalVillage.Tile, coastReachTile) > coastHr && coastMem.Contains(coastReachTile),
            "Settled Sailing coastal village explores coastal corridor land tiles strictly beyond HinterlandRadius");
        Check(!coastMem.Contains(coastInteriorTile),
            "Coastal village preserves interior fog off the corridor");

        var mobMem = ContactKnowledge.MemoryOf(w, mobileCamp.People).Explored;
        int mobFarRiver = w.Map.At(31, 6); // distance 7 along river
        Check(!mobMem.Contains(mobFarRiver),
            "Mobile non-village camp does NOT receive settled corridor reconnaissance");
    }

    // ---- 4. UrbanOrganicFissionCohortAndCorridorReach ----

    private static void UrbanOrganicFissionCohortAndCorridorReach()
    {
        var w = BuildWorld(colonization: true, polities: true, governance: true, fission: true, players: 2, width: 32, height: 18);
        w.Config.FissionRadius = 4;
        w.Config.MinimumCampSpacing = 2;
        w.Config.FissionSiteSelection = FissionSiteSelection.EcologicalSupport;
        w.Config.FissionDaughterMargin = 0.25;
        w.Config.FissionGainEncourage = 0.0;
        w.Config.FissionGainThreshold = 0.0;
        w.Config.FissionDaughterCooldownTurns = 2;
        w.Config.FissionSearchFraction = 0.0;

        var city = AddVillage(w, 0, 6, 8, population: 1200, isVillage: true, sailing: false);
        city.FissionPolicy = FissionPolicy.Encourage;
        city.FissionEligibleTurn = 0;
        city.StationaryTurns = 12;
        city.PlantFood = 140000;
        city.AnimalFood = 20000;
        city.Inventory.Cloth = city.Population * 35.0;
        city.Inventory.HousingMaterial = city.Population * 2.0;
        city.Inventory.Wood = city.Population * 2.0;
        city.Inventory.LightHousingUnits = city.Population / 4.0;
        SetRole(city, WorkforceRoles.Builder, 60);
        SetRole(city, WorkforceRoles.Craftsperson, 60);
        city.QoL = 0.45;
        city.FoodNeedsMetRatio = 1.0;
        city.CrowdingMortalityRate = 0.06;
        city.CivicComplexity = 0.55;
        city.CivicStratification = -0.25;
        city.CivicCapital = 0;
        city.SanitationCapital = 0;

        // Block overland nearby tiles (elevate/water) except the river corridor at distance 6 (> FissionRadius=4, <= FissionRiverRange=7).
        AddRiverChain(w, 6, 8, 7, vertexBase: 700);
        int cityTile = city.Tile;
        int corridorDest = w.Map.At(12, 8); // distance 6 along river
        for (int i = 0; i < w.Tiles.Length; i++)
        {
            int d = w.Map.Distance(cityTile, i);
            if (d > 0 && d <= w.Config.FissionRadius)
            {
                var t = w.Tiles[i];
                t.Freshwater = 0;
                t.FreshwaterSource = FreshwaterSource.None;
                for (int s = 0; s < 4; s++) { t.Seasons[s].AccessibleFreshwater = 0; t.Seasons[s].MaxFreshwater = 0; }
            }
            // Also keep non-corridor tiles beyond radius dry so the corridor site is cleanly selected.
            if (d > w.Config.FissionRadius && i != corridorDest && w.Map.Distance(corridorDest, i) > 1)
            {
                var t = w.Tiles[i];
                t.Freshwater = 0;
                t.FreshwaterSource = FreshwaterSource.None;
                for (int s = 0; s < 4; s++) { t.Seasons[s].AccessibleFreshwater = 0; t.Seasons[s].MaxFreshwater = 0; }
            }
        }
        // Keep the city's own tile watered so it stays alive; make corridorDest rich.
        w.Tiles[cityTile].Freshwater = 160;
        w.Tiles[cityTile].FreshwaterSource = FreshwaterSource.RainPool;
        for (int s = 0; s < 4; s++) { w.Tiles[cityTile].Seasons[s].AccessibleFreshwater = 160; w.Tiles[cityTile].Seasons[s].MaxFreshwater = 160; }

        // Keep city's immediate neighbors dry so only corridorDest satisfies FreshwaterAccess > 0;
        // enrich corridorDest and its radius-1 ring so the capped 180-person cohort is well-fed
        // (and larger 360/480 cohorts remain unviable), then mark the river corridor explored.
        foreach (int rt in w.Map.Radius(corridorDest, 1))
        {
            var t = w.Tiles[rt];
            t.Food = 1600;
            t.PotentialFood = 14000;
            t.Freshwater = 320;
            t.FreshwaterSource = FreshwaterSource.RainPool;
            for (int s = 0; s < 4; s++)
            {
                t.Seasons[s].MaxFood = 1600;
                t.Seasons[s].MaxPotentialFood = 14000;
                t.Seasons[s].MaxFreshwater = 320;
                t.Seasons[s].AccessibleFreshwater = 320;
            }
        }
        w.Tiles[cityTile].Food = 400;
        w.Tiles[cityTile].PotentialFood = 2000;
        for (int s = 0; s < 4; s++)
        {
            w.Tiles[cityTile].Seasons[s].MaxFood = 400;
            w.Tiles[cityTile].Seasons[s].MaxPotentialFood = 2000;
        }
        for (int x = 6; x <= 13; x++) MarkExplored(w, city, w.Map.At(x, 8));

        var rec = new TurnRecord { Turn = w.Turn };
        var forecasts = new SocialRelocationForecastCache(w, w.Camps);
        var prevDiag = Fission.Diagnostic;
        var diagMap = new Dictionary<int, Fission.Diag>();
        Fission.Diagnostic = diagMap;
        try { Fission.Resolve(w, rec, new PhaseExecution(1), new ResolutionMetrics(), new HashSet<int>(), null, forecasts); }
        finally { Fission.Diagnostic = prevDiag; }
        string dInfo = diagMap.TryGetValue(city.Id, out var dg)
            ? ("stage=" + dg.Stage + " mScr=" + dg.MoverScreen + " sScr=" + dg.SourceScreen
                + " mPass=" + dg.MoverPass + " aPass=" + dg.AggregatePass + " sPass=" + dg.SourcePass
                + " d=" + dg.Daughter + " mChg=" + dg.MoverChange.ToString("0.###")
                + " sChg=" + dg.SourceChange.ToString("0.###") + " aChg=" + dg.AggregateChange.ToString("0.###")
                + " dNut=" + dg.DaughterNutrition.ToString("0.###") + " dRen=" + dg.DaughterRenewableFood.ToString("0.###")
                + " baseU=" + dg.BaselineUtility.ToString("0.###") + " thresh=" + dg.Threshold.ToString("0.###"))
            : "none";
        Check(rec.Fissions.Count == 1, "Mature city triggered urban organic fission (count=" + rec.Fissions.Count + ", " + dInfo + ")");
        var f = rec.Fissions[0];
        var daughter = w.Camps.First(c => c.Id == f.DaughterCamp);
        Check(f.Daughter <= w.Config.Chalcolithic.UrbanFissionCohortCap,
            "Organic urban fission cohort is capped at UrbanFissionCohortCap (got " + f.Daughter + ")");
        Check(w.Map.Distance(city.Tile, daughter.Tile) > w.Config.FissionRadius,
            "Organic urban fission reached river corridor beyond normal FissionRadius (dist=" + w.Map.Distance(city.Tile, daughter.Tile) + ")");
        Check(PolityEconomy.OverlordPactOf(w, daughter.Id) == null && PolityEconomy.ConfederacyOf(w, daughter.Id) == null,
            "Organic fission daughter starts politically independent");
        Check(daughter.People.KinAffinity >= 0.90, "Organic fission daughter retains high KinAffinity");
        Check(city.Population + daughter.Population == 1200, "Organic fission conserves exact integer headcount");
    }

    // ---- 5. DeliberateFoundColonyExactConservation ----

    private static void DeliberateFoundColonyExactConservation()
    {
        var w = BuildWorld(colonization: true, polities: true, governance: true, players: 2, width: 32, height: 18);
        var founder = AddVillage(w, 0, 6, 8, population: 1200, isVillage: true, copperWorking: true, sailing: false, husbandry: true);
        GrantCivic(w, founder, 0.70, accounting: true, stewards: 10, stratification: 0.20);
        SetRole(founder, WorkforceRoles.Retinue, 10);
        SetRole(founder, WorkforceRoles.Farmer, 1050);
        founder.Captives = 8;
        founder.Inventory.CopperOre = 25;
        founder.Inventory.CopperIngots = 18;
        founder.Inventory.CopperTools = 12;
        founder.Inventory.CopperWeapons = 14;
        founder.Inventory.HousingMaterial = 120;
        founder.Inventory.Wood = 120;
        founder.PlantFood = 50000;
        founder.AnimalFood = 10000;
        founder.AquaticFood = 4000;

        var herd = new Herd
        {
            Id = w.NextId++, Tile = founder.Tile, Animals = 40, Capacity = 120,
            DomesticCamp = founder.Id, OwnerSociety = founder.SocietyId, Species = "goat",
            LastNutrition = 1, LastFoodNutrition = 1, LastWaterNutrition = 1, ManagementFulfillment = 1,
            StartingAnimals = 40, SurvivingAnimals = 40, NutritionInitialized = true
        };
        w.Herds.Add(herd);
        int targetTile = w.Map.At(10, 8);
        MarkExplored(w, founder, targetTile);

        int peopleBefore = w.Camps.Sum(c => c.Population);
        int animalsBefore = WorldAnimalCount(w);
        double foodBefore = WorldFoodMass(w);
        double copperBefore = WorldCopperMass(w);
        double hmBefore = WorldGoodsMass(w, i => i.HousingMaterial);
        double woodBefore = WorldGoodsMass(w, i => i.Wood);
        double clothBefore = WorldGoodsMass(w, i => i.Cloth);
        double potsBefore = WorldGoodsMass(w, i => i.Pots);
        double founderHmBefore = founder.Inventory.HousingMaterial;
        double founderWoodBefore = founder.Inventory.Wood;

        var ord = new Order(OrderKind.FoundColony, founder.Id, target: targetTile, destination: -1, population: (int)ColonyCharter.AutonomousClient);
        var rec = new TurnRecord { Turn = w.Turn };
        var excluded = new HashSet<int>();
        Colonization.Resolve(w, new[] { ord }, rec, excluded);

        Check(rec.Colonies != null && rec.Colonies.Count == 1, "Single colony founded");
        var report = rec.Colonies[0];
        var colony = w.Camps.First(c => c.Id == report.ColonyCamp);

        // Exact conservation invariants
        Check(w.Camps.Sum(c => c.Population) == peopleBefore, "Exact integer headcount conserved (0 delta)");
        Check(WorldAnimalCount(w) == animalsBefore, "Exact integer domestic herd animals conserved (0 delta)");
        Near(WorldFoodMass(w), foodBefore, "Total food mass conserved");
        Near(WorldCopperMass(w), copperBefore, "Total copper mass conserved");
        Near(WorldGoodsMass(w, i => i.HousingMaterial), hmBefore, "HousingMaterial conserved (zero mana)");
        Near(WorldGoodsMass(w, i => i.Wood), woodBefore, "Wood conserved (zero mana)");
        Near(WorldGoodsMass(w, i => i.Cloth), clothBefore, "Cloth conserved");
        Near(WorldGoodsMass(w, i => i.Pots), potsBefore, "Pots conserved");

        // Starter kit deducted from founder stock
        Check(colony.Inventory.HousingMaterial >= report.Colonists * 0.15 - 1e-9, "Colony received starter HousingMaterial from founder");
        Check(colony.Inventory.Wood >= report.Colonists * 0.20 - 1e-9, "Colony received starter Wood from founder");
        Check(founder.Inventory.HousingMaterial < founderHmBefore && founder.Inventory.Wood < founderWoodBefore,
            "Founder stock strictly reduced by transferred starter kit");

        // Workforce retention & Farmer -> Gatherer conversion
        Check(CultivationEconomy.Workers(founder, WorkforceRoles.Steward) == 10, "Founder retained all 10 Stewards");
        Check(CultivationEconomy.Workers(founder, WorkforceRoles.Retinue) == 10, "Founder retained all 10 Retinue");
        Check(CultivationEconomy.Workers(founder, WorkforceRoles.Steward) + CultivationEconomy.Workers(founder, WorkforceRoles.Retinue) <= WarfareEconomy.FreePopulation(founder),
            "Founder FreeOnly roles remain <= FreePopulation");
        Check(CultivationEconomy.Workers(colony, WorkforceRoles.Farmer) == 0,
            "Departing Farmers converted to Gatherers at uncultivated colony");

        // Colony initial state & kinship
        Check(colony.IsVillage, "Colony lands settled (IsVillage == true)");
        Near(colony.CivicCapital, 0.0, "Colony starts with zero CivicCapital");
        Near(colony.SanitationCapital, 0.0, "Colony starts with zero SanitationCapital");
        Near(colony.People.KinAffinity, 1.0, "Colony starts with KinAffinity == 1.0");
        Check(ContactKnowledge.MemoryOf(w, founder.People).Find(colony.Id) != null
            && ContactKnowledge.MemoryOf(w, colony.People).Find(founder.Id) != null,
            "RecordKin registers mutual contact between founder and colony");
        Check(excluded.Contains(founder.Id) && excluded.Contains(colony.Id),
            "Founder and colony sit out same-turn organic fission");
        TurnResolver.Invariants(w, peopleBefore); checks++;
    }

    // ---- 6. ChartersAndGateRejection ----

    private static void ChartersAndGateRejection()
    {
        var exec = new PhaseExecution(1);

        // (a) Non-league founder -> AutonomousClient creates PatronClient (Loyalty = 0.85),
        //     and overland site beyond StapleTributeOverlandRange uses PortableWealth.
        var wPat = BuildWorld(colonization: true, polities: true, governance: true, players: 2, width: 32, height: 18);
        var fPat = AddVillage(wPat, 0, 6, 8, population: 1200);
        GrantCivic(wPat, fPat, 0.25, accounting: false, stewards: 0, stratification: 0.10);
        int farOverland = wPat.Map.At(11, 8); // hex dist 5 > StapleTributeOverlandRange(3)
        MarkExplored(wPat, fPat, farOverland);
        var obsPat = new AgentObservationBuilder().Build(wPat, 0, new PlanningIndex(wPat));
        // Civic gate fails -> IntegratedCore MUST be rejected by OrderRules.Validate.
        var badCore = new Order(OrderKind.FoundColony, fPat.Id, target: farOverland, destination: -1, population: (int)ColonyCharter.IntegratedCore);
        Check(OrderRules.Validate(obsPat, badCore) != null, "IntegratedCore rejected when civic gate fails");
        var recPat = new TurnRecord { Turn = wPat.Turn };
        Colonization.Resolve(wPat, new[] { new Order(OrderKind.FoundColony, fPat.Id, target: farOverland, destination: -1, population: (int)ColonyCharter.AutonomousClient) }, recPat, new HashSet<int>());
        var patReport = recPat.Colonies[0];
        var patPact = PolityEconomy.OverlordPactOf(wPat, patReport.ColonyCamp);
        Check(patPact != null && patPact.Kind == PactKind.PatronClient, "Non-league AutonomousClient creates PatronClient");
        Near(patPact.Loyalty, 0.85, "PatronClient colony starts at Loyalty 0.85");
        Check(patPact.Form == TributeForm.PortableWealth,
            "Overland colony beyond StapleTributeOverlandRange receives PortableWealth (got " + patPact.Form + ")");

        // (b) League founder with room & within ConfederacyMaxSpan -> ConfederacyMember.
        var wLeague = BuildWorld(colonization: true, polities: true, governance: true, players: 4, width: 36, height: 18);
        var fL = AddVillage(wLeague, 0, 6, 8, population: 1200);
        var m2 = AddVillage(wLeague, 1, 9, 8, population: 150);
        var gL = PolityEconomy.EnsureGraph(wLeague);
        var league = new Confederacy
        {
            Id = gL.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = fL.Id,
            Members = new List<int> { fL.Id, m2.Id }, Cohesion = 0.75, SharedThreatMemory = 0.25, CrisisAidEnabled = true
        };
        league.Members.Sort();
        gL.Confederacies.Add(league);
        GrantCivic(wLeague, fL, 0.40, accounting: false, stewards: 2);
        int lSite = wLeague.Map.At(6, 12); // dist 4 within span
        MarkExplored(wLeague, fL, lSite);
        var recL = new TurnRecord { Turn = wLeague.Turn };
        Colonization.Resolve(wLeague, new[] { new Order(OrderKind.FoundColony, fL.Id, target: lSite, destination: -1, population: (int)ColonyCharter.AutonomousClient) }, recL, new HashSet<int>());
        Check(recL.Colonies.Count == 1 && recL.Colonies[0].PoliticalOutcome == "ConfederacyMember",
            "League founder with room joins colony into Confederacy");
        Check(league.Members.Contains(recL.Colonies[0].ColonyCamp), "Colony ID added to founder's Confederacy.Members");
        PolityEconomy.Validate(wLeague); checks++;

        // (c) Full league -> falls back cleanly to PatronClient (Loyalty = 0.85), NOT Independent.
        var wFull = BuildWorld(colonization: true, polities: true, governance: true, players: 12, width: 48, height: 24);
        int maxMembers = wFull.Config.Chalcolithic.MaxConfederacyMembers;
        var fFull = AddVillage(wFull, 0, 10, 10, population: 1200);
        GrantCivic(wFull, fFull, 0.65, accounting: true, stewards: 8);
        var fullMembers = new List<int> { fFull.Id };
        for (int i = 1; i < maxMembers; i++)
        {
            var ally = AddVillage(wFull, i, 4 + (i % 5) * 3, 4 + (i / 5) * 3, population: 120);
            fullMembers.Add(ally.Id);
        }
        fullMembers.Sort();
        var gF = PolityEconomy.EnsureGraph(wFull);
        gF.Confederacies.Add(new Confederacy
        {
            Id = gF.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = fFull.Id,
            Members = fullMembers, Cohesion = 0.75, SharedThreatMemory = 0.25, CrisisAidEnabled = true
        });
        int fallbackTile = wFull.Map.At(14, 10); // dist 4, free spacing
        MarkExplored(wFull, fFull, fallbackTile);
        var recF = new TurnRecord { Turn = wFull.Turn };
        Colonization.Resolve(wFull, new[] { new Order(OrderKind.FoundColony, fFull.Id, target: fallbackTile, destination: -1, population: (int)ColonyCharter.AutonomousClient) }, recF, new HashSet<int>());
        Check(recF.Colonies.Count == 1 && recF.Colonies[0].PoliticalOutcome == "PatronClient",
            "Full league falls back to PatronClient instead of Independent (got " + (recF.Colonies.Count > 0 ? recF.Colonies[0].PoliticalOutcome : "none") + ")");
        var fbPact = PolityEconomy.OverlordPactOf(wFull, recF.Colonies[0].ColonyCamp);
        Near(fbPact.Loyalty, 0.85, "Fallback PatronClient starts at Loyalty 0.85");
        PolityEconomy.Validate(wFull); checks++;

        // (d) IntegratedCore -> DirectAnnexed (Loyalty = 0.88), and distance gate rejects > AnnexMaxEffectiveDistance.
        var wCore = BuildWorld(colonization: true, polities: true, governance: true, players: 2, width: 32, height: 18);
        var fCore = AddVillage(wCore, 0, 6, 8, population: 1200);
        GrantCivic(wCore, fCore, 0.70, accounting: true, stewards: 12, stratification: 0.30);
        int nearTile = wCore.Map.At(9, 8); // dist 3 <= AnnexMaxEffectiveDistance(5)
        int tooFarTile = wCore.Map.At(12, 8); // dist 6 > AnnexMaxEffectiveDistance(5)
        MarkExplored(wCore, fCore, nearTile);
        MarkExplored(wCore, fCore, tooFarTile);
        var obsCore = new AgentObservationBuilder().Build(wCore, 0, new PlanningIndex(wCore));
        var badDistCore = new Order(OrderKind.FoundColony, fCore.Id, target: tooFarTile, destination: -1, population: (int)ColonyCharter.IntegratedCore);
        Check(OrderRules.Validate(obsCore, badDistCore) != null, "IntegratedCore rejected beyond AnnexMaxEffectiveDistance");
        var recCore = new TurnRecord { Turn = wCore.Turn };
        Colonization.Resolve(wCore, new[] { new Order(OrderKind.FoundColony, fCore.Id, target: nearTile, destination: -1, population: (int)ColonyCharter.IntegratedCore) }, recCore, new HashSet<int>());
        var corePact = PolityEconomy.OverlordPactOf(wCore, recCore.Colonies[0].ColonyCamp);
        Check(corePact != null && corePact.Kind == PactKind.DirectAnnexed && corePact.DirectlyIntegrated,
            "IntegratedCore creates DirectAnnexed pact");
        Near(corePact.Loyalty, 0.88, "DirectAnnexed colony starts at Loyalty 0.88");
        Check(corePact.Form == TributeForm.StapleFood, "Nearby DirectAnnexed colony uses StapleFood");
        GovernanceEconomy.Validate(wCore); checks++;
        PolityEconomy.Validate(wCore); checks++;
        _ = exec;
    }

    // ---- 7. SimultaneousContentionAndSmoothCalendarCooldown ----

    private static void SimultaneousContentionAndSmoothCalendarCooldown()
    {
        WorldState RunContention(bool reverseOrder)
        {
            var w = BuildWorld(colonization: true, polities: true, governance: true, players: 2, width: 32, height: 18);
            var closer = AddVillage(w, 0, 8, 8, population: 1200);
            var farther = AddVillage(w, 1, 16, 8, population: 1300);
            GrantCivic(w, closer, 0.65, true, 6);
            GrantCivic(w, farther, 0.65, true, 6);
            int contested = w.Map.At(11, 8); // dist 3 from closer, dist 5 from farther
            MarkExplored(w, closer, contested);
            MarkExplored(w, farther, contested);
            var o1 = new Order(OrderKind.FoundColony, closer.Id, target: contested, destination: -1, population: 0);
            var o2 = new Order(OrderKind.FoundColony, farther.Id, target: contested, destination: -1, population: 0);
            var rec = new TurnRecord { Turn = w.Turn };
            Colonization.Resolve(w, reverseOrder ? new[] { o2, o1 } : new[] { o1, o2 }, rec, new HashSet<int>());
            Check(rec.Colonies.Count == 1 && rec.Colonies[0].FounderCamp == closer.Id,
                "Closer EffectiveDistance wins simultaneous colony contention (reverse=" + reverseOrder + ")");
            TurnResolver.Invariants(w); checks++;
            return w;
        }
        var wFwd = RunContention(false);
        var wRev = RunContention(true);
        Check(SaveCodec.Fingerprint(wFwd) == SaveCodec.Fingerprint(wRev),
            "Simultaneous colony contention is deterministic regardless of order list ordering");

        // SmoothCalendar cooldown invariance: 160 yr physical days across 7x20, 14x10, 28x5.
        double RunHorizonCooldown(int turnDays, int steps)
        {
            var w = BuildWorld(colonization: true, polities: true, governance: true, players: 2, width: 32, height: 18);
            w.Config.TurnDays = turnDays;
            var founder = AddVillage(w, 0, 6, 8, population: 1200);
            GrantCivic(w, founder, 0.65, true, 6);
            int site = w.Map.At(9, 8);
            MarkExplored(w, founder, site);
            var rec = new TurnRecord { Turn = w.Turn };
            Colonization.Resolve(w, new[] { new Order(OrderKind.FoundColony, founder.Id, target: site, destination: -1, population: 0) }, rec, new HashSet<int>());
            double startDays = w.Days;
            double remaining = founder.ColonyCooldownUntilDays - startDays;
            Near(remaining, 160.0 * w.Config.DaysPerYear, "Cooldown set in physical days (160 yr) for turnDays=" + turnDays);
            for (int i = 0; i < steps; i++)
                w.Days += w.Config.TurnDays;
            Check(w.Days < founder.ColonyCooldownUntilDays - 1e-6, "At 140 elapsed years cooldown is still active for turnDays=" + turnDays);
            w.Days += 20.0 * w.Config.DaysPerYear;
            Check(w.Days >= founder.ColonyCooldownUntilDays - 1e-6, "At 160 elapsed years cooldown expires for turnDays=" + turnDays);
            return remaining;
        }
        double cd20 = RunHorizonCooldown(7300, 7);
        double cd10 = RunHorizonCooldown(3650, 14);
        double cd5 = RunHorizonCooldown(1825, 28);
        Near(cd20, cd10, "Cooldown days invariant 7x20 vs 14x10");
        Near(cd20, cd5, "Cooldown days invariant 7x20 vs 28x5");
    }

    // ---- 8. UnifiedAgencyParitySaveAndParallelDeterminism ----

    private static void AddDualRiverEdge(WorldState w, HexCorners corners, int anchorTile, int fromVertex, int toVertex,
        float flow, float fromSurface, float toSurface, bool mouth)
    {
        int id = w.Rivers.Count;
        var edge = new RiverEdge
        {
            Id = id, FromVertex = fromVertex, ToVertex = toVertex,
            Flow = flow, Width = 1f, FromSurface = fromSurface, ToSurface = toSurface, Mouth = mouth
        };
        ulong key = HexCorners.EdgeKey(fromVertex, toVertex);
        foreach (int tileId in w.Map.Radius(anchorTile, 1))
        {
            for (int s = 0; s < 6; s++)
            {
                if (HexCorners.EdgeKey(corners.Corner(tileId, s), corners.Corner(tileId, (s + 1) % 6)) != key)
                    continue;
                w.Tiles[tileId].RiverEdges ??= Enumerable.Repeat(-1, 6).ToArray();
                w.Tiles[tileId].RiverEdges[s] = id;
                if (edge.TileA < 0) { edge.TileA = tileId; edge.SideA = s; }
                else { edge.TileB = tileId; edge.SideB = s; }
            }
        }
        w.Rivers.Add(edge);
    }

    private static void AddDualRiverChain(WorldState w, int startX, int y, int steps)
    {
        var corners = new HexCorners(w.Config.Width, w.Config.Height);
        int idx = 0;
        int totalEdges = (steps + 1) * 2;
        for (int step = 0; step <= steps; step++)
        {
            int t = w.Map.At(startX + step, y);
            int v5 = corners.Corner(t, 5), v0 = corners.Corner(t, 0), v1 = corners.Corner(t, 1);
            AddDualRiverEdge(w, corners, t, v5, v0, 15f + 0.5f * idx, 200f - idx, 199f - idx, false); idx++;
            AddDualRiverEdge(w, corners, t, v0, v1, 15f + 0.5f * idx, 200f - idx, 199f - idx, idx + 1 == totalEdges); idx++;
        }
        w.TradeCorridors = null;
    }

    private static void UnifiedAgencyParitySaveAndParallelDeterminism()
    {
        var w = BuildWorld(colonization: true, polities: true, governance: true, players: 4, width: 36, height: 18);
        var f0 = AddVillage(w, 0, 6, 8, population: 1200, sailing: true);
        var f1 = AddVillage(w, 1, 22, 8, population: 1200, sailing: true);
        GrantCivic(w, f0, 0.70, true, 8);
        GrantCivic(w, f1, 0.70, true, 8);
        AddDualRiverChain(w, 6, 8, 8);
        MakeShallowsRow(w, 6, 16, 9);
        for (int x = 6; x <= 16; x++) MarkExplored(w, f0, w.Map.At(x, 8));
        for (int x = 18; x <= 28; x++) MarkExplored(w, f1, w.Map.At(x, 8));

        var builder = new AgentObservationBuilder();
        var idx = new PlanningIndex(w);
        var obsFull = builder.Build(w, 0, idx);
        var obsVal = builder.BuildForValidation(w, 0, idx);
        Check(obsVal.KnownSettlements.Count == 0, "BuildForValidation keeps KnownSettlements empty");
        Check(obsFull.Settlements[0].ColonyTargets.Length <= 4, "ColonyTargets capped at <= 4");
        Check(obsFull.Settlements[0].ColonyTargets.Length == obsVal.Settlements[0].ColonyTargets.Length,
            "Build and BuildForValidation expose identical ColonyTargets count");

        // Destination != -1 MUST always be rejected for FoundColony.
        var badDest = new Order(OrderKind.FoundColony, f0.Id, target: obsFull.Settlements[0].ColonyTargets[0].Tile, destination: f0.Tile, population: 0);
        Check(OrderRules.Validate(obsFull, badDest) != null && OrderRules.Validate(obsVal, badDest) != null,
            "FoundColony rejects Destination != -1");

        var masks = LegalActions.Build(obsFull);
        int colonyLegalCount = 0;
        for (int m = 0; m < masks.Length; m++)
            for (int a = 0; a < masks[m].Actions.Count; a++)
            {
                var act = masks[m].Actions[a];
                if (act.Kind == OrderKind.FoundColony)
                {
                    colonyLegalCount++;
                    Check(act.Destination == -1, "LegalActions FoundColony always has Destination == -1");
                }
                Check(OrderRules.Validate(obsFull, act) == null && OrderRules.Validate(obsVal, act) == null,
                    "Build vs BuildForValidation 100% parity on " + act);
            }
        Check(colonyLegalCount > 0, "LegalActions emits FoundColony actions for Player 0");

        // Parallel determinism & SaveCodec roundtrip exactness.
        var wSeq = SaveCodec.Load(SaveCodec.Save(w));
        var wPar = SaveCodec.Load(SaveCodec.Save(w));
        var execSeq = new PhaseExecution(1);
        var execPar = new PhaseExecution(4, 64);
        var resSeq = new TurnResolver(execSeq);
        var resPar = new TurnResolver(execPar);

        var pSeq = AiPlanning.Decide(wSeq, execSeq);
        resSeq.Resolve(wSeq, TurnPlanner.Prepare(wSeq, pSeq.Orders, pSeq.Traces, execSeq));
        var pPar = AiPlanning.Decide(wPar, execPar);
        resPar.Resolve(wPar, TurnPlanner.Prepare(wPar, pPar.Orders, pPar.Traces, execPar));

        string fpSeq = SaveCodec.Fingerprint(wSeq);
        string fpPar = SaveCodec.Fingerprint(wPar);
        Check(fpSeq == fpPar, "PhaseExecution(1) vs PhaseExecution(4, 64) BIT_EXACT");
        Check(SaveCodec.Fingerprint(SaveCodec.Load(SaveCodec.Save(wPar))) == fpPar,
            "SaveCodec roundtrip preserves exact fingerprint after colonization turn");
    }

    // ---- 9. CivicSpectrumPolityBalanceChecks ----

    private static void CivicSpectrumPolityBalanceChecks()
    {
        static SettlementContact UpsertIntel(WorldState w, Camp observer, Camp other, int milBand, int wealthBand, int predBand)
        {
            var mem = ContactKnowledge.MemoryOf(w, observer.People);
            mem.Upsert(other.Id, other.Player, other.Tile, w.Turn, ContactSource.Sighting);
            var k = mem.Find(other.Id);
            k.IntelTurn = w.Turn;
            k.MilitaryBand = milBand;
            k.WealthBand = wealthBand;
            k.FortificationBand = 0;
            k.PredatorBand = predBand;
            return k;
        }

        // (a) Friendly Confederacy allies excluded from M_env threat/temptation & ComputeThreatScore, allowing Conciliatory steering.
        var wM = BuildWorld(colonization: true, polities: true, governance: true, players: 6, width: 40, height: 18);
        var cAlly = AddVillage(wM, 0, 6, 8, population: 400);
        var ally1 = AddVillage(wM, 1, 8, 8, population: 1200);
        var ally2 = AddVillage(wM, 2, 6, 10, population: 1200);
        var cHostile = AddVillage(wM, 3, 28, 8, population: 400);
        var foe1 = AddVillage(wM, 4, 30, 8, population: 1200);
        var foe2 = AddVillage(wM, 5, 28, 10, population: 1200);

        var gM = PolityEconomy.EnsureGraph(wM);
        var members = new List<int> { cAlly.Id, ally1.Id, ally2.Id };
        members.Sort();
        gM.Confederacies.Add(new Confederacy
        {
            Id = gM.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = ally1.Id,
            Members = members, Cohesion = 0.80, SharedThreatMemory = 0.0, CrisisAidEnabled = true
        });
        cAlly.RecentTradeVolume = 40.0;
        cHostile.RecentTradeVolume = 40.0;
        cAlly.CivicMartialEthos = 0.20;
        cHostile.CivicMartialEthos = 0.20;
        UpsertIntel(wM, cAlly, ally1, milBand: 5, wealthBand: 4, predBand: 0);
        UpsertIntel(wM, cAlly, ally2, milBand: 5, wealthBand: 4, predBand: 0);
        UpsertIntel(wM, cHostile, foe1, milBand: 5, wealthBand: 4, predBand: 2);
        UpsertIntel(wM, cHostile, foe2, milBand: 5, wealthBand: 4, predBand: 2);
        wM.History.Add(new TurnRecord
        {
            Turn = wM.Turn - 1,
            Trades = new List<TradeRecord>
            {
                new TradeRecord { Requester = cAlly.Id, Responder = ally1.Id, Want = TradeGood.Cloth, Give = TradeGood.Pots, WantQuantity = 10, GiveQuantity = 5, Delivered = 1 }
            }
        });

        double mEnvAlly = WarfareEconomy.EvaluateEnvironmentalMartialEthos(wM, cAlly);
        double mEnvHostile = WarfareEconomy.EvaluateEnvironmentalMartialEthos(wM, cHostile);
        Check(mEnvAlly < 0.0, "Confederacy village next to wealthy stronger allies keeps negative M_env (got " + mEnvAlly.ToString("F3") + ")");
        Check(mEnvAlly < mEnvHostile - 0.25, "Confederacy village M_env strictly lower than non-allied predatory neighbor case (" + mEnvAlly.ToString("F3") + " vs " + mEnvHostile.ToString("F3") + ")");

        var obsAlly = new AgentObservationBuilder().Build(wM, cAlly.Player, new PlanningIndex(wM));
        var decAlly = new HeuristicTribePolicy().Decide(obsAlly, cAlly.Mandate);
        Check(decAlly.Orders.Any(o => o.Kind == OrderKind.MartialFocus && o.Target == (int)MartialFocus.Conciliatory),
            "Peaceful Confederacy trading village steers MartialFocus toward Conciliatory");

        // (b) Polity hierarchy stratification push: DirectAnnexed capital with active directive rises above peer Confederacy anchor.
        var wP = BuildWorld(colonization: true, polities: true, governance: true, players: 6, width: 44, height: 18);
        var protoCap = AddVillage(wP, 0, 8, 8, population: 1500);
        var dSub1 = AddVillage(wP, 1, 11, 8, population: 400);
        var dSub2 = AddVillage(wP, 2, 8, 11, population: 400);
        var leagueCap = AddVillage(wP, 3, 30, 8, population: 1500);
        var lMem1 = AddVillage(wP, 4, 33, 8, population: 400);
        var lMem2 = AddVillage(wP, 5, 30, 11, population: 400);
        protoCap.CivicFocus = CivicFocus.Auto;
        leagueCap.CivicFocus = CivicFocus.Auto;

        var gP = PolityEconomy.EnsureGraph(wP);
        gP.Pacts.Add(new TributePact
        {
            Id = gP.NextPolityId++, OverlordCamp = protoCap.Id, SubordinateCamp = dSub1.Id,
            Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true, Form = TributeForm.StapleFood,
            AnnualBurdenShare = 0.08, Loyalty = 0.85, PatronCredibility = 0.85,
            DirectiveKind = (int)SubordinateDirective.FortifyPriority,
            FoundedDays = 0, LastUpdatedDays = wP.Days, NonAggressionUntilDays = wP.Days + 20000
        });
        gP.Pacts.Add(new TributePact
        {
            Id = gP.NextPolityId++, OverlordCamp = protoCap.Id, SubordinateCamp = dSub2.Id,
            Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true, Form = TributeForm.StapleFood,
            AnnualBurdenShare = 0.08, Loyalty = 0.85, PatronCredibility = 0.85,
            FoundedDays = 0, LastUpdatedDays = wP.Days, NonAggressionUntilDays = wP.Days + 20000
        });
        var lMembers = new List<int> { leagueCap.Id, lMem1.Id, lMem2.Id };
        lMembers.Sort();
        gP.Confederacies.Add(new Confederacy
        {
            Id = gP.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = leagueCap.Id,
            Members = lMembers, Cohesion = 0.75, SharedThreatMemory = 0.0, CrisisAidEnabled = true
        });
        for (int t = 0; t < 4; t++)
            CivicGovernance.Close(wP, new TurnRecord(), 20.0);

        Check(protoCap.LastEnvironmentalStratification > leagueCap.LastEnvironmentalStratification + 0.25,
            "DirectAnnexed proto-capital P_env exceeds peer Confederacy anchor by > +0.25 ("
            + protoCap.LastEnvironmentalStratification.ToString("F3") + " vs " + leagueCap.LastEnvironmentalStratification.ToString("F3") + ")");
        Check(protoCap.CivicStratification > leagueCap.CivicStratification + 0.15,
            "DirectAnnexed proto-capital realized P exceeds peer Confederacy anchor by > +0.15 ("
            + protoCap.CivicStratification.ToString("F3") + " vs " + leagueCap.CivicStratification.ToString("F3") + ")");

        // (c) Isolation when PolitiesEnabled == false: polity graph state has zero effect on M_env or P_env.
        var wIsoA = BuildWorld(colonization: false, polities: false, governance: false, players: 3, width: 32, height: 18);
        var wIsoB = BuildWorld(colonization: false, polities: false, governance: false, players: 3, width: 32, height: 18);
        var isoA0 = AddVillage(wIsoA, 0, 8, 8, population: 600);
        var isoA1 = AddVillage(wIsoA, 1, 11, 8, population: 1000);
        var isoB0 = AddVillage(wIsoB, 0, 8, 8, population: 600);
        var isoB1 = AddVillage(wIsoB, 1, 11, 8, population: 1000);
        UpsertIntel(wIsoA, isoA0, isoA1, milBand: 5, wealthBand: 4, predBand: 0);
        UpsertIntel(wIsoB, isoB0, isoB1, milBand: 5, wealthBand: 4, predBand: 0);
        wIsoB.Polities = new PolityGraph();
        wIsoB.Polities.Pacts.Add(new TributePact
        {
            Id = 1, OverlordCamp = isoB0.Id, SubordinateCamp = isoB1.Id,
            Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true, Form = TributeForm.StapleFood,
            DirectiveKind = (int)SubordinateDirective.FortifyPriority
        });
        Near(WarfareEconomy.EvaluateEnvironmentalMartialEthos(wIsoB, isoB0),
             WarfareEconomy.EvaluateEnvironmentalMartialEthos(wIsoA, isoA0),
             "PolitiesEnabled=false ignores polity graph in EvaluateEnvironmentalMartialEthos");
        CivicGovernance.Close(wIsoA, new TurnRecord(), 20.0);
        CivicGovernance.Close(wIsoB, new TurnRecord(), 20.0);
        Near(isoB0.LastEnvironmentalStratification, isoA0.LastEnvironmentalStratification,
             "PolitiesEnabled=false ignores polity graph in CivicGovernance.Close P_env");
    }

    // ---- 10. ImmigrationCulturalDilutionAndScalingChecks ----

    private static void ImmigrationCulturalDilutionAndScalingChecks()
    {
        void AddContact(WorldState w, Camp observer, Camp other)
            => ContactKnowledge.MemoryOf(w, observer.People).Upsert(other.Id, other.Player, other.Tile, w.Turn, ContactSource.Sighting);

        TurnRecord RunImm(WorldState w, out HashSet<int> excluded, PhaseExecution exec = null)
        {
            var rec = new TurnRecord { Turn = w.Turn };
            foreach (var c in w.Camps)
                rec.Demographics.Add(new DemographicReport { Camp = c.Id, StartingPopulation = c.Population, EndingPopulation = c.Population });
            excluded = Immigration.Resolve(w, rec, exec ?? new PhaseExecution(), new ResolutionMetrics());
            return rec;
        }

        WorldState MakeImmWorld(bool scaling, int players = 4, int width = 36, int height = 18, bool sharedFood = false)
        {
            var w = BuildWorld(colonization: false, polities: true, governance: true, players: players, width: width, height: height);
            w.Config.ImmigrationEnabled = true;
            w.Config.FissionEnabled = false;
            w.Config.SharedRelocationFoodEnabled = sharedFood;
            w.Config.Chalcolithic.ImmigrationScalingEnabled = scaling;
            w.Config.Neolithic.CohesionBandScale = 5000;
            return w;
        }

        void PrepRichDestination(Camp d)
        {
            d.WaterNeedsMetRatio = 1.0;
            d.PlantFood = 1e9;
            d.AnimalFood = 1e8;
            d.AquaticFood = 1e7;
            d.Inventory.Cloth = 1e8;
            d.Inventory.AnimalFabric = 0;
            d.Inventory.LightHousingUnits = 1e8;
            d.ImmigrationPolicy = ImmigrationPolicy.Open;
            d.RudimentaryExpectation = 0.5;
        }

        void PrepPoorSource(Camp s)
        {
            s.WaterNeedsMetRatio = 0.05;
            s.PlantFood = 1e9;
            s.AnimalFood = 1e8;
            s.AquaticFood = 1e7;
            s.Inventory.Cloth = 1e8;
            s.Inventory.AnimalFabric = 0;
            s.Inventory.LightHousingUnits = 1e8;
            s.RudimentaryExpectation = 0.5;
        }

        // (a) Opt-in isolation & config validation
        Check(!new ChalcolithicSettings().ImmigrationScalingEnabled, "default ChalcolithicSettings.ImmigrationScalingEnabled is false");
        var cfgJson = LoadConfigJson("ChalcolithicOpeningConfig.json");
        cfgJson.Validate(); checks++;
        Check(cfgJson.Chalcolithic.ImmigrationScalingEnabled, "ChalcolithicOpeningConfig.json enables ImmigrationScalingEnabled");
        Near(cfgJson.Chalcolithic.ImmigrationCulturalDilutionWeight, 1.0, "ImmigrationCulturalDilutionWeight default");
        Check(cfgJson.Chalcolithic.ImmigrationRiverRangeBonus == 4, "ImmigrationRiverRangeBonus default");
        Check(cfgJson.Chalcolithic.ImmigrationSailingRangeBonus == 6, "ImmigrationSailingRangeBonus default");
        Check(cfgJson.Chalcolithic.ImmigrationPolityRangeBonus == 4, "ImmigrationPolityRangeBonus default");
        Near(cfgJson.Chalcolithic.ImmigrationCorridorDistanceMultiplier, 0.5, "ImmigrationCorridorDistanceMultiplier default");
        Near(cfgJson.Chalcolithic.ImmigrationFissionBlockMinShare, 0.08, "ImmigrationFissionBlockMinShare default");

        foreach (Action mutate in new Action[]
        {
            () => { var c = LoadConfigJson("ChalcolithicOpeningConfig.json"); c.Chalcolithic.ImmigrationCulturalDilutionWeight = 1.1; c.Validate(); },
            () => { var c = LoadConfigJson("ChalcolithicOpeningConfig.json"); c.Chalcolithic.ImmigrationRiverRangeBonus = 13; c.Validate(); },
            () => { var c = LoadConfigJson("ChalcolithicOpeningConfig.json"); c.Chalcolithic.ImmigrationSailingRangeBonus = -1; c.Validate(); },
            () => { var c = LoadConfigJson("ChalcolithicOpeningConfig.json"); c.Chalcolithic.ImmigrationPolityRangeBonus = 13; c.Validate(); },
            () => { var c = LoadConfigJson("ChalcolithicOpeningConfig.json"); c.Chalcolithic.ImmigrationCorridorDistanceMultiplier = 0.0; c.Validate(); },
            () => { var c = LoadConfigJson("ChalcolithicOpeningConfig.json"); c.Chalcolithic.ImmigrationFissionBlockMinShare = 0.30; c.Validate(); },
            () => { var c = LoadConfigJson("ChalcolithicOpeningConfig.json"); c.Chalcolithic.GovernanceEnabled = false; c.Chalcolithic.ImmigrationCulturalDilutionWeight = 1.5; c.Validate(); }
        })
            ExpectThrows<ArgumentException>(mutate, "invalid Chalcolithic immigration setting rejected by Validate");

        // Disabled -> zero cultural dilution
        var wOff = MakeImmWorld(scaling: false, players: 2);
        var sOff = AddVillage(wOff, 0, 8, 8, population: 300);
        var dOff = AddVillage(wOff, 1, 10, 8, population: 300);
        PrepPoorSource(sOff); PrepRichDestination(dOff);
        sOff.CivicStratification = 0.85; sOff.CivicMartialEthos = 0.75;
        dOff.CivicStratification = -0.50; dOff.CivicMartialEthos = -0.40;
        AddContact(wOff, sOff, dOff);
        var rOff = RunImm(wOff, out _);
        Check(rOff.Migrations.Count == 1, "disabled-scaling fixture migrates");
        Near(dOff.CivicStratification, -0.50, "disabled scaling performs zero P dilution");
        Near(dOff.CivicMartialEthos, -0.40, "disabled scaling performs zero M dilution");

        // (b) Exact mass-weighted cultural dilution (multi-source simultaneous arrivals, C unchanged)
        var wDil = MakeImmWorld(scaling: true, players: 3);
        var s1 = AddVillage(wDil, 0, 8, 8, population: 300);
        var s2 = AddVillage(wDil, 1, 12, 8, population: 400);
        var dst = AddVillage(wDil, 2, 10, 8, population: 300);
        PrepPoorSource(s1); PrepPoorSource(s2); PrepRichDestination(dst);
        s1.CivicStratification = 0.80; s1.CivicMartialEthos = 0.70;
        s2.CivicStratification = -0.60; s2.CivicMartialEthos = -0.50;
        dst.CivicStratification = 0.00; dst.CivicMartialEthos = 0.00; dst.CivicComplexity = 0.60;
        AddContact(wDil, s1, dst); AddContact(wDil, s2, dst);
        double p0 = dst.CivicStratification, m0 = dst.CivicMartialEthos, c0 = dst.CivicComplexity;
        int nStay = dst.Population;
        var rDil = RunImm(wDil, out _);
        Check(rDil.Migrations.Count == 2, "both simultaneous sources arrive at dst");
        double expectedP = (nStay * p0 + rDil.Migrations.Sum(x => x.Migrants * x.SourceStratification)) / (nStay + rDil.Migrations.Sum(x => x.Migrants));
        double expectedM = (nStay * m0 + rDil.Migrations.Sum(x => x.Migrants * x.SourceMartialEthos)) / (nStay + rDil.Migrations.Sum(x => x.Migrants));
        Near(dst.CivicStratification, expectedP, "simultaneous multi-source P mass-weighted blend", 1e-12);
        Near(dst.CivicMartialEthos, expectedM, "simultaneous multi-source M mass-weighted blend", 1e-12);
        Near(dst.CivicComplexity, c0, "CivicComplexity C unchanged by immigration dilution", 1e-12);
        foreach (var rep in rDil.Migrations)
        {
            Near(rep.DestinationStratificationBefore, p0, "MigrationReport records DestinationStratificationBefore", 1e-12);
            Near(rep.DestinationStratificationAfter, expectedP, "MigrationReport records DestinationStratificationAfter", 1e-12);
            Near(rep.DestinationMartialEthosBefore, m0, "MigrationReport records DestinationMartialEthosBefore", 1e-12);
            Near(rep.DestinationMartialEthosAfter, expectedM, "MigrationReport records DestinationMartialEthosAfter", 1e-12);
        }

        // Multi-hop chain A -> B -> C uses frozen pre-commit (P_B, M_B) for C, not post-arrival B'
        var wChain = MakeImmWorld(scaling: true, players: 3, width: 32, height: 18);
        var cA = AddVillage(wChain, 0, 6, 8, population: 300);
        var cB = AddVillage(wChain, 1, 8, 8, population: 300);
        var cC = AddVillage(wChain, 2, 10, 8, population: 300);
        PrepPoorSource(cA); PrepRichDestination(cB); PrepRichDestination(cC);
        cB.WaterNeedsMetRatio = 0.35; // worse than C (1.0), better than A (0.05) -> A->B and B->C simultaneously
        cA.CivicStratification = 0.90; cA.CivicMartialEthos = 0.80;
        cB.CivicStratification = -0.20; cB.CivicMartialEthos = -0.10;
        cC.CivicStratification = 0.10; cC.CivicMartialEthos = 0.10;
        AddContact(wChain, cA, cB); AddContact(wChain, cB, cC);
        var rChain = RunImm(wChain, out _);
        var mAB = rChain.Migrations.FirstOrDefault(x => x.SourceCamp == cA.Id && x.DestinationCamp == cB.Id);
        var mBC = rChain.Migrations.FirstOrDefault(x => x.SourceCamp == cB.Id && x.DestinationCamp == cC.Id);
        Check(mAB != null && mBC != null, "multi-hop chain emits simultaneous A->B and B->C flows");
        Near(mBC.SourceStratification, -0.20, "multi-hop B->C uses frozen pre-commit P_B", 1e-12);
        Near(mBC.SourceMartialEthos, -0.10, "multi-hop B->C uses frozen pre-commit M_B", 1e-12);
        Near(cC.CivicStratification, (300 * 0.10 + mBC.Migrants * (-0.20)) / (300 + mBC.Migrants), "C diluted by frozen P_B", 1e-12);

        // (c) Sizing collapse fix (preferred == 0 picks largest ramp-consistent size instead of m == 4)
        WorldState BuildSizingFixture(bool scaling)
        {
            var w = MakeImmWorld(scaling: scaling, players: 2, width: 32, height: 18);
            w.Config.Neolithic.CohesionBandScale = 1500;
            var src = AddVillage(w, 0, 8, 8, population: 2500);
            var dest = AddVillage(w, 1, 11, 8, population: 2500);
            PrepPoorSource(src); PrepRichDestination(dest);
            src.WaterNeedsMetRatio = 0.78;
            src.RudimentaryExpectation = 1.0;
            dest.ImmigrationPolicy = ImmigrationPolicy.Neutral;
            dest.RudimentaryExpectation = 1.0;
            dest.Workforce = new PopulationLedger();
            double years = w.Config.TurnDays / w.Config.DaysPerYear;
            dest.Inventory.Cloth = 1.06
                * PhysicalDemography.BirthOnlyPersonYears(2500, w.Config.BaseBirthRate * PhysicalDemography.FertilityFactor(w, dest), years)
                * PhysicalDemography.ClothingPerPersonYear(w.Config);
            AddContact(w, src, dest);
            return w;
        }
        var wSzOn = BuildSizingFixture(true);
        var wSzOff = BuildSizingFixture(false);
        var rSzOn = RunImm(wSzOn, out _);
        var rSzOff = RunImm(wSzOff, out _);
        Check(rSzOn.Migrations.Count == 1 && rSzOff.Migrations.Count == 1, "sizing-collapse fixture emits flow in both modes");
        Check(rSzOff.Migrations[0].Migrants == 4, "legacy sizing collapses to m=4 when preferred==0 (got " + rSzOff.Migrations[0].Migrants + ")");
        Check(rSzOn.Migrations[0].Migrants >= 25 && rSzOn.Migrations[0].Migrants > rSzOff.Migrations[0].Migrants,
            "Chalcolithic sizing avoids m=4 collapse (on=" + rSzOn.Migrations[0].Migrants + " vs off=" + rSzOff.Migrations[0].Migrants + ")");

        // Fission-exclusion threshold: rejected intent & < min share flow do not exclude; >= min share flow excludes
        var wFiss = MakeImmWorld(scaling: true, players: 2, width: 32, height: 18);
        var fs = AddVillage(wFiss, 0, 8, 8, population: 600);
        var fd = AddVillage(wFiss, 1, 10, 8, population: 600);
        PrepPoorSource(fs); PrepRichDestination(fd);
        fs.WaterNeedsMetRatio = 0.90; // small utility gap -> small flow (< 8% default)
        AddContact(wFiss, fs, fd);
        var rFissLow = RunImm(wFiss, out var exclLow);
        Check(rFissLow.Migrations.Count == 1 && rFissLow.Migrations[0].Migrants < Math.Ceiling(600 * 0.08 - 1e-9),
            "low-share fixture emits flow strictly below 8% default threshold (count=" + rFissLow.Migrations.Count + ", m=" + (rFissLow.Migrations.Count > 0 ? rFissLow.Migrations[0].Migrants : 0) + ")");
        Check(!exclLow.Contains(fs.Id) && !exclLow.Contains(fd.Id), "flow below ImmigrationFissionBlockMinShare does not exclude camps from fission");
        // Verify a rejected intent does not exclude camps from fission
        var wFissRej = MakeImmWorld(scaling: true, players: 2, width: 32, height: 18);
        var frs = AddVillage(wFissRej, 0, 8, 8, population: 400);
        var frd = AddVillage(wFissRej, 1, 10, 8, population: 400);
        PrepPoorSource(frs); PrepRichDestination(frd);
        frd.WaterNeedsMetRatio = 0.10; // worse than source or near-equal so intent rejected
        frs.WaterNeedsMetRatio = 0.12;
        AddContact(wFissRej, frs, frd);
        var rFissRej = RunImm(wFissRej, out var exclRej);
        Check(rFissRej.Migrations.Count == 0 && !exclRej.Contains(frs.Id) && !exclRej.Contains(frd.Id),
            "rejected migration intent does not exclude camps from fission");
        // Now verify a >= 8% flow DOES exclude both source and destination
        var wFissBlk = MakeImmWorld(scaling: true, players: 2, width: 32, height: 18);
        var fsb = AddVillage(wFissBlk, 0, 8, 8, population: 400);
        var fdb = AddVillage(wFissBlk, 1, 10, 8, population: 400);
        PrepPoorSource(fsb); PrepRichDestination(fdb);
        AddContact(wFissBlk, fsb, fdb);
        var rFissBlk = RunImm(wFissBlk, out var exclBlk);
        Check(rFissBlk.Migrations.Count == 1 && rFissBlk.Migrations[0].Migrants >= 32, "substantial flow moves >= 8%");
        Check(exclBlk.Contains(fsb.Id) && exclBlk.Contains(fdb.Id), "flow >= ImmigrationFissionBlockMinShare excludes both source and destination from fission");

        // (d) Civic/sanitation construction forecast credit & AuditBounds soundness on a 4,000-person city
        var wCiv = MakeImmWorld(scaling: true, players: 2, width: 32, height: 18);
        wCiv.Config.Neolithic.CohesionBandScale = 500;
        var cs = AddVillage(wCiv, 0, 8, 8, population: 800);
        var cd = AddVillage(wCiv, 1, 11, 8, population: 4000);
        PrepPoorSource(cs); PrepRichDestination(cd);
        GrantCivic(wCiv, cd, complexity: 0.90, accounting: true, stewards: 180, stratification: -0.20);
        cd.CivicCapital = CivicGovernance.RequiredCivicCapital(wCiv, cd) * 0.85;
        cd.SanitationWaterRatio = 1.0;
        cd.Inventory.HousingMaterial = 4000;
        cd.Inventory.Wood = 4000;
        SetRole(cd, WorkforceRoles.Builder, 200);
        AddContact(wCiv, cs, cd);
        bool prevAudit = SocialRelocationForecastCache.AuditBounds;
        try
        {
            SocialRelocationForecastCache.AuditBounds = true;
            var rCiv = RunImm(wCiv, out _);
            Check(rCiv.Migrations.Count == 1 && rCiv.Migrations[0].Migrants >= 20,
                "4000-pop civic city with spare builders/materials passes AuditBounds and accepts meaningful inflow (m="
                + (rCiv.Migrations.Count > 0 ? rCiv.Migrations[0].Migrants : 0) + ")");
        }
        finally
        {
            SocialRelocationForecastCache.AuditBounds = prevAudit;
        }

        // (e) River, Sailing, and Polity corridor immigration reach (> ImmigrationRadius = 4)
        var wRiv = MakeImmWorld(scaling: true, players: 2, width: 36, height: 18);
        var rSrc = AddVillage(wRiv, 0, 6, 8, population: 300);
        var rDst = AddVillage(wRiv, 1, 13, 8, population: 300); // dist 7 (<= 4 + 4 = 8)
        PrepPoorSource(rSrc); PrepRichDestination(rDst);
        AddDualRiverChain(wRiv, 6, 8, 7);
        AddContact(wRiv, rSrc, rDst);
        var rRiv = RunImm(wRiv, out _);
        Check(rRiv.Migrations.Count == 1 && rRiv.Migrations[0].RiverCorridor, "same-basin river corridor enables distance-7 immigration");

        var wRivOff = MakeImmWorld(scaling: false, players: 2, width: 36, height: 18);
        var roSrc = AddVillage(wRivOff, 0, 6, 8, population: 300);
        var roDst = AddVillage(wRivOff, 1, 13, 8, population: 300);
        PrepPoorSource(roSrc); PrepRichDestination(roDst);
        AddDualRiverChain(wRivOff, 6, 8, 7);
        AddContact(wRivOff, roSrc, roDst);
        var rRivOff = RunImm(wRivOff, out _);
        Check(rRivOff.Migrations.Count == 0, "distance-7 river migration stays blocked when ImmigrationScalingEnabled=false");

        var wSea = MakeImmWorld(scaling: true, players: 2, width: 36, height: 18);
        var seaSrc = AddVillage(wSea, 0, 6, 8, population: 300, sailing: true);
        var seaDst = AddVillage(wSea, 1, 15, 8, population: 300, sailing: true); // dist 9 (<= 4 + 6 = 10)
        PrepPoorSource(seaSrc); PrepRichDestination(seaDst);
        MakeShallowsRow(wSea, 6, 15, 9);
        AddContact(wSea, seaSrc, seaDst);
        var rSea = RunImm(wSea, out _);
        Check(rSea.Migrations.Count == 1 && rSea.Migrations[0].SailingCorridor, "shared-sea Sailing corridor enables distance-9 immigration");

        var wNoSail = MakeImmWorld(scaling: true, players: 2, width: 36, height: 18);
        var nsSrc = AddVillage(wNoSail, 0, 6, 8, population: 300, sailing: false);
        var nsDst = AddVillage(wNoSail, 1, 15, 8, population: 300, sailing: false);
        PrepPoorSource(nsSrc); PrepRichDestination(nsDst);
        MakeShallowsRow(wNoSail, 6, 15, 9);
        AddContact(wNoSail, nsSrc, nsDst);
        var rNoSail = RunImm(wNoSail, out _);
        Check(rNoSail.Migrations.Count == 0, "distance-9 sea migration blocked without Sailing");

        var wPol = MakeImmWorld(scaling: true, players: 2, width: 36, height: 18);
        var polSrc = AddVillage(wPol, 0, 6, 8, population: 300);
        var polDst = AddVillage(wPol, 1, 13, 8, population: 300); // dist 7 (<= 4 + 4 = 8)
        PrepPoorSource(polSrc); PrepRichDestination(polDst);
        var gPol = PolityEconomy.EnsureGraph(wPol);
        var memPol = new List<int> { polSrc.Id, polDst.Id }; memPol.Sort();
        gPol.Confederacies.Add(new Confederacy { Id = gPol.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = memPol[0], Members = memPol, Cohesion = 0.80 });
        AddContact(wPol, polSrc, polDst);
        var rPol = RunImm(wPol, out _);
        Check(rPol.Migrations.Count == 1, "Confederacy link enables distance-7 immigration");

        // (f) Parallel vs scalar determinism and SaveCodec roundtrip exactness with SharedRelocationFood enabled
        WorldState MakeParWorld()
        {
            var w = MakeImmWorld(scaling: true, players: 4, width: 36, height: 18, sharedFood: true);
            var a = AddVillage(w, 0, 6, 8, population: 300);
            var b = AddVillage(w, 1, 12, 8, population: 400);
            var c = AddVillage(w, 2, 10, 8, population: 350);
            var d = AddVillage(w, 3, 20, 8, population: 300);
            PrepPoorSource(a); PrepPoorSource(b); PrepRichDestination(c); PrepRichDestination(d);
            a.CivicStratification = 0.75; a.CivicMartialEthos = 0.65;
            b.CivicStratification = -0.55; b.CivicMartialEthos = -0.45;
            c.CivicStratification = 0.0; c.CivicMartialEthos = 0.0;
            AddDualRiverChain(w, 6, 8, 14);
            AddContact(w, a, c); AddContact(w, b, c); AddContact(w, a, d);
            return w;
        }
        var wp1 = MakeParWorld();
        var wp4 = MakeParWorld();
        RunImm(wp1, out _, new PhaseExecution(1));
        RunImm(wp4, out _, new PhaseExecution(4, 64));
        string fp1 = SaveCodec.Fingerprint(wp1);
        string fp4 = SaveCodec.Fingerprint(wp4);
        Check(fp1 == fp4, "Chalcolithic immigration is bit-exact across PhaseExecution(1) vs PhaseExecution(4, 64)");
        byte[] saved = SaveCodec.Save(wp1);
        var loaded = SaveCodec.Load(saved);
        Check(SaveCodec.Fingerprint(loaded) == fp1, "SaveCodec roundtrip preserves cultural-dilution migration state bit-exactly");
    }
}
