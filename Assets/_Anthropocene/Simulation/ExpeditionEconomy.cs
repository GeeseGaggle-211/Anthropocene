using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
#pragma warning disable SYSLIB0050 // OptionalField supports DataContractSerializer legacy saves, not BinaryFormatter.

namespace Anthropocene.Simulation
{
    public enum InformationNeedKind
    {
        MaterialSearch,
        PastureSearch,
        WaterSearch,
        SettlementSiteSearch,
        ContactRouteSearch
    }

    public enum ExpeditionMode
    {
        Off,
        Automatic,
        Target
    }

    public enum ScoutObjective
    {
        None,
        MaterialSearch,
        PastureSearch,
        WaterSearch,
        SettlementSiteSearch,
        ContactRouteSearch
    }

    [Serializable]
    public sealed class ExpeditionSettings
    {
        public int ProspectRadius = 1;
        public double SurveyMemoryYears = 100;
        public int MaxSurveyEntriesPerSociety = 256;
        public int BaseExpeditionRange = 4;
        public int PotteryRangeBonus = 2;
        public int HardMaxRange = 8;
        public double TravelDaysPerHex = 4;
        public double RuggednessTravelScale = 0.5;
        public double TripCycleDays = 91.25;
        public double BaseHaulPerWorkerYear = 8.0;
        public double LossPerExtraHex = 0.08;
        public double MaxTransitLoss = 0.60;
        public double PotteryCarryBonus = 0.50;
        public double PotsPerResident = 0.10;
        public double ExtraProvisionFoodPerWorkerYear = 0.15;
        public double MaxExpeditionCrewFraction = 0.25;
        public double ExpeditionHazardRatePerYear = 0.0;
        public double ScoutUrgencyThreshold = 0.25;

        internal static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        public void Validate()
        {
            if (ProspectRadius < 0 || ProspectRadius > 4
                || !Finite(SurveyMemoryYears) || SurveyMemoryYears <= 0
                || MaxSurveyEntriesPerSociety <= 0
                || BaseExpeditionRange < 2 || BaseExpeditionRange > HardMaxRange
                || PotteryRangeBonus < 0 || PotteryRangeBonus > 16
                || HardMaxRange < BaseExpeditionRange || HardMaxRange > 16
                || !Finite(TravelDaysPerHex) || TravelDaysPerHex <= 0
                || !Finite(RuggednessTravelScale) || RuggednessTravelScale < 0
                || !Finite(TripCycleDays) || TripCycleDays <= 0
                || !Finite(BaseHaulPerWorkerYear) || BaseHaulPerWorkerYear <= 0
                || !Finite(LossPerExtraHex) || LossPerExtraHex < 0 || LossPerExtraHex > 1
                || !Finite(MaxTransitLoss) || MaxTransitLoss < 0 || MaxTransitLoss >= 1
                || !Finite(PotteryCarryBonus) || PotteryCarryBonus < 0
                || !Finite(PotsPerResident) || PotsPerResident <= 0
                || !Finite(ExtraProvisionFoodPerWorkerYear) || ExtraProvisionFoodPerWorkerYear < 0
                || !Finite(MaxExpeditionCrewFraction) || MaxExpeditionCrewFraction <= 0 || MaxExpeditionCrewFraction > 0.5
                || !Finite(ExpeditionHazardRatePerYear) || ExpeditionHazardRatePerYear < 0 || ExpeditionHazardRatePerYear >= 1
                || !Finite(ScoutUrgencyThreshold) || ScoutUrgencyThreshold < 0 || ScoutUrgencyThreshold > 1)
                throw new InvalidOperationException("Invalid expedition settings.");
        }
    }

    [Serializable]
    public sealed class InformationNeed
    {
        public InformationNeedKind Kind;
        public MaterialId Material;
        public double Urgency;
        public double Severity;
        public string Reason;
        [System.Runtime.Serialization.OptionalField] public int TargetHintTile = -1;

        [System.Runtime.Serialization.OnDeserializing]
        private void OnDeserializing(System.Runtime.Serialization.StreamingContext context)
        {
            TargetHintTile = -1;
        }

        public InformationNeed Copy() => (InformationNeed)MemberwiseClone();
    }

    [Serializable]
    public sealed class TileSurveySnapshot
    {
        public int Tile;
        public double SurveyedDays;
        public FreshwaterSource FreshwaterSource;
        public int FreshwaterBand;
        public int PastureForageBand;
        public string WildHerdSpecies;
        public int WildHerdBand;
        public int SiteSupportBand;
        public bool HasObservedClaim;

        public TileSurveySnapshot Copy() => (TileSurveySnapshot)MemberwiseClone();
    }

    [Serializable]
    public sealed class ExpeditionPolicy
    {
        public ExpeditionMode Mode = ExpeditionMode.Automatic;
        [System.Runtime.Serialization.OptionalField] public int TargetTile = -1;
        [System.Runtime.Serialization.OptionalField] public MaterialId TargetMaterial;
        [System.Runtime.Serialization.OptionalField] public int MaxCrewPercent = 25;
        [System.Runtime.Serialization.OptionalField] public bool AllowScouting = true;

        [System.Runtime.Serialization.OnDeserializing]
        private void OnDeserializing(System.Runtime.Serialization.StreamingContext context)
        {
            TargetTile = -1;
            MaxCrewPercent = 25;
            AllowScouting = true;
        }

        public ExpeditionPolicy Copy() => (ExpeditionPolicy)MemberwiseClone();

        public bool Valid =>
            Enum.IsDefined(typeof(ExpeditionMode), Mode)
            && MaxCrewPercent >= 0 && MaxCrewPercent <= 100
            && (Mode == ExpeditionMode.Target
                ? TargetTile >= 0 && ExpeditionEconomy.IsExpeditionMaterial(TargetMaterial)
                : TargetTile == -1 && TargetMaterial == MaterialId.None);

        public string Stamp => Mode + ":" + TargetTile + ":" + (int)TargetMaterial + ":" + MaxCrewPercent + ":" + AllowScouting;
    }

    [Serializable]
    public sealed class ExpeditionSite
    {
        public string Source;
        public int Tile;
        public MaterialId Material;
        public int Distance;
        public int ObservedBand;
        public double SurveyedDays;

        public ExpeditionSite Copy() => (ExpeditionSite)MemberwiseClone();
    }

    [Serializable]
    public sealed class DiscoveredMaterialObservation
    {
        public string Source;
        public int Tile;
        public MaterialId Material;
        public double DiscoveredDays;
        public double SurveyedDays;
        public int ObservedBand;

        public DiscoveredMaterialObservation Copy() => (DiscoveredMaterialObservation)MemberwiseClone();
    }

    [Serializable]
    public sealed class ExpeditionReport
    {
        public int Camp;
        public string Source;
        public int Tile;
        public MaterialId Material;
        public int Distance;
        public double EffectiveDistance;
        public int Crew;
        public string Status;
        public string Reason;
        public double RequestedGross;
        public double RealizedGross;
        public double Delivered;
        public double TransitLoss;
        public double ProvisionFood;
        public double RefundedFood;
        public double WorkFraction;
        public double HazardMortalityAdded;

        public ExpeditionReport Copy() => (ExpeditionReport)MemberwiseClone();
    }

#pragma warning disable CS0649
    internal sealed class ExpeditionPlan
    {
        internal int Camp, Home, Tile, Distance, Crew;
        internal string SourceId;
        internal MaterialId Material;
        internal double EffectiveDistance, WorkFraction, AwayFraction, LossRate;
        internal double RequestedGross, PlannedDelivered, ProvisionFood, Years, PotteryCoverage;
        internal double[] PaymentParts = new double[3];
        internal string Status;
    }
#pragma warning restore CS0649

    public static class ExpeditionEconomy
    {
        public static bool Enabled(WorldState w) => w?.Config?.Expeditions != null;

        public static bool IsExpeditionMaterial(MaterialId material)
            => material == MaterialId.Stone || material == MaterialId.Clay || material == MaterialId.Wood;

        public static ExpeditionPolicy Policy(Camp c) => c?.ExpeditionPolicy ?? new ExpeditionPolicy();

        public static ExpeditionPolicy Policy(WorldState w, Camp c)
        {
            if (c?.ExpeditionPolicy != null) return c.ExpeditionPolicy;
            var policy = new ExpeditionPolicy();
            if (Enabled(w)) policy.MaxCrewPercent = Math.Min(policy.MaxCrewPercent, MaxCrewPercent(w));
            return policy;
        }

        internal static ExpeditionPolicy SanitizePolicy(ExpeditionPolicy policy, bool enabled, int maxCrewPercent, ExpeditionSite[] legalSites)
        {
            if (!enabled || policy == null) return null;
            var clean = policy.Copy();
            if (!Enum.IsDefined(typeof(ExpeditionMode), clean.Mode))
            {
                clean.Mode = ExpeditionMode.Automatic;
                clean.TargetTile = -1;
                clean.TargetMaterial = MaterialId.None;
            }
            int crewCap = Math.Max(0, Math.Min(100, maxCrewPercent));
            clean.MaxCrewPercent = Math.Max(0, Math.Min(clean.MaxCrewPercent, crewCap));
            if (clean.Mode == ExpeditionMode.Target)
            {
                bool legal = clean.TargetTile >= 0
                    && IsExpeditionMaterial(clean.TargetMaterial)
                    && legalSites != null
                    && legalSites.Any(s => s != null && s.Tile == clean.TargetTile && s.Material == clean.TargetMaterial);
                if (!legal)
                {
                    clean.Mode = ExpeditionMode.Automatic;
                    clean.TargetTile = -1;
                    clean.TargetMaterial = MaterialId.None;
                }
            }
            else
            {
                clean.TargetTile = -1;
                clean.TargetMaterial = MaterialId.None;
            }
            return clean;
        }

        public static int MaxCrewPercent(WorldState w)
            => w?.Config?.Expeditions == null
                ? 0
                : (int)Math.Floor(w.Config.Expeditions.MaxExpeditionCrewFraction * 100.0 + 1e-9);

        public static MaterialId ResolveMaterial(MaterialKnowledge knowledge)
        {
            if (knowledge == null) return 0;
            if (knowledge.Material != 0) return knowledge.Material;
            if (string.IsNullOrEmpty(knowledge.Source)) return 0;
            int colon = knowledge.Source.LastIndexOf(':');
            if (colon >= 0 && colon + 1 < knowledge.Source.Length
                && ushort.TryParse(knowledge.Source.Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort raw)
                && Enum.IsDefined(typeof(MaterialId), raw))
                return (MaterialId)raw;
            return 0;
        }

        internal static double PotteryCoverage(WorldState w, Camp c)
        {
            var cfg = w?.Config?.Expeditions;
            if (cfg == null || c == null || !c.People.HasTech(NeolithicTech.Pottery)) return 0;
            int residents = Math.Max(1, c.Population);
            double target = residents * cfg.PotsPerResident;
            if (target <= 1e-9) return 0;
            return Numbers.Clamp(c.Inventory.Pots / target, 0, 1);
        }

        internal static double EnduranceMultiplier(WorldState w, Camp c)
        {
            var cfg = w?.Config?.Expeditions;
            if (cfg == null || c == null) return 1.0;
            return 1.0 + cfg.PotteryCarryBonus * PotteryCoverage(w, c);
        }

        internal static int EffectiveRange(WorldState w, Camp c)
        {
            var cfg = w?.Config?.Expeditions;
            if (cfg == null || c == null) return 0;
            double rawBonus = Math.Floor(Math.Max(0, cfg.PotteryRangeBonus) * PotteryCoverage(w, c) + 1e-9);
            long bonus = rawBonus >= cfg.HardMaxRange ? cfg.HardMaxRange : Math.Max(0L, (long)rawBonus);
            long range = (long)cfg.BaseExpeditionRange + bonus;
            return (int)Math.Min(cfg.HardMaxRange, Math.Max(cfg.BaseExpeditionRange, range));
        }

        public static ExpeditionSite[] KnownSites(WorldState w, Camp c, PlanningIndex index = null)
            => LegalSites(w, c, index);

        public static ExpeditionSite[] LegalSites(WorldState w, Camp c, PlanningIndex index = null)
        {
            if (!Enabled(w) || c == null || c.Population <= 0 || w.MaterialKnowledge == null || w.MaterialKnowledge.Count == 0)
                return Array.Empty<ExpeditionSite>();
            var knownEntries = MaterialAccessIndex.For(w).KnownBySociety(c.SocietyId);
            if (knownEntries.Count == 0) return Array.Empty<ExpeditionSite>();
            int maxRange = EffectiveRange(w, c);
            if (maxRange < 2) return Array.Empty<ExpeditionSite>();

            var visible = index != null ? index.VisibleCached(c.Player) : Knowledge.Visible(w, c.Player);
            var explored = c.People?.Memory?.Explored;
            bool IsKnown(int tile) => visible.Contains(tile) || (explored != null && explored.Contains(tile));
            bool CanTraverse(int tile) => IsKnown(tile) && w.CanEnter(tile, true, c);

            var distances = new Dictionary<int, int> { { c.Tile, 0 } };
            var queue = new Queue<int>();
            queue.Enqueue(c.Tile);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                int nextDist = distances[current] + 1;
                if (nextDist > maxRange) continue;
                foreach (int neighbor in w.Map.Neighbors(current))
                {
                    if (!distances.ContainsKey(neighbor) && CanTraverse(neighbor))
                    {
                        distances[neighbor] = nextDist;
                        queue.Enqueue(neighbor);
                    }
                }
            }

            var bestByTileMaterial = new Dictionary<(int Tile, MaterialId Material), ExpeditionSite>();
            for (int i = 0; i < knownEntries.Count; i++)
            {
                var k = knownEntries[i];
                if (k == null || k.Society != c.SocietyId) continue;
                var mat = ResolveMaterial(k);
                if (!IsExpeditionMaterial(mat)) continue;
                if (!distances.TryGetValue(k.Tile, out int dist) || dist < 2 || dist > maxRange) continue;
                var key = (k.Tile, mat);
                var candidate = new ExpeditionSite
                {
                    Source = k.Source,
                    Tile = k.Tile,
                    Material = mat,
                    Distance = dist,
                    ObservedBand = k.ObservedBand,
                    SurveyedDays = k.SurveyedDays
                };
                if (!bestByTileMaterial.TryGetValue(key, out var existing)
                    || candidate.SurveyedDays > existing.SurveyedDays
                    || (candidate.SurveyedDays == existing.SurveyedDays && candidate.ObservedBand > existing.ObservedBand)
                    || (candidate.SurveyedDays == existing.SurveyedDays && candidate.ObservedBand == existing.ObservedBand
                        && string.Compare(candidate.Source, existing.Source, StringComparison.Ordinal) < 0))
                {
                    bestByTileMaterial[key] = candidate;
                }
            }

            return bestByTileMaterial.Values
                .OrderBy(s => s.Tile)
                .ThenBy(s => (int)s.Material)
                .ThenBy(s => s.Source, StringComparer.Ordinal)
                .ToArray();
        }

        // Pure, owner-known Elder information need builder shared by DemandControl.Plan
        // (alloc != null) and SettlementObservation (alloc == null). Never reads unseen tiles,
        // unseen deposits, unseen herds, or foreign private state.
        internal static InformationNeed[] ObserveInformationNeeds(WorldState w, Camp c, PlanningIndex index = null)
            => ComputeInformationNeeds(w, c, null, null, index);

        internal static InformationNeed[] ComputeInformationNeeds(WorldState w, Camp c,
            DemandController.Allocation alloc, CampProductionDemand d, PlanningIndex index = null)
        {
            if (!Enabled(w) || c == null || c.Population <= 0) return Array.Empty<InformationNeed>();
            var cfg = w.Config;
            var expCfg = cfg.Expeditions;
            var needs = new List<InformationNeed>(7);
            var ownedHerds = w.Herds == null
                ? Array.Empty<Herd>()
                : w.Herds.Where(h => h != null && h.DomesticCamp == c.Id && h.Animals > 0).ToArray();
            var society = c.People;
            var surveyMemory = society?.SurveyMemory;
            double maxSurveyAgeDays = expCfg.SurveyMemoryYears * cfg.DaysPerYear + 1e-8;

            // 1. MaterialSearch (Stone | Clay | Wood)
            if (CultivationEconomy.EconomyEnabled(w, c))
            {
                double accStone, accClay, accWood;
                if (alloc != null)
                {
                    accStone = Math.Max(0, alloc.AccessibleStone);
                    accClay = Math.Max(0, alloc.AccessibleClay);
                    accWood = Math.Max(0, alloc.AccessibleWood);
                }
                else
                {
                    var local = MaterialEconomy.KnownSources(w, c, w.Days);
                    accStone = 0; accClay = 0; accWood = 0;
                    for (int i = 0; i < local.Length; i++)
                    {
                        var src = local[i];
                        if (src.Material == MaterialId.Stone) accStone += Math.Max(0, src.Available);
                        else if (src.Material == MaterialId.Clay) accClay += Math.Max(0, src.Available);
                        else if (src.Material == MaterialId.Wood) accWood += Math.Max(0, src.Available);
                    }
                }

                var recipes = NeolithicProduction.Recipes(cfg);
                bool recipeStone = false, recipeClay = false, recipeWood = false, recipeConstruction = false;
                for (int i = 0; i < recipes.Length; i++)
                {
                    var r = recipes[i];
                    if (!NeolithicProduction.RecipeAvailable(w, c, r)) continue;
                    if (r.SpecialistOnly && !society.HasTech(r.Track)) continue;
                    if (r.Stone > 0) recipeStone = true;
                    if (r.Clay > 0) recipeClay = true;
                    if (r.Wood > 0) recipeWood = true;
                    if (r.ConstructionMaterial > 0) recipeConstruction = true;
                }

                double reqStone = 0, reqClay = 0, reqWood = 0, reqConstruction = 0;
                bool blockStone = false, blockClay = false, blockWood = false;
                bool highClassStone = false, highClassClay = false, highClassWood = false;

                if (alloc != null)
                {
                    double toolOutputsTotal = 0;
                    bool toolBlockedByMaterial = false;
                    bool toolHighClass = false;
                    bool constructionBlockedByMaterial = false;
                    bool constructionHighClass = false;

                    foreach (var q in alloc.Requests)
                    {
                        if (q == null || q.Bundle == null || !(q.Units > 1e-6)) continue;
                        if (q.Class != DemandController.ServiceClass.Protected
                            && q.Class != DemandController.ServiceClass.Continuity
                            && q.Class != DemandController.ServiceClass.Recovery)
                            continue;
                        bool highClass = q.Class == DemandController.ServiceClass.Protected
                            || q.Class == DemandController.ServiceClass.Continuity;
                        bool matShort = q.Unmet == "material shortage" && q.Granted + 1e-6 < q.Units;
                        double u = q.Units;
                        if (q.Bundle.Stone > 0)
                        {
                            reqStone += q.Bundle.Stone * u;
                            if (matShort) blockStone = true;
                            if (highClass) highClassStone = true;
                        }
                        if (q.Bundle.Clay > 0)
                        {
                            reqClay += q.Bundle.Clay * u;
                            if (matShort) blockClay = true;
                            if (highClass) highClassClay = true;
                        }
                        if (q.Bundle.Wood > 0)
                        {
                            reqWood += q.Bundle.Wood * u;
                            if (matShort) blockWood = true;
                            if (highClass) highClassWood = true;
                        }
                        if (q.Bundle.Construction > 0)
                        {
                            reqConstruction += q.Bundle.Construction * u;
                            if (matShort) constructionBlockedByMaterial = true;
                            if (highClass) constructionHighClass = true;
                        }
                        if (q.Bundle.ToolOutputs > 0)
                        {
                            toolOutputsTotal += q.Bundle.ToolOutputs * u;
                            if (matShort) toolBlockedByMaterial = true;
                            if (highClass) toolHighClass = true;
                        }
                    }

                    // Toolmaking consumes Stone (HandTools / Tools) and optionally Wood (Tools)
                    double toolCoverage = c.Inventory.HandTools + c.Inventory.Tools * ToolCoverageBudget.OutputsPerTool;
                    double toolShortfall = Math.Max(0, toolOutputsTotal - toolCoverage);
                    if (toolShortfall > 1e-6)
                    {
                        double stoneForTools = toolShortfall / ToolCoverageBudget.OutputsPerHandTool * cfg.Neolithic.StonePerHandTool;
                        reqStone += stoneForTools;
                        if (toolHighClass) highClassStone = true;
                        if (toolBlockedByMaterial && c.Inventory.Stone + accStone < reqStone - 1e-6) blockStone = true;
                    }

                    // Construction material is substitutable between Clay and Wood
                    if (reqConstruction > 1e-6)
                    {
                        double freeClay = Math.Max(0, c.Inventory.Clay + accClay - reqClay);
                        double freeWood = Math.Max(0, c.Inventory.Wood + accWood - reqWood);
                        if (reqConstruction > freeClay + freeWood + 1e-6 || constructionBlockedByMaterial)
                        {
                            double missingConst = Math.Max(0, reqConstruction - (freeClay + freeWood));
                            bool clayLacking = accClay <= 1e-9 || freeClay < reqConstruction - 1e-6;
                            bool woodLacking = accWood <= 1e-9 || freeWood < reqConstruction - 1e-6;
                            if (clayLacking)
                            {
                                reqClay += Math.Max(missingConst, constructionBlockedByMaterial ? reqConstruction : 0);
                                if (constructionBlockedByMaterial && accClay <= 1e-9) blockClay = true;
                                if (constructionHighClass) highClassClay = true;
                            }
                            if (woodLacking)
                            {
                                reqWood += Math.Max(missingConst, constructionBlockedByMaterial ? reqConstruction : 0);
                                if (constructionBlockedByMaterial && accWood <= 1e-9) blockWood = true;
                                if (constructionHighClass) highClassWood = true;
                            }
                        }
                    }
                }
                else
                {
                    // Lightweight owner-local recipe upkeep estimate for observation path
                    double popScale = Math.Max(1.0, c.Population * 0.10);
                    if (recipeStone)
                    {
                        reqStone = Math.Max(1.0, popScale * cfg.Neolithic.StonePerHandTool);
                        highClassStone = c.Inventory.Stone + accStone < reqStone;
                    }
                    if (recipeClay)
                    {
                        double potGap = Math.Max(0, c.Population * expCfg.PotsPerResident - c.Inventory.Pots);
                        reqClay = Math.Max(1.0, (potGap + 0.5) * cfg.Neolithic.ClayPerPot);
                        highClassClay = c.Inventory.Clay + accClay < reqClay;
                    }
                    if (recipeWood)
                    {
                        reqWood = Math.Max(1.0, popScale * Math.Max(1.0, cfg.Neolithic.WoodPerFarmTool));
                        highClassWood = c.Inventory.Wood + accWood < reqWood;
                    }
                    if (recipeConstruction)
                    {
                        double constNeed = Math.Max(1.0, popScale * cfg.Neolithic.HousingMaterialUnitsPerHousing);
                        double freeClay = Math.Max(0, c.Inventory.Clay + accClay - reqClay);
                        double freeWood = Math.Max(0, c.Inventory.Wood + accWood - reqWood);
                        if (constNeed > freeClay + freeWood + 1e-6)
                        {
                            double shortConst = constNeed - (freeClay + freeWood);
                            if (accClay <= 1e-9) reqClay += shortConst;
                            if (accWood <= 1e-9) reqWood += shortConst;
                            if (accClay > 1e-9 && accWood > 1e-9)
                            {
                                reqClay += shortConst * 0.5;
                                reqWood += shortConst * 0.5;
                            }
                        }
                    }
                }

                var knownEntries = MaterialAccessIndex.For(w).KnownBySociety(c.SocietyId);
                void EvaluateMaterial(MaterialId mat, double inv, double acc, double req, bool blocked, bool highClass, bool activeRecipe)
                {
                    double avail = Math.Max(0, inv) + Math.Max(0, acc);
                    bool capped = blocked || (req > avail + 1e-6);
                    bool zeroLocal = acc <= 1e-9 && (req > 1e-6 || (activeRecipe && inv < Math.Max(2.0, req)));
                    if (!capped && !zeroLocal) return;

                    double shortfall = Math.Max(0, req - avail);
                    double severity = req > 1e-6 ? Numbers.Clamp(shortfall / req, 0, 1) : 0.40;
                    if (acc <= 1e-9 && severity < 0.35) severity = 0.35;
                    double urgency = capped
                        ? (highClass ? 0.55 + 0.45 * severity : 0.40 + 0.45 * severity)
                        : 0.28 + 0.32 * severity;
                    urgency = Numbers.Clamp(urgency, 0.10, 1.0);

                    int hintTile = -1;
                    int bestDist = int.MaxValue;
                    for (int i = 0; i < knownEntries.Count; i++)
                    {
                        var k = knownEntries[i];
                        if (k == null || k.Society != c.SocietyId || k.ObservedBand <= 0) continue;
                        if (ResolveMaterial(k) != mat) continue;
                        int dist = w.Map.Distance(c.Tile, k.Tile);
                        if (dist < 2) continue;
                        if (dist < bestDist || (dist == bestDist && k.Tile < hintTile))
                        {
                            bestDist = dist;
                            hintTile = k.Tile;
                        }
                    }

                    string reason = capped && acc <= 1e-9
                        ? "No local accessible " + mat + " and inventory insufficient for active demand"
                        : capped
                            ? "Insufficient local " + mat + " for active Protected/Continuity/Recovery demand"
                            : "Zero local accessible " + mat + " for active recipes";
                    needs.Add(new InformationNeed
                    {
                        Kind = InformationNeedKind.MaterialSearch,
                        Material = mat,
                        Urgency = urgency,
                        Severity = severity,
                        Reason = reason,
                        TargetHintTile = hintTile
                    });
                }

                EvaluateMaterial(MaterialId.Stone, c.Inventory.Stone, accStone, reqStone, blockStone, highClassStone, recipeStone);
                EvaluateMaterial(MaterialId.Clay, c.Inventory.Clay, accClay, reqClay, blockClay, highClassClay, recipeClay);
                EvaluateMaterial(MaterialId.Wood, c.Inventory.Wood, accWood, reqWood, blockWood, highClassWood, recipeWood);
            }

            // 2. PastureSearch
            if (ownedHerds.Length > 0 || (alloc != null && alloc.HCurrent > 0))
            {
                bool overSustainable = alloc != null && alloc.HCurrent > alloc.HSustainable + 1e-6 && alloc.HCurrent > 0;
                double minFoodNutrition = 1.0;
                bool hasNutrition = false;
                for (int i = 0; i < ownedHerds.Length; i++)
                {
                    if (!ownedHerds[i].NutritionInitialized) continue;
                    hasNutrition = true;
                    if (ownedHerds[i].LastFoodNutrition < minFoodNutrition) minFoodNutrition = ownedHerds[i].LastFoodNutrition;
                }
                bool poorNutrition = hasNutrition && minFoodNutrition < 0.95;

                double homeBestForage = 0;
                double homeTotalForage = 0;
                foreach (int t in w.Map.Radius(c.Tile, 1))
                {
                    if (!w.Tiles[t].TraversableLand) continue;
                    var eco = index != null ? index.Ecology(t) : LazyEcology.ProjectEcology(w, t, w.Days);
                    double forage = Math.Max(0, eco.PotentialFood - eco.Food);
                    homeTotalForage += forage;
                    if (forage > homeBestForage) homeBestForage = forage;
                }

                if (alloc == null && !overSustainable && !poorNutrition && ownedHerds.Length > 0)
                {
                    double herdDemand = 0;
                    for (int i = 0; i < ownedHerds.Length; i++)
                    {
                        var h = ownedHerds[i];
                        var sp = cfg.GetSpecies(h.Species);
                        herdDemand += h.Animals * sp.FoodConsumption * cfg.GenerationIntervals
                            * SubsistenceTechnology.ForageMultiplier(w, c, h.Species);
                    }
                    if (herdDemand > homeTotalForage * 0.95 + 1e-6) overSustainable = true;
                }

                if (overSustainable || poorNutrition)
                {
                    bool hasBetterKnownPasture = false;
                    if (c.PastureRuntime != null && c.PastureRuntime.ForageLimit > 0)
                        hasBetterKnownPasture = true;
                    if (!hasBetterKnownPasture && w.PastureAgreements != null)
                    {
                        for (int i = 0; i < w.PastureAgreements.Count; i++)
                        {
                            var a = w.PastureAgreements[i];
                            if (a != null && a.Visitor == c.Id && a.EndDays > w.Days && a.UsedForage < a.ForageAllowance - 1e-6)
                            {
                                hasBetterKnownPasture = true;
                                break;
                            }
                        }
                    }

                    int pastureRange = Math.Max(2, cfg.Pastures?.MaximumDistance ?? 4);
                    if (!hasBetterKnownPasture)
                    {
                        var visible = index != null ? index.VisibleCached(c.Player) : Knowledge.Visible(w, c.Player);
                        var foreignClaimed = new HashSet<int>();
                        if (w.SubsistenceClaims != null)
                        {
                            for (int i = 0; i < w.SubsistenceClaims.Count; i++)
                            {
                                var cl = w.SubsistenceClaims[i];
                                if (cl != null && cl.Resource == SubsistenceResource.Pasture && cl.Camp != c.Id && cl.Percent >= 90 && visible.Contains(cl.Tile))
                                    foreignClaimed.Add(cl.Tile);
                            }
                        }
                        foreach (int t in visible)
                        {
                            int dist = w.Map.Distance(c.Tile, t);
                            if (dist < 2 || dist > pastureRange || !w.Tiles[t].TraversableLand || foreignClaimed.Contains(t)) continue;
                            var eco = index != null ? index.Ecology(t) : LazyEcology.ProjectEcology(w, t, w.Days);
                            double forage = Math.Max(0, eco.PotentialFood - eco.Food);
                            if (forage > Math.Max(25.0, homeBestForage * 1.20))
                            {
                                hasBetterKnownPasture = true;
                                break;
                            }
                        }
                    }

                    if (!hasBetterKnownPasture && surveyMemory != null && surveyMemory.Count > 0)
                    {
                        int homeBand = Knowledge.Band(homeBestForage, 100.0, cfg);
                        for (int i = 0; i < surveyMemory.Count; i++)
                        {
                            var snap = surveyMemory[i];
                            if (snap == null || snap.HasObservedClaim) continue;
                            if (w.Days - snap.SurveyedDays > maxSurveyAgeDays) continue;
                            int dist = w.Map.Distance(c.Tile, snap.Tile);
                            if (dist < 2 || dist > pastureRange) continue;
                            if (snap.PastureForageBand >= 3 && (snap.PastureForageBand > homeBand || snap.PastureForageBand >= 4))
                            {
                                hasBetterKnownPasture = true;
                                break;
                            }
                        }
                    }

                    if (!hasBetterKnownPasture)
                    {
                        double excessFrac = alloc != null && alloc.HCurrent > 0 && alloc.HCurrent > alloc.HSustainable
                            ? Numbers.Clamp((alloc.HCurrent - alloc.HSustainable) / alloc.HCurrent, 0, 1)
                            : 0;
                        double nutrDeficit = poorNutrition ? Numbers.Clamp((0.95 - minFoodNutrition) / 0.95, 0, 1) : 0;
                        double severity = Math.Max(excessFrac, nutrDeficit);
                        if (severity < 0.25) severity = 0.25;
                        double urgency = Numbers.Clamp(0.25 + 0.75 * severity, 0.25, 1.0);
                        needs.Add(new InformationNeed
                        {
                            Kind = InformationNeedKind.PastureSearch,
                            Material = MaterialId.None,
                            Urgency = urgency,
                            Severity = severity,
                            Reason = "Managed herds exceed sustainable home forage with no better known pasture",
                            TargetHintTile = -1
                        });
                    }
                }
            }

            // 3. WaterSearch
            {
                double drinkDeficit = c.WaterNeedsMetRatio < 0.95 ? Numbers.Clamp(1.0 - c.WaterNeedsMetRatio, 0, 1) : 0;
                if (FreshwaterAccess.Available(w, c.Tile, index) <= 1e-6)
                    drinkDeficit = Math.Max(drinkDeficit, 0.75);

                double herdWaterDeficit = 0;
                for (int i = 0; i < ownedHerds.Length; i++)
                {
                    if (!ownedHerds[i].NutritionInitialized) continue;
                    if (ownedHerds[i].LastWaterNutrition < 0.95)
                        herdWaterDeficit = Math.Max(herdWaterDeficit, Numbers.Clamp(1.0 - ownedHerds[i].LastWaterNutrition, 0, 1));
                }

                double sanitationDeficit = CivicGovernance.SanitationEnabled(cfg)
                    && (c.SanitationCapital > 1e-6 || c.UseActiveSanitationCapital)
                    && c.SanitationWaterRatio < 0.95
                    ? Numbers.Clamp(1.0 - c.SanitationWaterRatio, 0, 1)
                    : 0;

                double irrigationDeficit = 0;
                if (IrrigationEconomy.Enabled(w))
                {
                    var lastReceipts = w.History != null && w.History.Count > 0 ? w.History[w.History.Count - 1]?.IrrigationWater : null;
                    if (lastReceipts != null)
                    {
                        for (int i = 0; i < lastReceipts.Count; i++)
                        {
                            var rec = lastReceipts[i];
                            if (rec != null && rec.Operator == c.Id && rec.SupplyFraction < 0.95)
                                irrigationDeficit = Math.Max(irrigationDeficit, Numbers.Clamp(1.0 - rec.SupplyFraction, 0, 1));
                        }
                    }
                    if (w.IrrigatedFields != null)
                    {
                        for (int i = 0; i < w.IrrigatedFields.Count; i++)
                        {
                            var field = w.IrrigatedFields[i];
                            if (field != null && field.Operator == c.Id && field.Area > 1e-6 && field.LastUpdatedDays > 0 && field.WaterService < 0.95)
                                irrigationDeficit = Math.Max(irrigationDeficit, Numbers.Clamp(1.0 - field.WaterService, 0, 1));
                        }
                    }
                }

                double maxWaterDeficit = Math.Max(Math.Max(drinkDeficit, herdWaterDeficit), Math.Max(sanitationDeficit, irrigationDeficit));
                if (maxWaterDeficit > 1e-6)
                {
                    double urgency = Numbers.Clamp(
                        Math.Max(drinkDeficit > 0 ? 0.40 + 0.60 * drinkDeficit : 0, 0.25 + 0.70 * maxWaterDeficit),
                        0.20, 1.0);
                    string waterCause = drinkDeficit >= herdWaterDeficit && drinkDeficit >= sanitationDeficit && drinkDeficit >= irrigationDeficit
                        ? "Drinking water below target"
                        : herdWaterDeficit >= sanitationDeficit && herdWaterDeficit >= irrigationDeficit
                            ? "Managed herd water below target"
                            : sanitationDeficit >= irrigationDeficit
                                ? "Sanitation water below target"
                                : "Irrigation water below target";
                    int hintTile = -1;
                    int bestDist = int.MaxValue;
                    if (surveyMemory != null)
                    {
                        for (int i = 0; i < surveyMemory.Count; i++)
                        {
                            var snap = surveyMemory[i];
                            if (snap == null || snap.FreshwaterBand < 3) continue;
                            if (w.Days - snap.SurveyedDays > maxSurveyAgeDays) continue;
                            int dist = w.Map.Distance(c.Tile, snap.Tile);
                            if (dist < 1) continue;
                            if (dist < bestDist || (dist == bestDist && snap.Tile < hintTile))
                            {
                                bestDist = dist;
                                hintTile = snap.Tile;
                            }
                        }
                    }
                    needs.Add(new InformationNeed
                    {
                        Kind = InformationNeedKind.WaterSearch,
                        Material = MaterialId.None,
                        Urgency = urgency,
                        Severity = maxWaterDeficit,
                        Reason = waterCause,
                        TargetHintTile = hintTile
                    });
                }
            }

            // 4. SettlementSiteSearch (strictly owner-local: zero map scans)
            if (c.FissionDestination == null)
            {
                int residents = c.Population;
                int n0 = Kinship.DaughterSize(residents, c.FissionPolicy);
                int minimum = cfg.FissionMinimumDaughter;
                int largest = Math.Min((residents - 1) / 2, residents - cfg.MinimumCamp);
                bool crowdLegal = n0 >= minimum && n0 <= largest;
                double met = Numbers.Clamp(c.FoodNeedsMetRatio, 0, 1) * Numbers.Clamp(c.WaterNeedsMetRatio, 0, 1);
                int short0 = met < 1 - 1e-9 ? (int)Math.Ceiling(residents * (1 - met) - 1e-9) : 0;
                bool distressLegal = short0 > 0 && largest >= minimum;

                if (crowdLegal || distressLegal)
                {
                    int n1 = distressLegal ? Math.Max(minimum, Math.Min(largest, Math.Max(n0, short0))) : n0;
                    double threshold = Fission.EffectiveMoverThreshold(w, c);
                    double screen = cfg.FissionSearchFraction * threshold;
                    var crowd = crowdLegal ? Fission.EstimateSplit(w, c, n0, 1, 1) : default;
                    var optimistic = !distressLegal ? default : (n1 == n0 && crowdLegal ? crowd : Fission.EstimateSplit(w, c, n1, 1, 1));
                    double gain = Math.Max(crowdLegal ? crowd.Gain : 0, distressLegal ? optimistic.DaughterGain : 0);

                    double physicalMoverGain = 0;
                    if (PhysicalDemography.Enabled(cfg))
                    {
                        double years = cfg.TurnDays / cfg.DaysPerYear;
                        double baselineUtility = c.QoL - (1.0 - Math.Exp(-Math.Max(0, c.EffectiveMortalityRate) * years));
                        int candSize = distressLegal ? n1 : n0;
                        double daughterQoLUpper = NeolithicProduction.SocialCohesion(cfg.Neolithic, 1, candSize);
                        var daughterRatesLower = PhysicalDemography.Rates(cfg, candSize, 1, 1, candSize, false);
                        double daughterRiskLower = 1.0 - Math.Exp(-Math.Max(0, daughterRatesLower.Death) * years);
                        physicalMoverGain = daughterQoLUpper - daughterRiskLower - baselineUtility;
                    }

                    bool crowdingPush = (crowdLegal && crowd.Gain >= screen - 1e-12)
                        || c.CrowdingMortalityRate > 0.002
                        || (PhysicalDemography.Enabled(cfg) && physicalMoverGain >= screen - 1e-12);
                    bool distressPush = distressLegal && (optimistic.DaughterGain >= screen - 1e-12 || met < 0.90);

                    if (crowdingPush || distressPush)
                    {
                        double effectiveGain = Math.Max(gain, physicalMoverGain);
                        double ratio = threshold > 1e-9 ? Numbers.Clamp(effectiveGain / threshold, 0, 2) : 1;
                        double severity = Math.Max(
                            Math.Min(1.0, ratio),
                            Math.Max(Numbers.Clamp(c.CrowdingMortalityRate * 50.0, 0, 1), distressLegal ? Numbers.Clamp(1.0 - met, 0, 1) : 0));
                        double urgency = Numbers.Clamp(0.30 + 0.65 * Math.Min(1.0, severity), 0.25, 1.0);
                        int hintTile = -1;
                        int bestDist = int.MaxValue;
                        if (surveyMemory != null)
                        {
                            for (int i = 0; i < surveyMemory.Count; i++)
                            {
                                var snap = surveyMemory[i];
                                if (snap == null || snap.HasObservedClaim || snap.SiteSupportBand < 3 || snap.FreshwaterBand < 2) continue;
                                if (w.Days - snap.SurveyedDays > maxSurveyAgeDays) continue;
                                int dist = w.Map.Distance(c.Tile, snap.Tile);
                                if (dist < cfg.MinimumCampSpacing) continue;
                                if (dist < bestDist || (dist == bestDist && snap.Tile < hintTile))
                                {
                                    bestDist = dist;
                                    hintTile = snap.Tile;
                                }
                            }
                        }
                        needs.Add(new InformationNeed
                        {
                            Kind = InformationNeedKind.SettlementSiteSearch,
                            Material = MaterialId.None,
                            Urgency = urgency,
                            Severity = severity,
                            Reason = crowdingPush
                                ? "Crowding fission push active with no cached settlement site"
                                : "Distress fission push active with no cached settlement site",
                            TargetHintTile = hintTile
                        });
                    }
                }
            }

            // 5. ContactRouteSearch (strictly owner-known: post-breakthrough own ContactMemory + own CivicSocialMemory)
            if (society?.Progression?.Era == Era.Neolithic)
            {
                int knownPartners = 0;
                var contacts = society.Memory?.Contacts;
                if (contacts != null)
                {
                    for (int i = 0; i < contacts.Count; i++)
                    {
                        var contact = contacts[i];
                        if (contact != null && !contact.Moved && contact.Owner != c.Player && contact.Camp != c.Id && contact.Tile >= 0)
                            knownPartners++;
                    }
                }
                if (knownPartners == 0)
                {
                    needs.Add(new InformationNeed
                    {
                        Kind = InformationNeedKind.ContactRouteSearch,
                        Material = MaterialId.None,
                        Urgency = 0.22,
                        Severity = 0.50,
                        Reason = "No known trade or pasture partners in contact memory",
                        TargetHintTile = -1
                    });
                }
                else if (CivicGovernance.Enabled(cfg) && c.CivicSocialMemory != null)
                {
                    var signals = CivicCooperation.Signals(c);
                    if (signals.activity > 1e-6 && signals.diversity < 0.40)
                    {
                        double concentration = Numbers.Clamp(1.0 - signals.diversity, 0, 1);
                        double urgency = Numbers.Clamp(0.15 + 0.35 * concentration, 0.15, 0.50);
                        needs.Add(new InformationNeed
                        {
                            Kind = InformationNeedKind.ContactRouteSearch,
                            Material = MaterialId.None,
                            Urgency = urgency,
                            Severity = concentration,
                            Reason = "High civic trade partner concentration; seeking additional contact routes",
                            TargetHintTile = -1
                        });
                    }
                }
            }

            needs.Sort((a, b) =>
            {
                int cmp = b.Urgency.CompareTo(a.Urgency);
                if (cmp != 0) return cmp;
                cmp = ((int)a.Kind).CompareTo((int)b.Kind);
                if (cmp != 0) return cmp;
                return ((int)a.Material).CompareTo((int)b.Material);
            });
            return needs.ToArray();
        }

        private static int MaterialQuantityBand(double quantity)
        {
            if (!(quantity > 1e-9)) return 0;
            if (quantity < 25.0) return 1;
            if (quantity < 100.0) return 2;
            if (quantity < 400.0) return 3;
            return 4;
        }

        // WP2: Tiered spatial Hunter prospecting in Close (after FieldDomestication, before Immigration/Fission).
        // Active OrderKind.Prospect surveys radius ProspectRadius (default 1, traversable tiles);
        // moved or distant (>1 from source camp) hunters passively survey their own tile (radius 0).
        // Never reads DeepQuantity, DeepAt, or BurialDepth.Deep.
        internal static void ResolveProspecting(WorldState w, List<Order> locked, IReadOnlyDictionary<int, int> hunterTilesBeforeMove, TurnRecord record)
        {
            if (!Enabled(w) || w.Hunters == null || w.Hunters.Count == 0) return;
            var cfg = w.Config;
            var expCfg = cfg.Expeditions;
            if (w.MaterialKnowledge == null) w.MaterialKnowledge = new List<MaterialKnowledge>();

            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            foreach (var c in w.Camps) campsById[c.Id] = c;
            var societiesById = new Dictionary<int, Society>(w.Societies.Count);
            foreach (var s in w.Societies) societiesById[s.Id] = s;

            var prospectOrders = new HashSet<int>();
            if (locked != null)
            {
                for (int i = 0; i < locked.Count; i++)
                {
                    var o = locked[i];
                    if (o != null && o.Kind == OrderKind.Prospect) prospectOrders.Add(o.Entity);
                }
            }

            var wildHerdsByTile = new Dictionary<int, Herd>();
            if (w.Herds != null)
            {
                foreach (var herd in w.Herds.Where(h => h != null && h.DomesticCamp < 0 && h.Animals > 0).OrderByDescending(h => h.Animals).ThenBy(h => h.Id))
                {
                    if (!wildHerdsByTile.ContainsKey(herd.Tile)) wildHerdsByTile[herd.Tile] = herd;
                }
            }

            var claimedTiles = new HashSet<int>();
            if (w.SubsistenceClaims != null)
            {
                for (int i = 0; i < w.SubsistenceClaims.Count; i++)
                {
                    var cl = w.SubsistenceClaims[i];
                    if (cl != null) claimedTiles.Add(cl.Tile);
                }
            }

            var knowledgeByKey = new Dictionary<(int Society, string Source, int Tile), MaterialKnowledge>(w.MaterialKnowledge.Count);
            for (int i = 0; i < w.MaterialKnowledge.Count; i++)
            {
                var k = w.MaterialKnowledge[i];
                if (k == null || string.IsNullOrEmpty(k.Source)) continue;
                var key = (k.Society, k.Source, k.Tile);
                if (!knowledgeByKey.ContainsKey(key)) knowledgeByKey[key] = k;
            }

            var societyTechSets = new Dictionary<int, HashSet<string>>();
            var accessIndex = MaterialAccessIndex.For(w);
            bool knowledgeAdded = false;
            var touchedSocieties = new HashSet<int>();
            int tileCount = w.Tiles != null ? w.Tiles.Length : 0;

            foreach (var hunter in w.Hunters.Where(h => h != null && h.Population > 0).OrderBy(h => h.Id))
            {
                if (!societiesById.TryGetValue(hunter.SocietyId, out var society)) continue;
                campsById.TryGetValue(hunter.SourceCamp, out var camp);

                bool activeProspect = prospectOrders.Contains(hunter.Id);
                bool moved = hunterTilesBeforeMove != null
                    && hunterTilesBeforeMove.TryGetValue(hunter.Id, out int beforeTile)
                    && beforeTile != hunter.Tile;
                bool distant = camp == null || w.Map.Distance(hunter.Tile, camp.Tile) > 1;
                if (!activeProspect && !moved && !distant) continue;

                List<int> surveyTiles;
                if (activeProspect)
                {
                    surveyTiles = new List<int>();
                    foreach (int t in w.Map.Radius(hunter.Tile, Math.Max(0, expCfg.ProspectRadius)).OrderBy(id => id))
                    {
                        if (t < 0 || t >= tileCount) continue;
                        if (w.CanEnter(t, true, camp)) surveyTiles.Add(t);
                    }
                    if (surveyTiles.Count == 0) continue;
                }
                else
                {
                    if (hunter.Tile < 0 || hunter.Tile >= tileCount || !w.CanEnter(hunter.Tile, true, camp)) continue;
                    surveyTiles = new List<int>(1) { hunter.Tile };
                }

                if (!societyTechSets.TryGetValue(society.Id, out var societyTechs))
                {
                    societyTechs = new HashSet<string>(society.NeolithicTechnologies ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
                    societyTechSets[society.Id] = societyTechs;
                }
                if (society.SurveyMemory == null) society.SurveyMemory = new List<TileSurveySnapshot>();
                touchedSocieties.Add(society.Id);

                for (int ti = 0; ti < surveyTiles.Count; ti++)
                {
                    int tile = surveyTiles[ti];

                    // 1. Copper-ready permanent MaterialKnowledge
                    if (w.Resources != null)
                    {
                        var r = w.Resources;
                        for (int mi = 0; mi < ResourceCatalog.Materials.Count; mi++)
                        {
                            var matDef = ResourceCatalog.Materials[mi];
                            if (!ResourceCatalog.Discoverable(matDef.Id, societyTechs)) continue;
                            double surfaceQty = r.SurfaceAccessible(tile, matDef.Id);
                            if (!(surfaceQty > 0)) continue;
                            string sourceId = "surface:" + tile + ":" + (int)matDef.Id;
                            double observedQty = surfaceQty;
                            var state = accessIndex.State(sourceId);
                            if (state != null) observedQty = Math.Max(0, state.Remaining);
                            int band = MaterialQuantityBand(observedQty);
                            UpsertMaterialKnowledge(w, knowledgeByKey, society.Id, sourceId, tile, matDef.Id, w.Days, band, ref knowledgeAdded);
                        }

                        var exposedSites = accessIndex.ExposedSitesAt(tile);
                        if (exposedSites.Length > 0)
                        {
                            var byBodyMaterial = new Dictionary<(long BodyId, MaterialId Material), double>();
                            for (int si = 0; si < exposedSites.Length; si++)
                            {
                                var body = exposedSites[si].Body;
                                var site = exposedSites[si].Site;
                                if (body == null || body.Components == null || site.Exposure <= 0 || site.Burial == BurialDepth.Deep) continue;
                                for (int ci = 0; ci < body.Components.Length; ci++)
                                {
                                    var comp = body.Components[ci];
                                    bool seenOnSite = false;
                                    for (int prevCi = 0; prevCi < ci; prevCi++)
                                    {
                                        if (body.Components[prevCi].Material == comp.Material) { seenOnSite = true; break; }
                                    }
                                    if (seenOnSite || !ResourceCatalog.Discoverable(comp.Material, societyTechs)) continue;
                                    double qty = r.AccessibleAt(body, site, comp.Material);
                                    if (!(qty > 0)) continue;
                                    var bKey = (body.Id, comp.Material);
                                    byBodyMaterial[bKey] = (byBodyMaterial.TryGetValue(bKey, out double prev) ? prev : 0) + qty;
                                }
                            }
                            foreach (var pair in byBodyMaterial.OrderBy(p => p.Key.BodyId).ThenBy(p => (int)p.Key.Material))
                            {
                                string sourceId = "body:" + pair.Key.BodyId + ":" + (int)pair.Key.Material;
                                double observedQty = pair.Value;
                                var state = accessIndex.State(sourceId);
                                if (state != null && state.Initial > 0)
                                    observedQty *= Numbers.Clamp(state.Remaining / state.Initial, 0, 1);
                                int band = MaterialQuantityBand(observedQty);
                                UpsertMaterialKnowledge(w, knowledgeByKey, society.Id, sourceId, tile, pair.Key.Material, w.Days, band, ref knowledgeAdded);
                            }
                        }
                    }

                    // 2. Physical-year decaying, LRU-bounded SurveyMemory snapshot (strictly pure projection)
                    var tileObj = w.Tiles[tile];
                    var proj = LazyEcology.ProjectEcology(w, tile, w.Days);
                    int waterSourceTile = FreshwaterAccess.Source(w, tile);
                    var waterSource = w.Tiles[waterSourceTile].FreshwaterSource;
                    if (waterSource == FreshwaterSource.None && tileObj.FreshwaterSource != FreshwaterSource.None)
                        waterSource = tileObj.FreshwaterSource;
                    double waterAvail = FreshwaterAccess.Available(w, tile);
                    int waterBand = waterAvail > 1e-9 ? Knowledge.Band(waterAvail, 80.0, cfg) : 0;

                    double forage = tileObj.TraversableLand ? Math.Max(0, proj.PotentialFood - proj.Food) : 0;
                    int forageBand = forage > 1e-9 ? Knowledge.Band(forage, 100.0, cfg) : 0;

                    string wildSpecies = null;
                    int wildBand = 0;
                    if (wildHerdsByTile.TryGetValue(tile, out var wildHerd) && wildHerd.Animals > 0)
                    {
                        wildSpecies = wildHerd.Species;
                        wildBand = Math.Max(1, Knowledge.Band(wildHerd.Animals, Math.Max(1, wildHerd.Capacity > 0 ? wildHerd.Capacity : 40), cfg));
                    }

                    int siteSupportBand = 0;
                    if (tileObj.TraversableLand)
                    {
                        double supportFood = cfg.AnnualLandFoodEnabled
                            ? FoodHorizonForecast.RefillSupply(w, tile, FoodHorizonForecast.Tile(w, tile, w.Days, cfg.DaysPerYear, openingEcology: proj))
                            : proj.Food;
                        siteSupportBand = supportFood > 1e-9 ? Knowledge.Band(supportFood, 100.0, cfg) : 0;
                    }

                    var snapshot = new TileSurveySnapshot
                    {
                        Tile = tile,
                        SurveyedDays = w.Days,
                        FreshwaterSource = waterSource,
                        FreshwaterBand = waterBand,
                        PastureForageBand = forageBand,
                        WildHerdSpecies = wildSpecies,
                        WildHerdBand = wildBand,
                        SiteSupportBand = siteSupportBand,
                        HasObservedClaim = claimedTiles.Contains(tile)
                    };

                    int existingIdx = -1;
                    for (int si = 0; si < society.SurveyMemory.Count; si++)
                    {
                        if (society.SurveyMemory[si] != null && society.SurveyMemory[si].Tile == tile)
                        {
                            existingIdx = si;
                            break;
                        }
                    }
                    if (existingIdx >= 0) society.SurveyMemory[existingIdx] = snapshot;
                    else society.SurveyMemory.Add(snapshot);

                    // Enforce deterministic LRU cap: evict oldest SurveyedDays, tie-break smallest Tile.
                    int maxEntries = expCfg.MaxSurveyEntriesPerSociety;
                    while (society.SurveyMemory.Count > maxEntries)
                    {
                        int evictIdx = 0;
                        var oldest = society.SurveyMemory[0];
                        for (int si = 1; si < society.SurveyMemory.Count; si++)
                        {
                            var cand = society.SurveyMemory[si];
                            if (cand == null
                                || (oldest != null && (cand.SurveyedDays < oldest.SurveyedDays
                                    || (cand.SurveyedDays == oldest.SurveyedDays && cand.Tile < oldest.Tile))))
                            {
                                evictIdx = si;
                                oldest = cand;
                            }
                        }
                        society.SurveyMemory.RemoveAt(evictIdx);
                    }
                }
            }

            foreach (int sid in touchedSocieties)
            {
                if (societiesById.TryGetValue(sid, out var soc) && soc.SurveyMemory != null && soc.SurveyMemory.Count > 1)
                    soc.SurveyMemory.Sort((a, b) => a.Tile.CompareTo(b.Tile));
            }

            if (knowledgeAdded)
            {
                w.MaterialKnowledge.Sort((a, b) =>
                {
                    int cmp = a.Society.CompareTo(b.Society);
                    if (cmp != 0) return cmp;
                    cmp = a.Tile.CompareTo(b.Tile);
                    if (cmp != 0) return cmp;
                    return string.Compare(a.Source, b.Source, StringComparison.Ordinal);
                });
                accessIndex.RefreshKnowledge(w);
            }
        }

        private static void UpsertMaterialKnowledge(
            WorldState w,
            Dictionary<(int Society, string Source, int Tile), MaterialKnowledge> byKey,
            int societyId,
            string sourceId,
            int tile,
            MaterialId material,
            double days,
            int observedBand,
            ref bool knowledgeAdded)
        {
            var key = (societyId, sourceId, tile);
            if (byKey.TryGetValue(key, out var existing))
            {
                if (existing.Material == 0 && existing.DiscoveredDays <= 0 && existing.SurveyedDays <= 0 && existing.ObservedBand == 0)
                    existing.DiscoveredDays = days;
                existing.Material = material;
                existing.SurveyedDays = days;
                existing.ObservedBand = observedBand;
                return;
            }
            var created = new MaterialKnowledge
            {
                Society = societyId,
                Source = sourceId,
                Tile = tile,
                Material = material,
                DiscoveredDays = days,
                SurveyedDays = days,
                ObservedBand = observedBand
            };
            w.MaterialKnowledge.Add(created);
            byKey[key] = created;
            knowledgeAdded = true;
        }

        // Physical-year expiry prune called at turn end after ContactKnowledge.EndTurn.
        // Strictly compares physical elapsed days against SurveyMemoryYears * DaysPerYear
        // so expiry is invariant across SmoothCalendar turn-duration subdivisions.
        internal static void PruneSurveyMemory(WorldState w)
        {
            if (!Enabled(w) || w.Societies == null) return;
            double maxAgeDays = w.Config.Expeditions.SurveyMemoryYears * w.Config.DaysPerYear + 1e-8;
            for (int i = 0; i < w.Societies.Count; i++)
            {
                var society = w.Societies[i];
                var memory = society?.SurveyMemory;
                if (memory == null || memory.Count == 0) continue;
                int keep = 0;
                for (int j = 0; j < memory.Count; j++)
                {
                    var snap = memory[j];
                    if (snap == null || w.Days - snap.SurveyedDays > maxAgeDays) continue;
                    if (keep != j) memory[keep] = snap;
                    keep++;
                }
                if (keep < memory.Count) memory.RemoveRange(keep, memory.Count - keep);
            }
        }

        internal static void Validate(WorldState w)
        {
            if (w == null) return;
            w.Config?.Expeditions?.Validate();
            int tileCount = w.Tiles != null ? w.Tiles.Length : w.Config.Width * w.Config.Height;
            int maxCrewPercent = MaxCrewPercent(w);

            if (w.Camps != null)
            {
                foreach (var camp in w.Camps)
                {
                    if (camp?.ExpeditionPolicy == null) continue;
                    var policy = camp.ExpeditionPolicy;
                    if (!policy.Valid)
                        throw new InvalidOperationException("Invalid expedition policy.");
                    if (w.Config?.Expeditions != null && policy.MaxCrewPercent > maxCrewPercent)
                        throw new InvalidOperationException("Expedition policy crew percent exceeds configured maximum.");
                    if (policy.TargetTile >= tileCount)
                        throw new InvalidOperationException("Expedition policy target tile is out of map bounds.");
                    if (policy.Mode == ExpeditionMode.Target
                        && (policy.TargetTile < 0 || policy.TargetTile >= tileCount || !IsExpeditionMaterial(policy.TargetMaterial)))
                        throw new InvalidOperationException("Expedition target policy requires a valid tile and Stone, Clay, or Wood.");
                }
            }

            if (w.Hunters != null)
            {
                foreach (var hunter in w.Hunters)
                {
                    if (hunter == null) continue;
                    if (!Enum.IsDefined(typeof(ScoutObjective), hunter.ScoutObjective))
                        throw new InvalidOperationException("Invalid hunter scout objective.");
                    if (hunter.ScoutTargetTile < -1 || hunter.ScoutTargetTile >= tileCount)
                        throw new InvalidOperationException("Invalid hunter scout target tile.");
                }
            }

            if (w.Societies != null)
            {
                foreach (var society in w.Societies)
                {
                    if (society?.SurveyMemory == null) continue;
                    var seenTiles = new HashSet<int>();
                    foreach (var snapshot in society.SurveyMemory)
                    {
                        if (snapshot == null
                            || snapshot.Tile < 0 || snapshot.Tile >= tileCount
                            || !ExpeditionSettings.Finite(snapshot.SurveyedDays) || snapshot.SurveyedDays < 0
                            || !Enum.IsDefined(typeof(FreshwaterSource), snapshot.FreshwaterSource)
                            || snapshot.FreshwaterBand < 0 || snapshot.PastureForageBand < 0
                            || snapshot.WildHerdBand < 0 || snapshot.SiteSupportBand < 0)
                            throw new InvalidOperationException("Invalid society survey memory snapshot.");
                        if (!seenTiles.Add(snapshot.Tile))
                            throw new InvalidOperationException("Duplicate society survey memory tile.");
                    }
                }
            }

            if (w.MaterialKnowledge != null)
            {
                foreach (var entry in w.MaterialKnowledge)
                {
                    if (entry == null
                        || string.IsNullOrWhiteSpace(entry.Source)
                        || entry.Tile < 0 || entry.Tile >= tileCount
                        || !ExpeditionSettings.Finite(entry.DiscoveredDays) || entry.DiscoveredDays < 0
                        || !ExpeditionSettings.Finite(entry.SurveyedDays) || entry.SurveyedDays < 0
                        || entry.ObservedBand < 0
                        || (entry.Material != 0 && !Enum.IsDefined(typeof(MaterialId), entry.Material)))
                        throw new InvalidOperationException("Invalid material knowledge entry.");
                }
            }
        }
    }
}
