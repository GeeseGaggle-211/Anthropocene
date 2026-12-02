using System;
using System.Collections.Generic;
using System.Linq;
using Anthropocene.Simulation;

namespace Anthropocene.ExpeditionE2E
{
    internal static class WorldFixtures
    {
        public static SimulationConfig BaseConfig(
            int width = 24,
            int height = 16,
            int players = 2,
            bool expeditionsEnabled = true,
            bool civicEnabled = false,
            bool sanitationEnabled = false,
            bool smoothCalendar = false,
            bool fission = true,
            bool immigration = false,
            bool trade = false,
            bool goodsStorage = false,
            bool annualLandFood = false,
            bool fishing = false,
            bool subsistenceClaims = false)
        {
            var cfg = ConfigLoader.LoadProfile("CivicGovernanceOpeningConfig.json");
            cfg.Width = width;
            cfg.Height = height;
            cfg.Players = players;
            cfg.PlateCount = Math.Max(2, Math.Min(cfg.PlateCount, 4));
            cfg.StartSeparation = Math.Min(cfg.StartSeparation, Math.Max(3, Math.Min(width, height) / 3));
            cfg.FissionEnabled = fission;
            cfg.ImmigrationEnabled = immigration;
            cfg.TradeEnabled = trade;
            cfg.GoodsStorageEnabled = goodsStorage;
            cfg.AnnualLandFoodEnabled = annualLandFood;
            cfg.NeolithicFishingEnabled = fishing;
            if (fishing) cfg.CorrectedAquaticSeasonalPressureEnabled = true;

            if (!smoothCalendar)
            {
                cfg.SmoothCalendar = null;
                cfg.TurnDays = 20.0 * cfg.DaysPerYear;
            }
            if (!civicEnabled)
            {
                cfg.Civic = null;
            }
            else
            {
                cfg.Civic = cfg.Civic ?? new CivicGovernanceSettings();
                cfg.Civic.Enabled = true;
                cfg.Civic.SanitationEnabled = sanitationEnabled;
            }
            if (!subsistenceClaims)
            {
                cfg.Subsistence = null;
            }
            else
            {
                cfg.Subsistence = cfg.Subsistence ?? new SubsistenceSettings();
                cfg.Subsistence.ClaimsEnabled = true;
            }

            cfg.Expeditions = expeditionsEnabled ? new ExpeditionSettings() : null;
            cfg.Validate();
            return cfg;
        }

        public static Tile MakeFertileTile(
            int id,
            SimulationConfig cfg,
            float moisture = 0.65f,
            float temperature = 18.0f,
            FreshwaterSource waterSource = FreshwaterSource.RainPool,
            float maxFreshwater = 35.0f,
            float elevation = 0.25f,
            EnvironmentKind env = EnvironmentKind.Temperate,
            VegetationTier veg = VegetationTier.Medium,
            int elevationLevel = 1)
        {
            var tile = new Tile
            {
                Id = id,
                Environment = env,
                NaturalVegetationPotential = veg,
                CurrentVegetation = veg,
                ElevationLevel = elevationLevel,
                Elevation = elevation,
                WaterBody = WaterKind.None,
                FreshwaterSource = waterSource,
                LandCondition = 1.0,
                AquaticCondition = 1.0
            };

            float foodRate = (float)EcologyMath.DailyRate(cfg.LandFoodRegeneration, cfg.BaseDays);
            float waterRate = (float)EcologyMath.DailyRate(
                waterSource == FreshwaterSource.Oasis ? cfg.OasisWaterRecovery : cfg.WaterRecovery,
                cfg.BaseDays);

            for (int s = 0; s < 4; s++)
            {
                float fw = waterSource == FreshwaterSource.None ? 0f : maxFreshwater;
                tile.Seasons[s] = new SeasonData
                {
                    Temperature = temperature,
                    Moisture = moisture,
                    RegionalMoisture = moisture,
                    MaxFreshwater = fw,
                    FoodRecoveryPerDay = foodRate,
                    BiomassRecoveryPerDay = foodRate,
                    WaterRecoveryPerDay = waterSource == FreshwaterSource.None ? 0f : waterRate,
                    Habitat = 0.70f
                };
            }
            FoodEcology.ConfigurePotential(tile, cfg, initializeStock: true);
            tile.Food = tile.Seasons[0].MaxFood;
            tile.PotentialFood = tile.Seasons[0].MaxPotentialFood;
            tile.Freshwater = waterSource == FreshwaterSource.None ? 0.0 : tile.Seasons[0].MaxFreshwater;
            return tile;
        }

        public static Tile MakeAridTile(int id, SimulationConfig cfg, float elevation = 0.25f, int elevationLevel = 1)
        {
            return MakeFertileTile(
                id,
                cfg,
                moisture: 0.06f,
                temperature: 26.0f,
                waterSource: FreshwaterSource.None,
                maxFreshwater: 0.0f,
                elevation: elevation,
                env: EnvironmentKind.Desert,
                veg: VegetationTier.Low,
                elevationLevel: elevationLevel);
        }

        public static Tile MakeHighlandTile(int id, SimulationConfig cfg, float elevation = 0.85f, int elevationLevel = 7)
        {
            return MakeFertileTile(
                id,
                cfg,
                moisture: 0.50f,
                temperature: 12.0f,
                waterSource: FreshwaterSource.RainPool,
                maxFreshwater: 20.0f,
                elevation: elevation,
                env: EnvironmentKind.Temperate,
                veg: VegetationTier.Low,
                elevationLevel: elevationLevel);
        }

        public static Tile MakeMountainTile(int id, SimulationConfig cfg)
        {
            return MakeFertileTile(
                id,
                cfg,
                moisture: 0.30f,
                temperature: 4.0f,
                waterSource: FreshwaterSource.None,
                maxFreshwater: 0.0f,
                elevation: 0.98f,
                env: EnvironmentKind.Cold,
                veg: VegetationTier.Low,
                elevationLevel: 10);
        }

        public static Tile MakeShallowsTile(int id, SimulationConfig cfg)
        {
            var tile = new Tile
            {
                Id = id,
                Environment = EnvironmentKind.Shallows,
                NaturalVegetationPotential = VegetationTier.Low,
                CurrentVegetation = VegetationTier.Low,
                ElevationLevel = 0,
                Elevation = -0.05f,
                WaterBody = WaterKind.Saltwater,
                FreshwaterSource = FreshwaterSource.None,
                LandCondition = 1.0,
                AquaticCondition = 1.0
            };
            float rate = (float)EcologyMath.DailyRate(cfg.FoodRegeneration, cfg.BaseDays);
            for (int s = 0; s < 4; s++)
            {
                tile.Seasons[s] = new SeasonData
                {
                    Temperature = 16.0f,
                    Moisture = 1.0f,
                    RegionalMoisture = 0.7f,
                    MaxFood = 300.0f,
                    MaxPotentialFood = 600.0f,
                    MaxFreshwater = 0.0f,
                    MaxSaltwater = 100.0f,
                    FoodRecoveryPerDay = rate,
                    BiomassRecoveryPerDay = rate,
                    WaterRecoveryPerDay = 0.0f,
                    Habitat = 0.7f
                };
            }
            tile.Food = tile.Seasons[0].MaxFood;
            tile.PotentialFood = tile.Seasons[0].MaxPotentialFood;
            tile.Freshwater = 0.0;
            tile.Saltwater = tile.Seasons[0].MaxSaltwater;
            return tile;
        }

        public static Tile MakeOceanTile(int id, SimulationConfig cfg)
        {
            var tile = MakeShallowsTile(id, cfg);
            tile.Environment = EnvironmentKind.Ocean;
            tile.Elevation = -0.45f;
            return tile;
        }

        public static WorldState CreateEmptyWorld(SimulationConfig cfg, int seed = 101)
        {
            var w = new WorldState
            {
                Seed = seed,
                Config = cfg,
                Generation = new GenerationReport(),
                Tiles = new Tile[cfg.Width * cfg.Height],
                PlayerCount = cfg.Players,
                Canals = new List<CanalSegment>(),
                IrrigatedFields = new List<IrrigatedField>()
            };
            for (int i = 0; i < w.Tiles.Length; i++)
                w.Tiles[i] = MakeFertileTile(i, cfg);
            return w;
        }

        public static WorldResourceState CreateResourceState(WorldState w)
        {
            int count = w.Tiles.Length;
            var res = new WorldResourceState
            {
                Version = 3,
                GenerationVersion = 2,
                CoreGeneratorVersion = WorldState.GeneratorVersion,
                MaximumQuantity = 100000,
                SurfaceUnit = WorldResourceState.SurfaceUnitFor(100000),
                DeepReserveMultiplier = 0.0,
                DeepMiningTechnology = "",
                WoodRecoveryPerYear = 0.05,
                CatalogHash = ResourceCatalog.Hash,
                ProfileHash = ResourceCatalog.Hash,
                ConfigurationHash = ResourceCatalog.Hash,
                Provinces = Array.Empty<GeologicalProvince>(),
                Province = new ushort[count],
                History = new ushort[count],
                Host = new byte[count],
                Marine = new byte[count],
                Stone = new ushort[count],
                Clay = new ushort[count],
                Wood = new ushort[count],
                Bodies = Array.Empty<DepositBody>()
            };
            w.Resources = res;
            ResourceValidation.Validate(w);
            return res;
        }

        public static void SetSurfaceAccessible(WorldState w, int tile, MaterialId material, double desiredAccessible)
        {
            if (w.Resources == null) CreateResourceState(w);
            var r = w.Resources;
            double frac = r.AccessibleFraction(material);
            double denom = Math.Max(1e-9, r.SurfaceUnit * frac);
            ushort units = desiredAccessible <= 0
                ? (ushort)0
                : (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(desiredAccessible / denom)));
            if (material == MaterialId.Stone) r.Stone[tile] = units;
            else if (material == MaterialId.Clay) r.Clay[tile] = units;
            else if (material == MaterialId.Wood) r.Wood[tile] = units;
            ResourceValidation.Validate(w);
        }

        public static void SetSurfaceStock(WorldState w, IEnumerable<int> tiles, ushort stone = 0, ushort clay = 0, ushort wood = 0)
        {
            if (w.Resources == null) CreateResourceState(w);
            var r = w.Resources;
            foreach (int t in tiles)
            {
                if (t < 0 || t >= w.Tiles.Length || !w.Tiles[t].Land) continue;
                r.Stone[t] = stone;
                r.Clay[t] = clay;
                r.Wood[t] = wood;
            }
            ResourceValidation.Validate(w);
        }

        public static DepositBody AddDepositBody(
            WorldState w,
            long id,
            int tile,
            MaterialId material,
            double quantity = 5000.0,
            ushort exposure = 10000,
            BurialDepth burial = BurialDepth.Shallow)
        {
            if (w.Resources == null) CreateResourceState(w);
            var r = w.Resources;
            var profile = GeologicalProfiles.All.First();
            var body = new DepositBody
            {
                Id = id,
                Profile = profile.Id,
                OriginTile = tile,
                InitialQuantity = quantity,
                Quantity = quantity,
                SiteExposureWeightTotal = 10000.0 * exposure,
                Shape = DepositShape.Vein,
                Concentration = MineralConcentration.Deposit,
                Hardness = 50,
                Quality = 85,
                Components = new[] { new DepositComponent(material, 10000) },
                Sites = new[]
                {
                    new DepositSite
                    {
                        Tile = tile,
                        Share = 10000,
                        Exposure = exposure,
                        Burial = burial,
                        Setting = (MarineSetting)r.Marine[tile]
                    }
                },
                TransportPath = Array.Empty<int>()
            };
            var list = r.Bodies.ToList();
            list.Add(body);
            r.Bodies = list.ToArray();
            ResourceValidation.Validate(w);
            return body;
        }

        public static string SurfaceSourceId(int tile, MaterialId mat) => "surface:" + tile + ":" + (int)mat;

        public static void AddKnowledge(WorldState w, Society s, int tile, MaterialId mat, int observedBand = 3, double? discoveredDays = null, double? surveyedDays = null, string source = null)
        {
            string src = source ?? SurfaceSourceId(tile, mat);
            double disc = discoveredDays ?? w.Days;
            double surv = surveyedDays ?? w.Days;
            w.MaterialKnowledge.Add(new MaterialKnowledge
            {
                Society = s.Id,
                Tile = tile,
                Source = src,
                Material = mat,
                DiscoveredDays = disc,
                SurveyedDays = surv,
                ObservedBand = observedBand
            });
        }

        public static void AddTech(Society s, string tech)
        {
            if (s.NeolithicTechnologies == null) s.NeolithicTechnologies = new List<string>();
            if (!s.NeolithicTechnologies.Contains(tech)) s.NeolithicTechnologies.Add(tech);
        }

        public static Camp AddVillage(
            WorldState w,
            int player,
            int tile,
            int population = 400,
            bool isVillage = true,
            bool grantBaseTechs = true,
            bool grantPottery = true,
            bool grantPlough = false,
            bool grantWatercraft = false,
            bool grantCopper = false,
            double stone = 0.0,
            double clay = 0.0,
            double wood = 200.0,
            double pots = 0.0,
            double tools = 50.0,
            double clothPerCapita = 1.5,
            double housingCoverage = 1.0,
            double foodYears = 15.0,
            bool autoEconomy = true,
            bool exploreLocal = true,
            int exploreRadius = 3)
        {
            double foodPerYear = PhysicalDemography.FoodPerPersonYear(w.Config);
            var camp = new Camp
            {
                Id = w.NextId++,
                Player = player,
                Tile = tile,
                Population = population,
                IsVillage = isVillage,
                StationaryYears = 80.0,
                StationaryTurns = 4,
                VillageTurns = isVillage ? 4 : 0,
                EconomyAutomationTurns = autoEconomy ? -1 : 0,
                PlantFood = population * foodPerYear * foodYears,
                RudimentaryExpectation = 1.0,
                EconomicLabor = new EconomicLaborPlan()
            };
            camp.Inventory.Stone = stone;
            camp.Inventory.Clay = clay;
            camp.Inventory.Wood = wood;
            camp.Inventory.Pots = pots;
            camp.Inventory.Tools = tools;
            camp.Inventory.Cloth = population * clothPerCapita;
            camp.Inventory.HousingMaterial = 100.0;

            w.Camps.Add(camp);
            w.PlayerCount = Math.Max(w.PlayerCount, player + 1);
            w.Config.Players = Math.Max(w.Config.Players, player + 1);
            Ownership.Bind(w);

            camp.People.Progression.Era = Era.Neolithic;
            camp.Technology = Technology.Cultivation;
            camp.Technologies[(int)Technology.Cultivation] = true;
            if (grantWatercraft) camp.Technologies[(int)Technology.Watercraft] = true;
            camp.People.TransitionTurn = 1;

            if (grantBaseTechs)
            {
                AddTech(camp.People, NeolithicTech.Toolmaking);
                AddTech(camp.People, NeolithicTech.Weaving);
                AddTech(camp.People, NeolithicTech.Carpentry);
                AddTech(camp.People, NeolithicTech.Construction);
            }
            if (grantPottery) AddTech(camp.People, NeolithicTech.Pottery);
            if (grantPlough) AddTech(camp.People, NeolithicTech.Plough);
            if (grantCopper) AddTech(camp.People, NeolithicTech.CopperWorking);

            if (housingCoverage > 0 && population > 0)
            {
                double units = Math.Ceiling(population * housingCoverage / w.Config.Neolithic.HousingPeoplePerUnit);
                NeolithicProduction.AddFixedHousing(w, camp, units, w.Days);
            }

            if (exploreLocal && exploreRadius >= 0)
                ExploreRadius(w, camp, exploreRadius);

            return camp;
        }

        public static Camp AddPaleolithicCamp(WorldState w, int player, int tile, int population = 120, double foodYears = 10.0)
        {
            double foodPerYear = PhysicalDemography.FoodPerPersonYear(w.Config);
            var camp = new Camp
            {
                Id = w.NextId++,
                Player = player,
                Tile = tile,
                Population = population,
                IsVillage = false,
                PlantFood = population * foodPerYear * foodYears,
                RudimentaryExpectation = 1.0,
                EconomicLabor = new EconomicLaborPlan()
            };
            w.Camps.Add(camp);
            w.PlayerCount = Math.Max(w.PlayerCount, player + 1);
            w.Config.Players = Math.Max(w.Config.Players, player + 1);
            Ownership.Bind(w);
            ExploreRadius(w, camp, w.Config.VisionRadius);
            return camp;
        }

        public static Hunter AddHunter(
            WorldState w,
            Camp camp,
            int tile,
            int population = 20,
            double carriedFood = -1.0,
            ScoutObjective objective = ScoutObjective.None,
            int scoutTargetTile = -1,
            bool scoutHomeReturn = false)
        {
            var h = new Hunter
            {
                Id = w.NextId++,
                Player = camp.Player,
                SocietyId = camp.SocietyId,
                SourceCamp = camp.Id,
                Tile = tile,
                Population = population,
                ScoutObjective = objective,
                ScoutTargetTile = scoutTargetTile,
                ScoutHomeReturn = scoutHomeReturn
            };
            w.Hunters.Add(h);
            Ownership.Bind(w);
            double cap = Supply.Capacity(w, h);
            h.CarriedFood = carriedFood < 0 ? Math.Min(cap, cap * 0.5) : Math.Min(cap, carriedFood);
            return h;
        }

        public static Herd AddWildHerd(WorldState w, int tile, string species = "antelope", int animals = 45)
        {
            var h = new Herd
            {
                Id = w.NextId++,
                Tile = tile,
                Animals = animals,
                Capacity = Math.Max(animals, 80),
                Species = species,
                DomesticCamp = -1,
                OwnerSociety = -1
            };
            w.Herds.Add(h);
            return h;
        }

        public static Herd AddManagedHerd(WorldState w, Camp camp, string species = "goat", int animals = 80)
        {
            camp.Technologies[(int)Technology.AnimalHusbandry] = true;
            var h = new Herd
            {
                Id = w.NextId++,
                Tile = camp.Tile,
                Animals = animals,
                Capacity = Math.Max(animals, 120),
                Species = species,
                DomesticCamp = camp.Id,
                OwnerSociety = camp.SocietyId
            };
            w.Herds.Add(h);
            return h;
        }

        public static void ExploreRadius(WorldState w, Camp camp, int radius)
        {
            if (w == null || camp == null || camp.People == null) return;
            var mem = ContactKnowledge.MemoryOf(w, camp.People);
            foreach (int t in w.Map.Radius(camp.Tile, radius))
                mem.Explored.Add(t, w.Turn);
        }

        public static void ExploreTiles(WorldState w, Society s, IEnumerable<int> tiles)
        {
            var mem = ContactKnowledge.MemoryOf(w, s);
            foreach (int t in tiles)
                if (t >= 0 && t < w.Tiles.Length) mem.Explored.Add(t, w.Turn);
        }

        public static void ExploreStrip(WorldState w, Society s, int xStart, int xEnd, int y)
        {
            int lo = Math.Min(xStart, xEnd);
            int hi = Math.Max(xStart, xEnd);
            var mem = ContactKnowledge.MemoryOf(w, s);
            for (int x = lo; x <= hi; x++)
            {
                int t = w.Map.At(x, y);
                if (t >= 0) mem.Explored.Add(t, w.Turn);
            }
        }

        public static void CultivateFootprint(WorldState w, Camp camp, double capital = 0.8, int maxTiles = 7)
        {
            int done = 0;
            double maxCap = 1.0 / (w.Config.ReferenceIntensity * w.Config.ReferenceIntensity);
            double clamped = Numbers.Clamp(capital, 0.0, maxCap);
            foreach (int id in CultivationEconomy.Footprint(w, camp))
            {
                if (done >= maxTiles) break;
                var t = w.Tiles[id];
                t.Cultivated = true;
                t.Cultivation = (float)CultivationEconomy.Intensity(w.Config, clamped);
                t.CultivationCapital = clamped;
                t.CultivationOperator = camp.Id;
                t.CultivationOperatingFraction = 0.0;
                var view = LazyEcology.ProjectEcology(w, id, w.Days);
                var cap = new EcologyCapacity(w, t, view, w.Season);
                t.PotentialFood = cap.Biomass;
                t.Food = Math.Min(cap.Food, t.PotentialFood);
                done++;
            }
        }

        public static void ValidateWorld(WorldState w)
        {
            Ownership.Bind(w);
            w.Config.Validate();
            if (w.Resources != null) ResourceValidation.Validate(w);
            TurnResolver.Invariants(w);
        }

        public static AgentObservation Observe(WorldState w, int player, bool recommendEconomy = false)
            => new AgentObservationBuilder().Build(w, player, null, recommendEconomy);

        public static TurnRecord StepTurn(
            WorldState w,
            Dictionary<int, List<Order>> orders = null,
            PhaseExecution execution = null,
            bool checkInvariants = true)
        {
            var submitted = orders ?? new Dictionary<int, List<Order>>();
            var prepared = TurnPlanner.Prepare(w, submitted, null, execution);
            var rec = new TurnResolver(execution).Resolve(w, prepared);
            if (checkInvariants) TurnResolver.Invariants(w);
            return rec;
        }

        public static TurnRecord StepAiTurn(
            WorldState w,
            PhaseExecution execution = null,
            Dictionary<int, List<Order>> overrides = null,
            bool checkInvariants = true,
            Action<PlanningResult> onPlan = null)
        {
            var ai = AiPlanning.Decide(w, execution);
            onPlan?.Invoke(ai);
            var submitted = new Dictionary<int, List<Order>>();
            foreach (var kv in ai.Orders)
                submitted[kv.Key] = kv.Value.Select(o => o.Copy()).ToList();
            if (overrides != null)
            {
                foreach (var kv in overrides)
                    submitted[kv.Key] = kv.Value.Select(o => o.Copy()).ToList();
            }
            var prepared = TurnPlanner.Prepare(w, submitted, ai.Traces, execution);
            var rec = new TurnResolver(execution).Resolve(w, prepared);
            if (checkInvariants) TurnResolver.Invariants(w);
            return rec;
        }

        public static TurnRecord StepDraftTurn(
            WorldState w,
            int excludedPlayer,
            List<Order> playerOrders,
            PhaseExecution execution = null,
            bool checkInvariants = true)
        {
            var draft = TurnPlanner.Draft(w, excludedPlayer, execution);
            var submitted = new Dictionary<int, List<Order>>();
            foreach (var kv in draft.Ai.Orders)
                submitted[kv.Key] = kv.Value.Select(o => o.Copy()).ToList();
            if (playerOrders != null)
                submitted[excludedPlayer] = playerOrders.Select(o => o.Copy()).ToList();
            var prepared = TurnPlanner.Prepare(w, submitted, draft.Ai.Traces, execution, draft);
            var rec = new TurnResolver(execution).Resolve(w, prepared);
            if (checkInvariants) TurnResolver.Invariants(w);
            return rec;
        }

        public static void ConfigureSmoothCalendar(WorldState w, double startDays = 0.0, double fixedTurnYears = 0.0)
        {
            if (fixedTurnYears > 0)
            {
                w.Config.SmoothCalendar = null;
                w.Config.TurnDays = fixedTurnYears * w.Config.DaysPerYear;
                w.Days = startDays;
                w.Config.Validate();
                return;
            }
            w.Config.SmoothCalendar = new SmoothCalendarSettings
            {
                Version = 1,
                Curve = SmoothCalendarCurve.HistoricalExponential,
                NeolithicStartYear = -5000.0,
                Started = true,
                EpochDays = 0.0
            };
            w.Days = startDays;
            w.Config.TurnDays = SmoothCalendar.ExpectedDays(w);
            w.Config.Validate();
            SmoothCalendar.RequireCurrentBoundary(w);
        }

        public static WorldState BuildCompactGeneratedWorld(
            string profile = "CivicGovernanceOpeningConfig.json",
            int seed = 11,
            int width = 48,
            int height = 24,
            int players = 4,
            bool? expeditionsOverride = null)
        {
            var cfg = ConfigLoader.LoadProfile(profile);
            cfg.Width = width;
            cfg.Height = height;
            cfg.Players = players;
            cfg.PlateCount = Math.Min(cfg.PlateCount, 6);
            cfg.StartSeparation = Math.Min(cfg.StartSeparation, 8);
            if (expeditionsOverride.HasValue)
                cfg.Expeditions = expeditionsOverride.Value ? (cfg.Expeditions ?? new ExpeditionSettings()) : null;
            cfg.Validate();
            var res = ConfigLoader.LoadResourceOptions();
            var w = new WorldGenerator().Generate(seed, cfg, res);
            TurnResolver.Invariants(w);
            return w;
        }

        public static WorldState BuildScarcityWorld(
            out Camp village,
            out int distantStoneTile,
            out int distantClayTile,
            int distantHexOffset = 3,
            bool exploreDistant = true,
            bool discoverDistant = true,
            double distantStoneAccessible = 5000.0,
            double distantClayAccessible = 5000.0,
            double localWoodAccessible = 5000.0,
            int population = 350,
            double startingStone = 0.0,
            double startingClay = 0.0,
            double startingTools = 0.0,
            double startingPots = 0.0,
            bool grantPottery = true,
            bool expeditionsEnabled = true,
            bool goodsStorage = false)
        {
            var cfg = BaseConfig(
                width: 24,
                height: 16,
                players: 1,
                expeditionsEnabled: expeditionsEnabled,
                fission: false,
                immigration: false,
                trade: false,
                goodsStorage: goodsStorage);

            var w = CreateEmptyWorld(cfg, seed: 301);
            int home = w.Map.At(8, 8);
            distantStoneTile = w.Map.At(8 + distantHexOffset, 8);
            distantClayTile = w.Map.At(8, 8 + distantHexOffset);

            CreateResourceState(w);
            if (localWoodAccessible > 0)
                SetSurfaceAccessible(w, home, MaterialId.Wood, localWoodAccessible);
            if (distantStoneAccessible > 0)
                SetSurfaceAccessible(w, distantStoneTile, MaterialId.Stone, distantStoneAccessible);
            if (distantClayAccessible > 0)
                SetSurfaceAccessible(w, distantClayTile, MaterialId.Clay, distantClayAccessible);

            village = AddVillage(
                w,
                player: 0,
                tile: home,
                population: population,
                grantPottery: grantPottery,
                stone: startingStone,
                clay: startingClay,
                wood: 200.0,
                pots: startingPots,
                tools: startingTools,
                foodYears: 18.0,
                autoEconomy: true,
                exploreLocal: true,
                exploreRadius: exploreDistant ? Math.Max(distantHexOffset + 1, 3) : 2);

            CultivateFootprint(w, village, capital: 0.7);

            if (discoverDistant)
            {
                if (distantStoneAccessible > 0)
                    AddKnowledge(w, village.People, distantStoneTile, MaterialId.Stone, observedBand: 4);
                if (distantClayAccessible > 0)
                    AddKnowledge(w, village.People, distantClayTile, MaterialId.Clay, observedBand: 4);
            }

            ValidateWorld(w);
            return w;
        }

        public static Order EconomyOrder(Camp camp, ExpeditionPolicy policy, int automationTurns = -1)
        {
            var intent = EconomicIntent.From(camp);
            intent.AutomationTurns = automationTurns;
            intent.Expedition = policy.Copy();
            return new Order(OrderKind.Economy, camp.Id) { Economy = intent };
        }

        public static WorldState BuildFoodScarceWorld(
            out Camp village,
            out int distantStoneTile,
            int distantHexOffset = 3,
            int population = 350,
            double foodYears = 0.4)
        {
            var cfg = BaseConfig(
                width: 24,
                height: 16,
                players: 1,
                expeditionsEnabled: true,
                fission: false,
                immigration: false,
                trade: false,
                goodsStorage: false);

            var w = CreateEmptyWorld(cfg, seed: 309);
            int home = w.Map.At(8, 8);
            distantStoneTile = w.Map.At(8 + distantHexOffset, 8);

            // Make surrounding tiles barren uncultivated desert so in-turn harvest cannot generate a food surplus.
            // Keep freshwater on home tile so drinking water is satisfied and scarcity is purely food/clothing.
            foreach (int t in w.Map.Radius(home, 2))
            {
                bool isHome = t == home;
                var tile = MakeFertileTile(
                    t,
                    cfg,
                    moisture: 0.05f,
                    temperature: 26.0f,
                    waterSource: isHome ? FreshwaterSource.RainPool : FreshwaterSource.None,
                    maxFreshwater: isHome ? 45.0f : 0.0f,
                    env: EnvironmentKind.Desert,
                    veg: VegetationTier.Low);
                for (int s = 0; s < 4; s++)
                {
                    tile.Seasons[s].MaxFood = 1.0f;
                    tile.Seasons[s].MaxPotentialFood = 2.0f;
                    tile.Seasons[s].FoodRecoveryPerDay = 0.0001f;
                    tile.Seasons[s].BiomassRecoveryPerDay = 0.0001f;
                }
                tile.Food = 1.0;
                tile.PotentialFood = 2.0;
                w.Tiles[t] = tile;
            }

            CreateResourceState(w);
            SetSurfaceAccessible(w, home, MaterialId.Wood, 5000.0);
            SetSurfaceAccessible(w, distantStoneTile, MaterialId.Stone, 5000.0);

            village = AddVillage(
                w,
                player: 0,
                tile: home,
                population: population,
                grantPottery: true,
                stone: 0.0,
                clay: 0.0,
                wood: 200.0,
                pots: 0.0,
                tools: 0.0,
                clothPerCapita: 0.0,
                foodYears: foodYears,
                autoEconomy: true,
                exploreLocal: true,
                exploreRadius: Math.Max(distantHexOffset + 1, 3));

            AddKnowledge(w, village.People, distantStoneTile, MaterialId.Stone, observedBand: 4);
            ValidateWorld(w);
            return w;
        }
    }
}
