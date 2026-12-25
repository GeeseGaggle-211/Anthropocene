using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Anthropocene.Simulation;

// Deterministic verification suite (#88, --chalcolithic-d-only) PLUS master performance benchmark
// (--chalcolithic-master-benchmark) and 8-seed broad-spectrum ecosystem census
// (--chalcolithic-ecosystem-census) for Chalcolithic Slice D (Docs/ChalcolithicSliceDContract.md §9-§10):
// physical Steward administrative bandwidth (zero mana), corridor-relieved cost hierarchy,
// smooth overextension & core-plus-ring emergence, direct subordinate directives with Survival
// sanctity, early harsh subjugation deterrence, conserved forced nucleation (synoecism) & site
// release, civic-gated Direct Annexation (peaceful & conquered), dt-invariant SmoothCalendar
// generational cycling, warlord fracture vs riverine proto-state durability, cultural shock
// posture divergence, unified Player 0/AI/RL agency & fog privacy, DemandControl political
// Steward cap, SaveCodec roundtrip + parallel/PlanningDraft determinism, and 3,000-camp scale.
internal static class ChalcolithicSliceDChecks
{
    private static int checks;

    private static void Check(bool ok, string why)
    {
        checks++;
        if (!ok) throw new Exception("ChalcolithicSliceD: " + why);
    }

    private static void Near(double a, double b, string why, double tol = 1e-9)
        => Check(!double.IsNaN(a) && !double.IsInfinity(a) && Math.Abs(a - b) <= tol * Math.Max(1.0, Math.Abs(b)),
            why + " (" + a.ToString("R", CultureInfo.InvariantCulture) + " vs " + b.ToString("R", CultureInfo.InvariantCulture) + ")");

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
        throw new Exception("ChalcolithicSliceD: expected " + typeof(TException).Name + " — " + why);
    }

    private static double Percentile(IReadOnlyList<double> values, double fraction)
    {
        if (values == null || values.Count == 0) return 0.0;
        var sorted = values.OrderBy(v => v).ToArray();
        return sorted[(int)Math.Round((sorted.Length - 1) * fraction)];
    }

    private static double MedianInt(IReadOnlyList<int> values)
    {
        if (values == null || values.Count == 0) return 0.0;
        var sorted = values.OrderBy(v => v).ToArray();
        int mid = sorted.Length / 2;
        return (sorted.Length & 1) == 1 ? sorted[mid] : 0.5 * (sorted[mid - 1] + sorted[mid]);
    }

    private static string F(double value, string fmt = "F2")
        => value.ToString(fmt, CultureInfo.InvariantCulture);

    public static int Run()
    {
        checks = 0;
        LegacyAndSliceABCBitExactness();
        ConfigValidationAndSliceCSaveCompatibility();
        PhysicalStewardBandwidthZeroMana();
        BandwidthCostHierarchyAndCorridorRelief();
        OverextensionDegradationAndCorePlusRing();
        DirectivesDemandControlAndSurvivalSanctity();
        EarlyHarshSubjugationDeterrenceRequirement();
        ForcedNucleationExactConservationAndSiteRelease();
        CivicGatedDirectAnnexationPeacefulAndConquered();
        GenerationalCyclingSmoothCalendarDtInvariance();
        WarlordFractureVsRiverineProtoStateDurability();
        CulturalShockPostureDivergence();
        UnifiedPlayerZeroAiRlAgencyAndFogPrivacy();
        PoliticalStewardsDemandControlCap();
        SaveCodecRoundtripAndParallelDeterminism();
        ConquestVassalInheritanceAndSingleTierInvariant();
        ScaleStressTest3000Camps();
        Console.WriteLine("PASS: " + checks + " Chalcolithic Slice D assertions");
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
        string path = FindResourceFile(fileName);
        string text = File.ReadAllText(path);
        var opts = new JsonSerializerOptions { IncludeFields = true };
        var cfg = JsonSerializer.Deserialize<SimulationConfig>(text, opts);
        if (cfg == null) throw new InvalidOperationException("Failed to deserialize " + fileName);
        return cfg;
    }

    private static WorldState BuildWorld(
        bool chalcolithic,
        bool warfare,
        bool polities,
        bool governance,
        int players = 2,
        int width = 24,
        int height = 16,
        bool withResources = true,
        bool expeditions = false,
        bool trade = false,
        bool physicalDemography = true,
        bool civic = true,
        bool irrigation = false)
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
        cfg.Agriculture = irrigation ? new AgriculturalTechnologySettings { IrrigationEnabled = true, PloughEnabled = true } : null;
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
            ? new ChalcolithicSettings
            {
                Enabled = true,
                WarfareEnabled = warfare,
                PolitiesEnabled = polities,
                GovernanceEnabled = governance
            }
            : null;

        var w = new WorldState
        {
            Seed = 823,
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

    private static void SetRole(Camp camp, string role, int count)
    {
        if (camp?.Workforce == null) return;
        int cur = camp.Workforce.Assignments.Where(a => a != null && a.Role == role).Sum(a => a.Population);
        if (cur > 0) camp.Workforce.Release(role, cur, camp.Population);
        if (count > 0) camp.Workforce.Assign(role, Math.Min(count, camp.Workforce.Gatherers(camp.Population)), camp.Population);
    }

    private static void GrantCivic(WorldState w, Camp camp, double complexity, bool accounting, int stewards = 0, double stratification = 0.25)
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
            camp.CivicCapital = CivicGovernance.RequiredCivicCapital(w.Config, camp.Population, complexity, stratification);
        SetRole(camp, WorkforceRoles.Steward, stewards);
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

    private static void AddDualRiverEdge(WorldState w, HexCorners corners, int anchorTile, int fromVertex, int toVertex,
        float flow, float fromSurface, float toSurface, bool mouth)
    {
        int id = w.Rivers.Count;
        var edge = new RiverEdge
        {
            Id = id,
            FromVertex = fromVertex,
            ToVertex = toVertex,
            Flow = flow,
            Width = 1f,
            FromSurface = fromSurface,
            ToSurface = toSurface,
            Mouth = mouth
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

    private static void AddRiverChain(WorldState w, int startX, int y, int steps)
    {
        var corners = new HexCorners(w.Config.Width, w.Config.Height);
        int idx = 0;
        int totalEdges = (steps + 1) * 2;
        for (int step = 0; step <= steps; step++)
        {
            int t = w.Map.At(startX + step, y);
            int v5 = corners.Corner(t, 5);
            int v0 = corners.Corner(t, 0);
            int v1 = corners.Corner(t, 1);
            AddDualRiverEdge(w, corners, t, v5, v0, 15f + 0.5f * idx, 200f - idx, 199f - idx, false);
            idx++;
            AddDualRiverEdge(w, corners, t, v0, v1, 15f + 0.5f * idx, 200f - idx, 199f - idx, idx + 1 == totalEdges);
            idx++;
        }
        w.TradeCorridors = null;
    }

    private static void ClearRivers(WorldState w)
    {
        w.Rivers.Clear();
        for (int i = 0; i < w.Tiles.Length; i++)
            w.Tiles[i].RiverEdges = null;
        w.TradeCorridors = null;
    }

    private static void AddSeaChannelRow(WorldState w, int startX, int endX, int seaY)
    {
        for (int x = startX; x <= endX; x++)
        {
            int tid = w.Map.At(x, seaY);
            var t = w.Tiles[tid];
            t.ElevationLevel = 0;
            t.Terrain = Terrain.Shallows;
            t.Environment = EnvironmentKind.Shallows;
            t.WaterBody = WaterKind.Saltwater;
            t.FreshwaterSource = FreshwaterSource.None;
            t.Freshwater = 0;
            t.Food = 200;
            t.PotentialFood = 2000;
            for (int s = 0; s < 4; s++)
            {
                t.Seasons[s].MaxFreshwater = 0;
                t.Seasons[s].AccessibleFreshwater = 0;
                t.Seasons[s].MaxFood = 200;
                t.Seasons[s].MaxPotentialFood = 2000;
            }
            if (w.Resources != null)
            {
                w.Resources.Stone[tid] = 0;
                w.Resources.Clay[tid] = 0;
                w.Resources.Wood[tid] = 0;
            }
        }
        w.TradeCorridors = null;
    }

    private static int MakeWeirLakeTile(WorldState w, int x, int y, int mouthNeighborX, int mouthNeighborY)
    {
        int lakeTile = w.Map.At(x, y);
        var lt = w.Tiles[lakeTile];
        lt.Terrain = Terrain.Lake;
        lt.Environment = EnvironmentKind.Lake;
        lt.WaterBody = WaterKind.Freshwater;
        lt.FreshwaterSource = FreshwaterSource.Lake;
        lt.Freshwater = 50;
        lt.Food = 50;
        lt.PotentialFood = 500;
        for (int s = 0; s < 4; s++)
        {
            lt.Seasons[s].MaxFreshwater = 160;
            lt.Seasons[s].AccessibleFreshwater = 160;
            lt.Seasons[s].MaxFood = 200;
            lt.Seasons[s].MaxPotentialFood = 2000;
        }
        if (w.Resources != null)
        {
            w.Resources.Stone[lakeTile] = 0;
            w.Resources.Clay[lakeTile] = 0;
            w.Resources.Wood[lakeTile] = 0;
        }
        var corners = new HexCorners(w.Config.Width, w.Config.Height);
        AddDualRiverEdge(w, corners, lakeTile, corners.Corner(lakeTile, 0), corners.Corner(lakeTile, 1),
            flow: 100f, fromSurface: 2f, toSurface: 1f, mouth: true);
        w.TradeCorridors = null;
        return lakeTile;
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

    private static void SeedLocalResources(WorldState w, Camp c, ushort stone = 350, ushort clay = 350, ushort wood = 900)
    {
        if (w.Resources == null) return;
        foreach (int t in w.Map.Radius(c.Tile, 1))
        {
            if (!w.Tiles[t].Land) continue;
            w.Resources.Stone[t] = stone;
            w.Resources.Clay[t] = clay;
            w.Resources.Wood[t] = wood;
        }
    }

    private static double WorldCopperMass(WorldState w)
    {
        var ch = w.Config.Chalcolithic;
        if (ch == null) return 0.0;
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

    private static bool IsGovernanceOrderKind(OrderKind k)
        => k == OrderKind.IssueDirective || k == OrderKind.AnnexOrSubjugate;

    private static bool IsDiplomaticOrderKind(OrderKind k)
        => k == OrderKind.ProposeConfederacy
           || k == OrderKind.ProposePatronage
           || k == OrderKind.DemandTribute
           || k == OrderKind.RenegotiateOrSecede
           || k == OrderKind.IssueDirective
           || k == OrderKind.AnnexOrSubjugate;

    private static int StaffCount(EconomicIntent intent, string role)
        => intent?.Assignments == null ? 0 : intent.Assignments.Where(a => a != null && a.Role == role).Sum(a => a.Population);

    private static int FoodWorkers(DemandController.Allocation alloc)
        => alloc == null ? 0 : alloc.Farmers + alloc.FoodGatherers + alloc.Fishers + alloc.Herders;

    // ---- 1. LegacyAndSliceABCBitExactness ----

    private static void LegacyAndSliceABCBitExactness()
    {
        Check(AgentObservation.SchemaVersion == 32, "AgentObservation.SchemaVersion remains 32");

        // Gate truth table: GovernanceEnabled requires Enabled && WarfareEnabled && PolitiesEnabled && GovernanceEnabled.
        Check(!GovernanceEconomy.Enabled((SimulationConfig)null), "null config disables governance");
        Check(!GovernanceEconomy.Enabled(new SimulationConfig { Chalcolithic = null }), "Chalcolithic==null disables governance");
        Check(!GovernanceEconomy.Enabled(new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = false, WarfareEnabled = true, PolitiesEnabled = true, GovernanceEnabled = true } }),
            "Enabled=false disables governance");
        Check(!GovernanceEconomy.Enabled(new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = false, PolitiesEnabled = true, GovernanceEnabled = true } }),
            "Slice A only disables governance");
        Check(!GovernanceEconomy.Enabled(new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = false, GovernanceEnabled = true } }),
            "Slice B only disables governance");
        Check(!GovernanceEconomy.Enabled(new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = true, GovernanceEnabled = false } }),
            "Slice C only disables governance");
        Check(GovernanceEconomy.Enabled(new SimulationConfig { Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = true, GovernanceEnabled = true } }),
            "all four Chalcolithic flags enable governance");

        WorldState MakeFixture(ChalcolithicSettings ch, bool addPact)
        {
            var w = BuildWorld(false, false, false, false, players: 2, withResources: true, expeditions: true, trade: true, physicalDemography: true, civic: true);
            w.Config.Chalcolithic = ch;
            var a = AddNeolithicVillage(w, 0, 5, 6, population: 130, copperWorking: true, kilnFiring: true);
            var b = AddNeolithicVillage(w, 1, 7, 6, population: 75, copperWorking: true, kilnFiring: true);
            GrantCivic(w, a, 0.55, accounting: true, stewards: 6);
            SeedLocalResources(w, a);
            SeedLocalResources(w, b);
            AddCopperBody(w, a.Tile, 1);
            if (ch != null && ch.Enabled && ch.WarfareEnabled)
            {
                SetRole(a, WorkforceRoles.Retinue, 10);
                a.Inventory.CopperWeapons = 12;
            }
            if (addPact && ch != null && ch.Enabled && ch.WarfareEnabled && ch.PolitiesEnabled)
            {
                var g = PolityEconomy.EnsureGraph(w);
                g.Pacts.Add(new TributePact
                {
                    Id = g.NextPolityId++,
                    OverlordCamp = a.Id,
                    SubordinateCamp = b.Id,
                    Kind = PactKind.CoercedVassal,
                    Form = TributeForm.StapleFood,
                    AnnualBurdenShare = 0.15,
                    Loyalty = 0.80,
                    PatronCredibility = 0.70,
                    FoundedDays = 1000,
                    LastUpdatedDays = w.Days,
                    NonAggressionUntilDays = w.Days + 7300
                });
            }
            Remember(w, a, b, populateIntel: ch != null && ch.Enabled && ch.WarfareEnabled);
            Remember(w, b, a, populateIntel: ch != null && ch.Enabled && ch.WarfareEnabled);
            return w;
        }

        var wNull = MakeFixture(null, false);
        var wOff = MakeFixture(new ChalcolithicSettings { Enabled = false, WarfareEnabled = true, PolitiesEnabled = true, GovernanceEnabled = true }, false);
        var wSliceA = MakeFixture(new ChalcolithicSettings { Enabled = true, WarfareEnabled = false, PolitiesEnabled = true, GovernanceEnabled = true }, false);
        var wSliceB = MakeFixture(new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = false, GovernanceEnabled = true }, false);
        var wSliceC1 = MakeFixture(new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = true, GovernanceEnabled = false }, true);
        var wSliceC2 = MakeFixture(new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = true }, true);
        var wSliceD = MakeFixture(new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = true, GovernanceEnabled = true }, true);

        var builder = new AgentObservationBuilder();

        // BuildForValidation.KnownSettlements stays strictly empty across ALL modes (including GovernanceEnabled=true!).
        foreach (var w in new[] { wNull, wSliceA, wSliceB, wSliceC1, wSliceD })
        {
            var obsVal = builder.BuildForValidation(w, 0, new PlanningIndex(w));
            Check(obsVal.KnownSettlements.Count == 0,
                "BuildForValidation.KnownSettlements stays strictly empty (GovernanceEnabled=" + GovernanceEconomy.Enabled(w) + ")");
        }

        // Disabled modes reject every Slice D order and emit zero Slice D actions.
        foreach (var w in new[] { wNull, wSliceA, wSliceB, wSliceC1 })
        {
            var idx = new PlanningIndex(w);
            var obsFull = builder.Build(w, 0, idx);
            var obsVal = builder.BuildForValidation(w, 0, idx);
            int c0Id = w.Camps[0].Id;
            int c1Id = w.Camps[1].Id;
            Check(!obsFull.GovernanceEnabled && !obsVal.GovernanceEnabled,
                "GovernanceEnabled is false in observations when disabled");
            Check((obsFull.Settlements[0].GovernanceDirectiveTargets ?? Array.Empty<GovernanceDirectiveTarget>()).Length == 0
                && (obsFull.Settlements[0].GovernancePeacefulAnnexTargets ?? Array.Empty<int>()).Length == 0
                && (obsFull.Settlements[0].GovernanceConquestTargets ?? Array.Empty<GovernanceConquestTarget>()).Length == 0
                && (obsFull.Settlements[0].IntegratedSubordinates ?? Array.Empty<ObservedIntegratedSubordinateDto>()).Length == 0,
                "Slice D target and integrated arrays are empty when governance disabled");

            var sliceDOrders = new[]
            {
                new Order(OrderKind.IssueDirective, c0Id, target: c1Id, destination: -1, population: (int)SubordinateDirective.None),
                new Order(OrderKind.IssueDirective, c0Id, target: c1Id, destination: -1, population: (int)SubordinateDirective.FortifyPriority),
                new Order(OrderKind.AnnexOrSubjugate, c0Id, target: c1Id, destination: -1, population: (int)ConquestMode.PeacefulAnnex),
                new Order(OrderKind.AnnexOrSubjugate, c0Id, target: c1Id, destination: -1, population: (int)ConquestMode.ConquerAnnex),
                new Order(OrderKind.AnnexOrSubjugate, c0Id, target: c1Id, destination: -1, population: (int)ConquestMode.ConquerNucleate),
                new Order(OrderKind.AnnexOrSubjugate, c0Id, target: c1Id, destination: -1, population: (int)ConquestMode.ConquerHarshSubjugate)
            };
            for (int i = 0; i < sliceDOrders.Length; i++)
            {
                Check(OrderRules.Validate(obsFull, sliceDOrders[i]) != null,
                    "OrderRules(full) rejects " + sliceDOrders[i].Kind + " when governance disabled");
                Check(OrderRules.Validate(obsVal, sliceDOrders[i]) != null,
                    "OrderRules(val) rejects " + sliceDOrders[i].Kind + " when governance disabled");
            }
            var mask = LegalActions.Build(obsFull).Single(m => m.Entity == c0Id);
            Check(!mask.Actions.Any(a => IsGovernanceOrderKind(a.Kind)),
                "LegalActions emits zero Slice D actions when governance disabled");
        }

        // Observation JSON bit-exactness for legacy null vs Enabled=false and Slice C explicit false vs default.
        Check(ObservationContract.Serialize(builder.Build(wNull, 0), wNull.Camps[0].Mandate)
            == ObservationContract.Serialize(builder.Build(wOff, 0), wOff.Camps[0].Mandate),
            "null Chalcolithic and Enabled=false+GovernanceEnabled=true serialize bit-identical observations");
        Check(ObservationContract.Serialize(builder.Build(wSliceC1, 0), wSliceC1.Camps[0].Mandate)
            == ObservationContract.Serialize(builder.Build(wSliceC2, 0), wSliceC2.Camps[0].Mandate),
            "Slice C default and explicit GovernanceEnabled=false serialize bit-identical observations");

        // Multi-turn resolution bit-exactness and strictly null CapitalStates when GovernanceEnabled=false.
        var resolver = new TurnResolver(new PhaseExecution(1));
        for (int turn = 0; turn < 2; turn++)
        {
            resolver.Resolve(wNull, new Dictionary<int, List<Order>>());
            resolver.Resolve(wOff, new Dictionary<int, List<Order>>());
            resolver.Resolve(wSliceA, new Dictionary<int, List<Order>>());
            resolver.Resolve(wSliceB, new Dictionary<int, List<Order>>());
            resolver.Resolve(wSliceC1, new Dictionary<int, List<Order>>());
            resolver.Resolve(wSliceC2, new Dictionary<int, List<Order>>());
        }

        Check(wNull.Polities == null && wOff.Polities == null && wSliceA.Polities == null && wSliceB.Polities == null,
            "Legacy/Slice A/Slice B leave WorldState.Polities null");
        Check(wSliceC1.Polities != null && wSliceC1.Polities.CapitalStates == null
            && wSliceC2.Polities != null && wSliceC2.Polities.CapitalStates == null,
            "Slice C-only leaves PolityGraph.CapitalStates strictly null");
        Near(PolityEconomy.OverextensionPenalty(wSliceC1, wSliceC1.Camps[0]), 0.0,
            "Slice C-only OverextensionPenalty returns 0.0");

        wOff.Config.Chalcolithic = null;
        Check(SaveCodec.Fingerprint(wNull) == SaveCodec.Fingerprint(wOff),
            "Enabled=false+GovernanceEnabled=true matches Chalcolithic==null bit-identically");
        Check(SaveCodec.Fingerprint(wSliceC1) == SaveCodec.Fingerprint(wSliceC2),
            "Slice C worlds match Fingerprint bit-identically with GovernanceEnabled=false");
        GovernanceEconomy.Validate(wSliceC1); checks++;
    }

    // ---- 2. ConfigValidationAndSliceCSaveCompatibility ----

    private static void ConfigValidationAndSliceCSaveCompatibility()
    {
        string chalcoPath = FindResourceFile("ChalcolithicOpeningConfig.json");
        string openingPath = FindResourceFile("OpeningConfig.json");
        string chalcoText = File.ReadAllText(chalcoPath);
        string openingText = File.ReadAllText(openingPath);

        Check(Regex.IsMatch(chalcoText, "\"Chalcolithic\"\\s*:\\s*\\{"),
            "ChalcolithicOpeningConfig.json contains Chalcolithic block");
        Check(!Regex.IsMatch(openingText, "\"Chalcolithic\"\\s*:\\s*\\{"),
            "OpeningConfig.json omits Chalcolithic block");

        var cfg = LoadConfigJson("ChalcolithicOpeningConfig.json");
        cfg.Validate(); checks++;
        Check(cfg.Chalcolithic != null && cfg.Chalcolithic.Enabled && cfg.Chalcolithic.WarfareEnabled
            && cfg.Chalcolithic.PolitiesEnabled && cfg.Chalcolithic.GovernanceEnabled
            && GovernanceEconomy.Enabled(cfg),
            "ChalcolithicOpeningConfig.json enables Chalcolithic Slice D governance");
        Check(!new ChalcolithicSettings().GovernanceEnabled, "default ChalcolithicSettings.GovernanceEnabled is false");

        // Verify all Slice D defaults match Contract §2.2.
        var ch = cfg.Chalcolithic;
        Near(ch.GovernanceBaseBandwidth, 2.0, "GovernanceBaseBandwidth");
        Near(ch.GovernanceBandwidthPerSteward, 0.45, "GovernanceBandwidthPerSteward");
        Near(ch.GovernanceDomesticStewardShare, 0.65, "GovernanceDomesticStewardShare");
        Near(ch.GovernanceDomesticStewardSynergy, 0.35, "GovernanceDomesticStewardSynergy");
        Near(ch.GovernanceComplexityGain, 1.20, "GovernanceComplexityGain");
        Near(ch.GovernanceAccountingMultiplier, 1.65, "GovernanceAccountingMultiplier");
        Near(ch.MaxPoliticalStewardFraction, 0.08, "MaxPoliticalStewardFraction");
        Near(ch.BandwidthCostConfederacy, 0.15, "BandwidthCostConfederacy");
        Near(ch.BandwidthCostPatronClient, 0.45, "BandwidthCostPatronClient");
        Near(ch.BandwidthCostHegemonicClient, 0.75, "BandwidthCostHegemonicClient");
        Near(ch.BandwidthCostCoercedVassal, 1.10, "BandwidthCostCoercedVassal");
        Near(ch.BandwidthCostDirectAnnexed, 2.20, "BandwidthCostDirectAnnexed");
        Near(ch.BandwidthIndirectDistanceSlope, 0.06, "BandwidthIndirectDistanceSlope");
        Near(ch.BandwidthDirectDistanceSlope, 0.22, "BandwidthDirectDistanceSlope");
        Near(ch.BandwidthDirectDistanceQuad, 0.025, "BandwidthDirectDistanceQuad");
        Near(ch.BandwidthDirectiveFortify, 1.10, "BandwidthDirectiveFortify");
        Near(ch.BandwidthDirectiveExport, 1.45, "BandwidthDirectiveExport");
        Near(ch.BandwidthDirectiveLevy, 1.60, "BandwidthDirectiveLevy");
        Near(ch.BandwidthDirectiveTribute, 1.30, "BandwidthDirectiveTribute");
        Near(ch.IntegratedDirectiveDiscount, 0.65, "IntegratedDirectiveDiscount");
        Near(ch.OverextensionEnforcementExponent, 1.15, "OverextensionEnforcementExponent");
        Near(ch.OverextensionLoyaltyPenaltyScale, 0.45, "OverextensionLoyaltyPenaltyScale");
        Near(ch.OverextensionDistanceSlope, 0.12, "OverextensionDistanceSlope");
        Near(ch.NonIntegratedDirectiveResentment, 0.08, "NonIntegratedDirectiveResentment");
        Near(ch.AnnexMinComplexity, 0.45, "AnnexMinComplexity");
        Check(ch.AnnexMinStewards == 4, "AnnexMinStewards == 4");
        Near(ch.AnnexMaxEffectiveDistance, 5.0, "AnnexMaxEffectiveDistance");
        Near(ch.AnnexMaxProjectedOverextension, 1.15, "AnnexMaxProjectedOverextension");
        Near(ch.PeacefulAnnexMinLoyalty, 0.72, "PeacefulAnnexMinLoyalty");
        Near(ch.IntegratedExtractionFrictionFactor, 0.55, "IntegratedExtractionFrictionFactor");
        Near(ch.IntegratedTradeMarginReduction, 0.60, "IntegratedTradeMarginReduction");
        Check(ch.IntegratedTradeRangeBonus == 3, "IntegratedTradeRangeBonus == 3");
        Near(ch.IntegratedDefenseShare, 0.85, "IntegratedDefenseShare");
        Near(ch.ForcedNucleationBreachThreshold, 0.65, "ForcedNucleationBreachThreshold");
        Near(ch.NucleationMaxEffectiveDistance, 4.0, "NucleationMaxEffectiveDistance");
        Near(ch.NucleationCaptiveShare, 0.45, "NucleationCaptiveShare");
        Near(ch.NucleationCapitalFreeShare, 0.70, "NucleationCapitalFreeShare");
        Near(ch.HarshSubjugationInitialLoyalty, 0.35, "HarshSubjugationInitialLoyalty");
        Near(ch.MeanReignYears, 22.0, "MeanReignYears");
        Near(ch.SuccessionShockBase, 0.34, "SuccessionShockBase");
        Near(ch.LegitimacyRelaxRate, 0.040, "LegitimacyRelaxRate");
        Near(ch.ShockMemoryRelaxRate, 0.045, "ShockMemoryRelaxRate");
        Near(ch.LegitimacyDefeatShock, 0.30, "LegitimacyDefeatShock");
        Near(ch.LegitimacyFamineShock, 0.25, "LegitimacyFamineShock");
        Near(ch.PolityFractureLegitimacyThreshold, 0.25, "PolityFractureLegitimacyThreshold");
        Near(ch.CoreDeintegrationLegitimacyThreshold, 0.15, "CoreDeintegrationLegitimacyThreshold");
        Near(ch.MartialShockTradeFriction, 0.15, "MartialShockTradeFriction");

        // Invalid Slice D levers throw ArgumentException when GovernanceEnabled == true.
        Action<ChalcolithicSettings>[] invalidMutations =
        {
            s => s.GovernanceBaseBandwidth = 0,
            s => s.GovernanceBandwidthPerSteward = -0.1,
            s => s.GovernanceDomesticStewardShare = 1.2,
            s => s.GovernanceDomesticStewardSynergy = -0.1,
            s => s.GovernanceComplexityGain = 4.5,
            s => s.GovernanceAccountingMultiplier = 0.9,
            s => s.MaxPoliticalStewardFraction = 0.30,
            s => s.BandwidthCostConfederacy = 0,
            s => s.BandwidthCostPatronClient = double.NaN,
            s => s.BandwidthCostHegemonicClient = -1,
            s => s.BandwidthCostCoercedVassal = 0,
            s => s.BandwidthCostDirectAnnexed = 1.05, // <= BandwidthCostCoercedVassal
            s => s.BandwidthIndirectDistanceSlope = 0.60,
            s => s.BandwidthDirectDistanceSlope = 0.05, // < BandwidthIndirectDistanceSlope
            s => s.BandwidthDirectDistanceQuad = 0.30,
            s => s.BandwidthDirectiveFortify = 0,
            s => s.BandwidthDirectiveExport = -0.5,
            s => s.BandwidthDirectiveLevy = double.PositiveInfinity,
            s => s.BandwidthDirectiveTribute = 0,
            s => s.IntegratedDirectiveDiscount = 0.20,
            s => s.OverextensionEnforcementExponent = 0.4,
            s => s.OverextensionLoyaltyPenaltyScale = 2.5,
            s => s.OverextensionDistanceSlope = 0.60,
            s => s.NonIntegratedDirectiveResentment = 0.40,
            s => s.AnnexMinComplexity = 0.05,
            s => s.AnnexMinStewards = 0,
            s => s.AnnexMinStewards = 51,
            s => s.AnnexMaxEffectiveDistance = 1.0,
            s => s.AnnexMaxProjectedOverextension = 0.75,
            s => s.PeacefulAnnexMinLoyalty = 0.45,
            s => s.IntegratedExtractionFrictionFactor = 0.10,
            s => s.IntegratedTradeMarginReduction = 0.90,
            s => s.IntegratedTradeRangeBonus = 9,
            s => s.IntegratedDefenseShare = 0.50, // < PatronDefenseShare
            s => s.ForcedNucleationBreachThreshold = 0.50, // < VassalSubjugationBreachThreshold
            s => s.NucleationMaxEffectiveDistance = 9.0,
            s => s.NucleationCaptiveShare = 0.90,
            s => s.NucleationCapitalFreeShare = 0.25,
            s => s.HarshSubjugationInitialLoyalty = 0.10,
            s => s.MeanReignYears = 7.0,
            s => s.SuccessionShockBase = 0.85,
            s => s.LegitimacyRelaxRate = 0,
            s => s.ShockMemoryRelaxRate = -0.01,
            s => s.LegitimacyDefeatShock = 0.90,
            s => s.LegitimacyFamineShock = -0.1,
            s => s.PolityFractureLegitimacyThreshold = 0.05,
            s => s.CoreDeintegrationLegitimacyThreshold = 0.25, // >= PolityFractureLegitimacyThreshold
            s => s.MartialShockTradeFriction = 0.60
        };
        for (int i = 0; i < invalidMutations.Length; i++)
        {
            var badCfg = new SimulationConfig
            {
                Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = true, GovernanceEnabled = true }
            };
            invalidMutations[i](badCfg.Chalcolithic);
            ExpectThrows<ArgumentException>(() => badCfg.Validate(), "invalid governance lever case " + i + " rejected");
        }

        // Invalid Slice D parameters do NOT throw when GovernanceEnabled == false (Slice A/B/C save compatibility).
        var sliceCCfg = new SimulationConfig
        {
            Chalcolithic = new ChalcolithicSettings
            {
                Enabled = true, WarfareEnabled = true, PolitiesEnabled = true, GovernanceEnabled = false,
                GovernanceBaseBandwidth = 0, AnnexMinStewards = 0, MeanReignYears = 0
            }
        };
        sliceCCfg.Validate(); checks++;

        // Reflection check: every Slice D field on ChalcolithicSettings and PolityCapitalState carries [OptionalField].
        string[] sliceDFields =
        {
            "GovernanceEnabled", "GovernanceBaseBandwidth", "GovernanceBandwidthPerSteward",
            "GovernanceDomesticStewardShare", "GovernanceDomesticStewardSynergy", "GovernanceComplexityGain",
            "GovernanceAccountingMultiplier", "MaxPoliticalStewardFraction", "BandwidthCostConfederacy",
            "BandwidthCostPatronClient", "BandwidthCostHegemonicClient", "BandwidthCostCoercedVassal",
            "BandwidthCostDirectAnnexed", "BandwidthIndirectDistanceSlope", "BandwidthDirectDistanceSlope",
            "BandwidthDirectDistanceQuad", "BandwidthDirectiveFortify", "BandwidthDirectiveExport",
            "BandwidthDirectiveLevy", "BandwidthDirectiveTribute", "IntegratedDirectiveDiscount",
            "OverextensionEnforcementExponent", "OverextensionLoyaltyPenaltyScale", "OverextensionDistanceSlope",
            "NonIntegratedDirectiveResentment", "AnnexMinComplexity", "AnnexMinStewards",
            "AnnexMaxEffectiveDistance", "AnnexMaxProjectedOverextension", "PeacefulAnnexMinLoyalty",
            "IntegratedExtractionFrictionFactor", "IntegratedTradeMarginReduction", "IntegratedTradeRangeBonus",
            "IntegratedDefenseShare", "ForcedNucleationBreachThreshold", "NucleationMaxEffectiveDistance",
            "NucleationCaptiveShare", "NucleationCapitalFreeShare", "HarshSubjugationInitialLoyalty",
            "MeanReignYears", "SuccessionShockBase", "LegitimacyRelaxRate", "ShockMemoryRelaxRate",
            "LegitimacyDefeatShock", "LegitimacyFamineShock", "PolityFractureLegitimacyThreshold",
            "CoreDeintegrationLegitimacyThreshold", "MartialShockTradeFriction"
        };
        foreach (string fname in sliceDFields)
        {
            var fi = typeof(ChalcolithicSettings).GetField(fname, BindingFlags.Public | BindingFlags.Instance);
            Check(fi != null && Attribute.IsDefined(fi, typeof(OptionalFieldAttribute)),
                "ChalcolithicSettings." + fname + " carries [OptionalField]");
        }
        foreach (string fname in new[] { "ReignYears", "Legitimacy", "SuccessionCount", "RecentShockSeverity", "LastEnforcementEfficacy", "ShockPostureApplied" })
        {
            var fi = typeof(PolityCapitalState).GetField(fname, BindingFlags.Public | BindingFlags.Instance);
            Check(fi != null && Attribute.IsDefined(fi, typeof(OptionalFieldAttribute)),
                "PolityCapitalState." + fname + " carries [OptionalField]");
        }

        // Simulated Slice-C save XML: strip all Slice D elements from serialized SimulationConfig.
        var serializer = new DataContractSerializer(typeof(SimulationConfig));
        string xml;
        using (var ms = new MemoryStream())
        {
            serializer.WriteObject(ms, new SimulationConfig
            {
                Chalcolithic = new ChalcolithicSettings { Enabled = true, WarfareEnabled = true, PolitiesEnabled = true, GovernanceEnabled = true }
            });
            xml = Encoding.UTF8.GetString(ms.ToArray());
        }
        string sliceCXml = xml;
        for (int i = 0; i < sliceDFields.Length; i++)
            sliceCXml = Regex.Replace(sliceCXml, "<" + sliceDFields[i] + ">.*?</" + sliceDFields[i] + ">", "", RegexOptions.Singleline);
        Check(!sliceCXml.Contains("<GovernanceEnabled>") && !sliceCXml.Contains("<MeanReignYears>"),
            "simulated Slice-C save XML omits all Slice D elements");

        using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(sliceCXml)))
        {
            var loaded = (SimulationConfig)serializer.ReadObject(ms);
            Check(loaded.Chalcolithic != null && loaded.Chalcolithic.Enabled
                && loaded.Chalcolithic.WarfareEnabled && loaded.Chalcolithic.PolitiesEnabled
                && !loaded.Chalcolithic.GovernanceEnabled,
                "Slice-C save deserializes with GovernanceEnabled=false");
            loaded.Validate(); checks++;
            Near(loaded.Chalcolithic.GovernanceBaseBandwidth, 2.0, "OnDeserializing restores GovernanceBaseBandwidth");
            Near(loaded.Chalcolithic.GovernanceAccountingMultiplier, 1.65, "OnDeserializing restores GovernanceAccountingMultiplier");
            Near(loaded.Chalcolithic.BandwidthCostDirectAnnexed, 2.20, "OnDeserializing restores BandwidthCostDirectAnnexed");
            Check(loaded.Chalcolithic.AnnexMinStewards == 4, "OnDeserializing restores AnnexMinStewards");
            Near(loaded.Chalcolithic.MeanReignYears, 22.0, "OnDeserializing restores MeanReignYears");
            Near(loaded.Chalcolithic.MartialShockTradeFriction, 0.15, "OnDeserializing restores MartialShockTradeFriction");
            loaded.Chalcolithic.GovernanceEnabled = true;
            loaded.Validate(); checks++;
        }

        // Simulated legacy PolityCapitalState XML missing the 6 Slice D optional fields restores clean defaults.
        var capSer = new DataContractSerializer(typeof(PolityCapitalState));
        string capXml;
        using (var ms = new MemoryStream())
        {
            capSer.WriteObject(ms, new PolityCapitalState
            {
                Camp = 105, BandwidthCapacity = 5.0, BandwidthLoad = 3.0, OverextensionRatio = 0.6,
                ReignYears = 12.0, Legitimacy = 0.42, SuccessionCount = 3, RecentShockSeverity = 0.5,
                LastEnforcementEfficacy = 0.7, ShockPostureApplied = 1
            });
            capXml = Encoding.UTF8.GetString(ms.ToArray());
        }
        foreach (string fname in new[] { "ReignYears", "Legitimacy", "SuccessionCount", "RecentShockSeverity", "LastEnforcementEfficacy", "ShockPostureApplied" })
            capXml = Regex.Replace(capXml, "<" + fname + ">.*?</" + fname + ">", "", RegexOptions.Singleline);
        using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(capXml)))
        {
            var capLoaded = (PolityCapitalState)capSer.ReadObject(ms);
            Check(capLoaded.Camp == 105 && capLoaded.SuccessionCount == 0 && capLoaded.ShockPostureApplied == 0,
                "PolityCapitalState OnDeserializing restores zero counters");
            Near(capLoaded.Legitimacy, 0.75, "PolityCapitalState OnDeserializing restores Legitimacy=0.75");
            Near(capLoaded.LastEnforcementEfficacy, 1.0, "PolityCapitalState OnDeserializing restores LastEnforcementEfficacy=1.0");
            Near(capLoaded.ReignYears, 0.0, "PolityCapitalState OnDeserializing restores ReignYears=0");
            Near(capLoaded.RecentShockSeverity, 0.0, "PolityCapitalState OnDeserializing restores RecentShockSeverity=0");
        }
    }

    // ---- 3. PhysicalStewardBandwidthZeroMana ----

    private static void PhysicalStewardBandwidthZeroMana()
    {
        var w = BuildWorld(true, true, true, true, players: 3, width: 28, height: 16, withResources: false, civic: true);
        var cap = AddNeolithicVillage(w, 0, 4, 8, population: 120);
        var sub1 = AddNeolithicVillage(w, 1, 6, 8, population: 70);
        var sub2 = AddNeolithicVillage(w, 2, 8, 8, population: 70);

        // Baseline without CivicGovernance: B_cap = B_0 = GovernanceBaseBandwidth * Clamp(pop/80, 0.35, 1.25).
        w.Config.Civic.Enabled = false;
        double b0 = w.Config.Chalcolithic.GovernanceBaseBandwidth * Numbers.Clamp(cap.Population / 80.0, 0.35, 1.25);
        Near(GovernanceEconomy.BandwidthCapacity(w, cap), b0, "without CivicGovernance, BandwidthCapacity equals personal-rule B_0");

        // Re-enable CivicGovernance: monotonic scaling with Stewards, CivicComplexity (C), and TokensAndAccounting (1.65x).
        w.Config.Civic.Enabled = true;
        GrantCivic(w, cap, complexity: 0.25, accounting: false, stewards: 0);
        double capS0 = GovernanceEconomy.BandwidthCapacity(w, cap);
        Near(capS0, b0, "zero Stewards equals B_0");

        SetRole(cap, WorkforceRoles.Steward, 3);
        double capS3 = GovernanceEconomy.BandwidthCapacity(w, cap);
        SetRole(cap, WorkforceRoles.Steward, 8);
        double capS8 = GovernanceEconomy.BandwidthCapacity(w, cap);
        SetRole(cap, WorkforceRoles.Steward, 14);
        double capS14 = GovernanceEconomy.BandwidthCapacity(w, cap);
        Check(capS0 < capS3 && capS3 < capS8 && capS8 < capS14,
            "BandwidthCapacity increases strictly monotonically with staffed Stewards");

        // Complexity monotonicity holding Stewards fixed (16 Stewards covers domestic RequiredStewards across C=0.20..0.85).
        GrantCivic(w, cap, complexity: 0.20, accounting: false, stewards: 16);
        double capC20 = GovernanceEconomy.BandwidthCapacity(w, cap);
        GrantCivic(w, cap, complexity: 0.55, accounting: false, stewards: 16);
        double capC55 = GovernanceEconomy.BandwidthCapacity(w, cap);
        GrantCivic(w, cap, complexity: 0.85, accounting: false, stewards: 16);
        double capC85 = GovernanceEconomy.BandwidthCapacity(w, cap);
        Check(capC20 < capC55 && capC55 < capC85,
            "BandwidthCapacity increases strictly monotonically with CivicComplexity (C)");

        // TokensAndAccounting multiplies per-effective-Steward administrative throughput by exact GovernanceAccountingMultiplier (1.65x),
        // and additionally lowers domestic RequiredStewards so total raw Steward flow rises even more than 1.65x.
        double EffectiveStewardFactor(WorldState world, Camp c)
        {
            var chCfg = world.Config.Chalcolithic;
            int sTot = CultivationEconomy.Workers(c, WorkforceRoles.Steward);
            double sDom = CivicGovernance.RequiredStewards(world, c);
            double sCore = Math.Min(sTot, chCfg.GovernanceDomesticStewardShare * sDom);
            double sPol = Math.Max(0.0, sTot - sCore);
            double sEff = chCfg.GovernanceDomesticStewardSynergy * sCore + sPol;
            double cov = 0.60 + 0.40 * CivicGovernance.CivicCoverage(world, c);
            double fAlign = Math.Sqrt(Math.Max(1.0, CivicGovernance.AlignmentFriction(world, c)));
            return sEff * cov / fAlign;
        }
        GrantCivic(w, cap, complexity: 0.60, accounting: false, stewards: 10);
        double flowNoAcc = GovernanceEconomy.BandwidthCapacity(w, cap) - b0;
        double weightNoAcc = EffectiveStewardFactor(w, cap);
        GrantCivic(w, cap, complexity: 0.60, accounting: true, stewards: 10);
        double flowWithAcc = GovernanceEconomy.BandwidthCapacity(w, cap) - b0;
        double weightWithAcc = EffectiveStewardFactor(w, cap);
        Check(flowNoAcc > 0.5 && flowWithAcc > flowNoAcc * w.Config.Chalcolithic.GovernanceAccountingMultiplier,
            "TokensAndAccounting increases raw Steward bandwidth flow beyond 1.65x via accounting multiplier + freed domestic Stewards");
        Near((flowWithAcc / weightWithAcc) / (flowNoAcc / weightNoAcc), w.Config.Chalcolithic.GovernanceAccountingMultiplier,
            "TokensAndAccounting scales per-effective-Steward administrative throughput by exact 1.65x", 1e-9);

        // Zero hoarded mana + SmoothCalendar dt-invariance (1x20yr == 2x10yr == 4x5yr).
        var g = PolityEconomy.EnsureGraph(w);
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = sub1.Id,
            Kind = PactKind.PatronClient, Form = TributeForm.StapleFood, AnnualBurdenShare = 0.08,
            Loyalty = 0.85, PatronCredibility = 0.85, FoundedDays = 0, LastUpdatedDays = w.Days,
            NonAggressionUntilDays = w.Days + 20000
        });
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = sub2.Id,
            Kind = PactKind.CoercedVassal, Form = TributeForm.PortableWealth, AnnualBurdenShare = 0.15,
            Loyalty = 0.75, PatronCredibility = 0.60, FoundedDays = 0, LastUpdatedDays = w.Days,
            NonAggressionUntilDays = w.Days + 20000
        });
        GovernanceEconomy.UpdateCapitalStates(w);
        byte[] snap = SaveCodec.Save(w);

        var w20 = SaveCodec.Load(snap);
        var w10 = SaveCodec.Load(snap);
        var w5 = SaveCodec.Load(snap);

        double initialCap = GovernanceEconomy.BandwidthCapacity(w20, w20.Camps[0]);
        double initialOmega = GovernanceEconomy.ComputeCapitalMetrics(w20, w20.Camps[0]).OverextensionRatio;
        Check(initialOmega > 0.1 && initialOmega < 0.8, "test capital has unused spare bandwidth capacity");

        GovernanceEconomy.AdvanceGenerationalCycling(w20, new TurnRecord(), 20.0);
        for (int i = 0; i < 2; i++) GovernanceEconomy.AdvanceGenerationalCycling(w10, new TurnRecord(), 10.0);
        for (int i = 0; i < 4; i++) GovernanceEconomy.AdvanceGenerationalCycling(w5, new TurnRecord(), 5.0);

        bool ok20 = GovernanceEconomy.TryFindCapitalState(w20, cap.Id, out var st20);
        bool ok10 = GovernanceEconomy.TryFindCapitalState(w10, cap.Id, out var st10);
        bool ok5 = GovernanceEconomy.TryFindCapitalState(w5, cap.Id, out var st5);
        Check(ok20 && ok10 && ok5, "CapitalStates maintained across all dt splits");

        // Zero hoarding: unused spare bandwidth never accumulates into next-turn capacity!
        Near(st20.BandwidthCapacity, initialCap, "unused bandwidth never hoards into capacity across 20yr", 1e-12);
        Near(st10.BandwidthCapacity, initialCap, "unused bandwidth never hoards into capacity across 2x10yr", 1e-12);
        Near(st5.BandwidthCapacity, initialCap, "unused bandwidth never hoards into capacity across 4x5yr", 1e-12);

        // Exact dt-invariance of Omega and EnforcementEfficacy across 1x20, 2x10, 4x5!
        Near(st20.OverextensionRatio, initialOmega, "1x20yr Omega invariant", 1e-12);
        Near(st10.OverextensionRatio, st20.OverextensionRatio, "2x10yr Omega matches 1x20yr", 1e-12);
        Near(st5.OverextensionRatio, st20.OverextensionRatio, "4x5yr Omega matches 1x20yr", 1e-12);
        Near(st10.LastEnforcementEfficacy, st20.LastEnforcementEfficacy, "2x10yr EnforcementEfficacy matches 1x20yr", 1e-12);
        Near(st5.LastEnforcementEfficacy, st20.LastEnforcementEfficacy, "4x5yr EnforcementEfficacy matches 1x20yr", 1e-12);
    }

    // ---- 4. BandwidthCostHierarchyAndCorridorRelief ----

    private static void BandwidthCostHierarchyAndCorridorRelief()
    {
        var wLand = BuildWorld(true, true, true, true, players: 2, width: 36, height: 16, withResources: false, civic: true);
        var capLand = AddNeolithicVillage(wLand, 0, 4, 8, population: 120);
        var subLand = AddNeolithicVillage(wLand, 1, 10, 8, population: 80); // hex distance = 6
        Check(wLand.Map.Distance(capLand.Tile, subLand.Tile) == 6, "overland test hex distance == 6");

        double dLand = GovernanceEconomy.EffectiveDistance(wLand, capLand, subLand, out bool reachLand, out bool rivLand, out bool seaLand);
        Check(reachLand && !rivLand && !seaLand, "overland pair reachable without water corridor");
        Near(dLand, 6.0, "flat overland d_eff == 6.0", 1e-6);

        var cfg = wLand.Config;
        double cConf2 = GovernanceEconomy.ConfederacyBandwidthCost(cfg, 2);
        double cConf5 = GovernanceEconomy.ConfederacyBandwidthCost(cfg, 5);
        double cConf12 = GovernanceEconomy.ConfederacyBandwidthCost(cfg, 12);
        double cPatron = GovernanceEconomy.PactBandwidthCost(cfg, PactKind.PatronClient, false, SubordinateDirective.None, dLand);
        double cHeg = GovernanceEconomy.PactBandwidthCost(cfg, PactKind.HegemonicClient, false, SubordinateDirective.None, dLand);
        double cVassal = GovernanceEconomy.PactBandwidthCost(cfg, PactKind.CoercedVassal, false, SubordinateDirective.None, dLand);
        double cAnnex = GovernanceEconomy.PactBandwidthCost(cfg, PactKind.DirectAnnexed, true, SubordinateDirective.None, dLand);
        double cAnnexDir = GovernanceEconomy.PactBandwidthCost(cfg, PactKind.DirectAnnexed, true, SubordinateDirective.LevyMobilization, dLand);

        Near(cConf2, 0.15, "2-member Confederacy bandwidth cost == 0.15");
        Near(cConf12, 0.15 * 1.40, "12-member Confederacy bandwidth cost == 0.21", 1e-9);
        Check(cConf2 < cConf5 && cConf5 < cConf12 && cConf12 < 0.5 * cPatron
            && cPatron < cHeg && cHeg < cVassal && cVassal * 4.0 < cAnnex && cAnnex < cAnnexDir,
            "strict progressive bandwidth cost hierarchy: Confederacy(2<5<12) << Patron < Hegemonic < CoercedVassal << DirectAnnexed < DirectAnnexed+Directive");
        Near(cAnnex, 2.20 * (1.0 + 0.22 * 6.0 + 0.025 * 36.0), "overland DirectAnnexed matches quadratic formula (~7.084)", 1e-9);

        // Directive surcharges & 0.65x integrated discount.
        double sFortInd = GovernanceEconomy.DirectiveBandwidthSurcharge(cfg, SubordinateDirective.FortifyPriority, dLand, false);
        double sTribInd = GovernanceEconomy.DirectiveBandwidthSurcharge(cfg, SubordinateDirective.TributeFocus, dLand, false);
        double sExpInd = GovernanceEconomy.DirectiveBandwidthSurcharge(cfg, SubordinateDirective.ExportCopperOrCraft, dLand, false);
        double sLevyInd = GovernanceEconomy.DirectiveBandwidthSurcharge(cfg, SubordinateDirective.LevyMobilization, dLand, false);
        double sLevyInt = GovernanceEconomy.DirectiveBandwidthSurcharge(cfg, SubordinateDirective.LevyMobilization, dLand, true);
        Check(sFortInd < sTribInd && sTribInd < sExpInd && sExpInd < sLevyInd,
            "directive surcharge hierarchy: Fortify < Tribute < Export < Levy");
        Near(sLevyInt / sLevyInd, cfg.Chalcolithic.IntegratedDirectiveDiscount,
            "DirectlyIntegrated towns receive exact 0.65x directive surcharge discount", 1e-9);

        // Shared river basin relief (0.50x distance -> d_eff = 3.0 at hex d = 6).
        var wRiv = BuildWorld(true, true, true, true, players: 2, width: 36, height: 16, withResources: false, civic: true);
        var capRiv = AddNeolithicVillage(wRiv, 0, 4, 8, population: 120);
        var subRiv = AddNeolithicVillage(wRiv, 1, 10, 8, population: 80);
        AddRiverChain(wRiv, 4, 8, 6);
        double dRiv = GovernanceEconomy.EffectiveDistance(wRiv, capRiv, subRiv, out bool reachRiv, out bool sameRiv, out bool sameSeaRiv);
        Check(reachRiv && sameRiv && !sameSeaRiv, "river chain produces river corridor");
        Near(dRiv, 3.0, "shared river basin cuts d_eff to 0.50x (3.0)", 1e-6);

        var pAnnexLand = new TributePact { OverlordCamp = capLand.Id, SubordinateCamp = subLand.Id, Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true };
        var pAnnexRiv = new TributePact { OverlordCamp = capRiv.Id, SubordinateCamp = subRiv.Id, Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true };
        double costAnnexLand = GovernanceEconomy.PactBandwidthCost(wLand, capLand, subLand, pAnnexLand);
        double costAnnexRiv = GovernanceEconomy.PactBandwidthCost(wRiv, capRiv, subRiv, pAnnexRiv);
        Near(costAnnexRiv, 2.20 * (1.0 + 0.22 * 3.0 + 0.025 * 9.0), "river DirectAnnexed cost matches ~4.147", 1e-6);
        Check(costAnnexRiv < costAnnexLand * 0.62, "river corridor cuts DirectAnnexed cost sharply vs equidistant overland");

        // Shared Sailing sea corridor relief (0.45x distance -> d_eff = 2.7 at hex d = 6).
        var wSea = BuildWorld(true, true, true, true, players: 2, width: 36, height: 16, withResources: false, civic: true);
        wSea.Config.CorrectedAquaticSeasonalPressureEnabled = true;
        wSea.Config.NeolithicFishingEnabled = true;
        wSea.Config.NeolithicSailingEnabled = true;
        var capSea = AddNeolithicVillage(wSea, 0, 4, 8, population: 120, sailing: true);
        var subSea = AddNeolithicVillage(wSea, 1, 10, 8, population: 80, sailing: true);
        AddSeaChannelRow(wSea, 3, 11, 9);
        double dSea = GovernanceEconomy.EffectiveDistance(wSea, capSea, subSea, out bool reachSea, out bool sameRivSea, out bool sameSea);
        Check(reachSea && !sameRivSea && sameSea, "coastal Shallows with Sailing produces sea corridor");
        Near(dSea, 6.0 * cfg.Chalcolithic.SailingTransportCostMultiplier, "Sailing sea cuts d_eff to 0.45x (2.7)", 1e-6);

        var pAnnexSea = new TributePact { OverlordCamp = capSea.Id, SubordinateCamp = subSea.Id, Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true };
        double costAnnexSea = GovernanceEconomy.PactBandwidthCost(wSea, capSea, subSea, pAnnexSea);
        Check(costAnnexSea < costAnnexRiv && costAnnexRiv < costAnnexLand,
            "DirectAnnexed bandwidth cost strictly ordered: Sailing sea < river basin << overland");
    }

    // ---- 5. OverextensionDegradationAndCorePlusRing ----

    private static void OverextensionDegradationAndCorePlusRing()
    {
        var w = BuildWorld(true, true, true, true, players: 5, width: 36, height: 16, withResources: true, civic: true);
        // Disable succession interference to isolate pure overextension feedback.
        w.Config.Chalcolithic.MeanReignYears = 60.0;

        var cap = AddNeolithicVillage(w, 0, 4, 8, population: 140, copperWorking: true);
        var core = AddNeolithicVillage(w, 1, 6, 8, population: 80, copperWorking: true); // d = 2, river -> d_eff = 1.0
        var far1 = AddNeolithicVillage(w, 2, 10, 8, population: 70, copperWorking: false); // d = 6 overland
        var far2 = AddNeolithicVillage(w, 3, 11, 6, population: 70, copperWorking: false); // d = 7 overland
        var far3 = AddNeolithicVillage(w, 4, 11, 10, population: 70, copperWorking: false); // d = 7 overland

        AddRiverChain(w, 4, 8, 2); // river connects ONLY cap <-> core
        GrantCivic(w, cap, complexity: 0.60, accounting: true, stewards: 12);
        cap.EconomyAutomationTurns = 0; // hold Steward count fixed to test pure overextension feedback
        SetRole(cap, WorkforceRoles.Retinue, 8);
        cap.Inventory.CopperWeapons = 8;

        foreach (var c in w.Camps)
        {
            c.PlantFood = 90000;
            SeedLocalResources(w, c);
        }

        var g = PolityEconomy.EnsureGraph(w);
        var corePact = new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = core.Id,
            Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true, Form = TributeForm.StapleFood,
            AnnualBurdenShare = 0.14, Loyalty = 0.72, PatronCredibility = 0.75,
            FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 20000,
            DefensiveLevyOwed = true, FamineReliefPromised = true
        };
        g.Pacts.Add(corePact);

        var farPacts = new List<TributePact>();
        foreach (var far in new[] { far1, far2, far3 })
        {
            var fp = new TributePact
            {
                Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = far.Id,
                Kind = PactKind.CoercedVassal, DirectlyIntegrated = false, Form = TributeForm.PortableWealth,
                AnnualBurdenShare = 0.24, Loyalty = 0.48, PatronCredibility = 0.30,
                DirectiveKind = (int)SubordinateDirective.LevyMobilization, // heavy distant directive pushes Omega >> 1.5!
                FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 20000
            };
            g.Pacts.Add(fp);
            farPacts.Add(fp);
        }

        GovernanceEconomy.UpdateCapitalStates(w);
        var metrics = GovernanceEconomy.ComputeCapitalMetrics(w, cap);
        Check(metrics.OverextensionRatio > 1.4,
            "capital with annexed core + 3 directed distant vassals is strongly overextended (Omega=" + F(metrics.OverextensionRatio) + ")");
        double expectedEta = Numbers.Clamp(Math.Pow(metrics.OverextensionRatio, -w.Config.Chalcolithic.OverextensionEnforcementExponent), 0.25, 1.0);
        Near(metrics.EnforcementEfficacy, expectedEta, "EnforcementEfficacy matches smooth power law Omega^-p", 1e-9);
        Check(metrics.EnforcementEfficacy < 0.75, "overextension materially degrades enforcement efficacy");

        double penCore = GovernanceEconomy.OverextensionPenalty(w, cap, corePact);
        double penFar = GovernanceEconomy.OverextensionPenalty(w, cap, farPacts[0]);
        Check(penCore > 0 && penFar > penCore * 1.5,
            "distance-amplified overextension penalty hits distant indirect vassal much harder than compact annexed core (" + F(penFar, "F3") + " vs " + F(penCore, "F3") + ")");

        double compFull = GovernanceEconomy.EffectiveComplianceMultiplier(w, farPacts[0], 1.0);
        double compOver = GovernanceEconomy.EffectiveComplianceMultiplier(w, farPacts[0], metrics.EnforcementEfficacy);
        Check(compOver <= compFull && compOver <= 0.50 + 0.50 * metrics.EnforcementEfficacy + 1e-9,
            "overextension smoothly degrades effective tribute compliance ceiling");

        // Advance turns: distant indirect vassals break away FIRST while the compact river-linked annexed core holds!
        var resolver = new TurnResolver(new PhaseExecution(1));
        int distantSecessions = 0;
        for (int turn = 0; turn < 5; turn++)
        {
            var rec = resolver.Resolve(w, new Dictionary<int, List<Order>>());
            if (rec.PolityReports != null)
                distantSecessions += rec.PolityReports.Count(r =>
                    (r.Kind == "VassalSeceded" || r.Kind == "SuccessionFracture") && r.ActorCamp != core.Id);
        }

        int farRemaining = new[] { far1.Id, far2.Id, far3.Id }.Count(id => PolityEconomy.OverlordOf(w, id) == cap.Id);
        var coreAfter = PolityEconomy.OverlordPactOf(w, core.Id);
        Check(farRemaining < 3 || distantSecessions > 0,
            "overextension causes distant indirect vassals to shed/secede (remaining=" + farRemaining + ", secessions=" + distantSecessions + ")");
        Check(coreAfter != null && coreAfter.OverlordCamp == cap.Id && coreAfter.DirectlyIntegrated,
            "compact river-linked DirectlyIntegrated core town holds while outer ring fractures");
    }

    // ---- 6. DirectivesDemandControlAndSurvivalSanctity ----

    private static void DirectivesDemandControlAndSurvivalSanctity()
    {
        // Part A: Spec formulas & all 4 directives steer DemandControl / levies scaled by eta_enf.
        var w = BuildWorld(true, true, true, true, players: 2, width: 24, height: 16, withResources: true, trade: true, civic: true);
        var cap = AddNeolithicVillage(w, 0, 5, 8, population: 150, copperWorking: true);
        var sub = AddNeolithicVillage(w, 1, 7, 8, population: 120, copperWorking: true, construction: true);
        GrantCivic(w, cap, complexity: 0.65, accounting: true, stewards: 10);
        GrantCivic(w, sub, complexity: 0.40, accounting: false, stewards: 2);
        SeedLocalResources(w, cap, stone: 500, clay: 500, wood: 1400);
        SeedLocalResources(w, sub, stone: 500, clay: 500, wood: 1400);
        AddCopperBody(w, sub.Tile, 1, quantity: 60000, parts: 3000);
        CopperEconomy.CommitSmelter(w, sub, 3.0, w.Days);
        sub.Inventory.CopperOre = 30.0;
        sub.Inventory.CopperIngots = 2.0;
        sub.Inventory.HousingMaterial = 60.0;
        sub.Inventory.Cloth = 360.0;
        sub.PlantFood = 70000;
        sub.SecurityPosture = SecurityPosture.Normal;

        var g = PolityEconomy.EnsureGraph(w);
        var pactInt = new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = sub.Id,
            Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true, Form = TributeForm.PortableWealth,
            AnnualBurdenShare = 0.14, Loyalty = 0.80, PatronCredibility = 0.80,
            FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 20000,
            DefensiveLevyOwed = true, FamineReliefPromised = true
        };
        g.Pacts.Add(pactInt);

        // Verify DirectiveSpecFor exact scaling at eta = 1.0 vs eta = 0.35.
        pactInt.DirectiveKind = (int)SubordinateDirective.FortifyPriority;
        var specFort10 = GovernanceEconomy.DirectiveSpecFor(w, pactInt, 1.0);
        var specFort35 = GovernanceEconomy.DirectiveSpecFor(w, pactInt, 0.35);
        Near(specFort10.FortifyPriorityMultiplier, 3.0, "FortifyPriority multiplier at eta=1");
        Near(specFort10.FortifyContinuityGapShare, 0.50, "FortifyPriority continuity gap share at eta=1");
        Check(specFort10.FortifyPriorityMultiplier > specFort35.FortifyPriorityMultiplier
            && specFort10.FortifyContinuityGapShare > specFort35.FortifyContinuityGapShare,
            "FortifyPriority scales smoothly with enforcement efficacy eta");

        pactInt.DirectiveKind = (int)SubordinateDirective.ExportCopperOrCraft;
        var specExp10 = GovernanceEconomy.DirectiveSpecFor(w, pactInt, 1.0);
        var specExp35 = GovernanceEconomy.DirectiveSpecFor(w, pactInt, 0.35);
        Near(specExp10.ExportPriorityMultiplier, 2.8, "ExportCopperOrCraft priority multiplier at eta=1");
        Near(specExp10.CapitalTradeAffinityBonus, 0.15, "ExportCopperOrCraft trade affinity bonus at eta=1");
        Check(specExp10.ExportPriorityMultiplier > specExp35.ExportPriorityMultiplier,
            "ExportCopperOrCraft scales with eta");

        pactInt.DirectiveKind = (int)SubordinateDirective.LevyMobilization;
        var specLevy10 = GovernanceEconomy.DirectiveSpecFor(w, pactInt, 1.0);
        var specLevy35 = GovernanceEconomy.DirectiveSpecFor(w, pactInt, 0.35);
        Near(specLevy10.LevyRetinueTargetFraction, 0.10, "LevyMobilization retinue target at eta=1");
        Check(specLevy10.LevyRetinueTargetFraction > specLevy35.LevyRetinueTargetFraction,
            "LevyMobilization retinue target scales with eta");

        pactInt.DirectiveKind = (int)SubordinateDirective.TributeFocus;
        var specTrib10 = GovernanceEconomy.DirectiveSpecFor(w, pactInt, 1.0);
        var specTrib35 = GovernanceEconomy.DirectiveSpecFor(w, pactInt, 0.35);
        Near(specTrib10.DevelopmentThrottleFactor, 0.35, "TributeFocus dev throttle at eta=1");
        Near(specTrib10.ComplianceFloorBonus, 0.20, "TributeFocus compliance bonus at eta=1");
        Check(specTrib10.DevelopmentThrottleFactor < specTrib35.DevelopmentThrottleFactor,
            "TributeFocus throttle scales with eta");

        // DemandControl steering across all 4 directives!
        (EconomicIntent Intent, ProductionOrder Prod, DemandController.Allocation Alloc) PlanWithDirective(
            WorldState world, Camp target, GovernanceDirectiveSpec spec, double[] tributeExports = null)
        {
            var view = target.WithPrivateInventory();
            view.TributeExports = tributeExports;
            view.PolityObligation = new PolityTurnObligation
            {
                OverlordCamp = cap.Id,
                PactId = pactInt.Id,
                PactKind = pactInt.Kind,
                Form = pactInt.Form,
                DirectlyIntegrated = spec.DirectlyIntegrated,
                ActiveDirectiveKind = (int)spec.Directive,
                EnforcementEfficacy = spec.EnforcementEfficacy,
                DirectiveSpec = spec
            };
            var intent = EconomicAllocationStrategy.Plan(world, view, EconomicIntent.From(view), out var prod, out var alloc);
            return (intent, prod, alloc);
        }

        var basePlan = PlanWithDirective(w, sub, GovernanceDirectiveSpec.None);

        // 1. FortifyPriority steers fortification build/continuity allocation higher than None.
        var fortPlan10 = PlanWithDirective(w, sub, specFort10);
        var fortPlan35 = PlanWithDirective(w, sub, specFort35);
        double fortBuildBase = basePlan.Prod != null ? basePlan.Prod.FortificationConstruction : 0.0;
        double fortBuild10 = fortPlan10.Prod != null ? fortPlan10.Prod.FortificationConstruction : 0.0;
        double fortBuild35 = fortPlan35.Prod != null ? fortPlan35.Prod.FortificationConstruction : 0.0;
        double fortGrantBase = basePlan.Alloc.Requests.Where(r => r.Good == CraftGood.FortificationConstruction).Sum(r => r.Granted);
        double fortGrant10 = fortPlan10.Alloc.Requests.Where(r => r.Good == CraftGood.FortificationConstruction).Sum(r => r.Granted);
        Check(fortBuild10 > fortBuildBase + 1e-6 || fortGrant10 > fortGrantBase + 1e-6,
            "FortifyPriority elevates fortification construction in DemandControl (build " + F(fortBuildBase) + "->" + F(fortBuild10) + ", grant " + F(fortGrantBase) + "->" + F(fortGrant10) + ")");
        Check(fortBuild10 + 1e-6 >= fortBuild35, "FortifyPriority allocation is monotonic in eta_enf");

        // 2. ExportCopperOrCraft boosts copper/craft export priority/ceilings in DemandControl.
        var expPlan10 = PlanWithDirective(w, sub, specExp10);
        double expPriBase = basePlan.Alloc.Requests
            .Where(r => r.Good == CraftGood.CopperSmelting || r.Good == CraftGood.CopperTools || r.Good == CraftGood.Cloth)
            .Select(r => r.PriorityScore).DefaultIfEmpty(0).Max();
        double expPri10 = expPlan10.Alloc.Requests
            .Where(r => r.Good == CraftGood.CopperSmelting || r.Good == CraftGood.CopperTools || r.Good == CraftGood.Cloth)
            .Select(r => r.PriorityScore).DefaultIfEmpty(0).Max();
        double expGrantBase = basePlan.Alloc.Requests
            .Where(r => r.Good == CraftGood.CopperSmelting || r.Good == CraftGood.CopperTools)
            .Sum(r => r.Granted);
        double expGrant10 = expPlan10.Alloc.Requests
            .Where(r => r.Good == CraftGood.CopperSmelting || r.Good == CraftGood.CopperTools)
            .Sum(r => r.Granted);
        Check(expPri10 > expPriBase + 1e-6 || expGrant10 > expGrantBase + 1e-6,
            "ExportCopperOrCraft raises copper/craft export priority or output in DemandControl");

        // 3. LevyMobilization lifts Retinue staffing in DemandControl AND overlord levy contribution.
        var levyPlan10 = PlanWithDirective(w, sub, specLevy10);
        var levyPlan35 = PlanWithDirective(w, sub, specLevy35);
        int retBase = StaffCount(basePlan.Intent, WorkforceRoles.Retinue);
        int ret10 = StaffCount(levyPlan10.Intent, WorkforceRoles.Retinue);
        int ret35 = StaffCount(levyPlan35.Intent, WorkforceRoles.Retinue);
        Check(ret10 > retBase && ret10 >= ret35,
            "LevyMobilization lifts Retinue staffing scaled by eta (" + retBase + " -> " + ret35 + " -> " + ret10 + ")");

        pactInt.DirectiveKind = (int)SubordinateDirective.None;
        double levyBase = GovernanceEconomy.SubordinateLevyContribution(w, pactInt, 1.0);
        pactInt.DirectiveKind = (int)SubordinateDirective.LevyMobilization;
        double levyDir10 = GovernanceEconomy.SubordinateLevyContribution(w, pactInt, 1.0);
        double levyDir35 = GovernanceEconomy.SubordinateLevyContribution(w, pactInt, 0.35);
        Check(levyDir10 > levyBase && levyDir10 > levyDir35,
            "LevyMobilization boosts overlord levy contribution scaled by eta (" + F(levyBase, "F3") + " -> " + F(levyDir10, "F3") + ")");

        // 4. TributeFocus throttles discretionary Development to protect active tribute exports & lifts compliance.
        int craftCount = Enum.GetValues(typeof(CraftGood)).Length;
        var tribExports = new double[craftCount];
        tribExports[(int)CraftGood.Cloth] = 15.0;
        var baseTribPlan = PlanWithDirective(w, sub, GovernanceDirectiveSpec.None, tribExports);
        var focTribPlan = PlanWithDirective(w, sub, specTrib10, tribExports);
        double devBase = baseTribPlan.Alloc.Requests.Where(r => r.Class == DemandController.ServiceClass.Development && !r.DevelopmentPlant && !r.DevelopmentAnimal).Sum(r => r.Granted);
        double devFoc = focTribPlan.Alloc.Requests.Where(r => r.Class == DemandController.ServiceClass.Development && !r.DevelopmentPlant && !r.DevelopmentAnimal).Sum(r => r.Granted);
        Check(devFoc <= devBase + 1e-6,
            "TributeFocus throttles or caps non-food discretionary Development (" + F(devBase) + " -> " + F(devFoc) + ")");

        pactInt.Loyalty = 0.35; // dubious band (< VassalDubiousThreshold 0.50) so baseline compliance < 1.0
        pactInt.DirectiveKind = (int)SubordinateDirective.None;
        double phiNone = GovernanceEconomy.EffectiveComplianceMultiplier(w, pactInt, 1.0);
        pactInt.DirectiveKind = (int)SubordinateDirective.TributeFocus;
        double phiFoc = GovernanceEconomy.EffectiveComplianceMultiplier(w, pactInt, 1.0);
        Check(phiFoc > phiNone + 0.15, "TributeFocus raises effective tribute compliance multiplier");

        // Part B: Survival meal & Protected clothing sanctity under acute scarcity across ALL 4 directives!
        var wScarcity = BuildWorld(true, true, true, true, players: 2, width: 24, height: 16, withResources: true, civic: true);
        var capSc = AddNeolithicVillage(wScarcity, 0, 5, 8, population: 120);
        var subSc = AddNeolithicVillage(wScarcity, 1, 7, 8, population: 90, copperWorking: true, construction: true);
        SeedLocalResources(wScarcity, subSc);
        AddCopperBody(wScarcity, subSc.Tile, 1);
        CopperEconomy.CommitSmelter(wScarcity, subSc, 2.0, wScarcity.Days);
        // Strip food & cloth stocks and tighten local tile food so almost all workers are needed for Survival + Protected!
        subSc.PlantFood = 0;
        subSc.AnimalFood = 0;
        subSc.AquaticFood = 0;
        subSc.Inventory.Cloth = 0;
        subSc.Inventory.AnimalFabric = 0;
        foreach (int tid in wScarcity.Map.Radius(subSc.Tile, 2))
        {
            var t = wScarcity.Tiles[tid];
            t.Food = 90;
            t.PotentialFood = 900;
            for (int s = 0; s < 4; s++) { t.Seasons[s].MaxFood = 90; t.Seasons[s].MaxPotentialFood = 900; }
        }
        var scBase = PlanWithDirective(wScarcity, subSc, GovernanceDirectiveSpec.None);
        int baseFoodW = FoodWorkers(scBase.Alloc);
        double baseExpectedFood = scBase.Alloc.ExpectedSupply;
        double baseProtectedCloth = scBase.Alloc.ElderAction != null ? scBase.Alloc.ElderAction.ClothingUnits : 0.0;

        foreach (var spec in new[] { specFort10, specExp10, specLevy10, specTrib10 })
        {
            var scDir = PlanWithDirective(wScarcity, subSc, spec);
            Check(FoodWorkers(scDir.Alloc) >= baseFoodW && scDir.Alloc.ExpectedSupply >= baseExpectedFood - 1e-6,
                "Directive " + spec.Directive + " NEVER starves Survival meal labor/supply under famine");
            double dirCloth = scDir.Alloc.ElderAction != null ? scDir.Alloc.ElderAction.ClothingUnits : 0.0;
            Check(dirCloth >= baseProtectedCloth - 1e-6,
                "Directive " + spec.Directive + " NEVER reduces Protected clothing allocation under scarcity");
        }

        // Part C: Resentment asymmetry & PatronClient legality matrix.
        var pactInd = new TributePact { OverlordCamp = cap.Id, SubordinateCamp = sub.Id, Kind = PactKind.CoercedVassal, DirectlyIntegrated = false };
        var pactPatron = new TributePact { OverlordCamp = cap.Id, SubordinateCamp = sub.Id, Kind = PactKind.PatronClient, DirectlyIntegrated = false };

        pactInt.DirectiveKind = (int)SubordinateDirective.LevyMobilization;
        pactInd.DirectiveKind = (int)SubordinateDirective.LevyMobilization;
        Near(GovernanceEconomy.DirectiveResentment(w, pactInt), 0.0, "DirectlyIntegrated town incurs ZERO directive resentment");
        Near(GovernanceEconomy.DirectiveResentment(w, pactInd), w.Config.Chalcolithic.NonIntegratedDirectiveResentment,
            "non-integrated vassal incurs NonIntegratedDirectiveResentment (0.08)");
        pactInd.DirectiveKind = (int)SubordinateDirective.TributeFocus;
        Near(GovernanceEconomy.DirectiveResentment(w, pactInd), w.Config.Chalcolithic.NonIntegratedDirectiveResentment + 0.06,
            "non-integrated vassal under TributeFocus incurs extra +0.06 resentment");

        Check(GovernanceEconomy.IsDirectiveAllowed(pactPatron, SubordinateDirective.None)
            && GovernanceEconomy.IsDirectiveAllowed(pactPatron, SubordinateDirective.FortifyPriority)
            && !GovernanceEconomy.IsDirectiveAllowed(pactPatron, SubordinateDirective.ExportCopperOrCraft)
            && !GovernanceEconomy.IsDirectiveAllowed(pactPatron, SubordinateDirective.LevyMobilization)
            && !GovernanceEconomy.IsDirectiveAllowed(pactPatron, SubordinateDirective.TributeFocus),
            "PatronClient allows ONLY None and FortifyPriority directives");
    }

    // ---- 7. EarlyHarshSubjugationDeterrenceRequirement ----

    private static void EarlyHarshSubjugationDeterrenceRequirement()
    {
        var w = BuildWorld(true, true, true, true, players: 2, width: 24, height: 16, withResources: true, physicalDemography: false, civic: true);
        w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
        w.Config.Chalcolithic.MeanReignYears = 60.0;
        w.Config.Chalcolithic.SuccessionShockBase = 0.0; // isolate pure Retinue deterrence from succession shocks

        var warlord = AddNeolithicVillage(w, 0, 6, 8, population: 190, copperWorking: true);
        var target = AddNeolithicVillage(w, 1, 8, 8, population: 55, copperWorking: false);
        GrantCivic(w, warlord, complexity: 0.20, accounting: false, stewards: 1, stratification: 0.55);
        warlord.CivicMartialEthos = 0.60;
        SetRole(warlord, WorkforceRoles.Retinue, 34);
        warlord.Inventory.CopperWeapons = 38;
        warlord.SecurityPosture = SecurityPosture.MartialAusterity;
        warlord.PlantFood = 120000;
        target.PlantFood = 70000;
        target.TributePosture = TributeResponsePosture.Resist;
        SeedLocalResources(w, warlord);
        SeedLocalResources(w, target);
        Remember(w, warlord, target, populateIntel: true);
        Remember(w, target, warlord, populateIntel: true);

        // Low-civic warlord lacking TokensAndAccounting CANNOT Direct-Annex!
        Check(!GovernanceEconomy.CanDirectAnnex(w, warlord, target, peaceful: false, out string denyReason),
            "low-civic warlord lacking TokensAndAccounting cannot Direct-Annex");
        var builder = new AgentObservationBuilder();
        var obs = builder.Build(w, 0);
        Check(OrderRules.Validate(obs, new Order(OrderKind.AnnexOrSubjugate, warlord.Id, target.Id, -1, (int)ConquestMode.ConquerAnnex)) != null,
            "OrderRules rejects ConquerAnnex for low-civic warlord");
        Check(OrderRules.Validate(obs, new Order(OrderKind.AnnexOrSubjugate, warlord.Id, target.Id, -1, (int)ConquestMode.ConquerHarshSubjugate)) == null,
            "OrderRules accepts ConquerHarshSubjugate for low-civic warlord");

        // Resolve decisive ConquerHarshSubjugate campaign.
        var resolver = new TurnResolver(new PhaseExecution(1));
        var rec = resolver.Resolve(w, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.AnnexOrSubjugate, warlord.Id, target.Id, -1, (int)ConquestMode.ConquerHarshSubjugate) }
        });
        Check(rec.Raids != null && rec.Raids.Any(r => r.Attacker == warlord.Id && r.Defender == target.Id
            && r.BreachIntensity >= w.Config.Chalcolithic.VassalSubjugationBreachThreshold),
            "ConquerHarshSubjugate executes decisive coercive raid");

        var pact = PolityEconomy.OverlordPactOf(w, target.Id);
        Check(pact != null && pact.OverlordCamp == warlord.Id && pact.Kind == PactKind.CoercedVassal && !pact.DirectlyIntegrated,
            "decisive ConquerHarshSubjugate imposes indirect CoercedVassal pact");
        Near(pact.AnnualBurdenShare, w.Config.Chalcolithic.TributeTierHeavy,
            "HarshSubjugation imposes TributeTierHeavy (0.24)", 1e-6);
        Check(pact.Loyalty <= w.Config.Chalcolithic.VassalDubiousThreshold,
            "HarshSubjugation starts with dubious Loyalty <= 0.50 (" + F(pact.Loyalty, "F3") + ")");

        // Normalize starting harsh loyalty to 0.35 and compare holding strong Retinue deterrence vs withdrawing Retinue!
        pact.Loyalty = w.Config.Chalcolithic.HarshSubjugationInitialLoyalty;
        pact.NonAggressionUntilDays = w.Days;
        byte[] snap = SaveCodec.Save(w);

        var wHeld = SaveCodec.Load(snap);
        var wHeldOv = wHeld.Camps.Single(c => c.Id == warlord.Id);
        var wHeldTgt = wHeld.Camps.Single(c => c.Id == target.Id);
        wHeldOv.EconomyAutomationTurns = 0;
        wHeldOv.SecurityPosture = SecurityPosture.MartialAusterity;
        SetRole(wHeldOv, WorkforceRoles.Retinue, 38);
        wHeldOv.Inventory.CopperWeapons = 40;
        wHeldOv.Inventory.Pots = 300;
        wHeldTgt.Inventory.Pots = 200;

        var wDrop = SaveCodec.Load(snap);
        var wDropOv = wDrop.Camps.Single(c => c.Id == warlord.Id);
        var wDropTgt = wDrop.Camps.Single(c => c.Id == target.Id);
        wDropOv.EconomyAutomationTurns = 0;
        wDropOv.SecurityPosture = SecurityPosture.Normal;
        SetRole(wDropOv, WorkforceRoles.Retinue, 0);
        wDropOv.Inventory.CopperWeapons = 0;
        wDropOv.Inventory.Pots = 300;
        wDropTgt.Inventory.Pots = 200;

        var heldEvents = new List<string>();
        for (int turn = 0; turn < 4; turn++)
        {
            foreach (var c in wHeld.Camps) c.PlantFood = Math.Max(c.PlantFood, 50000);
            foreach (var c in wDrop.Camps) c.PlantFood = Math.Max(c.PlantFood, 50000);
            var recH = resolver.Resolve(wHeld, new Dictionary<int, List<Order>>());
            if (recH.PolityReports != null)
                foreach (var pr in recH.PolityReports) heldEvents.Add("t" + turn + ":" + pr.Kind + "(" + F(pr.Quantity, "F2") + ")");
            resolver.Resolve(wDrop, new Dictionary<int, List<Order>>());
        }

        GovernanceEconomy.TryFindCapitalState(wHeld, warlord.Id, out var heldCapSt);
        var heldPactAfter = PolityEconomy.OverlordPactOf(wHeld, target.Id);
        Check(PolityEconomy.OverlordOf(wHeld, target.Id) == warlord.Id,
            "HarshSubjugation holds when warlord maintains strong nearby Retinue deterrence (ov=" + PolityEconomy.OverlordOf(wHeld, target.Id)
            + " loy=" + F(heldPactAfter != null ? heldPactAfter.Loyalty : -1, "F3")
            + " leg=" + F(heldCapSt != null ? heldCapSt.Legitimacy : -1, "F3")
            + " foodR=" + F(wHeldOv.FoodNeedsMetRatio, "F2") + "/" + F(wHeldTgt.FoodNeedsMetRatio, "F2")
            + " pop=" + wHeldOv.Population + "/" + wHeldTgt.Population
            + " ret=" + CultivationEconomy.Workers(wHeldOv, WorkforceRoles.Retinue)
            + " events=" + string.Join(",", heldEvents) + ")");
        Check(PolityEconomy.OverlordOf(wDrop, target.Id) < 0,
            "HarshSubjugation fractures/secedes rapidly once warlord withdraws Retinue deterrence");
    }

    // ---- 8. ForcedNucleationExactConservationAndSiteRelease ----

    private static void ForcedNucleationExactConservationAndSiteRelease()
    {
        var w = BuildWorld(true, true, true, true, players: 3, width: 24, height: 16,
            withResources: true, trade: false, physicalDemography: true, civic: true, irrigation: true);
        w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;
        w.Config.Weirs = new WeirSettings();
        w.Config.Pastures = new PastureSettings();
        w.Config.Subsistence = new SubsistenceSettings { ClaimsEnabled = true };
        w.Config.CorrectedAquaticSeasonalPressureEnabled = true;
        w.Config.NeolithicFishingEnabled = true;

        var victor = AddNeolithicVillage(w, 0, 6, 8, population: 190, copperWorking: true, kilnFiring: true, husbandry: true);
        var victim = AddNeolithicVillage(w, 1, 8, 8, population: 60, copperWorking: true, kilnFiring: true, husbandry: true);
        var refuge = AddNeolithicVillage(w, 2, 11, 8, population: 70, copperWorking: false, kilnFiring: false, husbandry: false);

        SetRole(victor, WorkforceRoles.Retinue, 26);
        victor.Inventory.CopperWeapons = 30;
        victor.PlantFood = 80000;
        refuge.PlantFood = 60000;
        SeedLocalResources(w, victor);
        SeedLocalResources(w, victim);
        SeedLocalResources(w, refuge);

        // Equip victim with EVERY fixed site, livestock, copper asset, and detached hunter!
        victim.Captives = 6;
        victim.TributePosture = TributeResponsePosture.Resist;
        victim.PlantFood = 8000;
        victim.AnimalFood = 2000;
        victim.AquaticFood = 1000;
        victim.Inventory.CopperOre = 24;
        victim.Inventory.CopperIngots = 10;
        victim.Inventory.CopperTools = 6;
        victim.Inventory.CopperWeapons = 4;
        victim.Inventory.Cloth = 80;
        victim.Inventory.Pots = 15;
        victim.Technologies[(int)Technology.Watercraft] = true;
        if (!victim.People.NeolithicTechnologies.Contains(WeirEconomy.Technology))
            victim.People.NeolithicTechnologies.Add(WeirEconomy.Technology);
        if (!victim.People.NeolithicTechnologies.Contains(NeolithicTech.Irrigation))
            victim.People.NeolithicTechnologies.Add(NeolithicTech.Irrigation);

        // 1. FixedHousing (already added by AddNeolithicVillage; add extra to verify complete removal)
        NeolithicProduction.AddFixedHousing(w, victim, 10, w.Days);
        // 2. Kilns (forbids Camp < 0 in Validate!)
        w.Kilns = new Dictionary<int, KilnSite>
        {
            [victim.Tile] = new KilnSite { Camp = victim.Id, Tile = victim.Tile, Capacity = 2.5, LastUpdatedDays = w.Days }
        };
        // 3. Weirs + FisherySite on a valid river-connected Lake neighbor (WeirEconomy forbids Camp < 0!)
        int lakeTile = MakeWeirLakeTile(w, 9, 8, 9, 7);
        Check(WeirEconomy.Suitable(w, lakeTile), "synthetic lake tile satisfies WeirEconomy.Suitable");
        w.Weirs = new Dictionary<int, WeirSite>
        {
            [lakeTile] = new WeirSite { Camp = victim.Id, Tile = lakeTile, Capacity = 0.75, LastUpdatedDays = w.Days }
        };
        w.FisherySites.Add(new FisherySite { TileId = lakeTile, OperatorCampId = victim.Id, Capital = 1.2, LastUpdatedDays = w.Days });
        victim.LastSelectedFishingGrounds.Add(lakeTile);
        // 4. Smelters
        CopperEconomy.CommitSmelter(w, victim, 2.0, w.Days);
        // 5. Fortifications (light Tier-1 wall so breach >= 0.65 still succeeds cleanly)
        w.Fortifications = new Dictionary<int, FortificationSite>
        {
            [victim.Tile] = new FortificationSite { Camp = victim.Id, Tile = victim.Tile, Tier = 1, Capital = 2.0, LastUpdatedDays = w.Days }
        };
        // 6. Cultivation
        w.Tiles[victim.Tile].CultivationOperator = victim.Id;
        w.Tiles[victim.Tile].CultivationCapital = 2.0;
        w.Tiles[victim.Tile].CultivationOperatingFraction = 0.5;
        // 7. Canals & IrrigatedFields
        w.Canals = new List<CanalSegment>
        {
            new CanalSegment { Id = 1, Operator = victim.Id, Source = lakeTile, From = lakeTile, Tile = victim.Tile, Parent = -1, Construction = 1.0, Condition = 1.0, LastUpdatedDays = w.Days }
        };
        w.IrrigatedFields = new List<IrrigatedField>
        {
            new IrrigatedField { Tile = victim.Tile, Operator = victim.Id, Endpoint = 1, Area = 1.0, Soil = 0.2, LastUpdatedDays = w.Days, WaterService = 0.5 }
        };
        // 8. PastureAgreement & SubsistenceClaim
        w.PastureAgreements = new List<PastureAgreement>
        {
            new PastureAgreement { Id = ++w.NextPastureAgreement, Host = refuge.Id, Visitor = victim.Id, Tile = refuge.Tile, StartDays = 0, EndDays = w.Days + 7300, ForageAllowance = 500, UsedForage = 0, FoodPerForage = 0.01, PaidFood = 0 }
        };
        w.SubsistenceClaims = new List<SubsistenceClaim>
        {
            new SubsistenceClaim { Tile = victim.Tile, Camp = victim.Id, Percent = 70, Resource = SubsistenceResource.Pasture, Home = 500, Common = 200, Stock = 1000, Days = w.Days }
        };
        // 9. Domestic Herds
        w.Herds.Add(new Herd { Id = w.NextId++, Tile = victim.Tile, DomesticCamp = victim.Id, OwnerSociety = victim.SocietyId, Species = "goat", Animals = 18, Capacity = 80 });
        w.Herds.Add(new Herd { Id = w.NextId++, Tile = victim.Tile, DomesticCamp = victim.Id, OwnerSociety = victim.SocietyId, Species = "cattle", Animals = 12, Capacity = 80 });
        // 10. Detached Hunters (at home tile and abroad tile, within CommittedCapacity)
        w.Hunters.Add(new Hunter { Id = w.NextId++, SourceCamp = victim.Id, SocietyId = victim.SocietyId, Player = victim.Player, Tile = victim.Tile, Population = 6, CarriedFood = 20 });
        w.Hunters.Add(new Hunter { Id = w.NextId++, SourceCamp = victim.Id, SocietyId = victim.SocietyId, Player = victim.Player, Tile = w.Map.At(9, 9), Population = 5, CarriedFood = 15 });

        Remember(w, victor, victim, populateIntel: true);
        Remember(w, victim, victor, populateIntel: true);

        // Pre-check: fixture is 100% valid before nucleation!
        TurnResolver.Invariants(w); checks++;
        byte[] snap = SaveCodec.Save(w);

        // ---- Part A: Atomic ExecuteForcedNucleation exact conservation & site release ----
        int campsBefore = w.Camps.Count;
        int popBefore = TotalLinkedPopulation(w);
        int animalsBefore = w.Herds.Sum(h => h.Animals);
        double copperBefore = WorldCopperMass(w);
        int refugePopBefore = refuge.Population;

        var syntheticRaid = new PolityRaidOutcome
        {
            AttackerCamp = victor.Id,
            DefenderCamp = victim.Id,
            BreachIntensity = 0.85,
            Report = new RaidReport { Turn = w.Turn, Attacker = victor.Id, Defender = victim.Id }
        };
        var recAtomic = new TurnRecord { Turn = w.Turn, StartDays = w.Days, Duration = w.Config.TurnDays };
        bool executed = GovernanceEconomy.ExecuteForcedNucleation(w, victor, victim, syntheticRaid, recAtomic);
        Check(executed, "ExecuteForcedNucleation succeeds at breach 0.85 within NucleationMaxEffectiveDistance");

        // Razed camp stays in w.Camps with Population == 0!
        Check(w.Camps.Count == campsBefore && w.Camps.Contains(victim),
            "razed victim camp stays in WorldState.Camps (never removed)");
        Check(victim.Population == 0 && victim.Captives == 0 && !victim.IsVillage
            && victim.Workforce.Assignments.Count == 0 && victim.Food == 0,
            "razed victim camp cleanly zeroed in place");

        // Every single fixed site cleanly released or removed!
        Check(!w.FixedHousing.Any(fh => fh.CampId == victim.Id), "victim FixedHousing removed");
        Check(!w.Kilns.ContainsKey(victim.Tile) && !w.Kilns.Values.Any(k => k.Camp == victim.Id), "victim Kilns removed (never Camp=-1)");
        Check(!w.Weirs.ContainsKey(lakeTile) && !w.Weirs.Values.Any(wr => wr.Camp == victim.Id), "victim Weirs removed (never Camp=-1)");
        Check(w.Smelters.TryGetValue(victim.Tile, out var relSmelter) && relSmelter.Camp == -1 && relSmelter.Capacity < 1.05,
            "victim Smelter released to Camp=-1 with halved capacity");
        Check(!w.Fortifications.ContainsKey(victim.Tile), "victim Fortification removed");
        Check(w.Tiles[victim.Tile].CultivationOperator == -1 && w.Tiles[victim.Tile].CultivationOperatingFraction == 0,
            "victim Cultivation operator released");
        Check(w.Canals.All(c => c.Operator == -1) && w.IrrigatedFields.All(f => f.Operator == -1),
            "victim Canals and IrrigatedFields released");
        Check(w.FisherySites.All(fs => fs.OperatorCampId == -1) && victim.LastSelectedFishingGrounds.Count == 0,
            "victim FisherySites released");
        Check(w.PastureAgreements.Count == 0 && w.SubsistenceClaims.Count == 0,
            "victim PastureAgreements and SubsistenceClaims cleared");
        Check(!w.Hunters.Any(h => h.SourceCamp == victim.Id), "all victim detached Hunters absorbed with ZERO orphans");

        // Exact conservation: population delta == 0, animals delta == 0, copper delta <= 1e-9!
        Check(TotalLinkedPopulation(w) == popBefore,
            "ForcedNucleation conserves total world population with exact 0 delta (" + TotalLinkedPopulation(w) + " vs " + popBefore + ")");
        Check(w.Herds.Sum(h => h.Animals) == animalsBefore,
            "ForcedNucleation conserves domestic+wild animals with exact 0 delta");
        Check(w.Herds.All(h => h.DomesticCamp == victor.Id && h.Tile == victor.Tile),
            "husbandry victor inherits victim domestic herds cleanly");
        Near(WorldCopperMass(w), copperBefore, "ForcedNucleation conserves global copper mass to <= 1e-9", 1e-9);
        Check(victor.Captives > 6 && refuge.Population > refugePopBefore,
            "ForcedNucleation takes captives into victor AND sends free refugees to nearby refuge");
        Check(recAtomic.PolityReports != null && recAtomic.PolityReports.Any(r => r.Kind == "ForcedNucleation" && r.ActorCamp == victor.Id && r.TargetCamp == victim.Id),
            "ForcedNucleation emits PolityReport");

        // ALL validators pass!
        KilnEconomy.Validate(w);
        WeirEconomy.Validate(w);
        CopperEconomy.Validate(w);
        WarfareEconomy.Validate(w);
        PolityEconomy.Validate(w);
        GovernanceEconomy.Validate(w);
        NeolithicProduction.NormalizeFixedHousing(w);
        FisheryState.Normalize(w);
        TurnResolver.Invariants(w);
        checks++;

        // ---- Part B: Live TurnResolver.Resolve ConquerNucleate + subsequent turn + SaveCodec roundtrip ----
        var wLive = SaveCodec.Load(snap);
        var vLive = wLive.Camps.Single(c => c.Id == victor.Id);
        var tLive = wLive.Camps.Single(c => c.Id == victim.Id);
        // Remove victim's wall and hold vLive's manual Retinue so the live raid decisively exceeds ForcedNucleationBreachThreshold (0.65).
        wLive.Fortifications.Remove(tLive.Tile);
        vLive.EconomyAutomationTurns = 0;
        var resolver = new TurnResolver(new PhaseExecution(1));
        var recLive = resolver.Resolve(wLive, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.AnnexOrSubjugate, vLive.Id, tLive.Id, -1, (int)ConquestMode.ConquerNucleate) }
        });
        Check(recLive.PolityReports != null && recLive.PolityReports.Any(r => r.Kind == "ForcedNucleation" && r.TargetCamp == tLive.Id),
            "live TurnResolver ConquerNucleate executes synoecism");
        Check(tLive.Population == 0 && wLive.Camps.Contains(tLive), "live razed camp stays in w.Camps with Population==0");
        // Follow-up turn confirms dead razed camp causes zero invariant/planner errors!
        vLive.EconomyAutomationTurns = -1;
        resolver.Resolve(wLive, new Dictionary<int, List<Order>>());
        TurnResolver.Invariants(wLive);
        Check(SaveCodec.Fingerprint(SaveCodec.Load(SaveCodec.Save(wLive))) == SaveCodec.Fingerprint(wLive),
            "post-nucleation SaveCodec roundtrip bit-identical");

        // ---- Part C: Non-husbandry victor releases domestic herds to wild (still exact 0 animal delta!) ----
        var wNoHusb = SaveCodec.Load(snap);
        var vNoHusb = wNoHusb.Camps.Single(c => c.Id == victor.Id);
        var tNoHusb = wNoHusb.Camps.Single(c => c.Id == victim.Id);
        vNoHusb.Technologies[(int)Technology.AnimalHusbandry] = false;
        int animNoHusbBefore = wNoHusb.Herds.Sum(h => h.Animals);
        Check(GovernanceEconomy.ExecuteForcedNucleation(wNoHusb, vNoHusb, tNoHusb, syntheticRaid, new TurnRecord()),
            "non-husbandry victor executes ForcedNucleation");
        Check(wNoHusb.Herds.Sum(h => h.Animals) == animNoHusbBefore && wNoHusb.Herds.All(h => h.DomesticCamp == -1),
            "non-husbandry victor releases victim domestic herds to wild with exact 0 animal delta");
        TurnResolver.Invariants(wNoHusb); checks++;
    }

    // ---- 9. CivicGatedDirectAnnexationPeacefulAndConquered ----

    private static void CivicGatedDirectAnnexationPeacefulAndConquered()
    {
        var w = BuildWorld(true, true, true, true, players: 4, width: 32, height: 16,
            withResources: true, trade: true, physicalDemography: true, civic: true);
        w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;

        var cap = AddNeolithicVillage(w, 0, 4, 8, population: 185, copperWorking: true);
        var subNear = AddNeolithicVillage(w, 1, 7, 8, population: 80, copperWorking: true);  // d = 3 overland
        var subFar = AddNeolithicVillage(w, 2, 10, 8, population: 75, copperWorking: false); // d = 6 overland (d_eff=6 > 4; river=3 <= 4!)
        var foe = AddNeolithicVillage(w, 3, 6, 6, population: 55, copperWorking: false);     // d = 2 overland independent

        GrantCivic(w, cap, complexity: 0.65, accounting: true, stewards: 12);
        SetRole(cap, WorkforceRoles.Retinue, 20);
        cap.Inventory.CopperWeapons = 22;
        cap.Inventory.CopperIngots = 25;
        cap.Inventory.Cloth = 300;
        subNear.Inventory.HousingMaterial = 120;
        subNear.Inventory.Cloth = 20;
        foe.TributePosture = TributeResponsePosture.Resist;

        foreach (var c in w.Camps)
        {
            c.PlantFood = 90000;
            SeedLocalResources(w, c);
        }

        var g = PolityEconomy.EnsureGraph(w);
        var nearPact = new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = subNear.Id,
            Kind = PactKind.PatronClient, Form = TributeForm.StapleFood, AnnualBurdenShare = 0.12,
            Loyalty = 0.80, PatronCredibility = 0.80, FoundedDays = 0, LastUpdatedDays = w.Days,
            NonAggressionUntilDays = w.Days + 20000, DefensiveLevyOwed = true, FamineReliefPromised = true
        };
        var farPact = new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = subFar.Id,
            Kind = PactKind.PatronClient, Form = TributeForm.PortableWealth, AnnualBurdenShare = 0.12,
            Loyalty = 0.85, PatronCredibility = 0.80, FoundedDays = 0, LastUpdatedDays = w.Days,
            NonAggressionUntilDays = w.Days + 20000
        };
        g.Pacts.Add(nearPact);
        g.Pacts.Add(farPact);

        foreach (var other in new[] { subNear, subFar, foe })
        {
            Remember(w, cap, other, populateIntel: true);
            Remember(w, other, cap, populateIntel: true);
        }

        // All 5 gate conditions met -> CanDirectAnnex succeeds!
        Check(GovernanceEconomy.CanDirectAnnex(w, cap, subNear, peaceful: true, out _),
            "CanDirectAnnex succeeds when all 5 civic & physical gates pass");

        // Ablation 1: Missing TokensAndAccounting rejected!
        cap.People.CivicPrecedents.Remove(CivicPrecedents.TokensAndAccounting);
        Check(!GovernanceEconomy.CanDirectAnnex(w, cap, subNear, peaceful: true, out _),
            "Direct Annexation rejected without TokensAndAccounting");
        cap.People.CivicPrecedents.Add(CivicPrecedents.TokensAndAccounting);

        // Ablation 2: CivicComplexity < 0.45 rejected!
        cap.CivicComplexity = 0.44;
        Check(!GovernanceEconomy.CanDirectAnnex(w, cap, subNear, peaceful: true, out _),
            "Direct Annexation rejected when CivicComplexity < 0.45");
        cap.CivicComplexity = 0.65;

        // Ablation 3: Stewards < 4 rejected!
        SetRole(cap, WorkforceRoles.Steward, 3);
        Check(!GovernanceEconomy.CanDirectAnnex(w, cap, subNear, peaceful: true, out _),
            "Direct Annexation rejected when Stewards < 4");
        SetRole(cap, WorkforceRoles.Steward, 12);

        // Ablation 4: Overland d_eff = 6.0 > AnnexMaxEffectiveDistance (5.0) rejected; river corridor (d_eff = 3.0) unlocks!
        Check(!GovernanceEconomy.CanDirectAnnex(w, cap, subFar, peaceful: true, out _),
            "Direct Annexation rejected at overland d_eff=6.0 > 5.0");
        AddRiverChain(w, 4, 8, 6);
        Check(GovernanceEconomy.CanDirectAnnex(w, cap, subFar, peaceful: true, out _),
            "shared river basin cuts d_eff from 6.0 to 3.0 and unlocks Direct Annexation");
        ClearRivers(w);

        // Ablation 5: Projected overextension Omega_after > 1.15 rejected!
        SetRole(cap, WorkforceRoles.Steward, 4); // meets AnnexMinStewards=4; heavy Levy directive on farPact pushes base load high
        double savedCapBase = w.Config.Chalcolithic.GovernanceBaseBandwidth;
        w.Config.Chalcolithic.GovernanceBaseBandwidth = 1.0;
        farPact.DirectiveKind = (int)SubordinateDirective.LevyMobilization;
        Check(!GovernanceEconomy.CanDirectAnnex(w, cap, subNear, peaceful: true, out _),
            "Direct Annexation rejected when projected Omega_after exceeds AnnexMaxProjectedOverextension (1.15)");
        farPact.DirectiveKind = (int)SubordinateDirective.None;
        w.Config.Chalcolithic.GovernanceBaseBandwidth = savedCapBase;
        SetRole(cap, WorkforceRoles.Steward, 14);

        // Ablation 6: Peaceful annex requires Loyalty >= PeacefulAnnexMinLoyalty (0.72).
        nearPact.Loyalty = 0.70;
        Check(!GovernanceEconomy.CanDirectAnnex(w, cap, subNear, peaceful: true, out _),
            "Peaceful Direct Annexation rejected when Loyalty < 0.72");
        nearPact.Loyalty = 0.80;

        // Execute Peaceful Direct Annexation (mode = 0) through live TurnResolver!
        var resolver = new TurnResolver(new PhaseExecution(1));
        var recPeace = resolver.Resolve(w, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.AnnexOrSubjugate, cap.Id, subNear.Id, -1, (int)ConquestMode.PeacefulAnnex) }
        });
        var integratedNear = PolityEconomy.OverlordPactOf(w, subNear.Id);
        Check(integratedNear != null && integratedNear.Kind == PactKind.DirectAnnexed && integratedNear.DirectlyIntegrated,
            "Peaceful AnnexOrSubjugate(mode=0) upgrades subordinate to DirectlyIntegrated DirectAnnexed");
        Check(recPeace.PolityReports != null && recPeace.PolityReports.Any(r => r.Kind == "DirectAnnexed" && r.TargetCamp == subNear.Id),
            "Peaceful Direct Annexation emits DirectAnnexed PolityReport");

        // Verify integrated modifiers: 0.55x extraction friction, 0.40x internal trade margin +3 range, 0.85 capital defense!
        Near(GovernanceEconomy.ExtractionFrictionFactor(w, integratedNear, 1.0), 0.55,
            "DirectlyIntegrated extraction friction factor == 0.55");
        var intTradeMod = GovernanceEconomy.IntegratedTradeModifier(w, 1.0);
        Near(intTradeMod.MarginMultiplier, 0.40, "DirectlyIntegrated internal trade margin multiplier == 0.40");
        Check(intTradeMod.RangeBonus == 3 && intTradeMod.DirectlyIntegrated,
            "DirectlyIntegrated unlocks +3 trade range bonus");
        Near(GovernanceEconomy.IntegratedDefenseShareFor(w, 1.0), 0.85,
            "DirectlyIntegrated capital defense share == 0.85");

        // Size Stewards & CivicCapital for cap's post-growth population so Omega < 1.0 (eta == 1.0) cleanly.
        cap.CivicCapital = CivicGovernance.RequiredCivicCapital(w.Config, cap.Population, cap.CivicComplexity, cap.CivicStratification);
        int postGrowthStewards = Math.Max(24, (int)Math.Ceiling(CivicGovernance.RequiredStewards(w, cap)) + 14);
        SetRole(cap, WorkforceRoles.Steward, postGrowthStewards);
        GovernanceEconomy.UpdateCapitalStates(w);

        // Verify live PolityEconomy.Plan wires the integrated trade modifier onto the pair!
        var nextPlan = PolityEconomy.Plan(w, new List<Order>());
        var pairMod = nextPlan.TradeModifierFor(cap.Id, subNear.Id);
        Check(pairMod.DirectlyIntegrated && pairMod.RangeBonus == 3 && pairMod.MarginMultiplier <= 0.41,
            "live PolityPlan applies DirectlyIntegrated 0.40x margin and +3 range to internal capital-town pair");

        // Verify owning capital's observation exposes IntegratedSubordinates!
        var builder = new AgentObservationBuilder();
        var obsAfterPeace = builder.Build(w, 0);
        var sCap = obsAfterPeace.Settlements[0];
        Check(sCap.IntegratedSubordinates != null && sCap.IntegratedSubordinates.Length == 1
            && sCap.IntegratedSubordinates[0].Camp == subNear.Id
            && sCap.IntegratedSubordinates[0].Population == subNear.Population,
            "IntegratedSubordinates populates unified telemetry for DirectlyIntegrated core town");

        // Execute Conquered Direct Annexation (mode = 1) on nearby independent neighbor foe!
        cap.EconomyAutomationTurns = 0;
        cap.PlantFood = Math.Max(cap.PlantFood, 90000);
        SetRole(cap, WorkforceRoles.Steward, postGrowthStewards);
        SetRole(cap, WorkforceRoles.Retinue, 32);
        cap.Inventory.CopperWeapons = 34;
        var recConq = resolver.Resolve(w, new Dictionary<int, List<Order>>
        {
            [0] = new List<Order> { new Order(OrderKind.AnnexOrSubjugate, cap.Id, foe.Id, -1, (int)ConquestMode.ConquerAnnex) }
        });
        var integratedFoe = PolityEconomy.OverlordPactOf(w, foe.Id);
        Check(integratedFoe != null && integratedFoe.Kind == PactKind.DirectAnnexed && integratedFoe.DirectlyIntegrated,
            "Conquered AnnexOrSubjugate(mode=1) annexes defeated neighbor into DirectAnnexed core");
        Check(recConq.PolityReports != null && recConq.PolityReports.Any(r => r.Kind == "DirectAnnexed" && r.TargetCamp == foe.Id),
            "Conquered Direct Annexation emits DirectAnnexed PolityReport");
        var obsAfterConq = builder.Build(w, 0);
        Check(obsAfterConq.Settlements[0].IntegratedSubordinates.Length == 2,
            "IntegratedSubordinates now tracks both peacefully and conquered integrated core towns");
    }

    // ---- 10. GenerationalCyclingSmoothCalendarDtInvariance ----

    private static void GenerationalCyclingSmoothCalendarDtInvariance()
    {
        var w = BuildWorld(true, true, true, true, players: 3, width: 28, height: 16, withResources: false, civic: true);
        w.Config.SmoothCalendar = new SmoothCalendarSettings { Started = true, EpochDays = w.Days };
        var cap = AddNeolithicVillage(w, 0, 4, 8, population: 150, copperWorking: true);
        var sub1 = AddNeolithicVillage(w, 1, 6, 8, population: 80);
        var sub2 = AddNeolithicVillage(w, 2, 8, 8, population: 80);
        AddRiverChain(w, 4, 8, 4);
        GrantCivic(w, cap, complexity: 0.65, accounting: true, stewards: 10);
        AddBilateralTradeMemory(cap, sub1, 30.0);

        var g = PolityEconomy.EnsureGraph(w);
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = sub1.Id,
            Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true, Form = TributeForm.StapleFood,
            AnnualBurdenShare = 0.14, Loyalty = 0.88, PatronCredibility = 0.80,
            FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 50000
        });
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = sub2.Id,
            Kind = PactKind.PatronClient, DirectlyIntegrated = false, Form = TributeForm.PortableWealth,
            AnnualBurdenShare = 0.10, Loyalty = 0.88, PatronCredibility = 0.80,
            FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 50000
        });
        GovernanceEconomy.UpdateCapitalStates(w);
        Check(GovernanceEconomy.TryFindCapitalState(w, cap.Id, out var initSt), "initial CapitalState created");
        initSt.Legitimacy = 0.82;
        initSt.RecentShockSeverity = 0.45;
        initSt.ReignYears = 0.0;
        initSt.SuccessionCount = 0;

        // Verify ReignLengthYears is keyed strictly to (Seed, 810, CampId, SuccessionCount), never w.Turn!
        double rLenTurn4 = GovernanceEconomy.ReignLengthYears(w, cap.Id, 0);
        w.Turn = 99;
        double rLenTurn99 = GovernanceEconomy.ReignLengthYears(w, cap.Id, 0);
        w.Turn = 4;
        Near(rLenTurn4, rLenTurn99, "ReignLengthYears is independent of w.Turn", 1e-12);

        byte[] snap = SaveCodec.Save(w);
        var w20 = SaveCodec.Load(snap);
        var w10 = SaveCodec.Load(snap);
        var w5 = SaveCodec.Load(snap);
        var w1 = SaveCodec.Load(snap);

        // Advance 60 physical years under 1x20yr (3 steps), 2x10yr (6 steps), 4x5yr (12 steps), and 20x1yr (60 steps)!
        for (int i = 0; i < 3; i++) { w20.Turn++; GovernanceEconomy.AdvanceGenerationalCycling(w20, new TurnRecord(), 20.0); }
        for (int i = 0; i < 6; i++) { w10.Turn++; GovernanceEconomy.AdvanceGenerationalCycling(w10, new TurnRecord(), 10.0); }
        for (int i = 0; i < 12; i++) { w5.Turn++; GovernanceEconomy.AdvanceGenerationalCycling(w5, new TurnRecord(), 5.0); }
        for (int i = 0; i < 60; i++) { w1.Turn++; GovernanceEconomy.AdvanceGenerationalCycling(w1, new TurnRecord(), 1.0); }

        bool ok20 = GovernanceEconomy.TryFindCapitalState(w20, cap.Id, out var s20);
        bool ok10 = GovernanceEconomy.TryFindCapitalState(w10, cap.Id, out var s10);
        bool ok5 = GovernanceEconomy.TryFindCapitalState(w5, cap.Id, out var s5);
        bool ok1 = GovernanceEconomy.TryFindCapitalState(w1, cap.Id, out var s1);
        Check(ok20 && ok10 && ok5 && ok1, "CapitalStates persist across 60-year dt-invariance test");

        Check(s20.SuccessionCount >= 2, "60 physical years trigger >= 2 ruler successions (count=" + s20.SuccessionCount + ")");
        Check(s10.SuccessionCount == s20.SuccessionCount
            && s5.SuccessionCount == s20.SuccessionCount
            && s1.SuccessionCount == s20.SuccessionCount,
            "identical physical-year SuccessionCount across 20yr/10yr/5yr/1yr steps with ZERO short-turn explosion ("
            + s20.SuccessionCount + "/" + s10.SuccessionCount + "/" + s5.SuccessionCount + "/" + s1.SuccessionCount + ")");

        Near(s10.ReignYears, s20.ReignYears, "10yr ReignYears matches 20yr", 1e-9);
        Near(s5.ReignYears, s20.ReignYears, "5yr ReignYears matches 20yr", 1e-9);
        Near(s1.ReignYears, s20.ReignYears, "1yr ReignYears matches 20yr", 1e-9);

        Near(s10.RecentShockSeverity, s20.RecentShockSeverity, "10yr RecentShockSeverity matches 20yr", 1e-9);
        Near(s5.RecentShockSeverity, s20.RecentShockSeverity, "5yr RecentShockSeverity matches 20yr", 1e-9);
        Near(s1.RecentShockSeverity, s20.RecentShockSeverity, "1yr RecentShockSeverity matches 20yr", 1e-9);

        Near(s10.Legitimacy, s20.Legitimacy, "10yr Legitimacy matches 20yr (< 1e-9)", 1e-9);
        Near(s5.Legitimacy, s20.Legitimacy, "5yr Legitimacy matches 20yr (< 1e-9)", 1e-9);
        Near(s1.Legitimacy, s20.Legitimacy, "1yr Legitimacy matches 20yr (< 1e-9)", 1e-9);

        // Subordinate loyalties also match to < 1e-9 across all 4 calendar step sizes!
        for (int p = 0; p < 2; p++)
        {
            double l20 = w20.Polities.Pacts[p].Loyalty;
            Near(w10.Polities.Pacts[p].Loyalty, l20, "10yr pact " + p + " loyalty matches 20yr", 1e-9);
            Near(w5.Polities.Pacts[p].Loyalty, l20, "5yr pact " + p + " loyalty matches 20yr", 1e-9);
            Near(w1.Polities.Pacts[p].Loyalty, l20, "1yr pact " + p + " loyalty matches 20yr", 1e-9);
        }
    }

    // ---- 11. WarlordFractureVsRiverineProtoStateDurability ----

    private static void WarlordFractureVsRiverineProtoStateDurability()
    {
        // World A: Overland non-accounting coercive warlord (low I_dur ~ 0.15)
        var wWar = BuildWorld(true, true, true, true, players: 4, width: 32, height: 16, withResources: false, civic: true);
        var warCap = AddNeolithicVillage(wWar, 0, 4, 8, population: 150, copperWorking: true);
        var wSub1 = AddNeolithicVillage(wWar, 1, 8, 8, population: 70);  // d = 4 overland
        var wSub2 = AddNeolithicVillage(wWar, 2, 9, 8, population: 70);  // d = 5 overland
        var wSub3 = AddNeolithicVillage(wWar, 3, 10, 8, population: 70); // d = 6 overland
        GrantCivic(wWar, warCap, complexity: 0.10, accounting: false, stewards: 0, stratification: 0.60);
        warCap.CivicMartialEthos = 0.60;

        void AttachWarlordRing(WorldState w, Camp ov, Camp[] subs, double initialLoyalty)
        {
            var gr = PolityEconomy.EnsureGraph(w);
            for (int i = 0; i < subs.Length; i++)
            {
                if (PolityEconomy.OverlordOf(w, subs[i].Id) == ov.Id) continue;
                gr.Pacts.Add(new TributePact
                {
                    Id = gr.NextPolityId++, OverlordCamp = ov.Id, SubordinateCamp = subs[i].Id,
                    Kind = PactKind.CoercedVassal, DirectlyIntegrated = false, Form = TributeForm.PortableWealth,
                    AnnualBurdenShare = 0.24, Loyalty = initialLoyalty, PatronCredibility = 0.25,
                    FoundedDays = w.Days, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 7300
                });
            }
            GovernanceEconomy.UpdateCapitalStates(w);
        }
        AttachWarlordRing(wWar, warCap, new[] { wSub1, wSub2, wSub3 }, 0.55);

        // World B: Riverine TokensAndAccounting proto-state (high I_dur ~ 0.85)
        var wProto = BuildWorld(true, true, true, true, players: 4, width: 32, height: 16, withResources: false, civic: true);
        var protoCap = AddNeolithicVillage(wProto, 0, 4, 8, population: 150, copperWorking: true);
        var pSub1 = AddNeolithicVillage(wProto, 1, 6, 8, population: 80);  // d = 2 river
        var pSub2 = AddNeolithicVillage(wProto, 2, 8, 8, population: 80);  // d = 4 river
        var pSub3 = AddNeolithicVillage(wProto, 3, 10, 8, population: 80); // d = 6 river
        AddRiverChain(wProto, 4, 8, 6);
        GrantCivic(wProto, protoCap, complexity: 0.80, accounting: true, stewards: 14, stratification: 0.35);
        protoCap.CivicMartialEthos = 0.0;
        foreach (var ps in new[] { pSub1, pSub2, pSub3 }) AddBilateralTradeMemory(protoCap, ps, 50.0);

        var gp = PolityEconomy.EnsureGraph(wProto);
        gp.Pacts.Add(new TributePact
        {
            Id = gp.NextPolityId++, OverlordCamp = protoCap.Id, SubordinateCamp = pSub1.Id,
            Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true, Form = TributeForm.StapleFood,
            AnnualBurdenShare = 0.14, Loyalty = 0.72, PatronCredibility = 0.80,
            FoundedDays = 0, LastUpdatedDays = wProto.Days, NonAggressionUntilDays = wProto.Days + 50000,
            DefensiveLevyOwed = true, FamineReliefPromised = true
        });
        gp.Pacts.Add(new TributePact
        {
            Id = gp.NextPolityId++, OverlordCamp = protoCap.Id, SubordinateCamp = pSub2.Id,
            Kind = PactKind.PatronClient, DirectlyIntegrated = false, Form = TributeForm.PortableWealth,
            AnnualBurdenShare = 0.10, Loyalty = 0.72, PatronCredibility = 0.80,
            FoundedDays = 0, LastUpdatedDays = wProto.Days, NonAggressionUntilDays = wProto.Days + 50000
        });
        gp.Pacts.Add(new TributePact
        {
            Id = gp.NextPolityId++, OverlordCamp = protoCap.Id, SubordinateCamp = pSub3.Id,
            Kind = PactKind.HegemonicClient, DirectlyIntegrated = false, Form = TributeForm.PortableWealth,
            AnnualBurdenShare = 0.12, Loyalty = 0.72, PatronCredibility = 0.80,
            FoundedDays = 0, LastUpdatedDays = wProto.Days, NonAggressionUntilDays = wProto.Days + 50000
        });
        GovernanceEconomy.UpdateCapitalStates(wProto);

        var mWar = GovernanceEconomy.ComputeCapitalMetrics(wWar, warCap);
        var mProto = GovernanceEconomy.ComputeCapitalMetrics(wProto, protoCap);
        Check(mWar.InstitutionalDurability < 0.25,
            "overland non-accounting warlord has low InstitutionalDurability (" + F(mWar.InstitutionalDurability, "F3") + ")");
        Check(mProto.InstitutionalDurability > 0.78,
            "riverine TokensAndAccounting proto-state has high InstitutionalDurability (" + F(mProto.InstitutionalDurability, "F3") + ")");

        // Match initial Legitimacy = 0.65 and run 120 years (6 x 20yr) with matched defeat shocks at years 40 & 80!
        GovernanceEconomy.TryFindCapitalState(wWar, warCap.Id, out var stWar);
        GovernanceEconomy.TryFindCapitalState(wProto, protoCap.Id, out var stProto);
        stWar.Legitimacy = 0.65;
        stProto.Legitimacy = 0.65;

        int warFractures = 0, warSuccessions = 0;
        int protoFractures = 0, protoSuccessions = 0;
        double minProtoLegitimacy = 1.0;

        for (int step = 0; step < 6; step++)
        {
            var warDefeated = (step == 1 || step == 3) ? new HashSet<int> { warCap.Id } : new HashSet<int>();
            var protoDefeated = (step == 1 || step == 3) ? new HashSet<int> { protoCap.Id } : new HashSet<int>();

            GovernanceEconomy.TryFindCapitalState(wWar, warCap.Id, out var wStPrev);
            var recWar = new TurnRecord { Turn = wWar.Turn };
            var recProto = new TurnRecord { Turn = wProto.Turn };
            GovernanceEconomy.AdvanceGenerationalCycling(wWar, recWar, 20.0, warDefeated);
            GovernanceEconomy.AdvanceGenerationalCycling(wProto, recProto, 20.0, protoDefeated);
            wWar.Days += 7300; wWar.Turn++;
            wProto.Days += 7300; wProto.Turn++;

            if (recWar.PolityReports != null)
            {
                warSuccessions += recWar.PolityReports.Count(r => r.Kind == "Succession");
                warFractures += recWar.PolityReports.Count(r => r.Kind == "SuccessionFracture");
            }
            if (recProto.PolityReports != null)
            {
                protoSuccessions += recProto.PolityReports.Count(r => r.Kind == "Succession");
                protoFractures += recProto.PolityReports.Count(r => r.Kind == "SuccessionFracture");
            }
            if (GovernanceEconomy.TryFindCapitalState(wProto, protoCap.Id, out var pStCur))
                minProtoLegitimacy = Math.Min(minProtoLegitimacy, pStCur.Legitimacy);

            // Simulate cycling warlord reconquering fresh vassals after collapse, preserving continuous dynasty reign clock!
            if (PolityEconomy.SubordinateCount(wWar, warCap.Id) == 0)
            {
                AttachWarlordRing(wWar, warCap, new[] { wSub1, wSub2, wSub3 }, 0.55);
                if (GovernanceEconomy.TryFindCapitalState(wWar, warCap.Id, out var wStCur))
                {
                    if (wStPrev != null)
                    {
                        wStCur.ReignYears = wStPrev.ReignYears;
                        wStCur.SuccessionCount = wStPrev.SuccessionCount;
                    }
                    wStCur.Legitimacy = 0.65;
                }
            }
        }

        Check(warSuccessions >= 3 && protoSuccessions >= 3,
            "120-year horizon exercises multiple generational successions on both polities (war=" + warSuccessions + ", proto=" + protoSuccessions + ")");
        Check(warFractures >= 3,
            "overland non-accounting coercive warlord fractures repeatedly across 120 years (fractures=" + warFractures + ")");
        Check(protoFractures == 0 && wProto.Polities.Pacts.Count == 3
            && PolityEconomy.OverlordPactOf(wProto, pSub1.Id).DirectlyIntegrated
            && minProtoLegitimacy >= wProto.Config.Chalcolithic.PolityFractureLegitimacyThreshold,
            "riverine TokensAndAccounting proto-state absorbs shocks & endures all 120 years with 0 fractures (minLeg=" + F(minProtoLegitimacy, "F3") + ")");
    }

    // ---- 12. CulturalShockPostureDivergence ----

    private static void CulturalShockPostureDivergence()
    {
        WorldState BuildShockedPolity(double martialEthos, SubordinateDirective initialDirective, out Camp cap, out Camp sub, out Camp threat, out Camp peer)
        {
            var w = BuildWorld(true, true, true, true, players: 4, width: 28, height: 16, withResources: true, trade: true, civic: true);
            cap = AddNeolithicVillage(w, 0, 6, 8, population: 150, copperWorking: true);
            sub = AddNeolithicVillage(w, 1, 8, 8, population: 75, copperWorking: false);
            threat = AddNeolithicVillage(w, 2, 10, 8, population: 145, copperWorking: true);
            peer = AddNeolithicVillage(w, 3, 4, 8, population: 110, copperWorking: true);

            GrantCivic(w, cap, complexity: 0.55, accounting: true, stewards: 10);
            cap.CivicMartialEthos = martialEthos;
            SetRole(cap, WorkforceRoles.Retinue, 14);
            cap.Inventory.CopperWeapons = 16;
            cap.SecurityPosture = SecurityPosture.Normal;
            peer.CivicMartialEthos = martialEthos;

            threat.CivicMartialEthos = 0.70;
            threat.PredatorReputation = 0.85;
            SetRole(threat, WorkforceRoles.Retinue, 20);
            threat.Inventory.CopperWeapons = 22;

            foreach (var c in w.Camps)
            {
                c.PlantFood = 70000;
                SeedLocalResources(w, c);
            }
            AddBilateralTradeMemory(cap, sub, 35.0);
            AddBilateralTradeMemory(cap, peer, 35.0);

            var g = PolityEconomy.EnsureGraph(w);
            g.Pacts.Add(new TributePact
            {
                Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = sub.Id,
                Kind = PactKind.CoercedVassal, DirectlyIntegrated = false, Form = TributeForm.PortableWealth,
                AnnualBurdenShare = 0.24, Loyalty = 0.62, PatronCredibility = 0.50,
                DirectiveKind = (int)initialDirective,
                FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 20000
            });
            var mems = new List<int> { cap.Id, peer.Id }; mems.Sort();
            g.Confederacies.Add(new Confederacy
            {
                Id = g.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = mems[0],
                Members = mems, Cohesion = 0.60, SharedThreatMemory = 0.40, CrisisAidEnabled = true
            });
            GovernanceEconomy.UpdateCapitalStates(w);

            Remember(w, cap, sub, populateIntel: true);
            Remember(w, cap, threat, populateIntel: true);
            Remember(w, cap, peer, populateIntel: true);
            return w;
        }

        // Part A: Authoritative cycling shock posture, trade-buffer legitimacy relief, Confederacy solidarity, and MartialShockTradeMultiplier.
        var wMar = BuildShockedPolity(+0.55, SubordinateDirective.None, out var marCap, out var marSub, out _, out _);
        var wMer = BuildShockedPolity(-0.55, SubordinateDirective.TributeFocus, out var merCap, out var merSub, out _, out _);

        GovernanceEconomy.TryFindCapitalState(wMar, marCap.Id, out var marSt0);
        GovernanceEconomy.TryFindCapitalState(wMer, merCap.Id, out var merSt0);
        marSt0.Legitimacy = 0.50;
        merSt0.Legitimacy = 0.50;
        marSt0.RecentShockSeverity = 0.30;
        merSt0.RecentShockSeverity = 0.30;
        marCap.FoodNeedsMetRatio = 0.65;
        merCap.FoodNeedsMetRatio = 0.65;

        // Identical raid defeat + famine crisis shock on both capitals!
        GovernanceEconomy.AdvanceGenerationalCycling(wMar, new TurnRecord(), 10.0, new HashSet<int> { marCap.Id });
        GovernanceEconomy.AdvanceGenerationalCycling(wMer, new TurnRecord(), 10.0, new HashSet<int> { merCap.Id });

        bool okMar = GovernanceEconomy.TryFindCapitalState(wMar, marCap.Id, out var marSt1);
        bool okMer = GovernanceEconomy.TryFindCapitalState(wMer, merCap.Id, out var merSt1);
        Check(okMar && okMer, "CapitalStates updated after matched shock");
        Check(marSt1.ShockPostureApplied == 1, "martial capital (M=+0.55) enters Martial ShockPostureApplied==1");
        Check(merSt1.ShockPostureApplied == 2, "mercantile capital (M=-0.55) enters Mercantile ShockPostureApplied==2");

        double marTradeFriction = GovernanceEconomy.MartialShockTradeMultiplier(wMar, marCap, marSt1);
        double merTradeFriction = GovernanceEconomy.MartialShockTradeMultiplier(wMer, merCap, merSt1);
        Check(marTradeFriction > 1.02 && Math.Abs(merTradeFriction - 1.0) < 1e-12,
            "martial crisis escalation adds MartialShockTradeFriction (" + F(marTradeFriction, "F4") + ") while mercantile stays 1.0");
        Check(merSt1.Legitimacy > marSt1.Legitimacy,
            "mercantile trade-buffered shock relief preserves higher Legitimacy (" + F(merSt1.Legitimacy, "F3") + " vs " + F(marSt1.Legitimacy, "F3") + ")");
        Check(wMer.Polities.Confederacies[0].Cohesion > wMar.Polities.Confederacies[0].Cohesion,
            "mercantile Confederacy receives solidarity Cohesion boost under shared shock (" + F(wMer.Polities.Confederacies[0].Cohesion, "F3") + " vs " + F(wMar.Polities.Confederacies[0].Cohesion, "F3") + ")");

        // Part B: HeuristicTribePolicy AI decision divergence under identical crisis shock!
        marCap.FoodNeedsMetRatio = 1.0;
        merCap.FoodNeedsMetRatio = 1.0;
        marSt1.RecentShockSeverity = 0.55; marSt1.Legitimacy = 0.38;
        merSt1.RecentShockSeverity = 0.55; merSt1.Legitimacy = 0.38;

        var builder = new AgentObservationBuilder();
        var policy = new HeuristicTribePolicy();
        var obsMar = builder.Build(wMar, 0);
        var obsMer = builder.Build(wMer, 0);
        var decMar = policy.Decide(obsMar, marCap.Mandate);
        var decMer = policy.Decide(obsMer, merCap.Mandate);

        Check(decMar.Orders.All(o => OrderRules.Validate(obsMar, o) == null), "martial shocked AI emits 100% legal orders");
        Check(decMer.Orders.All(o => OrderRules.Validate(obsMer, o) == null), "mercantile shocked AI emits 100% legal orders");

        bool marEscalates = decMar.Orders.Any(o =>
            (o.Kind == OrderKind.SecurityPosture && (o.Target == (int)SecurityPosture.Alert || o.Target == (int)SecurityPosture.MartialAusterity))
            || (o.Kind == OrderKind.IssueDirective && (o.Population == (int)SubordinateDirective.LevyMobilization || o.Population == (int)SubordinateDirective.TributeFocus))
            || o.Kind == OrderKind.DemandTribute
            || (o.Kind == OrderKind.AnnexOrSubjugate && o.Population >= 1));
        Check(marEscalates, "martial warlord under shock escalates austerity, levies/tribute directive, or coercion");

        bool merClearsHeavyDirective = decMer.Orders.Any(o =>
            o.Kind == OrderKind.IssueDirective && o.Target == merSub.Id && o.Population == (int)SubordinateDirective.None);
        Check(merClearsHeavyDirective, "mercantile capital under shock clears heavy TributeFocus directive back to None");

        // Once heavy directive is cleared, mercantile capital eases terms / avoids coercive escalation!
        wMer.Polities.Pacts[0].DirectiveKind = (int)SubordinateDirective.None;
        var obsMer2 = builder.Build(wMer, 0);
        var decMer2 = policy.Decide(obsMer2, merCap.Mandate);
        Check(decMer2.Orders.All(o => OrderRules.Validate(obsMer2, o) == null), "mercantile follow-up orders 100% legal");
        Check(!decMer2.Orders.Any(o =>
            (o.Kind == OrderKind.IssueDirective && (o.Population == (int)SubordinateDirective.TributeFocus || o.Population == (int)SubordinateDirective.LevyMobilization))
            || (o.Kind == OrderKind.AnnexOrSubjugate && (o.Population == (int)ConquestMode.ConquerNucleate || o.Population == (int)ConquestMode.ConquerHarshSubjugate))),
            "mercantile capital under shock never escalates to TributeFocus, LevyMobilization, Nucleation, or HarshSubjugation");
    }

    // ---- 13. UnifiedPlayerZeroAiRlAgencyAndFogPrivacy ----

    private static void UnifiedPlayerZeroAiRlAgencyAndFogPrivacy()
    {
        var w = BuildWorld(true, true, true, true, players: 6, width: 32, height: 16, withResources: true, civic: true);
        var p0 = AddNeolithicVillage(w, 0, 5, 8, population: 180, copperWorking: true);  // Human Player 0 capital
        var p1 = AddNeolithicVillage(w, 1, 7, 8, population: 85, copperWorking: true);   // DirectlyIntegrated core town
        var p2 = AddNeolithicVillage(w, 2, 8, 8, population: 75, copperWorking: true);   // Indirect loyal CoercedVassal (eligible for mode 0!)
        var p3 = AddNeolithicVillage(w, 3, 7, 6, population: 70, copperWorking: false);  // Indirect PatronClient (Loyalty=0.60, Fortify/None only!)
        var p4 = AddNeolithicVillage(w, 4, 5, 10, population: 70, copperWorking: true);  // Known independent neighbor (d=2 conquest target)
        var p5 = AddNeolithicVillage(w, 5, 22, 8, population: 65, copperWorking: false); // Unknown distant camp

        GrantCivic(w, p0, complexity: 0.70, accounting: true, stewards: 16);
        SetRole(p0, WorkforceRoles.Retinue, 18);
        p0.Inventory.CopperWeapons = 20;

        p1.Inventory.CopperIngots = 12.0;
        p1.Inventory.CopperWeapons = 5.0;
        SetRole(p1, WorkforceRoles.Retinue, 4);
        w.Fortifications = new Dictionary<int, FortificationSite>
        {
            [p1.Tile] = new FortificationSite { Camp = p1.Id, Tile = p1.Tile, Tier = 1, Capital = 14.0, LastUpdatedDays = w.Days }
        };

        SetRole(p4, WorkforceRoles.Retinue, 12);
        p4.Inventory.CopperWeapons = 12;

        var g = PolityEconomy.EnsureGraph(w);
        var pactInt = new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = p0.Id, SubordinateCamp = p1.Id,
            Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true, Form = TributeForm.StapleFood,
            AnnualBurdenShare = 0.14, Loyalty = 0.85, PatronCredibility = 0.85,
            DirectiveKind = (int)SubordinateDirective.FortifyPriority,
            FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 20000
        };
        var pactVas = new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = p0.Id, SubordinateCamp = p2.Id,
            Kind = PactKind.CoercedVassal, DirectlyIntegrated = false, Form = TributeForm.PortableWealth,
            AnnualBurdenShare = 0.15, Loyalty = 0.78, PatronCredibility = 0.60, // LoyaltyBand = 3 ([0.70, 0.85))
            FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 20000
        };
        var pactPat = new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = p0.Id, SubordinateCamp = p3.Id,
            Kind = PactKind.PatronClient, DirectlyIntegrated = false, Form = TributeForm.PortableWealth,
            AnnualBurdenShare = 0.08, Loyalty = 0.60, PatronCredibility = 0.80,
            FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 20000
        };
        g.Pacts.Add(pactInt);
        g.Pacts.Add(pactVas);
        g.Pacts.Add(pactPat);
        GovernanceEconomy.UpdateCapitalStates(w);

        Remember(w, p0, p1, populateIntel: true);
        Remember(w, p0, p2, populateIntel: true);
        Remember(w, p0, p3, populateIntel: true);
        Remember(w, p0, p4, populateIntel: true);
        Remember(w, p4, p0, populateIntel: true);

        // Part A: Build vs BuildForValidation parity, Empty KnownSettlements, and EntityActionMask parity.
        var idx = new PlanningIndex(w);
        var builder = new AgentObservationBuilder();
        var obs0Full = builder.Build(w, 0, idx);
        var obs0Val = builder.BuildForValidation(w, 0, idx);
        var obs1Full = builder.Build(w, 1, idx);
        var obs4Full = builder.Build(w, 4, idx);
        var obs4Val = builder.BuildForValidation(w, 4, idx);

        Check(AgentObservation.SchemaVersion == 32 && obs0Full.GovernanceEnabled && obs0Val.GovernanceEnabled,
            "GovernanceEnabled true under SchemaVersion == 32");
        Check(obs0Val.KnownSettlements.Count == 0 && obs4Val.KnownSettlements.Count == 0,
            "BuildForValidation keeps KnownSettlements strictly empty with GovernanceEnabled=true");

        var s0Full = obs0Full.Settlements[0];
        var s0Val = obs0Val.Settlements[0];
        Check(s0Full.CanDirectAnnexCivicGate && s0Val.CanDirectAnnexCivicGate,
            "CanDirectAnnexCivicGate matches between Build and BuildForValidation");
        Check(s0Full.GovernancePeacefulAnnexTargets.SequenceEqual(s0Val.GovernancePeacefulAnnexTargets)
            && s0Full.GovernancePeacefulAnnexTargets.Length == 1 && s0Full.GovernancePeacefulAnnexTargets[0] == p2.Id,
            "GovernancePeacefulAnnexTargets matches between Build and BuildForValidation (contains loyal p2 only)");
        Check(s0Full.GovernanceDirectiveTargets.Select(t => t.Camp + ":" + t.AllowedDirectiveMask)
                .SequenceEqual(s0Val.GovernanceDirectiveTargets.Select(t => t.Camp + ":" + t.AllowedDirectiveMask))
            && s0Full.GovernanceDirectiveTargets.Length == 3,
            "GovernanceDirectiveTargets matches identically across Build and BuildForValidation");
        Check(s0Full.GovernanceConquestTargets.Select(t => t.Camp + ":" + t.AllowedModeMask)
                .SequenceEqual(s0Val.GovernanceConquestTargets.Select(t => t.Camp + ":" + t.AllowedModeMask))
            && s0Full.GovernanceConquestTargets.Any(t => t.Camp == p4.Id),
            "GovernanceConquestTargets matches identically across Build and BuildForValidation");
        Check(s0Val.IntegratedSubordinates.Length == 0
            && s0Full.IntegratedSubordinates.Length == 1
            && s0Full.IntegratedSubordinates[0].Camp == p1.Id,
            "IntegratedSubordinates empty in BuildForValidation and exposes ONLY DirectlyIntegrated p1 in Build");
        Check(obs1Full.Settlements[0].ActiveOverlordDirective == SubordinateDirective.FortifyPriority
            && obs1Full.Settlements[0].GovernanceDirectiveTargets.Length == 0
            && obs1Full.Settlements[0].GovernanceConquestTargets.Length == 0,
            "subordinate observes its ActiveOverlordDirective and cannot issue directives or conquer");

        var mask0 = LegalActions.Build(obs0Full).Single(m => m.Entity == p0.Id);
        var mask4 = LegalActions.Build(obs4Full).Single(m => m.Entity == p4.Id);

        var testOrders0 = new[]
        {
            // Valid orders (indices 0..8)
            new Order(OrderKind.IssueDirective, p0.Id, target: p1.Id, destination: -1, population: (int)SubordinateDirective.None),
            new Order(OrderKind.IssueDirective, p0.Id, target: p1.Id, destination: -1, population: (int)SubordinateDirective.ExportCopperOrCraft),
            new Order(OrderKind.IssueDirective, p0.Id, target: p2.Id, destination: -1, population: (int)SubordinateDirective.TributeFocus),
            new Order(OrderKind.IssueDirective, p0.Id, target: p3.Id, destination: -1, population: (int)SubordinateDirective.FortifyPriority),
            new Order(OrderKind.IssueDirective, p0.Id, target: p3.Id, destination: -1, population: (int)SubordinateDirective.None),
            new Order(OrderKind.AnnexOrSubjugate, p0.Id, target: p2.Id, destination: -1, population: (int)ConquestMode.PeacefulAnnex),
            new Order(OrderKind.AnnexOrSubjugate, p0.Id, target: p4.Id, destination: -1, population: (int)ConquestMode.ConquerAnnex),
            new Order(OrderKind.AnnexOrSubjugate, p0.Id, target: p4.Id, destination: -1, population: (int)ConquestMode.ConquerNucleate),
            new Order(OrderKind.AnnexOrSubjugate, p0.Id, target: p4.Id, destination: -1, population: (int)ConquestMode.ConquerHarshSubjugate),
            // Invalid orders (indices 9..19)
            new Order(OrderKind.IssueDirective, p0.Id, target: p3.Id, destination: -1, population: (int)SubordinateDirective.ExportCopperOrCraft), // PatronClient forbidden
            new Order(OrderKind.IssueDirective, p0.Id, target: p3.Id, destination: -1, population: (int)SubordinateDirective.LevyMobilization),    // PatronClient forbidden
            new Order(OrderKind.IssueDirective, p0.Id, target: p3.Id, destination: -1, population: (int)SubordinateDirective.TributeFocus),        // PatronClient forbidden
            new Order(OrderKind.IssueDirective, p0.Id, target: p1.Id, destination: p1.Tile, population: (int)SubordinateDirective.FortifyPriority), // Destination != -1
            new Order(OrderKind.IssueDirective, p0.Id, target: p1.Id, destination: -1, population: 5),                                              // bad directive code
            new Order(OrderKind.IssueDirective, p0.Id, target: p4.Id, destination: -1, population: (int)SubordinateDirective.FortifyPriority),      // not subordinate
            new Order(OrderKind.AnnexOrSubjugate, p0.Id, target: p3.Id, destination: -1, population: (int)ConquestMode.PeacefulAnnex),              // Loyalty < 0.72
            new Order(OrderKind.AnnexOrSubjugate, p0.Id, target: p1.Id, destination: -1, population: (int)ConquestMode.PeacefulAnnex),              // already integrated
            new Order(OrderKind.AnnexOrSubjugate, p0.Id, target: p4.Id, destination: p4.Tile, population: (int)ConquestMode.ConquerAnnex),          // Destination != -1
            new Order(OrderKind.AnnexOrSubjugate, p0.Id, target: p5.Id, destination: -1, population: (int)ConquestMode.ConquerHarshSubjugate),      // unknown target
            new Order(OrderKind.AnnexOrSubjugate, p0.Id, target: p4.Id, destination: -1, population: 4)                                             // bad mode
        };

        for (int i = 0; i < testOrders0.Length; i++)
        {
            var ord = testOrders0[i];
            bool okFull = OrderRules.Validate(obs0Full, ord) == null;
            bool okVal = OrderRules.Validate(obs0Val, ord) == null;
            bool expectedValid = i <= 8;
            Check(okFull == expectedValid && okVal == expectedValid,
                "OrderRules verdict for case " + i + " (" + ord + ") matches contract on full and validation views");
            Check(mask0.Allows(ord) == okFull,
                "EntityActionMask.Allows matches OrderRules.Validate for " + ord);
        }

        // AI Player 4 shares identical unified validation and LegalActions mask!
        var aiHarsh = new Order(OrderKind.AnnexOrSubjugate, p4.Id, target: p0.Id, destination: -1, population: (int)ConquestMode.ConquerHarshSubjugate);
        Check(OrderRules.Validate(obs4Full, aiHarsh) == null
            && OrderRules.Validate(obs4Val, aiHarsh) == null
            && mask4.Allows(aiHarsh),
            "AI Player 4 shares identical unified validation & LegalActions mask");

        // Part B: RL JSON DTO roundtrip & ZERO-leak fog privacy for non-integrated vassals!
        string json0 = ObservationContract.Serialize(obs0Full, p0.Mandate);
        var dto0 = ObservationContract.Deserialize(json0);
        Check(dto0.Schema == 32 && dto0.GovernanceEnabled && dto0.AnnexMinStewards == 4,
            "ObservationDto roundtrips Slice D governance metadata under Schema 32");
        Near(dto0.AnnexMinComplexity, 0.45, "ObservationDto.AnnexMinComplexity");
        Near(dto0.AnnexMaxEffectiveDistance, 5.0, "ObservationDto.AnnexMaxEffectiveDistance");
        Near(dto0.NucleationMaxEffectiveDistance, 4.0, "ObservationDto.NucleationMaxEffectiveDistance");

        var ds0 = dto0.Settlements.Single(s => s.Id == p0.Id);
        Check(ds0.CanDirectAnnexCivicGate && ds0.BandwidthCapacity > 2.0 && ds0.BandwidthLoad > 0.0
            && ds0.IntegratedSubordinates != null && ds0.IntegratedSubordinates.Length == 1
            && ds0.IntegratedSubordinates[0].Camp == p1.Id
            && Math.Abs(ds0.IntegratedSubordinates[0].CopperIngots - 12.0) < 1e-9
            && ds0.IntegratedSubordinates[0].RetinuePopulation == 4
            && ds0.IntegratedSubordinates[0].FortificationTier == 1,
            "ObservedSettlementDto exposes IntegratedSubordinates telemetry for DirectlyIntegrated town");
        Check(ds0.Subordinates != null && ds0.Subordinates.Length == 3
            && ds0.Subordinates.Single(s => s.Camp == p1.Id).DirectlyIntegrated
            && !ds0.Subordinates.Single(s => s.Camp == p2.Id).DirectlyIntegrated,
            "ObservedSubordinateDto carries additive DirectlyIntegrated, DirectiveKind, BandwidthCost");

        // Mutating private stocks of non-integrated vassals (p2, p3), known foe (p4), and hidden camp (p5) leaks ZERO bytes!
        string jsonBefore = ObservationContract.Serialize(builder.Build(w, 0), p0.Mandate);
        pactVas.Loyalty = 0.73; // remains inside LoyaltyBand 3 ([0.70, 0.85))
        p2.PlantFood = 99999;
        p2.Inventory.CopperIngots = 99;
        p2.Inventory.CopperWeapons = 77;
        p3.PlantFood = 88888;
        p3.Inventory.CopperIngots = 66;
        p4.PlantFood = 77777;
        p4.Inventory.CopperWeapons = 55;
        p5.Population = 199;
        string jsonAfter = ObservationContract.Serialize(builder.Build(w, 0), p0.Mandate);
        Check(jsonBefore == jsonAfter,
            "mutating non-integrated vassals (p2/p3) and foreign private stocks leaks ZERO bytes into Player 0 observation");

        // Mutating DirectlyIntegrated core town p1's copper ingots DOES update IntegratedSubordinates!
        p1.Inventory.CopperIngots = 42.0;
        var dtoIntUpdated = ObservationContract.Deserialize(ObservationContract.Serialize(builder.Build(w, 0), p0.Mandate));
        Near(dtoIntUpdated.Settlements.Single(s => s.Id == p0.Id).IntegratedSubordinates[0].CopperIngots, 42.0,
            "DirectlyIntegrated core town updates live IntegratedSubordinates telemetry");

        // Part C: Player-ID relabeling invariance of HeuristicTribePolicy with governance enabled!
        WorldState MakeRelabelGovWorld(int[] perm)
        {
            var wr = BuildWorld(true, true, true, true, players: 3, width: 24, height: 16, withResources: false, civic: true);
            var ca = AddNeolithicVillage(wr, perm[0], 5, 8, population: 170, copperWorking: true);
            var cb = AddNeolithicVillage(wr, perm[1], 7, 8, population: 70, copperWorking: true);
            var cc = AddNeolithicVillage(wr, perm[2], 9, 8, population: 75, copperWorking: false);
            ca.People.PolicySeed = 4101;
            cb.People.PolicySeed = 4202;
            cc.People.PolicySeed = 4303;
            GrantCivic(wr, ca, complexity: 0.65, accounting: true, stewards: 14);
            SetRole(ca, WorkforceRoles.Retinue, 16);
            ca.Inventory.CopperWeapons = 18;
            var gr = PolityEconomy.EnsureGraph(wr);
            gr.Pacts.Add(new TributePact
            {
                Id = gr.NextPolityId++, OverlordCamp = ca.Id, SubordinateCamp = cb.Id,
                Kind = PactKind.PatronClient, Form = TributeForm.StapleFood, AnnualBurdenShare = 0.10,
                Loyalty = 0.85, PatronCredibility = 0.85, FoundedDays = 0, LastUpdatedDays = wr.Days,
                NonAggressionUntilDays = wr.Days + 20000
            });
            GovernanceEconomy.UpdateCapitalStates(wr);
            Remember(wr, ca, cb, populateIntel: true);
            Remember(wr, ca, cc, populateIntel: true);
            Remember(wr, cc, ca, populateIntel: true);
            return wr;
        }
        var wPermA = MakeRelabelGovWorld(new[] { 0, 1, 2 });
        var wPermB = MakeRelabelGovWorld(new[] { 2, 0, 1 });
        var policy = new HeuristicTribePolicy();
        for (int i = 0; i < 3; i++)
        {
            var decA = policy.Decide(builder.Build(wPermA, wPermA.Camps[i].Player), wPermA.Camps[i].Mandate);
            var decB = policy.Decide(builder.Build(wPermB, wPermB.Camps[i].Player), wPermB.Camps[i].Mandate);
            Check(decA.Orders.Select(o => o.ToString()).SequenceEqual(decB.Orders.Select(o => o.ToString())),
                "player-ID relabeling yields bit-identical governance AI decisions for camp index " + i);
        }
    }

    // ---- 14. PoliticalStewardsDemandControlCap ----

    private static void PoliticalStewardsDemandControlCap()
    {
        var w = BuildWorld(true, true, true, true, players: 4, width: 28, height: 16, withResources: true, civic: true);
        var cap = AddNeolithicVillage(w, 0, 5, 8, population: 200, copperWorking: true);
        var s1 = AddNeolithicVillage(w, 1, 7, 8, population: 80);
        var s2 = AddNeolithicVillage(w, 2, 9, 8, population: 80);
        var s3 = AddNeolithicVillage(w, 3, 5, 10, population: 80);

        GrantCivic(w, cap, complexity: 0.55, accounting: true, stewards: 4);
        cap.PlantFood = 95000;
        cap.Inventory.Cloth = 600;
        SeedLocalResources(w, cap, stone: 500, clay: 500, wood: 1200);

        var g = PolityEconomy.EnsureGraph(w);
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = s1.Id,
            Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true, Form = TributeForm.StapleFood,
            AnnualBurdenShare = 0.14, Loyalty = 0.80, PatronCredibility = 0.80,
            DirectiveKind = (int)SubordinateDirective.FortifyPriority,
            FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 20000
        });
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = s2.Id,
            Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true, Form = TributeForm.PortableWealth,
            AnnualBurdenShare = 0.15, Loyalty = 0.65, PatronCredibility = 0.50,
            DirectiveKind = (int)SubordinateDirective.TributeFocus,
            FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 20000
        });
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = cap.Id, SubordinateCamp = s3.Id,
            Kind = PactKind.CoercedVassal, DirectlyIntegrated = false, Form = TributeForm.StapleFood,
            AnnualBurdenShare = 0.15, Loyalty = 0.65, PatronCredibility = 0.50,
            FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 20000
        });
        GovernanceEconomy.UpdateCapitalStates(w);

        var metrics = GovernanceEconomy.ComputeCapitalMetrics(w, cap);
        int maxPolCap = (int)Math.Floor(WarfareEconomy.FreePopulation(cap) * w.Config.Chalcolithic.MaxPoliticalStewardFraction);
        Check(metrics.DesiredPoliticalStewards > 0 && metrics.DesiredPoliticalStewards <= maxPolCap,
            "capital with heavy governance load requests positive DesiredPoliticalStewards <= MaxPoliticalStewardFraction cap ("
            + metrics.DesiredPoliticalStewards + " <= " + maxPolCap + ")");
        Check(GovernanceEconomy.DesiredPoliticalStewards(w, cap, 500.0) == maxPolCap,
            "extreme bandwidth load strictly caps DesiredPoliticalStewards at MaxPoliticalStewardFraction * FreePop");

        // Prosperity staffing via DemandControl: political Stewards staffed above domestic baseline!
        var viewBase = cap.WithPrivateInventory();
        viewBase.PolityObligation = null;
        var intentBase = EconomicAllocationStrategy.Plan(w, viewBase, EconomicIntent.From(viewBase), out _, out var allocBase);
        int stewardsBase = StaffCount(intentBase, WorkforceRoles.Steward);

        var viewPol = cap.WithPrivateInventory();
        viewPol.PolityObligation = new PolityTurnObligation { DesiredPoliticalStewards = metrics.DesiredPoliticalStewards };
        var intentPol = EconomicAllocationStrategy.Plan(w, viewPol, EconomicIntent.From(viewPol), out _, out var allocPol);
        int stewardsPol = StaffCount(intentPol, WorkforceRoles.Steward);

        Check(stewardsPol > stewardsBase,
            "DemandControl staffs extra political Stewards during prosperity (" + stewardsBase + " -> " + stewardsPol + ")");
        Check(stewardsPol <= stewardsBase + maxPolCap,
            "total political Stewards added never exceed MaxPoliticalStewardFraction cap (" + (stewardsPol - stewardsBase) + " <= " + maxPolCap + ")");

        // Live TurnResolver.Resolve automatically populates DesiredPoliticalStewards and staffs Stewards!
        var wLive = SaveCodec.Load(SaveCodec.Save(w));
        new TurnResolver(new PhaseExecution(1)).Resolve(wLive, new Dictionary<int, List<Order>>());
        var capLive = wLive.Camps.Single(c => c.Id == cap.Id);
        int liveStewards = CultivationEconomy.Workers(capLive, WorkforceRoles.Steward);
        Check(liveStewards > stewardsBase,
            "live TurnResolver automatically staffs extra political Stewards via PolityObligation (" + liveStewards + " > " + stewardsBase + ")");

        // Acute famine: gracefully sheds political Stewards BEFORE starving Survival meals!
        var wFam = SaveCodec.Load(SaveCodec.Save(w));
        var capFam = wFam.Camps.Single(c => c.Id == cap.Id);
        capFam.PlantFood = 0;
        capFam.AnimalFood = 0;
        capFam.AquaticFood = 0;
        foreach (int tid in wFam.Map.Radius(capFam.Tile, 2))
        {
            var t = wFam.Tiles[tid];
            t.Food = 70;
            t.PotentialFood = 700;
            for (int s = 0; s < 4; s++) { t.Seasons[s].MaxFood = 70; t.Seasons[s].MaxPotentialFood = 700; }
        }

        var famBaseView = capFam.WithPrivateInventory();
        famBaseView.PolityObligation = null;
        var famBaseIntent = EconomicAllocationStrategy.Plan(wFam, famBaseView, EconomicIntent.From(famBaseView), out _, out var famBaseAlloc);

        var famPolView = capFam.WithPrivateInventory();
        famPolView.PolityObligation = new PolityTurnObligation { DesiredPoliticalStewards = maxPolCap };
        var famPolIntent = EconomicAllocationStrategy.Plan(wFam, famPolView, EconomicIntent.From(famPolView), out _, out var famPolAlloc);

        int stewardsFam = StaffCount(famPolIntent, WorkforceRoles.Steward);
        Check(stewardsFam < stewardsPol,
            "acute famine gracefully sheds political Stewards (" + stewardsPol + " -> " + stewardsFam + ")");
        Check(FoodWorkers(famPolAlloc) >= FoodWorkers(famBaseAlloc)
            && famPolAlloc.ExpectedSupply >= famBaseAlloc.ExpectedSupply - 1e-6,
            "political Steward request NEVER reduces Survival meal labor/supply during famine");
    }

    // ---- 15. SaveCodecRoundtripAndParallelDeterminism ----

    private static void SaveCodecRoundtripAndParallelDeterminism()
    {
        var baseWorld = BuildWorld(true, true, true, true, players: 6, width: 28, height: 16,
            withResources: true, expeditions: true, trade: true, physicalDemography: true, civic: true);
        baseWorld.Config.SmoothCalendar = new SmoothCalendarSettings { Started = true, EpochDays = baseWorld.Days };
        baseWorld.Config.TurnDays = SmoothCalendar.ExpectedDays(baseWorld);
        baseWorld.Config.FissionEnabled = true;
        baseWorld.Config.ImmigrationEnabled = true;

        var c0 = AddNeolithicVillage(baseWorld, 0, 4, 8, population: 175, copperWorking: true, husbandry: true);
        var c1 = AddNeolithicVillage(baseWorld, 1, 6, 8, population: 85, copperWorking: true, husbandry: true);
        var c2 = AddNeolithicVillage(baseWorld, 2, 8, 8, population: 80, copperWorking: true);
        var c3 = AddNeolithicVillage(baseWorld, 3, 12, 8, population: 95, copperWorking: true);
        var c4 = AddNeolithicVillage(baseWorld, 4, 14, 8, population: 95, copperWorking: false);
        var c5 = AddNeolithicVillage(baseWorld, 5, 18, 8, population: 130, copperWorking: true);

        AddRiverChain(baseWorld, 4, 8, 4);
        GrantCivic(baseWorld, c0, complexity: 0.70, accounting: true, stewards: 14);
        GrantCivic(baseWorld, c5, complexity: 0.55, accounting: true, stewards: 8);
        SetRole(c0, WorkforceRoles.Retinue, 16);
        c0.Inventory.CopperWeapons = 18;
        c0.Inventory.CopperIngots = 25;

        foreach (var c in baseWorld.Camps)
        {
            c.PlantFood = 65000;
            SeedLocalResources(baseWorld, c);
            c.EconomicLabor = new EconomicLaborPlan { LabourPriceSet = true, LabourPrice = 0.5 };
        }
        AddCopperBody(baseWorld, c1.Tile, 1, quantity: 50000, parts: 2500);
        CopperEconomy.CommitSmelter(baseWorld, c1, 2.5, baseWorld.Days);

        var g = PolityEconomy.EnsureGraph(baseWorld);
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = c0.Id, SubordinateCamp = c1.Id,
            Kind = PactKind.DirectAnnexed, DirectlyIntegrated = true, Form = TributeForm.StapleFood,
            AnnualBurdenShare = 0.14, Loyalty = 0.84, PatronCredibility = 0.85,
            DirectiveKind = (int)SubordinateDirective.FortifyPriority,
            FoundedDays = 1000, LastUpdatedDays = baseWorld.Days, NonAggressionUntilDays = baseWorld.Days + 20000,
            DefensiveLevyOwed = true, FamineReliefPromised = true
        });
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = c0.Id, SubordinateCamp = c2.Id,
            Kind = PactKind.PatronClient, DirectlyIntegrated = false, Form = TributeForm.PortableWealth,
            AnnualBurdenShare = 0.10, Loyalty = 0.82, PatronCredibility = 0.80,
            DirectiveKind = (int)SubordinateDirective.None,
            FoundedDays = 1000, LastUpdatedDays = baseWorld.Days, NonAggressionUntilDays = baseWorld.Days + 20000
        });
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = c5.Id, SubordinateCamp = c4.Id,
            Kind = PactKind.CoercedVassal, DirectlyIntegrated = false, Form = TributeForm.PortableWealth,
            AnnualBurdenShare = 0.18, Loyalty = 0.60, PatronCredibility = 0.45,
            DirectiveKind = (int)SubordinateDirective.ExportCopperOrCraft,
            FoundedDays = 1000, LastUpdatedDays = baseWorld.Days, NonAggressionUntilDays = baseWorld.Days + 20000
        });
        var confMems = new List<int> { c3.Id, c5.Id }; confMems.Sort();
        g.Confederacies.Add(new Confederacy
        {
            Id = g.NextPolityId++, FoundedTurn = 2, FoundedDays = 1000, AnchorCamp = confMems[0],
            Members = confMems, Cohesion = 0.72, SharedThreatMemory = 0.40, CrisisAidEnabled = true
        });
        GovernanceEconomy.UpdateCapitalStates(baseWorld);

        // Set rich mid-reign CapitalState fields to verify exact SaveCodec persistence!
        Check(GovernanceEconomy.TryFindCapitalState(baseWorld, c0.Id, out var c0St), "c0 CapitalState populated");
        c0St.ReignYears = 14.5;
        c0St.Legitimacy = 0.63;
        c0St.SuccessionCount = 2;
        c0St.RecentShockSeverity = 0.32;
        c0St.LastEnforcementEfficacy = 0.88;
        c0St.ShockPostureApplied = 1;

        foreach (var a in baseWorld.Camps)
            foreach (var b in baseWorld.Camps)
                if (a != b) Remember(baseWorld, a, b, populateIntel: true);

        // Part A: SaveCodec roundtrip preserves exact Fingerprint and every Slice D field!
        string fp0 = SaveCodec.Fingerprint(baseWorld);
        byte[] snapshot = SaveCodec.Save(baseWorld);
        var loaded = SaveCodec.Load(snapshot);
        Check(SaveCodec.Fingerprint(loaded) == fp0, "SaveCodec roundtrip preserves exact Fingerprint with full Slice D state");
        GovernanceEconomy.Validate(loaded); checks++;

        Check(GovernanceEconomy.TryFindCapitalState(loaded, c0.Id, out var lc0St), "loaded world preserves c0 CapitalState");
        Near(lc0St.ReignYears, 14.5, "SaveCodec preserves ReignYears");
        Near(lc0St.Legitimacy, 0.63, "SaveCodec preserves Legitimacy");
        Check(lc0St.SuccessionCount == 2 && lc0St.ShockPostureApplied == 1, "SaveCodec preserves SuccessionCount and ShockPostureApplied");
        Near(lc0St.RecentShockSeverity, 0.32, "SaveCodec preserves RecentShockSeverity");
        Near(lc0St.LastEnforcementEfficacy, 0.88, "SaveCodec preserves LastEnforcementEfficacy");

        var lp1 = PolityEconomy.OverlordPactOf(loaded, c1.Id);
        var lp4 = PolityEconomy.OverlordPactOf(loaded, c4.Id);
        Check(lp1 != null && lp1.DirectlyIntegrated && lp1.Kind == PactKind.DirectAnnexed
            && lp1.DirectiveKind == (int)SubordinateDirective.FortifyPriority && lp1.BandwidthCost > 0,
            "SaveCodec preserves DirectlyIntegrated, DirectAnnexed, DirectiveKind, BandwidthCost");
        Check(lp4 != null && !lp4.DirectlyIntegrated && lp4.DirectiveKind == (int)SubordinateDirective.ExportCopperOrCraft,
            "SaveCodec preserves indirect vassal DirectiveKind");

        // Part B: 5-way bit-exactness across Sequential, Desktop parallel, reversed-partition parallel, mid-save, and PlanningDraft!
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

        int c0Id = c0.Id, c1Id = c1.Id, c2Id = c2.Id, c4Id = c4.Id, c5Id = c5.Id;
        Dictionary<int, List<Order>> BuildOrders(WorldState w, int turn)
        {
            if (turn == 0)
            {
                return new Dictionary<int, List<Order>>
                {
                    [0] = new List<Order> { new Order(OrderKind.AnnexOrSubjugate, c0Id, target: c2Id, destination: -1, population: (int)ConquestMode.PeacefulAnnex) },
                    [5] = new List<Order> { new Order(OrderKind.IssueDirective, c5Id, target: c4Id, destination: -1, population: (int)SubordinateDirective.None) }
                };
            }
            if (turn == 1)
            {
                return new Dictionary<int, List<Order>>
                {
                    [0] = new List<Order> { new Order(OrderKind.IssueDirective, c0Id, target: c1Id, destination: -1, population: (int)SubordinateDirective.ExportCopperOrCraft) }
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

            byte[] draftBefore = SaveCodec.Save(wDraft);
            var draft = TurnPlanner.Draft(wDraft, 0, deskExec);
            Check(draftBefore.SequenceEqual(SaveCodec.Save(wDraft)), "TurnPlanner.Draft is strictly pure with Slice D governance");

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
            "PhaseExecution.Desktop matches sequential Fingerprint bit-identically with active Slice D governance");
        Check(SaveCodec.Fingerprint(wRev) == fpSeq,
            "reversed-partition parallel PhaseExecution matches sequential Fingerprint bit-identically");
        Check(SaveCodec.Fingerprint(wMid) == fpSeq,
            "mid-run SaveCodec roundtrip continuation matches continuous run bit-identically");
        Check(SaveCodec.Fingerprint(wDraft) == fpSeq,
            "Prepare(withDraft) matches Prepare(withoutDraft) bit-identically with active Slice D governance");
    }

    // ---- 16. ScaleStressTest3000Camps ----

    private static WorldState BuildGovernanceScaleWorld(int campCount, bool governanceEnabled, bool includeTradeAndCiv, out List<Order> orders)
    {
        int cols = 75;
        int rows = (campCount + cols - 1) / cols;
        int width = Math.Max(160, cols * 2 + 4);
        int height = Math.Max(90, rows * 2 + 4);
        var w = BuildWorld(true, true, true, governanceEnabled, players: campCount, width: width, height: height,
            withResources: false, trade: includeTradeAndCiv, physicalDemography: true, civic: true);
        w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;

        var camps = new List<Camp>(campCount);
        for (int i = 0; i < campCount; i++)
        {
            int gx = i % cols;
            int gy = i / cols;
            int x = 2 + gx * 2;
            int y = 2 + gy * 2;
            var c = AddNeolithicVillage(w, i, x, y, population: 70 + (i % 5) * 25,
                copperWorking: true, husbandry: (i % 6 == 0), bindNow: false);
            c.PlantFood = 55000;
            c.Inventory.CopperIngots = (i % 5 == 0) ? 25.0 : 4.0;
            c.Inventory.Cloth = 180.0;
            if (i % 5 == 0)
            {
                SetRole(c, WorkforceRoles.Retinue, 10);
                c.Inventory.CopperWeapons = 12;
            }
            camps.Add(c);
        }
        Ownership.Bind(w);
        for (int i = 0; i < camps.Count; i++)
        {
            InitVillageSociety(w, camps[i], copperWorking: true, kilnFiring: true,
                husbandry: (i % 6 == 0), construction: true, sailing: false);
            if (i % 5 == 0)
                GrantCivic(w, camps[i], complexity: 0.65, accounting: true, stewards: 10);
        }

        var g = PolityEconomy.EnsureGraph(w);
        orders = new List<Order>();

        // Partition 0 (~1/4): 4-member Confederacies
        int confEnd = (campCount / 4 / 4) * 4;
        for (int i = 0; i + 3 < confEnd; i += 4)
        {
            var mems = new List<int> { camps[i].Id, camps[i + 1].Id, camps[i + 2].Id, camps[i + 3].Id };
            mems.Sort();
            g.Confederacies.Add(new Confederacy
            {
                Id = g.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = mems[0],
                Members = mems, Cohesion = 0.72, SharedThreatMemory = 0.35, CrisisAidEnabled = true
            });
        }

        // Partition 1 (~1/2): Proto-states (1 core town + 3 ring vassals/patrons)
        int protoStart = confEnd;
        int protoEnd = protoStart + ((campCount / 2) / 5) * 5;
        for (int i = protoStart; i + 4 < protoEnd; i += 5)
        {
            var ov = camps[i];
            ov.Technologies[(int)Technology.AnimalHusbandry] = true;
            ov.Inventory.CopperIngots = 40.0;
            for (int s = 1; s <= 4; s++)
            {
                var sub = camps[i + s];
                bool makeIntegrated = governanceEnabled && s == 1;
                var kind = makeIntegrated ? PactKind.DirectAnnexed : (s == 2 ? PactKind.PatronClient : PactKind.CoercedVassal);
                var dir = !governanceEnabled ? SubordinateDirective.None
                    : (s == 1 ? SubordinateDirective.FortifyPriority
                    : (s == 3 ? SubordinateDirective.ExportCopperOrCraft : SubordinateDirective.None));
                g.Pacts.Add(new TributePact
                {
                    Id = g.NextPolityId++,
                    OverlordCamp = ov.Id,
                    SubordinateCamp = sub.Id,
                    Kind = kind,
                    DirectlyIntegrated = makeIntegrated,
                    DirectiveKind = (int)dir,
                    Form = w.Map.Distance(ov.Tile, sub.Tile) <= 3 ? TributeForm.StapleFood : TributeForm.PortableWealth,
                    AnnualBurdenShare = makeIntegrated ? 0.14 : (s == 2 ? 0.08 : 0.18),
                    Loyalty = makeIntegrated ? 0.82 : (s == 2 ? 0.80 : 0.58),
                    PatronCredibility = makeIntegrated ? 0.80 : 0.60,
                    FoundedDays = 0,
                    LastUpdatedDays = w.Days,
                    NonAggressionUntilDays = w.Days + 7300,
                    DefensiveLevyOwed = makeIntegrated || s == 2,
                    FamineReliefPromised = makeIntegrated || s == 2,
                    WealthPatronageActive = s == 2
                });
            }
        }

        if (governanceEnabled)
        {
            GovernanceEconomy.UpdateCapitalStates(w);
            if (g.CapitalStates != null)
            {
                for (int i = 0; i < g.CapitalStates.Count; i++)
                {
                    g.CapitalStates[i].ReignYears = 15.0 + (i % 7); // triggers live successions across capitals!
                    g.CapitalStates[i].Legitimacy = (i % 6 == 0) ? 0.30 : 0.72;
                }
            }
        }

        // Partition 2 (~1/4): Live orders (directives, peaceful annexations, demands, confederacies)
        for (int i = protoEnd; i + 1 < campCount; i += 2)
        {
            var a = camps[i];
            var b = camps[i + 1];
            if (w.Map.Distance(a.Tile, b.Tile) > 4) continue;
            Remember(w, a, b, populateIntel: true);
            Remember(w, b, a, populateIntel: true);
            if (((i - protoEnd) / 2) % 2 == 0)
            {
                SetRole(a, WorkforceRoles.Retinue, 10);
                a.Inventory.CopperWeapons = 12;
                b.LastCircumscription = 0.85;
                if (governanceEnabled)
                    orders.Add(new Order(OrderKind.AnnexOrSubjugate, a.Id, b.Id, -1, (int)ConquestMode.ConquerHarshSubjugate));
                else
                    orders.Add(new Order(OrderKind.DemandTribute, a.Id, b.Id, -1, DemandCode(TributeForm.PortableWealth, 0)));
            }
            else
            {
                orders.Add(new Order(OrderKind.ProposeConfederacy, a.Id, b.Id, -1, 1));
            }
        }
        return w;
    }

    private static void ScaleStressTest3000Camps()
    {
        // Warmup JIT
        var wWarm = BuildGovernanceScaleWorld(60, true, false, out var oWarm);
        var pWarm = PolityEconomy.Plan(wWarm, oWarm);
        var sWarm = PolityEconomy.Open(wWarm, pWarm, new TurnRecord());
        PolityEconomy.SettleAfterProduction(wWarm, sWarm, new TurnRecord());
        PolityEconomy.Close(wWarm, sWarm, new TurnRecord(), 20.0);
        GovernanceEconomy.Validate(wWarm);

        double MeasurePipeline(WorldState w, List<Order> orders, out double planMs, out double openMs, out double settleMs, out double closeMs)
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

        var w600 = BuildGovernanceScaleWorld(600, true, false, out var o600);
        double total600 = MeasurePipeline(w600, o600, out _, out _, out _, out _);
        PolityEconomy.Validate(w600);
        GovernanceEconomy.Validate(w600); checks++;

        var w3000D = BuildGovernanceScaleWorld(3000, true, false, out var o3000D);
        double food0 = TotalWorldFood(w3000D);
        double copper0 = WorldCopperMass(w3000D);
        int animals0 = w3000D.Herds.Sum(h => h.Animals);
        int pop0 = TotalLinkedPopulation(w3000D);

        double total3000D = MeasurePipeline(w3000D, o3000D, out double planMs, out double openMs, out double settleMs, out double closeMs);
        PolityEconomy.Validate(w3000D);
        GovernanceEconomy.Validate(w3000D); checks++;

        var w3000C = BuildGovernanceScaleWorld(3000, false, false, out var o3000C);
        double total3000C = MeasurePipeline(w3000C, o3000C, out _, out _, out _, out _);
        PolityEconomy.Validate(w3000C); checks++;

        Console.WriteLine("SLICE_D_SCALE_3000 camps=3000 leagues=" + w3000D.Polities.Confederacies.Count
            + " pacts=" + w3000D.Polities.Pacts.Count
            + " capitals=" + (w3000D.Polities.CapitalStates?.Count ?? 0)
            + " orders=" + o3000D.Count
            + " plan_ms=" + F(planMs)
            + " open_ms=" + F(openMs)
            + " settle_ms=" + F(settleMs)
            + " close_ms=" + F(closeMs)
            + " totalD_ms=" + F(total3000D)
            + " totalC_ms=" + F(total3000C)
            + " base600_ms=" + F(total600));

        // Exact conservation at 3,000 camps!
        Near(TotalWorldFood(w3000D), food0, "3,000-camp Slice D world strictly conserves total food", 1e-6);
        Near(WorldCopperMass(w3000D), copper0, "3,000-camp Slice D world strictly conserves copper mass", 1e-6);
        Check(w3000D.Herds.Sum(h => h.Animals) == animals0, "3,000-camp Slice D world strictly conserves animals");
        Check(TotalLinkedPopulation(w3000D) == pop0, "3,000-camp Slice D world strictly conserves linked population");

        // Linear O(C) scaling check!
        Check(total3000D < 3000.0, "3,000-camp Slice D polity+governance pipeline completes fast (" + F(total3000D, "F1") + " ms)");
        Check(total3000D < Math.Max(total600 * 14.0, 250.0),
            "3,000-camp Slice D pipeline scales linearly O(C) vs 600-camp baseline (" + F(total3000D, "F1") + " ms vs " + F(total600, "F1") + " ms)");
    }

    // =========================================================================
    //  FINAL MASTER PERFORMANCE & SCALE BENCHMARK (--chalcolithic-master-benchmark, §10.2)
    // =========================================================================

    private sealed class Tier1RunResult
    {
        public string Label;
        public double GenerationMs, TurnP50Ms, TurnP95Ms, TurnTotalMs, PostP50Ms, PostTotalMs;
        public double AllocP50MiB, PeakWorkingSetMiB, SaveMs, LoadMs;
        public int SaveBytes, Resolutions, TerminalCamps, AliveCamps, TerminalPop;
        public bool SaveRoundtripExact;
        public byte[] MatureSnapshot;
    }

    private static SimulationConfig BuildMatchedPreChalcolithicBaseline(SimulationConfig fullChalco)
    {
        var cfg = LoadConfigJson("AnnualLandFoodOpeningConfig.json");
        cfg.Width = fullChalco.Width;
        cfg.Height = fullChalco.Height;
        cfg.Players = fullChalco.Players;
        cfg.BenchmarkScale = fullChalco.BenchmarkScale;
        cfg.NeolithicSailingEnabled = fullChalco.NeolithicSailingEnabled;
        if (fullChalco.Preservation != null)
        {
            cfg.Preservation = new FoodPreservationSettings
            {
                StorageMultiplier = fullChalco.Preservation.StorageMultiplier,
                DistancePenaltyReduction = fullChalco.Preservation.DistancePenaltyReduction,
                PotsPerResident = fullChalco.Preservation.PotsPerResident,
                PracticePerYear = fullChalco.Preservation.PracticePerYear
            };
        }
        if (cfg.SmoothCalendar == null && fullChalco.SmoothCalendar != null)
        {
            cfg.SmoothCalendar = new SmoothCalendarSettings
            {
                Version = fullChalco.SmoothCalendar.Version,
                Curve = fullChalco.SmoothCalendar.Curve,
                NeolithicStartYear = fullChalco.SmoothCalendar.NeolithicStartYear,
                Started = fullChalco.SmoothCalendar.Started,
                EpochDays = fullChalco.SmoothCalendar.EpochDays
            };
        }
        cfg.Chalcolithic = null;
        return cfg;
    }

    private static Tier1RunResult RunTier1Profile(string label, SimulationConfig config, int seed, int postOpeningTurns,
        PhaseExecution execution, bool keepSnapshot, bool checkDeterminism)
    {
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        var genSw = Stopwatch.StartNew();
        var world = new WorldGenerator().Generate(seed, config);
        genSw.Stop();

        var resolver = new TurnResolver(execution);
        var allTurnMs = new List<double>();
        var postTurnMs = new List<double>();
        var allocs = new List<double>();
        int opening = 0, post = 0;

        while ((!world.Finished && opening < 12) || post < postOpeningTurns)
        {
            bool isPost = world.Finished;
            if (isPost) post++;
            else opening++;

            long allocBefore = GC.GetTotalAllocatedBytes(false);
            var sw = Stopwatch.StartNew();
            var plan = AiPlanning.Decide(world, execution);
            var prepared = TurnPlanner.Prepare(world, plan.Orders, plan.Traces, execution);
            resolver.Resolve(world, prepared);
            sw.Stop();
            long allocBytes = Math.Max(0, GC.GetTotalAllocatedBytes(false) - allocBefore);

            double ms = sw.Elapsed.TotalMilliseconds;
            allTurnMs.Add(ms);
            if (isPost) postTurnMs.Add(ms);
            allocs.Add(allocBytes / 1048576.0);
        }

        string fpBefore = SaveCodec.Fingerprint(world);
        var saveSw = Stopwatch.StartNew();
        byte[] bytes = SaveCodec.Save(world);
        saveSw.Stop();
        var loadSw = Stopwatch.StartNew();
        var restored = SaveCodec.Load(bytes);
        loadSw.Stop();
        bool roundtripExact = SaveCodec.Fingerprint(restored) == fpBefore;

        if (checkDeterminism)
        {
            var wSeq = SaveCodec.Load(bytes);
            var wPar = SaveCodec.Load(bytes);
            var seqExec = new PhaseExecution(1);
            var rSeq = new TurnResolver(seqExec);
            var rPar = new TurnResolver(execution);
            for (int t = 0; t < 2; t++)
            {
                var pSeq = AiPlanning.Decide(wSeq, seqExec);
                rSeq.Resolve(wSeq, TurnPlanner.Prepare(wSeq, pSeq.Orders, pSeq.Traces, seqExec));
                var pPar = AiPlanning.Decide(wPar, execution);
                rPar.Resolve(wPar, TurnPlanner.Prepare(wPar, pPar.Orders, pPar.Traces, execution));
            }
            bool detOk = SaveCodec.Fingerprint(wSeq) == SaveCodec.Fingerprint(wPar);
            Console.WriteLine("MASTER_BENCH_TIER1_DETERMINISM label=" + label
                + " sequentialVsDesktop4=" + (detOk ? "BIT_EXACT" : "DIVERGED"));
            if (!detOk)
                throw new Exception("Master benchmark Tier 1 Sequential vs Desktop(4) determinism diverged!");
        }

        var result = new Tier1RunResult
        {
            Label = label,
            GenerationMs = genSw.Elapsed.TotalMilliseconds,
            TurnP50Ms = Percentile(allTurnMs, 0.5),
            TurnP95Ms = Percentile(allTurnMs, 0.95),
            TurnTotalMs = allTurnMs.Sum(),
            PostP50Ms = Percentile(postTurnMs, 0.5),
            PostTotalMs = postTurnMs.Sum(),
            AllocP50MiB = Percentile(allocs, 0.5),
            PeakWorkingSetMiB = Process.GetCurrentProcess().PeakWorkingSet64 / 1048576.0,
            SaveMs = saveSw.Elapsed.TotalMilliseconds,
            LoadMs = loadSw.Elapsed.TotalMilliseconds,
            SaveBytes = bytes.Length,
            Resolutions = allTurnMs.Count,
            TerminalCamps = world.Camps.Count,
            AliveCamps = world.Camps.Count(c => world.LinkedPopulation(c) > 0),
            TerminalPop = TotalLinkedPopulation(world),
            SaveRoundtripExact = roundtripExact,
            MatureSnapshot = keepSnapshot ? bytes : null
        };

        Console.WriteLine("MASTER_BENCH_TIER1 label=" + result.Label
            + " genMs=" + F(result.GenerationMs, "F1")
            + " turns=" + result.Resolutions
            + " camps=" + result.AliveCamps + "/" + result.TerminalCamps
            + " pop=" + result.TerminalPop
            + " turnP50Ms=" + F(result.TurnP50Ms, "F2")
            + " turnP95Ms=" + F(result.TurnP95Ms, "F2")
            + " postP50Ms=" + F(result.PostP50Ms, "F2")
            + " turnTotalMs=" + F(result.TurnTotalMs, "F1")
            + " allocP50MiB=" + F(result.AllocP50MiB, "F2")
            + " peakWsMiB=" + F(result.PeakWorkingSetMiB, "F1")
            + " saveMs=" + F(result.SaveMs, "F1")
            + " loadMs=" + F(result.LoadMs, "F1")
            + " saveExact=" + result.SaveRoundtripExact);

        return result;
    }

    private static WorldState BuildBenchmarkMatureWorld(int campCount, int mode)
    {
        // mode: 0 = Pre-Chalcolithic Baseline (Chalcolithic == null), 1 = Slice C (GovernanceEnabled=false), 2 = Full Slice D
        bool chalco = mode > 0;
        bool gov = mode == 2;
        int cols = campCount <= 500 ? 25 : 75;
        int width = 512;
        int height = 256;
        int initPlayers = Math.Min(320, campCount);
        var w = BuildWorld(chalco, chalco, chalco, gov, players: initPlayers, width: width, height: height,
            withResources: false, trade: true, physicalDemography: true, civic: true);
        w.Config.BenchmarkScale = true;
        w.PlayerCount = campCount;
        w.Config.FissionEnabled = false;
        w.Config.ImmigrationEnabled = true;
        if (w.Config.Chalcolithic != null)
            w.Config.Chalcolithic.RaidVarianceHalfWidth = 0;

        var camps = new List<Camp>(campCount);
        for (int i = 0; i < campCount; i++)
        {
            int gx = i % cols;
            int gy = i / cols;
            int x = 4 + gx * 3;
            int y = 4 + gy * 3;
            var c = AddNeolithicVillage(w, i, x, y, population: 80 + (i % 5) * 25,
                copperWorking: chalco, husbandry: (i % 6 == 0), bindNow: false);
            c.PlantFood = 60000;
            c.Inventory.Cloth = 160 + (i % 3) * 80;
            c.Inventory.HousingMaterial = 40 + ((i + 1) % 3) * 35;
            if (chalco)
            {
                c.Inventory.CopperIngots = (i % 5 == 0) ? 24.0 : 4.0;
                if (i % 5 == 0)
                {
                    SetRole(c, WorkforceRoles.Retinue, 10);
                    c.Inventory.CopperWeapons = 12;
                }
            }
            camps.Add(c);
        }
        Ownership.Bind(w);
        for (int i = 0; i < camps.Count; i++)
        {
            InitVillageSociety(w, camps[i], copperWorking: chalco, kilnFiring: true,
                husbandry: (i % 6 == 0), construction: true, sailing: false);
            if (i % 5 == 0)
                GrantCivic(w, camps[i], complexity: 0.65, accounting: true, stewards: 10);
        }

        // Local contacts across adjacent neighbors in the grid (realistic bounded contact density).
        for (int i = 0; i < campCount; i++)
        {
            int gx = i % cols;
            int gy = i / cols;
            if (gx + 1 < cols && i + 1 < campCount)
            {
                Remember(w, camps[i], camps[i + 1], populateIntel: chalco);
                Remember(w, camps[i + 1], camps[i], populateIntel: chalco);
            }
            if (i + cols < campCount)
            {
                Remember(w, camps[i], camps[i + cols], populateIntel: chalco);
                Remember(w, camps[i + cols], camps[i], populateIntel: chalco);
            }
        }

        if (chalco)
        {
            var g = PolityEconomy.EnsureGraph(w);
            int confEnd = (campCount / 4 / 4) * 4;
            for (int i = 0; i + 3 < confEnd; i += 4)
            {
                var mems = new List<int> { camps[i].Id, camps[i + 1].Id, camps[i + 2].Id, camps[i + 3].Id };
                mems.Sort();
                g.Confederacies.Add(new Confederacy
                {
                    Id = g.NextPolityId++, FoundedTurn = 1, FoundedDays = 0, AnchorCamp = mems[0],
                    Members = mems, Cohesion = 0.72, SharedThreatMemory = 0.30, CrisisAidEnabled = true
                });
            }
            int protoStart = confEnd;
            int protoEnd = protoStart + ((campCount / 2) / 5) * 5;
            for (int i = protoStart; i + 4 < protoEnd; i += 5)
            {
                var ov = camps[i];
                for (int s = 1; s <= 4; s++)
                {
                    var sub = camps[i + s];
                    bool makeInt = gov && s == 1;
                    g.Pacts.Add(new TributePact
                    {
                        Id = g.NextPolityId++, OverlordCamp = ov.Id, SubordinateCamp = sub.Id,
                        Kind = makeInt ? PactKind.DirectAnnexed : (s == 2 ? PactKind.PatronClient : PactKind.CoercedVassal),
                        DirectlyIntegrated = makeInt,
                        DirectiveKind = gov && s == 1 ? (int)SubordinateDirective.FortifyPriority : 0,
                        Form = w.Map.Distance(ov.Tile, sub.Tile) <= 3 ? TributeForm.StapleFood : TributeForm.PortableWealth,
                        AnnualBurdenShare = makeInt ? 0.14 : (s == 2 ? 0.08 : 0.16),
                        Loyalty = makeInt ? 0.82 : 0.68,
                        PatronCredibility = 0.75,
                        FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 7300,
                        DefensiveLevyOwed = makeInt || s == 2, FamineReliefPromised = makeInt || s == 2
                    });
                }
            }
            if (gov) GovernanceEconomy.UpdateCapitalStates(w);
        }

        return w;
    }

    private static double MeasureFullTurns(WorldState w, PhaseExecution exec, int turns)
    {
        var resolver = new TurnResolver(exec);
        var times = new List<double>(turns);
        for (int t = 0; t < turns; t++)
        {
            var sw = Stopwatch.StartNew();
            var plan = AiPlanning.Decide(w, exec);
            var prep = TurnPlanner.Prepare(w, plan.Orders, plan.Traces, exec);
            resolver.Resolve(w, prep);
            sw.Stop();
            times.Add(sw.Elapsed.TotalMilliseconds);
        }
        return times.Average();
    }

    public static void RunMasterBenchmark(string tierFilter = null)
    {
        bool run1 = true, run2a = true, run2b = true, run3 = true;
        if (!string.IsNullOrWhiteSpace(tierFilter) && !string.Equals(tierFilter, "all", StringComparison.OrdinalIgnoreCase))
        {
            var set = new HashSet<string>(tierFilter.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim().ToLowerInvariant()));
            run1 = set.Contains("1");
            run2a = set.Contains("2a") || set.Contains("2");
            run2b = set.Contains("2b") || set.Contains("2");
            run3 = set.Contains("3");
        }

        Console.WriteLine("=== CHALCOLITHIC MASTER BENCHMARK (§10.2" + (string.IsNullOrWhiteSpace(tierFilter) ? "" : ", tier=" + tierFilter) + ") ===");
        var exec = new PhaseExecution(4, 64);

        Tier1RunResult t1Full = null;
        byte[] mature500Snap = null;

        // ---- TIER 1: Standard 1024x512, Players=80, seed=1729, 12 opening + 20 post turns ----
        if (run1)
        {
            Console.WriteLine("--- TIER 1: 1024x512, Players=80, seed=1729, 12 opening + 20 post turns ---");
            var fullCfg = LoadConfigJson("ChalcolithicOpeningConfig.json");
            fullCfg.Width = 1024; fullCfg.Height = 512; fullCfg.Players = 80;

            var sliceCCfg = LoadConfigJson("ChalcolithicOpeningConfig.json");
            sliceCCfg.Width = 1024; sliceCCfg.Height = 512; sliceCCfg.Players = 80;
            sliceCCfg.Chalcolithic.GovernanceEnabled = false;

            var baseCfg = BuildMatchedPreChalcolithicBaseline(fullCfg);

            var t1Base = RunTier1Profile("PreChalcolithicBaseline", baseCfg, 1729, 20, exec, keepSnapshot: false, checkDeterminism: false);
            var t1SliceC = RunTier1Profile("ChalcolithicSliceC", sliceCCfg, 1729, 20, exec, keepSnapshot: false, checkDeterminism: false);
            t1Full = RunTier1Profile("ChalcolithicFullABCD", fullCfg, 1729, 20, exec, keepSnapshot: run3, checkDeterminism: true);

            double t1FullVsBaseP50Pct = 100.0 * (t1Full.TurnP50Ms - t1Base.TurnP50Ms) / Math.Max(1e-6, t1Base.TurnP50Ms);
            double t1FullVsBaseTotalPct = 100.0 * (t1Full.TurnTotalMs - t1Base.TurnTotalMs) / Math.Max(1e-6, t1Base.TurnTotalMs);
            double t1DvsCP50Pct = 100.0 * (t1Full.TurnP50Ms - t1SliceC.TurnP50Ms) / Math.Max(1e-6, t1SliceC.TurnP50Ms);
            double t1DvsCTotalPct = 100.0 * (t1Full.TurnTotalMs - t1SliceC.TurnTotalMs) / Math.Max(1e-6, t1SliceC.TurnTotalMs);

            Console.WriteLine("MASTER_BENCH_TIER1_SUMMARY fullVsBaseP50=" + F(t1FullVsBaseP50Pct, "+0.00;-0.00;0.00") + "%"
                + " fullVsBaseTotal=" + F(t1FullVsBaseTotalPct, "+0.00;-0.00;0.00") + "%"
                + " sliceDvsCP50=" + F(t1DvsCP50Pct, "+0.00;-0.00;0.00") + "%"
                + " sliceDvsCTotal=" + F(t1DvsCTotalPct, "+0.00;-0.00;0.00") + "%"
                + " gateFull(<15%)=" + (t1FullVsBaseP50Pct < 15.0 ? "PASS" : "WARN")
                + " gateSliceD(<4%)=" + (t1DvsCP50Pct < 4.0 ? "PASS" : "WARN"));
        }

        // ---- TIER 2A: Controlled 500 vs 3,000-Camp Paired Scaling + PhaseProfile ----
        if (run2a)
        {
            Console.WriteLine("--- TIER 2A: Controlled 500 vs 3,000-Camp Paired Scaling (512x256, PhaseExecution(4,64)) ---");
            // JIT warmup
            MeasureFullTurns(BuildBenchmarkMatureWorld(100, 2), exec, 1);

            var w500Base = BuildBenchmarkMatureWorld(500, 0);
            var w500C = BuildBenchmarkMatureWorld(500, 1);
            var w500D = BuildBenchmarkMatureWorld(500, 2);
            double ms500Base = MeasureFullTurns(w500Base, exec, 2);
            double ms500C = MeasureFullTurns(w500C, exec, 2);
            double ms500D = MeasureFullTurns(w500D, exec, 2);
            if (run3) mature500Snap = SaveCodec.Save(w500D);
            w500Base = null; w500C = null; w500D = null; GC.Collect();

            var w3000Base = BuildBenchmarkMatureWorld(3000, 0);
            double ms3000Base = MeasureFullTurns(w3000Base, exec, 2);
            w3000Base = null; GC.Collect();

            var w3000C = BuildBenchmarkMatureWorld(3000, 1);
            double ms3000C = MeasureFullTurns(w3000C, exec, 2);
            w3000C = null; GC.Collect();

            var w3000D = BuildBenchmarkMatureWorld(3000, 2);
            double ms3000D = MeasureFullTurns(w3000D, exec, 2);

            double perCamp500D = ms500D / 500.0;
            double perCamp3000D = ms3000D / 3000.0;
            double scalingRatio = perCamp3000D / Math.Max(1e-9, perCamp500D);
            double delta3000DvsC = 100.0 * (ms3000D - ms3000C) / Math.Max(1e-6, ms3000C);
            double delta3000FullVsBase = 100.0 * (ms3000D - ms3000Base) / Math.Max(1e-6, ms3000Base);

            Console.WriteLine("MASTER_BENCH_TIER2A_SCALING"
                + " ms500(Base/C/D)=" + F(ms500Base, "F1") + "/" + F(ms500C, "F1") + "/" + F(ms500D, "F1")
                + " ms3000(Base/C/D)=" + F(ms3000Base, "F1") + "/" + F(ms3000C, "F1") + "/" + F(ms3000D, "F1")
                + " msPerCamp(500->3000)=" + F(perCamp500D, "F3") + "->" + F(perCamp3000D, "F3")
                + " ratio=" + F(scalingRatio, "F3") + "x"
                + " sliceDvsC=" + F(delta3000DvsC, "+0.00;-0.00;0.00") + "%"
                + " fullVsBase=" + F(delta3000FullVsBase, "+0.00;-0.00;0.00") + "%"
                + " gateRatio(<=1.25)=" + (scalingRatio <= 1.25 ? "PASS" : "WARN")
                + " gateSliceD(<4%)=" + (delta3000DvsC < 4.0 ? "PASS" : "WARN")
                + " gateFull(<15%)=" + (delta3000FullVsBase < 15.0 ? "PASS" : "WARN"));

            // PhaseProfile scalar breakdown on 3,000-camp Slice D world
            PhaseProfile.Reset();
            PhaseProfile.Enabled = true;
            try
            {
                var seqExec = new PhaseExecution(1);
                var seqRes = new TurnResolver(seqExec);
                var pPlan = AiPlanning.Decide(w3000D, seqExec);
                var pPrep = TurnPlanner.Prepare(w3000D, pPlan.Orders, pPlan.Traces, seqExec);
                seqRes.Resolve(w3000D, pPrep);
            }
            finally
            {
                PhaseProfile.Enabled = false;
            }
            var topRows = PhaseProfile.Rows().OrderByDescending(r => r.ExclusiveMs).Take(15).ToArray();
            Console.WriteLine("MASTER_BENCH_TIER2A_PHASE_PROFILE top15_by_exclusiveMs (3000 camps, scalar):");
            for (int i = 0; i < topRows.Length; i++)
            {
                var r = topRows[i];
                Console.WriteLine("  PHASE_ROW " + r.Path + " exclMs=" + F(r.ExclusiveMs, "F2")
                    + " inclMs=" + F(r.InclusiveMs, "F2") + " calls=" + r.Calls);
            }
            w3000D = null; GC.Collect();
        }

        // ---- TIER 2B: Live 2048x1024, Players=320, BenchmarkScale=true Stress Run ----
        if (run2b)
        {
            Console.WriteLine("--- TIER 2B: Live 2048x1024, Players=320, BenchmarkScale=true, seed=1729 ---");
            var cfg320 = LoadConfigJson("ChalcolithicOpeningConfig.json");
            cfg320.Width = 2048; cfg320.Height = 1024; cfg320.Players = 320; cfg320.BenchmarkScale = true;
            var t2bGenSw = Stopwatch.StartNew();
            var w320 = new WorldGenerator().Generate(1729, cfg320);
            t2bGenSw.Stop();
            Console.WriteLine("  TIER2B_GEN genMs=" + F(t2bGenSw.Elapsed.TotalMilliseconds, "F1") + " camps=" + w320.Camps.Count);

            var res320 = new TurnResolver(exec);
            var t320Ms = new List<double>();
            var t320PerCamp = new List<(int Camps, double Ms)>();
            int open320 = 0, post320 = 0;
            while ((!w320.Finished && open320 < 12) || post320 < 20)
            {
                if (w320.Finished) post320++;
                else open320++;
                var sw = Stopwatch.StartNew();
                var pl = AiPlanning.Decide(w320, exec);
                var pr = TurnPlanner.Prepare(w320, pl.Orders, pl.Traces, exec);
                res320.Resolve(w320, pr);
                sw.Stop();
                double ms = sw.Elapsed.TotalMilliseconds;
                t320Ms.Add(ms);
                t320PerCamp.Add((w320.Camps.Count, ms));
                if (t320Ms.Count == 1 || t320Ms.Count % 5 == 0 || post320 == 20)
                    Console.WriteLine("  TIER2B_TURN step=" + t320Ms.Count + " post=" + post320
                        + " camps=" + w320.Camps.Count + " ms=" + F(ms, "F1")
                        + " msPerCamp=" + F(ms / Math.Max(1, w320.Camps.Count), "F3"));
            }
            string fp320 = SaveCodec.Fingerprint(w320);
            byte[] bytes320 = SaveCodec.Save(w320);
            bool exact320 = SaveCodec.Fingerprint(SaveCodec.Load(bytes320)) == fp320;
            Console.WriteLine("MASTER_BENCH_TIER2B_320TRIBES genMs=" + F(t2bGenSw.Elapsed.TotalMilliseconds, "F1")
                + " turns=" + t320Ms.Count
                + " terminalCamps=" + w320.Camps.Count
                + " aliveCamps=" + w320.Camps.Count(c => w320.LinkedPopulation(c) > 0)
                + " pop=" + TotalLinkedPopulation(w320)
                + " turnP50Ms=" + F(Percentile(t320Ms, 0.5), "F2")
                + " turnP95Ms=" + F(Percentile(t320Ms, 0.95), "F2")
                + " turnTotalMs=" + F(t320Ms.Sum(), "F1")
                + " peakWsMiB=" + F(Process.GetCurrentProcess().PeakWorkingSet64 / 1048576.0, "F1")
                + " saveExact=" + exact320);
            w320 = null; bytes320 = null; GC.Collect();
        }

        // ---- TIER 3: RL Step Latency on Mature 500+ Camp Snapshot (100 Agents) ----
        if (run3)
        {
            Console.WriteLine("--- TIER 3: RL Step Latency (100 Agents, SchemaVersion=32, Build vs BuildForValidation Parity) ---");
            WorldState rlWorld;
            string rlSource;
            if (t1Full != null && t1Full.TerminalCamps >= 500 && t1Full.MatureSnapshot != null)
            {
                rlWorld = SaveCodec.Load(t1Full.MatureSnapshot);
                rlSource = "Tier1Mature";
            }
            else if (mature500Snap != null)
            {
                rlWorld = SaveCodec.Load(mature500Snap);
                rlSource = "Tier2Mature500";
            }
            else
            {
                rlWorld = BuildBenchmarkMatureWorld(500, 2);
                MeasureFullTurns(rlWorld, exec, 1);
                rlSource = "StandaloneMature500";
            }
            var rlBuilder = new AgentObservationBuilder();
            var rlIndex = new PlanningIndex(rlWorld);
            var rlPlayers = rlWorld.Camps
                .Where(c => rlWorld.LinkedPopulation(c) > 0)
                .OrderBy(c => c.Player)
                .Select(c => c.Player)
                .Distinct()
                .Take(100)
                .ToArray();

            // Warmup 3 agents
            for (int i = 0; i < Math.Min(3, rlPlayers.Length); i++)
            {
                var ow = rlBuilder.Build(rlWorld, rlPlayers[i], rlIndex);
                LegalActions.Build(ow);
                ObservationContract.Serialize(ow, rlWorld.Camps.First(c => c.Player == rlPlayers[i]).Mandate);
            }

            var rlLatencies = new List<double>(rlPlayers.Length);
            int parityChecked = 0, parityMatched = 0, valKnownViolations = 0;
            for (int i = 0; i < rlPlayers.Length; i++)
            {
                int p = rlPlayers[i];
                var mandate = rlWorld.Camps.First(c => c.Player == p).Mandate;
                var sw = Stopwatch.StartNew();
                var obsFull = rlBuilder.Build(rlWorld, p, rlIndex);
                var masks = LegalActions.Build(obsFull);
                string json = ObservationContract.Serialize(obsFull, mandate);
                sw.Stop();
                rlLatencies.Add(sw.Elapsed.TotalMilliseconds);
                if (string.IsNullOrEmpty(json)) throw new Exception("Empty RL observation JSON");

                // Parity check against BuildForValidation
                var obsVal = rlBuilder.BuildForValidation(rlWorld, p, rlIndex);
                if (obsVal.KnownSettlements.Count != 0) valKnownViolations++;
                for (int m = 0; m < masks.Length; m++)
                {
                    var acts = masks[m].Actions;
                    for (int a = 0; a < acts.Count; a++)
                    {
                        var ord = acts[a];
                        parityChecked++;
                        bool vFull = OrderRules.Validate(obsFull, ord) == null;
                        bool vVal = OrderRules.Validate(obsVal, ord) == null;
                        if (vFull && vVal) parityMatched++;
                    }
                }
            }

            double rlP50 = Percentile(rlLatencies, 0.5);
            double rlP95 = Percentile(rlLatencies, 0.95);
            double rlMax = rlLatencies.Count > 0 ? rlLatencies.Max() : 0.0;
            Console.WriteLine("MASTER_BENCH_TIER3_RL source=" + rlSource
                + " camps=" + rlWorld.Camps.Count
                + " agents=" + rlPlayers.Length
                + " schema=" + AgentObservation.SchemaVersion
                + " medianMs=" + F(rlP50, "F3")
                + " p95Ms=" + F(rlP95, "F3")
                + " maxMs=" + F(rlMax, "F3")
                + " parity=" + parityMatched + "/" + parityChecked
                + " valKnownViolations=" + valKnownViolations
                + " gate(<2.0ms)=" + (rlP50 < 2.0 ? "PASS" : "WARN")
                + " gateParity(100%)=" + (parityMatched == parityChecked && valKnownViolations == 0 ? "PASS" : "FAIL"));
        }
    }

    // =========================================================================
    //  8-SEED BROAD-SPECTRUM POLITY ECOSYSTEM CENSUS (--chalcolithic-ecosystem-census, §10.3)
    // =========================================================================

    private sealed class CensusSeedStats
    {
        public string Name;
        public WorldShape Shape;
        public int Seed, Width, Height, InitialPlayers, TotalTurns, PostTurns;
        public int TerminalCamps, AliveCamps, TerminalPop;
        public double ElapsedSec;

        // Dimension 1: Core-Plus-Ring Proto-States
        public int AnnexingCapitals, CorePlusRingCapitals, TerminalDirectAnnexed, TerminalIndirectVassals, TerminalHegClients;
        public int MaxAnnexedCore;
        public double MedianAnnexedCore, MeanOmega;
        public int DirectAnnexedEvents;

        // Dimension 2: Cycling Early Warlords
        public int HarshSubjugationEvents, ForcedNucleationEvents, SuccessionEvents, SuccessionFractureEvents, CoreDeintegratedEvents, VassalSecededEvents, VassalSubjugatedEvents, DirectivesIssued;

        // Dimension 3: Institutional Durability Separation
        public int RiverAccSuccessions, RiverAccFractures, OverlandNoAccSuccessions, OverlandNoAccFractures;
        public List<double> RiverAccPactYears = new List<double>();
        public List<double> OverlandNoAccPactYears = new List<double>();

        // Dimension 4: Greek-Style Confederacies
        public int ConfFounded, ConfJoined, ConfDissolved, DelianConversions, TerminalConfs, TerminalConfMembers;

        // Dimension 5: Voluntary Patrons, Peaceful Low-M Hubs & Copper Corridors
        public int PatronFormed, PatronFailed, ClientDefected, PatronRelief, TerminalPatronPacts;
        public int TerminalSmelters, CopperProductionReceipts, CopperTrades;
        public int LowMCount, HighMCount;
        public double LowMMeanPop, HighMMeanPop, LowMMeanQoL, HighMMeanQoL, LowMMeanNutr, HighMMeanNutr;
        public int QuadStratMartial, QuadEgalMartial, QuadEgalMercantile, QuadStratMercantile;

        // Dimension 6: Physical Conservation & Invariants
        public int Exceptions, RejectedOrders, InvariantFailures;
        public bool SaveRoundtripExact;

        // Dimension 7: Urban Fission & Deliberate Colonization (additive telemetry)
        public int FissionEvents, ColonyEvents, ColonyAutonomous, ColonyIntegrated, ColoniesAlive, MaxConfSize;
        public double MeanConfSize, MeanProtoSize;
        public List<int> ColonyCampIds = new List<int>();
    }

    private static bool IsCopperTradeGood(TradeGood g)
        => g == TradeGood.CopperOre || g == TradeGood.CopperIngots || g == TradeGood.CopperTools || g == TradeGood.CopperWeapons;

    private static CensusSeedStats RunSingleCensusWorld(string name, WorldShape shape, int seed, int width, int height, int players, int postTurns, PhaseExecution exec)
    {
        var stats = new CensusSeedStats
        {
            Name = name, Shape = shape, Seed = seed, Width = width, Height = height, InitialPlayers = players
        };
        var sw = Stopwatch.StartNew();

        var cfg = LoadConfigJson("ChalcolithicOpeningConfig.json");
        cfg.Shape = shape;
        cfg.Width = width;
        cfg.Height = height;
        cfg.Players = players;
        if (width <= 256)
            cfg.StartSeparation = Math.Min(cfg.StartSeparation, 6);

        var world = new WorldGenerator().Generate(seed, cfg);
        var resolver = new TurnResolver(exec);
        var builder = new AgentObservationBuilder();

        // Track active pact birth metadata for Dimension 3 duration accounting.
        var pactMeta = new Dictionary<int, (double FoundedDays, bool IsRiverAcc, bool IsOverlandNoAcc)>();

        bool ClassifyCapital(WorldState w, Camp ov, out bool isRiverAcc, out bool isOverlandNoAcc)
        {
            isRiverAcc = false;
            isOverlandNoAcc = false;
            if (ov == null || ov.Population <= 0) return false;
            bool has3A = CivicGovernance.HasAccounting(w, ov);
            var subs = PolityEconomy.SubordinatesOf(w, ov.Id);
            bool anyCorridor = false;
            for (int i = 0; i < subs.Count; i++)
            {
                var sc = w.Camps.FirstOrDefault(x => x.Id == subs[i].SubordinateCamp);
                if (sc == null || sc.Population <= 0) continue;
                GovernanceEconomy.EffectiveDistance(w, ov, sc, out _, out bool sr, out bool ss);
                if (sr || ss) { anyCorridor = true; break; }
            }
            if (has3A && anyCorridor) { isRiverAcc = true; return true; }
            if (!has3A && !anyCorridor) { isOverlandNoAcc = true; return true; }
            return false;
        }

        int opening = 0, post = 0;
        while ((!world.Finished && opening < 12) || post < postTurns)
        {
            bool isPost = world.Finished;
            if (isPost) post++;
            else opening++;
            stats.TotalTurns++;
            if (isPost) stats.PostTurns++;

            try
            {
                var plan = AiPlanning.Decide(world, exec);
                // Validate every AI order strictly against observation rules!
                var valIdx = new PlanningIndex(world);
                foreach (var kv in plan.Orders)
                {
                    if (kv.Value == null || kv.Value.Count == 0) continue;
                    var obsVal = builder.BuildForValidation(world, kv.Key, valIdx);
                    for (int i = 0; i < kv.Value.Count; i++)
                        if (OrderRules.Validate(obsVal, kv.Value[i]) != null)
                            stats.RejectedOrders++;
                }

                // Snapshot active pacts prior to resolution to detect ended pact lifespans.
                var prevPactIds = new HashSet<int>();
                if (world.Polities?.Pacts != null)
                {
                    for (int i = 0; i < world.Polities.Pacts.Count; i++)
                    {
                        var p = world.Polities.Pacts[i];
                        if (p == null) continue;
                        prevPactIds.Add(p.Id);
                        if (!pactMeta.ContainsKey(p.Id))
                        {
                            var ov = world.Camps.FirstOrDefault(c => c.Id == p.OverlordCamp);
                            ClassifyCapital(world, ov, out bool ra, out bool ona);
                            pactMeta[p.Id] = (p.FoundedDays, ra, ona);
                        }
                    }
                }

                var prepared = TurnPlanner.Prepare(world, plan.Orders, plan.Traces, exec);
                var rec = resolver.Resolve(world, prepared);

                GovernanceEconomy.Validate(world);
                PolityEconomy.Validate(world);
                double copperNow = WorldCopperMass(world);
                if (double.IsNaN(copperNow) || double.IsInfinity(copperNow) || copperNow < -1e-9
                    || world.Herds.Any(h => h.Animals < 0)
                    || world.Camps.Any(c => c.Food < -1e-6))
                    stats.InvariantFailures++;

                // Record lifespans for ended pacts
                var alivePactIds = new HashSet<int>();
                if (world.Polities?.Pacts != null)
                    for (int i = 0; i < world.Polities.Pacts.Count; i++)
                        if (world.Polities.Pacts[i] != null) alivePactIds.Add(world.Polities.Pacts[i].Id);

                foreach (int pid in prevPactIds)
                {
                    if (!alivePactIds.Contains(pid) && pactMeta.TryGetValue(pid, out var meta))
                    {
                        double yrs = Math.Max(0.0, (world.Days - meta.FoundedDays) / world.Config.DaysPerYear);
                        if (meta.IsRiverAcc) stats.RiverAccPactYears.Add(yrs);
                        else if (meta.IsOverlandNoAcc) stats.OverlandNoAccPactYears.Add(yrs);
                        pactMeta.Remove(pid);
                    }
                }

                // Tally PolityReports
                if (rec.PolityReports != null)
                {
                    for (int i = 0; i < rec.PolityReports.Count; i++)
                    {
                        var pr = rec.PolityReports[i];
                        if (pr == null || string.IsNullOrEmpty(pr.Kind)) continue;
                        switch (pr.Kind)
                        {
                            case "DirectAnnexed": stats.DirectAnnexedEvents++; break;
                            case "HarshSubjugation": stats.HarshSubjugationEvents++; break;
                            case "VassalSubjugated":
                                stats.VassalSubjugatedEvents++;
                                if (string.Equals(pr.Detail, "HarshSubjugation", StringComparison.Ordinal)
                                    || pr.Quantity >= world.Config.Chalcolithic.TributeTierHeavy - 1e-6)
                                    stats.HarshSubjugationEvents++;
                                break;
                            case "ForcedNucleation": stats.ForcedNucleationEvents++; break;
                            case "Succession":
                            {
                                stats.SuccessionEvents++;
                                var ov = world.Camps.FirstOrDefault(c => c.Id == pr.ActorCamp);
                                ClassifyCapital(world, ov, out bool ra, out bool ona);
                                if (ra) stats.RiverAccSuccessions++;
                                else if (ona) stats.OverlandNoAccSuccessions++;
                                break;
                            }
                            case "SuccessionFracture":
                            {
                                stats.SuccessionFractureEvents++;
                                var ov = world.Camps.FirstOrDefault(c => c.Id == pr.TargetCamp);
                                ClassifyCapital(world, ov, out bool ra, out bool ona);
                                if (ra) stats.RiverAccFractures++;
                                else if (ona) stats.OverlandNoAccFractures++;
                                break;
                            }
                            case "CoreDeintegrated": stats.CoreDeintegratedEvents++; break;
                            case "VassalSeceded": stats.VassalSecededEvents++; break;
                            case "DirectiveIssued":
                            case "DirectiveUpdated":
                                stats.DirectivesIssued++;
                                break;
                            case "ConfederacyFounded": stats.ConfFounded++; break;
                            case "ConfederacyJoined": stats.ConfJoined++; break;
                            case "ConfederacyDissolved": stats.ConfDissolved++; break;
                            case "DelianLeagueConversion": stats.DelianConversions++; break;
                            case "PatronPactFormed": stats.PatronFormed++; break;
                            case "PatronDefenseFailed": stats.PatronFailed++; break;
                            case "ClientDefected": stats.ClientDefected++; break;
                            case "PatronFamineRelief": stats.PatronRelief++; break;
                        }
                    }
                }

                // Tally fissions & deliberate colonies
                if (rec.Fissions != null) stats.FissionEvents += rec.Fissions.Count;
                if (rec.Colonies != null)
                {
                    for (int i = 0; i < rec.Colonies.Count; i++)
                    {
                        var col = rec.Colonies[i];
                        if (col == null) continue;
                        stats.ColonyEvents++;
                        stats.ColonyCampIds.Add(col.ColonyCamp);
                        if (col.CommittedCharter == ColonyCharter.IntegratedCore) stats.ColonyIntegrated++;
                        else stats.ColonyAutonomous++;
                    }
                }

                // Tally copper trades & smelting/recasting production
                if (rec.Trades != null)
                    for (int i = 0; i < rec.Trades.Count; i++)
                        if (rec.Trades[i] != null && (IsCopperTradeGood(rec.Trades[i].Want) || IsCopperTradeGood(rec.Trades[i].Give)))
                            stats.CopperTrades++;
                if (rec.Production != null)
                    for (int i = 0; i < rec.Production.Count; i++)
                    {
                        var prod = rec.Production[i];
                        if (prod != null && prod.Output > 0
                            && (prod.Good == CraftGood.CopperSmelting || prod.Good == CraftGood.CopperTools || prod.Good == CraftGood.CopperWeapons))
                            stats.CopperProductionReceipts++;
                    }
            }
            catch (Exception ex)
            {
                stats.Exceptions++;
                Console.Error.WriteLine("CENSUS_ERROR seed=" + name + " turn=" + world.Turn + ": " + ex.Message);
                break;
            }
        }

        // Terminal census snapshot
        stats.TerminalCamps = world.Camps.Count;
        var alive = world.Camps.Where(c => world.LinkedPopulation(c) > 0).ToArray();
        stats.AliveCamps = alive.Length;
        stats.TerminalPop = TotalLinkedPopulation(world);
        stats.TerminalSmelters = world.Smelters != null ? world.Smelters.Count(kv => kv.Value != null && kv.Value.Capacity > 1e-6) : 0;

        // Add terminal surviving pact lifespans to Dimension 3
        if (world.Polities?.Pacts != null)
        {
            var annexByCap = new Dictionary<int, int>();
            var indirectByCap = new Dictionary<int, int>();
            for (int i = 0; i < world.Polities.Pacts.Count; i++)
            {
                var p = world.Polities.Pacts[i];
                if (p == null) continue;
                double yrs = Math.Max(0.0, (world.Days - p.FoundedDays) / world.Config.DaysPerYear);
                if (pactMeta.TryGetValue(p.Id, out var meta))
                {
                    if (meta.IsRiverAcc) stats.RiverAccPactYears.Add(yrs);
                    else if (meta.IsOverlandNoAcc) stats.OverlandNoAccPactYears.Add(yrs);
                }
                if (p.DirectlyIntegrated || p.Kind == PactKind.DirectAnnexed)
                {
                    stats.TerminalDirectAnnexed++;
                    annexByCap[p.OverlordCamp] = (annexByCap.TryGetValue(p.OverlordCamp, out int n) ? n : 0) + 1;
                }
                else
                {
                    indirectByCap[p.OverlordCamp] = (indirectByCap.TryGetValue(p.OverlordCamp, out int n) ? n : 0) + 1;
                    if (p.Kind == PactKind.PatronClient) stats.TerminalPatronPacts++;
                    else if (p.Kind == PactKind.HegemonicClient) stats.TerminalHegClients++;
                    else stats.TerminalIndirectVassals++;
                }
            }
            stats.AnnexingCapitals = annexByCap.Count;
            if (annexByCap.Count > 0)
            {
                var sizes = annexByCap.Values.ToArray();
                stats.MaxAnnexedCore = sizes.Max();
                stats.MedianAnnexedCore = MedianInt(sizes);
                stats.CorePlusRingCapitals = annexByCap.Keys.Count(ov => indirectByCap.TryGetValue(ov, out int ind) && ind > 0);
            }
            var protoByCap = new Dictionary<int, int>();
            for (int i = 0; i < world.Polities.Pacts.Count; i++)
            {
                var p = world.Polities.Pacts[i];
                if (p == null) continue;
                protoByCap[p.OverlordCamp] = (protoByCap.TryGetValue(p.OverlordCamp, out int n) ? n : 0) + 1;
            }
            if (protoByCap.Count > 0)
                stats.MeanProtoSize = protoByCap.Values.Average(v => 1.0 + v);
        }
        if (world.Polities?.CapitalStates != null && world.Polities.CapitalStates.Count > 0)
            stats.MeanOmega = world.Polities.CapitalStates.Average(s => s.OverextensionRatio);
        if (world.Polities?.Confederacies != null)
        {
            stats.TerminalConfs = world.Polities.Confederacies.Count;
            stats.TerminalConfMembers = world.Polities.Confederacies.Sum(l => l.Members != null ? l.Members.Count : 0);
            if (stats.TerminalConfs > 0)
            {
                stats.MaxConfSize = world.Polities.Confederacies.Max(l => l.Members != null ? l.Members.Count : 0);
                stats.MeanConfSize = (double)stats.TerminalConfMembers / stats.TerminalConfs;
            }
        }
        if (stats.ColonyCampIds.Count > 0)
        {
            var aliveSet = new HashSet<int>(alive.Select(c => c.Id));
            stats.ColoniesAlive = stats.ColonyCampIds.Count(id => aliveSet.Contains(id));
        }

        // Dimension 5: Low-M peaceful hubs vs High-M martial centers + (P, M) 4-quadrant split
        var lowM = alive.Where(c => c.CivicMartialEthos < -0.15).ToArray();
        var highM = alive.Where(c => c.CivicMartialEthos > 0.20).ToArray();
        stats.LowMCount = lowM.Length;
        stats.HighMCount = highM.Length;
        if (lowM.Length > 0)
        {
            stats.LowMMeanPop = lowM.Average(c => world.LinkedPopulation(c));
            stats.LowMMeanQoL = lowM.Average(c => c.QoL);
            stats.LowMMeanNutr = lowM.Average(c => c.FoodNeedsMetRatio);
        }
        if (highM.Length > 0)
        {
            stats.HighMMeanPop = highM.Average(c => world.LinkedPopulation(c));
            stats.HighMMeanQoL = highM.Average(c => c.QoL);
            stats.HighMMeanNutr = highM.Average(c => c.FoodNeedsMetRatio);
        }
        for (int i = 0; i < alive.Length; i++)
        {
            double pVal = alive[i].CivicStratification;
            double mVal = alive[i].CivicMartialEthos;
            if (pVal >= 0 && mVal >= 0) stats.QuadStratMartial++;
            else if (pVal < 0 && mVal >= 0) stats.QuadEgalMartial++;
            else if (pVal < 0 && mVal < 0) stats.QuadEgalMercantile++;
            else stats.QuadStratMercantile++;
        }

        // SaveCodec roundtrip verification
        string fp = SaveCodec.Fingerprint(world);
        stats.SaveRoundtripExact = SaveCodec.Fingerprint(SaveCodec.Load(SaveCodec.Save(world))) == fp;
        sw.Stop();
        stats.ElapsedSec = sw.Elapsed.TotalSeconds;

        lock (censusPrintLock)
        {
            Console.WriteLine("CENSUS_SEED " + stats.Name
                + " (" + stats.Shape + " " + stats.Width + "x" + stats.Height + " s=" + stats.Seed + ")"
                + " alive=" + stats.AliveCamps + "/" + stats.TerminalCamps
                + " pop=" + stats.TerminalPop
                + " fiss=" + stats.FissionEvents + " col=" + stats.ColonyEvents + "(alive=" + stats.ColoniesAlive + ",auto=" + stats.ColonyAutonomous + ",core=" + stats.ColonyIntegrated + ")"
                + " annexCaps=" + stats.AnnexingCapitals + "(ring=" + stats.CorePlusRingCapitals + ",max=" + stats.MaxAnnexedCore + ",omega=" + F(stats.MeanOmega) + ")"
                + " protoMean=" + F(stats.MeanProtoSize) + " confMax=" + stats.MaxConfSize + "/mean=" + F(stats.MeanConfSize)
                + " harsh=" + stats.HarshSubjugationEvents + " nucl=" + stats.ForcedNucleationEvents
                + " succ=" + stats.SuccessionEvents + " frac=" + stats.SuccessionFractureEvents + " sec=" + stats.VassalSecededEvents
                + " conf=" + stats.ConfFounded + "/" + stats.ConfDissolved + "/end=" + stats.TerminalConfs + "(delian=" + stats.DelianConversions + ")"
                + " pat=" + stats.PatronFormed + "/end=" + stats.TerminalPatronPacts
                + " smelters=" + stats.TerminalSmelters + " cuTrades=" + stats.CopperTrades
                + " err/rej/inv=" + stats.Exceptions + "/" + stats.RejectedOrders + "/" + stats.InvariantFailures
                + " saveExact=" + stats.SaveRoundtripExact
                + " sec=" + F(stats.ElapsedSec, "F1"));
            Console.Out.Flush();
        }

        world = null;
        if (exec.Workers > 1) GC.Collect();
        return stats;
    }

    private static readonly object censusPrintLock = new object();

    public static void RunEcosystemCensus(int jobs = 1)
    {
        Console.WriteLine("=== CHALCOLITHIC 8-SEED BROAD-SPECTRUM ECOSYSTEM CENSUS (§10.3, jobs=" + jobs + ") ===");

        var primarySpecs = new[]
        {
            (Name: "Cont_1", Shape: WorldShape.Continents, Seed: 1, W: 1024, H: 512, P: 32),
            (Name: "Cont_7", Shape: WorldShape.Continents, Seed: 7, W: 1024, H: 512, P: 32),
            (Name: "Cont_17", Shape: WorldShape.Continents, Seed: 17, W: 1024, H: 512, P: 32),
            (Name: "Cont_42", Shape: WorldShape.Continents, Seed: 42, W: 1024, H: 512, P: 32),
            (Name: "Cont_1729", Shape: WorldShape.Continents, Seed: 1729, W: 1024, H: 512, P: 32),
            (Name: "Arch_3", Shape: WorldShape.Archipelagos, Seed: 3, W: 1024, H: 512, P: 32),
            (Name: "Arch_19", Shape: WorldShape.Archipelagos, Seed: 19, W: 1024, H: 512, P: 32),
            (Name: "Arch_101", Shape: WorldShape.Archipelagos, Seed: 101, W: 1024, H: 512, P: 32)
        };
        var denseSpecs = new[]
        {
            (Name: "DenseCont_17", Shape: WorldShape.Continents, Seed: 17, W: 256, H: 128, P: 16),
            (Name: "DenseArch_19", Shape: WorldShape.Archipelagos, Seed: 19, W: 256, H: 128, P: 16)
        };

        var allSpecs = primarySpecs.Concat(denseSpecs).ToArray();
        var results = new CensusSeedStats[allSpecs.Length];
        if (jobs <= 1)
        {
            var exec = new PhaseExecution(4, 64);
            for (int i = 0; i < allSpecs.Length; i++)
            {
                var sp = allSpecs[i];
                results[i] = RunSingleCensusWorld(sp.Name, sp.Shape, sp.Seed, sp.W, sp.H, sp.P, 35, exec);
            }
        }
        else
        {
            int workersPerWorld = Math.Max(1, 4 / jobs);
            System.Threading.Tasks.Parallel.For(0, allSpecs.Length,
                new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = jobs },
                i =>
                {
                    var sp = allSpecs[i];
                    results[i] = RunSingleCensusWorld(sp.Name, sp.Shape, sp.Seed, sp.W, sp.H, sp.P, 35, new PhaseExecution(workersPerWorld, 64));
                });
        }
        var primary = results.Take(primarySpecs.Length).ToList();
        var dense = results.Skip(primarySpecs.Length).ToList();

        void PrintAggregate(string cohortLabel, List<CensusSeedStats> rows)
        {
            Console.WriteLine("");
            Console.WriteLine("--- ECOSYSTEM CENSUS SUMMARY [" + cohortLabel + " (" + rows.Count + " worlds)] ---");

            // Dimension 1: Core-Plus-Ring Proto-States
            var nonZeroCores = rows.Where(r => r.AnnexingCapitals > 0).Select(r => r.MedianAnnexedCore).ToArray();
            var nonZeroOmegas = rows.Where(r => r.MeanOmega > 0).Select(r => r.MeanOmega).ToArray();
            Console.WriteLine("DIM1_CORE_PLUS_RING annexCaps=" + rows.Sum(r => r.AnnexingCapitals)
                + " corePlusRingCaps=" + rows.Sum(r => r.CorePlusRingCapitals)
                + " directAnnexedPacts=" + rows.Sum(r => r.TerminalDirectAnnexed)
                + " directAnnexedEvents=" + rows.Sum(r => r.DirectAnnexedEvents)
                + " indirectVassals=" + rows.Sum(r => r.TerminalIndirectVassals)
                + " hegClients=" + rows.Sum(r => r.TerminalHegClients)
                + " maxCore=" + rows.Max(r => r.MaxAnnexedCore)
                + " medianCore=" + F(nonZeroCores.Length > 0 ? Percentile(nonZeroCores, 0.5) : 0.0)
                + " meanOmega=" + F(nonZeroOmegas.Length > 0 ? nonZeroOmegas.Average() : 0.0, "F3"));

            // Dimension 2: Cycling Early Warlords
            Console.WriteLine("DIM2_CYCLING_WARLORDS harshSubjugation=" + rows.Sum(r => r.HarshSubjugationEvents)
                + " vassalSubjugated=" + rows.Sum(r => r.VassalSubjugatedEvents)
                + " forcedNucleation=" + rows.Sum(r => r.ForcedNucleationEvents)
                + " succession=" + rows.Sum(r => r.SuccessionEvents)
                + " successionFracture=" + rows.Sum(r => r.SuccessionFractureEvents)
                + " coreDeintegrated=" + rows.Sum(r => r.CoreDeintegratedEvents)
                + " vassalSeceded=" + rows.Sum(r => r.VassalSecededEvents)
                + " directivesIssued=" + rows.Sum(r => r.DirectivesIssued));

            // Dimension 3: Institutional Durability Separation
            int raSucc = rows.Sum(r => r.RiverAccSuccessions);
            int raFrac = rows.Sum(r => r.RiverAccFractures);
            int onaSucc = rows.Sum(r => r.OverlandNoAccSuccessions);
            int onaFrac = rows.Sum(r => r.OverlandNoAccFractures);
            var raDur = rows.SelectMany(r => r.RiverAccPactYears).ToArray();
            var onaDur = rows.SelectMany(r => r.OverlandNoAccPactYears).ToArray();
            Console.WriteLine("DIM3_DURABILITY_SEPARATION"
                + " riverAcc(succ=" + raSucc + ",frac=" + raFrac + ",rate=" + F(raSucc > 0 ? (double)raFrac / raSucc : 0.0, "F3")
                    + ",meanPactYrs=" + F(raDur.Length > 0 ? raDur.Average() : 0.0, "F1") + ",n=" + raDur.Length + ")"
                + " overlandNoAcc(succ=" + onaSucc + ",frac=" + onaFrac + ",rate=" + F(onaSucc > 0 ? (double)onaFrac / onaSucc : 0.0, "F3")
                    + ",meanPactYrs=" + F(onaDur.Length > 0 ? onaDur.Average() : 0.0, "F1") + ",n=" + onaDur.Length + ")");

            // Dimension 4: Greek-Style Confederacies
            Console.WriteLine("DIM4_CONFEDERACIES founded=" + rows.Sum(r => r.ConfFounded)
                + " joined=" + rows.Sum(r => r.ConfJoined)
                + " dissolved=" + rows.Sum(r => r.ConfDissolved)
                + " enduring=" + rows.Sum(r => r.TerminalConfs)
                + " enduringMembers=" + rows.Sum(r => r.TerminalConfMembers)
                + " delianConversions=" + rows.Sum(r => r.DelianConversions));

            // Dimension 5: Voluntary Patrons, Peaceful Low-M Hubs & Copper Corridors
            int lowN = rows.Sum(r => r.LowMCount);
            int highN = rows.Sum(r => r.HighMCount);
            double lowPop = lowN > 0 ? rows.Sum(r => r.LowMMeanPop * r.LowMCount) / lowN : 0.0;
            double highPop = highN > 0 ? rows.Sum(r => r.HighMMeanPop * r.HighMCount) / highN : 0.0;
            double lowQoL = lowN > 0 ? rows.Sum(r => r.LowMMeanQoL * r.LowMCount) / lowN : 0.0;
            double highQoL = highN > 0 ? rows.Sum(r => r.HighMMeanQoL * r.HighMCount) / highN : 0.0;
            double lowNutr = lowN > 0 ? rows.Sum(r => r.LowMMeanNutr * r.LowMCount) / lowN : 0.0;
            double highNutr = highN > 0 ? rows.Sum(r => r.HighMMeanNutr * r.HighMCount) / highN : 0.0;
            Console.WriteLine("DIM5_PATRONS_HUBS_COPPER patronFormed=" + rows.Sum(r => r.PatronFormed)
                + " terminalPatrons=" + rows.Sum(r => r.TerminalPatronPacts)
                + " patronFailed=" + rows.Sum(r => r.PatronFailed)
                + " clientDefected=" + rows.Sum(r => r.ClientDefected)
                + " patronRelief=" + rows.Sum(r => r.PatronRelief)
                + " smelters=" + rows.Sum(r => r.TerminalSmelters)
                + " cuProdReceipts=" + rows.Sum(r => r.CopperProductionReceipts)
                + " cuTrades=" + rows.Sum(r => r.CopperTrades));
            Console.WriteLine("DIM5_PEACEFUL_VS_MARTIAL"
                + " lowM(n=" + lowN + ",meanPop=" + F(lowPop, "F1") + ",QoL=" + F(lowQoL, "F3") + ",nutr=" + F(lowNutr, "F3") + ")"
                + " highM(n=" + highN + ",meanPop=" + F(highPop, "F1") + ",QoL=" + F(highQoL, "F3") + ",nutr=" + F(highNutr, "F3") + ")"
                + " quadrants(StratMart/EgalMart/EgalMerc/StratMerc)="
                    + rows.Sum(r => r.QuadStratMartial) + "/"
                    + rows.Sum(r => r.QuadEgalMartial) + "/"
                    + rows.Sum(r => r.QuadEgalMercantile) + "/"
                    + rows.Sum(r => r.QuadStratMercantile));

            // Dimension 6: Physical Conservation & Invariants
            int totalEx = rows.Sum(r => r.Exceptions);
            int totalRej = rows.Sum(r => r.RejectedOrders);
            int totalInv = rows.Sum(r => r.InvariantFailures);
            int exactSaves = rows.Count(r => r.SaveRoundtripExact);
            Console.WriteLine("DIM6_CONSERVATION_INVARIANTS exceptions=" + totalEx
                + " rejectedOrders=" + totalRej
                + " invariantFailures=" + totalInv
                + " saveRoundtrips=" + exactSaves + "/" + rows.Count
                + " totalAlive=" + rows.Sum(r => r.AliveCamps) + "/" + rows.Sum(r => r.TerminalCamps)
                + " totalPop=" + rows.Sum(r => r.TerminalPop)
                + " status=" + (totalEx == 0 && totalRej == 0 && totalInv == 0 && exactSaves == rows.Count ? "PASS" : "FAIL"));

            // Dimension 7: Urban Fission & Deliberate Colonization
            int totCol = rows.Sum(r => r.ColonyEvents);
            int totColAlive = rows.Sum(r => r.ColoniesAlive);
            var confSizes = rows.Where(r => r.TerminalConfs > 0).Select(r => r.MeanConfSize).ToArray();
            var protoSizes = rows.Where(r => r.MeanProtoSize > 0).Select(r => r.MeanProtoSize).ToArray();
            Console.WriteLine("DIM7_COLONIZATION meanAliveCamps=" + F(rows.Average(r => r.AliveCamps), "F1")
                + " meanTermCamps=" + F(rows.Average(r => r.TerminalCamps), "F1")
                + " fissions=" + rows.Sum(r => r.FissionEvents)
                + " colonies=" + totCol + "(alive=" + totColAlive + ",surv=" + F(totCol > 0 ? 100.0 * totColAlive / totCol : 0.0, "F1") + "%)"
                + " charters(auto/core)=" + rows.Sum(r => r.ColonyAutonomous) + "/" + rows.Sum(r => r.ColonyIntegrated)
                + " confMax=" + rows.Max(r => r.MaxConfSize)
                + " confMean=" + F(confSizes.Length > 0 ? confSizes.Average() : 0.0, "F2")
                + " protoMean=" + F(protoSizes.Length > 0 ? protoSizes.Average() : 0.0, "F2"));
        }

        PrintAggregate("PRIMARY_8_WORLDS", primary);
        PrintAggregate("DENSE_256x128_COMPANION", dense);
        PrintAggregate("ALL_10_WORLDS", primary.Concat(dense).ToList());
    }

    // ---- 17. ConquestVassalInheritanceAndSingleTierInvariant ----
    private static void ConquestVassalInheritanceAndSingleTierInvariant()
    {
        var w = BuildWorld(true, true, true, true, players: 4, width: 48, height: 16, withResources: false, civic: true);
        var victor = AddNeolithicVillage(w, 0, 4, 8, population: 1200, copperWorking: true);
        GrantCivic(w, victor, 0.70, accounting: true, stewards: 14);
        SetRole(victor, WorkforceRoles.Retinue, 40);
        victor.Inventory.CopperWeapons = 40;

        var rival = AddNeolithicVillage(w, 1, 7, 8, population: 200);
        var subNear = AddNeolithicVillage(w, 2, 10, 8, population: 80); // d(victor, subNear) = 6 <= 11
        var subFar = AddNeolithicVillage(w, 3, 20, 8, population: 80);  // d(victor, subFar) = 16 > 11

        var g = PolityEconomy.EnsureGraph(w);
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = rival.Id, SubordinateCamp = subNear.Id,
            Kind = PactKind.CoercedVassal, Form = TributeForm.PortableWealth,
            AnnualBurdenShare = 0.15, Loyalty = 0.65, PatronCredibility = 0.50,
            FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 7300
        });
        g.Pacts.Add(new TributePact
        {
            Id = g.NextPolityId++, OverlordCamp = rival.Id, SubordinateCamp = subFar.Id,
            Kind = PactKind.CoercedVassal, Form = TributeForm.PortableWealth,
            AnnualBurdenShare = 0.15, Loyalty = 0.65, PatronCredibility = 0.50,
            FoundedDays = 0, LastUpdatedDays = w.Days, NonAggressionUntilDays = w.Days + 7300
        });

        var rec = new TurnRecord { Turn = w.Turn };
        var annexed = GovernanceEconomy.ApplyDirectAnnexation(w, victor, rival, peaceful: false, TributeForm.StapleFood, rec);
        Check(annexed != null && annexed.Kind == PactKind.DirectAnnexed,
            "victor directly annexes rival Overlord");
        PolityEconomy.Validate(w); checks++;

        var nearPact = PolityEconomy.OverlordPactOf(w, subNear.Id);
        var farPact = PolityEconomy.OverlordPactOf(w, subFar.Id);
        Check(nearPact != null && nearPact.OverlordCamp == victor.Id && nearPact.Kind == PactKind.CoercedVassal
            && !nearPact.DirectlyIntegrated && nearPact.DirectiveKind == 0 && Math.Abs(nearPact.Loyalty - 0.45) < 1e-9,
            "in-range within-bandwidth former subordinate transfers to victor as indirect CoercedVassal at Loyalty=0.45");
        Check(farPact == null,
            "out-of-range former subordinate is freed rather than violating distance or hierarchy rules");
        Check(rec.PolityReports != null && rec.PolityReports.Any(r => r.Kind == "VassalInherited" && r.ActorCamp == victor.Id && r.TargetCamp == subNear.Id),
            "VassalInherited PolityReport recorded for transferred subordinate");

        // SaveCodec roundtrip preserves single-tier forest invariant.
        byte[] bytes = SaveCodec.Save(w);
        var loaded = SaveCodec.Load(bytes);
        PolityEconomy.Validate(loaded); checks++;
        Check(loaded.Polities.Pacts.Count == 2
            && loaded.Polities.Pacts.All(p => p.OverlordCamp == victor.Id),
            "SaveCodec roundtrip preserves inherited vassal single-tier hierarchy");
    }
}
