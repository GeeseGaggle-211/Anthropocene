using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Anthropocene.Simulation
{
    public static class Knowledge
    {
        public static readonly string[] Bands = { "Depleted", "Poor", "Decent", "Ample", "Abundant" };
        public static int Band(double value, double capacity, SimulationConfig config)
        {
            double ratio = value / Math.Max(1, capacity);
            for (int i = 0; i < config.BandThresholds.Length; i++) if (ratio < config.BandThresholds[i]) return i;
            return 4;
        }
        public static HashSet<int> Visible(WorldState world, int player)
        {
            var result = new HashSet<int>();
            foreach (var camp in world.Camps.Where(c => c.Player == player && world.LinkedPopulation(c) > 0)) result.UnionWith(world.Map.Radius(camp.Tile, world.Config.VisionRadius));
            foreach (var hunter in world.Hunters.Where(h => h.Player == player && h.Population > 0)) result.UnionWith(world.Map.Radius(hunter.Tile, world.Config.VisionRadius));
            return result;
        }
    }
    public sealed class TileObservation
    {
        public readonly int Id, Food, PotentialFood, Freshwater, Productivity, Moisture, Condition, ElevationLevel, RidgeMask, FoodMaximum, PotentialMaximum, GatherablePercent;
        public readonly Terrain Terrain;
        public readonly EnvironmentKind Environment;
        public readonly VegetationTier NaturalVegetationPotential, CurrentVegetation, EffectiveVegetation;
        public readonly bool River, Cultivated, Fishery, Oasis, Irrigated, Cultivable;
        public readonly double Cultivation, NaturalVegetationRetention, EffectiveNaturalVegetationService;
        public readonly Relief Relief;
        public readonly float Elevation;
        public readonly WaterKind WaterBody;
        public readonly FreshwaterSource FreshwaterSource;
        public readonly IReadOnlyList<RiverObservation> Rivers;
        public bool Land => Terrain != Terrain.Ocean && Terrain != Terrain.Shallows && Terrain != Terrain.Lake;
        public bool Aquatic => Terrain == Terrain.Shallows || Terrain == Terrain.Lake;
        public TileObservation(Tile tile, SeasonData ecology, SimulationConfig config, IReadOnlyList<RiverEdge> rivers, EcologyView? projected = null)
            : this(tile, ecology, config, rivers, projected, null)
        {
        }
        internal TileObservation(WorldState world, Tile tile, IReadOnlyList<RiverEdge> rivers, EcologyView projected)
            : this(tile, tile.Seasons[world.Season], world.Config, rivers, projected,
                EcologyCapacity.Boundary(world, tile, projected, world.Season,
                    aquaticOverlay: LazyEcology.ProjectAquaticOverlay(world, tile.Id, world.Days, 0)))
        {
        }
        private TileObservation(Tile tile, SeasonData ecology, SimulationConfig config, IReadOnlyList<RiverEdge> rivers, EcologyView? projected, EcologyCapacity? projectedCapacity)
        {
            var view = projected ?? new EcologyView(tile);
            Cultivable = tile.TraversableLand && tile.Environment != EnvironmentKind.Ice && AnyPotentialFood(tile);
            Environment = tile.Environment; NaturalVegetationPotential = tile.NaturalVegetationPotential; CurrentVegetation = view.CurrentVegetation;
            Cultivation = CultivationEconomy.Intensity(config, view.CultivationCapital);
            NaturalVegetationRetention = EcologyMath.CultivationVegetationRetention(config, Cultivation);
            // Low vegetation has brush/grass service too; enum zero is a label,
            // not an ecological zero. Keep the tier's full service positive
            // before applying the common q-dependent retention factor.
            EffectiveNaturalVegetationService = ((int)view.CurrentVegetation + 1) * NaturalVegetationRetention;
            EffectiveVegetation = tile.Land ? Vegetation.RetainedCover(view.CurrentVegetation, NaturalVegetationRetention) : view.CurrentVegetation;
            Id = tile.Id; Terrain = Vegetation.LegacyTerrain(tile.Environment, view.CurrentVegetation); River = tile.River; Cultivated = tile.Cultivated; Fishery = tile.Fishery; ElevationLevel = tile.ElevationLevel; RidgeMask = tile.RidgeMask; Irrigated = tile.Irrigated;
            double condition = tile.Aquatic || tile.WaterBody == WaterKind.Saltwater ? view.AquaticCondition : view.LandCondition;
            double biomassCapacity, foodCapacity, foodRate, managedFlow;
            if (projectedCapacity.HasValue)
            {
                // The live observation path consumes the same authoritative
                // ecology capacity used by resolution and planning.
                var capacity = projectedCapacity.Value;
                biomassCapacity = capacity.Biomass; foodCapacity = capacity.Food; foodRate = capacity.FoodRate; managedFlow = capacity.ManagedFlow;
            }
            else
            {
                // Lightweight compatibility path for isolated presentation
                // fixtures that do not have a WorldState composition root.
                double openingMultiplier = config.OpeningCompatibilityEffects && tile.Fishery ? config.OpeningFoodMultiplier : 1;
                biomassCapacity = ecology.MaxPotentialFood * openingMultiplier * condition;
                double wildFoodEcological = Math.Min(biomassCapacity, ecology.MaxFood * openingMultiplier * condition *
                    FoodEcology.GatherableFraction(tile, config, view.CurrentVegetation) / FoodEcology.GatherableFraction(tile, config, tile.NaturalVegetationPotential));
                foodCapacity = EcologyMath.EffectiveWildFoodCapacity(wildFoodEcological, biomassCapacity, Cultivation, config, ecology.Moisture);
                foodRate = ecology.FoodRecoveryPerDay;
                managedFlow = EcologyMath.ManagedRegenerationFlow(config, Cultivation, biomassCapacity, ecology.BiomassRecoveryPerDay, tile.CultivationOperatingFraction, ecology.Moisture);
            }
            double accessibility = biomassCapacity > 1e-9 ? foodCapacity / biomassCapacity : 0;
            FoodMaximum = Knowledge.Band(foodCapacity, 70, config);
            PotentialFood = Knowledge.Band(view.PotentialFood, Math.Max(1, ecology.MaxPotentialFood), config); PotentialMaximum = Knowledge.Band(ecology.MaxPotentialFood, 700, config); GatherablePercent = (int)Math.Round(100 * accessibility);
            Oasis = tile.Oasis; Relief = tile.Relief; Elevation = tile.Elevation; WaterBody = tile.WaterBody; FreshwaterSource = tile.FreshwaterSource;
            Rivers = BuildRivers(tile, rivers, config);
            // Food bands describe absolute usable yield; a nearly full barren tile must not appear abundant.
            Food = Knowledge.Band(view.Food, 70, config); Freshwater = Knowledge.Band(view.Freshwater, 70, config);
            Condition = Knowledge.Band(condition, 1, config);
            Productivity = Knowledge.Band((foodCapacity * foodRate + managedFlow) * config.BaseDays, 30, config); Moisture = Knowledge.Band(ecology.Moisture, 1, config);
        }
        private static readonly IReadOnlyList<RiverObservation> EmptyRivers = Array.AsReadOnly(Array.Empty<RiverObservation>());
        private static IReadOnlyList<RiverObservation> BuildRivers(Tile tile, IReadOnlyList<RiverEdge> rivers, SimulationConfig config)
        {
            var edges = tile.RiverEdges;
            if (edges == null) return EmptyRivers;
            int count = 0;
            for (int i = 0; i < edges.Length; i++) if (edges[i] >= 0) count++;
            if (count == 0) return EmptyRivers;
            var corners = new HexCorners(config.Width, config.Height);
            var arr = new RiverObservation[count];
            int idx = 0;
            for (int side = 0; side < edges.Length; side++)
            {
                int id = edges[side];
                if (id >= 0) arr[idx++] = new RiverObservation(side, rivers[id], tile.Id, corners);
            }
            return Array.AsReadOnly(arr);
        }
        private static bool AnyPotentialFood(Tile tile)
        {
            foreach (var season in tile.Seasons) if (season.MaxPotentialFood > 0) return true;
            return false;
        }
    }
    public sealed class RiverObservation
    {
        public readonly int Side, FlowBand;
        public readonly bool Forward, Mouth;
        public readonly float Width;
        public RiverObservation(int side, RiverEdge river, int tile, HexCorners corners) { Side = side; FlowBand = river.Width < 1.8 ? 1 : river.Width < 3 ? 2 : 3; Width = river.Width; Mouth = river.Mouth; Forward = river.FromVertex == corners.Corner(tile, side); }
    }
    public sealed class UnitObservation
    {
        public readonly int Id, Tile, Population, Player, SourceCamp, EconomicTransitionWaypoint, ScoutTargetTile;
        public readonly bool InSupply, EconomicTransitionRecall, ScoutHomeReturn;
        public readonly int Provisions, DeficitTurns;
        public readonly ScoutObjective ScoutObjective;
        internal readonly double CarriedFoodTurns;
        internal readonly int ScoutExcursionTurns;
        public UnitObservation(int id, int tile, int population, int player, bool inSupply = false,
            int provisions = 0, int deficitTurns = 0, int sourceCamp = -1,
            bool economicTransitionRecall = false, int economicTransitionWaypoint = -1,
            ScoutObjective scoutObjective = ScoutObjective.None, int scoutTargetTile = -1, bool scoutHomeReturn = false,
            double carriedFoodTurns = 0, int scoutExcursionTurns = 0)
        {
            SourceCamp = sourceCamp; Id = id; Tile = tile; Population = population;
            Player = player; InSupply = inSupply; Provisions = provisions;
            DeficitTurns = deficitTurns; EconomicTransitionRecall = economicTransitionRecall;
            EconomicTransitionWaypoint = economicTransitionWaypoint;
            ScoutObjective = scoutObjective; ScoutTargetTile = scoutTargetTile; ScoutHomeReturn = scoutHomeReturn;
            CarriedFoodTurns = carriedFoodTurns;
            ScoutExcursionTurns = scoutExcursionTurns;
        }
    }
    // A deliberately coarse, local estimate for a prospective camp site.
    // Ratios are rounded to twentieths and capped; policies never receive
    // exact per-tile food, biomass, or freshwater stocks.
    public sealed class SiteCoverageObservation
    {
        public readonly int Tile;
        public readonly double HumanFood, HumanFoodAfterHerd;
        public readonly double HerdForage, HerdAbsolute, HerdWater;
        public readonly double FixedShelter, RecurringLabor,
            AbsoluteRecurringLabor;
        public SiteCoverageObservation(int tile, double humanFood,
            double humanFoodAfterHerd, double herdForage,
            double herdAbsolute, double herdWater,
            double fixedShelter, double recurringLabor,
            double absoluteRecurringLabor)
        {
            Tile = tile; HumanFood = humanFood;
            HumanFoodAfterHerd = humanFoodAfterHerd;
            HerdForage = herdForage; HerdAbsolute = herdAbsolute;
            HerdWater = herdWater; FixedShelter = fixedShelter;
            RecurringLabor = recurringLabor;
            AbsoluteRecurringLabor = absoluteRecurringLabor;
        }
    }
    // Expected three-turn benefit from retained own visible fields, and the
    // effort needed to restore them after a candidate leaves the footprint.
    // Both are normalized and rounded; rival field ownership is not read.
    public sealed class AgriculturalSiteObservation
    {
        public readonly int Tile, RetainedFields;
        public readonly double ManagedRecoveryCoverage, LostRebuildBurden;
        public AgriculturalSiteObservation(int tile, int retainedFields, double managedRecoveryCoverage, double lostRebuildBurden)
        { Tile = tile; RetainedFields = retainedFields; ManagedRecoveryCoverage = managedRecoveryCoverage; LostRebuildBurden = lostRebuildBurden; }
    }
    public sealed class HerdObservation
    {
        public readonly int Id, Tile, Size, Owner, DomesticCamp, DeficitTurns, StartingAnimals, SurvivingAnimals, NewbornAnimals, StarvationDeaths;
        public readonly string Species, Name;
        public readonly bool Domestic, OwnedDomestic;
        public readonly double DeficitSeverity, DeathRemainder, FoodNutrition, WaterNutrition, Nutrition, ManagementFulfillment, PotentialFood, AcceptedFood;
        public readonly HerdCountEstimate Count;
        public HerdObservation(Herd herd, SimulationConfig config, int owner = -1, int viewer = -2)
        {
            Id = herd.Id; Tile = herd.Tile; Species = herd.Species; Name = config.GetSpecies(Species).Name; Domestic = herd.DomesticCamp >= 0; Owner = owner;
            OwnedDomestic = Domestic && owner == viewer; DomesticCamp = OwnedDomestic ? herd.DomesticCamp : -1;
            DeficitTurns = OwnedDomestic ? herd.DeficitTurns : 0; DeficitSeverity = OwnedDomestic ? herd.DeficitSeverity : 0; DeathRemainder = OwnedDomestic ? herd.DeathRemainder : 0;
            StartingAnimals = OwnedDomestic ? herd.StartingAnimals : 0; SurvivingAnimals = OwnedDomestic ? herd.SurvivingAnimals : 0; NewbornAnimals = OwnedDomestic ? herd.NewbornAnimals : 0; StarvationDeaths = OwnedDomestic ? herd.StarvationDeaths : 0;
            FoodNutrition = OwnedDomestic ? herd.LastFoodNutrition : 0; WaterNutrition = OwnedDomestic ? herd.LastWaterNutrition : 0; Nutrition = OwnedDomestic ? herd.LastNutrition : 0; ManagementFulfillment = OwnedDomestic ? herd.ManagementFulfillment : 0;
            PotentialFood = OwnedDomestic ? herd.AnimalFoodPotential : 0; AcceptedFood = OwnedDomestic ? herd.AnimalFoodProduced : 0;
            Count = HerdCountKnowledge.Observe(herd.Animals, config, OwnedDomestic);
            Size = Count.Representative < config.HerdSmallCountThreshold ? 1 : Count.Representative <= 20 ? 2 : 3;
        }
    }
    // Coarse ground knowledge for one society's policy/UI view. Ecology and
    // fishery state are banded before leaving the observation builder; raw
    // live aquatic stocks on hidden tiles are never represented here.
    public sealed class FishingGroundObservation
    {
        public readonly int Tile, AccessibleFood, Biomass, Condition, Productivity;
        public readonly int CapitalIntensity, Operation, OperatorCamp;
        public readonly double WeirCapacity;
        public readonly EnvironmentKind WaterEnvironment;
        public readonly bool Visible, Visited, Selected, SitePresent, OperatorKnown, OwnOperator, HasOperation;
        public readonly IReadOnlyList<int> SeasonalProductivity;
        internal FishingGroundObservation(int tile, EnvironmentKind waterEnvironment, int accessibleFood, int biomass,
            int condition, int productivity, int capitalIntensity, int operation, int operatorCamp, bool visible,
            bool visited, bool selected, bool sitePresent, bool operatorKnown, bool ownOperator, bool hasOperation,
            int[] seasonalProductivity, double weirCapacity=0)
        {
            WeirCapacity=weirCapacity;
            Tile = tile; WaterEnvironment = waterEnvironment; AccessibleFood = accessibleFood; Biomass = biomass;
            Condition = condition; Productivity = productivity; CapitalIntensity = capitalIntensity; Operation = operation;
            OperatorCamp = operatorCamp; Visible = visible; Visited = visited; Selected = selected; SitePresent = sitePresent;
            OperatorKnown = operatorKnown; OwnOperator = ownOperator; HasOperation = hasOperation;
            SeasonalProductivity = Array.AsReadOnly(seasonalProductivity ?? Array.Empty<int>());
        }
        internal static IReadOnlyList<FishingGroundObservation> Build(WorldState world, Camp camp, PlanningIndex index,
            HashSet<int> visible, IReadOnlyDictionary<int, TileObservation> observedTiles, bool forValidation)
        {
            if (forValidation || camp?.People == null || !FishingEconomy.FeatureEnabled(world, camp)) return Array.Empty<FishingGroundObservation>();
            bool IsFisheryWater(EnvironmentKind environment) => environment == EnvironmentKind.Shallows || environment == EnvironmentKind.Lake ||
                FishingEconomy.SailingEnabled(world, camp) && environment == EnvironmentKind.Ocean;
            bool InObservationRange(int tile) => tile >= 0 && tile < world.Tiles.Length &&
                world.Map.Distance(camp.Tile, tile) <= FishingEconomy.Range(world, camp) + 1;
            var environmentByTile = new Dictionary<int, EnvironmentKind>();
            foreach (var tile in observedTiles.Values.Where(t => IsFisheryWater(t.Environment) && InObservationRange(t.Id)).OrderBy(t => t.Id)) environmentByTile[tile.Id] = tile.Environment;
            foreach (var tile in index.Remembered(camp.People, camp.Player).Where(t => IsFisheryWater(t.Environment) && InObservationRange(t.Id)).OrderBy(t => t.Id))
                if (!environmentByTile.ContainsKey(tile.Id)) environmentByTile[tile.Id] = tile.Environment;
            var snapshots = (camp.People.FishingGroundKnowledge ?? new List<FishingGroundSnapshot>()).OrderBy(s => s.TileId).ToDictionary(s => s.TileId);
            foreach (int tile in (camp.LastSelectedFishingGrounds ?? new List<int>()).Where(InObservationRange))
                if (!environmentByTile.ContainsKey(tile) && tile >= 0 && tile < world.Tiles.Length && IsFisheryWater(world.Tiles[tile].Environment))
                    environmentByTile[tile] = world.Tiles[tile].Environment;
            foreach (int tile in snapshots.Keys.Where(InObservationRange))
                if (!environmentByTile.ContainsKey(tile) && tile >= 0 && tile < world.Tiles.Length && IsFisheryWater(world.Tiles[tile].Environment))
                    environmentByTile[tile] = world.Tiles[tile].Environment;

            var selected = new HashSet<int>(camp.LastSelectedFishingGrounds ?? new List<int>());
            var ownCampIds = new HashSet<int>(world.Camps.Where(c => c.SocietyId == camp.SocietyId).Select(c => c.Id));
            var result = new List<FishingGroundObservation>(environmentByTile.Count);
            foreach (var pair in environmentByTile.OrderBy(p => p.Key))
            {
                int tileId = pair.Key;
                TileObservation observation = null;
                bool live = visible.Contains(tileId) && observedTiles.TryGetValue(tileId, out observation);
                snapshots.TryGetValue(tileId, out var snapshot);
                bool visited = snapshot != null;
                int accessible, biomass, condition, productivity;
                int capitalBand = 0, operationBand = 0, operatorCamp = -1;
                bool sitePresent = false, operatorKnown = false, ownOperator = false, hasOperation = false;
                int[] seasonal = Array.Empty<int>();
                if (live)
                {
                    accessible = observation.Food; biomass = observation.PotentialFood; condition = observation.Condition; productivity = observation.Productivity;
                    if (index.TryFisherySite(tileId, out var site))
                    {
                        double capital = FishingEconomy.ProjectedCapital(world, site, world.Days);
                        capitalBand = Knowledge.Band(FishingEconomy.Intensity(world.Config, capital), 1, world.Config);
                        sitePresent = capital > 1e-9 || site.OperatorCampId >= 0;
                        operatorKnown = true; ownOperator = ownCampIds.Contains(site.OperatorCampId);
                        if (ownOperator) operatorCamp = site.OperatorCampId;
                    }
                    if (visited)
                    {
                        operationBand = Knowledge.Band(snapshot.OperationFraction, 1, world.Config);
                        hasOperation = true;
                        if (!operatorKnown)
                        {
                            operatorKnown = true; ownOperator = ownCampIds.Contains(snapshot.OperatorCampId);
                            if (ownOperator) operatorCamp = snapshot.OperatorCampId;
                        }
                    }
                }
                else if (visited)
                {
                    accessible = Knowledge.Band(snapshot.AccessibleFood, 70, world.Config);
                    biomass = Knowledge.Band(snapshot.Biomass, 700, world.Config);
                    condition = Knowledge.Band(snapshot.Condition, 1, world.Config);
                    double projectedCapital = FishingEconomy.ProjectedCapital(world,
                        new FisherySite { TileId = tileId, Capital = snapshot.Capital, LastUpdatedDays = snapshot.ObservedDays }, world.Days);
                    capitalBand = Knowledge.Band(FishingEconomy.Intensity(world.Config, projectedCapital), 1, world.Config);
                    var profile = snapshot.ProductiveProfile ?? Array.Empty<double>();
                    productivity = Knowledge.Band(profile.Length == 0 ? 0 : profile.Average() * world.Config.BaseDays, 30, world.Config);
                    seasonal = profile.Select(rate => Knowledge.Band(rate * world.Config.BaseDays, 30, world.Config)).ToArray();
                    operationBand = Knowledge.Band(snapshot.OperationFraction, 1, world.Config); hasOperation = true;
                    sitePresent = projectedCapital > 1e-9 || snapshot.OperatorCampId >= 0;
                    operatorKnown = true; ownOperator = ownCampIds.Contains(snapshot.OperatorCampId);
                    if (ownOperator) operatorCamp = snapshot.OperatorCampId;
                }
                else
                {
                    // Remembered geometry without an economic survey has the
                    // approved conservative prior: no opening yield/capital.
                    accessible = biomass = condition = productivity = 0;
                }
                result.Add(new FishingGroundObservation(tileId, pair.Value, accessible, biomass, condition,
                    productivity, capitalBand, operationBand, operatorCamp, live, visited, selected.Contains(tileId),
                    sitePresent, operatorKnown, ownOperator, hasOperation, seasonal, WeirEconomy.Capacity(world,camp,tileId,world.Days)));
            }
            return Array.AsReadOnly(result.ToArray());
        }
    }
    public sealed class AgentObservation
    {
        public const int SchemaVersion = 32;
        public readonly int Player, CampId, CampTile, CampPopulation, GathererPopulation, LinkedPopulation, FoodCondition, DeficitTurns, Turn, PolicySeed;
        public readonly double HuntingFieldcraft, HuntingInclination, GatheringInclination, FishingInclination, Days;
        public readonly IReadOnlyList<SettlementObservation> Settlements;
        public readonly bool Watercraft, FishingEnabled, CivicGovernanceEnabled, SanitationEnabled, ExpeditionsEnabled, WarfareEnabled, PolitiesEnabled, GovernanceEnabled, ColonizationEnabled;
        public readonly int StapleOverlandRange, CorveeOverlandRange, WealthOverlandRange, ConfederacyBaseRange, MaxConfederacyMembers, MaxTributariesPerOverlord, AnnexMinStewards;
        public readonly double AnnexMinComplexity, AnnexMaxEffectiveDistance, NucleationMaxEffectiveDistance;
        internal readonly double ScoutUrgencyThreshold, SurveyMemoryYears, DaysPerYear, CampProvisionReserveTurns, ConsumptionPerTurn, MinCoercionProjectionPower;
        internal readonly int ProspectRadius;
        public readonly DiscoveredMaterialObservation[] DiscoveredDistantSources;
        public readonly TileSurveySnapshot[] SurveyedTiles;
        public readonly IReadOnlyDictionary<int, TileObservation> Tiles;
        // Remembered knowledge (explored static geography outside current vision, and known-settlement snapshots). Never live data.
        public readonly IReadOnlyDictionary<int, RememberedTileObservation> RememberedTiles;
        public readonly IReadOnlyList<SettlementContactObservation> KnownSettlements;
        // Own lineage (WP10a): the parent Society (0 = none) with the affinity fixed at fission, and first-degree kin by identity and affinity only.
        public readonly int ParentSociety;
        public readonly double KinAffinity;
        public readonly IReadOnlyList<KinObservation> KinRelations;
        public readonly IReadOnlyDictionary<int, double> RecentOwnExtraction;
        public readonly IReadOnlyList<UnitObservation> Hunters, Rivals, ForeignHunters;
        public readonly IReadOnlyList<HerdObservation> Herds;
        public readonly IReadOnlyList<SiteCoverageObservation> SiteCoverage;
        public readonly IReadOnlyList<CampGrowthProspect> GrowthProspects;
        public readonly double MobilityTurnFraction;
        public readonly IReadOnlyList<AgriculturalSiteObservation> AgriculturalSites;
        public readonly IReadOnlyList<FishingGroundObservation> FishingGrounds;
        public readonly SubsistenceClaim[] SubsistenceClaims;
        public readonly SubsistenceReceipt[] SubsistenceReceipts;
        public readonly IReadOnlyDictionary<int, int> LikelyHerdDestinations;
        public readonly IReadOnlyList<double> Experience;
        public readonly IReadOnlyList<TechnologyStatus> TechnologyStatuses;
        public readonly HexMap Map;
        public readonly int MinimumCamp, MinimumCampSpacing, MobileCampSpacing, HunterMovement, CampMovement, WaterMovementCost, SupplyRange, SustainableHuntPopulation;
        public readonly double Inertia;
        // Cached legal action masks for this immutable observation; populated lazily by LegalActions.Build
        // and reused by ObservationContract.Serialize to avoid duplicate Build passes per RL step.
        [NonSerialized] internal EntityActionMask[] CachedLegalActions;
        private static readonly IReadOnlyDictionary<int, RememberedTileObservation> EmptyRemembered = new ReadOnlyDictionary<int, RememberedTileObservation>(new Dictionary<int, RememberedTileObservation>());
        private static readonly IReadOnlyDictionary<int, double> EmptyExtraction = new ReadOnlyDictionary<int, double>(new Dictionary<int, double>());
        private static readonly IReadOnlyDictionary<int, int> EmptyPredictions = new ReadOnlyDictionary<int, int>(new Dictionary<int, int>());
        private static readonly IReadOnlyList<UnitObservation> EmptyUnits = Array.AsReadOnly(Array.Empty<UnitObservation>());
        private static readonly IReadOnlyList<HerdObservation> EmptyHerds = Array.AsReadOnly(Array.Empty<HerdObservation>());
        private static readonly IReadOnlyList<SiteCoverageObservation> EmptySiteCoverage = Array.AsReadOnly(Array.Empty<SiteCoverageObservation>());
        private static readonly IReadOnlyList<AgriculturalSiteObservation> EmptyAgSites = Array.AsReadOnly(Array.Empty<AgriculturalSiteObservation>());
        private static readonly IReadOnlyList<CampGrowthProspect> EmptyGrowthProspects = Array.AsReadOnly(Array.Empty<CampGrowthProspect>());
        private static readonly IReadOnlyList<TechnologyStatus> EmptyTechStatuses = Array.AsReadOnly(Array.Empty<TechnologyStatus>());
        // forValidation builds the view TurnPlanner.Prepare validates orders against (OrderRules.Validate): the same visible tiles,
        // own settlements and hunters, rivals, herds and scalars, but without what order rules never read: remembered tiles,
        // known settlements and kin, candidate forecasts, likely herd destinations, recent extraction, technology statuses and the
        // settlements' material sources and fixed-housing projections, which are left empty. Never handed to a policy or the UI.
        internal AgentObservation(WorldState w, Camp camp, PlanningIndex index, bool recommendEconomy,
            bool includeCandidateForecasts = true, bool forValidation = false)
        {
            if (forValidation) { recommendEconomy = false; includeCandidateForecasts = false; }
            using var profile = PhaseProfile.Scope("Observation");
            var visible = index.VisibleCached(camp.Player);
            using (PhaseProfile.Scope("Settlements"))
            {
                var ownCamps = index.OwnCamps(camp.Player);
                var settlementArr = ownCamps.Length == 0 ? Array.Empty<SettlementObservation>() : new SettlementObservation[ownCamps.Length];
                for (int i = 0; i < ownCamps.Length; i++)
                    settlementArr[i] = new SettlementObservation(ownCamps[i], index, recommendEconomy, forValidation);
                Settlements = Array.AsReadOnly(settlementArr);
            }
            SmoothCalendar.RequireCurrentBoundary(w);
            Days = w.Days;
            var preferences = camp.People.Policy; HuntingInclination = preferences.HuntingInclination; GatheringInclination = preferences.GatheringInclination; FishingInclination = preferences.FishingInclination;
            Player = camp.Player; CampId = camp.Id; CampTile = camp.Tile; CampPopulation = camp.Population; GathererPopulation = camp.GathererPopulation; LinkedPopulation = index.Population(camp);
            FoodCondition = Knowledge.Band(camp.Food, Math.Max(1, LinkedPopulation * w.Config.Consumption * w.Config.GenerationIntervals), w.Config);
            DeficitTurns = camp.DeficitTurns; Turn = w.Turn; PolicySeed = camp.People.PolicySeed;
            Watercraft = camp.Technologies[(int)Technology.Watercraft]; Map = w.Map;
            FishingEnabled = w.Config.NeolithicFishingEnabled && Watercraft;
            CivicGovernanceEnabled = CivicGovernance.Enabled(w.Config);
            SanitationEnabled = CivicGovernance.SanitationEnabled(w.Config);
            ExpeditionsEnabled = ExpeditionEconomy.Enabled(w);
            WarfareEnabled = WarfareEconomy.Enabled(w);
            PolitiesEnabled = PolityEconomy.Enabled(w);
            if (PolitiesEnabled)
            {
                var ch = w.Config.Chalcolithic;
                StapleOverlandRange = ch.StapleTributeOverlandRange;
                CorveeOverlandRange = ch.CorveeOverlandRange;
                WealthOverlandRange = ch.WealthTributeOverlandRange;
                ConfederacyBaseRange = ch.ConfederacyBaseRange;
                MaxConfederacyMembers = ch.MaxConfederacyMembers;
                MaxTributariesPerOverlord = ch.MaxTributariesPerOverlord;
                MinCoercionProjectionPower = ch.MinCoercionProjectionPower;
            }
            else
            {
                MinCoercionProjectionPower = 4.0;
            }
            GovernanceEnabled = GovernanceEconomy.Enabled(w);
            if (GovernanceEnabled)
            {
                var ch = w.Config.Chalcolithic;
                AnnexMinComplexity = ch.AnnexMinComplexity;
                AnnexMaxEffectiveDistance = ch.AnnexMaxEffectiveDistance;
                NucleationMaxEffectiveDistance = ch.NucleationMaxEffectiveDistance;
                AnnexMinStewards = ch.AnnexMinStewards;
            }
            ColonizationEnabled = Colonization.Enabled(w);
            ScoutUrgencyThreshold = ExpeditionsEnabled ? w.Config.Expeditions.ScoutUrgencyThreshold : 0.25;
            ProspectRadius = ExpeditionsEnabled ? w.Config.Expeditions.ProspectRadius : 1;
            SurveyMemoryYears = ExpeditionsEnabled ? w.Config.Expeditions.SurveyMemoryYears : 100.0;
            DaysPerYear = w.Config.DaysPerYear;
            CampProvisionReserveTurns = w.Config.CampProvisionReserveTurns;
            ConsumptionPerTurn = w.Config.Consumption * w.Config.GenerationIntervals;
            WaterMovementCost = Math.Max(1, w.Config.HunterMovement / w.Config.WaterMovement); MinimumCamp = w.Config.MinimumCamp; MinimumCampSpacing = w.Config.MinimumCampSpacing; MobileCampSpacing = Anthropocene.Simulation.SubsistenceClaims.MobileSpacing(w.Config); HunterMovement = w.Config.HunterMovement; CampMovement = w.Config.CampMovement; Inertia = w.Config.RelocationInertia;
            SupplyRange = w.Config.SupplyRange; SustainableHuntPopulation = w.Config.SustainableHuntPopulation;
            using (PhaseProfile.Scope("Tiles"))
            {
                var visIds = new int[visible.Count];
                visible.CopyTo(visIds);
                if (visIds.Length > 1) Array.Sort(visIds);
                var tileDict = new Dictionary<int, TileObservation>(visIds.Length);
                for (int i = 0; i < visIds.Length; i++)
                {
                    int n = visIds[i];
                    tileDict[n] = new TileObservation(w, w.Tiles[n], w.Rivers, index.Ecology(n));
                }
                Tiles = new ReadOnlyDictionary<int, TileObservation>(tileDict);
            }
            FishingGrounds = FishingGroundObservation.Build(w, camp, index, visible, Tiles, forValidation);
            SubsistenceClaims = Anthropocene.Simulation.SubsistenceClaims.ObserveClaims(w, Player, visible, index);
            SubsistenceReceipts = forValidation ? Array.Empty<SubsistenceReceipt>() : Anthropocene.Simulation.SubsistenceClaims.ObserveReceipts(w, Player, index);
            using (PhaseProfile.Scope("Knowledge"))
            {
                if (forValidation)
                {
                    RememberedTiles = EmptyRemembered;
                }
                else
                {
                    var remArr = index.Remembered(camp.People, Player);
                    if (remArr.Length == 0)
                        RememberedTiles = EmptyRemembered;
                    else
                    {
                        var remDict = new Dictionary<int, RememberedTileObservation>(remArr.Length);
                        for (int i = 0; i < remArr.Length; i++) remDict[remArr[i].Id] = remArr[i];
                        RememberedTiles = new ReadOnlyDictionary<int, RememberedTileObservation>(remDict);
                    }
                }
                KnownSettlements = Array.AsReadOnly(forValidation ? Array.Empty<SettlementContactObservation>() : ContactKnowledge.Contacts(w, camp));
                DiscoveredDistantSources = forValidation || !ExpeditionsEnabled || w.MaterialKnowledge == null
                    ? Array.Empty<DiscoveredMaterialObservation>()
                    : MaterialAccessIndex.For(w).KnownBySociety(camp.SocietyId)
                        .Where(k => k != null && k.Society == camp.SocietyId)
                        .Select(k => new DiscoveredMaterialObservation
                        {
                            Source = k.Source,
                            Tile = k.Tile,
                            Material = ExpeditionEconomy.ResolveMaterial(k),
                            DiscoveredDays = k.DiscoveredDays,
                            SurveyedDays = k.SurveyedDays,
                            ObservedBand = k.ObservedBand
                        })
                        .OrderBy(k => k.Tile)
                        .ThenBy(k => (int)k.Material)
                        .ThenBy(k => k.Source, StringComparer.Ordinal)
                        .ToArray();
                SurveyedTiles = forValidation || !ExpeditionsEnabled || camp.People.SurveyMemory == null
                    ? Array.Empty<TileSurveySnapshot>()
                    : camp.People.SurveyMemory.Where(s => s != null).OrderBy(s => s.Tile).Select(s => s.Copy()).ToArray();
            }
            ParentSociety = camp.People.ParentSociety; KinAffinity = camp.People.KinAffinity;
            KinRelations = Array.AsReadOnly(forValidation ? Array.Empty<KinObservation>() : Kinship.Relations(camp.People, index));
            var ownHunters = index.OwnHunters(Player);
            if (ownHunters.Length == 0)
                Hunters = EmptyUnits;
            else
            {
                var hunterArr = new UnitObservation[ownHunters.Length];
                for (int i = 0; i < ownHunters.Length; i++)
                {
                    var h = ownHunters[i];
                    hunterArr[i] = new UnitObservation(h.Id,
                        h.Tile, h.Population, h.Player, Supply.Connected(w, h),
                        Knowledge.Band(h.CarriedFood, Supply.Capacity(w, h), w.Config),
                        h.DeficitTurns, h.SourceCamp, h.EconomicTransitionRecall,
                        EconomicTransitionWaypoint(w, h, index, visible),
                        h.ScoutObjective, h.ScoutTargetTile, h.ScoutHomeReturn,
                        h.Population > 0 ? Math.Max(0, h.CarriedFood) / Math.Max(1e-9, h.Population * ConsumptionPerTurn) : 0,
                        h.ScoutExcursionTurns);
                }
                Hunters = Array.AsReadOnly(hunterArr);
            }
            var rivalList = new List<UnitObservation>(4);
            foreach (var c in index.VisibleCamps(visible))
                if (c.Player != Player) rivalList.Add(new UnitObservation(c.Id, c.Tile, 0, c.Player));
            Rivals = rivalList.Count == 0 ? EmptyUnits : Array.AsReadOnly(rivalList.ToArray());

            var fhList = new List<UnitObservation>(4);
            foreach (var h in index.VisibleHunters(visible))
                if (h.Player != Player) fhList.Add(new UnitObservation(h.Id, h.Tile, 0, h.Player));
            ForeignHunters = fhList.Count == 0 ? EmptyUnits : Array.AsReadOnly(fhList.ToArray());

            var herdList = new List<HerdObservation>(4);
            foreach (var h in index.VisibleHerds(visible))
                herdList.Add(new HerdObservation(h, w.Config, h.DomesticCamp < 0 ? -1 : index.Camps[h.DomesticCamp].Player, Player));
            Herds = herdList.Count == 0 ? EmptyHerds : Array.AsReadOnly(herdList.ToArray());

            var forecastScope = PhaseProfile.Scope("Forecasts");
            var herdProfile = HerdConsumptionProfile.Owned(w, camp);
            if (includeCandidateForecasts && CultivationEconomy.EconomyEnabled(camp))
            {
                var covIds = new List<int>(8);
                foreach (int id in w.Map.Radius(camp.Tile, CampMovement))
                    if (visible.Contains(id)) covIds.Add(id);
                covIds.Sort();
                var covArr = covIds.Count == 0 ? Array.Empty<SiteCoverageObservation>() : new SiteCoverageObservation[covIds.Count];
                for (int i = 0; i < covArr.Length; i++)
                    covArr[i] = Coverage(w, camp, index, visible, covIds[i], Hunters, herdProfile);
                SiteCoverage = covArr.Length == 0 ? EmptySiteCoverage : Array.AsReadOnly(covArr);
            }
            else
            {
                SiteCoverage = EmptySiteCoverage;
            }
            bool retainedFields = false;
            if (includeCandidateForecasts && CultivationEconomy.Enabled(camp))
            {
                foreach (int id in w.Map.Radius(camp.Tile, 1))
                {
                    if (visible.Contains(id) && w.Tiles[id].CultivationOperator == camp.Id && index.Ecology(id).CultivationCapital > 1e-9)
                    {
                        retainedFields = true;
                        break;
                    }
                }
            }
            AgriculturalSites = retainedFields
                ? Array.AsReadOnly(AgriculturalCandidates(w, camp, index, visible))
                : EmptyAgSites;
            MobilityTurnFraction = Math.Min(1, w.Config.TurnDays / w.Config.DaysPerYear /
                Math.Max(1e-9, w.Config.Neolithic.PlanningHorizonYears));
            GrowthProspects = includeCandidateForecasts && !camp.IsVillage &&
                w.Config.Subsistence?.GrowthAwareCampMobility == true && CultivationEconomy.EconomyEnabled(camp)
                ? Array.AsReadOnly(CampGrowthMobility.Build(w, camp, index, this, visible, herdProfile))
                : EmptyGrowthProspects;
            forecastScope.Dispose();
            HuntingFieldcraft = PracticeEffects.Ramp(w.Config, camp, Domain.Hunting);
            if (HuntingFieldcraft <= 0 || forValidation || Herds.Count == 0)
            {
                LikelyHerdDestinations = EmptyPredictions;
            }
            else
            {
                UnitObservation[] observedHunters = null;
                Dictionary<int, int> predDict = null;
                for (int i = 0; i < Herds.Count; i++)
                {
                    var h = Herds[i];
                    if (h.Domestic) continue;
                    if (observedHunters == null)
                    {
                        observedHunters = new UnitObservation[Hunters.Count + ForeignHunters.Count];
                        for (int j = 0; j < Hunters.Count; j++) observedHunters[j] = Hunters[j];
                        for (int j = 0; j < ForeignHunters.Count; j++) observedHunters[Hunters.Count + j] = ForeignHunters[j];
                        predDict = new Dictionary<int, int>(Herds.Count);
                    }
                    predDict[h.Id] = PredictHerdDestination(h, Tiles, observedHunters, Map);
                }
                LikelyHerdDestinations = predDict == null ? EmptyPredictions : new ReadOnlyDictionary<int, int>(predDict);
            }
            Experience = Array.AsReadOnly((double[])camp.Experience.Clone());
            if (forValidation)
            {
                RecentOwnExtraction = EmptyExtraction;
                TechnologyStatuses = EmptyTechStatuses;
                return;
            }
            var ownIds = new HashSet<int> { CampId };
            for (int i = 0; i < Hunters.Count; i++) ownIds.Add(Hunters[i].Id);
            var recent = w.History.Count > 0 ? w.History[w.History.Count - 1] : null;
            if (recent?.Logistics != null)
            {
                for (int i = 0; i < recent.Logistics.Count; i++)
                {
                    var l = recent.Logistics[i];
                    if (l.Camp == CampId) ownIds.Add(l.Hunter);
                }
            }
            Dictionary<int, double> extDict = null;
            foreach (var t in index.Extraction(ownIds))
            {
                if (!visible.Contains(t.Tile)) continue;
                if (extDict == null) extDict = new Dictionary<int, double>(8);
                extDict.TryGetValue(t.Tile, out double cur);
                extDict[t.Tile] = cur + t.Food;
            }
            RecentOwnExtraction = extDict == null ? EmptyExtraction : new ReadOnlyDictionary<int, double>(extDict);
            TechnologyStatuses = Array.AsReadOnly(TechnologyDiscovery.Statuses(w, camp.People));
        }
        private static int EconomicTransitionWaypoint(WorldState world, Hunter hunter,
            PlanningIndex index, HashSet<int> visible)
        {
            if (!hunter.EconomicTransitionRecall || hunter.EconomicTransitionRoute == null ||
                hunter.EconomicTransitionRoute.Count == 0 || hunter.EconomicTransitionVisited == null)
                return -1;
            if (!index.Camps.TryGetValue(hunter.SourceCamp, out var source) ||
                hunter.Tile == source.Tile) return -1;
            int budget = world.Config.HunterMovement;
            int waterCost = Math.Max(1, budget / world.Config.WaterMovement);
            bool Enter(int tile) => visible.Contains(tile) && world.CanEnter(tile, true, source);
            int Cost(int tile) => world.Tiles[tile].Terrain == Terrain.Shallows ? waterCost : 1;

            // Take the full movement-bounded hop once the held camp is
            // connected through currently visible terrain.
            if (world.Map.Reachable(hunter.Tile, source.Tile, budget, Enter, Cost))
                return source.Tile;

            // Otherwise perform one deterministic depth-first discovery step.
            // Only visible neighbors are inspected; hidden terrain cannot
            // influence either the endpoint or its ordering.
            int next = world.Map.Neighbors(hunter.Tile)
                .Where(tile => Enter(tile) && Cost(tile) <= budget &&
                    !hunter.EconomicTransitionVisited.Contains(tile))
                .OrderBy(tile => world.Map.Distance(tile, source.Tile))
                .ThenByDescending(tile => world.Map.Neighbors(tile)
                    .Count(neighbor => visible.Contains(neighbor) && !world.CanEnter(neighbor, true, source)))
                .ThenBy(tile => tile)
                .DefaultIfEmpty(-1).First();
            if (next >= 0) return next;

            // A dead end backtracks along the saved visible path. Exhaustion
            // at the root yields NoOp, which resolution treats as cancellation.
            int last = hunter.EconomicTransitionRoute.Count - 1;
            return last > 0 ? hunter.EconomicTransitionRoute[last - 1] : -1;
        }
        private static SiteCoverageObservation Coverage(WorldState world, Camp camp, PlanningIndex index, HashSet<int> visible, int site,
            IReadOnlyList<UnitObservation> ownHunters, HerdConsumptionProfile herd)
        {
            int people = camp.Population + ownHunters.Where(h => h.SourceCamp == camp.Id &&
                world.Map.Distance(site, h.Tile) <= world.Config.SupplyRange).Sum(h => h.Population);
            return LocalCoverage(world, camp, index, visible, site, people, herd);
        }
        internal static SiteCoverageObservation LocalCoverage(WorldState world, Camp camp, PlanningIndex index,
            HashSet<int> visible, int site, int people, HerdConsumptionProfile herd)
        {
            var siteEvaluation = SettlementSiteEvaluation.Evaluate(world, camp,
                site, people, herd, index.Ecology, visible);
            double humanNeed = Math.Max(1, people * world.Config.Consumption * world.Config.GenerationIntervals);
            double Quantize(double ratio) => Math.Round(Numbers.Clamp(ratio, 0, 3) * 20, MidpointRounding.AwayFromZero) / 20;
            double fixedPeople = siteEvaluation.FixedHousing *
                world.Config.Neolithic.HousingPeoplePerUnit;
            return new SiteCoverageObservation(site,
                Quantize(siteEvaluation.HumanFood / humanNeed),
                Quantize(siteEvaluation.HumanFoodAfterAbsoluteHerd / humanNeed),
                herd.Exists ? Quantize(siteEvaluation.SustainableHerdCapacity /
                    herd.Animals) : 3,
                herd.Exists ? Quantize(siteEvaluation.AbsoluteHerdCapacity /
                    herd.Animals) : 3,
                herd.Exists ? Quantize(siteEvaluation.Herd.WaterCapacity / herd.Animals) : 3,
                Quantize(fixedPeople / Math.Max(1, people)),
                Quantize(siteEvaluation.RequiredRecurringLabor /
                    Math.Max(1, camp.Population)),
                Quantize(siteEvaluation.AbsoluteRecurringLabor /
                    Math.Max(1, camp.Population)));
        }
        private static AgriculturalSiteObservation[] AgriculturalCandidates(WorldState world, Camp camp,
            PlanningIndex index, HashSet<int> visible)
        {
            var config = world.Config;
            var owned = world.Map.Radius(camp.Tile, 1).Where(visible.Contains)
                .Where(id => world.Tiles[id].CultivationOperator == camp.Id && world.Tiles[id].TraversableLand)
                .OrderBy(id => id).ToArray();
            // This is the same pure staffing/tool calculation used by field
            // preparation. A saved operating fraction is only last turn's
            // outcome and can be stale after workforce or tool changes.
            var labor = CultivationEconomy.CalculateLabor(world, camp, owned,
                new FarmToolWorkBudget(world, camp), config.TurnDays / config.DaysPerYear);
            double operating = labor.RequiredMaintenance > 0
                ? Numbers.Clamp(labor.EffectiveMaintenanceFarmers / labor.RequiredMaintenance, 0, 1)
                : labor.EffectiveMaintenanceFarmers > 0 ? 1 : 0;
            var values = new Dictionary<int, (double recovery, double rebuild)>();
            double foodNeed = Math.Max(1, camp.Population * config.Consumption * config.GenerationIntervals * 3);
            double expectedClaim = Math.Max(0, foodNeed - camp.Food) / 3 / Math.Max(1, owned.Length);
            double horizonYears = 3 * config.TurnDays / config.DaysPerYear;
            foreach (int id in owned)
            {
                var tile = world.Tiles[id];
                var view = index.Ecology(id);
                double capital = Math.Max(0, view.CultivationCapital);
                if (capital <= 1e-12) continue;
                double recovery = 0, fieldStock = view.Food, naturalStock = view.Food;
                var natural = view; natural.CultivationCapital = 0;
                double projectedCapital = capital;
                for (int turn = 0; turn < 3; turn++)
                {
                    double start = world.Days + turn * config.TurnDays;
                    var field = view; field.CultivationCapital = projectedCapital;
                    var cultivated = new HorizonEcologyCapacity(world, tile, field, start, config.TurnDays, operating);
                    var uncultivated = new HorizonEcologyCapacity(world, tile, natural, start, config.TurnDays, 0);
                    fieldStock = Math.Min(Math.Max(0, fieldStock), Math.Max(0, cultivated.Food));
                    naturalStock = Math.Min(Math.Max(0, naturalStock), Math.Max(0, uncultivated.Food));
                    // Claims settle against opening stock. Recovery can only
                    // improve a later turn, so a full and unworked field does
                    // not receive credit for impossible gross recharge.
                    double fieldHarvest = Math.Min(expectedClaim, fieldStock);
                    double naturalHarvest = Math.Min(expectedClaim, naturalStock);
                    recovery += Math.Max(0, fieldHarvest - naturalHarvest);
                    fieldStock = EcologyMath.ManagedStock(fieldStock - fieldHarvest,
                        cultivated.Food, cultivated.FoodRate, cultivated.ManagedFlow, 0, config.TurnDays).Stock;
                    naturalStock = EcologyMath.Stock(naturalStock - naturalHarvest,
                        uncultivated.Food, uncultivated.FoodRate, 0, config.TurnDays).Stock;
                    projectedCapital = CultivationEconomy.Decay(config, projectedCapital, operating,
                        config.TurnDays / config.DaysPerYear);
                }
                // Only the difference between maintained and abandoned
                // capital is a relocation loss. A field can be reclaimed, and
                // without current labor it would decay even if camp stayed.
                double maintained = CultivationEconomy.Decay(config, capital, operating, horizonYears);
                double abandoned = CultivationEconomy.Decay(config, capital, 0, horizonYears);
                double bridgeCapital = Math.Pow(config.GathererBridgeCeiling / config.ReferenceIntensity, 2);
                double openEffort = CultivationEconomy.AdditionalEffort(config,
                    Math.Min(abandoned, bridgeCapital), Math.Min(maintained, bridgeCapital));
                double woodedEffort = CultivationEconomy.AdditionalEffort(config,
                    Math.Max(abandoned, bridgeCapital), Math.Max(maintained, bridgeCapital));
                bool wooded = view.CurrentVegetation >= VegetationTier.Medium &&
                    (tile.Environment == EnvironmentKind.Temperate || tile.Environment == EnvironmentKind.Tropical || tile.Environment == EnvironmentKind.Cold);
                double buildFactor = !wooded ? config.Neolithic.OpenBuild :
                    view.CurrentVegetation == VegetationTier.High ? config.Neolithic.ForestBuild : config.Neolithic.WoodlandBuild;
                double rebuild = config.Neolithic.BuildWorkerYearsPerTileE *
                    (openEffort * config.Neolithic.OpenBuild + woodedEffort * buildFactor);
                values[id] = (operating <= 1e-12 ? 0 : recovery, rebuild);
            }
            // Express lost effort in turns of this camp's entire labor force.
            // Dividing by three would underprice a rebuild whose farmers must
            // compete with immediate food work after a move.
            double laborYears = Math.Max(1, camp.Population * config.TurnDays / config.DaysPerYear);
            double Quantize(double value, double cap) => Math.Round(Numbers.Clamp(value, 0, cap) * 20, MidpointRounding.AwayFromZero) / 20;
            return world.Map.Radius(camp.Tile, config.CampMovement).Where(visible.Contains).OrderBy(id => id)
                .Select(site =>
                {
                    var retained = values.Where(p => world.Map.Distance(site, p.Key) <= 1).ToArray();
                    double lost = values.Where(p => world.Map.Distance(site, p.Key) > 1).Sum(p => p.Value.rebuild);
                    return new AgriculturalSiteObservation(site, retained.Length,
                        Quantize(retained.Sum(p => p.Value.recovery) / foodNeed, 10),
                        Quantize(lost / laborYears, 10));
                }).ToArray();
        }
        private static int PredictHerdDestination(HerdObservation herd, IReadOnlyDictionary<int, TileObservation> tiles, IReadOnlyList<UnitObservation> hunters, HexMap map)
        {
            var candidates = map.Radius(herd.Tile, 1).Where(n => tiles.TryGetValue(n, out var tile) && tile.Land && tile.ElevationLevel < 10).ToArray();
            if (candidates.Length == 0) return herd.Tile;
            bool threatened = hunters.Any(h => map.Distance(herd.Tile, h.Tile) <= 1);
            if (threatened)
                return candidates.OrderByDescending(n => hunters.Min(h => map.Distance(n, h.Tile))).ThenByDescending(n => tiles[n].Freshwater).ThenByDescending(n => tiles[n].PotentialFood).ThenBy(n => n).First();
            var current = tiles[herd.Tile];
            if (current.Freshwater >= 2 && current.PotentialFood >= 2) return herd.Tile;
            return candidates.OrderByDescending(n => tiles[n].Freshwater + tiles[n].PotentialFood).ThenBy(n => n == herd.Tile ? 0 : 1).ThenBy(n => n).First();
        }
    }
    public sealed class AgentObservationBuilder
    {
        public AgentObservation Build(WorldState world, int player, PlanningIndex index = null,
            bool recommendEconomy = false, bool includeCandidateForecasts = true)
        { index = index ?? new PlanningIndex(world); return new AgentObservation(world, index.OwnCamps(player).First(), index, recommendEconomy, includeCandidateForecasts); }
        // The order-validation view (see the forValidation constructor): only what OrderRules.Validate reads.
        internal AgentObservation BuildForValidation(WorldState world, int player, PlanningIndex index)
            => new AgentObservation(world, index.OwnCamps(player).First(), index, false, false, forValidation: true);
    }
    [Serializable]
    public sealed class CandidateTrace
    {
        public string Plan, Components;
        public double Score;
        public bool Selected;
    }
    [Serializable]
    public sealed class DecisionTrace
    {
        public int Player, Turn;
        public List<CandidateTrace> Candidates = new List<CandidateTrace>();
    }
    public sealed class PolicyDecision
    {
        public List<Order> Orders = new List<Order>();
        public DecisionTrace Trace = new DecisionTrace();
    }
    public interface IAgentPolicy { PolicyDecision Decide(AgentObservation observation, Mandate mandate); }
    public static class ManagedBreedingPolicy
    {
        public static double Recommend(AgentObservation o, SettlementObservation settlement, int? campTile = null)
        {
            var herds = o.Herds.Where(h => h.OwnedDomestic && h.DomesticCamp == settlement.Id && (h.Count.Representative > 0 || h.StartingAnimals > 0)).ToArray();
            if (herds.Length == 0) return .55;
            double starting = herds.Sum(h => Math.Max(0, h.StartingAnimals));
            double loss = starting <= 0 ? 0 : herds.Sum(h => Math.Max(0, h.StartingAnimals - h.SurvivingAnimals)) / starting;
            double nutrition = herds.Min(h => h.Nutrition), management = herds.Min(h => h.ManagementFulfillment);
            double burden = settlement.Population <= 0 ? 1 : settlement.Economy.Assignments.Where(a => a.Role == WorkforceRoles.Herder).Sum(a => a.Population) / (double)settlement.Population;
            // Use the same radius-one support represented in the movement
            // observation; a depleted occupied tile alone is not a shortage
            // when neighboring pastures and springs can feed the herd.
            var coverage = o.SiteCoverage.FirstOrDefault(s => s.Tile == (campTile ?? settlement.Tile));
            var neighbors = o.Map.Radius(campTile ?? settlement.Tile, 1).Where(id => id != (campTile ?? settlement.Tile) &&
                o.Tiles.TryGetValue(id, out var t) && t.Land && t.ElevationLevel < 10).Select(id => o.Tiles[id]).ToArray();
            bool room = neighbors.Count(t => t.PotentialFood >= 2 && t.Freshwater >= 2) >= 3;
            bool adequate = coverage != null && coverage.HerdForage >= 1 && coverage.HerdWater >= 1 && room;
            bool ample = coverage != null && coverage.HerdForage >= 1.25 && coverage.HerdWater >= 1.25 && room;
            return Choose(loss, nutrition, management, burden, adequate, ample, settlement.RecentlyMoved);
        }
        internal static double Recommend(WorldState world, Camp camp, int campTile, PlanningIndex index)
        {
            // Interturn automation needs only this camp's own herd diagnostics
            // and visible radius-one support. Rebuilding a full observation
            // per camp would repeat an empire's entire visibility footprint.
            var herds = index.CampHerds(camp.Id).Where(h => h.Animals > 0 || h.StartingAnimals > 0).ToArray();
            if (herds.Length == 0) return .55;
            double starting = herds.Sum(h => Math.Max(0, h.StartingAnimals));
            double loss = starting <= 0 ? 0 : herds.Sum(h => Math.Max(0, h.StartingAnimals - h.SurvivingAnimals)) / starting;
            double nutrition = herds.Min(h => h.LastNutrition), management = herds.Min(h => h.ManagementFulfillment);
            double burden = camp.Population <= 0 ? 1 : camp.Workforce.Assignments
                .Where(a => a.Role == WorkforceRoles.Herder).Sum(a => a.Population) / (double)camp.Population;
            var visible = index.VisibleCached(camp.Player);
            int people = camp.Population + index.CampHunters(camp.Id)
                .Where(h => world.Map.Distance(campTile, h.Tile) <= world.Config.SupplyRange).Sum(h => h.Population);
            var coverage = AgentObservation.LocalCoverage(world, camp, index,
                visible, campTile, people, HerdConsumptionProfile.Owned(world, camp));
            int room = 0;
            foreach (int id in world.Map.Radius(campTile, 1).Where(id => id != campTile && visible.Contains(id)))
            {
                var tile = world.Tiles[id];
                if (!tile.TraversableLand) continue;
                var stock = index.Ecology(id);
                double nonhuman = Math.Max(0, stock.PotentialFood - stock.Food);
                double nonhumanMaximum = Math.Max(1,
                    tile.Seasons[world.Season].MaxPotentialFood - tile.Seasons[world.Season].MaxFood);
                if (Knowledge.Band(nonhuman, nonhumanMaximum, world.Config) >= 2 &&
                    Knowledge.Band(stock.Freshwater, 70, world.Config) >= 2) room++;
            }
            bool adequate = coverage.HerdForage >= 1 && coverage.HerdWater >= 1 && room >= 3;
            bool ample = coverage.HerdForage >= 1.25 && coverage.HerdWater >= 1.25 && room >= 3;
            return Choose(loss, nutrition, management, burden, adequate, ample, camp.Moves > 0 && camp.StationaryTurns == 0);
        }
        private static double Choose(double loss, double nutrition, double management, double burden,
            bool adequate, bool ample, bool recentlyMoved)
        {
            if (management >= .8 && burden <= .6 && ample && (loss >= .25 || recentlyMoved)) return .65;
            if (nutrition < .95 || management < .8 || burden > .6 || !adequate) return .45;
            return .55;
        }
    }
    public sealed class ScriptedTestPolicy : IAgentPolicy
    {
        private readonly Func<AgentObservation, List<Order>> script;
        public ScriptedTestPolicy(Func<AgentObservation, List<Order>> script) { this.script = script; }
        public PolicyDecision Decide(AgentObservation observation, Mandate mandate) => new PolicyDecision { Orders = script(observation) };
    }
    public sealed class HeuristicTribePolicy : IAgentPolicy
    {
        private sealed class Candidate
        {
            public Order Order;
            public double Score;
            public string Components;
        }
        private static double Gathering(AgentObservation o, int tile)
        {
            double score = 0;
            foreach (int n in o.Map.Radius(tile, 1))
                if (o.Tiles.TryGetValue(n, out var t) && t.Terrain != Terrain.Ocean) score += t.Food * .22 + t.Productivity * .12 + t.Condition * .04;
            return score;
        }
        private static double HerdSupport(AgentObservation o, int tile) => o.Herds.Where(h => !h.Domestic).Select(h => h.Size * .9 + Math.Max(0, 4 - o.Map.Distance(tile, h.Tile)) * .65).DefaultIfEmpty(0).Max();
        private static double FishingSupport(AgentObservation o, int tile) => o.Map.Radius(tile, 1).Where(n => o.Tiles.TryGetValue(n, out var observed) && observed.Aquatic).Select(n => o.Tiles[n].Food * .8 + o.Tiles[n].Productivity * .2 + o.Tiles[n].Condition * .1).DefaultIfEmpty(0).Max();
        private static bool Enter(AgentObservation o, int tile, bool hunter) => o.Tiles.TryGetValue(tile, out var t) && t.ElevationLevel < 10 && (t.Land || hunter && o.Watercraft && t.Terrain == Terrain.Shallows);
        private static bool Reach(AgentObservation o, int start, int target, bool hunter) => o.Map.Reachable(start, target, hunter ? o.HunterMovement : o.CampMovement, n => Enter(o, n, hunter), n => hunter && o.Tiles[n].Aquatic ? o.WaterMovementCost : 1);
        private static double Practice(AgentObservation o, Domain domain, Mandate m) => o.Experience[(int)domain] / Math.Max(1, o.Experience.Sum()) * m.Persistence;
        public PolicyDecision Decide(AgentObservation o, Mandate m)
        {
            var result = new PolicyDecision { Trace = new DecisionTrace { Player = o.Player, Turn = o.Turn } };
            if (o.LinkedPopulation <= 0) return result;
            bool knownFishingWater = o.Tiles.Values.Any(tile => tile.Aquatic && tile.Food >= 1);
            double huntPreference = m.Hunting * o.HuntingInclination + Practice(o, Domain.Hunting, m);
            double gatherPreference = m.Gathering * o.GatheringInclination + Practice(o, Domain.Gathering, m);
            double fishPreference = knownFishingWater ? m.Fishing * o.FishingInclination + Practice(o, Domain.Fishing, m) : 0;
            bool huntingFocus = huntPreference > Math.Max(gatherPreference, fishPreference);
            bool fishingFocus = fishPreference > Math.Max(huntPreference, gatherPreference);
            double need = 1 + o.DeficitTurns * .5 + (o.FoodCondition <= 1 ? .5 : 0);
            var economicCamp = o.Settlements.FirstOrDefault(c => c.Id == o.CampId &&
                (c.Agriculture || c.Husbandry || c.FishingEnabled));
            bool recallPending = economicCamp != null && o.Hunters.Any(h =>
                h.SourceCamp == economicCamp.Id && h.EconomicTransitionRecall);
            var campCandidates = new List<Candidate>();
            double current = Gathering(o, o.CampTile);
            var agricultural = o.AgriculturalSites.ToDictionary(s => s.Tile);
            agricultural.TryGetValue(o.CampTile, out var currentFields);
            double ownedAnimals = o.Herds.Where(h => h.OwnedDomestic && h.DomesticCamp == o.CampId)
                .Sum(h => (double)h.Count.Representative);
            bool retainedEconomicCapital = economicCamp != null &&
                (ownedAnimals > 0 || economicCamp.FixedHousing > 1e-9 ||
                 economicCamp.LightHousing > 1e-9 || economicCamp.IsVillage ||
                 currentFields != null && currentFields.RetainedFields > 0);
            if (o.GrowthProspects.Count > 0)
            {
                campCandidates.Add(new Candidate { Order = new Order(OrderKind.NoOp, o.CampId),
                    Score = 0, Components = "SharedCatchmentGrowth + RetainedCapital" });
                foreach (var route in o.GrowthProspects.Where(p => p.Steps > 0)
                    .GroupBy(p => p.FirstStep).OrderBy(g => g.Key))
                {
                    var best = route.Select(p => new { Prospect = p, Score = CampGrowthMobility.Score(o, p, ownedAnimals > 0) })
                        .OrderByDescending(p => p.Score).ThenBy(p => p.Prospect.Steps).ThenBy(p => p.Prospect.Tile).First();
                    campCandidates.Add(new Candidate {
                        Order = new Order(OrderKind.Move, o.CampId, destination: route.Key), Score = best.Score,
                        Components = "SharedCatchmentGrowth + VisibleDestination=" + best.Prospect.Tile +
                            " + Steps=" + best.Prospect.Steps + " + Surveyed=" + best.Prospect.KnownFraction.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) +
                            " - Travel - Rebuilding - LostHousing" });
                }
            }
            else if (retainedEconomicCapital && o.SiteCoverage.Count > 0)
            {
                // One settlement comparison for every physical mixture of fields,
                // housing, fishing access and livestock. Capabilities determine
                // which terms exist; they never select a movement policy.
                var stay = o.SiteCoverage.First(s => s.Tile == o.CampTile);
                double sustainableStayHerd = ownedAnimals > 0
                    ? Math.Min(1, Math.Min(stay.HerdForage, stay.HerdWater)) : 0;
                double absoluteStayHerd = ownedAnimals > 0
                    ? Math.Min(1, Math.Min(stay.HerdAbsolute, stay.HerdWater)) : 0;
                double sustainableStayValue = stay.HumanFood +
                    sustainableStayHerd - stay.RecurringLabor;
                double absoluteStayValue = stay.HumanFoodAfterHerd +
                    absoluteStayHerd - stay.AbsoluteRecurringLabor;
                double stayValue = Math.Max(sustainableStayValue,
                    absoluteStayValue);
                foreach (var site in o.SiteCoverage.OrderBy(s => s.Tile))
                {
                    int n = site.Tile;
                    if (!Reach(o, o.CampTile, n, false) || o.Rivals.Any(r => r.Tile == n) || OrderRules.CampSpacingBlocked(o, o.CampId, o.CampTile, n)) continue;
                    if (n == o.CampTile)
                    {
                        campCandidates.Add(new Candidate { Order = new Order(OrderKind.NoOp, o.CampId),
                            Score = 0, Components = "RetainedSettlementPortfolio + RelocationInertia" });
                        continue;
                    }
                    agricultural.TryGetValue(n, out var candidateFields);
                    double sustainableMoveHerd = ownedAnimals > 0
                        ? Math.Min(1, Math.Min(site.HerdForage, site.HerdWater)) : 0;
                    double absoluteMoveHerd = ownedAnimals > 0
                        ? Math.Min(1, Math.Min(site.HerdAbsolute, site.HerdWater)) : 0;
                    // Each site gets the same two physical alternatives. The
                    // absolute option pays both its human-food displacement and
                    // its own management work. Comparing the best portfolio on
                    // each side values only extra livestock preserved by moving,
                    // never the destination's whole herd against a herdless stay.
                    double sustainableMoveValue = site.HumanFood +
                        sustainableMoveHerd - site.RecurringLabor;
                    double absoluteMoveValue = site.HumanFoodAfterHerd +
                        absoluteMoveHerd - site.AbsoluteRecurringLabor;
                    double settlementOpportunity = Math.Max(
                        sustainableMoveValue, absoluteMoveValue) - stayValue;
                    double fixedLoss = Math.Max(0, stay.FixedShelter - site.FixedShelter);
                    double fieldLoss = currentFields == null ? 0
                        : Math.Max(0, currentFields.ManagedRecoveryCoverage -
                            (candidateFields?.ManagedRecoveryCoverage ?? 0)) +
                          (candidateFields?.LostRebuildBurden ??
                              currentFields.LostRebuildBurden);
                    // Inertia is continuity value, not a veto on survival.
                    // With no observed food support at all it contributes no
                    // retained service; actual field and shelter losses still
                    // remain priced below.
                    double relocationInertia = o.FoodCondition <= 0 ? 0 : o.Inertia;
                    double discontinuity = relocationInertia + fixedLoss +
                        fieldLoss;
                    double score = settlementOpportunity - discontinuity;
                    campCandidates.Add(new Candidate
                    {
                        Order = new Order(OrderKind.Move, o.CampId, destination: n),
                        Score = score,
                        Components = "AdditionalHumanSupport + ExtraRetainedHerd - LostFields - LostFixedHousing - RecurringLabor - RelocationInertia"
                    });
                }
            }
            else
            {
                foreach (int n in o.Map.Radius(o.CampTile, o.CampMovement).OrderBy(n => n))
                {
                    if (!Reach(o, o.CampTile, n, false) || o.Rivals.Any(r => r.Tile == n) || OrderRules.CampSpacingBlocked(o, o.CampId, o.CampTile, n)) continue;
                    double food = Gathering(o, n) * need * m.Gathering;
                    double continuity = n == o.CampTile ? Math.Max(.25, current * o.Inertia) : -(1 - m.Mobility) * .1;
                    double herdSupport = HerdSupport(o, n) * m.Hunting * (huntingFocus ? 4 : .35 + .85 * o.HuntingFieldcraft);
                    double fishingSupport = FishingSupport(o, n) * m.Fishing * (fishingFocus ? 3 : .2);
                    campCandidates.Add(new Candidate { Order = n == o.CampTile ? new Order(OrderKind.NoOp, o.CampId) : new Order(OrderKind.Move, o.CampId, destination: n), Score = food + continuity + herdSupport + fishingSupport, Components = "GatheringOpportunity + HerdSupport + FishingSupport + SurvivalNeed + RelocationInertia" });
                }
            }
            Order campChoice;
            if (recallPending)
            {
                campChoice = new Order(OrderKind.NoOp, o.CampId);
                result.Trace.Candidates.Add(new CandidateTrace { Plan = campChoice.ToString(),
                    Components = "EconomicTransitionRecall: hold the source camp while its pre-transition detachments return",
                    Score = 1, Selected = true });
            }
            else campChoice = Select(o, campCandidates, result.Trace);
            int plannedCamp = campChoice.Destination >= 0 ? campChoice.Destination : o.CampTile;
            bool huntOpportunity = o.Herds.Any(h => !h.Domestic && o.Map.Distance(o.CampTile, h.Tile) <= 2);
            bool fishingOpportunity = o.Map.Radius(o.CampTile, 2).Any(n => o.Tiles.TryGetValue(n, out var t) && t.Aquatic && t.Food >= 1);
            bool opportunity = huntingFocus || fishingFocus || huntOpportunity || fishingOpportunity;
            int assignedHunters = o.Hunters.Sum(h => h.Population);
            double hunterShare = huntingFocus ? .55 + m.Risk * .1 : fishingFocus ? .30 : huntOpportunity ? .35 + m.Risk * .15 : .25 + m.Risk * .1;
            int desiredHunters = opportunity ? Math.Max(8, (int)Math.Round(o.LinkedPopulation * hunterShare)) : 0;
            var primarySettlement = o.Settlements.FirstOrDefault(s => s.Id == o.CampId);
            int maxDispatchGatherers = o.WarfareEnabled && primarySettlement != null ? primarySettlement.FreeGatherers : o.GathererPopulation;
            int maxDispatchPop = o.WarfareEnabled && primarySettlement != null ? primarySettlement.FreePopulation : o.CampPopulation;
            int dispatchable = Math.Min(maxDispatchGatherers, maxDispatchPop - o.MinimumCamp - (huntingFocus ? 0 : 4));
            int allocation = Math.Min(8, Math.Min(Math.Max(0, desiredHunters - assignedHunters), dispatchable));
            if (!retainedEconomicCapital &&
                !(economicCamp?.FishingEnabled ?? false) &&
                (campChoice.Kind == OrderKind.NoOp || huntingFocus ||
                    fishingFocus && fishingOpportunity) &&
                allocation >= 4 && opportunity && o.DeficitTurns == 0 &&
                o.FoodCondition >= 1)
            { campChoice = new Order(OrderKind.Dispatch, o.CampId, population: allocation); result.Trace.Candidates.Add(new CandidateTrace { Plan = campChoice.ToString(), Components = "Growing population and visible subsistence opportunity; hunter share expands while preserving the camp reserve", Score = 1, Selected = true }); }
            if (o.ExpeditionsEnabled && campChoice.Kind == OrderKind.NoOp && !recallPending)
            {
                var scoutDispatch = TryBuildScoutDispatch(o, primarySettlement);
                if (scoutDispatch != null)
                {
                    campChoice = scoutDispatch;
                    result.Trace.Candidates.Add(new CandidateTrace
                    {
                        Plan = campChoice.ToString(),
                        Components = "ExpeditionScouting: dispatch bounded scout for acute " + campChoice.ScoutObjective,
                        Score = 1,
                        Selected = true
                    });
                }
            }
            HashSet<int> diplomaticCamps = null;
            HashSet<int> coercingCamps = null;
            List<(Order Order, double Score, string Components)> polityOrders = null;
            if (o.PolitiesEnabled)
            {
                foreach (var settlement in o.Settlements.OrderBy(s => s.Id))
                {
                    if (settlement.Population <= 0 || !(settlement.Agriculture || settlement.Husbandry || settlement.FishingEnabled))
                        continue;
                    bool isMoving = settlement.Id == o.CampId && campChoice.Kind == OrderKind.Move;
                    bool campRecall = settlement.Id == o.CampId
                        ? recallPending
                        : o.Hunters.Any(h => h.SourceCamp == settlement.Id && h.EconomicTransitionRecall);
                    var scored = DecidePolityOrdersInternal(o, settlement, m, isMoving || campRecall);
                    if (scored == null || scored.Count == 0) continue;
                    if (polityOrders == null) polityOrders = new List<(Order, double, string)>(4);
                    for (int i = 0; i < scored.Count; i++)
                    {
                        var item = scored[i];
                        polityOrders.Add(item);
                        if (item.Order.Kind != OrderKind.TributePosture)
                        {
                            if (diplomaticCamps == null) diplomaticCamps = new HashSet<int>();
                            diplomaticCamps.Add(settlement.Id);
                            if (item.Order.Kind == OrderKind.DemandTribute
                                || (item.Order.Kind == OrderKind.RenegotiateOrSecede && item.Order.Population == 2)
                                || (item.Order.Kind == OrderKind.AnnexOrSubjugate && item.Order.Population >= 1))
                            {
                                if (coercingCamps == null) coercingCamps = new HashSet<int>();
                                coercingCamps.Add(settlement.Id);
                            }
                        }
                    }
                }
            }
            HashSet<int> raidingCamps = null;
            if (o.ColonizationEnabled && campChoice.Kind == OrderKind.NoOp && !recallPending && primarySettlement != null
                && (coercingCamps == null || !coercingCamps.Contains(primarySettlement.Id)))
            {
                double primThreat = o.WarfareEnabled ? ComputeThreatScore(o, primarySettlement) : 0.0;
                var colonyOrder = TryBuildColonyOrder(o, primarySettlement, primThreat, out double colonyScore, out string colonyComponents);
                if (colonyOrder != null)
                {
                    campChoice = colonyOrder;
                    result.Trace.Candidates.Add(new CandidateTrace
                    {
                        Plan = campChoice.ToString(),
                        Components = colonyComponents,
                        Score = colonyScore,
                        Selected = true
                    });
                }
            }
            if (o.WarfareEnabled && campChoice.Kind == OrderKind.NoOp && !recallPending && primarySettlement != null
                && (diplomaticCamps == null || !diplomaticCamps.Contains(primarySettlement.Id)))
            {
                var raidOrder = TryBuildRaidOrder(o, primarySettlement, out double raidScore, out string raidComponents);
                if (raidOrder != null)
                {
                    campChoice = raidOrder;
                    raidingCamps = new HashSet<int> { primarySettlement.Id };
                    result.Trace.Candidates.Add(new CandidateTrace
                    {
                        Plan = campChoice.ToString(),
                        Components = raidComponents,
                        Score = raidScore,
                        Selected = true
                    });
                }
            }
            // AI economic preparation is a distinct pass, even when its camp
            // movement is the submitted action. The persisted automation-Off
            // setting remains authoritative for player-issued movement.
            if (economicCamp != null) campChoice.RequestAutomaticEconomy = true;
            result.Orders.Add(campChoice);
            HashSet<int> secondaryActed = null;
            if (o.ExpeditionsEnabled && o.Settlements.Count > 1)
            {
                foreach (var secondary in o.Settlements.Where(s => s.Id != o.CampId && s.Population > 0).OrderBy(s => s.Id))
                {
                    bool secRecall = o.Hunters.Any(h => h.SourceCamp == secondary.Id && h.EconomicTransitionRecall);
                    if (secRecall) continue;
                    var secDispatch = TryBuildScoutDispatch(o, secondary);
                    if (secDispatch == null) continue;
                    if (secondary.Agriculture || secondary.Husbandry || secondary.FishingEnabled)
                        secDispatch.RequestAutomaticEconomy = true;
                    result.Orders.Add(secDispatch);
                    if (secondaryActed == null) secondaryActed = new HashSet<int>();
                    secondaryActed.Add(secondary.Id);
                    result.Trace.Candidates.Add(new CandidateTrace
                    {
                        Plan = secDispatch.ToString(),
                        Components = "ExpeditionScouting: dispatch bounded scout for acute " + secDispatch.ScoutObjective,
                        Score = 1,
                        Selected = true
                    });
                }
            }
            if (o.ColonizationEnabled && o.Settlements.Count > 1)
            {
                foreach (var secondary in o.Settlements.Where(s => s.Id != o.CampId && s.Population > 0).OrderBy(s => s.Id))
                {
                    if (secondaryActed != null && secondaryActed.Contains(secondary.Id)) continue;
                    if (coercingCamps != null && coercingCamps.Contains(secondary.Id)) continue;
                    bool secRecall = o.Hunters.Any(h => h.SourceCamp == secondary.Id && h.EconomicTransitionRecall);
                    if (secRecall) continue;
                    double secThreat = o.WarfareEnabled ? ComputeThreatScore(o, secondary) : 0.0;
                    var secColony = TryBuildColonyOrder(o, secondary, secThreat, out double secColonyScore, out string secColonyComponents);
                    if (secColony == null) continue;
                    if (secondary.Agriculture || secondary.Husbandry || secondary.FishingEnabled)
                        secColony.RequestAutomaticEconomy = true;
                    result.Orders.Add(secColony);
                    if (secondaryActed == null) secondaryActed = new HashSet<int>();
                    secondaryActed.Add(secondary.Id);
                    result.Trace.Candidates.Add(new CandidateTrace
                    {
                        Plan = secColony.ToString(),
                        Components = secColonyComponents,
                        Score = secColonyScore,
                        Selected = true
                    });
                }
            }
            if (o.WarfareEnabled && o.Settlements.Count > 1)
            {
                foreach (var secondary in o.Settlements.Where(s => s.Id != o.CampId && s.Population > 0).OrderBy(s => s.Id))
                {
                    if (secondaryActed != null && secondaryActed.Contains(secondary.Id)) continue;
                    if (diplomaticCamps != null && diplomaticCamps.Contains(secondary.Id)) continue;
                    bool secRecall = o.Hunters.Any(h => h.SourceCamp == secondary.Id && h.EconomicTransitionRecall);
                    if (secRecall) continue;
                    var secRaid = TryBuildRaidOrder(o, secondary, out double secRaidScore, out string secRaidComponents);
                    if (secRaid == null) continue;
                    if (secondary.Agriculture || secondary.Husbandry || secondary.FishingEnabled)
                        secRaid.RequestAutomaticEconomy = true;
                    result.Orders.Add(secRaid);
                    if (raidingCamps == null) raidingCamps = new HashSet<int>();
                    raidingCamps.Add(secondary.Id);
                    result.Trace.Candidates.Add(new CandidateTrace
                    {
                        Plan = secRaid.ToString(),
                        Components = secRaidComponents,
                        Score = secRaidScore,
                        Selected = true
                    });
                }
            }
            if (polityOrders != null)
            {
                for (int i = 0; i < polityOrders.Count; i++)
                {
                    var item = polityOrders[i];
                    result.Orders.Add(item.Order);
                    result.Trace.Candidates.Add(new CandidateTrace
                    {
                        Plan = item.Order.ToString(),
                        Components = item.Components,
                        Score = item.Score,
                        Selected = true
                    });
                }
            }
            if (o.CivicGovernanceEnabled)
            {
                foreach (var settlement in o.Settlements.OrderBy(s => s.Id))
                {
                    if (settlement.Population <= 0) continue;
                    if (settlement.CivicPolicyOptions.Length > 0)
                    {
                        var best = settlement.CivicPolicyOptions.OrderByDescending(p => p.Score)
                            .ThenBy(p => p.Focus).ThenBy(p => p.Immigration).First();
                        void Choose(OrderKind kind, int value)
                        {
                            var order = new Order(kind, settlement.Id, target: value);
                            if (OrderRules.Validate(o, order) != null) return;
                            result.Orders.Add(order);
                            result.Trace.Candidates.Add(new CandidateTrace { Plan = order.ToString(), Selected = true,
                                Score = best.Score, Components = "Civic local welfare comparison: equality, service mortality, steward/upkeep costs and admission capacity" });
                        }
                        if (best.Focus != settlement.CivicFocus) Choose(OrderKind.CivicFocus, (int)best.Focus);
                        if (best.Immigration != settlement.ImmigrationPolicy) Choose(OrderKind.ImmigrationPolicy, (int)best.Immigration);
                        continue;
                    }
                    var desired = DesiredImmigrationPolicy(settlement);
                    if (desired == settlement.ImmigrationPolicy) continue;
                    var immOrder = new Order(OrderKind.ImmigrationPolicy, settlement.Id, target: (int)desired);
                    if (OrderRules.Validate(o, immOrder) == null)
                    {
                        result.Orders.Add(immOrder);
                        result.Trace.Candidates.Add(new CandidateTrace
                        {
                            Plan = immOrder.ToString(),
                            Components = "CivicGovernance: adjust ImmigrationPolicy from local stratification, crowding mortality and nutrition",
                            Score = 1,
                            Selected = true
                        });
                    }
                }
            }
            if (o.WarfareEnabled)
            {
                foreach (var settlement in o.Settlements.OrderBy(s => s.Id))
                {
                    if (settlement.Population <= 0) continue;
                    double threatScore = ComputeThreatScore(o, settlement);
                    bool preparingRaid = (raidingCamps != null && raidingCamps.Contains(settlement.Id))
                        || (coercingCamps != null && coercingCamps.Contains(settlement.Id));
                    var desiredPosture = DesiredSecurityPosture(o, settlement, threatScore, preparingRaid, settlement.Id == o.CampId && o.DeficitTurns > 0);
                    if (desiredPosture != settlement.SecurityPosture)
                    {
                        var postureOrder = new Order(OrderKind.SecurityPosture, settlement.Id, target: (int)desiredPosture);
                        if (OrderRules.Validate(o, postureOrder) == null)
                        {
                            result.Orders.Add(postureOrder);
                            result.Trace.Candidates.Add(new CandidateTrace
                            {
                                Plan = postureOrder.ToString(),
                                Components = "WarfareEconomy: adjust SecurityPosture from nutrition, raid exposure, fortifications and dated neighbor threat",
                                Score = threatScore,
                                Selected = true
                            });
                        }
                    }
                    var desiredFocus = DesiredMartialFocus(settlement, threatScore);
                    if (desiredFocus != settlement.MartialFocus)
                    {
                        var focusOrder = new Order(OrderKind.MartialFocus, settlement.Id, target: (int)desiredFocus);
                        if (OrderRules.Validate(o, focusOrder) == null)
                        {
                            result.Orders.Add(focusOrder);
                            result.Trace.Candidates.Add(new CandidateTrace
                            {
                                Plan = focusOrder.ToString(),
                                Components = "WarfareEconomy: adjust MartialFocus from dated frontier threat, trade volume and current martial ethos",
                                Score = threatScore,
                                Selected = true
                            });
                        }
                    }
                }
            }
            if (o.ColonizationEnabled)
            {
                foreach (var settlement in o.Settlements.OrderBy(s => s.Id))
                {
                    if (!settlement.IsVillage || settlement.Population < 1200) continue;
                    double threatScore = o.WarfareEnabled ? ComputeThreatScore(o, settlement) : 0.0;
                    var desiredFission = (settlement.CrowdingMortalityRate >= 0.060 || (settlement.CivicStratification <= -0.25 && settlement.Population >= 1600)) && threatScore < 0.55
                        ? FissionPolicy.Encourage
                        : (settlement.CivicStratification >= 0.30 && settlement.CrowdingMortalityRate < 0.035)
                            ? FissionPolicy.Discourage
                            : FissionPolicy.Neutral;
                    if (desiredFission == settlement.FissionPolicy) continue;
                    var fissionOrder = new Order(OrderKind.FissionPolicy, settlement.Id, target: (int)desiredFission);
                    if (OrderRules.Validate(o, fissionOrder) == null)
                    {
                        result.Orders.Add(fissionOrder);
                        result.Trace.Candidates.Add(new CandidateTrace
                        {
                            Plan = fissionOrder.ToString(),
                            Components = "Colonization: steer FissionPolicy from stratification, crowding mortality and acute threat",
                            Score = 1,
                            Selected = true
                        });
                    }
                }
            }
            var observedHunters = o.Hunters.Concat(o.ForeignHunters).ToArray();
            var wildHerds = o.Herds.Where(h => !h.Domestic).OrderByDescending(h => h.Size).ThenBy(h => o.Map.Distance(o.CampTile, h.Tile)).ThenBy(h => h.Id).ToArray();
            int preferredHerd = wildHerds.Select(h => h.Id).DefaultIfEmpty(-1).First();
            int hunterIndex = 0;
            foreach (var hunter in o.Hunters)
            {
                if (hunter.EconomicTransitionRecall)
                {
                    var source = o.Settlements.FirstOrDefault(c => c.Id == hunter.SourceCamp);
                    Order recall;
                    if (source != null && hunter.Tile == source.Tile)
                        recall = new Order(OrderKind.Reintegrate, hunter.Id, source.Id);
                    else if (source != null && hunter.EconomicTransitionWaypoint >= 0 &&
                        Reach(o, hunter.Tile, hunter.EconomicTransitionWaypoint, true))
                    {
                        recall = new Order(OrderKind.Move, hunter.Id,
                            destination: hunter.EconomicTransitionWaypoint);
                    }
                    else recall = new Order(OrderKind.NoOp, hunter.Id);
                    result.Trace.Candidates.Add(new CandidateTrace { Plan = recall.ToString(),
                        Components = "EconomicTransitionRecall: return the pre-transition detachment to its source camp",
                        Score = 1, Selected = true });
                    result.Orders.Add(recall);
                    continue;
                }
                if (o.ExpeditionsEnabled && hunter.ScoutObjective != ScoutObjective.None)
                {
                    var scoutOrder = DecideScoutOrder(o, hunter, plannedCamp, result.Trace);
                    result.Orders.Add(scoutOrder);
                    continue;
                }
                int distributedHerd = wildHerds.Length == 0 ? -1 : wildHerds[hunterIndex++ % wildHerds.Length].Id;
                double logisticsUrgency = !hunter.InSupply ? hunter.Provisions <= 1 || hunter.DeficitTurns > 0 ? 4 : hunter.Provisions >= 3 ? 2.5 : .8 : 0;
                var candidates = new List<Candidate> { new Candidate { Order = new Order(OrderKind.NoOp, hunter.Id), Score = -.5, Components = "Wait" } };
                foreach (var herd in o.Herds.Where(h => !h.Domestic))
                {
                    // Hunters choose positions, not a separate attack order. Sharing a post-movement tile with wild prey triggers hunting automatically.
                    // Score every visible one-step herd destination so multiple groups can cover a migration rather than betting on one opaque prediction.
                    bool threatened = observedHunters.Any(h => o.Map.Distance(h.Tile, herd.Tile) <= 1);
                    int maximumEscape = threatened ? o.Map.Radius(herd.Tile, 1).Where(n => Enter(o, n, false)).Max(n => observedHunters.Min(h => o.Map.Distance(h.Tile, n))) : 0;
                    foreach (int target in o.Map.Radius(herd.Tile, 1).Where(n => Enter(o, n, false)).OrderBy(n => n))
                    {
                        if (!Reach(o, hunter.Tile, target, true)) continue;
                        double likely = threatened ? observedHunters.Min(h => o.Map.Distance(h.Tile, target)) == maximumEscape ? 2 + o.Tiles[target].Freshwater * .3 + o.Tiles[target].PotentialFood * .05 - target * 1e-6 : 0 : (target == herd.Tile ? .55 : .05) + o.Tiles[target].Freshwater * .035 + o.Tiles[target].PotentialFood * .025;
                        if (o.LikelyHerdDestinations.TryGetValue(herd.Id, out int tracked) && tracked == target) likely += .8 + 1.2 * o.HuntingFieldcraft;
                        var pursuit = target == hunter.Tile ? new Order(OrderKind.NoOp, hunter.Id) : new Order(OrderKind.Move, hunter.Id, destination: target);
                        double concentration = assignedHunters > o.SustainableHuntPopulation ? herd.Id == preferredHerd ? 2.5 : 0 : huntingFocus && wildHerds.Length > 1 && herd.Id == distributedHerd ? 2.5 : 0;
                        double huntingPreference = huntingFocus ? 1.6 : fishingFocus ? .15 : 1;
                        candidates.Add(new Candidate { Order = pursuit, Score = (2.3 + herd.Size * .35 + likely + concentration) * m.Hunting * huntingPreference + Practice(o, Domain.Hunting, m) - o.Map.Distance(hunter.Tile, target) * .15 - need * (1 - m.Risk) * .25, Components = "HuntOpportunity + MigrationCoverage + GroupConcentration + SpecializationContinuity - TravelCost - PopulationRisk" });
                    }
                }
                if (!huntingFocus)
                    foreach (int shore in o.Map.Radius(hunter.Tile, o.HunterMovement).OrderBy(n => n))
                    {
                        if (!Reach(o, hunter.Tile, shore, true)) continue;
                        foreach (int fish in o.Map.Radius(shore, 1))
                            if (o.Tiles.TryGetValue(fish, out var tile) && tile.Aquatic)
                                candidates.Add(new Candidate { Order = new Order(OrderKind.Fish, hunter.Id, fish, shore), Score = (tile.Food * .8 + tile.Productivity * .15) * m.Fishing * need * (fishingFocus ? 5 : 1) + Practice(o, Domain.Fishing, m) - o.Map.Distance(hunter.Tile, shore) * .12, Components = "FishingOpportunity + SurvivalNeed + SpecializationContinuity - TravelCost" });
                    }
                if (hunter.Tile == o.CampTile && plannedCamp == o.CampTile)
                    candidates.Add(new Candidate { Order = new Order(OrderKind.Reintegrate, hunter.Id, o.CampId), Score = o.DeficitTurns > 0 ? 3.3 : huntingFocus ? -1 : 1.4, Components = "ReintegrationValue + PopulationRisk" });
                foreach (int n in o.Map.Radius(hunter.Tile, o.HunterMovement).OrderBy(n => n))
                {
                    if (n == hunter.Tile || !Reach(o, hunter.Tile, n, true)) continue;
                    double returnValue = o.Map.Distance(hunter.Tile, plannedCamp) - o.Map.Distance(n, plannedCamp);
                    int unknown = o.Map.Radius(n, 2).Count(t => !o.Tiles.ContainsKey(t));
                    bool nomadicScouting = huntingFocus && wildHerds.Length == 0 && (hunter.InSupply || hunter.Provisions >= 2);
                    double returnWeight = nomadicScouting ? .1 : .5 + logisticsUrgency;
                    double explorationWeight = nomadicScouting ? .18 : .035;
                    double waterSearch = fishingFocus ? FishingSupport(o, n) * 1.5 : 0;
                    candidates.Add(new Candidate { Order = new Order(OrderKind.Move, hunter.Id, destination: n), Score = returnValue * returnWeight + unknown * explorationWeight * m.Exploration + waterSearch - need * .15, Components = "SupplyReturn + ReintegrationValue + ExplorationValue + FishingSupport - SurvivalNeed" });
                }
                result.Orders.Add(Select(o, candidates, result.Trace));
            }
            return result;
        }
        private static ImmigrationPolicy DesiredImmigrationPolicy(SettlementObservation s)
        {
            if (s.CivicStratification <= -0.35 && s.CrowdingMortalityRate < 0.025 && s.Nutrition >= 0.90)
                return ImmigrationPolicy.Open;
            if (s.CivicStratification >= 0.45 && s.CrowdingMortalityRate >= 0.035)
                return ImmigrationPolicy.Restricted;
            if (s.ImmigrationPolicy == ImmigrationPolicy.Open &&
                s.CivicStratification <= -0.20 && s.CrowdingMortalityRate < 0.030 && s.Nutrition >= 0.85)
                return ImmigrationPolicy.Open;
            if (s.ImmigrationPolicy == ImmigrationPolicy.Restricted &&
                s.CivicStratification >= 0.30 && s.CrowdingMortalityRate >= 0.025)
                return ImmigrationPolicy.Restricted;
            return ImmigrationPolicy.Neutral;
        }
        private static int EstimateOwnMilitaryBand(SettlementObservation s)
            => EstimatePolityOwnMilitaryBand(s);
        private static double ComputeThreatScore(AgentObservation o, SettlementObservation s)
        {
            if (o == null || s == null || s.Population <= 0) return 0;
            double raidExp = Numbers.Clamp(s.RecentRaidExposure, 0, 1);
            double neighborThreat = 0;
            if (o.KnownSettlements != null && o.KnownSettlements.Count > 0)
            {
                int ownMil = EstimateOwnMilitaryBand(s);
                HashSet<int> raidable = s.RaidTargetCamps != null && s.RaidTargetCamps.Length > 0
                    ? new HashSet<int>(s.RaidTargetCamps) : null;
                for (int i = 0; i < o.KnownSettlements.Count; i++)
                {
                    var k = o.KnownSettlements[i];
                    if (k == null || k.Moved || k.Tile < 0 || k.Owner == o.Player || k.Camp == s.Id) continue;
                    if (o.PolitiesEnabled)
                    {
                        if (k.Camp == s.OverlordCamp) continue;
                        if (s.ConfederacyMembers != null && Array.IndexOf(s.ConfederacyMembers, k.Camp) >= 0) continue;
                        bool friendlySub = false;
                        if (s.Subordinates != null)
                        {
                            for (int si = 0; si < s.Subordinates.Length; si++)
                            {
                                var sub = s.Subordinates[si];
                                if (sub != null && sub.Camp == k.Camp)
                                {
                                    friendlySub = !(sub.Kind == PactKind.CoercedVassal && sub.LoyaltyBand <= 1);
                                    break;
                                }
                            }
                        }
                        if (friendlySub) continue;
                    }
                    int d = o.Map.Distance(s.Tile, k.Tile);
                    bool inReach = (raidable != null && raidable.Contains(k.Camp)) || d <= 6 || k.RiverCorridor || k.SailingCorridor;
                    if (!inReach) continue;
                    double predatorWeight = (Numbers.Clamp(k.PredatorBand, 0, 3) / 3.0) * 0.65;
                    double strongerPerBand = o.PolitiesEnabled && k.PredatorBand == 0 ? 0.10 : 0.25;
                    double strongerWeight = k.MilitaryBand > ownMil ? strongerPerBand * (k.MilitaryBand - ownMil) : 0.0;
                    double copperWeight = k.CopperArmingBand >= 2 && s.CopperWeapons < 1.0 ? 0.15 : 0.0;
                    double prox = (k.RiverCorridor || k.SailingCorridor)
                        ? Math.Exp(-d * 0.50 / 6.0)
                        : Math.Exp(-d / 5.5);
                    neighborThreat += (predatorWeight + strongerWeight + copperWeight) * prox;
                }
            }
            return Numbers.Clamp(0.95 * raidExp + 0.55 * Numbers.Clamp(neighborThreat, 0, 1.5), 0, 1.5);
        }
        private static SecurityPosture DesiredSecurityPosture(AgentObservation o, SettlementObservation s, double threatScore, bool preparingRaid, bool observationDeficit)
        {
            if (s.Nutrition < 0.85 - 1e-9 || s.CampDeficitTurns > 0 || observationDeficit)
                return SecurityPosture.Normal;
            if (o != null && o.GovernanceEnabled
                && s.OverlordCamp < 0
                && s.CivicMartialEthos >= 0.20
                && (s.RecentShockSeverity >= 0.30 || s.PolityLegitimacy < 0.45)
                && ((s.Subordinates != null && s.Subordinates.Length > 0) || s.ConfederacyId > 0))
            {
                if (s.RecentShockSeverity >= 0.50 || s.PolityLegitimacy < 0.30 || threatScore >= 0.55)
                    return SecurityPosture.MartialAusterity;
                return SecurityPosture.Alert;
            }
            if (s.RecentRaidExposure >= 0.45 && s.FortificationCoverage < 0.50 && threatScore >= 0.80)
                return SecurityPosture.MartialAusterity;
            if (threatScore >= 0.35 || preparingRaid)
                return SecurityPosture.Alert;
            return SecurityPosture.Normal;
        }
        private static MartialFocus DesiredMartialFocus(SettlementObservation s, double threatScore)
        {
            int tradeCount = s.OwnTrades != null ? s.OwnTrades.Length : 0;
            bool peacefulTrade = tradeCount >= 2 || (tradeCount >= 1 && s.RecentRaidExposure < 0.05 && s.PredatorReputation < 0.15);
            if (peacefulTrade && threatScore < 0.22 && s.CivicMartialEthos > 0.05)
                return MartialFocus.Conciliatory;
            if (threatScore >= 0.55 && s.CivicMartialEthos < 0.25)
                return MartialFocus.Martial;
            if (s.MartialFocus == MartialFocus.Conciliatory && threatScore < 0.20 && tradeCount >= 1 && s.CivicMartialEthos > -0.35)
                return MartialFocus.Conciliatory;
            return MartialFocus.Auto;
        }
        private static Order TryBuildColonyOrder(AgentObservation o, SettlementObservation s, double threatScore, out double bestScore, out string components)
        {
            bestScore = double.NegativeInfinity;
            components = null;
            if (!o.ColonizationEnabled || s == null || !s.IsVillage || s.OverlordCamp >= 0)
                return null;
            if (s.Nutrition < 0.95 - 1e-9 || s.CampDeficitTurns > 0 || (s.Id == o.CampId && o.DeficitTurns > 0))
                return null;
            if (o.Days < s.ColonyCooldownUntilDays - 1e-9)
                return null;
            if (s.ColonyTargets == null || s.ColonyTargets.Length == 0)
                return null;

            double p = Numbers.Clamp(s.CivicStratification, -1.0, 1.0);
            double copperStock = s.CopperOre + s.CopperIngots + s.CopperTools + s.CopperWeapons;
            double copperNeed = copperStock < 20.0 ? 1.0 : 0.35;
            double crowdingTerm = Numbers.Clamp(s.CrowdingMortalityRate * 4.0, 0.0, 0.25)
                + (s.FissionPolicy == FissionPolicy.Encourage ? 0.10 : 0.0);
            double scaleTerm = Numbers.Clamp((s.Population - 1100.0) / 2000.0, 0.0, 0.22);
            double overextPenalty = 0.25 * Math.Max(0.0, s.OverextensionRatio - 0.60);
            double threatPenalty = 0.15 * Numbers.Clamp(threatScore, 0.0, 1.0);
            int existingPeers = (s.Subordinates != null ? s.Subordinates.Length : 0)
                + (s.ConfederacyMembers != null && s.ConfederacyMembers.Length > 1 ? s.ConfederacyMembers.Length - 1 : 0);
            double peerPenalty = 0.12 * Math.Max(0, existingPeers - 1);
            int integratedCount = s.IntegratedSubordinates != null ? s.IntegratedSubordinates.Length : 0;

            Order bestOrder = null;
            ColonySiteTarget bestSite = null;
            ColonyCharter bestCharter = ColonyCharter.AutonomousClient;
            for (int i = 0; i < s.ColonyTargets.Length; i++)
            {
                var ct = s.ColonyTargets[i];
                if (ct == null || ct.AllowedCharterMask == 0) continue;
                bool canAuto = (ct.AllowedCharterMask & (1 << (int)ColonyCharter.AutonomousClient)) != 0;
                bool canCore = (ct.AllowedCharterMask & (1 << (int)ColonyCharter.IntegratedCore)) != 0;
                if (!canAuto && !canCore) continue;

                double copperTerm = ct.Kind == ColonySiteKind.Copper ? 0.35 * copperNeed * (ct.CopperBand / 4.0) : 0.0;
                double corridorTerm = (ct.Kind == ColonySiteKind.River || ct.RiverCorridor) ? 0.14
                    : (ct.Kind == ColonySiteKind.Coastal || ct.SailingCorridor) ? 0.12 : 0.0;
                double coreBonus = (canCore && s.ConfederacyId == 0 && s.OverextensionRatio < 0.65 && integratedCount < 3) ? 0.10 : 0.0;
                double score = 0.55 * ct.Quality + copperTerm + corridorTerm + crowdingTerm + scaleTerm + coreBonus
                    - 0.025 * Math.Max(0.0, ct.EffectiveDistance) - overextPenalty - threatPenalty - peerPenalty;
                if (score < 0.75) continue;

                var charter = canCore && (!canAuto || p >= 0.05 || (s.ConfederacyId == 0 && s.OverextensionRatio < 0.65 && integratedCount < 4))
                    ? ColonyCharter.IntegratedCore
                    : ColonyCharter.AutonomousClient;
                var candidate = new Order(OrderKind.FoundColony, s.Id, target: ct.Tile, destination: -1, population: (int)charter);
                if (OrderRules.Validate(o, candidate) != null) continue;
                if (bestOrder == null || score > bestScore || (score == bestScore && ct.Tile < bestSite.Tile))
                {
                    bestOrder = candidate;
                    bestSite = ct;
                    bestCharter = charter;
                    bestScore = score;
                }
            }
            if (bestOrder == null) return null;
            components = "Colonization: FoundColony(" + bestSite.Kind + ", " + bestCharter + ", dEff=" + bestSite.EffectiveDistance.ToString("0.0") + ")";
            return bestOrder;
        }
        private static Order TryBuildRaidOrder(AgentObservation o, SettlementObservation s, out double bestUtility, out string components)
        {
            bestUtility = double.NegativeInfinity;
            components = null;
            if (!o.WarfareEnabled || s == null || s.RaidTargetCamps == null || s.RaidTargetCamps.Length == 0)
                return null;
            if (s.Population < 30 || s.FreePopulation < 24 || s.FreePopulation < o.MinimumCamp)
                return null;
            if (s.CampFoodReserveTurns < 1.0 - 1e-9 || s.Nutrition < 0.90 - 1e-9 || s.CampDeficitTurns > 0 || (s.Id == o.CampId && o.DeficitTurns > 0))
                return null;
            if (o.KnownSettlements == null || o.KnownSettlements.Count == 0)
                return null;

            double m = Numbers.Clamp(s.CivicMartialEthos, -1, 1);
            double p = Numbers.Clamp(s.CivicStratification, -1, 1);
            int rA = Math.Max(0, s.RetinuePopulation);
            int freeAvail = Math.Max(0, s.FreePopulation - rA);
            double postureBonus = s.SecurityPosture == SecurityPosture.Alert ? 0.05
                : s.SecurityPosture == SecurityPosture.MartialAusterity ? 0.10 : 0.0;
            double mShare = Numbers.Clamp(0.18 + 0.08 * Math.Max(0, -p) + 0.10 * m + postureBonus, 0.08, 0.38);
            int lA = (int)Math.Floor(freeAvail * mShare);
            if (lA <= 0 && rA == 0) lA = Math.Min(freeAvail, Math.Max(1, freeAvail / 5));

            double covWepR = rA > 0 ? Numbers.Clamp(s.CopperWeapons / Math.Max(1.0, (double)rA), 0, 1) : 0;
            double mWepR = 1.0 + (0.85 + 0.25 * Numbers.Clamp(s.CopperMastery, 0, 1)) * covWepR;
            double remWep = Math.Max(0, s.CopperWeapons - rA);
            double covWepL = lA > 0 ? Numbers.Clamp(remWep / Math.Max(1.0, (double)lA), 0, 1) : 0;
            double mWepL = 1.0 + 0.40 * covWepL;
            double mPR = 1.0 + 0.15 * Math.Max(0, p);
            double mOff = 1.0 + 0.28 * m;
            double ownBaseOffPower = (rA * 3.2 * mWepR * mPR + lA * mWepL) * mOff;
            if (!(ownBaseOffPower > 1e-6)) return null;

            double fixedShare = s.FixedHousing > 0 ? Numbers.Clamp((s.FixedHousing * 4.0) / Math.Max(1.0, (double)s.Population), 0, 1) : 0;
            double infraBonus = (s.KilnCapacity > 1e-6 ? 0.15 : 0.0)
                              + (s.SmelterCapacity > 1e-6 ? 0.15 : 0.0)
                              + (s.IsVillage ? 0.20 : 0.0);
            double tradeShare = s.OwnTrades != null ? Numbers.Clamp(s.OwnTrades.Length / 4.0, 0, 1) * 0.25 : 0;
            double ownSunkExposure = Numbers.Clamp(0.45 * fixedShare + infraBonus + tradeShare, 0, 1);

            HashSet<int> tradePartners = null;
            if (s.OwnTrades != null && s.OwnTrades.Length > 0)
            {
                tradePartners = new HashSet<int>();
                for (int i = 0; i < s.OwnTrades.Length; i++)
                {
                    var tr = s.OwnTrades[i];
                    if (tr == null) continue;
                    int other = tr.Requester == s.Id ? tr.Responder : tr.Requester;
                    if (other != s.Id) tradePartners.Add(other);
                }
            }

            Dictionary<int, double> kinAffinityByPlayer = null;
            if (o.KinRelations != null && o.KinRelations.Count > 0)
            {
                kinAffinityByPlayer = new Dictionary<int, double>();
                for (int i = 0; i < o.KinRelations.Count; i++)
                {
                    var kr = o.KinRelations[i];
                    if (kr == null) continue;
                    kinAffinityByPlayer.TryGetValue(kr.Player, out double prior);
                    if (kr.Affinity > prior) kinAffinityByPlayer[kr.Player] = kr.Affinity;
                }
            }

            var contactsByCamp = new Dictionary<int, SettlementContactObservation>(o.KnownSettlements.Count);
            for (int i = 0; i < o.KnownSettlements.Count; i++)
            {
                var kc = o.KnownSettlements[i];
                if (kc != null && !contactsByCamp.ContainsKey(kc.Camp))
                    contactsByCamp[kc.Camp] = kc;
            }

            HashSet<int> polityNonTargets = null;
            if (o.PolitiesEnabled)
            {
                polityNonTargets = new HashSet<int>();
                if (s.OverlordCamp >= 0) polityNonTargets.Add(s.OverlordCamp);
                if (s.ConfederacyMembers != null)
                    for (int i = 0; i < s.ConfederacyMembers.Length; i++) polityNonTargets.Add(s.ConfederacyMembers[i]);
                if (s.Subordinates != null)
                    for (int i = 0; i < s.Subordinates.Length; i++)
                        if (s.Subordinates[i] != null) polityNonTargets.Add(s.Subordinates[i].Camp);
                if (s.ActiveTruceCamps != null)
                    for (int i = 0; i < s.ActiveTruceCamps.Length; i++) polityNonTargets.Add(s.ActiveTruceCamps[i]);
            }

            int bestTarget = -1;
            uint bestHash = uint.MaxValue;
            double bestRatio = 0;
            double minRatio = 1.65 - 0.45 * m;

            for (int i = 0; i < s.RaidTargetCamps.Length; i++)
            {
                int targetCampId = s.RaidTargetCamps[i];
                if (polityNonTargets != null && polityNonTargets.Contains(targetCampId)) continue;
                if (!contactsByCamp.TryGetValue(targetCampId, out var k)) continue;
                if (k.Moved || k.Tile < 0 || k.Owner == o.Player || k.Camp == s.Id) continue;

                // Trade-partner restraint: preserve active trade corridors unless heavily warlike and predatory.
                if (tradePartners != null && tradePartners.Contains(targetCampId)
                    && !(m > 0.50 && s.PredatorReputation > 0.40))
                    continue;

                int hexDist = o.Map.Distance(s.Tile, k.Tile);
                double dEst = k.SailingCorridor ? hexDist * 0.50
                    : k.RiverCorridor ? hexDist * 0.55
                    : hexDist * 1.10;
                double projEst = Math.Exp(-dEst / 5.5);
                double projOffEst = ownBaseOffPower * projEst;

                double targetDefEst = EstimateContactBaseDefense(k);
                if (o.PolitiesEnabled)
                {
                    targetDefEst *= 1.0 + 0.25 * Math.Max(0, k.ObservedConfederacySizeBand);
                    if (k.ObservedOverlordCamp > 0)
                        targetDefEst += EstimatePatronDeterrence(k.ObservedOverlordCamp, targetDefEst, contactsByCamp);
                }
                double rEst = projOffEst / Math.Max(1.0, targetDefEst);

                bool retaliation = k.PredatorBand >= 2 && s.RecentRaidExposure > 0.30;
                // Pacifistic restraint: skip aggressive raiding when M < -0.35; retaliate only with overwhelming edge.
                if (m < -0.35 && (!retaliation || rEst < 2.1))
                    continue;
                double pacifistReluctance = !retaliation && m < -0.10
                    ? Numbers.Clamp((-0.10 - m) / 0.25, 0.0, 1.0)
                    : 0.0;
                double effectiveMinRatio = minRatio + 0.35 * pacifistReluctance;
                if (rEst < effectiveMinRatio)
                    continue;

                double wealthAppeal = k.WealthBand == 1 ? 0.50
                    : k.WealthBand == 2 ? 0.85
                    : k.WealthBand == 3 ? 1.25
                    : k.WealthBand >= 4 ? 1.65 : 0.55;
                double sizeAppeal = k.SizeBand == 1 ? 0.85
                    : k.SizeBand == 2 ? 1.05
                    : k.SizeBand == 3 ? 1.25
                    : k.SizeBand == 4 ? 1.40
                    : k.SizeBand == 5 ? 1.55
                    : k.SizeBand == 6 ? 1.70
                    : k.SizeBand >= 7 ? 1.85 : 0.90;
                double lootAppeal = wealthAppeal * sizeAppeal * (k.RiverCorridor || k.SailingCorridor ? 1.20 : 1.0);
                double copperWeight = k.CopperArmingBand >= 2 ? 1.45
                    : k.CopperArmingBand == 1 ? 1.20 : 1.00;
                double fortWeight = k.FortificationBand >= 2 ? 2.70
                    : k.FortificationBand == 1 ? 1.60 : 1.00;
                double casualtyRisk = 0.35 * fortWeight * copperWeight;
                double kinPenalty = 0;
                if (kinAffinityByPlayer != null && kinAffinityByPlayer.TryGetValue(k.Owner, out double kinAff))
                    kinPenalty = 0.60 * kinAff;

                double utility = lootAppeal * projEst - casualtyRisk / rEst - 0.45 * ownSunkExposure - kinPenalty
                    - 0.28 * pacifistReluctance
                    + (retaliation ? 0.20 : 0.0);
                if (utility <= 0.25) continue;

                uint tieHash = Numbers.Hash(o.PolicySeed, 617, s.Id ^ targetCampId, o.Turn);
                if (bestTarget < 0
                    || utility > bestUtility + 1e-9
                    || (Math.Abs(utility - bestUtility) <= 1e-9
                        && (tieHash < bestHash || (tieHash == bestHash && targetCampId < bestTarget))))
                {
                    bestTarget = targetCampId;
                    bestUtility = utility;
                    bestHash = tieHash;
                    bestRatio = rEst;
                }
            }

            if (bestTarget < 0) return null;
            var candidate = new Order(OrderKind.LaunchRaid, s.Id, target: bestTarget);
            if (OrderRules.Validate(o, candidate) != null) return null;
            components = "WarfareEconomy: LaunchRaid scored from dated qualitative intel bands (rEst="
                + bestRatio.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ")";
            return candidate;
        }

        // ---- Chalcolithic Slice C Broad-Spectrum Observation-Safe Polity Heuristic (Contract §7) ----
        internal static List<Order> DecidePolityOrders(AgentObservation o, SettlementObservation s, Mandate m)
        {
            var scored = DecidePolityOrdersInternal(o, s, m, suppressOffense: false);
            var orders = new List<Order>(scored.Count);
            for (int i = 0; i < scored.Count; i++) orders.Add(scored[i].Order);
            return orders;
        }

        private static double EstimateOwnOffensePower(SettlementObservation s)
        {
            if (s == null || s.Population <= 0 || s.FreePopulation <= 0) return 0.0;
            double m = Numbers.Clamp(s.CivicMartialEthos, -1.0, 1.0);
            double p = Numbers.Clamp(s.CivicStratification, -1.0, 1.0);
            int rA = Math.Max(0, s.RetinuePopulation);
            int freeAvail = Math.Max(0, s.FreePopulation - rA);
            double postureBonus = s.SecurityPosture == SecurityPosture.Alert ? 0.05
                : s.SecurityPosture == SecurityPosture.MartialAusterity ? 0.10 : 0.0;
            double mShare = Numbers.Clamp(0.18 + 0.08 * Math.Max(0.0, -p) + 0.10 * m + postureBonus, 0.08, 0.38);
            int lA = (int)Math.Floor(freeAvail * mShare);
            if (lA <= 0 && rA == 0) lA = Math.Min(freeAvail, Math.Max(1, freeAvail / 5));

            double covWepR = rA > 0 ? Numbers.Clamp(s.CopperWeapons / Math.Max(1.0, (double)rA), 0.0, 1.0) : 0.0;
            double mWepR = 1.0 + (0.85 + 0.25 * Numbers.Clamp(s.CopperMastery, 0.0, 1.0)) * covWepR;
            double remWep = Math.Max(0.0, s.CopperWeapons - rA);
            double covWepL = lA > 0 ? Numbers.Clamp(remWep / Math.Max(1.0, (double)lA), 0.0, 1.0) : 0.0;
            double mWepL = 1.0 + 0.40 * covWepL;
            double mPR = 1.0 + 0.15 * Math.Max(0.0, p);
            double mOff = 1.0 + 0.28 * m;
            return (rA * 3.2 * mWepR * mPR + lA * mWepL) * mOff;
        }

        private static int EstimatePolityOwnMilitaryBand(SettlementObservation s)
        {
            if (s == null || s.Population <= 0) return 0;
            int retinue = Math.Max(0, s.RetinuePopulation);
            double retFrac = retinue / Math.Max(1.0, (double)s.Population);
            double ownOff = EstimateOwnOffensePower(s);
            double fortCov = Numbers.Clamp(s.FortificationCoverage, 0.0, 1.0);
            double fortMult = s.FortificationTier >= 2 ? (1.0 + 2.0 * fortCov)
                : s.FortificationTier == 1 ? (1.0 + 0.75 * fortCov) : 1.0;
            double fortFloor = s.FortificationTier >= 2 ? 30.0 * fortCov
                : s.FortificationTier == 1 ? 12.0 * fortCov : 0.0;
            double estDef = Math.Max(fortFloor, (ownOff + Math.Max(0, s.FreePopulation - retinue) * 0.18) * fortMult);
            if (estDef >= 3000.0) return 7;
            if (estDef >= 1100.0) return 6;
            if (estDef >= 400.0) return 5;
            if (estDef >= 140.0 || (s.FortificationTier >= 2 && fortCov >= 0.5 && retinue >= 10) || (retinue >= 20 && retFrac >= 0.08))
                return 4;
            if (estDef >= 65.0 || (retinue >= 8 && retFrac >= 0.05) || s.FortificationTier >= 2)
                return 3;
            if (estDef >= 25.0 || retinue >= 2 || s.FortificationTier >= 1)
                return 2;
            return 1;
        }

        internal static int InferMilitaryBandFromCoarse(int sizeBand, int fortificationBand)
        {
            int sizeBase = sizeBand >= 7 ? 6
                : sizeBand == 6 ? 5
                : sizeBand == 5 ? 4
                : sizeBand == 4 ? 3
                : sizeBand == 3 ? 2
                : 1;
            int fortFloor = fortificationBand >= 2 ? 3 : fortificationBand == 1 ? 2 : 1;
            return Math.Max(sizeBase, fortFloor);
        }

        private static int EffectiveContactMilBand(SettlementContactObservation k)
        {
            if (k == null) return 0;
            if (k.MilitaryBand > 0) return k.MilitaryBand;
            return InferMilitaryBandFromCoarse(k.SizeBand, k.FortificationBand);
        }

        private static double EstimateContactBaseDefense(SettlementContactObservation k)
        {
            if (k == null) return 20.0;
            if (k.MilitaryBand > 0)
            {
                // Enforce the physical minimum MilitaryBand implied by visible fortifications
                // (Tier-2 walls carry +2.0x defense and garrison floor 30 => Band >= 3) without double-counting fresh high-band intel.
                int fortFloorBand = k.FortificationBand >= 2 ? 3 : k.FortificationBand == 1 ? 2 : 1;
                int effMil = Math.Max(k.MilitaryBand, fortFloorBand);
                double bandMid = effMil == 1 ? 12.0
                    : effMil == 2 ? 36.0
                    : effMil == 3 ? 90.0
                    : effMil == 4 ? 230.0
                    : effMil == 5 ? 650.0
                    : effMil == 6 ? 1750.0 : 3800.0;
                double fortRefine = k.FortificationBand >= 2 ? 1.12
                    : k.FortificationBand == 1 ? 1.00 : 0.90;
                double copperRefine = k.CopperArmingBand >= 2 ? 1.08
                    : k.CopperArmingBand == 1 ? 1.00 : 0.95;
                return bandMid * fortRefine * copperRefine;
            }
            double militiaBase = k.SizeBand == 1 ? 6.0
                : k.SizeBand == 2 ? 20.0
                : k.SizeBand == 3 ? 65.0
                : k.SizeBand == 4 ? 200.0
                : k.SizeBand == 5 ? 550.0
                : k.SizeBand == 6 ? 1350.0
                : k.SizeBand >= 7 ? 2800.0 : 20.0;
            double fortWeight = k.FortificationBand >= 2 ? 2.70
                : k.FortificationBand == 1 ? 1.65 : 1.00;
            double copperWeight = k.CopperArmingBand >= 2 ? 1.35
                : k.CopperArmingBand == 1 ? 1.15 : 1.00;
            return militiaBase * fortWeight * copperWeight;
        }

        private static double EstimatePatronDeterrence(int overlordCamp, double targetBaseDef, Dictionary<int, SettlementContactObservation> contactsByCamp)
        {
            if (overlordCamp <= 0) return 0.0;
            if (contactsByCamp != null && contactsByCamp.TryGetValue(overlordCamp, out var patron) && patron != null && !patron.Moved)
                return 0.65 * EstimateContactBaseDefense(patron);
            return Math.Max(25.0, targetBaseDef * 0.85);
        }

        private static double EstimatePolityTargetDefense(SettlementContactObservation t, Dictionary<int, SettlementContactObservation> contactsByCamp)
        {
            if (t == null) return 20.0;
            double baseDef = EstimateContactBaseDefense(t);
            double confMult = 1.0 + 0.40 * Math.Max(0, t.ObservedConfederacySizeBand);
            double patronDet = t.ObservedOverlordCamp > 0
                ? EstimatePatronDeterrence(t.ObservedOverlordCamp, baseDef, contactsByCamp)
                : 0.0;
            return baseDef * confMult + patronDet;
        }

        private static TributeForm SelectBestTributeForm(SettlementObservation s, SettlementContactObservation t, int allowedMask, double p, double M)
        {
            bool buildingMajorInfra = (s.FortificationCapital > 1e-6 && s.FortificationCoverage < 0.80)
                || (s.CivicCapital > 1e-6 && s.CivicCoverage < 0.80)
                || (s.SanitationCapital > 1e-6 && s.SanitationCoverage < 0.80)
                || (s.Population >= 150 && s.FortificationTier < 2 && M >= 0.20);
            if ((allowedMask & (1 << (int)TributeForm.CorveeLabor)) != 0 && buildingMajorInfra)
                return TributeForm.CorveeLabor;
            bool ampleFood = s.CampFoodReserveTurns >= 2.0
                || (s.Nutrition >= 0.99 && s.CampFoodReserveTurns >= 1.15);
            if (!ampleFood && (allowedMask & (1 << (int)TributeForm.StapleFood)) != 0)
                return TributeForm.StapleFood;
            if (t != null)
            {
                if ((allowedMask & (1 << (int)TributeForm.PortableWealth)) != 0
                    && (t.CopperArmingBand >= 1 || t.WealthBand >= 3))
                    return TributeForm.PortableWealth;
                if ((allowedMask & (1 << (int)TributeForm.Livestock)) != 0
                    && t.FortificationBand == 0 && t.SizeBand <= 2 && t.CopperArmingBand == 0)
                    return TributeForm.Livestock;
                if ((allowedMask & (1 << (int)TributeForm.Captives)) != 0
                    && M >= 0.20 && s.Population >= 80 && t.SizeBand >= 2)
                    return TributeForm.Captives;
                if ((allowedMask & (1 << (int)TributeForm.PortableWealth)) != 0 && t.WealthBand >= 2)
                    return TributeForm.PortableWealth;
                if ((allowedMask & (1 << (int)TributeForm.Livestock)) != 0 && t.FortificationBand == 0)
                    return TributeForm.Livestock;
            }
            if ((allowedMask & (1 << (int)TributeForm.PortableWealth)) != 0)
                return TributeForm.PortableWealth;
            if ((allowedMask & (1 << (int)TributeForm.StapleFood)) != 0)
                return TributeForm.StapleFood;
            for (int f = 0; f < 5; f++)
                if ((allowedMask & (1 << f)) != 0)
                    return (TributeForm)f;
            return TributeForm.PortableWealth;
        }

        private static List<(Order Order, double Score, string Components)> DecidePolityOrdersInternal(
            AgentObservation o, SettlementObservation s, Mandate m, bool suppressOffense)
        {
            var emitted = new List<(Order Order, double Score, string Components)>(2);
            if (o == null || !o.PolitiesEnabled || s == null || s.Population <= 0
                || !(s.Agriculture || s.Husbandry || s.FishingEnabled))
                return emitted;

            // ---- §7.1 Local Archetype Signals (strictly from AgentObservation) ----
            bool isVillage = s.IsVillage;
            double circumscription = Numbers.Clamp(s.LastCircumscription, 0.0, 1.0);
            double fixedPeople = Math.Max(0.0, s.FixedHousing) * 4.0;
            double lightPeople = Math.Max(0.0, s.LightHousing) * 3.0;
            double hFixed = Numbers.Clamp(fixedPeople / Math.Max(1.0, fixedPeople + lightPeople + 0.50 * s.Population), 0.0, 1.0);
            int cultivatedCount = 0;
            double sumCult = 0.0;
            foreach (int tid in o.Map.Radius(s.Tile, 1))
            {
                if (o.Tiles.TryGetValue(tid, out var tile) && tile.Cultivated)
                {
                    cultivatedCount++;
                    sumCult += Numbers.Clamp(tile.Cultivation, 0.0, 1.0);
                }
            }
            double qFields = cultivatedCount > 0 ? sumCult / cultivatedCount : 0.0;
            double sunkCapital = Numbers.Clamp(
                0.35 * hFixed
                + 0.30 * qFields
                + 0.15 * Numbers.Clamp(s.CivicCoverage, 0.0, 1.0)
                + ((s.KilnCapacity > 1e-6 || s.SmelterCapacity > 1e-6) ? 0.10 : 0.0)
                + 0.10 * Numbers.Clamp(s.FortificationCoverage, 0.0, 1.0),
                0.0, 1.0);

            double p = Numbers.Clamp(s.CivicStratification, -1.0, 1.0);
            double M = Numbers.Clamp(s.CivicMartialEthos, -1.0, 1.0);
            int ownMilBand = EstimatePolityOwnMilitaryBand(s);
            int subCount = s.Subordinates != null ? s.Subordinates.Length : 0;

            var contactsByCamp = new Dictionary<int, SettlementContactObservation>(o.KnownSettlements != null ? o.KnownSettlements.Count : 0);
            if (o.KnownSettlements != null)
            {
                for (int i = 0; i < o.KnownSettlements.Count; i++)
                {
                    var kc = o.KnownSettlements[i];
                    if (kc != null && !contactsByCamp.ContainsKey(kc.Camp))
                        contactsByCamp[kc.Camp] = kc;
                }
            }

            HashSet<int> tradePartners = null;
            if (s.OwnTrades != null && s.OwnTrades.Length > 0)
            {
                tradePartners = new HashSet<int>();
                for (int i = 0; i < s.OwnTrades.Length; i++)
                {
                    var tr = s.OwnTrades[i];
                    if (tr == null) continue;
                    int other = tr.Requester == s.Id ? tr.Responder : tr.Requester;
                    if (other != s.Id) tradePartners.Add(other);
                }
            }

            Dictionary<int, double> kinAffinityByPlayer = null;
            if (o.KinRelations != null && o.KinRelations.Count > 0)
            {
                kinAffinityByPlayer = new Dictionary<int, double>();
                for (int i = 0; i < o.KinRelations.Count; i++)
                {
                    var kr = o.KinRelations[i];
                    if (kr == null) continue;
                    kinAffinityByPlayer.TryGetValue(kr.Player, out double prior);
                    if (kr.Affinity > prior) kinAffinityByPlayer[kr.Player] = kr.Affinity;
                }
            }

            HashSet<int> confederateSet = null;
            if (s.ConfederacyMembers != null && s.ConfederacyMembers.Length > 0)
                confederateSet = new HashSet<int>(s.ConfederacyMembers);
            HashSet<int> truceSet = null;
            if (s.ActiveTruceCamps != null && s.ActiveTruceCamps.Length > 0)
                truceSet = new HashSet<int>(s.ActiveTruceCamps);
            HashSet<int> subordinateSet = null;
            if (subCount > 0)
            {
                subordinateSet = new HashSet<int>();
                for (int i = 0; i < subCount; i++)
                    if (s.Subordinates[i] != null) subordinateSet.Add(s.Subordinates[i].Camp);
            }

            // O(K_c) external threat scan within WealthRange
            int maxThreatMilBand = 0;
            int maxPredatorBand = 0;
            if (o.KnownSettlements != null)
            {
                for (int i = 0; i < o.KnownSettlements.Count; i++)
                {
                    var k = o.KnownSettlements[i];
                    if (k == null || k.Moved || k.Tile < 0 || k.Owner == o.Player || k.Camp == s.Id) continue;
                    if (k.Camp == s.OverlordCamp) continue;
                    if (confederateSet != null && confederateSet.Contains(k.Camp)) continue;
                    if (subordinateSet != null && subordinateSet.Contains(k.Camp)) continue;
                    if (truceSet != null && truceSet.Contains(k.Camp)) continue;
                    int d = o.Map.Distance(s.Tile, k.Tile);
                    int maxReach = k.SailingCorridor ? o.WealthOverlandRange + 8
                        : k.RiverCorridor ? o.WealthOverlandRange + 6
                        : o.WealthOverlandRange;
                    if (d > maxReach) continue;
                    int kMil = EffectiveContactMilBand(k);
                    if (kMil > maxThreatMilBand) maxThreatMilBand = kMil;
                    if (k.PredatorBand > maxPredatorBand) maxPredatorBand = k.PredatorBand;
                }
            }

            double threatLevel = Math.Max(0.0, (maxThreatMilBand - ownMilBand) * 0.35 + maxPredatorBand * 0.20);
            bool underAcuteThreat = threatLevel >= 0.45 || s.RecentRaidExposure >= 0.35;

            // ---- Pathway 1: Standing TributeResponsePosture Policy ----
            // Weak isolated villages facing an overwhelming aggressor (not Tier-2 ramparts or fanatically martial)
            // use NegotiateUpToShare / Auto rather than hard-locking suicidal Resist, allowing organic Submit handshakes.
            bool overwhelmedIsolated = s.ConfederacyId == 0 && s.OverlordCamp < 0
                && maxThreatMilBand >= ownMilBand + 2
                && s.FortificationTier < 2
                && M < 0.35;
            TributeResponsePosture desiredPosture;
            if (!isVillage || (circumscription < 0.35 && sunkCapital < 0.30))
                desiredPosture = underAcuteThreat ? TributeResponsePosture.Exit : TributeResponsePosture.Auto;
            else if (s.ConfederacyId > 0)
                desiredPosture = TributeResponsePosture.CallConfederacy;
            else if (overwhelmedIsolated)
                desiredPosture = circumscription >= 0.45 ? TributeResponsePosture.NegotiateUpToShare : TributeResponsePosture.Auto;
            else if (s.FortificationTier >= 2 || (s.FortificationTier >= 1 && ownMilBand >= maxThreatMilBand) || M >= 0.25 || (maxThreatMilBand > 0 && ownMilBand >= maxThreatMilBand))
                desiredPosture = TributeResponsePosture.Resist;
            else if (circumscription >= 0.45 && underAcuteThreat && s.ConfederacyId == 0 && s.OverlordCamp < 0 && ownMilBand < maxThreatMilBand)
                desiredPosture = TributeResponsePosture.NegotiateUpToShare;
            else
                desiredPosture = TributeResponsePosture.Auto;

            if (desiredPosture != s.TributePosture)
            {
                var postureOrder = new Order(OrderKind.TributePosture, s.Id, target: (int)desiredPosture, destination: -1, population: s.RequireMutualPolityConsent ? 1 : 0);
                if (OrderRules.Validate(o, postureOrder) == null)
                {
                    emitted.Add((postureOrder, threatLevel,
                        "PolityEconomy: set TributePosture=" + desiredPosture
                        + " (circ=" + circumscription.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
                        + ", threat=" + threatLevel.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ")"));
                }
            }

            // ---- Pathway 2: Subordinate Secession & Renegotiation ----
            if (s.OverlordCamp >= 0)
            {
                contactsByCamp.TryGetValue(s.OverlordCamp, out var overlordContact);
                if (s.OverlordLoyalty < 0.30
                    && (overlordContact == null || overlordContact.Moved
                        || EffectiveContactMilBand(overlordContact) <= ownMilBand + 1
                        || s.OverlordCredibility < 0.35))
                {
                    var secede = new Order(OrderKind.RenegotiateOrSecede, s.Id, target: s.OverlordCamp, destination: -1, population: 0);
                    if (OrderRules.Validate(o, secede) == null)
                        emitted.Add((secede, 1.0 - s.OverlordLoyalty, "PolityEconomy: subordinate opportunistic secession"));
                }
                else if (s.OverlordBurdenShare >= 0.20 && s.OverlordLoyalty < 0.50)
                {
                    var reneg = new Order(OrderKind.RenegotiateOrSecede, s.Id, target: s.OverlordCamp, destination: -1, population: 1);
                    if (OrderRules.Validate(o, reneg) == null)
                        emitted.Add((reneg, s.OverlordBurdenShare, "PolityEconomy: subordinate renegotiate heavy burden"));
                }
                return emitted;
            }

            // Pre-index incoming voluntary offers for this settlement
            HashSet<int> incomingConfInvites = null;
            HashSet<int> incomingPatronOffers = null;
            HashSet<int> incomingClientRequests = null;
            if (s.IncomingPolityOffers != null && s.IncomingPolityOffers.Length > 0)
            {
                for (int i = 0; i < s.IncomingPolityOffers.Length; i++)
                {
                    var offer = s.IncomingPolityOffers[i];
                    if (offer == null) continue;
                    if (offer.Kind == PolityOfferKind.ConfederacyInvite)
                    {
                        if (incomingConfInvites == null) incomingConfInvites = new HashSet<int>();
                        incomingConfInvites.Add(offer.FromCamp);
                    }
                    else if (offer.Kind == PolityOfferKind.PatronOffer)
                    {
                        if (incomingPatronOffers == null) incomingPatronOffers = new HashSet<int>();
                        incomingPatronOffers.Add(offer.FromCamp);
                    }
                    else if (offer.Kind == PolityOfferKind.ClientRequest)
                    {
                        if (incomingClientRequests == null) incomingClientRequests = new HashSet<int>();
                        incomingClientRequests.Add(offer.FromCamp);
                    }
                }
            }

            Dictionary<int, int> tributeMaskByCamp = null;
            if (s.PolityTributeTargets != null && s.PolityTributeTargets.Length > 0)
            {
                tributeMaskByCamp = new Dictionary<int, int>(s.PolityTributeTargets.Length);
                for (int i = 0; i < s.PolityTributeTargets.Length; i++)
                {
                    var tt = s.PolityTributeTargets[i];
                    if (tt != null) tributeMaskByCamp[tt.Camp] = tt.AllowedFormMask;
                }
            }

            double ownOffPower = EstimateOwnOffensePower(s);
            double minCoercionProj = Math.Max(4.0, o.MinCoercionProjectionPower);
            bool warlordProfile = M >= 0.25 && p >= 0.10;
            bool canOfferPatronage = ownMilBand >= 2 && s.Population >= 120 && M < 0.30
                && subCount < Math.Min(8, o.MaxTributariesPerOverlord)
                && (!o.GovernanceEnabled || s.OverextensionRatio < 0.85)
                && !warlordProfile && s.PredatorReputation < 0.50;

            if (o.GovernanceEnabled
                && TryDecideGovernanceCoreOrder(o, s, m, M, threatLevel, maxPredatorBand, underAcuteThreat,
                    suppressOffense, ownOffPower, minCoercionProj, contactsByCamp, out var govCore))
            {
                emitted.Add(govCore);
                return emitted;
            }

            // ---- Pathway 5a: Vassal Maintenance First ----
            if (subCount > 0)
            {
                ObservedSubordinateDto worstSub = null;
                uint worstHash = uint.MaxValue;
                for (int i = 0; i < subCount; i++)
                {
                    var v = s.Subordinates[i];
                    if (v == null) continue;
                    if (v.LoyaltyBand > 1 && v.ConsecutiveDefaults <= 0) continue;
                    uint h = Numbers.Hash(o.PolicySeed, PolityEconomy.PolityPolicyStream, v.Camp, o.Turn);
                    if (worstSub == null
                        || v.LoyaltyBand < worstSub.LoyaltyBand
                        || (v.LoyaltyBand == worstSub.LoyaltyBand && v.ConsecutiveDefaults > worstSub.ConsecutiveDefaults)
                        || (v.LoyaltyBand == worstSub.LoyaltyBand && v.ConsecutiveDefaults == worstSub.ConsecutiveDefaults
                            && (h < worstHash || (h == worstHash && v.Camp < worstSub.Camp))))
                    {
                        worstSub = v;
                        worstHash = h;
                    }
                }
                if (worstSub != null)
                {
                    contactsByCamp.TryGetValue(worstSub.Camp, out var vk);
                    bool stapleReachable = false;
                    if (tributeMaskByCamp != null && tributeMaskByCamp.TryGetValue(worstSub.Camp, out int vm))
                        stapleReachable = (vm & (1 << (int)TributeForm.StapleFood)) != 0;
                    else if (vk != null && !vk.Moved && vk.Tile >= 0)
                    {
                        int vd = o.Map.Distance(s.Tile, vk.Tile);
                        int maxSt = vk.SailingCorridor ? o.StapleOverlandRange + 6
                            : vk.RiverCorridor ? o.StapleOverlandRange + 5
                            : o.StapleOverlandRange;
                        stapleReachable = vd <= maxSt;
                    }

                    if (s.CopperIngots >= 6.0 && !worstSub.WealthPatronageActive && !stapleReachable)
                    {
                        var patOrder = new Order(OrderKind.RenegotiateOrSecede, s.Id, target: worstSub.Camp, destination: -1, population: 1);
                        if (OrderRules.Validate(o, patOrder) == null)
                        {
                            emitted.Add((patOrder, 1.0, "PolityEconomy: stabilize distant vassal via wealth patronage"));
                            return emitted;
                        }
                    }
                    if (!suppressOffense && M > 0.05 && s.CanProjectCoercion && s.Nutrition >= 0.85 - 1e-9 && vk != null && !vk.Moved && vk.Tile >= 0)
                    {
                        int vd = o.Map.Distance(s.Tile, vk.Tile);
                        double dEst = vk.SailingCorridor ? vd * 0.50 : vk.RiverCorridor ? vd * 0.55 : vd * 1.15;
                        double pOff = ownOffPower * Math.Exp(-dEst / 5.5);
                        double vDef = EstimatePolityTargetDefense(vk, contactsByCamp);
                        if (pOff >= Math.Max(vDef * 1.10, minCoercionProj * 1.15))
                        {
                            var enfOrder = new Order(OrderKind.RenegotiateOrSecede, s.Id, target: worstSub.Camp, destination: -1, population: 2);
                            if (OrderRules.Validate(o, enfOrder) == null)
                            {
                                emitted.Add((enfOrder, pOff / Math.Max(1.0, vDef), "PolityEconomy: enforce tribute on dubious vassal"));
                                return emitted;
                            }
                        }
                    }
                    if (worstSub.LoyaltyBand == 0 && worstSub.BurdenShare > 0.12 && M <= 0.15)
                    {
                        var easeOrder = new Order(OrderKind.RenegotiateOrSecede, s.Id, target: worstSub.Camp, destination: -1, population: 1);
                        if (OrderRules.Validate(o, easeOrder) == null)
                        {
                            emitted.Add((easeOrder, 0.7, "PolityEconomy: ease burden on rebellious vassal"));
                            return emitted;
                        }
                    }
                }
            }

            // Helper for Pathway 4b: Strong Non-Predatory Hub Offering Voluntary Patronage
            bool TryEmitPatronageOffer()
            {
                if (!canOfferPatronage || s.PolityPatronageTargets == null || s.PolityPatronageTargets.Length == 0)
                    return false;
                int bestClient = -1;
                double bestClientScore = double.NegativeInfinity;
                uint bestClientHash = uint.MaxValue;
                for (int i = 0; i < s.PolityPatronageTargets.Length; i++)
                {
                    int targetId = s.PolityPatronageTargets[i];
                    if (subordinateSet != null && subordinateSet.Contains(targetId)) continue;
                    if (!contactsByCamp.TryGetValue(targetId, out var k)) continue;
                    if (k.Moved || k.Tile < 0 || k.Owner == o.Player || k.PredatorBand > 1) continue;
                    int kMil = EffectiveContactMilBand(k);
                    if (k.ObservedOverlordCamp != 0) continue;
                    bool canPeelSmallLeague = s.ConfederacyId == 0
                        && k.ObservedConfederacySizeBand == 1
                        && ownMilBand >= kMil + 2
                        && s.PredatorReputation < 0.30;
                    if (k.ObservedConfederacySizeBand > 0 ? !canPeelSmallLeague : k.PolityId != 0) continue;
                    if (kMil >= ownMilBand) continue;

                    bool hasReq = incomingClientRequests != null && incomingClientRequests.Contains(targetId);
                    double kinAff = (kinAffinityByPlayer != null && kinAffinityByPlayer.TryGetValue(k.Owner, out double ka)) ? ka : 0.0;
                    double tradeSignal = (tradePartners != null && tradePartners.Contains(targetId)) ? 1.0 : 0.0;
                    double score = (hasReq ? 1.0 : 0.0)
                        + 0.50 * tradeSignal
                        + 0.40 * kinAff
                        + (k.RiverCorridor || k.SailingCorridor ? 0.20 : 0.0)
                        + (s.CopperIngots >= 4.0 ? 0.20 : 0.0)
                        + (M < 0.0 ? 0.15 * (-M) : 0.0)
                        + 0.20 * (ownMilBand - kMil);
                    if (score < 0.35) continue;

                    uint tieHash = Numbers.Hash(o.PolicySeed, PolityEconomy.PolityPolicyStream, targetId, o.Turn);
                    if (bestClient < 0
                        || score > bestClientScore + 1e-9
                        || (Math.Abs(score - bestClientScore) <= 1e-9
                            && (tieHash < bestClientHash || (tieHash == bestClientHash && targetId < bestClient))))
                    {
                        bestClient = targetId;
                        bestClientScore = score;
                        bestClientHash = tieHash;
                    }
                }
                if (bestClient >= 0)
                {
                    int patMode = s.CopperIngots >= 4.0 ? 1 : 0;
                    var patOrder = new Order(OrderKind.ProposePatronage, s.Id, target: bestClient, destination: -1, population: patMode);
                    if (OrderRules.Validate(o, patOrder) == null)
                    {
                        emitted.Add((patOrder, bestClientScore,
                            "PolityEconomy: offer voluntary Patronage" + (patMode == 1 ? " with copper gifts" : "")));
                        return true;
                    }
                }
                return false;
            }

            // ---- Pathway 4b (priority for strong non-predatory hubs): Offer Voluntary Patronage ahead of peer Confederacy ----
            if (canOfferPatronage && !underAcuteThreat && TryEmitPatronageOffer())
                return emitted;

            // ---- Pathway 3: Ad-Hoc Greek-Style Confederacy Formation, Joining & Merging ----
            bool canExpandConf = s.ConfederacyId == 0
                || (s.ConfederacyMembers != null && s.ConfederacyMembers.Length < Math.Min(10, o.MaxConfederacyMembers));
            if (canExpandConf && s.PolityConfederacyTargets != null && s.PolityConfederacyTargets.Length > 0)
            {
                double threatUrgency = Numbers.Clamp(Math.Max(threatLevel, s.RecentRaidExposure), 0.0, 1.0);
                int bestConfTarget = -1;
                double bestConfScore = double.NegativeInfinity;
                uint bestConfHash = uint.MaxValue;
                bool patronageHubProfile = s.ConfederacyId == 0 && canOfferPatronage && !underAcuteThreat;

                for (int i = 0; i < s.PolityConfederacyTargets.Length; i++)
                {
                    int targetId = s.PolityConfederacyTargets[i];
                    if (!contactsByCamp.TryGetValue(targetId, out var k)) continue;
                    if (k.Moved || k.Tile < 0 || k.Owner == o.Player || k.PredatorBand > 1 || k.ObservedOverlordCamp > 0) continue;
                    int kMil = EffectiveContactMilBand(k);
                    bool hasInvite = incomingConfInvites != null && incomingConfInvites.Contains(targetId);
                    int maxMilGap = (s.ConfederacyId != 0 || k.ObservedConfederacySizeBand > 0 || hasInvite) ? 2 : 1;
                    if (Math.Abs(kMil - ownMilBand) > maxMilGap) continue;
                    // Preserve peer-equality semantics: strong non-predatory hubs patronize weaker independent targets (Pathway 4b)
                    // rather than flattening them into peer leagues, and non-egalitarian weak villages seek a stronger Patron (Pathway 4a).
                    if (!hasInvite && patronageHubProfile && kMil < ownMilBand) continue;
                    if (!hasInvite && s.ConfederacyId == 0 && underAcuteThreat && circumscription >= 0.45 && p >= -0.05 && kMil >= ownMilBand + 1 && (k.PatronBand >= 1 || k.PredatorBand == 0))
                        continue;

                    double kinAff = (kinAffinityByPlayer != null && kinAffinityByPlayer.TryGetValue(k.Owner, out double ka)) ? ka : 0.0;
                    double tradeSignal = (tradePartners != null && tradePartners.Contains(targetId)) ? 1.0 : 0.0;
                    bool regionalLeagueTie = (s.ConfederacyId != 0 || k.ObservedConfederacySizeBand > 0)
                        && k.PredatorBand == 0 && p <= 0.25 && M <= 0.25
                        && (k.RiverCorridor || k.SailingCorridor || o.Map.Distance(s.Tile, k.Tile) <= 9 || threatUrgency >= 0.10);
                    // Allow shared threat, regional trade, kin ties, or neighboring non-predatory league ties to catalyze peer leagues and merges.
                    bool hasSharedCatalyst = threatUrgency >= 0.25
                        || (tradeSignal > 0.0 && (p <= 0.15 || M <= 0.15))
                        || (p < -0.25 && M > 0.10 && (tradeSignal > 0.0 || threatUrgency >= 0.12))
                        || kinAff >= 0.35
                        || regionalLeagueTie;
                    if (!hasInvite && !hasSharedCatalyst) continue;

                    double mergeOrJoinBonus = (s.ConfederacyId != 0 && k.ObservedConfederacySizeBand > 0) ? 0.28
                        : (k.ObservedConfederacySizeBand > 0 || s.ConfederacyId != 0) ? 0.20 : 0.0;
                    double score = 0.55 * threatUrgency
                        + 0.28 * kinAff
                        + 0.22 * tradeSignal
                        + mergeOrJoinBonus
                        + (k.RiverCorridor || k.SailingCorridor ? 0.12 : 0.0)
                        + 0.12 * Math.Max(0.0, -p)
                        + 0.10 * Math.Max(0.0, -M)
                        + (p < 0.0 && M > 0.0 ? 0.24 : 0.0)
                        - 0.35 * Math.Max(0.0, p) * Math.Max(0.0, M);
                    double threshold = hasInvite ? 0.40 : 0.48;
                    if (score < threshold) continue;

                    uint tieHash = Numbers.Hash(o.PolicySeed, PolityEconomy.PolityPolicyStream, targetId, o.Turn);
                    if (bestConfTarget < 0
                        || score > bestConfScore + 1e-9
                        || (Math.Abs(score - bestConfScore) <= 1e-9
                            && (tieHash < bestConfHash || (tieHash == bestConfHash && targetId < bestConfTarget))))
                    {
                        bestConfTarget = targetId;
                        bestConfScore = score;
                        bestConfHash = tieHash;
                    }
                }

                if (bestConfTarget >= 0)
                {
                    var confOrder = new Order(OrderKind.ProposeConfederacy, s.Id, target: bestConfTarget, destination: -1, population: 1);
                    if (OrderRules.Validate(o, confOrder) == null)
                    {
                        emitted.Add((confOrder, bestConfScore,
                            "PolityEconomy: ProposeConfederacy peer league (score="
                            + bestConfScore.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ")"));
                        return emitted;
                    }
                }
            }

            // ---- Pathway 4a: Weak Isolated Circumscribed Village Seeking a Reliable Patron ----
            if (s.ConfederacyId == 0 && subCount == 0 && s.PolityPatronageTargets != null && s.PolityPatronageTargets.Length > 0
                && ((underAcuteThreat && circumscription >= 0.45)
                    || (incomingPatronOffers != null && incomingPatronOffers.Count > 0 && (underAcuteThreat || circumscription >= 0.45))))
            {
                int bestPatron = -1;
                double bestPatronScore = double.NegativeInfinity;
                uint bestPatronHash = uint.MaxValue;
                for (int i = 0; i < s.PolityPatronageTargets.Length; i++)
                {
                    int targetId = s.PolityPatronageTargets[i];
                    if (!contactsByCamp.TryGetValue(targetId, out var k)) continue;
                    if (k.Moved || k.Tile < 0 || k.Owner == o.Player || k.PredatorBand > 1 || k.ObservedOverlordCamp > 0) continue;
                    int kMil = EffectiveContactMilBand(k);
                    if (kMil < ownMilBand + 1) continue;

                    double kinAff = (kinAffinityByPlayer != null && kinAffinityByPlayer.TryGetValue(k.Owner, out double ka)) ? ka : 0.0;
                    double tradeSignal = (tradePartners != null && tradePartners.Contains(targetId)) ? 1.0 : 0.0;
                    bool hasOffer = incomingPatronOffers != null && incomingPatronOffers.Contains(targetId);
                    if (k.PatronBand < 1 && !(k.PredatorBand == 0 && (hasOffer || tradeSignal > 0.0 || kinAff >= 0.40)))
                        continue;

                    double score = kMil * 1.0 + k.PatronBand * 0.60 + (hasOffer ? 0.80 : 0.0)
                        + 0.40 * tradeSignal + 0.30 * kinAff - 0.04 * o.Map.Distance(s.Tile, k.Tile);

                    uint tieHash = Numbers.Hash(o.PolicySeed, PolityEconomy.PolityPolicyStream, targetId, o.Turn);
                    if (bestPatron < 0
                        || score > bestPatronScore + 1e-9
                        || (Math.Abs(score - bestPatronScore) <= 1e-9
                            && (tieHash < bestPatronHash || (tieHash == bestPatronHash && targetId < bestPatron))))
                    {
                        bestPatron = targetId;
                        bestPatronScore = score;
                        bestPatronHash = tieHash;
                    }
                }
                if (bestPatron >= 0)
                {
                    var reqOrder = new Order(OrderKind.ProposePatronage, s.Id, target: bestPatron, destination: -1, population: 2);
                    if (OrderRules.Validate(o, reqOrder) == null)
                    {
                        emitted.Add((reqOrder, bestPatronScore, "PolityEconomy: isolated circumscribed village requests Patron"));
                        return emitted;
                    }
                }
            }

            // ---- Pathway 4b (fallback when underAcuteThreat and no Confederacy formed) ----
            if (canOfferPatronage && underAcuteThreat && TryEmitPatronageOffer())
                return emitted;

            if (o.GovernanceEnabled
                && TryDecideGovernanceConquestOrder(o, s, m, isVillage, p, M, suppressOffense, ownOffPower, minCoercionProj,
                    contactsByCamp, tradePartners, kinAffinityByPlayer, subordinateSet, out var govConquest))
            {
                emitted.Add(govConquest);
                return emitted;
            }

            // ---- Pathway 5b: Coercive Tribute Demands (Dominant Warlord / Stratified-Martial Hubs) ----
            // Mobile and small egalitarian frontier camps raid via TryBuildRaidOrder rather than demanding formal vassalage.
            bool canDemandTribute = isVillage && (s.Population >= 120 || p >= -0.10);
            if (!suppressOffense && canDemandTribute && s.CanProjectCoercion && s.FreePopulation >= o.MinimumCamp
                && s.Nutrition >= 0.85 - 1e-9
                && (!o.GovernanceEnabled || s.OverextensionRatio < 0.90)
                && subCount < o.MaxTributariesPerOverlord
                && s.PolityTributeTargets != null && s.PolityTributeTargets.Length > 0
                && ownOffPower > 1e-6)
            {
                int bestTarget = -1;
                TributeForm bestForm = TributeForm.PortableWealth;
                int bestTier = 0;
                double bestScore = double.NegativeInfinity;
                uint bestHash = uint.MaxValue;
                double reqMult = 1.35 - 0.20 * Math.Max(0.0, M);

                for (int i = 0; i < s.PolityTributeTargets.Length; i++)
                {
                    var entry = s.PolityTributeTargets[i];
                    if (entry == null || entry.AllowedFormMask == 0) continue;
                    if (subordinateSet != null && subordinateSet.Contains(entry.Camp)) continue;
                    if (!contactsByCamp.TryGetValue(entry.Camp, out var t)) continue;
                    if (t.Moved || t.Tile < 0 || t.Owner == o.Player) continue;
                    // Peaceful hub suppression: low-M hubs do not spam coercion (retaliatory exception only against chronic raiders).
                    if (M < -0.15 && t.PredatorBand < 3) continue;
                    if (tradePartners != null && tradePartners.Contains(t.Camp) && M < 0.25 && t.PredatorBand < 2) continue;

                    int hexDist = o.Map.Distance(s.Tile, t.Tile);
                    double dEst = t.SailingCorridor ? hexDist * 0.50
                        : t.RiverCorridor ? hexDist * 0.55
                        : hexDist * 1.15;
                    double perceivedOff = ownOffPower * Math.Exp(-dEst / 5.5);
                    if (perceivedOff < minCoercionProj * 1.15) continue;
                    double dEstTarget = EstimatePolityTargetDefense(t, contactsByCamp);
                    if (perceivedOff < dEstTarget * reqMult) continue;

                    var form = SelectBestTributeForm(s, t, entry.AllowedFormMask, p, M);
                    int tier = M < 0.20 ? 0 : (M >= 0.55 && perceivedOff >= dEstTarget * 2.0 ? 2 : 1);

                    double advantage = perceivedOff / Math.Max(1.0, dEstTarget);
                    double wealthScore = 0.25 * Math.Max(1, t.WealthBand) + 0.15 * Math.Max(1, t.SizeBand);
                    double kinPen = (kinAffinityByPlayer != null && kinAffinityByPlayer.TryGetValue(t.Owner, out double ka)) ? 0.50 * ka : 0.0;
                    double formBonus = 0.30;
                    double score = Math.Min(3.0, advantage) * 0.50 + wealthScore + formBonus - 0.06 * dEst - kinPen
                        + (t.PredatorBand >= 3 ? 0.40 : 0.0);

                    uint tieHash = Numbers.Hash(o.PolicySeed, PolityEconomy.PolityPolicyStream, t.Camp, o.Turn);
                    if (bestTarget < 0
                        || score > bestScore + 1e-9
                        || (Math.Abs(score - bestScore) <= 1e-9
                            && (tieHash < bestHash || (tieHash == bestHash && t.Camp < bestTarget))))
                    {
                        bestTarget = t.Camp;
                        bestForm = form;
                        bestTier = tier;
                        bestScore = score;
                        bestHash = tieHash;
                    }
                }

                if (bestTarget >= 0)
                {
                    var demandOrder = new Order(OrderKind.DemandTribute, s.Id, target: bestTarget, destination: -1, population: (int)bestForm * 3 + bestTier);
                    if (OrderRules.Validate(o, demandOrder) == null)
                    {
                        emitted.Add((demandOrder, bestScore,
                            "PolityEconomy: DemandTribute(" + bestForm + ", tier=" + bestTier + ")"));
                        return emitted;
                    }
                }
            }

            return emitted;
        }

        // ---- Chalcolithic Slice D Broad-Spectrum Observation-Safe Governance Heuristic (Contract §7) ----
        internal static List<Order> DecideGovernanceOrders(AgentObservation o, SettlementObservation s, Mandate m)
        {
            var orders = new List<Order>(1);
            if (o == null || !o.GovernanceEnabled || s == null || s.Population <= 0 || s.OverlordCamp >= 0
                || !(s.Agriculture || s.Husbandry || s.FishingEnabled))
                return orders;

            double p = Numbers.Clamp(s.CivicStratification, -1.0, 1.0);
            double M = Numbers.Clamp(s.CivicMartialEthos, -1.0, 1.0);
            int ownMilBand = EstimatePolityOwnMilitaryBand(s);
            int subCount = s.Subordinates != null ? s.Subordinates.Length : 0;

            var contactsByCamp = new Dictionary<int, SettlementContactObservation>(o.KnownSettlements != null ? o.KnownSettlements.Count : 0);
            if (o.KnownSettlements != null)
            {
                for (int i = 0; i < o.KnownSettlements.Count; i++)
                {
                    var kc = o.KnownSettlements[i];
                    if (kc != null && !contactsByCamp.ContainsKey(kc.Camp))
                        contactsByCamp[kc.Camp] = kc;
                }
            }

            HashSet<int> tradePartners = null;
            if (s.OwnTrades != null && s.OwnTrades.Length > 0)
            {
                tradePartners = new HashSet<int>();
                for (int i = 0; i < s.OwnTrades.Length; i++)
                {
                    var tr = s.OwnTrades[i];
                    if (tr == null) continue;
                    int other = tr.Requester == s.Id ? tr.Responder : tr.Requester;
                    if (other != s.Id) tradePartners.Add(other);
                }
            }

            Dictionary<int, double> kinAffinityByPlayer = null;
            if (o.KinRelations != null && o.KinRelations.Count > 0)
            {
                kinAffinityByPlayer = new Dictionary<int, double>();
                for (int i = 0; i < o.KinRelations.Count; i++)
                {
                    var kr = o.KinRelations[i];
                    if (kr == null) continue;
                    kinAffinityByPlayer.TryGetValue(kr.Player, out double prior);
                    if (kr.Affinity > prior) kinAffinityByPlayer[kr.Player] = kr.Affinity;
                }
            }

            HashSet<int> confederateSet = s.ConfederacyMembers != null && s.ConfederacyMembers.Length > 0
                ? new HashSet<int>(s.ConfederacyMembers) : null;
            HashSet<int> truceSet = s.ActiveTruceCamps != null && s.ActiveTruceCamps.Length > 0
                ? new HashSet<int>(s.ActiveTruceCamps) : null;
            HashSet<int> subordinateSet = null;
            if (subCount > 0)
            {
                subordinateSet = new HashSet<int>();
                for (int i = 0; i < subCount; i++)
                    if (s.Subordinates[i] != null) subordinateSet.Add(s.Subordinates[i].Camp);
            }

            int maxThreatMilBand = 0;
            int maxPredatorBand = 0;
            if (o.KnownSettlements != null)
            {
                for (int i = 0; i < o.KnownSettlements.Count; i++)
                {
                    var k = o.KnownSettlements[i];
                    if (k == null || k.Moved || k.Tile < 0 || k.Owner == o.Player || k.Camp == s.Id) continue;
                    if (k.Camp == s.OverlordCamp) continue;
                    if (confederateSet != null && confederateSet.Contains(k.Camp)) continue;
                    if (subordinateSet != null && subordinateSet.Contains(k.Camp)) continue;
                    if (truceSet != null && truceSet.Contains(k.Camp)) continue;
                    int d = o.Map.Distance(s.Tile, k.Tile);
                    int maxReach = k.SailingCorridor ? o.WealthOverlandRange + 6
                        : k.RiverCorridor ? o.WealthOverlandRange + 4
                        : o.WealthOverlandRange;
                    if (d > maxReach) continue;
                    int kMil = EffectiveContactMilBand(k);
                    if (kMil > maxThreatMilBand) maxThreatMilBand = kMil;
                    if (k.PredatorBand > maxPredatorBand) maxPredatorBand = k.PredatorBand;
                }
            }

            double threatLevel = Math.Max(0.0, (maxThreatMilBand - ownMilBand) * 0.35 + maxPredatorBand * 0.20);
            bool underAcuteThreat = threatLevel >= 0.45 || s.RecentRaidExposure >= 0.35;
            double ownOffPower = EstimateOwnOffensePower(s);
            double minCoercionProj = Math.Max(4.0, o.MinCoercionProjectionPower);

            if (TryDecideGovernanceCoreOrder(o, s, m, M, threatLevel, maxPredatorBand, underAcuteThreat,
                false, ownOffPower, minCoercionProj, contactsByCamp, out var core))
            {
                orders.Add(core.Order);
                return orders;
            }
            if (TryDecideGovernanceConquestOrder(o, s, m, s.IsVillage, p, M, false, ownOffPower, minCoercionProj,
                contactsByCamp, tradePartners, kinAffinityByPlayer, subordinateSet, out var conquest))
            {
                orders.Add(conquest.Order);
            }
            return orders;
        }

        private static int OwnSizeBand(int population)
            => population >= 10000 ? 7
                : population >= 4000 ? 6
                : population >= 1500 ? 5
                : population >= 500 ? 4
                : population >= 150 ? 3
                : population >= 40 ? 2 : 1;

        private static double EstimateDirectiveBandwidth(SubordinateDirective directive, double effectiveDistance, bool directlyIntegrated)
        {
            double bDir = directive == SubordinateDirective.FortifyPriority ? 1.10
                : directive == SubordinateDirective.TributeFocus ? 1.30
                : directive == SubordinateDirective.ExportCopperOrCraft ? 1.45
                : directive == SubordinateDirective.LevyMobilization ? 1.60 : 0.0;
            if (bDir <= 0.0) return 0.0;
            return bDir * (1.0 + 0.22 * Math.Max(0.0, effectiveDistance)) * (directlyIntegrated ? 0.65 : 1.0);
        }

        private static bool TryDecideGovernanceCoreOrder(
            AgentObservation o, SettlementObservation s, Mandate m,
            double M, double threatLevel, int maxPredatorBand, bool underAcuteThreat,
            bool suppressOffense, double ownOffPower, double minCoercionProj,
            Dictionary<int, SettlementContactObservation> contactsByCamp,
            out (Order Order, double Score, string Components) chosen)
        {
            chosen = default;
            if (o == null || !o.GovernanceEnabled || s == null || s.Population <= 0 || s.OverlordCamp >= 0)
                return false;

            int subCount = s.Subordinates != null ? s.Subordinates.Length : 0;
            int integratedCount = s.IntegratedSubordinates != null ? s.IntegratedSubordinates.Length : 0;
            double bwCap = Math.Max(0.25, s.BandwidthCapacity);

            Dictionary<int, int> directiveMaskByCamp = null;
            if (s.GovernanceDirectiveTargets != null && s.GovernanceDirectiveTargets.Length > 0)
            {
                directiveMaskByCamp = new Dictionary<int, int>(s.GovernanceDirectiveTargets.Length);
                for (int i = 0; i < s.GovernanceDirectiveTargets.Length; i++)
                {
                    var dt = s.GovernanceDirectiveTargets[i];
                    if (dt != null) directiveMaskByCamp[dt.Camp] = dt.AllowedDirectiveMask;
                }
            }

            bool DirectiveAllowed(int campId, SubordinateDirective dir)
                => directiveMaskByCamp != null
                   && directiveMaskByCamp.TryGetValue(campId, out int mask)
                   && (mask & (1 << (int)dir)) != 0;

            double EstimateSubEffectiveDistance(int campId, out bool corridor)
            {
                corridor = false;
                if (s.IntegratedSubordinates != null)
                {
                    for (int i = 0; i < s.IntegratedSubordinates.Length; i++)
                    {
                        var isub = s.IntegratedSubordinates[i];
                        if (isub != null && isub.Camp == campId)
                        {
                            corridor = isub.RiverCorridor || isub.SailingCorridor;
                            return isub.EffectiveDistance;
                        }
                    }
                }
                if (contactsByCamp != null && contactsByCamp.TryGetValue(campId, out var k) && k != null && !k.Moved && k.Tile >= 0)
                {
                    corridor = k.RiverCorridor || k.SailingCorridor;
                    int hexDist = o.Map.Distance(s.Tile, k.Tile);
                    return k.SailingCorridor ? hexDist * 0.45 : k.RiverCorridor ? hexDist * 0.50 : (double)hexDist;
                }
                if (o.Rivals != null)
                {
                    for (int i = 0; i < o.Rivals.Count; i++)
                    {
                        var r = o.Rivals[i];
                        if (r != null && r.Id == campId && r.Tile >= 0)
                            return o.Map.Distance(s.Tile, r.Tile);
                    }
                }
                return Math.Min(o.AnnexMaxEffectiveDistance > 0.0 ? o.AnnexMaxEffectiveDistance : 4.0, 2.0);
            }

            double ProjectedOmegaWithDirective(int campId, SubordinateDirective nextDir, bool integrated, int priorDir)
            {
                double dEff = EstimateSubEffectiveDistance(campId, out _);
                double priorAdd = priorDir != (int)SubordinateDirective.None
                    ? EstimateDirectiveBandwidth((SubordinateDirective)priorDir, dEff, integrated) : 0.0;
                double nextAdd = EstimateDirectiveBandwidth(nextDir, dEff, integrated);
                return (Math.Max(0.0, s.BandwidthLoad - priorAdd) + nextAdd) / bwCap;
            }

            // ---- 1. Bandwidth Hygiene First (Contract §7.1) ----
            if (s.OverextensionRatio > 1.05 && subCount > 0)
            {
                ObservedSubordinateDto shed = null;
                uint shedHash = uint.MaxValue;
                for (int i = 0; i < subCount; i++)
                {
                    var sub = s.Subordinates[i];
                    if (sub == null || sub.DirectiveKind == (int)SubordinateDirective.None) continue;
                    if (!DirectiveAllowed(sub.Camp, SubordinateDirective.None)) continue;
                    uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, sub.Camp, o.Turn);
                    bool candNonInt = !sub.DirectlyIntegrated;
                    bool shedNonInt = shed != null && !shed.DirectlyIntegrated;
                    if (shed == null
                        || (candNonInt && !shedNonInt)
                        || (candNonInt == shedNonInt && (sub.BandwidthCost > shed.BandwidthCost + 1e-9
                            || (Math.Abs(sub.BandwidthCost - shed.BandwidthCost) <= 1e-9
                                && (h < shedHash || (h == shedHash && sub.Camp < shed.Camp))))))
                    {
                        shed = sub;
                        shedHash = h;
                    }
                }
                if (shed != null)
                {
                    var clearOrder = new Order(OrderKind.IssueDirective, s.Id, target: shed.Camp, destination: -1, population: (int)SubordinateDirective.None);
                    if (OrderRules.Validate(o, clearOrder) == null)
                    {
                        chosen = (clearOrder, s.OverextensionRatio, "GovernanceEconomy: bandwidth hygiene sheds directive to curb overextension");
                        return true;
                    }
                }
            }

            // ---- 2. Cultural Shock Posture (Contract §7.2 & §5.3) ----
            bool inShock = s.RecentShockSeverity >= 0.30 || s.PolityLegitimacy < 0.45;
            if (inShock && subCount > 0)
            {
                if (M <= -0.15)
                {
                    // Mercantile / Corporate: clear heavy directives on non-integrated subordinates first.
                    ObservedSubordinateDto heavySub = null;
                    uint heavyHash = uint.MaxValue;
                    for (int i = 0; i < subCount; i++)
                    {
                        var sub = s.Subordinates[i];
                        if (sub == null || sub.DirectlyIntegrated) continue;
                        if (sub.DirectiveKind != (int)SubordinateDirective.TributeFocus
                            && sub.DirectiveKind != (int)SubordinateDirective.LevyMobilization) continue;
                        if (!DirectiveAllowed(sub.Camp, SubordinateDirective.None)) continue;
                        uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, sub.Camp, o.Turn);
                        if (heavySub == null
                            || sub.BandwidthCost > heavySub.BandwidthCost + 1e-9
                            || (Math.Abs(sub.BandwidthCost - heavySub.BandwidthCost) <= 1e-9
                                && (h < heavyHash || (h == heavyHash && sub.Camp < heavySub.Camp))))
                        {
                            heavySub = sub;
                            heavyHash = h;
                        }
                    }
                    if (heavySub != null)
                    {
                        var clearOrder = new Order(OrderKind.IssueDirective, s.Id, target: heavySub.Camp, destination: -1, population: (int)SubordinateDirective.None);
                        if (OrderRules.Validate(o, clearOrder) == null)
                        {
                            chosen = (clearOrder, 1.0 + s.RecentShockSeverity, "GovernanceEconomy: mercantile shock posture clears heavy directive");
                            return true;
                        }
                    }

                    // Else ease harsh vassal terms or activate copper patronage.
                    ObservedSubordinateDto easeSub = null;
                    uint easeHash = uint.MaxValue;
                    for (int i = 0; i < subCount; i++)
                    {
                        var sub = s.Subordinates[i];
                        if (sub == null) continue;
                        bool harshOrUneasy = sub.BurdenShare > 0.10 || sub.LoyaltyBand <= 2
                            || (!sub.WealthPatronageActive && s.CopperIngots >= 4.0);
                        if (!harshOrUneasy) continue;
                        uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, sub.Camp, o.Turn);
                        if (easeSub == null
                            || sub.LoyaltyBand < easeSub.LoyaltyBand
                            || (sub.LoyaltyBand == easeSub.LoyaltyBand && sub.BurdenShare > easeSub.BurdenShare + 1e-9)
                            || (sub.LoyaltyBand == easeSub.LoyaltyBand && Math.Abs(sub.BurdenShare - easeSub.BurdenShare) <= 1e-9
                                && (h < easeHash || (h == easeHash && sub.Camp < easeSub.Camp))))
                        {
                            easeSub = sub;
                            easeHash = h;
                        }
                    }
                    if (easeSub != null)
                    {
                        var easeOrder = new Order(OrderKind.RenegotiateOrSecede, s.Id, target: easeSub.Camp, destination: -1, population: 1);
                        if (OrderRules.Validate(o, easeOrder) == null)
                        {
                            chosen = (easeOrder, 0.9 + s.RecentShockSeverity, "GovernanceEconomy: mercantile shock posture eases subordinate terms");
                            return true;
                        }
                    }

                    // Else apply FortifyPriority under threat if bandwidth < 0.85.
                    if (s.OverextensionRatio < 0.85 && (underAcuteThreat || s.RecentRaidExposure >= 0.20))
                    {
                        int fortTarget = -1;
                        bool fortIntegrated = false;
                        double fortCost = double.PositiveInfinity;
                        uint fortHash = uint.MaxValue;
                        for (int i = 0; i < subCount; i++)
                        {
                            var sub = s.Subordinates[i];
                            if (sub == null || sub.DirectiveKind != (int)SubordinateDirective.None) continue;
                            if (!DirectiveAllowed(sub.Camp, SubordinateDirective.FortifyPriority)) continue;
                            if (ProjectedOmegaWithDirective(sub.Camp, SubordinateDirective.FortifyPriority, sub.DirectlyIntegrated, sub.DirectiveKind) >= 0.95)
                                continue;
                            uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, sub.Camp, o.Turn);
                            if (fortTarget < 0
                                || (sub.DirectlyIntegrated && !fortIntegrated)
                                || (sub.DirectlyIntegrated == fortIntegrated && (sub.BandwidthCost < fortCost - 1e-9
                                    || (Math.Abs(sub.BandwidthCost - fortCost) <= 1e-9
                                        && (h < fortHash || (h == fortHash && sub.Camp < fortTarget))))))
                            {
                                fortTarget = sub.Camp;
                                fortIntegrated = sub.DirectlyIntegrated;
                                fortCost = sub.BandwidthCost;
                                fortHash = h;
                            }
                        }
                        if (fortTarget >= 0)
                        {
                            var fortOrder = new Order(OrderKind.IssueDirective, s.Id, target: fortTarget, destination: -1, population: (int)SubordinateDirective.FortifyPriority);
                            if (OrderRules.Validate(o, fortOrder) == null)
                            {
                                chosen = (fortOrder, 0.85 + threatLevel, "GovernanceEconomy: mercantile shock posture prioritizes border fortification");
                                return true;
                            }
                        }
                    }
                }
                else if (M >= 0.20)
                {
                    // Martial Warlord: mobilize levies or tighten tribute extraction under crisis.
                    if (s.OverextensionRatio < 1.0)
                    {
                        if (underAcuteThreat || threatLevel >= 0.25 || s.RecentRaidExposure >= 0.20)
                        {
                            ObservedSubordinateDto levySub = null;
                            uint levyHash = uint.MaxValue;
                            for (int i = 0; i < subCount; i++)
                            {
                                var sub = s.Subordinates[i];
                                if (sub == null || sub.LoyaltyBand < 2) continue;
                                if (sub.DirectiveKind == (int)SubordinateDirective.LevyMobilization) continue;
                                if (!DirectiveAllowed(sub.Camp, SubordinateDirective.LevyMobilization)) continue;
                                if (ProjectedOmegaWithDirective(sub.Camp, SubordinateDirective.LevyMobilization, sub.DirectlyIntegrated, sub.DirectiveKind) > 1.10)
                                    continue;
                                uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, sub.Camp, o.Turn);
                                bool candNone = sub.DirectiveKind == (int)SubordinateDirective.None;
                                bool curNone = levySub != null && levySub.DirectiveKind == (int)SubordinateDirective.None;
                                if (levySub == null
                                    || (sub.DirectlyIntegrated && !levySub.DirectlyIntegrated)
                                    || (sub.DirectlyIntegrated == levySub.DirectlyIntegrated && ((candNone && !curNone)
                                        || (candNone == curNone && (sub.LoyaltyBand > levySub.LoyaltyBand
                                            || (sub.LoyaltyBand == levySub.LoyaltyBand && (h < levyHash || (h == levyHash && sub.Camp < levySub.Camp))))))))
                                {
                                    levySub = sub;
                                    levyHash = h;
                                }
                            }
                            if (levySub != null)
                            {
                                var levyOrder = new Order(OrderKind.IssueDirective, s.Id, target: levySub.Camp, destination: -1, population: (int)SubordinateDirective.LevyMobilization);
                                if (OrderRules.Validate(o, levyOrder) == null)
                                {
                                    chosen = (levyOrder, 1.05 + threatLevel, "GovernanceEconomy: martial shock posture mobilizes subordinate levies");
                                    return true;
                                }
                            }
                        }

                        // Otherwise issue TributeFocus on a secure subordinate (FoodCondition >= 2 on integrated towns first).
                        int tribTarget = -1;
                        bool tribIntegrated = false;
                        bool tribUndirected = false;
                        uint tribHash = uint.MaxValue;
                        if (s.IntegratedSubordinates != null)
                        {
                            for (int i = 0; i < s.IntegratedSubordinates.Length; i++)
                            {
                                var isub = s.IntegratedSubordinates[i];
                                if (isub == null || isub.FoodCondition < 2 || isub.DeficitTurns > 0) continue;
                                if (isub.ActiveDirective == SubordinateDirective.TributeFocus) continue;
                                if (!DirectiveAllowed(isub.Camp, SubordinateDirective.TributeFocus)) continue;
                                if (ProjectedOmegaWithDirective(isub.Camp, SubordinateDirective.TributeFocus, true, (int)isub.ActiveDirective) > 1.10)
                                    continue;
                                bool undir = isub.ActiveDirective == SubordinateDirective.None;
                                uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, isub.Camp, o.Turn);
                                if (tribTarget < 0
                                    || (undir && !tribUndirected)
                                    || (undir == tribUndirected && (h < tribHash || (h == tribHash && isub.Camp < tribTarget))))
                                {
                                    tribTarget = isub.Camp;
                                    tribIntegrated = true;
                                    tribUndirected = undir;
                                    tribHash = h;
                                }
                            }
                        }
                        if (tribTarget < 0 && o.FoodCondition >= 2)
                        {
                            for (int i = 0; i < subCount; i++)
                            {
                                var sub = s.Subordinates[i];
                                if (sub == null || sub.DirectlyIntegrated || sub.ConsecutiveDefaults > 0) continue;
                                if (sub.DirectiveKind == (int)SubordinateDirective.TributeFocus) continue;
                                if (!DirectiveAllowed(sub.Camp, SubordinateDirective.TributeFocus)) continue;
                                if (ProjectedOmegaWithDirective(sub.Camp, SubordinateDirective.TributeFocus, false, sub.DirectiveKind) > 1.10)
                                    continue;
                                bool undir = sub.DirectiveKind == (int)SubordinateDirective.None;
                                uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, sub.Camp, o.Turn);
                                if (tribTarget < 0
                                    || (undir && !tribUndirected)
                                    || (undir == tribUndirected && (h < tribHash || (h == tribHash && sub.Camp < tribTarget))))
                                {
                                    tribTarget = sub.Camp;
                                    tribIntegrated = false;
                                    tribUndirected = undir;
                                    tribHash = h;
                                }
                            }
                        }
                        if (tribTarget >= 0)
                        {
                            var tribOrder = new Order(OrderKind.IssueDirective, s.Id, target: tribTarget, destination: -1, population: (int)SubordinateDirective.TributeFocus);
                            if (OrderRules.Validate(o, tribOrder) == null)
                            {
                                chosen = (tribOrder, 0.95 + s.RecentShockSeverity + (tribIntegrated ? 0.10 : 0.0),
                                    "GovernanceEconomy: martial shock posture enforces TributeFocus");
                                return true;
                            }
                        }
                    }

                    // Fallback punitive Enforce on dubious/defaulting vassal to reclaim prestige.
                    if (!suppressOffense && s.CanProjectCoercion && s.Nutrition >= 0.85 - 1e-9 && ownOffPower > 1e-6)
                    {
                        ObservedSubordinateDto enfSub = null;
                        uint enfHash = uint.MaxValue;
                        for (int i = 0; i < subCount; i++)
                        {
                            var sub = s.Subordinates[i];
                            if (sub == null || (sub.LoyaltyBand > 2 && sub.ConsecutiveDefaults <= 0)) continue;
                            if (contactsByCamp == null || !contactsByCamp.TryGetValue(sub.Camp, out var vk) || vk == null || vk.Moved || vk.Tile < 0)
                                continue;
                            int vd = o.Map.Distance(s.Tile, vk.Tile);
                            double dEst = vk.SailingCorridor ? vd * 0.50 : vk.RiverCorridor ? vd * 0.55 : vd * 1.15;
                            double pOff = ownOffPower * Math.Exp(-dEst / 5.5);
                            double vDef = EstimatePolityTargetDefense(vk, contactsByCamp);
                            if (pOff < Math.Max(vDef * 1.05, minCoercionProj * 1.10)) continue;
                            uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, sub.Camp, o.Turn);
                            if (enfSub == null
                                || sub.LoyaltyBand < enfSub.LoyaltyBand
                                || (sub.LoyaltyBand == enfSub.LoyaltyBand && (h < enfHash || (h == enfHash && sub.Camp < enfSub.Camp))))
                            {
                                enfSub = sub;
                                enfHash = h;
                            }
                        }
                        if (enfSub != null)
                        {
                            var enfOrder = new Order(OrderKind.RenegotiateOrSecede, s.Id, target: enfSub.Camp, destination: -1, population: 2);
                            if (OrderRules.Validate(o, enfOrder) == null)
                            {
                                chosen = (enfOrder, 0.90 + s.RecentShockSeverity, "GovernanceEconomy: martial shock posture punishes wavering vassal");
                                return true;
                            }
                        }
                    }
                }
            }

            // ---- 3. Civic-Gated Peaceful Direct Annexation (mode = 0, Compact Core < 6; Contract §7.3) ----
            if (s.CanDirectAnnexCivicGate
                && s.OverextensionRatio < 0.85
                && integratedCount < 6
                && s.GovernancePeacefulAnnexTargets != null
                && s.GovernancePeacefulAnnexTargets.Length > 0)
            {
                int bestTarget = -1;
                bool bestCorridor = false;
                double bestDist = double.PositiveInfinity;
                int bestLoyalty = -1;
                uint bestHash = uint.MaxValue;

                for (int i = 0; i < s.GovernancePeacefulAnnexTargets.Length; i++)
                {
                    int targetId = s.GovernancePeacefulAnnexTargets[i];
                    ObservedSubordinateDto sub = null;
                    for (int j = 0; j < subCount; j++)
                    {
                        if (s.Subordinates[j] != null && s.Subordinates[j].Camp == targetId)
                        {
                            sub = s.Subordinates[j];
                            break;
                        }
                    }
                    double dEff = EstimateSubEffectiveDistance(targetId, out bool corridor);
                    double priorCost = sub != null ? sub.BandwidthCost : 0.0;
                    double baseAnnex = 2.20 * (1.0 + 0.22 * dEff + 0.025 * dEff * dEff);
                    double dirAdd = sub != null && sub.DirectiveKind != (int)SubordinateDirective.None
                        ? EstimateDirectiveBandwidth((SubordinateDirective)sub.DirectiveKind, dEff, true) : 0.0;
                    double projOmega = (Math.Max(0.0, s.BandwidthLoad - priorCost) + baseAnnex + dirAdd) / bwCap;
                    if (projOmega >= 0.95) continue;

                    int loyBand = sub != null ? sub.LoyaltyBand : 3;
                    uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, targetId, o.Turn);
                    bool better = bestTarget < 0
                        || (corridor && !bestCorridor)
                        || (corridor == bestCorridor && (dEff < bestDist - 1e-9
                            || (Math.Abs(dEff - bestDist) <= 1e-9 && (loyBand > bestLoyalty
                                || (loyBand == bestLoyalty && (h < bestHash || (h == bestHash && targetId < bestTarget)))))));
                    if (better)
                    {
                        bestTarget = targetId;
                        bestCorridor = corridor;
                        bestDist = dEff;
                        bestLoyalty = loyBand;
                        bestHash = h;
                    }
                }
                if (bestTarget >= 0)
                {
                    var annexOrder = new Order(OrderKind.AnnexOrSubjugate, s.Id, target: bestTarget, destination: -1, population: (int)ConquestMode.PeacefulAnnex);
                    if (OrderRules.Validate(o, annexOrder) == null)
                    {
                        chosen = (annexOrder, 1.20 - 0.08 * bestDist + (bestCorridor ? 0.25 : 0.0),
                            "GovernanceEconomy: civic-gated peaceful direct annexation into compact core");
                        return true;
                    }
                }
            }

            // ---- 4. Targeted Direct Directives (Only When Spare Bandwidth < 0.85; Contract §7.4) ----
            if (s.OverextensionRatio < 0.85 && subCount > 0)
            {
                bool predatorThreat = maxPredatorBand >= 1 || underAcuteThreat || s.RecentRaidExposure >= 0.20;
                if (integratedCount > 0)
                {
                    // 4a: Fortify unfortified integrated border town under threat.
                    if (predatorThreat || threatLevel >= 0.20)
                    {
                        ObservedIntegratedSubordinateDto bestFort = null;
                        uint bestFortHash = uint.MaxValue;
                        for (int i = 0; i < integratedCount; i++)
                        {
                            var isub = s.IntegratedSubordinates[i];
                            if (isub == null || isub.FortificationTier != 0 || isub.ActiveDirective != SubordinateDirective.None) continue;
                            if (!DirectiveAllowed(isub.Camp, SubordinateDirective.FortifyPriority)) continue;
                            if (ProjectedOmegaWithDirective(isub.Camp, SubordinateDirective.FortifyPriority, true, 0) >= 0.94) continue;
                            uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, isub.Camp, o.Turn);
                            if (bestFort == null
                                || isub.EffectiveDistance < bestFort.EffectiveDistance - 1e-9
                                || (Math.Abs(isub.EffectiveDistance - bestFort.EffectiveDistance) <= 1e-9
                                    && (h < bestFortHash || (h == bestFortHash && isub.Camp < bestFort.Camp))))
                            {
                                bestFort = isub;
                                bestFortHash = h;
                            }
                        }
                        if (bestFort != null)
                        {
                            var ord = new Order(OrderKind.IssueDirective, s.Id, target: bestFort.Camp, destination: -1, population: (int)SubordinateDirective.FortifyPriority);
                            if (OrderRules.Validate(o, ord) == null)
                            {
                                chosen = (ord, 0.90, "GovernanceEconomy: FortifyPriority on unfortified integrated border town");
                                return true;
                            }
                        }
                    }

                    // 4b: ExportCopperOrCraft when capital needs ingots/crafts and integrated town has copper/smelters.
                    if (s.CopperIngots < 8.0)
                    {
                        ObservedIntegratedSubordinateDto bestExp = null;
                        double bestCopper = -1.0;
                        uint bestExpHash = uint.MaxValue;
                        for (int i = 0; i < integratedCount; i++)
                        {
                            var isub = s.IntegratedSubordinates[i];
                            if (isub == null || isub.ActiveDirective != SubordinateDirective.None) continue;
                            if (isub.CopperIngots < 1.0 && isub.SmelterCapacity <= 1e-6) continue;
                            if (!DirectiveAllowed(isub.Camp, SubordinateDirective.ExportCopperOrCraft)) continue;
                            if (ProjectedOmegaWithDirective(isub.Camp, SubordinateDirective.ExportCopperOrCraft, true, 0) >= 0.94) continue;
                            double capScore = isub.CopperIngots + isub.SmelterCapacity * 2.0;
                            uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, isub.Camp, o.Turn);
                            if (bestExp == null
                                || capScore > bestCopper + 1e-9
                                || (Math.Abs(capScore - bestCopper) <= 1e-9
                                    && (h < bestExpHash || (h == bestExpHash && isub.Camp < bestExp.Camp))))
                            {
                                bestExp = isub;
                                bestCopper = capScore;
                                bestExpHash = h;
                            }
                        }
                        if (bestExp != null)
                        {
                            var ord = new Order(OrderKind.IssueDirective, s.Id, target: bestExp.Camp, destination: -1, population: (int)SubordinateDirective.ExportCopperOrCraft);
                            if (OrderRules.Validate(o, ord) == null)
                            {
                                chosen = (ord, 0.85, "GovernanceEconomy: ExportCopperOrCraft from copper-producing integrated town");
                                return true;
                            }
                        }
                    }

                    // 4c: LevyMobilization on undirected integrated town under threat or martial preparation.
                    if (underAcuteThreat || (M >= 0.20 && threatLevel >= 0.15))
                    {
                        ObservedIntegratedSubordinateDto bestLevy = null;
                        uint bestLevyHash = uint.MaxValue;
                        for (int i = 0; i < integratedCount; i++)
                        {
                            var isub = s.IntegratedSubordinates[i];
                            if (isub == null || isub.ActiveDirective != SubordinateDirective.None) continue;
                            if (!DirectiveAllowed(isub.Camp, SubordinateDirective.LevyMobilization)) continue;
                            if (ProjectedOmegaWithDirective(isub.Camp, SubordinateDirective.LevyMobilization, true, 0) >= 0.94) continue;
                            uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, isub.Camp, o.Turn);
                            if (bestLevy == null
                                || isub.Population > bestLevy.Population
                                || (isub.Population == bestLevy.Population
                                    && (h < bestLevyHash || (h == bestLevyHash && isub.Camp < bestLevy.Camp))))
                            {
                                bestLevy = isub;
                                bestLevyHash = h;
                            }
                        }
                        if (bestLevy != null)
                        {
                            var ord = new Order(OrderKind.IssueDirective, s.Id, target: bestLevy.Camp, destination: -1, population: (int)SubordinateDirective.LevyMobilization);
                            if (OrderRules.Validate(o, ord) == null)
                            {
                                chosen = (ord, 0.80 + threatLevel, "GovernanceEconomy: LevyMobilization on integrated town under threat");
                                return true;
                            }
                        }
                    }

                    // 4d: TributeFocus on well-fed integrated town for martial/extractive capitals with spare bandwidth.
                    if (M >= 0.15)
                    {
                        ObservedIntegratedSubordinateDto bestTrib = null;
                        uint bestTribHash = uint.MaxValue;
                        for (int i = 0; i < integratedCount; i++)
                        {
                            var isub = s.IntegratedSubordinates[i];
                            if (isub == null || isub.ActiveDirective != SubordinateDirective.None) continue;
                            if (isub.FoodCondition < 2 || isub.DeficitTurns > 0) continue;
                            if (!DirectiveAllowed(isub.Camp, SubordinateDirective.TributeFocus)) continue;
                            if (ProjectedOmegaWithDirective(isub.Camp, SubordinateDirective.TributeFocus, true, 0) >= 0.92) continue;
                            uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, isub.Camp, o.Turn);
                            if (bestTrib == null
                                || isub.Population > bestTrib.Population
                                || (isub.Population == bestTrib.Population
                                    && (h < bestTribHash || (h == bestTribHash && isub.Camp < bestTrib.Camp))))
                            {
                                bestTrib = isub;
                                bestTribHash = h;
                            }
                        }
                        if (bestTrib != null)
                        {
                            var ord = new Order(OrderKind.IssueDirective, s.Id, target: bestTrib.Camp, destination: -1, population: (int)SubordinateDirective.TributeFocus);
                            if (OrderRules.Validate(o, ord) == null)
                            {
                                chosen = (ord, 0.76, "GovernanceEconomy: TributeFocus on secure integrated town");
                                return true;
                            }
                        }
                    }
                }

                // 4e: Targeted directives on outer loyal indirect vassals when spare bandwidth < 0.85.
                {
                    int bestVassal = -1;
                    SubordinateDirective bestDir = SubordinateDirective.None;
                    double bestVassalScore = double.NegativeInfinity;
                    uint bestVassalHash = uint.MaxValue;
                    for (int i = 0; i < subCount; i++)
                    {
                        var sub = s.Subordinates[i];
                        if (sub == null || sub.DirectlyIntegrated || sub.LoyaltyBand < 2 || sub.DirectiveKind != (int)SubordinateDirective.None)
                            continue;
                        // Peaceful capitals avoid micromanaging lukewarm indirect vassals.
                        if (M < 0.15 && sub.LoyaltyBand < 3) continue;
                        SubordinateDirective desired = SubordinateDirective.None;
                        double sc = 0.0;
                        if (underAcuteThreat || threatLevel >= 0.25)
                        {
                            if (M >= 0.15 && DirectiveAllowed(sub.Camp, SubordinateDirective.LevyMobilization))
                            {
                                desired = SubordinateDirective.LevyMobilization;
                                sc = 0.75 + 0.1 * sub.LoyaltyBand;
                            }
                            else if (DirectiveAllowed(sub.Camp, SubordinateDirective.FortifyPriority))
                            {
                                desired = SubordinateDirective.FortifyPriority;
                                sc = 0.70 + 0.1 * sub.LoyaltyBand;
                            }
                        }
                        else if (s.CopperIngots < 8.0 && DirectiveAllowed(sub.Camp, SubordinateDirective.ExportCopperOrCraft)
                            && contactsByCamp != null && contactsByCamp.TryGetValue(sub.Camp, out var vk) && vk != null && vk.CopperArmingBand >= 1)
                        {
                            desired = SubordinateDirective.ExportCopperOrCraft;
                            sc = 0.65 + 0.1 * vk.CopperArmingBand;
                        }
                        else if (M >= 0.25 && sub.LoyaltyBand >= 3 && sub.ConsecutiveDefaults == 0
                            && DirectiveAllowed(sub.Camp, SubordinateDirective.TributeFocus))
                        {
                            desired = SubordinateDirective.TributeFocus;
                            sc = 0.62 + 0.08 * sub.LoyaltyBand;
                        }
                        if (desired == SubordinateDirective.None) continue;
                        if (ProjectedOmegaWithDirective(sub.Camp, desired, false, 0) >= 0.90) continue;

                        uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, sub.Camp, o.Turn);
                        if (bestVassal < 0
                            || sc > bestVassalScore + 1e-9
                            || (Math.Abs(sc - bestVassalScore) <= 1e-9
                                && (h < bestVassalHash || (h == bestVassalHash && sub.Camp < bestVassal))))
                        {
                            bestVassal = sub.Camp;
                            bestDir = desired;
                            bestVassalScore = sc;
                            bestVassalHash = h;
                        }
                    }
                    if (bestVassal >= 0 && bestDir != SubordinateDirective.None)
                    {
                        var ord = new Order(OrderKind.IssueDirective, s.Id, target: bestVassal, destination: -1, population: (int)bestDir);
                        if (OrderRules.Validate(o, ord) == null)
                        {
                            chosen = (ord, bestVassalScore, "GovernanceEconomy: targeted directive " + bestDir + " on loyal subordinate");
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool TryDecideGovernanceConquestOrder(
            AgentObservation o, SettlementObservation s, Mandate m,
            bool isVillage, double p, double M, bool suppressOffense,
            double ownOffPower, double minCoercionProj,
            Dictionary<int, SettlementContactObservation> contactsByCamp,
            HashSet<int> tradePartners,
            Dictionary<int, double> kinAffinityByPlayer,
            HashSet<int> subordinateSet,
            out (Order Order, double Score, string Components) chosen)
        {
            chosen = default;
            if (o == null || !o.GovernanceEnabled || s == null || s.Population <= 0 || s.OverlordCamp >= 0)
                return false;
            // Strict peaceful trade-hub restraint (Contract §7.5): M < 0.10 NEVER emits conquest modes.
            if (M < 0.10) return false;
            if (suppressOffense || !isVillage || !s.CanProjectCoercion
                || s.FreePopulation < o.MinimumCamp
                || s.Nutrition < 0.85 - 1e-9
                || s.CampDeficitTurns > 0
                || (s.Id == o.CampId && o.DeficitTurns > 0)
                || s.GovernanceConquestTargets == null
                || s.GovernanceConquestTargets.Length == 0
                || !(ownOffPower > 1e-6))
                return false;

            int subCount = s.Subordinates != null ? s.Subordinates.Length : 0;
            int integratedCount = s.IntegratedSubordinates != null ? s.IntegratedSubordinates.Length : 0;
            double bwCap = Math.Max(0.25, s.BandwidthCapacity);
            double annexMaxDist = o.AnnexMaxEffectiveDistance > 0.0 ? o.AnnexMaxEffectiveDistance : 4.0;

            // 5A: Mature Stratified-Martial Proto-State (mode = 1, ConquerAnnex into compact inner core).
            // Falls through cleanly to 5B outer-ring ConquerHarshSubjugate when no inner-core ConquerAnnex target matches!
            if (s.CanDirectAnnexCivicGate && M >= 0.15 && s.OverextensionRatio < 0.80 && integratedCount < 6)
            {
                int bestTarget = -1;
                double bestScore = double.NegativeInfinity;
                uint bestHash = uint.MaxValue;
                for (int i = 0; i < s.GovernanceConquestTargets.Length; i++)
                {
                    var ct = s.GovernanceConquestTargets[i];
                    if (ct == null || (ct.AllowedModeMask & (1 << (int)ConquestMode.ConquerAnnex)) == 0) continue;
                    if (contactsByCamp == null || !contactsByCamp.TryGetValue(ct.Camp, out var t)) continue;
                    if (t == null || t.Moved || t.Tile < 0 || t.Owner == o.Player) continue;
                    if (tradePartners != null && tradePartners.Contains(ct.Camp) && M < 0.35 && t.PredatorBand < 3) continue;

                    double perceivedOff = ownOffPower * Math.Exp(-ct.EffectiveDistance / 5.5);
                    if (perceivedOff < minCoercionProj * 1.15) continue;
                    double dEst = EstimatePolityTargetDefense(t, contactsByCamp);
                    if (perceivedOff < 1.55 * dEst) continue;

                    double annexCost = 2.20 * (1.0 + 0.22 * ct.EffectiveDistance + 0.025 * ct.EffectiveDistance * ct.EffectiveDistance);
                    double projOmega = (s.BandwidthLoad + annexCost) / bwCap;
                    if (projOmega >= 0.98) continue;

                    double kinPen = (kinAffinityByPlayer != null && kinAffinityByPlayer.TryGetValue(t.Owner, out double ka)) ? 0.50 * ka : 0.0;
                    double score = Math.Min(3.0, perceivedOff / Math.Max(1.0, dEst)) * 0.55
                        + (ct.RiverCorridor || ct.SailingCorridor ? 0.35 : 0.0)
                        + 0.20 * Math.Max(1, t.WealthBand)
                        - 0.10 * ct.EffectiveDistance - kinPen;
                    uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, ct.Camp, o.Turn);
                    if (bestTarget < 0
                        || score > bestScore + 1e-9
                        || (Math.Abs(score - bestScore) <= 1e-9 && (h < bestHash || (h == bestHash && ct.Camp < bestTarget))))
                    {
                        bestTarget = ct.Camp;
                        bestScore = score;
                        bestHash = h;
                    }
                }
                if (bestTarget >= 0)
                {
                    var ord = new Order(OrderKind.AnnexOrSubjugate, s.Id, target: bestTarget, destination: -1, population: (int)ConquestMode.ConquerAnnex);
                    if (OrderRules.Validate(o, ord) == null)
                    {
                        chosen = (ord, bestScore, "GovernanceEconomy: proto-state ConquerAnnex campaign into compact core");
                        return true;
                    }
                }
            }

            // 5B-Mode 2: Early / Low-Civic Aggressive Warlord ConquerNucleate (synoecism).
            if (!s.CanDirectAnnexCivicGate && M >= 0.35 && s.CrowdingMortalityRate < 0.04)
            {
                int ownSizeBand = OwnSizeBand(s.Population);
                int bestNuc = -1;
                double bestNucScore = double.NegativeInfinity;
                uint bestNucHash = uint.MaxValue;
                for (int i = 0; i < s.GovernanceConquestTargets.Length; i++)
                {
                    var ct = s.GovernanceConquestTargets[i];
                    if (ct == null || (ct.AllowedModeMask & (1 << (int)ConquestMode.ConquerNucleate)) == 0) continue;
                    if (contactsByCamp == null || !contactsByCamp.TryGetValue(ct.Camp, out var t)) continue;
                    if (t == null || t.Moved || t.Tile < 0 || t.Owner == o.Player) continue;
                    if (t.SizeBand <= 0 || t.SizeBand > ownSizeBand || t.FortificationBand > 1) continue;
                    if (tradePartners != null && tradePartners.Contains(ct.Camp) && M < 0.50 && t.PredatorBand < 3) continue;

                    double perceivedOff = ownOffPower * Math.Exp(-ct.EffectiveDistance / 5.5);
                    if (perceivedOff < minCoercionProj * 1.15) continue;
                    double dEst = EstimatePolityTargetDefense(t, contactsByCamp);
                    if (perceivedOff < 1.50 * dEst) continue;

                    double kinPen = (kinAffinityByPlayer != null && kinAffinityByPlayer.TryGetValue(t.Owner, out double ka)) ? 0.55 * ka : 0.0;
                    double softBonus = (t.FortificationBand == 0 ? 0.30 : 0.0) + (t.SizeBand < ownSizeBand ? 0.25 : 0.0);
                    double score = Math.Min(3.5, perceivedOff / Math.Max(1.0, dEst)) * 0.55
                        + softBonus
                        + (ct.RiverCorridor || ct.SailingCorridor ? 0.25 : 0.0)
                        - 0.08 * ct.EffectiveDistance - kinPen;
                    uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, ct.Camp, o.Turn);
                    if (bestNuc < 0
                        || score > bestNucScore + 1e-9
                        || (Math.Abs(score - bestNucScore) <= 1e-9 && (h < bestNucHash || (h == bestNucHash && ct.Camp < bestNuc))))
                    {
                        bestNuc = ct.Camp;
                        bestNucScore = score;
                        bestNucHash = h;
                    }
                }
                if (bestNuc >= 0)
                {
                    var ord = new Order(OrderKind.AnnexOrSubjugate, s.Id, target: bestNuc, destination: -1, population: (int)ConquestMode.ConquerNucleate);
                    if (OrderRules.Validate(o, ord) == null)
                    {
                        chosen = (ord, bestNucScore, "GovernanceEconomy: early warlord ConquerNucleate (synoecism)");
                        return true;
                    }
                }
            }

            // 5B-Mode 3: ConquerHarshSubjugate (early martial/copper warlords AND mature martial capitals building outer vassal rings).
            bool harshWarlordEligible = M >= 0.25 && (p >= -0.25 || s.RetinuePopulation >= 10 || s.CopperWeapons >= 3.0);
            if (harshWarlordEligible && s.OverextensionRatio < 1.10 && subCount < o.MaxTributariesPerOverlord)
            {
                int bestHarsh = -1;
                double bestHarshScore = double.NegativeInfinity;
                uint bestHarshHash = uint.MaxValue;
                double reqMult = 1.40 - 0.15 * M;
                for (int i = 0; i < s.GovernanceConquestTargets.Length; i++)
                {
                    var ct = s.GovernanceConquestTargets[i];
                    if (ct == null || (ct.AllowedModeMask & (1 << (int)ConquestMode.ConquerHarshSubjugate)) == 0) continue;
                    if (subordinateSet != null && subordinateSet.Contains(ct.Camp)) continue;
                    // Mature civic proto-states reserve mode 3 for outer-ring targets or tight bandwidth / full core.
                    if (s.CanDirectAnnexCivicGate
                        && ct.EffectiveDistance <= annexMaxDist + 1e-9
                        && s.OverextensionRatio < 0.70
                        && integratedCount < 6
                        && (ct.AllowedModeMask & (1 << (int)ConquestMode.ConquerAnnex)) != 0)
                        continue;
                    if (contactsByCamp == null || !contactsByCamp.TryGetValue(ct.Camp, out var t)) continue;
                    if (t == null || t.Moved || t.Tile < 0 || t.Owner == o.Player) continue;
                    if (tradePartners != null && tradePartners.Contains(ct.Camp) && M < 0.40 && t.PredatorBand < 2) continue;

                    double perceivedOff = ownOffPower * Math.Exp(-ct.EffectiveDistance / 5.5);
                    if (perceivedOff < minCoercionProj * 1.15) continue;
                    double dEst = EstimatePolityTargetDefense(t, contactsByCamp);
                    if (perceivedOff < reqMult * dEst) continue;

                    double kinPen = (kinAffinityByPlayer != null && kinAffinityByPlayer.TryGetValue(t.Owner, out double ka)) ? 0.50 * ka : 0.0;
                    double ringBonus = s.CanDirectAnnexCivicGate && integratedCount > 0 ? 0.20 : 0.0;
                    double score = Math.Min(3.0, perceivedOff / Math.Max(1.0, dEst)) * 0.50
                        + 0.25 * Math.Max(1, t.WealthBand)
                        + 0.15 * Math.Max(1, t.SizeBand)
                        + ringBonus
                        - 0.06 * ct.EffectiveDistance - kinPen;
                    uint h = Numbers.Hash(o.PolicySeed, GovernanceEconomy.GovernancePolicyStream, ct.Camp, o.Turn);
                    if (bestHarsh < 0
                        || score > bestHarshScore + 1e-9
                        || (Math.Abs(score - bestHarshScore) <= 1e-9 && (h < bestHarshHash || (h == bestHarshHash && ct.Camp < bestHarsh))))
                    {
                        bestHarsh = ct.Camp;
                        bestHarshScore = score;
                        bestHarshHash = h;
                    }
                }
                if (bestHarsh >= 0)
                {
                    var ord = new Order(OrderKind.AnnexOrSubjugate, s.Id, target: bestHarsh, destination: -1, population: (int)ConquestMode.ConquerHarshSubjugate);
                    if (OrderRules.Validate(o, ord) == null)
                    {
                        chosen = (ord, bestHarshScore, s.CanDirectAnnexCivicGate
                            ? "GovernanceEconomy: proto-state outer-ring ConquerHarshSubjugate campaign"
                            : "GovernanceEconomy: early warlord ConquerHarshSubjugate campaign");
                        return true;
                    }
                }
            }

            return false;
        }
        private static Order Select(AgentObservation o, List<Candidate> candidates, DecisionTrace trace)
        {
            candidates = candidates.Where(c => OrderRules.Validate(o, c.Order) == null).ToList();
            if (candidates.Count == 0) return new Order(OrderKind.NoOp, o.CampId);
            var best = candidates.OrderByDescending(c => c.Score).ThenBy(c => Numbers.Hash(o.PolicySeed, 91, c.Order.Entity ^ c.Order.Target ^ c.Order.Destination, o.Turn)).ThenBy(c => c.Order.ToString(), StringComparer.Ordinal).First();
            foreach (var c in candidates) trace.Candidates.Add(new CandidateTrace { Plan = c.Order.ToString(), Score = c.Score, Components = c.Components, Selected = c == best });
            return best.Order;
        }

        private const int MaxActiveScoutsPerCamp = 1;
        private const int ScoutCampSafetyMargin = 4;
        private const int MinimumScoutPopulation = 2;
        private const int MaximumScoutPopulation = 4;

        private readonly struct KnownStaticTile
        {
            public readonly int Id, ElevationLevel, RidgeMask;
            public readonly EnvironmentKind Environment;
            public readonly Relief Relief;
            public readonly WaterKind WaterBody;
            public readonly bool Land, Aquatic, River;
            public readonly TileObservation Visible;

            public KnownStaticTile(TileObservation t)
            {
                Id = t.Id; ElevationLevel = t.ElevationLevel; RidgeMask = t.RidgeMask;
                Environment = t.Environment; Relief = t.Relief; WaterBody = t.WaterBody;
                Land = t.Land; Aquatic = t.Aquatic; River = t.River; Visible = t;
            }

            public KnownStaticTile(RememberedTileObservation t)
            {
                Id = t.Id; ElevationLevel = t.ElevationLevel; RidgeMask = t.RidgeMask;
                Environment = t.Environment; Relief = t.Relief; WaterBody = t.WaterBody;
                Land = t.Land; Aquatic = t.Aquatic; River = t.River; Visible = null;
            }
        }

        private static bool TryGetKnownTile(AgentObservation o, int tile, out KnownStaticTile known)
        {
            if (o.Tiles.TryGetValue(tile, out var live)) { known = new KnownStaticTile(live); return true; }
            if (o.RememberedTiles != null && o.RememberedTiles.TryGetValue(tile, out var rem)) { known = new KnownStaticTile(rem); return true; }
            known = default;
            return false;
        }

        private static bool CanTraverseKnown(AgentObservation o, KnownStaticTile k)
            => k.ElevationLevel < 10 && (k.Land || (o.Watercraft && k.Environment == EnvironmentKind.Shallows));

        private static ScoutObjective MapScoutObjective(InformationNeedKind kind)
        {
            switch (kind)
            {
                case InformationNeedKind.MaterialSearch: return ScoutObjective.MaterialSearch;
                case InformationNeedKind.PastureSearch: return ScoutObjective.PastureSearch;
                case InformationNeedKind.WaterSearch: return ScoutObjective.WaterSearch;
                case InformationNeedKind.SettlementSiteSearch: return ScoutObjective.SettlementSiteSearch;
                default: return ScoutObjective.None;
            }
        }

        private static bool IsNeedSatisfied(SettlementObservation s, InformationNeed need)
        {
            if (s == null || need == null) return true;
            switch (need.Kind)
            {
                case InformationNeedKind.MaterialSearch:
                    return s.ExpeditionSites != null && s.ExpeditionSites.Any(site => site != null && site.Material == need.Material && site.ObservedBand > 0);
                case InformationNeedKind.SettlementSiteSearch:
                    return s.FissionDestination >= 0 || need.TargetHintTile >= 0;
                case InformationNeedKind.PastureSearch:
                    return false;
                case InformationNeedKind.WaterSearch:
                    return need.TargetHintTile >= 0;
                default:
                    return true;
            }
        }

        private static InformationNeed TopActionableNeed(AgentObservation o, SettlementObservation s, ScoutObjective? filterObjective = null)
        {
            if (s?.InformationNeeds == null || s.InformationNeeds.Length == 0) return null;
            InformationNeed best = null;
            for (int i = 0; i < s.InformationNeeds.Length; i++)
            {
                var n = s.InformationNeeds[i];
                if (n == null || n.Kind == InformationNeedKind.ContactRouteSearch) continue;
                var obj = MapScoutObjective(n.Kind);
                if (obj == ScoutObjective.None) continue;
                if (filterObjective.HasValue && obj != filterObjective.Value) continue;
                if (n.Urgency < o.ScoutUrgencyThreshold - 1e-12) continue;
                if (IsNeedSatisfied(s, n)) continue;
                if (best == null
                    || n.Urgency > best.Urgency + 1e-12
                    || (Math.Abs(n.Urgency - best.Urgency) <= 1e-12
                        && ((int)n.Kind < (int)best.Kind
                            || ((int)n.Kind == (int)best.Kind && (int)n.Material < (int)best.Material))))
                {
                    best = n;
                }
            }
            return best;
        }

        private static int ScoutMaxRange(AgentObservation o, SettlementObservation s, ScoutObjective objective)
        {
            switch (objective)
            {
                case ScoutObjective.MaterialSearch:
                    return Math.Max(2, Math.Min(8, s.EffectiveExpeditionRange > 0 ? s.EffectiveExpeditionRange : 4));
                case ScoutObjective.PastureSearch:
                    return Math.Max(4, Math.Min(6, s.PastureMaximumDistance > 0 ? s.PastureMaximumDistance : 4));
                case ScoutObjective.WaterSearch:
                    return Math.Max(4, Math.Min(6, o.SupplyRange + 2));
                case ScoutObjective.SettlementSiteSearch:
                    return Math.Min(6, Math.Max(o.MinimumCampSpacing + 2, 5));
                default:
                    return 4;
            }
        }

        private static HashSet<int> RecentSurveyedSet(AgentObservation o)
        {
            var result = new HashSet<int>();
            if (o.SurveyedTiles == null || o.SurveyedTiles.Length == 0) return result;
            double maxAgeDays = o.SurveyMemoryYears * o.DaysPerYear + 1e-8;
            for (int i = 0; i < o.SurveyedTiles.Length; i++)
            {
                var s = o.SurveyedTiles[i];
                if (s != null && o.Days - s.SurveyedDays <= maxAgeDays)
                    result.Add(s.Tile);
            }
            return result;
        }

        private static Dictionary<int, int> BuildKnownHomeCosts(AgentObservation o, int homeTile, int maxCost, int stopAtTile = -1)
        {
            var costs = new Dictionary<int, int> { { homeTile, 0 } };
            var heap = new List<(int Tile, int Cost)> { (homeTile, 0) };
            bool Less((int Tile, int Cost) a, (int Tile, int Cost) b)
                => a.Cost < b.Cost || (a.Cost == b.Cost && a.Tile < b.Tile);
            void Push((int Tile, int Cost) item)
            {
                heap.Add(item);
                int i = heap.Count - 1;
                while (i > 0)
                {
                    int parent = (i - 1) >> 1;
                    if (!Less(heap[i], heap[parent])) break;
                    var tmp = heap[parent];
                    heap[parent] = heap[i];
                    heap[i] = tmp;
                    i = parent;
                }
            }
            (int Tile, int Cost) Pop()
            {
                var top = heap[0];
                int last = heap.Count - 1;
                heap[0] = heap[last];
                heap.RemoveAt(last);
                int i = 0;
                int count = heap.Count;
                while (true)
                {
                    int left = (i << 1) + 1;
                    if (left >= count) break;
                    int right = left + 1;
                    int smallest = (right < count && Less(heap[right], heap[left])) ? right : left;
                    if (!Less(heap[smallest], heap[i])) break;
                    var tmp = heap[i];
                    heap[i] = heap[smallest];
                    heap[smallest] = tmp;
                    i = smallest;
                }
                return top;
            }

            while (heap.Count > 0)
            {
                var cur = Pop();
                if (costs.TryGetValue(cur.Tile, out int known) && cur.Cost > known) continue;
                if (stopAtTile >= 0 && cur.Tile == stopAtTile) break;
                if (cur.Cost >= maxCost) continue;
                foreach (int nb in o.Map.Neighbors(cur.Tile).OrderBy(n => n))
                {
                    if (!TryGetKnownTile(o, nb, out var k) || !CanTraverseKnown(o, k)) continue;
                    int step = k.Aquatic ? o.WaterMovementCost : 1;
                    int nextCost = cur.Cost + step;
                    if (nextCost > maxCost) continue;
                    if (!costs.TryGetValue(nb, out int prev) || nextCost < prev)
                    {
                        costs[nb] = nextCost;
                        Push((nb, nextCost));
                    }
                }
            }
            return costs;
        }

        private static int KnownCostOrHex(Dictionary<int, int> homeCosts, HexMap map, int tile, int homeTile)
            => homeCosts.TryGetValue(tile, out int c) ? c : map.Distance(tile, homeTile);

        private static double StaticClueScore(AgentObservation o, KnownStaticTile k, ScoutObjective objective, MaterialId targetMaterial, int homeTile)
        {
            double score = 0;
            bool HasAdjacentKnownFreshwaterOrRiver()
            {
                foreach (int nb in o.Map.Neighbors(k.Id))
                    if (TryGetKnownTile(o, nb, out var nk) && (nk.WaterBody == WaterKind.Freshwater || nk.River))
                        return true;
                return false;
            }

            switch (objective)
            {
                case ScoutObjective.MaterialSearch:
                    if (targetMaterial == MaterialId.Stone)
                    {
                        if (k.Relief == Relief.Highland || k.Relief == Relief.Mountain) score += 1.4;
                        else if (k.Relief == Relief.Hills) score += 1.0;
                        if (k.RidgeMask > 0) score += 0.5;
                        if (k.ElevationLevel >= 5 && k.ElevationLevel < 10) score += 0.3;
                        if (k.Environment == EnvironmentKind.Desert || k.Environment == EnvironmentKind.Grassland) score += 0.2;
                    }
                    else if (targetMaterial == MaterialId.Clay)
                    {
                        if (k.River) score += 1.5;
                        if (HasAdjacentKnownFreshwaterOrRiver()) score += 0.8;
                        if (k.Relief == Relief.Lowland) score += 0.7;
                        if (k.Environment == EnvironmentKind.Temperate || k.Environment == EnvironmentKind.Tropical) score += 0.4;
                    }
                    else if (targetMaterial == MaterialId.Wood)
                    {
                        if (k.Environment == EnvironmentKind.Temperate || k.Environment == EnvironmentKind.Tropical) score += 1.2;
                        else if (k.Environment == EnvironmentKind.Cold) score += 0.6;
                        if (k.Visible != null)
                        {
                            if (k.Visible.CurrentVegetation == VegetationTier.High) score += 1.0;
                            else if (k.Visible.CurrentVegetation == VegetationTier.Medium) score += 0.5;
                        }
                        if (k.River) score += 0.3;
                        if (k.Environment == EnvironmentKind.Ice || k.Environment == EnvironmentKind.Desert) score -= 0.6;
                    }
                    else if (targetMaterial == MaterialId.Copper)
                    {
                        if (k.Relief == Relief.Highland || k.Relief == Relief.Mountain) score += 1.5;
                        else if (k.Relief == Relief.Hills) score += 1.1;
                        if (k.RidgeMask > 0) score += 0.7;
                        if (k.ElevationLevel >= 5 && k.ElevationLevel < 10) score += 0.4;
                    }
                    break;
                case ScoutObjective.PastureSearch:
                    if (k.Environment == EnvironmentKind.Grassland) score += 1.4;
                    else if (k.Environment == EnvironmentKind.Temperate) score += 0.9;
                    if (k.Relief == Relief.Lowland || k.Relief == Relief.Hills) score += 0.6;
                    if (k.River) score += 0.5;
                    if (k.Environment == EnvironmentKind.Ice || k.Environment == EnvironmentKind.Desert) score -= 0.7;
                    if (k.Visible != null) score += 0.25 * k.Visible.PotentialFood;
                    break;
                case ScoutObjective.WaterSearch:
                    if (k.River) score += 1.8;
                    if (k.WaterBody == WaterKind.Freshwater || HasAdjacentKnownFreshwaterOrRiver()) score += 1.4;
                    if (k.Relief == Relief.Lowland) score += 0.6;
                    if (k.Environment == EnvironmentKind.Temperate || k.Environment == EnvironmentKind.Tropical) score += 0.5;
                    if (k.Environment == EnvironmentKind.Desert && !k.River) score -= 0.3;
                    if (k.Visible != null) score += (k.Visible.Oasis ? 2.0 : 0.0) + 0.4 * k.Visible.Freshwater;
                    break;
                case ScoutObjective.SettlementSiteSearch:
                    if (o.Map.Distance(k.Id, homeTile) < o.MinimumCampSpacing) score -= 2.0;
                    if (k.Relief == Relief.Lowland) score += 1.0;
                    else if (k.Relief == Relief.Hills) score += 0.5;
                    if (k.Environment == EnvironmentKind.Temperate || k.Environment == EnvironmentKind.Grassland) score += 1.2;
                    else if (k.Environment == EnvironmentKind.Tropical) score += 0.8;
                    if (k.River || HasAdjacentKnownFreshwaterOrRiver()) score += 1.2;
                    if (k.Environment == EnvironmentKind.Ice || k.Environment == EnvironmentKind.Desert) score -= 1.0;
                    if (k.Visible != null) score += 0.25 * k.Visible.Food + 0.25 * k.Visible.Freshwater;
                    if (o.Settlements != null && o.DiscoveredDistantSources != null && o.DiscoveredDistantSources.Length > 0)
                    {
                        bool hasCopperWorking = false;
                        bool hasLocalCopper = false;
                        bool matchedHome = false;
                        for (int si = 0; si < o.Settlements.Count; si++)
                        {
                            var st = o.Settlements[si];
                            if (st == null) continue;
                            if (!hasCopperWorking && st.Technologies != null && Array.IndexOf(st.Technologies, NeolithicTech.CopperWorking) >= 0)
                                hasCopperWorking = true;
                            if (st.Tile == homeTile)
                            {
                                matchedHome = true;
                                if (st.MaterialSources != null)
                                {
                                    for (int mi = 0; mi < st.MaterialSources.Length; mi++)
                                    {
                                        var ms = st.MaterialSources[mi];
                                        if (ms != null && ms.Material == MaterialId.Copper && ms.Available > 1e-9)
                                        {
                                            hasLocalCopper = true;
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                        if (!matchedHome)
                        {
                            for (int si = 0; si < o.Settlements.Count && !hasLocalCopper; si++)
                            {
                                var st = o.Settlements[si];
                                if (st?.MaterialSources == null) continue;
                                for (int mi = 0; mi < st.MaterialSources.Length; mi++)
                                {
                                    var ms = st.MaterialSources[mi];
                                    if (ms != null && ms.Material == MaterialId.Copper && ms.Available > 1e-9)
                                    {
                                        hasLocalCopper = true;
                                        break;
                                    }
                                }
                            }
                        }
                        if (hasCopperWorking && !hasLocalCopper)
                        {
                            for (int di = 0; di < o.DiscoveredDistantSources.Length; di++)
                            {
                                var ds = o.DiscoveredDistantSources[di];
                                if (ds != null && ds.Material == MaterialId.Copper && ds.ObservedBand > 0 && o.Map.Distance(k.Id, ds.Tile) <= 1)
                                {
                                    score += 0.6;
                                    break;
                                }
                            }
                        }
                    }
                    break;
            }
            return score;
        }

        private static bool TryPickInitialScoutTarget(AgentObservation o, SettlementObservation s, ScoutObjective objective, MaterialId targetMaterial, int scoutPop, out int targetTile)
        {
            targetTile = -1;
            int maxRange = ScoutMaxRange(o, s, objective);
            int minDist = objective == ScoutObjective.WaterSearch ? 1 : 2;
            bool canLeaveSupply = s.ProvisionSurplusFood >= scoutPop * o.ConsumptionPerTurn * 1.0;
            int maxReachCost = canLeaveSupply ? maxRange : Math.Min(maxRange, o.SupplyRange);
            if (maxReachCost <= 0) return false;

            var homeKnownCost = BuildKnownHomeCosts(o, s.Tile, maxReachCost);
            var surveyed = RecentSurveyedSet(o);
            var legalFirstSteps = new List<int>();
            bool anyImmediateFirstStep = false;
            foreach (int step in o.Map.Radius(s.Tile, o.HunterMovement).OrderBy(n => n))
            {
                if (step == s.Tile) continue;
                if (!Reach(o, s.Tile, step, true)) continue;
                if (!homeKnownCost.TryGetValue(step, out int stepCost) || stepCost <= 0 || stepCost > maxReachCost) continue;
                legalFirstSteps.Add(step);
                if (!anyImmediateFirstStep)
                {
                    foreach (int u in o.Map.Radius(step, o.ProspectRadius))
                    {
                        int du = o.Map.Distance(s.Tile, u);
                        if (du < minDist || du > maxRange || surveyed.Contains(u)) continue;
                        if (TryGetKnownTile(o, u, out var uk) && !CanTraverseKnown(o, uk)) continue;
                        anyImmediateFirstStep = true;
                        break;
                    }
                }
                if (!anyImmediateFirstStep)
                {
                    foreach (int u in o.Map.Radius(step, 2))
                    {
                        if (o.Map.Distance(s.Tile, u) > maxRange + 1) continue;
                        if (!o.Tiles.ContainsKey(u) && (o.RememberedTiles == null || !o.RememberedTiles.ContainsKey(u)))
                        {
                            anyImmediateFirstStep = true;
                            break;
                        }
                    }
                }
            }
            if (legalFirstSteps.Count == 0) return false;

            bool HasReachableOutwardAccess(int tile, int accessRadius)
            {
                if (homeKnownCost.TryGetValue(tile, out int tCost) && tCost > 0 && tCost <= maxReachCost)
                    return true;
                if (accessRadius <= 0) return false;
                foreach (int nb in o.Map.Radius(tile, accessRadius))
                {
                    if (nb == s.Tile) continue;
                    if (homeKnownCost.TryGetValue(nb, out int dCost) && dCost > 0 && dCost <= maxReachCost)
                        return true;
                }
                return false;
            }

            bool HasTurn1ProgressStep(int candTarget)
            {
                if (anyImmediateFirstStep) return true;
                Dictionary<int, int> tkc = null;
                bool useKnown = false;
                int curD = o.Map.Distance(s.Tile, candTarget);
                if (TryGetKnownTile(o, candTarget, out var ck) && CanTraverseKnown(o, ck))
                {
                    tkc = BuildKnownHomeCosts(o, candTarget, maxRange * 2 + 4, stopAtTile: s.Tile);
                    if (tkc.TryGetValue(s.Tile, out int knownCur))
                    {
                        useKnown = true;
                        curD = knownCur;
                    }
                }
                for (int i = 0; i < legalFirstSteps.Count; i++)
                {
                    int step = legalFirstSteps[i];
                    int stepD = useKnown
                        ? (tkc.TryGetValue(step, out int kd) ? kd : int.MaxValue)
                        : o.Map.Distance(step, candTarget);
                    if (stepD < curD) return true;
                }
                return false;
            }

            int fogAccessRadius = Math.Max(o.ProspectRadius, 2);
            double bestScore = double.NegativeInfinity;
            int bestDist = int.MaxValue;
            foreach (int t in o.Map.Radius(s.Tile, maxRange).OrderBy(n => n))
            {
                int dist = o.Map.Distance(s.Tile, t);
                if (dist < minDist || dist > maxRange) continue;
                if (surveyed.Contains(t)) continue;
                double score;
                if (TryGetKnownTile(o, t, out var k))
                {
                    if (!CanTraverseKnown(o, k)) continue;
                    if (!HasReachableOutwardAccess(t, o.ProspectRadius)) continue;
                    if (!HasTurn1ProgressStep(t)) continue;
                    score = 1.0 + StaticClueScore(o, k, objective, targetMaterial, s.Tile) - 0.1 * dist;
                }
                else
                {
                    if (!HasReachableOutwardAccess(t, fogAccessRadius)) continue;
                    if (!HasTurn1ProgressStep(t)) continue;
                    // Fog tile inside bounded search disk reachable from an outward tile: valid frontier target.
                    score = 1.5 - 0.1 * dist;
                }
                if (targetTile < 0
                    || score > bestScore + 1e-9
                    || (Math.Abs(score - bestScore) <= 1e-9 && (dist < bestDist || (dist == bestDist && t < targetTile))))
                {
                    bestScore = score;
                    bestDist = dist;
                    targetTile = t;
                }
            }
            return targetTile >= 0;
        }

        private static Order TryBuildScoutDispatch(AgentObservation o, SettlementObservation s)
        {
            if (!o.ExpeditionsEnabled || s == null || !s.ExpeditionEnabled || s.ExpeditionPolicy == null || !s.ExpeditionPolicy.AllowScouting)
                return null;
            int activeScouts = o.Hunters.Count(h => h.SourceCamp == s.Id && h.ScoutObjective != ScoutObjective.None);
            if (activeScouts >= MaxActiveScoutsPerCamp) return null;
            int maxGatherers = o.WarfareEnabled || s.Captives > 0 ? s.FreeGatherers : s.Gatherers;
            int availPop = o.WarfareEnabled || s.Captives > 0 ? s.FreePopulation : s.Population;
            int dispatchable = Math.Min(maxGatherers, availPop - o.MinimumCamp - ScoutCampSafetyMargin);
            if (dispatchable < MinimumScoutPopulation) return null;
            int scoutPop = Math.Min(MaximumScoutPopulation, Math.Max(MinimumScoutPopulation, Math.Min(dispatchable, Math.Max(MinimumScoutPopulation, s.Population / 8))));
            if (o.DeficitTurns > 0 || s.CampDeficitTurns > 0) return null;
            if (s.CampFoodReserveTurns <= o.CampProvisionReserveTurns + 1e-9) return null;
            if (s.ProvisionSurplusFood < scoutPop * o.ConsumptionPerTurn * 0.5) return null;

            var topNeed = TopActionableNeed(o, s);
            if (topNeed == null) return null;
            var objective = MapScoutObjective(topNeed.Kind);
            if (objective == ScoutObjective.None) return null;
            if (!TryPickInitialScoutTarget(o, s, objective, topNeed.Material, scoutPop, out int initialTarget))
                return null;

            var dispatch = new Order(OrderKind.Dispatch, s.Id, population: scoutPop)
            {
                HasScoutMetadata = true,
                ScoutObjective = objective,
                ScoutTargetTile = initialTarget,
                ScoutHomeReturn = false
            };
            return OrderRules.Validate(o, dispatch) == null ? dispatch : null;
        }

        private static Order DecideScoutOrder(AgentObservation o, UnitObservation hunter, int plannedCamp, DecisionTrace trace)
        {
            var source = o.Settlements.FirstOrDefault(s => s.Id == hunter.SourceCamp);
            if (source == null)
            {
                var fallback = new Order(OrderKind.NoOp, hunter.Id);
                trace.Candidates.Add(new CandidateTrace { Plan = fallback.ToString(), Components = "ExpeditionScout: source camp unavailable", Score = 0, Selected = true });
                return fallback;
            }

            int homeTile = source.Id == o.CampId ? plannedCamp : source.Tile;
            var matchingNeed = TopActionableNeed(o, source, hunter.ScoutObjective);
            bool objectiveSatisfied = matchingNeed == null;
            MaterialId targetMaterial = matchingNeed != null ? matchingNeed.Material : MaterialId.None;
            int scoutMaxRange = ScoutMaxRange(o, source, hunter.ScoutObjective);
            var homeKnownCost = BuildKnownHomeCosts(o, homeTile, scoutMaxRange + 4);
            int curDistHome = KnownCostOrHex(homeKnownCost, o.Map, hunter.Tile, homeTile);
            int turnsOutsideSupply = (int)Math.Ceiling((double)Math.Max(0, curDistHome - o.SupplyRange) / Math.Max(1, o.HunterMovement));

            int maxOutwardTurns = Math.Max(4, Math.Min(6, scoutMaxRange + 1));
            bool returnHome = hunter.ScoutHomeReturn
                || hunter.ScoutExcursionTurns >= maxOutwardTurns
                || objectiveSatisfied
                || source.CampDeficitTurns > 0
                || (!hunter.InSupply
                    && (hunter.DeficitTurns > 0
                        || hunter.CarriedFoodTurns <= turnsOutsideSupply + 0.5
                        || hunter.CarriedFoodTurns <= 1.0
                        || hunter.Provisions <= 1));

            if (!returnHome)
            {
                var surveyed = RecentSurveyedSet(o);
                int minDist = hunter.ScoutObjective == ScoutObjective.WaterSearch ? 1 : 2;
                int activeTarget = hunter.ScoutTargetTile;
                bool activeTargetValid = activeTarget >= 0
                    && !surveyed.Contains(activeTarget)
                    && o.Map.Distance(activeTarget, source.Tile) >= minDist
                    && o.Map.Distance(activeTarget, source.Tile) <= scoutMaxRange
                    && (!TryGetKnownTile(o, activeTarget, out var existingAk) || CanTraverseKnown(o, existingAk));
                if (!activeTargetValid)
                {
                    if (!TryPickInitialScoutTarget(o, source, hunter.ScoutObjective, targetMaterial, hunter.Population, out activeTarget))
                        activeTarget = -1;
                }

                Dictionary<int, int> targetKnownCosts = null;
                bool useKnownTargetDist = false;
                int curTargetDist = int.MaxValue;
                if (activeTarget >= 0)
                {
                    if (TryGetKnownTile(o, activeTarget, out var ak) && CanTraverseKnown(o, ak))
                    {
                        targetKnownCosts = BuildKnownHomeCosts(o, activeTarget, scoutMaxRange * 2 + 4, stopAtTile: hunter.Tile);
                        if (targetKnownCosts.TryGetValue(hunter.Tile, out int curKnownT))
                        {
                            useKnownTargetDist = true;
                            curTargetDist = curKnownT;
                        }
                    }
                    if (!useKnownTargetDist)
                        curTargetDist = o.Map.Distance(hunter.Tile, activeTarget);
                }

                double bestScore = double.NegativeInfinity;
                int bestDest = -1;
                int bestUnsurveyed = 0;
                int bestTargetTile = activeTarget >= 0 ? activeTarget : hunter.ScoutTargetTile;
                bool bestIsTransit = false;

                foreach (int dest in o.Map.Radius(hunter.Tile, o.HunterMovement).OrderBy(n => n))
                {
                    if (dest != hunter.Tile && !Reach(o, hunter.Tile, dest, true)) continue;
                    if (!homeKnownCost.TryGetValue(dest, out int distHome) || distHome > scoutMaxRange) continue;

                    // Leaving-supply safety guard (InSupply hunters start with CarriedFood == 0;
                    // DepositReturns clears carried food within SupplyRange and ProvisionDepartures
                    // loads real food above reserve on the turn the scout steps beyond SupplyRange).
                    if (hunter.InSupply && distHome > o.SupplyRange)
                    {
                        if (source.ProvisionSurplusFood < hunter.Population * o.ConsumptionPerTurn * 1.0)
                            continue;
                    }
                    else if (!hunter.InSupply && distHome > o.SupplyRange)
                    {
                        int destTurnsOut = (int)Math.Ceiling((double)Math.Max(0, distHome - o.SupplyRange) / Math.Max(1, o.HunterMovement));
                        if (hunter.CarriedFoodTurns <= destTurnsOut + 1.0)
                            continue;
                    }

                    int unsurveyedInProspect = 0;
                    double clueSum = 0;
                    double clueMax = 0;
                    int clueCount = 0;
                    int localTarget = -1;
                    double localTargetScore = double.NegativeInfinity;

                    foreach (int t in o.Map.Radius(dest, o.ProspectRadius).OrderBy(n => n))
                    {
                        int dFromSource = o.Map.Distance(t, source.Tile);
                        if (dFromSource < minDist || dFromSource > scoutMaxRange) continue;
                        if (surveyed.Contains(t)) continue;
                        double tClue = 0;
                        if (TryGetKnownTile(o, t, out var tk))
                        {
                            if (!CanTraverseKnown(o, tk)) continue;
                            tClue = StaticClueScore(o, tk, hunter.ScoutObjective, targetMaterial, source.Tile);
                            clueSum += tClue;
                            if (clueCount == 0 || tClue > clueMax) clueMax = tClue;
                            clueCount++;
                        }
                        unsurveyedInProspect++;
                        if (localTarget < 0 || tClue > localTargetScore + 1e-9)
                        {
                            localTargetScore = tClue;
                            localTarget = t;
                        }
                    }

                    int fogFrontier = 0;
                    foreach (int t in o.Map.Radius(dest, 2))
                    {
                        if (o.Map.Distance(t, source.Tile) > scoutMaxRange + 1) continue;
                        if (!o.Tiles.ContainsKey(t) && (o.RememberedTiles == null || !o.RememberedTiles.ContainsKey(t)))
                            fogFrontier++;
                    }

                    int destTargetDist = activeTarget >= 0
                        ? (useKnownTargetDist
                            ? (targetKnownCosts.TryGetValue(dest, out int dkt) ? dkt : int.MaxValue)
                            : o.Map.Distance(dest, activeTarget))
                        : int.MaxValue;
                    bool advancesTowardTarget = activeTarget >= 0 && dest != hunter.Tile && destTargetDist < curTargetDist;

                    if (unsurveyedInProspect == 0 && fogFrontier == 0 && !advancesTowardTarget) continue;

                    double clueScore = clueCount > 0 ? 0.6 * clueMax + 0.4 * (clueSum / clueCount) : 0;
                    if (TryGetKnownTile(o, dest, out var dk))
                        clueScore += 0.5 * StaticClueScore(o, dk, hunter.ScoutObjective, targetMaterial, source.Tile);

                    bool isTransit = unsurveyedInProspect == 0 && fogFrontier == 0;
                    double score;
                    int candTarget;
                    if (isTransit)
                    {
                        score = 0.8 * (curTargetDist - destTargetDist) + 0.25 * clueScore;
                        candTarget = activeTarget;
                    }
                    else
                    {
                        double continuity = 0;
                        if (activeTarget >= 0)
                            continuity = 0.8 * (o.Map.Distance(hunter.Tile, activeTarget) - o.Map.Distance(dest, activeTarget));

                        double stepOffCampBonus = hunter.Tile == source.Tile && dest != hunter.Tile ? 0.3 * distHome : 0;
                        double idlePenalty = dest == hunter.Tile && unsurveyedInProspect == 0 ? 10.0 : 0;
                        score = 2.2 * unsurveyedInProspect + 0.9 * fogFrontier + 1.4 * clueScore + continuity + stepOffCampBonus - idlePenalty;
                        candTarget = localTarget >= 0 ? localTarget : (activeTarget >= 0 ? activeTarget : dest);
                    }

                    bool better = bestDest < 0
                        || (!isTransit && bestIsTransit)
                        || (isTransit == bestIsTransit && (score > bestScore + 1e-9
                            || (Math.Abs(score - bestScore) <= 1e-9 && dest < bestDest)));
                    if (better)
                    {
                        bestScore = score;
                        bestDest = dest;
                        bestUnsurveyed = unsurveyedInProspect;
                        bestTargetTile = candTarget;
                        bestIsTransit = isTransit;
                    }
                }

                if (bestDest >= 0)
                {
                    Order outward = bestUnsurveyed > 0
                        ? new Order(OrderKind.Prospect, hunter.Id, destination: bestDest == hunter.Tile ? -1 : bestDest)
                        : new Order(OrderKind.Move, hunter.Id, destination: bestDest);
                    outward.HasScoutMetadata = true;
                    outward.ScoutObjective = hunter.ScoutObjective;
                    outward.ScoutTargetTile = bestTargetTile;
                    outward.ScoutHomeReturn = false;
                    if (OrderRules.Validate(o, outward) == null)
                    {
                        trace.Candidates.Add(new CandidateTrace
                        {
                            Plan = outward.ToString(),
                            Components = "ExpeditionScout: outward " + hunter.ScoutObjective + " (unsurveyed=" + bestUnsurveyed + ")",
                            Score = bestScore,
                            Selected = true
                        });
                        return outward;
                    }
                }
            }

            // Return-home branch
            if (hunter.Tile == source.Tile)
            {
                if (homeTile == source.Tile)
                {
                    var reintegrate = new Order(OrderKind.Reintegrate, hunter.Id, source.Id)
                    {
                        HasScoutMetadata = true,
                        ScoutObjective = hunter.ScoutObjective,
                        ScoutTargetTile = source.Tile,
                        ScoutHomeReturn = true
                    };
                    if (OrderRules.Validate(o, reintegrate) == null)
                    {
                        trace.Candidates.Add(new CandidateTrace
                        {
                            Plan = reintegrate.ToString(),
                            Components = "ExpeditionScout: reintegrate at home camp",
                            Score = 1,
                            Selected = true
                        });
                        return reintegrate;
                    }
                }
                else if (Reach(o, hunter.Tile, homeTile, true))
                {
                    var followCamp = new Order(OrderKind.Move, hunter.Id, destination: homeTile)
                    {
                        HasScoutMetadata = true,
                        ScoutObjective = hunter.ScoutObjective,
                        ScoutTargetTile = homeTile,
                        ScoutHomeReturn = true
                    };
                    if (OrderRules.Validate(o, followCamp) == null)
                    {
                        trace.Candidates.Add(new CandidateTrace
                        {
                            Plan = followCamp.ToString(),
                            Components = "ExpeditionScout: follow relocating home camp to reintegrate",
                            Score = 1,
                            Selected = true
                        });
                        return followCamp;
                    }
                }
            }

            if (hunter.Tile == homeTile)
            {
                var waitAtHome = new Order(OrderKind.NoOp, hunter.Id)
                {
                    HasScoutMetadata = true,
                    ScoutObjective = hunter.ScoutObjective,
                    ScoutTargetTile = homeTile,
                    ScoutHomeReturn = true
                };
                if (OrderRules.Validate(o, waitAtHome) == null)
                {
                    trace.Candidates.Add(new CandidateTrace
                    {
                        Plan = waitAtHome.ToString(),
                        Components = "ExpeditionScout: waiting at relocating home camp destination to reintegrate",
                        Score = 1,
                        Selected = true
                    });
                    return waitAtHome;
                }
            }

            if (hunter.Tile != homeTile && Reach(o, hunter.Tile, homeTile, true))
            {
                var stepHome = new Order(OrderKind.Move, hunter.Id, destination: homeTile)
                {
                    HasScoutMetadata = true,
                    ScoutObjective = hunter.ScoutObjective,
                    ScoutTargetTile = homeTile,
                    ScoutHomeReturn = true
                };
                if (OrderRules.Validate(o, stepHome) == null)
                {
                    trace.Candidates.Add(new CandidateTrace
                    {
                        Plan = stepHome.ToString(),
                        Components = "ExpeditionScout: direct return to home camp",
                        Score = 1,
                        Selected = true
                    });
                    return stepHome;
                }
            }

            if (!homeKnownCost.ContainsKey(hunter.Tile))
            {
                int knownTileCount = o.Tiles.Count + (o.RememberedTiles != null ? o.RememberedTiles.Count : 0);
                int expandedBudget = Math.Max(64, knownTileCount * Math.Max(1, o.WaterMovementCost));
                homeKnownCost = BuildKnownHomeCosts(o, homeTile, expandedBudget, stopAtTile: hunter.Tile);
            }

            int bestReturn = -1;
            int bestKnownCost = int.MaxValue;
            int bestHexDist = int.MaxValue;
            int bestSupplyPref = int.MaxValue;
            foreach (int dest in o.Map.Radius(hunter.Tile, o.HunterMovement).OrderBy(n => n))
            {
                if (dest == hunter.Tile || !Reach(o, hunter.Tile, dest, true)) continue;
                int kCost = homeKnownCost.TryGetValue(dest, out int c) ? c : int.MaxValue;
                int hDist = o.Map.Distance(dest, homeTile);
                int sPref = hDist <= o.SupplyRange ? 0 : 1;
                if (bestReturn < 0
                    || kCost < bestKnownCost
                    || (kCost == bestKnownCost && (hDist < bestHexDist
                        || (hDist == bestHexDist && (sPref < bestSupplyPref
                            || (sPref == bestSupplyPref && dest < bestReturn))))))
                {
                    bestReturn = dest;
                    bestKnownCost = kCost;
                    bestHexDist = hDist;
                    bestSupplyPref = sPref;
                }
            }

            if (bestReturn >= 0)
            {
                var retMove = new Order(OrderKind.Move, hunter.Id, destination: bestReturn)
                {
                    HasScoutMetadata = true,
                    ScoutObjective = hunter.ScoutObjective,
                    ScoutTargetTile = homeTile,
                    ScoutHomeReturn = true
                };
                if (OrderRules.Validate(o, retMove) == null)
                {
                    trace.Candidates.Add(new CandidateTrace
                    {
                        Plan = retMove.ToString(),
                        Components = "ExpeditionScout: return step toward home camp",
                        Score = 1,
                        Selected = true
                    });
                    return retMove;
                }
            }

            var wait = new Order(OrderKind.NoOp, hunter.Id)
            {
                HasScoutMetadata = true,
                ScoutObjective = hunter.ScoutObjective,
                ScoutTargetTile = homeTile,
                ScoutHomeReturn = true
            };
            trace.Candidates.Add(new CandidateTrace
            {
                Plan = wait.ToString(),
                Components = "ExpeditionScout: boxed in, waiting to return",
                Score = 0,
                Selected = true
            });
            return wait;
        }
    }
}
