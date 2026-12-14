using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Anthropocene.Simulation
{
    public static class ElderActorLaborContract
    {
        public const int NativeContractVersion = 14, ActionSchemaVersion = 13,
            ObservationSchemaVersion = 14, EnvironmentSchemaVersion = 14,
            ReplaySchemaVersion = 14;
        public const int RegistryVersion = 2, CatalogSchemaVersion = 2,
            AttemptSchemaVersion = 2, FeedbackSchemaVersion = 2,
            ReasonRegistryVersion = 2;
        public const int CoreWidth = 138;
        public const int SpecialtyRows = 15, RoleRows = 14, ActivityRows = 32,
            SpecialtyBaseWidth = 14, SpecialtyHistoryWidth = 12, SpecialtyRetryWidth = 10,
            SpecialtyFeatureWidth = SpecialtyBaseWidth + SpecialtyHistoryWidth + SpecialtyRetryWidth, // 36
            ActivityBaseWidth = 54, ActivityHistoryWidth = 18, ActivityRetryWidth = 12,
            ActivityFeatureWidth = ActivityBaseWidth + ActivityHistoryWidth + ActivityRetryWidth, // 84
            ResourceRows = 28, ResourceFeatureWidth = 10, CommodityFeatureWidth = 10,
            ResourceHistoryWidth = 6, JoinedResourceWidth = ResourceFeatureWidth + CommodityFeatureWidth + ResourceHistoryWidth, // 26
            GoodsRows = 20, TradeGroupRows = 7, LivestockSpeciesRows = 6, CapabilityRows = 22,
            MaxProposals = 2,
            FeasibilityCostMaximum = 1 + SpecialtyRows + 1 + RoleRows * (ActivityRows + 1) + 11, // 490
            DecisionFeasibilityCostMaximum = FeasibilityCostMaximum * MaxProposals; // 980

        public static readonly string[] SpecialtyIds = new[] { "idle" }
            .Concat(WorkforceRoles.All).ToArray();
        public static readonly string[] ActivityIds =
        {
            // 0..10: subsistence, raw extraction, field, herd, fishing
            "idle", "food.gather", "stock.stone", "stock.clay", "stock.wood",
            "field.operation", "field.expansion", "herd.management", "herd.expansion",
            "fishing.harvest", "fishing.development",
            // 11..21: base 11 CraftGoods
            "goods.hand-tools", "goods.pots", "goods.cloth", "goods.farm-tools",
            "goods.housing", "goods.tools", "goods.animal-fabric", "goods.light-housing",
            "goods.herding-tools", "goods.housing-material", "goods.fishing-tools",
            // 22..30: PR #49-#61 CraftGoods
            "infra.canal-construction", "infra.canal-maintenance",
            "infra.civic-construction", "infra.civic-maintenance",
            "infra.sanitation-construction", "infra.sanitation-maintenance",
            "infra.kiln-construction", "goods.kiln-pots", "infra.weir-construction",
            // 31: PR #51 non-recipe Steward activity
            "civic.stewardship"
        };
        public static readonly string[] ResourceIds =
        {
            "resident-work", "stone", "clay", "wood", "plant-food", "animal-food",
            "animal-fabric", "housing-material", "cloth", "hand-tools", "tools",
            "farm-tools", "herding-tools", "fishing-tools", "terrestrial-food",
            "aquatic-food", "pasture-food", "freshwater", "cultivable-capital", "food-room",
            "aquatic-food-store", "irrigation-water", "sanitation-water", "civic-capital",
            "sanitation-capital", "kiln-service", "weir-capacity", "expedition-haul-capacity"
        };
        public static readonly string[] CraftGoodIds = Enum.GetNames(typeof(CraftGood));
        public static readonly string[] TradeGroupIds =
        {
            "clothing", "housing", "tents", "pots", "tools", "materials", "food"
        };
        public static readonly string[] LivestockSpeciesIds =
        {
            "antelope", "goat", "bison", "cattle", "camel", "horse"
        };
        public static readonly string[] CapabilityIds =
        {
            // 3 domains
            "AnimalHusbandry", "Cultivation", "Watercraft",
            // 5 first-tier crafts
            "Toolmaking", "Pottery", "Weaving", "Carpentry", "Construction",
            // 8 second-tier crafts (Q1: Sailing and FoodPreservation active day one)
            "KilnFiring", "Plough", "Irrigation", "Sailing", "Netmaking", "Dairying", "FishWeirs", "FoodPreservation",
            // 2 convergence
            "WheelAndAxle", "CopperWorking",
            // 4 civic precedents
            "CeremonialIntegration", "CivicOrganization", "TokensAndAccounting", "PlannedQuartersAndDrainage"
        };
        public static readonly string[] ReasonIds =
        {
            "none", "catalog-unavailable", "unsupported-action-schema",
            "specialty-row-count", "specialty-nonfinite", "specialty-negative",
            "specialty-masked-nonzero", "specialty-sum", "activity-specialty-row-count",
            "activity-row-count", "activity-nonfinite", "activity-negative",
            "activity-masked-nonzero", "activity-sum", "fallback-after-retry",
            "actual-work-unavailable", "planned-output-unavailable",
            "realized-output-unavailable", "resource-receipt-unavailable", "camp-vanished"
        };
        public static readonly string RegistryDigest = ComputeRegistryDigest();
        public static readonly string ReasonRegistryDigest = ComputeReasonRegistryDigest();

        static ElderActorLaborContract()
        {
            if (SpecialtyIds.Length != SpecialtyRows ||
                WorkforceRoles.All.Length != RoleRows ||
                ActivityIds.Length != ActivityRows ||
                ResourceIds.Length != ResourceRows ||
                CraftGoodIds.Length != GoodsRows ||
                TradeGroupIds.Length != TradeGroupRows ||
                LivestockSpeciesIds.Length != LivestockSpeciesRows ||
                CapabilityIds.Length != CapabilityRows)
                throw new InvalidOperationException(
                    "Actor-labor registry v2 dimensions changed without a contract migration.");
        }

        internal static int FlatActivity(int role, int activity)
            => checked(role * ActivityRows + activity);
        internal static int ReasonCode(string id)
        {
            int code = Array.IndexOf(ReasonIds, id);
            return code < 0 ? 0 : code;
        }
        private static string ComputeRegistryDigest()
        {
            string canonical =
                "r6-registry-v" + RegistryVersion.ToString(CultureInfo.InvariantCulture) + "|" +
                CoreWidth.ToString(CultureInfo.InvariantCulture) + "|" +
                SpecialtyFeatureWidth.ToString(CultureInfo.InvariantCulture) + "|" +
                ActivityFeatureWidth.ToString(CultureInfo.InvariantCulture) + "|" +
                JoinedResourceWidth.ToString(CultureInfo.InvariantCulture) + "|" +
                "specialties=" + string.Join(",", SpecialtyIds) +
                "|activities=" + string.Join(",", ActivityIds) +
                "|resources=" + string.Join(",", ResourceIds) +
                "|craft_goods=" + string.Join(",", CraftGoodIds) +
                "|trade_groups=" + string.Join(",", TradeGroupIds) +
                "|livestock_species=" + string.Join(",", LivestockSpeciesIds) +
                "|capabilities=" + string.Join(",", CapabilityIds);
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(canonical)))
                    .Replace("-", "").ToLowerInvariant();
        }
        private static string ComputeReasonRegistryDigest()
        {
            string canonical = "r6-reason-v" + ReasonRegistryVersion.ToString(CultureInfo.InvariantCulture) +
                "|" + string.Join("|", ReasonIds);
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(canonical)))
                    .Replace("-", "").ToLowerInvariant();
        }
    }

    [Serializable]
    public sealed class ElderActorLaborViolation
    {
        public int ReasonCode;
        public string Reason, Knowledge, Unit, Phase;
        public int[] SpecialtyRows = Array.Empty<int>(), ActivityRows = Array.Empty<int>();
        public double Requested, Available, Severity;
        public bool RequestedKnown = true, AvailableKnown = true;
        public bool? Avoidable;
        public ElderActorLaborViolation Copy() => new ElderActorLaborViolation
        {
            ReasonCode = ReasonCode, Reason = Reason, Knowledge = Knowledge, Unit = Unit,
            Phase = Phase, SpecialtyRows = (int[])SpecialtyRows.Clone(),
            ActivityRows = (int[])ActivityRows.Clone(), Requested = Requested,
            Available = Available, Severity = Severity, RequestedKnown = RequestedKnown,
            AvailableKnown = AvailableKnown, Avoidable = Avoidable
        };
    }

    [Serializable]
    public sealed class ElderActorLaborSpecialtyRow
    {
        public int Row;
        public string Id, RequiredTechnology, UnavailableReason;
        public bool Present, Known, ActorControllable, WholeResidents;
        public double[] Features = new double[ElderActorLaborContract.SpecialtyFeatureWidth];
        public ElderActorLaborSpecialtyRow Copy()
        {
            var copy = (ElderActorLaborSpecialtyRow)MemberwiseClone();
            copy.Features = (double[])Features.Clone(); return copy;
        }
    }

    [Serializable]
    public sealed class ElderActorLaborActivityRow
    {
        public int Row, SpecialtyRow, ActivityRow;
        public double RecipeScheduleOrdinal;
        public string SpecialtyId, ActivityId, Phase, Unit, OutputGood, OutputUnit,
            UnavailableReason;
        public bool Present, Known, ActorControllable, FractionalWorkerTime,
            Nonlinear, VisibleCompetitionPossible, MaxWorkerYearsKnown,
            OutputCapacityKnown, SpecialistOnly, IsOperationOrHarvest,
            IsDevelopmentOrExpansion, OutputsStone, OutputsClay, OutputsWood;
        public double MaxWorkerYears, CapacityPerWorkerYearLower,
            CapacityPerWorkerYearUpper, StonePerOutput, ClayPerOutput, WoodPerOutput,
            PlantFoodPerOutput, AnimalFoodPerOutput, AnimalFabricPerOutput,
            HousingMaterialPerOutput, ClothPerOutput, ConstructionMaterialPerOutput,
            ToolServicePerOutput;
        public double[] Features = new double[ElderActorLaborContract.ActivityFeatureWidth];
        public ElderActorLaborActivityRow Copy()
        {
            var copy = (ElderActorLaborActivityRow)MemberwiseClone();
            copy.Features = (double[])Features.Clone(); return copy;
        }
    }

    [Serializable]
    public sealed class ElderActorLaborResourceRow
    {
        public int Row;
        public string ResourceId, Unit, Phase, Reason;
        public bool Present, Known, CompetitionPossible, HasRemoteAccessible, IsCapitalOrServiceStock;
        public double Opening, LocallyAccessible, FixedReserved;
        public double[] Features = new double[ElderActorLaborContract.ResourceFeatureWidth];
        public ElderActorLaborResourceRow Copy()
        {
            var copy = (ElderActorLaborResourceRow)MemberwiseClone();
            copy.Features = (double[])Features.Clone(); return copy;
        }
    }

    [Serializable]
    public sealed class ElderActorLaborCatalog
    {
        public int SchemaVersion = ElderActorLaborContract.CatalogSchemaVersion;
        public int RegistryVersion = ElderActorLaborContract.RegistryVersion;
        public int ReasonRegistryVersion = ElderActorLaborContract.ReasonRegistryVersion;
        public int CampId, Turn, Population, ScoutDispatchPopulation;
        public double TurnYears;
        public string[] SpecialtyIds = Array.Empty<string>(), ActivityIds = Array.Empty<string>(),
            ReasonIds = Array.Empty<string>();
        public ElderActorLaborSpecialtyRow[] SpecialtyRows = Array.Empty<ElderActorLaborSpecialtyRow>();
        public bool[] SpecialtyMask = Array.Empty<bool>();
        public bool[][] ActivityMask = Array.Empty<bool[]>();
        public ElderActorLaborActivityRow[] ActivityRows = Array.Empty<ElderActorLaborActivityRow>();
        public ElderActorLaborResourceRow[] Resources = Array.Empty<ElderActorLaborResourceRow>();
        public string RegistryDigest, ReasonRegistryDigest, Digest;
        public ElderActorLaborCatalog Copy() => new ElderActorLaborCatalog
        {
            SchemaVersion = SchemaVersion, RegistryVersion = RegistryVersion,
            ReasonRegistryVersion = ReasonRegistryVersion, CampId = CampId, Turn = Turn,
            Population = Population, ScoutDispatchPopulation = ScoutDispatchPopulation, TurnYears = TurnYears,
            SpecialtyIds = (string[])SpecialtyIds.Clone(), ActivityIds = (string[])ActivityIds.Clone(),
            ReasonIds = (string[])ReasonIds.Clone(),
            SpecialtyRows = SpecialtyRows.Select(row => row.Copy()).ToArray(),
            SpecialtyMask = (bool[])SpecialtyMask.Clone(),
            ActivityMask = ActivityMask.Select(row => (bool[])row.Clone()).ToArray(),
            ActivityRows = ActivityRows.Select(row => row.Copy()).ToArray(),
            Resources = Resources.Select(row => row.Copy()).ToArray(),
            RegistryDigest = RegistryDigest, ReasonRegistryDigest = ReasonRegistryDigest,
            Digest = Digest
        };
    }

    [Serializable]
    public sealed class ElderActorLaborAttempt
    {
        public int SchemaVersion = ElderActorLaborContract.AttemptSchemaVersion;
        public int CampId, Attempt, RemainingProposals;
        public bool Valid, Fallback;
        public double[] RequestedSpecialtyAllocation = new double[ElderActorLaborContract.SpecialtyRows];
        public double[] RequestedSpecialtyResidents = new double[ElderActorLaborContract.SpecialtyRows];
        public int[] AcceptedSpecialtyResidents = new int[ElderActorLaborContract.SpecialtyRows];
        public double[][] RequestedActivityAllocation = Matrix(),
            RequestedActivityWorkerYears = Matrix(), PlannedActivityWorkerYears = Matrix();
        public ElderActorLaborViolation[] Violations = Array.Empty<ElderActorLaborViolation>();
        public string CatalogDigest;
        public double FeasibilityCost;
        internal static double[][] Matrix() => Enumerable.Range(0,
            ElderActorLaborContract.RoleRows).Select(_ =>
                new double[ElderActorLaborContract.ActivityRows]).ToArray();
        internal static double[][] Clone(double[][] source) => source?.Select(row =>
            (double[])row?.Clone()).ToArray();
        public ElderActorLaborAttempt Copy() => new ElderActorLaborAttempt
        {
            SchemaVersion = SchemaVersion, CampId = CampId, Attempt = Attempt,
            RemainingProposals = RemainingProposals, Valid = Valid, Fallback = Fallback,
            RequestedSpecialtyAllocation = (double[])RequestedSpecialtyAllocation.Clone(),
            RequestedSpecialtyResidents = (double[])RequestedSpecialtyResidents.Clone(),
            AcceptedSpecialtyResidents = (int[])AcceptedSpecialtyResidents.Clone(),
            RequestedActivityAllocation = Clone(RequestedActivityAllocation),
            RequestedActivityWorkerYears = Clone(RequestedActivityWorkerYears),
            PlannedActivityWorkerYears = Clone(PlannedActivityWorkerYears),
            Violations = Violations.Select(item => item.Copy()).ToArray(),
            CatalogDigest = CatalogDigest, FeasibilityCost = FeasibilityCost
        };
    }

    [Serializable]
    public sealed class ElderActorLaborFeedback
    {
        public int SchemaVersion = ElderActorLaborContract.FeedbackSchemaVersion;
        public int CampId, DecisionTurn, ExecutionComparatorAttempt, FallbackReasonCode;
        public string ParentDecisionId, FoundingParentDecisionId, FallbackReason;
        public bool Fallback;
        public ElderActorLaborCatalog DecisionCatalog;
        public ElderActorLaborAttempt InitialRequest, FinalSampledRequest;
        public double[][] CommittedActivityWorkerYears = ElderActorLaborAttempt.Matrix();
        public double?[][] ActualSchedulerConsumedWorkerYears = NullableMatrix();
        public bool[][] ActualWorkerYearsKnown = BoolMatrix();
        public string[][] ActualWorkerYearsReasons = StringMatrix();
        public int[][] ActualWorkerYearsReasonCodes = IntMatrix();
        public double?[] PlannedGoodsOutput = new double?[ElderActorLaborContract.GoodsRows],
            RealizedGoodsOutput = new double?[ElderActorLaborContract.GoodsRows],
            RealizedResourceReceipts = new double?[ElderActorLaborContract.ResourceRows];
        public bool[] PlannedGoodsOutputKnown = new bool[ElderActorLaborContract.GoodsRows],
            GoodsOutputKnown = new bool[ElderActorLaborContract.GoodsRows],
            ResourceReceiptKnown = new bool[ElderActorLaborContract.ResourceRows];
        public string[] PlannedGoodsOutputReasons = new string[ElderActorLaborContract.GoodsRows],
            GoodsOutputReasons = new string[ElderActorLaborContract.GoodsRows],
            ResourceReceiptReasons = new string[ElderActorLaborContract.ResourceRows];
        public int[] PlannedGoodsOutputReasonCodes = new int[ElderActorLaborContract.GoodsRows],
            GoodsOutputReasonCodes = new int[ElderActorLaborContract.GoodsRows],
            ResourceReceiptReasonCodes = new int[ElderActorLaborContract.ResourceRows];
        private static double?[][] NullableMatrix() => Enumerable.Range(0,
            ElderActorLaborContract.RoleRows).Select(_ => new double?[ElderActorLaborContract.ActivityRows]).ToArray();
        private static bool[][] BoolMatrix() => Enumerable.Range(0,
            ElderActorLaborContract.RoleRows).Select(_ => new bool[ElderActorLaborContract.ActivityRows]).ToArray();
        private static string[][] StringMatrix() => Enumerable.Range(0,
            ElderActorLaborContract.RoleRows).Select(_ => new string[ElderActorLaborContract.ActivityRows]).ToArray();
        private static int[][] IntMatrix() => Enumerable.Range(0,
            ElderActorLaborContract.RoleRows).Select(_ => new int[ElderActorLaborContract.ActivityRows]).ToArray();
        public ElderActorLaborFeedback Copy()
        {
            var copy = (ElderActorLaborFeedback)MemberwiseClone();
            copy.DecisionCatalog = DecisionCatalog?.Copy(); copy.InitialRequest = InitialRequest?.Copy();
            copy.FinalSampledRequest = FinalSampledRequest?.Copy();
            copy.CommittedActivityWorkerYears = ElderActorLaborAttempt.Clone(CommittedActivityWorkerYears);
            copy.ActualSchedulerConsumedWorkerYears = ActualSchedulerConsumedWorkerYears.Select(row => (double?[])row.Clone()).ToArray();
            copy.ActualWorkerYearsKnown = ActualWorkerYearsKnown.Select(row => (bool[])row.Clone()).ToArray();
            copy.ActualWorkerYearsReasons = ActualWorkerYearsReasons.Select(row => (string[])row.Clone()).ToArray();
            copy.ActualWorkerYearsReasonCodes = ActualWorkerYearsReasonCodes.Select(row => (int[])row.Clone()).ToArray();
            copy.PlannedGoodsOutput = (double?[])PlannedGoodsOutput.Clone(); copy.RealizedGoodsOutput = (double?[])RealizedGoodsOutput.Clone();
            copy.RealizedResourceReceipts = (double?[])RealizedResourceReceipts.Clone();
            copy.PlannedGoodsOutputKnown = (bool[])PlannedGoodsOutputKnown.Clone(); copy.GoodsOutputKnown = (bool[])GoodsOutputKnown.Clone();
            copy.ResourceReceiptKnown = (bool[])ResourceReceiptKnown.Clone();
            copy.PlannedGoodsOutputReasons = (string[])PlannedGoodsOutputReasons.Clone(); copy.GoodsOutputReasons = (string[])GoodsOutputReasons.Clone();
            copy.ResourceReceiptReasons = (string[])ResourceReceiptReasons.Clone();
            copy.PlannedGoodsOutputReasonCodes = (int[])PlannedGoodsOutputReasonCodes.Clone(); copy.GoodsOutputReasonCodes = (int[])GoodsOutputReasonCodes.Clone();
            copy.ResourceReceiptReasonCodes = (int[])ResourceReceiptReasonCodes.Clone(); return copy;
        }
    }

    internal sealed class ElderActorLaborRejectedException : InvalidOperationException
    {
        internal readonly ElderActorLaborAttempt Attempt;
        internal ElderActorLaborRejectedException(ElderActorLaborAttempt attempt)
            : base("Actor-labor proposal requires rejection/retry before turn execution.")
            => Attempt = attempt?.Copy();
    }

    internal static class ElderActorLaborCompiler
    {
        private const double Epsilon = 1e-9;
        internal static ElderActorLaborCatalog BuildCatalog(WorldState world, Camp camp,
            FishingAccessPlan fishingAccess = null, ElderActorLaborFeedback previous = null,
            ElderActorLaborAttempt retryAttempt = null, int scoutDispatchPopulation = -1)
        {
            if (world == null || camp == null) throw new ArgumentNullException();
            double years = world.Config.TurnDays / world.Config.DaysPerYear;
            if (!(years > 0) || !ElderRLContract.Finite(years)) throw new InvalidOperationException("Invalid actor-labor horizon.");
            var demand = CampProductionDemand.BuildPhysical(world, camp, EconomicIntent.From(camp), false, true, 0, fishingAccess);
            int scoutPop = scoutDispatchPopulation >= 0
                ? scoutDispatchPopulation
                : HeuristicTribePolicy.PreviewScoutDispatchPopulation(world, camp);
            var irrigationCandidates = IrrigationEconomy.Enabled(world) && CultivationEconomy.Enabled(camp)
                ? IrrigationEconomy.ObserveOpportunities(world, camp)
                : Array.Empty<IrrigationCandidateObservation>();
            double canalUpkeepNeed = IrrigationEconomy.Enabled(world) ? IrrigationEconomy.UpkeepDemand(world, camp, years) : 0;
            bool hasWeirSite = WeirEconomy.Enabled(world, camp) && fishingAccess?.Grounds != null &&
                fishingAccess.Grounds.Any(g => WeirEconomy.Suitable(world, g.TileId));
            bool kilnEnabled = KilnEconomy.Enabled(world, camp);
            double kilnService = kilnEnabled ? KilnEconomy.Service(world, camp, years) : 0;
            bool stewardEnabled = CivicGovernance.StewardAvailable(world, camp);
            bool civicRecipesOk = CivicGovernance.CivicRecipesAvailable(world, camp);
            bool sanitRecipesOk = CivicGovernance.SanitationRecipesAvailable(world, camp);
            var neo = world.Config.Neolithic;
            double scaleSpan = Math.Max(1d, neo.SpecialistScalePopulation - neo.SpecialistScaleOnsetPopulation);
            double scaleBonus = neo.SpecialistScaleMaxBonus > 0
                ? neo.SpecialistScaleMaxBonus * Numbers.Clamp((camp.Population - neo.SpecialistScaleOnsetPopulation) / scaleSpan, 0, 1)
                : 0;

            var specialtyMask = new bool[ElderActorLaborContract.SpecialtyRows]; specialtyMask[0] = true;
            var specialties = new ElderActorLaborSpecialtyRow[ElderActorLaborContract.SpecialtyRows];
            specialties[0] = Specialty(0, "idle", true, null, true, false, false, false, false, false, false, false, 0, camp, previous, retryAttempt);
            for (int role = 0; role < ElderActorLaborContract.RoleRows; role++)
            {
                string id = WorkforceRoles.All[role], tech = EconomicIntents.RequiredTechnology(id);
                bool techOk = tech == null || camp.People.HasTech(tech);
                bool capable = techOk && (id != WorkforceRoles.Farmer || demand.CultivationEnabled) &&
                    (id != WorkforceRoles.Herder || demand.HusbandryEnabled) &&
                    (id != WorkforceRoles.Fisher || FishingEconomy.FeatureEnabled(world, camp)) &&
                    (id != WorkforceRoles.Steward || stewardEnabled);
                specialtyMask[role + 1] = capable;
                bool isSpecialist = id != WorkforceRoles.Gatherer && id != WorkforceRoles.Craftsperson && id != WorkforceRoles.Steward;
                specialties[role + 1] = Specialty(role + 1, id, capable, tech, techOk,
                    id == WorkforceRoles.Gatherer,
                    id == WorkforceRoles.Gatherer || id == WorkforceRoles.Stonecutter || id == WorkforceRoles.ClayMiner || id == WorkforceRoles.Woodcutter,
                    id == WorkforceRoles.Farmer, id == WorkforceRoles.Herder, id == WorkforceRoles.Fisher,
                    id == WorkforceRoles.Craftsperson || WorkforceRoles.Specialists.Contains(id),
                    id == WorkforceRoles.Steward, isSpecialist ? scaleBonus : 0, camp, previous, retryAttempt);
            }
            var masks = Enumerable.Range(0, ElderActorLaborContract.RoleRows).Select(_ => new bool[ElderActorLaborContract.ActivityRows]).ToArray();
            var rows = new List<ElderActorLaborActivityRow>(ElderActorLaborContract.RoleRows * ElderActorLaborContract.ActivityRows);
            var recipes = demand.Recipes.ToDictionary(recipe => recipe.Good);
            for (int role = 0; role < ElderActorLaborContract.RoleRows; role++)
                for (int activity = 0; activity < ElderActorLaborContract.ActivityRows; activity++)
                {
                    var row = NewActivity(role, activity, WorkforceRoles.All[role], years, camp.Population);
                    bool enabled = activity == 0 || specialtyMask[role + 1] &&
                        ActivityAvailable(world, camp, fishingAccess, recipes,
                            WorkforceRoles.All[role], activity, row, irrigationCandidates, canalUpkeepNeed,
                            hasWeirSite, kilnEnabled, kilnService, stewardEnabled, civicRecipesOk, sanitRecipesOk);
                    row.Present = row.Known = row.ActorControllable = enabled; masks[role][activity] = enabled;
                    if (!enabled && row.UnavailableReason == null) row.UnavailableReason = specialtyMask[role + 1] ? "activity-not-supported" : "specialty-unavailable";
                    row.Features = ActivityFeatures(row, previous, retryAttempt); rows.Add(row);
                }
            var catalog = new ElderActorLaborCatalog
            {
                CampId = camp.Id, Turn = world.Turn, Population = Math.Max(0, camp.Population),
                ScoutDispatchPopulation = Math.Max(0, scoutPop), TurnYears = years,
                SpecialtyIds = (string[])ElderActorLaborContract.SpecialtyIds.Clone(), ActivityIds = (string[])ElderActorLaborContract.ActivityIds.Clone(),
                ReasonIds = (string[])ElderActorLaborContract.ReasonIds.Clone(), SpecialtyRows = specialties,
                SpecialtyMask = specialtyMask, ActivityMask = masks, ActivityRows = rows.ToArray(),
                Resources = BuildResources(world, camp, demand, years, kilnService, fishingAccess),
                RegistryDigest = ElderActorLaborContract.RegistryDigest,
                ReasonRegistryDigest = ElderActorLaborContract.ReasonRegistryDigest
            };
            catalog.Digest = Digest(catalog); return catalog;
        }

        private static ElderActorLaborSpecialtyRow Specialty(int row, string id, bool present, string tech, bool techOk,
            bool food, bool raw, bool field, bool herd, bool fishing, bool craft, bool steward, double scaleBonus,
            Camp camp, ElderActorLaborFeedback previous, ElderActorLaborAttempt retryAttempt)
        {
            var result = new ElderActorLaborSpecialtyRow { Row = row, Id = id, RequiredTechnology = tech, Present = present,
                Known = true, ActorControllable = present, WholeResidents = true,
                UnavailableReason = present ? null : tech != null && !techOk ? "required-technology-unavailable" : "physical-capability-unavailable" };
            var features = new double[ElderActorLaborContract.SpecialtyFeatureWidth];
            // Base 14 [0..13]
            features[0] = present ? 1d : 0;
            features[1] = 1d;
            features[2] = present ? 1d : 0;
            features[3] = 1d;
            features[4] = row == 0 ? 1d : 0;
            features[5] = food ? 1d : 0;
            features[6] = raw ? 1d : 0;
            features[7] = field ? 1d : 0;
            features[8] = herd ? 1d : 0;
            features[9] = fishing ? 1d : 0;
            features[10] = craft ? 1d : 0;
            features[11] = techOk ? 1d : 0;
            features[12] = steward ? 1d : 0;
            features[13] = ElderRLContract.Finite(scaleBonus) ? scaleBonus : 0;
            // History 12 [14..25]
            double currentHead = row == 0 ? 0 : camp.Workforce.Assignments.Where(a => a.Role == id).Sum(a => a.Population);
            double popDenom = Math.Max(1, camp.Population);
            features[14] = currentHead;
            features[15] = currentHead / popDenom;
            if (previous?.FinalSampledRequest != null && row < previous.FinalSampledRequest.RequestedSpecialtyAllocation.Length)
            {
                features[16] = 1d;
                features[17] = previous.FinalSampledRequest.RequestedSpecialtyAllocation[row];
                features[18] = previous.FinalSampledRequest.AcceptedSpecialtyResidents[row];
                features[19] = previous.FinalSampledRequest.AcceptedSpecialtyResidents[row] / Math.Max(1d, previous.DecisionCatalog?.Population ?? 1);
                if (row > 0 && row - 1 < previous.CommittedActivityWorkerYears.Length)
                {
                    int r = row - 1;
                    features[20] = previous.CommittedActivityWorkerYears[r].Sum();
                    double consumed = 0; int knownCount = 0;
                    for (int a = 0; a < previous.ActualWorkerYearsKnown[r].Length; a++)
                        if (previous.ActualWorkerYearsKnown[r][a] && previous.ActualSchedulerConsumedWorkerYears[r][a].HasValue)
                        { consumed += previous.ActualSchedulerConsumedWorkerYears[r][a].Value; knownCount++; }
                    features[21] = consumed;
                    features[22] = knownCount > 0 ? 1d : 0;
                }
                features[23] = previous.Fallback ? 1d : 0;
                var prevViols = (previous.InitialRequest?.Violations ?? Array.Empty<ElderActorLaborViolation>())
                    .Where(v => v.SpecialtyRows != null && v.SpecialtyRows.Contains(row)).ToArray();
                features[24] = prevViols.Length;
                features[25] = prevViols.Length > 0 ? prevViols.Max(v => v.Severity) : 0;
            }
            // Retry 10 [26..35]
            if (retryAttempt != null && row < retryAttempt.RequestedSpecialtyAllocation.Length)
            {
                features[26] = 1d;
                features[27] = retryAttempt.RequestedSpecialtyAllocation[row];
                features[28] = retryAttempt.AcceptedSpecialtyResidents[row];
                var rViols = (retryAttempt.Violations ?? Array.Empty<ElderActorLaborViolation>())
                    .Where(v => v.SpecialtyRows != null && v.SpecialtyRows.Contains(row)).ToArray();
                features[29] = rViols.Length > 0 ? 1d : 0;
                features[30] = rViols.Length;
                features[31] = rViols.Length > 0 ? rViols.Max(v => v.Severity) : 0;
                features[32] = rViols.Any(v => v.Reason == "specialty-sum") ? 1d : 0;
                features[33] = rViols.Any(v => v.Reason == "specialty-negative") ? 1d : 0;
                features[34] = rViols.Any(v => v.Reason == "specialty-masked-nonzero") ? 1d : 0;
                features[35] = rViols.Any(v => v.Reason == "specialty-nonfinite") ? 1d : 0;
            }
            result.Features = features;
            return result;
        }

        private static ElderActorLaborActivityRow NewActivity(int role, int activity, string roleId, double years, int population)
            => new ElderActorLaborActivityRow { Row = ElderActorLaborContract.FlatActivity(role, activity), SpecialtyRow = role,
                ActivityRow = activity, SpecialtyId = roleId, ActivityId = ElderActorLaborContract.ActivityIds[activity],
                Phase = activity == 31 ? "civic" : activity >= 11 ? "production" : "work-before-production", Unit = "worker-years",
                FractionalWorkerTime = true, MaxWorkerYearsKnown = true,
                MaxWorkerYears = Math.Max(0, population) * years,
                Nonlinear = activity >= 5 && activity <= 10, VisibleCompetitionPossible = activity >= 1 && activity <= 4,
                IsOperationOrHarvest = activity == 5 || activity == 7 || activity == 9 || activity == 31,
                IsDevelopmentOrExpansion = activity == 6 || activity == 8 || activity == 10 || activity == 22 || activity == 24 || activity == 26 || activity == 28 || activity == 30,
                OutputsStone = activity == 2, OutputsClay = activity == 3,
                OutputsWood = activity == 4,
                OutputGood = activity >= 11 && activity <= 30 ? ((CraftGood)(activity - 11)).ToString() : null,
                OutputUnit = activity == 1 || activity == 9 ? "food-units" : activity >= 2 && activity <= 4 ? "material-units" :
                    activity == 8 ? "animal-heads" : activity >= 11 && activity <= 30 ? "good-units" : activity == 31 ? "steward-years" : null };

        private static bool ActivityAvailable(WorldState world, Camp camp, FishingAccessPlan fishingAccess,
            IReadOnlyDictionary<CraftGood, CraftRecipe> recipes, string role, int activity, ElderActorLaborActivityRow row,
            IrrigationCandidateObservation[] irrigationCandidates, double canalUpkeepNeed, bool hasWeirSite,
            bool kilnEnabled, double kilnService, bool stewardEnabled, bool civicRecipesOk, bool sanitRecipesOk)
        {
            if (activity == 0) return true;
            if (activity == 31)
            {
                if (role != WorkforceRoles.Steward || !stewardEnabled) return false;
                row.OutputCapacityKnown = true;
                row.CapacityPerWorkerYearLower = row.CapacityPerWorkerYearUpper = 1.0;
                row.SpecialistOnly = true;
                return true;
            }
            if (role == WorkforceRoles.Steward) return false;
            if (role == WorkforceRoles.Gatherer && activity == 1)
            { row.OutputCapacityKnown = true; row.CapacityPerWorkerYearLower =
                row.CapacityPerWorkerYearUpper = Math.Max(0,
                    world.Config.GatherPerPerson * world.Config.DaysPerYear /
                    world.Config.BaseDays); return true; }
            if (activity >= 2 && activity <= 4)
            {
                MaterialId material = activity == 2 ? MaterialId.Stone : activity == 3 ? MaterialId.Clay : MaterialId.Wood;
                if (role != WorkforceRoles.Gatherer && role != MaterialEconomy.Specialist(material)) return false;
                double rate = SpecialistProductivity.ExtractionRate(world, camp, material, role) * world.Config.DaysPerYear / world.Config.BaseDays;
                row.OutputCapacityKnown = true;
                row.CapacityPerWorkerYearLower =
                    row.CapacityPerWorkerYearUpper = Math.Max(0, rate);
                return rate > Epsilon;
            }
            if (activity == 5 || activity == 6) return role == WorkforceRoles.Farmer && CultivationEconomy.Enabled(camp);
            if (activity == 7 || activity == 8) return role == WorkforceRoles.Herder && CultivationEconomy.HusbandryEnabled(camp);
            if (activity == 9 || activity == 10)
            {
                if (role != WorkforceRoles.Fisher || !FishingEconomy.FeatureEnabled(world, camp)) return false;
                if (fishingAccess?.Grounds == null || fishingAccess.Grounds.Length == 0)
                { row.UnavailableReason = "no-known-fishing-ground-at-accepted-site"; return false; }
                row.OutputCapacityKnown = true;
                row.CapacityPerWorkerYearLower = 0;
                row.CapacityPerWorkerYearUpper = Math.Max(0,
                    fishingAccess.Grounds.Max(item => item.YieldPerFisherYear)); return true;
            }
            if (activity < 11 || activity > 30) return false;
            CraftGood good = (CraftGood)(activity - 11);
            // Layer C physical availability gates for PR #49-#61 goods
            if (good == CraftGood.CanalConstruction && (!IrrigationEconomy.Enabled(world) || !IrrigationEconomy.FertileGate(world, camp) || irrigationCandidates.Length == 0))
                return false;
            if (good == CraftGood.CanalMaintenance && (!IrrigationEconomy.Enabled(world) || !(canalUpkeepNeed > Epsilon)))
                return false;
            if ((good == CraftGood.CivicConstruction || good == CraftGood.CivicMaintenance) && !civicRecipesOk)
                return false;
            if ((good == CraftGood.SanitationConstruction || good == CraftGood.SanitationMaintenance) && !sanitRecipesOk)
                return false;
            if (good == CraftGood.KilnConstruction && (!kilnEnabled || !camp.IsVillage))
                return false;
            if (good == CraftGood.KilnPots && (!kilnEnabled || !(kilnService > Epsilon)))
                return false;
            if (good == CraftGood.WeirConstruction && !hasWeirSite)
                return false;

            if (!recipes.TryGetValue(good, out var recipe) || !NeolithicProduction.RecipeAvailable(world, camp, recipe)) return false;
            bool specialist = role == recipe.Specialist && (recipe.Track == null || camp.People.HasTech(recipe.Track));
            if (!specialist && (role != WorkforceRoles.Craftsperson || recipe.SpecialistOnly)) return false;
            double rateOut = SpecialistProductivity.CraftRate(world, camp, recipe, role) * world.Config.DaysPerYear / world.Config.BaseDays;
            if (!(rateOut > Epsilon)) return false;
            row.OutputCapacityKnown = true;
            row.CapacityPerWorkerYearLower = row.CapacityPerWorkerYearUpper = rateOut;
            row.RecipeScheduleOrdinal = NeolithicProduction.ScheduleKey(good);
            row.SpecialistOnly = recipe.SpecialistOnly; row.StonePerOutput = recipe.Stone; row.ClayPerOutput = recipe.Clay;
            row.WoodPerOutput = recipe.Wood; row.PlantFoodPerOutput = recipe.PlantFood; row.AnimalFoodPerOutput = recipe.AnimalFood;
            row.AnimalFabricPerOutput = recipe.AnimalFabric; row.HousingMaterialPerOutput = recipe.HousingMaterial;
            row.ClothPerOutput = recipe.Cloth; row.ConstructionMaterialPerOutput = recipe.ConstructionMaterial;
            row.ToolServicePerOutput = recipe.Equipment ? 1 : 0; return true;
        }

        private static double[] ActivityFeatures(ElderActorLaborActivityRow row,
            ElderActorLaborFeedback previous, ElderActorLaborAttempt retryAttempt)
        {
            int a = row.ActivityRow; int role = row.SpecialtyRow;
            double phase = row.Phase == "work-before-production" ? 1 : row.Phase == "production" ? 2 : row.Phase == "civic" ? 3 : 0;
            double outputUnit = row.OutputUnit == "good-units" ? 1 : row.OutputUnit == "material-units" ? 2 :
                row.OutputUnit == "food-units" ? 3 : row.OutputUnit == "animal-heads" ? 4 : row.OutputUnit == "steward-years" ? 5 : 0;
            bool isGood = a >= 11 && a <= 30;
            CraftGood good = isGood ? (CraftGood)(a - 11) : default;
            bool isInfra = isGood && NeolithicProduction.IsInfrastructureGood(good);
            bool isTool = isGood && (good == CraftGood.HandTools || good == CraftGood.Tools || good == CraftGood.FarmTools || good == CraftGood.HerdingTools || good == CraftGood.FishingTools);
            bool isClothing = isGood && (good == CraftGood.Cloth || good == CraftGood.AnimalFabric);
            bool isShelter = isGood && (good == CraftGood.Housing || good == CraftGood.LightHousing || good == CraftGood.HousingMaterial);
            bool isStorage = isGood && (good == CraftGood.Pots || good == CraftGood.KilnPots);

            var f = new double[ElderActorLaborContract.ActivityFeatureWidth];
            // Base 54 [0..53]
            f[0] = row.Present ? 1d : 0;
            f[1] = row.Known ? 1d : 0;
            f[2] = row.ActorControllable ? 1d : 0;
            f[3] = row.FractionalWorkerTime ? 1d : 0;
            f[4] = row.Nonlinear ? 1d : 0;
            f[5] = row.VisibleCompetitionPossible ? 1d : 0;
            f[6] = phase;
            f[7] = 1d;
            f[8] = isGood ? a - 10d : 0d;
            f[9] = row.RecipeScheduleOrdinal + 1d;
            f[10] = row.MaxWorkerYearsKnown ? 1d : 0;
            f[11] = row.MaxWorkerYears;
            f[12] = row.OutputCapacityKnown ? 1d : 0;
            f[13] = row.CapacityPerWorkerYearLower;
            f[14] = row.CapacityPerWorkerYearUpper;
            f[15] = row.StonePerOutput;
            f[16] = row.ClayPerOutput;
            f[17] = row.WoodPerOutput;
            f[18] = row.PlantFoodPerOutput;
            f[19] = row.AnimalFoodPerOutput;
            f[20] = row.AnimalFabricPerOutput;
            f[21] = row.HousingMaterialPerOutput;
            f[22] = row.ClothPerOutput;
            f[23] = row.ConstructionMaterialPerOutput;
            f[24] = row.ToolServicePerOutput;
            f[25] = row.SpecialistOnly ? 1d : 0;
            f[26] = a == 0 ? 1d : 0;
            f[27] = a == 1 ? 1d : 0;
            f[28] = a >= 2 && a <= 4 ? 1d : 0;
            f[29] = a == 5 || a == 6 ? 1d : 0;
            f[30] = a == 7 || a == 8 ? 1d : 0;
            f[31] = a == 9 || a == 10 ? 1d : 0;
            f[32] = isGood ? 1d : 0;
            f[33] = outputUnit;
            f[34] = row.IsOperationOrHarvest ? 1d : 0;
            f[35] = row.IsDevelopmentOrExpansion ? 1d : 0;
            f[36] = row.OutputsStone ? 1d : 0;
            f[37] = row.OutputsClay ? 1d : 0;
            f[38] = row.OutputsWood ? 1d : 0;
            f[39] = a == 31 ? 1d : 0;
            f[40] = isInfra ? 1d : 0;
            f[41] = a == 22 || a == 23 ? 1d : 0;
            f[42] = a == 24 || a == 25 ? 1d : 0;
            f[43] = a == 26 || a == 27 ? 1d : 0;
            f[44] = a == 28 || a == 29 ? 1d : 0;
            f[45] = a == 30 ? 1d : 0;
            f[46] = isTool ? 1d : 0;
            f[47] = isClothing ? 1d : 0;
            f[48] = isShelter ? 1d : 0;
            f[49] = isStorage ? 1d : 0;
            f[50] = a == 23 || a == 25 || a == 27 ? 1d : 0;
            f[51] = a == 22 || a == 24 || a == 26 || a == 28 || a == 30 ? 1d : 0;
            f[52] = role / Math.Max(1d, ElderActorLaborContract.RoleRows - 1);
            f[53] = a / Math.Max(1d, ElderActorLaborContract.ActivityRows - 1);

            // History 18 [54..71]
            if (previous?.FinalSampledRequest != null &&
                role < previous.FinalSampledRequest.RequestedActivityAllocation.Length &&
                a < previous.FinalSampledRequest.RequestedActivityAllocation[role].Length)
            {
                f[54] = 1d;
                f[55] = previous.FinalSampledRequest.RequestedActivityAllocation[role][a];
                f[56] = previous.FinalSampledRequest.RequestedActivityWorkerYears[role][a];
                f[57] = previous.FinalSampledRequest.PlannedActivityWorkerYears[role][a];
                f[58] = previous.CommittedActivityWorkerYears[role][a];
                bool actualKnown = previous.ActualWorkerYearsKnown[role][a] && previous.ActualSchedulerConsumedWorkerYears[role][a].HasValue;
                f[59] = actualKnown ? 1d : 0;
                f[60] = actualKnown ? previous.ActualSchedulerConsumedWorkerYears[role][a].Value : 0;
                f[61] = actualKnown && f[58] > Epsilon ? Numbers.Clamp(f[60] / f[58], 0, 1) : 0;
                if (isGood && (int)good < previous.PlannedGoodsOutput.Length)
                {
                    int g = (int)good;
                    f[62] = previous.PlannedGoodsOutputKnown[g] ? 1d : 0;
                    f[63] = previous.PlannedGoodsOutput[g] ?? 0;
                    f[64] = previous.GoodsOutputKnown[g] ? 1d : 0;
                    f[65] = previous.RealizedGoodsOutput[g] ?? 0;
                    f[66] = f[62] > 0 && f[64] > 0 && f[63] > Epsilon ? Numbers.Clamp(f[65] / f[63], 0, 2) : 0;
                }
                f[67] = previous.Fallback ? 1d : 0;
                int flat = row.Row;
                var pViols = (previous.InitialRequest?.Violations ?? Array.Empty<ElderActorLaborViolation>())
                    .Where(v => v.ActivityRows != null && v.ActivityRows.Contains(flat)).ToArray();
                f[68] = pViols.Length;
                f[69] = pViols.Length > 0 ? pViols.Max(v => v.Severity) : 0;
                f[70] = previous.ExecutionComparatorAttempt;
                f[71] = previous.FallbackReasonCode;
            }

            // Retry 12 [72..83]
            if (retryAttempt != null &&
                role < retryAttempt.RequestedActivityAllocation.Length &&
                a < retryAttempt.RequestedActivityAllocation[role].Length)
            {
                int flat = row.Row;
                f[72] = 1d;
                f[73] = retryAttempt.RequestedActivityAllocation[role][a];
                f[74] = retryAttempt.RequestedActivityWorkerYears[role][a];
                f[75] = retryAttempt.PlannedActivityWorkerYears[role][a];
                var rViols = (retryAttempt.Violations ?? Array.Empty<ElderActorLaborViolation>())
                    .Where(v => v.ActivityRows != null && v.ActivityRows.Contains(flat)).ToArray();
                f[76] = rViols.Length > 0 ? 1d : 0;
                f[77] = rViols.Length;
                f[78] = rViols.Length > 0 ? rViols.Max(v => v.Severity) : 0;
                f[79] = rViols.Any(v => v.Reason == "activity-sum") ? 1d : 0;
                f[80] = rViols.Any(v => v.Reason == "activity-negative") ? 1d : 0;
                f[81] = rViols.Any(v => v.Reason == "activity-masked-nonzero") ? 1d : 0;
                f[82] = rViols.Any(v => v.Reason == "activity-nonfinite") ? 1d : 0;
                f[83] = retryAttempt.FeasibilityCost;
            }
            return f;
        }

        private static ElderActorLaborResourceRow[] BuildResources(WorldState world, Camp camp, CampProductionDemand demand,
            double years, double kilnService, FishingAccessPlan fishingAccess)
        {
            var result = Enumerable.Range(0, ElderActorLaborContract.ResourceRows).Select(index => new ElderActorLaborResourceRow
            { Row = index, ResourceId = ElderActorLaborContract.ResourceIds[index], Unit = index == 0 || index == 18 ? "worker-years" :
                index >= 1 && index <= 3 ? "material-units" : index == 16 || index == 17 ? "animal-heads" : "good-units",
                Phase = "opening", Reason = "no-authoritative-local-measurement", IsCapitalOrServiceStock = index >= 18 }).ToArray();
            void Known(int row, double opening = 0, double accessible = 0, double reserved = 0, string phase = "opening", bool competition = false, bool remote = false)
            { var item = result[row]; item.Present = item.Known = true; item.Reason = null; item.Phase = phase; item.Opening = Math.Max(0, opening);
                item.LocallyAccessible = Math.Max(0, accessible); item.FixedReserved = Math.Max(0, reserved); item.CompetitionPossible = competition;
                item.HasRemoteAccessible = remote; }
            bool hasDistant = ExpeditionEconomy.Enabled(world) && ExpeditionEconomy.HasKnownDistantMaterial(world, camp);
            Known(0, camp.Population * years);
            Known(1, MaterialEconomy.Inventory(camp, MaterialId.Stone), demand.Accessible.TryGetValue(MaterialId.Stone, out double stone) ? stone : 0, competition: true, remote: hasDistant);
            Known(2, MaterialEconomy.Inventory(camp, MaterialId.Clay), demand.Accessible.TryGetValue(MaterialId.Clay, out double clay) ? clay : 0, competition: true, remote: hasDistant);
            Known(3, MaterialEconomy.Inventory(camp, MaterialId.Wood), demand.Accessible.TryGetValue(MaterialId.Wood, out double wood) ? wood : 0, competition: true, remote: hasDistant);
            Known(4, camp.PlantFood); Known(5, camp.AnimalFood); Known(6, camp.Inventory.AnimalFabric); Known(7, camp.Inventory.HousingMaterial);
            double reserve = NeolithicProduction.TentClothReserve(world, camp, years, camp.Population) + camp.TradeHeldForExport(CraftGood.Cloth);
            Known(8, camp.Inventory.Cloth, 0, Math.Min(Math.Max(0, camp.Inventory.Cloth), Math.Max(0, reserve)));
            Known(9, camp.Inventory.HandTools); Known(10, camp.Inventory.Tools); Known(11, camp.Inventory.FarmTools);
            Known(12, camp.Inventory.HerdingTools); Known(13, camp.Inventory.FishingTools);
            Known(14, 0, demand.TerrestrialAfterHerds, 0, "work-before-production", true);
            Known(15, 0, demand.AquaticAfterHerds, 0, "work-before-production", true);
            var profile = HerdConsumptionProfile.Owned(world, camp);
            if (profile.Exists) { var support = SettlementSiteEvaluation.Evaluate(world, camp, camp.Tile, camp.Population, profile).Herd;
                Known(16, 0, support.AbsoluteForageCapacity, 0, "work-before-production", true);
                Known(17, 0, support.WaterCapacity, 0, "work-before-production", true); }
            result[18].Reason = "represented-by-field-capital-state-not-scalar-stock"; Known(19, 0, demand.FoodRoomEnvelope, 0, "production");
            // 20..27: r6 Contract 14 resources
            Known(20, camp.AquaticFood);
            double irrWater = IrrigationEconomy.Enabled(world) ? IrrigationEconomy.Owned(world, camp).Sum(s => Math.Max(0, s.Condition)) : 0;
            Known(21, irrWater, 0, 0, "work-before-production");
            double sanitWaterNeed = CivicGovernance.SanitationEnabled(world.Config) ? camp.Population * world.Config.Civic.SanitationWaterPerPersonYear * years : 0;
            Known(22, camp.SanitationWaterDelivered, sanitWaterNeed, 0, "work-before-production");
            Known(23, Math.Max(0, camp.CivicCapital), 0, 0, "production");
            Known(24, Math.Max(0, camp.SanitationCapital), 0, 0, "production");
            Known(25, KilnEconomy.Enabled(world, camp) ? KilnEconomy.Capacity(world, camp, world.Days) : 0, Math.Max(0, kilnService), 0, "production");
            double weirCap = WeirEconomy.Enabled(world, camp) && fishingAccess?.Grounds != null
                ? fishingAccess.Grounds.Sum(g => WeirEconomy.Capacity(world, camp, g.TileId, world.Days)) : 0;
            Known(26, weirCap, 0, 0, "work-before-production");
            double expHaulCap = ExpeditionEconomy.Enabled(world)
                ? Math.Max(0, camp.Population * world.Config.Expeditions.MaxExpeditionCrewFraction * world.Config.Expeditions.BaseHaulPerWorkerYear * years) : 0;
            Known(27, 0, expHaulCap, 0, "work-before-production", false, hasDistant);

            foreach (var row in result) row.Features = new[] { row.Present ? 1d : 0, row.Known ? 1d : 0,
                row.Phase == "opening" ? 1d : row.Phase == "work-before-production" ? 2d : row.Phase == "production" ? 3d : 0d,
                row.Unit == "worker-years" ? 1d : row.Unit == "good-units" ? 2d : row.Unit == "material-units" ? 3d : row.Unit == "animal-heads" ? 4d : 0d,
                row.Opening, row.LocallyAccessible, row.FixedReserved, row.CompetitionPossible ? 1d : 0,
                row.HasRemoteAccessible ? 1d : 0, row.IsCapitalOrServiceStock ? 1d : 0 }; return result;
        }

        internal static ElderCompiledDecision Compile(ElderCompilationContext context, ElderDirective requested)
        {
            var plan = ElderActorLaborLedger.Evaluate(context, requested);
            if (!plan.Executable) throw new ElderActorLaborRejectedException(plan.Attempt);
            var accepted = requested.Copy();
            accepted.LaborSpecialtyAllocation = (double[])plan.Attempt.RequestedSpecialtyAllocation.Clone();
            accepted.LaborActivityAllocation = ElderActorLaborAttempt.Clone(plan.Attempt.RequestedActivityAllocation);
            return new ElderCompiledDecision { Requested = requested.Copy(), Accepted = accepted, Realized = accepted.Copy(), Intent = plan.Intent,
                Production = plan.Production, ActorLabor = plan.Attempt, ControlledCampId = context.CommittedCamp.Id,
                PlanningPopulation = context.PlanningCamp.Population, AcceptedTile = context.AcceptedTile };
        }
        internal static ElderActorLaborAttempt ValidateSyntax(ElderActorLaborCatalog catalog, ElderDirective directive)
            => ElderActorLaborLedger.ValidateSyntax(catalog, directive);
        private static string Digest(ElderActorLaborCatalog catalog)
        {
            var text = new StringBuilder().Append(catalog.SchemaVersion).Append('|').Append(catalog.RegistryVersion).Append('|')
                .Append(catalog.RegistryDigest).Append('|').Append(catalog.ReasonRegistryDigest).Append('|').Append(catalog.CampId)
                .Append('|').Append(catalog.Turn).Append('|').Append(catalog.Population).Append('|').Append(catalog.ScoutDispatchPopulation)
                .Append('|').Append(catalog.TurnYears.ToString("R", CultureInfo.InvariantCulture));
            foreach (var row in catalog.SpecialtyRows) { text.Append('|').Append(row.Id); for (int i = 0; i < ElderActorLaborContract.SpecialtyBaseWidth; i++) text.Append(',').Append(row.Features[i].ToString("R", CultureInfo.InvariantCulture)); }
            foreach (var row in catalog.ActivityRows) { text.Append('|').Append(row.SpecialtyId).Append(':').Append(row.ActivityId); for (int i = 0; i < ElderActorLaborContract.ActivityBaseWidth; i++) text.Append(',').Append(row.Features[i].ToString("R", CultureInfo.InvariantCulture)); }
            foreach (var row in catalog.Resources) { text.Append('|').Append(row.ResourceId); foreach (double value in row.Features) text.Append(',').Append(value.ToString("R", CultureInfo.InvariantCulture)); }
            using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()))).Replace("-", "").ToLowerInvariant();
        }
    }
}
