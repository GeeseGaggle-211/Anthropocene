using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Anthropocene.Simulation;

// Deterministic verification suite (#87, --chalcolithic-c-only) for Chalcolithic Slice C
// (Docs/ChalcolithicSliceCContract.md §10.1): legacy & Slice A/B bit-exactness, config validation
// & legacy save defaults, corridor distance-parity staple vs wealth legality, same-turn coercive
// handshake (Submit + meal sanctity, Resist + BackedRaid, Exit + blocked-exit distress fission),
// strict multi-resource conservation, Confederacy deterrence/trade/crisis aid, Confederacy
// dissolution vs corporate endurance vs Delian-League hegemonic drift, Patron-Client obligations &
// failure defection, Vassal distance-parity loyalty decay & SmoothCalendar dt-invariance, single-tier
// vertical hierarchy & overlord collapse, unified Player 0/AI/RL agency & fog safety, broad-spectrum
// 5-archetype AI coexistence, SaveCodec roundtrip + parallel/PlanningDraft determinism, and 3,000-camp
// linear scale stress test.
internal static class ChalcolithicSliceCChecks
{
    private static int checks;

    private static void Check(bool ok, string why)
    {
        checks++;
        if (!ok) throw new Exception("ChalcolithicSliceC: " + why);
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
        throw new Exception("ChalcolithicSliceC: expected " + typeof(TException).Name + " — " + why);
    }

    public static int Run()
    {
        checks = 0;
        LegacyAndSliceABBitExactness();
        ConfigValidationAndLegacySaveDefaults();
        DistanceParityStapleVsWealthLegality();
        CoerciveHandshakeSubmitAndMealProtection();
        CoerciveHandshakeResistAndBackedRaid();
        CoerciveHandshakeExitAndBlockedExitFission();
        StrictMultiResourceConservation();
        ConfederacyDeterrenceTradeAndCrisisAid();
        ConfederacyDissolutionVsEnduranceVsDelianDrift();
        PatronClientObligationsAndFailureDefection();
        VassalDistanceParityAndSmoothCalendarDtInvariance();
        SingleTierHierarchyAndOverlordCollapse();
        UnifiedPlayerZeroAiRlAgencyAndFogSafety();
        BroadSpectrumAiCoexistence();
        SaveCodecRoundtripAndParallelDeterminism();
        LogarithmicSizeAndMilitaryBands();
        HinterlandSightingAndPartnerContactRelay();
        ConfederacyMergingAndSpanCaps();
        PatronageLeaguePeeling();
        ScaleStressTest3000Camps();
        Console.WriteLine("PASS: " + checks + " Chalcolithic Slice C assertions");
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
        bool polities,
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
            ? new ChalcolithicSettings { Enabled = true, WarfareEnabled = warfare, PolitiesEnabled = polities }
            : null;

        var w = new WorldState
        {
            Seed = 523,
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
        bool sailing = false,
        bool bindNow = true)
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
        if (bindNow)
        {
            Ownership.Bind(w);
            InitVillageSociety(w, camp, copperWorking, kilnFiring, husbandry, construction, sailing);
        }
        return camp;
    }

    private static void InitVillageSociety(
        WorldState w,
        Camp camp,
        bool copperWorking,
        bool kilnFiring,
        bool husbandry,
        bool construction,
        bool sailing)
    {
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
        NeolithicProduction.AddFixedHousing(w, camp, Math.Max(1.0, camp.Population / Math.Max(1.0, w.Config.Neolithic.HousingPeoplePerUnit)), w.Days);
        ContactKnowledge.MemoryOf(w, camp.People);
    }

    private static void AddCopperBody(WorldState w, int tile, long bodyId, double quantity = 50000, ushort parts = 2500)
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

    private static void AddRiverChain(WorldState w, int startX, int y, int steps, int vertexBase = 100)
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

    private static SettlementContact Remember(WorldState w, Camp observer, Camp other, bool populateIntel = false)
    {
        var mem = ContactKnowledge.MemoryOf(w, observer.People);
        mem.Upsert(other.Id, other.Player, other.Tile, w.Turn, ContactSource.Sighting);
        var contact = mem.Find(other.Id);
        if (populateIntel && WarfareEconomy.Enabled(w))
        {
            WarfareEconomy.PopulateIntel(w, contact, other, w.Turn);
            if (PolityEconomy.Enabled(w))
            {
                contact.PolityId = PolityEconomy.PolityTagOf(w, other.Id);
                int ov = PolityEconomy.OverlordOf(w, other.Id);
                contact.ObservedOverlordCamp = ov > 0 ? ov : 0;
                var league = PolityEconomy.ConfederacyOf(w, other.Id);
                contact.ObservedConfederacySizeBand = league != null
                    ? PolityEconomy.ComputeConfederacySizeBand(league.Members.Count) : 0;
            }
        }
        return contact;
    }

    private static void AddBilateralTradeMemory(Camp a, Camp b, double annualVolume)
    {
        a.CivicSocialMemory ??= new CivicSocialMemory();
        a.CivicSocialMemory.Partners.RemoveAll(p => p.Camp == b.Id);
        a.CivicSocialMemory.Partners.Add(new CivicTradePartner { Camp = b.Id, AnnualVolume = annualVolume });
        b.CivicSocialMemory ??= new CivicSocialMemory();
        b.CivicSocialMemory.Partners.RemoveAll(p => p.Camp == a.Id);
        b.CivicSocialMemory.Partners.Add(new CivicTradePartner { Camp = a.Id, AnnualVolume = annualVolume });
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

    private static double TotalWorldFood(WorldState w)
        => w.Camps.Sum(c => c.Food) + w.Hunters.Sum(h => h.CarriedFood);

    private static int TotalLinkedPopulation(WorldState w)
        => w.Camps.Sum(c => w.LinkedPopulation(c));

    private static int DemandCode(TributeForm form, int tier) => (int)form * 3 + tier;

    private static bool IsDiplomaticOrderKind(OrderKind k)
        => k == OrderKind.ProposeConfederacy
           || k == OrderKind.ProposePatronage
           || k == OrderKind.DemandTribute
           || k == OrderKind.RenegotiateOrSecede;

    // ---- 1. LegacyAndSliceABBitExactness ----

    private static void LegacyAndSliceABBitExactness()
    {
        Check(AgentObservation.SchemaVersion == 32, "AgentObservation.SchemaVersion remains 32");

        // Gate combinations: PolitiesEnabled requires Enabled && WarfareEnabled && PolitiesEnabled.
        Check(!PolityEconomy.Enabled((SimulationConfig)null), "null config disables polities");
        Check(!PolityEconomy.Enabled(new SimulationConfig { Chalcolithic = null }), "Chalcolithic==null disables polities");
        Check(!PolityEconomy.Enabled(new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = false, WarfareEnabled = true, PolitiesEnabled = true } }),
            "Enabled=false disables polities even when WarfareEnabled and PolitiesEnabled are true");
        Check(!PolityEconomy.Enabled(new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = false, PolitiesEnabled = true } }),
            "Slice A only (WarfareEnabled=false) disables polities");
        Check(!PolityEconomy.Enabled(new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = false } }),
            "Slice B only (PolitiesEnabled=false) disables polities");
        Check(PolityEconomy.Enabled(new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = true } }),
            "Enabled && WarfareEnabled && PolitiesEnabled enables polities");

        WorldState MakeFixture(ChalcolithicSettings ch)
        {
            var w = BuildWorld(false, false, false, players: 2, withResources: true, expeditions: true, trade: true, physicalDemography: true, civic: true);
            w.Config.Chalcolithic = ch;
            var a = AddNeolithicVillage(w, 0, 5, 6, population: 90, copperWorking: true, kilnFiring: true);
            var b = AddNeolithicVillage(w, 1, 7, 6, population: 80, copperWorking: true, kilnFiring: true);
            a.Inventory.Cloth = 260;
            a.Inventory.HousingMaterial = 40;
            b.Inventory.Cloth = 35;
            b.Inventory.HousingMaterial = 95;
            foreach (int t in w.Map.Radius(a.Tile, 1)) { w.Resources.Stone[t] = 300; w.Resources.Clay[t] = 300; w.Resources.Wood[t] = 600; }
            foreach (int t in w.Map.Radius(b.Tile, 1)) { w.Resources.Stone[t] = 300; w.Resources.Clay[t] = 300; w.Resources.Wood[t] = 600; }
            AddCopperBody(w, a.Tile, 1);
            Remember(w, a, b, populateIntel: ch != null && ch.Enabled && ch.WarfareEnabled);
            Remember(w, b, a, populateIntel: ch != null && ch.Enabled && ch.WarfareEnabled);
            return w;
        }

        var wNull = MakeFixture(null);
        var wOff = MakeFixture(new ChalcolithicSettings { Enabled = false, WarfareEnabled = true, PolitiesEnabled = true });
        var wSliceA = MakeFixture(new ChalcolithicSettings { Enabled = true, WarfareEnabled = false, PolitiesEnabled = true });
        var wSliceB1 = MakeFixture(new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = false });
        var wSliceB2 = MakeFixture(new ChalcolithicSettings { Enabled = true, WarfareEnabled = true });
        var wSliceC = MakeFixture(new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = true });

        var builder = new AgentObservationBuilder();

        // Check BuildForValidation.KnownSettlements.Count == 0 across ALL modes (including PolitiesEnabled = true!).
        foreach (var w in new[] { wNull, wSliceA, wSliceB1, wSliceC })
        {
            var obsVal = builder.BuildForValidation(w, 0, new PlanningIndex(w));
            Check(obsVal.KnownSettlements.Count == 0,
                "BuildForValidation.KnownSettlements stays strictly empty (PolitiesEnabled=" + PolityEconomy.Enabled(w) + ")");
        }

        // Disabled modes reject every Slice C order and emit zero Slice C actions.
        foreach (var w in new[] { wNull, wSliceA, wSliceB1 })
        {
            var idx = new PlanningIndex(w);
            var obsFull = builder.Build(w, 0, idx);
            var obsVal = builder.BuildForValidation(w, 0, idx);
            int c0Id = w.Camps[0].Id;
            int c1Id = w.Camps[1].Id;
            Check(!obsFull.PolitiesEnabled && !obsVal.PolitiesEnabled, "PolitiesEnabled is false in observation when disabled");
            Check((obsFull.Settlements[0].PolityConfederacyTargets ?? Array.Empty<int>()).Length == 0
                && (obsFull.Settlements[0].PolityPatronageTargets ?? Array.Empty<int>()).Length == 0
                && (obsFull.Settlements[0].PolityTributeTargets ?? Array.Empty<PolityTributeTarget>()).Length == 0,
                "pre-validated polity target arrays are empty when polities disabled");

            var sliceCOrders = new[]
            {
                new Order(OrderKind.TributePosture, c0Id, target: (int)TributeResponsePosture.Resist),
                new Order(OrderKind.ProposeConfederacy, c0Id, target: c1Id, population: 1),
                new Order(OrderKind.ProposePatronage, c0Id, target: c1Id, population: 0),
                new Order(OrderKind.DemandTribute, c0Id, target: c1Id, population: DemandCode(TributeForm.StapleFood, 0)),
                new Order(OrderKind.RenegotiateOrSecede, c0Id, target: c1Id, population: 0)
            };
            for (int i = 0; i < sliceCOrders.Length; i++)
            {
                Check(OrderRules.Validate(obsFull, sliceCOrders[i]) != null,
                    "OrderRules.Validate(full) rejects " + sliceCOrders[i].Kind + " when polities disabled");
                Check(OrderRules.Validate(obsVal, sliceCOrders[i]) != null,
                    "OrderRules.Validate(val) rejects " + sliceCOrders[i].Kind + " when polities disabled");
            }
            var mask = LegalActions.Build(obsFull).Single(m => m.Entity == c0Id);
            Check(!mask.Actions.Any(a => a.Kind == OrderKind.TributePosture || IsDiplomaticOrderKind(a.Kind)),
                "LegalActions emits zero Slice C actions when polities disabled");
        }

        // Observation JSON bit-exactness for legacy null vs Enabled=false and Slice B default vs PolitiesEnabled=false.
        string jsonNull = ObservationContract.Serialize(builder.Build(wNull, 0), wNull.Camps[0].Mandate);
        string jsonOff = ObservationContract.Serialize(builder.Build(wOff, 0), wOff.Camps[0].Mandate);
        Check(jsonNull == jsonOff, "null Chalcolithic and Enabled=false+PolitiesEnabled=true serialize bit-identical observations");

        string jsonB1 = ObservationContract.Serialize(builder.Build(wSliceB1, 0), wSliceB1.Camps[0].Mandate);
        string jsonB2 = ObservationContract.Serialize(builder.Build(wSliceB2, 0), wSliceB2.Camps[0].Mandate);
        Check(jsonB1 == jsonB2, "Slice B default and explicit PolitiesEnabled=false serialize bit-identical observations");

        // Multi-turn resolution bit-exactness and null WorldState.Polities.
        var resolver = new TurnResolver(new PhaseExecution(1));
        for (int turn = 0; turn < 2; turn++)
        {
            var rNull = resolver.Resolve(wNull, new Dictionary<int, List<Order>>());
            var rOff = resolver.Resolve(wOff, new Dictionary<int, List<Order>>());
            var rA = resolver.Resolve(wSliceA, new Dictionary<int, List<Order>>());
            var rB1 = resolver.Resolve(wSliceB1, new Dictionary<int, List<Order>>());
            var rB2 = resolver.Resolve(wSliceB2, new Dictionary<int, List<Order>>());
            Check(rNull.PolityReports == null && rOff.PolityReports == null && rA.PolityReports == null
                && rB1.PolityReports == null && rB2.PolityReports == null,
                "disabled polities produce null TurnRecord.PolityReports");
        }

        Check(wNull.Polities == null && wOff.Polities == null && wSliceA.Polities == null
            && wSliceB1.Polities == null && wSliceB2.Polities == null,
            "WorldState.Polities remains strictly null whenever PolitiesEnabled is false");

        wOff.Config.Chalcolithic = null;
        Check(SaveCodec.Fingerprint(wNull) == SaveCodec.Fingerprint(wOff),
            "Enabled=false+PolitiesEnabled=true matches Chalcolithic==null Fingerprint bit-identically");
        Check(SaveCodec.Fingerprint(wSliceB1) == SaveCodec.Fingerprint(wSliceB2),
            "Slice B worlds match Fingerprint bit-identically with PolitiesEnabled=false");
        Check(wSliceB1.Camps.All(c => c.TributePosture == TributeResponsePosture.Auto
            && !c.RequireMutualPolityConsent && c.PolityObligation == null
            && c.TributeExports == null && c.CorveeBuilderYears == 0),
            "Slice B camps retain clean untouched polity fields");
    }

    // ---- 2. ConfigValidationAndLegacySaveDefaults ----

    private static void ConfigValidationAndLegacySaveDefaults()
    {
        string chalcoPath = FindResourceFile("ChalcolithicOpeningConfig.json");
        string openingPath = FindResourceFile("OpeningConfig.json");
        string chalcoText = File.ReadAllText(chalcoPath);
        string openingText = File.ReadAllText(openingPath);

        Check(Regex.IsMatch(chalcoText, "\"Chalcolithic\"\\s*:\\s*\\{"),
            "ChalcolithicOpeningConfig.json contains Chalcolithic block");
        Check(!Regex.IsMatch(openingText, "\"Chalcolithic\"\\s*:\\s*\\{"),
            "OpeningConfig.json omits Chalcolithic block");

        var jsonOptions = new JsonSerializerOptions { IncludeFields = true };
        var cfg = JsonSerializer.Deserialize<SimulationConfig>(chalcoText, jsonOptions);
        Check(cfg != null, "ChalcolithicOpeningConfig.json deserializes cleanly");
        cfg.Validate(); checks++;

        Check(cfg.Chalcolithic != null && cfg.Chalcolithic.Enabled && cfg.Chalcolithic.WarfareEnabled
            && cfg.Chalcolithic.PolitiesEnabled && PolityEconomy.Enabled(cfg),
            "ChalcolithicOpeningConfig.json enables Chalcolithic Slice C polities");
        var ch = cfg.Chalcolithic;
        Check(ch.MaxConfederacyMembers == 12 && ch.MaxTributariesPerOverlord == 12 && ch.MaxIncomingPolityOffers == 4,
            "profile polity graph caps match contract §2.2");
        Check(ch.ConfederacyBaseRange == 9 && ch.ConfederacyMaxSpan == 22
            && ch.StapleTributeOverlandRange == 3 && ch.StapleTributeRiverBonus == 5 && ch.StapleTributeSailingBonus == 6
            && ch.CorveeOverlandRange == 2 && ch.CorveeRiverBonus == 3 && ch.WealthTributeOverlandRange == 11,
            "profile polity corridor ranges match contract §2.2");
        Near(ch.TributeTierModest, 0.08, "profile TributeTierModest");
        Near(ch.TributeTierStandard, 0.15, "profile TributeTierStandard");
        Near(ch.TributeTierHeavy, 0.24, "profile TributeTierHeavy");
        Near(ch.MaxCorveeWorkforceShare, 0.15, "profile MaxCorveeWorkforceShare");
        Near(ch.CorveeDistanceEfficiencyLoss, 0.12, "profile CorveeDistanceEfficiencyLoss");
        Near(ch.MaxCaptiveTributeResidentShare, 0.05, "profile MaxCaptiveTributeResidentShare");
        Near(ch.MinCoercionProjectionPower, 4.0, "profile MinCoercionProjectionPower");
        Near(ch.VassalSubjugationBreachThreshold, 0.55, "profile VassalSubjugationBreachThreshold");
        Near(ch.TributeTruceYears, 20.0, "profile TributeTruceYears");
        Near(ch.ConfederacyReinforcementShare, 0.45, "profile ConfederacyReinforcementShare");
        Near(ch.ConfederacyDissolutionThreshold, 0.22, "profile ConfederacyDissolutionThreshold");
        Near(ch.HegemonicPowerShareThreshold, 0.55, "profile HegemonicPowerShareThreshold");
        Near(ch.HegemonicDominanceRatio, 2.0, "profile HegemonicDominanceRatio");
        Near(ch.HegemonicDriftRatePerYear, 0.045, "profile HegemonicDriftRatePerYear");
        Near(ch.PatronDefenseShare, 0.65, "profile PatronDefenseShare");
        Near(ch.PatronFailureCredibilityShock, 0.35, "profile PatronFailureCredibilityShock");
        Near(ch.PatronFailureLoyaltyShock, 0.30, "profile PatronFailureLoyaltyShock");
        Near(ch.VassalLoyaltyRelaxRate, 0.045, "profile VassalLoyaltyRelaxRate");
        Near(ch.VassalDubiousThreshold, 0.50, "profile VassalDubiousThreshold");
        Near(ch.VassalRebellionThreshold, 0.25, "profile VassalRebellionThreshold");

        Check(!new ChalcolithicSettings().PolitiesEnabled, "default ChalcolithicSettings.PolitiesEnabled is false");

        // Invalid Slice C bounds throw ArgumentException when PolitiesEnabled == true.
        Action<ChalcolithicSettings>[] invalidMutations =
        {
            s => s.MaxConfederacyMembers = 1,
            s => s.MaxConfederacyMembers = 17,
            s => s.MaxTributariesPerOverlord = 0,
            s => s.MaxTributariesPerOverlord = 33,
            s => s.MaxIncomingPolityOffers = 0,
            s => s.MaxIncomingPolityOffers = 13,
            s => s.ConfederacyBaseRange = 1,
            s => s.ConfederacyMaxSpan = 5, // < ConfederacyBaseRange
            s => s.StapleTributeOverlandRange = 0,
            s => s.StapleTributeRiverBonus = -1,
            s => s.StapleTributeSailingBonus = 17,
            s => s.CorveeOverlandRange = 9,
            s => s.CorveeRiverBonus = 11,
            s => s.WealthTributeOverlandRange = 2, // < StapleTributeOverlandRange
            s => s.TributeTierModest = 0,
            s => s.TributeTierModest = 0.26,
            s => s.TributeTierStandard = 0.08, // <= Modest
            s => s.TributeTierHeavy = 0.15, // <= Standard
            s => s.TributeTierHeavy = 0.46,
            s => s.MaxCorveeWorkforceShare = 0,
            s => s.CorveeDistanceEfficiencyLoss = 0.45,
            s => s.MaxCaptiveTributeResidentShare = 0.20,
            s => s.MinCoercionProjectionPower = 0,
            s => s.VassalSubjugationBreachThreshold = 0.20,
            s => s.TributeTruceYears = double.NaN,
            s => s.ConfederacyReinforcementShare = 1.1,
            s => s.ConfederacyMaxDefenseMultiplier = 0.9,
            s => s.ConfederacyTradeMarginReduction = 0.85,
            s => s.ConfederacyTradeRangeBonus = 9,
            s => s.ConfederacyCrisisAidMaxShare = 0.35,
            s => s.ConfederacyThreatDecayRate = 0,
            s => s.ConfederacyCohesionRelaxRate = -0.01,
            s => s.ConfederacyDissolutionThreshold = 0.55,
            s => s.HegemonicPowerShareThreshold = 0.35,
            s => s.HegemonicDominanceRatio = 1.20,
            s => s.HegemonicDriftRatePerYear = 0.30,
            s => s.PatronDefenseShare = -0.1,
            s => s.PatronTradeMarginReduction = 0.85,
            s => s.PatronTradeRangeBonus = -1,
            s => s.PatronFamineReliefMaxShare = 0.35,
            s => s.PatronGiftIngotsPerYear = 2.5,
            s => s.PatronFailureCredibilityShock = 1.1,
            s => s.PatronFailureLoyaltyShock = -0.1,
            s => s.VassalLoyaltyRelaxRate = double.PositiveInfinity,
            s => s.VassalOverlordDefeatShock = 1.2,
            s => s.VassalDubiousThreshold = 0.25,
            s => s.VassalRebellionThreshold = 0.50, // >= Dubious
            s => s.PolityProposalCooldownTurns = 11
        };
        for (int i = 0; i < invalidMutations.Length; i++)
        {
            var badCfg = new SimulationConfig
            {
                Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = true }
            };
            invalidMutations[i](badCfg.Chalcolithic);
            ExpectThrows<ArgumentException>(() => badCfg.Validate(), "invalid polity lever case " + i + " rejected");
        }

        // Invalid polity parameters do NOT throw when PolitiesEnabled == false (legacy Slice A/B config compatibility).
        var sliceBCfg = new SimulationConfig
        {
            Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = false, MaxConfederacyMembers = 0, TributeTierModest = 0 }
        };
        sliceBCfg.Validate(); checks++;

        // Simulated Slice-B save: strip every Slice C XML element from serialized ChalcolithicSettings.
        string[] sliceCFields =
        {
            "PolitiesEnabled", "MaxConfederacyMembers", "MaxTributariesPerOverlord", "MaxIncomingPolityOffers",
            "ConfederacyBaseRange", "ConfederacyMaxSpan", "StapleTributeOverlandRange", "StapleTributeRiverBonus",
            "StapleTributeSailingBonus", "CorveeOverlandRange", "CorveeRiverBonus", "WealthTributeOverlandRange",
            "TributeTierModest", "TributeTierStandard", "TributeTierHeavy", "MaxCorveeWorkforceShare",
            "CorveeDistanceEfficiencyLoss", "MaxCaptiveTributeResidentShare", "MinCoercionProjectionPower",
            "VassalSubjugationBreachThreshold", "TributeTruceYears", "ConfederacyReinforcementShare",
            "ConfederacyMaxDefenseMultiplier", "ConfederacyTradeMarginReduction", "ConfederacyTradeRangeBonus",
            "ConfederacyCrisisAidMaxShare", "ConfederacyThreatDecayRate", "ConfederacyCohesionRelaxRate",
            "ConfederacyDissolutionThreshold", "HegemonicPowerShareThreshold", "HegemonicDominanceRatio",
            "HegemonicDriftRatePerYear", "PatronDefenseShare", "PatronTradeMarginReduction", "PatronTradeRangeBonus",
            "PatronFamineReliefMaxShare", "PatronGiftIngotsPerYear", "PatronFailureCredibilityShock",
            "PatronFailureLoyaltyShock", "VassalLoyaltyRelaxRate", "VassalOverlordDefeatShock",
            "VassalDubiousThreshold", "VassalRebellionThreshold", "PolityProposalCooldownTurns"
        };
        foreach (string fname in sliceCFields)
        {
            var fi = typeof(ChalcolithicSettings).GetField(fname, BindingFlags.Public | BindingFlags.Instance);
            Check(fi != null && Attribute.IsDefined(fi, typeof(OptionalFieldAttribute)),
                "ChalcolithicSettings." + fname + " carries [OptionalField]");
        }

        var serializer = new DataContractSerializer(typeof(SimulationConfig));
        string xml;
        using (var ms = new MemoryStream())
        {
            serializer.WriteObject(ms, new SimulationConfig
            {
                Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = true }
            });
            xml = Encoding.UTF8.GetString(ms.ToArray());
        }
        string sliceBXml = xml;
        for (int i = 0; i < sliceCFields.Length; i++)
            sliceBXml = Regex.Replace(sliceBXml, "<" + sliceCFields[i] + ">.*?</" + sliceCFields[i] + ">", "", RegexOptions.Singleline);
        Check(!sliceBXml.Contains("<PolitiesEnabled>") && !sliceBXml.Contains("<StapleTributeOverlandRange>"),
            "simulated Slice-B save XML omits all Slice C elements");

        using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(sliceBXml)))
        {
            var loaded = (SimulationConfig)serializer.ReadObject(ms);
            Check(loaded.Chalcolithic != null && loaded.Chalcolithic.Enabled
                && loaded.Chalcolithic.WarfareEnabled && !loaded.Chalcolithic.PolitiesEnabled,
                "Slice-B save deserializes with PolitiesEnabled=false");
            loaded.Validate(); checks++;
            Check(loaded.Chalcolithic.MaxConfederacyMembers == 12
                && loaded.Chalcolithic.StapleTributeOverlandRange == 3
                && loaded.Chalcolithic.WealthTributeOverlandRange == 11,
                "OnDeserializing restores Slice C integer range defaults");
            Near(loaded.Chalcolithic.TributeTierStandard, 0.15, "OnDeserializing restores TributeTierStandard");
            Near(loaded.Chalcolithic.VassalLoyaltyRelaxRate, 0.045, "OnDeserializing restores VassalLoyaltyRelaxRate");
            Near(loaded.Chalcolithic.PatronFailureCredibilityShock, 0.35, "OnDeserializing restores PatronFailureCredibilityShock");
            loaded.Chalcolithic.PolitiesEnabled = true;
            loaded.Validate(); checks++;
        }

        // Legacy Camp NegotiateTributeCap == 0 migrates to 0.15 on SaveCodec.Load.
        var wLegacy = BuildWorld(true, true, false, players: 1, withResources: false);
        var cLegacy = AddNeolithicVillage(wLegacy, 0, 5, 6, population: 60);
        cLegacy.NegotiateTributeCap = 0;
        var wMigrated = SaveCodec.Load(SaveCodec.Save(wLegacy));
        Near(wMigrated.Camps[0].NegotiateTributeCap, 0.15, "SaveCodec migrates absent/zero NegotiateTributeCap to 0.15");
    }

    // ---- 3. DistanceParityStapleVsWealthLegality ----

    private static void DistanceParityStapleVsWealthLegality()
    {
        bool HasForm(int mask, TributeForm f) => (mask & (1 << (int)f)) != 0;

        // Part A: Pure overland distances (d = 2, 3, 4, 11, 12) on wide map (width=36 avoids wrap shortcuts).
        var wLand = BuildWorld(true, true, true, players: 6, width: 36, height: 16, withResources: false);
        var att = AddNeolithicVillage(wLand, 0, 4, 8, population: 130, copperWorking: true);
        att.Workforce.Assign(WorkforceRoles.Retinue, 12, att.Population);
        att.Inventory.CopperWeapons = 14;
        var b2 = AddNeolithicVillage(wLand, 1, 6, 8, population: 60);  // d = 2
        var b3 = AddNeolithicVillage(wLand, 2, 7, 8, population: 60);  // d = 3
        var b4 = AddNeolithicVillage(wLand, 3, 8, 8, population: 60);  // d = 4
        var b11 = AddNeolithicVillage(wLand, 4, 15, 8, population: 60); // d = 11
        var b12 = AddNeolithicVillage(wLand, 5, 16, 8, population: 60); // d = 12

        Check(wLand.Map.Distance(att.Tile, b2.Tile) == 2
            && wLand.Map.Distance(att.Tile, b3.Tile) == 3
            && wLand.Map.Distance(att.Tile, b4.Tile) == 4
            && wLand.Map.Distance(att.Tile, b11.Tile) == 11
            && wLand.Map.Distance(att.Tile, b12.Tile) == 12, "overland test distances exact");

        foreach (var tgt in new[] { b2, b3, b4, b11, b12 }) Remember(wLand, att, tgt, populateIntel: true);

        int m2 = PolityEconomy.AllowedTributeFormMask(wLand, att, b2);
        int m3 = PolityEconomy.AllowedTributeFormMask(wLand, att, b3);
        int m4 = PolityEconomy.AllowedTributeFormMask(wLand, att, b4);
        int m11 = PolityEconomy.AllowedTributeFormMask(wLand, att, b11);
        int m12 = PolityEconomy.AllowedTributeFormMask(wLand, att, b12);

        Check(HasForm(m2, TributeForm.CorveeLabor) && HasForm(m2, TributeForm.StapleFood)
            && HasForm(m2, TributeForm.PortableWealth) && HasForm(m2, TributeForm.Livestock) && HasForm(m2, TributeForm.Captives),
            "overland d=2 allows all 5 tribute forms");
        Check(!HasForm(m3, TributeForm.CorveeLabor) && HasForm(m3, TributeForm.StapleFood)
            && HasForm(m3, TributeForm.PortableWealth) && HasForm(m3, TributeForm.Livestock) && HasForm(m3, TributeForm.Captives),
            "overland d=3 allows StapleFood and Wealth/Livestock/Captives, rejects CorveeLabor (>2)");
        Check(!HasForm(m4, TributeForm.CorveeLabor) && !HasForm(m4, TributeForm.StapleFood)
            && HasForm(m4, TributeForm.PortableWealth) && HasForm(m4, TributeForm.Livestock) && HasForm(m4, TributeForm.Captives),
            "overland d=4 rejects StapleFood (>3) while allowing PortableWealth/Livestock/Captives");
        Check(!HasForm(m11, TributeForm.StapleFood) && !HasForm(m11, TributeForm.CorveeLabor)
            && HasForm(m11, TributeForm.PortableWealth) && HasForm(m11, TributeForm.Livestock) && HasForm(m11, TributeForm.Captives),
            "overland d=11 allows PortableWealth/Livestock/Captives up to WealthTributeOverlandRange=11");
        Check(m12 == 0, "overland d=12 rejects all tribute forms");

        // Verify OrderRules.Validate enforces the exact same corridor mask on both Build and BuildForValidation.
        var builder = new AgentObservationBuilder();
        var landIdx = new PlanningIndex(wLand);
        var obsLandFull = builder.Build(wLand, 0, landIdx);
        var obsLandVal = builder.BuildForValidation(wLand, 0, landIdx);
        foreach (var obs in new[] { obsLandFull, obsLandVal })
        {
            Check(OrderRules.Validate(obs, new Order(OrderKind.DemandTribute, att.Id, b3.Id, -1, DemandCode(TributeForm.StapleFood, 0))) == null,
                "OrderRules accepts overland StapleFood at d=3");
            Check(OrderRules.Validate(obs, new Order(OrderKind.DemandTribute, att.Id, b4.Id, -1, DemandCode(TributeForm.StapleFood, 0))) != null,
                "OrderRules rejects overland StapleFood at d=4");
            Check(OrderRules.Validate(obs, new Order(OrderKind.DemandTribute, att.Id, b2.Id, -1, DemandCode(TributeForm.CorveeLabor, 0))) == null,
                "OrderRules accepts overland CorveeLabor at d=2");
            Check(OrderRules.Validate(obs, new Order(OrderKind.DemandTribute, att.Id, b3.Id, -1, DemandCode(TributeForm.CorveeLabor, 0))) != null,
                "OrderRules rejects overland CorveeLabor at d=3");
            Check(OrderRules.Validate(obs, new Order(OrderKind.DemandTribute, att.Id, b11.Id, -1, DemandCode(TributeForm.PortableWealth, 0))) == null,
                "OrderRules accepts overland PortableWealth at d=11");
            Check(OrderRules.Validate(obs, new Order(OrderKind.DemandTribute, att.Id, b12.Id, -1, DemandCode(TributeForm.PortableWealth, 0))) != null,
                "OrderRules rejects overland PortableWealth at d=12");
        }

        // Part B: Shared river basin (Corvee <= 5, StapleFood <= 8, Wealth/Livestock/Captives <= 17).
        var wRiv = BuildWorld(true, true, true, players: 7, width: 48, height: 16, withResources: false);
        var rAtt = AddNeolithicVillage(wRiv, 0, 4, 8, population: 130, copperWorking: true);
        var r5 = AddNeolithicVillage(wRiv, 1, 9, 8, population: 60);  // d = 5
        var r6 = AddNeolithicVillage(wRiv, 2, 10, 8, population: 60); // d = 6
        var r8 = AddNeolithicVillage(wRiv, 3, 12, 8, population: 60); // d = 8
        var r9 = AddNeolithicVillage(wRiv, 4, 13, 8, population: 60); // d = 9
        var r17 = AddNeolithicVillage(wRiv, 5, 21, 8, population: 60); // d = 17
        var r18 = AddNeolithicVillage(wRiv, 6, 22, 8, population: 60); // d = 18
        AddRiverChain(wRiv, 4, 8, 18);

        int rm5 = PolityEconomy.AllowedTributeFormMask(wRiv, rAtt, r5);
        int rm6 = PolityEconomy.AllowedTributeFormMask(wRiv, rAtt, r6);
        int rm8 = PolityEconomy.AllowedTributeFormMask(wRiv, rAtt, r8);
        int rm9 = PolityEconomy.AllowedTributeFormMask(wRiv, rAtt, r9);
        int rm17 = PolityEconomy.AllowedTributeFormMask(wRiv, rAtt, r17);
        int rm18 = PolityEconomy.AllowedTributeFormMask(wRiv, rAtt, r18);

        Check(HasForm(rm5, TributeForm.CorveeLabor) && HasForm(rm5, TributeForm.StapleFood),
            "river corridor allows CorveeLabor at d=5 (2+3) and StapleFood");
        Check(!HasForm(rm6, TributeForm.CorveeLabor) && HasForm(rm6, TributeForm.StapleFood),
            "river corridor caps CorveeLabor at 5 while allowing StapleFood at d=6");
        Check(HasForm(rm8, TributeForm.StapleFood) && HasForm(rm8, TributeForm.PortableWealth),
            "river corridor allows StapleFood at d=8 (3+5)");
        Check(!HasForm(rm9, TributeForm.StapleFood) && HasForm(rm9, TributeForm.PortableWealth)
            && HasForm(rm9, TributeForm.Livestock) && HasForm(rm9, TributeForm.Captives),
            "river corridor rejects StapleFood at d=9 while allowing PortableWealth/Livestock/Captives");
        Check(!HasForm(rm17, TributeForm.StapleFood) && HasForm(rm17, TributeForm.PortableWealth)
            && HasForm(rm17, TributeForm.Livestock) && HasForm(rm17, TributeForm.Captives),
            "river corridor allows PortableWealth/Livestock/Captives at d=17 (11+6)");
        Check(rm18 == 0, "river corridor rejects all forms at d=18");

        // Part C: Sailing sea corridor (StapleFood <= 9, Wealth/Livestock/Captives <= 19; ocean blocks non-Sailing!).
        var wSea = BuildWorld(true, true, true, players: 6, width: 48, height: 16, withResources: false);
        wSea.Config.NeolithicFishingEnabled = true;
        wSea.Config.NeolithicSailingEnabled = true;
        // Row y=7 is a continuous coastal Shallows sea channel; columns x=5..6 and wrap edges x=0,47 are water so overland walk is blocked.
        for (int x = 1; x <= 46; x++)
        {
            var st = wSea.Tiles[wSea.Map.At(x, 7)];
            st.Environment = EnvironmentKind.Shallows;
            st.Terrain = Terrain.Shallows;
            st.WaterBody = WaterKind.Saltwater;
            st.Freshwater = 0;
            st.FreshwaterSource = FreshwaterSource.None;
        }
        for (int y = 0; y < wSea.Config.Height; y++)
        {
            foreach (int x in new[] { 0, 5, 6, 47 })
            {
                var st = wSea.Tiles[wSea.Map.At(x, y)];
                st.Environment = (x == 0 || x == 47) ? EnvironmentKind.Ocean : EnvironmentKind.Shallows;
                st.Terrain = (x == 0 || x == 47) ? Terrain.Ocean : Terrain.Shallows;
                st.WaterBody = WaterKind.Saltwater;
                st.Freshwater = 0;
                st.FreshwaterSource = FreshwaterSource.None;
            }
        }
        wSea.TradeCorridors = null;

        var sAttNoSail = AddNeolithicVillage(wSea, 0, 4, 8, population: 130, sailing: false);
        var sAtt = AddNeolithicVillage(wSea, 1, 3, 8, population: 130, sailing: true);
        var s9 = AddNeolithicVillage(wSea, 2, 12, 8, population: 60, sailing: false);  // d = 9 from sAtt (3,8)
        var s10 = AddNeolithicVillage(wSea, 3, 13, 8, population: 60, sailing: false); // d = 10 from sAtt
        var s19 = AddNeolithicVillage(wSea, 4, 22, 8, population: 60, sailing: false); // d = 19 from sAtt
        var s20 = AddNeolithicVillage(wSea, 5, 23, 8, population: 60, sailing: false); // d = 20 from sAtt

        Check(PolityEconomy.AllowedTributeFormMask(wSea, sAttNoSail, s9) == 0,
            "impassable strait blocks non-Sailing coercion");
        int sm9 = PolityEconomy.AllowedTributeFormMask(wSea, sAtt, s9);
        int sm10 = PolityEconomy.AllowedTributeFormMask(wSea, sAtt, s10);
        int sm19 = PolityEconomy.AllowedTributeFormMask(wSea, sAtt, s19);
        int sm20 = PolityEconomy.AllowedTributeFormMask(wSea, sAtt, s20);

        Check(HasForm(sm9, TributeForm.StapleFood) && !HasForm(sm9, TributeForm.CorveeLabor)
            && HasForm(sm9, TributeForm.PortableWealth),
            "Sailing sea corridor allows StapleFood at d=9 (3+6) and Wealth while rejecting CorveeLabor");
        Check(!HasForm(sm10, TributeForm.StapleFood) && HasForm(sm10, TributeForm.PortableWealth)
            && HasForm(sm10, TributeForm.Livestock) && HasForm(sm10, TributeForm.Captives),
            "Sailing sea corridor rejects StapleFood at d=10 while allowing Wealth/Livestock/Captives");
        Check(!HasForm(sm19, TributeForm.StapleFood) && HasForm(sm19, TributeForm.PortableWealth)
            && HasForm(sm19, TributeForm.Livestock) && HasForm(sm19, TributeForm.Captives),
            "Sailing sea corridor allows PortableWealth/Livestock/Captives at d=19 (11+8)");
        Check(sm20 == 0, "Sailing sea corridor rejects all forms at d=20");
    }

    // ---- 4. CoerciveHandshakeSubmitAndMealProtection ----

    private static void CoerciveHandshakeSubmitAndMealProtection()
    {
        // Part A: Backed DemandTribute on circumscribed isolated village resolves Submit same-turn,
        // establishes auto-renewing TributePact + truce, transfers conserved StapleFood, and protects survival meals.
        var w = BuildWorld(true, true, true, players: 2, withResources: true, physicalDemography: true);
        w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
        var att = AddNeolithicVillage(w, 0, 5, 6, population: 160, copperWorking: true);
        var def = AddNeolithicVillage(w, 1, 7, 6, population: 60, copperWorking: false); // d = 2 <= 3
        att.Workforce.Assign(WorkforceRoles.Retinue, 18, att.Population);
        att.Inventory.CopperWeapons = 20;
        att.PlantFood = 50000;
        def.PlantFood = 35000;
        def.AnimalFood = 5000;
        def.LastCircumscription = 0.90;
        def.CivicMartialEthos = -0.10;
        def.CivicStratification = 0.20;
        def.TributePosture = TributeResponsePosture.Auto;
        // High sunk capital on def (fields + fixed housing) so Submit << Resist << Exit organically under Auto!
        foreach (int t in w.Map.Radius(def.Tile, 1))
        {
            w.Tiles[t].CultivationOperator = def.Id;
            w.Tiles[t].Cultivation = 0.85f;
            w.Tiles[t].CultivationCapital = 0.85;
            w.Tiles[t].CultivationOperatingFraction = 1.0;
            w.Resources.Stone[t] = 300;
            w.Resources.Clay[t] = 300;
            w.Resources.Wood[t] = 600;
        }
        foreach (int t in w.Map.Radius(att.Tile, 1)) { w.Resources.Stone[t] = 300; w.Resources.Clay[t] = 300; w.Resources.Wood[t] = 600; }
        Remember(w, att, def, populateIntel: true);
        Remember(w, def, att, populateIntel: true);

        var resolver = new TurnResolver(new PhaseExecution(1));
        var rec1 = resolver.Resolve(w, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.DemandTribute, att.Id, def.Id, -1, DemandCode(TributeForm.StapleFood, 0)) }
        });

        Check(rec1.Raids == null || rec1.Raids.Count == 0, "Submit resolves peacefully with zero BackedRaid");
        Check(rec1.PolityReports != null && rec1.PolityReports.Any(r => r.Kind == "CoercionSubmitted" && r.Outcome == CoercionOutcome.Submitted && r.ActorCamp == att.Id && r.TargetCamp == def.Id),
            "same-turn coercive handshake logs CoercionSubmitted");
        Check(rec1.PolityReports.Any(r => r.Kind == "TributePaid" && r.TributeForm == TributeForm.StapleFood && r.Quantity > 0),
            "same-turn Submit settles StapleFood tribute immediately");

        var pact = PolityEconomy.OverlordPactOf(w, def.Id);
        Check(pact != null && pact.OverlordCamp == att.Id && pact.Kind == PactKind.CoercedVassal && pact.Form == TributeForm.StapleFood,
            "Submit creates auto-renewing CoercedVassal TributePact");
        Near(pact.AnnualBurdenShare, w.Config.Chalcolithic.TributeTierModest, "pact records demanded burden share");
        Check(PolityEconomy.HasActiveTruce(w, att.Id, def.Id, w.Days),
            "Submit creates active non-aggression truce");

        var dAtt1 = rec1.Demographics.Single(d => d.Camp == att.Id);
        var dDef1 = rec1.Demographics.Single(d => d.Camp == def.Id);
        Check(dAtt1.TributeFood > 0 && dDef1.TributeFood < 0, "DemographicReport.TributeFood records sender debit and overlord credit");
        Near(dAtt1.TributeFood + dDef1.TributeFood, 0.0, "StapleFood tribute conserves food strictly to <= 1e-9", 1e-9);
        Check(def.FoodNeedsMetRatio >= 0.99, "fed village pays modest tribute without hurting meals");

        // Part B: DemandControl funds tribute exports in ServiceClass.Continuity below Survival meals.
        var wDc = BuildWorld(true, true, true, players: 1, withResources: true, physicalDemography: true);
        wDc.Config.ElderKernelSplit = true;
        wDc.Config.SurplusFundedBirths = true;
        var cFed = AddNeolithicVillage(wDc, 0, 8, 8, population: 80, copperWorking: true);
        cFed.PlantFood = 60000;
        cFed.Inventory.Cloth = 260;
        foreach (int t in wDc.Map.Radius(cFed.Tile, 1)) { wDc.Resources.Stone[t] = 400; wDc.Resources.Clay[t] = 400; wDc.Resources.Wood[t] = 800; }
        DemandController.Plan(wDc, cFed.WithPrivateInventory(), EconomicIntent.From(cFed), out _, out var allocFedBase);
        allocFedBase.Ceilings.TryGetValue(CraftGood.Cloth, out double clothCeilBase);
        var fedView = cFed.WithPrivateInventory();
        fedView.TributeExports = new double[Enum.GetValues(typeof(CraftGood)).Length];
        fedView.TributeExports[(int)CraftGood.Cloth] = 12.0;
        fedView.PolityObligation = new PolityTurnObligation { OverlordCamp = 999, Form = TributeForm.PortableWealth, PortableWealthTargetValue = 12.0 };
        DemandController.Plan(wDc, fedView, EconomicIntent.From(fedView), out _, out var allocFed);
        allocFed.Ceilings.TryGetValue(CraftGood.Cloth, out double clothCeilFed);
        Check(clothCeilFed >= clothCeilBase + 11.0,
            "DemandControl funds active TributeExports in ServiceClass.Continuity (" + clothCeilFed.ToString("F2") + " vs base " + clothCeilBase.ToString("F2") + ")");

        // Under acute food scarcity, Survival meals NEVER drop below non-polity baseline despite heavy tribute obligation.
        WorldState MakeStarvingDc(bool withTribute)
        {
            var ws = BuildWorld(true, true, withTribute, players: 1, withResources: true, physicalDemography: true);
            ws.Config.ElderKernelSplit = true;
            ws.Config.SurplusFundedBirths = true;
            var cs = AddNeolithicVillage(ws, 0, 8, 8, population: 60, copperWorking: false);
            cs.PlantFood = 0;
            cs.AnimalFood = 0;
            cs.Inventory.Cloth = 0;
            foreach (int t in ws.Map.Radius(cs.Tile, 1))
            {
                ws.Tiles[t].Food = 40;
                ws.Tiles[t].PotentialFood = 200;
                for (int s = 0; s < 4; s++)
                {
                    var sd = ws.Tiles[t].Seasons[s];
                    sd.MaxFood = 40;
                    sd.MaxPotentialFood = 200;
                    sd.FoodRecoveryPerDay = 0.002f;
                    ws.Tiles[t].Seasons[s] = sd;
                }
                ws.Resources.Stone[t] = 300; ws.Resources.Clay[t] = 300; ws.Resources.Wood[t] = 600;
            }
            if (withTribute)
            {
                cs.TributeExports = new double[Enum.GetValues(typeof(CraftGood)).Length];
                cs.TributeExports[(int)CraftGood.Cloth] = 40.0;
                cs.PolityObligation = new PolityTurnObligation
                {
                    OverlordCamp = 999,
                    Form = TributeForm.CorveeLabor,
                    CorveeWorkersRequested = 8,
                    StapleFoodTarget = 5000
                };
            }
            return ws;
        }
        var wStarvBase = MakeStarvingDc(false);
        var wStarvTrib = MakeStarvingDc(true);
        DemandController.Plan(wStarvBase, wStarvBase.Camps[0], EconomicIntent.From(wStarvBase.Camps[0]), out _, out var allocBase);
        DemandController.Plan(wStarvTrib, wStarvTrib.Camps[0], EconomicIntent.From(wStarvTrib.Camps[0]), out _, out var allocTrib);
        Near(allocTrib.ExpectedSupply, allocBase.ExpectedSupply,
            "DemandControl Survival meals NEVER yield to Continuity tribute obligations", 0.05);

        // Part C: Forced famine on auto-renewing StapleFood vassal -> zero meal starvation theft, TributeDefault + ConsecutiveDefaults++.
        def.PlantFood = 0;
        def.AnimalFood = 0;
        def.AquaticFood = 0;
        foreach (int t in w.Map.Radius(def.Tile, 1))
        {
            w.Tiles[t].Food = 10;
            w.Tiles[t].PotentialFood = 100;
            w.Tiles[t].Cultivation = 0;
            w.Tiles[t].CultivationCapital = 0;
            for (int s = 0; s < 4; s++)
            {
                var sd = w.Tiles[t].Seasons[s];
                sd.MaxFood = 10;
                sd.FoodRecoveryPerDay = 0.0005f;
                w.Tiles[t].Seasons[s] = sd;
            }
        }
        int defaultsBefore = pact.ConsecutiveDefaults;
        var rec2 = resolver.Resolve(w, new Dictionary<int, List<Order>>());
        var dDef2 = rec2.Demographics.Single(d => d.Camp == def.Id);
        var dAtt2 = rec2.Demographics.Single(d => d.Camp == att.Id);
        Near(dDef2.TributeFood, 0.0, "starving vassal pays ZERO food tribute from essential meals", 1e-9);
        Near(dAtt2.TributeFood, 0.0, "overlord receives zero food when starving vassal defaults", 1e-9);
        Check(rec2.PolityReports != null && rec2.PolityReports.Any(r => r.Kind == "TributeDefault" && r.ActorCamp == def.Id && r.DeliveredRatio < 0.95),
            "forced famine records TributeDefault report");
        Check(pact.ConsecutiveDefaults > defaultsBefore, "famine default increments pact.ConsecutiveDefaults");
    }

    // ---- 5. CoerciveHandshakeResistAndBackedRaid ----

    private static void CoerciveHandshakeResistAndBackedRaid()
    {
        // Part A: TributeResponsePosture.Resist facing overwhelming attacker -> same-turn BackedRaid -> decisive breach -> CoercedVassal.
        var wWin = BuildWorld(true, true, true, players: 2, withResources: false, physicalDemography: true);
        wWin.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
        var attW = AddNeolithicVillage(wWin, 0, 5, 6, population: 220, copperWorking: true);
        var defW = AddNeolithicVillage(wWin, 1, 7, 6, population: 60, copperWorking: false);
        attW.EconomyAutomationTurns = 0;
        defW.EconomyAutomationTurns = 0;
        attW.Workforce.Assign(WorkforceRoles.Retinue, 24, attW.Population);
        attW.Inventory.CopperWeapons = 28;
        defW.TributePosture = TributeResponsePosture.Resist;
        Remember(wWin, attW, defW, populateIntel: true);
        Remember(wWin, defW, attW, populateIntel: true);

        var resolver = new TurnResolver(new PhaseExecution(1));
        var recW = resolver.Resolve(wWin, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.DemandTribute, attW.Id, defW.Id, -1, DemandCode(TributeForm.PortableWealth, 1)) }
        });

        Check(recW.PolityReports != null && recW.PolityReports.Any(r => r.Kind == "CoercionResisted" && r.Outcome == CoercionOutcome.Resisted),
            "Resist posture rejects coercive demand and logs CoercionResisted");
        Check(recW.Raids != null && recW.Raids.Count == 1 && recW.Raids[0].Attacker == attW.Id && recW.Raids[0].Defender == defW.Id,
            "resisted DemandTribute triggers real Slice B BackedRaid same-turn");
        Check(recW.Raids[0].BreachIntensity >= wWin.Config.Chalcolithic.VassalSubjugationBreachThreshold,
            "overwhelming attacker achieves decisive breach (" + recW.Raids[0].BreachIntensity.ToString("F2") + ")");
        var pactW = PolityEconomy.OverlordPactOf(wWin, defW.Id);
        Check(pactW != null && pactW.OverlordCamp == attW.Id && pactW.Kind == PactKind.CoercedVassal,
            "decisive BackedRaid victory establishes CoercedVassal pact");
        Check(recW.PolityReports.Any(r => r.Kind == "VassalSubjugated" && r.ActorCamp == attW.Id && r.TargetCamp == defW.Id),
            "decisive BackedRaid logs VassalSubjugated");

        // Part B: Fortified target + Confederacy allies resist BackedRaid -> attacker repulsed -> no vassalage + RepelledRaid truce.
        var wRep = BuildWorld(true, true, true, players: 3, withResources: false, physicalDemography: true, civic: true);
        wRep.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
        var attR = AddNeolithicVillage(wRep, 0, 5, 6, population: 120, copperWorking: true);
        var defR = AddNeolithicVillage(wRep, 1, 7, 6, population: 95, copperWorking: true);
        var allyR = AddNeolithicVillage(wRep, 2, 9, 6, population: 110, copperWorking: true);
        attR.EconomyAutomationTurns = 0;
        defR.EconomyAutomationTurns = 0;
        allyR.EconomyAutomationTurns = 0;
        attR.Workforce.Assign(WorkforceRoles.Retinue, 10, attR.Population);
        attR.Inventory.CopperWeapons = 12;
        defR.Workforce.Assign(WorkforceRoles.Retinue, 8, defR.Population);
        defR.Inventory.CopperWeapons = 10;
        defR.CivicComplexity = 0.50;
        defR.TributePosture = TributeResponsePosture.CallConfederacy;
        WarfareEconomy.CommitFortification(wRep, defR, 20.0, 0,
            WarfareEconomy.RequiredFortificationCapital(wRep.Config, 2, defR.Population), true, wRep.Days);
        defR.UseActiveFortification = false;
        allyR.Workforce.Assign(WorkforceRoles.Retinue, 12, allyR.Population);
        allyR.Inventory.CopperWeapons = 14;

        var gRep = PolityEconomy.EnsureGraph(wRep);
        var confMembers = new List<int> { defR.Id, allyR.Id };
        confMembers.Sort();
        gRep.Confederacies.Add(new Confederacy
        {
            Id = gRep.NextPolityId++,
            FoundedTurn = 1,
            FoundedDays = 0,
            AnchorCamp = confMembers[0],
            Members = confMembers,
            Cohesion = 0.85,
            SharedThreatMemory = 0.70,
            CrisisAidEnabled = true
        });
        Remember(wRep, attR, defR, populateIntel: true);
        Remember(wRep, defR, attR, populateIntel: true);

        // Paired apples-to-apples control without Confederacy so post-demography DefensivePower isolates exact ally contribution.
        var wRepSolo = SaveCodec.Load(SaveCodec.Save(wRep));
        wRepSolo.Polities.Confederacies.Clear();
        int defRId = defR.Id;
        wRepSolo.Camps.Single(c => c.Id == defRId).TributePosture = TributeResponsePosture.Resist;

        var recRSolo = resolver.Resolve(wRepSolo, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.DemandTribute, attR.Id, defR.Id, -1, DemandCode(TributeForm.PortableWealth, 1)) }
        });
        var recR = resolver.Resolve(wRep, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.DemandTribute, attR.Id, defR.Id, -1, DemandCode(TributeForm.PortableWealth, 1)) }
        });

        Check(recR.Raids != null && recR.Raids.Count == 1 && recR.Raids[0].Status == "Repulsed",
            "fortified confederated defender repulses BackedRaid (" + (recR.Raids?.FirstOrDefault()?.Status ?? "null") + ")");
        Check(recRSolo.Raids != null && recRSolo.Raids.Count == 1
            && recR.Raids[0].DefensivePower > recRSolo.Raids[0].DefensivePower + 10.0,
            "Confederacy ally reinforcement adds real DefensivePower into Slice B raid resolver ("
            + recR.Raids[0].DefensivePower.ToString("F2") + " vs solo " + recRSolo.Raids[0].DefensivePower.ToString("F2") + ")");
        Check(PolityEconomy.OverlordOf(wRep, defR.Id) == -1, "repulsed BackedRaid blocks vassalage");
        Check(PolityEconomy.HasActiveTruce(wRep, attR.Id, defR.Id, wRep.Days)
            && wRep.Polities.Truces.Any(t => t.Reason == "RepelledRaid"),
            "repulsed BackedRaid creates post-repel DiplomaticTruce");
    }

    // ---- 6. CoerciveHandshakeExitAndBlockedExitFission ----

    private static void CoerciveHandshakeExitAndBlockedExitFission()
    {
        var resolver = new TurnResolver(new PhaseExecution(1));

        // Part A: Uncircumscribed low-capital mobile camp facing heavy demand organically selects Exit,
        // executes authoritative Move away from aggressor, pays zero tribute, suffers zero raid.
        var wExit = BuildWorld(true, true, true, players: 2, withResources: false, physicalDemography: true);
        wExit.Config.MinimumCampSpacing = 1;
        var attE = AddNeolithicVillage(wExit, 0, 5, 6, population: 160, copperWorking: true);
        var defE = AddNeolithicVillage(wExit, 1, 7, 6, population: 45, copperWorking: false);
        attE.EconomyAutomationTurns = 0;
        defE.EconomyAutomationTurns = 0;
        attE.Workforce.Assign(WorkforceRoles.Retinue, 18, attE.Population);
        attE.Inventory.CopperWeapons = 20;
        defE.IsVillage = false;
        int defEId = defE.Id;
        wExit.FixedHousing.RemoveAll(f => f.CampId == defEId);
        wExit.HousingIndex = null;
        defE.Inventory.LightHousingUnits = 15;
        defE.LastCircumscription = 0.0;
        defE.CivicMartialEthos = 0.0;
        defE.TributePosture = TributeResponsePosture.Auto;
        Remember(wExit, attE, defE, populateIntel: true);
        Remember(wExit, defE, attE, populateIntel: true);

        int oldTile = defE.Tile;
        int oldDist = wExit.Map.Distance(oldTile, attE.Tile);
        var recE = resolver.Resolve(wExit, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.DemandTribute, attE.Id, defE.Id, -1, DemandCode(TributeForm.PortableWealth, 2)) }
        });

        Check(defE.Tile != oldTile && wExit.Map.Distance(defE.Tile, attE.Tile) > oldDist,
            "Exit camp executes authoritative Move strictly farther from aggressor");
        Check(recE.PolityReports != null && recE.PolityReports.Any(r => r.Kind == "CoercionExited" && r.Outcome == CoercionOutcome.TargetExited && r.TargetCamp == defE.Id),
            "Exit logs CoercionExited");
        Check(recE.Raids == null || recE.Raids.Count == 0, "Exit camp suffers zero BackedRaid");
        Check(PolityEconomy.OverlordOf(wExit, defE.Id) == -1, "Exit camp pays zero tribute and creates zero pact");

        // Part B: Movement-blocked Exit (contested by lower-Id camp moving onto escape tile) triggers
        // BlockedExitFission + Close-phase EmergencyExitFission cleanly without crashing CampPlacement.
        var wBlk = BuildWorld(true, true, true, players: 3, width: 24, height: 16, withResources: false, physicalDemography: false);
        wBlk.Config.MinimumCampSpacing = 1;
        wBlk.Config.FissionEnabled = true;
        wBlk.Config.FissionRadius = 5;
        wBlk.Config.FissionHousingRelief = 1;
        wBlk.Config.FissionDaughterMargin = 1;
        wBlk.Config.FissionGainThreshold = wBlk.Config.FissionGainDiscourage = wBlk.Config.FissionGainEncourage = 0;
        wBlk.Config.Chalcolithic.RaidVarianceHalfWidth = 0;

        // Add blocker FIRST so blocker.Id < defB.Id -> CampPlacement awards contested escape tile to blocker!
        var blocker = AddNeolithicVillage(wBlk, 2, 11, 8, population: 40, copperWorking: false);
        var attB = AddNeolithicVillage(wBlk, 0, 6, 8, population: 95, copperWorking: true);
        var defB = AddNeolithicVillage(wBlk, 1, 8, 8, population: 100, copperWorking: false);
        Check(blocker.Id < defB.Id, "blocker has lower Camp.Id to deterministically win CampPlacement collision");
        blocker.IsVillage = false;
        blocker.EconomyAutomationTurns = 0;
        attB.EconomyAutomationTurns = 0;
        defB.EconomyAutomationTurns = 0;
        attB.Workforce.Assign(WorkforceRoles.Retinue, 6, attB.Population);
        attB.Inventory.CopperWeapons = 6;
        defB.TributePosture = TributeResponsePosture.Exit;
        defB.LastCircumscription = 0.80;
        wBlk.Tiles[defB.Tile].CultivationOperator = defB.Id;
        wBlk.Tiles[defB.Tile].CultivationCapital = 0.1;
        wBlk.Tiles[defB.Tile].CultivationOperatingFraction = 1.0;

        int escapeTile = PolityEconomy.FindEscapeTile(wBlk, defB, attB);
        Check(escapeTile >= 0 && wBlk.Map.Distance(escapeTile, attB.Tile) > wBlk.Map.Distance(defB.Tile, attB.Tile),
            "FindEscapeTile locates valid escape tile before placement collision");
        // Position blocker 1 tile away from escapeTile (distinct from escapeTile, attB, defB) so its Move order is legal.
        int blockerStart = wBlk.Map.Neighbors(escapeTile)
            .First(t => t != defB.Tile && t != attB.Tile && wBlk.Tiles[t].TraversableLand);
        blocker.Tile = blockerStart;
        // Recompute escapeTile cleanly with blocker at blockerStart (spacing==1 so neighbor doesn't block FindEscapeTile).
        int confirmedEscape = PolityEconomy.FindEscapeTile(wBlk, defB, attB);
        Check(confirmedEscape == escapeTile, "blocker at adjacent tile does not alter FindEscapeTile target");

        var defMem = ContactKnowledge.MemoryOf(wBlk, defB.People);
        foreach (int t in wBlk.Map.Radius(defB.Tile, 6)) defMem.Explored.Add(t);
        Remember(wBlk, attB, defB, populateIntel: true);
        Remember(wBlk, defB, attB, populateIntel: true);

        int defOrigTile = defB.Tile;
        int campsBefore = wBlk.Camps.Count;
        var recB = resolver.Resolve(wBlk, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.DemandTribute, attB.Id, defB.Id, -1, DemandCode(TributeForm.PortableWealth, 1)) },
            [2] = new List<Order> { new Order(OrderKind.Move, blocker.Id, destination: escapeTile) }
        });

        Check(blocker.Tile == escapeTile && defB.Tile == defOrigTile,
            "CampPlacement cleanly awards contested escape tile to lower-Id blocker and holds blocked Exit camp");
        Check(recB.PolityReports != null && recB.PolityReports.Any(r => r.Kind == "BlockedExitFission" && r.Outcome == CoercionOutcome.BlockedExitFission && r.TargetCamp == defB.Id),
            "ReconcileBlockedExits logs BlockedExitFission");
        Check(!defB.EmergencyExitFission, "Close-phase Fission.Resolve consumes and clears EmergencyExitFission");
        Check(wBlk.Camps.Count > campsBefore && recB.Fissions != null && recB.Fissions.Any(f => f.ParentCamp == defB.Id),
            "blocked Exit camp spawns distress-fission escape daughter cleanly at Close");
        PolityEconomy.Validate(wBlk); checks++;
    }

    // ---- 7. StrictMultiResourceConservation ----

    private static void StrictMultiResourceConservation()
    {
        // Part A: Isolated PolityEconomy Plan -> Open -> SettleAfterProduction -> Close across ALL 7 resource channels.
        var w = BuildWorld(true, true, true, players: 9, width: 32, height: 18, withResources: false, physicalDemography: true);
        var ov = AddNeolithicVillage(w, 0, 8, 8, population: 160, copperWorking: true, husbandry: true);
        var subFood = AddNeolithicVillage(w, 1, 10, 8, population: 80, copperWorking: false);      // d=2 StapleFood
        var subWealth = AddNeolithicVillage(w, 2, 12, 8, population: 80, copperWorking: true);     // d=4 PortableWealth
        var subLive = AddNeolithicVillage(w, 3, 12, 9, population: 80, husbandry: true);           // d=4 Livestock
        var subCap = AddNeolithicVillage(w, 4, 11, 10, population: 100, copperWorking: false);     // d=4 Captives
        var subCorv = AddNeolithicVillage(w, 5, 9, 8, population: 100, copperWorking: false);      // d=1 CorveeLabor
        var client = AddNeolithicVillage(w, 6, 6, 8, population: 70, copperWorking: false);        // d=2 PatronClient (FamineRelief + Copper gift)
        var confRich = AddNeolithicVillage(w, 7, 20, 8, population: 80, copperWorking: false);     // Confederacy rich peer
        var confPoor = AddNeolithicVillage(w, 8, 22, 8, population: 70, copperWorking: false);     // Confederacy starving peer

        ov.PlantFood = 80000; ov.AnimalFood = 20000; ov.AquaticFood = 5000;
        ov.Inventory.CopperIngots = 45.0;
        subFood.PlantFood = 30000; subFood.AnimalFood = 10000; subFood.AquaticFood = 5000; subFood.FoodNeedsMetRatio = 1.0;
        subWealth.Inventory.CopperIngots = 25.0; subWealth.Inventory.Cloth = 240.0; subWealth.Inventory.CopperTools = 20.0;
        w.Herds.Add(new Herd { Id = w.NextId++, Tile = subLive.Tile, DomesticCamp = subLive.Id, OwnerSociety = subLive.SocietyId, Species = "goat", Animals = 40, Capacity = 100 });
        subCap.Captives = 4;
        client.PlantFood = 100; client.AnimalFood = 0; client.AquaticFood = 0; client.FoodNeedsMetRatio = 0.70;
        confRich.PlantFood = 90000; confRich.AnimalFood = 15000; confRich.AquaticFood = 5000;
        confPoor.PlantFood = 80; confPoor.AnimalFood = 0; confPoor.AquaticFood = 0; confPoor.DeficitTurns = 1;

        var g = PolityEconomy.EnsureGraph(w);
        void AddPact(Camp sub, PactKind kind, TributeForm form, double share, bool relief = false, bool wealthPat = false)
        {
            g.Pacts.Add(new TributePact
            {
                Id = g.NextPolityId++,
                OverlordCamp = ov.Id,
                SubordinateCamp = sub.Id,
                Kind = kind,
                Form = form,
                AnnualBurdenShare = share,
                Loyalty = 0.80,
                PatronCredibility = 0.85,
                FoundedDays = 0,
                LastUpdatedDays = w.Days,
                NonAggressionUntilDays = w.Days + 7300,
                DefensiveLevyOwed = kind != PactKind.CoercedVassal,
                FamineReliefPromised = relief,
                WealthPatronageActive = wealthPat
            });
        }
        AddPact(subFood, PactKind.CoercedVassal, TributeForm.StapleFood, 0.15);
        AddPact(subWealth, PactKind.CoercedVassal, TributeForm.PortableWealth, 0.15);
        AddPact(subLive, PactKind.CoercedVassal, TributeForm.Livestock, 0.15);
        AddPact(subCap, PactKind.CoercedVassal, TributeForm.Captives, 0.24);
        AddPact(subCorv, PactKind.CoercedVassal, TributeForm.CorveeLabor, 0.15);
        AddPact(client, PactKind.PatronClient, TributeForm.StapleFood, 0.08, relief: true, wealthPat: true);

        var cMem = new List<int> { confRich.Id, confPoor.Id };
        cMem.Sort();
        g.Confederacies.Add(new Confederacy
        {
            Id = g.NextPolityId++,
            FoundedTurn = 1,
            FoundedDays = 0,
            AnchorCamp = cMem[0],
            Members = cMem,
            Cohesion = 0.80,
            SharedThreatMemory = 0.40,
            CrisisAidEnabled = true
        });
        PolityEconomy.Validate(w); checks++;

        double plant0 = w.Camps.Sum(c => c.PlantFood);
        double animal0 = w.Camps.Sum(c => c.AnimalFood);
        double aquatic0 = w.Camps.Sum(c => c.AquaticFood);
        double food0 = TotalWorldFood(w);
        double copper0 = WorldCopperMass(w);
        double cloth0 = w.Camps.Sum(c => c.Inventory.Cloth);
        double fabric0 = w.Camps.Sum(c => c.Inventory.AnimalFabric);
        double pots0 = w.Camps.Sum(c => c.Inventory.Pots);
        int animals0 = w.Herds.Sum(h => h.Animals);
        int pop0 = TotalLinkedPopulation(w);

        var rec = new TurnRecord { Turn = w.Turn, StartDays = w.Days, Duration = w.Config.TurnDays };
        foreach (var c in w.Camps) rec.Demographics.Add(new DemographicReport { Camp = c.Id, StartingPopulation = c.Population, EndingPopulation = c.Population });

        var plan = PolityEconomy.Plan(w, Array.Empty<Order>());
        var settlement = PolityEconomy.Open(w, plan, rec);
        double corveeReceived = ov.CorveeBuilderYears;
        double corveePaid = subCorv.PolityObligation != null ? subCorv.PolityObligation.CorveeWorkersRequested * 20.0 : 0.0;
        Check(corveeReceived > 0 && corveePaid > 0 && corveeReceived <= corveePaid + 1e-9,
            "CorveeLabor received Builder-years (" + corveeReceived.ToString("F2") + ") strictly <= subordinate sacrificed worker-years (" + corveePaid.ToString("F2") + ")");

        PolityEconomy.SettleAfterProduction(w, settlement, rec);
        PolityEconomy.Close(w, settlement, rec, 20.0);
        PolityEconomy.Validate(w); checks++;

        // Confirm every single one of the 7 transfer mechanisms actively transferred > 0.
        Check(rec.PolityReports.Any(r => r.TributeForm == TributeForm.StapleFood && r.ActorCamp == subFood.Id && r.Quantity > 0), "StapleFood transferred > 0");
        Check(rec.PolityReports.Any(r => r.TributeForm == TributeForm.PortableWealth && r.ActorCamp == subWealth.Id && r.Quantity > 0), "PortableWealth transferred > 0");
        Check(rec.PolityReports.Any(r => r.Kind == "LivestockTribute" && r.ActorCamp == subLive.Id && r.Quantity > 0), "Livestock transferred > 0");
        Check(rec.PolityReports.Any(r => r.Kind == "CaptiveTribute" && r.ActorCamp == subCap.Id && r.Quantity > 0) && ov.Captives > 0, "Captives transferred > 0");
        Check(rec.PolityReports.Any(r => r.Kind == "CorveeDelivered" && r.ActorCamp == subCorv.Id && r.Quantity > 0), "CorveeLabor delivered > 0");
        Check(rec.PolityReports.Any(r => r.Kind == "ConfederacyCrisisAid" && r.ActorCamp == confRich.Id && r.TargetCamp == confPoor.Id && r.Quantity > 0), "ConfederacyCrisisAid transferred > 0");
        Check(rec.PolityReports.Any(r => r.Kind == "PatronFamineRelief" && r.ActorCamp == ov.Id && r.TargetCamp == client.Id && r.Quantity > 0), "PatronFamineRelief transferred > 0");
        Check(rec.PolityReports.Any(r => r.Kind == "WealthPatronage" && r.ActorCamp == ov.Id && r.TargetCamp == client.Id && r.Quantity > 0), "WealthPatronage CopperIngots transferred > 0");

        // Strict conservation across ALL resources simultaneously!
        Near(TotalWorldFood(w), food0, "total world food strictly conserved to <= 1e-9", 1e-9);
        Near(w.Camps.Sum(c => c.PlantFood), plant0, "PlantFood strictly conserved to <= 1e-9", 1e-9);
        Near(w.Camps.Sum(c => c.AnimalFood), animal0, "AnimalFood strictly conserved to <= 1e-9", 1e-9);
        Near(w.Camps.Sum(c => c.AquaticFood), aquatic0, "AquaticFood strictly conserved to <= 1e-9", 1e-9);
        Near(rec.Demographics.Sum(d => d.TributeFood), 0.0, "DemographicReport.TributeFood sums strictly to 0", 1e-9);
        Near(WorldCopperMass(w), copper0, "global copper ingot-equivalent mass conserved to <= 1e-9", 1e-9);
        Near(w.Camps.Sum(c => c.Inventory.Cloth), cloth0, "Cloth strictly conserved to <= 1e-9", 1e-9);
        Near(w.Camps.Sum(c => c.Inventory.AnimalFabric), fabric0, "AnimalFabric strictly conserved to <= 1e-9", 1e-9);
        Near(w.Camps.Sum(c => c.Inventory.Pots), pots0, "Pots strictly conserved to <= 1e-9", 1e-9);
        Check(w.Herds.Sum(h => h.Animals) == animals0, "domestic animals strictly conserved (exact integer)");
        Check(TotalLinkedPopulation(w) == pop0, "linked population & captives strictly conserved (exact integer)");

        // Part B: Full TurnResolver.Resolve end-to-end integration passes TurnResolver.Invariants with balanced TributeFood.
        var wFull = BuildWorld(true, true, true, players: 3, withResources: true, physicalDemography: true);
        var fOv = AddNeolithicVillage(wFull, 0, 6, 6, population: 130, copperWorking: true, husbandry: true);
        var fSub1 = AddNeolithicVillage(wFull, 1, 8, 6, population: 80, copperWorking: true);
        var fSub2 = AddNeolithicVillage(wFull, 2, 10, 6, population: 80, copperWorking: true, husbandry: true);
        foreach (var c in wFull.Camps)
        {
            c.PlantFood = 50000;
            foreach (int t in wFull.Map.Radius(c.Tile, 1)) { wFull.Resources.Stone[t] = 300; wFull.Resources.Clay[t] = 300; wFull.Resources.Wood[t] = 600; }
        }
        fSub2.Inventory.CopperIngots = 18;
        wFull.Herds.Add(new Herd { Id = wFull.NextId++, Tile = fSub2.Tile, DomesticCamp = fSub2.Id, OwnerSociety = fSub2.SocietyId, Species = "goat", Animals = 30, Capacity = 100 });
        var gf = PolityEconomy.EnsureGraph(wFull);
        gf.Pacts.Add(new TributePact { Id = gf.NextPolityId++, OverlordCamp = fOv.Id, SubordinateCamp = fSub1.Id, Kind = PactKind.CoercedVassal, Form = TributeForm.StapleFood, AnnualBurdenShare = 0.12, Loyalty = 0.80, PatronCredibility = 0.60, FoundedDays = 0, LastUpdatedDays = wFull.Days, NonAggressionUntilDays = wFull.Days + 7300 });
        gf.Pacts.Add(new TributePact { Id = gf.NextPolityId++, OverlordCamp = fOv.Id, SubordinateCamp = fSub2.Id, Kind = PactKind.CoercedVassal, Form = TributeForm.PortableWealth, AnnualBurdenShare = 0.12, Loyalty = 0.80, PatronCredibility = 0.60, FoundedDays = 0, LastUpdatedDays = wFull.Days, NonAggressionUntilDays = wFull.Days + 7300 });

        int fullPopBefore = TotalLinkedPopulation(wFull);
        var recFull = new TurnResolver(new PhaseExecution(1)).Resolve(wFull, new Dictionary<int, List<Order>>());
        Near(recFull.Demographics.Sum(d => d.TributeFood), 0.0, "full TurnResolver DemographicReport.TributeFood balances to 0", 1e-9);
        Check(TotalLinkedPopulation(wFull) == fullPopBefore + recFull.Growth - recFull.Deaths,
            "full TurnResolver linked population conservation holds with active polities");
    }

    // ---- 8. ConfederacyDeterrenceTradeAndCrisisAid ----

    private static void ConfederacyDeterrenceTradeAndCrisisAid()
    {
        // Part A: Egalitarian+Warlike (P < 0, M > 0) peers form Confederacy and pool defense to flip raid win -> Repulsed.
        WorldState MakeRaidPair(bool withConfederacy, out Camp att, out Camp def, out Camp ally1, out Camp ally2)
        {
            var w = BuildWorld(true, true, true, players: 5, withResources: false, physicalDemography: true);
            w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
            att = AddNeolithicVillage(w, 0, 5, 6, population: 130, copperWorking: true);
            def = AddNeolithicVillage(w, 1, 7, 6, population: 75, copperWorking: true);
            ally1 = AddNeolithicVillage(w, 2, 9, 6, population: 160, copperWorking: true);
            ally2 = AddNeolithicVillage(w, 3, 7, 8, population: 160, copperWorking: true);
            var ally3 = AddNeolithicVillage(w, 4, 7, 4, population: 160, copperWorking: true);
            foreach (var c in w.Camps) c.EconomyAutomationTurns = 0;

            att.Workforce.Assign(WorkforceRoles.Retinue, 12, att.Population);
            att.Inventory.CopperWeapons = 12;
            att.CivicStratification = 0.55;
            att.CivicMartialEthos = 0.65;
            att.PredatorReputation = 0.80;

            def.Workforce.Assign(WorkforceRoles.Retinue, 4, def.Population);
            def.Inventory.CopperWeapons = 4;
            def.CivicStratification = -0.55; // Egalitarian
            def.CivicMartialEthos = 0.45;    // Warlike (Greek hoplite archetype)

            foreach (var peer in new[] { ally1, ally2, ally3 })
            {
                peer.Workforce.Assign(WorkforceRoles.Retinue, 18, peer.Population);
                peer.Inventory.CopperWeapons = 20;
                peer.CivicStratification = -0.55;
                peer.CivicMartialEthos = 0.45;
            }

            Remember(w, att, def, populateIntel: true);
            Remember(w, def, att, populateIntel: true);
            Remember(w, ally1, att, populateIntel: true);
            Remember(w, ally2, att, populateIntel: true);
            Remember(w, ally3, att, populateIntel: true);
            Remember(w, def, ally1, populateIntel: true);
            Remember(w, ally1, def, populateIntel: true);
            Remember(w, def, ally2, populateIntel: true);
            Remember(w, ally2, def, populateIntel: true);

            if (withConfederacy)
            {
                var g = PolityEconomy.EnsureGraph(w);
                var members = new List<int> { def.Id, ally1.Id, ally2.Id, ally3.Id };
                members.Sort();
                g.Confederacies.Add(new Confederacy
                {
                    Id = g.NextPolityId++,
                    FoundedTurn = 1,
                    FoundedDays = 0,
                    AnchorCamp = members[0],
                    Members = members,
                    Cohesion = 0.95,
                    SharedThreatMemory = 0.80,
                    CrisisAidEnabled = true
                });
            }
            return w;
        }

        // First confirm Egalitarian+Warlike voluntary formation via ProposeConfederacy under shared predator threat.
        var wForm = MakeRaidPair(false, out _, out var fDef, out var fAlly1, out _);
        var resolver = new TurnResolver(new PhaseExecution(1));
        var recForm = resolver.Resolve(wForm, new Dictionary<int, List<Order>>
        {
            [fDef.Player] = new List<Order> { new Order(OrderKind.ProposeConfederacy, fDef.Id, fAlly1.Id, -1, 1) }
        });
        Check(PolityEconomy.AreConfederates(wForm, fDef.Id, fAlly1.Id),
            "Egalitarian+Warlike peer accepts ProposeConfederacy under shared predator threat");
        Check(recForm.PolityReports != null && recForm.PolityReports.Any(r => r.Kind == "ConfederacyFounded"),
            "ProposeConfederacy emits ConfederacyFounded report");

        // Compare solo vs Confederated defense against identical LaunchRaid.
        var wSolo = MakeRaidPair(false, out var attS, out var defS, out _, out _);
        var wConf = MakeRaidPair(true, out var attC, out var defC, out _, out _);
        var rSolo = resolver.Resolve(wSolo, new Dictionary<int, List<Order>>
        {
            [attS.Player] = new List<Order> { new Order(OrderKind.LaunchRaid, attS.Id, target: defS.Id) }
        });
        var rConf = resolver.Resolve(wConf, new Dictionary<int, List<Order>>
        {
            [attC.Player] = new List<Order> { new Order(OrderKind.LaunchRaid, attC.Id, target: defC.Id) }
        });

        Check(rSolo.Raids.Count == 1 && (rSolo.Raids[0].Status == "Raided" || rSolo.Raids[0].Status == "Sacked"),
            "without Confederacy, stronger attacker breaches isolated defender (" + rSolo.Raids[0].Status + ")");
        Check(rConf.Raids.Count == 1 && rConf.Raids[0].Status == "Repulsed"
            && rConf.Raids[0].DefensivePower > rSolo.Raids[0].DefensivePower * 1.4,
            "Confederacy mutual defense turns attacker win into Repulsed (" + rConf.Raids[0].Status + ")");

        // Part B: Confederacy extends bilateral trade range (+2) and lowers bilateral trade margins in Trade.cs.
        WorldState MakeTradeWorld(bool confederated, int dist, double margin)
        {
            var wt = BuildWorld(true, true, true, players: 2, width: 24, height: 16, withResources: false, trade: true);
            wt.Config.TradeFoodEnabled = false;
            wt.Config.TradeRange = 6;
            wt.Config.TradeMargin = margin;
            var ta = AddNeolithicVillage(wt, 0, 4, 8, population: 80, copperWorking: true);
            var tb = AddNeolithicVillage(wt, 1, 4 + dist, 8, population: 80, copperWorking: true);
            ta.Inventory.Cloth = 400; ta.Inventory.HousingMaterial = 0;
            tb.Inventory.Cloth = 0; tb.Inventory.HousingMaterial = 80;
            Remember(wt, ta, tb, populateIntel: true);
            Remember(wt, tb, ta, populateIntel: true);
            if (confederated)
            {
                var gt = PolityEconomy.EnsureGraph(wt);
                var mems = new List<int> { ta.Id, tb.Id };
                mems.Sort();
                gt.Confederacies.Add(new Confederacy
                {
                    Id = gt.NextPolityId++,
                    FoundedTurn = 1,
                    FoundedDays = 0,
                    AnchorCamp = mems[0],
                    Members = mems,
                    Cohesion = 1.0,
                    SharedThreatMemory = 0.5,
                    CrisisAidEnabled = true
                });
            }
            return wt;
        }

        var wRangeNo = MakeTradeWorld(false, dist: 7, margin: 0.15);
        var wRangeYes = MakeTradeWorld(true, dist: 7, margin: 0.15);
        var modYes = PolityEconomy.TradeModifier(wRangeYes, wRangeYes.Camps[0].Id, wRangeYes.Camps[1].Id);
        Check(modYes.IsAllied && modYes.RangeBonus == 2 && modYes.MarginMultiplier < 0.70,
            "Confederacy TradeModifier grants +2 range and -35% margin at full cohesion");
        Check(Trade.Plan(wRangeNo).Agreements.Count == 0, "non-allied camps cannot trade past TradeRange=6 at d=7");
        Check(Trade.Plan(wRangeYes).Agreements.Count > 0, "Confederacy +2 range bonus unlocks trade at d=7");

        // Margin reduction check: verify strictly better trade willingness/acceptance at high TradeMargin within base range.
        var wMarNo = MakeTradeWorld(false, dist: 4, margin: 1.50);
        var wMarYes = MakeTradeWorld(true, dist: 4, margin: 1.50);
        // Sweep a few high margins to prove confederated margin multiplier strictly expands trade acceptance.
        bool marginSeparated = false;
        double[] probeMargins = { 0.40, 0.65, 0.90, 1.25, 1.60, 2.00, 2.50, 3.50 };
        for (int i = 0; i < probeMargins.Length && !marginSeparated; i++)
        {
            wMarNo.Config.TradeMargin = probeMargins[i];
            wMarYes.Config.TradeMargin = probeMargins[i];
            var pNo = Trade.Plan(wMarNo);
            var pYes = Trade.Plan(wMarYes);
            double volNo = pNo.Agreements.Sum(a => a.WantQuantity + a.GiveQuantity);
            double volYes = pYes.Agreements.Sum(a => a.WantQuantity + a.GiveQuantity);
            if (pYes.Agreements.Count > pNo.Agreements.Count || volYes > volNo + 1e-6)
                marginSeparated = true;
        }
        Check(marginSeparated, "Confederacy margin reduction unlocks higher bilateral trade acceptance/volume in Trade.cs");

        // Part C: Conserved Crisis Food Aid to a starving member.
        var wAid = BuildWorld(true, true, true, players: 2, withResources: false, physicalDemography: true);
        var rich = AddNeolithicVillage(wAid, 0, 6, 8, population: 80);
        var starving = AddNeolithicVillage(wAid, 1, 9, 8, population: 70);
        rich.PlantFood = 90000; rich.AnimalFood = 10000; rich.AquaticFood = 5000;
        starving.PlantFood = 40; starving.AnimalFood = 0; starving.AquaticFood = 0; starving.DeficitTurns = 1;
        var gAid = PolityEconomy.EnsureGraph(wAid);
        var aidMems = new List<int> { rich.Id, starving.Id };
        aidMems.Sort();
        gAid.Confederacies.Add(new Confederacy { Id = gAid.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = aidMems[0], Members = aidMems, Cohesion = 0.80, CrisisAidEnabled = true });

        double foodBeforeAid = rich.Food + starving.Food;
        double starvingBefore = starving.Food;
        var recAid = new TurnRecord { Turn = wAid.Turn, StartDays = wAid.Days, Duration = wAid.Config.TurnDays };
        var aidPlan = PolityEconomy.Plan(wAid, Array.Empty<Order>());
        PolityEconomy.Open(wAid, aidPlan, recAid);
        Near(rich.Food + starving.Food, foodBeforeAid, "Confederacy CrisisAid conserves total food strictly to <= 1e-9", 1e-9);
        Check(starving.Food > starvingBefore + 100.0, "starving Confederacy member receives substantial CrisisAid food");
        Check(recAid.PolityReports != null && recAid.PolityReports.Any(r => r.Kind == "ConfederacyCrisisAid" && r.ActorCamp == rich.Id && r.TargetCamp == starving.Id && r.Quantity > 100.0),
            "Confederacy CrisisAid logs report");
    }

    // ---- 9. ConfederacyDissolutionVsEnduranceVsDelianDrift ----

    private static void ConfederacyDissolutionVsEnduranceVsDelianDrift()
    {
        // (a) Natural Dissolution: threat-only ad-hoc league with zero trade/kin dissolves peacefully once threats vanish.
        var wDis = BuildWorld(true, true, true, players: 2, withResources: false);
        var da = AddNeolithicVillage(wDis, 0, 6, 8, population: 80);
        var db = AddNeolithicVillage(wDis, 1, 8, 8, population: 80);
        da.CivicStratification = 0; da.CivicMartialEthos = 0;
        db.CivicStratification = 0; db.CivicMartialEthos = 0;
        var gDis = PolityEconomy.EnsureGraph(wDis);
        var disMems = new List<int> { da.Id, db.Id };
        disMems.Sort();
        gDis.Confederacies.Add(new Confederacy
        {
            Id = gDis.NextPolityId++,
            FoundedTurn = 1,
            FoundedDays = 0,
            AnchorCamp = disMems[0],
            Members = disMems,
            Cohesion = 0.55,
            SharedThreatMemory = 0.45,
            CrisisAidEnabled = true
        });
        bool dissolvedReported = false;
        for (int step = 0; step < 6 && gDis.Confederacies.Count > 0; step++)
        {
            wDis.Turn++;
            wDis.Days += 20.0 * wDis.Config.DaysPerYear;
            var rec = new TurnRecord { Turn = wDis.Turn };
            PolityEconomy.Close(wDis, null, rec, 20.0);
            if (rec.PolityReports != null && rec.PolityReports.Any(r => r.Kind == "ConfederacyDissolved"))
                dissolvedReported = true;
        }
        Check(gDis.Confederacies.Count == 0 && dissolvedReported,
            "threat-only league with zero trade/kin dissolves peacefully once threats vanish");
        PolityEconomy.Validate(wDis); checks++;

        // (b) Corporate Endurance: symmetric high-trade/kin/egalitarian league endures across multiple generations.
        var wEnd = BuildWorld(true, true, true, players: 3, withResources: false);
        var e1 = AddNeolithicVillage(wEnd, 0, 6, 8, population: 100);
        var e2 = AddNeolithicVillage(wEnd, 1, 8, 8, population: 100);
        var e3 = AddNeolithicVillage(wEnd, 2, 7, 10, population: 100);
        e2.People.ParentSociety = e1.People.Id; e2.People.KinAffinity = 0.80;
        e3.People.ParentSociety = e1.People.Id; e3.People.KinAffinity = 0.80;
        foreach (var e in new[] { e1, e2, e3 }) { e.CivicStratification = -0.60; e.CivicMartialEthos = -0.30; }
        AddBilateralTradeMemory(e1, e2, 60.0);
        AddBilateralTradeMemory(e2, e3, 60.0);
        AddBilateralTradeMemory(e1, e3, 60.0);
        var gEnd = PolityEconomy.EnsureGraph(wEnd);
        var endMems = new List<int> { e1.Id, e2.Id, e3.Id };
        endMems.Sort();
        var endLeague = new Confederacy
        {
            Id = gEnd.NextPolityId++,
            FoundedTurn = 1,
            FoundedDays = 0,
            AnchorCamp = endMems[0],
            Members = endMems,
            Cohesion = 0.65,
            SharedThreatMemory = 0.0,
            CrisisAidEnabled = true
        };
        gEnd.Confederacies.Add(endLeague);
        for (int step = 0; step < 6; step++)
        {
            wEnd.Turn++;
            wEnd.Days += 20.0 * wEnd.Config.DaysPerYear;
            PolityEconomy.Close(wEnd, null, new TurnRecord { Turn = wEnd.Turn }, 20.0);
        }
        Check(gEnd.Confederacies.Count == 1 && endLeague.Members.Count == 3 && endLeague.Cohesion >= 0.30,
            "symmetric high-trade/kin/egalitarian league endures across 120 years (Cohesion=" + endLeague.Cohesion.ToString("F2") + ")");
        Near(endLeague.HegemonicDrift, 0.0, "symmetric league accumulates zero HegemonicDrift", 1e-9);
        PolityEconomy.Validate(wEnd); checks++;

        // (c) Delian-League Hegemonic Drift: asymmetric league (>=55% power, >=2x runner-up) drifts and converts to HegemonicClient + defiant secession.
        var wDel = BuildWorld(true, true, true, players: 3, withResources: false);
        var heg = AddNeolithicVillage(wDel, 0, 6, 8, population: 320, copperWorking: true);
        var peerOk = AddNeolithicVillage(wDel, 1, 9, 8, population: 45, copperWorking: false);
        var peerDefiant = AddNeolithicVillage(wDel, 2, 8, 10, population: 45, copperWorking: false);

        heg.Workforce.Assign(WorkforceRoles.Retinue, 32, heg.Population);
        heg.Inventory.CopperWeapons = 34;
        heg.Inventory.CopperIngots = 45;
        heg.RecentTradeVolume = 250;
        heg.CivicStratification = 0.65;
        heg.CivicMartialEthos = 0.50;

        peerOk.TributePosture = TributeResponsePosture.Auto;
        peerOk.LastCircumscription = 0.60;
        peerDefiant.TributePosture = TributeResponsePosture.Resist;
        peerDefiant.LastCircumscription = 0.10; // < 0.45 so NOT forcedIn -> cleanly secedes!

        // Strong trade/kin keeps Cohesion above dissolution threshold while HegemonicDrift builds to 1.0.
        peerOk.People.ParentSociety = heg.People.Id; peerOk.People.KinAffinity = 0.80;
        peerDefiant.People.ParentSociety = heg.People.Id; peerDefiant.People.KinAffinity = 0.80;
        AddBilateralTradeMemory(heg, peerOk, 80.0);
        AddBilateralTradeMemory(heg, peerDefiant, 80.0);
        AddBilateralTradeMemory(peerOk, peerDefiant, 80.0);

        var gDel = PolityEconomy.EnsureGraph(wDel);
        var delMems = new List<int> { heg.Id, peerOk.Id, peerDefiant.Id };
        delMems.Sort();
        var delLeague = new Confederacy
        {
            Id = gDel.NextPolityId++,
            FoundedTurn = 1,
            FoundedDays = 0,
            AnchorCamp = delMems[0],
            Members = delMems,
            Cohesion = 0.85,
            SharedThreatMemory = 0.60,
            CrisisAidEnabled = true
        };
        gDel.Confederacies.Add(delLeague);

        double prevDrift = 0;
        bool sawRisingDrift = false;
        bool converted = false;
        bool defiantSeceded = false;
        for (int step = 0; step < 8 && !converted; step++)
        {
            wDel.Turn++;
            wDel.Days += 20.0 * wDel.Config.DaysPerYear;
            var rec = new TurnRecord { Turn = wDel.Turn };
            PolityEconomy.Close(wDel, null, rec, 20.0);
            if (gDel.Confederacies.Count == 1)
            {
                Check(delLeague.LeadingMemberCamp == heg.Id && delLeague.HegemonicDrift > prevDrift,
                    "asymmetric Confederacy tracks LeadingMemberCamp and strictly accumulates HegemonicDrift");
                prevDrift = delLeague.HegemonicDrift;
                sawRisingDrift = true;
            }
            else if (rec.PolityReports != null && rec.PolityReports.Any(r => r.Kind == "DelianLeagueConversion" && r.ActorCamp == heg.Id))
            {
                converted = true;
                defiantSeceded = rec.PolityReports.Any(r => r.Kind == "DelianSecession" && r.ActorCamp == peerDefiant.Id && r.TargetCamp == heg.Id);
            }
        }
        Check(sawRisingDrift && converted, "asymmetric Confederacy analytically drifts and triggers DelianLeagueConversion");
        var hegPact = PolityEconomy.OverlordPactOf(wDel, peerOk.Id);
        Check(hegPact != null && hegPact.OverlordCamp == heg.Id && hegPact.Kind == PactKind.HegemonicClient
            && hegPact.WealthPatronageActive && hegPact.DefensiveLevyOwed && hegPact.FamineReliefPromised,
            "compliant peer converts into HegemonicClient pact with Patron obligations");
        Check(defiantSeceded && PolityEconomy.OverlordOf(wDel, peerDefiant.Id) == -1
            && gDel.Truces.Any(t => t.Reason == "LeagueBreakup"),
            "defiant peer cleanly secedes from Delian conversion with LeagueBreakup truce");
        PolityEconomy.Validate(wDel); checks++;
    }

    // ---- 10. PatronClientObligationsAndFailureDefection ----

    private static void PatronClientObligationsAndFailureDefection()
    {
        var resolver = new TurnResolver(new PhaseExecution(1));

        // Part A: Voluntary ProposePatronage formation, Trade bonus, Copper gift, Famine relief, and Third-Party Defense!
        var w = BuildWorld(true, true, true, players: 3, withResources: false, trade: true, physicalDemography: true);
        w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
        var patron = AddNeolithicVillage(w, 0, 6, 6, population: 240, copperWorking: true);
        var client = AddNeolithicVillage(w, 1, 8, 6, population: 60, copperWorking: false);
        var raider = AddNeolithicVillage(w, 2, 10, 6, population: 90, copperWorking: true);
        foreach (var c in w.Camps) c.EconomyAutomationTurns = 0;

        patron.Workforce.Assign(WorkforceRoles.Retinue, 28, patron.Population);
        patron.Inventory.CopperWeapons = 32;
        patron.Inventory.CopperIngots = 45;
        patron.PlantFood = 90000;
        patron.PatronReputation = 0.80;

        raider.Workforce.Assign(WorkforceRoles.Retinue, 6, raider.Population);
        raider.Inventory.CopperWeapons = 6;
        raider.PredatorReputation = 0.85;

        Remember(w, patron, client, populateIntel: true);
        Remember(w, client, patron, populateIntel: true);
        Remember(w, client, raider, populateIntel: true);
        Remember(w, raider, client, populateIntel: true);

        // Step 1: Form Patron-Client pact via ProposePatronage (mode 1 = Offer Patron + Copper).
        var recForm = resolver.Resolve(w, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.ProposePatronage, patron.Id, client.Id, -1, 1) }
        });
        var pact = PolityEconomy.OverlordPactOf(w, client.Id);
        Check(pact != null && pact.OverlordCamp == patron.Id && pact.Kind == PactKind.PatronClient
            && pact.WealthPatronageActive && pact.FamineReliefPromised && pact.DefensiveLevyOwed,
            "ProposePatronage establishes voluntary PatronClient pact with defense, relief, and copper patronage");
        Check(recForm.PolityReports != null && recForm.PolityReports.Any(r => r.Kind == "PatronPactFormed"),
            "ProposePatronage logs PatronPactFormed");
        var patMod = PolityEconomy.TradeModifier(w, patron.Id, client.Id);
        Check(patMod.IsAllied && patMod.RangeBonus == w.Config.Chalcolithic.PatronTradeRangeBonus
            && Math.Abs(patMod.MarginMultiplier - (1.0 - w.Config.Chalcolithic.PatronTradeMarginReduction)) < 1e-9,
            "Patron-Client TradeModifier grants +2 range and -40% margin");

        // Step 2: Client is hungry AND raided by third-party raider -> Patron delivers FamineRelief, CopperIngots, AND defends Client!
        patron.PlantFood = 120000;
        patron.FoodNeedsMetRatio = 1.0;
        client.PlantFood = 40;
        client.AnimalFood = 0;
        client.AquaticFood = 0;
        double clientIngotsBefore = client.Inventory.CopperIngots;
        var recDef = resolver.Resolve(w, new Dictionary<int, List<Order>>
        {
            [2] = new List<Order> { new Order(OrderKind.LaunchRaid, raider.Id, target: client.Id) }
        });
        Check(recDef.PolityReports.Any(r => r.Kind == "PatronFamineRelief" && r.ActorCamp == patron.Id && r.TargetCamp == client.Id && r.Quantity > 0),
            "Patron delivers conserved FamineRelief when client is hungry");
        Check(recDef.PolityReports.Any(r => r.Kind == "WealthPatronage" && r.ActorCamp == patron.Id && r.TargetCamp == client.Id && r.Quantity > 0)
            && client.Inventory.CopperIngots > clientIngotsBefore,
            "Patron delivers conserved CopperIngots wealth patronage");
        Check(recDef.Raids != null && recDef.Raids.Count == 1 && recDef.Raids[0].Status == "Repulsed",
            "Patron third-party defense turns raider attack on weak client into Repulsed (" + (recDef.Raids?.FirstOrDefault()?.Status ?? "null") + ")");
        Check(recDef.PolityReports.Any(r => r.Kind == "PatronDefenseSuccess" && r.ActorCamp == patron.Id && r.TargetCamp == client.Id),
            "successful third-party defense logs PatronDefenseSuccess");

        // Part B: Patron Failure Shock (-0.35 Credibility, -0.30 Loyalty, PatronBand drop) & Immediate Client Defection!
        WorldState MakeFailWorld(double initCred, double initLoy, out Camp pF, out Camp cF, out Camp rF, out Camp obsF)
        {
            var wf = BuildWorld(true, true, true, players: 4, withResources: false, physicalDemography: true);
            wf.Config.TurnDays = 365; // 1-year turn isolates immediate discrete failure shocks before long relaxation
            wf.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
            pF = AddNeolithicVillage(wf, 0, 6, 6, population: 140, copperWorking: true);
            cF = AddNeolithicVillage(wf, 1, 8, 6, population: 60, copperWorking: false);
            rF = AddNeolithicVillage(wf, 2, 10, 6, population: 210, copperWorking: true);
            obsF = AddNeolithicVillage(wf, 3, 7, 8, population: 70, copperWorking: false);
            foreach (var c in wf.Camps) c.EconomyAutomationTurns = 0;

            pF.FoodNeedsMetRatio = 0.50; // Starving patron fails to mobilize defense (< 0.70 threshold -> patronDef = 0)
            pF.PatronReputation = 0.72;  // PatronBand = 2
            cF.PlantFood = 50000;        // Well-fed client isolates military defense failure cleanly
            rF.Workforce.Assign(WorkforceRoles.Retinue, 22, rF.Population);
            rF.Inventory.CopperWeapons = 24;

            var gf = PolityEconomy.EnsureGraph(wf);
            gf.Pacts.Add(new TributePact
            {
                Id = gf.NextPolityId++,
                OverlordCamp = pF.Id,
                SubordinateCamp = cF.Id,
                Kind = PactKind.PatronClient,
                Form = TributeForm.PortableWealth,
                AnnualBurdenShare = 0.08,
                Loyalty = initLoy,
                PatronCredibility = initCred,
                FoundedDays = 0,
                LastUpdatedDays = wf.Days,
                NonAggressionUntilDays = wf.Days + 7300,
                DefensiveLevyOwed = true,
                FamineReliefPromised = true
            });
            Remember(wf, rF, cF, populateIntel: true);
            Remember(wf, obsF, pF, populateIntel: true);
            return wf;
        }

        // B1: Shock measurement (high starting credibility so pact survives one hit to verify exact -0.35 / -0.30 / PatronBand drop).
        var wShock = MakeFailWorld(0.75, 0.80, out var pS, out var cS, out var rS, out var obsS);
        int bandBefore = obsS.People.Memory.Find(pS.Id).PatronBand;
        double repBefore = pS.PatronReputation;
        var recShock = resolver.Resolve(wShock, new Dictionary<int, List<Order>>
        {
            [2] = new List<Order> { new Order(OrderKind.LaunchRaid, rS.Id, target: cS.Id) }
        });
        var pactAfterShock = PolityEconomy.OverlordPactOf(wShock, cS.Id);
        Check(pactAfterShock != null && recShock.PolityReports.Any(r => r.Kind == "PatronDefenseFailed"),
            "failed Patron defense emits PatronDefenseFailed");
        Near(pactAfterShock.PatronCredibility, 0.75 - wShock.Config.Chalcolithic.PatronFailureCredibilityShock,
            "Patron failure drops PatronCredibility by exact -0.35", 1e-6);
        Check(pactAfterShock.Loyalty < 0.80 - 0.20,
            "Patron failure sharply drops Client Loyalty (" + pactAfterShock.Loyalty.ToString("F3") + ")");
        Check(pS.PatronReputation < repBefore - 0.15, "Patron failure drops PatronReputation via RecordPatronAction");
        WarfareEconomy.PopulateIntel(wShock, obsS.People.Memory.Find(pS.Id), pS, wShock.Turn);
        Check(obsS.People.Memory.Find(pS.Id).PatronBand < bandBefore,
            "Patron failure drops observer's dated PatronBand (" + obsS.People.Memory.Find(pS.Id).PatronBand + " < " + bandBefore + ")");

        // B2: Immediate defection when shock drives Credibility or Loyalty below 0.25!
        var wDefect = MakeFailWorld(0.55, 0.50, out var pD, out var cD, out var rD, out _);
        var recDefect = resolver.Resolve(wDefect, new Dictionary<int, List<Order>>
        {
            [2] = new List<Order> { new Order(OrderKind.LaunchRaid, rD.Id, target: cD.Id) }
        });
        Check(PolityEconomy.OverlordOf(wDefect, cD.Id) == -1,
            "Client immediately defects when Patron failure pushes Credibility/Loyalty < 0.25");
        Check(recDefect.PolityReports.Any(r => r.Kind == "ClientDefected" && r.ActorCamp == cD.Id && r.TargetCamp == pD.Id),
            "Client defection logs ClientDefected report");
        Check(wDefect.Polities.Truces.Any(t => t.Reason == "PatronFailure"),
            "Client defection records PatronFailure cooldown truce");
    }

    // ---- 11. VassalDistanceParityAndSmoothCalendarDtInvariance ----

    private static void VassalDistanceParityAndSmoothCalendarDtInvariance()
    {
        // Part A: Distance parity (far overland decays faster than equidistant riverine or nearby vassal) + copper stabilization.
        double RunVassalLoyalty(int dist, bool river, bool wealthPatronage)
        {
            var w = BuildWorld(true, true, true, players: 2, width: 32, height: 16, withResources: false);
            var ov = AddNeolithicVillage(w, 0, 4, 8, population: 150, copperWorking: true);
            var sub = AddNeolithicVillage(w, 1, 4 + dist, 8, population: 95, copperWorking: false);
            ov.Workforce.Assign(WorkforceRoles.Retinue, 14, ov.Population);
            ov.Inventory.CopperWeapons = 16;
            sub.Workforce.Assign(WorkforceRoles.Retinue, 6, sub.Population);
            if (river) AddRiverChain(w, 4, 8, dist);
            var g = PolityEconomy.EnsureGraph(w);
            var pact = new TributePact
            {
                Id = g.NextPolityId++,
                OverlordCamp = ov.Id,
                SubordinateCamp = sub.Id,
                Kind = PactKind.CoercedVassal,
                Form = TributeForm.PortableWealth,
                AnnualBurdenShare = 0.15,
                Loyalty = 0.65,
                PatronCredibility = 0.40,
                FoundedDays = 0,
                LastUpdatedDays = w.Days,
                NonAggressionUntilDays = w.Days + 7300,
                WealthPatronageActive = wealthPatronage
            };
            g.Pacts.Add(pact);
            w.Days += 20.0 * w.Config.DaysPerYear;
            PolityEconomy.Close(w, null, new TurnRecord { Turn = w.Turn }, 20.0);
            return pact.Loyalty;
        }

        double loyNear = RunVassalLoyalty(dist: 2, river: false, wealthPatronage: false);
        double loyFarRiver = RunVassalLoyalty(dist: 7, river: true, wealthPatronage: false);
        double loyFarLand = RunVassalLoyalty(dist: 7, river: false, wealthPatronage: false);
        double loyFarLandCopper = RunVassalLoyalty(dist: 7, river: false, wealthPatronage: true);

        Check(loyFarLand < loyFarRiver && loyFarRiver < loyNear,
            "distance-parity loyalty decay: far overland (" + loyFarLand.ToString("F3")
            + ") < equidistant riverine (" + loyFarRiver.ToString("F3")
            + ") < nearby (" + loyNear.ToString("F3") + ")");
        Check(loyFarLandCopper > loyFarLand + 0.10,
            "wealth-finance copper sharing stabilizes distant vassal loyalty (" + loyFarLandCopper.ToString("F3")
            + " vs " + loyFarLand.ToString("F3") + ")");

        // Part B: SmoothCalendar dt-invariance across 1x20yr, 2x10yr, and 4x5yr (<= 1e-6) for Loyalty, Cohesion, SharedThreatMemory, and HegemonicDrift.
        void RunDtTrajectory(int steps,
            out double loyalty, out double threat, out double cohesion, out double driftRise,
            out double cohCross, out double driftDecay)
        {
            var w = BuildWorld(true, true, true, players: 8, width: 32, height: 16, withResources: false);
            var ov = AddNeolithicVillage(w, 0, 4, 4, population: 140, copperWorking: true);
            var sub = AddNeolithicVillage(w, 1, 10, 4, population: 80, copperWorking: false);
            ov.Workforce.Assign(WorkforceRoles.Retinue, 10, ov.Population);
            ov.Inventory.CopperWeapons = 10;

            // League 1: Asymmetric league with rising HegemonicDrift (stays < 1.0 over 20yr) & interior coupled Threat/Cohesion ODE.
            var l1a = AddNeolithicVillage(w, 2, 4, 10, population: 200, copperWorking: true);
            var l1b = AddNeolithicVillage(w, 3, 6, 10, population: 50, copperWorking: false);
            l1a.Workforce.Assign(WorkforceRoles.Retinue, 16, l1a.Population);
            l1a.Inventory.CopperWeapons = 16;
            l1a.Inventory.CopperIngots = 10; // Gives l1a vVal share so 2-member league1 clears Delian wStar >= 0.72, domRatio >= 2.6
            l1a.CivicStratification = 0.25; l1a.CivicMartialEthos = 0.20;
            AddBilateralTradeMemory(l1a, l1b, 50.0);

            // League 2: Piecewise clamp-crossing coupled Threat/Cohesion (cBase + 0.75*T crosses 1.0 inside (0, 20)).
            var l2a = AddNeolithicVillage(w, 4, 14, 10, population: 100, copperWorking: false);
            var l2b = AddNeolithicVillage(w, 5, 16, 10, population: 100, copperWorking: false);
            l2a.CivicStratification = -0.70; l2b.CivicStratification = -0.70;
            AddBilateralTradeMemory(l2a, l2b, 80.0);

            // League 3: Symmetric league whose HegemonicDrift relaxes smoothly back toward 0.
            var l3a = AddNeolithicVillage(w, 6, 22, 10, population: 100, copperWorking: false);
            var l3b = AddNeolithicVillage(w, 7, 24, 10, population: 100, copperWorking: false);
            AddBilateralTradeMemory(l3a, l3b, 60.0);

            var g = PolityEconomy.EnsureGraph(w);
            var pact = new TributePact
            {
                Id = g.NextPolityId++,
                OverlordCamp = ov.Id,
                SubordinateCamp = sub.Id,
                Kind = PactKind.CoercedVassal,
                Form = TributeForm.PortableWealth,
                AnnualBurdenShare = 0.15,
                Loyalty = 0.72,
                PatronCredibility = 0.40,
                FoundedDays = 0,
                LastUpdatedDays = w.Days,
                NonAggressionUntilDays = w.Days + 20000
            };
            g.Pacts.Add(pact);

            var league1 = new Confederacy
            {
                Id = g.NextPolityId++,
                FoundedTurn = 1,
                FoundedDays = 0,
                AnchorCamp = Math.Min(l1a.Id, l1b.Id),
                Members = new List<int> { Math.Min(l1a.Id, l1b.Id), Math.Max(l1a.Id, l1b.Id) },
                Cohesion = 0.45,
                SharedThreatMemory = 0.85,
                HegemonicDrift = 0.10,
                CrisisAidEnabled = true
            };
            var league2 = new Confederacy
            {
                Id = g.NextPolityId++,
                FoundedTurn = 1,
                FoundedDays = 0,
                AnchorCamp = Math.Min(l2a.Id, l2b.Id),
                Members = new List<int> { Math.Min(l2a.Id, l2b.Id), Math.Max(l2a.Id, l2b.Id) },
                Cohesion = 0.60,
                SharedThreatMemory = 0.95,
                HegemonicDrift = 0.0,
                CrisisAidEnabled = true
            };
            var league3 = new Confederacy
            {
                Id = g.NextPolityId++,
                FoundedTurn = 1,
                FoundedDays = 0,
                AnchorCamp = Math.Min(l3a.Id, l3b.Id),
                Members = new List<int> { Math.Min(l3a.Id, l3b.Id), Math.Max(l3a.Id, l3b.Id) },
                Cohesion = 0.65,
                SharedThreatMemory = 0.30,
                HegemonicDrift = 0.45,
                CrisisAidEnabled = true
            };
            g.Confederacies.Add(league1);
            g.Confederacies.Add(league2);
            g.Confederacies.Add(league3);

            double dt = 20.0 / steps;
            for (int i = 0; i < steps; i++)
            {
                w.Turn++;
                w.Days += dt * w.Config.DaysPerYear;
                PolityEconomy.Close(w, null, new TurnRecord { Turn = w.Turn }, dt);
            }
            loyalty = pact.Loyalty;
            threat = league1.SharedThreatMemory;
            cohesion = league1.Cohesion;
            driftRise = league1.HegemonicDrift;
            cohCross = league2.Cohesion;
            driftDecay = league3.HegemonicDrift;
        }

        RunDtTrajectory(1, out double l1, out double t1, out double c1, out double dr1, out double cc1, out double dd1);
        RunDtTrajectory(2, out double l2, out double t2, out double c2, out double dr2, out double cc2, out double dd2);
        RunDtTrajectory(4, out double l4, out double t4, out double c4, out double dr4, out double cc4, out double dd4);

        Check(dr1 > 0.10 && dr1 < 0.95, "dt-invariance fixture advances rising HegemonicDrift inside (0.10, 0.95)");
        Check(dd1 < 0.45 && dd1 > 0.10, "dt-invariance fixture relaxes symmetric HegemonicDrift smoothly");
        Near(l2, l1, "Vassal Loyalty 2x10yr matches 1x20yr", 1e-6);
        Near(l4, l1, "Vassal Loyalty 4x5yr matches 1x20yr", 1e-6);
        Near(t2, t1, "SharedThreatMemory 2x10yr matches 1x20yr", 1e-6);
        Near(t4, t1, "SharedThreatMemory 4x5yr matches 1x20yr", 1e-6);
        Near(c2, c1, "Confederacy Cohesion 2x10yr matches 1x20yr", 1e-6);
        Near(c4, c1, "Confederacy Cohesion 4x5yr matches 1x20yr", 1e-6);
        Near(cc2, cc1, "clamp-crossing Cohesion 2x10yr matches 1x20yr", 1e-6);
        Near(cc4, cc1, "clamp-crossing Cohesion 4x5yr matches 1x20yr", 1e-6);
        Near(dr2, dr1, "rising HegemonicDrift 2x10yr matches 1x20yr", 1e-6);
        Near(dr4, dr1, "rising HegemonicDrift 4x5yr matches 1x20yr", 1e-6);
        Near(dd2, dd1, "relaxing HegemonicDrift 2x10yr matches 1x20yr", 1e-6);
        Near(dd4, dd1, "relaxing HegemonicDrift 4x5yr matches 1x20yr", 1e-6);

        // Part C: Dubious compliance scaling [0.40, 1.0] and quiet secession at Loyalty < 0.25 when projection fades.
        var cfgComp = new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = true } };
        Near(PolityEconomy.ComplianceMultiplier(cfgComp, 0.50), 1.0, "compliance at Loyalty=0.50 is 1.0");
        Near(PolityEconomy.ComplianceMultiplier(cfgComp, 0.375), 0.70, "compliance at Loyalty=0.375 is 0.70");
        Near(PolityEconomy.ComplianceMultiplier(cfgComp, 0.25), 0.40, "compliance at Loyalty=0.25 is 0.40");
        Near(PolityEconomy.ComplianceMultiplier(cfgComp, 0.249), 0.0, "compliance below RebellionThreshold 0.25 is 0.0");

        double ScheduledStapleForLoyalty(double loy)
        {
            var ws = BuildWorld(true, true, true, players: 2, withResources: false);
            var o = AddNeolithicVillage(ws, 0, 5, 6, population: 120);
            var s = AddNeolithicVillage(ws, 1, 7, 6, population: 80);
            var gs = PolityEconomy.EnsureGraph(ws);
            gs.Pacts.Add(new TributePact { Id = gs.NextPolityId++, OverlordCamp = o.Id, SubordinateCamp = s.Id, Kind = PactKind.CoercedVassal, Form = TributeForm.StapleFood, AnnualBurdenShare = 0.15, Loyalty = loy, PatronCredibility = 0.4, FoundedDays = 0, LastUpdatedDays = ws.Days, NonAggressionUntilDays = ws.Days + 7300 });
            var p = PolityEconomy.Plan(ws, Array.Empty<Order>());
            return p.TributeSchedules.Sum(x => x.StapleFoodTarget);
        }
        double fullSched = ScheduledStapleForLoyalty(0.80);
        double dubSched = ScheduledStapleForLoyalty(0.375);
        double rebSched = ScheduledStapleForLoyalty(0.20);
        Check(fullSched > 0, "loyal vassal schedules positive StapleFood");
        Near(dubSched, fullSched * 0.70, "dubious vassal scales scheduled tribute by ComplianceMultiplier=0.70", 1e-6);
        Near(rebSched, 0.0, "rebellious vassal (Loyalty < 0.25) schedules zero voluntary tribute");

        // Quiet secession when Loyalty < 0.25 and overlord projection fades (rhoDeter < 0.35).
        var wSec = BuildWorld(true, true, true, players: 2, width: 24, height: 16, withResources: false);
        var weakOv = AddNeolithicVillage(wSec, 0, 4, 8, population: 40, copperWorking: false);
        var farSub = AddNeolithicVillage(wSec, 1, 12, 8, population: 120, copperWorking: true); // d = 8 overland, far stronger locally
        var gSec = PolityEconomy.EnsureGraph(wSec);
        gSec.Pacts.Add(new TributePact { Id = gSec.NextPolityId++, OverlordCamp = weakOv.Id, SubordinateCamp = farSub.Id, Kind = PactKind.CoercedVassal, Form = TributeForm.PortableWealth, AnnualBurdenShare = 0.24, Loyalty = 0.18, PatronCredibility = 0.2, FoundedDays = 0, LastUpdatedDays = wSec.Days, NonAggressionUntilDays = wSec.Days + 7300 });
        var recSec = new TurnRecord { Turn = wSec.Turn };
        PolityEconomy.Close(wSec, null, recSec, 20.0);
        Check(PolityEconomy.OverlordOf(wSec, farSub.Id) == -1
            && recSec.PolityReports.Any(r => r.Kind == "VassalSeceded" && r.ActorCamp == farSub.Id && r.TargetCamp == weakOv.Id),
            "dubious vassal with Loyalty < 0.25 quietly secedes when overlord deterrence fades");
    }

    // ---- 12. SingleTierHierarchyAndOverlordCollapse ----

    private static void SingleTierHierarchyAndOverlordCollapse()
    {
        var resolver = new TurnResolver(new PhaseExecution(1));

        // Part A: Subjugating Overlord B (both by Submit AND by BackedRaid victory) inherits B's in-range subordinate C directly (A->C, zero A->B->C) and releases out-of-range subordinate cFar.
        foreach (bool viaRaid in new[] { false, true })
        {
            var w = BuildWorld(true, true, true, players: 4, width: 36, withResources: false, physicalDemography: true);
            w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
            var a = AddNeolithicVillage(w, 0, 4, 6, population: 240, copperWorking: true);
            var b = AddNeolithicVillage(w, 1, 6, 6, population: 80, copperWorking: false);
            var c = AddNeolithicVillage(w, 2, 8, 6, population: 50, copperWorking: false);
            var cFar = AddNeolithicVillage(w, 3, 16, 6, population: 50, copperWorking: false); // dist(b, cFar)=10 <= 11, dist(a, cFar)=12 > 11
            foreach (var x in w.Camps) x.EconomyAutomationTurns = 0;
            a.Workforce.Assign(WorkforceRoles.Retinue, 26, a.Population);
            a.Inventory.CopperWeapons = 28;
            b.TributePosture = viaRaid ? TributeResponsePosture.Resist : TributeResponsePosture.NegotiateUpToShare;
            b.NegotiateTributeCap = 0.20;
            Remember(w, a, b, populateIntel: true);
            Remember(w, b, a, populateIntel: true);

            var g = PolityEconomy.EnsureGraph(w);
            g.Pacts.Add(new TributePact
            {
                Id = g.NextPolityId++,
                OverlordCamp = b.Id,
                SubordinateCamp = c.Id,
                Kind = PactKind.CoercedVassal,
                Form = TributeForm.PortableWealth,
                AnnualBurdenShare = 0.12,
                Loyalty = 0.70,
                PatronCredibility = 0.50,
                FoundedDays = 0,
                LastUpdatedDays = w.Days,
                NonAggressionUntilDays = w.Days + 7300
            });
            g.Pacts.Add(new TributePact
            {
                Id = g.NextPolityId++,
                OverlordCamp = b.Id,
                SubordinateCamp = cFar.Id,
                Kind = PactKind.CoercedVassal,
                Form = TributeForm.PortableWealth,
                AnnualBurdenShare = 0.12,
                Loyalty = 0.70,
                PatronCredibility = 0.50,
                FoundedDays = 0,
                LastUpdatedDays = w.Days,
                NonAggressionUntilDays = w.Days + 7300
            });
            Check(PolityEconomy.OverlordOf(w, c.Id) == b.Id && PolityEconomy.OverlordOf(w, cFar.Id) == b.Id,
                "C and cFar start as subordinates of B");

            resolver.Resolve(w, new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { new Order(OrderKind.DemandTribute, a.Id, b.Id, -1, DemandCode(TributeForm.PortableWealth, 0)) }
            });

            Check(PolityEconomy.OverlordOf(w, b.Id) == a.Id,
                "A subjugates B (" + (viaRaid ? "BackedRaid" : "Submit") + ")");
            Check(PolityEconomy.OverlordOf(w, c.Id) == a.Id,
                "subjugating Overlord B inherits in-range subordinate C directly under A (zero A->B->C subinfeudation)");
            Check(PolityEconomy.OverlordOf(w, cFar.Id) == -1,
                "subjugating Overlord B immediately releases out-of-range subordinate cFar");
            PolityEconomy.Validate(w); checks++;
        }

        // Verify PolityEconomy.Validate explicitly rejects a corrupted 2-tier A->B->C chain or subordinate-in-Confederacy.
        var wBad = BuildWorld(true, true, true, players: 3, withResources: false);
        var ba = AddNeolithicVillage(wBad, 0, 4, 6);
        var bb = AddNeolithicVillage(wBad, 1, 6, 6);
        var bc = AddNeolithicVillage(wBad, 2, 8, 6);
        var gBad = PolityEconomy.EnsureGraph(wBad);
        gBad.Pacts.Add(new TributePact { Id = gBad.NextPolityId++, OverlordCamp = ba.Id, SubordinateCamp = bb.Id, Kind = PactKind.CoercedVassal, Form = TributeForm.PortableWealth, AnnualBurdenShare = 0.10, Loyalty = 0.7, PatronCredibility = 0.5, FoundedDays = 0, LastUpdatedDays = wBad.Days });
        gBad.Pacts.Add(new TributePact { Id = gBad.NextPolityId++, OverlordCamp = bb.Id, SubordinateCamp = bc.Id, Kind = PactKind.CoercedVassal, Form = TributeForm.PortableWealth, AnnualBurdenShare = 0.10, Loyalty = 0.7, PatronCredibility = 0.5, FoundedDays = 0, LastUpdatedDays = wBad.Days });
        ExpectThrows<InvalidOperationException>(() => PolityEconomy.Validate(wBad), "Validate rejects 2-tier A->B->C subinfeudation");

        gBad.Pacts.RemoveAt(1);
        var badMems = new List<int> { bb.Id, bc.Id }; badMems.Sort();
        gBad.Confederacies.Add(new Confederacy { Id = gBad.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = badMems[0], Members = badMems, Cohesion = 0.7 });
        ExpectThrows<InvalidOperationException>(() => PolityEconomy.Validate(wBad), "Validate rejects subordinate belonging to a Confederacy");

        // Part B: Camp extinction and out-of-range move cleanly prune pacts and Confederacy seats (and reassign AnchorCamp).
        var wPrune = BuildWorld(true, true, true, players: 9, width: 32, height: 16, withResources: false);
        var deadOv = AddNeolithicVillage(wPrune, 0, 4, 4);
        var orphanSub = AddNeolithicVillage(wPrune, 1, 6, 4);
        var farOv = AddNeolithicVillage(wPrune, 2, 4, 12);
        var movedSub = AddNeolithicVillage(wPrune, 3, 20, 12); // d = 16 > WealthRange
        var deadC2 = AddNeolithicVillage(wPrune, 4, 12, 4);
        var survC2 = AddNeolithicVillage(wPrune, 5, 14, 4);
        var deadAnchor = AddNeolithicVillage(wPrune, 6, 20, 4);
        var survM2 = AddNeolithicVillage(wPrune, 7, 22, 4);
        var survM3 = AddNeolithicVillage(wPrune, 8, 24, 4);

        var gP = PolityEconomy.EnsureGraph(wPrune);
        gP.Pacts.Add(new TributePact { Id = gP.NextPolityId++, OverlordCamp = deadOv.Id, SubordinateCamp = orphanSub.Id, Kind = PactKind.CoercedVassal, Form = TributeForm.PortableWealth, AnnualBurdenShare = 0.12, Loyalty = 0.7, PatronCredibility = 0.5, FoundedDays = 0, LastUpdatedDays = wPrune.Days });
        gP.Pacts.Add(new TributePact { Id = gP.NextPolityId++, OverlordCamp = farOv.Id, SubordinateCamp = movedSub.Id, Kind = PactKind.PatronClient, Form = TributeForm.PortableWealth, AnnualBurdenShare = 0.08, Loyalty = 0.8, PatronCredibility = 0.8, FoundedDays = 0, LastUpdatedDays = wPrune.Days });
        var m2 = new List<int> { deadC2.Id, survC2.Id }; m2.Sort();
        gP.Confederacies.Add(new Confederacy { Id = gP.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = m2[0], Members = m2, Cohesion = 0.7 });
        var m3 = new List<int> { deadAnchor.Id, survM2.Id, survM3.Id }; m3.Sort();
        var league3 = new Confederacy { Id = gP.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = deadAnchor.Id, Members = m3, Cohesion = 0.85, SharedThreatMemory = 0.5 };
        gP.Confederacies.Add(league3);

        deadOv.Population = 0;
        deadC2.Population = 0;
        deadAnchor.Population = 0;
        var recP = new TurnRecord { Turn = wPrune.Turn };
        PolityEconomy.Close(wPrune, null, recP, 20.0);
        PolityEconomy.Validate(wPrune); checks++;

        Check(PolityEconomy.OverlordOf(wPrune, orphanSub.Id) == -1, "overlord extinction releases subordinate");
        Check(PolityEconomy.OverlordOf(wPrune, movedSub.Id) == -1
            && recP.PolityReports.Any(r => r.Kind == "PactOutOfRange" && r.ActorCamp == movedSub.Id),
            "out-of-range subordinate cleanly terminates pact with PactOutOfRange");
        Check(PolityEconomy.ConfederacyOf(wPrune, survC2.Id) == null, "2-member league dissolves when one member dies");
        Check(PolityEconomy.ConfederacyOf(wPrune, survM2.Id) == league3 && league3.Members.Count == 2
            && league3.AnchorCamp == Math.Min(survM2.Id, survM3.Id),
            "3-member league prunes dead anchor and reassigns AnchorCamp cleanly");

        // Part C: Fission.Found daughters start politically independent (no inherited pact/league/posture).
        var wFis = BuildWorld(true, true, true, players: 2, withResources: true, physicalDemography: false);
        wFis.Config.FissionEnabled = true;
        wFis.Config.FissionHousingRelief = 1;
        wFis.Config.FissionDaughterMargin = 1;
        wFis.Config.FissionRadius = 3;
        wFis.Config.FissionGainThreshold = wFis.Config.FissionGainDiscourage = wFis.Config.FissionGainEncourage = 0;
        var ovF = AddNeolithicVillage(wFis, 0, 5, 8, population: 120);
        var parF = AddNeolithicVillage(wFis, 1, 8, 8, population: 100);
        parF.TributePosture = TributeResponsePosture.Resist;
        parF.RequireMutualPolityConsent = true;
        parF.NegotiateTributeCap = 0.22;
        wFis.Tiles[parF.Tile].CultivationOperator = parF.Id;
        wFis.Tiles[parF.Tile].CultivationCapital = 0.1;
        wFis.Tiles[parF.Tile].CultivationOperatingFraction = 1.0;
        var gFis = PolityEconomy.EnsureGraph(wFis);
        gFis.Pacts.Add(new TributePact { Id = gFis.NextPolityId++, OverlordCamp = ovF.Id, SubordinateCamp = parF.Id, Kind = PactKind.CoercedVassal, Form = TributeForm.StapleFood, AnnualBurdenShare = 0.15, Loyalty = 0.7, PatronCredibility = 0.4, FoundedDays = 0, LastUpdatedDays = wFis.Days });
        var parMem = ContactKnowledge.MemoryOf(wFis, parF.People);
        foreach (int t in wFis.Map.Radius(parF.Tile, 4)) parMem.Explored.Add(t);
        var fRec = new TurnRecord { Turn = wFis.Turn };
        fRec.Demographics.Add(new DemographicReport { Camp = ovF.Id, StartingPopulation = ovF.Population, EndingPopulation = ovF.Population });
        fRec.Demographics.Add(new DemographicReport { Camp = parF.Id, StartingPopulation = parF.Population, EndingPopulation = parF.Population });
        Fission.Resolve(wFis, fRec, new PhaseExecution(1), new ResolutionMetrics());

        Check(wFis.Camps.Count == 3 && fRec.Fissions.Count == 1, "fission spawns daughter camp");
        int ovFId = ovF.Id;
        int parFId = parF.Id;
        var daughter = wFis.Camps.Single(x => x.Id != ovFId && x.Id != parFId);
        Check(PolityEconomy.OverlordOf(wFis, daughter.Id) == -1
            && PolityEconomy.ConfederacyOf(wFis, daughter.Id) == null
            && PolityEconomy.SubordinateCount(wFis, daughter.Id) == 0,
            "Fission daughter starts politically independent");
        Check(daughter.TributePosture == TributeResponsePosture.Auto
            && !daughter.RequireMutualPolityConsent
            && Math.Abs(daughter.NegotiateTributeCap - 0.15) < 1e-9,
            "Fission daughter initializes clean default posture/cap without cloning parent's");
        Check(PolityEconomy.OverlordOf(wFis, parF.Id) == ovF.Id && parF.TributePosture == TributeResponsePosture.Resist,
            "parent retains its own pact and standing posture");
        PolityEconomy.Validate(wFis); checks++;
    }

    // ---- 13. UnifiedPlayerZeroAiRlAgencyAndFogSafety ----

    private static void UnifiedPlayerZeroAiRlAgencyAndFogSafety()
    {
        var w = BuildWorld(true, true, true, players: 4, width: 28, height: 16, withResources: false, physicalDemography: true);
        var p0 = AddNeolithicVillage(w, 0, 6, 8, population: 150, copperWorking: true);
        var p1 = AddNeolithicVillage(w, 1, 9, 8, population: 95, copperWorking: true);  // d=3 fogged independent neighbor (<= StapleRange 3)
        var p2 = AddNeolithicVillage(w, 2, 4, 8, population: 70, copperWorking: false); // d=2 subordinate of p0
        var p3 = AddNeolithicVillage(w, 3, 20, 8, population: 90, copperWorking: false); // distant uncontacted camp

        p0.Workforce.Assign(WorkforceRoles.Retinue, 16, p0.Population);
        p0.Inventory.CopperWeapons = 18;
        p1.Workforce.Assign(WorkforceRoles.Retinue, 10, p1.Population);
        p1.Inventory.CopperWeapons = 10;

        var g = PolityEconomy.EnsureGraph(w);
        var pact02 = new TributePact
        {
            Id = g.NextPolityId++,
            OverlordCamp = p0.Id,
            SubordinateCamp = p2.Id,
            Kind = PactKind.CoercedVassal,
            Form = TributeForm.StapleFood,
            AnnualBurdenShare = 0.15,
            Loyalty = 0.60, // LoyaltyBand = 2 (Wavering: [0.50, 0.70))
            PatronCredibility = 0.45,
            FoundedDays = 0,
            LastUpdatedDays = w.Days,
            NonAggressionUntilDays = w.Days + 7300
        };
        g.Pacts.Add(pact02);

        Remember(w, p0, p1, populateIntel: true);
        Remember(w, p0, p2, populateIntel: true);
        Remember(w, p1, p0, populateIntel: true);
        Remember(w, p2, p0, populateIntel: true);

        // Part A: Build vs BuildForValidation parity, EntityActionMask parity, and unified Player 0 / AI / RL order rules.
        var idx = new PlanningIndex(w);
        var builder = new AgentObservationBuilder();
        var obs0Full = builder.Build(w, 0, idx);
        var obs0Val = builder.BuildForValidation(w, 0, idx);
        var obs1Full = builder.Build(w, 1, idx);
        var obs1Val = builder.BuildForValidation(w, 1, idx);

        Check(AgentObservation.SchemaVersion == 32 && obs0Full.PolitiesEnabled && obs0Val.PolitiesEnabled,
            "PolitiesEnabled true with SchemaVersion == 32");
        Check(obs0Val.KnownSettlements.Count == 0 && obs1Val.KnownSettlements.Count == 0,
            "BuildForValidation keeps KnownSettlements strictly empty with PolitiesEnabled=true");

        var s0Full = obs0Full.Settlements[0];
        var s0Val = obs0Val.Settlements[0];
        Check(s0Full.PolityConfederacyTargets.SequenceEqual(s0Val.PolityConfederacyTargets)
            && s0Full.PolityPatronageTargets.SequenceEqual(s0Val.PolityPatronageTargets)
            && s0Full.ActiveTruceCamps.SequenceEqual(s0Val.ActiveTruceCamps)
            && s0Full.PolityTributeTargets.Length == s0Val.PolityTributeTargets.Length
            && s0Full.CanProjectCoercion == s0Val.CanProjectCoercion
            && s0Full.OverlordCamp == s0Val.OverlordCamp
            && s0Full.Subordinates.Length == s0Val.Subordinates.Length,
            "Build and BuildForValidation expose identical pre-validated polity target & summary fields");

        var mask0 = LegalActions.Build(obs0Full).Single(m => m.Entity == p0.Id);
        var mask1 = LegalActions.Build(obs1Full).Single(m => m.Entity == p1.Id);

        var testOrders0 = new[]
        {
            // Valid Slice C orders across all 5 OrderKinds
            new Order(OrderKind.TributePosture, p0.Id, target: (int)TributeResponsePosture.NegotiateUpToShare, destination: -1, population: 1),
            new Order(OrderKind.ProposeConfederacy, p0.Id, target: p1.Id, destination: -1, population: 1),
            new Order(OrderKind.ProposePatronage, p0.Id, target: p1.Id, destination: -1, population: 0),
            new Order(OrderKind.ProposePatronage, p0.Id, target: p1.Id, destination: -1, population: 1),
            new Order(OrderKind.DemandTribute, p0.Id, target: p1.Id, destination: -1, population: DemandCode(TributeForm.StapleFood, 1)),
            new Order(OrderKind.RenegotiateOrSecede, p0.Id, target: p2.Id, destination: -1, population: 0),
            new Order(OrderKind.RenegotiateOrSecede, p0.Id, target: p2.Id, destination: -1, population: 1),
            new Order(OrderKind.RenegotiateOrSecede, p0.Id, target: p2.Id, destination: -1, population: 2),
            // Invalid orders (bad Destination != -1, bad option codes, unknown target p3, illegal RequestClient while holding subordinate)
            new Order(OrderKind.TributePosture, p0.Id, target: 9, destination: -1, population: 0),
            new Order(OrderKind.TributePosture, p0.Id, target: 1, destination: p0.Tile, population: 0),
            new Order(OrderKind.TributePosture, p0.Id, target: 1, destination: -1, population: 2),
            new Order(OrderKind.ProposeConfederacy, p0.Id, target: p3.Id, destination: -1, population: 1),
            new Order(OrderKind.ProposeConfederacy, p0.Id, target: p1.Id, destination: p0.Tile, population: 1),
            new Order(OrderKind.ProposePatronage, p0.Id, target: p1.Id, destination: -1, population: 2), // p0 has subordinate -> cannot request client
            new Order(OrderKind.ProposePatronage, p0.Id, target: p1.Id, destination: p0.Tile, population: 0),
            new Order(OrderKind.DemandTribute, p0.Id, target: p1.Id, destination: -1, population: 15),
            new Order(OrderKind.DemandTribute, p0.Id, target: p1.Id, destination: p0.Tile, population: 0),
            new Order(OrderKind.DemandTribute, p0.Id, target: p3.Id, destination: -1, population: 0),
            new Order(OrderKind.RenegotiateOrSecede, p0.Id, target: p1.Id, destination: -1, population: 0), // not pact partner
            new Order(OrderKind.RenegotiateOrSecede, p0.Id, target: p2.Id, destination: p0.Tile, population: 0),
            new Order(OrderKind.RenegotiateOrSecede, p0.Id, target: p2.Id, destination: -1, population: 3)
        };

        for (int i = 0; i < testOrders0.Length; i++)
        {
            var ord = testOrders0[i];
            bool okFull = OrderRules.Validate(obs0Full, ord) == null;
            bool okVal = OrderRules.Validate(obs0Val, ord) == null;
            bool expectedValid = i < 8;
            Check(okFull == expectedValid && okVal == expectedValid,
                "OrderRules.Validate verdict for case " + i + " (" + ord + ") matches contract on full and validation views");
            Check(mask0.Allows(ord) == okFull,
                "EntityActionMask.Allows matches OrderRules.Validate for " + ord);
        }

        // Player 1 (AI) gets identical unified contract (including RequestClient mode 2 since p1 has zero subordinates).
        var aiReqClient = new Order(OrderKind.ProposePatronage, p1.Id, target: p0.Id, destination: -1, population: 2);
        Check(OrderRules.Validate(obs1Full, aiReqClient) == null
            && OrderRules.Validate(obs1Val, aiReqClient) == null
            && mask1.Allows(aiReqClient),
            "AI Player 1 shares identical unified validation and LegalActions mask");

        // RL JSON DTO serialization roundtrip & schema safety reflection check.
        string json0 = ObservationContract.Serialize(obs0Full, p0.Mandate);
        var dto0 = ObservationContract.Deserialize(json0);
        Check(dto0.Schema == 32 && dto0.PolitiesEnabled
            && dto0.StapleOverlandRange == 3 && dto0.CorveeOverlandRange == 2 && dto0.WealthOverlandRange == 11,
            "ObservationDto roundtrips Slice C flags and range scalars under Schema 32");
        var ds0 = dto0.Settlements.Single(s => s.Id == p0.Id);
        Check(ds0.Subordinates != null && ds0.Subordinates.Length == 1
            && ds0.Subordinates[0].Camp == p2.Id && ds0.Subordinates[0].LoyaltyBand == 2,
            "Overlord DTO exposes subordinate with coarse LoyaltyBand == 2");

        var subDtoFields = typeof(ObservedSubordinateDto).GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => f.Name).ToArray();
        foreach (string forbidden in new[] { "Loyalty", "Food", "PlantFood", "CopperIngots", "CopperWeapons", "Population", "RetinuePopulation" })
            Check(!subDtoFields.Contains(forbidden), "ObservedSubordinateDto never exposes private field " + forbidden);

        // Part B: Fog-of-war & privacy bit-exactness — mutating foreign private food/stocks/exact loyalty inside band 2 leaks ZERO bytes!
        string jsonBefore = ObservationContract.Serialize(builder.Build(w, 0), p0.Mandate);
        pact02.Loyalty = 0.51; // still LoyaltyBand 2 ([0.50, 0.70))
        p2.PlantFood = 99999;
        p2.Inventory.CopperIngots = 88;
        p2.Inventory.Cloth = 777;
        p1.PlantFood = 88888;
        p1.Inventory.CopperWeapons = 55;
        p1.TributePosture = TributeResponsePosture.Exit;
        p3.PlantFood = 77777;
        // Third-party PolityReport (between p1 and p3) must NOT leak into Player 0's PolityReports!
        w.History.Add(new TurnRecord
        {
            Turn = w.Turn - 1,
            PolityReports = new List<PolityReport>
            {
                new PolityReport { Turn = w.Turn - 1, Kind = "CoercionSubmitted", ActorCamp = p3.Id, TargetCamp = p1.Id }
            }
        });
        string jsonAfter = ObservationContract.Serialize(builder.Build(w, 0), p0.Mandate);
        Check(jsonBefore == jsonAfter,
            "mutating foreign private food/stocks, subordinate exact loyalty within same LoyaltyBand, and third-party reports leaks ZERO bytes into Player 0 observation");

        // Crossing LoyaltyBand boundary (0.51 -> 0.40 -> band 1) updates coarse LoyaltyBand cleanly.
        pact02.Loyalty = 0.40;
        var dtoBand1 = ObservationContract.Deserialize(ObservationContract.Serialize(builder.Build(w, 0), p0.Mandate));
        Check(dtoBand1.Settlements.Single(s => s.Id == p0.Id).Subordinates[0].LoyaltyBand == 1,
            "crossing LoyaltyBand threshold updates coarse LoyaltyBand to 1 (Dubious)");

        // Dated ContactKnowledge polity intel stays frozen when unrefreshed and updates on ContactKnowledge.RecordTrade!
        var k01 = p0.People.Memory.Find(p1.Id);
        Check(k01.ObservedOverlordCamp == 0 && k01.ObservedConfederacySizeBand == 0, "p1 starts independent in p0's dated contact");
        var confMems = new List<int> { p1.Id, p3.Id }; confMems.Sort();
        g.Confederacies.Add(new Confederacy { Id = g.NextPolityId++, FoundedTurn = w.Turn, FoundedDays = w.Days, AnchorCamp = confMems[0], Members = confMems, Cohesion = 0.8 });
        Check(p0.People.Memory.Find(p1.Id).ObservedConfederacySizeBand == 0,
            "unrefreshed foreign contact stays frozen without peeking at live Confederacy formation");
        w.Turn++;
        ContactKnowledge.RecordTrade(w, p0.People, p1);
        Check(p0.People.Memory.Find(p1.Id).ObservedConfederacySizeBand == 1 && p0.People.Memory.Find(p1.Id).PolityId > 0,
            "ContactKnowledge.RecordTrade refreshes dated ObservedConfederacySizeBand and PolityId");

        // Part C: Player-ID relabeling invariance of HeuristicTribePolicy decisions!
        WorldState MakeRelabelWorld(int[] playerPerm)
        {
            var wr = BuildWorld(true, true, true, players: 3, width: 24, height: 16, withResources: false, physicalDemography: true);
            var ca = AddNeolithicVillage(wr, playerPerm[0], 6, 8, population: 170, copperWorking: true);
            var cb = AddNeolithicVillage(wr, playerPerm[1], 8, 8, population: 60, copperWorking: false);
            var cc = AddNeolithicVillage(wr, playerPerm[2], 11, 8, population: 95, copperWorking: true);
            ca.People.PolicySeed = 1001;
            cb.People.PolicySeed = 2002;
            cc.People.PolicySeed = 3003;
            ca.Workforce.Assign(WorkforceRoles.Retinue, 18, ca.Population);
            ca.Inventory.CopperWeapons = 20;
            ca.CivicStratification = 0.60; ca.CivicMartialEthos = 0.60; ca.PredatorReputation = 0.75;
            cb.LastCircumscription = 0.80; cb.CivicMartialEthos = -0.10;
            cc.CivicStratification = -0.50; cc.CivicMartialEthos = -0.35; cc.PatronReputation = 0.80; cc.Inventory.CopperIngots = 18;
            Remember(wr, ca, cb, populateIntel: true);
            Remember(wr, cb, ca, populateIntel: true);
            Remember(wr, cb, cc, populateIntel: true);
            Remember(wr, cc, cb, populateIntel: true);
            return wr;
        }
        var wPermA = MakeRelabelWorld(new[] { 0, 1, 2 });
        var wPermB = MakeRelabelWorld(new[] { 2, 0, 1 });
        var policy = new HeuristicTribePolicy();
        for (int idxCamp = 0; idxCamp < 3; idxCamp++)
        {
            var cA = wPermA.Camps[idxCamp];
            var cB = wPermB.Camps[idxCamp];
            var decA = policy.Decide(builder.Build(wPermA, cA.Player), cA.Mandate);
            var decB = policy.Decide(builder.Build(wPermB, cB.Player), cB.Mandate);
            Check(decA.Orders.Select(o => o.ToString()).SequenceEqual(decB.Orders.Select(o => o.ToString())),
                "player-ID relabeling produces bit-identical AI decisions for camp index " + idxCamp);
        }
    }

    // ---- 14. BroadSpectrumAiCoexistence ----

    private static void BroadSpectrumAiCoexistence()
    {
        var w = BuildWorld(true, true, true, players: 6, width: 32, height: 18, withResources: true, trade: true, physicalDemography: true, civic: true);
        w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;

        // 6-settlement regional fixture exercising all 5 historical archetypes simultaneously:
        // 0: mobileCamp (uncircumscribed low-capital mobile camp near warlord -> Exit posture)
        // 1 & 2: peerA, peerB (Egalitarian+Warlike P < 0, M > 0 peers under shared warlord threat -> Confederacy)
        // 3: isolatedVillage (circumscribed weak village -> NegotiateUpToShare / RequestClient from tradeHub)
        // 4: warlord (Stratified+Martial P > 0, M > 0 dominant center -> legal DemandTribute, never bundled with LaunchRaid)
        // 5: tradeHub (Peaceful low-M copper/trade hub -> ProposePatronage, ZERO DemandTribute / aggressive LaunchRaid)
        var mobileCamp = AddNeolithicVillage(w, 0, 9, 8, population: 45, copperWorking: false);
        var peerA = AddNeolithicVillage(w, 1, 14, 5, population: 95, copperWorking: true);
        var peerB = AddNeolithicVillage(w, 2, 16, 5, population: 95, copperWorking: true);
        var isolatedVillage = AddNeolithicVillage(w, 3, 16, 8, population: 55, copperWorking: false);
        var warlord = AddNeolithicVillage(w, 4, 12, 8, population: 185, copperWorking: true);
        var tradeHub = AddNeolithicVillage(w, 5, 18, 8, population: 145, copperWorking: true);

        foreach (var c in w.Camps)
        {
            c.PlantFood = 60000;
            foreach (int t in w.Map.Radius(c.Tile, 1)) { w.Resources.Stone[t] = 350; w.Resources.Clay[t] = 350; w.Resources.Wood[t] = 700; }
        }

        // Configure mobileCamp
        mobileCamp.IsVillage = false;
        int mobId = mobileCamp.Id;
        w.FixedHousing.RemoveAll(f => f.CampId == mobId);
        w.HousingIndex = null;
        mobileCamp.Inventory.LightHousingUnits = 14;
        mobileCamp.LastCircumscription = 0.0;
        mobileCamp.CivicStratification = -0.25;
        mobileCamp.CivicMartialEthos = 0.0;

        // Configure Egalitarian+Warlike peers
        peerB.People.ParentSociety = peerA.People.Id;
        peerB.People.KinAffinity = 0.80;
        foreach (var p in new[] { peerA, peerB })
        {
            p.Workforce.Assign(WorkforceRoles.Retinue, 6, p.Population);
            p.Inventory.CopperWeapons = 6;
            p.CivicStratification = -0.60;
            p.CivicMartialEthos = 0.45;
            p.PredatorReputation = 0.0;
        }
        AddBilateralTradeMemory(peerA, peerB, 45.0);

        // Configure isolated circumscribed village
        isolatedVillage.LastCircumscription = 0.80;
        isolatedVillage.CivicStratification = 0.10;
        isolatedVillage.CivicMartialEthos = -0.15;

        // Configure dominant Stratified+Martial warlord
        warlord.Workforce.Assign(WorkforceRoles.Retinue, 22, warlord.Population);
        warlord.Inventory.CopperWeapons = 24;
        warlord.CivicStratification = 0.65;
        warlord.CivicMartialEthos = 0.65;
        warlord.PredatorReputation = 0.80;
        warlord.FoodNeedsMetRatio = 1.0;

        // Configure peaceful low-M copper/trade hub
        tradeHub.Workforce.Assign(WorkforceRoles.Retinue, 14, tradeHub.Population);
        tradeHub.Inventory.CopperWeapons = 16;
        tradeHub.Inventory.CopperIngots = 24;
        tradeHub.CivicStratification = 0.05;
        tradeHub.CivicMartialEthos = -0.45;
        tradeHub.PatronReputation = 0.85;
        tradeHub.PredatorReputation = 0.0;
        AddBilateralTradeMemory(tradeHub, isolatedVillage, 40.0);
        w.History.Add(new TurnRecord
        {
            Turn = w.Turn - 1,
            Trades = new List<TradeRecord>
            {
                new TradeRecord { Turn = w.Turn - 1, Requester = tradeHub.Id, Responder = isolatedVillage.Id, Want = TradeGood.Cloth, Give = TradeGood.CopperIngots, WantQuantity = 10, GiveQuantity = 2, Delivered = 1 }
            }
        });

        // Wire realistic regional contacts (warlord targets mobileCamp at d=3; isolatedVillage sees warlord threat at d=4 & seeks tradeHub at d=2)
        Remember(w, mobileCamp, warlord, populateIntel: true);
        Remember(w, peerA, peerB, populateIntel: true);
        Remember(w, peerB, peerA, populateIntel: true);
        Remember(w, peerA, warlord, populateIntel: true);
        Remember(w, peerB, warlord, populateIntel: true);
        Remember(w, isolatedVillage, warlord, populateIntel: true);
        Remember(w, isolatedVillage, tradeHub, populateIntel: true);
        Remember(w, tradeHub, isolatedVillage, populateIntel: true);
        Remember(w, warlord, mobileCamp, populateIntel: true);

        var builder = new AgentObservationBuilder();
        var policy = new HeuristicTribePolicy();
        var index = new PlanningIndex(w);
        var turnOrders = new Dictionary<int, List<Order>>();

        foreach (var c in w.Camps.OrderBy(x => x.Player))
        {
            var obs = builder.Build(w, c.Player, index);
            var dec = policy.Decide(obs, c.Mandate);
            turnOrders[c.Player] = dec.Orders;
            Check(dec.Orders.All(o => OrderRules.Validate(obs, o) == null),
                "AI camp " + c.Id + " (player " + c.Player + ") emits 100% legal orders");
            int dipCount = dec.Orders.Count(o => IsDiplomaticOrderKind(o.Kind));
            bool hasRaid = dec.Orders.Any(o => o.Kind == OrderKind.LaunchRaid);
            Check(dipCount <= 1 && !(dipCount > 0 && hasRaid),
                "AI camp " + c.Id + " respects max-1 diplomatic order and mutual exclusivity with LaunchRaid");
        }

        // Verify all 5 archetypes simultaneously on Turn 0 decisions!
        Check(turnOrders[mobileCamp.Player].Any(o => o.Kind == OrderKind.TributePosture && o.Target == (int)TributeResponsePosture.Exit),
            "Archetype 1: uncircumscribed low-capital mobile camp sets TributePosture.Exit under acute threat");
        Check(turnOrders[peerA.Player].Any(o => o.Kind == OrderKind.ProposeConfederacy && o.Target == peerB.Id)
            || turnOrders[peerB.Player].Any(o => o.Kind == OrderKind.ProposeConfederacy && o.Target == peerA.Id),
            "Archetype 2: Egalitarian+Warlike peers propose Confederacy under shared predator threat");
        Check(turnOrders[isolatedVillage.Player].Any(o => o.Kind == OrderKind.TributePosture && o.Target == (int)TributeResponsePosture.NegotiateUpToShare)
            || turnOrders[isolatedVillage.Player].Any(o => o.Kind == OrderKind.ProposePatronage && o.Target == tradeHub.Id && o.Population == 2),
            "Archetype 3: isolated circumscribed village seeks reliable patron or sets pragmatic NegotiateUpToShare");
        var warlordDemand = turnOrders[warlord.Player].FirstOrDefault(o => o.Kind == OrderKind.DemandTribute);
        Check(warlordDemand != null, "Archetype 4: dominant Stratified+Martial warlord issues DemandTribute");
        var warlordTgt = w.Camps.Single(c => c.Id == warlordDemand.Target);
        int warlordForm = warlordDemand.Population / 3;
        Check((PolityEconomy.AllowedTributeFormMask(w, warlord, warlordTgt) & (1 << warlordForm)) != 0,
            "Archetype 4: warlord selects distance-appropriate TributeForm from AllowedFormMask");
        Check(!turnOrders[tradeHub.Player].Any(o => o.Kind == OrderKind.DemandTribute || o.Kind == OrderKind.LaunchRaid),
            "Archetype 5: peaceful low-M copper/trade hub emits ZERO coercion or aggressive raids");
        Check(turnOrders[tradeHub.Player].Any(o => o.Kind == OrderKind.ProposePatronage && o.Target == isolatedVillage.Id && (o.Population == 0 || o.Population == 1)),
            "Archetype 5: peaceful low-M copper/trade hub offers voluntary Patronage to weaker trade partner");

        // Resolve 2 full turns with HeuristicTribePolicy driving all 6 camps: mobile exits, leagues & patron pacts form and coexist stably!
        int mobTile0 = mobileCamp.Tile;
        int mobDist0 = w.Map.Distance(mobTile0, warlord.Tile);
        var resolver = new TurnResolver(new PhaseExecution(1));
        resolver.Resolve(w, turnOrders);
        Check(mobileCamp.Tile != mobTile0 && w.Map.Distance(mobileCamp.Tile, warlord.Tile) > mobDist0,
            "mobile camp executes authoritative Exit move away from warlord's DemandTribute");
        Check(PolityEconomy.AreConfederates(w, peerA.Id, peerB.Id),
            "Egalitarian+Warlike peers establish live Confederacy after turn resolution");
        Check(PolityEconomy.OverlordOf(w, isolatedVillage.Id) == tradeHub.Id
            && PolityEconomy.OverlordPactOf(w, isolatedVillage.Id).Kind == PactKind.PatronClient,
            "peaceful trade hub and isolated village establish live PatronClient pact");
        PolityEconomy.Validate(w); checks++;

        // Second AI turn: confirm legal orders, zero crashes, and peaceful trade hub stays healthy without coercion.
        var idx2 = new PlanningIndex(w);
        var orders2 = new Dictionary<int, List<Order>>();
        foreach (var c in w.Camps.Where(x => x.Population > 0).OrderBy(x => x.Player).GroupBy(x => x.Player).Select(g => g.First()))
        {
            var obs2 = builder.Build(w, c.Player, idx2);
            var dec2 = policy.Decide(obs2, c.Mandate);
            Check(dec2.Orders.All(o => OrderRules.Validate(obs2, o) == null), "turn 2 AI orders remain 100% legal");
            orders2[c.Player] = dec2.Orders;
        }
        Check(!orders2[tradeHub.Player].Any(o => o.Kind == OrderKind.DemandTribute),
            "peaceful trade hub continues avoiding coercion on turn 2");
        resolver.Resolve(w, orders2);
        Check(tradeHub.Population > 100 && peerA.Population > 50 && peerB.Population > 50,
            "peaceful trade hub and egalitarian Confederacy endure competitively alongside warlord");
        PolityEconomy.Validate(w); checks++;
    }

    // ---- 15. SaveCodecRoundtripAndParallelDeterminism ----

    private static void SaveCodecRoundtripAndParallelDeterminism()
    {
        var baseWorld = BuildWorld(true, true, true, players: 6, width: 28, height: 16,
            withResources: true, expeditions: true, trade: true, physicalDemography: true, civic: true);
        baseWorld.Config.SmoothCalendar = new SmoothCalendarSettings { Started = true, EpochDays = baseWorld.Days };
        baseWorld.Config.TurnDays = SmoothCalendar.ExpectedDays(baseWorld);
        baseWorld.Config.FissionEnabled = true;
        baseWorld.Config.ImmigrationEnabled = true;

        var c0 = AddNeolithicVillage(baseWorld, 0, 4, 6, population: 150, copperWorking: true, husbandry: true);
        var c1 = AddNeolithicVillage(baseWorld, 1, 6, 6, population: 80, copperWorking: true, husbandry: true);
        var c2 = AddNeolithicVillage(baseWorld, 2, 10, 6, population: 95, copperWorking: true);
        var c3 = AddNeolithicVillage(baseWorld, 3, 12, 6, population: 95, copperWorking: false);
        var c4 = AddNeolithicVillage(baseWorld, 4, 16, 6, population: 130, copperWorking: true);
        var c5 = AddNeolithicVillage(baseWorld, 5, 18, 6, population: 75, copperWorking: false);

        foreach (var c in baseWorld.Camps)
        {
            c.PlantFood = 55000;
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

        c0.Workforce.Assign(WorkforceRoles.Retinue, 16, c0.Population);
        c0.Inventory.CopperWeapons = 18;
        c0.Inventory.CopperIngots = 25;
        c0.TributePosture = TributeResponsePosture.Resist;
        c1.TributePosture = TributeResponsePosture.NegotiateUpToShare;
        c1.NegotiateTributeCap = 0.18;
        c2.TributePosture = TributeResponsePosture.CallConfederacy;
        c3.RequireMutualPolityConsent = true;
        c4.Inventory.CopperIngots = 20;
        c5.TributePosture = TributeResponsePosture.Exit;

        var g = PolityEconomy.EnsureGraph(baseWorld);
        var confMems = new List<int> { c2.Id, c3.Id }; confMems.Sort();
        g.Confederacies.Add(new Confederacy
        {
            Id = g.NextPolityId++,
            FoundedTurn = 2,
            FoundedDays = 1000,
            AnchorCamp = confMems[0],
            Members = confMems,
            Cohesion = 0.72,
            SharedThreatMemory = 0.45,
            HegemonicDrift = 0.18,
            CrisisAidEnabled = true
        });
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++,
            OverlordCamp = c0.Id,
            SubordinateCamp = c1.Id,
            Kind = PactKind.CoercedVassal,
            Form = TributeForm.StapleFood,
            AnnualBurdenShare = 0.15,
            Loyalty = 0.62,
            PatronCredibility = 0.45,
            FoundedDays = 1000,
            LastUpdatedDays = baseWorld.Days,
            NonAggressionUntilDays = baseWorld.Days + 7300
        });
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++,
            OverlordCamp = c4.Id,
            SubordinateCamp = c5.Id,
            Kind = PactKind.PatronClient,
            Form = TributeForm.PortableWealth,
            AnnualBurdenShare = 0.08,
            Loyalty = 0.82,
            PatronCredibility = 0.80,
            FoundedDays = 1000,
            LastUpdatedDays = baseWorld.Days,
            NonAggressionUntilDays = baseWorld.Days + 7300,
            DefensiveLevyOwed = true,
            FamineReliefPromised = true,
            WealthPatronageActive = true
        });
        g.Truces.Add(new DiplomaticTruce
        {
            CampA = Math.Min(c0.Id, c2.Id),
            CampB = Math.Max(c0.Id, c2.Id),
            EndDays = baseWorld.Days + 7300,
            Reason = "RepelledRaid"
        });
        g.Offers.Add(new PolityOffer
        {
            FromCamp = c3.Id,
            ToCamp = c4.Id,
            Kind = PolityOfferKind.ConfederacyInvite,
            Flag = true,
            CreatedTurn = baseWorld.Turn,
            ExpiresDays = baseWorld.Days + 7300
        });

        foreach (var a in baseWorld.Camps)
        {
            foreach (var b in baseWorld.Camps)
            {
                if (a == b) continue;
                var k = Remember(baseWorld, a, b, populateIntel: true);
                if (a == c0 && b == c1) k.Source = ContactSource.Diplomacy;
            }
        }
        baseWorld.MaterialIndex = null;
        baseWorld.TradeCorridors = null;

        // Part A: SaveCodec roundtrip preserves exact Fingerprint and every Slice C authoritative field.
        string fp0 = SaveCodec.Fingerprint(baseWorld);
        byte[] snapshot = SaveCodec.Save(baseWorld);
        var loaded = SaveCodec.Load(snapshot);
        Check(SaveCodec.Fingerprint(loaded) == fp0, "SaveCodec roundtrip preserves exact Fingerprint with full Slice C polity graph");
        PolityEconomy.Validate(loaded); checks++;

        Check(loaded.Polities != null && loaded.Polities.NextPolityId == baseWorld.Polities.NextPolityId
            && loaded.Polities.Confederacies.Count == 1
            && loaded.Polities.Pacts.Count == 2
            && loaded.Polities.Truces.Count == 1
            && loaded.Polities.Offers.Count == 1,
            "SaveCodec preserves Confederacies, Pacts, Truces, Offers, and NextPolityId");
        var lcConf = loaded.Polities.Confederacies[0];
        Near(lcConf.Cohesion, 0.72, "SaveCodec preserves Confederacy.Cohesion");
        Near(lcConf.SharedThreatMemory, 0.45, "SaveCodec preserves Confederacy.SharedThreatMemory");
        Near(lcConf.HegemonicDrift, 0.18, "SaveCodec preserves Confederacy.HegemonicDrift");
        var lc1 = loaded.Camps.Single(c => c.Id == c1.Id);
        var lc3 = loaded.Camps.Single(c => c.Id == c3.Id);
        Check(lc1.TributePosture == TributeResponsePosture.NegotiateUpToShare && Math.Abs(lc1.NegotiateTributeCap - 0.18) < 1e-9
            && lc3.RequireMutualPolityConsent,
            "SaveCodec preserves Camp TributePosture, NegotiateTributeCap, and RequireMutualPolityConsent");
        var lk01 = loaded.Camps.Single(c => c.Id == c0.Id).People.Memory.Find(c1.Id);
        var lk02 = loaded.Camps.Single(c => c.Id == c0.Id).People.Memory.Find(c2.Id);
        Check(lk01 != null && lk01.Source == ContactSource.Diplomacy && lk01.ObservedOverlordCamp == c0.Id,
            "SaveCodec preserves ContactSource.Diplomacy and ObservedOverlordCamp");
        Check(lk02 != null && lk02.ObservedConfederacySizeBand == 1 && lk02.PolityId == lcConf.Id,
            "SaveCodec preserves ObservedConfederacySizeBand and PolityId");

        // Part B: Sequential vs Desktop parallel vs reversed-partition parallel vs mid-run save/load vs PlanningDraft parity!
        var wSeq = SaveCodec.Load(snapshot);
        var wDesk = SaveCodec.Load(snapshot);
        var wRev = SaveCodec.Load(snapshot);
        var wMid = SaveCodec.Load(snapshot);
        var wDraft = SaveCodec.Load(snapshot);

        var seqExec = new PhaseExecution(1);
        var deskExec = PhaseExecution.Desktop;
        var revExec = new PhaseExecution(4, 1, true, 1);

        var rSeq = new TurnResolver(seqExec);
        var rDesk = new TurnResolver(deskExec);
        var rRev = new TurnResolver(revExec);
        var rMid = new TurnResolver(seqExec);
        var rDraft = new TurnResolver(deskExec);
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
                        new Order(OrderKind.TributePosture, c0.Id, target: (int)TributeResponsePosture.Resist, destination: -1, population: 0),
                        new Order(OrderKind.RenegotiateOrSecede, c0.Id, target: c1.Id, destination: -1, population: 1)
                    },
                    [4] = new List<Order>
                    {
                        new Order(OrderKind.TributePosture, c4.Id, target: (int)TributeResponsePosture.Auto, destination: -1, population: 0)
                    }
                };
            }
            var orders = new Dictionary<int, List<Order>>();
            var idx = new PlanningIndex(w);
            foreach (var c in w.Camps.Where(x => x.Population > 0).OrderBy(x => x.Player).GroupBy(x => x.Player).Select(gr => gr.First()))
                orders[c.Player] = policy.Decide(builder.Build(w, c.Player, idx), c.Mandate).Orders;
            return orders;
        }

        for (int turn = 0; turn < 3; turn++)
        {
            var oSeq = BuildOrders(wSeq, turn);
            var oDesk = BuildOrders(wDesk, turn);
            var oRev = BuildOrders(wRev, turn);
            var oMid = BuildOrders(wMid, turn);
            var oDraft = BuildOrders(wDraft, turn);

            // Verify Draft does not mutate WorldState bytes and Prepare(withDraft) matches Prepare(withoutDraft) bit-identically!
            byte[] draftBefore = SaveCodec.Save(wDraft);
            var draft = TurnPlanner.Draft(wDraft, 0, deskExec);
            Check(draftBefore.SequenceEqual(SaveCodec.Save(wDraft)), "TurnPlanner.Draft is strictly pure with Slice C polities");

            rSeq.Resolve(wSeq, TurnPlanner.Prepare(wSeq, oSeq, null, seqExec));
            rDesk.Resolve(wDesk, TurnPlanner.Prepare(wDesk, oDesk, null, deskExec));
            rRev.Resolve(wRev, TurnPlanner.Prepare(wRev, oRev, null, revExec));
            rMid.Resolve(wMid, TurnPlanner.Prepare(wMid, oMid, null, seqExec));
            rDraft.Resolve(wDraft, TurnPlanner.Prepare(wDraft, oDraft, null, deskExec, draft));

            if (turn == 1)
                wMid = SaveCodec.Load(SaveCodec.Save(wMid));
        }

        string fpSeq = SaveCodec.Fingerprint(wSeq);
        Check(SaveCodec.Fingerprint(wDesk) == fpSeq,
            "PhaseExecution.Desktop matches sequential Fingerprint bit-identically with active Slice C polities");
        Check(SaveCodec.Fingerprint(wRev) == fpSeq,
            "reversed-partition parallel PhaseExecution matches sequential Fingerprint bit-identically");
        Check(SaveCodec.Fingerprint(wMid) == fpSeq,
            "mid-run SaveCodec roundtrip continuation matches continuous run bit-identically");
        Check(SaveCodec.Fingerprint(wDraft) == fpSeq,
            "Prepare(withDraft) matches Prepare(withoutDraft) bit-identically with active Slice C polities");

        string SummarizePolityHistory(WorldState w) => string.Join("|",
            w.History.Select(h =>
                h.Turn + ":"
                + string.Join(",", (h.PolityReports ?? new List<PolityReport>()).Select(r =>
                    r.Kind + "/" + r.ActorCamp + ">" + r.TargetCamp + "/" + r.PolityId
                    + "/" + r.Outcome + "/" + r.Quantity.ToString("R") + "/" + r.DeliveredRatio.ToString("R")))));
        string hSeq = SummarizePolityHistory(wSeq);
        Check(SummarizePolityHistory(wDesk) == hSeq
            && SummarizePolityHistory(wRev) == hSeq
            && SummarizePolityHistory(wMid) == hSeq
            && SummarizePolityHistory(wDraft) == hSeq,
            "TurnRecord.PolityReports match bit-identically across sequential, Desktop parallel, reversed parallel, mid-save, and PlanningDraft");
    }

    // ---- 16. ScaleStressTest3000Camps ----

    private static void ScaleStressTest3000Camps()
    {
        WorldState BuildScaleWorld(int campCount, out List<Order> orders)
        {
            int cols = 75;
            int rows = (campCount + cols - 1) / cols;
            int width = cols * 2 + 4;
            int height = rows * 2 + 4;
            var w = BuildWorld(true, true, true, players: campCount, width: width, height: height, withResources: false, physicalDemography: true);
            w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;

            var camps = new List<Camp>(campCount);
            for (int i = 0; i < campCount; i++)
            {
                int gx = i % cols;
                int gy = i / cols;
                int x = 2 + gx * 2;
                int y = 2 + gy * 2;
                var c = AddNeolithicVillage(w, i, x, y, population: 60 + (i % 5) * 20, copperWorking: true, husbandry: (i % 6 == 0), bindNow: false);
                c.PlantFood = 40000;
                c.Inventory.CopperIngots = (i % 5 == 0) ? 25.0 : 4.0;
                c.Inventory.Cloth = 160.0;
                if (i % 10 == 0)
                {
                    c.Workforce.Assign(WorkforceRoles.Retinue, 10, c.Population);
                    c.Inventory.CopperWeapons = 12;
                }
                camps.Add(c);
            }
            Ownership.Bind(w);
            for (int i = 0; i < camps.Count; i++)
                InitVillageSociety(w, camps[i], copperWorking: true, kilnFiring: true, husbandry: (i % 6 == 0), construction: true, sailing: false);

            var g = PolityEconomy.EnsureGraph(w);
            orders = new List<Order>();

            // Partition camps into 3 groups (each ~1/3):
            // Group 0: 4-member Confederacies (0 .. campCount/3)
            int confEnd = (campCount / 3 / 4) * 4;
            for (int i = 0; i + 3 < confEnd; i += 4)
            {
                var mems = new List<int> { camps[i].Id, camps[i + 1].Id, camps[i + 2].Id, camps[i + 3].Id };
                mems.Sort();
                g.Confederacies.Add(new Confederacy
                {
                    Id = g.NextPolityId++,
                    FoundedTurn = 1,
                    FoundedDays = 0,
                    AnchorCamp = mems[0],
                    Members = mems,
                    Cohesion = 0.72,
                    SharedThreatMemory = 0.35,
                    CrisisAidEnabled = true
                });
                if (i % 16 == 0) camps[i + 3].PlantFood = 50; // triggers periodic CrisisAid
            }

            // Group 1: Overlords with 4 subordinates each (confEnd .. 2*campCount/3) across all 5 TributeForms
            int pactStart = confEnd;
            int pactEnd = pactStart + ((campCount / 3) / 5) * 5;
            for (int i = pactStart; i + 4 < pactEnd; i += 5)
            {
                var ov = camps[i];
                ov.Technologies[(int)Technology.AnimalHusbandry] = true;
                ov.Inventory.CopperIngots = 40.0;
                for (int s = 1; s <= 4; s++)
                {
                    var sub = camps[i + s];
                    var form = (TributeForm)((i + s) % 5);
                    if (form == TributeForm.CorveeLabor && w.Map.Distance(ov.Tile, sub.Tile) > 2) form = TributeForm.PortableWealth;
                    if (form == TributeForm.StapleFood && w.Map.Distance(ov.Tile, sub.Tile) > 3) form = TributeForm.PortableWealth;
                    if (form == TributeForm.Livestock)
                    {
                        sub.Technologies[(int)Technology.AnimalHusbandry] = true;
                        w.Herds.Add(new Herd { Id = w.NextId++, Tile = sub.Tile, DomesticCamp = sub.Id, OwnerSociety = sub.SocietyId, Species = "goat", Animals = 20, Capacity = 80 });
                    }
                    if (form == TributeForm.Captives)
                        sub.Captives = 3;
                    g.Pacts.Add(new TributePact
                    {
                        Id = g.NextPolityId++,
                        OverlordCamp = ov.Id,
                        SubordinateCamp = sub.Id,
                        Kind = (s == 1) ? PactKind.PatronClient : PactKind.CoercedVassal,
                        Form = form,
                        AnnualBurdenShare = (s == 1) ? 0.08 : 0.15,
                        Loyalty = 0.70,
                        PatronCredibility = 0.75,
                        FoundedDays = 0,
                        LastUpdatedDays = w.Days,
                        NonAggressionUntilDays = w.Days + 7300,
                        DefensiveLevyOwed = s == 1,
                        FamineReliefPromised = s == 1,
                        WealthPatronageActive = s == 1
                    });
                }
            }

            // Group 2: Independent camps issuing live DemandTribute & ProposeConfederacy handshakes
            for (int i = pactEnd; i + 1 < campCount; i += 2)
            {
                var a = camps[i];
                var b = camps[i + 1];
                if (w.Map.Distance(a.Tile, b.Tile) > 4) continue;
                Remember(w, a, b, populateIntel: true);
                Remember(w, b, a, populateIntel: true);
                if (((i - pactEnd) / 2) % 2 == 0)
                {
                    a.Workforce.Assign(WorkforceRoles.Retinue, 10, a.Population);
                    a.Inventory.CopperWeapons = 12;
                    b.LastCircumscription = 0.85;
                    orders.Add(new Order(OrderKind.DemandTribute, a.Id, b.Id, -1, DemandCode(TributeForm.PortableWealth, 0)));
                }
                else
                {
                    orders.Add(new Order(OrderKind.ProposeConfederacy, a.Id, b.Id, -1, 1));
                }
            }

            return w;
        }

        // Warmup JIT on tiny world first so timing reflects steady-state scaling.
        var wWarm = BuildScaleWorld(60, out var oWarm);
        var pWarm = PolityEconomy.Plan(wWarm, oWarm);
        var sWarm = PolityEconomy.Open(wWarm, pWarm, new TurnRecord());
        PolityEconomy.SettleAfterProduction(wWarm, sWarm, new TurnRecord());
        PolityEconomy.Close(wWarm, sWarm, new TurnRecord(), 20.0);

        double MeasurePolityPipeline(WorldState w, List<Order> orders, out double planMs, out double openMs, out double settleMs, out double closeMs)
        {
            var rec = new TurnRecord { Turn = w.Turn, StartDays = w.Days, Duration = w.Config.TurnDays };
            var sw = Stopwatch.StartNew();
            var plan = PolityEconomy.Plan(w, orders);
            planMs = sw.Elapsed.TotalMilliseconds;
            sw.Restart();
            var settlement = PolityEconomy.Open(w, plan, rec);
            openMs = sw.Elapsed.TotalMilliseconds;
            sw.Restart();
            PolityEconomy.SettleAfterProduction(w, settlement, rec);
            settleMs = sw.Elapsed.TotalMilliseconds;
            sw.Restart();
            PolityEconomy.Close(w, settlement, rec, 20.0);
            closeMs = sw.Elapsed.TotalMilliseconds;
            return planMs + openMs + settleMs + closeMs;
        }

        // Run N = 600 vs N = 3,000 (5x camp count) to verify O(C) scaling with zero quadratic regression!
        var w600 = BuildScaleWorld(600, out var o600);
        double total600 = MeasurePolityPipeline(w600, o600, out _, out _, out _, out _);
        PolityEconomy.Validate(w600); checks++;

        var w3000 = BuildScaleWorld(3000, out var o3000);
        double food0 = TotalWorldFood(w3000);
        double copper0 = WorldCopperMass(w3000);
        int animals0 = w3000.Herds.Sum(h => h.Animals);
        int pop0 = TotalLinkedPopulation(w3000);

        double total3000 = MeasurePolityPipeline(w3000, o3000, out double planMs, out double openMs, out double settleMs, out double closeMs);
        PolityEconomy.Validate(w3000); checks++;

        Console.WriteLine("SLICE_C_SCALE_3000 camps=3000 leagues=" + w3000.Polities.Confederacies.Count
            + " pacts=" + w3000.Polities.Pacts.Count
            + " orders=" + o3000.Count
            + " plan_ms=" + planMs.ToString("F2")
            + " open_ms=" + openMs.ToString("F2")
            + " settle_ms=" + settleMs.ToString("F2")
            + " close_ms=" + closeMs.ToString("F2")
            + " total_ms=" + total3000.ToString("F2")
            + " base600_ms=" + total600.ToString("F2"));

        // Verify strict conservation at 3,000-camp scale.
        Near(TotalWorldFood(w3000), food0, "3,000-camp world strictly conserves total food", 1e-6);
        Near(WorldCopperMass(w3000), copper0, "3,000-camp world strictly conserves copper mass", 1e-6);
        Check(w3000.Herds.Sum(h => h.Animals) == animals0, "3,000-camp world strictly conserves live domestic animals");
        Check(TotalLinkedPopulation(w3000) == pop0, "3,000-camp world strictly conserves linked population");

        // Linear O(C) bound: 5x camp increase must stay well below quadratic (25x) and complete fast (< 3000 ms even under VM load).
        Check(total3000 < 3000.0, "3,000-camp polity pipeline completes fast (" + total3000.ToString("F1") + " ms)");
        Check(total3000 < Math.Max(total600 * 14.0, 250.0),
            "3,000-camp polity pipeline scales linearly O(C) vs 600-camp baseline (" + total3000.ToString("F1") + " ms vs " + total600.ToString("F1") + " ms)");
    }

    // ---- 16. LogarithmicSizeAndMilitaryBands ----
    private static void LogarithmicSizeAndMilitaryBands()
    {
        var w = BuildWorld(true, true, true, players: 4, width: 32, height: 16, withResources: false);
        var c500 = AddNeolithicVillage(w, 0, 4, 8, population: 500, copperWorking: true);
        var c2000 = AddNeolithicVillage(w, 1, 10, 8, population: 2000, copperWorking: true);
        var c6000 = AddNeolithicVillage(w, 2, 16, 8, population: 6000, copperWorking: true);
        var c12000 = AddNeolithicVillage(w, 3, 22, 8, population: 12000, copperWorking: true);

        Check(WarfareEconomy.ComputeSizeBand(c500) == 4
            && WarfareEconomy.ComputeSizeBand(c2000) == 5
            && WarfareEconomy.ComputeSizeBand(c6000) == 6
            && WarfareEconomy.ComputeSizeBand(c12000) == 7,
            "ComputeSizeBand cleanly separates 500->4, 2000->5, 6000->6, 12000->7");

        // Scale retinues so defensive powers cross 140/400/1100/3000 thresholds unambiguously.
        c500.Workforce.Assign(WorkforceRoles.Retinue, 30, c500.Population);
        c500.Inventory.CopperWeapons = 30;
        c2000.Workforce.Assign(WorkforceRoles.Retinue, 70, c2000.Population);
        c2000.Inventory.CopperWeapons = 70;
        c6000.Workforce.Assign(WorkforceRoles.Retinue, 180, c6000.Population);
        c6000.Inventory.CopperWeapons = 180;
        c12000.Workforce.Assign(WorkforceRoles.Retinue, 420, c12000.Population);
        c12000.Inventory.CopperWeapons = 420;

        Check(WarfareEconomy.ComputeMilitaryBand(w, c500) == 4
            && WarfareEconomy.ComputeMilitaryBand(w, c2000) == 5
            && WarfareEconomy.ComputeMilitaryBand(w, c6000) == 6
            && WarfareEconomy.ComputeMilitaryBand(w, c12000) == 7,
            "ComputeMilitaryBand cleanly separates mature villages and capitals (4, 5, 6, 7)");

        Check(PolityEconomy.ComputeConfederacySizeBand(1) == 0
            && PolityEconomy.ComputeConfederacySizeBand(2) == 1
            && PolityEconomy.ComputeConfederacySizeBand(3) == 1
            && PolityEconomy.ComputeConfederacySizeBand(4) == 2
            && PolityEconomy.ComputeConfederacySizeBand(6) == 2
            && PolityEconomy.ComputeConfederacySizeBand(7) == 3,
            "ComputeConfederacySizeBand aligns buckets with MaxConfederacyMembers=12");
    }

    // ---- 17. HinterlandSightingAndPartnerContactRelay ----
    private static void HinterlandSightingAndPartnerContactRelay()
    {
        // Legacy bypass: Chalcolithic disabled keeps overland d=4 outside VisionRadius=2 undetected.
        var wLeg = BuildWorld(false, false, false, players: 2, width: 32, height: 16, withResources: false);
        var lA = AddNeolithicVillage(wLeg, 0, 6, 8, population: 200);
        lA.StationaryTurns = 5; // HinterlandRadius >= 4
        var lB = AddNeolithicVillage(wLeg, 1, 10, 8, population: 200); // d=4
        lB.StationaryTurns = 5;
        wLeg.Societies.ForEach(s => s.Memory = new ContactMemory(wLeg.Config.Width));
        ContactKnowledge.EndTurn(wLeg, new PhaseExecution(1));
        Check(lA.People.Memory.Find(lB.Id) == null,
            "legacy mode (Chalcolithic off) does not detect overland camp at d=4 via HinterlandRadius");

        // Chalcolithic enabled: overland camp at d=4 is detected with DirectVision=false (coarse SizeBand, MilitaryBand==0).
        // Partner relay: A <-> B share a Confederacy; B knows C at d(A,C)=8 (outside A's hinterland). After EndTurn, A receives coarse intel on C!
        var w = BuildWorld(true, true, true, players: 3, width: 36, height: 16, withResources: false);
        var cA = AddNeolithicVillage(w, 0, 6, 8, population: 200);
        cA.StationaryTurns = 5;
        var cB = AddNeolithicVillage(w, 1, 10, 8, population: 200); // d(A,B) = 4
        cB.StationaryTurns = 5;
        var cC = AddNeolithicVillage(w, 2, 14, 8, population: 220); // d(A,C) = 8, d(B,C) = 4
        cC.StationaryTurns = 5;
        cC.Workforce.Assign(WorkforceRoles.Retinue, 20, cC.Population);
        cC.Inventory.CopperWeapons = 20;

        w.Societies.ForEach(s => s.Memory = new ContactMemory(w.Config.Width));
        var g = PolityEconomy.EnsureGraph(w);
        g.Confederacies.Add(new Confederacy
        {
            Id = g.NextPolityId++, FoundedTurn = w.Turn, FoundedDays = w.Days,
            AnchorCamp = cA.Id, Members = new List<int> { cA.Id, cB.Id }.OrderBy(x => x).ToList(),
            Cohesion = 0.70, SharedThreatMemory = 0.30, CrisisAidEnabled = true
        });
        // Seed B with direct knowledge of C on prior turn; A does NOT know C yet.
        Remember(w, cB, cC, populateIntel: true);
        w.Turn++;
        ContactKnowledge.EndTurn(w, new PhaseExecution(1));

        var ab = cA.People.Memory.Find(cB.Id);
        Check(ab != null && ab.SizeBand == WarfareEconomy.ComputeSizeBand(cB) && ab.MilitaryBand == 0,
            "Chalcolithic hinterland detects d=4 camp with coarse SizeBand and NO MilitaryBand leak");

        var ac = cA.People.Memory.Find(cC.Id);
        Check(ac != null && ac.Source == ContactSource.Diplomacy
            && ac.SizeBand == WarfareEconomy.ComputeSizeBand(cC) && ac.MilitaryBand == 0,
            "partner contact relay propagates in-range friend-of-friend contact with coarse intel only");
    }

    // ---- 18. ConfederacyMergingAndSpanCaps ----
    private static void ConfederacyMergingAndSpanCaps()
    {
        var w = BuildWorld(true, true, true, players: 4, width: 48, height: 16, withResources: false);
        var a1 = AddNeolithicVillage(w, 0, 6, 8, population: 120);
        var a2 = AddNeolithicVillage(w, 1, 9, 8, population: 120);
        var b1 = AddNeolithicVillage(w, 2, 12, 8, population: 120);
        var b2 = AddNeolithicVillage(w, 3, 15, 8, population: 120);
        foreach (var x in new[] { a1, a2, b1, b2 })
        {
            x.CivicStratification = -0.35;
            x.CivicMartialEthos = -0.25;
        }
        var g = PolityEconomy.EnsureGraph(w);
        var lA = new Confederacy { Id = g.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = a1.Id, Members = new List<int> { a1.Id, a2.Id }.OrderBy(x => x).ToList(), Cohesion = 0.72, SharedThreatMemory = 0.40, CrisisAidEnabled = true };
        var lB = new Confederacy { Id = g.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = b1.Id, Members = new List<int> { b1.Id, b2.Id }.OrderBy(x => x).ToList(), Cohesion = 0.64, SharedThreatMemory = 0.50, CrisisAidEnabled = false };
        g.Confederacies.Add(lA);
        g.Confederacies.Add(lB);
        Remember(w, a2, b1, populateIntel: true);
        Remember(w, b1, a2, populateIntel: true);
        AddBilateralTradeMemory(a2, b1, 20.0);

        var mergeOrders = new[]
        {
            new Order(OrderKind.ProposeConfederacy, a2.Id, target: b1.Id, destination: -1, population: 1),
            new Order(OrderKind.ProposeConfederacy, b1.Id, target: a2.Id, destination: -1, population: 1)
        };
        var plan = PolityEconomy.Plan(w, mergeOrders);
        var rec = new TurnRecord { Turn = w.Turn };
        PolityEconomy.Open(w, plan, rec);
        PolityEconomy.Validate(w); checks++;

        Check(w.Polities.Confederacies.Count == 1
            && w.Polities.Confederacies[0].Members.Count == 4
            && w.Polities.Confederacies[0].Id == lA.Id
            && (rec.PolityReports?.Any(r => r.Kind == "ConfederacyMerged" && r.PolityId == lA.Id) ?? false),
            "two compatible 2-member Leagues merge cleanly into one 4-member League (lower Id survives)");

        // Span rejection: two leagues whose outer member exceeds ConfederacyMaxSpan cannot merge.
        var wFar = BuildWorld(true, true, true, players: 4, width: 64, height: 16, withResources: false);
        wFar.Config.Chalcolithic.ConfederacyMaxSpan = 10;
        var f1 = AddNeolithicVillage(wFar, 0, 4, 8, population: 120);
        var f2 = AddNeolithicVillage(wFar, 1, 10, 8, population: 120);
        var f3 = AddNeolithicVillage(wFar, 2, 13, 8, population: 120);
        var f4 = AddNeolithicVillage(wFar, 3, 19, 8, population: 120); // d(f1,f4) = 15 > 10
        var gf = PolityEconomy.EnsureGraph(wFar);
        gf.Confederacies.Add(new Confederacy { Id = gf.NextPolityId++, AnchorCamp = f1.Id, Members = new List<int> { f1.Id, f2.Id }.OrderBy(x => x).ToList(), Cohesion = 0.70, SharedThreatMemory = 0.40 });
        gf.Confederacies.Add(new Confederacy { Id = gf.NextPolityId++, AnchorCamp = f3.Id, Members = new List<int> { f3.Id, f4.Id }.OrderBy(x => x).ToList(), Cohesion = 0.70, SharedThreatMemory = 0.40 });
        Remember(wFar, f2, f3, populateIntel: true);
        Remember(wFar, f3, f2, populateIntel: true);
        var planFar = PolityEconomy.Plan(wFar, new[]
        {
            new Order(OrderKind.ProposeConfederacy, f2.Id, target: f3.Id, destination: -1, population: 1),
            new Order(OrderKind.ProposeConfederacy, f3.Id, target: f2.Id, destination: -1, population: 1)
        });
        PolityEconomy.Open(wFar, planFar, new TurnRecord { Turn = wFar.Turn });
        Check(wFar.Polities.Confederacies.Count == 2,
            "Confederacy merge exceeding ConfederacyMaxSpan is cleanly rejected");
    }

    // ---- 19. PatronageLeaguePeeling ----
    private static void PatronageLeaguePeeling()
    {
        var w = BuildWorld(true, true, true, players: 3, width: 36, height: 16, withResources: false);
        var patron = AddNeolithicVillage(w, 0, 5, 8, population: 2500, copperWorking: true);
        patron.Workforce.Assign(WorkforceRoles.Retinue, 90, patron.Population);
        patron.Inventory.CopperWeapons = 90;
        patron.Inventory.CopperIngots = 16;
        patron.PredatorReputation = 0.05;
        patron.PatronReputation = 0.80;

        var c1 = AddNeolithicVillage(w, 1, 9, 8, population: 80); // weak town inside small league
        var c2 = AddNeolithicVillage(w, 2, 13, 8, population: 80);
        var g = PolityEconomy.EnsureGraph(w);
        g.Confederacies.Add(new Confederacy
        {
            Id = g.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = c1.Id,
            Members = new List<int> { c1.Id, c2.Id }.OrderBy(x => x).ToList(),
            Cohesion = 0.45, SharedThreatMemory = 0.40, CrisisAidEnabled = true
        });
        Remember(w, patron, c1, populateIntel: true);
        Remember(w, c1, patron, populateIntel: true);
        AddBilateralTradeMemory(patron, c1, 25.0);

        Check(WarfareEconomy.ComputeMilitaryBand(w, patron) >= WarfareEconomy.ComputeMilitaryBand(w, c1) + 2,
            "patron exceeds small-league target by >= 2 military bands");

        var idx = new PlanningIndex(w);
        var builder = new AgentObservationBuilder();
        var obsPat = builder.Build(w, 0, idx);
        var sPat = obsPat.Settlements.Single(s => s.Id == patron.Id);
        Check(sPat.PolityPatronageTargets != null && sPat.PolityPatronageTargets.Contains(c1.Id),
            "strong non-predatory patron observes small-league target as eligible patronage peel");

        var plan = PolityEconomy.Plan(w, new[] { new Order(OrderKind.ProposePatronage, patron.Id, target: c1.Id, destination: -1, population: 1) });
        var rec = new TurnRecord { Turn = w.Turn };
        PolityEconomy.Open(w, plan, rec);
        PolityEconomy.Validate(w); checks++;

        Check(w.Polities.Confederacies.Count == 0
            && w.Polities.Pacts.Count == 1
            && w.Polities.Pacts[0].Kind == PactKind.PatronClient
            && w.Polities.Pacts[0].OverlordCamp == patron.Id
            && w.Polities.Pacts[0].SubordinateCamp == c1.Id,
            "Patronage peeling detaches weak town from 2-member League, dissolves League, and creates PatronClient pact");
    }
}
