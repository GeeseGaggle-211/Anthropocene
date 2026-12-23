using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Anthropocene.Simulation;

// Deterministic verification suite (#85, --chalcolithic-a-only) for Chalcolithic Slice A
// (Docs/ChalcolithicSliceAContract.md §9.1): opt-in bit-exactness, config/profile validation,
// CopperWorking unlock & diffusion, conserved metallurgy & recasting, SmoothCalendar dt-invariance,
// arid wood fuel pressure, targeted productivity with zero farm/herd inflation, hybrid toolkits,
// fixed smelter fission/move/save roundtrip, Player 0 trade & corridors, bounded multi-hop hub
// arbitrage, distant copper expeditions & mining-outpost fission, and determinism/parallel invariance.
internal static class ChalcolithicSliceAChecks
{
    private static int checks;

    private static void Check(bool ok, string why)
    {
        checks++;
        if (!ok) throw new Exception("ChalcolithicSliceA: " + why);
    }

    private static void Near(double a, double b, string why, double tol = 1e-9)
        => Check(!double.IsNaN(a) && !double.IsInfinity(a) && Math.Abs(a - b) <= tol * Math.Max(1.0, Math.Abs(b)),
            why + " (" + a.ToString("R") + " vs " + b.ToString("R") + ")");

    private static void ExpectThrows<TException>(Action action, string why) where TException : Exception
    {
        checks++;
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }
        throw new Exception("ChalcolithicSliceA: expected " + typeof(TException).Name + " — " + why);
    }

    public static int Run()
    {
        checks = 0;
        LegacyOptInBitExactness();
        ConfigAndProfileValidation();
        CopperWorkingUnlockAndDiffusion();
        MetallurgyConservationAndRecasting();
        SmoothCalendarDtInvariance();
        AridWoodFuelPressure();
        TargetedProductivityAndZeroFarmInflation();
        HybridToolkitPersistence();
        FixedSmelterFissionMoveAndSaveRoundtrip();
        PlayerZeroTradeAndCorridors();
        BoundedMultiHopHubArbitrage();
        DistantCopperExpeditionAndMiningFission();
        DeterminismAndParallelInvariance();
        Console.WriteLine("PASS: " + checks + " Chalcolithic Slice A assertions");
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

    private static WorldState BuildWorld(
        bool chalcolithic,
        int players = 1,
        int width = 24,
        int height = 16,
        bool withResources = true,
        bool expeditions = false,
        bool trade = false,
        bool physicalDemography = false)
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
        cfg.FissionEnabled = false;
        cfg.ImmigrationEnabled = false;
        cfg.TradeEnabled = trade;
        cfg.TradeFoodEnabled = true;
        cfg.TradeFoodSafeOnly = false;
        cfg.TradeRange = 6;
        cfg.TradeRequisitionsPerCamp = 3;
        cfg.TradeListLength = 3;
        cfg.ContactExpiryTurns = 50;
        cfg.EconomicAllocation = EconomicAllocationStrategy.DemandControl;
        cfg.DemographicModel = physicalDemography ? DemographicModel.PhysicalMortalityV1 : DemographicModel.LegacyQoLNetGrowth;
        cfg.QoLMortalityEnabled = false;
        cfg.Neolithic.SpecialistScaleMaxBonus = 0;
        cfg.Kilns = new KilnSettings();
        cfg.Preservation = new FoodPreservationSettings();
        cfg.Expeditions = expeditions ? new ExpeditionSettings() : null;
        cfg.Chalcolithic = chalcolithic ? new ChalcolithicSettings { Enabled = true } : null;

        var w = new WorldState
        {
            Seed = 313,
            Turn = 3,
            Days = 1000,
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
                Food = 600,
                PotentialFood = 6000,
                Freshwater = 120,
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
                    AccessibleFreshwater = 120,
                    MaxFood = 600,
                    MaxPotentialFood = 6000,
                    MaxFreshwater = 120,
                    FoodRecoveryPerDay = 0.008f,
                    BiomassRecoveryPerDay = 0.008f,
                    WaterRecoveryPerDay = 0.05f,
                    Habitat = 0.7f
                };
            }
            w.Tiles[i] = t;
        }

        if (withResources)
        {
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
        }

        return w;
    }

    private static Camp AddNeolithicVillage(
        WorldState w,
        int player,
        int x,
        int y,
        int population = 80,
        bool copperWorking = true,
        bool kilnFiring = true)
    {
        var camp = new Camp
        {
            Id = w.NextId++,
            Player = player,
            Tile = w.Map.At(x, y),
            Population = population,
            IsVillage = true,
            StationaryTurns = 4,
            StationaryYears = 80,
            PlantFood = 20000,
            AnimalFood = 4000,
            RudimentaryExpectation = 0.5,
            FoodNeedsMetRatio = 1.0,
            WaterNeedsMetRatio = 1.0,
            QoL = 0.65,
            EconomyAutomationTurns = -1
        };
        w.Camps.Add(camp);
        Ownership.Bind(w);
        camp.Technology = Technology.Cultivation;
        camp.Technologies[(int)Technology.Cultivation] = true;
        camp.People.Progression.Era = Era.Neolithic;
        camp.People.Policy = new PolicyState();
        foreach (string tech in NeolithicTech.FirstTier)
            if (!camp.People.NeolithicTechnologies.Contains(tech))
                camp.People.NeolithicTechnologies.Add(tech);
        if (kilnFiring && !camp.People.NeolithicTechnologies.Contains(NeolithicTech.KilnFiring))
            camp.People.NeolithicTechnologies.Add(NeolithicTech.KilnFiring);
        if (copperWorking && !camp.People.NeolithicTechnologies.Contains(NeolithicTech.CopperWorking))
            camp.People.NeolithicTechnologies.Add(NeolithicTech.CopperWorking);
        ContactKnowledge.MemoryOf(w, camp.People);
        return camp;
    }

    private static void AddCopperBody(
        WorldState w,
        int tile,
        long bodyId,
        double quantity = 50000,
        ushort parts = 2500,
        BurialDepth burial = BurialDepth.Surface,
        ushort exposure = 10000)
    {
        var body = new DepositBody
        {
            Id = bodyId,
            Profile = 1,
            OriginTile = tile,
            InitialQuantity = quantity,
            Quantity = quantity,
            Shape = DepositShape.Lens,
            Concentration = MineralConcentration.Deposit,
            Components = new[] { new DepositComponent(MaterialId.Copper, parts) },
            Sites = new[]
            {
                new DepositSite
                {
                    Tile = tile,
                    Share = 10000,
                    Exposure = exposure,
                    Burial = burial,
                    Setting = MarineSetting.Land
                }
            }
        };
        var list = w.Resources.Bodies != null ? w.Resources.Bodies.ToList() : new List<DepositBody>();
        list.Add(body);
        w.Resources.Bodies = list.ToArray();
        w.MaterialIndex = null;
    }

    private static void Remember(WorldState w, Camp observer, Camp other)
        => ContactKnowledge.MemoryOf(w, observer.People).Upsert(other.Id, other.Player, other.Tile, w.Turn, ContactSource.Sighting);

    private static double WorldCopperMass(WorldState w)
    {
        var ch = w.Config.Chalcolithic;
        return w.Camps.Sum(c =>
            c.Inventory.CopperOre / ch.OrePerIngot
            + c.Inventory.CopperIngots
            + c.Inventory.CopperTools * ch.IngotsPerCopperTool);
    }

    private static double ProduceDirect(
        WorldState w,
        Camp c,
        CraftGood good,
        double demand,
        TurnRecord r,
        string role,
        ToolCoverageBudget coverage = null,
        ProductionOrder order = null,
        double workerIntervals = 10000)
    {
        var recipe = NeolithicProduction.Recipes(w.Config).Single(x => x.Good == good);
        double intervals = r.Duration / w.Config.BaseDays;
        double equipment = 100000;
        return NeolithicProduction.Produce(w, c, recipe, role, workerIntervals, intervals, demand, ref equipment, r, coverage, order: order);
    }

    private static void SettleAll(WorldState w, TradePlan plan, TurnRecord record)
    {
        var s = Trade.Settle(w, plan, record);
        Trade.SettleAfterProduction(w, s);
        Trade.Finish(w, s, record);
    }

    // ---- 1. LegacyOptInBitExactness ----

    private static void LegacyOptInBitExactness()
    {
        WorldState MakeFixture(bool withDisabledObject)
        {
            var w = BuildWorld(false, players: 2, withResources: true, expeditions: true, trade: true);
            if (withDisabledObject) w.Config.Chalcolithic = new ChalcolithicSettings { Enabled = false };
            var human = AddNeolithicVillage(w, 0, 5, 6, population: 60, copperWorking: true, kilnFiring: true);
            var ai = AddNeolithicVillage(w, 1, 7, 6, population: 60, copperWorking: true, kilnFiring: true);
            human.Inventory.Cloth = 300;
            human.Inventory.Stone = 50;
            human.Inventory.Clay = 50;
            human.Inventory.Wood = 50;
            ai.Inventory.HousingMaterial = 60;
            ai.Inventory.Stone = 50;
            ai.Inventory.Clay = 50;
            ai.Inventory.Wood = 50;
            Remember(w, human, ai);
            Remember(w, ai, human);

            w.Resources.Stone[human.Tile] = 200;
            w.Resources.Clay[human.Tile] = 200;
            w.Resources.Wood[human.Tile] = 400;
            int localCopper = w.Map.At(6, 6);
            int distantCopper = w.Map.At(9, 6);
            AddCopperBody(w, localCopper, 1);
            AddCopperBody(w, distantCopper, 2);
            w.MaterialKnowledge.Add(new MaterialKnowledge
            {
                Society = human.SocietyId,
                Tile = distantCopper,
                Source = "body:2:" + (int)MaterialId.Copper,
                Material = MaterialId.Copper,
                DiscoveredDays = w.Days,
                SurveyedDays = w.Days,
                ObservedBand = 4
            });
            w.MaterialIndex = null;
            return w;
        }

        var wNull = MakeFixture(false);
        var wOff = MakeFixture(true);

        Check(!CopperEconomy.Enabled(wNull.Config) && !CopperEconomy.Enabled(wOff.Config),
            "null and Enabled=false both disable CopperEconomy");
        Check(!CopperEconomy.PlayerZeroTradeEnabled(wNull.Config) && !CopperEconomy.PlayerZeroTradeEnabled(wOff.Config),
            "PlayerZeroTradeEnabled is false when Chalcolithic is null or Enabled=false");

        var recipesNull = NeolithicProduction.Recipes(wNull.Config).Select(r => r.Good).ToArray();
        var recipesOff = NeolithicProduction.Recipes(wOff.Config).Select(r => r.Good).ToArray();
        Check(recipesNull.SequenceEqual(recipesOff), "null and Enabled=false produce identical recipe lists");
        Check(!recipesNull.Contains(CraftGood.SmelterConstruction)
            && !recipesNull.Contains(CraftGood.CopperSmelting)
            && !recipesNull.Contains(CraftGood.CopperTools),
            "disabled recipes exclude all copper metallurgy recipes");

        Check(!MaterialEconomy.ActiveMaterials(wNull.Config).Contains(MaterialId.Copper)
            && !MaterialEconomy.ActiveMaterials(wOff.Config).Contains(MaterialId.Copper),
            "ActiveMaterials excludes Copper when disabled");
        Check(!MaterialEconomy.KnownSources(wNull, wNull.Camps[0], wNull.Days).Any(s => s.Material == MaterialId.Copper)
            && !MaterialEconomy.KnownSources(wOff, wOff.Camps[0], wOff.Days).Any(s => s.Material == MaterialId.Copper),
            "KnownSources excludes local Copper when disabled");

        Check(!Trade.Eligible(wNull, wNull.Camps[0]) && !Trade.Eligible(wOff, wOff.Camps[0]),
            "Trade.Eligible(human) remains false when Chalcolithic is disabled");

        var sitesNull = ExpeditionEconomy.LegalSites(wNull, wNull.Camps[0]);
        var sitesOff = ExpeditionEconomy.LegalSites(wOff, wOff.Camps[0]);
        Check(!sitesNull.Any(s => s.Material == MaterialId.Copper)
            && !sitesOff.Any(s => s.Material == MaterialId.Copper),
            "LegalSites excludes Copper when Chalcolithic is disabled");

        var builder = new AgentObservationBuilder();
        var obsNull = builder.Build(wNull, 0);
        var obsOff = builder.Build(wOff, 0);
        string jsonNull = ObservationContract.Serialize(obsNull, wNull.Camps[0].Mandate);
        string jsonOff = ObservationContract.Serialize(obsOff, wOff.Camps[0].Mandate);
        var dtoNull = ObservationContract.Deserialize(jsonNull);
        Check(AgentObservation.SchemaVersion == 32 && dtoNull.Schema == 32,
            "AgentObservation.SchemaVersion remains 32");
        Check(jsonNull == jsonOff, "null and Enabled=false serialize bit-identical observations");
        Check(dtoNull.Settlements[0].SmelterCapacity == 0 && dtoNull.Settlements[0].CopperMastery == 0
            && dtoNull.Settlements[0].OwnTrades.Length == 0,
            "disabled observation reports zero smelter capacity, mastery, and own trades");

        var resolver = new TurnResolver(new PhaseExecution(1));
        for (int turn = 0; turn < 2; turn++)
        {
            var rNull = resolver.Resolve(wNull, new Dictionary<int, List<Order>>());
            var rOff = resolver.Resolve(wOff, new Dictionary<int, List<Order>>());
            Check(rNull.Production.Count == rOff.Production.Count
                && rNull.Trades.Count == rOff.Trades.Count
                && rNull.Trades.All(t => t.Requester != wNull.Camps[0].Id && t.Responder != wNull.Camps[0].Id),
                "disabled turn resolution keeps receipts identical and excludes human from trade");
        }
        wOff.Config.Chalcolithic = null;
        Check(SaveCodec.Fingerprint(wNull) == SaveCodec.Fingerprint(wOff),
            "world with Enabled=false produces bit-exact authoritative state to world with Chalcolithic==null");
    }

    // ---- 2. ConfigAndProfileValidation ----

    private static void ConfigAndProfileValidation()
    {
        string chalcoPath = FindResourceFile("ChalcolithicOpeningConfig.json");
        string openingPath = FindResourceFile("OpeningConfig.json");
        string chalcoText = File.ReadAllText(chalcoPath);
        string openingText = File.ReadAllText(openingPath);

        Check(Regex.IsMatch(chalcoText, "\"Chalcolithic\"\\s*:\\s*\\{")
            && Regex.IsMatch(chalcoText, "\"Preservation\"\\s*:\\s*\\{")
            && Regex.IsMatch(chalcoText, "\"Kilns\"\\s*:\\s*\\{"),
            "ChalcolithicOpeningConfig.json matches OpeningGame regex guards for Chalcolithic, Preservation, and Kilns");
        Check(!Regex.IsMatch(openingText, "\"Chalcolithic\"\\s*:\\s*\\{"),
            "OpeningConfig.json omits Chalcolithic block so JsonUtility guard keeps it null");

        var options = new JsonSerializerOptions { IncludeFields = true };
        var cfg = JsonSerializer.Deserialize<SimulationConfig>(chalcoText, options);
        Check(cfg != null, "ChalcolithicOpeningConfig.json deserializes cleanly");
        cfg.Validate(); checks++;

        Check(cfg.NeolithicSailingEnabled, "ChalcolithicOpeningConfig enables NeolithicSailingEnabled");
        Check(cfg.Preservation != null && cfg.Preservation.StorageMultiplier == 2
            && Math.Abs(cfg.Preservation.DistancePenaltyReduction - 0.5) < 1e-12
            && Math.Abs(cfg.Preservation.PotsPerResident - 0.1) < 1e-12,
            "ChalcolithicOpeningConfig enables Preservation block");
        Check(cfg.Kilns != null, "ChalcolithicOpeningConfig enables Kilns");
        Check(cfg.Expeditions != null, "ChalcolithicOpeningConfig enables Expeditions");
        Check(cfg.SmoothCalendar != null, "ChalcolithicOpeningConfig enables SmoothCalendar");
        Check(cfg.Civic != null && cfg.Civic.Enabled && cfg.Civic.SanitationEnabled && cfg.Civic.CooperativeInstitutionsEnabled,
            "ChalcolithicOpeningConfig enables Civic with Sanitation and Cooperation");
        Check(cfg.Chalcolithic != null && cfg.Chalcolithic.Enabled
            && CopperEconomy.Enabled(cfg) && CopperEconomy.PlayerZeroTradeEnabled(cfg),
            "ChalcolithicOpeningConfig enables Chalcolithic and Player 0 trade parity");

        var ch = cfg.Chalcolithic;
        Near(ch.DiscoveryThreshold, 400.0, "profile DiscoveryThreshold");
        Near(ch.OrePerIngot, 2.0, "profile OrePerIngot");
        Near(ch.WoodFuelPerIngot, 6.0, "profile WoodFuelPerIngot");
        Near(ch.OutputsPerCopperToolBase, 12.0, "profile OutputsPerCopperToolBase");
        Near(ch.ArsenicalHardeningBonus, 0.50, "profile ArsenicalHardeningBonus");
        Near(ch.RecastRecoveryFraction, 0.85, "profile RecastRecoveryFraction");
        Near(ch.CopperBuilderMultiplier, 2.0, "profile CopperBuilderMultiplier");
        Near(ch.CopperCraftMultiplier, 1.35, "profile CopperCraftMultiplier");
        Near(ch.CopperWoodcuttingMultiplier, 1.60, "profile CopperWoodcuttingMultiplier");
        Near(ch.CopperFishingMultiplier, 1.25, "profile CopperFishingMultiplier");
        Near(ch.CopperForestClearingReduction, 0.60, "profile CopperForestClearingReduction");
        Check(ch.RelayArbitrageEnabled && ch.RelayMaxHops == 2 && ch.MiningOutpostFissionRadius == 6,
            "profile relay and mining-outpost levers match §2.2");

        Check(!new ChalcolithicSettings().Enabled,
            "default ChalcolithicSettings.Enabled is false to guard against accidental JsonUtility instantiation");

        Action<ChalcolithicSettings>[] invalidMutations =
        {
            s => s.DiscoveryThreshold = 0,
            s => s.OrePerIngot = -1,
            s => s.WoodFuelPerIngot = double.NaN,
            s => s.SmelterHalfLifeYears = double.PositiveInfinity,
            s => s.DiscoveryCraftWeight = -0.1,
            s => s.KilnFiringDiffusionMultiplier = 0.9,
            s => s.ArsenicalHardeningBonus = 2.1,
            s => s.RecastRecoveryFraction = 1.0,
            s => s.RecastRecoveryFraction = -0.05,
            s => s.CopperBuilderMultiplier = 0.9,
            s => s.CopperBuilderMultiplier = 4.5,
            s => s.CopperCraftMultiplier = 3.5,
            s => s.CopperWoodcuttingMultiplier = 4.5,
            s => s.CopperForestClearingReduction = 0.96,
            s => s.MaxTargetCopperTools = 1.5,
            s => s.WoodFuelSafetyReserveFraction = 1.1,
            s => s.RiverTransportCostMultiplier = 0,
            s => s.SailingTransportCostMultiplier = 1.2,
            s => s.RelayBuyFactor = 0.95,
            s => s.RelayHopDecay = 0.5,
            s => s.RelayHopDecay = 1.0,
            s => s.ExportReservationDiscount = 0.96,
            s => s.MiningOutpostSiteBonus = 0.26,
            s => s.ContactDiffusionRange = 0,
            s => s.ContactDiffusionMaxPartners = 17,
            s => s.RelayMaxHops = 5,
            s => s.MiningOutpostFissionRadius = 9,
            s => { s.RelayArbitrageEnabled = true; s.RelayBuyFactor = 1.1; s.RelayHopDecay = 0.8; s.RelayMaxHops = 3; s.ExportReservationDiscount = 0.75; }
        };
        for (int i = 0; i < invalidMutations.Length; i++)
        {
            var badCfg = new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true } };
            invalidMutations[i](badCfg.Chalcolithic);
            ExpectThrows<ArgumentException>(() => badCfg.Validate(), "invalid ChalcolithicSettings case " + i + " rejected");
        }

        // Cross-field Lyapunov inequality only applies when RelayArbitrageEnabled is true.
        var noRelayCfg = new SimulationConfig
        {
            Chalcolithic = new ChalcolithicSettings
            {
                Enabled = true,
                RelayArbitrageEnabled = false,
                RelayBuyFactor = 1.1,
                RelayHopDecay = 0.8,
                RelayMaxHops = 3,
                ExportReservationDiscount = 0.75
            }
        };
        noRelayCfg.Validate(); checks++;
    }

    // ---- 3. CopperWorkingUnlockAndDiffusion ----

    private static void CopperWorkingUnlockAndDiffusion()
    {
        // (a) Domestic discovery: requires KilnFiring, succeeds with ZERO copper on map, enables Discoverable + Prospect.
        var w = BuildWorld(true, players: 1, withResources: true, expeditions: true, trade: false);
        var c = AddNeolithicVillage(w, 0, 8, 8, population: 60, copperWorking: false, kilnFiring: false);
        c.Inventory.Stone = 500;
        c.Inventory.Clay = 500;
        c.Inventory.Wood = 500;
        c.Inventory.HandTools = 200;
        Check(w.Resources.Bodies.Length == 0, "fixture has zero copper bodies on map");
        Check(!ResourceCatalog.Discoverable(MaterialId.Copper, new HashSet<string>(c.People.NeolithicTechnologies)),
            "Copper is not discoverable before CopperWorking");

        var rec = new TurnRecord { StartDays = w.Days, Duration = w.Config.TurnDays };
        ProduceDirect(w, c, CraftGood.Tools, 20, rec, WorkforceRoles.Toolmaker);
        Check(!c.People.CraftExperience.ContainsKey(NeolithicTech.CopperWorking),
            "toolmaking without KilnFiring grants zero CopperWorking practice");

        c.People.NeolithicTechnologies.Add(NeolithicTech.KilnFiring);
        KilnEconomy.Commit(w, c, 10.0, w.Days);
        ProduceDirect(w, c, CraftGood.KilnPots, 10, rec, WorkforceRoles.Potter);
        c.People.CraftExperience.TryGetValue(NeolithicTech.CopperWorking, out double expAfterKiln);
        Check(expAfterKiln > 0, "KilnPots by Potter after KilnFiring credits CopperWorking practice");

        ProduceDirect(w, c, CraftGood.Tools, 20, rec, WorkforceRoles.Toolmaker);
        double expAfterTools = c.People.CraftExperience[NeolithicTech.CopperWorking];
        Check(expAfterTools > expAfterKiln, "Tools by Toolmaker after KilnFiring credits CopperWorking practice");

        // Prospecting practice credit (capped per turn at DiscoveryProspectCapPerTurn).
        c.EconomyAutomationTurns = 0;
        c.CraftingPriorities = new CraftingPriorities { HandTools = 0, Tools = 0, Pots = 0, Cloth = 0, FarmTools = 0, Housing = 0 };
        var hunter = new Hunter { Id = w.NextId++, Player = 0, SourceCamp = c.Id, SocietyId = c.SocietyId, Tile = w.Map.At(11, 8), Population = 10, CarriedFood = 5000 };
        w.Hunters.Add(hunter);
        var prospectOrders = new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, hunter.Id) } };
        var pRec = new TurnResolver(new PhaseExecution(1)).Resolve(w, prospectOrders);
        double expAfterProspect = c.People.CraftExperience[NeolithicTech.CopperWorking];
        Check(expAfterProspect > expAfterTools && expAfterProspect - expAfterTools <= w.Config.Chalcolithic.DiscoveryProspectCapPerTurn + 1e-9,
            "active Prospecting after KilnFiring credits CopperWorking up to DiscoveryProspectCapPerTurn");

        // Cross DiscoveryThreshold with ZERO copper on the map.
        c.People.CraftExperience[NeolithicTech.CopperWorking] = w.Config.Chalcolithic.DiscoveryThreshold;
        var closeRec = new TurnRecord { StartDays = w.Days, Duration = w.Config.TurnDays };
        CopperEconomy.Close(w, closeRec, 20.0);
        Check(c.People.HasTech(NeolithicTech.CopperWorking),
            "CopperWorking unlocks domestically with zero copper ore on the map");
        Check(ResourceCatalog.Discoverable(MaterialId.Copper, new HashSet<string>(c.People.NeolithicTechnologies)),
            "CopperWorking immediately enables ResourceCatalog.Discoverable(MaterialId.Copper)");

        // Exposed non-deep copper is discovered via Prospect, while Deep copper remains hidden.
        int exposedTile = w.Map.At(11, 8);
        int deepTile = w.Map.At(12, 8);
        AddCopperBody(w, exposedTile, 10, burial: BurialDepth.Surface, exposure: 10000);
        AddCopperBody(w, deepTile, 11, burial: BurialDepth.Deep, exposure: 10000);
        new TurnResolver(new PhaseExecution(1)).Resolve(w, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.Prospect, hunter.Id) }
        });
        Check(w.MaterialKnowledge.Any(k => k.Society == c.SocietyId && k.Tile == exposedTile && k.ResolvedMaterial == MaterialId.Copper && k.ObservedBand > 0),
            "Hunter Prospect discovers exposed non-deep copper after CopperWorking unlock");
        Check(!w.MaterialKnowledge.Any(k => k.Society == c.SocietyId && k.Tile == deepTile && k.ResolvedMaterial == MaterialId.Copper),
            "Hunter Prospect does not discover deep copper");

        // (b) Trade diffusion & passive contact diffusion without KilnFiring, scaling linearly with horizonYears.
        WorldState MakeDiffusionWorld(bool receiverHasKiln)
        {
            var dw = BuildWorld(true, players: 2, withResources: true, expeditions: false, trade: true);
            var a = AddNeolithicVillage(dw, 0, 6, 8, population: 60, copperWorking: true, kilnFiring: true);
            var b = AddNeolithicVillage(dw, 1, 9, 8, population: 60, copperWorking: false, kilnFiring: receiverHasKiln);
            Remember(dw, b, a);
            Remember(dw, a, b);
            return dw;
        }

        var d10 = MakeDiffusionWorld(false);
        var d20 = MakeDiffusionWorld(false);
        var d20Kiln = MakeDiffusionWorld(true);
        CopperEconomy.Close(d10, new TurnRecord(), 10.0);
        CopperEconomy.Close(d20, new TurnRecord(), 20.0);
        CopperEconomy.Close(d20Kiln, new TurnRecord(), 20.0);
        double c10 = d10.Camps[1].People.CraftExperience[NeolithicTech.CopperWorking];
        double c20 = d20.Camps[1].People.CraftExperience[NeolithicTech.CopperWorking];
        double c20Kiln = d20Kiln.Camps[1].People.CraftExperience[NeolithicTech.CopperWorking];
        Near(c10, 10.0 * d10.Config.Chalcolithic.ContactDiffusionPerYear, "10-year passive contact diffusion without KilnFiring");
        Near(c20, 2.0 * c10, "passive contact diffusion scales linearly with physical horizonYears");
        Near(c20Kiln, c20 * d20Kiln.Config.Chalcolithic.KilnFiringDiffusionMultiplier,
            "KilnFiring multiplies diffusion absorption by KilnFiringDiffusionMultiplier");

        // Direct copper trade diffusion unlocks CopperWorking without KilnFiring.
        var dwTrade = MakeDiffusionWorld(false);
        var sender = dwTrade.Camps[0];
        var receiver = dwTrade.Camps[1];
        Check(!receiver.People.HasTech(NeolithicTech.KilnFiring) && !receiver.People.HasTech(NeolithicTech.CopperWorking),
            "diffusion receiver starts without KilnFiring or CopperWorking");
        var copperTrade = new TradeRecord
        {
            Turn = dwTrade.Turn,
            Requester = receiver.Id,
            Responder = sender.Id,
            Want = TradeGood.CopperTools,
            Give = TradeGood.Cloth,
            WantQuantity = 2,
            GiveQuantity = 10,
            Delivered = 1.0,
            GiveDelivered = 1.0
        };
        CopperEconomy.RecordTradeDiffusion(dwTrade, receiver.People, sender.People, copperTrade, 5.0);
        Near(receiver.People.CraftExperience[NeolithicTech.CopperWorking], dwTrade.Config.Chalcolithic.CopperTradeDiffusionBase,
            "direct copper trade credits CopperTradeDiffusionBase without KilnFiring");
        for (int k = 0; k < 3; k++)
            CopperEconomy.RecordTradeDiffusion(dwTrade, receiver.People, sender.People, copperTrade, 5.0);
        CopperEconomy.Close(dwTrade, new TurnRecord(), 20.0);
        Check(receiver.People.HasTech(NeolithicTech.CopperWorking) && !receiver.People.HasTech(NeolithicTech.KilnFiring),
            "copper trade and contact diffusion unlock CopperWorking without requiring KilnFiring");
    }

    // ---- 4. MetallurgyConservationAndRecasting ----

    private static void MetallurgyConservationAndRecasting()
    {
        var w = BuildWorld(true, players: 1, withResources: true, expeditions: false, trade: false);
        var c = AddNeolithicVillage(w, 0, 8, 8, population: 80, copperWorking: true, kilnFiring: true);
        var ch = w.Config.Chalcolithic;
        AddCopperBody(w, c.Tile, 1, quantity: 50000, parts: 2500);
        c.Inventory.Wood = 500;
        c.Inventory.HousingMaterial = 100;
        c.PlantFood = 10000;
        c.Inventory.HandTools = 0;
        c.Inventory.Tools = 0;
        c.Inventory.CopperOre = 0;
        c.Inventory.CopperIngots = 0;
        c.Inventory.CopperTools = 0;

        // Step 1: Local Extract CopperOre.
        var sources = MaterialEconomy.KnownSources(w, c, w.Days);
        var copperSource = sources.Single(s => s.Material == MaterialId.Copper);
        double oreBeforeSource = copperSource.Available;
        double mass0 = WorldCopperMass(w);
        var extractRec = new TurnRecord { StartDays = w.Days, Duration = w.Config.TurnDays };
        MaterialEconomy.Extract(w, c, copperSource, WorkforceRoles.Stonecutter, 100, 40.0, w.Days, extractRec);
        double extracted = c.Inventory.CopperOre;
        Near(extracted, 40.0, "local copper extraction delivers requested CopperOre");
        var sourceState = MaterialEconomy.SourceState(w, copperSource.Id);
        Near(oreBeforeSource - sourceState.Remaining * copperSource.Share, extracted, "finite copper source debited exactly");
        Near(WorldCopperMass(w) - mass0, extracted / ch.OrePerIngot, "extraction adds exact ingot-equivalent mass");

        // Step 2: Build fixed SmelterSite.
        double massBeforeSmelter = WorldCopperMass(w);
        double hmBefore = c.Inventory.HousingMaterial;
        IReadOnlyDictionary<CraftGood, double> buildCeilings = new Dictionary<CraftGood, double> { [CraftGood.SmelterConstruction] = 2.0 };
        var buildOrder = new ProductionOrder(new[] { CraftGood.SmelterConstruction }, buildCeilings);
        buildOrder.SmelterConstruction = 2.0;
        var buildRec = new TurnRecord { StartDays = w.Days, Duration = w.Config.TurnDays };
        // Give temporary stone hand tools for builder equipment so smelter builds cleanly without touching copper.
        c.Inventory.HandTools = 20;
        ProduceDirect(w, c, CraftGood.SmelterConstruction, 2.0, buildRec, WorkforceRoles.Builder, order: buildOrder);
        double smelterBuilt = buildRec.Production.Where(p => p.Good == CraftGood.SmelterConstruction).Sum(p => p.Output);
        Near(smelterBuilt, 2.0, "SmelterConstruction builds requested smelter capacity");
        Near(hmBefore - c.Inventory.HousingMaterial, smelterBuilt * ch.SmelterHousingMaterials, "smelter charges exact HousingMaterial");
        CopperEconomy.CommitSmelter(w, c, smelterBuilt, w.Days);
        Near(CopperEconomy.SmelterCapacity(w, c, w.Days), 2.0, "committed smelter capacity matches built amount");
        Near(WorldCopperMass(w), massBeforeSmelter, "smelter build preserves copper mass");
        c.Inventory.HandTools = 0;

        // Step 3: Smelt CopperIngots.
        double massBeforeSmelt = WorldCopperMass(w);
        double woodBefore = c.Inventory.Wood;
        var smeltRec = new TurnRecord { StartDays = w.Days, Duration = w.Config.TurnDays };
        ProduceDirect(w, c, CraftGood.CopperSmelting, 10.0, smeltRec, WorkforceRoles.Toolmaker);
        var smeltReceipt = smeltRec.Production.Single(p => p.Good == CraftGood.CopperSmelting);
        Near(smeltReceipt.Output, 10.0, "smelting produces requested ingots within smelter service");
        Near(smeltReceipt.CopperOre, 10.0 * ch.OrePerIngot, "smelting receipt records exact CopperOre consumed");
        Near(woodBefore - c.Inventory.Wood, 10.0 * ch.WoodFuelPerIngot, "smelting debits exact Wood charcoal fuel");
        Near(c.Inventory.CopperIngots, 10.0, "smelting credits CopperIngots");
        Near(WorldCopperMass(w), massBeforeSmelt, "smelting conserves global copper mass to <= 1e-9");
        Check(CopperEconomy.Mastery(w, c) > 0, "smelting increments arsenical-copper mastery");

        // Step 4: Cast CopperTools.
        double massBeforeCast = WorldCopperMass(w);
        var castRec = new TurnRecord { StartDays = w.Days, Duration = w.Config.TurnDays };
        ProduceDirect(w, c, CraftGood.CopperTools, 6.0, castRec, WorkforceRoles.Toolmaker);
        var castReceipt = castRec.Production.Single(p => p.Good == CraftGood.CopperTools);
        Near(castReceipt.Output, 6.0, "casting produces requested CopperTools");
        Near(castReceipt.CopperIngots, 6.0 * ch.IngotsPerCopperTool, "casting receipt records CopperIngots consumed");
        Near(c.Inventory.CopperTools, 6.0, "casting credits CopperTools");
        Near(c.Inventory.CopperIngots, 4.0, "casting debits CopperIngots");
        Near(WorldCopperMass(w), massBeforeCast, "casting conserves global copper mass to <= 1e-9");

        // Step 5: Produce Housing and Cloth (wear + 85% recasting).
        double massBeforeUse = WorldCopperMass(w);
        var useRec = new TurnRecord { StartDays = w.Days, Duration = w.Config.TurnDays };
        double intervals = useRec.Duration / w.Config.BaseDays;
        var coverage = new ToolCoverageBudget(w, c, intervals);
        ProduceDirect(w, c, CraftGood.Housing, 6.0, useRec, WorkforceRoles.Builder, coverage: coverage);
        ProduceDirect(w, c, CraftGood.Cloth, 18.0, useRec, WorkforceRoles.Weaver, coverage: coverage);
        double totalWorn = useRec.Production.Sum(p => p.CopperToolsConsumed);
        double totalRecovered = useRec.Production.Sum(p => p.CopperIngotsRecovered);
        Check(totalWorn > 0 && totalRecovered > 0, "Housing and Cloth record CopperToolsConsumed and CopperIngotsRecovered");
        Near(totalRecovered, totalWorn * ch.RecastRecoveryFraction * ch.IngotsPerCopperTool,
            "recovered scrap ingots equal RecastRecoveryFraction * worn tools");
        double expectedLoss = (1.0 - ch.RecastRecoveryFraction) * ch.IngotsPerCopperTool * totalWorn;
        Near(WorldCopperMass(w) - massBeforeUse, -expectedLoss,
            "wear and recasting satisfy exact copper mass conservation identity");

        // Step 6: Acyclic 2-layer balance check — scrap recovered in balanceLayer==1 is NOT cast in balanceLayer==0.
        var wAcyclic = BuildWorld(true, players: 1, withResources: false, expeditions: false, trade: false);
        var ca = AddNeolithicVillage(wAcyclic, 0, 8, 8, population: 60, copperWorking: true, kilnFiring: true);
        ca.Inventory.CopperOre = 0;
        ca.Inventory.CopperIngots = 0;
        ca.Inventory.CopperTools = 4.0;
        ca.Inventory.HandTools = 0;
        ca.Inventory.Tools = 0;
        ca.Inventory.HousingMaterial = 40;
        ca.PlantFood = 5000;
        ca.Workforce.Assign(WorkforceRoles.Toolmaker, 5, ca.Population);
        ca.Workforce.Assign(WorkforceRoles.Weaver, 5, ca.Population);
        ca.Workforce.Assign(WorkforceRoles.Builder, 5, ca.Population);
        ca.CraftingPriorities = new CraftingPriorities { HandTools = 0, Tools = 1, Cloth = 1, Housing = 1, Pots = 0, FarmTools = 0 };
        var acRec = new TurnRecord { StartDays = wAcyclic.Days, Duration = wAcyclic.Config.TurnDays };
        NeolithicProduction.ResolveCampNeolithic(wAcyclic, ca, acRec.Duration / wAcyclic.Config.BaseDays, 20.0, acRec);
        double layer1Recovered = acRec.Production.Where(p => p.Good == CraftGood.Cloth || p.Good == CraftGood.Housing).Sum(p => p.CopperIngotsRecovered);
        double layer0Cast = acRec.Production.Where(p => p.Good == CraftGood.CopperTools).Sum(p => p.Output);
        Check(layer1Recovered > 0, "balanceLayer==1 produces scrap ingots from copper tool wear");
        Near(layer0Cast, 0.0, "scrap from balanceLayer==1 is never spent retroactively in balanceLayer==0");
        Near(ca.Inventory.CopperIngots, layer1Recovered, "recovered scrap ingots remain in inventory for next turn");

        // Step 7: Arsenical-copper mastery ramp 12.0 -> 18.0.
        c.People.CraftExperience[CopperEconomy.MasteryKey] = 0;
        Near(CopperEconomy.Mastery(w, c), 0.0, "mastery starts at 0");
        Near(CopperEconomy.OutputsPerCopperTool(w, c), 12.0, "durability at m=0 is 12.0 outputs/tool");
        c.People.CraftExperience[CopperEconomy.MasteryKey] = ch.MasteryThreshold * 0.5;
        Near(CopperEconomy.Mastery(w, c), 0.5, "mastery at half threshold is 0.5");
        Near(CopperEconomy.OutputsPerCopperTool(w, c), 15.0, "durability at m=0.5 is 15.0 outputs/tool");
        c.People.CraftExperience[CopperEconomy.MasteryKey] = ch.MasteryThreshold * 1.5;
        Near(CopperEconomy.Mastery(w, c), 1.0, "mastery clamps at 1.0");
        Near(CopperEconomy.OutputsPerCopperTool(w, c), 18.0, "durability at m=1.0 is 18.0 outputs/tool");
    }

    // ---- 5. SmoothCalendarDtInvariance ----

    private static void SmoothCalendarDtInvariance()
    {
        WorldState MakeSmelterWorld()
        {
            var w = BuildWorld(true, players: 1, withResources: false);
            w.Days = 0;
            var c = AddNeolithicVillage(w, 0, 8, 8, population: 60, copperWorking: true, kilnFiring: true);
            CopperEconomy.CommitSmelter(w, c, 10.0, 0);
            return w;
        }

        // 1 x 20 yr
        var w1 = MakeSmelterWorld();
        double s1 = CopperEconomy.SmelterService(w1, w1.Camps[0], 20.0);
        double k1 = CopperEconomy.SmelterCapacity(w1, w1.Camps[0], 20.0 * w1.Config.DaysPerYear);

        // 2 x 10 yr
        var w2 = MakeSmelterWorld();
        double s2 = 0;
        for (int step = 0; step < 2; step++)
        {
            s2 += CopperEconomy.SmelterService(w2, w2.Camps[0], 10.0);
            w2.Days += 10.0 * w2.Config.DaysPerYear;
        }
        double k2 = CopperEconomy.SmelterCapacity(w2, w2.Camps[0], w2.Days);

        // 4 x 5 yr
        var w4 = MakeSmelterWorld();
        double s4 = 0;
        for (int step = 0; step < 4; step++)
        {
            s4 += CopperEconomy.SmelterService(w4, w4.Camps[0], 5.0);
            w4.Days += 5.0 * w4.Config.DaysPerYear;
        }
        double k4 = CopperEconomy.SmelterCapacity(w4, w4.Camps[0], w4.Days);

        Near(s2, s1, "SmelterService 2x10yr matches 1x20yr", 1e-6);
        Near(s4, s1, "SmelterService 4x5yr matches 1x20yr", 1e-6);
        Near(k2, k1, "SmelterCapacity 2x10yr matches 1x20yr", 1e-9);
        Near(k4, k1, "SmelterCapacity 4x5yr matches 1x20yr", 1e-9);
        Near(k1, 10.0 * Math.Pow(0.5, 20.0 / w1.Config.Chalcolithic.SmelterHalfLifeYears),
            "SmelterCapacity matches exact exponential half-life decay", 1e-9);

        // Output-based CopperTools wear invariance across TurnDays = 7300, 3650, 1825.
        double[] turnDaysList = { 7300.0, 3650.0, 1825.0 };
        double refWorn = -1, refRecast = -1;
        foreach (double td in turnDaysList)
        {
            var wt = BuildWorld(true, players: 1, withResources: false);
            wt.Config.TurnDays = td;
            var ct = AddNeolithicVillage(wt, 0, 8, 8, population: 60, copperWorking: true, kilnFiring: true);
            ct.Inventory.CopperTools = 10.0;
            ct.Inventory.HandTools = 0;
            ct.Inventory.Tools = 0;
            ct.PlantFood = 5000;
            var rec = new TurnRecord { StartDays = wt.Days, Duration = td };
            var cov = new ToolCoverageBudget(wt, ct, td / wt.Config.BaseDays);
            ProduceDirect(wt, ct, CraftGood.Cloth, 24.0, rec, WorkforceRoles.Weaver, coverage: cov);
            var prod = rec.Production.Single(p => p.Good == CraftGood.Cloth);
            Near(prod.Output, 24.0, "identical cloth output at TurnDays=" + td);
            if (refWorn < 0)
            {
                refWorn = prod.CopperToolsConsumed;
                refRecast = prod.CopperIngotsRecovered;
                Near(refWorn, 24.0 / wt.Config.Chalcolithic.OutputsPerCopperToolBase, "exact output-based copper wear");
            }
            else
            {
                Near(prod.CopperToolsConsumed, refWorn, "copper tool wear per output invariant at TurnDays=" + td);
                Near(prod.CopperIngotsRecovered, refRecast, "recast scrap per output invariant at TurnDays=" + td);
            }
        }
    }

    // ---- 6. AridWoodFuelPressure ----

    private static void AridWoodFuelPressure()
    {
        WorldState MakeBiomeWorld(bool arid)
        {
            var w = BuildWorld(true, players: 2, withResources: true, expeditions: false, trade: true);
            var c = AddNeolithicVillage(w, 0, 8, 8, population: 80, copperWorking: true, kilnFiring: true);
            var partner = AddNeolithicVillage(w, 1, 10, 8, population: 60, copperWorking: false, kilnFiring: true);
            Remember(w, c, partner);
            Remember(w, partner, c);

            foreach (int t in w.Map.Radius(c.Tile, 1))
            {
                var tile = w.Tiles[t];
                tile.Environment = arid ? EnvironmentKind.Desert : EnvironmentKind.Temperate;
                tile.Terrain = arid ? Terrain.Desert : Terrain.Woodland;
                tile.NaturalVegetationPotential = arid ? VegetationTier.Low : VegetationTier.High;
                tile.CurrentVegetation = arid ? VegetationTier.Low : VegetationTier.High;
                w.Resources.Stone[t] = 400;
                w.Resources.Clay[t] = 400;
                w.Resources.Wood[t] = (ushort)(arid ? (t == c.Tile ? 48 : 0) : 2000);
            }
            // In arid biome, standing accessible Wood = 48 * 10 * 0.25 = 120.
            // In temperate biome, standing accessible Wood = 7 * 2000 * 10 * 0.25 = 35,000.
            AddCopperBody(w, c.Tile, 1, quantity: 60000, parts: 2500);
            CopperEconomy.CommitSmelter(w, c, 2.0, w.Days);
            c.Inventory.CopperOre = 200;
            c.Inventory.CopperIngots = 0;
            c.Inventory.CopperTools = CopperEconomy.TargetCopperTools(w, c, 20.0, c.Population) + 2.0;
            c.Inventory.Tools = 40;
            c.Inventory.Pots = 20;
            c.Inventory.Cloth = 400;
            c.Inventory.HousingMaterial = 100;
            c.Inventory.Wood = 0;
            c.PlantFood = 30000;
            NeolithicProduction.AddFixedHousing(w, c, c.Population / 4.0 + 4.0, w.Days);
            w.MaterialIndex = null;
            return w;
        }

        // Part A: DemandControl caps arid export smelting via WoodFuelSafetyReserveFraction.
        var wArid = MakeBiomeWorld(true);
        var wTemp = MakeBiomeWorld(false);
        double aridWoodAvail = MaterialEconomy.KnownSources(wArid, wArid.Camps[0], wArid.Days)
            .Where(s => s.Material == MaterialId.Wood).Sum(s => s.Available);
        double tempWoodAvail = MaterialEconomy.KnownSources(wTemp, wTemp.Camps[0], wTemp.Days)
            .Where(s => s.Material == MaterialId.Wood).Sum(s => s.Available);
        Check(aridWoodAvail > 50 && aridWoodAvail < 200 && tempWoodAvail > 10000,
            "fixture establishes Low-Wood arid vs High-Wood temperate standing stocks");

        DemandController.Plan(wArid, wArid.Camps[0], EconomicIntent.From(wArid.Camps[0]), out _, out var aridAlloc);
        DemandController.Plan(wTemp, wTemp.Camps[0], EconomicIntent.From(wTemp.Camps[0]), out _, out var tempAlloc);
        aridAlloc.Ceilings.TryGetValue(CraftGood.CopperSmelting, out double aridSmelt);
        tempAlloc.Ceilings.TryGetValue(CraftGood.CopperSmelting, out double tempSmelt);
        var ch = wArid.Config.Chalcolithic;
        double aridSafeCap = aridWoodAvail * ch.WoodFuelSafetyReserveFraction / ch.WoodFuelPerIngot;
        Check(tempSmelt > aridSmelt + 1.0,
            "High-Wood temperate smelter plans more export smelting than Low-Wood arid smelter (" + tempSmelt + " vs " + aridSmelt + ")");
        Check(aridSmelt <= aridSafeCap + 1e-6,
            "Low-Wood arid export smelting respects WoodFuelSafetyReserveFraction (" + aridSmelt + " <= " + aridSafeCap + ")");

        // Part B: Equal smelting throughput measurably depletes arid standing wood stock while temperate stays renewed.
        double SmeltAndMeasureRemainingFraction(WorldState w, double ingotsPerTurn)
        {
            var c = w.Camps[0];
            double startWood = MaterialEconomy.KnownSources(w, c, w.Days).Where(s => s.Material == MaterialId.Wood).Sum(s => s.Available);
            for (int step = 0; step < 2; step++)
            {
                double fuelNeed = ingotsPerTurn * w.Config.Chalcolithic.WoodFuelPerIngot;
                var rec = new TurnRecord { StartDays = w.Days, Duration = w.Config.TurnDays };
                double gathered = 0;
                foreach (var src in MaterialEconomy.KnownSources(w, c, w.Days).Where(s => s.Material == MaterialId.Wood))
                {
                    if (gathered >= fuelNeed - 1e-9) break;
                    double want = fuelNeed - gathered;
                    double beforeInv = c.Inventory.Wood;
                    MaterialEconomy.Extract(w, c, src, WorkforceRoles.Woodcutter, 1000, want, w.Days, rec);
                    gathered += c.Inventory.Wood - beforeInv;
                }
                c.SmelterServiceUsed = 0;
                ProduceDirect(w, c, CraftGood.CopperSmelting, ingotsPerTurn, rec, WorkforceRoles.Toolmaker);
                w.Days += w.Config.TurnDays;
            }
            double endWood = MaterialEconomy.KnownSources(w, c, w.Days).Where(s => s.Material == MaterialId.Wood).Sum(s => s.Available);
            return endWood / Math.Max(1e-9, startWood);
        }

        double aridFrac = SmeltAndMeasureRemainingFraction(MakeBiomeWorld(true), 14.0);
        double tempFrac = SmeltAndMeasureRemainingFraction(MakeBiomeWorld(false), 14.0);
        Check(aridFrac < 0.70 && tempFrac > 0.95 && aridFrac < tempFrac - 0.25,
            "heavy smelting depletes Low-Wood arid biome while High-Wood temperate biome remains sustainably renewed (" + aridFrac.ToString("F3") + " vs " + tempFrac.ToString("F3") + ")");
    }

    // ---- 7. TargetedProductivityAndZeroFarmInflation ----

    private static void TargetedProductivityAndZeroFarmInflation()
    {
        WorldState MakeControlPair(double copperTools, bool coastal = false, bool wooded = false, bool withPloughLivestock = false)
        {
            var w = BuildWorld(true, players: 1, withResources: true, expeditions: false, trade: false);
            w.Config.Civic = new CivicGovernanceSettings { Enabled = true, SanitationEnabled = true };
            w.Config.NeolithicFishingEnabled = true;
            if (withPloughLivestock)
            {
                w.Config.Agriculture = new AgriculturalTechnologySettings { PloughEnabled = true, IrrigationEnabled = true };
                w.Config.Livestock = new LivestockSettings();
            }
            var c = AddNeolithicVillage(w, 0, 8, 8, population: 60, copperWorking: true, kilnFiring: true);
            c.Inventory.CopperTools = copperTools;
            c.Inventory.Tools = 100;
            c.Inventory.HandTools = 100;
            c.Inventory.FishingTools = 10;
            c.Inventory.HerdingTools = 10;
            c.Inventory.FarmTools = 10;
            c.Inventory.Wood = 500;
            c.Inventory.Stone = 500;
            c.Inventory.Clay = 500;
            c.Inventory.HousingMaterial = 200;
            c.PlantFood = 20000;
            if (wooded)
            {
                foreach (int t in w.Map.Radius(c.Tile, 1))
                {
                    w.Tiles[t].Environment = EnvironmentKind.Temperate;
                    w.Tiles[t].Terrain = Terrain.Woodland;
                    w.Tiles[t].NaturalVegetationPotential = VegetationTier.High;
                    w.Tiles[t].CurrentVegetation = VegetationTier.High;
                }
            }
            if (coastal)
            {
                c.Technologies[(int)Technology.Watercraft] = true;
                int seaTile = w.Map.Neighbors(c.Tile).First();
                var st = w.Tiles[seaTile];
                st.Environment = EnvironmentKind.Shallows;
                st.Terrain = Terrain.Shallows;
                st.WaterBody = WaterKind.Saltwater;
                st.Freshwater = 0;
                st.FreshwaterSource = FreshwaterSource.None;
                st.Food = 2000;
                st.PotentialFood = 8000;
                for (int s = 0; s < 4; s++)
                {
                    var sd = st.Seasons[s];
                    sd.MaxFood = 2000;
                    sd.MaxPotentialFood = 8000;
                    sd.MaxFreshwater = 0;
                    sd.FoodRecoveryPerDay = 0.02f;
                    sd.BiomassRecoveryPerDay = 0.02f;
                    st.Seasons[s] = sd;
                }
            }
            if (withPloughLivestock)
            {
                c.People.NeolithicTechnologies.Add(NeolithicTech.Plough);
                c.People.NeolithicTechnologies.Add(NeolithicTech.Irrigation);
                c.Technologies[(int)Technology.AnimalHusbandry] = true;
                w.Herds.Add(new Herd { Id = w.NextId++, Tile = c.Tile, DomesticCamp = c.Id, OwnerSociety = c.SocietyId, Species = "cattle", Animals = 40, Capacity = 150 });
                w.Tiles[c.Tile].CultivationOperator = c.Id;
                w.Tiles[c.Tile].CultivationCapital = 0.25;
                w.Tiles[c.Tile].CultivationOperatingFraction = 1.0;
            }
            w.Resources.Stone[c.Tile] = 500;
            w.Resources.Clay[c.Tile] = 500;
            w.Resources.Wood[c.Tile] = 2000;
            AddCopperBody(w, c.Tile, 1);
            w.MaterialIndex = null;
            return w;
        }

        // (1) Builder construction speed: Housing, Kiln, Smelter, Civic, Sanitation.
        var w0 = MakeControlPair(0);
        var wCu = MakeControlPair(20);
        double intervals = w0.Config.TurnDays / w0.Config.BaseDays;
        var b0 = new ToolCoverageBudget(w0, w0.Camps[0], intervals);
        var bCu = new ToolCoverageBudget(wCu, wCu.Camps[0], intervals);
        foreach (var good in new[] { CraftGood.Housing, CraftGood.KilnConstruction, CraftGood.SmelterConstruction, CraftGood.CivicConstruction, CraftGood.SanitationConstruction })
        {
            double t0 = b0.Time(good, 1.0, 10.0);
            double tCu = bCu.Time(good, 1.0, 10.0);
            Check(tCu < t0 - 1e-6, "CopperTools speed Builder work for " + good + " (" + tCu + " < " + t0 + ")");
        }

        // (2) Craftwork/Textiles & Lithic Toolmaking.
        foreach (var good in new[] { CraftGood.Cloth, CraftGood.Pots, CraftGood.KilnPots, CraftGood.FarmTools })
        {
            double t0 = b0.Time(good, 1.0, 10.0);
            double tCu = bCu.Time(good, 1.0, 10.0);
            Check(tCu < t0 - 1e-6, "CopperTools speed equipment craftwork for " + good);
        }
        var recipes = NeolithicProduction.Recipes(w0.Config);
        foreach (var good in new[] { CraftGood.HandTools, CraftGood.Tools })
        {
            var r = recipes.Single(x => x.Good == good);
            double r0 = SpecialistProductivity.CraftRate(w0, w0.Camps[0], r, WorkforceRoles.Toolmaker);
            double rCu = SpecialistProductivity.CraftRate(wCu, wCu.Camps[0], r, WorkforceRoles.Toolmaker);
            Check(rCu > r0 * 1.20, "CopperTools speed lithic toolmaking for " + good);
        }

        // (3) Wood extraction ONLY (NOT Stone, Clay, Copper), plus woodcutting wear + recasting.
        double woodRate0 = SpecialistProductivity.ExtractionRate(w0, w0.Camps[0], MaterialId.Wood, WorkforceRoles.Woodcutter);
        double woodRateCu = SpecialistProductivity.ExtractionRate(wCu, wCu.Camps[0], MaterialId.Wood, WorkforceRoles.Woodcutter);
        Check(woodRateCu > woodRate0 * 1.50, "CopperTools speed Wood extraction by ~1.60x");
        Near(SpecialistProductivity.ExtractionRate(wCu, wCu.Camps[0], MaterialId.Stone, WorkforceRoles.Stonecutter),
            SpecialistProductivity.ExtractionRate(w0, w0.Camps[0], MaterialId.Stone, WorkforceRoles.Stonecutter),
            "CopperTools do NOT inflate Stone extraction");
        Near(SpecialistProductivity.ExtractionRate(wCu, wCu.Camps[0], MaterialId.Clay, WorkforceRoles.ClayMiner),
            SpecialistProductivity.ExtractionRate(w0, w0.Camps[0], MaterialId.Clay, WorkforceRoles.ClayMiner),
            "CopperTools do NOT inflate Clay extraction");
        Near(SpecialistProductivity.ExtractionRate(wCu, wCu.Camps[0], MaterialId.Copper, WorkforceRoles.Stonecutter),
            SpecialistProductivity.ExtractionRate(w0, w0.Camps[0], MaterialId.Copper, WorkforceRoles.Stonecutter),
            "CopperTools do NOT inflate Copper extraction");

        double woodToolsBefore = wCu.Camps[0].Inventory.CopperTools;
        double woodIngotsBefore = wCu.Camps[0].Inventory.CopperIngots;
        var woodSrc = MaterialEconomy.KnownSources(wCu, wCu.Camps[0], wCu.Days).First(s => s.Material == MaterialId.Wood);
        MaterialEconomy.Extract(wCu, wCu.Camps[0], woodSrc, WorkforceRoles.Woodcutter, 100, 96.0, wCu.Days, new TurnRecord { StartDays = wCu.Days, Duration = wCu.Config.TurnDays });
        double woodWorn = woodToolsBefore - wCu.Camps[0].Inventory.CopperTools;
        Check(woodWorn > 0, "Wood extraction wears CopperTools");
        Near(wCu.Camps[0].Inventory.CopperIngots - woodIngotsBefore, woodWorn * wCu.Config.Chalcolithic.RecastRecoveryFraction,
            "Wood extraction copper wear recasts 85% to CopperIngots");

        // (4) Fishing catch speedup via FishingEconomy + conserved hook wear in TurnResolver.
        var wf0 = MakeControlPair(0, coastal: true);
        var wfCu = MakeControlPair(20, coastal: true);
        var access0 = FishingEconomy.BuildAccess(wf0, wf0.Camps[0], wf0.Camps[0].Tile, wf0.Camps[0].Population, wf0.Days, wf0.Config.TurnDays);
        var accessCu = FishingEconomy.BuildAccess(wfCu, wfCu.Camps[0], wfCu.Camps[0].Tile, wfCu.Camps[0].Population, wfCu.Days, wfCu.Config.TurnDays);
        Check(accessCu.FishingToolHarvestMultiplier > access0.FishingToolHarvestMultiplier * 1.20,
            "CopperTools boost FishingEconomy hook multiplier");
        double catch0 = access0.CatchEnvelope(10, 10);
        double catchCu = accessCu.CatchEnvelope(10, 10);
        Check(catchCu > catch0 + 1e-6, "CopperTools measurably raise FishingEconomy catch envelope");

        // (5) Wooded field clearing speedup + wear vs Open-tile zero change + zero wear.
        double bridgeCeiling = Math.Pow(w0.Config.GathererBridgeCeiling / w0.Config.ReferenceIntensity, 2);
        double RunExpand(bool wooded, double copperTools, out double toolsLost, out double ingotsGained)
        {
            var we = MakeControlPair(copperTools, wooded: wooded);
            var ce = we.Camps[0];
            ce.Workforce.Assign(WorkforceRoles.Farmer, 10, ce.Population);
            foreach (int t in we.Map.Radius(ce.Tile, 1))
            {
                we.Tiles[t].CultivationOperator = ce.Id;
                we.Tiles[t].CultivationCapital = bridgeCeiling + 0.01;
                we.Tiles[t].CultivationOperatingFraction = 1.0;
            }
            double tb = ce.Inventory.CopperTools, ib = ce.Inventory.CopperIngots;
            CultivationEconomy.Expand(we, ce, 40.0, false, new TurnRecord { StartDays = we.Days, Duration = we.Config.TurnDays });
            toolsLost = tb - ce.Inventory.CopperTools;
            ingotsGained = ce.Inventory.CopperIngots - ib;
            return we.Map.Radius(ce.Tile, 1).Sum(t => we.Tiles[t].CultivationCapital);
        }

        double woodedCap0 = RunExpand(true, 0, out _, out _);
        double woodedCapCu = RunExpand(true, 20, out double clearWorn, out double clearRecast);
        Check(woodedCapCu > woodedCap0 + 1e-4, "CopperTools speed wooded field clearing (" + woodedCapCu + " > " + woodedCap0 + ")");
        Check(clearWorn > 0, "wooded field clearing wears CopperTools");
        Near(clearRecast, clearWorn * w0.Config.Chalcolithic.RecastRecoveryFraction, "wooded clearing recasts 85% scrap");

        double openCap0 = RunExpand(false, 0, out _, out _);
        double openCapCu = RunExpand(false, 20, out double openWorn, out double openRecast);
        Near(openCapCu, openCap0, "open-tile OpenBuild expansion is bit-exact identical with CopperTools", 1e-12);
        Near(openWorn, 0.0, "open-tile clearing causes zero copper tool wear");
        Near(openRecast, 0.0, "open-tile clearing causes zero scrap recasting");

        // Zero Farm / Herd Inflation Controls: Maintenance, HarvestProductivityRates (plain + Plough/Irrigation/Traction), HerdingTooling.
        var wp0 = MakeControlPair(0, withPloughLivestock: true);
        var wpCu = MakeControlPair(50, withPloughLivestock: true);
        CultivationEconomy.Factors(wp0.Config, wp0.Tiles[wp0.Camps[0].Tile], out _, out double maint0);
        CultivationEconomy.Factors(wpCu.Config, wpCu.Tiles[wpCu.Camps[0].Tile], out _, out double maintCu);
        Near(maintCu, maint0, "MaintenanceMultiplier unchanged by CopperTools", 1e-12);

        CultivationEconomy.HarvestProductivityRates(w0, w0.Camps[0], null, out double u0, out double cv0);
        CultivationEconomy.HarvestProductivityRates(wCu, wCu.Camps[0], null, out double uCu, out double cvCu);
        Near(uCu, u0, "plain uncovered HarvestProductivityRates unchanged by CopperTools", 1e-12);
        Near(cvCu, cv0, "plain covered HarvestProductivityRates unchanged by CopperTools", 1e-12);

        CultivationEconomy.HarvestProductivityRates(wp0, wp0.Camps[0], null, out double pu0, out double pcv0);
        CultivationEconomy.HarvestProductivityRates(wpCu, wpCu.Camps[0], null, out double puCu, out double pcvCu);
        Near(puCu, pu0, "Plough/Irrigation/Traction uncovered HarvestProductivityRates unchanged by CopperTools", 1e-12);
        Near(pcvCu, pcv0, "Plough/Irrigation/Traction covered HarvestProductivityRates unchanged by CopperTools", 1e-12);

        int reqHerd0 = HerdingTooling.RequiredHerdersFor(wp0, wp0.Camps[0], 20.0, 100);
        int reqHerdCu = HerdingTooling.RequiredHerdersFor(wpCu, wpCu.Camps[0], 20.0, 100);
        Check(reqHerd0 == reqHerdCu, "HerdingTooling.RequiredHerdersFor ignores CopperTools (retired CopperHerdingAnimalsPerHerder)");
        Near(HerdingTooling.AnimalsManagedBy(wpCu, wpCu.Camps[0], 20.0, 10),
            HerdingTooling.AnimalsManagedBy(wp0, wp0.Camps[0], 20.0, 10),
            "HerdingTooling.AnimalsManagedBy ignores CopperTools", 1e-12);
        var hp0 = HerdingTooling.Plan(wp0, wp0.Camps[0], 20.0, 10);
        var hpCu = HerdingTooling.Plan(wpCu, wpCu.Camps[0], 20.0, 10);
        Near(hpCu.Capacity, hp0.Capacity, "HerdingTooling.Plan capacity unchanged by CopperTools", 1e-12);
    }

    // ---- 8. HybridToolkitPersistence ----

    private static void HybridToolkitPersistence()
    {
        var w = BuildWorld(true, players: 1, withResources: true, expeditions: false, trade: false);
        var c = AddNeolithicVillage(w, 0, 8, 8, population: 100, copperWorking: true, kilnFiring: true);
        c.Technologies[(int)Technology.AnimalHusbandry] = true;
        w.Herds.Add(new Herd { Id = w.NextId++, Tile = c.Tile, DomesticCamp = c.Id, OwnerSociety = c.SocietyId, Species = "goat", Animals = 60, Capacity = 120 });
        foreach (int t in w.Map.Radius(c.Tile, 1))
        {
            w.Tiles[t].CultivationOperator = c.Id;
            w.Tiles[t].CultivationCapital = 0.20;
            w.Tiles[t].CultivationOperatingFraction = 1.0;
            w.Resources.Stone[t] = 400;
            w.Resources.Clay[t] = 400;
            w.Resources.Wood[t] = 1000;
        }
        AddCopperBody(w, c.Tile, 1);
        CopperEconomy.CommitSmelter(w, c, 1.5, w.Days);
        // Limited copper tools force hybrid stone+copper usage while farming & herding need FarmTools/HerdingTools.
        c.Inventory.CopperTools = 2.0;
        c.Inventory.CopperOre = 20.0;
        c.Inventory.CopperIngots = 2.0;
        c.Inventory.HandTools = 2.0;
        c.Inventory.Tools = 0;
        c.Inventory.FarmTools = 0;
        c.Inventory.HerdingTools = 0;
        c.Inventory.Stone = 100;
        c.Inventory.Wood = 200;
        c.Inventory.Clay = 100;
        c.PlantFood = 25000;
        c.AnimalFood = 5000;
        w.MaterialIndex = null;

        var resolver = new TurnResolver(new PhaseExecution(1));
        for (int turn = 0; turn < 2; turn++)
            resolver.Resolve(w, new Dictionary<int, List<Order>>());

        var allProd = w.History.SelectMany(r => r.Production).ToArray();
        bool usedCopper = allProd.Any(p => p.Good == CraftGood.CopperTools || p.Good == CraftGood.CopperSmelting || p.CopperToolsConsumed > 0);
        bool craftedFarmOrHerd = allProd.Any(p => (p.Good == CraftGood.FarmTools || p.Good == CraftGood.HerdingTools) && p.Output > 0);
        bool usedStoneFallback = allProd.Any(p => (p.Good == CraftGood.HandTools || p.Good == CraftGood.Tools) && p.Output > 0)
            || allProd.Any(p => p.HandToolsConsumed > 0 || p.ToolsConsumed > 0);
        Check(usedCopper, "hybrid village actively casts or consumes CopperTools");
        Check(craftedFarmOrHerd, "hybrid copper village continues crafting stone/wood FarmTools/HerdingTools");
        Check(usedStoneFallback, "hybrid copper village retains stone HandTools/Tools alongside CopperTools");
    }

    // ---- 9. FixedSmelterFissionMoveAndSaveRoundtrip ----

    private static void FixedSmelterFissionMoveAndSaveRoundtrip()
    {
        // Part A: Fission splits CopperOre/CopperIngots/CopperTools proportionally while leaving 100% of Smelters with parent.
        var w = BuildWorld(true, players: 1, withResources: true, expeditions: false, trade: false, physicalDemography: false);
        w.Config.FissionEnabled = true;
        w.Config.FissionHousingRelief = 1;
        w.Config.FissionDaughterMargin = 1;
        w.Config.FissionRadius = 3;
        w.Config.FissionGainThreshold = w.Config.FissionGainDiscourage = w.Config.FissionGainEncourage = 0;

        var parent = AddNeolithicVillage(w, 0, 8, 8, population: 100, copperWorking: true, kilnFiring: true);
        parent.Inventory.CopperOre = 80.0;
        parent.Inventory.CopperIngots = 40.0;
        parent.Inventory.CopperTools = 16.0;
        parent.People.CraftExperience[CopperEconomy.MasteryKey] = 200.0;
        w.Tiles[parent.Tile].CultivationOperator = parent.Id;
        w.Tiles[parent.Tile].CultivationCapital = 0.1;
        w.Tiles[parent.Tile].CultivationOperatingFraction = 1.0;
        CopperEconomy.CommitSmelter(w, parent, 5.0, w.Days);
        var memory = ContactKnowledge.MemoryOf(w, parent.People);
        foreach (int tile in w.Map.Radius(parent.Tile, 4)) memory.Explored.Add(tile);

        var fissionRec = new TurnRecord { Turn = w.Turn };
        fissionRec.Demographics.Add(new DemographicReport { Camp = parent.Id, StartingPopulation = parent.Population, EndingPopulation = parent.Population });
        Fission.Resolve(w, fissionRec, new PhaseExecution(1), new ResolutionMetrics());
        Check(w.Camps.Count == 2 && fissionRec.Fissions.Count == 1, "fission founds one daughter camp");
        var daughter = w.Camps.Single(c => c.Id != parent.Id);
        double ratio = daughter.Population / 100.0;
        Near(parent.Inventory.CopperOre + daughter.Inventory.CopperOre, 80.0, "fission conserves CopperOre");
        Near(daughter.Inventory.CopperOre, 80.0 * ratio, "fission splits CopperOre proportionally");
        Near(parent.Inventory.CopperIngots + daughter.Inventory.CopperIngots, 40.0, "fission conserves CopperIngots");
        Near(daughter.Inventory.CopperIngots, 40.0 * ratio, "fission splits CopperIngots proportionally");
        Near(parent.Inventory.CopperTools + daughter.Inventory.CopperTools, 16.0, "fission conserves CopperTools");
        Near(daughter.Inventory.CopperTools, 16.0 * ratio, "fission splits CopperTools proportionally");
        Check(w.Smelters != null && w.Smelters.Count == 1, "fission never duplicates SmelterSite");
        Near(CopperEconomy.SmelterCapacity(w, parent, w.Days), 5.0, "parent retains 100% of fixed smelter capacity");
        Near(CopperEconomy.SmelterCapacity(w, daughter, w.Days), 0.0, "daughter starts with zero fixed smelter capacity");

        // Part B: Camp Move releases SmelterSite (Camp = -1), and later occupant does not inherit abandoned capacity.
        var wMove = BuildWorld(true, players: 2, withResources: false, expeditions: false, trade: false);
        var mover = AddNeolithicVillage(wMove, 0, 8, 8, population: 40, copperWorking: true, kilnFiring: true);
        mover.IsVillage = false;
        int oldTile = mover.Tile;
        int nextTile = wMove.Map.At(9, 8);
        var newcomer = AddNeolithicVillage(wMove, 1, 14, 8, population: 40, copperWorking: true, kilnFiring: true);
        CopperEconomy.CommitSmelter(wMove, mover, 4.0, wMove.Days);
        Near(CopperEconomy.SmelterCapacity(wMove, mover, wMove.Days), 4.0, "mover starts with smelter capacity 4");
        new TurnResolver(new PhaseExecution(1)).Resolve(wMove, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.Move, mover.Id, destination: nextTile) }
        });
        Check(mover.Tile == nextTile, "camp moved to adjacent tile");
        Check(wMove.Smelters[oldTile].Camp == -1, "moving releases SmelterSite with Camp = -1");
        Near(CopperEconomy.SmelterCapacity(wMove, mover, wMove.Days), 0.0, "departed camp loses access to abandoned smelter");
        newcomer.Tile = oldTile;
        CopperEconomy.CommitSmelter(wMove, newcomer, 1.5, wMove.Days);
        Near(CopperEconomy.SmelterCapacity(wMove, newcomer, wMove.Days), 1.5,
            "new occupant building on abandoned smelter tile starts from retained=0 without unclaimed transfer");

        // Part C: SaveCodec roundtrip + legacy ANTHROPOCENE-11 deserialization.
        var wSave = BuildWorld(true, players: 1, withResources: true, expeditions: true, trade: true);
        var cs = AddNeolithicVillage(wSave, 0, 8, 8, population: 60, copperWorking: true, kilnFiring: true);
        cs.Inventory.CopperOre = 33.5;
        cs.Inventory.CopperIngots = 17.25;
        cs.Inventory.CopperTools = 9.5;
        cs.People.CraftExperience[CopperEconomy.MasteryKey] = 250.0;
        CopperEconomy.CommitSmelter(wSave, cs, 3.25, wSave.Days);
        string fp = SaveCodec.Fingerprint(wSave);
        var loaded = SaveCodec.Load(SaveCodec.Save(wSave));
        Check(SaveCodec.Fingerprint(loaded) == fp, "SaveCodec roundtrip preserves exact Fingerprint with Smelters and copper state");
        Near(CopperEconomy.SmelterCapacity(loaded, loaded.Camps[0], loaded.Days), 3.25, "SaveCodec preserves SmelterSite");
        Near(loaded.Camps[0].Inventory.CopperOre, 33.5, "SaveCodec preserves CopperOre");
        Near(loaded.Camps[0].Inventory.CopperIngots, 17.25, "SaveCodec preserves CopperIngots");
        Near(loaded.Camps[0].Inventory.CopperTools, 9.5, "SaveCodec preserves CopperTools");
        Near(CopperEconomy.Mastery(loaded, loaded.Camps[0]), CopperEconomy.Mastery(wSave, cs), "SaveCodec preserves CopperMastery");

        // Legacy save (omitting Chalcolithic XML element) loads with Chalcolithic == null.
        var serializer = new DataContractSerializer(typeof(SimulationConfig));
        string xml;
        using (var ms = new MemoryStream())
        {
            serializer.WriteObject(ms, new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true } });
            xml = Encoding.UTF8.GetString(ms.ToArray());
        }
        string legacyXml = Regex.Replace(xml, "<Chalcolithic>.*?</Chalcolithic>", "", RegexOptions.Singleline);
        Check(!legacyXml.Contains("<Chalcolithic"), "legacy XML omits Chalcolithic block");
        using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(legacyXml)))
        {
            var oldCfg = (SimulationConfig)serializer.ReadObject(ms);
            Check(oldCfg.Chalcolithic == null && !CopperEconomy.Enabled(oldCfg), "legacy config without Chalcolithic loads with Chalcolithic == null");
        }
        var legacyWorld = BuildWorld(false, players: 1, withResources: true);
        AddNeolithicVillage(legacyWorld, 0, 8, 8, population: 40, copperWorking: false, kilnFiring: false);
        var loadedLegacy = SaveCodec.Load(SaveCodec.Save(legacyWorld));
        Check(loadedLegacy.Config.Chalcolithic == null && loadedLegacy.Smelters == null
            && loadedLegacy.Camps[0].Inventory.CopperOre == 0 && loadedLegacy.Camps[0].Inventory.CopperIngots == 0,
            "legacy ANTHROPOCENE-11 save loads cleanly without Chalcolithic or Smelters");
    }

    // ---- 10. PlayerZeroTradeAndCorridors ----

    private static void PlayerZeroTradeAndCorridors()
    {
        // Part A: Player 0 trade parity & OwnTrades observation without leaking rival trades or stocks.
        var w = BuildWorld(true, players: 4, withResources: false, expeditions: false, trade: true);
        w.Config.TradeFoodEnabled = false;
        var p0 = AddNeolithicVillage(w, 0, 4, 6, population: 80, copperWorking: true, kilnFiring: true);
        var p1 = AddNeolithicVillage(w, 1, 6, 6, population: 80, copperWorking: true, kilnFiring: true);
        var p2 = AddNeolithicVillage(w, 2, 16, 12, population: 80, copperWorking: true, kilnFiring: true);
        var p3 = AddNeolithicVillage(w, 3, 18, 12, population: 80, copperWorking: true, kilnFiring: true);
        p0.Inventory.Cloth = 400; p0.Inventory.HousingMaterial = 0;
        p1.Inventory.Cloth = 0; p1.Inventory.HousingMaterial = 80;
        p2.Inventory.Cloth = 400; p2.Inventory.HousingMaterial = 0;
        p3.Inventory.Cloth = 0; p3.Inventory.HousingMaterial = 80;
        Remember(w, p0, p1); Remember(w, p1, p0);
        Remember(w, p2, p3); Remember(w, p3, p2);

        Check(Trade.Eligible(w, p0), "Player 0 is eligible to trade when PlayerZeroTradeEnabled is true");
        var rec = new TurnResolver(new PhaseExecution(1)).Resolve(w, new Dictionary<int, List<Order>>());
        Check(rec.Trades.Any(t => t.Requester == p0.Id || t.Responder == p0.Id),
            "Player 0 settles at least one trade");
        Check(rec.Trades.Any(t => (t.Requester == p2.Id && t.Responder == p3.Id) || (t.Requester == p3.Id && t.Responder == p2.Id)),
            "third-party AI camps also settle trades in the same turn");

        var builder = new AgentObservationBuilder();
        var obs0 = builder.Build(w, 0);
        string json0 = ObservationContract.Serialize(obs0, p0.Mandate);
        var dto0 = ObservationContract.Deserialize(json0);
        Check(AgentObservation.SchemaVersion == 32 && dto0.Schema == 32, "observation schema stays 32 with OwnTrades");
        var s0 = obs0.Settlements.Single(s => s.Id == p0.Id);
        var ds0 = dto0.Settlements.Single(s => s.Id == p0.Id);
        Check(s0.OwnTrades.Length > 0 && ds0.OwnTrades.Length == s0.OwnTrades.Length,
            "Player 0 observes OwnTrades on SettlementObservation and DTO");
        Check(s0.OwnTrades.All(t => t.Requester == p0.Id || t.Responder == p0.Id)
            && ds0.OwnTrades.All(t => t.Requester == p0.Id || t.Responder == p0.Id),
            "OwnTrades never leaks third-party rival trades");

        // Mutating rival copper stocks must not alter Player 0's serialized observation.
        p2.Inventory.CopperOre += 500;
        p2.Inventory.CopperIngots += 250;
        p2.Inventory.CopperTools += 50;
        Check(ObservationContract.Serialize(builder.Build(w, 0), p0.Mandate) == json0,
            "rival copper stocks never leak into Player 0 observation DTO");

        // Part B: River corridor trade reach (distance 8 > TradeRange 6, <= 10), 0.50x transport cost, corridor contact sighting.
        var wr = BuildWorld(true, players: 2, width: 24, height: 16, withResources: false, expeditions: false, trade: true);
        wr.Config.TradeFoodEnabled = false;
        var ra = AddNeolithicVillage(wr, 0, 2, 8, population: 80, copperWorking: true, kilnFiring: true);
        var rb = AddNeolithicVillage(wr, 1, 10, 8, population: 80, copperWorking: true, kilnFiring: true);
        Check(wr.Map.Distance(ra.Tile, rb.Tile) == 8, "river camps sit 8 hexes apart (> overland TradeRange 6)");
        ra.Inventory.Cloth = 400; ra.Inventory.HousingMaterial = 0;
        rb.Inventory.Cloth = 0; rb.Inventory.HousingMaterial = 80;
        for (int step = 0; step < 8; step++)
        {
            int ta = wr.Map.At(2 + step, 8);
            int tb = wr.Map.At(3 + step, 8);
            wr.Rivers.Add(new RiverEdge
            {
                Id = step + 1,
                FromVertex = 100 + step,
                ToVertex = 101 + step,
                TileA = ta,
                TileB = tb,
                Flow = 15f
            });
        }
        wr.TradeCorridors = null;

        // Corridor contact discovery via ContactKnowledge.EndTurn (starting from zero contacts).
        ContactKnowledge.EndTurn(wr, new PhaseExecution(1));
        Check(ra.People.Memory.Find(rb.Id) != null && rb.People.Memory.Find(ra.Id) != null,
            "ContactKnowledge.EndTurn discovers river corridor partner 8 hexes away");

        long riverRange = CopperEconomy.EffectiveTradeRange(wr, ra, rb.Tile, rb, out bool isRiver, out bool isSeaR);
        Check(isRiver && !isSeaR && riverRange == 12, "river corridor extends effective trade range to 6+6=12");
        Near(CopperEconomy.TransportCostMultiplier(wr.Config, isRiver, isSeaR), 0.50, "river corridor applies 0.50x distance cost");
        var riverPlan = Trade.Plan(wr);
        Check(riverPlan.Agreements.Count > 0, "river-connected camps trade past overland TradeRange at distance 8");

        // Control: removing the river blocks trade at distance 8.
        wr.Rivers.Clear();
        wr.TradeCorridors = null;
        Check(Trade.Plan(wr).Agreements.Count == 0, "without a river corridor, camps at distance 8 cannot trade");

        // Part C: Sailing corridor trade reach (distance 9 > TradeRange 6, <= 14), 0.45x transport cost, coastal BFS contact sighting.
        var ws = BuildWorld(true, players: 2, width: 24, height: 16, withResources: false, expeditions: false, trade: true);
        ws.Config.TradeFoodEnabled = false;
        ws.Config.NeolithicFishingEnabled = true;
        ws.Config.NeolithicSailingEnabled = true;
        var sa = AddNeolithicVillage(ws, 0, 3, 8, population: 80, copperWorking: true, kilnFiring: true);
        var sb = AddNeolithicVillage(ws, 1, 12, 8, population: 80, copperWorking: true, kilnFiring: true);
        Check(ws.Map.Distance(sa.Tile, sb.Tile) == 9, "island camps sit 9 hexes apart (> overland TradeRange 6)");
        sa.Inventory.Cloth = 400; sa.Inventory.HousingMaterial = 0;
        sb.Inventory.Cloth = 0; sb.Inventory.HousingMaterial = 80;
        // Build a continuous saltwater Shallows channel connecting (3,8) and (12,8) via (4..11, 8).
        for (int x = 4; x <= 11; x++)
        {
            int wt = ws.Map.At(x, 8);
            var tile = ws.Tiles[wt];
            tile.Environment = EnvironmentKind.Shallows;
            tile.Terrain = Terrain.Shallows;
            tile.WaterBody = WaterKind.Saltwater;
            tile.Freshwater = 0;
            tile.FreshwaterSource = FreshwaterSource.None;
            for (int s = 0; s < 4; s++) { var sd = tile.Seasons[s]; sd.MaxFreshwater = 0; tile.Seasons[s] = sd; }
        }
        ws.TradeCorridors = null;
        sa.Technologies[(int)Technology.Watercraft] = true;
        sa.People.NeolithicTechnologies.Add(NeolithicTech.Sailing);

        ContactKnowledge.EndTurn(ws, new PhaseExecution(1));
        Check(sa.People.Memory.Find(sb.Id) != null,
            "ContactKnowledge.EndTurn discovers Sailing coastal partner 9 hexes across sea channel");
        Remember(ws, sb, sa);

        long seaRange = CopperEconomy.EffectiveTradeRange(ws, sa, sb.Tile, sb, out bool isRivS, out bool isSea);
        Check(!isRivS && isSea && seaRange == 14, "Sailing corridor extends effective trade range to 6+8=14");
        Near(CopperEconomy.TransportCostMultiplier(ws.Config, isRivS, isSea), 0.45, "Sailing corridor applies 0.45x distance cost");
        var seaPlan = Trade.Plan(ws);
        Check(seaPlan.Agreements.Count > 0, "Sailing-enabled coastal islands trade across 9-hex sea channel");

        // Control: without Sailing, distance 9 is out of trade range.
        sa.People.NeolithicTechnologies.Remove(NeolithicTech.Sailing);
        Check(Trade.Plan(ws).Agreements.Count == 0, "without Sailing, islands at distance 9 cannot trade");
    }

    // ---- 11. BoundedMultiHopHubArbitrage ----

    private static void BoundedMultiHopHubArbitrage()
    {
        // Part A: 3-camp chain A --5--> B (Hub) --5--> C (10 hexes from A, out of direct TradeRange 6).
        {
            var w = BuildWorld(true, players: 3, width: 24, height: 16, withResources: false, expeditions: false, trade: true);
            w.Config.TradeFoodEnabled = true;
            var a = AddNeolithicVillage(w, 0, 2, 8, population: 60, copperWorking: true, kilnFiring: true);
            var b = AddNeolithicVillage(w, 1, 7, 8, population: 60, copperWorking: false, kilnFiring: true);
            var c = AddNeolithicVillage(w, 2, 12, 8, population: 60, copperWorking: true, kilnFiring: true);
            Check(w.Map.Distance(a.Tile, b.Tile) == 5 && w.Map.Distance(b.Tile, c.Tile) == 5 && w.Map.Distance(a.Tile, c.Tile) == 10,
                "3-camp chain geometry: A--5--B--5--C (A-C distance 10 > TradeRange 6)");

            // Lagged LabourPrice = 0.4 -> V_ref = 1.0, export floor ~0.65, Hop-1 hub 1.25, End-user C 2.20.
            foreach (var camp in w.Camps)
                camp.EconomicLabor = new EconomicLaborPlan { LabourPriceSet = true, LabourPrice = 0.4 };

            a.Inventory.CopperIngots = 30.0;
            a.Inventory.CopperTools = 4.8; // matches domestic target (60 * 0.08) -> ownIngotNeed == 0, zero surplus tools
            a.Inventory.Cloth = 0;
            a.Inventory.HousingMaterial = 0;
            a.Inventory.LightHousingUnits = 20;
            a.PlantFood = 16000;

            b.Inventory.CopperIngots = 0;
            b.Inventory.Cloth = 300;
            b.Inventory.HousingMaterial = 0;
            b.Inventory.LightHousingUnits = 20;
            b.PlantFood = 16000;

            c.Inventory.CopperIngots = 0;
            c.Inventory.CopperTools = 0;
            c.Inventory.Cloth = 300;
            c.Inventory.HousingMaterial = 120;
            c.Inventory.LightHousingUnits = 20;
            c.PlantFood = 30000;

            Remember(w, a, b); Remember(w, b, a);
            Remember(w, b, c); Remember(w, c, b);

            double initialMass = WorldCopperMass(w);
            double relayMax = w.Config.Chalcolithic.RelayBufferMax;
            var allTrades = new List<TradeRecord>();

            for (int step = 0; step < 3; step++)
            {
                var plan = Trade.Plan(w);
                var rec = new TurnRecord { Turn = w.Turn + step };
                SettleAll(w, plan, rec);
                allTrades.AddRange(rec.Trades);
                Check(b.Inventory.CopperIngots <= relayMax + 1e-9,
                    "hub B ingot buffer stays <= RelayBufferMax at step " + step + " (" + b.Inventory.CopperIngots + ")");
                Near(WorldCopperMass(w), initialMass, "3-camp relay conserves total world copper mass at step " + step);
            }

            // Verify ingots moved strictly downstream A -> B -> C with zero reverse ping-pong flows.
            int aToB = 0, bToC = 0, reverse = 0;
            foreach (var t in allTrades)
            {
                if (t.Want == TradeGood.CopperIngots)
                {
                    if (t.Responder == a.Id && t.Requester == b.Id) aToB++;
                    else if (t.Responder == b.Id && t.Requester == c.Id) bToC++;
                    else reverse++;
                }
                if (t.Give == TradeGood.CopperIngots)
                {
                    if (t.Requester == a.Id && t.Responder == b.Id) aToB++;
                    else if (t.Requester == b.Id && t.Responder == c.Id) bToC++;
                    else reverse++;
                }
            }
            Check(aToB > 0 && bToC > 0, "3-camp relay delivers CopperIngots A->B and B->C (" + aToB + ", " + bToC + ")");
            Check(c.Inventory.CopperIngots > 0, "alluvial valley C receives CopperIngots across 2 hops");
            Check(reverse == 0, "3-camp relay has zero reverse ping-pong flows");
        }

        // Part B: 4-camp chain A --4--> B1 --4--> B2 --4--> C (12 hexes A<->C, RelayMaxHops = 2).
        {
            var w = BuildWorld(true, players: 4, width: 24, height: 16, withResources: false, expeditions: false, trade: true);
            w.Config.TradeFoodEnabled = false;
            var a = AddNeolithicVillage(w, 0, 2, 8, population: 60, copperWorking: true, kilnFiring: true);
            var b1 = AddNeolithicVillage(w, 1, 6, 8, population: 60, copperWorking: false, kilnFiring: true);
            var b2 = AddNeolithicVillage(w, 2, 10, 8, population: 60, copperWorking: false, kilnFiring: true);
            var c = AddNeolithicVillage(w, 3, 14, 8, population: 60, copperWorking: true, kilnFiring: true);
            Check(w.Map.Distance(a.Tile, b1.Tile) == 4 && w.Map.Distance(b1.Tile, b2.Tile) == 4
                && w.Map.Distance(b2.Tile, c.Tile) == 4 && w.Map.Distance(a.Tile, c.Tile) == 12,
                "4-camp chain geometry: A--4--B1--4--B2--4--C");

            foreach (var camp in w.Camps)
                camp.EconomicLabor = new EconomicLaborPlan { LabourPriceSet = true, LabourPrice = 0.4 };

            a.Inventory.CopperIngots = 30.0; a.Inventory.CopperTools = 4.8; a.Inventory.Cloth = 0; a.Inventory.HousingMaterial = 0; a.Inventory.LightHousingUnits = 20;
            b1.Inventory.CopperIngots = 0; b1.Inventory.Cloth = 300; b1.Inventory.HousingMaterial = 0; b1.Inventory.LightHousingUnits = 20;
            b2.Inventory.CopperIngots = 0; b2.Inventory.Cloth = 300; b2.Inventory.HousingMaterial = 120; b2.Inventory.LightHousingUnits = 0;
            c.Inventory.CopperIngots = 0; c.Inventory.CopperTools = 0; c.Inventory.Cloth = 300; c.Inventory.HousingMaterial = 120; c.Inventory.LightHousingUnits = 120;

            Remember(w, a, b1); Remember(w, b1, a);
            Remember(w, b1, b2); Remember(w, b2, b1);
            Remember(w, b2, c); Remember(w, c, b2);

            double initialMass = WorldCopperMass(w);
            double relayMax = w.Config.Chalcolithic.RelayBufferMax;
            var orderIndex = new Dictionary<int, int> { [a.Id] = 0, [b1.Id] = 1, [b2.Id] = 2, [c.Id] = 3 };
            int reverse = 0;

            for (int step = 0; step < 3; step++)
            {
                var plan = Trade.Plan(w);
                var rec = new TurnRecord { Turn = w.Turn + step };
                SettleAll(w, plan, rec);
                foreach (var t in rec.Trades)
                {
                    if (t.Want == TradeGood.CopperIngots && orderIndex[t.Responder] >= orderIndex[t.Requester]) reverse++;
                    if (t.Give == TradeGood.CopperIngots && orderIndex[t.Requester] >= orderIndex[t.Responder]) reverse++;
                }
                Check(b1.Inventory.CopperIngots <= relayMax + 1e-9 && b2.Inventory.CopperIngots <= relayMax + 1e-9,
                    "4-camp hubs stay <= RelayBufferMax at step " + step);
                Near(WorldCopperMass(w), initialMass, "4-camp relay conserves total world copper mass at step " + step);
            }

            Check(c.Inventory.CopperIngots > 0, "4-camp relay delivers CopperIngots across 3 hops A->B1->B2->C");
            Check(reverse == 0, "4-camp relay has zero reverse ping-pong flows");
        }
    }

    // ---- 12. DistantCopperExpeditionAndMiningFission ----

    private static void DistantCopperExpeditionAndMiningFission()
    {
        // (a) MaterialSearch(Copper) -> Prospect -> Target & Automatic Perform Expedition with exact finite-source conservation.
        var w = BuildWorld(true, players: 1, width: 24, height: 16, withResources: true, expeditions: true, trade: false);
        foreach (var tile in w.Tiles)
        {
            tile.Food = 1600;
            for (int s = 0; s < 4; s++) { var sd = tile.Seasons[s]; sd.MaxFood = 1600; tile.Seasons[s] = sd; }
        }
        var c = AddNeolithicVillage(w, 0, 6, 8, population: 60, copperWorking: true, kilnFiring: true);
        c.PlantFood = 30000;
        c.AnimalFood = 6000;
        c.Inventory.Cloth = 200;
        c.Inventory.Pots = 20;
        c.Inventory.HousingMaterial = 100;
        c.Inventory.HandTools = 40;
        c.Inventory.CopperOre = 0;
        c.Inventory.CopperIngots = 0;
        c.Inventory.CopperTools = 0;
        NeolithicProduction.AddFixedHousing(w, c, c.Population / 4.0 + 4.0, w.Days);
        foreach (int t in w.Map.Radius(c.Tile, 1))
        {
            w.Resources.Stone[t] = 400;
            w.Resources.Clay[t] = 400;
            w.Resources.Wood[t] = 800;
        }
        int distantCopper = w.Map.At(9, 8); // distance 3: outside radius 1, inside BaseExpeditionRange 4
        AddCopperBody(w, distantCopper, 7, quantity: 50000, parts: 2500);
        CopperEconomy.CommitSmelter(w, c, 2.0, w.Days);

        var obs = new AgentObservationBuilder().Build(w, 0);
        var copperNeed = obs.Settlements[0].InformationNeeds
            .FirstOrDefault(n => n.Kind == InformationNeedKind.MaterialSearch && n.Material == MaterialId.Copper);
        Check(copperNeed != null && copperNeed.Urgency >= w.Config.Expeditions.ScoutUrgencyThreshold,
            "CopperWorking village without local copper emits MaterialSearch(Copper) above scout urgency threshold");

        // Discover distant copper via Hunter Prospect.
        var hunter = new Hunter { Id = w.NextId++, Player = 0, SourceCamp = c.Id, SocietyId = c.SocietyId, Tile = w.Map.At(8, 8), Population = 6, CarriedFood = 5000 };
        w.Hunters.Add(hunter);
        var resolver = new TurnResolver(new PhaseExecution(1));
        resolver.Resolve(w, new Dictionary<int, List<Order>> { [0] = new List<Order> { new Order(OrderKind.Prospect, hunter.Id) } });
        var legalCopper = ExpeditionEconomy.LegalSites(w, c).Where(s => s.Material == MaterialId.Copper && s.Tile == distantCopper).ToArray();
        Check(legalCopper.Length == 1, "Prospect adds distant exposed copper to LegalSites");

        // Reintegrate or remove hunter so expedition crew uses camp residents cleanly.
        c.Population += hunter.Population;
        w.Hunters.Remove(hunter);
        string sourceId = legalCopper[0].Source;
        double initialAccessible = w.Resources.AccessibleAt(w.Resources.Bodies[0], w.Resources.Bodies[0].Sites[0], MaterialId.Copper);

        // Clone right after prospecting for paired Target vs Automatic verification.
        var wTarget = SaveCodec.Load(SaveCodec.Save(w));
        var wAuto = SaveCodec.Load(SaveCodec.Save(w));

        // Target-mode Copper expedition.
        var ct = wTarget.Camps[0];
        ct.ExpeditionPolicy = new ExpeditionPolicy
        {
            Mode = ExpeditionMode.Target,
            TargetTile = distantCopper,
            TargetMaterial = MaterialId.Copper,
            MaxCrewPercent = 25,
            AllowScouting = false
        };
        var tRec = resolver.Resolve(wTarget, new Dictionary<int, List<Order>>());
        var tRep = (tRec.ExpeditionReports ?? new List<ExpeditionReport>())
            .FirstOrDefault(r => r.Camp == ct.Id && r.Material == MaterialId.Copper && r.Delivered > 0);
        Check(tRep != null && tRep.Delivered > 0, "Target-mode Perform Expedition extracts distant CopperOre");
        var tState = MaterialEconomy.SourceState(wTarget, sourceId);
        Check(tState != null, "Target expedition records finite MaterialSourceState");
        Near(initialAccessible - tState.Remaining, tRep.RealizedGross, "Target copper expedition conserves finite deposit mass");
        Near(tRep.Delivered + tRep.TransitLoss, tRep.RealizedGross, "Target copper expedition balances delivered + transit loss = realized gross");

        // DemandControl Automatic-mode Copper expedition.
        var ca = wAuto.Camps[0];
        ca.ExpeditionPolicy = new ExpeditionPolicy
        {
            Mode = ExpeditionMode.Automatic,
            MaxCrewPercent = 25,
            AllowScouting = false
        };
        var aRec = resolver.Resolve(wAuto, new Dictionary<int, List<Order>>());
        var aRep = (aRec.ExpeditionReports ?? new List<ExpeditionReport>())
            .FirstOrDefault(r => r.Camp == ca.Id && r.Material == MaterialId.Copper && r.Delivered > 0);
        Check(aRep != null && aRep.Delivered > 0, "DemandControl Automatic Pass-2 dispatches CopperOre expedition");
        var aState = MaterialEconomy.SourceState(wAuto, sourceId);
        Check(aState != null, "Automatic copper expedition records finite MaterialSourceState");
        Near(initialAccessible - aState.Remaining, aRep.RealizedGross, "Automatic copper expedition conserves finite deposit mass");
        Near(aRep.Delivered + aRep.TransitLoss, aRep.RealizedGross, "Automatic copper expedition balances delivered + transit loss = realized gross");

        // (b) Mining-outpost fission: prefers habitable copper-adjacent site when Physical Demography decision.Accepted passes,
        // and never violates Physical Demography rejection on uninhabitable sites.
        WorldState MakeMiningFissionWorld(bool copperAreaHabitable)
        {
            var wf = BuildWorld(true, players: 1, width: 24, height: 16, withResources: true, expeditions: true, trade: false, physicalDemography: true);
            foreach (var tile in wf.Tiles)
            {
                tile.Food = 2500;
                tile.PotentialFood = 25000;
                tile.Freshwater = 500;
                for (int s = 0; s < 4; s++)
                {
                    var sd = tile.Seasons[s];
                    sd.MaxFood = 2500;
                    sd.MaxPotentialFood = 25000;
                    sd.MaxFreshwater = 500;
                    sd.AccessibleFreshwater = 500;
                    sd.FoodRecoveryPerDay = 0.02f;
                    sd.BiomassRecoveryPerDay = 0.02f;
                    tile.Seasons[s] = sd;
                }
            }
            wf.Config.FissionEnabled = true;
            wf.Config.FissionRadius = 4;
            wf.Config.Chalcolithic.MiningOutpostFissionRadius = 6;
            wf.Config.Chalcolithic.MiningOutpostSiteBonus = 0.15;
            wf.Config.FissionGainThreshold = wf.Config.FissionGainDiscourage = wf.Config.FissionGainEncourage = 0.01;
            wf.Config.MinimumCampSpacing = 3;

            var parent = AddNeolithicVillage(wf, 0, 6, 8, population: 450, copperWorking: true, kilnFiring: true);
            parent.PlantFood = 60000;
            parent.Inventory.Cloth = 800;
            parent.Inventory.HousingMaterial = 200;
            parent.Inventory.HandTools = 200;
            wf.Tiles[parent.Tile].CultivationOperator = parent.Id;
            wf.Tiles[parent.Tile].CultivationCapital = 0.35;
            wf.Tiles[parent.Tile].CultivationOperatingFraction = 1.0;

            var mem = ContactKnowledge.MemoryOf(wf, parent.People);
            foreach (int t in wf.Map.Radius(parent.Tile, 6)) mem.Explored.Add(t);

            int cuTile = wf.Map.At(12, 8); // distance 6 from (6,8); (11,8) is distance 5 (> FissionRadius 4, <= 6) and adjacent to cuTile
            AddCopperBody(wf, cuTile, 99, quantity: 60000, parts: 2500);
            wf.MaterialKnowledge.Add(new MaterialKnowledge
            {
                Society = parent.SocietyId,
                Tile = cuTile,
                Source = "body:99:" + (int)MaterialId.Copper,
                Material = MaterialId.Copper,
                DiscoveredDays = wf.Days,
                SurveyedDays = wf.Days,
                ObservedBand = 4
            });
            wf.MaterialIndex = null;

            if (!copperAreaHabitable)
            {
                foreach (int t in wf.Map.Radius(cuTile, 2))
                {
                    var tile = wf.Tiles[t];
                    tile.Food = 0;
                    tile.PotentialFood = 0;
                    tile.Freshwater = 0;
                    tile.FreshwaterSource = FreshwaterSource.None;
                    for (int s = 0; s < 4; s++)
                    {
                        var sd = tile.Seasons[s];
                        sd.MaxFood = 0;
                        sd.MaxPotentialFood = 0;
                        sd.MaxFreshwater = 0;
                        sd.AccessibleFreshwater = 0;
                        tile.Seasons[s] = sd;
                    }
                }
            }
            return wf;
        }

        var wfGood = MakeMiningFissionWorld(true);
        int cuGood = wfGood.Map.At(12, 8);
        var recGood = new TurnRecord { Turn = wfGood.Turn };
        recGood.Demographics.Add(new DemographicReport { Camp = wfGood.Camps[0].Id, StartingPopulation = wfGood.Camps[0].Population, EndingPopulation = wfGood.Camps[0].Population });
        var cacheGood = new SocialRelocationForecastCache(wfGood, wfGood.Camps);
        Fission.Resolve(wfGood, recGood, new PhaseExecution(1), new ResolutionMetrics(), null, null, cacheGood);
        Check(wfGood.Camps.Count == 2 && recGood.Fissions.Count == 1,
            "crowded CopperWorking village fissions under Physical Demography");
        var miningDaughter = wfGood.Camps.Single(x => x.Id != wfGood.Camps[0].Id);
        Check(wfGood.Map.Distance(miningDaughter.Tile, cuGood) <= 1,
            "habitable known copper site attracts mining-outpost daughter within radius 1 (dist=" + wfGood.Map.Distance(miningDaughter.Tile, cuGood) + ")");

        var wfBarren = MakeMiningFissionWorld(false);
        int cuBarren = wfBarren.Map.At(12, 8);
        var recBarren = new TurnRecord { Turn = wfBarren.Turn };
        recBarren.Demographics.Add(new DemographicReport { Camp = wfBarren.Camps[0].Id, StartingPopulation = wfBarren.Camps[0].Population, EndingPopulation = wfBarren.Camps[0].Population });
        var cacheBarren = new SocialRelocationForecastCache(wfBarren, wfBarren.Camps);
        Fission.Resolve(wfBarren, recBarren, new PhaseExecution(1), new ResolutionMetrics(), null, null, cacheBarren);
        foreach (var spawned in wfBarren.Camps.Where(x => x.Id != wfBarren.Camps[0].Id))
            Check(wfBarren.Map.Distance(spawned.Tile, cuBarren) > 1,
                "uninhabitable barren copper site is never chosen (Physical Demography admission gate respected)");
    }

    // ---- 13. DeterminismAndParallelInvariance ----

    private static void DeterminismAndParallelInvariance()
    {
        var baseWorld = BuildWorld(true, players: 4, width: 24, height: 16, withResources: true, expeditions: true, trade: true, physicalDemography: true);
        baseWorld.Config.SmoothCalendar = new SmoothCalendarSettings { Started = true, EpochDays = baseWorld.Days };
        baseWorld.Config.TurnDays = SmoothCalendar.ExpectedDays(baseWorld);
        baseWorld.Config.FissionEnabled = true;
        baseWorld.Config.NeolithicFishingEnabled = true;
        baseWorld.Config.CorrectedAquaticSeasonalPressureEnabled = true;
        baseWorld.Config.NeolithicSailingEnabled = true;

        var c0 = AddNeolithicVillage(baseWorld, 0, 3, 6, population: 80, copperWorking: true, kilnFiring: true);
        var c1 = AddNeolithicVillage(baseWorld, 1, 7, 6, population: 70, copperWorking: false, kilnFiring: true);
        var c2 = AddNeolithicVillage(baseWorld, 2, 11, 6, population: 75, copperWorking: true, kilnFiring: true);
        var c3 = AddNeolithicVillage(baseWorld, 3, 15, 6, population: 65, copperWorking: false, kilnFiring: false);

        foreach (var c in baseWorld.Camps)
        {
            foreach (int t in baseWorld.Map.Radius(c.Tile, 1))
            {
                baseWorld.Resources.Stone[t] = 300;
                baseWorld.Resources.Clay[t] = 300;
                baseWorld.Resources.Wood[t] = 900;
            }
            c.Inventory.HandTools = 20;
            c.Inventory.Cloth = c.Player == 1 ? 250 : 60;
            c.Inventory.HousingMaterial = c.Player == 2 ? 60 : 15;
            c.EconomicLabor = new EconomicLaborPlan { LabourPriceSet = true, LabourPrice = 0.5 };
        }
        AddCopperBody(baseWorld, c0.Tile, 1, quantity: 50000, parts: 2500);
        CopperEconomy.CommitSmelter(baseWorld, c0, 2.0, baseWorld.Days);
        c0.Inventory.CopperOre = 40;
        c0.Inventory.CopperIngots = 18;
        c0.Inventory.CopperTools = 6;
        foreach (var a in baseWorld.Camps)
            foreach (var b in baseWorld.Camps)
                if (a != b) Remember(baseWorld, a, b);
        baseWorld.MaterialIndex = null;
        baseWorld.TradeCorridors = null;

        byte[] snapshot = SaveCodec.Save(baseWorld);
        var wSeq = SaveCodec.Load(snapshot);
        var wDesk = SaveCodec.Load(snapshot);
        var wRev = SaveCodec.Load(snapshot);
        var wMid = SaveCodec.Load(snapshot);

        var seqExec = new PhaseExecution(1);
        var deskExec = PhaseExecution.Desktop;
        var revExec = new PhaseExecution(4, 1, true, 1);

        var rSeq = new TurnResolver(seqExec);
        var rDesk = new TurnResolver(deskExec);
        var rRev = new TurnResolver(revExec);
        var rMid = new TurnResolver(seqExec);

        for (int turn = 0; turn < 4; turn++)
        {
            var empty = new Dictionary<int, List<Order>>();
            rSeq.Resolve(wSeq, TurnPlanner.Prepare(wSeq, empty, null, seqExec));
            rDesk.Resolve(wDesk, TurnPlanner.Prepare(wDesk, empty, null, deskExec));
            rRev.Resolve(wRev, TurnPlanner.Prepare(wRev, empty, null, revExec));
            rMid.Resolve(wMid, TurnPlanner.Prepare(wMid, empty, null, seqExec));
            if (turn == 1)
                wMid = SaveCodec.Load(SaveCodec.Save(wMid));
        }

        string fpSeq = SaveCodec.Fingerprint(wSeq);
        Check(SaveCodec.Fingerprint(wDesk) == fpSeq, "PhaseExecution.Desktop matches sequential Fingerprint bit-identically");
        Check(SaveCodec.Fingerprint(wRev) == fpSeq, "reversed-partition parallel PhaseExecution matches sequential Fingerprint bit-identically");
        Check(SaveCodec.Fingerprint(wMid) == fpSeq, "mid-run save/load continuation matches continuous run bit-identically");

        string SummarizeHistory(WorldState w) => string.Join("|",
            w.History.Select(h =>
                h.Turn + ":"
                + string.Join(",", h.Production.Select(p => p.Camp + "/" + p.Good + "/" + p.Output.ToString("R") + "/" + p.CopperOre.ToString("R") + "/" + p.CopperIngots.ToString("R") + "/" + p.CopperToolsConsumed.ToString("R") + "/" + p.CopperIngotsRecovered.ToString("R")))
                + ";"
                + string.Join(",", h.Trades.Select(t => t.Requester + ">" + t.Responder + "/" + t.Want + "/" + t.Give + "/" + t.WantQuantity.ToString("R") + "/" + t.GiveQuantity.ToString("R")))));

        string hSeq = SummarizeHistory(wSeq);
        Check(SummarizeHistory(wDesk) == hSeq && SummarizeHistory(wRev) == hSeq && SummarizeHistory(wMid) == hSeq,
            "all TurnRecord production and trade receipts match bit-identically across sequential, parallel, and mid-run save/load");
    }
}
