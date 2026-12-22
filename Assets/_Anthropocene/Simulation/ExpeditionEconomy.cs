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
                ? TargetTile >= 0 && (ExpeditionEconomy.IsExpeditionMaterial(TargetMaterial) || TargetMaterial == MaterialId.Copper)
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

    internal readonly struct KnownRouteCost
    {
        internal readonly int Distance;
        internal readonly double EffectiveDistance;

        internal KnownRouteCost(int distance, double effectiveDistance)
        {
            Distance = distance;
            EffectiveDistance = effectiveDistance;
        }
    }

    internal readonly struct ExpeditionSiteCandidate
    {
        internal readonly ExpeditionSite Site;
        internal readonly KnownRouteCost Route;

        internal ExpeditionSiteCandidate(ExpeditionSite site, KnownRouteCost route)
        {
            Site = site;
            Route = route;
        }
    }

    internal sealed class ExpeditionPlan
    {
        internal int Camp, Home, Tile, Distance, Crew;
        internal string SourceId;
        internal MaterialId Material;
        internal double EffectiveDistance, WorkFraction, AwayFraction, LossRate;
        internal double RequestedGross, PlannedDelivered, ProvisionFood, InitialProvisionFood, MarginRefundedFood, Years, PotteryCoverage;
        internal double ProtectedPlantFood, ProtectedAnimalFood;
        internal double[] PaymentParts = new double[3];
        internal string Status, Reason;

        internal ExpeditionPlan Copy()
        {
            var copy = (ExpeditionPlan)MemberwiseClone();
            copy.PaymentParts = PaymentParts != null ? (double[])PaymentParts.Clone() : new double[3];
            return copy;
        }
    }

    public static class ExpeditionEconomy
    {
        public static bool Enabled(WorldState w) => w?.Config?.Expeditions != null;

        public static bool IsExpeditionMaterial(MaterialId material)
            => material == MaterialId.Stone || material == MaterialId.Clay || material == MaterialId.Wood;

        public static bool IsExpeditionMaterial(WorldState w, Camp c, MaterialId material)
            => IsExpeditionMaterial(material) || (material == MaterialId.Copper && CopperEconomy.Enabled(w, c));

        public static ExpeditionPolicy Policy(Camp c) => c?.ExpeditionPolicy ?? new ExpeditionPolicy();

        internal static ExpeditionPolicy DefaultPolicy(WorldState w)
        {
            var policy = new ExpeditionPolicy();
            if (Enabled(w)) policy.MaxCrewPercent = Math.Min(policy.MaxCrewPercent, MaxCrewPercent(w));
            return policy;
        }

        public static ExpeditionPolicy Policy(WorldState w, Camp c)
            => c?.ExpeditionPolicy ?? DefaultPolicy(w);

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
                    && (IsExpeditionMaterial(clean.TargetMaterial) || clean.TargetMaterial == MaterialId.Copper)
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
                if (!IsExpeditionMaterial(w, c, mat)) continue;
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

        // Fast zero-BFS pre-check over society MaterialKnowledge before running ReachableKnownCosts.
        internal static bool HasKnownDistantMaterial(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Population <= 0 || w.MaterialKnowledge == null || w.MaterialKnowledge.Count == 0)
                return false;
            var known = MaterialAccessIndex.For(w).KnownBySociety(c.SocietyId);
            for (int i = 0; i < known.Count; i++)
            {
                var k = known[i];
                if (k == null || k.Society != c.SocietyId || k.ObservedBand <= 0) continue;
                var mat = ResolveMaterial(k);
                if (!IsExpeditionMaterial(w, c, mat)) continue;
                if (w.Map.Distance(c.Tile, k.Tile) >= 2) return true;
            }
            return false;
        }

        // Fog-safe known-elevation view: checks Visible U Explored before reading Tile.Elevation.
        // Never touches WorldState.TerrainMetrics (which uses FitWorld over unseen radius-4 tiles).
        private sealed class KnownHeightView : IReadOnlyDictionary<int, float>
        {
            private readonly Tile[] tiles;
            private readonly HashSet<int> visible;
            private readonly ExploredTiles explored;

            internal KnownHeightView(Tile[] tiles, HashSet<int> visible, ExploredTiles explored)
            {
                this.tiles = tiles;
                this.visible = visible;
                this.explored = explored;
            }

            internal bool IsKnown(int tile)
                => tile >= 0 && tile < tiles.Length
                    && ((visible != null && visible.Contains(tile)) || (explored != null && explored.Contains(tile)));

            public bool ContainsKey(int key) => IsKnown(key);

            public bool TryGetValue(int key, out float value)
            {
                if (IsKnown(key)) { value = tiles[key].Elevation; return true; }
                value = 0;
                return false;
            }

            public float this[int key]
                => TryGetValue(key, out float value) ? value : throw new KeyNotFoundException();

            public IEnumerable<int> Keys
            {
                get
                {
                    for (int i = 0; i < tiles.Length; i++)
                        if (IsKnown(i)) yield return i;
                }
            }

            public IEnumerable<float> Values
            {
                get
                {
                    for (int i = 0; i < tiles.Length; i++)
                        if (IsKnown(i)) yield return tiles[i].Elevation;
                }
            }

            public int Count
            {
                get
                {
                    int n = 0;
                    for (int i = 0; i < tiles.Length; i++)
                        if (IsKnown(i)) n++;
                    return n;
                }
            }

            public IEnumerator<KeyValuePair<int, float>> GetEnumerator()
            {
                for (int i = 0; i < tiles.Length; i++)
                    if (IsKnown(i)) yield return new KeyValuePair<int, float>(i, tiles[i].Elevation);
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        // Pure, thread-safe, fog-safe hop-bounded shortest paths over Visible U Memory.Explored.
        // Uses TerrainPlane.FitKnown with per-call narrowIds and normalizes Ruggedness (0..100) by / 100.0.
        internal static Dictionary<int, KnownRouteCost> ReachableKnownCosts(WorldState w, Camp c, PlanningIndex index = null)
        {
            var best = new Dictionary<int, KnownRouteCost>();
            if (!Enabled(w) || c == null || c.Population <= 0 || w.Tiles == null) return best;
            int maxRange = EffectiveRange(w, c);
            if (maxRange < 1) return best;

            var expCfg = w.Config.Expeditions;
            var visible = index != null ? index.VisibleCached(c.Player) : Knowledge.Visible(w, c.Player);
            var explored = c.People?.Memory?.Explored;
            var knownHeights = new KnownHeightView(w.Tiles, visible, explored);
            int[] narrowIds = w.Map.Width < 2 * TerrainMetrics.NeighborhoodRadius + 1
                ? new int[TerrainMetrics.InteriorNeighborhoodCells]
                : null;
            int waterCost = Math.Max(1, w.Config.HunterMovement / Math.Max(1, w.Config.WaterMovement));
            var stepCosts = new Dictionary<int, double>();

            double StepCost(int tile)
            {
                if (stepCosts.TryGetValue(tile, out double cached)) return cached;
                double baseStep = w.Tiles[tile].Terrain == Terrain.Shallows ? waterCost : 1.0;
                LocalPlane plane = TerrainPlane.FitKnown(w.Map, knownHeights, tile, narrowIds);
                double normalizedRuggedness = TerrainMetrics.Score(plane.ResidualRms) / 100.0;
                double cost = baseStep * (1.0 + expCfg.RuggednessTravelScale * normalizedRuggedness);
                stepCosts[tile] = cost;
                return cost;
            }

            best[c.Tile] = new KnownRouteCost(0, 0.0);
            var active = new HashSet<int> { c.Tile };
            for (int hop = 1; hop <= maxRange; hop++)
            {
                var nextActive = new HashSet<int>();
                var orderedActive = active.OrderBy(t => t).ToArray();
                var stepStartCosts = new double[orderedActive.Length];
                for (int i = 0; i < orderedActive.Length; i++)
                    stepStartCosts[i] = best[orderedActive[i]].EffectiveDistance;
                for (int i = 0; i < orderedActive.Length; i++)
                {
                    int cur = orderedActive[i];
                    double curCost = stepStartCosts[i];
                    foreach (int neighbor in w.Map.Neighbors(cur))
                    {
                        if (!knownHeights.IsKnown(neighbor) || !w.CanEnter(neighbor, true, c)) continue;
                        double candCost = curCost + StepCost(neighbor);
                        if (!best.TryGetValue(neighbor, out var prev)
                            || candCost < prev.EffectiveDistance - 1e-12
                            || (Math.Abs(candCost - prev.EffectiveDistance) <= 1e-12 && hop < prev.Distance))
                        {
                            best[neighbor] = new KnownRouteCost(hop, candCost);
                            nextActive.Add(neighbor);
                        }
                    }
                }
                if (nextActive.Count == 0) break;
                active = nextActive;
            }
            return best;
        }

        internal static double ProjectSurfaceWoodAvailable(WorldState w, int tile, double initial, double days)
        {
            if (!(initial > 0)) return 0;
            var projection = MaterialEconomy.ProjectWoodSource(w, tile);
            double queryDays = Math.Max(days, w.Tiles[tile].LastEcologyUpdateDays);
            if (projection == null)
            {
                var projected = LazyEcology.ProjectEcology(w, tile, queryDays);
                return Math.Max(0, MaterialEconomy.WoodCapacity(initial, w.Tiles[tile], projected, w.Config));
            }
            LazyEcology.ProjectEcology(w, tile, queryDays, true, projection.Recover);
            return Math.Max(0, projection.Remaining);
        }

        internal static int CommittedCrew(Camp c)
            => c?.ExpeditionRuntime != null && c.ExpeditionRuntime.Home == c.Tile && c.ExpeditionRuntime.Crew > 0
                ? c.ExpeditionRuntime.Crew
                : 0;

        internal static double AwayCrew(Camp c)
            => c?.ExpeditionRuntime != null && c.ExpeditionRuntime.Home == c.Tile && c.ExpeditionRuntime.Crew > 0
                ? c.ExpeditionRuntime.Crew * Numbers.Clamp(c.ExpeditionRuntime.AwayFraction, 0, 1)
                : 0;

        internal static double AdditionalMortality(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Population <= 0 || c.ExpeditionRuntime == null) return 0;
            double rate = w.Config.Expeditions.ExpeditionHazardRatePerYear;
            if (!(rate > 0)) return 0;
            var rt = c.ExpeditionRuntime;
            if (rt.Crew <= 0 || rt.Home != c.Tile) return 0;
            int exposedTotal = Math.Max(1, w.LinkedPopulation(c));
            double crewShare = Numbers.Clamp((double)rt.Crew / exposedTotal, 0, 1);
            double away = Numbers.Clamp(rt.AwayFraction, 0, 1);
            return rate * crewShare * away;
        }

        private static double[] ComputePaymentParts(double plantFood, double animalFood, double aquaticFood,
            double amount, double protectedPlant, double protectedAnimal)
        {
            var parts = new double[3];
            if (!(amount > 1e-12)) return parts;
            double p = Math.Max(0, plantFood);
            double a = Math.Max(0, animalFood);
            double q = Math.Max(0, aquaticFood);

            // Never raid protected clothing/portable-shelter feedstocks; draw strictly from free opening food.
            double freeP = Math.Max(0, p - Math.Max(0, protectedPlant));
            double freeA = Math.Max(0, a - Math.Max(0, protectedAnimal));
            double freeQ = q;
            double freeTotal = freeP + freeA + freeQ;
            if (freeTotal > 1e-12)
            {
                double takeFree = Math.Min(amount, freeTotal);
                double frac = takeFree / freeTotal;
                parts[0] = Math.Min(freeP, freeP * frac);
                parts[1] = Math.Min(freeA, freeA * frac);
                parts[2] = Math.Min(freeQ, freeQ * frac);
            }
            return parts;
        }

        private static ExpeditionSite ResolveTargetSite(WorldState w, Camp c, ExpeditionPolicy policy,
            Dictionary<int, KnownRouteCost> routes, out KnownRouteCost route)
        {
            route = default;
            if (policy == null || policy.Mode != ExpeditionMode.Target
                || policy.TargetTile < 0 || !IsExpeditionMaterial(w, c, policy.TargetMaterial))
                return null;
            int maxRange = EffectiveRange(w, c);
            if (maxRange < 2 || w.Map.Distance(c.Tile, policy.TargetTile) < 2) return null;
            if (!routes.TryGetValue(policy.TargetTile, out route) || route.Distance < 2 || route.Distance > maxRange)
                return null;

            var knownEntries = MaterialAccessIndex.For(w).KnownBySociety(c.SocietyId);
            ExpeditionSite best = null;
            for (int i = 0; i < knownEntries.Count; i++)
            {
                var k = knownEntries[i];
                if (k == null || k.Society != c.SocietyId || k.Tile != policy.TargetTile) continue;
                var mat = ResolveMaterial(k);
                if (mat != policy.TargetMaterial) continue;
                var candidate = new ExpeditionSite
                {
                    Source = k.Source,
                    Tile = k.Tile,
                    Material = mat,
                    Distance = route.Distance,
                    ObservedBand = k.ObservedBand,
                    SurveyedDays = k.SurveyedDays
                };
                if (best == null
                    || candidate.SurveyedDays > best.SurveyedDays
                    || (candidate.SurveyedDays == best.SurveyedDays && candidate.ObservedBand > best.ObservedBand)
                    || (candidate.SurveyedDays == best.SurveyedDays && candidate.ObservedBand == best.ObservedBand
                        && string.Compare(candidate.Source, best.Source, StringComparison.Ordinal) < 0))
                {
                    best = candidate;
                }
            }
            return best;
        }

        internal static double FullCapacityYieldPerCrewYear(WorldState w, Camp c, MaterialId material, KnownRouteCost route)
        {
            var expCfg = w.Config.Expeditions;
            if (expCfg == null || c == null || !IsExpeditionMaterial(w, c, material)) return 0;
            double endurance = EnduranceMultiplier(w, c);
            double effDist = Math.Max(1.0, route.EffectiveDistance);
            double workFraction = Math.Max(0.0, 1.0 - (2.0 * effDist * expCfg.TravelDaysPerHex) / (expCfg.TripCycleDays * endurance));
            if (!(workFraction > 1e-12)) return 0;
            double lossRate = Numbers.Clamp(expCfg.LossPerExtraHex * Math.Max(0.0, effDist - 1.0) / endurance, 0.0, expCfg.MaxTransitLoss);
            double extractionRate = SpecialistProductivity.ExtractionRate(w, c, material, WorkforceRoles.Gatherer)
                * (w.Config.DaysPerYear / w.Config.BaseDays);
            double grossPerYear = Math.Min(workFraction * extractionRate, expCfg.BaseHaulPerWorkerYear * endurance / effDist);
            return grossPerYear * (1.0 - lossRate);
        }

        internal static ExpeditionPlan PlanForCamp(
            WorldState w,
            Camp c,
            ExpeditionSite site,
            KnownRouteCost route,
            int maxCrew,
            double usefulShortfall,
            double openingFood,
            double nonGathererFood,
            double availGatherable,
            int totalAvailableGatherers,
            double gatherRatePerWorker,
            double protectedFoodNeed,
            double protectedPlant,
            double protectedAnimal,
            double years,
            out string cancelReason)
        {
            cancelReason = null;
            var expCfg = w.Config.Expeditions;
            double potteryCoverage = PotteryCoverage(w, c);
            double endurance = 1.0 + expCfg.PotteryCarryBonus * potteryCoverage;
            double effDist = Math.Max(1.0, route.EffectiveDistance);
            double workFraction = Math.Max(0.0, 1.0 - (2.0 * effDist * expCfg.TravelDaysPerHex) / (expCfg.TripCycleDays * endurance));
            double lossRate = Numbers.Clamp(expCfg.LossPerExtraHex * Math.Max(0.0, effDist - 1.0) / endurance, 0.0, expCfg.MaxTransitLoss);

            ExpeditionPlan MakeCancelled(string reason)
            {
                return new ExpeditionPlan
                {
                    Camp = c.Id,
                    Home = c.Tile,
                    Tile = site.Tile,
                    Distance = route.Distance,
                    Crew = 0,
                    SourceId = site.Source,
                    Material = site.Material,
                    EffectiveDistance = effDist,
                    WorkFraction = workFraction,
                    AwayFraction = 0.0,
                    LossRate = lossRate,
                    Years = years,
                    PotteryCoverage = potteryCoverage,
                    ProtectedPlantFood = protectedPlant,
                    ProtectedAnimalFood = protectedAnimal,
                    Status = "Cancelled",
                    Reason = reason
                };
            }

            if (!(workFraction > 1e-12))
            {
                cancelReason = "Route too long for trip cycle";
                return MakeCancelled(cancelReason);
            }
            double extractionRate = SpecialistProductivity.ExtractionRate(w, c, site.Material, WorkforceRoles.Gatherer)
                * (w.Config.DaysPerYear / w.Config.BaseDays);
            double extractPerCrew = years * workFraction * extractionRate;
            double haulPerCrew = years * expCfg.BaseHaulPerWorkerYear * endurance / effDist;
            double grossCapPerCrew = Math.Min(extractPerCrew, haulPerCrew);
            if (!(grossCapPerCrew > 1e-12))
            {
                cancelReason = "No positive extraction capacity";
                return MakeCancelled(cancelReason);
            }
            if (maxCrew <= 0)
            {
                cancelReason = "No uncommitted gatherer crew available";
                return MakeCancelled(cancelReason);
            }

            double provPerCrew = years * expCfg.ExtraProvisionFoodPerWorkerYear * effDist / endurance;
            double freeOpeningFood = Math.Max(0.0, Math.Max(0.0, c.PlantFood) - Math.Max(0.0, protectedPlant))
                + Math.Max(0.0, Math.Max(0.0, c.AnimalFood) - Math.Max(0.0, protectedAnimal))
                + Math.Max(0.0, c.AquaticFood);
            freeOpeningFood = Math.Min(Math.Max(0.0, openingFood), freeOpeningFood);
            int crew = 0;
            bool FoodFeasible(int candCrew)
            {
                double prov = candCrew * provPerCrew;
                if (prov > freeOpeningFood + 1e-10) return false;
                int remGatherers = Math.Max(0, totalAvailableGatherers - candCrew);
                double gatherFood = Math.Min(Math.Max(0.0, availGatherable), remGatherers * Math.Max(0.0, gatherRatePerWorker));
                double totalAfter = openingFood + Math.Max(0.0, nonGathererFood) + gatherFood - prov;
                return totalAfter >= protectedFoodNeed - 1e-9;
            }

            if (FoodFeasible(maxCrew))
            {
                crew = maxCrew;
            }
            else if (FoodFeasible(1))
            {
                int lo = 1, hi = maxCrew;
                while (lo + 1 < hi)
                {
                    int mid = lo + (hi - lo) / 2;
                    if (FoodFeasible(mid)) lo = mid; else hi = mid;
                }
                crew = lo;
            }
            if (crew <= 0)
            {
                cancelReason = "Insufficient food surplus for expedition provisions";
                return MakeCancelled(cancelReason);
            }

            if (!double.IsPositiveInfinity(usefulShortfall))
            {
                double neededGross = Math.Max(0.0, usefulShortfall) / Math.Max(1e-6, 1.0 - lossRate);
                if (!(neededGross > 1e-9))
                {
                    cancelReason = "No material shortfall";
                    return MakeCancelled(cancelReason);
                }
                int neededCrew = Math.Max(1, (int)Math.Ceiling(neededGross / grossCapPerCrew - 1e-9));
                crew = Math.Min(crew, neededCrew);
            }

            double extractCap = crew * extractPerCrew;
            double haulCap = crew * haulPerCrew;
            double requestedGross = double.IsPositiveInfinity(usefulShortfall)
                ? Math.Min(extractCap, haulCap)
                : Math.Min(Math.Min(extractCap, haulCap), Math.Max(0.0, usefulShortfall) / Math.Max(1e-6, 1.0 - lossRate));
            if (!(requestedGross > 1e-12))
            {
                cancelReason = "No positive extraction capacity";
                return MakeCancelled(cancelReason);
            }

            double plannedDelivered = requestedGross * (1.0 - lossRate);
            double provisionFood = crew * provPerCrew;
            double[] paymentParts = ComputePaymentParts(c.PlantFood, c.AnimalFood, c.AquaticFood, provisionFood, protectedPlant, protectedAnimal);
            double actualProvision = paymentParts[0] + paymentParts[1] + paymentParts[2];
            if (provisionFood > 1e-12 && actualProvision + 1e-9 < provisionFood)
            {
                cancelReason = "Insufficient food surplus for expedition provisions";
                return MakeCancelled(cancelReason);
            }

            return new ExpeditionPlan
            {
                Camp = c.Id,
                Home = c.Tile,
                Tile = site.Tile,
                Distance = route.Distance,
                Crew = crew,
                SourceId = site.Source,
                Material = site.Material,
                EffectiveDistance = effDist,
                WorkFraction = workFraction,
                AwayFraction = 1.0,
                LossRate = lossRate,
                RequestedGross = requestedGross,
                PlannedDelivered = plannedDelivered,
                ProvisionFood = actualProvision,
                InitialProvisionFood = actualProvision,
                Years = years,
                PotteryCoverage = potteryCoverage,
                ProtectedPlantFood = protectedPlant,
                ProtectedAnimalFood = protectedAnimal,
                PaymentParts = paymentParts,
                Status = "Planned",
                Reason = ""
            };
        }

        internal static ExpeditionPlan PlanTarget(
            WorldState w,
            Camp c,
            ExpeditionPolicy policy,
            int maxCrew,
            double usefulShortfall,
            double openingFood,
            double nonGathererFood,
            double availGatherable,
            int totalAvailableGatherers,
            double gatherRatePerWorker,
            double protectedFoodNeed,
            double protectedPlant,
            double protectedAnimal,
            double years,
            PlanningIndex index = null)
        {
            if (!Enabled(w) || c == null || c.Population <= 0 || policy == null || policy.Mode != ExpeditionMode.Target)
                return null;
            var routes = ReachableKnownCosts(w, c, index);
            var site = ResolveTargetSite(w, c, policy, routes, out var route);
            if (site == null)
            {
                return new ExpeditionPlan
                {
                    Camp = c.Id,
                    Home = c.Tile,
                    Tile = policy.TargetTile,
                    Material = policy.TargetMaterial,
                    Years = years,
                    PotteryCoverage = PotteryCoverage(w, c),
                    Status = "Cancelled",
                    Reason = "Target source is no longer reachable or legal"
                };
            }
            return PlanForCamp(w, c, site, route, maxCrew, usefulShortfall, openingFood,
                nonGathererFood, availGatherable, totalAvailableGatherers, gatherRatePerWorker,
                protectedFoodNeed, protectedPlant, protectedAnimal, years, out _);
        }

        internal static List<ExpeditionSiteCandidate> ReachableAutomaticCandidates(
            WorldState w,
            Camp c,
            double stoneShortfall,
            double clayShortfall,
            double woodShortfall,
            PlanningIndex index = null,
            double copperShortfall = 0)
        {
            var result = new List<ExpeditionSiteCandidate>();
            if (!Enabled(w) || c == null || c.Population <= 0 || w.MaterialKnowledge == null || w.MaterialKnowledge.Count == 0)
                return result;
            bool allowCopper = copperShortfall > 1e-9 && CopperEconomy.Enabled(w, c);
            if (!(stoneShortfall > 1e-9 || clayShortfall > 1e-9 || woodShortfall > 1e-9 || allowCopper))
                return result;
            var knownEntries = MaterialAccessIndex.For(w).KnownBySociety(c.SocietyId);
            if (knownEntries.Count == 0) return result;
            int maxRange = EffectiveRange(w, c);
            if (maxRange < 2) return result;

            var routes = ReachableKnownCosts(w, c, index);
            if (routes.Count == 0) return result;

            bool WantsMaterial(MaterialId mat)
                => (mat == MaterialId.Stone && stoneShortfall > 1e-9)
                    || (mat == MaterialId.Clay && clayShortfall > 1e-9)
                    || (mat == MaterialId.Wood && woodShortfall > 1e-9)
                    || (mat == MaterialId.Copper && allowCopper);

            var bestByTileMaterial = new Dictionary<(int Tile, MaterialId Material), ExpeditionSiteCandidate>();
            for (int i = 0; i < knownEntries.Count; i++)
            {
                var k = knownEntries[i];
                if (k == null || k.Society != c.SocietyId || k.ObservedBand <= 0) continue;
                var mat = ResolveMaterial(k);
                if (!WantsMaterial(mat)) continue;
                if (!routes.TryGetValue(k.Tile, out var route) || route.Distance < 2 || route.Distance > maxRange) continue;
                var key = (k.Tile, mat);
                var site = new ExpeditionSite
                {
                    Source = k.Source,
                    Tile = k.Tile,
                    Material = mat,
                    Distance = route.Distance,
                    ObservedBand = k.ObservedBand,
                    SurveyedDays = k.SurveyedDays
                };
                if (!bestByTileMaterial.TryGetValue(key, out var existing)
                    || site.SurveyedDays > existing.Site.SurveyedDays
                    || (site.SurveyedDays == existing.Site.SurveyedDays && site.ObservedBand > existing.Site.ObservedBand)
                    || (site.SurveyedDays == existing.Site.SurveyedDays && site.ObservedBand == existing.Site.ObservedBand
                        && string.Compare(site.Source, existing.Site.Source, StringComparison.Ordinal) < 0))
                {
                    bestByTileMaterial[key] = new ExpeditionSiteCandidate(site, route);
                }
            }

            result.AddRange(bestByTileMaterial.Values
                .OrderBy(x => x.Site.Tile)
                .ThenBy(x => (int)x.Site.Material)
                .ThenBy(x => x.Site.Source, StringComparer.Ordinal));
            return result;
        }

        internal static ExpeditionReport ReportFromPlan(ExpeditionPlan plan, double realizedGross, double delivered,
            double transitLoss, double refundedFood, double hazardMortalityAdded, string status = null, string reason = null)
        {
            return new ExpeditionReport
            {
                Camp = plan.Camp,
                Source = plan.SourceId,
                Tile = plan.Tile,
                Material = plan.Material,
                Distance = plan.Distance,
                EffectiveDistance = plan.EffectiveDistance,
                Crew = plan.Crew,
                Status = status ?? plan.Status,
                Reason = reason ?? (plan.Reason ?? ""),
                RequestedGross = plan.RequestedGross,
                RealizedGross = realizedGross,
                Delivered = delivered,
                TransitLoss = transitLoss,
                ProvisionFood = plan.InitialProvisionFood,
                RefundedFood = refundedFood,
                WorkFraction = plan.WorkFraction,
                HazardMortalityAdded = hazardMortalityAdded
            };
        }

        internal static void PreparePlans(
            WorldState w,
            PreparedTurn prepared,
            IReadOnlyDictionary<int, Order> acceptedActions,
            IReadOnlyDictionary<int, Order> acceptedEconomy,
            IReadOnlyDictionary<int, CampPolicies> effectivePolicies,
            IReadOnlyDictionary<int, ExpeditionPlan> automatedPlans,
            IReadOnlyDictionary<int, Hunter[]> huntersByCamp,
            Func<Camp, int, TradePlan, CampPolicies?, Camp> planningCampAt,
            PlanningIndex index)
        {
            if (!Enabled(w)) return;
            using var profile = PhaseProfile.Scope("Expedition.Prepare");
            var cfg = w.Config;
            var expCfg = cfg.Expeditions;
            var horizon = prepared.Horizon;
            double years = horizon.Years;
            double intervals = horizon.ReferenceIntervals;
            double gatherRatePerWorker = cfg.GatherPerPerson * intervals;

            foreach (var camp in w.Camps.OrderBy(c => c.Id))
            {
                int effectiveTile = prepared.Placement.Destinations[camp.Id];
                bool abandoning = prepared.AbandoningVillages.Contains(camp.Id);
                acceptedActions.TryGetValue(camp.Id, out var campAction);
                int departing = campAction?.Kind == OrderKind.Dispatch ? campAction.Population : 0;
                int residents = Math.Max(0, camp.Population - departing);
                if (residents <= 0) continue;

                bool hasAcceptedEconomy = acceptedEconomy.TryGetValue(camp.Id, out var economyOrder);
                var effectiveEconomy = hasAcceptedEconomy ? economyOrder.Economy : EconomicIntent.From(camp);
                var policy = hasAcceptedEconomy
                    ? (effectiveEconomy?.Expedition ?? DefaultPolicy(w))
                    : (effectiveEconomy?.Expedition ?? camp.ExpeditionPolicy ?? Policy(w, camp));
                if (policy == null || policy.Mode == ExpeditionMode.Off) continue;

                if (policy.Mode == ExpeditionMode.Automatic)
                {
                    if (effectiveTile != camp.Tile || abandoning) continue;
                    if (automatedPlans == null || !automatedPlans.TryGetValue(camp.Id, out var autoPlan)
                        || autoPlan == null || autoPlan.Crew <= 0)
                        continue;

                    if (departing == 0)
                    {
                        prepared.ExpeditionPlans[camp.Id] = autoPlan.Copy();
                        continue;
                    }

                    // Automated camp also dispatched a hunter/scout on this turn: rescale the automatic plan
                    // cleanly against post-dispatch residents and the full consumer food budget (including departing meals).
                    var autoPlanningCamp = planningCampAt(camp, effectiveTile, prepared.Trade, effectivePolicies[camp.Id]);
                    var autoPreviewCamp = EconomicPlanner.Preview(autoPlanningCamp, effectiveEconomy, residents);
                    var autoRoutes = ReachableKnownCosts(w, autoPreviewCamp, index);
                    if (!autoRoutes.TryGetValue(autoPlan.Tile, out var autoRoute)
                        || autoRoute.Distance < 2 || autoRoute.Distance > EffectiveRange(w, autoPreviewCamp))
                        continue;

                    var autoSite = new ExpeditionSite
                    {
                        Source = autoPlan.SourceId,
                        Tile = autoPlan.Tile,
                        Material = autoPlan.Material,
                        Distance = autoRoute.Distance
                    };
                    ComputeFallbackBudget(w, camp, autoPlanningCamp, autoPreviewCamp, effectiveEconomy, policy,
                        residents, departing, acceptedActions, huntersByCamp, horizon, gatherRatePerWorker,
                        out int autoMaxCrew, out int autoTotalGatherers, out double autoConsumptionRequired,
                        out double autoNonGathererFood, out double autoAvailGatherable,
                        out double autoEstProtPlant, out double autoEstProtAnimal, out double autoEstProtClothing);
                    int rescaledCap = Math.Min(autoPlan.Crew, autoMaxCrew);
                    if (rescaledCap <= 0) continue;

                    var rescaled = PlanForCamp(w, autoPreviewCamp, autoSite, autoRoute, rescaledCap,
                        autoPlan.PlannedDelivered, autoPreviewCamp.Food, autoNonGathererFood, autoAvailGatherable,
                        autoTotalGatherers, gatherRatePerWorker, autoConsumptionRequired + autoEstProtClothing,
                        autoEstProtPlant, autoEstProtAnimal, years, out _);
                    if (rescaled != null && rescaled.Crew > 0)
                        prepared.ExpeditionPlans[camp.Id] = rescaled;
                    continue;
                }

                if (policy.Mode != ExpeditionMode.Target) continue;

                if (effectiveTile != camp.Tile || abandoning)
                {
                    prepared.ExpeditionPreflightReports.Add(new ExpeditionReport
                    {
                        Camp = camp.Id,
                        Tile = policy.TargetTile,
                        Material = policy.TargetMaterial,
                        Status = "Cancelled",
                        Reason = "Camp is relocating or abandoning"
                    });
                    continue;
                }

                // Automated camp with no same-turn Dispatch already planned inside DemandControl.Plan.
                if (automatedPlans != null && automatedPlans.TryGetValue(camp.Id, out var targetAutoPlan)
                    && targetAutoPlan != null && departing == 0)
                {
                    if (targetAutoPlan.Crew > 0)
                        prepared.ExpeditionPlans[camp.Id] = targetAutoPlan.Copy();
                    else
                        prepared.ExpeditionPreflightReports.Add(ReportFromPlan(targetAutoPlan, 0, 0, 0, 0, 0));
                    continue;
                }

                // Manual camp, Legacy planner camp, or automated camp whose residents shrank from Dispatch.
                var planningCamp = planningCampAt(camp, effectiveTile, prepared.Trade, effectivePolicies[camp.Id]);
                var previewCamp = EconomicPlanner.Preview(planningCamp, effectiveEconomy, residents);
                var routes = ReachableKnownCosts(w, previewCamp, index);
                var site = ResolveTargetSite(w, previewCamp, policy, routes, out var route);
                if (site == null)
                {
                    if (!prepared.AutomatedCamps.Contains(camp.Id) && !acceptedEconomy.ContainsKey(camp.Id))
                        prepared.SanitizeStaleExpeditionPolicies.Add(camp.Id);
                    prepared.ExpeditionPreflightReports.Add(new ExpeditionReport
                    {
                        Camp = camp.Id,
                        Tile = policy.TargetTile,
                        Material = policy.TargetMaterial,
                        Status = "Cancelled",
                        Reason = "Target source is no longer reachable or legal"
                    });
                    continue;
                }

                ComputeFallbackBudget(w, camp, planningCamp, previewCamp, effectiveEconomy, policy,
                    residents, departing, acceptedActions, huntersByCamp, horizon, gatherRatePerWorker,
                    out int maxCrew, out int totalGatherers, out double consumptionRequired,
                    out double nonGathererFood, out double availGatherable,
                    out double estProtPlant, out double estProtAnimal, out double estProtClothing);

                var plan = PlanForCamp(w, previewCamp, site, route, maxCrew, double.PositiveInfinity,
                    previewCamp.Food, nonGathererFood, availGatherable, totalGatherers, gatherRatePerWorker,
                    consumptionRequired + estProtClothing, estProtPlant, estProtAnimal, years, out _);

                if (plan.Crew > 0)
                    prepared.ExpeditionPlans[camp.Id] = plan;
                else
                    prepared.ExpeditionPreflightReports.Add(ReportFromPlan(plan, 0, 0, 0, 0, 0));
            }
        }

        private static void ComputeFallbackBudget(
            WorldState w,
            Camp camp,
            Camp planningCamp,
            Camp previewCamp,
            EconomicIntent effectiveEconomy,
            ExpeditionPolicy policy,
            int residents,
            int departing,
            IReadOnlyDictionary<int, Order> acceptedActions,
            IReadOnlyDictionary<int, Hunter[]> huntersByCamp,
            TurnHorizon horizon,
            double gatherRatePerWorker,
            out int maxCrew,
            out int totalGatherers,
            out double consumptionRequired,
            out double nonGathererFood,
            out double availGatherable,
            out double estProtPlant,
            out double estProtAnimal,
            out double estProtClothing)
        {
            var cfg = w.Config;
            var expCfg = cfg.Expeditions;
            double years = horizon.Years;
            double intervals = horizon.ReferenceIntervals;

            int nonGatherers = effectiveEconomy?.Assignments?.Where(a => a != null && a.Role != WorkforceRoles.Gatherer).Sum(a => a.Population) ?? 0;
            totalGatherers = Math.Max(0, residents - nonGatherers);
            int localMaterialReserved = (int)Math.Ceiling(Math.Max(0, effectiveEconomy?.Labor?.MaterialGatherers ?? 0) - 1e-9);
            int uncommittedGatherers = Math.Max(0, totalGatherers - localMaterialReserved);
            int aboveMinimum = Math.Max(0, residents - cfg.MinimumCamp);
            int policyPct = Math.Min(policy.MaxCrewPercent, MaxCrewPercent(w));
            int policyCap = (int)Math.Floor(residents * Math.Min(expCfg.MaxExpeditionCrewFraction, policyPct / 100.0) + 1e-9);
            maxCrew = Math.Min(uncommittedGatherers, Math.Min(aboveMinimum, policyCap));

            int connectedHunters = 0;
            if (huntersByCamp != null && huntersByCamp.TryGetValue(camp.Id, out var hunters))
            {
                foreach (var hunter in hunters)
                {
                    acceptedActions.TryGetValue(hunter.Id, out var hunterAction);
                    int destination = hunterAction != null && hunterAction.Destination >= 0 ? hunterAction.Destination : hunter.Tile;
                    if (Supply.InRange(w, planningCamp, destination)) connectedHunters += hunter.Population;
                }
            }
            int foodConsumers = residents + departing + connectedHunters;
            consumptionRequired = foodConsumers * cfg.Consumption * intervals;

            nonGathererFood = 0;
            availGatherable = 0;
            if (CultivationEconomy.EconomyEnabled(w, previewCamp))
            {
                var d = CampProductionDemand.BuildPhysical(w, previewCamp, effectiveEconomy ?? EconomicIntent.From(previewCamp), false, false);
                int assignedFarmers = effectiveEconomy?.Assignments?.Where(a => a != null && a.Role == WorkforceRoles.Farmer).Sum(a => a.Population) ?? 0;
                int assignedFishers = effectiveEconomy?.Assignments?.Where(a => a != null && a.Role == WorkforceRoles.Fisher).Sum(a => a.Population) ?? 0;
                double farmHarvest = assignedFarmers > 0 ? Math.Min(d.TerrestrialAfterHerds, assignedFarmers * d.HarvestProductivity * gatherRatePerWorker) : 0;
                double fishCatch = d.FishingEnabled && d.FishingAccess != null && assignedFishers > 0
                    ? d.FishingAccess.CatchEnvelope(assignedFishers, Math.Max(0, previewCamp.Inventory.FishingTools)) : 0;
                double selectedPassive = Math.Min(d.SelectedFishingPassiveSupply, d.AquaticAfterHerds);
                nonGathererFood = d.ManagedFood.AnimalFood + farmHarvest + fishCatch;
                availGatherable = Math.Max(0, d.ForageAfterHerds - Math.Min(fishCatch, selectedPassive) - farmHarvest);
            }
            else
            {
                foreach (int t in w.Map.Radius(previewCamp.Tile, cfg.GatherRadius))
                    if (PassiveGathering.Eligible(w, previewCamp, t))
                        availGatherable += LazyEcology.AccessibleAvailability(w, t, horizon.StartDays, horizon.Days);
            }

            estProtPlant = 0;
            estProtAnimal = 0;
            estProtClothing = 0;
            if (CultivationEconomy.EconomyEnabled(w, previewCamp))
            {
                var recipes = NeolithicProduction.Recipes(cfg);
                var clothRecipe = recipes.FirstOrDefault(r => r.Good == CraftGood.Cloth);
                var animalRecipe = recipes.FirstOrDefault(r => r.Good == CraftGood.AnimalFabric);
                bool canCloth = clothRecipe != null && NeolithicProduction.RecipeAvailable(w, previewCamp, clothRecipe) && NeolithicProduction.Priority(previewCamp, CraftGood.Cloth) > 0;
                bool canAnimal = animalRecipe != null && NeolithicProduction.RecipeAvailable(w, previewCamp, animalRecipe) && NeolithicProduction.Priority(previewCamp, CraftGood.AnimalFabric) > 0;
                double clothNeed = residents * cfg.Neolithic.FabricConsumptionPerPersonTurn * years / cfg.Neolithic.ReferenceTurnYears;
                double clothHave = Math.Max(0, previewCamp.Inventory.Cloth - previewCamp.TradeExport(CraftGood.Cloth))
                    + Math.Max(0, previewCamp.Inventory.AnimalFabric - previewCamp.TradeExport(CraftGood.AnimalFabric));
                double clothMissing = Math.Max(0, clothNeed - clothHave);
                if (clothMissing > 1e-9)
                {
                    int assignedFarmersEst = effectiveEconomy?.Assignments?.Where(a => a != null && a.Role == WorkforceRoles.Farmer).Sum(a => a.Population) ?? 0;
                    bool plantCap = assignedFarmersEst > 0 || previewCamp.Inventory.Cloth > 1e-9;
                    bool portCap = previewCamp.Inventory.LightHousingUnits > 1e-9
                        || previewCamp.Inventory.AnimalFabric > 1e-9
                        || HerdingTooling.DomesticAnimals(w, previewCamp) > 0;
                    bool chooseCloth;
                    if (canCloth && !canAnimal) chooseCloth = true;
                    else if (!canCloth && canAnimal) chooseCloth = false;
                    else if (canCloth && canAnimal)
                    {
                        if (plantCap) chooseCloth = true;
                        else if (portCap) chooseCloth = false;
                        else
                        {
                            double pCloth = NeolithicProduction.Priority(previewCamp, CraftGood.Cloth);
                            double pAnimal = NeolithicProduction.Priority(previewCamp, CraftGood.AnimalFabric);
                            chooseCloth = Math.Abs(pCloth - pAnimal) > 1e-9 ? pCloth > pAnimal : previewCamp.PlantFood >= previewCamp.AnimalFood;
                        }
                    }
                    else chooseCloth = false;

                    if (canCloth && chooseCloth)
                    {
                        estProtPlant = clothMissing * cfg.Neolithic.PlantFoodPerFabricUnit;
                        estProtClothing = estProtPlant;
                    }
                    else if (canAnimal)
                    {
                        estProtAnimal = clothMissing * animalRecipe.AnimalFood;
                        estProtClothing = estProtAnimal;
                    }
                }
                if (canAnimal && NeolithicProduction.AnimalTextileNeedApplies(w, previewCamp))
                {
                    double endDays = w.Days + years * cfg.DaysPerYear;
                    var shelterPreview = previewCamp.WithPrivateInventory();
                    NeolithicProduction.DepreciateHousing(w, shelterPreview, years);
                    double tentFabric = NeolithicProduction.PortableShelterFabricNeed(w, shelterPreview, residents, years, endDays);
                    if (tentFabric > 1e-9)
                    {
                        double tentFood = tentFabric * animalRecipe.AnimalFood;
                        estProtAnimal += tentFood;
                        estProtClothing += tentFood;
                    }
                }
            }
        }

        // Aligns a prepared expedition plan with authoritative TurnNeeds protected feedstocks so
        // ComputeNeeds' OpeningCampFood/FeedstockGaps and ExpeditionEconomy.Open agree exactly.
        internal static bool ReconcilePlanWithNeeds(WorldState w, Camp planningCamp, ExpeditionPlan plan, TurnNeeds need, out bool cancelled)
        {
            cancelled = false;
            if (!Enabled(w) || planningCamp == null || plan == null || plan.Crew <= 0 || need == null) return false;
            double protPlant = Math.Max(0, plan.ProtectedPlantFood);
            double protAnimal = Math.Max(0, plan.ProtectedAnimalFood);
            if (need.ProtectedClothing || need.PlantClothingFeedstock > 0 || need.AnimalClothingFeedstock > 0)
            {
                protPlant = Math.Max(protPlant, Math.Max(0, need.PlantClothingFeedstock));
                protAnimal = Math.Max(protAnimal, Math.Max(0, need.AnimalClothingFeedstock));
            }
            plan.ProtectedPlantFood = protPlant;
            plan.ProtectedAnimalFood = protAnimal;

            bool hasParts = plan.PaymentParts != null && plan.PaymentParts.Length == 3;
            bool violatesPlant = hasParts && plan.PaymentParts[0] > 1e-12 && planningCamp.PlantFood - plan.PaymentParts[0] < protPlant - 1e-8;
            bool violatesAnimal = hasParts && plan.PaymentParts[1] > 1e-12 && planningCamp.AnimalFood - plan.PaymentParts[1] < protAnimal - 1e-8;
            if (hasParts && !violatesPlant && !violatesAnimal) return false;

            var expCfg = w.Config.Expeditions;
            double freeOpening = Math.Max(0, Math.Max(0, planningCamp.PlantFood) - protPlant)
                + Math.Max(0, Math.Max(0, planningCamp.AnimalFood) - protAnimal)
                + Math.Max(0, planningCamp.AquaticFood);
            double endurance = 1.0 + expCfg.PotteryCarryBonus * plan.PotteryCoverage;
            double provPerCrew = plan.Years * expCfg.ExtraProvisionFoodPerWorkerYear * plan.EffectiveDistance / endurance;
            int crew = plan.Crew;
            if (provPerCrew > 1e-12 && freeOpening + 1e-9 < crew * provPerCrew)
                crew = Math.Min(crew, Math.Max(0, (int)Math.Floor(freeOpening / provPerCrew + 1e-9)));

            if (crew <= 0)
            {
                plan.Crew = 0;
                plan.RequestedGross = 0;
                plan.PlannedDelivered = 0;
                plan.ProvisionFood = 0;
                plan.InitialProvisionFood = 0;
                plan.PaymentParts = new double[3];
                plan.Status = "Cancelled";
                plan.Reason = "Insufficient food surplus for expedition provisions";
                cancelled = true;
                return true;
            }

            if (crew != plan.Crew)
            {
                double ratio = (double)crew / plan.Crew;
                plan.Crew = crew;
                plan.RequestedGross *= ratio;
                plan.PlannedDelivered *= ratio;
                plan.ProvisionFood = crew * provPerCrew;
            }
            double[] parts = ComputePaymentParts(planningCamp.PlantFood, planningCamp.AnimalFood, planningCamp.AquaticFood,
                plan.ProvisionFood, protPlant, protAnimal);
            plan.PaymentParts = parts;
            plan.ProvisionFood = parts[0] + parts[1] + parts[2];
            plan.InitialProvisionFood = plan.ProvisionFood;
            return true;
        }

        internal static void Open(WorldState w, PreparedTurn prepared, TurnRecord record)
        {
            foreach (var c in w.Camps) c.ExpeditionRuntime = null;
            if (!Enabled(w) || prepared == null) return;

            var campsById = w.Camps.ToDictionary(c => c.Id);
            foreach (int staleCampId in prepared.SanitizeStaleExpeditionPolicies.OrderBy(id => id))
            {
                if (!campsById.TryGetValue(staleCampId, out var camp) || camp.ExpeditionPolicy == null) continue;
                var legal = LegalSites(w, camp);
                camp.ExpeditionPolicy = SanitizePolicy(camp.ExpeditionPolicy, true, MaxCrewPercent(w), legal);
            }

            if (prepared.ExpeditionPreflightReports.Count > 0)
            {
                record.ExpeditionReports ??= new List<ExpeditionReport>();
                for (int i = 0; i < prepared.ExpeditionPreflightReports.Count; i++)
                    record.ExpeditionReports.Add(prepared.ExpeditionPreflightReports[i].Copy());
            }

            var cfg = w.Config;
            var expCfg = cfg.Expeditions;
            foreach (var planned in prepared.ExpeditionPlans.Values.OrderBy(p => p.Camp))
            {
                var plan = planned.Copy();
                if (!campsById.TryGetValue(plan.Camp, out var c) || c.Population <= 0
                    || c.Tile != plan.Home || prepared.AbandoningVillages.Contains(c.Id))
                {
                    record.ExpeditionReports ??= new List<ExpeditionReport>();
                    record.ExpeditionReports.Add(ReportFromPlan(plan, 0, 0, 0, 0, 0, "Cancelled", "Camp moved or no longer active"));
                    continue;
                }

                int totalGatherers = Math.Max(0, c.GathererPopulation + CultivationEconomy.Workers(c, WorkforceRoles.Gatherer));
                int aboveMin = Math.Max(0, c.Population - cfg.MinimumCamp);
                int policyPct = Math.Min(Policy(w, c).MaxCrewPercent, MaxCrewPercent(w));
                int policyCap = (int)Math.Floor(c.Population * Math.Min(expCfg.MaxExpeditionCrewFraction, policyPct / 100.0) + 1e-9);
                int maxLiveCrew = Math.Min(totalGatherers, Math.Min(aboveMin, policyCap));
                int crew = Math.Min(plan.Crew, maxLiveCrew);

                double protPlant = Math.Max(0, plan.ProtectedPlantFood);
                double protAnimal = Math.Max(0, plan.ProtectedAnimalFood);
                if (prepared.Needs.TryGetValue(c.Id, out var need) && need != null
                    && (need.ProtectedClothing || need.PlantClothingFeedstock > 0 || need.AnimalClothingFeedstock > 0))
                {
                    protPlant = Math.Max(protPlant, Math.Max(0, need.PlantClothingFeedstock));
                    protAnimal = Math.Max(protAnimal, Math.Max(0, need.AnimalClothingFeedstock));
                }
                plan.ProtectedPlantFood = protPlant;
                plan.ProtectedAnimalFood = protAnimal;
                double freeOpening = Math.Max(0, Math.Max(0, c.PlantFood) - protPlant)
                    + Math.Max(0, Math.Max(0, c.AnimalFood) - protAnimal)
                    + Math.Max(0, c.AquaticFood);

                double endurance = 1.0 + expCfg.PotteryCarryBonus * plan.PotteryCoverage;
                double provPerCrew = plan.Years * expCfg.ExtraProvisionFoodPerWorkerYear * plan.EffectiveDistance / endurance;
                if (provPerCrew > 1e-12 && freeOpening + 1e-9 < crew * provPerCrew)
                    crew = Math.Min(crew, Math.Max(0, (int)Math.Floor(freeOpening / provPerCrew + 1e-9)));

                if (crew <= 0)
                {
                    plan.Crew = 0;
                    plan.RequestedGross = 0;
                    plan.PlannedDelivered = 0;
                    plan.ProvisionFood = 0;
                    plan.InitialProvisionFood = 0;
                    record.ExpeditionReports ??= new List<ExpeditionReport>();
                    record.ExpeditionReports.Add(ReportFromPlan(plan, 0, 0, 0, 0, 0, "Cancelled",
                        maxLiveCrew <= 0 ? "No uncommitted gatherer crew available" : "Insufficient food surplus for expedition provisions"));
                    continue;
                }

                bool scaled = crew != plan.Crew;
                if (scaled)
                {
                    double ratio = (double)crew / plan.Crew;
                    plan.Crew = crew;
                    plan.RequestedGross *= ratio;
                    plan.PlannedDelivered *= ratio;
                    plan.ProvisionFood = crew * provPerCrew;
                }

                double[] parts;
                bool usePlannedParts = !scaled
                    && plan.PaymentParts != null && plan.PaymentParts.Length == 3
                    && c.PlantFood + 1e-8 >= plan.PaymentParts[0]
                    && c.AnimalFood + 1e-8 >= plan.PaymentParts[1]
                    && c.AquaticFood + 1e-8 >= plan.PaymentParts[2]
                    && (plan.PaymentParts[0] <= 1e-12 || c.PlantFood - plan.PaymentParts[0] >= protPlant - 1e-8)
                    && (plan.PaymentParts[1] <= 1e-12 || c.AnimalFood - plan.PaymentParts[1] >= protAnimal - 1e-8);
                if (usePlannedParts)
                {
                    parts = new[]
                    {
                        Math.Min(c.PlantFood, plan.PaymentParts[0]),
                        Math.Min(c.AnimalFood, plan.PaymentParts[1]),
                        Math.Min(c.AquaticFood, plan.PaymentParts[2])
                    };
                }
                else
                {
                    parts = ComputePaymentParts(c.PlantFood, c.AnimalFood, c.AquaticFood, plan.ProvisionFood, protPlant, protAnimal);
                }

                c.PlantFood = Math.Max(0, c.PlantFood - parts[0]);
                c.AnimalFood = Math.Max(0, c.AnimalFood - parts[1]);
                c.AquaticFood = Math.Max(0, c.AquaticFood - parts[2]);
                plan.PaymentParts = parts;
                plan.ProvisionFood = parts[0] + parts[1] + parts[2];
                plan.InitialProvisionFood = plan.ProvisionFood;
                plan.Status = "Active";
                c.ExpeditionRuntime = plan;
            }
            CanonicalizeReports(record);
        }

        // Post-harvest, pre-meal food margin guard (called in GenerationalEconomy after ResolveManagedHerds,
        // before PlanGrowth & SustainGeneration). Guarantees meals and ProtectedClothing are never starved,
        // while allowing warm wet zero-Pot camps to fund expeditions from healthy turn harvests.
        internal static void VerifyFoodMargin(WorldState w, Dictionary<int, TurnNeeds> needs, TurnRecord record)
        {
            if (!Enabled(w)) return;
            foreach (var c in w.Camps.OrderBy(camp => camp.Id))
            {
                var plan = c.ExpeditionRuntime;
                if (plan == null || plan.Crew <= 0 || plan.Home != c.Tile) continue;
                if (needs == null || !needs.TryGetValue(c.Id, out var need) || need == null) continue;

                double protPlant = need.ProtectedClothing ? Math.Max(0, need.PlantClothingFeedstock) : 0;
                double protAnimal = need.ProtectedClothing ? Math.Max(0, need.AnimalClothingFeedstock) : 0;
                double protectedFood = Math.Max(0, need.ConsumptionRequired) + protPlant + protAnimal;
                double currentEscrow = plan.PaymentParts[0] + plan.PaymentParts[1] + plan.PaymentParts[2];
                if (!(currentEscrow > 1e-12)) continue;

                double totalDeficit = Math.Max(0, protectedFood - c.Food);
                double plantDeficit = Math.Max(0, protPlant - c.PlantFood);
                double animalDeficit = Math.Max(0, protAnimal - c.AnimalFood);
                if (totalDeficit <= 1e-9 && plantDeficit <= 1e-9 && animalDeficit <= 1e-9) continue;

                double reqRefundFrac = 0;
                if (totalDeficit > 1e-9) reqRefundFrac = Math.Max(reqRefundFrac, totalDeficit / currentEscrow);
                if (plantDeficit > 1e-9 && plan.PaymentParts[0] > 1e-12)
                    reqRefundFrac = Math.Max(reqRefundFrac, plantDeficit / plan.PaymentParts[0]);
                if (animalDeficit > 1e-9 && plan.PaymentParts[1] > 1e-12)
                    reqRefundFrac = Math.Max(reqRefundFrac, animalDeficit / plan.PaymentParts[1]);

                double keepFrac = Math.Max(0, 1.0 - reqRefundFrac);
                int affordCrew = Math.Min(plan.Crew, Math.Max(0, (int)Math.Floor(plan.Crew * keepFrac + 1e-9)));
                if (affordCrew == plan.Crew) continue;

                double actualKeepFrac = plan.Crew > 0 ? (double)affordCrew / plan.Crew : 0;
                double refundFrac = Math.Max(0, 1.0 - actualKeepFrac);
                double refP = plan.PaymentParts[0] * refundFrac;
                double refA = plan.PaymentParts[1] * refundFrac;
                double refQ = plan.PaymentParts[2] * refundFrac;
                double refunded = refP + refA + refQ;

                c.PlantFood += refP;
                c.AnimalFood += refA;
                c.AquaticFood += refQ;
                var demo = record.Demographics.FirstOrDefault(d => d.Camp == c.Id);
                if (demo != null) demo.TradeFood += refunded;

                plan.PaymentParts[0] = Math.Max(0, plan.PaymentParts[0] - refP);
                plan.PaymentParts[1] = Math.Max(0, plan.PaymentParts[1] - refA);
                plan.PaymentParts[2] = Math.Max(0, plan.PaymentParts[2] - refQ);
                plan.ProvisionFood = plan.PaymentParts[0] + plan.PaymentParts[1] + plan.PaymentParts[2];
                plan.MarginRefundedFood += refunded;

                if (affordCrew <= 0)
                {
                    plan.Crew = 0;
                    plan.AwayFraction = 0;
                    plan.RequestedGross = 0;
                    plan.PlannedDelivered = 0;
                    c.ExpeditionRuntime = null;
                    record.ExpeditionReports ??= new List<ExpeditionReport>();
                    record.ExpeditionReports.Add(ReportFromPlan(plan, 0, 0, 0, plan.MarginRefundedFood, 0,
                        "Cancelled", "Insufficient post-meal food surplus"));
                }
                else
                {
                    plan.Crew = affordCrew;
                    plan.RequestedGross *= actualKeepFrac;
                    plan.PlannedDelivered *= actualKeepFrac;
                }
            }
            CanonicalizeReports(record);
        }

        // Step 4b of the 3-step material barrier: resolve all active Perform Expedition plans
        // with proportional finite-stock contention, zero entity-ID bias, Wood materialization,
        // Camp.Inventory crediting, unused food refunds, MaterialKnowledge refresh, and canonical reports.
        internal static Dictionary<int, (double Stone, double Clay, double Wood, double Copper)> Resolve(
            WorldState w, TurnRecord record, TurnHorizon horizon, Action<int> touch)
        {
            var deliveredByCamp = new Dictionary<int, (double Stone, double Clay, double Wood, double Copper)>();
            if (!Enabled(w)) return deliveredByCamp;
            using var profile = PhaseProfile.Scope("Expedition.Resolve");

            var active = new List<(Camp Camp, ExpeditionPlan Plan)>();
            foreach (var c in w.Camps.OrderBy(camp => camp.Id))
            {
                var p = c.ExpeditionRuntime;
                if (c.Population > 0 && p != null && p.Crew > 0 && p.Home == c.Tile && p.RequestedGross > 1e-12)
                    active.Add((c, p));
            }
            if (active.Count == 0) return deliveredByCamp;

            double days = record.StartDays + record.Duration;
            var accessIndex = MaterialAccessIndex.For(w);
            if (w.MaterialKnowledge == null) w.MaterialKnowledge = new List<MaterialKnowledge>();
            var knowledgeByKey = new Dictionary<(int Society, string Source, int Tile), MaterialKnowledge>(w.MaterialKnowledge.Count);
            for (int i = 0; i < w.MaterialKnowledge.Count; i++)
            {
                var k = w.MaterialKnowledge[i];
                if (k == null || string.IsNullOrEmpty(k.Source)) continue;
                var key = (k.Society, k.Source, k.Tile);
                if (!knowledgeByKey.ContainsKey(key)) knowledgeByKey[key] = k;
            }
            bool knowledgeAdded = false;

            // Snapshot opening remaining once per deposit body SourceId before debiting any tile group,
            // guaranteeing exact multi-tile conservation with zero tile-order bias.
            var openingBodyRemaining = new Dictionary<string, double>(StringComparer.Ordinal);
            var groups = active
                .GroupBy(x => (x.Plan.SourceId, x.Plan.Tile, x.Plan.Material))
                .OrderBy(g => g.Key.Tile)
                .ThenBy(g => (int)g.Key.Material)
                .ThenBy(g => g.Key.SourceId, StringComparer.Ordinal)
                .ToArray();

            var knowledgeUpdates = new List<(string SourceId, int Tile, MaterialId Material, bool IsBody, double Share, double FallbackRemaining, int[] Societies)>(groups.Length);

            for (int gi = 0; gi < groups.Length; gi++)
            {
                var key = groups[gi].Key;
                string sourceId = key.SourceId;
                int tile = key.Tile;
                MaterialId material = key.Material;
                var members = groups[gi].OrderBy(x => x.Camp.Id).ToArray();

                bool isBody = sourceId != null && sourceId.StartsWith("body:", StringComparison.Ordinal);
                double initial = 0, share = 1.0, groupCap = 0, stateBefore = 0;
                MaterialSourceState state = MaterialEconomy.SourceState(w, sourceId);

                if (w.Resources != null)
                {
                    if (!isBody)
                    {
                        initial = w.Resources.SurfaceAccessible(tile, material);
                        if (initial > 0)
                        {
                            if (material == MaterialId.Wood)
                            {
                                touch?.Invoke(tile);
                                LazyEcology.MaterializeEcology(w, tile, days);
                                state = MaterialEconomy.SourceState(w, sourceId);
                                double woodInitial = state != null ? state.Initial : initial;
                                double woodCap = Math.Min(woodInitial, MaterialEconomy.WoodCapacity(woodInitial, w.Tiles[tile], new EcologyView(w.Tiles[tile]), w.Config));
                                stateBefore = state != null ? Math.Min(Math.Max(0, state.Remaining), woodCap) : woodCap;
                                groupCap = Math.Max(0, stateBefore);
                            }
                            else
                            {
                                stateBefore = state != null ? Math.Max(0, state.Remaining) : initial;
                                groupCap = Math.Max(0, stateBefore);
                            }
                        }
                    }
                    else
                    {
                        long bodyId = ParseBodyId(sourceId);
                        if (bodyId >= 0)
                        {
                            var exposed = accessIndex.ExposedSitesAt(tile);
                            double local = 0, total = 0;
                            DepositBody matchedBody = null;
                            for (int si = 0; si < exposed.Length; si++)
                            {
                                var body = exposed[si].Body;
                                var site = exposed[si].Site;
                                if (body == null || body.Id != bodyId || site.Exposure <= 0 || site.Burial == BurialDepth.Deep) continue;
                                matchedBody = body;
                                local += w.Resources.AccessibleAt(body, site, material);
                            }
                            if (matchedBody != null && local > 0)
                            {
                                total = accessIndex.Total(matchedBody, material);
                                if (total > 0)
                                {
                                    initial = total;
                                    share = Math.Min(1.0, local / total);
                                    if (!openingBodyRemaining.TryGetValue(sourceId, out double bodyOpening))
                                    {
                                        bodyOpening = state != null ? Math.Max(0, state.Remaining) : total;
                                        openingBodyRemaining[sourceId] = bodyOpening;
                                    }
                                    stateBefore = state != null ? Math.Max(0, state.Remaining) : total;
                                    groupCap = Math.Min(stateBefore, Math.Max(0, bodyOpening * share));
                                }
                            }
                        }
                    }
                }

                // Sum RequestedGross sorted ascending (independent of Camp.Id / Player order)
                // for exact floating-point invariance under entity-ID and player-ID swaps.
                var sortedReqs = new double[members.Length];
                for (int i = 0; i < members.Length; i++) sortedReqs[i] = members[i].Plan.RequestedGross;
                Array.Sort(sortedReqs);
                double totalRequested = 0;
                for (int i = 0; i < sortedReqs.Length; i++) totalRequested += sortedReqs[i];

                bool contested = totalRequested > groupCap + 1e-9;
                var realized = new double[members.Length];
                if (groupCap > 1e-12 && totalRequested > 1e-12)
                {
                    if (totalRequested > groupCap)
                    {
                        for (int i = 0; i < members.Length; i++)
                            realized[i] = groupCap * (members[i].Plan.RequestedGross / totalRequested);
                        var sortedReal = (double[])realized.Clone();
                        Array.Sort(sortedReal);
                        double sumReal = 0;
                        for (int i = 0; i < sortedReal.Length; i++) sumReal += sortedReal[i];
                        if (sumReal > groupCap && sumReal > 1e-12)
                        {
                            double fix = groupCap / sumReal;
                            for (int i = 0; i < members.Length; i++) realized[i] *= fix;
                        }
                    }
                    else
                    {
                        for (int i = 0; i < members.Length; i++) realized[i] = members[i].Plan.RequestedGross;
                    }
                }

                for (int i = 0; i < members.Length; i++)
                {
                    double g = realized[i];
                    if (g <= 1e-12 || g * (1.0 - members[i].Plan.LossRate) <= 1e-12)
                        realized[i] = 0;
                }

                var sortedFinal = (double[])realized.Clone();
                Array.Sort(sortedFinal);
                double totalDebited = 0;
                for (int i = 0; i < sortedFinal.Length; i++) totalDebited += sortedFinal[i];
                totalDebited = Math.Min(stateBefore, Math.Min(groupCap, totalDebited));

                double runningBefore = stateBefore;
                if (totalDebited > 1e-12)
                {
                    if (state == null)
                    {
                        state = new MaterialSourceState
                        {
                            Id = sourceId,
                            Material = material,
                            Initial = initial,
                            Remaining = stateBefore,
                            LastDays = days
                        };
                        w.MaterialSources.Add(state);
                        MaterialEconomy.RegisterSourceState(w, state);
                    }
                    state.Remaining = Math.Max(0, stateBefore - totalDebited);
                    state.LastDays = days;
                }

                var societies = new int[members.Length];
                for (int i = 0; i < members.Length; i++) societies[i] = members[i].Camp.SocietyId;
                knowledgeUpdates.Add((sourceId, tile, material, isBody, share, Math.Max(0, stateBefore - totalDebited), societies));

                record.ExpeditionReports ??= new List<ExpeditionReport>();
                for (int i = 0; i < members.Length; i++)
                {
                    var camp = members[i].Camp;
                    var plan = members[i].Plan;
                    double gross = realized[i];
                    if (gross > 1e-12)
                    {
                        double receiptAfter = Math.Max(0, runningBefore - gross);
                        double receiptAmount = runningBefore - receiptAfter;
                        double rate = Math.Max(1e-9, SpecialistProductivity.ExtractionRate(w, camp, material, WorkforceRoles.Gatherer));
                        record.MaterialTransfers.Add(new MaterialReceipt
                        {
                            Camp = camp.Id,
                            Society = camp.SocietyId,
                            Tile = tile,
                            Source = sourceId,
                            Material = material,
                            Role = "Expedition",
                            Amount = receiptAmount,
                            Before = runningBefore,
                            After = receiptAfter,
                            WorkerIntervals = receiptAmount / rate,
                            Days = days
                        });
                        runningBefore = receiptAfter;
                        if (material == MaterialId.Wood)
                            EcologicalPressure.RecordMaterialExtraction(tile, camp.Id, "Timber extraction", "Wood", plan.RequestedGross, gross, record);
                    }

                    double delivered = gross * (1.0 - plan.LossRate);
                    double transitLoss = Math.Max(0, gross - delivered);
                    if (delivered > 1e-12)
                    {
                        if (material == MaterialId.Stone) camp.Inventory.Stone += delivered;
                        else if (material == MaterialId.Clay) camp.Inventory.Clay += delivered;
                        else if (material == MaterialId.Wood) camp.Inventory.Wood += delivered;
                        else if (material == MaterialId.Copper) camp.Inventory.CopperOre += delivered;

                        deliveredByCamp.TryGetValue(camp.Id, out var prevDeliv);
                        if (material == MaterialId.Stone) prevDeliv.Stone += delivered;
                        else if (material == MaterialId.Clay) prevDeliv.Clay += delivered;
                        else if (material == MaterialId.Wood) prevDeliv.Wood += delivered;
                        else if (material == MaterialId.Copper) prevDeliv.Copper += delivered;
                        deliveredByCamp[camp.Id] = prevDeliv;
                    }

                    double fillRatio = plan.RequestedGross > 1e-12 ? Numbers.Clamp(gross / plan.RequestedGross, 0, 1) : 0;
                    double refundFrac = Math.Max(0, 1.0 - fillRatio);
                    double refP = plan.PaymentParts[0] * refundFrac;
                    double refA = plan.PaymentParts[1] * refundFrac;
                    double refQ = plan.PaymentParts[2] * refundFrac;
                    double refunded = refP + refA + refQ;
                    if (refunded > 1e-12)
                    {
                        camp.PlantFood += refP;
                        camp.AnimalFood += refA;
                        camp.AquaticFood += refQ;
                        var demo = record.Demographics.FirstOrDefault(d => d.Camp == camp.Id);
                        if (demo != null) demo.TradeFood += refunded;
                    }

                    string status = gross <= 1e-12 ? "Exhausted" : (contested ? "Contested" : "Completed");
                    string reason = gross <= 1e-12 ? "Source exhausted on arrival" : (contested ? "Shared finite source proportionally" : "");
                    double hazard = PhysicalDemography.Enabled(w.Config) ? AdditionalMortality(w, camp) : 0;
                    record.ExpeditionReports.Add(ReportFromPlan(plan, gross, delivered, transitLoss,
                        plan.MarginRefundedFood + refunded, hazard, status, reason));
                }
            }

            // Refresh MaterialKnowledge after all Step 4b groups have finished debiting so multi-tile
            // DepositBody tiles always record their true final end-of-Step-4b ObservedBand with zero tile-order bias.
            for (int ui = 0; ui < knowledgeUpdates.Count; ui++)
            {
                var u = knowledgeUpdates[ui];
                double postTileAvailable;
                if (u.IsBody)
                {
                    var finalState = MaterialEconomy.SourceState(w, u.SourceId);
                    double finalRemaining = finalState != null ? Math.Max(0, finalState.Remaining) : u.FallbackRemaining;
                    postTileAvailable = Math.Max(0, finalRemaining * u.Share);
                }
                else
                {
                    postTileAvailable = u.FallbackRemaining;
                }
                int postBand = MaterialQuantityBand(postTileAvailable);
                for (int si = 0; si < u.Societies.Length; si++)
                    UpsertMaterialKnowledge(w, knowledgeByKey, u.Societies[si], u.SourceId, u.Tile, u.Material, days, postBand, ref knowledgeAdded);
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

            CanonicalizeReports(record);
            return deliveredByCamp;
        }

        internal static void CanonicalizeReports(TurnRecord record)
        {
            if (record?.ExpeditionReports == null) return;
            if (record.ExpeditionReports.Count == 0) { record.ExpeditionReports = null; return; }
            record.ExpeditionReports.Sort((a, b) =>
            {
                int cmp = a.Camp.CompareTo(b.Camp);
                if (cmp != 0) return cmp;
                cmp = a.Tile.CompareTo(b.Tile);
                if (cmp != 0) return cmp;
                cmp = ((int)a.Material).CompareTo((int)b.Material);
                if (cmp != 0) return cmp;
                return string.Compare(a.Source ?? "", b.Source ?? "", StringComparison.Ordinal);
            });
        }

        private static long ParseBodyId(string sourceId)
        {
            if (string.IsNullOrEmpty(sourceId) || !sourceId.StartsWith("body:", StringComparison.Ordinal)) return -1;
            int secondColon = sourceId.IndexOf(':', 5);
            if (secondColon <= 5) return -1;
            return long.TryParse(sourceId.Substring(5, secondColon - 5), NumberStyles.Integer, CultureInfo.InvariantCulture, out long id)
                ? id : -1;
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
            using var profile = PhaseProfile.Scope("InformationNeeds");
            var cfg = w.Config;
            var expCfg = cfg.Expeditions;
            var needs = new List<InformationNeed>(7);
            var ownedHerds = w.Herds == null
                ? Array.Empty<Herd>()
                : w.Herds.Where(h => h != null && h.DomesticCamp == c.Id && h.Animals > 0).ToArray();
            var society = c.People;
            var surveyMemory = society?.SurveyMemory;
            double maxSurveyAgeDays = expCfg.SurveyMemoryYears * cfg.DaysPerYear + 1e-8;

            // 1. MaterialSearch (Stone | Clay | Wood | Copper)
            if (CultivationEconomy.EconomyEnabled(w, c))
            {
                bool copperActive = CopperEconomy.Enabled(w, c);
                double accStone, accClay, accWood, accCopper = 0;
                if (alloc != null)
                {
                    accStone = Math.Max(0, alloc.AccessibleStone);
                    accClay = Math.Max(0, alloc.AccessibleClay);
                    accWood = Math.Max(0, alloc.AccessibleWood);
                    if (copperActive)
                    {
                        var local = MaterialEconomy.KnownSources(w, c, w.Days);
                        for (int i = 0; i < local.Length; i++)
                            if (local[i].Material == MaterialId.Copper) accCopper += Math.Max(0, local[i].Available);
                    }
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
                        else if (copperActive && src.Material == MaterialId.Copper) accCopper += Math.Max(0, src.Available);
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

                double reqStone = 0, reqClay = 0, reqWood = 0, reqConstruction = 0, reqCopper = 0;
                bool blockStone = false, blockClay = false, blockWood = false, blockCopper = false;
                bool highClassStone = false, highClassClay = false, highClassWood = false, highClassCopper = false;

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
                        if (copperActive && q.Bundle.Outputs.TryGetValue(CraftGood.CopperSmelting, out double smeltPerUnit) && smeltPerUnit > 0)
                        {
                            reqCopper += smeltPerUnit * cfg.Chalcolithic.OrePerIngot * q.Units;
                            if (q.Unmet == "material shortage" && q.Granted + 1e-6 < q.Units) blockCopper = true;
                            if (q.Class == DemandController.ServiceClass.Protected || q.Class == DemandController.ServiceClass.Continuity)
                                highClassCopper = true;
                        }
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

                if (copperActive && accCopper <= 1e-9 && c.Inventory.CopperOre < 4.0 && c.Inventory.CopperIngots < 2.0)
                {
                    var ch = cfg.Chalcolithic;
                    double targetTools = CopperEconomy.TargetCopperTools(w, c, cfg.TurnDays / cfg.DaysPerYear, c.Population);
                    double missingTools = Math.Max(0, targetTools - c.Inventory.CopperTools);
                    double domesticOreNeed = Math.Max(4.0, missingTools * ch.IngotsPerCopperTool * ch.OrePerIngot);
                    reqCopper = Math.Max(reqCopper, domesticOreNeed);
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
                    urgency = mat == MaterialId.Copper
                        ? Numbers.Clamp(urgency, 0.32, 0.72)
                        : Numbers.Clamp(urgency, 0.10, 1.0);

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
                if (copperActive)
                    EvaluateMaterial(MaterialId.Copper, c.Inventory.CopperOre, accCopper, reqCopper, blockCopper, highClassCopper, activeRecipe: true);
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
                    CopperEconomy.RecordProspecting(w, society, hunter, record);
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
                            double observedQty;
                            if (matDef.Id == MaterialId.Wood)
                            {
                                observedQty = ProjectSurfaceWoodAvailable(w, tile, surfaceQty, w.Days);
                            }
                            else
                            {
                                observedQty = surfaceQty;
                                var state = accessIndex.State(sourceId);
                                if (state != null) observedQty = Math.Max(0, state.Remaining);
                            }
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
                        && (policy.TargetTile < 0 || policy.TargetTile >= tileCount || !IsExpeditionMaterial(w, camp, policy.TargetMaterial)))
                        throw new InvalidOperationException("Expedition target policy requires a valid tile and extractable expedition material.");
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
                    if (hunter.ScoutObjective != ScoutObjective.None && hunter.EconomicTransitionRecall)
                        throw new InvalidOperationException("Active scout hunter cannot be tagged for EconomicTransitionRecall.");
                    if (hunter.ScoutExcursionTurns < 0)
                        throw new InvalidOperationException("Invalid hunter scout excursion turns.");
                }
            }

            if (w.Societies != null)
            {
                foreach (var society in w.Societies)
                {
                    if (society?.SurveyMemory == null) continue;
                    if (w.Config?.Expeditions != null && society.SurveyMemory.Count > w.Config.Expeditions.MaxSurveyEntriesPerSociety)
                        throw new InvalidOperationException("Society survey memory exceeds configured maximum.");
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
                var seenKnowledge = new HashSet<(int, string, int)>();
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
                    if (!seenKnowledge.Add((entry.Society, entry.Source, entry.Tile)))
                        throw new InvalidOperationException("Duplicate material knowledge entry.");
                }
            }

            if (w.History != null)
            {
                foreach (var turn in w.History)
                {
                    if (turn?.ExpeditionReports == null) continue;
                    foreach (var r in turn.ExpeditionReports)
                    {
                        if (r == null
                            || r.Tile < 0 || r.Tile >= tileCount
                            || !Enum.IsDefined(typeof(MaterialId), r.Material)
                            || r.Distance < 0
                            || r.Crew < 0
                            || !ExpeditionSettings.Finite(r.EffectiveDistance) || r.EffectiveDistance < 0
                            || !ExpeditionSettings.Finite(r.RequestedGross) || r.RequestedGross < 0
                            || !ExpeditionSettings.Finite(r.RealizedGross) || r.RealizedGross < 0
                            || !ExpeditionSettings.Finite(r.Delivered) || r.Delivered < 0
                            || !ExpeditionSettings.Finite(r.TransitLoss) || r.TransitLoss < 0
                            || !ExpeditionSettings.Finite(r.ProvisionFood) || r.ProvisionFood < 0
                            || !ExpeditionSettings.Finite(r.RefundedFood) || r.RefundedFood < 0
                            || !ExpeditionSettings.Finite(r.HazardMortalityAdded) || r.HazardMortalityAdded < 0
                            || !ExpeditionSettings.Finite(r.WorkFraction) || r.WorkFraction < 0.0 || r.WorkFraction > 1.0 + 1e-8)
                            throw new InvalidOperationException("Invalid expedition report.");
                    }
                }
            }
        }
    }
}
