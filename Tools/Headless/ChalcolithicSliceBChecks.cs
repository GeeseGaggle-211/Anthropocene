using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Anthropocene.Simulation;

// Deterministic verification suite (#86, --chalcolithic-b-only) for Chalcolithic Slice B
// (Docs/ChalcolithicSliceBContract.md §8.2): opt-in bit-exactness, config/Slice-A save compatibility,
// baseline Neolithic vs Copper escalation, fortification tiers/lifecycle/deterrence, SmoothCalendar
// dt-invariance, physical combat mortality & detached-hunter isolation, loot priority/corridors/non-husbandry
// herds, fixed-capital destruction & indirect cascade, conserved captives lifecycle & stratification push,
// orthogonal (P, M) archetypes & reversible hysteresis, symmetric M pole trade-offs, observation-safe dated
// military intel & Schema 32, DemandControl survival sanctity & MartialAusterity, unified orders/flight evasion/
// non-degenerate AI, and SaveCodec roundtrip + parallel determinism.
internal static class ChalcolithicSliceBChecks
{
    private static int checks;

    private static void Check(bool ok, string why)
    {
        checks++;
        if (!ok) throw new Exception("ChalcolithicSliceB: " + why);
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
        throw new Exception("ChalcolithicSliceB: expected " + typeof(TException).Name + " — " + why);
    }

    public static int Run()
    {
        checks = 0;
        LegacyAndSliceAOptInBitExactness();
        ConfigValidationAndSliceASaveCompatibility();
        BaselineNeolithicVsCopperEscalation();
        FortificationTiersLifecycleAndDeterrence();
        SmoothCalendarDtInvariance();
        CombatDeathsDemographyAndHunterIsolation();
        LootPriorityDistanceDecayAndNonHusbandryHerds();
        FixedCapitalDestructionAndIndirectCascade();
        CaptivesLifecycleConservationAndStratification();
        MartialEthosOrthogonalityAndHysteresis();
        SymmetricPoleTradeOffs();
        ObservationSafeDatedMilitaryIntelAndSchema32();
        DemandControlSurvivalSanctityAndMartialAusterity();
        UnifiedOrdersFlightEvasionAndNonDegenerateAI();
        SaveCodecRoundtripAndParallelDeterminism();
        Console.WriteLine("PASS: " + checks + " Chalcolithic Slice B assertions");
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
        bool warfare,
        int players = 2,
        int width = 24,
        int height = 16,
        bool withResources = true,
        bool expeditions = false,
        bool trade = false,
        bool physicalDemography = true,
        bool civic = false)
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
        cfg.TradeListLength = 4;
        cfg.ContactExpiryTurns = 50;
        cfg.EconomicAllocation = EconomicAllocationStrategy.DemandControl;
        cfg.DemographicModel = physicalDemography ? DemographicModel.PhysicalMortalityV1 : DemographicModel.LegacyQoLNetGrowth;
        cfg.QoLMortalityEnabled = false;
        cfg.Neolithic.SpecialistScaleMaxBonus = 0;
        cfg.Kilns = new KilnSettings();
        cfg.Preservation = new FoodPreservationSettings();
        cfg.Expeditions = expeditions ? new ExpeditionSettings() : null;
        cfg.Civic = civic
            ? new CivicGovernanceSettings
            {
                Enabled = true,
                SanitationEnabled = true,
                CooperativeInstitutionsEnabled = true,
                StratificationFeedbackStrength = 0.20
            }
            : null;
        cfg.Chalcolithic = chalcolithic
            ? new ChalcolithicSettings { Enabled = true, WarfareEnabled = warfare }
            : null;

        var w = new WorldState
        {
            Seed = 419,
            Turn = 4,
            Days = 2000,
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
        bool kilnFiring = true,
        bool husbandry = false,
        bool construction = true,
        bool sailing = false)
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
            PlantFood = 25000,
            AnimalFood = 5000,
            RudimentaryExpectation = 0.5,
            FoodNeedsMetRatio = 1.0,
            WaterNeedsMetRatio = 1.0,
            ClothPerCapita = 1.0,
            HousingPerCapita = 1.0,
            QoL = 0.70,
            EconomyAutomationTurns = -1
        };
        camp.Inventory.Cloth = population * 3.0;
        camp.Inventory.HandTools = 25;
        camp.Inventory.Tools = 10;
        camp.Inventory.Pots = 25;
        camp.Inventory.HousingMaterial = 40;
        w.Camps.Add(camp);
        Ownership.Bind(w);
        camp.Technology = Technology.Cultivation;
        camp.Technologies[(int)Technology.Cultivation] = true;
        if (husbandry) camp.Technologies[(int)Technology.AnimalHusbandry] = true;
        if (sailing) camp.Technologies[(int)Technology.Watercraft] = true;
        camp.People.Progression.Era = Era.Neolithic;
        camp.People.Policy = new PolicyState();
        foreach (string tech in NeolithicTech.FirstTier)
        {
            if (tech == NeolithicTech.Construction && !construction) continue;
            if (!camp.People.NeolithicTechnologies.Contains(tech))
                camp.People.NeolithicTechnologies.Add(tech);
        }
        if (kilnFiring && !camp.People.NeolithicTechnologies.Contains(NeolithicTech.KilnFiring))
            camp.People.NeolithicTechnologies.Add(NeolithicTech.KilnFiring);
        if (copperWorking && !camp.People.NeolithicTechnologies.Contains(NeolithicTech.CopperWorking))
            camp.People.NeolithicTechnologies.Add(NeolithicTech.CopperWorking);
        if (sailing && !camp.People.NeolithicTechnologies.Contains(NeolithicTech.Sailing))
            camp.People.NeolithicTechnologies.Add(NeolithicTech.Sailing);
        NeolithicProduction.AddFixedHousing(w, camp, Math.Max(1.0, population / Math.Max(1.0, w.Config.Neolithic.HousingPeoplePerUnit)), w.Days);
        ContactKnowledge.MemoryOf(w, camp.People);
        return camp;
    }

    private static void AddCopperBody(
        WorldState w,
        int tile,
        long bodyId,
        double quantity = 50000,
        ushort parts = 2500)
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
                    Exposure = 10000,
                    Burial = BurialDepth.Surface,
                    Setting = MarineSetting.Land
                }
            }
        };
        var list = w.Resources.Bodies != null ? w.Resources.Bodies.ToList() : new List<DepositBody>();
        list.Add(body);
        w.Resources.Bodies = list.ToArray();
        w.MaterialIndex = null;
    }

    private static SettlementContact Remember(WorldState w, Camp observer, Camp other, bool populateIntel = false)
    {
        var mem = ContactKnowledge.MemoryOf(w, observer.People);
        mem.Upsert(other.Id, other.Player, other.Tile, w.Turn, ContactSource.Sighting);
        var contact = mem.Find(other.Id);
        if (populateIntel && WarfareEconomy.Enabled(w))
            WarfareEconomy.PopulateIntel(w, contact, other, w.Turn);
        return contact;
    }

    private static double WorldCopperMass(WorldState w)
    {
        var ch = w.Config.Chalcolithic;
        return w.Camps.Sum(c =>
            c.Inventory.CopperOre / ch.OrePerIngot
            + c.Inventory.CopperIngots
            + c.Inventory.CopperTools * ch.IngotsPerCopperTool
            + c.Inventory.CopperWeapons * ch.IngotsPerCopperWeapon);
    }

    private static int TotalLinkedPopulation(WorldState w)
        => w.Camps.Sum(c => w.LinkedPopulation(c));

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

    // ---- 1. LegacyAndSliceAOptInBitExactness ----

    private static void LegacyAndSliceAOptInBitExactness()
    {
        // WorkforceRoles contract: Retinue is in All ONLY, strictly excluded from Specialists and Extractors.
        Check(WorkforceRoles.All.Contains(WorkforceRoles.Retinue),
            "WorkforceRoles.All includes Retinue");
        Check(!WorkforceRoles.Specialists.Contains(WorkforceRoles.Retinue) && WorkforceRoles.Specialists.Length == 5,
            "WorkforceRoles.Specialists strictly excludes Retinue and retains 5 crafting roles");
        Check(!WorkforceRoles.Extractors.Contains(WorkforceRoles.Retinue),
            "WorkforceRoles.Extractors strictly excludes Retinue");

        // Adaptive UI labels for Retinue based on M and P.
        Check(WorkforceRoles.Label(WorkforceRoles.Retinue, new Camp { CivicMartialEthos = -0.30 }) == "Guard",
            "Retinue label at M <= -0.20 is Guard");
        Check(WorkforceRoles.Label(WorkforceRoles.Retinue, new Camp { CivicStratification = -0.30, CivicMartialEthos = 0.30 }) == "Warband",
            "Retinue label at P <= -0.20 && M >= 0.20 is Warband");
        Check(WorkforceRoles.Label(WorkforceRoles.Retinue, new Camp { CivicStratification = 0.30, CivicMartialEthos = 0.30 }) == "Retinue",
            "Retinue label at stratified martial state is Retinue");

        // Gate combinations: null, Enabled=false+WarfareEnabled=true, Enabled=true+WarfareEnabled=false all disable warfare.
        Check(!WarfareEconomy.Enabled((SimulationConfig)null), "null config disables warfare");
        Check(!WarfareEconomy.Enabled(new SimulationConfig { Chalcolithic = null }), "Chalcolithic==null disables warfare");
        Check(!WarfareEconomy.Enabled(new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = false, WarfareEnabled = true } }),
            "Enabled=false with WarfareEnabled=true still disables warfare");
        Check(!WarfareEconomy.Enabled(new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = false } }),
            "Slice A only (WarfareEnabled=false) disables warfare");
        Check(WarfareEconomy.Enabled(new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true } }),
            "Enabled=true && WarfareEnabled=true enables warfare");

        WorldState MakeFixture(ChalcolithicSettings ch)
        {
            var w = BuildWorld(false, false, players: 2, withResources: true, expeditions: true, trade: true, physicalDemography: true, civic: true);
            w.Config.Chalcolithic = ch;
            var a = AddNeolithicVillage(w, 0, 5, 6, population: 70, copperWorking: true, kilnFiring: true);
            var b = AddNeolithicVillage(w, 1, 8, 6, population: 70, copperWorking: true, kilnFiring: true);
            a.Inventory.Cloth = 250;
            a.Inventory.HousingMaterial = 40;
            b.Inventory.Cloth = 30;
            b.Inventory.HousingMaterial = 90;
            foreach (int t in w.Map.Radius(a.Tile, 1)) { w.Resources.Stone[t] = 300; w.Resources.Clay[t] = 300; w.Resources.Wood[t] = 600; }
            foreach (int t in w.Map.Radius(b.Tile, 1)) { w.Resources.Stone[t] = 300; w.Resources.Clay[t] = 300; w.Resources.Wood[t] = 600; }
            AddCopperBody(w, a.Tile, 1);
            Remember(w, a, b);
            Remember(w, b, a);
            return w;
        }

        var wNull = MakeFixture(null);
        var wOffFlag = MakeFixture(new ChalcolithicSettings { Enabled = false, WarfareEnabled = true });
        var wSliceA = MakeFixture(new ChalcolithicSettings { Enabled = true, WarfareEnabled = false });

        // Recipes exclude Slice B craft goods whenever WarfareEnabled is off.
        foreach (var w in new[] { wNull, wOffFlag, wSliceA })
        {
            var goods = NeolithicProduction.Recipes(w.Config).Select(r => r.Good).ToArray();
            Check(!goods.Contains(CraftGood.FortificationConstruction)
                && !goods.Contains(CraftGood.FortificationMaintenance)
                && !goods.Contains(CraftGood.CopperWeapons),
                "disabled warfare excludes Fortification and CopperWeapons recipes");
            Check(!Trade.Descriptor(TradeGood.CopperWeapons).Active(w.Config),
                "TradeGood.CopperWeapons is inactive when warfare is disabled");
        }
        Check(NeolithicProduction.Recipes(wSliceA.Config).Any(r => r.Good == CraftGood.CopperTools),
            "Slice-A-only world keeps CopperTools active while warfare is off");

        // OrderRules rejects MartialFocus, SecurityPosture, LaunchRaid, and Retinue assignment when !WarfareEnabled.
        var builder = new AgentObservationBuilder();
        foreach (var w in new[] { wNull, wSliceA })
        {
            var obs = builder.Build(w, 0);
            Check(!obs.WarfareEnabled && !obs.Settlements[0].WarfareEnabled, "observation WarfareEnabled is false when disabled");
            Check((obs.Settlements[0].RaidTargetCamps ?? Array.Empty<int>()).Length == 0, "RaidTargetCamps is empty when warfare is disabled");
            Check(OrderRules.Validate(obs, new Order(OrderKind.MartialFocus, w.Camps[0].Id, target: (int)MartialFocus.Martial)) != null,
                "OrderRules rejects MartialFocus when warfare is disabled");
            Check(OrderRules.Validate(obs, new Order(OrderKind.SecurityPosture, w.Camps[0].Id, target: (int)SecurityPosture.Alert)) != null,
                "OrderRules rejects SecurityPosture when warfare is disabled");
            Check(OrderRules.Validate(obs, new Order(OrderKind.LaunchRaid, w.Camps[0].Id, target: w.Camps[1].Id)) != null,
                "OrderRules rejects LaunchRaid when warfare is disabled");
            var econRetinue = EconomicIntent.From(w.Camps[0]);
            econRetinue.Assignments.Add(new PopulationAssignment { Role = WorkforceRoles.Retinue, Population = 3 });
            Check(OrderRules.Validate(obs, new Order(OrderKind.Economy, w.Camps[0].Id) { Economy = econRetinue }) != null,
                "OrderRules rejects Retinue workforce assignment when warfare is disabled");
        }

        // Legacy null vs Enabled=false+WarfareEnabled=true bit-exact observations and multi-turn resolution.
        string jsonNull = ObservationContract.Serialize(builder.Build(wNull, 0), wNull.Camps[0].Mandate);
        string jsonOff = ObservationContract.Serialize(builder.Build(wOffFlag, 0), wOffFlag.Camps[0].Mandate);
        Check(jsonNull == jsonOff, "null Chalcolithic and Enabled=false serialize bit-identical observations");

        var resolver = new TurnResolver(new PhaseExecution(1));
        for (int turn = 0; turn < 2; turn++)
        {
            var rNull = resolver.Resolve(wNull, new Dictionary<int, List<Order>>());
            var rOff = resolver.Resolve(wOffFlag, new Dictionary<int, List<Order>>());
            var rSliceA = resolver.Resolve(wSliceA, new Dictionary<int, List<Order>>());
            Check(rNull.Raids == null && rOff.Raids == null && rSliceA.Raids == null,
                "disabled warfare produces null TurnRecord.Raids");
        }
        wOffFlag.Config.Chalcolithic = null;
        Check(SaveCodec.Fingerprint(wNull) == SaveCodec.Fingerprint(wOffFlag),
            "Enabled=false+WarfareEnabled=true produces bit-exact Fingerprint to Chalcolithic==null");

        // Slice-A-only leaves all Slice B authoritative camp/world state completely untouched.
        Check(wSliceA.Fortifications == null, "Slice-A-only world never creates Fortifications");
        Check(wSliceA.Camps.All(c => c.Captives == 0 && c.CivicMartialEthos == 0 && c.PredatorReputation == 0
            && CultivationEconomy.Workers(c, WorkforceRoles.Retinue) == 0),
            "Slice-A-only world leaves captives, M, PredatorReputation, and Retinue at zero");
    }

    // ---- 2. ConfigValidationAndSliceASaveCompatibility ----

    private static void ConfigValidationAndSliceASaveCompatibility()
    {
        string chalcoPath = FindResourceFile("ChalcolithicOpeningConfig.json");
        string openingPath = FindResourceFile("OpeningConfig.json");
        string chalcoText = File.ReadAllText(chalcoPath);
        string openingText = File.ReadAllText(openingPath);

        Check(Regex.IsMatch(chalcoText, "\"Chalcolithic\"\\s*:\\s*\\{"),
            "ChalcolithicOpeningConfig.json contains Chalcolithic block");
        Check(!Regex.IsMatch(openingText, "\"Chalcolithic\"\\s*:\\s*\\{"),
            "OpeningConfig.json omits Chalcolithic block");

        var options = new JsonSerializerOptions { IncludeFields = true };
        var cfg = JsonSerializer.Deserialize<SimulationConfig>(chalcoText, options);
        Check(cfg != null, "ChalcolithicOpeningConfig.json deserializes cleanly");
        cfg.Validate(); checks++;

        Check(cfg.Chalcolithic != null && cfg.Chalcolithic.Enabled && cfg.Chalcolithic.WarfareEnabled && WarfareEconomy.Enabled(cfg),
            "ChalcolithicOpeningConfig.json enables Chalcolithic warfare");
        var ch = cfg.Chalcolithic;
        Near(ch.IngotsPerCopperWeapon, 1.0, "profile IngotsPerCopperWeapon");
        Near(ch.CopperWeaponRetinueBonus, 0.85, "profile CopperWeaponRetinueBonus");
        Near(ch.ArsenicalWeaponBonus, 0.25, "profile ArsenicalWeaponBonus");
        Near(ch.CopperWeaponMilitiaBonus, 0.40, "profile CopperWeaponMilitiaBonus");
        Near(ch.FortificationTier1PerSqrtPop, 2.0, "profile FortificationTier1PerSqrtPop");
        Near(ch.FortificationTier2PerSqrtPop, 4.5, "profile FortificationTier2PerSqrtPop");
        Near(ch.FortificationTier1DefenseBonus, 0.75, "profile FortificationTier1DefenseBonus");
        Near(ch.FortificationTier2DefenseBonus, 2.00, "profile FortificationTier2DefenseBonus");
        Check(ch.BaseRaidRange == 5 && ch.RiverRaidRangeBonus == 3 && ch.SailingRaidRangeBonus == 4,
            "profile raid ranges match contract §2.2");
        Near(ch.RetinueCombatWeight, 3.2, "profile RetinueCombatWeight");
        Near(ch.MaxRetinueFraction, 0.15, "profile MaxRetinueFraction");
        Near(ch.AusterityMaxRetinueFraction, 0.22, "profile AusterityMaxRetinueFraction");
        Near(ch.CaptivesPerGuardRetinue, 6.5, "profile CaptivesPerGuardRetinue");
        Near(ch.MartialRelaxationRate, 0.022, "profile MartialRelaxationRate");
        Near(ch.MartialFeedbackStrength, 0.20, "profile MartialFeedbackStrength");
        Near(ch.DaughterMartialRetention, 0.60, "profile DaughterMartialRetention");

        Check(!new ChalcolithicSettings().WarfareEnabled,
            "default ChalcolithicSettings.WarfareEnabled is false");

        // Invalid warfare bounds throw ArgumentException when WarfareEnabled == true.
        Action<ChalcolithicSettings>[] invalidMutations =
        {
            s => s.IngotsPerCopperWeapon = 0,
            s => s.CopperWeaponOutputPerBaseDays = -1,
            s => s.WeaponsPerRetinue = double.NaN,
            s => s.CopperWeaponRetinueBonus = 3.5,
            s => s.ArsenicalWeaponBonus = -0.1,
            s => s.CopperWeaponMilitiaBonus = 2.5,
            s => s.WeaponCombatWearPerYear = 0.60,
            s => s.WeaponPeacetimeWearPerYear = 0.25,
            s => s.FortificationTier1PerSqrtPop = 0,
            s => s.FortificationTier2PerSqrtPop = 1.5, // <= Tier1
            s => s.FortificationTier2MinComplexity = 1.2,
            s => s.FortificationTier2NonCivicMinPop = 10,
            s => s.FortificationTier1DecayPerYear = 0,
            s => s.FortificationTier2DecayPerYear = -0.01,
            s => s.FortificationBuildBuilderYears = double.PositiveInfinity,
            s => s.FortificationBuildHousingMaterials = -0.5,
            s => s.FortificationTier1DefenseBonus = 3.5,
            s => s.FortificationTier2DefenseBonus = 0.5, // < Tier1
            s => s.FortificationTier2GarrisonFloor = 5.0, // < Tier1
            s => s.BaseRaidRange = 1,
            s => s.BaseRaidRange = 13,
            s => s.RiverRaidRangeBonus = 13,
            s => s.SailingRaidRangeBonus = -1,
            s => s.RiverRaidDistanceMultiplier = 0,
            s => s.SailingRaidDistanceMultiplier = 1.2,
            s => s.RetinueCombatWeight = 0.5,
            s => s.MaxRetinueFraction = 0.40,
            s => s.AusterityMaxRetinueFraction = 0.10, // < MaxRetinueFraction
            s => s.RaidMilitiaLaborDutyShare = 0.80,
            s => s.RaidVarianceHalfWidth = 0.40,
            s => s.RaidHerdLootRatePerYear = 0.30,
            s => s.RaidMaxHerdLootFraction = 0.95,
            s => s.RaidCaptureRatePerYear = 0.20,
            s => s.RaidMaxCaptureFraction = 0.55,
            s => s.RaidGoodsLootRatePerYear = 0.30,
            s => s.RaidDestructionRatePerYear = 0.25,
            s => s.RaidMaxDestructionFraction = 0.85,
            s => s.RaidBaseCombatMortalityRate = 0.12,
            s => s.RaidMaxMortalityRate = 0.005, // < Base
            s => s.CaptivesPerGuardRetinue = 0,
            s => s.CaptiveFortificationPolicingReduction = 0.80,
            s => s.CaptiveBaseEscapeRatePerYear = 0.55,
            s => s.CaptiveAssimilationRatePerYear = 0.25,
            s => s.CaptiveStratificationPush = 0.65,
            s => s.CaptiveEscapeReturnRange = 0,
            s => s.CaptiveEscapeRefugeRange = 25,
            s => s.MartialRelaxationRate = 0,
            s => s.MartialFeedbackStrength = 0.35,
            s => s.MartialFocusSteeringShift = 0.80,
            s => s.DaughterMartialRetention = 1.1,
            s => s.MartialTradeFrictionScale = 0.80,
            s => s.PredatorTradeFrictionScale = 1.1,
            s => s.MartialImmigrationFriction = 0.20,
            s => s.PredatorImmigrationFriction = 0.25,
            s => s.MartialCohesionSensitivity = 0.30,
            s => s.IdleWarriorFeudPenalty = 0.40,
            s => s.RaidExposureRelaxationRate = double.NaN
        };
        for (int i = 0; i < invalidMutations.Length; i++)
        {
            var badCfg = new SimulationConfig
            {
                Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true }
            };
            invalidMutations[i](badCfg.Chalcolithic);
            ExpectThrows<ArgumentException>(() => badCfg.Validate(), "invalid warfare case " + i + " rejected");
        }

        // Invalid warfare parameters do NOT throw when WarfareEnabled == false (Slice A config compatibility).
        var sliceACfg = new SimulationConfig
        {
            Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = false, BaseRaidRange = 0, IngotsPerCopperWeapon = 0 }
        };
        sliceACfg.Validate(); checks++;

        // Simulated Slice-A save: strip EVERY [OptionalField] Slice B element from serialized ChalcolithicSettings XML.
        var serializer = new DataContractSerializer(typeof(SimulationConfig));
        string xml;
        using (var ms = new MemoryStream())
        {
            serializer.WriteObject(ms, new SimulationConfig
            {
                Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true }
            });
            xml = Encoding.UTF8.GetString(ms.ToArray());
        }
        var sliceBFields = typeof(ChalcolithicSettings)
            .GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Where(f => Attribute.IsDefined(f, typeof(OptionalFieldAttribute)))
            .Select(f => f.Name)
            .ToArray();
        Check(sliceBFields.Length >= 60, "ChalcolithicSettings marks all Slice B parameters with [OptionalField]");

        string sliceAXml = xml;
        for (int i = 0; i < sliceBFields.Length; i++)
        {
            string name = sliceBFields[i];
            sliceAXml = Regex.Replace(sliceAXml, "<" + name + ">.*?</" + name + ">", "", RegexOptions.Singleline);
        }
        Check(!sliceAXml.Contains("<WarfareEnabled>") && !sliceAXml.Contains("<IngotsPerCopperWeapon>"),
            "simulated Slice-A save XML omits all Slice B elements");

        using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(sliceAXml)))
        {
            var loaded = (SimulationConfig)serializer.ReadObject(ms);
            Check(loaded.Chalcolithic != null && loaded.Chalcolithic.Enabled && !loaded.Chalcolithic.WarfareEnabled,
                "Slice-A save deserializes with Enabled=true and WarfareEnabled=false");
            loaded.Validate(); checks++;
            Near(loaded.Chalcolithic.IngotsPerCopperWeapon, 1.0, "OnDeserializing restores IngotsPerCopperWeapon");
            Near(loaded.Chalcolithic.FortificationTier1PerSqrtPop, 2.0, "OnDeserializing restores FortificationTier1PerSqrtPop");
            Near(loaded.Chalcolithic.MartialRelaxationRate, 0.022, "OnDeserializing restores MartialRelaxationRate");
            Near(loaded.Chalcolithic.CaptivesPerGuardRetinue, 6.5, "OnDeserializing restores CaptivesPerGuardRetinue");
            Check(loaded.Chalcolithic.BaseRaidRange == 5, "OnDeserializing restores BaseRaidRange");

            // Enabling warfare on the migrated Slice-A config validates cleanly with zero missing-field exceptions.
            loaded.Chalcolithic.WarfareEnabled = true;
            loaded.Validate(); checks++;
        }
    }

    // ---- 3. BaselineNeolithicVsCopperEscalation ----

    private static void BaselineNeolithicVsCopperEscalation()
    {
        // Part A: Pre-CopperWorking settlements build Tier-1 Ditch & Palisade and execute baseline stone/militia raids.
        var wPre = BuildWorld(true, true, players: 2, withResources: false, trade: false, physicalDemography: true);
        var attPre = AddNeolithicVillage(wPre, 0, 5, 6, population: 150, copperWorking: false, kilnFiring: false, construction: false);
        var defPre = AddNeolithicVillage(wPre, 1, 7, 6, population: 50, copperWorking: false, kilnFiring: false, construction: false);
        attPre.EconomyAutomationTurns = 0;
        defPre.EconomyAutomationTurns = 0;
        Remember(wPre, attPre, defPre, populateIntel: true);
        Remember(wPre, defPre, attPre, populateIntel: true);

        Check(!attPre.People.HasTech(NeolithicTech.CopperWorking) && !defPre.People.HasTech(NeolithicTech.CopperWorking),
            "pre-copper fixture has zero CopperWorking tech");
        Check(WarfareEconomy.FortificationTier1Unlocked(wPre, defPre),
            "Tier-1 Ditch & Palisade unlocks for pre-CopperWorking Neolithic camp without Construction");

        // Pre-CopperWorking camp can build Tier-1 walls directly.
        var wallRec = new TurnRecord { StartDays = wPre.Days, Duration = wPre.Config.TurnDays };
        IReadOnlyDictionary<CraftGood, double> wallCeil = new Dictionary<CraftGood, double> { [CraftGood.FortificationConstruction] = 10.0 };
        var wallOrder = new ProductionOrder(new[] { CraftGood.FortificationConstruction }, wallCeil);
        NeolithicProduction.SetInfrastructureDemand(wallOrder, CraftGood.FortificationConstruction, 10.0);
        double builtPre = ProduceDirect(wPre, defPre, CraftGood.FortificationConstruction, 10.0, wallRec, WorkforceRoles.Craftsperson, order: wallOrder);
        Check(builtPre > 0.5, "pre-CopperWorking settlement constructs Tier-1 FortificationConstruction without CopperWorking");

        // Pre-CopperWorking camp CANNOT cast CopperWeapons.
        attPre.Inventory.CopperIngots = 10.0;
        var badCastRec = new TurnRecord { StartDays = wPre.Days, Duration = wPre.Config.TurnDays };
        double badCast = ProduceDirect(wPre, attPre, CraftGood.CopperWeapons, 5.0, badCastRec, WorkforceRoles.Toolmaker);
        Near(badCast, 0.0, "pre-CopperWorking camp cannot cast CopperWeapons");
        attPre.Inventory.CopperIngots = 0;

        // Pre-CopperWorking stone/militia LaunchRaid resolves through full TurnResolver.
        var preResolver = new TurnResolver(new PhaseExecution(1));
        var preOrders = new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.LaunchRaid, attPre.Id, target: defPre.Id) }
        };
        var rPre = preResolver.Resolve(wPre, preOrders);
        Check(rPre.Raids != null && rPre.Raids.Count == 1, "pre-CopperWorking LaunchRaid emits one RaidReport");
        var rrPre = rPre.Raids[0];
        Check(rrPre.Attacker == attPre.Id && rrPre.Defender == defPre.Id && rrPre.AttackerMilitia > 0
            && (rrPre.Status == "Raided" || rrPre.Status == "Sacked"),
            "pre-CopperWorking stone/militia force successfully raids weaker unfortified settlement (" + rrPre.Status + ")");

        // Part B: CopperWeapons casting, Arsenical mastery escalation, and exact 85% wear/recast mass conservation.
        WorldState MakeDuel(int retinue, double weapons, double masteryExp)
        {
            var w = BuildWorld(true, true, players: 2, withResources: false, trade: false, physicalDemography: true);
            w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
            var a = AddNeolithicVillage(w, 0, 5, 6, population: 100, copperWorking: true, kilnFiring: true);
            var d = AddNeolithicVillage(w, 1, 7, 6, population: 100, copperWorking: true, kilnFiring: true);
            a.EconomyAutomationTurns = 0;
            d.EconomyAutomationTurns = 0;
            if (retinue > 0) a.Workforce.Assign(WorkforceRoles.Retinue, retinue, a.Population);
            a.Inventory.CopperWeapons = weapons;
            a.People.CraftExperience[CopperEconomy.MasteryKey] = masteryExp;
            Remember(w, a, d, populateIntel: true);
            Remember(w, d, a, populateIntel: true);
            return w;
        }

        var wStone = MakeDuel(0, 0, 0);
        var wRetinueStone = MakeDuel(12, 0, 0);
        var wRetinueCopper = MakeDuel(12, 16, 0);
        var wRetinueArsenical = MakeDuel(12, 16, wStone.Config.Chalcolithic.MasteryThreshold);

        double pStone = WarfareEconomy.ProjectedOffensivePower(wStone, wStone.Camps[0], wStone.Camps[1].Tile);
        double pRetStone = WarfareEconomy.ProjectedOffensivePower(wRetinueStone, wRetinueStone.Camps[0], wRetinueStone.Camps[1].Tile);
        double pRetCopper = WarfareEconomy.ProjectedOffensivePower(wRetinueCopper, wRetinueCopper.Camps[0], wRetinueCopper.Camps[1].Tile);
        double pRetArsenical = WarfareEconomy.ProjectedOffensivePower(wRetinueArsenical, wRetinueArsenical.Camps[0], wRetinueArsenical.Camps[1].Tile);
        Check(pRetStone > pStone * 1.4, "Retinue multiplies projected offensive power over pure militia");
        Check(pRetCopper > pRetStone * 1.4, "CopperWeapons substantially multiply Retinue offensive power");
        Check(pRetArsenical > pRetCopper * 1.08, "full arsenical mastery further boosts copper-armed Retinue power");

        // Casting CopperWeapons conserves global copper mass to <= 1e-9.
        var wCast = MakeDuel(10, 0, 0);
        var ch = wCast.Config.Chalcolithic;
        wCast.Camps[0].Inventory.CopperIngots = 15.0;
        double mass0 = WorldCopperMass(wCast);
        var castRec = new TurnRecord { StartDays = wCast.Days, Duration = wCast.Config.TurnDays };
        double castOut = ProduceDirect(wCast, wCast.Camps[0], CraftGood.CopperWeapons, 8.0, castRec, WorkforceRoles.Toolmaker);
        Near(castOut, 8.0, "CopperWeapons recipe casts requested quantity");
        Near(wCast.Camps[0].Inventory.CopperWeapons, 8.0, "CopperWeapons credited to CampInventory");
        Near(wCast.Camps[0].Inventory.CopperIngots, 7.0, "CopperIngots debited by IngotsPerCopperWeapon");
        Near(WorldCopperMass(wCast), mass0, "casting CopperWeapons conserves global copper mass to <= 1e-9");

        // Paired stone vs copper raid breach comparison + combat wear recasting mass conservation.
        var recStone = new TurnRecord { Turn = wStone.Turn, StartDays = wStone.Days, Duration = wStone.Config.TurnDays };
        var planStone = WarfareEconomy.PlanRaids(wStone, new[] { new Order(OrderKind.LaunchRaid, wStone.Camps[0].Id, target: wStone.Camps[1].Id) });
        WarfareEconomy.ResolveRaids(wStone, planStone, 20.0, recStone, new List<PendingCapture>());

        double massBeforeCombat = WorldCopperMass(wRetinueCopper);
        var recCopper = new TurnRecord { Turn = wRetinueCopper.Turn, StartDays = wRetinueCopper.Days, Duration = wRetinueCopper.Config.TurnDays };
        var planCopper = WarfareEconomy.PlanRaids(wRetinueCopper, new[] { new Order(OrderKind.LaunchRaid, wRetinueCopper.Camps[0].Id, target: wRetinueCopper.Camps[1].Id) });
        WarfareEconomy.ResolveRaids(wRetinueCopper, planCopper, 20.0, recCopper, new List<PendingCapture>());

        var rSt = recStone.Raids[0];
        var rCu = recCopper.Raids[0];
        Check(rCu.OffensivePower > rSt.OffensivePower * 2.0 && rCu.ForceRatio > rSt.ForceRatio * 2.0 && rCu.BreachIntensity > rSt.BreachIntensity,
            "Copper-armed Retinue achieves strictly higher offensive power, force ratio, and breach intensity");
        Check(rCu.AttackerWeaponsWorn > 0 && rCu.AttackerIngotsRecovered > 0,
            "combat wears attacker CopperWeapons and recovers recast CopperIngots");
        Near(rCu.AttackerIngotsRecovered, rCu.AttackerWeaponsWorn * ch.RecastRecoveryFraction * ch.IngotsPerCopperWeapon,
            "combat weapon wear recasts exact 85% back into CopperIngots");
        double totalWorn = rCu.AttackerWeaponsWorn + rCu.DefenderWeaponsWorn;
        Near(WorldCopperMass(wRetinueCopper) - massBeforeCombat,
            -(1.0 - ch.RecastRecoveryFraction) * ch.IngotsPerCopperWeapon * totalWorn,
            "combat weapon wear + recasting satisfies global copper mass conservation to <= 1e-9");

        // Peacetime Retinue weapon wear also recasts exact 85% and conserves global mass to <= 1e-9.
        var wPeace = MakeDuel(12, 12.0, 0);
        double massBeforePeace = WorldCopperMass(wPeace);
        double wepBeforePeace = wPeace.Camps[0].Inventory.CopperWeapons;
        WarfareEconomy.ResolveRaids(wPeace, new List<RaidPlan>(), 20.0, new TurnRecord(), new List<PendingCapture>());
        double peaceWorn = wepBeforePeace - wPeace.Camps[0].Inventory.CopperWeapons;
        double expectedPeaceWorn = 12.0 * (-PhysicalDemography.Expm1(-ch.WeaponPeacetimeWearPerYear * 20.0));
        Near(peaceWorn, expectedPeaceWorn, "peacetime Retinue weapon wear matches exact continuous hazard");
        Near(wPeace.Camps[0].Inventory.CopperIngots, peaceWorn * ch.RecastRecoveryFraction * ch.IngotsPerCopperWeapon,
            "peacetime weapon wear recasts exact 85% into CopperIngots");
        Near(WorldCopperMass(wPeace) - massBeforePeace,
            -(1.0 - ch.RecastRecoveryFraction) * ch.IngotsPerCopperWeapon * peaceWorn,
            "peacetime weapon wear satisfies global copper mass conservation to <= 1e-9");
    }

    // ---- 4. FortificationTiersLifecycleAndDeterrence ----

    private static void FortificationTiersLifecycleAndDeterrence()
    {
        // Part A: Tier-1 & Tier-2 unlock rules (Civic complexity vs non-Civic population threshold) + 0.50 upgrade credit.
        var wCivic = BuildWorld(true, true, players: 1, withResources: false, civic: true);
        var cCiv = AddNeolithicVillage(wCivic, 0, 8, 8, population: 100, copperWorking: false, kilnFiring: false, construction: false);
        Check(WarfareEconomy.FortificationTier1Unlocked(wCivic, cCiv) && !WarfareEconomy.FortificationTier2Unlocked(wCivic, cCiv),
            "Tier-1 unlocked without Construction/CopperWorking; Tier-2 locked without Construction");
        cCiv.People.NeolithicTechnologies.Add(NeolithicTech.Construction);
        cCiv.CivicComplexity = 0.10;
        Check(!WarfareEconomy.FortificationTier2Unlocked(wCivic, cCiv),
            "Tier-2 stays locked in Civic mode below FortificationTier2MinComplexity");
        cCiv.CivicComplexity = wCivic.Config.Chalcolithic.FortificationTier2MinComplexity;
        Check(WarfareEconomy.FortificationTier2Unlocked(wCivic, cCiv),
            "Tier-2 unlocks in Civic mode once Construction and MinComplexity are met");

        var wNoCivic = BuildWorld(true, true, players: 1, withResources: false, civic: false);
        var cNoCiv = AddNeolithicVillage(wNoCivic, 0, 8, 8, population: 80, copperWorking: false, kilnFiring: false, construction: true);
        Check(!WarfareEconomy.FortificationTier2Unlocked(wNoCivic, cNoCiv),
            "Tier-2 stays locked without Civic below FortificationTier2NonCivicMinPop");
        cNoCiv.Population = wNoCivic.Config.Chalcolithic.FortificationTier2NonCivicMinPop;
        Check(WarfareEconomy.FortificationTier2Unlocked(wNoCivic, cNoCiv),
            "Tier-2 unlocks without Civic once village reaches FortificationTier2NonCivicMinPop");

        // Tier-1 -> Tier-2 upgrade gives exact 0.50 structural credit on retained Tier-1 capital.
        WarfareEconomy.CommitFortification(wCivic, cCiv, 20.0, 0, 20.0, false, wCivic.Days);
        Check(WarfareEconomy.FortificationTier(wCivic, cCiv, useActiveIfSet: false) == 1, "initial wall commits at Tier 1");
        double kRet = CivicGovernance.RetainCapital(20.0, wCivic.Config.Chalcolithic.FortificationTier1DecayPerYear, 20.0, 0);
        WarfareEconomy.CommitFortification(wCivic, cCiv, 20.0, 0, 12.0, true, wCivic.Days + 7300);
        Check(WarfareEconomy.FortificationTier(wCivic, cCiv, useActiveIfSet: false) == 2, "upgrade advances site to Tier 2");
        Near(wCivic.Fortifications[cCiv.Tile].Capital, 0.50 * kRet + 12.0,
            "Tier-1 to Tier-2 upgrade preserves 0.50 structural credit plus new build");

        // Part B: CopperTools speed FortificationConstruction & FortificationMaintenance by 2.0x (CopperBuilderMultiplier).
        var wT0 = BuildWorld(true, true, players: 1, withResources: false);
        var wTCu = BuildWorld(true, true, players: 1, withResources: false);
        var cT0 = AddNeolithicVillage(wT0, 0, 8, 8, population: 80, copperWorking: true);
        var cTCu = AddNeolithicVillage(wTCu, 0, 8, 8, population: 80, copperWorking: true);
        cT0.Inventory.CopperTools = 0; cT0.Inventory.Tools = 100; cT0.Inventory.HandTools = 100;
        cTCu.Inventory.CopperTools = 25; cTCu.Inventory.Tools = 100; cTCu.Inventory.HandTools = 100;
        double intervals = wT0.Config.TurnDays / wT0.Config.BaseDays;
        var b0 = new ToolCoverageBudget(wT0, cT0, intervals);
        var bCu = new ToolCoverageBudget(wTCu, cTCu, intervals);
        double buildT0 = b0.Time(CraftGood.FortificationConstruction, 1.0, 10.0);
        double buildTCu = bCu.Time(CraftGood.FortificationConstruction, 1.0, 10.0);
        double maintT0 = b0.Time(CraftGood.FortificationMaintenance, 1.0, 10.0);
        double maintTCu = bCu.Time(CraftGood.FortificationMaintenance, 1.0, 10.0);
        Near(buildT0 / buildTCu, wTCu.Config.Chalcolithic.CopperBuilderMultiplier,
            "CopperTools speed FortificationConstruction by 2.0x", 1e-6);
        Near(maintT0 / maintTCu, wTCu.Config.Chalcolithic.CopperBuilderMultiplier,
            "CopperTools speed FortificationMaintenance by 2.0x", 1e-6);

        // Part C: Fission keeps 100% of Fortifications with parent while splitting CopperWeapons proportionally.
        var wFis = BuildWorld(true, true, players: 1, withResources: true, physicalDemography: false);
        wFis.Config.FissionEnabled = true;
        wFis.Config.FissionHousingRelief = 1;
        wFis.Config.FissionDaughterMargin = 1;
        wFis.Config.FissionRadius = 3;
        wFis.Config.FissionGainThreshold = wFis.Config.FissionGainDiscourage = wFis.Config.FissionGainEncourage = 0;
        var parent = AddNeolithicVillage(wFis, 0, 8, 8, population: 100, copperWorking: true);
        parent.Inventory.CopperWeapons = 20.0;
        wFis.Tiles[parent.Tile].CultivationOperator = parent.Id;
        wFis.Tiles[parent.Tile].CultivationCapital = 0.1;
        wFis.Tiles[parent.Tile].CultivationOperatingFraction = 1.0;
        WarfareEconomy.CommitFortification(wFis, parent, 20.0, 0, 25.0, false, wFis.Days);
        parent.UseActiveFortification = false;
        var pMem = ContactKnowledge.MemoryOf(wFis, parent.People);
        foreach (int tile in wFis.Map.Radius(parent.Tile, 4)) pMem.Explored.Add(tile);
        var fRec = new TurnRecord { Turn = wFis.Turn };
        fRec.Demographics.Add(new DemographicReport { Camp = parent.Id, StartingPopulation = parent.Population, EndingPopulation = parent.Population });
        Fission.Resolve(wFis, fRec, new PhaseExecution(1), new ResolutionMetrics());
        Check(wFis.Camps.Count == 2 && fRec.Fissions.Count == 1, "fission founds daughter camp");
        var daughter = wFis.Camps.Single(c => c.Id != parent.Id);
        double dRatio = daughter.Population / 100.0;
        Check(wFis.Fortifications != null && wFis.Fortifications.Count == 1, "fission never duplicates FortificationSite");
        Near(WarfareEconomy.FortificationCapital(wFis, parent, wFis.Days), 25.0, "parent retains 100% of FortificationSite");
        Near(WarfareEconomy.FortificationCapital(wFis, daughter, wFis.Days), 0.0, "daughter starts with zero fortifications");
        Near(parent.Inventory.CopperWeapons + daughter.Inventory.CopperWeapons, 20.0, "fission conserves CopperWeapons");
        Near(daughter.Inventory.CopperWeapons, 20.0 * dRatio, "fission splits portable CopperWeapons proportionally");

        // Part D: Camp Move releases FortificationSite (Camp = -1), and later occupant does not inherit abandoned capital.
        var wMove = BuildWorld(true, true, players: 2, withResources: false, physicalDemography: false);
        var mover = AddNeolithicVillage(wMove, 0, 8, 8, population: 40, copperWorking: false);
        mover.IsVillage = false;
        mover.EconomyAutomationTurns = 0;
        int oldTile = mover.Tile;
        int nextTile = wMove.Map.At(9, 8);
        var newcomer = AddNeolithicVillage(wMove, 1, 15, 8, population: 40, copperWorking: false);
        newcomer.EconomyAutomationTurns = 0;
        WarfareEconomy.CommitFortification(wMove, mover, 20.0, 0, 18.0, false, wMove.Days);
        mover.UseActiveFortification = false;
        new TurnResolver(new PhaseExecution(1)).Resolve(wMove, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.Move, mover.Id, destination: nextTile) }
        });
        Check(mover.Tile == nextTile, "camp moved to adjacent tile");
        Check(wMove.Fortifications != null && wMove.Fortifications.ContainsKey(oldTile) && wMove.Fortifications[oldTile].Camp == -1,
            "camp move releases FortificationSite with Camp = -1");
        Near(WarfareEconomy.FortificationCapital(wMove, mover, wMove.Days), 0.0, "moved camp loses abandoned fortification");
        newcomer.Tile = oldTile;
        WarfareEconomy.CommitFortification(wMove, newcomer, 20.0, 0, 6.0, false, wMove.Days);
        Near(WarfareEconomy.FortificationCapital(wMove, newcomer, wMove.Days), 6.0,
            "newcomer building on abandoned fortification starts from retained=0");

        // Part E: Non-retroactive within build turn (both direct CommitFortification and full TurnResolver raid).
        var wNonRetro = BuildWorld(true, true, players: 2, withResources: true, physicalDemography: true);
        var attNR = AddNeolithicVillage(wNonRetro, 0, 5, 6, population: 110, copperWorking: false);
        var defNR = AddNeolithicVillage(wNonRetro, 1, 7, 6, population: 100, copperWorking: false, construction: true);
        attNR.EconomyAutomationTurns = 0;
        defNR.EconomyAutomationTurns = -1;
        defNR.RecentRaidExposure = 0.85;
        defNR.SecurityPosture = SecurityPosture.MartialAusterity;
        defNR.Inventory.HousingMaterial = 120;
        defNR.Inventory.Tools = 40;
        foreach (int t in wNonRetro.Map.Radius(defNR.Tile, 1)) { wNonRetro.Resources.Stone[t] = 400; wNonRetro.Resources.Clay[t] = 400; wNonRetro.Resources.Wood[t] = 800; }
        Remember(wNonRetro, attNR, defNR, populateIntel: true);
        Remember(wNonRetro, defNR, attNR, populateIntel: true);
        Check(WarfareEconomy.FortificationTier(wNonRetro, defNR, useActiveIfSet: false) == 0, "defender starts unwalled");

        var rNR = new TurnResolver(new PhaseExecution(1)).Resolve(wNonRetro, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.LaunchRaid, attNR.Id, target: defNR.Id) }
        });
        Check(rNR.Raids != null && rNR.Raids.Count == 1, "same-turn raid executes");
        Check(rNR.Raids[0].DefenderFortificationTier == 0 && rNR.Raids[0].DefenderFortificationCoverage == 0,
            "newly built fortifications do NOT retroactively shield same-turn raids");
        Check(rNR.Production.Any(p => p.Camp == defNR.Id && p.Good == CraftGood.FortificationConstruction && p.Output > 0)
            && WarfareEconomy.FortificationTier(wNonRetro, defNR, useActiveIfSet: false) >= 1,
            "defender did construct fortifications during the turn for future turns");

        // Part F: Fortifications raise attacker casualties, lower breach, and deter opportunistic AI raids.
        double[] attMort = new double[3];
        double[] breach = new double[3];
        double[] defPow = new double[3];
        for (int tier = 0; tier <= 2; tier++)
        {
            var wf = BuildWorld(true, true, players: 2, withResources: false, civic: true);
            wf.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
            var a = AddNeolithicVillage(wf, 0, 5, 6, population: 120, copperWorking: true);
            var d = AddNeolithicVillage(wf, 1, 7, 6, population: 100, copperWorking: true);
            a.Workforce.Assign(WorkforceRoles.Retinue, 14, a.Population);
            a.Inventory.CopperWeapons = 16;
            d.Workforce.Assign(WorkforceRoles.Retinue, 6, d.Population);
            d.CivicComplexity = 0.5;
            if (tier == 1)
                WarfareEconomy.CommitFortification(wf, d, 20.0, 0, WarfareEconomy.RequiredFortificationCapital(wf.Config, 1, d.Population), false, wf.Days);
            else if (tier == 2)
                WarfareEconomy.CommitFortification(wf, d, 20.0, 0, WarfareEconomy.RequiredFortificationCapital(wf.Config, 2, d.Population), true, wf.Days);
            d.UseActiveFortification = false;
            defPow[tier] = WarfareEconomy.DefensivePower(wf, d);
            var rec = new TurnRecord { Turn = wf.Turn, StartDays = wf.Days, Duration = wf.Config.TurnDays };
            var plans = WarfareEconomy.PlanRaids(wf, new[] { new Order(OrderKind.LaunchRaid, a.Id, target: d.Id) });
            WarfareEconomy.ResolveRaids(wf, plans, 20.0, rec, new List<PendingCapture>());
            attMort[tier] = rec.Raids[0].AttackerMortalityRate;
            breach[tier] = rec.Raids[0].BreachIntensity;
        }
        Check(defPow[0] < defPow[1] && defPow[1] < defPow[2], "DefensivePower increases monotonically Unwalled < Tier-1 < Tier-2");
        Check(attMort[0] < attMort[1] && attMort[1] < attMort[2], "Fortifications increase attacker combat casualties");
        Check(breach[2] <= breach[1] && breach[1] < breach[0], "Fortifications reduce raid breach intensity");

        // AI deterrence check: same target unwalled vs Tier-2 Ramparts.
        var wAi = BuildWorld(true, true, players: 2, withResources: false, physicalDemography: true);
        var raider = AddNeolithicVillage(wAi, 1, 5, 6, population: 95, copperWorking: true);
        var victim = AddNeolithicVillage(wAi, 0, 7, 6, population: 60, copperWorking: false);
        raider.Workforce.Assign(WorkforceRoles.Retinue, 8, raider.Population);
        raider.Inventory.CopperWeapons = 10;
        raider.CivicMartialEthos = 0.55;
        raider.PlantFood = 50000;
        raider.FoodNeedsMetRatio = 1.0;
        raider.DeficitTurns = 0;
        // Minimize sunk exposure on raider so opportunistic raid utility is cleanly positive when target is unwalled.
        wAi.FixedHousing.RemoveAll(f => f.CampId == raider.Id);
        wAi.HousingIndex = null;
        raider.Inventory.LightHousingUnits = 25;
        var kOpen = Remember(wAi, raider, victim, populateIntel: false);
        kOpen.IntelTurn = wAi.Turn;
        kOpen.SizeBand = 2;
        kOpen.WealthBand = 4;
        kOpen.FortificationBand = 0;
        kOpen.MilitaryBand = 1;
        kOpen.CopperArmingBand = 0;
        var policy = new HeuristicTribePolicy();
        var builder = new AgentObservationBuilder();
        var decOpen = policy.Decide(builder.Build(wAi, raider.Player), raider.Mandate);
        Check(decOpen.Orders.Any(o => o.Kind == OrderKind.LaunchRaid && o.Target == victim.Id),
            "opportunistic warlike AI launches raid against rich unwalled neighbor");

        kOpen.FortificationBand = 2;
        var decWalled = policy.Decide(builder.Build(wAi, raider.Player), raider.Mandate);
        Check(!decWalled.Orders.Any(o => o.Kind == OrderKind.LaunchRaid && o.Target == victim.Id),
            "Tier-2 Ramparts alone deter opportunistic AI raid");
    }

    // ---- 5. SmoothCalendarDtInvariance ----

    private static void SmoothCalendarDtInvariance()
    {
        var cfg = new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true } };

        // Part A: AdvanceMartialEthos 3-region piecewise-affine ODE semigroup exactness (< 1e-11).
        var pairs = new[]
        {
            (0.65, -0.45),
            (-0.55, 0.50),
            (0.0, 0.25),
            (0.22, 0.0),
            (-0.22, 0.0)
        };
        foreach (var (m0, targetM) in pairs)
        {
            double m1x20 = WarfareEconomy.AdvanceMartialEthos(cfg, m0, targetM, 20.0);

            double m4x5 = m0;
            for (int i = 0; i < 4; i++) m4x5 = WarfareEconomy.AdvanceMartialEthos(cfg, m4x5, targetM, 5.0);

            double m20x1 = m0;
            for (int i = 0; i < 20; i++) m20x1 = WarfareEconomy.AdvanceMartialEthos(cfg, m20x1, targetM, 1.0);

            Near(m4x5, m1x20, "AdvanceMartialEthos 4x5yr matches 1x20yr (" + m0 + "->" + targetM + ")", 1e-11);
            Near(m20x1, m1x20, "AdvanceMartialEthos 20x1yr matches 1x20yr (" + m0 + "->" + targetM + ")", 1e-11);
        }

        // Part B: FortificationSite RetainCapital semigroup exactness (< 1e-11) for both pure decay & constant upkeep rate.
        foreach (int tier in new[] { 1, 2 })
        {
            double rate = WarfareEconomy.FortificationDecayRate(cfg, tier);
            foreach (double maintPerYear in new[] { 0.0, 0.45 })
            {
                double RunWalls(int steps)
                {
                    var w = BuildWorld(true, true, players: 1, withResources: false, civic: true);
                    w.Days = 0;
                    var c = AddNeolithicVillage(w, 0, 8, 8, population: 100);
                    c.CivicComplexity = 0.5;
                    WarfareEconomy.CommitFortification(w, c, 0, 0, 40.0, tier == 2, 0);
                    double dt = 20.0 / steps;
                    for (int i = 0; i < steps; i++)
                    {
                        double endDays = (i + 1) * dt * w.Config.DaysPerYear;
                        WarfareEconomy.CommitFortification(w, c, dt, maintPerYear * dt, 0, false, endDays);
                        w.Days = endDays;
                    }
                    return WarfareEconomy.FortificationCapital(w, c, w.Days);
                }

                double k1 = RunWalls(1);
                double k4 = RunWalls(4);
                double k20 = RunWalls(20);
                Near(k4, k1, "Fortification tier " + tier + " maint=" + maintPerYear + " 4x5yr matches 1x20yr", 1e-11);
                Near(k20, k1, "Fortification tier " + tier + " maint=" + maintPerYear + " 20x1yr matches 1x20yr", 1e-11);
            }
        }

        // Part C: Captive assimilation & escape remainders stay smooth across 1x20yr, 4x5yr, 20x1yr (zero short-turn freeze).
        int RunCaptiveAssim(int initialCaptives, int steps, double escapeRate, out double finalRemainder)
        {
            var w = BuildWorld(true, true, players: 1, withResources: false);
            w.Config.Chalcolithic.CaptiveBaseEscapeRatePerYear = escapeRate;
            var c = AddNeolithicVillage(w, 0, 8, 8, population: 200);
            c.Captives = initialCaptives;
            double dt = 20.0 / steps;
            for (int i = 0; i < steps; i++)
                WarfareEconomy.ResolveCaptiveEscapesAndAssimilation(w, dt, new TurnRecord());
            finalRemainder = c.CaptiveAssimilationRemainder + c.CaptiveEscapeRemainder;
            return c.Captives;
        }

        int cap100_1 = RunCaptiveAssim(100, 1, 0, out _);
        int cap100_4 = RunCaptiveAssim(100, 4, 0, out _);
        int cap100_20 = RunCaptiveAssim(100, 20, 0, out _);
        Check(Math.Abs(cap100_4 - cap100_1) <= 2 && Math.Abs(cap100_20 - cap100_1) <= 2,
            "captive assimilation across 1x20yr (" + cap100_1 + "), 4x5yr (" + cap100_4 + "), 20x1yr (" + cap100_20 + ") stays tightly aligned");

        // Small captive count (10) over 20x1yr still assimilates cleanly via persisted remainders (never stuck at 0).
        int small1 = RunCaptiveAssim(10, 1, 0, out _);
        int small20 = RunCaptiveAssim(10, 20, 0, out _);
        Check(small20 <= 7 && Math.Abs(small20 - small1) <= 1,
            "small captive cohort assimilates smoothly under 1-year turns via CaptiveAssimilationRemainder (" + small20 + " vs " + small1 + ")");

        // Escape remainders also accumulate cleanly under 20x1yr without exploding or freezing.
        int esc1 = RunCaptiveAssim(40, 1, 0.06, out _);
        int esc20 = RunCaptiveAssim(40, 20, 0.06, out _);
        Check(esc20 < 20 && Math.Abs(esc20 - esc1) <= 3,
            "captive escape + assimilation matches smoothly across 1x20yr (" + esc1 + ") vs 20x1yr (" + esc20 + ")");

        // Part D: Continuous raiding hazard integrals — zero short-turn raid-frequency explosion!
        void RunRaidIntegral(int steps, out double clothRemaining, out double housingRemaining, out double weaponsRemaining, out double mortalityIntegral)
        {
            var w = BuildWorld(true, true, players: 2, withResources: false);
            var ch = w.Config.Chalcolithic;
            ch.RaidVarianceHalfWidth = 0;
            ch.RaidCarryPerFighter = 500; // uncapped carry to isolate pure hazard semigroup integral
            ch.WeaponCombatWearPerYear = 0; // keep combat power strictly fixed for goods/mortality integral check
            var a = AddNeolithicVillage(w, 0, 5, 6, population: 140, copperWorking: true);
            var d = AddNeolithicVillage(w, 1, 7, 6, population: 80, copperWorking: true);
            a.Workforce.Assign(WorkforceRoles.Retinue, 16, a.Population);
            a.Inventory.CopperWeapons = 16.0;
            d.Inventory.Cloth = 1000.0;
            d.Inventory.CopperOre = 0; d.Inventory.CopperIngots = 0; d.Inventory.CopperTools = 0; d.Inventory.CopperWeapons = 0;
            d.Inventory.AnimalFabric = 0; d.Inventory.Pots = 0;
            w.FixedHousing.RemoveAll(f => f.CampId == d.Id);
            w.HousingIndex = null;
            NeolithicProduction.AddFixedHousing(w, d, 100.0, w.Days);
            double dt = 20.0 / steps;
            mortalityIntegral = 0;
            var plans = WarfareEconomy.PlanRaids(w, new[] { new Order(OrderKind.LaunchRaid, a.Id, target: d.Id) });
            for (int i = 0; i < steps; i++)
            {
                var rec = new TurnRecord { Turn = w.Turn + i, StartDays = w.Days, Duration = dt * w.Config.DaysPerYear };
                WarfareEconomy.ResolveRaids(w, plans, dt, rec, null);
                mortalityIntegral += rec.Raids[0].DefenderMortalityRate * dt;
                a.PendingWarfareMortalityRate = 0;
                d.PendingWarfareMortalityRate = 0;
            }
            clothRemaining = d.Inventory.Cloth;
            housingRemaining = NeolithicProduction.FixedHousingAt(w, d, w.Days);

            // Separate semigroup check for weapon combat wear (with engaged = inv.CopperWeapons).
            var ww = BuildWorld(true, true, players: 2, withResources: false);
            ww.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
            var wa = AddNeolithicVillage(ww, 0, 5, 6, population: 120, copperWorking: true);
            var wd = AddNeolithicVillage(ww, 1, 7, 6, population: 80, copperWorking: true);
            wa.Workforce.Assign(WorkforceRoles.Retinue, 16, wa.Population);
            wa.Inventory.CopperWeapons = 10.0; // <= 16*1.0 so engaged == inv.CopperWeapons every step
            var wPlans = WarfareEconomy.PlanRaids(ww, new[] { new Order(OrderKind.LaunchRaid, wa.Id, target: wd.Id) });
            for (int i = 0; i < steps; i++)
            {
                WarfareEconomy.ResolveRaids(ww, wPlans, dt, new TurnRecord(), null);
                wa.PendingWarfareMortalityRate = 0;
                wd.PendingWarfareMortalityRate = 0;
            }
            weaponsRemaining = wa.Inventory.CopperWeapons;
        }

        RunRaidIntegral(1, out double cloth1, out double house1, out double wep1, out double mort1);
        RunRaidIntegral(4, out double cloth4, out double house4, out double wep4, out double mort4);
        RunRaidIntegral(20, out double cloth20, out double house20, out double wep20, out double mort20);

        Check(cloth1 < 950.0, "raid looted substantial cloth");
        Near(cloth4, cloth1, "portable goods loot integral 4x5yr matches 1x20yr", 1e-11);
        Near(cloth20, cloth1, "portable goods loot integral 20x1yr matches 1x20yr", 1e-11);
        Near(mort4, mort1, "annualized combat mortality integral 4x5yr matches 1x20yr", 1e-11);
        Near(mort20, mort1, "annualized combat mortality integral 20x1yr matches 1x20yr", 1e-11);
        Near(wep4, wep1, "combat weapon wear integral 4x5yr matches 1x20yr", 1e-11);
        Near(wep20, wep1, "combat weapon wear integral 20x1yr matches 1x20yr", 1e-11);
        Check(Math.Abs(house20 - house1) / 100.0 < 0.05 && Math.Abs(house4 - house1) / 100.0 < 0.05,
            "fixed-capital destruction shows zero short-turn explosion (" + house1.ToString("F2") + " vs " + house4.ToString("F2") + " vs " + house20.ToString("F2") + ")");
    }

    // ---- 6. CombatDeathsDemographyAndHunterIsolation ----

    private static void CombatDeathsDemographyAndHunterIsolation()
    {
        WorldState MakeCombatWorld(out Camp att, out Camp def, out Hunter detached)
        {
            var w = BuildWorld(true, true, players: 2, withResources: false, trade: false, physicalDemography: true);
            w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
            att = AddNeolithicVillage(w, 0, 5, 6, population: 130, copperWorking: true);
            def = AddNeolithicVillage(w, 1, 7, 6, population: 110, copperWorking: true);
            att.EconomyAutomationTurns = 0;
            def.EconomyAutomationTurns = 0;
            att.Workforce.Assign(WorkforceRoles.Retinue, 14, att.Population);
            att.Inventory.CopperWeapons = 16;
            def.Workforce.Assign(WorkforceRoles.Retinue, 8, def.Population);
            def.Inventory.CopperWeapons = 8;
            att.PlantFood = 80000;
            def.PlantFood = 80000;
            // Detached scouting hunter group belonging to defender, stationed 6 hexes away with ample carried food.
            detached = new Hunter
            {
                Id = w.NextId++,
                Player = def.Player,
                SourceCamp = def.Id,
                SocietyId = def.SocietyId,
                Tile = w.Map.At(13, 6),
                Population = 16,
                CarriedFood = 40000
            };
            w.Hunters.Add(detached);
            Remember(w, att, def, populateIntel: true);
            Remember(w, def, att, populateIntel: true);
            return w;
        }

        var wRaid = MakeCombatWorld(out var attR, out var defR, out var hunterR);
        var wPeace = MakeCombatWorld(out _, out var defP, out var hunterP);

        int linkedBefore = TotalLinkedPopulation(wRaid);
        int hunterPopBefore = hunterR.Population;
        var resolver = new TurnResolver(new PhaseExecution(1));

        var recRaid = resolver.Resolve(wRaid, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.LaunchRaid, attR.Id, target: defR.Id) },
            [1] = new List<Order> { new Order(OrderKind.NoOp, hunterR.Id) }
        });
        resolver.Resolve(wPeace, new Dictionary<int, List<Order>>
        {
            [1] = new List<Order> { new Order(OrderKind.NoOp, hunterP.Id) }
        });

        Check(recRaid.Raids != null && recRaid.Raids.Count == 1, "raid resolved");
        Check(recRaid.Raids[0].AttackerMortalityRate > 0 && recRaid.Raids[0].DefenderMortalityRate > 0,
            "raid generated positive annual violent mortality rates for both sides");

        var attDemo = recRaid.Demographics.Single(d => d.Camp == attR.Id);
        var defDemo = recRaid.Demographics.Single(d => d.Camp == defR.Id);
        Check(attDemo.AdditionalDeaths > 0 && defDemo.AdditionalDeaths > 0,
            "violent raid casualties flow through PhysicalDemography AdditionalDeaths");
        Check(recRaid.Deaths > 0, "violent deaths register in TurnRecord.Deaths");
        Check(TotalLinkedPopulation(wRaid) == linkedBefore + recRaid.Growth - recRaid.Deaths,
            "global linked population satisfies exact conservation identity with violent deaths");
        Check(attR.PendingWarfareMortalityRate == 0 && defR.PendingWarfareMortalityRate == 0,
            "transient PendingWarfareMortalityRate cleared after demography reconciliation");

        // Detached hunter cohort isolation: zero home-raid casualties (grows naturally matching unraided control).
        var hunterRAfter = wRaid.Hunters.Single(h => h.Id == hunterR.Id);
        var hunterPAfter = wPeace.Hunters.Single(h => h.Id == hunterP.Id);
        Check(hunterRAfter.Population >= hunterPAfter.Population && hunterRAfter.Population >= hunterPopBefore,
            "detached scouting hunter suffers ZERO home-raid casualties (" + hunterRAfter.Population + " vs unraided " + hunterPAfter.Population + ")");
        Check(hunterRAfter.DeathRemainder <= hunterPAfter.DeathRemainder + 1e-12,
            "detached hunter incurs no excess mortality from home-camp raid (" + hunterRAfter.DeathRemainder.ToString("R") + " vs " + hunterPAfter.DeathRemainder.ToString("R") + ")");

        // Direct coupled-demography isolation proof: home-camp cohort additionalMortality never spills into detached hunter cohort.
        var coupledPools = new[]
        {
            new DemographicServicePoolInput(
                new[] { new DemographicCohortInput(110, 0, true, additionalMortality: 0.04) },
                foodBudget: 80000, clothingBudget: 4000, housingCapacity: 140),
            new DemographicServicePoolInput(
                new[] { new DemographicCohortInput(16, 0, true, additionalMortality: 0.0) },
                foodBudget: 40000, clothingBudget: 1000, housingCapacity: 24)
        };
        var coupled = PhysicalDemography.AdvanceCoupledBudget(wRaid.Config, coupledPools, 20.0);
        Check(coupled.Cohorts[0][0].AdditionalDeaths > 20.0,
            "home-camp cohort receives full violent AdditionalDeaths in AdvanceCoupledBudget");
        Near(coupled.Cohorts[1][0].AdditionalDeaths, 0.0,
            "detached hunter cohort receives strictly zero AdditionalDeaths in AdvanceCoupledBudget", 1e-12);
    }

    // ---- 7. LootPriorityDistanceDecayAndNonHusbandryHerds ----

    private static void LootPriorityDistanceDecayAndNonHusbandryHerds()
    {
        // Part A: Strict priority (Livestock -> Captives -> Portable Copper/Cloth/Pots -> Food) under tight carry cap.
        var w = BuildWorld(true, true, players: 2, withResources: false, physicalDemography: true);
        var ch = w.Config.Chalcolithic;
        ch.RaidVarianceHalfWidth = 0;
        ch.RaidCarryPerFighter = 0.65; // tight carry budget so high-priority copper fills carry before Ore/Pots/Food
        var att = AddNeolithicVillage(w, 0, 5, 6, population: 120, copperWorking: true, husbandry: true);
        var def = AddNeolithicVillage(w, 1, 6, 6, population: 80, copperWorking: true, husbandry: true);
        att.Workforce.Assign(WorkforceRoles.Retinue, 14, att.Population);
        att.Inventory.CopperWeapons = 16;
        def.Inventory.CopperIngots = 40;
        def.Inventory.CopperWeapons = 30;
        def.Inventory.CopperTools = 30;
        def.Inventory.Cloth = 80;
        def.Inventory.AnimalFabric = 40;
        def.Inventory.CopperOre = 60;
        def.Inventory.Pots = 40;
        def.PlantFood = 10000;
        w.Herds.Add(new Herd { Id = w.NextId++, Tile = def.Tile, DomesticCamp = def.Id, OwnerSociety = def.SocietyId, Species = "goat", Animals = 60, Capacity = 100 });
        int animalsBefore = w.Herds.Sum(h => h.Animals);
        double copperBefore = WorldCopperMass(w);

        var rec = new TurnRecord { Turn = w.Turn, StartDays = w.Days, Duration = w.Config.TurnDays };
        var pending = new List<PendingCapture>();
        var plans = WarfareEconomy.PlanRaids(w, new[] { new Order(OrderKind.LaunchRaid, att.Id, target: def.Id) });
        WarfareEconomy.ResolveRaids(w, plans, 20.0, rec, pending);
        var rr = rec.Raids[0];

        Check(rr.AnimalsTaken > 0, "Priority 1: Livestock stolen (0 carry weight)");
        Check(w.Herds.Sum(h => h.Animals) == animalsBefore, "husbandry attacker conserves total live animals exactly");
        Check(w.Herds.Any(h => h.DomesticCamp == att.Id && h.Tile == att.Tile && h.Animals == rr.AnimalsTaken),
            "husbandry attacker receives stolen domestic herd at attacker tile");
        Check(pending.Count == 1 && pending[0].DesiredCaptures > 0, "Priority 2: Captives scheduled (0 carry weight)");
        Check(rr.CopperIngotsLooted > 0, "Priority 3a: CopperIngots looted first");
        Check(rr.CopperOreLooted == 0 && rr.PotsLooted == 0 && rr.FoodLooted == 0,
            "tight carry fills with high-priority copper before low-priority CopperOre, Pots, and Food");
        double totalWorn = rr.AttackerWeaponsWorn + rr.DefenderWeaponsWorn;
        Near(WorldCopperMass(w) - copperBefore, -(1.0 - ch.RecastRecoveryFraction) * ch.IngotsPerCopperWeapon * totalWorn,
            "copper looting + wear conserves global copper mass to <= 1e-9");

        // Part B: Non-husbandry attacker slaughters plundered herd into carcass food without creating orphaned domestic herds.
        var wNoHusb = BuildWorld(true, true, players: 2, withResources: false);
        wNoHusb.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
        var attNH = AddNeolithicVillage(wNoHusb, 0, 5, 6, population: 130, copperWorking: true, husbandry: false);
        var defNH = AddNeolithicVillage(wNoHusb, 1, 6, 6, population: 60, copperWorking: false, husbandry: true);
        attNH.Workforce.Assign(WorkforceRoles.Retinue, 14, attNH.Population);
        attNH.Inventory.CopperWeapons = 16;
        double attAnimalFoodBefore = attNH.AnimalFood;
        var defHerd = new Herd { Id = wNoHusb.NextId++, Tile = defNH.Tile, DomesticCamp = defNH.Id, OwnerSociety = defNH.SocietyId, Species = "goat", Animals = 50, Capacity = 100 };
        wNoHusb.Herds.Add(defHerd);
        var recNH = new TurnRecord { Turn = wNoHusb.Turn, StartDays = wNoHusb.Days, Duration = wNoHusb.Config.TurnDays };
        WarfareEconomy.ResolveRaids(wNoHusb,
            WarfareEconomy.PlanRaids(wNoHusb, new[] { new Order(OrderKind.LaunchRaid, attNH.Id, target: defNH.Id) }),
            20.0, recNH, null);
        var rrNH = recNH.Raids[0];
        Check(rrNH.AnimalsTaken == 0 && rrNH.AnimalsSlaughteredForFood > 0,
            "non-husbandry attacker converts plundered livestock into carcass food");
        Check(defHerd.Animals == 50 - rrNH.AnimalsSlaughteredForFood, "defender herd debited by exact slaughtered count");
        Check(attNH.AnimalFood > attAnimalFoodBefore, "attacker receives slaughtered carcass AnimalFood");
        Check(!wNoHusb.Herds.Any(h => h.DomesticCamp == attNH.Id),
            "non-husbandry attacker NEVER receives unmanaged domestic herds");

        // Part C: Steep overland food decay vs River & Sailing corridors, plus impassable ocean barrier and overland ruggedness.
        var wGeo = BuildWorld(true, true, players: 2, width: 24, height: 16, withResources: false);
        wGeo.Config.NeolithicFishingEnabled = true;
        wGeo.Config.NeolithicSailingEnabled = true;
        int tileA = wGeo.Map.At(2, 8);
        int tileB4 = wGeo.Map.At(6, 8); // dist 4 overland
        int tileB7 = wGeo.Map.At(9, 8); // dist 7 (> BaseRaidRange 5, <= 5+3=8 river)
        int tileB8 = wGeo.Map.At(10, 8); // dist 8 (> 5, <= 5+4=9 sailing)

        double d1 = WarfareEconomy.EffectiveDistance(wGeo, tileA, wGeo.Map.At(3, 8), false, out bool r1, out _, out _);
        double d4 = WarfareEconomy.EffectiveDistance(wGeo, tileA, tileB4, false, out bool r4, out _, out _);
        Check(r1 && r4 && d4 > d1, "flat overland distances 1 and 4 are reachable");
        double f1 = WarfareEconomy.FoodLootRetention(wGeo.Config, d1, false, false);
        double f4 = WarfareEconomy.FoodLootRetention(wGeo.Config, d4, false, false);
        Check(f4 < f1 * 0.20, "overland food loot retention decays steeply with distance (scale 1.6)");

        // Overland ruggedness increases effective distance through mountains/highlands.
        for (int y = 0; y < wGeo.Config.Height; y++)
            wGeo.Tiles[wGeo.Map.At(4, y)].Relief = Relief.Mountain;
        double d4Mountain = WarfareEconomy.EffectiveDistance(wGeo, tileA, tileB4, false, out bool r4m, out _, out _);
        Check(r4m && d4Mountain > d4 + 0.5, "mountain ridge increases bounded overland ruggedness distance");
        for (int y = 0; y < wGeo.Config.Height; y++)
            wGeo.Tiles[wGeo.Map.At(4, y)].Relief = Relief.Lowland;

        // Without river, dist 7 is unreachable overland.
        WarfareEconomy.EffectiveDistance(wGeo, tileA, tileB7, false, out bool r7NoRiv, out _, out _);
        Check(!r7NoRiv, "distance 7 (> BaseRaidRange 5) is unreachable without river or sailing corridor");

        // Add river chain connecting (2,8)..(9,8).
        for (int step = 0; step < 7; step++)
        {
            wGeo.Rivers.Add(new RiverEdge
            {
                Id = step + 1,
                FromVertex = 100 + step,
                ToVertex = 101 + step,
                TileA = wGeo.Map.At(2 + step, 8),
                TileB = wGeo.Map.At(3 + step, 8),
                Flow = 15f
            });
        }
        wGeo.TradeCorridors = null;
        double d7Riv = WarfareEconomy.EffectiveDistance(wGeo, tileA, tileB7, false, out bool r7Riv, out bool isRiv, out bool isSea7);
        Check(r7Riv && isRiv && !isSea7, "river corridor extends raid reach to distance 7");
        Near(d7Riv, 7.0 * wGeo.Config.Chalcolithic.RiverRaidDistanceMultiplier, "river corridor applies RiverRaidDistanceMultiplier");
        Check(WarfareEconomy.FoodLootRetention(wGeo.Config, d7Riv, true, false) > WarfareEconomy.FoodLootRetention(wGeo.Config, d7Riv, false, false) * 3.0,
            "river corridor dramatically preserves food loot retention");

        // Impassable ocean blocks non-Sailing overland raid; Sailing sea channel enables reach up to distance 9.
        var wSea = BuildWorld(true, true, players: 2, width: 24, height: 16, withResources: false);
        wSea.Config.NeolithicFishingEnabled = true;
        wSea.Config.NeolithicSailingEnabled = true;
        // Full ocean strait separating x <= 3 from x >= 6 across all y.
        for (int y = 0; y < wSea.Config.Height; y++)
        {
            for (int x = 4; x <= 5; x++)
            {
                var st = wSea.Tiles[wSea.Map.At(x, y)];
                st.Environment = EnvironmentKind.Shallows;
                st.Terrain = Terrain.Shallows;
                st.WaterBody = WaterKind.Saltwater;
                st.Freshwater = 0;
                st.FreshwaterSource = FreshwaterSource.None;
            }
        }
        // Also seal longitude wrap at x = 0 and x = 23 so no wrap-around overland path exists!
        for (int y = 0; y < wSea.Config.Height; y++)
        {
            foreach (int x in new[] { 0, 23 })
            {
                var st = wSea.Tiles[wSea.Map.At(x, y)];
                st.Environment = EnvironmentKind.Ocean;
                st.Terrain = Terrain.Ocean;
                st.WaterBody = WaterKind.Saltwater;
                st.Freshwater = 0;
                st.FreshwaterSource = FreshwaterSource.None;
            }
        }
        wSea.TradeCorridors = null;
        int islandA = wSea.Map.At(3, 8);
        int islandB = wSea.Map.At(6, 8); // hex distance 3 across strait
        Check(double.IsInfinity(WarfareEconomy.OverlandDistance(wSea, islandA, islandB, 5)),
            "OverlandDistance strictly forbids walking across ocean/water");
        WarfareEconomy.EffectiveDistance(wSea, islandA, islandB, sailingEnabled: false, out bool seaNoSail, out _, out _);
        Check(!seaNoSail, "non-Sailing camp cannot raid across water strait");
        double dSea = WarfareEconomy.EffectiveDistance(wSea, islandA, islandB, sailingEnabled: true, out bool seaWithSail, out _, out bool isSeaCor);
        Check(seaWithSail && isSeaCor, "Sailing-enabled coastal camp raids across sea corridor");
        Near(dSea, 3.0 * wSea.Config.Chalcolithic.SailingRaidDistanceMultiplier, "Sailing corridor applies SailingRaidDistanceMultiplier");
        // Verify Sailing reaches distance 8 along a Shallows channel.
        for (int x = 4; x <= 10; x++)
        {
            var st = wSea.Tiles[wSea.Map.At(x, 8)];
            st.Environment = EnvironmentKind.Shallows;
            st.Terrain = Terrain.Shallows;
            st.WaterBody = WaterKind.Saltwater;
        }
        wSea.TradeCorridors = null;
        WarfareEconomy.EffectiveDistance(wSea, wSea.Map.At(3, 8), wSea.Map.At(11, 8), sailingEnabled: true, out bool seaDist8, out _, out bool isSea8);
        Check(seaDist8 && isSea8, "Sailing corridor extends raid reach to distance 8 (> BaseRaidRange 5)");
    }

    // ---- 8. FixedCapitalDestructionAndIndirectCascade ----

    private static void FixedCapitalDestructionAndIndirectCascade()
    {
        WorldState MakeSackWorld(out Camp att, out Camp def)
        {
            var w = BuildWorld(true, true, players: 2, withResources: false, trade: false, physicalDemography: true);
            w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
            att = AddNeolithicVillage(w, 0, 4, 6, population: 240, copperWorking: true);
            def = AddNeolithicVillage(w, 1, 7, 6, population: 80, copperWorking: true, kilnFiring: true);
            att.EconomyAutomationTurns = 0;
            def.EconomyAutomationTurns = 0;
            att.Workforce.Assign(WorkforceRoles.Retinue, 32, att.Population);
            att.Inventory.CopperWeapons = 40;
            att.CivicMartialEthos = 0.85;

            // Equip defender with Pots (supporting huge food reserve above natural storage), FixedHousing, LightHousing,
            // Kiln, Smelter, partial Tier-1 wall, and actively farmed radius-1 cultivated fields.
            def.People.NeolithicTechnologies.Add(NeolithicTech.FoodPreservation);
            def.Workforce.Assign(WorkforceRoles.Farmer, 20, def.Population);
            def.Inventory.Pots = 80;
            def.Inventory.LightHousingUnits = 12;
            def.Inventory.Cloth = 300;
            def.PlantFood = 45000;
            int defId = def.Id;
            w.FixedHousing.RemoveAll(f => f.CampId == defId);
            w.HousingIndex = null;
            NeolithicProduction.AddFixedHousing(w, def, 20.0, w.Days);
            KilnEconomy.Commit(w, def, 8.0, w.Days);
            CopperEconomy.CommitSmelter(w, def, 4.0, w.Days);
            WarfareEconomy.CommitFortification(w, def, 20.0, 0, 6.0, false, w.Days);
            def.UseActiveFortification = false;

            foreach (int t in w.Map.Radius(def.Tile, 1))
            {
                if (t == att.Tile) continue;
                w.Tiles[t].CultivationOperator = def.Id;
                w.Tiles[t].CultivationCapital = 0.60;
                w.Tiles[t].Cultivation = (float)CultivationEconomy.Intensity(w.Config, 0.60);
                w.Tiles[t].CultivationOperatingFraction = 1.0;
            }
            Remember(w, att, def, populateIntel: true);
            Remember(w, def, att, populateIntel: true);
            return w;
        }

        var wPeace = MakeSackWorld(out _, out var defP);
        var wSack = MakeSackWorld(out var attS, out var defS);
        var resolver = new TurnResolver(new PhaseExecution(1));

        var recPeace = resolver.Resolve(wPeace, new Dictionary<int, List<Order>>());
        var recSack = resolver.Resolve(wSack, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.LaunchRaid, attS.Id, target: defS.Id) }
        });

        Check(recSack.Raids != null && recSack.Raids.Count == 1, "sack raid executed");
        var rr = recSack.Raids[0];
        Check(rr.Status == "Sacked", "overwhelming assault achieves Sacked status (" + rr.Status + ")");
        Check(rr.PotsDestroyed > 0 && rr.FoodBurned > 0 && rr.FixedHousingDestroyed > 0
            && rr.LightHousingDestroyed > 0 && rr.FortificationDestroyed > 0
            && rr.KilnDestroyed > 0 && rr.SmelterDestroyed > 0 && rr.CultivationDisrupted > 0,
            "sack damages Pots, Food, FixedHousing, LightHousing, Fortification, Kiln, Smelter, and radius-1 CultivationCapital");

        Check(KilnEconomy.Capacity(wSack, defS, wSack.Days) < KilnEconomy.Capacity(wPeace, defP, wPeace.Days),
            "defender Kiln capacity is strictly lower after sack");
        Check(CopperEconomy.SmelterCapacity(wSack, defS, wSack.Days) < CopperEconomy.SmelterCapacity(wPeace, defP, wPeace.Days),
            "defender Smelter capacity is strictly lower after sack");
        Check(NeolithicProduction.FixedHousingAt(wSack, defS, wSack.Days) < NeolithicProduction.FixedHousingAt(wPeace, defP, wPeace.Days),
            "defender FixedHousing is strictly lower after sack");
        double cultPeace = wPeace.Map.Radius(defP.Tile, 1).Where(t => wPeace.Tiles[t].CultivationOperator == defP.Id).Sum(t => wPeace.Tiles[t].CultivationCapital);
        double cultSack = wSack.Map.Radius(defS.Tile, 1).Where(t => wSack.Tiles[t].CultivationOperator == defS.Id).Sum(t => wSack.Tiles[t].CultivationCapital);
        Check(cultSack < cultPeace - 1e-4, "defender post-resource CultivationCapital is reduced after sack");

        // Zero retroactive current-turn harvest mutation: defender's Pass-3 terrestrial harvest is bit-exact identical!
        var demoPeace = recPeace.Demographics.Single(d => d.Camp == defP.Id);
        var demoSack = recSack.Demographics.Single(d => d.Camp == defS.Id);
        Near(demoSack.TerrestrialFood, demoPeace.TerrestrialFood,
            "post-resource CultivationCapital disruption never retroactively alters current-turn harvest", 1e-12);

        // Indirect cascade: burned food + destroyed Pots trigger real storage spoilage & housing/exposure/QoL shock.
        Check(demoSack.DiscardedInventory > demoPeace.DiscardedInventory,
            "destroyed Pots and burned stores increase DiscardedInventory spoilage");
        Check(defS.HousingPerCapita < defP.HousingPerCapita || defS.QoL < defP.QoL,
            "damaged shelter produces measurable HousingPerCapita/QoL shock");
    }

    // ---- 9. CaptivesLifecycleConservationAndStratification ----

    private static void CaptivesLifecycleConservationAndStratification()
    {
        // Part A: Raid capture conserves total world population and populates CaptiveOrigins.
        var wCap = BuildWorld(true, true, players: 2, withResources: false, physicalDemography: true);
        wCap.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
        var att = AddNeolithicVillage(wCap, 0, 5, 6, population: 160, copperWorking: true);
        var def = AddNeolithicVillage(wCap, 1, 6, 6, population: 120, copperWorking: false);
        att.EconomyAutomationTurns = 0;
        def.EconomyAutomationTurns = 0;
        att.Workforce.Assign(WorkforceRoles.Retinue, 20, att.Population);
        att.Inventory.CopperWeapons = 24;
        att.CivicMartialEthos = 0.7;
        Remember(wCap, att, def, populateIntel: true);
        Remember(wCap, def, att, populateIntel: true);

        int popBefore = TotalLinkedPopulation(wCap);
        var recCap = new TurnResolver(new PhaseExecution(1)).Resolve(wCap, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.LaunchRaid, att.Id, target: def.Id) }
        });
        Check(recCap.Raids != null && recCap.Raids.Count == 1 && recCap.Raids[0].CaptivesTaken > 0,
            "successful raid seizes captives from surviving defender");
        Check(att.Captives > 0 && att.Captives <= att.Population && def.Captives <= def.Population,
            "0 <= Captives <= Population invariant holds after raid capture");
        Check(att.CaptiveOrigins != null && att.CaptiveOrigins.Any(o => o.OriginCamp == def.Id && o.Count > 0),
            "attacker records CaptiveOrigins entry for defender");
        Check(TotalLinkedPopulation(wCap) == popBefore + recCap.Growth - recCap.Deaths,
            "raid capture preserves exact global population conservation ((-k)+(+k)=0)");

        // Part B: Free-only role (Steward + Retinue) and Dispatch restrictions + ReconcileCaptiveCasualties.
        var wRole = BuildWorld(true, true, players: 1, withResources: false, civic: true);
        var cr = AddNeolithicVillage(wRole, 0, 8, 8, population: 60, copperWorking: true);
        cr.People.CivicPrecedents.Add(CivicPrecedents.CeremonialIntegration);
        cr.Captives = 40; // FreePopulation = 20
        Check(WarfareEconomy.FreePopulation(cr) == 20, "FreePopulation == Population - Captives");
        var obsRole = new AgentObservationBuilder().Build(wRole, 0);
        Check(obsRole.Settlements[0].Captives == 40 && obsRole.Settlements[0].FreePopulation == 20,
            "SettlementObservation reports exact Captives and FreePopulation");

        var badRoles = EconomicIntent.From(cr);
        badRoles.Assignments = new List<PopulationAssignment>
        {
            new PopulationAssignment { Role = WorkforceRoles.Retinue, Population = 15 },
            new PopulationAssignment { Role = WorkforceRoles.Steward, Population = 10 }
        };
        Check(OrderRules.Validate(obsRole, new Order(OrderKind.Economy, cr.Id) { Economy = badRoles }) != null,
            "OrderRules rejects Retinue + Steward exceeding FreePopulation");

        var okRoles = EconomicIntent.From(cr);
        okRoles.Assignments = new List<PopulationAssignment>
        {
            new PopulationAssignment { Role = WorkforceRoles.Retinue, Population = 10 },
            new PopulationAssignment { Role = WorkforceRoles.Steward, Population = 5 }
        };
        Check(OrderRules.Validate(obsRole, new Order(OrderKind.Economy, cr.Id) { Economy = okRoles }) == null,
            "OrderRules accepts Retinue + Steward within FreePopulation");

        // Dispatch cannot draft captives or drop FreePopulation below MinimumCamp.
        Check(OrderRules.Validate(obsRole, new Order(OrderKind.Dispatch, cr.Id, population: 15)) != null,
            "OrderRules rejects Dispatch that drops FreePopulation below MinimumCamp (" + wRole.Config.MinimumCamp + ")");
        int legalDispatch = Math.Max(1, WarfareEconomy.FreePopulation(cr) - wRole.Config.MinimumCamp);
        if (legalDispatch > 0 && WarfareEconomy.FreePopulation(cr) - legalDispatch >= wRole.Config.MinimumCamp)
            Check(OrderRules.Validate(obsRole, new Order(OrderKind.Dispatch, cr.Id, population: legalDispatch)) == null,
                "OrderRules accepts Dispatch strictly within FreePopulation above MinimumCamp");

        // ReconcileCaptiveCasualties proportionally trims Captives and enforces free-only roles.
        cr.Workforce.Assign(WorkforceRoles.Retinue, 10, cr.Population);
        cr.Population = 30;
        WarfareEconomy.ReconcileCaptiveCasualties(cr, 60, 30);
        Check(cr.Captives <= cr.Population && cr.Captives == 20
            && CultivationEconomy.Workers(cr, WorkforceRoles.Retinue) <= WarfareEconomy.FreePopulation(cr),
            "ReconcileCaptiveCasualties proportionally shrinks Captives and enforces free-only roles");

        // Part C: Stratification push (CivicStratification upward when holding captives).
        var wStrat = BuildWorld(true, true, players: 2, withResources: false, civic: true);
        var cFree = AddNeolithicVillage(wStrat, 0, 4, 8, population: 100);
        var cSlave = AddNeolithicVillage(wStrat, 1, 16, 8, population: 100);
        cSlave.Captives = 25; // 25% captive share -> full CaptiveStratificationPush (+0.30)
        Near(WarfareEconomy.StratificationPush(wStrat, cFree), 0.0, "zero captives give zero stratification push");
        Near(WarfareEconomy.StratificationPush(wStrat, cSlave), wStrat.Config.Chalcolithic.CaptiveStratificationPush,
            "25% captive share gives full CaptiveStratificationPush");
        CivicGovernance.Close(wStrat, new TurnRecord(), 20.0);
        Check(cSlave.LastEnvironmentalStratification > cFree.LastEnvironmentalStratification + 0.20
            && cSlave.CivicStratification > cFree.CivicStratification + 0.05,
            "holding captives pushes CivicGovernance environmental and realized stratification upward");

        // Part D: Fission & Immigration protect captives from free-resident splits/transfers.
        var wFisCap = BuildWorld(true, true, players: 1, withResources: true, physicalDemography: false);
        wFisCap.Config.FissionEnabled = true;
        wFisCap.Config.FissionHousingRelief = 1;
        wFisCap.Config.FissionDaughterMargin = 1;
        wFisCap.Config.FissionRadius = 3;
        wFisCap.Config.FissionGainThreshold = wFisCap.Config.FissionGainDiscourage = wFisCap.Config.FissionGainEncourage = 0;
        var pCap = AddNeolithicVillage(wFisCap, 0, 8, 8, population: 100);
        pCap.Captives = 65; // FreePopulation = 35
        wFisCap.Tiles[pCap.Tile].CultivationOperator = pCap.Id;
        wFisCap.Tiles[pCap.Tile].CultivationCapital = 0.1;
        wFisCap.Tiles[pCap.Tile].CultivationOperatingFraction = 1.0;
        var fcMem = ContactKnowledge.MemoryOf(wFisCap, pCap.People);
        foreach (int t in wFisCap.Map.Radius(pCap.Tile, 4)) fcMem.Explored.Add(t);
        var fcRec = new TurnRecord { Turn = wFisCap.Turn };
        fcRec.Demographics.Add(new DemographicReport { Camp = pCap.Id, StartingPopulation = 100, EndingPopulation = 100 });
        Fission.Resolve(wFisCap, fcRec, new PhaseExecution(1), new ResolutionMetrics());
        Check(pCap.Population >= pCap.Captives && pCap.Captives == 65,
            "Fission never splits captives away from parent camp");
        Check(wFisCap.Camps.Where(c => c.Id != pCap.Id).All(d => d.Captives == 0),
            "Fission daughter starts with zero captives");
        Check(wFisCap.Camps.Sum(c => c.Population) == 100, "Fission conserves total population with captives");

        var wImmCap = BuildWorld(true, true, players: 2, withResources: false, physicalDemography: false);
        wImmCap.Config.ImmigrationEnabled = true;
        wImmCap.Config.ImmigrationDeadband = 0;
        wImmCap.Config.ImmigrationDistanceCost = 0;
        wImmCap.Config.ImmigrationAttachmentCost = 0;
        var srcImm = AddNeolithicVillage(wImmCap, 0, 6, 8, population: 80);
        var dstImm = AddNeolithicVillage(wImmCap, 1, 8, 8, population: 40);
        srcImm.Captives = 74; // FreePopulation = 6 (cannot send captives!)
        srcImm.PlantFood = 500; srcImm.Inventory.Cloth = 0; srcImm.QoL = 0.25;
        dstImm.PlantFood = 80000; dstImm.Inventory.Cloth = 500; dstImm.QoL = 0.95;
        Remember(wImmCap, srcImm, dstImm, populateIntel: true);
        Remember(wImmCap, dstImm, srcImm, populateIntel: true);
        var immRec = new TurnRecord { Turn = wImmCap.Turn };
        immRec.Demographics.Add(new DemographicReport { Camp = srcImm.Id, StartingPopulation = 80, EndingPopulation = 80 });
        immRec.Demographics.Add(new DemographicReport { Camp = dstImm.Id, StartingPopulation = 40, EndingPopulation = 40 });
        Immigration.Resolve(wImmCap, immRec, new PhaseExecution(1), new ResolutionMetrics());
        Check(srcImm.Population >= srcImm.Captives && srcImm.Captives == 74 && dstImm.Captives == 0
            && srcImm.Population + dstImm.Population == 120,
            "Immigration respects FreePopulation floor and never transfers captives as free migrants");

        // Part E: Under-policed escape cascade (1: return to origin -> 2: refuge -> 3: isolated self-emancipation) + policing suppression.
        // (1) Return to alive origin within CaptiveEscapeReturnRange (12).
        var wEsc1 = BuildWorld(true, true, players: 2, withResources: false);
        wEsc1.Config.Chalcolithic.CaptiveAssimilationRatePerYear = 0; // isolate pure escape
        var holder1 = AddNeolithicVillage(wEsc1, 0, 8, 8, population: 100);
        var origin1 = AddNeolithicVillage(wEsc1, 1, 12, 8, population: 60); // dist 4 <= 12
        holder1.Captives = 40;
        holder1.CaptiveOrigins = new List<CaptiveOrigin> { new CaptiveOrigin { OriginCamp = origin1.Id, Count = 40 } };
        WarfareEconomy.ResolveCaptiveEscapesAndAssimilation(wEsc1, 20.0, new TurnRecord());
        Check(origin1.Population > 60 && origin1.Captives == 0
            && holder1.Population + origin1.Population == 160
            && holder1.Captives == 40 - (origin1.Population - 60),
            "escaped captives return as free residents to alive origin camp with exact population conservation");

        // (2) Refuge within CaptiveEscapeRefugeRange (8) when origin is dead/absent (prefers lower PredatorReputation).
        var wEsc2 = BuildWorld(true, true, players: 3, withResources: false);
        wEsc2.Config.Chalcolithic.CaptiveAssimilationRatePerYear = 0;
        var holder2 = AddNeolithicVillage(wEsc2, 0, 8, 8, population: 100);
        var predCamp = AddNeolithicVillage(wEsc2, 1, 10, 8, population: 60); // dist 2, predator
        var safeRefuge = AddNeolithicVillage(wEsc2, 2, 12, 8, population: 60); // dist 4, peaceful
        predCamp.PredatorReputation = 0.80;
        safeRefuge.PredatorReputation = 0.0;
        holder2.Captives = 40; // no alive origin
        WarfareEconomy.ResolveCaptiveEscapesAndAssimilation(wEsc2, 20.0, new TurnRecord());
        Check(safeRefuge.Population > 60 && predCamp.Population == 60
            && holder2.Population + predCamp.Population + safeRefuge.Population == 220,
            "escaped captives without alive origin flee to lower-PredatorReputation refuge with exact conservation");

        // (3) Isolated camp self-emancipation (zero people vanish!).
        var wEsc3 = BuildWorld(true, true, players: 1, withResources: false);
        wEsc3.Config.Chalcolithic.CaptiveAssimilationRatePerYear = 0;
        var isolated = AddNeolithicVillage(wEsc3, 0, 8, 8, population: 100);
        isolated.Captives = 40;
        WarfareEconomy.ResolveCaptiveEscapesAndAssimilation(wEsc3, 20.0, new TurnRecord());
        Check(isolated.Captives < 20 && isolated.Population == 100,
            "isolated camp captives self-emancipate into free residents with zero population vanishing");

        // Policing by Retinue + Fortifications sharply cuts escapes.
        var wPoliced = BuildWorld(true, true, players: 1, withResources: false);
        wPoliced.Config.Chalcolithic.CaptiveAssimilationRatePerYear = 0;
        var policed = AddNeolithicVillage(wPoliced, 0, 8, 8, population: 100);
        policed.Captives = 40;
        policed.Workforce.Assign(WorkforceRoles.Retinue, 8, policed.Population);
        policed.Inventory.CopperWeapons = 10;
        WarfareEconomy.CommitFortification(wPoliced, policed, 20.0, 0, WarfareEconomy.RequiredFortificationCapital(wPoliced.Config, 1, 100), false, wPoliced.Days);
        policed.UseActiveFortification = false;
        WarfareEconomy.ResolveCaptiveEscapesAndAssimilation(wPoliced, 20.0, new TurnRecord());
        Check(policed.Captives > isolated.Captives + 10,
            "armed Retinue and Fortifications suppress captive escape rate (" + policed.Captives + " retained vs " + isolated.Captives + ")");

        // Part F: Generational assimilation is faster at Pacifistic M < 0 than Warlike M > 0.
        var wAssim = BuildWorld(true, true, players: 2, withResources: false);
        wAssim.Config.Chalcolithic.CaptiveBaseEscapeRatePerYear = 0;
        var cPac = AddNeolithicVillage(wAssim, 0, 4, 8, population: 120);
        var cWar = AddNeolithicVillage(wAssim, 1, 16, 8, population: 120);
        cPac.Captives = 50; cPac.CivicMartialEthos = -0.80;
        cWar.Captives = 50; cWar.CivicMartialEthos = 0.80;
        Check(WarfareEconomy.CaptiveAssimilationRate(wAssim.Config, cPac) > WarfareEconomy.CaptiveAssimilationRate(wAssim.Config, cWar) * 2.0,
            "Pacifistic M < 0 has strictly higher captive assimilation rate than Warlike M > 0");
        WarfareEconomy.ResolveCaptiveEscapesAndAssimilation(wAssim, 20.0, new TurnRecord());
        Check(cPac.Captives < cWar.Captives && cPac.Population == 120 && cWar.Population == 120,
            "Pacifistic settlement assimilates more captives into free residents than Warlike settlement (" + cPac.Captives + " vs " + cWar.Captives + ")");
    }

    // ---- 10. MartialEthosOrthogonalityAndHysteresis ----

    private static void MartialEthosOrthogonalityAndHysteresis()
    {
        // Part A: Four orthogonal (P, M) archetypes diverge cleanly from local geography & history (all Focus = Auto).
        void SetupCircumscribedValley(WorldState w, Camp c)
        {
            // Make outer fission ring (dist 2..6) arid desert with no freshwater so cRing -> 1.0.
            foreach (int t in w.Map.Radius(c.Tile, 6))
            {
                if (w.Map.Distance(c.Tile, t) <= 1) continue;
                var tile = w.Tiles[t];
                tile.Terrain = Terrain.Desert;
                tile.Environment = EnvironmentKind.Desert;
                tile.Food = 0; tile.PotentialFood = 0; tile.Freshwater = 0;
                tile.FreshwaterSource = FreshwaterSource.None;
                for (int s = 0; s < 4; s++)
                {
                    var sd = tile.Seasons[s];
                    sd.MaxFood = 0; sd.MaxPotentialFood = 0; sd.MaxFreshwater = 0; sd.AccessibleFreshwater = 0;
                    tile.Seasons[s] = sd;
                }
            }
            w.Config.Agriculture = new AgriculturalTechnologySettings { PloughEnabled = true, IrrigationEnabled = true };
            c.People.NeolithicTechnologies.Add(NeolithicTech.Plough);
            c.People.NeolithicTechnologies.Add(NeolithicTech.Irrigation);
            c.Workforce.Assign(WorkforceRoles.Farmer, 60, c.Population);
            c.PlantFood = 90000;
            c.AnimalFood = 0;
            c.Inventory.Pots = 80;
            w.Canals ??= new List<CanalSegment>();
            w.IrrigatedFields ??= new List<IrrigatedField>();
            int segId = w.NextId++;
            foreach (int t in w.Map.Radius(c.Tile, 1))
            {
                w.Tiles[t].CultivationOperator = c.Id;
                w.Tiles[t].CultivationCapital = 1.5;
                w.Tiles[t].Irrigated = true;
                w.Canals.Add(new CanalSegment { Id = segId++, Operator = c.Id, Source = c.Tile, From = c.Tile, Tile = t, Construction = 1.0, Condition = 1.0 });
                w.IrrigatedFields.Add(new IrrigatedField { Tile = t, Operator = c.Id, Endpoint = t, Area = 1.0, WaterService = 1.0, Soil = 0.5 });
            }
            KilnEconomy.Commit(w, c, 5.0, w.Days);
            CopperEconomy.CommitSmelter(w, c, 3.0, w.Days);
        }

        void SetupOpenEgalitarian(WorldState w, Camp c)
        {
            w.FixedHousing.RemoveAll(f => f.CampId == c.Id);
            w.HousingIndex = null;
            c.Inventory.LightHousingUnits = 30;
            c.PlantFood = 200;
            c.AnimalFood = 12000;
            c.Inventory.Pots = 0;
        }

        // Archetype 1: Stratified + Pacifistic (P > 0, M < 0)
        var wSP = BuildWorld(true, true, players: 1, width: 24, height: 16, withResources: false, civic: true);
        var cSP = AddNeolithicVillage(wSP, 0, 10, 8, population: 160);
        SetupCircumscribedValley(wSP, cSP);
        cSP.RecentTradeVolume = 120.0;
        cSP.RecentRaidExposure = 0;
        cSP.RecentMilitaryOutcome = 0;
        cSP.CivicSocialMemory = new CivicSocialMemory
        {
            Partners = new List<CivicTradePartner>
            {
                new CivicTradePartner { Camp = 901, AnnualVolume = 50.0 } // concentrated trade keeps P high, while tradeAct & sunk capital pull M < 0
            }
        };

        // Archetype 2: Stratified + Warlike (P > 0, M > 0)
        var wSW = BuildWorld(true, true, players: 1, width: 24, height: 16, withResources: false, civic: true);
        var cSW = AddNeolithicVillage(wSW, 0, 10, 8, population: 160);
        SetupCircumscribedValley(wSW, cSW);
        cSW.Captives = 35;
        cSW.Workforce.Assign(WorkforceRoles.Retinue, 20, cSW.Population);
        cSW.RecentRaidExposure = 0.90;
        cSW.RecentMilitaryOutcome = 0.90;
        cSW.RecentTradeVolume = 0;

        // Archetype 3: Egalitarian + Warlike (P < 0, M > 0) — Highland pastoral raiders with tempting unwalled neighbors
        var wEW = BuildWorld(true, true, players: 4, width: 24, height: 16, withResources: false, civic: true);
        var cEW = AddNeolithicVillage(wEW, 0, 10, 8, population: 80, husbandry: true);
        SetupOpenEgalitarian(wEW, cEW);
        wEW.Tiles[cEW.Tile].Relief = Relief.Highland;
        wEW.Herds.Add(new Herd { Id = wEW.NextId++, Tile = cEW.Tile, DomesticCamp = cEW.Id, OwnerSociety = cEW.SocietyId, Species = "horse", Animals = 150, Capacity = 200 });
        cEW.RecentRaidExposure = 0.80;
        cEW.RecentMilitaryOutcome = 0.85;
        cEW.Workforce.Assign(WorkforceRoles.Retinue, 8, cEW.Population);
        for (int p = 1; p <= 3; p++)
        {
            var rich = AddNeolithicVillage(wEW, p, 10 + p, 8, population: 60);
            var k = Remember(wEW, cEW, rich, populateIntel: false);
            k.WealthBand = 4; k.FortificationBand = 0; k.PredatorBand = 2; k.MilitaryBand = 3;
        }

        // Archetype 4: Egalitarian + Pacifistic (P < 0, M < 0) — Open lowland cooperative traders
        var wEP = BuildWorld(true, true, players: 1, width: 24, height: 16, withResources: false, civic: true);
        var cEP = AddNeolithicVillage(wEP, 0, 10, 8, population: 80);
        SetupOpenEgalitarian(wEP, cEP);
        cEP.RecentTradeVolume = 100.0;
        cEP.CivicSocialMemory = new CivicSocialMemory
        {
            Partners = new List<CivicTradePartner>
            {
                new CivicTradePartner { Camp = 901, AnnualVolume = 25.0 },
                new CivicTradePartner { Camp = 902, AnnualVolume = 25.0 },
                new CivicTradePartner { Camp = 903, AnnualVolume = 25.0 },
                new CivicTradePartner { Camp = 904, AnnualVolume = 25.0 }
            }
        };

        // Advance CivicGovernance + WarfareEconomy for 5 turns (100 yr) while refreshing driver conditions.
        foreach (var (w, c, keepExp, keepOut, keepTrade) in new[]
        {
            (wSP, cSP, 0.0, 0.0, 120.0),
            (wSW, cSW, 0.90, 0.90, 0.0),
            (wEW, cEW, 0.80, 0.85, 0.0),
            (wEP, cEP, 0.0, 0.0, 100.0)
        })
        {
            for (int step = 0; step < 5; step++)
            {
                c.RecentRaidExposure = keepExp;
                c.RecentMilitaryOutcome = keepOut;
                c.RecentTradeVolume = keepTrade;
                CivicGovernance.Close(w, new TurnRecord(), 20.0);
                WarfareEconomy.Close(w, new TurnRecord(), 20.0);
            }
        }

        Check(cSP.CivicStratification > 0.15 && cSP.CivicMartialEthos < -0.15,
            "Stratified+Pacifistic diverges to P>0, M<0 (P=" + cSP.CivicStratification.ToString("F2") + ", M=" + cSP.CivicMartialEthos.ToString("F2") + ")");
        Check(cSW.CivicStratification > 0.25 && cSW.CivicMartialEthos > 0.25,
            "Stratified+Warlike diverges to P>0, M>0 (P=" + cSW.CivicStratification.ToString("F2") + ", M=" + cSW.CivicMartialEthos.ToString("F2") + ")");
        Check(cEW.CivicStratification < -0.15 && cEW.CivicMartialEthos > 0.25,
            "Egalitarian+Warlike diverges to P<0, M>0 (P=" + cEW.CivicStratification.ToString("F2") + ", M=" + cEW.CivicMartialEthos.ToString("F2") + ")");
        Check(cEP.CivicStratification < -0.15 && cEP.CivicMartialEthos < -0.15,
            "Egalitarian+Pacifistic diverges to P<0, M<0 (P=" + cEP.CivicStratification.ToString("F2") + ", M=" + cEP.CivicMartialEthos.ToString("F2") + ")");

        // Daughter M dampening via InitializeDaughterView.
        var daughterView = new Camp { CivicMartialEthos = 0, MartialFocus = MartialFocus.Martial, SecurityPosture = SecurityPosture.Alert, Captives = 9 };
        WarfareEconomy.InitializeDaughterView(wSW, cSW, daughterView);
        Near(daughterView.CivicMartialEthos, wSW.Config.Chalcolithic.DaughterMartialRetention * cSW.CivicMartialEthos,
            "fission daughter retains DaughterMartialRetention * parent M");
        Check(daughterView.MartialFocus == MartialFocus.Auto && daughterView.SecurityPosture == SecurityPosture.Normal
            && daughterView.Captives == 0 && daughterView.RecentRaidExposure == 0 && daughterView.PredatorReputation == 0,
            "fission daughter resets MartialFocus, SecurityPosture, Captives, RaidExposure, and PredatorReputation");

        // Part B: Reversible hysteresis — scarred camp retains positive M under neutral forcing, then reverses cleanly!
        var cfg = wSW.Config;
        double mScarred = 0.55;
        double mCalm = -0.55;
        for (int turn = 0; turn < 12; turn++)
        {
            mScarred = WarfareEconomy.AdvanceMartialEthos(cfg, mScarred, 0.0, 20.0);
            mCalm = WarfareEconomy.AdvanceMartialEthos(cfg, mCalm, 0.0, 20.0);
        }
        Check(mScarred > 0.15 && mScarred < 0.25,
            "scarred camp retains bistable positive hysteresis near +0.20 under neutral forcing (" + mScarred.ToString("F3") + ")");
        Check(mCalm < -0.15 && mCalm > -0.25,
            "long-peaceful camp retains symmetric negative hysteresis near -0.20 under neutral forcing (" + mCalm.ToString("F3") + ")");

        // Sustained peaceful trade + Conciliatory focus cleanly reverses polarity (zero absorbing trap!).
        double targetConc = WarfareEconomy.TargetMartialEthos(cfg, -0.10, MartialFocus.Conciliatory);
        Near(targetConc, -0.45, "Conciliatory focus shifts target M by -MartialFocusSteeringShift");
        for (int turn = 0; turn < 6; turn++)
            mScarred = WarfareEconomy.AdvanceMartialEthos(cfg, mScarred, targetConc, 20.0);
        Check(mScarred < -0.25,
            "scarred camp cleanly reverses into Pacifistic polarity under Conciliatory trade (" + mScarred.ToString("F3") + ")");
    }

    // ---- 11. SymmetricPoleTradeOffs ----

    private static void SymmetricPoleTradeOffs()
    {
        var w = BuildWorld(true, true, players: 4, withResources: false, trade: true, civic: true);
        w.Config.ImmigrationEnabled = true;
        var pacA = AddNeolithicVillage(w, 0, 4, 8, population: 100);
        var pacB = AddNeolithicVillage(w, 1, 7, 8, population: 100);
        var warA = AddNeolithicVillage(w, 2, 14, 8, population: 100);
        var warB = AddNeolithicVillage(w, 3, 17, 8, population: 100);

        pacA.CivicMartialEthos = -0.80;
        pacB.CivicMartialEthos = -0.80;
        warA.CivicMartialEthos = 0.80;
        warB.CivicMartialEthos = 0.80;

        // 1. Trade bargaining friction (TradeMarginMultiplier & live Trade.Plan comparison).
        double mPac = WarfareEconomy.TradeMarginMultiplier(w.Config, pacA, pacB);
        double mWar = WarfareEconomy.TradeMarginMultiplier(w.Config, warA, warB);
        Check(mPac < 0.80 && mWar > 1.25, "Pacifistic M < 0 lowers trade margin; Warlike M > 0 raises it");
        warA.PredatorReputation = 0.75;
        double mPred = WarfareEconomy.TradeMarginMultiplier(w.Config, warA, warB);
        Check(mPred > mWar + 0.20, "PredatorReputation adds further trade margin penalty");

        // Borderline trade test: identical published value curves clear cleanly at M < 0 and are blocked at M > 0 / Predator.
        WorldState MakeTradePair(double mVal, double predVal)
        {
            var wt = BuildWorld(true, true, players: 2, withResources: false, trade: true);
            wt.Config.TradeFoodEnabled = false;
            wt.Config.TradeMargin = 0.90; // clears iff margin <= 0.98 (1.98x marginal ratio at dist 1, transport 0.01)
            var a = AddNeolithicVillage(wt, 0, 5, 8, population: 80);
            var b = AddNeolithicVillage(wt, 1, 6, 8, population: 80);
            a.CivicMartialEthos = mVal; b.CivicMartialEthos = mVal;
            a.PredatorReputation = predVal; b.PredatorReputation = predVal;
            a.Inventory.Cloth = 100; a.Inventory.HousingMaterial = 0; a.Inventory.Pots = 0; a.Inventory.HandTools = 0; a.Inventory.Tools = 0; a.Inventory.LightHousingUnits = 0;
            b.Inventory.Cloth = 0; b.Inventory.HousingMaterial = 100; b.Inventory.Pots = 0; b.Inventory.HandTools = 0; b.Inventory.Tools = 0; b.Inventory.LightHousingUnits = 0;
            a.EconomicLabor = new EconomicLaborPlan
            {
                TradeValues = new List<TradeValueSchedule>
                {
                    new TradeValueSchedule { Good = TradeGood.Cloth, Offset = 0, Floor = 0, Ends = new[] { 500.0 }, Values = new[] { 1.0 } },
                    new TradeValueSchedule { Good = TradeGood.HousingMaterial, Offset = 0, Floor = 0, Ends = new[] { 500.0 }, Values = new[] { 2.0 } }
                }
            };
            b.EconomicLabor = new EconomicLaborPlan
            {
                TradeValues = new List<TradeValueSchedule>
                {
                    new TradeValueSchedule { Good = TradeGood.Cloth, Offset = 0, Floor = 0, Ends = new[] { 500.0 }, Values = new[] { 2.0 } },
                    new TradeValueSchedule { Good = TradeGood.HousingMaterial, Offset = 0, Floor = 0, Ends = new[] { 500.0 }, Values = new[] { 1.0 } }
                }
            };
            Remember(wt, a, b, populateIntel: true);
            Remember(wt, b, a, populateIntel: true);
            return wt;
        }
        var planPac = Trade.Plan(MakeTradePair(-0.85, 0.0));
        var planWarPure = Trade.Plan(MakeTradePair(0.85, 0.0));
        var planWarPred = Trade.Plan(MakeTradePair(0.85, 0.70));
        double volPac = planPac.Agreements.Sum(a => a.WantQuantity + a.GiveQuantity);
        double volWar = planWarPred.Agreements.Sum(a => a.WantQuantity + a.GiveQuantity);
        Check(planPac.Agreements.Count > 0 && planWarPure.Agreements.Count == 0 && planWarPred.Agreements.Count == 0 && volPac > volWar,
            "Pacifistic M < 0 clears borderline trade (" + volPac.ToString("F2") + ") while Warlike M > 0 and predatory pairs are blocked by elevated margin");

        // 2. Peaceful immigration pull (Immigration.PolicyFor PrivateCost).
        warA.PredatorReputation = 0;
        var polPac = Immigration.PolicyFor(w, warB, pacA, 3, 0);
        var polWar = Immigration.PolicyFor(w, pacB, warA, 3, 0);
        Check(polPac.PrivateCost < polWar.PrivateCost - 0.04,
            "Pacifistic destination has strictly lower Immigration PrivateCost than Warlike destination");
        warA.PredatorReputation = 0.75;
        var polPred = Immigration.PolicyFor(w, pacB, warA, 3, 0);
        Check(polPred.PrivateCost > polWar.PrivateCost + 0.02,
            "PredatorReputation further raises Immigration PrivateCost");
        warA.PredatorReputation = 0;

        // 3. Captive assimilation speed.
        Check(WarfareEconomy.CaptiveAssimilationRate(w.Config, pacA) > WarfareEconomy.CaptiveAssimilationRate(w.Config, warA) * 2.0,
            "Pacifistic M < 0 accelerates captive assimilation");

        // 4. Civic cohesion & idle warrior peacetime feud friction (NeolithicProduction.SocialCohesion).
        double cohPac = NeolithicProduction.SocialCohesion(w, pacA, pacA.Population);
        double cohWarNoRet = NeolithicProduction.SocialCohesion(w, warA, warA.Population);
        Check(cohPac > cohWarNoRet + 1e-4, "Pacifistic M < 0 raises SocialCohesion over Warlike M > 0");

        warA.Workforce.Assign(WorkforceRoles.Retinue, 12, warA.Population);
        warA.RecentRaidExposure = 0;
        double idlePenalty = WarfareEconomy.IdleWarriorCrowdingPenalty(w, warA);
        double cohWarIdle = NeolithicProduction.SocialCohesion(w, warA, warA.Population);
        Check(idlePenalty > 0.05 && cohWarIdle < cohWarNoRet - 1e-4,
            "idle Retinue in peacetime at M > 0 imposes extra feud friction on SocialCohesion");
        warA.RecentRaidExposure = 1.0;
        Near(WarfareEconomy.IdleWarriorCrowdingPenalty(w, warA), 0.0,
            "active frontier threat eliminates idle-warrior peacetime feud penalty");
        warA.RecentRaidExposure = 0;

        // 5. Combat cohesion (M > 0 wins combat morale, yet M = -1 stays >= 0.82x defensive floor).
        pacA.Workforce.Assign(WorkforceRoles.Retinue, 12, pacA.Population);
        Check(WarfareEconomy.ProjectedOffensivePower(w, warA, warB.Tile) > WarfareEconomy.ProjectedOffensivePower(w, pacA, pacB.Tile) * 1.4,
            "Warlike M > 0 boosts offensive combat power");
        Check(WarfareEconomy.DefensivePower(w, warA) > WarfareEconomy.DefensivePower(w, pacA) * 1.2,
            "Warlike M > 0 boosts defensive combat power");
        Near(WarfareEconomy.DefensiveMoraleMultiplier(-1.0), 0.82,
            "Pacifistic M = -1 retains 0.82x defensive morale floor (never defenseless)");

        // 6. MartialAusterity QoL friction (M > 0 tolerates emergency austerity better than M < 0).
        pacA.SecurityPosture = SecurityPosture.MartialAusterity;
        warA.SecurityPosture = SecurityPosture.MartialAusterity;
        Check(WarfareEconomy.AusterityQoLMultiplier(w, warA) > WarfareEconomy.AusterityQoLMultiplier(w, pacA) + 0.05,
            "Warlike M > 0 incurs lower MartialAusterity QoL friction than Pacifistic M < 0");

        // 7. Deterrence signal, domestic raid pushback, and Slice C cooperative trust seam.
        Check(WarfareEconomy.DeterrenceSignalMultiplier(warA) > WarfareEconomy.DeterrenceSignalMultiplier(pacA),
            "Warlike M > 0 increases deterrence signal");
        Check(WarfareEconomy.DomesticRaidPushbackFactor(warA) < WarfareEconomy.DomesticRaidPushbackFactor(pacA),
            "Warlike M > 0 lowers domestic raid pushback");
        Check(WarfareEconomy.CooperativeTrustFactor(pacA) > WarfareEconomy.CooperativeTrustFactor(warA),
            "Pacifistic M < 0 improves Slice C CooperativeTrustFactor");
        double trustBefore = WarfareEconomy.CooperativeTrustFactor(pacA);
        WarfareEconomy.RecordPatronAction(pacA, 0.5, 20.0);
        Check(pacA.PatronReputation >= 0.5 && WarfareEconomy.CooperativeTrustFactor(pacA) > trustBefore,
            "RecordPatronAction updates PatronReputation and CooperativeTrustFactor");
    }

    // ---- 12. ObservationSafeDatedMilitaryIntelAndSchema32 ----

    private static void ObservationSafeDatedMilitaryIntelAndSchema32()
    {
        var w = BuildWorld(true, true, players: 4, width: 24, height: 16, withResources: false, expeditions: true, trade: true, civic: true);
        var obsCamp = AddNeolithicVillage(w, 0, 2, 8, population: 90, copperWorking: true);
        var tgtCamp = AddNeolithicVillage(w, 1, 12, 8, population: 200, copperWorking: true);
        var thirdA = AddNeolithicVillage(w, 2, 18, 4, population: 120, copperWorking: true);
        var thirdB = AddNeolithicVillage(w, 3, 20, 4, population: 60, copperWorking: false);

        // Configure rich target state (well inside discrete bands so private mutations stay within band for leakage check).
        tgtCamp.Workforce.Assign(WorkforceRoles.Retinue, 14, tgtCamp.Population);
        tgtCamp.Inventory.CopperWeapons = 16;
        tgtCamp.Inventory.CopperIngots = 40;
        tgtCamp.PlantFood = 80000;
        tgtCamp.PredatorReputation = 0.75; // PredatorBand = 3
        tgtCamp.PatronReputation = 0.65;   // PatronBand = 2
        tgtCamp.CivicComplexity = 0.5;
        WarfareEconomy.CommitFortification(w, tgtCamp, 20.0, 0, WarfareEconomy.RequiredFortificationCapital(w.Config, 1, tgtCamp.Population), false, w.Days);
        tgtCamp.UseActiveFortification = false;

        // 1. Hunter scouting sighting (ContactSource.Scout) refreshes all dated bands.
        var scout = new Hunter
        {
            Id = w.NextId++,
            Player = 0,
            SourceCamp = obsCamp.Id,
            SocietyId = obsCamp.SocietyId,
            Tile = w.Map.At(11, 8), // adjacent to tgtCamp (within vision)
            Population = 8,
            CarriedFood = 10000,
            ScoutObjective = ScoutObjective.ContactRouteSearch
        };
        w.Hunters.Add(scout);
        ContactKnowledge.EndTurn(w, new PhaseExecution(1), new[] { new Order(OrderKind.Prospect, scout.Id) });

        var contact = obsCamp.People.Memory.Find(tgtCamp.Id);
        Check(contact != null && contact.Source == ContactSource.Scout && contact.IntelTurn == w.Turn,
            "Hunter scout refreshes target contact with ContactSource.Scout and current IntelTurn");
        Check(contact.SizeBand == 3 && contact.FortificationBand == 1 && contact.MilitaryBand >= 3
            && contact.CopperArmingBand == 2 && contact.WealthBand >= 3
            && contact.PredatorBand == 3 && contact.PatronBand == 2,
            "scout sighting populates accurate qualitative military intel bands");

        // Check ObservationContract SchemaVersion == 32 and DTO serialization roundtrip.
        var builder = new AgentObservationBuilder();
        var obs = builder.Build(w, 0);
        string json = ObservationContract.Serialize(obs, obsCamp.Mandate);
        var dto = ObservationContract.Deserialize(json);
        Check(AgentObservation.SchemaVersion == 32 && dto.Schema == 32 && obs.WarfareEnabled && dto.WarfareEnabled,
            "AgentObservation.SchemaVersion remains 32 with WarfareEnabled == true");
        var kDto = dto.KnownSettlements.Single(k => k.Camp == tgtCamp.Id);
        Check(kDto.IntelTurn == w.Turn && kDto.SizeBand == 3 && kDto.FortificationBand == 1
            && kDto.MilitaryBand == contact.MilitaryBand && kDto.CopperArmingBand == 2
            && kDto.WealthBand == contact.WealthBand && kDto.PredatorBand == 3 && kDto.PatronBand == 2,
            "ObservedContactDto serializes and deserializes all dated qualitative bands cleanly");

        // 2. Reflection check: ObservedContactDto NEVER exposes raw internal M, exact Population, exact CopperWeapons, or Captives!
        var contactFieldNames = typeof(ObservedContactDto)
            .GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Select(f => f.Name)
            .ToArray();
        foreach (string forbidden in new[] { "CivicMartialEthos", "LastEnvironmentalMartialEthos", "Population", "CopperWeapons", "RetinuePopulation", "Captives", "Food" })
            Check(!contactFieldNames.Contains(forbidden), "ObservedContactDto never contains forbidden private field " + forbidden);

        // 3. Frozen dated intel when unrefreshed: pull scout away, advance turn, mutate target dramatically!
        int scoutTurn = w.Turn;
        scout.Tile = obsCamp.Tile;
        w.Turn += 3;
        tgtCamp.Population = 550; // SizeBand would become 4
        WarfareEconomy.CommitFortification(w, tgtCamp, 20.0, 0, WarfareEconomy.RequiredFortificationCapital(w.Config, 2, tgtCamp.Population), true, w.Days);
        tgtCamp.UseActiveFortification = false;
        tgtCamp.Inventory.CopperWeapons = 0; // CopperArmingBand would become 0
        tgtCamp.PredatorReputation = 0;      // PredatorBand would become 0
        tgtCamp.CivicMartialEthos = -0.95;
        ContactKnowledge.EndTurn(w, new PhaseExecution(1));

        Check(contact.IntelTurn == scoutTurn && contact.SizeBand == 3 && contact.FortificationBand == 1
            && contact.CopperArmingBand == 2 && contact.PredatorBand == 3,
            "unrefreshed foreign contact stays frozen at prior IntelTurn and stale bands");

        // Mutating unseen target's raw M, exact Population, CopperWeapons, Captives, Food changes ZERO bytes of Player 0's JSON!
        string jsonBeforeMut = ObservationContract.Serialize(builder.Build(w, 0), obsCamp.Mandate);
        tgtCamp.CivicMartialEthos = 0.95;
        tgtCamp.Population = 620;
        tgtCamp.Inventory.CopperWeapons = 77;
        tgtCamp.Inventory.CopperIngots = 999;
        tgtCamp.Captives = 45;
        tgtCamp.PlantFood = 123456;
        string jsonAfterMut = ObservationContract.Serialize(builder.Build(w, 0), obsCamp.Mandate);
        Check(jsonBeforeMut == jsonAfterMut,
            "mutating target's raw CivicMartialEthos, exact Population, CopperWeapons, Captives, and stocks leaks ZERO bytes into foreign observation");

        // Even WITH a fresh live PopulateIntel where qualitative bands remain unchanged, flipping raw M (-0.9 -> +0.9) leaks ZERO bytes!
        tgtCamp.Workforce.Assign(WorkforceRoles.Retinue, 2, tgtCamp.Population); // 14 + 2 = 16 total Retinue: DefPower stays solidly inside MilitaryBand 5 ([400, 1100)) across M = -0.90..+0.90
        tgtCamp.CivicMartialEthos = -0.90;
        WarfareEconomy.PopulateIntel(w, contact, tgtCamp, w.Turn);
        string jsonMLow = ObservationContract.Serialize(builder.Build(w, 0), obsCamp.Mandate);
        tgtCamp.CivicMartialEthos = 0.90;
        tgtCamp.Captives = 80;
        WarfareEconomy.PopulateIntel(w, contact, tgtCamp, w.Turn);
        string jsonMHigh = ObservationContract.Serialize(builder.Build(w, 0), obsCamp.Mandate);
        Check(jsonMLow == jsonMHigh,
            "refreshing qualitative intel with different raw CivicMartialEthos and Captives inside same bands leaks ZERO bytes");

        // 4. Trade refresh updates SizeBand/FortificationBand/CopperArmingBand/PredatorBand at current Turn.
        tgtCamp.Inventory.CopperWeapons = 0;
        tgtCamp.PredatorReputation = 0;
        w.Turn += 1;
        ContactKnowledge.RecordTrade(w, obsCamp.People, tgtCamp);
        Check(contact.IntelTurn == w.Turn && contact.SizeBand == 4 && contact.FortificationBand == 2
            && contact.CopperArmingBand == 0 && contact.PredatorBand == 0,
            "ContactKnowledge.RecordTrade refreshes SizeBand, FortificationBand, CopperArmingBand, and PredatorBand");

        // 5. Kinship refresh populates bands on both parent and daughter.
        w.Turn += 1;
        ContactKnowledge.RecordKin(w, obsCamp.People, tgtCamp.People, obsCamp, tgtCamp);
        Check(obsCamp.People.Memory.Find(tgtCamp.Id).IntelTurn == w.Turn
            && tgtCamp.People.Memory.Find(obsCamp.Id).IntelTurn == w.Turn
            && tgtCamp.People.Memory.Find(obsCamp.Id).SizeBand == WarfareEconomy.ComputeSizeBand(obsCamp),
            "ContactKnowledge.RecordKin refreshes dated qualitative intel on both societies");

        // 6. Raid refresh (RecordRaid) creates contact with ContactSource.Raid and bands for a previously unknown distant attacker.
        var freshVictim = AddNeolithicVillage(w, 3, 22, 12, population: 60);
        var distantRaider = AddNeolithicVillage(w, 2, 18, 12, population: 120);
        distantRaider.PredatorReputation = 0.70;
        Check(freshVictim.People.Memory.Find(distantRaider.Id) == null, "victim has no prior contact with distant raider");
        ContactKnowledge.RecordRaid(w, freshVictim.People, distantRaider);
        var raidContact = freshVictim.People.Memory.Find(distantRaider.Id);
        Check(raidContact != null && raidContact.Source == ContactSource.Raid && raidContact.IntelTurn == w.Turn
            && raidContact.PredatorBand == 3 && raidContact.SizeBand == 2,
            "ContactKnowledge.RecordRaid identifies attacker with ContactSource.Raid and dated PredatorBand");

        // 7. OwnRaids isolation: Player 0 never sees third-party raids between Player 2 and Player 3.
        var thirdRaid = new RaidReport { Turn = w.Turn, Attacker = thirdA.Id, Defender = thirdB.Id, Status = "Raided" };
        var ownRaid = new RaidReport { Turn = w.Turn, Attacker = obsCamp.Id, Defender = tgtCamp.Id, Status = "Repulsed" };
        w.History.Add(new TurnRecord { Turn = w.Turn, Raids = new List<RaidReport> { thirdRaid, ownRaid } });
        var dtoOwn = ObservationContract.Deserialize(ObservationContract.Serialize(builder.Build(w, 0), obsCamp.Mandate));
        var s0 = dtoOwn.Settlements.Single(s => s.Id == obsCamp.Id);
        Check(s0.OwnRaids != null && s0.OwnRaids.Length == 1 && s0.OwnRaids[0].Attacker == obsCamp.Id,
            "SettlementObservation.OwnRaids exposes only own raids and never leaks third-party raids");
    }

    // ---- 13. DemandControlSurvivalSanctityAndMartialAusterity ----

    private static void DemandControlSurvivalSanctityAndMartialAusterity()
    {
        // Part A: Survival meals & Protected clothing ALWAYS outrank Retinue, CopperWeapons, and walls under food stress.
        WorldState MakeHungryCamp(bool warfare)
        {
            var w = BuildWorld(true, warfare, players: 1, withResources: true, physicalDemography: true);
            w.Config.ElderKernelSplit = true;
            w.Config.SurplusFundedBirths = true;
            var c = AddNeolithicVillage(w, 0, 8, 8, population: 60, copperWorking: true, construction: true);
            c.PlantFood = 0;
            c.AnimalFood = 0;
            c.Inventory.Cloth = 0;
            c.Inventory.HousingMaterial = 80;
            c.Inventory.CopperIngots = 25;
            c.Inventory.HandTools = 20;
            c.Inventory.Tools = 10;
            c.RecentRaidExposure = 0.90;
            c.SecurityPosture = SecurityPosture.MartialAusterity;
            // Tight food tiles so nearly all workers are needed for Survival food & Protected clothing.
            foreach (int t in w.Map.Radius(c.Tile, 1))
            {
                w.Tiles[t].Food = 45;
                w.Tiles[t].PotentialFood = 200;
                for (int s = 0; s < 4; s++)
                {
                    var sd = w.Tiles[t].Seasons[s];
                    sd.MaxFood = 45;
                    sd.MaxPotentialFood = 200;
                    sd.FoodRecoveryPerDay = 0.002f;
                    w.Tiles[t].Seasons[s] = sd;
                }
                w.Resources.Stone[t] = 300;
                w.Resources.Clay[t] = 300;
                w.Resources.Wood[t] = 600;
            }
            w.MaterialIndex = null;
            return w;
        }

        var wHungryPeace = MakeHungryCamp(false);
        var wHungryWar = MakeHungryCamp(true);
        var intPeace = DemandController.Plan(wHungryPeace, wHungryPeace.Camps[0], EconomicIntent.From(wHungryPeace.Camps[0]), out _, out var allocPeace);
        var intWar = DemandController.Plan(wHungryWar, wHungryWar.Camps[0], EconomicIntent.From(wHungryWar.Camps[0]), out _, out var allocWar);

        Check(allocWar.FoodGatherers + allocWar.Farmers > 0, "Survival food workers are staffed under food stress");
        Near(allocWar.ExpectedSupply, allocPeace.ExpectedSupply,
            "MartialAusterity under food stress NEVER cuts Survival food supply below non-warfare baseline", 0.05);
        int starvedRetinue = intWar.Assignments.Where(a => a.Role == WorkforceRoles.Retinue).Sum(a => a.Population);
        Check(starvedRetinue <= 2,
            "Survival meals outrank Retinue staffing under severe food scarcity (retinue=" + starvedRetinue + ")");

        // EquipmentTarget strictly excludes WorkforceRoles.Retinue.
        var wEq = BuildWorld(true, true, players: 1, withResources: true, physicalDemography: true);
        var cEq = AddNeolithicVillage(wEq, 0, 8, 8, population: 120, copperWorking: true);
        cEq.RecentRaidExposure = 0.85;
        cEq.SecurityPosture = SecurityPosture.Alert;
        cEq.Captives = 26; // forces Continuity captivePolicing Retinue
        foreach (int t in wEq.Map.Radius(cEq.Tile, 1)) { wEq.Resources.Stone[t] = 400; wEq.Resources.Clay[t] = 400; wEq.Resources.Wood[t] = 900; }
        var intEq = DemandController.Plan(wEq, cEq, EconomicIntent.From(cEq), out _, out var allocEq);
        int eqRetinue = intEq.Assignments.Where(a => a.Role == WorkforceRoles.Retinue).Sum(a => a.Population);
        Check(eqRetinue >= 1, "DemandControl Continuity staffs Retinue to police captives (" + eqRetinue + ")");
        int nonEquipRoles = allocEq.Staff
            .Where(p => WorkforceRoles.Extractors.Contains(p.Key) || p.Key == WorkforceRoles.Herder
                || p.Key == WorkforceRoles.Farmer || p.Key == WorkforceRoles.Steward || p.Key == WorkforceRoles.Retinue)
            .Sum(p => p.Value);
        Check(intEq.Labor != null && intEq.Labor.EquipmentTarget <= allocEq.Staff.Sum(p => p.Value) - nonEquipRoles + 1e-6,
            "DemandControl EquipmentTarget strictly excludes WorkforceRoles.Retinue");

        // Quiet safe camp assigns zero unnecessary baseline guard Retinue.
        var wQuiet = BuildWorld(true, true, players: 1, withResources: false, physicalDemography: true);
        var cQuiet = AddNeolithicVillage(wQuiet, 0, 8, 8, population: 80, copperWorking: false);
        cQuiet.RecentRaidExposure = 0;
        cQuiet.Captives = 0;
        cQuiet.CivicMartialEthos = -0.35;
        cQuiet.SecurityPosture = SecurityPosture.Normal;
        var intQuiet = DemandController.Plan(wQuiet, cQuiet, EconomicIntent.From(cQuiet), out _, out _);
        Check(intQuiet.Assignments.Where(a => a.Role == WorkforceRoles.Retinue).Sum(a => a.Population) == 0,
            "quiet safe camp staffs zero unnecessary Retinue");

        // Part B: MartialAusterity throttles non-military Development to accelerate urgent walls/weapons without starving residents.
        WorldState MakeThreatenedVillage(SecurityPosture posture)
        {
            var w = BuildWorld(true, true, players: 1, withResources: true, physicalDemography: true);
            var c = AddNeolithicVillage(w, 0, 8, 8, population: 120, copperWorking: true, construction: true);
            c.RecentRaidExposure = 0.75;
            c.SecurityPosture = posture;
            c.PlantFood = 30000;
            c.Inventory.HousingMaterial = 120;
            c.Inventory.CopperIngots = 30;
            c.Inventory.Tools = 40;
            c.Inventory.HandTools = 40;
            foreach (int t in w.Map.Radius(c.Tile, 1))
            {
                w.Tiles[t].Food = 1200;
                w.Tiles[t].PotentialFood = 10000;
                for (int s = 0; s < 4; s++) { var sd = w.Tiles[t].Seasons[s]; sd.MaxFood = 1200; sd.MaxPotentialFood = 10000; w.Tiles[t].Seasons[s] = sd; }
                w.Resources.Stone[t] = 500;
                w.Resources.Clay[t] = 500;
                w.Resources.Wood[t] = 1200;
            }
            w.MaterialIndex = null;
            return w;
        }

        var wNorm = MakeThreatenedVillage(SecurityPosture.Normal);
        var wAust = MakeThreatenedVillage(SecurityPosture.MartialAusterity);
        var intNorm = DemandController.Plan(wNorm, wNorm.Camps[0], EconomicIntent.From(wNorm.Camps[0]), out _, out var allocNorm);
        var intAust = DemandController.Plan(wAust, wAust.Camps[0], EconomicIntent.From(wAust.Camps[0]), out _, out var allocAust);

        allocNorm.Ceilings.TryGetValue(CraftGood.FortificationConstruction, out double wallNorm);
        allocAust.Ceilings.TryGetValue(CraftGood.FortificationConstruction, out double wallAust);
        allocNorm.Ceilings.TryGetValue(CraftGood.CopperWeapons, out double wepNorm);
        allocAust.Ceilings.TryGetValue(CraftGood.CopperWeapons, out double wepAust);
        int retNorm = intNorm.Assignments.Where(a => a.Role == WorkforceRoles.Retinue).Sum(a => a.Population);
        int retAust = intAust.Assignments.Where(a => a.Role == WorkforceRoles.Retinue).Sum(a => a.Population);

        Check(wallAust + wepAust + retAust > wallNorm + wepNorm + retNorm,
            "MartialAusterity expands urgent military staffing/fortifications/weapons over Normal posture");
        Check(allocAust.FieldExpansionSteps <= allocNorm.FieldExpansionSteps,
            "MartialAusterity throttles non-military field expansion");

        // Resolve full turn under MartialAusterity: builds walls/weapons and NEVER starves residents!
        var rAust = new TurnResolver(new PhaseExecution(1)).Resolve(wAust, new Dictionary<int, List<Order>>());
        var dAust = rAust.Demographics.Single(d => d.Camp == wAust.Camps[0].Id);
        Check(dAust.StarvationDeaths < 1e-6 && wAust.Camps[0].FoodNeedsMetRatio >= 0.99,
            "MartialAusterity resolution keeps residents fully fed with zero starvation deaths");
        Check(WarfareEconomy.FortificationCapital(wAust, wAust.Camps[0], wAust.Days) > 0
            || wAust.Camps[0].Inventory.CopperWeapons > 0,
            "MartialAusterity actually builds urgent walls or casts CopperWeapons during resolution");
    }

    // ---- 14. UnifiedOrdersFlightEvasionAndNonDegenerateAI ----

    private static void UnifiedOrdersFlightEvasionAndNonDegenerateAI()
    {
        // Part A: Player 0, AI, and RL share identical MartialFocus / SecurityPosture / LaunchRaid validation (incl. BuildForValidation).
        var w = BuildWorld(true, true, players: 2, withResources: false, physicalDemography: true);
        var p0 = AddNeolithicVillage(w, 0, 5, 6, population: 90, copperWorking: true);
        var p1 = AddNeolithicVillage(w, 1, 8, 6, population: 90, copperWorking: true);
        Remember(w, p0, p1, populateIntel: true);
        Remember(w, p1, p0, populateIntel: true);

        var index = new PlanningIndex(w);
        var builder = new AgentObservationBuilder();
        var obs0Full = builder.Build(w, 0, index);
        var obs0Val = builder.BuildForValidation(w, 0, index);
        var obs1Full = builder.Build(w, 1, index);
        var obs1Val = builder.BuildForValidation(w, 1, index);

        Check(obs0Full.Settlements[0].RaidTargetCamps.Contains(p1.Id), "full observation populates RaidTargetCamps for Player 0");
        Check(obs0Val.Settlements[0].RaidTargetCamps.Contains(p1.Id) && obs0Val.KnownSettlements.Count == 0,
            "BuildForValidation populates RaidTargetCamps identically while keeping KnownSettlements empty");
        Check(obs1Full.Settlements[0].RaidTargetCamps.Contains(p0.Id) && obs1Val.Settlements[0].RaidTargetCamps.Contains(p0.Id),
            "AI Player 1 gets identical RaidTargetCamps on both full and BuildForValidation observations");

        var raid0 = new Order(OrderKind.LaunchRaid, p0.Id, target: p1.Id);
        var focus0 = new Order(OrderKind.MartialFocus, p0.Id, target: (int)MartialFocus.Martial);
        var posture0 = new Order(OrderKind.SecurityPosture, p0.Id, target: (int)SecurityPosture.Alert);
        foreach (var o in new[] { obs0Full, obs0Val })
        {
            Check(OrderRules.Validate(o, raid0) == null, "LaunchRaid validates cleanly on full and validation observations");
            Check(OrderRules.Validate(o, focus0) == null, "MartialFocus validates cleanly");
            Check(OrderRules.Validate(o, posture0) == null, "SecurityPosture validates cleanly");
            Check(OrderRules.Validate(o, new Order(OrderKind.MartialFocus, p0.Id, target: 3)) != null, "out-of-range MartialFocus rejected");
            Check(OrderRules.Validate(o, new Order(OrderKind.SecurityPosture, p0.Id, target: -1)) != null, "negative SecurityPosture rejected");
            Check(OrderRules.Validate(o, new Order(OrderKind.LaunchRaid, p0.Id, target: p0.Id)) != null, "self-targeted LaunchRaid rejected");
            Check(OrderRules.Validate(o, new Order(OrderKind.LaunchRaid, p0.Id, target: p1.Id, destination: p0.Tile)) != null, "LaunchRaid with Destination rejected");
            Check(OrderRules.Validate(o, new Order(OrderKind.LaunchRaid, p0.Id, target: p1.Id, population: 5)) != null, "LaunchRaid with Population rejected");
        }

        // LegalActions.Build matches OrderRules.Validate identically for Player 0 and Player 1.
        var mask0 = LegalActions.Build(obs0Full).Single(m => m.Entity == p0.Id);
        var mask1 = LegalActions.Build(obs1Full).Single(m => m.Entity == p1.Id);
        Check(mask0.Allows(raid0) && mask0.Allows(focus0) && mask0.Allows(posture0),
            "LegalActions mask for Player 0 includes MartialFocus, SecurityPosture, and LaunchRaid");
        Check(mask1.Allows(new Order(OrderKind.LaunchRaid, p1.Id, target: p0.Id))
            && mask1.Allows(new Order(OrderKind.MartialFocus, p1.Id, target: (int)MartialFocus.Conciliatory))
            && mask1.Allows(new Order(OrderKind.SecurityPosture, p1.Id, target: (int)SecurityPosture.MartialAusterity)),
            "LegalActions mask for AI Player 1 matches unified contract");

        // Submitting policy orders (MartialFocus + SecurityPosture) AND ordinary order (LaunchRaid) together succeeds.
        p0.EconomyAutomationTurns = 0;
        p1.EconomyAutomationTurns = 0;
        var recComb = new TurnResolver(new PhaseExecution(1)).Resolve(w, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { focus0, posture0, raid0 }
        });
        Check(p0.MartialFocus == MartialFocus.Martial && p0.SecurityPosture == SecurityPosture.Alert,
            "policy orders MartialFocus and SecurityPosture commit alongside ordinary LaunchRaid");
        Check(recComb.Raids != null && recComb.Raids.Count == 1 && recComb.Raids[0].Attacker == p0.Id,
            "LaunchRaid executes cleanly in same turn as policy orders");

        // Part B: Organic flight evasion — defender Move on same turn yields Status = "Evaded" with zero loot/deaths/leakage.
        var wEvade = BuildWorld(true, true, players: 2, withResources: false, physicalDemography: true);
        var attE = AddNeolithicVillage(wEvade, 0, 5, 6, population: 120, copperWorking: true);
        var defE = AddNeolithicVillage(wEvade, 1, 8, 6, population: 60, copperWorking: false);
        defE.IsVillage = false; // mobile camp fleeing raid
        attE.EconomyAutomationTurns = 0;
        defE.EconomyAutomationTurns = 0;
        int evadeDest = wEvade.Map.At(9, 6);
        Remember(wEvade, attE, defE, populateIntel: true);
        var rEvade = new TurnResolver(new PhaseExecution(1)).Resolve(wEvade, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.LaunchRaid, attE.Id, target: defE.Id) },
            [1] = new List<Order> { new Order(OrderKind.Move, defE.Id, destination: evadeDest) }
        });
        Check(defE.Tile == evadeDest, "mobile defender moved to evade raid");
        Check(rEvade.Raids != null && rEvade.Raids.Count == 1 && rEvade.Raids[0].Status == "Evaded",
            "simultaneous defender Move triggers Status == Evaded");
        var rrE = rEvade.Raids[0];
        Check(rrE.AnimalsTaken == 0 && rrE.CaptivesTaken == 0 && rrE.FoodLooted == 0
            && rrE.AttackerMortalityRate == 0 && rrE.DefenderMortalityRate == 0,
            "evaded raid inflicts zero loot, captures, or combat casualties");
        var attMemDef = attE.People.Memory.Find(defE.Id);
        Check(attMemDef == null || attMemDef.Tile != evadeDest,
            "evaded raid does NOT leak fleeing defender's new tile to attacker");

        // Part C: Broad-spectrum non-degenerate Heuristic AI gates (pacifistic, trade-partner, hunger, trade-hub focus, emergency posture).
        WorldState MakeAiScenario(out Camp ai, out Camp tgt, out SettlementContact k)
        {
            var wa = BuildWorld(true, true, players: 2, withResources: false, trade: true, physicalDemography: true);
            ai = AddNeolithicVillage(wa, 1, 5, 6, population: 100, copperWorking: true);
            tgt = AddNeolithicVillage(wa, 0, 7, 6, population: 60, copperWorking: false);
            ai.Workforce.Assign(WorkforceRoles.Retinue, 10, ai.Population);
            ai.Inventory.CopperWeapons = 12;
            ai.CivicMartialEthos = 0.45;
            ai.PlantFood = 55000;
            ai.FoodNeedsMetRatio = 1.0;
            ai.DeficitTurns = 0;
            int aiId = ai.Id;
            wa.FixedHousing.RemoveAll(f => f.CampId == aiId);
            wa.HousingIndex = null;
            ai.Inventory.LightHousingUnits = 25;
            k = Remember(wa, ai, tgt, populateIntel: false);
            k.IntelTurn = wa.Turn;
            k.SizeBand = 1; k.WealthBand = 4; k.FortificationBand = 0; k.MilitaryBand = 1; k.CopperArmingBand = 0; k.PredatorBand = 0;
            return wa;
        }

        var policy = new HeuristicTribePolicy();

        // (1) Pacifistic restraint: M < -0.25 skips aggressive raiding of peaceful neighbor.
        var wPacAi = MakeAiScenario(out var aiPac, out var tgtPac, out _);
        aiPac.CivicMartialEthos = -0.50;
        var obsPacAi = builder.Build(wPacAi, aiPac.Player);
        var decPacAi = policy.Decide(obsPacAi, aiPac.Mandate);
        Check(decPacAi.Orders.All(o => OrderRules.Validate(obsPacAi, o) == null), "all AI orders are legal");
        Check(!decPacAi.Orders.Any(o => o.Kind == OrderKind.LaunchRaid),
            "pacifistic AI (M < -0.25) refrains from aggressive raiding");

        // (2) Trade-partner restraint: skips raiding active trade partner when not an extreme predator.
        var wTrAi = MakeAiScenario(out var aiTr, out var tgtTr, out _);
        aiTr.CivicMartialEthos = 0.35;
        aiTr.PredatorReputation = 0.10;
        wTrAi.History.Add(new TurnRecord
        {
            Turn = wTrAi.Turn - 1,
            Trades = new List<TradeRecord> { new TradeRecord { Requester = aiTr.Id, Responder = tgtTr.Id, Want = TradeGood.Cloth, Give = TradeGood.HousingMaterial, WantQuantity = 10, GiveQuantity = 5, Delivered = 1 } }
        });
        var decTrAi = policy.Decide(builder.Build(wTrAi, aiTr.Player), aiTr.Mandate);
        Check(!decTrAi.Orders.Any(o => o.Kind == OrderKind.LaunchRaid && o.Target == tgtTr.Id),
            "AI respects trade-partner restraint and skips raiding active partner");

        // (3) Hunger safety: AI de-escalates MartialAusterity back to Normal when hungry.
        var wHungAi = MakeAiScenario(out var aiHung, out _, out _);
        aiHung.SecurityPosture = SecurityPosture.MartialAusterity;
        aiHung.FoodNeedsMetRatio = 0.70;
        var decHungAi = policy.Decide(builder.Build(wHungAi, aiHung.Player), aiHung.Mandate);
        Check(decHungAi.Orders.Any(o => o.Kind == OrderKind.SecurityPosture && o.Target == (int)SecurityPosture.Normal),
            "hungry AI returns SecurityPosture to Normal");

        // (4) Rich peaceful trade hub steers MartialFocus.Conciliatory.
        var wHubAi = MakeAiScenario(out var aiHub, out var tgtHub, out var kHub);
        aiHub.CivicMartialEthos = 0.35;
        aiHub.RecentRaidExposure = 0;
        kHub.PredatorBand = 0;
        kHub.MilitaryBand = 1;
        wHubAi.History.Add(new TurnRecord
        {
            Turn = wHubAi.Turn - 1,
            Trades = new List<TradeRecord>
            {
                new TradeRecord { Requester = aiHub.Id, Responder = tgtHub.Id, Want = TradeGood.Cloth, Give = TradeGood.Pots, WantQuantity = 10, GiveQuantity = 5, Delivered = 1 },
                new TradeRecord { Requester = tgtHub.Id, Responder = aiHub.Id, Want = TradeGood.HousingMaterial, Give = TradeGood.Cloth, WantQuantity = 10, GiveQuantity = 10, Delivered = 1 }
            }
        });
        var decHubAi = policy.Decide(builder.Build(wHubAi, aiHub.Player), aiHub.Mandate);
        Check(decHubAi.Orders.Any(o => o.Kind == OrderKind.MartialFocus && o.Target == (int)MartialFocus.Conciliatory),
            "peaceful trade-hub AI steers MartialFocus toward Conciliatory");

        // (5) Acute unwalled emergency escalates SecurityPosture to Alert or MartialAusterity.
        var wEmAi = MakeAiScenario(out var aiEm, out _, out var kEm);
        aiEm.RecentRaidExposure = 0.75;
        aiEm.SecurityPosture = SecurityPosture.Normal;
        kEm.PredatorBand = 3;
        kEm.MilitaryBand = 4;
        var decEmAi = policy.Decide(builder.Build(wEmAi, aiEm.Player), aiEm.Mandate);
        Check(decEmAi.Orders.Any(o => o.Kind == OrderKind.SecurityPosture
            && (o.Target == (int)SecurityPosture.Alert || o.Target == (int)SecurityPosture.MartialAusterity)),
            "acute unwalled threat causes AI to escalate SecurityPosture");
    }

    // ---- 15. SaveCodecRoundtripAndParallelDeterminism ----

    private static void SaveCodecRoundtripAndParallelDeterminism()
    {
        var baseWorld = BuildWorld(true, true, players: 4, width: 24, height: 16, withResources: true, expeditions: true, trade: true, physicalDemography: true, civic: true);
        baseWorld.Config.SmoothCalendar = new SmoothCalendarSettings { Started = true, EpochDays = baseWorld.Days };
        baseWorld.Config.TurnDays = SmoothCalendar.ExpectedDays(baseWorld);
        baseWorld.Config.FissionEnabled = true;
        baseWorld.Config.ImmigrationEnabled = true;

        var c0 = AddNeolithicVillage(baseWorld, 0, 4, 6, population: 130, copperWorking: true, husbandry: true);
        var c1 = AddNeolithicVillage(baseWorld, 1, 7, 6, population: 100, copperWorking: true, husbandry: true);
        var c2 = AddNeolithicVillage(baseWorld, 2, 11, 6, population: 95, copperWorking: false);
        var c3 = AddNeolithicVillage(baseWorld, 3, 15, 6, population: 85, copperWorking: true);

        foreach (var c in baseWorld.Camps)
        {
            foreach (int t in baseWorld.Map.Radius(c.Tile, 1))
            {
                baseWorld.Resources.Stone[t] = 350;
                baseWorld.Resources.Clay[t] = 350;
                baseWorld.Resources.Wood[t] = 900;
            }
            c.EconomicLabor = new EconomicLaborPlan { LabourPriceSet = true, LabourPrice = 0.5 };
        }
        AddCopperBody(baseWorld, c0.Tile, 1, quantity: 50000, parts: 2500);
        CopperEconomy.CommitSmelter(baseWorld, c0, 2.5, baseWorld.Days);

        // Rich Slice B authoritative state on camps, fortifications, captives, ethos, and contacts.
        c0.Workforce.Assign(WorkforceRoles.Retinue, 14, c0.Population);
        c0.Inventory.CopperWeapons = 16.5;
        c0.Inventory.CopperIngots = 20.0;
        c0.CivicMartialEthos = 0.55;
        c0.LastEnvironmentalMartialEthos = 0.48;
        c0.MartialFocus = MartialFocus.Martial;
        c0.SecurityPosture = SecurityPosture.Alert;
        c0.RecentRaidExposure = 0.40;
        c0.RecentMilitaryOutcome = 0.60;
        c0.PredatorReputation = 0.45;
        c0.Captives = 10;
        c0.CaptiveAssimilationRemainder = 0.37;
        c0.CaptiveEscapeRemainder = 0.19;
        c0.CaptiveOrigins = new List<CaptiveOrigin> { new CaptiveOrigin { OriginCamp = c1.Id, Count = 10 } };

        c1.CivicComplexity = 0.45;
        c1.PatronReputation = 0.60;
        WarfareEconomy.CommitFortification(baseWorld, c1, 20.0, 0, 24.0, true, baseWorld.Days);
        c1.UseActiveFortification = false;
        baseWorld.Herds.Add(new Herd { Id = baseWorld.NextId++, Tile = c1.Tile, DomesticCamp = c1.Id, OwnerSociety = c1.SocietyId, Species = "goat", Animals = 45, Capacity = 100 });

        c2.CivicMartialEthos = -0.45;
        c2.MartialFocus = MartialFocus.Conciliatory;
        c2.Inventory.Cloth = 350;
        c3.Inventory.HousingMaterial = 90;

        foreach (var a in baseWorld.Camps)
        {
            foreach (var b in baseWorld.Camps)
            {
                if (a == b) continue;
                var k = Remember(baseWorld, a, b, populateIntel: true);
                k.PolityId = 2;
            }
        }
        baseWorld.MaterialIndex = null;
        baseWorld.TradeCorridors = null;

        // Part A: SaveCodec roundtrip preserves exact Fingerprint and every Slice B field.
        string fp0 = SaveCodec.Fingerprint(baseWorld);
        byte[] snapshot = SaveCodec.Save(baseWorld);
        var loaded = SaveCodec.Load(snapshot);
        Check(SaveCodec.Fingerprint(loaded) == fp0, "SaveCodec roundtrip preserves exact Fingerprint with full Slice B state");
        WarfareEconomy.Validate(loaded); checks++;

        var lc0 = loaded.Camps.Single(c => c.Id == c0.Id);
        var lc1 = loaded.Camps.Single(c => c.Id == c1.Id);
        Near(lc0.Inventory.CopperWeapons, 16.5, "SaveCodec preserves CopperWeapons");
        Near(lc0.CivicMartialEthos, 0.55, "SaveCodec preserves CivicMartialEthos");
        Near(lc0.LastEnvironmentalMartialEthos, 0.48, "SaveCodec preserves LastEnvironmentalMartialEthos");
        Check(lc0.MartialFocus == MartialFocus.Martial && lc0.SecurityPosture == SecurityPosture.Alert,
            "SaveCodec preserves MartialFocus and SecurityPosture");
        Near(lc0.RecentRaidExposure, 0.40, "SaveCodec preserves RecentRaidExposure");
        Near(lc0.RecentMilitaryOutcome, 0.60, "SaveCodec preserves RecentMilitaryOutcome");
        Near(lc0.PredatorReputation, 0.45, "SaveCodec preserves PredatorReputation");
        Near(lc1.PatronReputation, 0.60, "SaveCodec preserves PatronReputation");
        Check(lc0.Captives == 10 && lc0.CaptiveOrigins != null && lc0.CaptiveOrigins.Count == 1
            && lc0.CaptiveOrigins[0].OriginCamp == c1.Id && lc0.CaptiveOrigins[0].Count == 10,
            "SaveCodec preserves Captives and CaptiveOrigins");
        Near(lc0.CaptiveAssimilationRemainder, 0.37, "SaveCodec preserves CaptiveAssimilationRemainder");
        Near(lc0.CaptiveEscapeRemainder, 0.19, "SaveCodec preserves CaptiveEscapeRemainder");
        Check(loaded.Fortifications != null && loaded.Fortifications.ContainsKey(lc1.Tile)
            && loaded.Fortifications[lc1.Tile].Tier == 2,
            "SaveCodec preserves Fortifications dictionary and tier");
        Near(loaded.Fortifications[lc1.Tile].Capital, 24.0, "SaveCodec preserves FortificationSite.Capital");
        var lk01 = lc0.People.Memory.Find(c1.Id);
        var origK01 = c0.People.Memory.Find(c1.Id);
        Check(lk01 != null && lk01.IntelTurn == origK01.IntelTurn && lk01.SizeBand == origK01.SizeBand
            && lk01.FortificationBand == origK01.FortificationBand && lk01.MilitaryBand == origK01.MilitaryBand
            && lk01.CopperArmingBand == origK01.CopperArmingBand && lk01.WealthBand == origK01.WealthBand
            && lk01.PredatorBand == origK01.PredatorBand && lk01.PatronBand == origK01.PatronBand && lk01.PolityId == 2,
            "SaveCodec preserves all dated SettlementContact intel bands and PolityId");

        // Part B: Sequential vs Desktop parallel vs reversed-partition parallel vs mid-run save/load determinism.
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
        var policy = new HeuristicTribePolicy();
        var builder = new AgentObservationBuilder();

        Dictionary<int, List<Order>> BuildOrders(WorldState w, int turn)
        {
            if (turn == 0)
            {
                return new Dictionary<int, List<Order>>
                {
                    [0] = new List<Order>
                    {
                        new Order(OrderKind.MartialFocus, c0.Id, target: (int)MartialFocus.Martial),
                        new Order(OrderKind.SecurityPosture, c0.Id, target: (int)SecurityPosture.Alert),
                        new Order(OrderKind.LaunchRaid, c0.Id, target: c1.Id)
                    },
                    [1] = new List<Order>
                    {
                        new Order(OrderKind.SecurityPosture, c1.Id, target: (int)SecurityPosture.Alert)
                    }
                };
            }
            var orders = new Dictionary<int, List<Order>>();
            var idx = new PlanningIndex(w);
            foreach (var c in w.Camps.OrderBy(x => x.Player).GroupBy(x => x.Player).Select(g => g.First()))
                orders[c.Player] = policy.Decide(builder.Build(w, c.Player, idx), c.Mandate).Orders;
            return orders;
        }

        for (int turn = 0; turn < 4; turn++)
        {
            rSeq.Resolve(wSeq, TurnPlanner.Prepare(wSeq, BuildOrders(wSeq, turn), null, seqExec));
            rDesk.Resolve(wDesk, TurnPlanner.Prepare(wDesk, BuildOrders(wDesk, turn), null, deskExec));
            rRev.Resolve(wRev, TurnPlanner.Prepare(wRev, BuildOrders(wRev, turn), null, revExec));
            rMid.Resolve(wMid, TurnPlanner.Prepare(wMid, BuildOrders(wMid, turn), null, seqExec));
            if (turn == 1)
                wMid = SaveCodec.Load(SaveCodec.Save(wMid));
        }

        Check(wSeq.History.Any(h => h.Raids != null && h.Raids.Count > 0),
            "determinism scenario exercised real raids in TurnRecord.Raids");

        string fpSeq = SaveCodec.Fingerprint(wSeq);
        Check(SaveCodec.Fingerprint(wDesk) == fpSeq,
            "PhaseExecution.Desktop matches sequential Fingerprint bit-identically with raids, captives, and fortifications");
        Check(SaveCodec.Fingerprint(wRev) == fpSeq,
            "reversed-partition parallel PhaseExecution matches sequential Fingerprint bit-identically");
        Check(SaveCodec.Fingerprint(wMid) == fpSeq,
            "mid-run SaveCodec roundtrip continuation matches continuous run bit-identically");

        string SummarizeHistory(WorldState w) => string.Join("|",
            w.History.Select(h =>
                h.Turn + ":"
                + string.Join(",", (h.Raids ?? new List<RaidReport>()).Select(r =>
                    r.Attacker + ">" + r.Defender + "/" + r.Status
                    + "/" + r.OffensivePower.ToString("R") + "/" + r.DefensivePower.ToString("R")
                    + "/" + r.ForceRatio.ToString("R") + "/" + r.BreachIntensity.ToString("R")
                    + "/" + r.AnimalsTaken + "/" + r.CaptivesTaken
                    + "/" + r.FoodLooted.ToString("R") + "/" + r.CopperWeaponsLooted.ToString("R")
                    + "/" + r.FortificationDestroyed.ToString("R")
                    + "/" + r.AttackerMortalityRate.ToString("R") + "/" + r.DefenderMortalityRate.ToString("R")))
                + ";"
                + string.Join(",", h.Production.Select(p => p.Camp + "/" + p.Good + "/" + p.Output.ToString("R")))
                + ";"
                + string.Join(",", h.Trades.Select(t => t.Requester + ">" + t.Responder + "/" + t.Want + "/" + t.Give + "/" + t.WantQuantity.ToString("R")))));

        string hSeq = SummarizeHistory(wSeq);
        Check(SummarizeHistory(wDesk) == hSeq && SummarizeHistory(wRev) == hSeq && SummarizeHistory(wMid) == hSeq,
            "TurnRecord.Raids, Production, and Trades match bit-identically across sequential, Desktop parallel, reversed parallel, and mid-run save/load");
    }
}
