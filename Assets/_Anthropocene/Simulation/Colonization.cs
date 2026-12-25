using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Anthropocene.Simulation
{
    public enum ColonyCharter { AutonomousClient = 0, IntegratedCore = 1 }
    public enum ColonySiteKind { Fertile = 0, River = 1, Coastal = 2, Copper = 3 }

    [Serializable]
    public sealed class ColonySiteTarget
    {
        public int Tile;
        public int AllowedCharterMask;
        public int HexDistance;
        public ColonySiteKind Kind;
        public double Quality;
        public double EffectiveDistance;
        public bool RiverCorridor;
        public bool SailingCorridor;
        public int CopperBand;

        public ColonySiteTarget Copy() => new ColonySiteTarget
        {
            Tile = Tile,
            AllowedCharterMask = AllowedCharterMask,
            HexDistance = HexDistance,
            Kind = Kind,
            Quality = Quality,
            EffectiveDistance = EffectiveDistance,
            RiverCorridor = RiverCorridor,
            SailingCorridor = SailingCorridor,
            CopperBand = CopperBand
        };
    }

    [Serializable]
    public sealed class ColonyReport
    {
        public int Turn;
        public int FounderCamp;
        public int ColonyCamp;
        public int FounderSociety;
        public int ColonySociety;
        public int ColonyPlayer;
        public int Tile;
        public int FounderBefore;
        public int Colonists;
        public int AnimalsMoved;
        public ColonyCharter RequestedCharter;
        public ColonyCharter CommittedCharter;
        public string PoliticalOutcome;
        public double EffectiveDistance;
        public bool RiverCorridor;
        public bool SailingCorridor;

        public ColonyReport Copy() => new ColonyReport
        {
            Turn = Turn,
            FounderCamp = FounderCamp,
            ColonyCamp = ColonyCamp,
            FounderSociety = FounderSociety,
            ColonySociety = ColonySociety,
            ColonyPlayer = ColonyPlayer,
            Tile = Tile,
            FounderBefore = FounderBefore,
            Colonists = Colonists,
            AnimalsMoved = AnimalsMoved,
            RequestedCharter = RequestedCharter,
            CommittedCharter = CommittedCharter,
            PoliticalOutcome = PoliticalOutcome,
            EffectiveDistance = EffectiveDistance,
            RiverCorridor = RiverCorridor,
            SailingCorridor = SailingCorridor
        };
    }

    // Deliberate Chalcolithic colonization (copper outposts, river hubs, Sailing coastal colonies, and compact core towns).
    // Strictly opt-in under ChalcolithicSettings.ColonizationEnabled; zero behavioral change when false.
    public static class Colonization
    {
        internal const int MaxSitesPerFounder = 4;
        private const int ColonyContentionStream = 919;
        private const int ColonyPolicySeedStream = 929;
        private const double Epsilon = 1e-9;

        public static bool Enabled(SimulationConfig cfg)
            => cfg?.Chalcolithic != null && cfg.Chalcolithic.Enabled && cfg.Chalcolithic.ColonizationEnabled;

        public static bool Enabled(WorldState w) => w != null && Enabled(w.Config);

        public static int PlannedCohortSize(WorldState w, Camp founder)
        {
            if (!Enabled(w) || founder == null || !founder.IsVillage || founder.Population <= 0)
                return 0;
            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            int freePop = WarfareEconomy.Enabled(w) ? WarfareEconomy.FreePopulation(founder) : founder.Population;
            if (founder.Population < ch.ColonyMinFounderPopulation || freePop < ch.ColonyMinFounderPopulation)
                return 0;
            if (founder.FoodNeedsMetRatio < 0.95 - Epsilon || founder.DeficitTurns > 0)
                return 0;
            if (w.Days < founder.ColonyCooldownUntilDays - Epsilon)
                return 0;

            int freeOnly = 0;
            if (founder.Workforce != null)
            {
                freeOnly = Math.Max(0, CultivationEconomy.Workers(founder, WorkforceRoles.Steward))
                         + Math.Max(0, CultivationEconomy.Workers(founder, WorkforceRoles.Retinue));
            }
            int maxSafe = Math.Min(founder.Population - cfg.MinimumCamp, freePop - Math.Max(cfg.MinimumCamp, freeOnly));
            if (maxSafe < ch.ColonyMinCohort) return 0;
            int raw = (int)Math.Round(freePop * ch.ColonyCohortFraction);
            if (raw < ch.ColonyMinCohort) raw = ch.ColonyMinCohort;
            if (raw > ch.ColonyMaxCohort) raw = ch.ColonyMaxCohort;
            return Math.Min(raw, maxSafe);
        }

        internal static bool[] BuildSpacingBlockedGrid(WorldState w)
        {
            int tileCount = w?.Tiles?.Length ?? 0;
            var blocked = new bool[tileCount];
            if (w?.Camps == null || tileCount == 0) return blocked;
            int spacing = Math.Max(1, w.Config.MinimumCampSpacing);
            int radius = spacing - 1;
            var map = w.Map;
            for (int i = 0; i < w.Camps.Count; i++)
            {
                var camp = w.Camps[i];
                if (camp == null || camp.Tile < 0 || camp.Tile >= tileCount) continue;
                blocked[camp.Tile] = true;
                if (camp.Population <= 0 || radius == 0) continue;
                foreach (int t in map.Radius(camp.Tile, radius))
                    blocked[t] = true;
            }
            return blocked;
        }

        private static double LocalSiteQuality(WorldState w, int tile, PlanningIndex index, out bool viable)
        {
            viable = false;
            if (w?.Tiles == null || tile < 0 || tile >= w.Tiles.Length) return 0.0;
            if (!w.Tiles[tile].TraversableLand) return 0.0;
            double water = FreshwaterAccess.Available(w, tile, index);
            if (!(water > 0.0)) return 0.0;

            double foodSum = 0.0;
            double arableSum = 0.0;
            int count = 0;
            foreach (int n in w.Map.Radius(tile, 1))
            {
                var t = w.Tiles[n];
                count++;
                double bestFood = 0.0;
                double bestPot = 0.0;
                if (t.Seasons != null)
                {
                    for (int s = 0; s < t.Seasons.Length; s++)
                    {
                        if (t.Seasons[s].MaxFood > bestFood) bestFood = t.Seasons[s].MaxFood;
                        if (t.Seasons[s].MaxPotentialFood > bestPot) bestPot = t.Seasons[s].MaxPotentialFood;
                    }
                }
                if (t.TraversableLand)
                {
                    foodSum += bestFood;
                    if (CultivationEconomy.Cultivable(t)) arableSum += bestPot;
                }
                else if (t.Aquatic)
                {
                    foodSum += 0.5 * bestFood;
                }
            }
            if (!(foodSum > 0.0) && !(arableSum > 0.0)) return 0.0;
            viable = true;
            double waterNorm = Numbers.Clamp(water / 120.0, 0.0, 1.0);
            double foodNorm = Numbers.Clamp((foodSum + 0.35 * arableSum) / Math.Max(1.0, count * 120.0), 0.0, 1.0);
            return Numbers.Clamp(0.30 * waterNorm + 0.70 * foodNorm, 0.05, 1.0);
        }

        private static HashSet<int> CollectLandReachable(WorldState w, int origin, int maxSteps)
        {
            var visited = new HashSet<int>();
            if (w?.Tiles == null || origin < 0 || origin >= w.Tiles.Length || maxSteps <= 0) return visited;
            var map = w.Map;
            var queue = new Queue<(int Tile, int Steps)>();
            visited.Add(origin);
            queue.Enqueue((origin, 0));
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                if (cur.Steps >= maxSteps) continue;
                foreach (int nb in map.Neighbors(cur.Tile))
                {
                    if (!w.Tiles[nb].TraversableLand) continue;
                    if (visited.Add(nb))
                        queue.Enqueue((nb, cur.Steps + 1));
                }
            }
            return visited;
        }

        private static bool EvaluateSiteCharters(
            WorldState w, Camp founder, int tile, int hexDist, double dEff, bool sameRiver, bool sameSea,
            bool polEnabled, bool govEnabled, bool canDirectGate, double bCap, double curLoad,
            Confederacy myLeague, int anchorTile, int subCount, out int mask,
            HashSet<int> landReachable = null)
        {
            mask = 0;
            var cfg = w.Config;
            var ch = cfg.Chalcolithic;

            if (!polEnabled)
            {
                mask |= 1 << (int)ColonyCharter.AutonomousClient;
                return true;
            }

            bool allowAutonomous = false;
            if (myLeague != null
                && myLeague.Members != null && myLeague.Members.Count < ch.MaxConfederacyMembers
                && anchorTile >= 0 && w.Map.Distance(anchorTile, tile) <= ch.ConfederacyMaxSpan)
            {
                if (!govEnabled)
                {
                    allowAutonomous = true;
                }
                else
                {
                    double deltaConf = GovernanceEconomy.ConfederacyBandwidthCost(cfg, myLeague.Members.Count + 1)
                                     - GovernanceEconomy.ConfederacyBandwidthCost(cfg, myLeague.Members.Count);
                    if ((curLoad + Math.Max(0.0, deltaConf)) / bCap <= ch.ColonyMaxProjectedOverextension + Epsilon)
                        allowAutonomous = true;
                }
            }
            else if (subCount < ch.MaxTributariesPerOverlord
                && hexDist <= PolityEconomy.WealthTributeRange(cfg, sameRiver, sameSea)
                && (sameRiver || sameSea || (landReachable != null
                    ? landReachable.Contains(tile)
                    : PolityEconomy.HasLandPathWithin(w, founder.Tile, tile, ch.WealthTributeOverlandRange))))
            {
                if (!govEnabled)
                {
                    allowAutonomous = true;
                }
                else
                {
                    double patronCost = ch.BandwidthCostPatronClient * (1.0 + ch.BandwidthIndirectDistanceSlope * Math.Max(0.0, dEff));
                    if ((curLoad + patronCost) / bCap <= ch.ColonyMaxProjectedOverextension + Epsilon)
                        allowAutonomous = true;
                }
            }
            if (allowAutonomous)
                mask |= 1 << (int)ColonyCharter.AutonomousClient;

            if (govEnabled && canDirectGate && subCount < ch.MaxTributariesPerOverlord
                && dEff <= ch.AnnexMaxEffectiveDistance + Epsilon)
            {
                double dPos = Math.Max(0.0, dEff);
                double directCost = ch.BandwidthCostDirectAnnexed * (1.0 + ch.BandwidthDirectDistanceSlope * dPos + ch.BandwidthDirectDistanceQuad * dPos * dPos);
                if ((curLoad + directCost) / bCap <= ch.AnnexMaxProjectedOverextension + Epsilon)
                    mask |= 1 << (int)ColonyCharter.IntegratedCore;
            }
            return mask != 0;
        }

        private static Dictionary<int, int> KnownCopperBandByTile(WorldState w, Camp c, int maxRange)
        {
            if (!CopperEconomy.Enabled(w, c)) return null;
            var matIndex = MaterialAccessIndex.For(w);
            if (matIndex == null) return null;
            var known = matIndex.KnownBySociety(c.SocietyId);
            if (known == null || known.Count == 0) return null;

            Dictionary<int, int> result = null;
            var map = w.Map;
            int tileCount = w.Tiles.Length;
            for (int i = 0; i < known.Count; i++)
            {
                var mk = known[i];
                if (mk == null || mk.ObservedBand <= 0 || ExpeditionEconomy.ResolveMaterial(mk) != MaterialId.Copper)
                    continue;
                if (mk.Tile < 0 || mk.Tile >= tileCount) continue;
                int band = Math.Min(4, mk.ObservedBand);
                foreach (int adj in map.Radius(mk.Tile, 1))
                {
                    if (map.Distance(c.Tile, adj) > maxRange) continue;
                    result ??= new Dictionary<int, int>();
                    if (!result.TryGetValue(adj, out int prev) || band > prev)
                        result[adj] = band;
                }
            }
            return result;
        }

        public static void ComputeObservationTargets(
            WorldState w, Camp c, PlanningIndex index,
            IReadOnlyDictionary<int, Camp> campById,
            IReadOnlyDictionary<int, Confederacy> confByCamp,
            IReadOnlyDictionary<int, TributePact> overlordPactBySub,
            TributePact[] subPacts,
            out ColonySiteTarget[] targets)
        {
            targets = Array.Empty<ColonySiteTarget>();
            if (!Enabled(w) || c == null || c.Population <= 0 || w.Tiles == null || c.Tile < 0 || c.Tile >= w.Tiles.Length)
                return;
            if (overlordPactBySub != null ? overlordPactBySub.ContainsKey(c.Id) : PolityEconomy.OverlordPactOf(w, c.Id) != null)
                return;
            if (PlannedCohortSize(w, c) <= 0)
                return;

            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            bool polEnabled = PolityEconomy.Enabled(w);
            bool govEnabled = GovernanceEconomy.Enabled(w);

            Confederacy myLeague = null;
            if (polEnabled)
            {
                if (confByCamp != null) confByCamp.TryGetValue(c.Id, out myLeague);
                else myLeague = PolityEconomy.ConfederacyOf(w, c.Id);
            }
            int subCount = subPacts != null ? subPacts.Length : (polEnabled ? PolityEconomy.SubordinateCount(w, c.Id) : 0);

            double bCap = 1.0, curLoad = 0.0;
            bool canDirectGate = false;
            if (govEnabled)
            {
                var metrics = GovernanceEconomy.ComputeCapitalMetrics(w, c, campById, myLeague, subPacts);
                bCap = Math.Max(0.25, metrics.BandwidthCapacity);
                curLoad = metrics.BandwidthLoad;
                canDirectGate = GovernanceEconomy.CanDirectAnnexCivicGate(w, c, out _);
                if (curLoad / bCap >= Math.Max(ch.ColonyMaxProjectedOverextension, ch.AnnexMaxProjectedOverextension) - Epsilon)
                    return;
            }

            int anchorTile = c.Tile;
            if (myLeague != null && myLeague.AnchorCamp != c.Id)
            {
                if (campById != null && campById.TryGetValue(myLeague.AnchorCamp, out var ac) && ac != null)
                    anchorTile = ac.Tile;
                else if (w.Camps != null)
                    for (int i = 0; i < w.Camps.Count; i++)
                        if (w.Camps[i] != null && w.Camps[i].Id == myLeague.AnchorCamp) { anchorTile = w.Camps[i].Tile; break; }
            }

            var map = w.Map;
            var corridors = TradeCorridorIndex.For(w);
            bool sailing = FishingEconomy.SailingEnabled(w, c);
            bool[] spacingBlocked = index != null ? index.SpacingBlockedTiles() : BuildSpacingBlockedGrid(w);
            var visible = index != null ? index.VisibleCached(c.Player) : null;
            var explored = ContactKnowledge.Remembers(c.People) ? c.People.Memory?.Explored : null;

            var tileSet = new HashSet<int>();
            foreach (int t in map.Radius(c.Tile, ch.ColonyOverlandRange))
                tileSet.Add(t);
            if (corridors != null && corridors.HasRiver(c.Tile) && ch.ColonyRiverRange > 0)
                corridors.CollectRiverCorridorTiles(w, c.Tile, ch.ColonyRiverRange, CopperEconomy.MaxRiverEdgesVisited, tileSet);
            if (sailing && corridors != null && corridors.IsCoastalShallows(c.Tile) && ch.ColonySailingRange > 0)
                corridors.CollectSailingCorridorTiles(w, c.Tile, ch.ColonySailingRange, CopperEconomy.MaxCoastalVisit, tileSet);

            int maxCopperRange = Math.Max(ch.ColonyCopperRange, Math.Max(ch.ColonyRiverRange, ch.ColonySailingRange));
            var copperBandByTile = KnownCopperBandByTile(w, c, maxCopperRange);
            if (copperBandByTile != null)
                foreach (int ct in copperBandByTile.Keys)
                    tileSet.Add(ct);

            var sortedTiles = new int[tileSet.Count];
            tileSet.CopyTo(sortedTiles);
            Array.Sort(sortedTiles);
            var candidates = new List<ColonySiteTarget>(8);
            bool warfareEnabled = WarfareEconomy.Enabled(w);
            int minSpacing = Math.Max(1, cfg.MinimumCampSpacing);
            int maxRiverRange = Math.Max(ch.BaseRaidRange + ch.RiverRaidRangeBonus,
                Math.Max(ch.WealthTributeOverlandRange, ch.ConfederacyBaseRange) + ch.RiverTradeRangeBonus);
            int maxSeaRange = Math.Max(ch.BaseRaidRange + ch.SailingRaidRangeBonus,
                Math.Max(ch.WealthTributeOverlandRange, ch.ConfederacyBaseRange) + ch.SailingTradeRangeBonus);
            HashSet<int> landReachable = null;

            ColonySiteTarget bestCopper = null, bestRiver = null, bestCoastal = null, bestFertile = null;
            double scoreCopper = -1, scoreRiver = -1, scoreCoastal = -1, scoreFertile = -1;

            void ConsiderBucket(ref ColonySiteTarget slot, ref double bestScore, ColonySiteTarget cand, double score)
            {
                if (slot == null
                    || score > bestScore + Epsilon
                    || (Math.Abs(score - bestScore) <= Epsilon
                        && (cand.EffectiveDistance < slot.EffectiveDistance - Epsilon
                            || (Math.Abs(cand.EffectiveDistance - slot.EffectiveDistance) <= Epsilon && cand.Tile < slot.Tile))))
                {
                    slot = cand;
                    bestScore = score;
                }
            }

            for (int i = 0; i < sortedTiles.Length; i++)
            {
                int tile = sortedTiles[i];
                if (tile < 0 || tile >= w.Tiles.Length || spacingBlocked[tile]) continue;
                int hexDist = map.Distance(c.Tile, tile);
                if (hexDist < minSpacing) continue;
                if (!w.Tiles[tile].TraversableLand) continue;

                bool seen = (visible != null && visible.Contains(tile)) || (explored != null && explored.Contains(tile));
                if (!seen) continue;

                int copperBand = copperBandByTile != null && copperBandByTile.TryGetValue(tile, out int cb) ? cb : 0;
                bool sameRiver = corridors != null && corridors.SameRiverBasin(c.Tile, tile) && (!warfareEnabled || hexDist <= maxRiverRange);
                bool sameSea = sailing && corridors != null && corridors.SharesSeaComponent(c.Tile, tile) && (!warfareEnabled || hexDist <= maxSeaRange);

                bool inRange = (sameRiver && hexDist <= ch.ColonyRiverRange)
                    || (sameSea && hexDist <= ch.ColonySailingRange)
                    || hexDist <= ch.ColonyOverlandRange
                    || (copperBand > 0 && hexDist <= ch.ColonyCopperRange);
                if (!inRange) continue;

                double quality = LocalSiteQuality(w, tile, index, out bool viable);
                if (!viable) continue;

                bool reachable;
                double dEff;
                if (sameRiver || sameSea)
                {
                    dEff = Math.Min(
                        sameRiver ? hexDist * ch.RiverTransportCostMultiplier : double.PositiveInfinity,
                        sameSea ? hexDist * ch.SailingTransportCostMultiplier : double.PositiveInfinity);
                    reachable = true;
                }
                else
                {
                    // Exact upper-bound pruning: overland dEff >= hexDist.
                    double lbDistTerm = 0.04 * Math.Min(12.0, hexDist);
                    bool canBeatFertile = hexDist <= ch.ColonyOverlandRange
                        && (bestFertile == null || quality - lbDistTerm >= scoreFertile - Epsilon);
                    bool canBeatCopper = copperBand > 0
                        && (bestCopper == null || quality + 0.25 * (copperBand / 4.0) - lbDistTerm >= scoreCopper - Epsilon);
                    if (!canBeatFertile && !canBeatCopper) continue;

                    if (warfareEnabled)
                    {
                        dEff = GovernanceEconomy.EffectiveDistanceFromTiles(w, c.Tile, tile, sailing, out reachable, out sameRiver, out sameSea);
                    }
                    else
                    {
                        reachable = true;
                        dEff = hexDist;
                    }
                    if (!reachable) continue;
                    if (landReachable == null)
                        landReachable = CollectLandReachable(w, c.Tile, ch.WealthTributeOverlandRange);
                }

                if (!EvaluateSiteCharters(w, c, tile, hexDist, dEff, sameRiver, sameSea,
                    polEnabled, govEnabled, canDirectGate, bCap, curLoad,
                    myLeague, anchorTile, subCount, out int mask, landReachable))
                    continue;

                ColonySiteKind kind = copperBand > 0 ? ColonySiteKind.Copper
                    : sameSea ? ColonySiteKind.Coastal
                    : sameRiver ? ColonySiteKind.River
                    : ColonySiteKind.Fertile;

                var cand = new ColonySiteTarget
                {
                    Tile = tile,
                    AllowedCharterMask = mask,
                    HexDistance = hexDist,
                    Kind = kind,
                    Quality = quality,
                    EffectiveDistance = dEff,
                    RiverCorridor = sameRiver,
                    SailingCorridor = sameSea,
                    CopperBand = copperBand
                };

                double distTerm = 0.04 * Math.Min(12.0, dEff);
                if (copperBand > 0)
                    ConsiderBucket(ref bestCopper, ref scoreCopper, cand, quality + 0.25 * (copperBand / 4.0) - distTerm);
                if (sameRiver)
                    ConsiderBucket(ref bestRiver, ref scoreRiver, cand, quality + 0.10 - distTerm);
                if (sameSea)
                    ConsiderBucket(ref bestCoastal, ref scoreCoastal, cand, quality + 0.10 - distTerm);
                if (hexDist <= ch.ColonyOverlandRange)
                    ConsiderBucket(ref bestFertile, ref scoreFertile, cand, quality - distTerm);
            }

            var used = new HashSet<int>();
            void AddUnique(ColonySiteTarget t)
            {
                if (t != null && candidates.Count < MaxSitesPerFounder && used.Add(t.Tile))
                    candidates.Add(t);
            }
            AddUnique(bestCopper);
            AddUnique(bestRiver);
            AddUnique(bestCoastal);
            AddUnique(bestFertile);
            if (candidates.Count > 1)
                candidates.Sort((a, b) => a.Tile.CompareTo(b.Tile));
            if (candidates.Count > 0)
                targets = candidates.ToArray();
        }

        private sealed class PendingColony
        {
            public Camp Founder;
            public int Tile;
            public int Colonists;
            public ColonyCharter RequestedCharter;
            public double EffectiveDistance;
            public bool RiverCorridor;
            public bool SailingCorridor;
            public uint TieHash;
        }

        public static void Resolve(WorldState w, IReadOnlyList<Order> colonyOrders, TurnRecord record, HashSet<int> excludedFromFission)
        {
            if (!Enabled(w) || colonyOrders == null || colonyOrders.Count == 0 || w.Camps == null)
                return;

            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            for (int i = 0; i < w.Camps.Count; i++)
                if (w.Camps[i] != null) campsById[w.Camps[i].Id] = w.Camps[i];

            var spacingBlocked = BuildSpacingBlockedGrid(w);
            var polEnabled = PolityEconomy.Enabled(w);
            var govEnabled = GovernanceEconomy.Enabled(w);
            var warfareEnabled = WarfareEconomy.Enabled(w);
            var seenFounders = new HashSet<int>();
            var pending = new List<PendingColony>(colonyOrders.Count);

            for (int i = 0; i < colonyOrders.Count; i++)
            {
                var order = colonyOrders[i];
                if (order == null || order.Kind != OrderKind.FoundColony) continue;
                if (!seenFounders.Add(order.Entity)) continue;
                if (!campsById.TryGetValue(order.Entity, out var founder) || founder.Population <= 0) continue;
                if (polEnabled && PolityEconomy.OverlordPactOf(w, founder.Id) != null) continue;
                int colonists = PlannedCohortSize(w, founder);
                if (colonists <= 0) continue;

                int tile = order.Target;
                if (tile < 0 || tile >= w.Tiles.Length || !w.Tiles[tile].TraversableLand || spacingBlocked[tile]) continue;
                if (!(FreshwaterAccess.Available(w, tile) > 0.0)) continue;

                bool sailing = FishingEconomy.SailingEnabled(w, founder);
                bool reachable, sameRiver, sameSea;
                double dEff;
                if (warfareEnabled)
                    dEff = GovernanceEconomy.EffectiveDistanceFromTiles(w, founder.Tile, tile, sailing, out reachable, out sameRiver, out sameSea);
                else
                {
                    var corridors = TradeCorridorIndex.For(w);
                    sameRiver = corridors != null && corridors.SameRiverBasin(founder.Tile, tile);
                    sameSea = sailing && corridors != null && corridors.SharesSeaComponent(founder.Tile, tile);
                    reachable = true;
                    int hd = w.Map.Distance(founder.Tile, tile);
                    dEff = sameSea ? hd * ch.SailingTransportCostMultiplier : sameRiver ? hd * ch.RiverTransportCostMultiplier : hd;
                }
                if (!reachable) continue;

                var charter = order.Population == (int)ColonyCharter.IntegratedCore
                    ? ColonyCharter.IntegratedCore : ColonyCharter.AutonomousClient;
                pending.Add(new PendingColony
                {
                    Founder = founder,
                    Tile = tile,
                    Colonists = colonists,
                    RequestedCharter = charter,
                    EffectiveDistance = dEff,
                    RiverCorridor = sameRiver,
                    SailingCorridor = sameSea,
                    TieHash = Numbers.Hash(w.Seed, ColonyContentionStream, founder.Id ^ tile, w.Turn)
                });
            }

            if (pending.Count == 0) return;
            if (pending.Count > 1)
            {
                pending.Sort((a, b) =>
                {
                    int cmp = a.EffectiveDistance.CompareTo(b.EffectiveDistance);
                    if (cmp != 0) return cmp;
                    cmp = b.Colonists.CompareTo(a.Colonists);
                    if (cmp != 0) return cmp;
                    cmp = a.TieHash.CompareTo(b.TieHash);
                    if (cmp != 0) return cmp;
                    return a.Founder.Id.CompareTo(b.Founder.Id);
                });
            }

            var committedTiles = new List<int>(pending.Count);
            Dictionary<int, List<MaterialKnowledge>> knowledge = null;
            Dictionary<int, DemographicReport> demographics = null;
            int minSpacing = Math.Max(1, cfg.MinimumCampSpacing);

            for (int i = 0; i < pending.Count; i++)
            {
                var p = pending[i];
                bool contended = false;
                for (int ct = 0; ct < committedTiles.Count; ct++)
                    if (w.Map.Distance(committedTiles[ct], p.Tile) < minSpacing) { contended = true; break; }
                if (contended)
                {
                    record?.Log("Colony from camp " + p.Founder.Id + " deferred: tile " + p.Tile + " claimed by a closer expedition.");
                    continue;
                }

                // Re-check current charter legality against live post-immigration graph & bandwidth.
                var founder = p.Founder;
                if (polEnabled && PolityEconomy.OverlordPactOf(w, founder.Id) != null) continue;
                int colonists = PlannedCohortSize(w, founder);
                if (colonists <= 0) continue;

                Confederacy myLeague = polEnabled ? PolityEconomy.ConfederacyOf(w, founder.Id) : null;
                int subCount = polEnabled ? PolityEconomy.SubordinateCount(w, founder.Id) : 0;
                double bCap = 1.0, curLoad = 0.0;
                bool canDirectGate = false;
                if (govEnabled)
                {
                    var metrics = GovernanceEconomy.ComputeCapitalMetrics(w, founder);
                    bCap = Math.Max(0.25, metrics.BandwidthCapacity);
                    curLoad = metrics.BandwidthLoad;
                    canDirectGate = GovernanceEconomy.CanDirectAnnexCivicGate(w, founder, out _);
                }
                int anchorTile = founder.Tile;
                if (myLeague != null && myLeague.AnchorCamp != founder.Id && campsById.TryGetValue(myLeague.AnchorCamp, out var ac) && ac != null)
                    anchorTile = ac.Tile;
                int hexDist = w.Map.Distance(founder.Tile, p.Tile);
                if (!EvaluateSiteCharters(w, founder, p.Tile, hexDist, p.EffectiveDistance, p.RiverCorridor, p.SailingCorridor,
                    polEnabled, govEnabled, canDirectGate, bCap, curLoad, myLeague, anchorTile, subCount, out int allowedMask))
                    continue;

                var committedCharter = p.RequestedCharter;
                if ((allowedMask & (1 << (int)committedCharter)) == 0)
                {
                    if ((allowedMask & (1 << (int)ColonyCharter.AutonomousClient)) != 0)
                        committedCharter = ColonyCharter.AutonomousClient;
                    else
                        continue;
                }

                if (knowledge == null)
                {
                    knowledge = new Dictionary<int, List<MaterialKnowledge>>();
                    if (w.MaterialKnowledge != null)
                        foreach (var k in w.MaterialKnowledge)
                        {
                            if (!knowledge.TryGetValue(k.Society, out var list)) knowledge[k.Society] = list = new List<MaterialKnowledge>();
                            list.Add(k);
                        }
                    demographics = new Dictionary<int, DemographicReport>();
                    if (record?.Demographics != null)
                        foreach (var d in record.Demographics) demographics[d.Camp] = d;
                }

                var ps = founder.People;
                int before = founder.Population;
                double f = colonists / (double)before;

                int societyId = w.NextId++;
                var colonySoc = new Society
                {
                    Id = societyId,
                    Player = w.AllocatePlayer(),
                    PolicySeed = (int)Numbers.Hash(w.Seed, ColonyPolicySeedStream, founder.Id ^ p.Tile, w.Turn),
                    Experience = (double[])ps.Experience.Clone(),
                    NeolithicExperience = ps.NeolithicExperience == null ? new double[3] : (double[])ps.NeolithicExperience.Clone(),
                    SpeciesExperience = ps.SpeciesExperience.Select(s => new SpeciesPractice { Species = s.Species, Experience = s.Experience }).ToList(),
                    Technology = ps.Technology,
                    Technologies = (bool[])ps.Technologies.Clone(),
                    TransitionTurn = ps.TransitionTurn,
                    SecondaryDomain = ps.SecondaryDomain,
                    ForcedTransition = ps.ForcedTransition,
                    Mandate = new Mandate { Risk = ps.Mandate.Risk, Mobility = ps.Mandate.Mobility, Exploration = ps.Mandate.Exploration, Reserve = ps.Mandate.Reserve, Hunting = ps.Mandate.Hunting, Gathering = ps.Mandate.Gathering, Fishing = ps.Mandate.Fishing, Persistence = ps.Mandate.Persistence },
                    Policy = new PolicyState { HuntingInclination = ps.Policy.HuntingInclination, GatheringInclination = ps.Policy.GatheringInclination, FishingInclination = ps.Policy.FishingInclination },
                    Progression = new EraProgression { Era = ps.Progression.Era, EraStartDays = ps.Progression.EraStartDays, MajorityEligibilityDays = ps.Progression.MajorityEligibilityDays, ForcedTransitionDays = ps.Progression.ForcedTransitionDays, CompletionDays = ps.Progression.CompletionDays, CompletionTurn = ps.Progression.CompletionTurn, CompletionRule = ps.Progression.CompletionRule },
                    TransitionSeeds = ps.TransitionSeeds.Select(t => new TransitionSeed { Technology = t.Technology, Settlement = t.Settlement, Tile = t.Tile, Species = t.Species, Days = t.Days }).ToList(),
                    OpeningTransitionProcessed = ps.OpeningTransitionProcessed,
                    OpeningTransitionProcessedInitialized = ps.OpeningTransitionProcessedInitialized,
                    CraftExperience = new Dictionary<string, double>(ps.CraftExperience),
                    UnlockedSpecialists = new List<string>(ps.UnlockedSpecialists),
                    NeolithicTechnologies = new List<string>(ps.NeolithicTechnologies),
                    CivicExperience = ps.CivicExperience == null ? new Dictionary<string, double>() : new Dictionary<string, double>(ps.CivicExperience),
                    CivicPrecedents = ps.CivicPrecedents == null ? new List<string>() : new List<string>(ps.CivicPrecedents),
                    FishingGroundKnowledge = (ps.FishingGroundKnowledge ?? new List<FishingGroundSnapshot>()).OrderBy(s => s.TileId).Select(s => s.Copy()).ToList(),
                    SurveyMemory = (ps.SurveyMemory ?? new List<TileSurveySnapshot>()).Where(s => s != null).OrderBy(s => s.Tile).Select(s => s.Copy()).ToList(),
                    ParentSociety = ps.Id,
                    KinAffinity = 1.0
                };
                w.Societies.Add(colonySoc);

                var colony = new Camp
                {
                    Id = w.NextId++,
                    Tile = p.Tile,
                    Population = colonists,
                    IsVillage = true,
                    StationaryTurns = Math.Max(1, founder.StationaryTurns),
                    StationaryYears = founder.StationaryYears,
                    RudimentaryExpectation = founder.RudimentaryExpectation,
                    DemographicGrowthMultiplier = founder.DemographicGrowthMultiplier,
                    FoodDeficitYears = founder.FoodDeficitYears,
                    DeficitTurns = founder.DeficitTurns,
                    DeficitSeverity = founder.DeficitSeverity,
                    FoodNeedsMetRatio = founder.FoodNeedsMetRatio,
                    WaterNeedsMetRatio = founder.WaterNeedsMetRatio,
                    ClothPerCapita = founder.ClothPerCapita,
                    HousingPerCapita = founder.HousingPerCapita,
                    EffectiveFertilityRate = founder.EffectiveFertilityRate,
                    EffectiveMortalityRate = founder.EffectiveMortalityRate,
                    ExposureMortalityRate = founder.ExposureMortalityRate,
                    CrowdingMortalityRate = founder.CrowdingMortalityRate,
                    DiseaseMortalityRate = founder.DiseaseMortalityRate,
                    StarvationMortalityRate = founder.StarvationMortalityRate,
                    FissionEligibleTurn = checked(w.Turn + 1 + Math.Max(7, cfg.FissionDaughterCooldownTurns)),
                    QoL = founder.QoL
                };
                colony.Bind(colonySoc);
                w.Camps.Add(colony);
                campsById[colony.Id] = colony;

                // Exact proportional food, inventory, and fractional demographic ledger transfer.
                double plant = founder.PlantFood * f, animal = founder.AnimalFood * f, aquatic = founder.AquaticFood * f;
                colony.PlantFood = plant; colony.AnimalFood = animal; colony.AquaticFood = aquatic;
                founder.PlantFood -= plant; founder.AnimalFood -= animal; founder.AquaticFood -= aquatic;
                foreach (var field in Fission.InventoryFields)
                {
                    double value = (double)field.GetValue(founder.Inventory);
                    double moved = value * f;
                    field.SetValue(colony.Inventory, moved);
                    field.SetValue(founder.Inventory, value - moved);
                }

                // Real conserved starter HousingMaterial and Wood deducted from founder's stock (zero mana).
                double wantHm = Math.Max(0.0, colonists * ch.ColonyStarterHousingMaterialPerCapita - colony.Inventory.HousingMaterial);
                double extraHm = Math.Min(founder.Inventory.HousingMaterial * 0.25, wantHm);
                if (extraHm > 0.0)
                {
                    founder.Inventory.HousingMaterial -= extraHm;
                    colony.Inventory.HousingMaterial += extraHm;
                }
                double wantWood = Math.Max(0.0, colonists * ch.ColonyStarterWoodPerCapita - colony.Inventory.Wood);
                double extraWood = Math.Min(founder.Inventory.Wood * 0.20, wantWood);
                if (extraWood > 0.0)
                {
                    founder.Inventory.Wood -= extraWood;
                    colony.Inventory.Wood += extraWood;
                }

                double growth = founder.GrowthRemainder * f, death = founder.DeathRemainder * f;
                colony.GrowthRemainder = growth; founder.GrowthRemainder -= growth;
                colony.DeathRemainder = death; founder.DeathRemainder -= death;

                SplitColonyWorkforce(founder, colony, before, colonists);
                founder.Population = before - colonists;
                if (founder.Captives > 0) WarfareEconomy.ReconcileCaptiveCasualties(founder, before, 0);

                colony.CraftingPriorities = new CraftingPriorities { HandTools = founder.CraftingPriorities.HandTools, Pots = founder.CraftingPriorities.Pots, Cloth = founder.CraftingPriorities.Cloth, FarmTools = founder.CraftingPriorities.FarmTools, Housing = founder.CraftingPriorities.Housing, Tools = founder.CraftingPriorities.Tools, AnimalFabric = founder.CraftingPriorities.AnimalFabric, LightHousing = founder.CraftingPriorities.LightHousing, HerdingTools = founder.CraftingPriorities.HerdingTools, FishingTools = founder.CraftingPriorities.FishingTools };
                colony.StonePriority = founder.StonePriority; colony.ClayPriority = founder.ClayPriority; colony.WoodPriority = founder.WoodPriority;
                colony.PotsTarget = founder.PotsTarget * f; colony.FarmToolsTarget = founder.FarmToolsTarget * f;
                colony.ManagedBreedingIntensity = founder.ManagedBreedingIntensity; colony.ManagedBreedingPolicyInitialized = true;
                colony.CultivationFocusTile = -1; colony.EconomyAutomationTurns = -1;
                colony.FissionPolicy = FissionPolicy.Neutral; colony.FissionDestination = null;

                CivicGovernance.InitializeDaughterView(w, founder, colony);
                WarfareEconomy.InitializeDaughterView(w, founder, colony);
                PolityEconomy.InitializeDaughterCamp(colony);

                // Whole-animal domestic herd transfer (exact zero delta).
                int animals = 0;
                bool textileHerd = cfg.AnimalTextileNeedFirst && CultivationEconomy.HusbandryEnabled(founder);
                foreach (var herd in w.Herds.Where(h => h.DomesticCamp == founder.Id).OrderBy(h => h.Id).ToArray())
                {
                    int moved = (int)((long)herd.Animals * colonists / before);
                    if (moved <= 0 && textileHerd && animals == 0 && herd.Animals >= 2 && colonists > 0) moved = 1;
                    if (moved <= 0) continue;
                    double hf = moved / (double)herd.Animals;
                    var split = new Herd
                    {
                        Id = w.NextId++, Tile = colony.Tile, Animals = moved, Capacity = herd.Capacity, DomesticCamp = colony.Id, OwnerSociety = colonySoc.Id, OpeningCompatibility = herd.OpeningCompatibility, Species = herd.Species,
                        GrowthRemainder = herd.GrowthRemainder * hf, UnmetFood = herd.UnmetFood * hf, UnmetFreshwater = herd.UnmetFreshwater * hf, DeficitTurns = herd.DeficitTurns, DeficitSeverity = herd.DeficitSeverity,
                        DeathRemainder = herd.DeathRemainder * hf, LastNutrition = herd.LastNutrition, LastFoodNutrition = herd.LastFoodNutrition, LastWaterNutrition = herd.LastWaterNutrition, ManagementFulfillment = herd.ManagementFulfillment,
                        AnimalFoodPotential = herd.AnimalFoodPotential * hf, AnimalFoodProduced = herd.AnimalFoodProduced * hf,
                        StartingAnimals = (int)((long)herd.StartingAnimals * moved / herd.Animals), SurvivingAnimals = (int)((long)herd.SurvivingAnimals * moved / herd.Animals), NewbornAnimals = (int)((long)herd.NewbornAnimals * moved / herd.Animals), StarvationDeaths = (int)((long)herd.StarvationDeaths * moved / herd.Animals), NutritionInitialized = true
                    };
                    herd.GrowthRemainder -= split.GrowthRemainder; herd.UnmetFood -= split.UnmetFood; herd.UnmetFreshwater -= split.UnmetFreshwater; herd.DeathRemainder -= split.DeathRemainder;
                    herd.AnimalFoodPotential -= split.AnimalFoodPotential; herd.AnimalFoodProduced -= split.AnimalFoodProduced;
                    herd.StartingAnimals -= split.StartingAnimals; herd.SurvivingAnimals -= split.SurvivingAnimals; herd.NewbornAnimals -= split.NewbornAnimals; herd.StarvationDeaths -= split.StarvationDeaths;
                    herd.Animals -= moved;
                    w.Herds.Add(split);
                    animals += moved;
                }

                if (knowledge.TryGetValue(ps.Id, out var knownList))
                {
                    foreach (var k in knownList.ToArray())
                    {
                        w.MaterialKnowledge.Add(new MaterialKnowledge
                        {
                            Society = colonySoc.Id, Tile = k.Tile, Source = k.Source, Material = k.Material,
                            DiscoveredDays = k.DiscoveredDays, SurveyedDays = k.SurveyedDays, ObservedBand = k.ObservedBand
                        });
                    }
                }

                Ownership.Bind(w);
                ContactKnowledge.RecordKin(w, ps, colonySoc, founder, colony);
                founder.ColonyCooldownUntilDays = w.Days + ch.ColonyCooldownYears * cfg.DaysPerYear;
                founder.FissionEligibleTurn = Math.Max(founder.FissionEligibleTurn, checked(w.Turn + 1 + Math.Max(4, cfg.FissionDaughterCooldownTurns)));

                string politicalOutcome = "Independent";
                if (polEnabled)
                {
                    var graph = PolityEconomy.EnsureGraph(w);
                    double truceEnd = w.Days + ch.TributeTruceYears * cfg.DaysPerYear;
                    TributeForm pactForm = hexDist <= PolityEconomy.StapleTributeRange(cfg, p.RiverCorridor, p.SailingCorridor)
                        ? TributeForm.StapleFood : TributeForm.PortableWealth;
                    if (committedCharter == ColonyCharter.IntegratedCore && govEnabled)
                    {
                        var pact = new TributePact
                        {
                            Id = graph.NextPolityId++,
                            OverlordCamp = founder.Id,
                            SubordinateCamp = colony.Id,
                            Kind = PactKind.DirectAnnexed,
                            DirectlyIntegrated = true,
                            Form = pactForm,
                            AnnualBurdenShare = Numbers.Clamp(ch.TributeTierModest, 0.02, 0.45),
                            Loyalty = 0.88,
                            PatronCredibility = Math.Max(0.70, Numbers.Clamp(founder.PatronReputation, 0.0, 1.0)),
                            FoundedDays = w.Days,
                            LastUpdatedDays = w.Days,
                            NonAggressionUntilDays = truceEnd,
                            DefensiveLevyOwed = true,
                            FamineReliefPromised = true,
                            WealthPatronageActive = false
                        };
                        pact.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, founder, colony, pact);
                        graph.Pacts.Add(pact);
                        politicalOutcome = "DirectAnnexed";
                    }
                    else if (myLeague != null && myLeague.Members.Count < ch.MaxConfederacyMembers
                        && anchorTile >= 0 && w.Map.Distance(anchorTile, colony.Tile) <= ch.ConfederacyMaxSpan)
                    {
                        if (!myLeague.Members.Contains(colony.Id))
                        {
                            myLeague.Members.Add(colony.Id);
                            myLeague.Members.Sort();
                        }
                        politicalOutcome = "ConfederacyMember";
                    }
                    else if (subCount < ch.MaxTributariesPerOverlord
                        && hexDist <= PolityEconomy.WealthTributeRange(cfg, p.RiverCorridor, p.SailingCorridor)
                        && (p.RiverCorridor || p.SailingCorridor || PolityEconomy.HasLandPathWithin(w, founder.Tile, colony.Tile, ch.WealthTributeOverlandRange)))
                    {
                        var pact = new TributePact
                        {
                            Id = graph.NextPolityId++,
                            OverlordCamp = founder.Id,
                            SubordinateCamp = colony.Id,
                            Kind = PactKind.PatronClient,
                            DirectlyIntegrated = false,
                            Form = pactForm,
                            AnnualBurdenShare = Numbers.Clamp(ch.TributeTierModest, 0.02, 0.45),
                            Loyalty = 0.85,
                            PatronCredibility = Math.Max(0.65, Numbers.Clamp(founder.PatronReputation, 0.0, 1.0)),
                            FoundedDays = w.Days,
                            LastUpdatedDays = w.Days,
                            NonAggressionUntilDays = truceEnd,
                            DefensiveLevyOwed = true,
                            FamineReliefPromised = true,
                            WealthPatronageActive = false
                        };
                        if (govEnabled)
                            pact.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, founder, colony, pact);
                        graph.Pacts.Add(pact);
                        politicalOutcome = "PatronClient";
                    }
                    if (govEnabled)
                        GovernanceEconomy.UpdateCapitalStates(w);
                }

                if (demographics.TryGetValue(founder.Id, out var rep)) rep.SplitOff += colonists;
                committedTiles.Add(p.Tile);
                excludedFromFission?.Add(founder.Id);
                excludedFromFission?.Add(colony.Id);

                if (record != null)
                {
                    record.Colonies ??= new List<ColonyReport>();
                    record.Colonies.Add(new ColonyReport
                    {
                        Turn = w.Turn,
                        FounderCamp = founder.Id,
                        ColonyCamp = colony.Id,
                        FounderSociety = ps.Id,
                        ColonySociety = colonySoc.Id,
                        ColonyPlayer = colonySoc.Player,
                        Tile = colony.Tile,
                        FounderBefore = before,
                        Colonists = colonists,
                        AnimalsMoved = animals,
                        RequestedCharter = p.RequestedCharter,
                        CommittedCharter = committedCharter,
                        PoliticalOutcome = politicalOutcome,
                        EffectiveDistance = p.EffectiveDistance,
                        RiverCorridor = p.RiverCorridor,
                        SailingCorridor = p.SailingCorridor
                    });
                    record.Log("Camp " + founder.Id + " (tribe " + founder.Player + ") founded " + politicalOutcome
                        + " colony " + colony.Id + " (tribe " + colonySoc.Player + ") with " + colonists + " people at tile " + colony.Tile + ".");
                }
            }
        }

        // Exact largest-remainder split preserving free-only roles (Steward, Retinue) on the founder
        // so FreeOnly <= FreePopulation holds algebraically. Departing Farmers are drawn proportionally
        // and arrive as unassigned Gatherers on the uncultivated colony tile (matching Fission.SplitWorkforce).
        private static void SplitColonyWorkforce(Camp founder, Camp colony, int before, int take)
        {
            var ledger = founder.Workforce ?? new PopulationLedger();
            int freeOnlyKept = Math.Max(0, CultivationEconomy.Workers(founder, WorkforceRoles.Steward))
                             + Math.Max(0, CultivationEconomy.Workers(founder, WorkforceRoles.Retinue));

            var transferable = ledger.Assignments
                .Where(a => a != null && a.Population > 0
                    && a.Role != WorkforceRoles.Steward
                    && a.Role != WorkforceRoles.Retinue)
                .OrderBy(a => a.Role, StringComparer.Ordinal)
                .ToArray();

            int availGatherers = Math.Max(0, ledger.Gatherers(before));
            var counts = new int[1 + transferable.Length];
            counts[0] = availGatherers;
            long total = availGatherers;
            for (int i = 0; i < transferable.Length; i++)
            {
                counts[i + 1] = transferable[i].Population;
                total += counts[i + 1];
            }

            colony.Workforce = new PopulationLedger();
            if (total <= 0)
            {
                ledger.Normalize(before - take);
                colony.Workforce.Normalize(take);
                return;
            }

            var share = new int[counts.Length];
            int assigned = 0;
            for (int i = 0; i < counts.Length; i++)
            {
                share[i] = (int)((long)take * counts[i] / total);
                assigned += share[i];
            }
            int remainder = take - assigned;
            if (remainder > 0)
            {
                var order = Enumerable.Range(0, counts.Length)
                    .OrderByDescending(i => (long)take * counts[i] % total)
                    .ThenBy(i => i)
                    .ToArray();
                for (int k = 0; k < order.Length && remainder > 0; k++)
                {
                    int idx = order[k];
                    if (share[idx] < counts[idx]) { share[idx]++; remainder--; }
                }
            }

            for (int i = 0; i < transferable.Length; i++)
            {
                int moved = share[i + 1];
                if (moved <= 0) continue;
                transferable[i].Population -= moved;
                // Farmers departing to an uncultivated colony become unassigned gatherers at arrival.
                if (transferable[i].Role != WorkforceRoles.Farmer)
                    colony.Workforce.Assignments.Add(new PopulationAssignment { Role = transferable[i].Role, Population = moved });
            }

            int stay = before - take;
            if (freeOnlyKept > stay)
                throw new InvalidOperationException("Colony departure violated founder retained role floor.");
            ledger.Normalize(stay);
            colony.Workforce.Normalize(take);
        }

        internal static void ValidateLoadedCamp(Camp c)
        {
            if (c == null) return;
            if (double.IsNaN(c.ColonyCooldownUntilDays) || double.IsInfinity(c.ColonyCooldownUntilDays) || c.ColonyCooldownUntilDays < 0)
                throw new InvalidDataException("Invalid camp ColonyCooldownUntilDays.");
        }

        public static void Validate(WorldState w)
        {
            if (w?.Camps == null) return;
            for (int i = 0; i < w.Camps.Count; i++)
            {
                var c = w.Camps[i];
                if (c == null) continue;
                if (double.IsNaN(c.ColonyCooldownUntilDays) || double.IsInfinity(c.ColonyCooldownUntilDays) || c.ColonyCooldownUntilDays < 0)
                    throw new InvalidOperationException("Camp ColonyCooldownUntilDays must be finite and nonnegative.");
            }
        }
    }
}
