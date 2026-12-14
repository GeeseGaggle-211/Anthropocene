using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Anthropocene.Simulation
{
    // Native Elder contract 7 (model9): the learned Elder sets service levels and routes; the DemandControl compiler
    // turns them into roles, recipes and whole workers. Observation 7 is the v2 typed observation split into entity
    // sets with explicit row presence plus a demography block. Every village decides every turn (multi-village
    // environment), and the heuristic's own decision is recorded as an exact contract-7 action for teacher labels.
    public static class ElderModel9Contract
    {
        // Contract 8 adds the three-way economy mix (fishing development) and fishing access on site rows.
        // Contract 9 adds multi-turn capital commitments (Docs/ElderCapitalCommitmentsDesign.md, Part 1).
        // Contract 10 adds regional movement rows and destination intents (Docs/ElderModel9Contract9MovementDesign.md).
        // Contract 11 adds the Elder trade posture and trade-group rows (Docs/ElderModel9TradeDesign.md).
        // Contract 12 adds activity-token rows (observation only; Anthropocene-RL docs/MODEL9_TOKENS.md). Action schema 11.
        public const int NativeContractVersion = 12;
        public const int ActionSchemaVersion = 11, ObservationSchemaVersion = 12, EnvironmentSchemaVersion = 12, ReplaySchemaVersion = 12;
        // Schema-10 directives remain valid (no trade posture), schema 9 has no intents, schema 8 no commitments, schema 7
        // no fishing development.
        public const int MovementActionSchemaVersion = 10, CommitmentActionSchemaVersion = 9, PreviousActionSchemaVersion = 8, LegacyActionSchemaVersion = 7;
        // The first schema with fishing development, commitments, intents and trade posture.
        public const int FishingSchemaVersion = 8, CommitmentSchemaVersion = 9, MovementSchemaVersion = 10, TradeSchemaVersion = 11;
        public static readonly string[] GoodsServices = { "food", "clothing", "shelter", "tools", "storage", "materials" };
        public static readonly string[] StrategicControls = { "retained-field-operation", "retained-herd-fraction", "development-budget", "field-development-share", "fishing-development-share" };
        // The Development budget's economy mix: ((1 - f) s, (1 - f)(1 - s), f) for field share s and fishing share f.
        public static readonly string[] EconomyMix = { "cultivation", "herding", "fishing" };
        public const int MovementSlots = 1 + ElderRLContract.MaxLocalSites; // stay + site rows
        // MovementCandidate -2: the native heuristic keeps the camp's movement/dispatch orders (curriculum stages 1-3).
        public const int NativeMovement = -2;

        // Maps a DemandControl request service name to its contract-7 goods service (-1: not a goods service).
        public static int ServiceOf(string service)
        {
            switch (service)
            {
                case "food reserve recovery": case "food growth gathering": return 0;
                case "clothing": case "clothing reserve": return 1;
                case "shelter protected": case "shelter replacement": case "portable shelter replacement": case "shelter deficit": return 2;
                case "farm tools": case "herding tools": case "fishing tools": return 3;
                case "storage": return 4;
                case "materials": return 5;
                default: return -1;
            }
        }

        // Entity sets: name, rows, row width. Row presence is carried separately; missing rows are never zeros.
        public static readonly (string Name, int Rows, int Width)[] Sets =
        {
            ("sites", ElderRLContract.MaxLocalSites, 14),
            ("fishing", ElderRLContract.MaxFishingGrounds, 11),
            ("herds", ElderRLContract.MaxHerdGroups, 8),
            ("commodities", ElderRLContract.MaxCommoditySlots, 8),
            ("contacts", ElderRLContract.MaxKnownContacts, 9),
            // Contract 10: regional movement candidates (ElderMovement), appended so earlier set indexes are unchanged.
            ("regions", ElderMovement.MaxRegions, ElderMovement.RowWidth),
            // Contract 11: one row per trade group (ElderTrade.Groups).
            ("trade", 7, ElderTrade.RowWidth),
            // Contract 12: activity tokens (Docs/ElderCapitalCommitmentsDesign.md Part 2, slice 1), one row per staffable
            // activity kind in EconomyMix order; later kinds append rows.
            ("activities", 3, ActivityWidth)
        };
        public const int ActivityWidth = 12;
        // Contract 10 movement head: native, keep intent, then one slot per region row.
        public const int RegionMovementSlots = 2 + ElderMovement.MaxRegions;
        public const int CoreV2Width = 128, PresenceV2Width = 48, DemographyWidth = 12, ContextWidth = 3 + 4 + 6 + 6 + CommitmentWidth;
        // Contract 9 commitment block (appended after the contract-8 context, so earlier feature indexes are unchanged).
        public const int CommitmentWidth = 11;
        public static int CoreWidth => CoreV2Width + PresenceV2Width + DemographyWidth + ContextWidth;
        // Training-only critic inputs (never part of the actor observation): growth headroom and lineage context.
        public static readonly string[] PrivilegedFeatures = { "log-population", "episode-age-turns", "site-food-over-meals",
            "footprint-potential-food-over-meals", "footprint-food-over-meals", "sustainable-herd-over-animals",
            "absolute-herd-over-animals", "last-growth", "daughters", "fixed-housing-per-resident" };
        // Version of the critic-only privileged view (ElderModel9Privileged): family layout, row caps and feature lists.
        // Family 0 is PrivilegedFeatures unchanged. Written into every village row (ElderModel9Village.PrivilegedSchemaVersion,
        // PrivilegedView.SchemaVersion) and into privileged-view metadata.
        public const int PrivilegedSchemaVersion = 2;
        // Row schema: which step each ElderModel9Village field belongs to. A returned row pairs the outcome of the
        // transition it just executed with the observation of the next decision boundary. Privileged state is aligned
        // with the observation (captured at the same boundary, before any action applies), never with the reward.
        public const int RowSchemaVersion = 1;
        public static readonly string[] ExecutedTransitionFields = { "PriorPopulation", "Population", "QoL", "Nutrition", "Clothing",
            "Housing", "Years", "Welfare", "TradeUtility", "SpecialistShare", "GoodsOutput", "Terminated", "Teacher", "Interventions",
            "Staffing", "DecisionDiagnostics", "LaborPrevious" };
        public static readonly string[] NextDecisionFields = { "Observation", "LaborCatalog", "Privileged", "PrivilegedView", "PrivilegedSchemaVersion" };
    }

    // One encoded village observation. Values are raw physical units; the learner normalizes (symlog plus a fixed
    // TRAIN-fitted affine). Present flags mark which core features are defined.
    [Serializable]
    public sealed class ElderModel9Tensor
    {
        public float[] Core;
        public bool[] CorePresent;
        public float[][] Sets;      // per set: Rows * Width, row-major
        public bool[][] RowPresent; // per set: Rows
        public bool[] MovementMask = new bool[ElderModel9Contract.MovementSlots];
        public bool[] ClothingRouteMask = new bool[2], ShelterRouteMask = new bool[2];
        // Contract 8: which economy-mix coordinates (cultivation, herding, fishing) are structurally available.
        public bool[] EconomyMixMask = { true, true, true };
        // Contract 9: the active capital commitment can be held this turn.
        public bool CommitmentHoldMask;
        // Contract 10: native, keep intent, region rows 0-7 (ElderModel9Contract.RegionMovementSlots).
        public bool[] RegionMovementMask = new bool[ElderModel9Contract.RegionMovementSlots];
    }

    // The heuristic's decision expressed as a contract-7 action, with the masks that say which label parts carry
    // information (a service with no native request, or a route the camp cannot use, is not a label).
    [Serializable]
    public sealed class ElderModel9Label
    {
        public ElderDirective Action = new ElderDirective { SchemaVersion = ElderModel9Contract.ActionSchemaVersion };
        public bool[] ServiceMask = new bool[ElderModel9Contract.GoodsServices.Length];
        public bool StrategicFieldMask, StrategicHerdMask, DevelopmentMask, DevelopmentShareMask, FishingShareMask;
        public bool ClothingRouteMask, ShelterRouteMask, MovementMask;
        // Contract 11: the trade posture is a label wherever the village can trade.
        public bool TradeMask;
        public double RepairSize;
        // Contract 14: complete Action-Schema-13 native teacher directive (15x32 ActorLabor + Layer B/C)
        // with per-head validity masks, strictly separated from Village.ExecutedAction.
        [System.Runtime.Serialization.OptionalField] public ElderDirective LaborAction;
        [System.Runtime.Serialization.OptionalField] public bool LaborMask, ImmigrationMask, CivicFocusMask;
        [System.Runtime.Serialization.OptionalField] public bool SubsistenceMask, PastureMask, PastureDestinationMask;
        [System.Runtime.Serialization.OptionalField] public bool LivestockMask, ExpeditionMask, ExpeditionSiteMask;
        [System.Runtime.Serialization.OptionalField] public bool WeirTargetMask, IrrigationTargetMask, ProtectedClothingMask;
    }

    public static class ElderModel9Encoder
    {
        public static ElderModel9Tensor Encode(ElderObservation o, ElderModel9Context context)
        {
            var v2 = ElderObservationSchema.Encode(o);
            var t = new ElderModel9Tensor();
            int w = ElderModel9Contract.CoreWidth; t.Core = new float[w]; t.CorePresent = new bool[w];
            int k = 0;
            for (int i = 0; i < ElderModel9Contract.CoreV2Width; i++, k++) { t.Core[k] = v2.Values[i]; t.CorePresent[k] = v2.Present[i]; }
            for (int i = 464; i < 512; i++, k++) { t.Core[k] = v2.Values[i]; t.CorePresent[k] = v2.Present[i]; }
            var d = o.Demography;
            foreach (double value in new[] { d.BirthRate, d.MortalityRate, d.ExposureRate, d.CrowdingRate, d.DiseaseRate, d.StarvationRate,
                d.FoodSurplusPerResident, d.BirthFundingFraction, d.FedCapacityRatio, d.HousingPerResident, d.ClothingPerResident, d.SurplusFundedBirths ? 1 : 0 })
            { t.Core[k] = (float)(ElderRLContract.Finite(value) ? value : 0); t.CorePresent[k] = true; k++; }
            for (int p = 0; p < 3; p++, k++) { t.Core[k] = o.CurrentFissionPolicy == p ? 1 : 0; t.CorePresent[k] = true; }
            foreach (bool flag in context.ClothingRouteFeasible.Concat(context.ShelterRouteFeasible))
            { t.Core[k] = flag ? 1 : 0; t.CorePresent[k] = context.HasPrevious && context.RoutesKnown; k++; }
            for (int s = 0; s < ElderModel9Contract.GoodsServices.Length; s++, k++)
            {
                double perResident = o.Core.Population > 0 ? context.PreviousServiceRequested[s] / o.Core.Population : 0;
                t.Core[k] = (float)perResident; t.CorePresent[k] = context.HasPrevious && context.RequestsKnown;
            }
            // Contract 8 fishing block: availability now; last allocation's frontier and fishing development.
            double population = Math.Max(1, o.Core.Population);
            bool staffing = context.HasPrevious && context.FishingStaffingKnown, plan = context.HasPrevious && context.FishingPlanKnown;
            foreach (var (value, present) in new[] {
                (o.Mask.FishingDevelopment ? 1.0 : 0.0, true),
                (context.PreviousFrontierFishers / population, staffing),
                (context.PreviousMarginalCatchRatio, plan),
                (context.PreviousMeals > 0 ? context.PreviousFishingFood / context.PreviousMeals : 0, plan),
                (context.PreviousFishingShare, staffing),
                (context.PreviousFishingDevelopment / population, staffing) })
            { t.Core[k] = (float)(ElderRLContract.Finite(value) ? value : 0); t.CorePresent[k] = present; k++; }
            // Contract 9 commitment block: whether one is active, its remaining and elapsed turns, the committed capital
            // controls, and whether the last turn force-broke one.
            var commitment = context.Commitment; bool active = commitment != null;
            foreach (var (value, present) in new[] {
                (active ? 1.0 : 0.0, true),
                (active ? context.CommitmentRemaining : 0.0, true),
                (active ? context.CommitmentAge : 0.0, true),
                (commitment?.RetainedFieldOperation ?? 0, active), (commitment?.RetainedHerdFraction ?? 0, active),
                (commitment?.DevelopmentBudget ?? 0, active), (commitment?.FieldDevelopmentShare ?? 0, active),
                (commitment?.FishingDevelopmentShare ?? 0, active),
                (commitment != null && commitment.ClothingRoute == 1 ? 1.0 : 0.0, active && commitment.ClothingRoute >= 0),
                (commitment != null && commitment.ShelterRoute == 1 ? 1.0 : 0.0, active && commitment.ShelterRoute >= 0),
                (context.CommitmentBrokenLastTurn ? 1.0 : 0.0, true) })
            { t.Core[k] = (float)(ElderRLContract.Finite(value) ? value : 0); t.CorePresent[k] = present; k++; }
            t.CommitmentHoldMask = o.Mask.CommitmentHold;
            // Entity sets from the v2 typed blocks (offsets fixed by ElderObservationSchema.Registry).
            int[] offsets = { 128, 212, 248, 312, 400 };
            int[] strides = { 12, 12, 8, 8, 8 };
            int[] counts = { o.Sites.Length, o.Fishing.Length, o.HerdGroups.Length, o.Commodities.Length, o.Contacts.Length };
            t.Sets = new float[ElderModel9Contract.Sets.Length][]; t.RowPresent = new bool[ElderModel9Contract.Sets.Length][];
            for (int s = 0; s < ElderModel9Contract.Sets.Length; s++)
            {
                if (s == RegionSet) { EncodeRegions(o, t); continue; }
                if (s == TradeSet) { EncodeTrade(o, t); continue; }
                if (s == ActivitySet) { EncodeActivities(o, context, t); continue; }
                var set = ElderModel9Contract.Sets[s];
                t.Sets[s] = new float[set.Rows * set.Width]; t.RowPresent[s] = new bool[set.Rows];
                for (int r = 0; r < set.Rows; r++)
                {
                    t.RowPresent[s][r] = r < counts[s];
                    if (!t.RowPresent[s][r]) continue;
                    int width = Math.Min(set.Width, strides[s]);
                    for (int c = 0; c < width && c < (s == 1 ? 11 : strides[s]); c++)
                        t.Sets[s][r * set.Width + c] = v2.Values[offsets[s] + r * strides[s] + c];
                    if (s == 4) t.Sets[s][r * set.Width + 8] = (float)o.Contacts[r].PopulationBand;
                    if (s == 0)
                    {
                        t.Sets[s][r * set.Width + 12] = o.Sites[r].FishingSource ? 1 : 0;
                        t.Sets[s][r * set.Width + 13] = (float)o.Sites[r].FishingAccess;
                    }
                }
            }
            t.MovementMask[0] = true;
            for (int i = 0; i < ElderRLContract.MaxLocalSites; i++) t.MovementMask[i + 1] = o.Mask.AllowsMovement(i);
            bool routes = context.HasPrevious && context.RoutesKnown;
            t.ClothingRouteMask = routes ? (bool[])context.ClothingRouteFeasible.Clone() : new[] { true, true };
            t.ShelterRouteMask = routes ? (bool[])context.ShelterRouteFeasible.Clone() : new[] { true, true };
            if (!t.ClothingRouteMask.Any(x => x)) t.ClothingRouteMask = new[] { true, true };
            if (!t.ShelterRouteMask.Any(x => x)) t.ShelterRouteMask = new[] { true, true };
            t.EconomyMixMask = new[] { o.Mask.FieldDevelopment, o.Mask.HerdDevelopment, o.Mask.FishingDevelopment };
            if (!t.EconomyMixMask.Any(x => x)) t.EconomyMixMask = new[] { true, true, true };
            t.RegionMovementMask[0] = true;
            t.RegionMovementMask[1] = o.Mask.AllowsMovement(ElderMovement.KeepIntent);
            for (int r = 0; r < ElderMovement.MaxRegions; r++)
                t.RegionMovementMask[2 + r] = r < o.Regions.Length && o.Mask.AllowsMovement(ElderMovement.RegionBase + r);
            return t;
        }

        public const int RegionSet = 5, TradeSet = 6, ActivitySet = 7;

        // Contract 12 activity tokens from the observation's own field, herd and fishing blocks (no new state): per
        // kind, legality, staffing, maintenance load, capital at stake, current food share, marginal headroom, the
        // capital lost on abandonment, operation, intensity, whether it feeds textiles. A row is present when its kind
        // is practised or developable.
        private static void EncodeActivities(ElderObservation o, ElderModel9Context context, ElderModel9Tensor t)
        {
            var set = ElderModel9Contract.Sets[ActivitySet];
            t.Sets[ActivitySet] = new float[set.Rows * set.Width]; t.RowPresent[ActivitySet] = new bool[set.Rows];
            double people = Math.Max(1, o.Core.Population), years = Math.Max(1e-9, o.Core.NextIntervalYears);
            double meals = context.HasPrevious && context.PreviousMeals > 0 ? context.PreviousMeals : 0;
            var f = o.Fields; var h = o.Herd;
            var fishing = o.Fishing.Where(g => g.Incumbent).ToArray();
            double fishers = context.HasPrevious ? context.PreviousFrontierFishers + context.PreviousFishingDevelopment : 0;
            var rows = new[]
            {
                // Cultivation.
                new double[] { o.Mask.FieldDevelopment ? 1 : 0, f.MaintenanceWorkerYears * f.CurrentOperation / years / people,
                    f.MaintenanceWorkerYears / years / people, f.RetainedCapitalService, f.CurrentFoodSupport,
                    Math.Max(0, f.FutureFoodSupport - f.CurrentFoodSupport), f.RebuildBurden, f.CurrentOperation, f.CurrentIntensity, 1, f.RetainedTiles, 0 },
                // Herding.
                new double[] { o.Mask.HerdDevelopment ? 1 : 0, h.CurrentManagementWorkerYears / years / people, h.CurrentManagementWorkerYears / years / people,
                    h.Animals / people, meals > 0 ? h.CurrentAnimalFood / meals : 0,
                    h.Animals > 0 ? Math.Max(0, h.ZeroDisplacementCapacity / h.Animals - 1) : 0, h.HumanFoodDisplaced / Math.Max(1e-9, meals > 0 ? meals : people),
                    h.ManagementFulfilment, h.Nutrition, 1, h.BirthTrend - h.MortalityTrend, 0 },
                // Fishing.
                new double[] { o.Mask.FishingDevelopment ? 1 : 0, fishers / people, fishing.Sum(g => g.MaintenanceWorkerYears) / years / people,
                    fishing.Sum(g => g.CurrentCapital), meals > 0 && context.HasPrevious ? context.PreviousFishingFood / meals : 0,
                    o.Fishing.Length > 0 ? o.Fishing.Max(g => g.YieldPerFisherYear) : 0, 0,
                    fishing.Length > 0 ? fishing.Average(g => g.OperationFraction) : 0, fishing.Length > 0 ? fishing.Average(g => g.CurrentIntensity) : 0,
                    0, context.HasPrevious ? context.PreviousMarginalCatchRatio : 0, 0 }
            };
            bool[] present = { o.Mask.FieldDevelopment || f.RetainedTiles > 0, o.Mask.HerdDevelopment || h.Animals > 0, o.Mask.FishingDevelopment || fishing.Length > 0 };
            for (int r = 0; r < set.Rows; r++)
            {
                t.RowPresent[ActivitySet][r] = present[r];
                if (!present[r]) continue;
                for (int c = 0; c < set.Width; c++)
                    t.Sets[ActivitySet][r * set.Width + c] = (float)(ElderRLContract.Finite(rows[r][c]) ? rows[r][c] : 0);
            }
        }

        public static string[] ActivityFeatureNames() => new[] { "developable", "staffed-per-resident", "maintenance-per-resident",
            "capital-at-stake", "food-share", "marginal-headroom", "abandonment-loss", "operation", "intensity", "feeds-textiles",
            "kind-specific", "reserved" };

        // Contract 11 trade-group rows; a row is present when its group is tradeable for the village.
        private static void EncodeTrade(ElderObservation o, ElderModel9Tensor t)
        {
            var set = ElderModel9Contract.Sets[TradeSet];
            t.Sets[TradeSet] = new float[set.Rows * set.Width]; t.RowPresent[TradeSet] = new bool[set.Rows];
            for (int r = 0; r < set.Rows && r < o.Trade.Length; r++)
            {
                var x = o.Trade[r];
                if (!x.Active) continue;
                t.RowPresent[TradeSet][r] = true;
                var values = new[] { x.Held, x.Giveable, x.MakeCapacity, x.HasMakeCost ? x.MakeCost : 0, x.HasMakeCost ? 1 : 0, x.UseValue,
                    x.Imported, x.Exported, x.RealisedUtility, 0 };
                for (int c = 0; c < set.Width; c++)
                    t.Sets[TradeSet][r * set.Width + c] = (float)(ElderRLContract.Finite(values[c]) ? values[c] : 0);
            }
        }

        public static string[] TradeFeatureNames() => new[] { "held", "giveable", "make-capacity", "make-cost", "has-make-cost", "use-value",
            "imported", "exported", "realised-utility", "reserved" };

        // Contract 10 region rows, in ElderRegionObservation order (raw units; flags 0/1).
        private static void EncodeRegions(ElderObservation o, ElderModel9Tensor t)
        {
            var set = ElderModel9Contract.Sets[RegionSet];
            t.Sets[RegionSet] = new float[set.Rows * set.Width]; t.RowPresent[RegionSet] = new bool[set.Rows];
            for (int r = 0; r < set.Rows && r < o.Regions.Length; r++)
            {
                var x = o.Regions[r];
                t.RowPresent[RegionSet][r] = true;
                var values = new double[] { x.Current ? 1 : 0, x.Intent ? 1 : 0, x.Visible ? 1 : 0, x.PathFeasible ? 1 : 0,
                    x.Distance, x.PathTurns,
                    x.EnvironmentGroup == 0 ? 1 : 0, x.EnvironmentGroup == 1 ? 1 : 0, x.EnvironmentGroup == 2 ? 1 : 0,
                    x.EnvironmentGroup == 3 ? 1 : 0, x.EnvironmentGroup == 4 ? 1 : 0,
                    x.River ? 1 : 0, x.Freshwater ? 1 : 0, x.Coast ? 1 : 0, x.Relief,
                    x.HumanFood, x.HerdForage, x.HerdWater, x.FarmingFood, x.FieldEffort, x.FishingAccess,
                    x.KnownForeign, x.KnownKin, 0 };
                for (int c = 0; c < set.Width; c++)
                    t.Sets[RegionSet][r * set.Width + c] = (float)(ElderRLContract.Finite(values[c]) ? values[c] : 0);
            }
        }

        public static string[] RegionFeatureNames() => new[] { "current", "intent", "visible", "path-feasible", "distance", "path-turns",
            "desert", "grassland", "temperate", "tropical", "cold", "river", "freshwater", "coast", "relief",
            "human-food", "herd-forage", "herd-water", "farming-food", "field-effort", "fishing-access",
            "known-foreign", "known-kin", "reserved" };

        // Feature names for the learner's schema registry and audits.
        public static string[] CoreFeatureNames()
        {
            var names = new List<string>();
            for (int i = 0; i < ElderModel9Contract.CoreV2Width; i++) names.Add("v2-" + i);
            for (int i = 464; i < 512; i++) names.Add("v2-" + i);
            names.AddRange(new[] { "birth-rate", "mortality-rate", "exposure-rate", "crowding-rate", "disease-rate", "starvation-rate",
                "food-surplus-per-resident", "birth-funding-fraction", "fed-capacity-ratio", "housing-per-resident", "clothing-per-resident", "surplus-funded-births" });
            names.AddRange(new[] { "fission-neutral", "fission-discourage", "fission-encourage" });
            names.AddRange(new[] { "cloth-route-feasible", "fabric-route-feasible", "fixed-shelter-feasible", "light-shelter-feasible" });
            names.AddRange(ElderModel9Contract.GoodsServices.Select(s => "previous-request-" + s + "-per-resident"));
            names.AddRange(new[] { "fishing-development-available", "frontier-fishers-per-resident", "frontier-marginal-catch-over-gathering",
                "fishing-food-over-meals", "previous-fishing-development-share", "previous-fishing-development-per-resident" });
            names.AddRange(new[] { "commitment-active", "commitment-remaining-turns", "commitment-age-turns", "committed-field-operation",
                "committed-herd-fraction", "committed-development-budget", "committed-field-share", "committed-fishing-share",
                "committed-clothing-animal-fabric", "committed-shelter-light", "commitment-broken-last-turn" });
            return names.ToArray();
        }
    }

    // Per-village state carried between decisions: the previous allocation's route feasibility and requests.
    public sealed class ElderModel9Context
    {
        // HasPrevious: this village executed a decision at the preceding boundary. The per-block flags say which of
        // that decision's native evidence exists. A DemandControl allocation (heuristic or contract-7..11 directive)
        // defines every block. An action-12 actor-labor decision has no native route plan, service requests or
        // frontier catch forecast; it defines only its accepted fishing staffing, so the other blocks are explicitly
        // absent (zero, not present) rather than carried over from an older decision.
        public bool HasPrevious;
        public bool RoutesKnown, RequestsKnown, FishingStaffingKnown, FishingPlanKnown;
        public bool[] ClothingRouteFeasible = { true, true }, ShelterRouteFeasible = { true, true };
        public double[] PreviousServiceRequested = new double[ElderModel9Contract.GoodsServices.Length];
        public double PreviousFrontierFishers, PreviousMarginalCatchRatio, PreviousFishingFood, PreviousMeals;
        public double PreviousFishingShare, PreviousFishingDevelopment;
        public ElderCompiledDecision PreviousDecision;
        // Contract 9: the settlement's active commitment (null when none), read from its saved Elder memory at
        // observation time.
        public ElderDirective Commitment;
        public double CommitmentRemaining, CommitmentAge;
        public bool CommitmentBrokenLastTurn;
        // Contract 13: post-execution labor evidence from this camp's preceding
        // decision.  It is copied across exact forks and emitted beside (never
        // folded into) the next decision catalog.
        public ElderActorLaborFeedback PreviousLaborFeedback;
        // The last step reported this village without a decision boundary and not extinct (ElderModel9Village.Terminated).
        public bool Dormant;

        // A branch copy for search forks. PreviousDecision is shared: compiled decisions are replaced, never mutated.
        public ElderModel9Context Copy()
        {
            var c = (ElderModel9Context)MemberwiseClone();
            c.ClothingRouteFeasible = (bool[])ClothingRouteFeasible.Clone(); c.ShelterRouteFeasible = (bool[])ShelterRouteFeasible.Clone();
            c.PreviousServiceRequested = (double[])PreviousServiceRequested.Clone();
            c.Commitment = Commitment?.Copy();
            c.PreviousLaborFeedback = PreviousLaborFeedback?.Copy();
            return c;
        }
    }

    // A search branch point (learner-side expert iteration): the saved world, every village's environment context and
    // the prior populations of the last step. Opaque outside the environment.
    public sealed class ElderModel9Fork
    {
        internal byte[] World;
        internal Dictionary<int, ElderModel9Context> Contexts;
        internal Dictionary<int, int> Prior;
        internal int ReplaySteps;
        internal Dictionary<int, ElderModel9DecisionDiagnostics> DecisionDiagnostics;
        internal Dictionary<string, ElderModel9RawMaterialDiagnostic> RawMaterialDiagnostics;
        internal Dictionary<int, ElderEconomicDiagnostic> EconomicDiagnostics;
        internal int DiagnosticSchemaVersion;
        internal string TrajectoryId;
        internal double StartDays, LastDtYears;
    }

    public static class ElderModel9Observation
    {
        public static void FillDemography(WorldState w, Camp c, ElderObservation o)
        {
            var cfg = w.Config; var d = o.Demography;
            d.BirthRate = c.EffectiveFertilityRate; d.MortalityRate = c.EffectiveMortalityRate;
            d.ExposureRate = c.ExposureMortalityRate; d.CrowdingRate = c.CrowdingMortalityRate;
            d.DiseaseRate = c.DiseaseMortalityRate; d.StarvationRate = c.StarvationMortalityRate;
            double meals = Math.Max(1, c.Population) * cfg.Consumption * cfg.GenerationIntervals;
            d.FoodSurplusPerResident = c.Population > 0 ? (Math.Max(0, c.Food) - meals) / c.Population : 0;
            d.BirthFundingFraction = cfg.BaseBirthRate > 0 ? ElderRLContract.Unit(c.EffectiveFertilityRate / cfg.BaseBirthRate) : 0;
            d.FedCapacityRatio = o.Sites.FirstOrDefault(s => s.Current)?.HumanFood ?? 0;
            d.HousingPerResident = c.HousingPerCapita; d.ClothingPerResident = c.ClothPerCapita;
            d.SurplusFundedBirths = PhysicalDemography.SurplusFunded(cfg);
            o.CurrentFissionPolicy = (int)c.FissionPolicy;
        }
    }

    public static class ElderModel9Teacher
    {
        // The exact allocation DemandControl used this turn, expressed as a contract-7..12 action
        // plus a complete Action-Schema-13 15x32 ActorLabor + Layer A/B/C teacher label (LaborAction).
        internal static ElderModel9Label Label(WorldState w, Camp c, EconomicIntent intent, DemandController.Allocation a,
            List<Order> campOrders, ElderObservationMetadata metadata,
            ProductionOrder production = null, ElderObservation observation = null,
            ElderActorLaborCatalog catalog = null, bool movementEnabled = false, TurnNeeds campNeeds = null)
        {
            var label = new ElderModel9Label();
            var act = label.Action;
            // Development is labelled by the strategic budgets the native ray search selected (the quantities the
            // directive path consumes), not by compiled headcount: whole-animal growth within existing herders has a
            // positive budget share but adds no herder.
            double development = LabelledDevelopment(a, out double fieldDevelopment);
            act.RetainedFieldOperation = ElderRLContract.Unit(a.SelectedFieldOperation);
            act.RetainedHerdFraction = a.HCurrent > 1e-9 ? ElderRLContract.Unit(a.HRetained / a.HCurrent) : 0;
            act.DevelopmentBudget = c.Population > 0 ? ElderRLContract.Unit(development / c.Population) : 0;
            act.FieldDevelopmentShare = development > 1e-9 ? ElderRLContract.Unit(fieldDevelopment / development) : .5;
            // The native planner never develops fishing beyond the survival frontier. A compiled contract-8 directive
            // records the Fishers it actually staffed (the realized economy mix).
            double fishingDevelopment = Math.Max(0, a.FishingDevelopmentGranted);
            act.FishingDevelopmentShare = FishingDevelopmentShare(a);
            if (fishingDevelopment > 0)
                act.DevelopmentBudget = c.Population > 0 ? ElderRLContract.Unit((development + fishingDevelopment) / c.Population) : 0;
            label.FishingShareMask = a.FishingDevelopmentFeasible && development + fishingDevelopment > 1e-9;
            label.StrategicFieldMask = a.Farmers > 0 || a.SelectedFieldOperation > 1e-9;
            label.StrategicHerdMask = a.HCurrent > 1e-9;
            label.DevelopmentMask = true; label.DevelopmentShareMask = development > 1e-9;
            act.ServiceLevels = new double[ElderModel9Contract.GoodsServices.Length];
            for (int s = 0; s < act.ServiceLevels.Length; s++)
            {
                bool requested = a.ServiceRequested[s] > 1e-9;
                label.ServiceMask[s] = requested;
                act.ServiceLevels[s] = requested ? ElderRLContract.Unit(a.ServiceGranted[s] / a.ServiceRequested[s]) : 1;
                if (requested) label.RepairSize += Math.Max(0, a.ServiceRequested[s] - a.ServiceGranted[s]);
            }
            act.ClothingRoute = a.ChosenClothingRoute == CraftGood.Cloth ? 0 : 1;
            act.ShelterRoute = a.ChosenShelterRoute == CraftGood.Housing ? 0 : 1;
            label.ClothingRouteMask = a.ClothingRouteFeasible[0] && a.ClothingRouteFeasible[1];
            label.ShelterRouteMask = a.ShelterRouteFeasible[0] && a.ShelterRouteFeasible[1];
            act.MovementCandidate = -1; label.MovementMask = true;
            var move = campOrders?.FirstOrDefault(o => o.Entity == c.Id && o.Kind == OrderKind.Move);
            if (move != null)
            {
                int index = Array.IndexOf(metadata?.SiteTiles ?? Array.Empty<int>(), move.Destination);
                if (index >= 0) act.MovementCandidate = index; else label.MovementMask = false;
            }
            var policy = campOrders?.FirstOrDefault(o => o.Entity == c.Id && o.Kind == OrderKind.FissionPolicy);
            act.FissionPolicy = policy != null ? policy.Target : (int)c.FissionPolicy;
            // Contract 11: the heuristic trades on its native posture (values 1, every gate open to making, the
            // configuration's export share), labelled wherever the village can trade.
            act.TradeValue = Enumerable.Repeat(1.0, ElderTrade.Groups.Length).ToArray();
            act.TradeGate = Enumerable.Repeat(ElderTrade.Make, ElderTrade.Groups.Length).ToArray();
            act.TradeExportShare = w.Config.TradeExportLabourShare;
            label.TradeMask = Trade.Eligible(w, c);

            // Contract 14: native 3-layer Action-Schema-13 teacher directive (15x32 ActorLabor + Layer B/C).
            FillLaborTeacher(w, c, intent, a, campOrders, metadata, production, observation, catalog, movementEnabled, campNeeds, label);
            return label;
        }

        private static void FillLaborTeacher(WorldState w, Camp c, EconomicIntent intent, DemandController.Allocation a,
            List<Order> campOrders, ElderObservationMetadata metadata, ProductionOrder production,
            ElderObservation observation, ElderActorLaborCatalog catalog, bool movementEnabled, TurnNeeds campNeeds, ElderModel9Label label)
        {
            if (w == null || c == null || c.Population <= 0) return;
            var cat = catalog;
            FishingAccessPlan originAccess = null;
            if (cat == null)
            {
                originAccess = FishingEconomy.FeatureEnabled(w, c)
                    ? FishingEconomy.BuildAccess(w, c, c.Tile, c.Population, w.Days, w.Config.TurnDays) : null;
                cat = ElderActorLaborCompiler.BuildCatalog(w, c, originAccess,
                    scoutDispatchPopulation: metadata?.ScoutDispatchPopulation ?? -1);
            }
            double years = Math.Max(1e-9, cat.TurnYears);
            double ivPerYr = w.Config.DaysPerYear / Math.Max(1e-9, w.Config.BaseDays);
            double intervals = years * ivPerYr;

            var dir = new ElderDirective
            {
                SchemaVersion = ElderActorLaborContract.ActionSchemaVersion,
                RetainedFieldOperation = 1,
                RetainedHerdFraction = 1,
                DevelopmentBudget = 0,
                FieldDevelopmentShare = .5,
                FishingDevelopmentShare = 0,
                ServiceLevels = null,
                ClothingRoute = -1,
                ShelterRoute = -1,
                CommitTurns = 1,
                MovementCandidate = (movementEnabled && observation?.Mask?.AllowsMovement(label.Action.MovementCandidate) == true)
                    ? label.Action.MovementCandidate : -1,
                FissionPolicy = Math.Max(0, Math.Min(2, label.Action.FissionPolicy)),
                TradeValue = Enumerable.Repeat(1.0, ElderTrade.Groups.Length).ToArray(),
                TradeGate = Enumerable.Repeat(ElderTrade.Make, ElderTrade.Groups.Length).ToArray(),
                TradeExportShare = Numbers.Clamp(w.Config.TradeExportLabourShare, 0, 1)
            };

            // Layer B: Civic & Demographic policies
            bool civicOn = CivicGovernance.Enabled(w.Config);
            var immOrder = campOrders?.FirstOrDefault(o => o.Entity == c.Id && o.Kind == OrderKind.ImmigrationPolicy);
            var focOrder = campOrders?.FirstOrDefault(o => o.Entity == c.Id && o.Kind == OrderKind.CivicFocus);
            dir.ImmigrationPolicy = Math.Max(0, Math.Min(2, immOrder != null ? immOrder.Target : (int)c.ImmigrationPolicy));
            dir.CivicFocus = Math.Max(0, Math.Min(2, focOrder != null ? focOrder.Target : (int)c.CivicFocus));
            label.ImmigrationMask = civicOn;
            label.CivicFocusMask = civicOn;

            // Layer B: SubsistencePolicy (Q5: always explicit Automatic = false)
            var subP = intent?.Subsistence ?? SubsistenceClaims.Policy(c);
            dir.SubsistencePolicySpecified = true;
            dir.SubsistenceAutomatic = false;
            dir.SubsistenceFishHomePercent = Numbers.Clamp(subP.FishHomePercent, 0, 100);
            dir.SubsistencePastureHomePercent = Numbers.Clamp(subP.PastureHomePercent, 0, 100);
            dir.SubsistenceOveruseFish = subP.OveruseFish;
            dir.SubsistenceOverusePasture = subP.OverusePasture;
            label.SubsistenceMask = SubsistenceClaims.Enabled(w);

            // Layer B: PasturePolicy + PastureDestinationRow (wire cap: 8)
            var pasP = intent?.Pasture ?? c.PasturePolicy ?? new PasturePolicy { Mode = PastureMode.Home, AwayPercent = 0, AcceptPaidAccess = false, MaximumFoodPerForage = 0 };
            dir.PastureMode = Math.Max(0, Math.Min(2, (int)pasP.Mode));
            dir.PastureAwayPercent = Numbers.Clamp(pasP.AwayPercent, 0, 80);
            dir.PastureAcceptPaid = pasP.Mode != PastureMode.Home && pasP.AcceptPaidAccess;
            dir.PastureMaxPrice = Math.Max(0, pasP.MaximumFoodPerForage);
            dir.PastureDestinationRow = -1;
            if (pasP.Mode == PastureMode.Destination && pasP.Destination >= 0 && metadata?.PastureTiles != null)
            {
                int row = Array.IndexOf(metadata.PastureTiles, pasP.Destination);
                if (row >= 0 && row < 8) dir.PastureDestinationRow = row;
                else dir.PastureMode = (int)PastureMode.Home;
            }
            label.PastureMask = PastureEconomy.Enabled(w) && CultivationEconomy.HusbandryEnabled(c);
            label.PastureDestinationMask = label.PastureMask && dir.PastureMode == (int)PastureMode.Destination && dir.PastureDestinationRow >= 0;

            // Layer B: LivestockPolicy (Q5: explicit Automatic = false) + LivestockSavingsFraction
            var livP = intent?.Livestock ?? LivestockEconomy.Policy(c);
            dir.LivestockPolicySpecified = true;
            dir.LivestockAutomatic = false;
            dir.LivestockBuy = livP.Buy;
            dir.LivestockSell = livP.Sell;
            dir.LivestockUseTraction = livP.UseTraction;
            int spIdx = Array.IndexOf(ElderActorLaborContract.LivestockSpeciesIds, livP.Species ?? "cattle");
            if (spIdx < 0) spIdx = 3;
            dir.LivestockSpeciesIndex = spIdx;
            dir.LivestockSpecies = ElderActorLaborContract.LivestockSpeciesIds[spIdx];
            dir.LivestockTargetAnimals = Math.Max(0, Math.Min(1000000, livP.TargetAnimals));
            dir.LivestockMaxSalePercent = Numbers.Clamp(livP.MaximumSalePercent, 0, 100);
            dir.LivestockMinPrice = Math.Max(0, livP.MinimumFoodPerAnimal);
            dir.LivestockMaxPrice = Math.Max(dir.LivestockMinPrice, livP.MaximumFoodPerAnimal);
            double savFrac = livP.SavingsFraction;
            if (!(savFrac > 0) && c.LivestockSavingsTarget > 0 && c.PlantFood > 1e-9)
                savFrac = Numbers.Clamp(c.LivestockSavingsTarget / c.PlantFood, 0, 1);
            dir.LivestockSavingsFraction = Numbers.Clamp(savFrac, 0, 1);
            label.LivestockMask = LivestockEconomy.Enabled(w) && CultivationEconomy.HusbandryEnabled(c);

            // Layer B: ExpeditionPolicy + ExpeditionSiteRow (wire cap: 12) + AllowScouting
            var expP = intent?.Expedition ?? c.ExpeditionPolicy ?? new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 0, AllowScouting = false };
            bool hasScoutDispatch = campOrders?.Any(o => o.Entity == c.Id && o.Kind == OrderKind.Dispatch && o.HasScoutMetadata && o.ScoutObjective != ScoutObjective.None) == true;
            int maxCrewCap = ExpeditionEconomy.Enabled(w) ? ExpeditionEconomy.MaxCrewPercent(w) : 100;
            dir.ExpeditionMode = Math.Max(0, Math.Min(2, (int)expP.Mode));
            dir.ExpeditionMaxCrewPercent = Numbers.Clamp(expP.MaxCrewPercent, 0, maxCrewCap);
            dir.AllowScouting = hasScoutDispatch || expP.AllowScouting;
            dir.ExpeditionSiteRow = -1;
            if (expP.Mode == ExpeditionMode.Target && expP.TargetTile >= 0 && metadata?.ExpeditionSites != null)
            {
                int row = Array.FindIndex(metadata.ExpeditionSites, s => s != null && s.Tile == expP.TargetTile && s.Material == expP.TargetMaterial);
                if (row >= 0 && row < 12) dir.ExpeditionSiteRow = row;
                else dir.ExpeditionMode = (int)ExpeditionMode.Off;
            }
            label.ExpeditionMask = ExpeditionEconomy.Enabled(w);
            label.ExpeditionSiteMask = label.ExpeditionMask && dir.ExpeditionMode == (int)ExpeditionMode.Target && dir.ExpeditionSiteRow >= 0;

            // Layer C: Infrastructure pointer targets & protected clothing fraction
            dir.WeirTargetRow = -1;
            if (production != null && production.WeirConstruction > 1e-9 && production.WeirTile >= 0 && WeirEconomy.Enabled(w, c))
            {
                if (originAccess == null && FishingEconomy.FeatureEnabled(w, c))
                    originAccess = FishingEconomy.BuildAccess(w, c, c.Tile, c.Population, w.Days, w.Config.TurnDays);
                if (originAccess?.Grounds != null)
                {
                    int wRow = Array.FindIndex(originAccess.Grounds, g => g.TileId == production.WeirTile);
                    if (wRow >= 0 && wRow < 8 && WeirEconomy.Suitable(w, originAccess.Grounds[wRow].TileId))
                    { dir.WeirTargetRow = wRow; label.WeirTargetMask = true; }
                }
            }
            dir.IrrigationTargetRow = -1;
            if (production?.Irrigation?.Project != null && production.Irrigation.Construction > 1e-9 && metadata?.IrrigationCandidates != null)
            {
                int iRow = Array.FindIndex(metadata.IrrigationCandidates, ic => ic != null && ic.Target == production.Irrigation.Project.Target);
                if (iRow >= 0 && iRow < 7) { dir.IrrigationTargetRow = iRow; label.IrrigationTargetMask = true; }
            }
            double clothNeed = ElderActorLaborLedger.ProtectedClothingEnvelope(w, c, years);
            if (clothNeed > 1e-9)
            {
                dir.ProtectedClothingFraction = production != null && production.ProtectedClothingUnits >= 0
                    ? Numbers.Clamp(production.ProtectedClothingUnits / clothNeed, 0, 1)
                    : (w.Config.ElderKernelSplit ? 1.0 : 0.0);
                label.ProtectedClothingMask = true;
            }
            else dir.ProtectedClothingFraction = 0;

            // Layer A: Exact 15-specialty simplex & 14x32 activity simplexes from native intent + allocation + production
            var roleCounts = new double[ElderActorLaborContract.RoleRows];
            var assignments = intent?.Assignments ?? c.Workforce?.Assignments ?? new List<PopulationAssignment>();
            int gathererRole = Array.IndexOf(WorkforceRoles.All, WorkforceRoles.Gatherer);
            bool explicitGatherer = false;
            foreach (var assign in assignments)
            {
                if (assign == null || assign.Population <= 0) continue;
                int r = Array.IndexOf(WorkforceRoles.All, assign.Role);
                if (r >= 0 && cat.SpecialtyMask[r + 1])
                {
                    roleCounts[r] += assign.Population;
                    if (r == gathererRole) explicitGatherer = true;
                }
            }
            int scoutSub = dir.AllowScouting ? Math.Max(0, cat.ScoutDispatchPopulation) : 0;
            int effPop = Math.Max(0, cat.Population - scoutSub);
            if (!explicitGatherer && gathererRole >= 0 && cat.SpecialtyMask[gathererRole + 1])
            {
                double implicitGatherers = Math.Max(0, effPop - roleCounts.Sum());
                roleCounts[gathererRole] += implicitGatherers;
            }
            double assignedTotal = roleCounts.Sum();
            double denom = Math.Max(1.0, Math.Max(effPop, assignedTotal));
            var specShares = new double[ElderActorLaborContract.SpecialtyRows];
            for (int r = 0; r < ElderActorLaborContract.RoleRows; r++)
                specShares[r + 1] = cat.SpecialtyMask[r + 1] ? roleCounts[r] / denom : 0;
            specShares[0] = Math.Max(0, 1.0 - specShares.Skip(1).Sum());
            NormalizeMaskedSimplex(specShares, cat.SpecialtyMask);

            // Planned goods outputs (domestic DemandControl ceilings + infrastructure grants + make-to-order exports).
            var recipes = NeolithicProduction.Recipes(w.Config).ToDictionary(rc => rc.Good);
            var goodsOutput = new double[ElderActorLaborContract.GoodsRows];
            if (a?.Ceilings != null)
                foreach (var kv in a.Ceilings)
                    if (ElderRLContract.Finite(kv.Value) && kv.Value > 0) goodsOutput[(int)kv.Key] = Math.Max(goodsOutput[(int)kv.Key], kv.Value);
            if (production != null)
                for (int g = 0; g < ElderActorLaborContract.GoodsRows; g++)
                {
                    double cVal = production.Ceiling((CraftGood)g);
                    if (ElderRLContract.Finite(cVal) && cVal > 0) goodsOutput[g] = Math.Max(goodsOutput[g], cVal);
                }
            if (production?.Irrigation != null)
            {
                goodsOutput[(int)CraftGood.CanalConstruction] = Math.Max(goodsOutput[(int)CraftGood.CanalConstruction], Math.Max(0, production.Irrigation.Construction));
                goodsOutput[(int)CraftGood.CanalMaintenance] = Math.Max(goodsOutput[(int)CraftGood.CanalMaintenance], Math.Max(0, production.Irrigation.Upkeep));
            }
            if (production?.Civic != null)
            {
                goodsOutput[(int)CraftGood.CivicConstruction] = Math.Max(goodsOutput[(int)CraftGood.CivicConstruction], Math.Max(0, production.Civic.Construction));
                goodsOutput[(int)CraftGood.CivicMaintenance] = Math.Max(goodsOutput[(int)CraftGood.CivicMaintenance], Math.Max(0, production.Civic.Upkeep));
            }
            if (production?.Sanitation != null)
            {
                goodsOutput[(int)CraftGood.SanitationConstruction] = Math.Max(goodsOutput[(int)CraftGood.SanitationConstruction], Math.Max(0, production.Sanitation.Construction));
                goodsOutput[(int)CraftGood.SanitationMaintenance] = Math.Max(goodsOutput[(int)CraftGood.SanitationMaintenance], Math.Max(0, production.Sanitation.Upkeep));
            }
            if (production != null && production.KilnConstruction > 0)
                goodsOutput[(int)CraftGood.KilnConstruction] = Math.Max(goodsOutput[(int)CraftGood.KilnConstruction], production.KilnConstruction);
            if (production != null && production.WeirConstruction > 0)
                goodsOutput[(int)CraftGood.WeirConstruction] = Math.Max(goodsOutput[(int)CraftGood.WeirConstruction], production.WeirConstruction);
            if (campNeeds?.Exports != null)
                for (int g = 0; g < ElderActorLaborContract.GoodsRows && g < campNeeds.Exports.Length; g++)
                    if (ElderRLContract.Finite(campNeeds.Exports[g]) && campNeeds.Exports[g] > 1e-12)
                        goodsOutput[g] += campNeeds.Exports[g];

            // Compute exact per-role craft worker-intervals mirroring ToolCoverageBudget + ProductionOrder specialist-first routing.
            var roleGoodIntervals = Enumerable.Range(0, ElderActorLaborContract.RoleRows)
                .Select(_ => new double[ElderActorLaborContract.GoodsRows]).ToArray();
            var roleRemainingIv = Enumerable.Range(0, ElderActorLaborContract.RoleRows)
                .Select(r => roleCounts[r] * intervals).ToArray();
            var cov = new ToolCoverageBudget(w, c, intervals);
            cov.Credit(CraftGood.HandTools, goodsOutput[(int)CraftGood.HandTools]);
            cov.Credit(CraftGood.Tools, goodsOutput[(int)CraftGood.Tools]);
            int craftIdx = Array.IndexOf(WorkforceRoles.All, WorkforceRoles.Craftsperson);
            var orderedGoods = new List<CraftGood>();
            orderedGoods.Add(CraftGood.HandTools);
            orderedGoods.Add(CraftGood.Tools);
            if (production?.Goods != null)
                foreach (var g in production.Goods) if (!orderedGoods.Contains(g)) orderedGoods.Add(g);
            for (int gi = 0; gi < ElderActorLaborContract.GoodsRows; gi++)
                if (!orderedGoods.Contains((CraftGood)gi)) orderedGoods.Add((CraftGood)gi);

            foreach (var good in orderedGoods)
            {
                int g = (int)good;
                double remUnits = goodsOutput[g];
                if (remUnits <= 1e-12 || !recipes.TryGetValue(good, out var rec)) continue;
                var candidateRoles = new List<int>(2);
                if (!string.IsNullOrEmpty(rec.Specialist) && (rec.Track == null || c.People.HasTech(rec.Track)))
                {
                    int spRoleIdx = Array.IndexOf(WorkforceRoles.All, rec.Specialist);
                    if (spRoleIdx >= 0 && roleCounts[spRoleIdx] > 0 && cat.ActivityMask[spRoleIdx][11 + g])
                        candidateRoles.Add(spRoleIdx);
                }
                if (!rec.SpecialistOnly && craftIdx >= 0 && roleCounts[craftIdx] > 0 && cat.ActivityMask[craftIdx][11 + g])
                    candidateRoles.Add(craftIdx);
                for (int ci = 0; ci < candidateRoles.Count && remUnits > 1e-12; ci++)
                {
                    int rIdx = candidateRoles[ci];
                    double rate = SpecialistProductivity.CraftRate(w, c, rec, WorkforceRoles.All[rIdx]);
                    if (rate <= 1e-12) continue;
                    double neededIv = rec.Equipment
                        ? cov.Time(good, rate, remUnits)
                        : good == CraftGood.HousingMaterial
                            ? (production?.HasInfrastructure == true ? cov.HousingMaterialTime(rate, remUnits) : cov.Time(good, rate, remUnits))
                            : remUnits / rate;
                    if (neededIv <= 1e-12) continue;
                    bool isLast = ci == candidateRoles.Count - 1;
                    if (isLast || neededIv <= roleRemainingIv[rIdx] + 1e-9)
                    {
                        roleGoodIntervals[rIdx][g] += neededIv;
                        roleRemainingIv[rIdx] = Math.Max(0, roleRemainingIv[rIdx] - neededIv);
                        if (rec.Equipment) cov.Spend(good, rate, remUnits);
                        remUnits = 0;
                    }
                    else if (roleRemainingIv[rIdx] > 1e-12)
                    {
                        double takeIv = roleRemainingIv[rIdx];
                        double made = rec.Equipment
                            ? cov.Capacity(good, rate, takeIv)
                            : good == CraftGood.HousingMaterial
                                ? (production?.HasInfrastructure == true ? cov.HousingMaterialCapacity(rate, takeIv) : cov.Capacity(good, rate, takeIv))
                                : takeIv * rate;
                        roleGoodIntervals[rIdx][g] += takeIv;
                        roleRemainingIv[rIdx] = 0;
                        if (rec.Equipment) cov.Spend(good, rate, made);
                        remUnits = Math.Max(0, remUnits - made);
                    }
                }
            }

            double SpecialistMatCapacity(MaterialId mat)
            {
                string spRole = MaterialEconomy.Specialist(mat);
                int sIdx = Array.IndexOf(WorkforceRoles.All, spRole);
                if (sIdx < 0 || roleCounts[sIdx] <= 0) return 0;
                double spRate = SpecialistProductivity.ExtractionRate(w, c, mat, spRole);
                return roleCounts[sIdx] * intervals * Math.Max(0, spRate);
            }

            // Activity simplexes [14 x 32]
            var actShares = new double[ElderActorLaborContract.RoleRows][];
            for (int r = 0; r < ElderActorLaborContract.RoleRows; r++)
            {
                var row = new double[ElderActorLaborContract.ActivityRows];
                var mask = cat.ActivityMask[r];
                string roleId = WorkforceRoles.All[r];
                if (!cat.SpecialtyMask[r + 1] || roleCounts[r] <= 0)
                {
                    row[0] = 1.0;
                    actShares[r] = row;
                    continue;
                }
                if (roleId == WorkforceRoles.Gatherer)
                {
                    double GathererMatWorkers(MaterialId mat, double plannedTotal)
                    {
                        double residual = Math.Max(0, plannedTotal - SpecialistMatCapacity(mat));
                        if (residual <= 1e-12) return 0;
                        double gRate = SpecialistProductivity.ExtractionRate(w, c, mat, WorkforceRoles.Gatherer);
                        return gRate > 1e-12 && intervals > 1e-12 ? residual / (intervals * gRate) : 0;
                    }
                    double gStone = mask[2] ? GathererMatWorkers(MaterialId.Stone, a.PlannedStoneExtraction) : 0;
                    double gClay = mask[3] ? GathererMatWorkers(MaterialId.Clay, a.PlannedClayExtraction) : 0;
                    double gWood = mask[4] ? GathererMatWorkers(MaterialId.Wood, a.PlannedWoodExtraction) : 0;
                    if (production?.RawMaterialAllowances != null && intervals > 1e-12)
                        foreach (var al in production.RawMaterialAllowances)
                            if (al != null && al.Role == WorkforceRoles.Gatherer && al.WorkerIntervals > 1e-12)
                            {
                                double addW = al.WorkerIntervals / intervals;
                                if (al.Material == MaterialId.Stone && mask[2]) gStone += addW;
                                else if (al.Material == MaterialId.Clay && mask[3]) gClay += addW;
                                else if (al.Material == MaterialId.Wood && mask[4]) gWood += addW;
                            }
                    double matWorkers = gStone + gClay + gWood;
                    row[1] = mask[1] ? Math.Max(0, roleCounts[r] - matWorkers) : 0;
                    row[2] = gStone;
                    row[3] = gClay;
                    row[4] = gWood;
                    if (row.Sum() <= 1e-12 && mask[1]) row[1] = 1.0;
                }
                else if (roleId == WorkforceRoles.Farmer)
                {
                    double expF = Math.Max(0, intent?.Labor?.ExpansionFarmers ?? a.SelectedFieldBudget);
                    double opF = Math.Max(0, roleCounts[r] - expF);
                    row[5] = mask[5] ? opF : 0;
                    row[6] = mask[6] ? expF : 0;
                    if (row.Sum() <= 1e-12 && mask[5]) row[5] = 1.0;
                }
                else if (roleId == WorkforceRoles.Herder)
                {
                    double expH = Math.Max(0, a.SelectedHerdBudget);
                    double mgmtH = Math.Max(0, roleCounts[r] - expH);
                    if (expH <= 1e-12 && intent != null && intent.ManagedBreedingIntensity > 1e-12 && mask[8])
                    {
                        double capPerHerder = Math.Max(1e-9, HerdingTooling.AnimalsManagedBy(w, c, years, 1));
                        double neededMgmt = a.HCurrent > 1e-9 ? Math.Min(roleCounts[r], a.HCurrent / capPerHerder) : 0;
                        double spare = Math.Max(0, roleCounts[r] - neededMgmt);
                        expH = Math.Min(spare, roleCounts[r] * Numbers.Clamp(intent.ManagedBreedingIntensity, 0, 1));
                        mgmtH = Math.Max(0, roleCounts[r] - expH);
                    }
                    row[7] = mask[7] ? mgmtH : 0;
                    row[8] = mask[8] ? expH : 0;
                    if (row.Sum() <= 1e-12 && mask[7]) row[7] = 1.0;
                }
                else if (roleId == WorkforceRoles.Fisher)
                {
                    double devF = Math.Max(0, a.FishingDevelopmentGranted);
                    double harvF = Math.Max(0, roleCounts[r] - devF);
                    row[9] = mask[9] ? harvF : 0;
                    row[10] = mask[10] ? devF : 0;
                    if (row.Sum() <= 1e-12 && mask[9]) row[9] = 1.0;
                }
                else if (roleId == WorkforceRoles.Stonecutter || roleId == WorkforceRoles.ClayMiner || roleId == WorkforceRoles.Woodcutter)
                {
                    MaterialId mat = roleId == WorkforceRoles.Stonecutter ? MaterialId.Stone
                        : roleId == WorkforceRoles.ClayMiner ? MaterialId.Clay : MaterialId.Wood;
                    int actCol = mat == MaterialId.Stone ? 2 : mat == MaterialId.Clay ? 3 : 4;
                    double planned = mat == MaterialId.Stone ? a.PlannedStoneExtraction
                        : mat == MaterialId.Clay ? a.PlannedClayExtraction : a.PlannedWoodExtraction;
                    double spRate = SpecialistProductivity.ExtractionRate(w, c, mat, roleId);
                    double neededW = spRate > 1e-12 && intervals > 1e-12 ? planned / (intervals * spRate) : 0;
                    if (production?.RawMaterialAllowances != null && intervals > 1e-12)
                        foreach (var al in production.RawMaterialAllowances)
                            if (al != null && al.Role == roleId && al.Material == mat && al.WorkerIntervals > 1e-12)
                                neededW += al.WorkerIntervals / intervals;
                    if (mask[actCol] && neededW > 1e-12)
                    {
                        row[actCol] = Math.Min(roleCounts[r], neededW);
                        row[0] = Math.Max(0, roleCounts[r] - row[actCol]);
                    }
                    else if (mask[actCol]) row[actCol] = 1.0;
                }
                else if (roleId == WorkforceRoles.Steward && mask[31]) row[31] = 1.0;
                else
                {
                    // Craftsperson or Craft Specialist: assign exact ToolCoverageBudget worker-intervals per legal good,
                    // keeping integer-staffing rounding slack explicitly idle so ActorLabor matches native output without
                    // over-consuming PlantFood or storage.
                    double activeIv = 0;
                    for (int g = 0; g < ElderActorLaborContract.GoodsRows; g++)
                    {
                        int actIdx = 11 + g;
                        if (!mask[actIdx]) continue;
                        double iv = roleGoodIntervals[r][g];
                        if (iv <= 1e-12) continue;
                        row[actIdx] = iv;
                        activeIv += iv;
                    }
                    double roleTotalIv = roleCounts[r] * intervals;
                    row[0] = Math.Max(0, roleTotalIv - activeIv);
                    if (row.Sum() <= 1e-12) row[0] = 1.0;
                }
                NormalizeMaskedSimplex(row, mask);
                actShares[r] = row;
            }

            dir.LaborSpecialtyAllocation = specShares;
            dir.LaborActivityAllocation = actShares;
            label.LaborAction = dir;
            label.LaborMask = true;
        }

        private static void NormalizeMaskedSimplex(double[] values, bool[] mask)
        {
            double sum = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if (!mask[i] || !ElderRLContract.Finite(values[i]) || values[i] <= 0) values[i] = 0;
                else sum += values[i];
            }
            if (sum <= 1e-12)
            {
                Array.Clear(values, 0, values.Length);
                values[0] = 1.0;
                return;
            }
            for (int i = 0; i < values.Length; i++) values[i] /= sum;
            // Absorb IEEE-754 rounding into largest active coordinate so sum == 1.0 within 1e-15.
            int maxIdx = 0; double maxVal = -1;
            for (int i = 0; i < values.Length; i++) if (values[i] > maxVal) { maxVal = values[i]; maxIdx = i; }
            double err = 1.0 - values.Sum();
            values[maxIdx] = Math.Max(0, values[maxIdx] + err);
        }

        // The strategic development (people) the native ray search selected; free herd growth is a positive
        // sub-person budget.
        internal static double LabelledDevelopment(DemandController.Allocation a, out double fieldDevelopment)
        {
            fieldDevelopment = Math.Max(0, a.SelectedFieldBudget);
            double herdDevelopment = Math.Max(0, a.SelectedHerdBudget);
            if (a.HerdDevelopmentAnimals > 1e-9 && herdDevelopment < .5) herdDevelopment = .5;
            return fieldDevelopment + herdDevelopment;
        }

        // The labelled contract-8 fishing development share of a native allocation (independent of label emission).
        internal static double FishingDevelopmentShare(DemandController.Allocation a)
        {
            double development = LabelledDevelopment(a, out _), fishing = Math.Max(0, a.FishingDevelopmentGranted);
            return development + fishing > 1e-9 ? ElderRLContract.Unit(fishing / (development + fishing)) : 0;
        }
    }

    [Serializable]
    public sealed class ElderModel9Village
    {
        public int Camp, Society, ParentSociety, Player;
        public int PriorPopulation, Population;
        public double QoL, Nutrition, Clothing, Housing, Years, Welfare;
        // Contract 11: realised trade utility over the step (person-QoL-years, true valuations).
        public double TradeUtility;
        // Reporting only (not observed, not rewarded, not a contract field; see ElderSpecialistShare):
        // the share of residents' person-years spent on goods recipes that produced output this step, and that
        // output in summed native good units (HousingMaterial, an intermediate, excluded).
        public double SpecialistShare, GoodsOutput;
        public bool Terminated, Founded;
        public ElderModel9Tensor Observation;
        // Diagnostic-only control sidecar for the decision that produced this returned observation.
        // Null on reset and for villages without a submitted policy decision.
        public ElderModel9DecisionDiagnostics DecisionDiagnostics;
        public ElderModel9Label Teacher;   // the heuristic's (or the compiled directive's) decision this step
        public ElderIntervention[] Interventions = Array.Empty<ElderIntervention>();
        public string Staffing = "";   // compiled economic intent (diagnostic)
        // Next decision boundary (paired with Observation, not with the reward fields above; ElderModel9Contract row schema).
        public float[] Privileged;      // ElderModel9Contract.PrivilegedFeatures; critic-only (privileged family 0)
        // Critic-only typed privileged view (ElderModel9Privileged.Families), captured with Observation. Null on a
        // terminated row (no next decision).
        [System.Runtime.Serialization.OptionalField] public ElderModel9PrivilegedView PrivilegedView;
        [System.Runtime.Serialization.OptionalField] public int PrivilegedSchemaVersion;
        [System.Runtime.Serialization.OptionalField] public int RowSchemaVersion = ElderModel9Contract.RowSchemaVersion;
        // Contract 13: the immutable origin-boundary catalog for this decision
        // and the preceding decision's post-execution evidence.  Daughters have
        // no inherited PreviousLaborFeedback unless they made that decision.
        [System.Runtime.Serialization.OptionalField] public ElderActorLaborCatalog LaborCatalog;
        [System.Runtime.Serialization.OptionalField] public ElderActorLaborFeedback LaborPrevious;
        // Contract 14 (r6) lifecycle, SmoothCalendar dt, executed action, and Schema-33 typed observation tensor.
        [System.Runtime.Serialization.OptionalField] public int ParentCampId = -1;
        [System.Runtime.Serialization.OptionalField] public bool IsDormant, EpisodeStart, IsZeroTimeRetry;
        [System.Runtime.Serialization.OptionalField] public double DtPrevYears, DtNextYears;
        [System.Runtime.Serialization.OptionalField] public ElderDirective ExecutedAction;
        [System.Runtime.Serialization.OptionalField] public ElderModel9TensorV14 ObservationV14;
    }

    [Serializable]
    public sealed class ElderModel9DecisionDiagnostics
    {
        public const int CurrentSchemaVersion = 1;
        public int SchemaVersion = CurrentSchemaVersion;
        public string TrajectoryId;
        public int DecisionTurn, CampId;
        public ElderModel9HeadValues Requested, Accepted, Realised;
        public ElderModel9HeadMask RequestedMask, AcceptedMask, RealisedMask, ActiveMask;
        public ElderModel9DecisionDiagnostics Copy() => new ElderModel9DecisionDiagnostics
        {
            SchemaVersion = SchemaVersion, TrajectoryId = TrajectoryId, DecisionTurn = DecisionTurn, CampId = CampId,
            Requested = Requested?.Copy(), Accepted = Accepted?.Copy(), Realised = Realised?.Copy(),
            RequestedMask = RequestedMask?.Copy(), AcceptedMask = AcceptedMask?.Copy(),
            RealisedMask = RealisedMask?.Copy(), ActiveMask = ActiveMask?.Copy()
        };
    }

    public static class ElderModel9DiagnosticEnvelope
    {
        // Independently versioned from the per-head diagnostic records.
        public const int CurrentSchemaVersion = 3;
    }

    [Serializable]
    public sealed class ElderModel9HeadValues
    {
        public double[] Strategic = new double[5], Service = new double[6];
        public int ClothingRoute, ShelterRoute, Movement, IntentTile, Fission, Commit;
        public double[] TradeValue = new double[7], TradeGate = new double[7];
        public double TradeShare;
        public ElderModel9HeadValues Copy() => new ElderModel9HeadValues
        {
            Strategic = (double[])Strategic.Clone(), Service = (double[])Service.Clone(),
            ClothingRoute = ClothingRoute, ShelterRoute = ShelterRoute, Movement = Movement, IntentTile = IntentTile,
            Fission = Fission, Commit = Commit, TradeValue = (double[])TradeValue.Clone(),
            TradeGate = (double[])TradeGate.Clone(), TradeShare = TradeShare
        };
    }

    [Serializable]
    public sealed class ElderModel9HeadMask
    {
        public bool[] Strategic = new bool[5], Service = new bool[6];
        public bool ClothingRoute, ShelterRoute, Movement, IntentTile, Fission, Commit;
        public bool[] TradeValue = new bool[7], TradeGate = new bool[7];
        public bool TradeShare;
        public ElderModel9HeadMask Copy() => new ElderModel9HeadMask
        {
            Strategic = (bool[])Strategic.Clone(), Service = (bool[])Service.Clone(),
            ClothingRoute = ClothingRoute, ShelterRoute = ShelterRoute, Movement = Movement, IntentTile = IntentTile,
            Fission = Fission, Commit = Commit, TradeValue = (bool[])TradeValue.Clone(),
            TradeGate = (bool[])TradeGate.Clone(), TradeShare = TradeShare
        };
    }

    [Serializable]
    public sealed class ElderModel9RawMaterialDiagnostic
    {
        public int SchemaVersion = 2, CampId, DecisionTurn;
        public MaterialId Material;
        public string RequestId;
        public double RequestedUnits, AcceptedUnits, RealisedUnits;
        public ElderModel9RawMaterialDiagnostic Copy() => new ElderModel9RawMaterialDiagnostic
        { SchemaVersion = SchemaVersion, CampId = CampId, DecisionTurn = DecisionTurn, Material = Material,
            RequestId = RequestId, RequestedUnits = RequestedUnits, AcceptedUnits = AcceptedUnits, RealisedUnits = RealisedUnits };
    }

    [Serializable]
    public sealed class ElderModel9Step
    {
        public int Turn;
        public bool RestoredObservation;
        public Dictionary<int, ElderEconomicDiagnostic> EconomicDiagnostics = new Dictionary<int, ElderEconomicDiagnostic>();
        [System.Runtime.Serialization.OptionalField] public int DiagnosticSchemaVersion;
        [System.Runtime.Serialization.OptionalField] public string TrajectoryId;
        [System.Runtime.Serialization.OptionalField] public Dictionary<int, ElderModel9DecisionDiagnostics> DecisionDiagnostics = new Dictionary<int, ElderModel9DecisionDiagnostics>();
        [System.Runtime.Serialization.OptionalField] public Dictionary<string, ElderModel9RawMaterialDiagnostic> RawMaterialDiagnostics = new Dictionary<string, ElderModel9RawMaterialDiagnostic>();
        public double Years;
        public string Fingerprint;
        // Contract 14 SmoothCalendar & continuous-time episode horizon envelope fields.
        [System.Runtime.Serialization.OptionalField] public double WorldDays, NextIntervalYears, SeasonPhase, CumulativeEpisodeYears;
        [System.Runtime.Serialization.OptionalField] public int Season;
        [System.Runtime.Serialization.OptionalField] public bool SmoothCalendarActive, HorizonTruncated;
        public List<ElderModel9Village> Villages = new List<ElderModel9Village>();
        public double NativeMilliseconds;
        // Diagnostic phase timings (never authoritative): heuristic decide, prepare/compile, teacher labels,
        // resolution, fingerprint, observation build, privileged features and tensor encoding.
        public double DecideMs, PrepareMs, LabelMs, ResolveMs, FingerprintMs, ObserveMs, PrivilegedMs, EncodeMs;
        public List<string> Rejections = new List<string>();
        public Dictionary<int, string> Orders = new Dictionary<int, string>();
    }

    [Serializable]
    public sealed class ElderScoutOrderReplayMetadata
    {
        public int Player, OrderIndex, TargetTile = -1;
        public ScoutObjective Objective;
        public bool HomeReturn;
    }

    [Serializable]
    public sealed class ElderModel9ReplayStep
    {
        public Dictionary<int, ElderEconomicDiagnostic> EconomicDiagnostics = new Dictionary<int, ElderEconomicDiagnostic>();
        [System.Runtime.Serialization.OptionalField] public int DiagnosticSchemaVersion;
        [System.Runtime.Serialization.OptionalField] public string TrajectoryId;
        [System.Runtime.Serialization.OptionalField] public Dictionary<int, ElderModel9DecisionDiagnostics> DecisionDiagnostics = new Dictionary<int, ElderModel9DecisionDiagnostics>();
        [System.Runtime.Serialization.OptionalField] public Dictionary<string, ElderModel9RawMaterialDiagnostic> RawMaterialDiagnostics = new Dictionary<string, ElderModel9RawMaterialDiagnostic>();
        public Dictionary<int, ElderDirective> Directives = new Dictionary<int, ElderDirective>();
        public Dictionary<int, List<Order>> Background = new Dictionary<int, List<Order>>();
        [System.Runtime.Serialization.OptionalField] public List<ElderScoutOrderReplayMetadata> ScoutOrderMetadata = new List<ElderScoutOrderReplayMetadata>();
        public List<DecisionTrace> Traces = new List<DecisionTrace>();
        public string PostFingerprint;
    }

    [Serializable]
    public sealed class ElderModel9Replay
    {
        public byte[] InitialSnapshot;
        public int StartTurn;
        public int WithheldTechnologies;
        public string InitialFingerprint, ConfigurationHash, BuildHash;
        public bool MovementEnabled;
        public List<ElderModel9ReplayStep> Steps = new List<ElderModel9ReplayStep>();
    }

    // Multi-village environment: every camp with a resident economy is a village; daughters join when founded.
    // A village without a submitted directive runs the native heuristic (teacher), so an empty action map is the
    // ordinary game. Determinism: background orders are canonical and the resolver commits in ID order.
    public sealed class ElderModel9Environment
    {
        private readonly PhaseExecution execution;
        private readonly IElderDirectiveCompiler compiler = new NativeElderDirectiveCompiler();
        private readonly ElderObservationBuilder builder = new ElderObservationBuilder { ValueOrderedSites = true };
        private readonly Dictionary<int, ElderModel9Context> contexts = new Dictionary<int, ElderModel9Context>();
        private Dictionary<int, ElderObservation> observations = new Dictionary<int, ElderObservation>();
        private Dictionary<int, ElderObservationMetadata> metadata = new Dictionary<int, ElderObservationMetadata>();
        private Dictionary<int, ElderActorLaborCatalog> laborCatalogs = new Dictionary<int, ElderActorLaborCatalog>();
        public WorldState World { get; private set; }
        public ElderModel9Replay Replay { get; private set; }
        public bool EconomicDiagnosticsEnabled { get; set; }
        public bool ActorLaborEnabled { get; set; }
        public bool EmitV14Observation { get; set; }
        public double EpisodeHorizonYears { get; set; }
        internal ResolutionMetrics LastResolutionMetrics { get; private set; }
        public bool MovementEnabled { get; private set; }
        public bool TeacherLabels = true;
        private double startDays, lastDtYears;

        public ElderModel9Environment(PhaseExecution execution = null) { this.execution = execution ?? new PhaseExecution(); }

        public static string BuildHash => typeof(ElderModel9Environment).Assembly.ManifestModule.ModuleVersionId.ToString("N");

        // A shipped-configuration Small world played by the heuristic through its opening (the first breakthroughs),
        // the start state of every model9 episode. Deterministic in (seed, players).
        public static byte[] GenerateOpening(int seed, int players, out int openingTurns, int maxTurns = 40)
            => GenerateOpening(seed, players, out openingTurns, maxTurns, 0);

        // withheldTechnologies: SimulationConfig.TrainingWithheldTechnologies for capability fixtures.
        // Optional configuration override for calibration sweeps (headless --set); saved with the generated world.
        public static Action<SimulationConfig> ConfigOverride;

        public static byte[] GenerateOpening(int seed, int players, out int openingTurns, int maxTurns, int withheldTechnologies)
            => GenerateOpening(seed, players, out openingTurns, maxTurns, withheldTechnologies, null);

        // configure: a per-call configuration change applied after ConfigOverride (no process-wide state), for checks
        // that run the same fixture under different rules concurrently with other checks.
        public static byte[] GenerateOpening(int seed, int players, out int openingTurns, int maxTurns, int withheldTechnologies, Action<SimulationConfig> configure)
        {
            var cfg = SimulationConfig.Small(players);
            ConfigOverride?.Invoke(cfg);
            configure?.Invoke(cfg);
            cfg.Validate();
            var world = new WorldGenerator().Generate(seed, cfg); var resolver = new TurnResolver();
            world.Config.TrainingWithheldTechnologies = withheldTechnologies;
            openingTurns = 0;
            while (!world.Finished && openingTurns < maxTurns)
            {
                var plan = AiPlanning.Decide(world);
                resolver.Resolve(world, plan.Orders, plan.Traces);
                openingTurns++;
            }
            return SaveCodec.Save(world);
        }

        // Training-only capability fixture mask, re-applied after every load (it is never saved).
        public int WithheldTechnologies;

        public ElderModel9Step Reset(byte[] snapshot, bool movementEnabled)
        {
            World = SaveCodec.Load((byte[])snapshot.Clone());
            World = SaveCodec.Load(SaveCodec.Save(World));
            World.Config.TrainingWithheldTechnologies = WithheldTechnologies;
            MovementEnabled = movementEnabled; contexts.Clear(); laborCatalogs.Clear(); lastPrior = new Dictionary<int, int>(); lastDecisionDiagnostics.Clear(); lastRawMaterialDiagnostics.Clear(); Forked = false;
            LastResolutionMetrics = null;
            lastDiagnosticSchemaVersion = 0;
            World.DemandAllocationCapture = true;
            World.EconomicDiagnosticCapture = EconomicDiagnosticsEnabled;
            lastEconomicDiagnostics.Clear();
            currentForkId = currentBranchId = parentTransitionId = null;
            forkParentTransitions.Clear();
            startDays = World.Days; lastDtYears = 0;
            var initial = SaveCodec.Save(World);
            Replay = new ElderModel9Replay { StartTurn = World.Turn, InitialSnapshot = initial, InitialFingerprint = SaveCodec.Fingerprint(World),
                ConfigurationHash = SaveCodec.ConfigurationHash(World.Config), BuildHash = BuildHash, MovementEnabled = movementEnabled,
                WithheldTechnologies = WithheldTechnologies };
            trajectoryId = Replay.InitialFingerprint;
            rootTrajectoryId = trajectoryId; branchSequence = 0;
            var step = new ElderModel9Step { Turn = World.Turn, Fingerprint = Replay.InitialFingerprint };
            StampCalendar(step);
            Observe(step, new Dictionary<int, int>());
            return step;
        }

        private void StampCalendar(ElderModel9Step step)
        {
            if (World == null || step == null) return;
            var cfg = World.Config;
            step.WorldDays = World.Days;
            step.NextIntervalYears = TurnHorizon.Next(World).Years;
            step.Season = World.Season;
            double phase = ((World.Days / Math.Max(1e-9, cfg.BaseDays)) % 4.0) / 4.0;
            if (phase < 0) phase += 1.0;
            step.SeasonPhase = phase;
            step.SmoothCalendarActive = cfg.SmoothCalendar != null;
            step.CumulativeEpisodeYears = Math.Max(0, (World.Days - startDays) / Math.Max(1e-9, cfg.DaysPerYear));
            step.HorizonTruncated = EpisodeHorizonYears > 0 && step.CumulativeEpisodeYears >= EpisodeHorizonYears - 1e-9;
        }

        // Search forks. Fork rebases the live environment on its own saved world, so the live path and every branch
        // restored from the fork start from byte-identical state with the same per-village context: branches are exact
        // paired comparisons. Restore returns an observation of the saved decision boundary, not a new transition.
        // The canonical reset and retained background/action path also permit independent replay of a branch.
        private Dictionary<int, int> lastPrior = new Dictionary<int, int>();
        private string trajectoryId;
        private string rootTrajectoryId;
        private int branchSequence;
        private Dictionary<int, ElderModel9DecisionDiagnostics> lastDecisionDiagnostics = new Dictionary<int, ElderModel9DecisionDiagnostics>();
        private Dictionary<string, ElderModel9RawMaterialDiagnostic> lastRawMaterialDiagnostics = new Dictionary<string, ElderModel9RawMaterialDiagnostic>();
        private int lastDiagnosticSchemaVersion;
        private Dictionary<int, ElderEconomicDiagnostic> lastEconomicDiagnostics = new Dictionary<int, ElderEconomicDiagnostic>();
        private string currentForkId, currentBranchId, parentTransitionId;
        private Dictionary<int, string> forkParentTransitions = new Dictionary<int, string>();
        public bool Forked { get; private set; }

        public ElderModel9Fork Fork(out ElderModel9Step step)
        {
            if (World == null) throw new InvalidOperationException("Reset required.");
            var fork = new ElderModel9Fork
            {
                World = SaveCodec.Save(World), Contexts = contexts.ToDictionary(p => p.Key, p => p.Value.Copy()),
                Prior = new Dictionary<int, int>(lastPrior), ReplaySteps = Replay.Steps.Count,
                DecisionDiagnostics = lastDecisionDiagnostics.ToDictionary(p => p.Key, p => p.Value?.Copy()), TrajectoryId = trajectoryId,
                RawMaterialDiagnostics = lastRawMaterialDiagnostics.ToDictionary(p => p.Key, p => p.Value?.Copy()),
                DiagnosticSchemaVersion = lastDiagnosticSchemaVersion,
                EconomicDiagnostics = lastEconomicDiagnostics.ToDictionary(p => p.Key, p => p.Value.Copy()),
                StartDays = startDays, LastDtYears = lastDtYears
            };
            step = Restore(fork);
            return fork;
        }

        public ElderModel9Step Restore(ElderModel9Fork fork)
        {
            World = SaveCodec.Load((byte[])fork.World.Clone());
            World.Config.TrainingWithheldTechnologies = WithheldTechnologies;
            World.DemandAllocationCapture = true; World.EconomicDiagnosticCapture = EconomicDiagnosticsEnabled;
            startDays = fork.StartDays; lastDtYears = fork.LastDtYears;
            contexts.Clear();
            foreach (var pair in fork.Contexts) contexts[pair.Key] = pair.Value.Copy();
            lastPrior = new Dictionary<int, int>(fork.Prior);
            lastDecisionDiagnostics = fork.DecisionDiagnostics?.ToDictionary(p => p.Key, p => p.Value?.Copy()) ?? new Dictionary<int, ElderModel9DecisionDiagnostics>();
            lastRawMaterialDiagnostics = fork.RawMaterialDiagnostics?.ToDictionary(p => p.Key, p => p.Value?.Copy()) ?? new Dictionary<string, ElderModel9RawMaterialDiagnostic>();
            lastEconomicDiagnostics = fork.EconomicDiagnostics?.ToDictionary(p => p.Key, p => p.Value?.Copy()) ?? new Dictionary<int, ElderEconomicDiagnostic>();
            trajectoryId = fork.TrajectoryId ?? rootTrajectoryId ?? trajectoryId;
            if (Replay.Steps.Count > fork.ReplaySteps) Replay.Steps.RemoveRange(fork.ReplaySteps, Replay.Steps.Count - fork.ReplaySteps);
            Forked = true;
            var step = new ElderModel9Step { Turn = World.Turn, Fingerprint = SaveCodec.Fingerprint(World), RestoredObservation = true,
                EconomicDiagnostics = lastEconomicDiagnostics.ToDictionary(p => p.Key, p => p.Value.Copy()) };
            step.TrajectoryId = lastDecisionDiagnostics.Values.FirstOrDefault()?.TrajectoryId ?? trajectoryId;
            step.DecisionDiagnostics = lastDecisionDiagnostics.ToDictionary(p => p.Key, p => p.Value?.Copy());
            step.RawMaterialDiagnostics = lastRawMaterialDiagnostics.ToDictionary(p => p.Key, p => p.Value?.Copy());
            step.DiagnosticSchemaVersion = fork.DiagnosticSchemaVersion;
            StampCalendar(step);
            Observe(step, new Dictionary<int, int>(lastPrior));
            trajectoryId = (fork.TrajectoryId ?? rootTrajectoryId ?? trajectoryId) + "/branch-" + (++branchSequence).ToString(System.Globalization.CultureInfo.InvariantCulture);
            currentForkId = SaveCodec.Fingerprint(World); currentBranchId = trajectoryId;
            parentTransitionId = lastEconomicDiagnostics.OrderBy(p => p.Key).Select(p => p.Value.TransitionId).FirstOrDefault();
            forkParentTransitions = lastEconomicDiagnostics.ToDictionary(p => p.Key, p => p.Value.TransitionId);
            // A daughter born on the preceding transition has no opening decision row of its own.
            // Bind its first branch decision through the committed fission witness, rather than
            // borrowing an unrelated village's transition or losing its actual ancestry.
            var foundedParents = new Dictionary<int, string>();
            foreach (var diagnostic in lastEconomicDiagnostics.Values)
                foreach (var transfer in diagnostic.Transfers)
                    if (transfer.TryGetValue("kind", out var kind) && (string)kind == "fission" &&
                        transfer.TryGetValue("sourceCamp", out var source) && (int)source == diagnostic.CampId &&
                        transfer.TryGetValue("destinationCamp", out var destination))
                    {
                        int daughter = (int)destination;
                        if (foundedParents.TryGetValue(daughter, out var existing) && existing != diagnostic.TransitionId)
                            throw new InvalidOperationException("Fork daughter has ambiguous economic transition ancestry.");
                        foundedParents[daughter] = diagnostic.TransitionId;
                    }
            foreach (var pair in foundedParents)
                if (!forkParentTransitions.ContainsKey(pair.Key)) forkParentTransitions[pair.Key] = pair.Value;
            lastDiagnosticSchemaVersion = step.DiagnosticSchemaVersion;
            return step;
        }

        public IEnumerable<int> Villages() => World.Camps.Where(c => c.Population > 0 && CultivationEconomy.EconomyEnabled(World, c)).Select(c => c.Id).OrderBy(id => id);

        // Zero-time contract-13 validation. It reads the exact catalog emitted
        // at the committed decision boundary and neither previews a destination
        // nor mutates world/context/RNG state.
        public Dictionary<int, ElderActorLaborAttempt> ValidateLabor(
            IReadOnlyDictionary<int, ElderDirective> submitted, int attempt,
            IReadOnlyDictionary<int, string> expectedCatalogDigests = null)
        {
            if (World == null) throw new InvalidOperationException("Reset required.");
            if (!ActorLaborEnabled) throw new InvalidOperationException(
                "Actor labor contract was not enabled at reset.");
            if (attempt < 0 || attempt >= ElderActorLaborContract.MaxProposals)
                throw new ArgumentOutOfRangeException(nameof(attempt));
            var result = new Dictionary<int, ElderActorLaborAttempt>();
            foreach (var pair in (submitted ?? new Dictionary<int, ElderDirective>())
                .OrderBy(item => item.Key))
            {
                if (!observations.TryGetValue(pair.Key, out var observation) ||
                    !laborCatalogs.TryGetValue(pair.Key, out var catalog))
                    throw new ArgumentException("Unknown labor decision camp " + pair.Key + ".");
                if (expectedCatalogDigests != null &&
                    (!expectedCatalogDigests.TryGetValue(pair.Key, out string expected) ||
                     !string.Equals(expected, catalog.Digest, StringComparison.Ordinal)))
                    throw new InvalidOperationException(
                        "Labor catalog digest differs from the committed observation for camp " + pair.Key + ".");
                var validated = ElderActorLaborLedger.ValidateDecision(catalog,
                    pair.Value, observation, MovementEnabled);
                validated.Attempt = attempt;
                validated.RemainingProposals = attempt == 0 ? 1 : 0;
                result[pair.Key] = validated;
            }
            return result;
        }

        // Initial complete actions plus, only for rejected camps, one labor-only
        // retry.  Validation finishes before AiPlanning/Prepare; one final action
        // map then executes exactly once. A second invalid proposal executes the
        // explicit all-idle fallback and is reported, never silently repaired.
        public ElderModel9Step StepLabor(
            IReadOnlyDictionary<int, ElderDirective> initial,
            IReadOnlyDictionary<int, ElderDirective> retry,
            IReadOnlyDictionary<int, string> expectedCatalogDigests = null)
        {
            var first = ValidateLabor(initial, 0, expectedCatalogDigests);
            var retryMap = retry ?? new Dictionary<int, ElderDirective>();
            if (retryMap.Keys.Any(id => !first.TryGetValue(id, out var item) || item.Valid))
                throw new ArgumentException(
                    "Labor retries are allowed only for camps rejected on attempt zero.");
            var execute = new Dictionary<int, ElderDirective>();
            var feedback = new Dictionary<int, ElderActorLaborFeedback>();
            foreach (var pair in (initial ?? new Dictionary<int, ElderDirective>()).OrderBy(item => item.Key))
            {
                int id = pair.Key; var initialDirective = pair.Value.Copy();
                ElderDirective chosen = initialDirective;
                ElderActorLaborAttempt final = first[id];
                bool fallback = false;
                if (!final.Valid)
                {
                    if (retryMap.TryGetValue(id, out var laborRetry))
                    {
                        chosen = initialDirective.Copy();
                        chosen.LaborSpecialtyAllocation = (double[])laborRetry?.LaborSpecialtyAllocation?.Clone();
                        chosen.LaborActivityAllocation = laborRetry?.LaborActivityAllocation?
                            .Select(row => (double[])row?.Clone()).ToArray();
                        final = ValidateLabor(new Dictionary<int, ElderDirective>
                            { [id] = chosen }, 1, expectedCatalogDigests)[id];
                    }
                    if (!final.Valid)
                    {
                        fallback = true;
                        chosen = AllIdleDirective(initialDirective,
                            World.Camps.First(c => c.Id == id), World.Config, final);
                    }
                }
                execute[id] = chosen;
                string decisionId = (trajectoryId ?? Replay.InitialFingerprint) +
                    "/turn-" + World.Turn.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                    "/camp-" + id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                feedback[id] = ElderActorLaborFeedbackBuilder.Begin(
                    laborCatalogs[id], first[id], final, World.Turn, decisionId,
                    fallback);
            }
            return StepCore(execute, feedback);
        }

        private static ElderDirective AllIdleDirective(ElderDirective original,
            Camp camp, SimulationConfig config, ElderActorLaborAttempt rejected)
        {
            var result = original.Copy();
            result.SchemaVersion = ElderActorLaborContract.ActionSchemaVersion;
            result.LaborSpecialtyAllocation = new double[ElderActorLaborContract.SpecialtyRows];
            result.LaborSpecialtyAllocation[0] = 1;
            result.LaborActivityAllocation = ElderActorLaborAttempt.Matrix();
            for (int role = 0; role < ElderActorLaborContract.RoleRows; role++)
                result.LaborActivityAllocation[role][0] = 1;
            // Nonlabor cannot be changed by a retry. A malformed external
            // payload therefore receives a visible, minimal fallback rather
            // than being passed into the legacy repair path.
            if (rejected.Violations.Any(item =>
                item.Reason == "unsupported-action-schema"))
            {
                result.RetainedFieldOperation = result.RetainedHerdFraction = 1;
                result.DevelopmentBudget = result.FishingDevelopmentShare = 0;
                result.FieldDevelopmentShare = .5; result.ServiceLevels = null;
                result.ClothingRoute = result.ShelterRoute = -1;
                result.CommitTurns = 1; result.IntentTile = -1;
                result.MovementCandidate = -1;
                result.FissionPolicy = (int)camp.FissionPolicy;
                result.TradeValue = Enumerable.Repeat(1d, ElderTrade.Groups.Length).ToArray();
                result.TradeGate = Enumerable.Repeat(ElderTrade.Make,
                    ElderTrade.Groups.Length).ToArray();
                result.TradeExportShare = config.TradeExportLabourShare;
            }
            return result;
        }

        // Submitted directives for some villages; the rest run the heuristic.
        public ElderModel9Step Step(IReadOnlyDictionary<int, ElderDirective> submitted)
        {
            if (ActorLaborEnabled || (submitted?.Values.Any(d =>
                    d?.SchemaVersion == ElderActorLaborContract.ActionSchemaVersion) ?? false))
                throw new InvalidOperationException(
                "Actor-labor environments require StepLabor so rejection/retry evidence cannot be bypassed.");
            return StepCore(submitted, null);
        }

        private ElderModel9Step StepCore(IReadOnlyDictionary<int, ElderDirective> submitted,
            Dictionary<int, ElderActorLaborFeedback> laborFeedback)
        {
            if (World == null) throw new InvalidOperationException("Reset required.");
            var timer = System.Diagnostics.Stopwatch.StartNew();
            var phase = System.Diagnostics.Stopwatch.StartNew();
            var plan = AiPlanning.Decide(World, execution);
            double decideMs = phase.Elapsed.TotalMilliseconds;
            var background = plan.Orders.ToDictionary(p => p.Key, p => p.Value.Select(o => o.Copy()).ToList());
            var nativeBackground = TeacherLabels && submitted != null && submitted.Count > 0
                ? plan.Orders.ToDictionary(p => p.Key, p => p.Value.Select(o => o.Copy()).ToList())
                : null;
            var directives = new Dictionary<int, ElderDirective>();
            foreach (var pair in (submitted ?? new Dictionary<int, ElderDirective>()).OrderBy(p => p.Key))
            {
                var camp = World.Camps.FirstOrDefault(c => c.Id == pair.Key);
                if (camp == null || pair.Value == null || !observations.ContainsKey(camp.Id)) continue;
                var directive = pair.Value.Copy();
                if (!MovementEnabled) directive.MovementCandidate =
                    directive.SchemaVersion == ElderActorLaborContract.ActionSchemaVersion
                        ? -1 : ElderModel9Contract.NativeMovement;
                directives[camp.Id] = directive;
                if (!background.TryGetValue(camp.Player, out var orders)) background[camp.Player] = orders = new List<Order>();
                if (directive.SchemaVersion == ElderActorLaborContract.ActionSchemaVersion)
                    orders.RemoveAll(o => o.Entity == camp.Id && o.Kind == OrderKind.Dispatch &&
                        !(directive.AllowScouting && o.HasScoutMetadata && o.ScoutObjective != ScoutObjective.None));
                // One ordinary order per camp: a learned move replaces whatever the heuristic ordered; staying keeps a
                // non-movement order (e.g. a hunter dispatch) and otherwise replaces a heuristic move with NoOp.
                // NativeMovement keeps the heuristic's ordinary orders; FissionPolicy -1 keeps its policy order.
                int movement = directive.MovementCandidate;
                var meta = metadata[camp.Id];
                var mask = observations[camp.Id].Mask;
                bool move = movement >= 0 && movement < meta.SiteTiles.Length && mask.AllowsMovement(movement);
                // Contract 10: a region row or keep-intent names its target for the intent and steps one tile along the
                // known path (the current-tile row is stay).
                int regionStep = -1;
                if (directive.SchemaVersion >= ElderModel9Contract.MovementSchemaVersion && mask.AllowsMovement(movement) &&
                    (ElderMovement.IsRegion(movement) || movement == ElderMovement.KeepIntent))
                {
                    int row = movement == ElderMovement.KeepIntent ? meta.IntentRow : movement - ElderMovement.RegionBase;
                    if (row >= 0 && row < meta.RegionTiles.Length)
                    {
                        directive.IntentTile = meta.RegionTiles[row];
                        if (meta.RegionFirstSteps[row] != camp.Tile) regionStep = meta.RegionFirstSteps[row];
                    }
                }
                if (directive.FissionPolicy >= 0) orders.RemoveAll(o => o.Entity == camp.Id && o.Kind == OrderKind.FissionPolicy);
                if (directive.ImmigrationPolicy >= 0) orders.RemoveAll(o => o.Entity == camp.Id && o.Kind == OrderKind.ImmigrationPolicy);
                if (directive.CivicFocus >= 0) orders.RemoveAll(o => o.Entity == camp.Id && o.Kind == OrderKind.CivicFocus);
                if (movement == ElderModel9Contract.NativeMovement) { }
                else if (move)
                {
                    orders.RemoveAll(o => o.Entity == camp.Id && o.Kind != OrderKind.Economy && o.Kind != OrderKind.FissionPolicy && o.Kind != OrderKind.ImmigrationPolicy && o.Kind != OrderKind.CivicFocus);
                    orders.Add(new Order(OrderKind.Move, camp.Id, destination: meta.SiteTiles[movement]));
                }
                else if (regionStep >= 0)
                {
                    orders.RemoveAll(o => o.Entity == camp.Id && o.Kind != OrderKind.Economy && o.Kind != OrderKind.FissionPolicy && o.Kind != OrderKind.ImmigrationPolicy && o.Kind != OrderKind.CivicFocus);
                    orders.Add(new Order(OrderKind.Move, camp.Id, destination: regionStep));
                }
                else if (orders.RemoveAll(o => o.Entity == camp.Id && o.Kind == OrderKind.Move) > 0 || !orders.Any(o => o.Entity == camp.Id && o.Kind != OrderKind.Economy && o.Kind != OrderKind.FissionPolicy && o.Kind != OrderKind.ImmigrationPolicy && o.Kind != OrderKind.CivicFocus))
                    orders.Add(new Order(OrderKind.NoOp, camp.Id));
                if (directive.FissionPolicy >= 0 && directive.FissionPolicy != (int)camp.FissionPolicy)
                    orders.Add(new Order(OrderKind.FissionPolicy, camp.Id, target: directive.FissionPolicy));
                if (directive.ImmigrationPolicy >= 0 && directive.ImmigrationPolicy != (int)camp.ImmigrationPolicy && CivicGovernance.Enabled(World.Config))
                    orders.Add(new Order(OrderKind.ImmigrationPolicy, camp.Id, target: directive.ImmigrationPolicy));
                if (directive.CivicFocus >= 0 && directive.CivicFocus != (int)camp.CivicFocus && CivicGovernance.Enabled(World.Config))
                    orders.Add(new Order(OrderKind.CivicFocus, camp.Id, target: directive.CivicFocus));
            }
            var result = Advance(background, directives, plan.Traces, laborFeedback, nativeBackground);
            result.DecideMs = decideMs;
            result.NativeMilliseconds = timer.Elapsed.TotalMilliseconds;
            return result;
        }

        private ElderModel9Step Advance(Dictionary<int, List<Order>> background, Dictionary<int, ElderDirective> directives, List<DecisionTrace> traces,
            Dictionary<int, ElderActorLaborFeedback> laborFeedback = null, Dictionary<int, List<Order>> nativeBackground = null)
        {
            World.EconomicDiagnosticCapture = EconomicDiagnosticsEnabled;
            var economicOpening = EconomicDiagnosticsEnabled ? EconomicBoundary.Capture(World) : null;
            var prior = World.Camps.ToDictionary(c => c.Id, c => c.Population);
            // Dormant villages: reported, not extinct, but without a decision boundary (no resident, e.g. everyone is
            // away hunting). Each step reports them (no observation, not terminated) until they are observed again or
            // their last linked person dies, which is then their terminal row.
            var dormant = contexts.Where(p => p.Value.Dormant).Select(p => p.Key).ToList();
            int decisionTurn = World.Turn;
            var priorSociety = World.Camps.ToDictionary(c => c.Id, c => c.SocietyId);
            var phase = System.Diagnostics.Stopwatch.StartNew();
            PreparedTurn prepared = directives.Count > 0
                ? TurnPlanner.PrepareWithElderDirectives(World, background, directives,
                    directives.Keys.ToDictionary(id => id, id => observations[id]), compiler, traces ?? new List<DecisionTrace>(), execution)
                : TurnPlanner.Prepare(World, background, traces ?? new List<DecisionTrace>(), execution);
            // Freeze trade eligibility at decision time, before resolution can remove a camp.
            var decisionTradeEligibility = prepared.ElderDecisions.Keys.OrderBy(id => id).ToDictionary(id => id,
                id => World.Camps.FirstOrDefault(c => c.Id == id) is Camp camp && Trade.Eligible(World, camp));
            double prepareMs = phase.Elapsed.TotalMilliseconds; phase.Restart();
            if (laborFeedback != null)
                foreach (var item in laborFeedback.Values)
                    ElderActorLaborFeedbackBuilder.BindPrepared(item, prepared);
            // Teacher labels from the exact allocations Prepare used (captured before resolution mutates the world).
            var labels = new Dictionary<int, ElderModel9Label>();
            var interventions = new Dictionary<int, ElderIntervention[]>(); var staffing = new Dictionary<int, string>();
            var needsCounterfactualTeacher = new List<int>();
            foreach (var id in prepared.AutomatedCamps)
            {
                var camp = World.Camps.FirstOrDefault(c => c.Id == id);
                if (camp == null || !observations.ContainsKey(id)) continue;
                var intent = prepared.Orders.FirstOrDefault(o => o.Entity == id && o.Kind == OrderKind.Economy)?.Economy;
                DemandController.Allocation allocation = null;
                if (prepared.ElderDecisions.TryGetValue(id, out var decision)) { interventions[id] = decision.Interventions; allocation = decision.Allocation; }
                if (allocation == null) prepared.DemandAllocations.TryGetValue(id, out allocation);
                // The per-village context records the decision that executes now, whoever made it and whether or not
                // teacher labels are emitted. (It previously updated only inside the labelled native branch, so an
                // action-12 decision, which has no DemandControl allocation, or TeacherLabels = false left it frozen
                // at its last native values, still marked present.)
                UpdateContext(Context(id), allocation, decision);
                if (!TeacherLabels) continue;
                if (allocation == null)
                {
                    if (nativeBackground != null) needsCounterfactualTeacher.Add(id);
                    continue;
                }
                background.TryGetValue(camp.Player, out var orders);
                prepared.ProductionOrders.TryGetValue(id, out var prodOrder);
                prepared.Needs.TryGetValue(id, out var campNeeds);
                laborCatalogs.TryGetValue(id, out var campCatalog);
                labels[id] = ElderModel9Teacher.Label(World, camp, intent, allocation, orders, metadata[id],
                    prodOrder, observations[id], campCatalog, MovementEnabled, campNeeds);
                staffing[id] = intent == null ? "" : intent.Stamp;
            }
            if (needsCounterfactualTeacher.Count > 0 && nativeBackground != null)
            {
                bool prevDiag = World.EconomicDiagnosticCapture;
                World.EconomicDiagnosticCapture = false;
                PreparedTurn cfPrepared;
                try { cfPrepared = TurnPlanner.Prepare(World, nativeBackground, null, execution); }
                finally { World.EconomicDiagnosticCapture = prevDiag; }
                foreach (int id in needsCounterfactualTeacher)
                {
                    var camp = World.Camps.FirstOrDefault(c => c.Id == id);
                    if (camp == null || !observations.ContainsKey(id)) continue;
                    if (!cfPrepared.DemandAllocations.TryGetValue(id, out var cfAlloc) || cfAlloc == null) continue;
                    var cfIntent = cfPrepared.Orders.FirstOrDefault(o => o.Entity == id && o.Kind == OrderKind.Economy)?.Economy;
                    nativeBackground.TryGetValue(camp.Player, out var cfOrders);
                    cfPrepared.ProductionOrders.TryGetValue(id, out var cfProd);
                    cfPrepared.Needs.TryGetValue(id, out var cfNeeds);
                    laborCatalogs.TryGetValue(id, out var campCatalog);
                    labels[id] = ElderModel9Teacher.Label(World, camp, cfIntent, cfAlloc, cfOrders, metadata[id],
                        cfProd, observations[id], campCatalog, MovementEnabled, cfNeeds);
                }
            }
            // An observed village without an automated decision this turn has no previous-decision evidence.
            var automated = new HashSet<int>(prepared.AutomatedCamps);
            foreach (int id in observations.Keys.Where(id => !automated.Contains(id)).OrderBy(id => id))
                if (contexts.TryGetValue(id, out var stale)) UpdateContext(stale, null, null);
            double labelMs = phase.Elapsed.TotalMilliseconds; phase.Restart();
            var turnResolver = new TurnResolver(execution);
            var record = turnResolver.Resolve(World, prepared);
            LastResolutionMetrics = turnResolver.LastMetrics;
            double resolveMs = phase.Elapsed.TotalMilliseconds; phase.Restart();
            double years = record.Duration / World.Config.DaysPerYear;
            if (laborFeedback != null)
                foreach (var item in laborFeedback.Values)
                {
                    bool vanished = !World.Camps.Any(c => c.Id == item.CampId &&
                        c.Population > 0);
                    ElderActorLaborFeedbackBuilder.BindResolved(item, record,
                        World.Config, vanished);
                    Context(item.CampId).PreviousLaborFeedback = item.Copy();
                }
            lastDtYears = years;
            var step = new ElderModel9Step { Turn = World.Turn, Years = years, Fingerprint = SaveCodec.Fingerprint(World),
                DiagnosticSchemaVersion = EconomicDiagnosticsEnabled ? 3 : 2, TrajectoryId = trajectoryId };
            StampCalendar(step);
            step.PrepareMs = prepareMs; step.LabelMs = labelMs; step.ResolveMs = resolveMs; step.FingerprintMs = phase.Elapsed.TotalMilliseconds;
            step.Rejections.AddRange(prepared.Rejections);
            foreach (var g in prepared.Orders.GroupBy(o => o.Entity)) step.Orders[g.Key] = string.Join("|", g.Select(o => o.Kind + ":" + o.Target + ":" + o.Destination + ":" + o.Population));
            var decisionDiagnostics = new Dictionary<int, ElderModel9DecisionDiagnostics>();
            foreach (var pair in prepared.ElderDecisions.OrderBy(p => p.Key))
                decisionDiagnostics[pair.Key] = BuildDecisionDiagnostics(pair.Key, decisionTurn, trajectoryId, pair.Value,
                    observations.TryGetValue(pair.Key, out var decisionObservation) ? decisionObservation : null,
                    metadata.TryGetValue(pair.Key, out var decisionMetadata) ? decisionMetadata : null,
                    decisionTradeEligibility.TryGetValue(pair.Key, out var tradeWasEligible) && tradeWasEligible);
            var rawDiagnostics = BuildRawMaterialDiagnostics(prepared, record, decisionTurn);
            if (EconomicDiagnosticsEnabled)
            {
                step.EconomicDiagnostics = ElderEconomicCapture.Build(World, prepared, record, LastResolutionMetrics, economicOpening,
                    trajectoryId, currentForkId, currentBranchId, parentTransitionId, forkParentTransitions);
                lastEconomicDiagnostics = step.EconomicDiagnostics.ToDictionary(p => p.Key, p => p.Value.Copy());
            }
            lastDecisionDiagnostics = decisionDiagnostics.ToDictionary(p => p.Key, p => p.Value?.Copy());
            step.DecisionDiagnostics = decisionDiagnostics.ToDictionary(p => p.Key, p => p.Value?.Copy());
            step.RawMaterialDiagnostics = rawDiagnostics.ToDictionary(p => p.Key, p => p.Value?.Copy());
            lastRawMaterialDiagnostics = rawDiagnostics.ToDictionary(p => p.Key, p => p.Value?.Copy());
            lastDiagnosticSchemaVersion = step.DiagnosticSchemaVersion;
            var scoutMeta = new List<ElderScoutOrderReplayMetadata>();
            foreach (var bgPair in background.OrderBy(p => p.Key))
                for (int oi = 0; oi < bgPair.Value.Count; oi++)
                {
                    var o = bgPair.Value[oi];
                    if (o != null && o.HasScoutMetadata)
                        scoutMeta.Add(new ElderScoutOrderReplayMetadata
                        {
                            Player = bgPair.Key, OrderIndex = oi,
                            Objective = o.ScoutObjective, TargetTile = o.ScoutTargetTile, HomeReturn = o.ScoutHomeReturn
                        });
                }
            Replay.Steps.Add(new ElderModel9ReplayStep
            {
                DiagnosticSchemaVersion = step.DiagnosticSchemaVersion, TrajectoryId = trajectoryId,
                EconomicDiagnostics = step.EconomicDiagnostics.ToDictionary(p => p.Key, p => p.Value.Copy()),
                DecisionDiagnostics = decisionDiagnostics.ToDictionary(p => p.Key, p => p.Value?.Copy()),
                RawMaterialDiagnostics = rawDiagnostics.ToDictionary(p => p.Key, p => p.Value?.Copy()),
                Directives = directives.ToDictionary(p => p.Key, p => p.Value.Copy()),
                Background = background.ToDictionary(p => p.Key, p => p.Value.Select(o => o.Copy()).ToList()),
                ScoutOrderMetadata = scoutMeta,
                Traces = (traces ?? new List<DecisionTrace>()).ToList(),
                PostFingerprint = step.Fingerprint
            });
            // Rewards for the villages that decided this step, then observations for the next decision.
            foreach (var id in observations.Keys.Union(dormant).OrderBy(id => id))
            {
                var camp = World.Camps.FirstOrDefault(c => c.Id == id);
                prior.TryGetValue(id, out int p0);
                bool terminated = camp == null || World.LinkedPopulation(camp) <= 0;
                bool isDormant = !terminated && camp.Population <= 0;
                var v = new ElderModel9Village
                {
                    // Extinct: no resident and no linked hunter group alive (none can return). A camp whose residents are
                    // all away hunting is dormant, not terminated.
                    Camp = id, ParentCampId = camp?.ParentCampId ?? -1, PriorPopulation = p0, Years = years,
                    Terminated = terminated, IsDormant = isDormant,
                    DtPrevYears = years, DtNextYears = step.NextIntervalYears,
                    ExecutedAction = prepared.ElderDecisions.TryGetValue(id, out var execDec) ? execDec.Accepted?.Copy() : null,
                    Society = camp?.SocietyId ?? (priorSociety.TryGetValue(id, out int s) ? s : -1),
                    Teacher = labels.TryGetValue(id, out var label) ? label : null, Staffing = staffing.TryGetValue(id, out var st) ? st : "",
                    DecisionDiagnostics = decisionDiagnostics.TryGetValue(id, out var dd) ? dd : null,
                    LaborPrevious = laborFeedback != null && laborFeedback.TryGetValue(id, out var labor) ? labor.Copy() : null,
                    Interventions = interventions.TryGetValue(id, out var list) ? list ?? Array.Empty<ElderIntervention>() : Array.Empty<ElderIntervention>()
                };
                if (camp != null)
                {
                    v.Player = camp.Player; v.Population = camp.Population; v.QoL = camp.QoL; v.Nutrition = camp.FoodNeedsMetRatio;
                    v.Clothing = camp.ClothPerCapita; v.Housing = camp.HousingPerCapita;
                    v.ParentSociety = World.Societies.FirstOrDefault(x => x.Id == camp.SocietyId)?.ParentSociety ?? 0;
                }
                v.Welfare = v.Terminated ? 0 : p0 * v.QoL * years;
                v.TradeUtility = ElderTrade.RealisedUtility(record, id);
                if (ElderSpecialistShare.Report)
                {
                    v.SpecialistShare = ElderSpecialistShare.Measure(record, World.Config, id, p0, years, out double goods);
                    v.GoodsOutput = goods;
                }
                step.Villages.Add(v);
            }
            lastPrior = prior;
            Observe(step, prior);
            foreach (var v in step.Villages) Context(v.Camp).Dormant = !v.Terminated && v.Observation == null;
            return step;
        }

        private static ElderModel9DecisionDiagnostics BuildDecisionDiagnostics(int campId, int decisionTurn, string trajectory,
            ElderCompiledDecision decision, ElderObservation observation, ElderObservationMetadata metadata, bool tradeEligible)
        {
            var result = new ElderModel9DecisionDiagnostics { TrajectoryId = trajectory, DecisionTurn = decisionTurn, CampId = campId };
            if (decision?.Requested == null || decision.Accepted == null || decision.Realized == null) return result;
            result.Requested = HeadValues(decision.Requested); result.Accepted = HeadValues(decision.Accepted); result.Realised = HeadValues(decision.Realized);
            result.RequestedMask = HeadMask(decision.Requested); result.AcceptedMask = HeadMask(decision.Accepted);
            result.RealisedMask = HeadMask(decision.Realized);
            result.ActiveMask = ActiveHeadMask(decision, observation, metadata, tradeEligible);
            return result;
        }

        private static ElderModel9HeadMask ActiveHeadMask(ElderCompiledDecision decision, ElderObservation observation,
            ElderObservationMetadata metadata, bool tradeEligible)
        {
            var active = new ElderModel9HeadMask();
            if (observation == null || observation.Mask == null) return active;
            var mask = observation.Mask;
            bool held = decision.CommitmentAction == (int)ElderCommitmentAction.Hold;
            active.Strategic[0] = mask.FieldRetention && !held;
            active.Strategic[1] = mask.HerdRetention && !held;
            active.Strategic[2] = (mask.FieldDevelopment || mask.HerdDevelopment || mask.FishingDevelopment) && !held;
            active.Strategic[3] = mask.FieldDevelopment && mask.HerdDevelopment && !held;
            active.Strategic[4] = mask.FishingDevelopment && !held;
            if (decision.Allocation != null)
                for (int i = 0; i < active.Service.Length; i++)
                    active.Service[i] = i < decision.Allocation.ServiceRequested.Length && decision.Allocation.ServiceRequested[i] > 1e-9;
            active.ClothingRoute = !held && decision.Allocation?.ClothingRouteFeasible?.Length >= 2 &&
                decision.Allocation.ClothingRouteFeasible[0] && decision.Allocation.ClothingRouteFeasible[1];
            active.ShelterRoute = !held && decision.Allocation?.ShelterRouteFeasible?.Length >= 2 &&
                decision.Allocation.ShelterRouteFeasible[0] && decision.Allocation.ShelterRouteFeasible[1];
            active.Movement = mask.Movement && (mask.LegalMovementCandidates?.Distinct().Count() ?? 0) > 1;
            active.IntentTile = active.Movement && metadata?.RegionTiles?.Length > 0;
            active.Fission = observation.Fission?.CandidatePresent == true;
            active.Commit = mask.CommitmentHold;
            for (int i = 0; i < active.TradeValue.Length; i++)
            { active.TradeValue[i] = tradeEligible; active.TradeGate[i] = tradeEligible; }
            active.TradeShare = tradeEligible;
            return active;
        }

        private static Dictionary<string, ElderModel9RawMaterialDiagnostic> BuildRawMaterialDiagnostics(PreparedTurn prepared, TurnRecord record, int decisionTurn)
        {
            var result = new Dictionary<string, ElderModel9RawMaterialDiagnostic>(StringComparer.Ordinal);
            var realised = new Dictionary<(int Camp, MaterialId Material, string RequestId), double>();
            foreach (var receipt in record.MaterialTransfers)
                if (receipt.Phase == "elder-raw" && !string.IsNullOrEmpty(receipt.RequestId))
                {
                    var key = (receipt.Camp, receipt.Material, receipt.RequestId);
                    realised[key] = realised.TryGetValue(key, out double amount) ? amount + Math.Max(0, receipt.Amount) : Math.Max(0, receipt.Amount);
                }
            var diagnosticAllocations = new SortedDictionary<int, DemandController.Allocation>();
            foreach (var pair in prepared.DemandAllocations) diagnosticAllocations[pair.Key] = pair.Value;
            foreach (var pair in prepared.ElderDecisions)
                if (pair.Value?.Allocation != null) diagnosticAllocations[pair.Key] = pair.Value.Allocation;
            foreach (var pair in diagnosticAllocations)
            {
                var requests = pair.Value?.Requests;
                if (requests == null) continue;
                foreach (var group in requests.Where(r => r.RawMaterial.HasValue && !string.IsNullOrEmpty(r.RequestId))
                    .GroupBy(r => r.RawMaterial.Value).OrderBy(g => g.Key))
                {
                    string requestId = string.Join("+", group.Select(r => r.RequestId).OrderBy(x => x, StringComparer.Ordinal));
                    var item = new ElderModel9RawMaterialDiagnostic { CampId = pair.Key, Material = group.Key,
                        DecisionTurn = decisionTurn, RequestId = requestId,
                        RequestedUnits = group.Sum(r => Math.Max(0, r.NativeUnits > 0 ? r.NativeUnits : r.Units)), AcceptedUnits = group.Sum(r => Math.Max(0, r.Granted)) };
                    foreach (var request in group)
                        if (realised.TryGetValue((pair.Key, group.Key, request.RequestId), out double amount)) item.RealisedUnits += amount;
                    result[pair.Key.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + (int)group.Key] = item;
                }
            }
            return result;
        }

        private static ElderModel9HeadValues HeadValues(ElderDirective d)
        {
            var h = new ElderModel9HeadValues
            {
                Strategic = new[] { d.RetainedFieldOperation, d.RetainedHerdFraction, d.DevelopmentBudget,
                    d.FieldDevelopmentShare, d.FishingDevelopmentShare },
                Service = new double[ElderModel9Contract.GoodsServices.Length],
                ClothingRoute = d.ClothingRoute, ShelterRoute = d.ShelterRoute,
                Movement = d.MovementCandidate, IntentTile = d.IntentTile, Fission = d.FissionPolicy,
                Commit = d.CommitTurns, TradeValue = new double[7], TradeGate = new double[7], TradeShare = d.TradeExportShare
            };
            if (d.ServiceLevels != null) Array.Copy(d.ServiceLevels, h.Service, Math.Min(d.ServiceLevels.Length, h.Service.Length));
            if (d.TradeValue != null) Array.Copy(d.TradeValue, h.TradeValue, Math.Min(d.TradeValue.Length, h.TradeValue.Length));
            if (d.TradeGate != null) for (int i = 0; i < Math.Min(d.TradeGate.Length, h.TradeGate.Length); i++) h.TradeGate[i] = d.TradeGate[i];
            return h;
        }

        private static ElderModel9HeadMask HeadMask(ElderDirective d)
        {
            var m = new ElderModel9HeadMask
            {
                Strategic = Enumerable.Repeat(true, 5).ToArray(), Service = new bool[ElderModel9Contract.GoodsServices.Length],
                ClothingRoute = d.ClothingRoute >= 0, ShelterRoute = d.ShelterRoute >= 0,
                Movement = d.MovementCandidate != ElderModel9Contract.NativeMovement,
                IntentTile = d.IntentTile >= 0, Fission = d.FissionPolicy >= 0,
                Commit = d.CommitTurns >= 0, TradeValue = new bool[7], TradeGate = new bool[7],
                TradeShare = d.TradeExportShare >= 0
            };
            for (int i = 0; i < m.Service.Length; i++) m.Service[i] = d.ServiceLevels != null && i < d.ServiceLevels.Length;
            for (int i = 0; i < 7; i++) { m.TradeValue[i] = d.TradeValue != null && i < d.TradeValue.Length; m.TradeGate[i] = d.TradeGate != null && i < d.TradeGate.Length; }
            return m;
        }

        // Context for the next observation from the decision executing now. A native allocation defines every block
        // (values identical to the earlier labelled-branch update). An action-12 decision defines only its accepted
        // fishing staffing: harvest Fishers stand in the frontier-Fisher slot, development Fishers in the
        // development slot, and the share is fishing over all accepted development workers (field expansion, herd
        // expansion, fishing development), the contract-8 label definition. Its routes, requests and catch forecast
        // are absent. A decision with neither clears the context.
        internal static void UpdateContext(ElderModel9Context context, DemandController.Allocation allocation, ElderCompiledDecision decision)
        {
            context.PreviousDecision = decision;
            context.ClothingRouteFeasible = new[] { true, true }; context.ShelterRouteFeasible = new[] { true, true };
            Array.Clear(context.PreviousServiceRequested, 0, context.PreviousServiceRequested.Length);
            context.PreviousFrontierFishers = context.PreviousMarginalCatchRatio = context.PreviousFishingFood = context.PreviousMeals = 0;
            context.PreviousFishingDevelopment = context.PreviousFishingShare = 0;
            context.HasPrevious = context.RoutesKnown = context.RequestsKnown = context.FishingStaffingKnown = context.FishingPlanKnown = false;
            if (allocation != null)
            {
                context.HasPrevious = context.RoutesKnown = context.RequestsKnown = context.FishingStaffingKnown = context.FishingPlanKnown = true;
                Array.Copy(allocation.ClothingRouteFeasible, context.ClothingRouteFeasible, 2);
                Array.Copy(allocation.ShelterRouteFeasible, context.ShelterRouteFeasible, 2);
                Array.Copy(allocation.ServiceRequested, context.PreviousServiceRequested, context.PreviousServiceRequested.Length);
                context.PreviousFrontierFishers = allocation.Fishers; context.PreviousMarginalCatchRatio = allocation.FrontierMarginalCatchRatio;
                context.PreviousFishingFood = allocation.FishingFood; context.PreviousMeals = allocation.Meals;
                context.PreviousFishingDevelopment = allocation.FishingDevelopmentGranted;
                context.PreviousFishingShare = ElderModel9Teacher.FishingDevelopmentShare(allocation);
                return;
            }
            var labor = decision?.ActorLabor != null ? decision.Intent?.Labor : null;
            if (labor == null) return;
            context.HasPrevious = context.FishingStaffingKnown = true;
            double fishing = Math.Max(0, labor.ActorFishingDevelopmentWorkers);
            double development = Math.Max(0, labor.ActorFieldExpansionWorkers) + Math.Max(0, labor.ActorHerdExpansionWorkers) + fishing;
            context.PreviousFrontierFishers = Math.Max(0, labor.ActorFishingHarvestWorkers);
            context.PreviousFishingDevelopment = fishing;
            context.PreviousFishingShare = development > 1e-9 ? ElderRLContract.Unit(fishing / development) : 0;
        }

        private ElderModel9Context Context(int id)
        {
            if (!contexts.TryGetValue(id, out var context)) contexts[id] = context = new ElderModel9Context();
            return context;
        }

        // Builds the next decision's observations; villages founded this turn appear as new decision rows.
        private void Observe(ElderModel9Step step, Dictionary<int, int> prior)
        {
            observations = new Dictionary<int, ElderObservation>(); metadata = new Dictionary<int, ElderObservationMetadata>();
            laborCatalogs = new Dictionary<int, ElderActorLaborCatalog>();
            var rows = step.Villages.ToDictionary(v => v.Camp);
            var fishingCache = ActorLaborEnabled ? new FishingAccessCache(World) : null;
            // Critic-only privileged view: one shared index per step, then O(footprint + owned herds + contacts) per village.
            var privilegedClock = System.Diagnostics.Stopwatch.StartNew();
            var privilegedIndex = new ElderModel9Privileged.Index(World);
            step.PrivilegedMs += privilegedClock.Elapsed.TotalMilliseconds;
            foreach (int id in Villages())
            {
                var camp = World.Camps.First(c => c.Id == id);
                ElderInstitutionMemorySystem.EnsureInitialized(World, camp);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var obs = builder.Build(World, id, MovementEnabled, out var meta, Context(id).PreviousDecision);
                ElderModel9Observation.FillDemography(World, camp, obs);
                observations[id] = obs; metadata[id] = meta;
                if (!rows.TryGetValue(id, out var v))
                {
                    v = new ElderModel9Village { Camp = id, ParentCampId = camp.ParentCampId, Society = camp.SocietyId, Player = camp.Player, Population = camp.Population,
                        QoL = camp.QoL, Founded = !prior.ContainsKey(id) && prior.Count > 0,
                        ParentSociety = World.Societies.FirstOrDefault(x => x.Id == camp.SocietyId)?.ParentSociety ?? 0 };
                    step.Villages.Add(v);
                }
                v.ParentCampId = camp.ParentCampId;
                v.IsDormant = false;
                v.EpisodeStart = (step.Turn == Replay.StartTurn && !step.RestoredObservation) || v.Founded;
                v.DtPrevYears = v.EpisodeStart ? 0 : lastDtYears;
                v.DtNextYears = step.NextIntervalYears;
                if (step.DecisionDiagnostics != null && step.DecisionDiagnostics.TryGetValue(id, out var decisionDiagnostics))
                    v.DecisionDiagnostics = decisionDiagnostics?.Copy();
                step.ObserveMs += clock.Elapsed.TotalMilliseconds; clock.Restart();
                var memory = camp.ElderMemory; var context = Context(id);
                bool active = memory != null && memory.HasCommitment && memory.Commitment != null && memory.CommitmentRemaining > 0;
                context.Commitment = active ? memory.Commitment.Copy() : null;
                context.CommitmentRemaining = active ? memory.CommitmentRemaining : 0;
                context.CommitmentAge = active ? memory.CommitmentTurns - memory.CommitmentRemaining : 0;
                context.CommitmentBrokenLastTurn = memory?.LastCommitmentBreak != null &&
                    memory.LastCommitmentBreakDays + World.Config.TurnDays + 1e-6 >= World.Days;
                if (ActorLaborEnabled)
                {
                    var originAccess = FishingEconomy.BuildAccess(World, camp,
                        camp.Tile, camp.Population, World.Days,
                        World.Config.TurnDays, fishingCache);
                    var laborCatalog = ElderActorLaborCompiler.BuildCatalog(World,
                        camp, originAccess, previous: context.PreviousLaborFeedback,
                        scoutDispatchPopulation: meta.ScoutDispatchPopulation);
                    laborCatalogs[id] = laborCatalog;
                    v.LaborCatalog = laborCatalog.Copy();
                    if (v.LaborPrevious == null)
                        v.LaborPrevious = context.PreviousLaborFeedback?.Copy();
                }
                v.Observation = ElderModel9Encoder.Encode(obs, context);
                if (ActorLaborEnabled || EmitV14Observation)
                    v.ObservationV14 = ElderModel9EncoderV14.Encode(World, camp, obs, meta, context,
                        v.LaborCatalog, v.LaborPrevious, v.DtPrevYears, v.DtNextYears);
                step.EncodeMs += clock.Elapsed.TotalMilliseconds; clock.Restart();
                v.PrivilegedView = ElderModel9Privileged.Build(World, camp, prior.TryGetValue(id, out int before) ? before : camp.Population,
                    step.Turn - Replay.StartTurn, privilegedIndex, step.CumulativeEpisodeYears);
                v.Privileged = v.PrivilegedView.Rows[ElderModel9Privileged.Core].Take(ElderModel9Contract.PrivilegedFeatures.Length).ToArray();
                v.PrivilegedSchemaVersion = ElderModel9Contract.PrivilegedSchemaVersion;
                step.PrivilegedMs += clock.Elapsed.TotalMilliseconds;
            }
            foreach (var v in step.Villages)
                if (!observations.ContainsKey(v.Camp) && !v.Terminated)
                {
                    v.IsDormant = true;
                    v.Observation = null;
                    v.ObservationV14 = null;
                }
            step.Villages.Sort((a, b) => a.Camp.CompareTo(b.Camp));
        }

        public static void VerifyReplay(ElderModel9Replay replay, PhaseExecution execution = null)
        {
            var world = SaveCodec.Load((byte[])replay.InitialSnapshot.Clone());
            world.Config.TrainingWithheldTechnologies = replay.WithheldTechnologies;
            world.DemandAllocationCapture = true;
            {
                if (SaveCodec.Fingerprint(world) != replay.InitialFingerprint) throw new InvalidOperationException("Replay initial fingerprint mismatch.");
                var builder = new ElderObservationBuilder { ValueOrderedSites = true }; var compiler = new NativeElderDirectiveCompiler();
                var previous = new Dictionary<int, ElderCompiledDecision>();
                int index = 0;
                foreach (var s in replay.Steps)
                {
                    if (s.DiagnosticSchemaVersion < 0 ||
                        s.DiagnosticSchemaVersion > ElderModel9DiagnosticEnvelope.CurrentSchemaVersion)
                        throw new InvalidOperationException("Replay diagnostic envelope version " + s.DiagnosticSchemaVersion +
                            " is outside the supported schema allowlist {0,1," +
                            ElderModel9DiagnosticEnvelope.CurrentSchemaVersion + "}.");
                    // Mirror the environment exactly: every village is observed (in camp-ID order) before each decision.
                    var observations = new Dictionary<int, ElderObservation>();
                    var witnessMetadata = new Dictionary<int, ElderObservationMetadata>();
                    foreach (var camp in world.Camps.Where(c => c.Population > 0 && CultivationEconomy.EconomyEnabled(world, c)).OrderBy(c => c.Id).ToList())
                    {
                        ElderInstitutionMemorySystem.EnsureInitialized(world, camp);
                        previous.TryGetValue(camp.Id, out var prev);
                        var obs = builder.Build(world, camp.Id, replay.MovementEnabled, out var meta, prev);
                        ElderModel9Observation.FillDemography(world, camp, obs);
                        observations[camp.Id] = obs;
                        witnessMetadata[camp.Id] = meta;
                    }
                    observations = observations.Where(p => s.Directives.ContainsKey(p.Key)).ToDictionary(p => p.Key, p => p.Value);
                    witnessMetadata = witnessMetadata.Where(p => s.Directives.ContainsKey(p.Key)).ToDictionary(p => p.Key, p => p.Value);
                    var background = s.Background.ToDictionary(p => p.Key, p => p.Value.Select(o => o.Copy()).ToList());
                    if (s.ScoutOrderMetadata != null)
                        foreach (var sm in s.ScoutOrderMetadata)
                            if (sm != null && background.TryGetValue(sm.Player, out var pOrders) &&
                                sm.OrderIndex >= 0 && sm.OrderIndex < pOrders.Count && pOrders[sm.OrderIndex] != null)
                            {
                                var targetOrder = pOrders[sm.OrderIndex];
                                targetOrder.HasScoutMetadata = true;
                                targetOrder.ScoutObjective = sm.Objective;
                                targetOrder.ScoutTargetTile = sm.TargetTile;
                                targetOrder.ScoutHomeReturn = sm.HomeReturn;
                            }
                    // Trade lifecycle capture begins during pure preparation, so replay must establish
                    // the environment-owned gate at the same boundary as the live environment.
                    world.EconomicDiagnosticCapture = s.DiagnosticSchemaVersion >= 3;
                    var prepared = s.Directives.Count > 0
                        ? TurnPlanner.PrepareWithElderDirectives(world, background, s.Directives.ToDictionary(p => p.Key, p => p.Value.Copy()),
                            observations, compiler, s.Traces, execution ?? new PhaseExecution())
                        : TurnPlanner.Prepare(world, background, s.Traces, execution ?? new PhaseExecution());
                    var decisionTradeEligibility = prepared.ElderDecisions.Keys.OrderBy(id => id).ToDictionary(id => id,
                        id => world.Camps.FirstOrDefault(c => c.Id == id) is Camp camp && Trade.Eligible(world, camp));
                    foreach (var pair in prepared.ElderDecisions) previous[pair.Key] = pair.Value;
                    var economicOpening = world.EconomicDiagnosticCapture ? EconomicBoundary.Capture(world) : null;
                    var resolver = new TurnResolver(execution ?? new PhaseExecution());
                    var replayRecord = resolver.Resolve(world, prepared);
                    if (s.DiagnosticSchemaVersion >= 3)
                    {
                        var context = s.EconomicDiagnostics.Values.FirstOrDefault();
                        var actualEconomic = ElderEconomicCapture.Build(world, prepared, replayRecord, resolver.LastMetrics, economicOpening,
                            s.TrajectoryId, context?.ForkId, context?.BranchId, context?.ParentTransitionId,
                            s.EconomicDiagnostics.ToDictionary(p => p.Key, p => p.Value.ParentTransitionId));
                        if (!EconomicDiagnosticsEqual(actualEconomic, s.EconomicDiagnostics))
                            throw new InvalidOperationException("Replay economic diagnostics diverged at step " + index +
                                " (" + EconomicDiagnosticsDifference(actualEconomic, s.EconomicDiagnostics) + ").");
                    }
                    if (s.DiagnosticSchemaVersion == 1 && world.Config.ElderRawMaterialsEnabled)
                        throw new InvalidOperationException("Schema-1 replay cannot be used with raw materials enabled; regenerate under schema 2.");
                    if (s.DiagnosticSchemaVersion >= ElderModel9DecisionDiagnostics.CurrentSchemaVersion)
                    {
                        var actual = prepared.ElderDecisions.OrderBy(p => p.Key).ToDictionary(p => p.Key,
                            p => BuildDecisionDiagnostics(p.Key, world.Turn - 1, s.TrajectoryId, p.Value,
                                observations[p.Key], witnessMetadata[p.Key],
                                decisionTradeEligibility.TryGetValue(p.Key, out var tradeWasEligible) && tradeWasEligible));
                        if (!DecisionDiagnosticsEqual(actual, s.DecisionDiagnostics))
                            throw new InvalidOperationException("Replay decision diagnostics diverged at step " + index + ".");
                        if (s.DiagnosticSchemaVersion >= 2)
                        {
                            var raw = BuildRawMaterialDiagnostics(prepared, replayRecord, world.Turn - 1);
                            if (!RawMaterialDiagnosticsEqual(raw, s.RawMaterialDiagnostics))
                                throw new InvalidOperationException("Replay raw-material diagnostics diverged at step " + index + ".");
                        }
                    }
                    if (SaveCodec.Fingerprint(world) != s.PostFingerprint) throw new InvalidOperationException("Replay diverged at step " + index + ".");
                    index++;
                }
            }
        }

        private static bool EconomicDiagnosticsEqual(Dictionary<int, ElderEconomicDiagnostic> a, Dictionary<int, ElderEconomicDiagnostic> b)
        {
            bool Equal(object x, object y)
            {
                if (x == null || y == null) return x == y;
                if (x is System.Collections.IDictionary xd && y is System.Collections.IDictionary yd)
                {
                    if (xd.Count != yd.Count) return false;
                    foreach (var k in xd.Keys) if (!yd.Contains(k) || !Equal(xd[k], yd[k])) return false;
                    return true;
                }
                if (x is System.Collections.IEnumerable xe && y is System.Collections.IEnumerable ye && !(x is string))
                    return xe.Cast<object>().SequenceEqual(ye.Cast<object>(), new EconomicTreeComparer(Equal));
                if (x is ElderEconomicDiagnostic)
                    return typeof(ElderEconomicDiagnostic).GetFields().Where(f => !f.IsStatic).All(f => Equal(f.GetValue(x), f.GetValue(y)));
                return x.Equals(y);
            }
            return Equal(a, b);
        }
        private static string EconomicDiagnosticsDifference(object actual, object expected, string path = "economicDiagnostics")
        {
            if (actual == null || expected == null) return actual == expected ? "unknown" : path + ": null mismatch";
            if (actual is System.Collections.IDictionary ad && expected is System.Collections.IDictionary ed)
            {
                if (ad.Count != ed.Count) return path + ": dictionary count " + ad.Count + " != " + ed.Count;
                foreach (var key in ad.Keys)
                {
                    if (!ed.Contains(key)) return path + ": unexpected key " + key;
                    if (!EconomicDiagnosticsEqualValue(ad[key], ed[key]))
                        return EconomicDiagnosticsDifference(ad[key], ed[key], path + "." + key);
                }
                return path + ": dictionary value mismatch";
            }
            if (actual is ElderEconomicDiagnostic diagnostic && expected is ElderEconomicDiagnostic expectedDiagnostic)
                foreach (var field in typeof(ElderEconomicDiagnostic).GetFields().Where(f => !f.IsStatic))
                    if (!EconomicDiagnosticsEqualValue(field.GetValue(diagnostic), field.GetValue(expectedDiagnostic)))
                        return EconomicDiagnosticsDifference(field.GetValue(diagnostic), field.GetValue(expectedDiagnostic), path + "." + field.Name);
            if (actual is System.Collections.IEnumerable ae && expected is System.Collections.IEnumerable ee && !(actual is string))
            {
                var al = ae.Cast<object>().ToArray(); var el = ee.Cast<object>().ToArray();
                if (al.Length != el.Length) return path + ": sequence count " + al.Length + " != " + el.Length;
                for (int i = 0; i < al.Length; i++) if (!EconomicDiagnosticsEqualValue(al[i], el[i]))
                    return EconomicDiagnosticsDifference(al[i], el[i], path + "[" + i + "]");
            }
            return path + ": " + actual + " != " + expected;
        }
        private static bool EconomicDiagnosticsEqualValue(object x, object y)
        {
            if (x == null || y == null) return x == y;
            if (x is System.Collections.IDictionary xd && y is System.Collections.IDictionary yd)
            {
                if (xd.Count != yd.Count) return false;
                foreach (var key in xd.Keys) if (!yd.Contains(key) || !EconomicDiagnosticsEqualValue(xd[key], yd[key])) return false;
                return true;
            }
            if (x is ElderEconomicDiagnostic dx && y is ElderEconomicDiagnostic dy)
                return typeof(ElderEconomicDiagnostic).GetFields().Where(f => !f.IsStatic)
                    .All(f => EconomicDiagnosticsEqualValue(f.GetValue(dx), f.GetValue(dy)));
            if (x is System.Collections.IEnumerable xe && y is System.Collections.IEnumerable ye && !(x is string))
                return xe.Cast<object>().SequenceEqual(ye.Cast<object>(), new EconomicTreeComparer(EconomicDiagnosticsEqualValue));
            return x.Equals(y);
        }
        private sealed class EconomicTreeComparer : IEqualityComparer<object>
        {
            private readonly Func<object, object, bool> equal;
            public EconomicTreeComparer(Func<object, object, bool> equal) { this.equal = equal; }
            public new bool Equals(object x, object y) => equal(x, y);
            public int GetHashCode(object value) => 0;
        }

        private static bool DecisionDiagnosticsEqual(Dictionary<int, ElderModel9DecisionDiagnostics> a,
            Dictionary<int, ElderModel9DecisionDiagnostics> b)
        {
            if (a == null || b == null || a.Count != b.Count) return false;
            foreach (var pair in a)
            {
                if (!b.TryGetValue(pair.Key, out var x) || x == null) return false;
                var y = pair.Value;
                if (y.SchemaVersion != x.SchemaVersion || y.TrajectoryId != x.TrajectoryId || y.DecisionTurn != x.DecisionTurn || y.CampId != x.CampId)
                    return false;
                if (!HeadValuesEqual(y.Requested, x.Requested) || !HeadValuesEqual(y.Accepted, x.Accepted) || !HeadValuesEqual(y.Realised, x.Realised) ||
                    !HeadMaskEqual(y.RequestedMask, x.RequestedMask) || !HeadMaskEqual(y.AcceptedMask, x.AcceptedMask) ||
                    !HeadMaskEqual(y.RealisedMask, x.RealisedMask) || !HeadMaskEqual(y.ActiveMask, x.ActiveMask)) return false;
            }
            return true;
        }
        private static bool RawMaterialDiagnosticsEqual(Dictionary<string, ElderModel9RawMaterialDiagnostic> a,
            Dictionary<string, ElderModel9RawMaterialDiagnostic> b)
        {
            if (a == null || b == null || a.Count != b.Count) return false;
            foreach (var p in a)
                if (!b.TryGetValue(p.Key, out var x) || x == null || p.Value.SchemaVersion != x.SchemaVersion ||
                    p.Value.CampId != x.CampId || p.Value.Material != x.Material || p.Value.DecisionTurn != x.DecisionTurn ||
                    p.Value.RequestId != x.RequestId || !p.Value.RequestedUnits.Equals(x.RequestedUnits) ||
                    !p.Value.AcceptedUnits.Equals(x.AcceptedUnits) || !p.Value.RealisedUnits.Equals(x.RealisedUnits)) return false;
            return true;
        }

        private static bool HeadValuesEqual(ElderModel9HeadValues a, ElderModel9HeadValues b)
            => a != null && b != null && a.ClothingRoute == b.ClothingRoute && a.ShelterRoute == b.ShelterRoute &&
                a.Movement == b.Movement && a.IntentTile == b.IntentTile && a.Fission == b.Fission && a.Commit == b.Commit &&
                a.TradeShare.Equals(b.TradeShare) && DoubleArrayEqual(a.Strategic, b.Strategic) && DoubleArrayEqual(a.Service, b.Service) &&
                DoubleArrayEqual(a.TradeValue, b.TradeValue) && DoubleArrayEqual(a.TradeGate, b.TradeGate);
        private static bool HeadMaskEqual(ElderModel9HeadMask a, ElderModel9HeadMask b)
            => a != null && b != null && a.ClothingRoute == b.ClothingRoute && a.ShelterRoute == b.ShelterRoute &&
                a.Movement == b.Movement && a.IntentTile == b.IntentTile && a.Fission == b.Fission && a.Commit == b.Commit &&
                a.TradeShare == b.TradeShare && BoolArrayEqual(a.Strategic, b.Strategic) && BoolArrayEqual(a.Service, b.Service) &&
                BoolArrayEqual(a.TradeValue, b.TradeValue) && BoolArrayEqual(a.TradeGate, b.TradeGate);
        private static bool DoubleArrayEqual(double[] a, double[] b) => a != null && b != null && a.SequenceEqual(b);
        private static bool BoolArrayEqual(bool[] a, bool[] b) => a != null && b != null && a.SequenceEqual(b);
    }

    // Specialist share (reporting only; Docs/ElderModel9SpecialistShare.md). The share of a village's residents producing
    // goods rather than food, weighted by realised output, never by role headcount:
    //   SpecialistShare = sum over this turn's ProductionReceipts of the village (Output > 0) of WorkerIntervals * BaseDays / DaysPerYear
    //                     / (residents at the start of the turn * turn years), clamped to [0, 1].
    // Every ProductionReceipt is a goods recipe (craft: tools, pots, cloth, animal fabric woven from animal produce, farm,
    // herding and fishing tools; construction: housing material, fixed and portable housing), whichever role ran it,
    // so a Craftsperson counts when it makes something and a nominal specialist with no receipt counts zero. Food
    // acquisition (gathering, farming, herding, fishing, hunting), herd yields and raw-material extraction
    // (Woodcutter, Stonecutter, ClayMiner: MaterialReceipts) never write a ProductionReceipt and so never count. Trade
    // and amenities join when they write goods receipts. GoodsOutput is the summed receipt Output in each good's native
    // unit (one tool, pot, cloth unit, housing unit, ...); HousingMaterial is an intermediate consumed by Housing
    // assembly and is excluded from GoodsOutput (its labour still counts). Pure read of the committed turn record:
    // O(receipts) per village, no authoritative state, fingerprint or observation change.
    public static class ElderSpecialistShare
    {
        // Process-wide switch for the fingerprint-equivalence check only; reporting never alters the world.
        public static bool Report = true;

        public static double Measure(TurnRecord record, SimulationConfig config, int camp, int residents, double years, out double goodsOutput)
        {
            goodsOutput = 0;
            if (record?.Production == null || residents <= 0 || years <= 0) return 0;
            double labourYears = 0;
            foreach (var receipt in record.Production)
            {
                if (receipt == null || receipt.Camp != camp || !(receipt.Output > 0)) continue;
                labourYears += Math.Max(0, receipt.WorkerIntervals) * config.BaseDays / config.DaysPerYear;
                if (receipt.Good != CraftGood.HousingMaterial) goodsOutput += receipt.Output;
            }
            double share = labourYears / (residents * years);
            return ElderRLContract.Finite(share) ? Math.Max(0, Math.Min(1, share)) : 0;
        }
    }

    // Minimal little-endian NPY (format 1.0) writer for teacher-data shards.
    public static class NpyWriter
    {
        public static void Write(string path, float[] data, params int[] shape) => Write(path, "<f4", shape, w => { foreach (var v in data) w.Write(v); });
        public static void Write(string path, int[] data, params int[] shape) => Write(path, "<i4", shape, w => { foreach (var v in data) w.Write(v); });
        public static void Write(string path, bool[] data, params int[] shape) => Write(path, "|u1", shape, w => { foreach (var v in data) w.Write((byte)(v ? 1 : 0)); });
        public static void Write(string path, double[] data, params int[] shape) => Write(path, "<f8", shape, w => { foreach (var v in data) w.Write(v); });

        private static void Write(string path, string descr, int[] shape, Action<BinaryWriter> body)
        {
            string dims = shape.Length == 1 ? shape[0] + "," : string.Join(", ", shape);
            string header = "{'descr': '" + descr + "', 'fortran_order': False, 'shape': (" + dims + "), }";
            int total = 10 + header.Length + 1;
            int pad = (64 - total % 64) % 64;
            header = header + new string(' ', pad) + "\n";
            using (var stream = File.Create(path))
            using (var w = new BinaryWriter(stream))
            {
                w.Write(new byte[] { 0x93, (byte)'N', (byte)'U', (byte)'M', (byte)'P', (byte)'Y', 1, 0 });
                w.Write((ushort)header.Length);
                w.Write(Encoding.ASCII.GetBytes(header));
                body(w);
            }
        }
    }
}
