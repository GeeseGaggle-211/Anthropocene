using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.Serialization.Json;
using System.Text;

namespace Anthropocene.Simulation
{
    [Serializable]
    public sealed class ObservedTileDto
    {
        public int Id, Food, Biomass, Freshwater, Productivity, Moisture, Condition, ElevationLevel, RidgeMask, FoodMaximum, BiomassMaximum, GatherablePercent;
        public Terrain Terrain; public EnvironmentKind Environment; public VegetationTier NaturalVegetation, CurrentVegetation, EffectiveVegetation;
        public double NaturalVegetationRetention, EffectiveNaturalVegetationService;
        public Relief Relief; public float Elevation; public WaterKind WaterBody; public FreshwaterSource FreshwaterSource;
        public bool River, Cultivated, Fishery, Oasis;
        public ObservedRiverDto[] Rivers;
        internal static ObservedRiverDto[] MapRivers(IReadOnlyList<RiverObservation> src)
        {
            if (src == null || src.Count == 0) return Array.Empty<ObservedRiverDto>();
            var arr = new ObservedRiverDto[src.Count];
            for (int i = 0; i < arr.Length; i++)
            {
                var r = src[i];
                arr[i] = new ObservedRiverDto { Side = r.Side, FlowBand = r.FlowBand, Forward = r.Forward, Mouth = r.Mouth, Width = r.Width };
            }
            return arr;
        }
        internal static ObservedTileDto From(TileObservation t) => new ObservedTileDto { Id = t.Id, Food = t.Food, Biomass = t.PotentialFood, Freshwater = t.Freshwater, Productivity = t.Productivity, Moisture = t.Moisture, Condition = t.Condition, ElevationLevel = t.ElevationLevel, RidgeMask = t.RidgeMask, FoodMaximum = t.FoodMaximum, BiomassMaximum = t.PotentialMaximum, GatherablePercent = t.GatherablePercent, Terrain = t.Terrain, Environment = t.Environment, NaturalVegetation = t.NaturalVegetationPotential, CurrentVegetation = t.CurrentVegetation, EffectiveVegetation = t.EffectiveVegetation, NaturalVegetationRetention = t.NaturalVegetationRetention, EffectiveNaturalVegetationService = t.EffectiveNaturalVegetationService, Relief = t.Relief, Elevation = t.Elevation, WaterBody = t.WaterBody, FreshwaterSource = t.FreshwaterSource, River = t.River, Cultivated = t.Cultivated, Fishery = t.Fishery, Oasis = t.Oasis, Rivers = MapRivers(t.Rivers) };
    }
    [Serializable]
    public sealed class ObservedRememberedTileDto
    {
        public int Id, ElevationLevel, RidgeMask;
        public EnvironmentKind Environment; public Relief Relief; public float Elevation; public WaterKind WaterBody;
        public bool Land, Aquatic, River;
        public ObservedRiverDto[] Rivers;
        internal static ObservedRememberedTileDto From(RememberedTileObservation t) => new ObservedRememberedTileDto { Id = t.Id, ElevationLevel = t.ElevationLevel, RidgeMask = t.RidgeMask, Environment = t.Environment, Relief = t.Relief, Elevation = t.Elevation, WaterBody = t.WaterBody, Land = t.Land, Aquatic = t.Aquatic, River = t.River, Rivers = ObservedTileDto.MapRivers(t.Rivers) };
    }
    [Serializable] public sealed class ObservedKinDto { public int Society, Player; public KinRelation Relation; public double Affinity; }
    [Serializable]
    public sealed class ObservedContactDto
    {
        public int Camp, Owner, Tile, Turn;
        public ContactSource Source;
        public bool Moved;
        public int IntelTurn, SizeBand, FortificationBand, MilitaryBand, CopperArmingBand, WealthBand, PredatorBand, PatronBand, PolityId, ObservedOverlordCamp, ObservedConfederacySizeBand;
        public bool RiverCorridor, SailingCorridor;
    }
    [Serializable]
    public sealed class ObservedSubordinateDto
    {
        public int Camp;
        public PactKind Kind;
        public TributeForm Form;
        public double BurdenShare;
        public int LoyaltyBand;
        public int ConsecutiveDefaults;
        public bool WealthPatronageActive;
        // Additive Slice D governance fields (0 / false when GovernanceEnabled == false; SchemaVersion = 32).
        public int DirectiveKind;
        public double BandwidthCost;
        public bool DirectlyIntegrated;

        public ObservedSubordinateDto Copy() => new ObservedSubordinateDto
        {
            Camp = Camp,
            Kind = Kind,
            Form = Form,
            BurdenShare = BurdenShare,
            LoyaltyBand = LoyaltyBand,
            ConsecutiveDefaults = ConsecutiveDefaults,
            WealthPatronageActive = WealthPatronageActive,
            DirectiveKind = DirectiveKind,
            BandwidthCost = BandwidthCost,
            DirectlyIntegrated = DirectlyIntegrated
        };
    }
    [Serializable] public sealed class ObservedRiverDto { public int Side, FlowBand; public bool Forward, Mouth; public float Width; }
[Serializable]
public sealed class ObservedSettlementDto
{
    public CivicPolicyOption[] CivicPolicyOptions;
    public bool SubsistenceEnabled, PastureEnabled, LivestockEnabled;
    public string[] LivestockSpecies;
    public LivestockPolicy LivestockPolicy;
    public LivestockReceipt[] LivestockReceipts;
    public TractionReceipt[] TractionReceipts;
    public LivestockSavingsReceipt[] LivestockSavings;
    public int PastureMaximumDistance;
    public PasturePolicy PasturePolicy;
    public PastureAgreement[] PastureAgreements;
    public PastureReport[] PastureReports;
    public bool ExpeditionEnabled;
    public int MaxExpeditionCrewPercent;
    public ExpeditionPolicy ExpeditionPolicy;
    public ExpeditionSite[] ExpeditionSites;
    public InformationNeed[] InformationNeeds;
    public ExpeditionReport[] ExpeditionReports;
    public double DairyFood, MilkingWorkerYears, KilnCapacity;
    public double CopperOre, CopperIngots, CopperTools, SmelterCapacity, CopperMastery;
    public TradeRecord[] OwnTrades;
    public bool WarfareEnabled;
    public int RetinuePopulation, Captives, FreePopulation, FreeGatherers, FortificationTier;
    public double CopperWeapons, FortificationCapital, FortificationCoverage;
    public double CivicMartialEthos, LastEnvironmentalMartialEthos, PredatorReputation, PatronReputation, RecentRaidExposure;
    public MartialFocus MartialFocus;
    public SecurityPosture SecurityPosture;
    public int[] RaidTargetCamps;
    public RaidReport[] OwnRaids;
    // Owner-only Chalcolithic Slice C polity state & pre-validated diplomatic targets (SchemaVersion = 32).
    public TributeResponsePosture TributePosture;
    public bool RequireMutualPolityConsent, CanProjectCoercion;
    public double NegotiateTributeCap, LastCircumscription;
    public int ConfederacyId, ConfederacyAnchorCamp, ConfederacyLeaderCamp;
    public int[] ConfederacyMembers;
    public double ConfederacyCohesion, ConfederacySharedThreat, ConfederacyHegemonicDrift;
    public int OverlordCamp;
    public PactKind OverlordPactKind;
    public TributeForm OverlordTributeForm;
    public double OverlordBurdenShare, OverlordLoyalty, OverlordCredibility;
    public ObservedSubordinateDto[] Subordinates;
    public int[] PolityConfederacyTargets, PolityPatronageTargets, ActiveTruceCamps;
    public PolityTributeTarget[] PolityTributeTargets;
    public PolityOffer[] IncomingPolityOffers;
    public PolityReport[] PolityReports;
    // Owner-only Chalcolithic Slice D governance bandwidth, cycling & pre-validated targets (SchemaVersion = 32).
    public double BandwidthCapacity, BandwidthLoad, OverextensionRatio, EnforcementEfficacy;
    public double PolityLegitimacy, ReignYears, InstitutionalDurability, RecentShockSeverity;
    public int SuccessionCount;
    public bool CanDirectAnnexCivicGate;
    public SubordinateDirective ActiveOverlordDirective;
    public double ActiveOverlordDirectiveEfficacy;
    public ObservedIntegratedSubordinateDto[] IntegratedSubordinates;
    public GovernanceDirectiveTarget[] GovernanceDirectiveTargets;
    public int[] GovernancePeacefulAnnexTargets;
    public GovernanceConquestTarget[] GovernanceConquestTargets;
    // Owner-only Chalcolithic urban colonization targets & cooldown (SchemaVersion = 32).
    public ColonySiteTarget[] ColonyTargets;
    public double ColonyCooldownUntilDays;
    public SubsistenceGrievance[] SubsistenceGrievances;
    public int Id, Tile, Population, Gatherers, LinkedPopulation, FisherPopulation, FishingVillageMaturity, FishingVillageMealSupport, StewardPopulation;
    public double AnimalFabric, LightHousing, HerdingTools, FishingTools, FixedHousing, HousingMaterial;
    public double QoL, Nutrition, ClothingCoverage, HousingCoverage, FoodDeficitYears, EffectiveFertilityRate, EffectiveMortalityRate, ExposureMortalityRate, CrowdingMortalityRate, DiseaseMortalityRate, StarvationMortalityRate;
    public bool Agriculture, Husbandry, FishingEnabled, StewardEnabled, IsVillage, RecentlyMoved;
    public FissionPolicy FissionPolicy;
    public int FissionDestination;
    public double CivicComplexity, CivicStratification, LastEnvironmentalComplexity, LastEnvironmentalStratification, CivicCapital, CivicCoverage, SanitationCapital, SanitationCoverage, SanitationWaterRatio;
    public ImmigrationPolicy ImmigrationPolicy;
    public CivicFocus CivicFocus;
    public string[] CivicPrecedents;
    public EconomicIntent Economy;
    public MaterialSourceObservation[] MaterialSources;
}
    [Serializable]
    public sealed class ObservedUnitDto
    {
        public int Id, Tile, Population, Player, SourceCamp, Provisions, DeficitTurns, EconomicTransitionWaypoint, ScoutTargetTile;
        public bool InSupply, EconomicTransitionRecall, ScoutHomeReturn;
        public ScoutObjective ScoutObjective;
        internal static ObservedUnitDto From(UnitObservation u) => new ObservedUnitDto
        {
            Id = u.Id, Tile = u.Tile, Population = u.Population, Player = u.Player,
            SourceCamp = u.SourceCamp, Provisions = u.Provisions,
            DeficitTurns = u.DeficitTurns, InSupply = u.InSupply,
            EconomicTransitionRecall = u.EconomicTransitionRecall,
            EconomicTransitionWaypoint = u.EconomicTransitionWaypoint,
            ScoutObjective = u.ScoutObjective,
            ScoutTargetTile = u.ScoutTargetTile,
            ScoutHomeReturn = u.ScoutHomeReturn
        };
    }
    [Serializable]
    public sealed class ObservedHerdDto
    {
        public int Id, Tile, Size, Owner, DomesticCamp, DeficitTurns, StartingAnimals, SurvivingAnimals, NewbornAnimals, StarvationDeaths, RepresentativeCount;
        public string Species, Name, CountLabel;
        public bool Domestic, OwnedDomestic, ExactCount;
        public double DeficitSeverity, DeathRemainder, FoodNutrition, WaterNutrition, Nutrition, ManagementFulfillment, PotentialFood, AcceptedFood;
    }
    [Serializable] public sealed class ObservedExtractionDto { public int Tile; public double Food; }
    [Serializable] public sealed class ObservedPredictionDto { public int Herd, Tile; }
    [Serializable] public sealed class ObservedSiteCoverageDto
    {
        public int Tile;
        public double HumanFood, HumanFoodAfterHerd;
        public double HerdForage, HerdAbsolute, HerdWater;
        public double FixedShelter, RecurringLabor, AbsoluteRecurringLabor;
    }
    [Serializable] public sealed class ObservedAgriculturalSiteDto { public int Tile, RetainedFields; public double ManagedRecoveryCoverage, LostRebuildBurden; }
[Serializable]
public sealed class ObservedFishingGroundDto
{
    public double WeirCapacity;
    public int Tile, AccessibleFood, Biomass, Condition, Productivity, CapitalIntensity, Operation, OperatorCamp;
    public EnvironmentKind WaterEnvironment;
    public bool Visible, Visited, Selected, SitePresent, OperatorKnown, OwnOperator, HasOperation;
    public int[] SeasonalProductivity;
    internal static ObservedFishingGroundDto From(FishingGroundObservation ground)
    {
        int[] seasonal;
        if (ground.SeasonalProductivity == null || ground.SeasonalProductivity.Count == 0)
            seasonal = Array.Empty<int>();
        else
        {
            seasonal = new int[ground.SeasonalProductivity.Count];
            for (int i = 0; i < seasonal.Length; i++) seasonal[i] = ground.SeasonalProductivity[i];
        }
        return new ObservedFishingGroundDto
        {
            WeirCapacity = ground.WeirCapacity, Tile = ground.Tile, AccessibleFood = ground.AccessibleFood, Biomass = ground.Biomass, Condition = ground.Condition,
            Productivity = ground.Productivity, CapitalIntensity = ground.CapitalIntensity, Operation = ground.Operation,
            OperatorCamp = ground.OperatorCamp, WaterEnvironment = ground.WaterEnvironment, Visible = ground.Visible,
            Visited = ground.Visited, Selected = ground.Selected, SitePresent = ground.SitePresent, OperatorKnown = ground.OperatorKnown,
            OwnOperator = ground.OwnOperator, HasOperation = ground.HasOperation, SeasonalProductivity = seasonal
        };
    }
}
    [Serializable] public sealed class ObservedTechnologyStatusDto
    {
        public Domain Domain; public Technology Technology;
        public double Experience, Progress, Threshold;
        public bool Acquired, Eligible;
        public string BlockedReason;
    }
    [Serializable]
    public sealed class ObservationDto
    {
        public int Schema = AgentObservation.SchemaVersion, Player, Turn, PolicySeed, CampId, CampTile, CampPopulation, GathererPopulation, LinkedPopulation, FoodCondition, DeficitTurns;
        public int Width, Height, MinimumCamp, MinimumCampSpacing, MobileCampSpacing, HunterMovement, CampMovement, WaterMovementCost, SupplyRange, SustainableHuntPopulation;
        public double Days, Inertia, HuntingFieldcraft, HuntingInclination, GatheringInclination, FishingInclination;
        public bool Watercraft, FishingEnabled, CivicGovernanceEnabled, SanitationEnabled, ExpeditionsEnabled, WarfareEnabled, PolitiesEnabled, GovernanceEnabled, ColonizationEnabled;
        public int StapleOverlandRange, CorveeOverlandRange, WealthOverlandRange, ConfederacyBaseRange, MaxConfederacyMembers, MaxTributariesPerOverlord, AnnexMinStewards;
        public double AnnexMinComplexity, AnnexMaxEffectiveDistance, NucleationMaxEffectiveDistance;
        public DiscoveredMaterialObservation[] DiscoveredDistantSources;
        public TileSurveySnapshot[] SurveyedTiles;
        public double[] Experience;
        public ObservedTechnologyStatusDto[] TechnologyStatuses;
        public Mandate Mandate;
        public ObservedSettlementDto[] Settlements;
        public ObservedTileDto[] Tiles;
        public ObservedRememberedTileDto[] RememberedTiles;
        public ObservedContactDto[] KnownSettlements;
        public int ParentSociety;
        public double KinAffinity;
        public ObservedKinDto[] KinRelations;
        public ObservedUnitDto[] Hunters, Rivals, ForeignHunters;
        public ObservedHerdDto[] Herds;
        public ObservedExtractionDto[] RecentOwnExtraction;
        public ObservedPredictionDto[] LikelyHerdDestinations;
        public ObservedSiteCoverageDto[] SiteCoverage;
        public CampGrowthProspect[] GrowthProspects;
        public double MobilityTurnFraction;
        public ObservedAgriculturalSiteDto[] AgriculturalSites;
        public ObservedFishingGroundDto[] FishingGrounds;
        public SubsistenceClaim[] SubsistenceClaims;
        public SubsistenceReceipt[] SubsistenceReceipts;
        public EntityActionMask[] LegalActions;

        private static readonly Comparison<ObservedTileDto> CompareTile = (a, b) => a.Id.CompareTo(b.Id);
        private static readonly Comparison<ObservedRememberedTileDto> CompareRememberedTile = (a, b) => a.Id.CompareTo(b.Id);
        private static readonly Comparison<ObservedExtractionDto> CompareExtraction = (a, b) => a.Tile.CompareTo(b.Tile);
        private static readonly Comparison<ObservedPredictionDto> ComparePrediction = (a, b) => a.Herd.CompareTo(b.Herd);
        private static readonly Comparison<ObservedSiteCoverageDto> CompareSiteCoverage = (a, b) => a.Tile.CompareTo(b.Tile);
        private static readonly Comparison<ObservedAgriculturalSiteDto> CompareAgSite = (a, b) => a.Tile.CompareTo(b.Tile);
        private static readonly Comparison<ObservedFishingGroundDto> CompareFishingGround = (a, b) => a.Tile.CompareTo(b.Tile);

        private static T[] CopyOrReuse<T>(T[] src, Func<T, T> copy, bool forSerialization)
        {
            if (src == null || src.Length == 0) return Array.Empty<T>();
            if (forSerialization) return src;
            var dst = new T[src.Length];
            for (int i = 0; i < src.Length; i++) dst[i] = copy(src[i]);
            return dst;
        }
        private static T[] CloneOrReuse<T>(T[] src, bool forSerialization)
        {
            if (src == null || src.Length == 0) return Array.Empty<T>();
            if (forSerialization) return src;
            var dst = new T[src.Length];
            Array.Copy(src, dst, src.Length);
            return dst;
        }
        private static T[] ListToArray<T>(IReadOnlyList<T> src)
        {
            if (src == null || src.Count == 0) return Array.Empty<T>();
            var dst = new T[src.Count];
            for (int i = 0; i < src.Count; i++) dst[i] = src[i];
            return dst;
        }
        private static ObservedUnitDto[] MapUnits(IReadOnlyList<UnitObservation> src)
        {
            if (src == null || src.Count == 0) return Array.Empty<ObservedUnitDto>();
            var dst = new ObservedUnitDto[src.Count];
            for (int i = 0; i < src.Count; i++) dst[i] = ObservedUnitDto.From(src[i]);
            return dst;
        }

        public static ObservationDto From(AgentObservation o, Mandate mandate) => From(o, mandate, forSerialization: false);

        internal static ObservationDto From(AgentObservation o, Mandate mandate, bool forSerialization)
        {
            var techStatuses = o.TechnologyStatuses.Count == 0 ? Array.Empty<ObservedTechnologyStatusDto>() : new ObservedTechnologyStatusDto[o.TechnologyStatuses.Count];
            for (int i = 0; i < techStatuses.Length; i++)
            {
                var s = o.TechnologyStatuses[i];
                techStatuses[i] = new ObservedTechnologyStatusDto { Domain = s.Domain, Technology = s.Technology, Experience = s.Experience, Progress = s.Progress, Threshold = s.Threshold, Acquired = s.Acquired, Eligible = s.Eligible, BlockedReason = s.BlockedReason };
            }

            var settlements = o.Settlements.Count == 0 ? Array.Empty<ObservedSettlementDto>() : new ObservedSettlementDto[o.Settlements.Count];
            for (int i = 0; i < settlements.Length; i++)
            {
                var c = o.Settlements[i];
                settlements[i] = new ObservedSettlementDto
                {
                    ExpeditionEnabled = c.ExpeditionEnabled, MaxExpeditionCrewPercent = c.MaxExpeditionCrewPercent,
                    ExpeditionPolicy = forSerialization ? c.ExpeditionPolicy : c.ExpeditionPolicy.Copy(),
                    ExpeditionSites = CopyOrReuse(c.ExpeditionSites, s => s.Copy(), forSerialization),
                    InformationNeeds = CopyOrReuse(c.InformationNeeds, n => n.Copy(), forSerialization),
                    ExpeditionReports = CopyOrReuse(c.ExpeditionReports, r => r.Copy(), forSerialization),
                    LivestockEnabled = c.LivestockEnabled, LivestockSpecies = CloneOrReuse(c.LivestockSpecies, forSerialization),
                    LivestockPolicy = forSerialization ? c.LivestockPolicy : c.LivestockPolicy.Copy(),
                    LivestockReceipts = CopyOrReuse(c.LivestockReceipts, r => r.Copy(), forSerialization),
                    TractionReceipts = CopyOrReuse(c.TractionReceipts, r => r.Copy(), forSerialization),
                    LivestockSavings = CopyOrReuse(c.LivestockSavings, r => r.Copy(), forSerialization),
                    PastureEnabled = c.PastureEnabled, PastureMaximumDistance = c.PastureMaximumDistance,
                    PasturePolicy = forSerialization ? c.PasturePolicy : c.PasturePolicy.Copy(),
                    PastureAgreements = CopyOrReuse(c.PastureAgreements, a => a.Copy(), forSerialization),
                    PastureReports = CopyOrReuse(c.PastureReports, r => r.Copy(), forSerialization),
                    KilnCapacity = c.KilnCapacity, CopperOre = c.CopperOre, CopperIngots = c.CopperIngots, CopperTools = c.CopperTools, SmelterCapacity = c.SmelterCapacity, CopperMastery = c.CopperMastery,
                    OwnTrades = CopyOrReuse(c.OwnTrades, SettlementObservation.CopyTrade, forSerialization),
                    WarfareEnabled = c.WarfareEnabled, RetinuePopulation = c.RetinuePopulation, Captives = c.Captives, FreePopulation = c.FreePopulation, FreeGatherers = c.FreeGatherers, FortificationTier = c.FortificationTier, CopperWeapons = c.CopperWeapons, FortificationCapital = c.FortificationCapital, FortificationCoverage = c.FortificationCoverage, CivicMartialEthos = c.CivicMartialEthos, LastEnvironmentalMartialEthos = c.LastEnvironmentalMartialEthos, PredatorReputation = c.PredatorReputation, PatronReputation = c.PatronReputation, RecentRaidExposure = c.RecentRaidExposure, MartialFocus = c.MartialFocus, SecurityPosture = c.SecurityPosture,
                    RaidTargetCamps = CloneOrReuse(c.RaidTargetCamps, forSerialization),
                    OwnRaids = CopyOrReuse(c.OwnRaids, SettlementObservation.CopyRaid, forSerialization),
                    TributePosture = c.TributePosture, RequireMutualPolityConsent = c.RequireMutualPolityConsent, CanProjectCoercion = c.CanProjectCoercion, NegotiateTributeCap = c.NegotiateTributeCap, LastCircumscription = c.LastCircumscription,
                    ConfederacyId = c.ConfederacyId, ConfederacyAnchorCamp = c.ConfederacyAnchorCamp, ConfederacyLeaderCamp = c.ConfederacyLeaderCamp,
                    ConfederacyMembers = CloneOrReuse(c.ConfederacyMembers, forSerialization),
                    ConfederacyCohesion = c.ConfederacyCohesion, ConfederacySharedThreat = c.ConfederacySharedThreat, ConfederacyHegemonicDrift = c.ConfederacyHegemonicDrift,
                    OverlordCamp = c.OverlordCamp, OverlordPactKind = c.OverlordPactKind, OverlordTributeForm = c.OverlordTributeForm, OverlordBurdenShare = c.OverlordBurdenShare, OverlordLoyalty = c.OverlordLoyalty, OverlordCredibility = c.OverlordCredibility,
                    Subordinates = CopyOrReuse(c.Subordinates, s => s.Copy(), forSerialization),
                    PolityConfederacyTargets = CloneOrReuse(c.PolityConfederacyTargets, forSerialization),
                    PolityPatronageTargets = CloneOrReuse(c.PolityPatronageTargets, forSerialization),
                    ActiveTruceCamps = CloneOrReuse(c.ActiveTruceCamps, forSerialization),
                    PolityTributeTargets = CopyOrReuse(c.PolityTributeTargets, t => t.Copy(), forSerialization),
                    IncomingPolityOffers = CopyOrReuse(c.IncomingPolityOffers, f => f.Copy(), forSerialization),
                    PolityReports = CopyOrReuse(c.PolityReports, r => r.Copy(), forSerialization),
                    BandwidthCapacity = c.BandwidthCapacity, BandwidthLoad = c.BandwidthLoad, OverextensionRatio = c.OverextensionRatio, EnforcementEfficacy = c.EnforcementEfficacy,
                    PolityLegitimacy = c.PolityLegitimacy, ReignYears = c.ReignYears, InstitutionalDurability = c.InstitutionalDurability, RecentShockSeverity = c.RecentShockSeverity, SuccessionCount = c.SuccessionCount,
                    CanDirectAnnexCivicGate = c.CanDirectAnnexCivicGate, ActiveOverlordDirective = c.ActiveOverlordDirective, ActiveOverlordDirectiveEfficacy = c.ActiveOverlordDirectiveEfficacy,
                    IntegratedSubordinates = CopyOrReuse(c.IntegratedSubordinates, s => s.Copy(), forSerialization),
                    GovernanceDirectiveTargets = CopyOrReuse(c.GovernanceDirectiveTargets, t => t.Copy(), forSerialization),
                    GovernancePeacefulAnnexTargets = CloneOrReuse(c.GovernancePeacefulAnnexTargets, forSerialization),
                    GovernanceConquestTargets = CopyOrReuse(c.GovernanceConquestTargets, t => t.Copy(), forSerialization),
                    ColonyTargets = CopyOrReuse(c.ColonyTargets, t => t.Copy(), forSerialization),
                    ColonyCooldownUntilDays = c.ColonyCooldownUntilDays,
                    DairyFood = c.DairyFood, MilkingWorkerYears = c.MilkingWorkerYears, SubsistenceEnabled = c.SubsistenceEnabled,
                    SubsistenceGrievances = CopyOrReuse(c.SubsistenceGrievances, g => g.Copy(), forSerialization),
                    Id = c.Id, Tile = c.Tile, Population = c.Population, Gatherers = c.Gatherers, LinkedPopulation = c.LinkedPopulation, FisherPopulation = c.FisherPopulation, FishingVillageMaturity = c.FishingVillageMaturity, FishingVillageMealSupport = c.FishingVillageMealSupport, StewardPopulation = c.StewardPopulation,
                    AnimalFabric = c.AnimalFabric, LightHousing = c.LightHousing, HerdingTools = c.HerdingTools, FishingTools = c.FishingTools, FixedHousing = c.FixedHousing, HousingMaterial = c.HousingMaterial,
                    QoL = c.QoL, Nutrition = c.Nutrition, ClothingCoverage = c.ClothingCoverage, HousingCoverage = c.HousingCoverage, FoodDeficitYears = c.FoodDeficitYears,
                    EffectiveFertilityRate = c.EffectiveFertilityRate, EffectiveMortalityRate = c.EffectiveMortalityRate, ExposureMortalityRate = c.ExposureMortalityRate, CrowdingMortalityRate = c.CrowdingMortalityRate, DiseaseMortalityRate = c.DiseaseMortalityRate, StarvationMortalityRate = c.StarvationMortalityRate,
                    Agriculture = c.Agriculture, Husbandry = c.Husbandry, FishingEnabled = c.FishingEnabled, StewardEnabled = c.StewardEnabled, IsVillage = c.IsVillage, RecentlyMoved = c.RecentlyMoved,
                    FissionPolicy = c.FissionPolicy, FissionDestination = c.FissionDestination,
                    CivicComplexity = c.CivicComplexity, CivicStratification = c.CivicStratification, LastEnvironmentalComplexity = c.LastEnvironmentalComplexity, LastEnvironmentalStratification = c.LastEnvironmentalStratification, CivicCapital = c.CivicCapital, CivicCoverage = c.CivicCoverage, SanitationCapital = c.SanitationCapital, SanitationCoverage = c.SanitationCoverage, SanitationWaterRatio = c.SanitationWaterRatio,
                    ImmigrationPolicy = c.ImmigrationPolicy, CivicFocus = c.CivicFocus,
                    CivicPolicyOptions = CloneOrReuse(c.CivicPolicyOptions, forSerialization),
                    CivicPrecedents = CloneOrReuse(c.CivicPrecedents, forSerialization),
                    Economy = forSerialization ? c.Economy : c.Economy.Copy(),
                    MaterialSources = c.MaterialSources
                };
            }

            var tiles = o.Tiles.Count == 0 ? Array.Empty<ObservedTileDto>() : new ObservedTileDto[o.Tiles.Count];
            if (tiles.Length > 0)
            {
                int idx = 0;
                foreach (var pair in o.Tiles) tiles[idx++] = ObservedTileDto.From(pair.Value);
                if (tiles.Length > 1) Array.Sort(tiles, CompareTile);
            }

            var remembered = o.RememberedTiles.Count == 0 ? Array.Empty<ObservedRememberedTileDto>() : new ObservedRememberedTileDto[o.RememberedTiles.Count];
            if (remembered.Length > 0)
            {
                int idx = 0;
                foreach (var pair in o.RememberedTiles) remembered[idx++] = ObservedRememberedTileDto.From(pair.Value);
                if (remembered.Length > 1) Array.Sort(remembered, CompareRememberedTile);
            }

            var contacts = o.KnownSettlements.Count == 0 ? Array.Empty<ObservedContactDto>() : new ObservedContactDto[o.KnownSettlements.Count];
            for (int i = 0; i < contacts.Length; i++)
            {
                var c = o.KnownSettlements[i];
                contacts[i] = new ObservedContactDto { Camp = c.Camp, Owner = c.Owner, Tile = c.Tile, Turn = c.Turn, Source = c.Source, Moved = c.Moved, IntelTurn = c.IntelTurn, SizeBand = c.SizeBand, FortificationBand = c.FortificationBand, MilitaryBand = c.MilitaryBand, CopperArmingBand = c.CopperArmingBand, WealthBand = c.WealthBand, PredatorBand = c.PredatorBand, PatronBand = c.PatronBand, PolityId = c.PolityId, ObservedOverlordCamp = c.ObservedOverlordCamp, ObservedConfederacySizeBand = c.ObservedConfederacySizeBand, RiverCorridor = c.RiverCorridor, SailingCorridor = c.SailingCorridor };
            }

            var kin = o.KinRelations.Count == 0 ? Array.Empty<ObservedKinDto>() : new ObservedKinDto[o.KinRelations.Count];
            for (int i = 0; i < kin.Length; i++)
            {
                var k = o.KinRelations[i];
                kin[i] = new ObservedKinDto { Society = k.Society, Player = k.Player, Relation = k.Relation, Affinity = k.Affinity };
            }

            var herds = o.Herds.Count == 0 ? Array.Empty<ObservedHerdDto>() : new ObservedHerdDto[o.Herds.Count];
            for (int i = 0; i < herds.Length; i++)
            {
                var h = o.Herds[i];
                herds[i] = new ObservedHerdDto { Id = h.Id, Tile = h.Tile, Size = h.Size, Owner = h.Owner, DomesticCamp = h.DomesticCamp, DeficitTurns = h.DeficitTurns, StartingAnimals = h.StartingAnimals, SurvivingAnimals = h.SurvivingAnimals, NewbornAnimals = h.NewbornAnimals, StarvationDeaths = h.StarvationDeaths, RepresentativeCount = h.Count.Representative, Species = h.Species, Name = h.Name, CountLabel = h.Count.Label, Domestic = h.Domestic, OwnedDomestic = h.OwnedDomestic, ExactCount = h.Count.Exact, DeficitSeverity = h.DeficitSeverity, DeathRemainder = h.DeathRemainder, FoodNutrition = h.FoodNutrition, WaterNutrition = h.WaterNutrition, Nutrition = h.Nutrition, ManagementFulfillment = h.ManagementFulfillment, PotentialFood = h.PotentialFood, AcceptedFood = h.AcceptedFood };
            }

            var extraction = o.RecentOwnExtraction.Count == 0 ? Array.Empty<ObservedExtractionDto>() : new ObservedExtractionDto[o.RecentOwnExtraction.Count];
            if (extraction.Length > 0)
            {
                int idx = 0;
                foreach (var pair in o.RecentOwnExtraction) extraction[idx++] = new ObservedExtractionDto { Tile = pair.Key, Food = pair.Value };
                if (extraction.Length > 1) Array.Sort(extraction, CompareExtraction);
            }

            var predictions = o.LikelyHerdDestinations.Count == 0 ? Array.Empty<ObservedPredictionDto>() : new ObservedPredictionDto[o.LikelyHerdDestinations.Count];
            if (predictions.Length > 0)
            {
                int idx = 0;
                foreach (var pair in o.LikelyHerdDestinations) predictions[idx++] = new ObservedPredictionDto { Herd = pair.Key, Tile = pair.Value };
                if (predictions.Length > 1) Array.Sort(predictions, ComparePrediction);
            }

            var siteCoverage = o.SiteCoverage.Count == 0 ? Array.Empty<ObservedSiteCoverageDto>() : new ObservedSiteCoverageDto[o.SiteCoverage.Count];
            if (siteCoverage.Length > 0)
            {
                for (int i = 0; i < siteCoverage.Length; i++)
                {
                    var s = o.SiteCoverage[i];
                    siteCoverage[i] = new ObservedSiteCoverageDto
                    {
                        Tile = s.Tile, HumanFood = s.HumanFood, HumanFoodAfterHerd = s.HumanFoodAfterHerd,
                        HerdForage = s.HerdForage, HerdAbsolute = s.HerdAbsolute, HerdWater = s.HerdWater,
                        FixedShelter = s.FixedShelter, RecurringLabor = s.RecurringLabor,
                        AbsoluteRecurringLabor = s.AbsoluteRecurringLabor
                    };
                }
                if (siteCoverage.Length > 1) Array.Sort(siteCoverage, CompareSiteCoverage);
            }

            var agSites = o.AgriculturalSites.Count == 0 ? Array.Empty<ObservedAgriculturalSiteDto>() : new ObservedAgriculturalSiteDto[o.AgriculturalSites.Count];
            if (agSites.Length > 0)
            {
                for (int i = 0; i < agSites.Length; i++)
                {
                    var s = o.AgriculturalSites[i];
                    agSites[i] = new ObservedAgriculturalSiteDto { Tile = s.Tile, RetainedFields = s.RetainedFields, ManagedRecoveryCoverage = s.ManagedRecoveryCoverage, LostRebuildBurden = s.LostRebuildBurden };
                }
                if (agSites.Length > 1) Array.Sort(agSites, CompareAgSite);
            }

            var fishing = o.FishingGrounds.Count == 0 ? Array.Empty<ObservedFishingGroundDto>() : new ObservedFishingGroundDto[o.FishingGrounds.Count];
            if (fishing.Length > 0)
            {
                for (int i = 0; i < fishing.Length; i++) fishing[i] = ObservedFishingGroundDto.From(o.FishingGrounds[i]);
                if (fishing.Length > 1) Array.Sort(fishing, CompareFishingGround);
            }

            return new ObservationDto
            {
                Player = o.Player, Turn = o.Turn, PolicySeed = o.PolicySeed, CampId = o.CampId, CampTile = o.CampTile, CampPopulation = o.CampPopulation, GathererPopulation = o.GathererPopulation, LinkedPopulation = o.LinkedPopulation, FoodCondition = o.FoodCondition, DeficitTurns = o.DeficitTurns, Width = o.Map.Width, Height = o.Map.Height, MinimumCamp = o.MinimumCamp, MinimumCampSpacing = o.MinimumCampSpacing, MobileCampSpacing = o.MobileCampSpacing, HunterMovement = o.HunterMovement, CampMovement = o.CampMovement, WaterMovementCost = o.WaterMovementCost, SupplyRange = o.SupplyRange, SustainableHuntPopulation = o.SustainableHuntPopulation,
                Days = o.Days, Inertia = o.Inertia, HuntingFieldcraft = o.HuntingFieldcraft, HuntingInclination = o.HuntingInclination, GatheringInclination = o.GatheringInclination, FishingInclination = o.FishingInclination, Watercraft = o.Watercraft, FishingEnabled = o.FishingEnabled, CivicGovernanceEnabled = o.CivicGovernanceEnabled, SanitationEnabled = o.SanitationEnabled, ExpeditionsEnabled = o.ExpeditionsEnabled, WarfareEnabled = o.WarfareEnabled, PolitiesEnabled = o.PolitiesEnabled, GovernanceEnabled = o.GovernanceEnabled, ColonizationEnabled = o.ColonizationEnabled, StapleOverlandRange = o.StapleOverlandRange, CorveeOverlandRange = o.CorveeOverlandRange, WealthOverlandRange = o.WealthOverlandRange, ConfederacyBaseRange = o.ConfederacyBaseRange, MaxConfederacyMembers = o.MaxConfederacyMembers, MaxTributariesPerOverlord = o.MaxTributariesPerOverlord, AnnexMinStewards = o.AnnexMinStewards, AnnexMinComplexity = o.AnnexMinComplexity, AnnexMaxEffectiveDistance = o.AnnexMaxEffectiveDistance, NucleationMaxEffectiveDistance = o.NucleationMaxEffectiveDistance,
                DiscoveredDistantSources = CopyOrReuse(o.DiscoveredDistantSources, s => s.Copy(), forSerialization),
                SurveyedTiles = CopyOrReuse(o.SurveyedTiles, s => s.Copy(), forSerialization),
                Experience = ListToArray(o.Experience),
                TechnologyStatuses = techStatuses,
                Mandate = forSerialization ? mandate : new Mandate { Risk = mandate.Risk, Mobility = mandate.Mobility, Exploration = mandate.Exploration, Reserve = mandate.Reserve, Hunting = mandate.Hunting, Gathering = mandate.Gathering, Fishing = mandate.Fishing, Persistence = mandate.Persistence },
                Settlements = settlements,
                Tiles = tiles,
                Hunters = MapUnits(o.Hunters),
                Rivals = MapUnits(o.Rivals),
                ForeignHunters = MapUnits(o.ForeignHunters),
                RememberedTiles = remembered,
                KnownSettlements = contacts,
                ParentSociety = o.ParentSociety, KinAffinity = o.KinAffinity, KinRelations = kin,
                Herds = herds,
                RecentOwnExtraction = extraction,
                LikelyHerdDestinations = predictions,
                GrowthProspects = ListToArray(o.GrowthProspects),
                MobilityTurnFraction = o.MobilityTurnFraction,
                SiteCoverage = siteCoverage,
                AgriculturalSites = agSites,
                SubsistenceClaims = CopyOrReuse(o.SubsistenceClaims, c => c.Copy(), forSerialization),
                SubsistenceReceipts = CopyOrReuse(o.SubsistenceReceipts, r => r.Copy(), forSerialization),
                FishingGrounds = fishing,
                LegalActions = forSerialization ? (o.CachedLegalActions ?? Simulation.LegalActions.Build(o)) : Simulation.LegalActions.Build(o)
            };
        }
    }
    internal static class FastJsonContractWriter
    {
        private static readonly object CompileLock = new object();
        private static readonly Dictionary<Type, Delegate> TypedWriters = new Dictionary<Type, Delegate>();
        private static readonly Dictionary<Type, Action<StringBuilder, object>> ObjectWriters = new Dictionary<Type, Action<StringBuilder, object>>();

        private static readonly MethodInfo AppendStringMethod = typeof(StringBuilder).GetMethod(nameof(StringBuilder.Append), new[] { typeof(string) });
        private static readonly MethodInfo AppendCharMethod = typeof(StringBuilder).GetMethod(nameof(StringBuilder.Append), new[] { typeof(char) });
        private static readonly MethodInfo WriteIntMethod = typeof(FastJsonContractWriter).GetMethod(nameof(WriteInt), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo WriteLongMethod = typeof(FastJsonContractWriter).GetMethod(nameof(WriteLong), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo WriteBoolMethod = typeof(FastJsonContractWriter).GetMethod(nameof(WriteBool), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo WriteDoubleMethod = typeof(FastJsonContractWriter).GetMethod(nameof(WriteDouble), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo WriteFloatMethod = typeof(FastJsonContractWriter).GetMethod(nameof(WriteFloat), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo WriteStringMethod = typeof(FastJsonContractWriter).GetMethod(nameof(WriteString), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo WriteIntArrayMethod = typeof(FastJsonContractWriter).GetMethod(nameof(WriteIntArray), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo WriteDoubleArrayMethod = typeof(FastJsonContractWriter).GetMethod(nameof(WriteDoubleArray), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo WriteStringArrayMethod = typeof(FastJsonContractWriter).GetMethod(nameof(WriteStringArray), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo WriteArrayGenericMethod = typeof(FastJsonContractWriter).GetMethod(nameof(WriteArray), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo WriteListGenericMethod = typeof(FastJsonContractWriter).GetMethod(nameof(WriteList), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo WriteDynamicMethod = typeof(FastJsonContractWriter).GetMethod(nameof(WriteDynamic), BindingFlags.NonPublic | BindingFlags.Static);

        private static readonly Action<StringBuilder, ObservationDto> RootObservationWriter =
            (Action<StringBuilder, ObservationDto>)GetOrCompile(typeof(ObservationDto));

        [ThreadStatic] private static StringBuilder writeBuilder;
        [ThreadStatic] private static char[] intBuffer;

        internal static string SerializeObservation(ObservationDto dto)
        {
            var sb = writeBuilder;
            if (sb == null || sb.Capacity > 4 * 1024 * 1024)
                writeBuilder = sb = new StringBuilder(65536);
            else
                sb.Clear();
            RootObservationWriter(sb, dto);
            return sb.ToString();
        }

        private static Delegate GetOrCompile(Type type)
        {
            lock (CompileLock)
            {
                return GetTypedWriterLocked(type, new HashSet<Type>());
            }
        }

        private static Delegate GetTypedWriterLocked(Type type, HashSet<Type> compiling)
        {
            if (TypedWriters.TryGetValue(type, out var cached))
                return cached;

            var sbParam = Expression.Parameter(typeof(StringBuilder), "sb");
            var valParam = Expression.Parameter(type, "val");
            var lambdaType = typeof(Action<,>).MakeGenericType(typeof(StringBuilder), type);

            if (IsLeafOrCollection(type))
            {
                var body = BuildValueWriteExpr(type, sbParam, valParam, compiling);
                var del = Expression.Lambda(lambdaType, Expression.Block(typeof(void), body), sbParam, valParam).Compile();
                TypedWriters[type] = del;
                return del;
            }

            compiling.Add(type);
            var fields = new List<FieldInfo>();
            for (var cur = type; cur != null && cur != typeof(object) && cur != typeof(ValueType); cur = cur.BaseType)
            {
                var declared = cur.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (int i = 0; i < declared.Length; i++)
                {
                    var f = declared[i];
                    if (!f.IsDefined(typeof(NonSerializedAttribute), false) && !f.IsStatic) fields.Add(f);
                }
            }
            fields.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

            Expression writeBody;
            if (fields.Count == 0)
            {
                writeBody = Expression.Block(typeof(void),
                    Expression.Call(sbParam, AppendStringMethod, Expression.Constant("{}")));
            }
            else
            {
                var stmts = new List<Expression>(fields.Count * 2 + 1);
                for (int i = 0; i < fields.Count; i++)
                {
                    var f = fields[i];
                    string prefix = (i == 0 ? "{\"" : ",\"") + f.Name + "\":";
                    stmts.Add(Expression.Call(sbParam, AppendStringMethod, Expression.Constant(prefix)));
                    stmts.Add(BuildValueWriteExpr(f.FieldType, sbParam, Expression.Field(valParam, f), compiling));
                }
                stmts.Add(Expression.Call(sbParam, AppendCharMethod, Expression.Constant('}')));
                writeBody = Expression.Block(typeof(void), stmts);
            }

            if (!type.IsValueType)
            {
                writeBody = Expression.IfThenElse(
                    Expression.ReferenceEqual(valParam, Expression.Constant(null, type)),
                    Expression.Block(typeof(void), Expression.Call(sbParam, AppendStringMethod, Expression.Constant("null"))),
                    writeBody);
            }

            var compiled = Expression.Lambda(lambdaType, writeBody, sbParam, valParam).Compile();
            compiling.Remove(type);
            TypedWriters[type] = compiled;
            return compiled;
        }

        private static bool IsLeafOrCollection(Type t)
            => t == typeof(int) || t == typeof(bool) || t == typeof(double) || t == typeof(float)
               || t == typeof(string) || t == typeof(long) || t == typeof(short) || t == typeof(byte)
               || t == typeof(sbyte) || t == typeof(ushort) || t == typeof(uint)
               || t.IsEnum || t.IsArray
               || (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>));

        private static Expression BuildValueWriteExpr(Type t, Expression sbParam, Expression valueExpr, HashSet<Type> compiling)
        {
            if (t == typeof(int)) return Expression.Call(WriteIntMethod, sbParam, valueExpr);
            if (t == typeof(bool)) return Expression.Call(WriteBoolMethod, sbParam, valueExpr);
            if (t == typeof(double)) return Expression.Call(WriteDoubleMethod, sbParam, valueExpr);
            if (t == typeof(float)) return Expression.Call(WriteFloatMethod, sbParam, valueExpr);
            if (t == typeof(string)) return Expression.Call(WriteStringMethod, sbParam, valueExpr);
            if (t == typeof(long)) return Expression.Call(WriteLongMethod, sbParam, valueExpr);
            if (t == typeof(short) || t == typeof(byte) || t == typeof(sbyte) || t == typeof(ushort))
                return Expression.Call(WriteIntMethod, sbParam, Expression.Convert(valueExpr, typeof(int)));
            if (t == typeof(uint))
                return Expression.Call(WriteLongMethod, sbParam, Expression.Convert(valueExpr, typeof(long)));
            if (t.IsEnum)
            {
                var under = Enum.GetUnderlyingType(t);
                if (under == typeof(long) || under == typeof(uint))
                    return Expression.Call(WriteLongMethod, sbParam, Expression.Convert(valueExpr, typeof(long)));
                return Expression.Call(WriteIntMethod, sbParam, Expression.Convert(valueExpr, typeof(int)));
            }
            if (t == typeof(int[])) return Expression.Call(WriteIntArrayMethod, sbParam, valueExpr);
            if (t == typeof(double[])) return Expression.Call(WriteDoubleArrayMethod, sbParam, valueExpr);
            if (t == typeof(string[])) return Expression.Call(WriteStringArrayMethod, sbParam, valueExpr);
            if (t.IsArray)
            {
                var elem = t.GetElementType();
                var elemDel = GetTypedWriterLocked(elem, compiling);
                return Expression.Call(WriteArrayGenericMethod.MakeGenericMethod(elem), sbParam, valueExpr, Expression.Constant(elemDel));
            }
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
            {
                var elem = t.GetGenericArguments()[0];
                var elemDel = GetTypedWriterLocked(elem, compiling);
                return Expression.Call(WriteListGenericMethod.MakeGenericMethod(elem), sbParam, valueExpr, Expression.Constant(elemDel));
            }
            if (compiling.Contains(t))
                return Expression.Call(WriteDynamicMethod, sbParam, Expression.Convert(valueExpr, typeof(object)));
            var nestedDel = GetTypedWriterLocked(t, compiling);
            return Expression.Invoke(Expression.Constant(nestedDel), sbParam, valueExpr);
        }

        private static void WriteDynamic(StringBuilder sb, object value)
        {
            if (value == null) { sb.Append("null"); return; }
            var t = value.GetType();
            Action<StringBuilder, object> writer;
            lock (CompileLock)
            {
                if (!ObjectWriters.TryGetValue(t, out writer))
                {
                    var typed = GetTypedWriterLocked(t, new HashSet<Type>());
                    var sbP = Expression.Parameter(typeof(StringBuilder), "sb");
                    var objP = Expression.Parameter(typeof(object), "obj");
                    var call = Expression.Invoke(Expression.Constant(typed), sbP, Expression.Convert(objP, t));
                    writer = Expression.Lambda<Action<StringBuilder, object>>(call, sbP, objP).Compile();
                    ObjectWriters[t] = writer;
                }
            }
            writer(sb, value);
        }

        private static void WriteBool(StringBuilder sb, bool value) => sb.Append(value ? "true" : "false");

        private static void WriteInt(StringBuilder sb, int value)
        {
            if (value == 0) { sb.Append('0'); return; }
            if (value == -1) { sb.Append("-1"); return; }
            if (value == 1) { sb.Append('1'); return; }
            if (value == int.MinValue) { sb.Append("-2147483648"); return; }
            var buf = intBuffer ?? (intBuffer = new char[16]);
            bool neg = value < 0;
            int v = neg ? -value : value;
            int pos = 16;
            while (v > 0)
            {
                int q = v / 10;
                buf[--pos] = (char)('0' + (v - q * 10));
                v = q;
            }
            if (neg) buf[--pos] = '-';
            sb.Append(buf, pos, 16 - pos);
        }

        private static void WriteLong(StringBuilder sb, long value)
        {
            if (value >= int.MinValue && value <= int.MaxValue) { WriteInt(sb, (int)value); return; }
            sb.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        private static void WriteDouble(StringBuilder sb, double value)
        {
            if (value == 0.0) { sb.Append('0'); return; }
            if (value == 1.0) { sb.Append('1'); return; }
            if (double.IsNaN(value)) { sb.Append("\"NaN\""); return; }
            if (double.IsPositiveInfinity(value)) { sb.Append("\"INF\""); return; }
            if (double.IsNegativeInfinity(value)) { sb.Append("\"-INF\""); return; }
            if (value >= -2147483647.0 && value <= 2147483647.0)
            {
                int iv = (int)value;
                if (iv == value) { WriteInt(sb, iv); return; }
            }
            sb.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        private static void WriteFloat(StringBuilder sb, float value)
        {
            if (value == 0f) { sb.Append('0'); return; }
            if (value == 1f) { sb.Append('1'); return; }
            if (float.IsNaN(value)) { sb.Append("\"NaN\""); return; }
            if (float.IsPositiveInfinity(value)) { sb.Append("\"INF\""); return; }
            if (float.IsNegativeInfinity(value)) { sb.Append("\"-INF\""); return; }
            if (value >= -16777215f && value <= 16777215f)
            {
                int iv = (int)value;
                if (iv == value) { WriteInt(sb, iv); return; }
            }
            sb.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        private static void WriteString(StringBuilder sb, string value)
        {
            if (value == null) { sb.Append("null"); return; }
            sb.Append('"');
            int len = value.Length;
            int runStart = 0;
            for (int i = 0; i < len; i++)
            {
                char ch = value[i];
                if (ch >= 0x20 && ch != '"' && ch != '\\') continue;
                if (i > runStart) sb.Append(value, runStart, i - runStart);
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        sb.Append("\\u00");
                        sb.Append((char)(((ch >> 4) & 0xF) < 10 ? '0' + ((ch >> 4) & 0xF) : 'a' + (((ch >> 4) & 0xF) - 10)));
                        sb.Append((char)((ch & 0xF) < 10 ? '0' + (ch & 0xF) : 'a' + ((ch & 0xF) - 10)));
                        break;
                }
                runStart = i + 1;
            }
            if (runStart < len) sb.Append(value, runStart, len - runStart);
            sb.Append('"');
        }

        private static void WriteIntArray(StringBuilder sb, int[] arr)
        {
            if (arr == null) { sb.Append("null"); return; }
            sb.Append('[');
            for (int i = 0; i < arr.Length; i++)
            {
                if (i > 0) sb.Append(',');
                WriteInt(sb, arr[i]);
            }
            sb.Append(']');
        }

        private static void WriteDoubleArray(StringBuilder sb, double[] arr)
        {
            if (arr == null) { sb.Append("null"); return; }
            sb.Append('[');
            for (int i = 0; i < arr.Length; i++)
            {
                if (i > 0) sb.Append(',');
                WriteDouble(sb, arr[i]);
            }
            sb.Append(']');
        }

        private static void WriteStringArray(StringBuilder sb, string[] arr)
        {
            if (arr == null) { sb.Append("null"); return; }
            sb.Append('[');
            for (int i = 0; i < arr.Length; i++)
            {
                if (i > 0) sb.Append(',');
                WriteString(sb, arr[i]);
            }
            sb.Append(']');
        }

        private static void WriteArray<T>(StringBuilder sb, T[] arr, Action<StringBuilder, T> elemWriter)
        {
            if (arr == null) { sb.Append("null"); return; }
            sb.Append('[');
            for (int i = 0; i < arr.Length; i++)
            {
                if (i > 0) sb.Append(',');
                elemWriter(sb, arr[i]);
            }
            sb.Append(']');
        }

        private static void WriteList<T>(StringBuilder sb, List<T> list, Action<StringBuilder, T> elemWriter)
        {
            if (list == null) { sb.Append("null"); return; }
            sb.Append('[');
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) sb.Append(',');
                elemWriter(sb, list[i]);
            }
            sb.Append(']');
        }
    }
    public static class ObservationContract
    {
        [ThreadStatic] private static DataContractJsonSerializer serializer;

        private static DataContractJsonSerializer Serializer
            => serializer ?? (serializer = new DataContractJsonSerializer(typeof(ObservationDto)));

        public static string Serialize(AgentObservation observation, Mandate mandate)
            => FastJsonContractWriter.SerializeObservation(ObservationDto.From(observation, mandate, forSerialization: true));

        public static ObservationDto Deserialize(string json)
        {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var dto = (ObservationDto)Serializer.ReadObject(stream);
                if (dto.Schema != AgentObservation.SchemaVersion) throw new InvalidDataException("Unsupported observation schema."); return dto;
            }
        }
    }
}
