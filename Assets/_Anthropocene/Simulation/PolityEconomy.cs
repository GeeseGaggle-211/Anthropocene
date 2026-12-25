using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Anthropocene.Simulation
{
    // Chalcolithic Slice C political economy engine: corridor-aware ranges, peer Confederacies
    // (mutual deterrence, trade synergy, crisis aid, dissolution, endurance, Delian-League drift),
    // voluntary Patron-Client bargains & patron-failure defection, coerced vassals with dt-invariant
    // distance-parity loyalty decay, same-turn coercive handshake (Submit/Resist/Exit), strict
    // multi-resource conservation, and zero-refactor Slice D forward seams.
    // See Docs/ChalcolithicSliceCContract.md and Docs/ChalcolithicSliceDContract.md §1-§3.
    public static class PolityEconomy
    {
        public const int PolityPolicyStream = 710;
        private const double Epsilon = 1e-12;

        public static readonly CraftGood[] PortableWealthGoods =
        {
            CraftGood.CopperSmelting, // CampInventory.CopperIngots
            CraftGood.Cloth,          // CampInventory.Cloth
            CraftGood.AnimalFabric,   // CampInventory.AnimalFabric
            CraftGood.CopperTools,    // CampInventory.CopperTools
            CraftGood.Pots            // CampInventory.Pots
        };

        private static readonly int CraftGoodCount = Enum.GetValues(typeof(CraftGood)).Length;

        // ---- Feature Gates ----
        public static bool Enabled(SimulationConfig cfg)
            => cfg?.Chalcolithic != null
               && cfg.Chalcolithic.Enabled
               && cfg.Chalcolithic.WarfareEnabled
               && cfg.Chalcolithic.PolitiesEnabled;

        public static bool Enabled(WorldState w) => w != null && Enabled(w.Config);

        public static PolityGraph EnsureGraph(WorldState w)
            => w.Polities ?? (w.Polities = new PolityGraph());

        public static void InitializeDaughterCamp(Camp daughter)
        {
            if (daughter == null) return;
            daughter.TributePosture = TributeResponsePosture.Auto;
            daughter.RequireMutualPolityConsent = false;
            daughter.NegotiateTributeCap = 0.15;
            daughter.TributeExports = null;
            daughter.TributeOwed = null;
            daughter.PolityObligation = null;
            daughter.CorveeBuilderYears = 0;
            daughter.EmergencyExitFission = false;
        }

        // ---- Graph Query Helpers (O(|L|) / O(|P|), zero allocations on hot queries) ----
        public static Confederacy ConfederacyOf(WorldState w, int campId)
        {
            var leagues = w?.Polities?.Confederacies;
            if (leagues == null) return null;
            for (int i = 0; i < leagues.Count; i++)
            {
                var l = leagues[i];
                if (l?.Members != null && l.Members.BinarySearch(campId) >= 0)
                    return l;
            }
            return null;
        }

        public static TributePact OverlordPactOf(WorldState w, int subordinateCampId)
        {
            var pacts = w?.Polities?.Pacts;
            if (pacts == null) return null;
            for (int i = 0; i < pacts.Count; i++)
            {
                var p = pacts[i];
                if (p != null && p.SubordinateCamp == subordinateCampId)
                    return p;
            }
            return null;
        }

        public static int OverlordOf(WorldState w, int subordinateCampId)
        {
            var p = OverlordPactOf(w, subordinateCampId);
            return p != null ? p.OverlordCamp : -1;
        }

        public static List<TributePact> SubordinatesOf(WorldState w, int overlordCampId)
        {
            var result = new List<TributePact>();
            var pacts = w?.Polities?.Pacts;
            if (pacts == null) return result;
            for (int i = 0; i < pacts.Count; i++)
            {
                var p = pacts[i];
                if (p != null && p.OverlordCamp == overlordCampId)
                    result.Add(p);
            }
            return result;
        }

        public static int SubordinateCount(WorldState w, int overlordCampId)
        {
            var pacts = w?.Polities?.Pacts;
            if (pacts == null) return 0;
            int count = 0;
            for (int i = 0; i < pacts.Count; i++)
                if (pacts[i] != null && pacts[i].OverlordCamp == overlordCampId)
                    count++;
            return count;
        }

        public static bool AreConfederates(WorldState w, int campA, int campB)
        {
            if (campA == campB) return false;
            var league = ConfederacyOf(w, campA);
            return league != null && league.Members.BinarySearch(campB) >= 0;
        }

        public static bool HasActiveTruce(WorldState w, int campA, int campB, double days)
        {
            var truces = w?.Polities?.Truces;
            if (truces == null || campA == campB) return false;
            int lo = campA < campB ? campA : campB;
            int hi = campA < campB ? campB : campA;
            for (int i = 0; i < truces.Count; i++)
            {
                var t = truces[i];
                if (t != null && t.CampA == lo && t.CampB == hi && t.EndDays > days + 1e-9
                    && !string.Equals(t.Reason, "ProposalCooldown", StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public static bool HasProposalCooldown(WorldState w, int campA, int campB, double days)
        {
            var truces = w?.Polities?.Truces;
            if (truces == null || campA == campB) return false;
            int lo = campA < campB ? campA : campB;
            int hi = campA < campB ? campB : campA;
            for (int i = 0; i < truces.Count; i++)
            {
                var t = truces[i];
                if (t != null && t.CampA == lo && t.CampB == hi && t.EndDays > days + 1e-9
                    && string.Equals(t.Reason, "ProposalCooldown", StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public static int[] ActiveTruceCamps(WorldState w, int campId)
        {
            var truces = w?.Polities?.Truces;
            if (truces == null || truces.Count == 0) return Array.Empty<int>();
            List<int> list = null;
            for (int i = 0; i < truces.Count; i++)
            {
                var t = truces[i];
                if (t == null || !(t.EndDays > w.Days + 1e-9)) continue;
                if (string.Equals(t.Reason, "ProposalCooldown", StringComparison.Ordinal)) continue;
                int other = t.CampA == campId ? t.CampB : t.CampB == campId ? t.CampA : -1;
                if (other < 0) continue;
                list ??= new List<int>(4);
                if (!list.Contains(other)) list.Add(other);
            }
            if (list == null || list.Count == 0) return Array.Empty<int>();
            list.Sort();
            return list.ToArray();
        }

        // Coarse observation-safe bands (Contract §6.2)
        public static int ComputeLoyaltyBand(double loyalty)
        {
            double l = ClampFinite(loyalty, 0, 1);
            if (l < 0.25) return 0; // Rebellious
            if (l < 0.50) return 1; // Dubious
            if (l < 0.70) return 2; // Wavering
            if (l < 0.85) return 3; // Compliant
            return 4;               // Loyal
        }

        public static int ComputeConfederacySizeBand(int memberCount)
        {
            if (memberCount < 2) return 0;
            if (memberCount <= 3) return 1;
            if (memberCount <= 6) return 2;
            return 3;
        }

        public static int PolityTagOf(WorldState w, int campId)
        {
            if (!Enabled(w) || w.Polities == null) return 0;
            var league = ConfederacyOf(w, campId);
            if (league != null) return league.Id;
            var pact = OverlordPactOf(w, campId);
            if (pact != null) return pact.OverlordCamp;
            if (SubordinateCount(w, campId) > 0) return campId;
            return 0;
        }

        public static double ComplianceMultiplier(SimulationConfig cfg, double loyalty)
        {
            if (!Enabled(cfg)) return 0.0;
            var ch = cfg.Chalcolithic;
            double l = ClampFinite(loyalty, 0, 1);
            if (l >= ch.VassalDubiousThreshold) return 1.0;
            if (l < ch.VassalRebellionThreshold) return 0.0;
            double span = Math.Max(1e-6, ch.VassalDubiousThreshold - ch.VassalRebellionThreshold);
            return Numbers.Clamp(0.40 + 0.60 * ((l - ch.VassalRebellionThreshold) / span), 0.40, 1.0);
        }

        public static double TributeTierShare(SimulationConfig cfg, int tier)
        {
            var ch = cfg.Chalcolithic;
            if (tier <= 0) return ch.TributeTierModest;
            if (tier == 1) return ch.TributeTierStandard;
            return ch.TributeTierHeavy;
        }

        // Direct fallback lookup for Trade.cs when called with WorldState (or use PolityPlan.TradeModifierFor).
        public static PolityTradeModifier TradeModifier(WorldState w, int campA, int campB)
        {
            if (!Enabled(w) || w.Polities == null || campA == campB)
                return PolityTradeModifier.None;
            var ch = w.Config.Chalcolithic;
            var league = ConfederacyOf(w, campA);
            if (league != null && league.Members.BinarySearch(campB) >= 0)
            {
                double mult = Numbers.Clamp(1.0 - ch.ConfederacyTradeMarginReduction * ClampFinite(league.Cohesion, 0, 1), 0.20, 1.0);
                return new PolityTradeModifier(ch.ConfederacyTradeRangeBonus, mult, true, false);
            }
            var pA = OverlordPactOf(w, campA);
            if (pA != null && pA.OverlordCamp == campB)
                return TradeModifierForPact(w, pA);
            var pB = OverlordPactOf(w, campB);
            if (pB != null && pB.OverlordCamp == campA)
                return TradeModifierForPact(w, pB);
            return PolityTradeModifier.None;
        }

        private static PolityTradeModifier TradeModifierForPact(WorldState w, TributePact pact)
        {
            var ch = w.Config.Chalcolithic;
            if (GovernanceEconomy.Enabled(w))
            {
                Camp ov = null;
                if (w.Camps != null)
                {
                    for (int i = 0; i < w.Camps.Count; i++)
                        if (w.Camps[i] != null && w.Camps[i].Id == pact.OverlordCamp) { ov = w.Camps[i]; break; }
                }
                double eta = ov != null ? GovernanceEconomy.EnforcementEfficacy(w, ov) : 1.0;
                var dirSpec = GovernanceEconomy.DirectiveSpecFor(w, pact, eta);
                double exportAffinity = dirSpec.Directive == SubordinateDirective.ExportCopperOrCraft
                    ? dirSpec.CapitalTradeAffinityBonus : 0.0;
                bool integrated = pact.DirectlyIntegrated || pact.Kind == PactKind.DirectAnnexed;
                if (integrated)
                    return GovernanceEconomy.IntegratedTradeModifier(w, eta, exportAffinity);
                if (pact.Kind != PactKind.CoercedVassal)
                {
                    double mult = Numbers.Clamp(1.0 - ch.PatronTradeMarginReduction, 0.20, 1.0);
                    return new PolityTradeModifier(ch.PatronTradeRangeBonus, mult, true, false, exportAffinity);
                }
                if (exportAffinity > Epsilon)
                    return new PolityTradeModifier(0, 1.0, false, false, exportAffinity);
                return PolityTradeModifier.None;
            }
            if (pact.Kind == PactKind.CoercedVassal && !pact.DirectlyIntegrated)
                return PolityTradeModifier.None;
            double multC = Numbers.Clamp(1.0 - ch.PatronTradeMarginReduction, 0.20, 1.0);
            return new PolityTradeModifier(ch.PatronTradeRangeBonus, multC, true, pact.DirectlyIntegrated);
        }

        // ---- Corridor-Aware Polity Ranges (O(1) via TradeCorridorIndex, zero per-pair allocations) ----
        public static void CorridorFlags(WorldState w, Camp a, Camp b, out int hexDist, out bool sameRiver, out bool sameSea)
        {
            hexDist = int.MaxValue;
            sameRiver = false;
            sameSea = false;
            if (w?.Tiles == null || a == null || b == null) return;
            if (a.Tile < 0 || a.Tile >= w.Tiles.Length || b.Tile < 0 || b.Tile >= w.Tiles.Length) return;
            hexDist = w.Map.Distance(a.Tile, b.Tile);
            var corridors = TradeCorridorIndex.For(w);
            sameRiver = corridors != null && corridors.SameRiverBasin(a.Tile, b.Tile);
            bool sailing = FishingEconomy.SailingEnabled(w, a) || FishingEconomy.SailingEnabled(w, b);
            sameSea = sailing && corridors != null && corridors.SharesSeaComponent(a.Tile, b.Tile);
        }

        public static int StapleTributeRange(SimulationConfig cfg, bool sameRiver, bool sameSea)
        {
            var ch = cfg.Chalcolithic;
            return ch.StapleTributeOverlandRange
                + Math.Max(sameRiver ? ch.StapleTributeRiverBonus : 0, sameSea ? ch.StapleTributeSailingBonus : 0);
        }

        public static int CorveeRange(SimulationConfig cfg, bool sameRiver)
        {
            var ch = cfg.Chalcolithic;
            return ch.CorveeOverlandRange + (sameRiver ? ch.CorveeRiverBonus : 0);
        }

        public static int WealthTributeRange(SimulationConfig cfg, bool sameRiver, bool sameSea)
        {
            var ch = cfg.Chalcolithic;
            return ch.WealthTributeOverlandRange
                + Math.Max(sameRiver ? ch.RiverTradeRangeBonus : 0, sameSea ? ch.SailingTradeRangeBonus : 0);
        }

        public static int ConfederacyRange(SimulationConfig cfg, bool sameRiver, bool sameSea)
        {
            var ch = cfg.Chalcolithic;
            return ch.ConfederacyBaseRange
                + Math.Max(sameRiver ? ch.RiverTradeRangeBonus : 0, sameSea ? ch.SailingTradeRangeBonus : 0);
        }

        public static double CorridorEffectiveDistance(int hexDist, bool sameRiver, bool sameSea)
        {
            double mult = 1.0;
            if (sameRiver) mult = Math.Min(mult, 0.50);
            if (sameSea) mult = Math.Min(mult, 0.45);
            return Math.Max(0, hexDist) * mult;
        }

        public static double CorridorTransportFactor(SimulationConfig cfg, int hexDist, bool sameRiver, bool sameSea)
        {
            double dEff = CorridorEffectiveDistance(hexDist, sameRiver, sameSea);
            double perHex = cfg != null ? Math.Max(0.01, cfg.TradeDistanceCostPerHex * 3.0) : 0.03;
            return Numbers.Clamp(1.0 - perHex * dEff, 0.25, 1.0);
        }

        // Reusable TLS flat BFS scratch for O(|Contacts|) observation target scans (zero per-call allocs).
        private sealed class PolityBfsScratch
        {
            private int[] stamp = Array.Empty<int>();
            private int[] steps = Array.Empty<int>();
            private int[] frontierA = new int[512];
            private int[] frontierB = new int[512];
            private int currentStamp;

            internal bool Build(WorldState w, int fromTile, int maxSteps)
            {
                var tiles = w.Tiles;
                int n = tiles.Length;
                if (stamp.Length < n)
                {
                    stamp = new int[n];
                    steps = new int[n];
                    currentStamp = 0;
                }
                if (currentStamp >= int.MaxValue - 4)
                {
                    Array.Clear(stamp, 0, stamp.Length);
                    currentStamp = 0;
                }
                currentStamp++;
                int mark = currentStamp;
                if (fromTile < 0 || fromTile >= n || maxSteps <= 0 || !tiles[fromTile].TraversableLand)
                    return false;

                var map = w.Map;
                stamp[fromTile] = mark;
                steps[fromTile] = 0;
                frontierA[0] = fromTile;
                int countA = 1;

                for (int step = 1; step <= maxSteps && countA > 0; step++)
                {
                    int countB = 0;
                    for (int i = 0; i < countA; i++)
                    {
                        int u = frontierA[i];
                        for (int dir = 0; dir < 6; dir++)
                        {
                            int nb = map.Neighbor(u, dir);
                            if (nb < 0 || stamp[nb] == mark || !tiles[nb].TraversableLand) continue;
                            stamp[nb] = mark;
                            steps[nb] = step;
                            if (frontierB.Length < countB + 1)
                                Array.Resize(ref frontierB, Math.Max(countB + 1, frontierB.Length * 2));
                            frontierB[countB++] = nb;
                        }
                    }
                    var tmp = frontierA; frontierA = frontierB; frontierB = tmp;
                    countA = countB;
                }
                return true;
            }

            internal int LandSteps(int tile)
                => tile >= 0 && tile < stamp.Length && stamp[tile] == currentStamp ? steps[tile] : int.MaxValue;
        }

        [ThreadStatic]
        private static PolityBfsScratch tlsBfsScratch;

        private static PolityBfsScratch GetBfsScratch()
            => tlsBfsScratch ?? (tlsBfsScratch = new PolityBfsScratch());

        // Exact O(hexDist) greedy TraversableLand walk: if a valid TraversableLand path of length
        // equal to hexDist exists (the triangle-inequality minimum, true for ~95%+ of continental pairs),
        // returns true so shortest land steps == hexDist without running a full radius-8 BFS.
        private static bool HasExactMinHopLandPath(WorldState w, int fromTile, int toTile, int hexDist)
        {
            if (hexDist == 0) return true;
            var tiles = w.Tiles;
            if (!tiles[fromTile].TraversableLand || !tiles[toTile].TraversableLand) return false;
            if (hexDist == 1) return true;
            var map = w.Map;
            int cur = fromTile;
            int rem = hexDist;
            while (rem > 1)
            {
                int next = -1;
                for (int dir = 0; dir < 6; dir++)
                {
                    int nb = map.Neighbor(cur, dir);
                    if (nb >= 0 && tiles[nb].TraversableLand && map.Distance(nb, toTile) == rem - 1)
                    {
                        next = nb;
                        break;
                    }
                }
                if (next < 0) return false;
                cur = next;
                rem--;
            }
            return true;
        }

        // Unweighted TraversableLand reachability within maxHops (fast greedy walk + zero-alloc TLS BFS fallback).
        // Shared by ComputeObservationTargets and Plan so valid emitted orders are never silently dropped on hills.
        internal static bool HasLandPathWithin(WorldState w, int fromTile, int toTile, int maxHops)
        {
            if (w?.Tiles == null || fromTile < 0 || fromTile >= w.Tiles.Length || toTile < 0 || toTile >= w.Tiles.Length)
                return false;
            int hexDist = w.Map.Distance(fromTile, toTile);
            if (hexDist > maxHops) return false;
            if (HasExactMinHopLandPath(w, fromTile, toTile, hexDist)) return true;
            var scratch = GetBfsScratch();
            return scratch.Build(w, fromTile, maxHops) && scratch.LandSteps(toTile) <= maxHops;
        }

        public static int AllowedTributeFormMask(WorldState w, Camp from, Camp to)
        {
            if (!Enabled(w) || from == null || to == null || from.Id == to.Id) return 0;
            bool sailing = FishingEconomy.SailingEnabled(w, from) || FishingEconomy.SailingEnabled(w, to);
            return AllowedTributeFormMask(w, from.Tile, to.Tile, sailing, null);
        }

        private static int AllowedTributeFormMask(WorldState w, int fromTile, int toTile, bool sailing, PolityBfsScratch prebuiltBfs)
        {
            if (w?.Tiles == null || fromTile < 0 || fromTile >= w.Tiles.Length || toTile < 0 || toTile >= w.Tiles.Length)
                return 0;
            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            int hexDist = w.Map.Distance(fromTile, toTile);
            var corridors = TradeCorridorIndex.For(w);
            bool sameRiver = corridors != null && corridors.SameRiverBasin(fromTile, toTile);
            bool sameSea = sailing && corridors != null && corridors.SharesSeaComponent(fromTile, toTile);

            int rStaple = StapleTributeRange(cfg, sameRiver, sameSea);
            int rCorvee = CorveeRange(cfg, sameRiver);
            int rWealth = WealthTributeRange(cfg, sameRiver, sameSea);
            if (hexDist > rWealth && hexDist > rStaple && hexDist > rCorvee)
                return 0;

            bool waterCorridor = (sameRiver && hexDist <= rWealth) || (sameSea && hexDist <= rWealth);
            int landHops = int.MaxValue;
            if (!waterCorridor || (!sameRiver && hexDist <= ch.CorveeOverlandRange))
            {
                if (fromTile == toTile) landHops = 0;
                else if (hexDist <= ch.WealthTributeOverlandRange)
                {
                    if (HasExactMinHopLandPath(w, fromTile, toTile, hexDist))
                        landHops = hexDist;
                    else if (prebuiltBfs != null)
                        landHops = prebuiltBfs.LandSteps(toTile);
                    else
                    {
                        var scratch = GetBfsScratch();
                        landHops = scratch.Build(w, fromTile, ch.WealthTributeOverlandRange)
                            ? scratch.LandSteps(toTile) : int.MaxValue;
                    }
                }
            }

            return BuildFormMaskFromLandHops(ch, hexDist, sameRiver, sameSea, rCorvee, landHops);
        }

        private static int BuildFormMaskFromLandHops(ChalcolithicSettings ch, int hexDist, bool sameRiver, bool sameSea, int rCorvee, int landHops)
        {
            int mask = 0;
            bool stapleOk = (sameRiver && hexDist <= ch.StapleTributeOverlandRange + ch.StapleTributeRiverBonus)
                || (sameSea && hexDist <= ch.StapleTributeOverlandRange + ch.StapleTributeSailingBonus)
                || (hexDist <= ch.StapleTributeOverlandRange && landHops <= ch.StapleTributeOverlandRange);
            if (stapleOk) mask |= 1 << (int)TributeForm.StapleFood;

            bool corveeOk = (sameRiver && hexDist <= rCorvee)
                || (hexDist <= ch.CorveeOverlandRange && landHops <= ch.CorveeOverlandRange);
            if (corveeOk) mask |= 1 << (int)TributeForm.CorveeLabor;

            bool wealthOk = (sameRiver && hexDist <= ch.WealthTributeOverlandRange + ch.RiverTradeRangeBonus)
                || (sameSea && hexDist <= ch.WealthTributeOverlandRange + ch.SailingTradeRangeBonus)
                || (hexDist <= ch.WealthTributeOverlandRange && landHops <= ch.WealthTributeOverlandRange);
            if (wealthOk)
            {
                mask |= 1 << (int)TributeForm.PortableWealth;
                mask |= 1 << (int)TributeForm.Livestock;
                mask |= 1 << (int)TributeForm.Captives;
            }
            return mask;
        }

        // Observation-safe O(|Contacts|) pre-validated target builder for SettlementObservation
        // (populates identically in Build and BuildForValidation, keeping BuildForValidation.KnownSettlements empty!).
        public static void ComputeObservationTargets(WorldState w, Camp c,
            out int[] confederacyTargets, out int[] patronageTargets, out PolityTributeTarget[] tributeTargets)
            => ComputeObservationTargets(w, c, null, null, null, -1, null, null,
                out confederacyTargets, out patronageTargets, out tributeTargets);

        // O(1)-lookup overload backed by PlanningIndex's pre-built polity maps (zero linear scans of Camps/Confederacies/Pacts/Truces).
        public static void ComputeObservationTargets(WorldState w, Camp c,
            IReadOnlyDictionary<int, Camp> campById,
            IReadOnlyDictionary<int, Confederacy> confByCamp,
            IReadOnlyDictionary<int, TributePact> overlordPactBySub,
            int mySubCount,
            HashSet<long> activeTrucePairs,
            HashSet<long> proposalCooldownPairs,
            out int[] confederacyTargets, out int[] patronageTargets, out PolityTributeTarget[] tributeTargets)
        {
            confederacyTargets = Array.Empty<int>();
            patronageTargets = Array.Empty<int>();
            tributeTargets = Array.Empty<PolityTributeTarget>();
            if (!Enabled(w) || c == null || c.Population <= 0 || w.Tiles == null || c.Tile < 0 || c.Tile >= w.Tiles.Length)
                return;
            var contacts = c.People?.Memory?.Contacts;
            if (contacts == null || contacts.Count == 0)
                return;

            var myOverlord = overlordPactBySub != null
                ? (overlordPactBySub.TryGetValue(c.Id, out var op) ? op : null)
                : OverlordPactOf(w, c.Id);
            if (myOverlord != null)
                return; // Subordinates cannot initiate Confederacy, Patronage, or DemandTribute orders.

            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            var myLeague = confByCamp != null
                ? (confByCamp.TryGetValue(c.Id, out var ml) ? ml : null)
                : ConfederacyOf(w, c.Id);
            int subCount = mySubCount >= 0 ? mySubCount : SubordinateCount(w, c.Id);

            bool canConfed = myLeague == null || myLeague.Members.Count < ch.MaxConfederacyMembers;
            bool canCoerce = PolityWarfareSeam.CanProjectCoercion(w, c)
                && CanAcceptAdditionalSubordinate(w, c, PactKind.CoercedVassal, subCount, knownIndependent: true);
            int ownMilBand = WarfareEconomy.ComputeMilitaryBand(w, c);

            var map = w.Map;
            int tileCount = w.Tiles.Length;
            int fromTile = c.Tile;
            bool sailing = FishingEconomy.SailingEnabled(w, c);
            var corridors = TradeCorridorIndex.For(w);

            int anchorTile = fromTile;
            if (myLeague != null && myLeague.AnchorCamp != c.Id)
            {
                if (campById != null)
                {
                    if (campById.TryGetValue(myLeague.AnchorCamp, out var anchorCamp) && anchorCamp != null)
                        anchorTile = anchorCamp.Tile;
                }
                else
                {
                    for (int i = 0; i < w.Camps.Count; i++)
                        if (w.Camps[i] != null && w.Camps[i].Id == myLeague.AnchorCamp) { anchorTile = w.Camps[i].Tile; break; }
                }
            }

            int maxLandBfs = Math.Max(ch.WealthTributeOverlandRange, ch.ConfederacyBaseRange);
            int maxAnyHex = Math.Max(WealthTributeRange(cfg, true, sailing), ConfederacyRange(cfg, true, sailing));
            PolityBfsScratch scratch = null;
            bool bfsBuilt = false;

            List<int> confList = null;
            List<int> patList = null;
            List<PolityTributeTarget> tribList = null;

            for (int i = 0; i < contacts.Count; i++)
            {
                var k = contacts[i];
                if (k == null || k.Moved || k.Tile < 0 || k.Tile >= tileCount) continue;
                if (k.Camp == c.Id || k.Owner == c.Player) continue;
                int hexDist = map.Distance(fromTile, k.Tile);
                if (hexDist > maxAnyHex) continue;
                if (myLeague != null && myLeague.Members.BinarySearch(k.Camp) >= 0) continue;

                bool sameRiver = corridors != null && corridors.SameRiverBasin(fromTile, k.Tile);
                bool sameSea = sailing && corridors != null && corridors.SharesSeaComponent(fromTile, k.Tile);
                int rWealth = WealthTributeRange(cfg, sameRiver, sameSea);
                int rConf = ConfederacyRange(cfg, sameRiver, sameSea);
                if (hexDist > rWealth && hexDist > rConf) continue;

                bool waterWealth = (sameRiver && hexDist <= ch.WealthTributeOverlandRange + ch.RiverTradeRangeBonus)
                    || (sameSea && hexDist <= ch.WealthTributeOverlandRange + ch.SailingTradeRangeBonus);
                bool waterConf = (sameRiver && hexDist <= ch.ConfederacyBaseRange + ch.RiverTradeRangeBonus)
                    || (sameSea && hexDist <= ch.ConfederacyBaseRange + ch.SailingTradeRangeBonus);

                long pairKey = PolityPlan.PairKey(c.Id, k.Camp);
                bool hasCooldown = proposalCooldownPairs != null
                    ? proposalCooldownPairs.Contains(pairKey)
                    : HasProposalCooldown(w, c.Id, k.Camp, w.Days);
                bool hasTruce = canCoerce && hexDist <= rWealth && (activeTrucePairs != null
                    ? activeTrucePairs.Contains(pairKey)
                    : HasActiveTruce(w, c.Id, k.Camp, w.Days));

                // Observation-safe patronage filtering: never target observed subordinates; allow a clearly stronger
                // non-predatory Patron to offer voluntary patronage that peels a weak town from a small League.
                int kEstMil = k.MilitaryBand > 0 ? k.MilitaryBand : HeuristicTribePolicy.InferMilitaryBandFromCoarse(k.SizeBand, k.FortificationBand);
                bool canPeelSmallLeague = myLeague == null
                    && k.ObservedConfederacySizeBand == 1
                    && ownMilBand >= kEstMil + 2
                    && c.PredatorReputation < 0.30;
                bool blockedForPatronage = k.ObservedOverlordCamp > 0
                    || (k.ObservedConfederacySizeBand > 0 && !canPeelSmallLeague);

                bool needLandConf = canConfed && !hasCooldown && !waterConf && hexDist <= ch.ConfederacyBaseRange;
                bool needLandPat = !hasCooldown && !blockedForPatronage && !waterWealth && hexDist <= ch.WealthTributeOverlandRange;
                bool needLandTrib = canCoerce && !hasTruce
                    && ((!waterWealth && hexDist <= ch.WealthTributeOverlandRange)
                        || (!sameRiver && hexDist <= ch.CorveeOverlandRange)
                        || (!sameRiver && !sameSea && hexDist <= ch.StapleTributeOverlandRange));

                int landSteps = int.MaxValue;
                if (hexDist == 0)
                {
                    landSteps = 0;
                }
                else if (hexDist <= maxLandBfs && (needLandConf || needLandPat || needLandTrib))
                {
                    if (HasExactMinHopLandPath(w, fromTile, k.Tile, hexDist))
                    {
                        landSteps = hexDist;
                    }
                    else
                    {
                        if (!bfsBuilt)
                        {
                            scratch = GetBfsScratch();
                            scratch.Build(w, fromTile, maxLandBfs);
                            bfsBuilt = true;
                        }
                        landSteps = scratch.LandSteps(k.Tile);
                    }
                }

                bool canPairConfed = false;
                if (canConfed && !hasCooldown && hexDist <= rConf
                    && (waterConf || landSteps <= ch.ConfederacyBaseRange))
                {
                    Confederacy otherLeague = confByCamp != null
                        ? (confByCamp.TryGetValue(k.Camp, out var ol) ? ol : null)
                        : ConfederacyOf(w, k.Camp);

                    int LookupTile(int campId)
                    {
                        if (campById != null)
                            return campById.TryGetValue(campId, out var cc) && cc != null ? cc.Tile : -1;
                        if (w.Camps != null)
                            for (int ci = 0; ci < w.Camps.Count; ci++)
                                if (w.Camps[ci] != null && w.Camps[ci].Id == campId) return w.Camps[ci].Tile;
                        return -1;
                    }

                    if (myLeague == null && otherLeague == null)
                    {
                        canPairConfed = map.Distance(anchorTile, k.Tile) <= ch.ConfederacyMaxSpan;
                    }
                    else if (myLeague != null && otherLeague == null)
                    {
                        canPairConfed = map.Distance(anchorTile, k.Tile) <= ch.ConfederacyMaxSpan;
                    }
                    else if (myLeague == null && otherLeague != null)
                    {
                        if (otherLeague.Members.Count < ch.MaxConfederacyMembers)
                        {
                            int otherAnchorTile = LookupTile(otherLeague.AnchorCamp);
                            if (otherAnchorTile >= 0 && map.Distance(otherAnchorTile, fromTile) <= ch.ConfederacyMaxSpan)
                                canPairConfed = true;
                        }
                    }
                    else if (myLeague.Id != otherLeague.Id)
                    {
                        if (myLeague.Members.Count + otherLeague.Members.Count <= ch.MaxConfederacyMembers)
                        {
                            var keep = myLeague.Members.Count > otherLeague.Members.Count
                                || (myLeague.Members.Count == otherLeague.Members.Count && myLeague.Id < otherLeague.Id)
                                ? myLeague : otherLeague;
                            var absorb = ReferenceEquals(keep, myLeague) ? otherLeague : myLeague;
                            int keepAnchorTile = LookupTile(keep.AnchorCamp);
                            if (keepAnchorTile >= 0)
                            {
                                bool allInSpan = true;
                                for (int mi = 0; mi < absorb.Members.Count; mi++)
                                {
                                    int mTile = LookupTile(absorb.Members[mi]);
                                    if (mTile < 0 || map.Distance(keepAnchorTile, mTile) > ch.ConfederacyMaxSpan)
                                    {
                                        allInSpan = false;
                                        break;
                                    }
                                }
                                canPairConfed = allInSpan;
                            }
                        }
                    }
                }
                if (canPairConfed)
                {
                    confList ??= new List<int>(4);
                    if (!confList.Contains(k.Camp))
                        confList.Add(k.Camp);
                }

                if (!hasCooldown && !blockedForPatronage && hexDist <= rWealth && (waterWealth || landSteps <= ch.WealthTributeOverlandRange))
                {
                    patList ??= new List<int>(4);
                    if (!patList.Contains(k.Camp))
                        patList.Add(k.Camp);
                }

                if (canCoerce && hexDist <= rWealth && !hasTruce)
                {
                    int rCorvee = CorveeRange(cfg, sameRiver);
                    int mask = BuildFormMaskFromLandHops(ch, hexDist, sameRiver, sameSea, rCorvee, landSteps);
                    if (mask != 0)
                    {
                        tribList ??= new List<PolityTributeTarget>(4);
                        bool dup = false;
                        for (int j = 0; j < tribList.Count; j++)
                            if (tribList[j].Camp == k.Camp) { dup = true; break; }
                        if (!dup)
                            tribList.Add(new PolityTributeTarget { Camp = k.Camp, AllowedFormMask = mask });
                    }
                }
            }

            if (confList != null && confList.Count > 0)
            {
                if (confList.Count > 1) confList.Sort();
                confederacyTargets = confList.ToArray();
            }
            if (patList != null && patList.Count > 0)
            {
                if (patList.Count > 1) patList.Sort();
                patronageTargets = patList.ToArray();
            }
            if (tribList != null && tribList.Count > 0)
            {
                if (tribList.Count > 1) tribList.Sort((a, b) => a.Camp.CompareTo(b.Camp));
                tributeTargets = tribList.ToArray();
            }
        }

        // ---- Portable Wealth Stock & Labor Valuation Helpers ----
        public static double GetPortableStock(Camp c, CraftGood good)
        {
            var inv = c?.Inventory;
            if (inv == null) return 0;
            switch (good)
            {
                case CraftGood.CopperSmelting: return Math.Max(0, inv.CopperIngots);
                case CraftGood.Cloth: return Math.Max(0, inv.Cloth);
                case CraftGood.AnimalFabric: return Math.Max(0, inv.AnimalFabric);
                case CraftGood.CopperTools: return Math.Max(0, inv.CopperTools);
                case CraftGood.Pots: return Math.Max(0, inv.Pots);
                default: return 0;
            }
        }

        public static void SetPortableStock(Camp c, CraftGood good, double value)
        {
            var inv = c?.Inventory;
            if (inv == null) return;
            double v = Math.Max(0, NonNegativeFinite(value));
            switch (good)
            {
                case CraftGood.CopperSmelting: inv.CopperIngots = v; break;
                case CraftGood.Cloth: inv.Cloth = v; break;
                case CraftGood.AnimalFabric: inv.AnimalFabric = v; break;
                case CraftGood.CopperTools: inv.CopperTools = v; break;
                case CraftGood.Pots: inv.Pots = v; break;
            }
        }

        public static double PortableGoodLaborValue(SimulationConfig cfg, CraftGood good, Dictionary<CraftGood, CraftRecipe> recipes = null)
        {
            var ch = cfg?.Chalcolithic;
            double intervalsPerYear = cfg != null && cfg.BaseDays > 0 ? cfg.DaysPerYear / cfg.BaseDays : 4.0;
            if (good == CraftGood.CopperSmelting)
                return Math.Max(0.50, ch != null ? CopperEconomy.ReferenceIngotLaborYears(cfg) : 2.5);
            if (good == CraftGood.CopperTools)
            {
                double ingotVal = Math.Max(0.50, ch != null ? CopperEconomy.ReferenceIngotLaborYears(cfg) : 2.5);
                double castYears = ch != null && ch.CopperToolOutputPerBaseDays > 0
                    ? 1.0 / (ch.CopperToolOutputPerBaseDays * intervalsPerYear) : 0.25;
                return Math.Max(0.50, ingotVal * (ch != null ? ch.IngotsPerCopperTool : 1.0) + castYears);
            }
            if (recipes != null && recipes.TryGetValue(good, out var r) && r != null && r.Rate > 1e-9)
                return Numbers.Clamp(1.0 / (r.Rate * intervalsPerYear), 0.15, 10.0);
            if (cfg != null)
            {
                var list = NeolithicProduction.Recipes(cfg);
                for (int i = 0; i < list.Length; i++)
                    if (list[i].Good == good && list[i].Rate > 1e-9)
                        return Numbers.Clamp(1.0 / (list[i].Rate * intervalsPerYear), 0.15, 10.0);
            }
            return 0.50;
        }

        private static bool CanMakePortableGood(WorldState w, Camp sub, CraftGood good)
        {
            if (sub == null || sub.Population <= 0 || sub.People == null) return false;
            switch (good)
            {
                case CraftGood.CopperSmelting:
                    return CopperEconomy.Enabled(w, sub) && CopperEconomy.SmelterCapacity(w, sub, w.Days) > 1e-6;
                case CraftGood.Cloth:
                    return CultivationEconomy.Enabled(sub) && sub.People.HasTech(NeolithicTech.Weaving);
                case CraftGood.AnimalFabric:
                    return CultivationEconomy.HusbandryEnabled(sub);
                case CraftGood.CopperTools:
                    return CopperEconomy.Enabled(w, sub) && sub.Inventory != null && sub.Inventory.CopperIngots > 0.5;
                case CraftGood.Pots:
                    return sub.People.HasTech(NeolithicTech.Pottery);
                default:
                    return false;
            }
        }

        // ---- Analytical Local Metrics (Sunk Capital, Bilateral Trade, Escape Tile, Levy) ----
        public static double BilateralTradeSignal(Camp observer, Camp partner)
        {
            if (observer?.CivicSocialMemory?.Partners == null || partner == null) return 0.0;
            var partners = observer.CivicSocialMemory.Partners;
            for (int i = 0; i < partners.Count; i++)
            {
                var p = partners[i];
                if (p != null && p.Camp == partner.Id && p.AnnualVolume > 0)
                {
                    double refVol = Math.Max(5.0, observer.Population * 0.12);
                    return Numbers.Clamp(p.AnnualVolume / (p.AnnualVolume + refVol), 0.0, 1.0);
                }
            }
            return 0.0;
        }

        public static double ComputeSunkCapitalShare(WorldState w, Camp c, Dictionary<int, double> canalsByOp = null)
        {
            if (w == null || c == null || c.Population <= 0 || w.Tiles == null || c.Tile < 0 || c.Tile >= w.Tiles.Length)
                return 0.0;
            var cfg = w.Config;
            double pop = Math.Max(1.0, (double)c.Population);
            double fixedPeople = NonNegativeFinite(NeolithicProduction.FixedHousingAt(w, c, w.Days) * cfg.Neolithic.HousingPeoplePerUnit);
            double lightPeople = NonNegativeFinite((c.Inventory?.LightHousingUnits ?? 0) * cfg.Neolithic.LightHousingPeoplePerUnit);
            double hFixed = Numbers.Clamp(fixedPeople / Math.Max(1e-9, fixedPeople + lightPeople + 0.50 * pop), 0.0, 1.0);

            double sumField = 0;
            int opFields = 0;
            foreach (int tId in w.Map.Radius(c.Tile, 1))
            {
                var tile = w.Tiles[tId];
                if (tile != null && tile.CultivationOperator == c.Id && tile.Cultivation > 0)
                {
                    sumField += Numbers.Clamp(tile.Cultivation, 0.0, 1.0);
                    opFields++;
                }
            }
            double qFields = opFields > 0 ? sumField / opFields : 0.0;

            double canals = 0;
            if (canalsByOp != null)
            {
                canalsByOp.TryGetValue(c.Id, out canals);
            }
            else if (w.Canals != null)
            {
                for (int i = 0; i < w.Canals.Count; i++)
                {
                    var seg = w.Canals[i];
                    if (seg != null && seg.Operator == c.Id)
                        canals += ClampFinite(seg.Construction, 0, 1);
                }
            }
            bool hasSite = KilnEconomy.Capacity(w, c, w.Days) > 1e-6 || CopperEconomy.SmelterCapacity(w, c, w.Days) > 1e-6;
            double fortNorm = PolityWarfareSeam.NormalizedFortification(w, c);

            return Numbers.Clamp(
                0.35 * hFixed
                + 0.30 * qFields
                + 0.15 * Math.Min(1.0, canals / 2.0)
                + (hasSite ? 0.10 : 0.0)
                + 0.10 * fortNorm, 0.0, 1.0);
        }

        public static int FindEscapeTile(WorldState w, Camp target, Camp aggressor, Dictionary<int, Camp> campsByTile = null)
        {
            if (w?.Tiles == null || target == null || aggressor == null) return -1;
            var map = w.Map;
            int budget = Math.Max(1, w.Config.CampMovement);
            int curDist = map.Distance(target.Tile, aggressor.Tile);
            int spacing = SubsistenceClaims.MobileSpacing(w.Config);

            if (campsByTile == null)
            {
                campsByTile = new Dictionary<int, Camp>(w.Camps.Count);
                for (int i = 0; i < w.Camps.Count; i++)
                    if (w.Camps[i] != null && w.Camps[i].Population > 0)
                        campsByTile[w.Camps[i].Tile] = w.Camps[i];
            }

            int bestTile = -1;
            int bestDist = curDist;
            int bestWater = -1;
            double bestFood = -1.0;

            foreach (int cand in map.Radius(target.Tile, budget))
            {
                if (cand == target.Tile || cand < 0 || cand >= w.Tiles.Length) continue;
                var tile = w.Tiles[cand];
                if (tile == null || !tile.TraversableLand) continue;
                int dist = map.Distance(cand, aggressor.Tile);
                if (dist <= curDist) continue;
                if (campsByTile.TryGetValue(cand, out var occ) && occ.Id != target.Id) continue;

                // O(spacing^2) local spacing check against alive camps (never scans w.Camps!).
                bool blocked = false;
                if (spacing > 1)
                {
                    foreach (int near in map.Radius(cand, spacing - 1))
                    {
                        if (campsByTile.TryGetValue(near, out var other) && other.Id != target.Id
                            && map.Distance(cand, near) < spacing)
                        {
                            blocked = true;
                            break;
                        }
                    }
                }
                if (blocked) continue;

                int water = tile.DrinkableWater > 0 ? 1 : 0;
                double food = NonNegativeFinite(tile.Food);
                if (bestTile < 0
                    || dist > bestDist
                    || (dist == bestDist && water > bestWater)
                    || (dist == bestDist && water == bestWater && food > bestFood + 1e-9)
                    || (dist == bestDist && water == bestWater && Math.Abs(food - bestFood) <= 1e-9 && cand < bestTile))
                {
                    bestTile = cand;
                    bestDist = dist;
                    bestWater = water;
                    bestFood = food;
                }
            }
            return bestTile;
        }

        public static double LevyProjectionMultiplier(WorldState w, Camp overlord, Dictionary<int, Camp> campsById = null)
        {
            if (!Enabled(w) || overlord == null || w.Polities?.Pacts == null || w.Polities.Pacts.Count == 0)
                return 1.0;
            bool govEnabled = GovernanceEconomy.Enabled(w);
            double eta = govEnabled ? GovernanceEconomy.EnforcementEfficacy(w, overlord) : 1.0;
            var pacts = w.Polities.Pacts;
            double bonus = 0.0;
            for (int i = 0; i < pacts.Count; i++)
            {
                var p = pacts[i];
                if (p == null || p.OverlordCamp != overlord.Id) continue;
                if (!govEnabled && (!p.DefensiveLevyOwed || !(p.Loyalty > 0))) continue;
                Camp sub = null;
                if (campsById != null) campsById.TryGetValue(p.SubordinateCamp, out sub);
                else
                {
                    for (int j = 0; j < w.Camps.Count; j++)
                        if (w.Camps[j] != null && w.Camps[j].Id == p.SubordinateCamp) { sub = w.Camps[j]; break; }
                }
                if (sub == null || sub.Population <= 0) continue;
                double contrib = govEnabled
                    ? GovernanceEconomy.SubordinateLevyContribution(w, p, eta)
                    : 0.15 * ClampFinite(p.Loyalty, 0, 1);
                if (!(contrib > Epsilon)) continue;
                CorridorFlags(w, overlord, sub, out int hexDist, out bool sameRiver, out bool sameSea);
                if (hexDist <= ConfederacyRange(w.Config, sameRiver, sameSea))
                    bonus += contrib;
            }
            return 1.0 + Math.Min(0.50, bonus);
        }

        private static double ProjectOffenseWithLevy(WorldState w, Camp from, Camp to, Dictionary<int, double> levyBonusByOverlord)
        {
            double baseOff = PolityWarfareSeam.ProjectOffense(w, from, to);
            if (!(baseOff > Epsilon)) return 0.0;
            double levy = levyBonusByOverlord != null && levyBonusByOverlord.TryGetValue(from.Id, out double b) ? b : 0.0;
            return baseOff * (1.0 + levy);
        }

        private static bool HasCopperSurplus(WorldState w, Camp c, double years)
        {
            if (!CopperEconomy.Enabled(w) || c?.Inventory == null) return false;
            double floor = CopperEconomy.TargetCopperTools(w, c, years) * w.Config.Chalcolithic.IngotsPerCopperTool;
            return c.Inventory.CopperIngots > floor + 1.0;
        }

        private static bool HasPortableWealthOutput(WorldState w, Camp sub)
        {
            if (sub == null) return false;
            var inv = sub.Inventory;
            if (inv != null && (inv.CopperIngots >= 1.0 || inv.Cloth >= 8.0 || inv.AnimalFabric >= 8.0 || inv.CopperTools >= 2.0 || inv.Pots >= 8.0))
                return true;
            return CanMakePortableGood(w, sub, CraftGood.CopperSmelting)
                || CanMakePortableGood(w, sub, CraftGood.Cloth)
                || CanMakePortableGood(w, sub, CraftGood.AnimalFabric)
                || CanMakePortableGood(w, sub, CraftGood.Pots);
        }

        private static int CountDomesticAnimals(WorldState w, Camp c, Dictionary<int, int> ownedAnimals)
        {
            if (c == null) return 0;
            if (ownedAnimals != null)
                return ownedAnimals.TryGetValue(c.Id, out int cached) ? cached : 0;
            if (w?.Herds == null) return 0;
            int total = 0;
            for (int i = 0; i < w.Herds.Count; i++)
            {
                var h = w.Herds[i];
                if (h != null && h.DomesticCamp == c.Id && h.Animals > 0)
                    total += h.Animals;
            }
            return total;
        }

        private static TributeForm BestDefaultForm(WorldState w, Camp overlord, Camp sub, Dictionary<int, int> ownedAnimals = null)
        {
            int mask = AllowedTributeFormMask(w, overlord, sub);
            if (mask == 0) return TributeForm.PortableWealth;

            double foodPerYr = Math.Max(1.0, PhysicalDemography.FoodPerPersonYear(w.Config));
            bool overlordAmpleFood = overlord != null && overlord.Population > 0
                && overlord.FoodNeedsMetRatio >= 0.98
                && overlord.Food >= overlord.Population * foodPerYr * 1.5;

            if (overlordAmpleFood)
            {
                double mOv = PolityWarfareSeam.MartialEthos(w, overlord);
                if ((mask & (1 << (int)TributeForm.Captives)) != 0
                    && mOv >= 0.25 && sub.Population >= 60
                    && (sub.Captives >= 2 || ClampFinite(overlord.CivicStratification, -1, 1) >= 0.15))
                    return TributeForm.Captives;

                int subAnimals = CountDomesticAnimals(w, sub, ownedAnimals);
                bool subCopperProducer = CopperEconomy.Enabled(w, sub) && (sub.Inventory?.CopperIngots >= 2.0 || CopperEconomy.SmelterCapacity(w, sub, w.Days) > 1e-6);
                if ((mask & (1 << (int)TributeForm.Livestock)) != 0
                    && subAnimals >= 4 && !subCopperProducer)
                    return TributeForm.Livestock;

                if ((mask & (1 << (int)TributeForm.PortableWealth)) != 0 && HasPortableWealthOutput(w, sub))
                    return TributeForm.PortableWealth;

                if ((mask & (1 << (int)TributeForm.CorveeLabor)) != 0 && overlord.IsVillage)
                    return TributeForm.CorveeLabor;
            }

            if ((mask & (1 << (int)TributeForm.StapleFood)) != 0)
                return TributeForm.StapleFood;
            if ((mask & (1 << (int)TributeForm.CorveeLabor)) != 0)
                return TributeForm.CorveeLabor;
            return TributeForm.PortableWealth;
        }

        // ---- Pure Same-Turn Political Handshake (TurnPlanning.Prepare / Draft) ----
        public static PolityPlan Plan(WorldState w, IReadOnlyList<Order> acceptedOrders, PhaseExecution execution = null)
        {
            if (!Enabled(w) || w.Camps == null || w.Camps.Count == 0)
                return PolityPlan.Empty;

            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            var horizon = TurnHorizon.Next(w);
            double years = horizon.Years;
            double days = horizon.Days;
            double turnEndDays = w.Days + days;
            var plan = new PolityPlan();

            // 1. Single-pass O(C + |H| + |Canals| + |P| + |L|) local indexes
            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            var campsByTile = new Dictionary<int, Camp>(w.Camps.Count);
            var effectivePosture = new Dictionary<int, TributeResponsePosture>(w.Camps.Count);
            var effectiveMutual = new Dictionary<int, bool>(w.Camps.Count);
            var workingFood = new Dictionary<int, double>(w.Camps.Count);
            var workingIngots = new Dictionary<int, double>(w.Camps.Count);
            var aliveCamps = new List<Camp>(w.Camps.Count);

            for (int i = 0; i < w.Camps.Count; i++)
            {
                var c = w.Camps[i];
                if (c == null) continue;
                campsById[c.Id] = c;
                effectivePosture[c.Id] = c.TributePosture;
                effectiveMutual[c.Id] = c.RequireMutualPolityConsent;
                if (c.Population > 0)
                {
                    aliveCamps.Add(c);
                    campsByTile[c.Tile] = c;
                    workingFood[c.Id] = Math.Max(0, c.Food);
                    workingIngots[c.Id] = Math.Max(0, c.Inventory?.CopperIngots ?? 0);
                }
            }
            aliveCamps.Sort((a, b) => a.Id.CompareTo(b.Id));

            var canalsByOp = new Dictionary<int, double>();
            if (w.Canals != null)
            {
                for (int i = 0; i < w.Canals.Count; i++)
                {
                    var seg = w.Canals[i];
                    if (seg == null || seg.Operator < 0) continue;
                    double built = ClampFinite(seg.Construction, 0, 1);
                    if (built > 0)
                        canalsByOp[seg.Operator] = (canalsByOp.TryGetValue(seg.Operator, out double prior) ? prior : 0) + built;
                }
            }

            var ownedAnimals = new Dictionary<int, int>();
            var transferableAnimals = new Dictionary<int, int>();
            if (w.Herds != null)
            {
                for (int i = 0; i < w.Herds.Count; i++)
                {
                    var h = w.Herds[i];
                    if (h == null || h.DomesticCamp < 0 || h.Animals <= 0) continue;
                    ownedAnimals[h.DomesticCamp] = (ownedAnimals.TryGetValue(h.DomesticCamp, out int oa) ? oa : 0) + h.Animals;
                    if (h.Animals >= 3)
                        transferableAnimals[h.DomesticCamp] = (transferableAnimals.TryGetValue(h.DomesticCamp, out int ta) ? ta : 0) + (h.Animals - 2);
                }
            }

            // Working virtual graph copies (strictly pure: never mutates w.Polities!)
            var workLeagues = new Dictionary<int, Confederacy>();
            var campLeague = new Dictionary<int, Confederacy>();
            var workPacts = new Dictionary<int, TributePact>();
            var subPact = new Dictionary<int, TributePact>();
            var subCount = new Dictionary<int, int>();
            var trucePairs = new HashSet<long>();
            var cooldownPairs = new HashSet<long>();
            var existingOffers = new Dictionary<long, List<PolityOffer>>();
            int nextVirtualId = w.Polities != null ? Math.Max(1, w.Polities.NextPolityId) : 1;

            if (w.Polities != null)
            {
                if (w.Polities.Confederacies != null)
                {
                    for (int i = 0; i < w.Polities.Confederacies.Count; i++)
                    {
                        var l = w.Polities.Confederacies[i];
                        if (l == null) continue;
                        var copy = l.Copy();
                        workLeagues[copy.Id] = copy;
                        for (int j = 0; j < copy.Members.Count; j++)
                            campLeague[copy.Members[j]] = copy;
                    }
                }
                if (w.Polities.Pacts != null)
                {
                    for (int i = 0; i < w.Polities.Pacts.Count; i++)
                    {
                        var p = w.Polities.Pacts[i];
                        if (p == null) continue;
                        var copy = p.Copy();
                        workPacts[copy.Id] = copy;
                        subPact[copy.SubordinateCamp] = copy;
                        subCount[copy.OverlordCamp] = (subCount.TryGetValue(copy.OverlordCamp, out int sc) ? sc : 0) + 1;
                    }
                }
                if (w.Polities.Truces != null)
                {
                    for (int i = 0; i < w.Polities.Truces.Count; i++)
                    {
                        var t = w.Polities.Truces[i];
                        if (t == null || !(t.EndDays > w.Days + 1e-9)) continue;
                        long key = PolityPlan.PairKey(t.CampA, t.CampB);
                        if (string.Equals(t.Reason, "ProposalCooldown", StringComparison.Ordinal))
                            cooldownPairs.Add(key);
                        else
                            trucePairs.Add(key);
                    }
                }
                if (w.Polities.Offers != null)
                {
                    for (int i = 0; i < w.Polities.Offers.Count; i++)
                    {
                        var o = w.Polities.Offers[i];
                        if (o == null || !(o.ExpiresDays > w.Days + 1e-9)) continue;
                        long key = PolityPlan.DirectedPairKey(o.FromCamp, o.ToCamp);
                        if (!existingOffers.TryGetValue(key, out var list))
                            existingOffers[key] = list = new List<PolityOffer>(2);
                        list.Add(o);
                    }
                }
            }

            // Compute opening enforcement efficacy & levy bonuses per overlord
            bool govEnabled = GovernanceEconomy.Enabled(w);
            var capitalStateByCamp = govEnabled && w.Polities != null
                ? GovernanceEconomy.BuildCapitalStateMap(w.Polities) : null;
            var openingEtaByOverlord = govEnabled ? new Dictionary<int, double>() : null;

            void RefreshOpeningGovernanceAndLevy()
            {
                plan.LevyBonusByOverlord.Clear();
                if (govEnabled)
                {
                    openingEtaByOverlord.Clear();
                    var openSubsByOv = new Dictionary<int, List<TributePact>>();
                    foreach (var p in workPacts.Values)
                    {
                        if (!campsById.TryGetValue(p.OverlordCamp, out var ovC) || ovC.Population <= 0) continue;
                        if (!campsById.TryGetValue(p.SubordinateCamp, out var sbC) || sbC.Population <= 0) continue;
                        if (!openSubsByOv.TryGetValue(p.OverlordCamp, out var sl))
                            openSubsByOv[p.OverlordCamp] = sl = new List<TributePact>(4);
                        sl.Add(p);
                    }
                    foreach (var kv in openSubsByOv)
                    {
                        campLeague.TryGetValue(kv.Key, out var ovLeague);
                        var m = GovernanceEconomy.ComputeCapitalMetrics(w, campsById[kv.Key], campsById, ovLeague, kv.Value);
                        openingEtaByOverlord[kv.Key] = m.EnforcementEfficacy;
                    }
                    foreach (var p in workPacts.Values)
                    {
                        if (!campsById.TryGetValue(p.OverlordCamp, out var ov) || ov.Population <= 0) continue;
                        if (!campsById.TryGetValue(p.SubordinateCamp, out var sb) || sb.Population <= 0) continue;
                        double eta = openingEtaByOverlord.TryGetValue(ov.Id, out double e) ? e : 1.0;
                        double contrib = GovernanceEconomy.SubordinateLevyContribution(w, p, eta);
                        if (!(contrib > Epsilon)) continue;
                        CorridorFlags(w, ov, sb, out int hexDist, out bool sameRiver, out bool sameSea);
                        if (hexDist <= ConfederacyRange(cfg, sameRiver, sameSea))
                        {
                            plan.LevyBonusByOverlord.TryGetValue(ov.Id, out double cur);
                            plan.LevyBonusByOverlord[ov.Id] = Math.Min(0.50, cur + contrib);
                        }
                    }
                    return;
                }

                foreach (var p in workPacts.Values)
                {
                    if (!p.DefensiveLevyOwed || !(p.Loyalty > 0)) continue;
                    if (!campsById.TryGetValue(p.OverlordCamp, out var ov) || ov.Population <= 0) continue;
                    if (!campsById.TryGetValue(p.SubordinateCamp, out var sb) || sb.Population <= 0) continue;
                    CorridorFlags(w, ov, sb, out int hexDist, out bool sameRiver, out bool sameSea);
                    if (hexDist <= ConfederacyRange(cfg, sameRiver, sameSea))
                    {
                        plan.LevyBonusByOverlord.TryGetValue(ov.Id, out double cur);
                        plan.LevyBonusByOverlord[ov.Id] = Math.Min(0.50, cur + 0.15 * ClampFinite(p.Loyalty, 0, 1));
                    }
                }
            }
            RefreshOpeningGovernanceAndLevy();

            // Extract relevant orders in canonical deterministic order
            var voluntaryMoves = new Dictionary<int, int>();
            var explicitRaids = new List<Order>();
            var renegOrders = new List<Order>();
            var confOrders = new List<Order>();
            var patOrders = new List<Order>();
            var demandOrders = new List<Order>();
            var directiveOrders = new List<Order>();
            var annexOrders = new List<Order>();
            var underAttack = new HashSet<int>();

            if (acceptedOrders != null)
            {
                for (int i = 0; i < acceptedOrders.Count; i++)
                {
                    var o = acceptedOrders[i];
                    if (o == null) continue;
                    switch (o.Kind)
                    {
                        case OrderKind.TributePosture:
                            if (campsById.ContainsKey(o.Entity) && Enum.IsDefined(typeof(TributeResponsePosture), o.Target))
                            {
                                var posture = (TributeResponsePosture)o.Target;
                                bool mutual = o.Population == 1;
                                effectivePosture[o.Entity] = posture;
                                effectiveMutual[o.Entity] = mutual;
                                plan.PostureChanges.Add(new PolityPostureChange
                                {
                                    Camp = o.Entity,
                                    Posture = posture,
                                    RequireMutualConsent = mutual
                                });
                            }
                            break;
                        case OrderKind.Move:
                            if (o.Destination >= 0) voluntaryMoves[o.Entity] = o.Destination;
                            break;
                        case OrderKind.LaunchRaid:
                            explicitRaids.Add(o);
                            underAttack.Add(o.Target);
                            break;
                        case OrderKind.RenegotiateOrSecede:
                            renegOrders.Add(o);
                            if (o.Population == 2) underAttack.Add(o.Target);
                            break;
                        case OrderKind.ProposeConfederacy:
                            confOrders.Add(o);
                            break;
                        case OrderKind.ProposePatronage:
                            patOrders.Add(o);
                            break;
                        case OrderKind.DemandTribute:
                            demandOrders.Add(o);
                            underAttack.Add(o.Target);
                            break;
                        case OrderKind.IssueDirective:
                            if (govEnabled) directiveOrders.Add(o);
                            break;
                        case OrderKind.AnnexOrSubjugate:
                            if (govEnabled)
                            {
                                annexOrders.Add(o);
                                if (o.Population >= (int)ConquestMode.ConquerAnnex && o.Population <= (int)ConquestMode.ConquerHarshSubjugate)
                                    underAttack.Add(o.Target);
                            }
                            break;
                    }
                }
            }
            plan.PostureChanges.Sort((a, b) => a.Camp.CompareTo(b.Camp));
            explicitRaids.Sort((a, b) => a.Entity.CompareTo(b.Entity));
            renegOrders.Sort((a, b) => a.Entity.CompareTo(b.Entity));
            confOrders.Sort((a, b) => a.Entity.CompareTo(b.Entity));
            patOrders.Sort((a, b) => a.Entity.CompareTo(b.Entity));
            demandOrders.Sort((a, b) => a.Entity.CompareTo(b.Entity));
            directiveOrders.Sort((a, b) => a.Entity.CompareTo(b.Entity));
            annexOrders.Sort((a, b) => a.Entity.CompareTo(b.Entity));

            var recipes = new Dictionary<CraftGood, CraftRecipe>();
            var recipeList = NeolithicProduction.Recipes(cfg);
            for (int i = 0; i < recipeList.Length; i++)
                recipes[recipeList[i].Good] = recipeList[i];

            var removedPacts = new HashSet<int>();
            var newSubmissionTargets = new HashSet<int>();
            var enforceDemands = new List<Order>();

            void RemoveCampFromLeague(int campId)
            {
                if (!campLeague.TryGetValue(campId, out var league)) return;
                campLeague.Remove(campId);
                league.Members.Remove(campId);
                plan.GraphMutations.Add(new PolityGraphMutation
                {
                    Kind = PolityMutationKind.ConfederacyLeave,
                    PolityId = league.Id,
                    CampA = campId
                });
                if (league.Members.Count < 2)
                {
                    for (int k = 0; k < league.Members.Count; k++)
                        campLeague.Remove(league.Members[k]);
                    workLeagues.Remove(league.Id);
                }
            }

            void ReleaseSubordinatesOf(int overlordId, bool emitMutations = true)
            {
                if (!subCount.TryGetValue(overlordId, out int cnt) || cnt <= 0) return;
                var toRelease = workPacts.Values.Where(p => p.OverlordCamp == overlordId).OrderBy(p => p.Id).ToArray();
                for (int k = 0; k < toRelease.Length; k++)
                {
                    var p = toRelease[k];
                    workPacts.Remove(p.Id);
                    subPact.Remove(p.SubordinateCamp);
                    removedPacts.Add(p.Id);
                    if (emitMutations)
                        plan.GraphMutations.Add(new PolityGraphMutation
                        {
                            Kind = PolityMutationKind.PactRemove,
                            PolityId = p.Id,
                            CampA = p.OverlordCamp,
                            CampB = p.SubordinateCamp
                        });
                }
                subCount[overlordId] = 0;
            }

            // ---- Step (a): Explicit RenegotiateOrSecede Orders ----
            for (int i = 0; i < renegOrders.Count; i++)
            {
                var o = renegOrders[i];
                if (!campsById.TryGetValue(o.Entity, out var actor) || actor.Population <= 0) continue;
                int mode = o.Population;

                // Leaving Confederacy
                if (mode == 0 && campLeague.TryGetValue(actor.Id, out var myL)
                    && (o.Target == myL.AnchorCamp || myL.Members.BinarySearch(o.Target) >= 0))
                {
                    RemoveCampFromLeague(actor.Id);
                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "ConfederacyLeft",
                        ActorCamp = actor.Id,
                        TargetCamp = myL.AnchorCamp,
                        PolityId = myL.Id
                    });
                    continue;
                }

                // Subordinate acting on own Overlord
                if (subPact.TryGetValue(actor.Id, out var myPact) && myPact.OverlordCamp == o.Target)
                {
                    if (mode == 0) // Secede
                    {
                        workPacts.Remove(myPact.Id);
                        subPact.Remove(actor.Id);
                        removedPacts.Add(myPact.Id);
                        if (subCount.TryGetValue(myPact.OverlordCamp, out int sc) && sc > 0)
                            subCount[myPact.OverlordCamp] = sc - 1;
                        plan.GraphMutations.Add(new PolityGraphMutation
                        {
                            Kind = PolityMutationKind.PactRemove,
                            PolityId = myPact.Id,
                            CampA = myPact.OverlordCamp,
                            CampB = actor.Id
                        });
                        double truceEnd = turnEndDays + days;
                        trucePairs.Add(PolityPlan.PairKey(actor.Id, myPact.OverlordCamp));
                        plan.GraphMutations.Add(new PolityGraphMutation
                        {
                            Kind = PolityMutationKind.TruceAdd,
                            CampA = Math.Min(actor.Id, myPact.OverlordCamp),
                            CampB = Math.Max(actor.Id, myPact.OverlordCamp),
                            EndDays = truceEnd,
                            Reason = "Secession"
                        });
                        plan.PlannedReports.Add(new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "VassalSeceded",
                            ActorCamp = actor.Id,
                            TargetCamp = myPact.OverlordCamp,
                            PolityId = myPact.Id,
                            PactKind = myPact.Kind
                        });
                    }
                    else if (mode == 1 && campsById.TryGetValue(myPact.OverlordCamp, out var ov) && ov.Population > 0)
                    {
                        double projO = ProjectOffenseWithLevy(w, ov, actor, plan.LevyBonusByOverlord);
                        double defS = PolityWarfareSeam.LocalDefense(w, actor);
                        bool accepted = myPact.AnnualBurdenShare > ch.TributeTierModest + 1e-9
                            && (projO < defS * 1.15 || myPact.Kind != PactKind.CoercedVassal || PolityWarfareSeam.MartialEthos(w, ov) < 0.15);
                        if (accepted)
                        {
                            double nextShare = myPact.AnnualBurdenShare > ch.TributeTierStandard + 1e-9
                                ? ch.TributeTierStandard : ch.TributeTierModest;
                            myPact.AnnualBurdenShare = nextShare;
                            myPact.Loyalty = Math.Min(1.0, myPact.Loyalty + 0.10);
                            plan.GraphMutations.Add(new PolityGraphMutation
                            {
                                Kind = PolityMutationKind.PactUpdate,
                                PolityId = myPact.Id,
                                BurdenShare = nextShare,
                                Loyalty = myPact.Loyalty,
                                Flag = myPact.WealthPatronageActive
                            });
                            plan.PlannedReports.Add(new PolityReport
                            {
                                Turn = w.Turn,
                                Kind = "VassalRenegotiated",
                                ActorCamp = actor.Id,
                                TargetCamp = ov.Id,
                                PolityId = myPact.Id,
                                Quantity = nextShare
                            });
                        }
                        else
                        {
                            myPact.Loyalty = Math.Max(0.0, myPact.Loyalty - 0.08);
                            plan.GraphMutations.Add(new PolityGraphMutation
                            {
                                Kind = PolityMutationKind.PactUpdate,
                                PolityId = myPact.Id,
                                BurdenShare = myPact.AnnualBurdenShare,
                                Loyalty = myPact.Loyalty,
                                Flag = myPact.WealthPatronageActive
                            });
                            plan.PlannedReports.Add(new PolityReport
                            {
                                Turn = w.Turn,
                                Kind = "PolityOfferDeclined",
                                ActorCamp = actor.Id,
                                TargetCamp = ov.Id,
                                PolityId = myPact.Id
                            });
                        }
                    }
                    continue;
                }

                // Overlord acting on own Subordinate
                if (subPact.TryGetValue(o.Target, out var targetPact) && targetPact.OverlordCamp == actor.Id)
                {
                    if (mode == 0) // Release
                    {
                        workPacts.Remove(targetPact.Id);
                        subPact.Remove(targetPact.SubordinateCamp);
                        removedPacts.Add(targetPact.Id);
                        if (subCount.TryGetValue(actor.Id, out int sc) && sc > 0) subCount[actor.Id] = sc - 1;
                        plan.GraphMutations.Add(new PolityGraphMutation
                        {
                            Kind = PolityMutationKind.PactRemove,
                            PolityId = targetPact.Id,
                            CampA = actor.Id,
                            CampB = targetPact.SubordinateCamp
                        });
                        plan.PlannedReports.Add(new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "VassalReleased",
                            ActorCamp = actor.Id,
                            TargetCamp = targetPact.SubordinateCamp,
                            PolityId = targetPact.Id
                        });
                    }
                    else if (mode == 1) // Ease / Enable Wealth Patronage
                    {
                        bool enableCopper = targetPact.WealthPatronageActive || HasCopperSurplus(w, actor, years);
                        double nextShare = targetPact.AnnualBurdenShare > ch.TributeTierStandard + 1e-9
                            ? ch.TributeTierStandard
                            : (targetPact.AnnualBurdenShare > ch.TributeTierModest + 1e-9 && !enableCopper ? ch.TributeTierModest : targetPact.AnnualBurdenShare);
                        targetPact.AnnualBurdenShare = nextShare;
                        targetPact.WealthPatronageActive = enableCopper;
                        targetPact.Loyalty = Math.Min(1.0, targetPact.Loyalty + 0.10);
                        plan.GraphMutations.Add(new PolityGraphMutation
                        {
                            Kind = PolityMutationKind.PactUpdate,
                            PolityId = targetPact.Id,
                            BurdenShare = nextShare,
                            Loyalty = targetPact.Loyalty,
                            Flag = enableCopper
                        });
                        plan.PlannedReports.Add(new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "VassalRenegotiated",
                            ActorCamp = actor.Id,
                            TargetCamp = targetPact.SubordinateCamp,
                            PolityId = targetPact.Id,
                            Quantity = nextShare
                        });
                    }
                    else if (mode == 2) // Enforce -> treat as coercive demand using pact's form & tier
                    {
                        int tier = targetPact.AnnualBurdenShare >= ch.TributeTierHeavy - 1e-6 ? 2
                            : targetPact.AnnualBurdenShare >= ch.TributeTierStandard - 1e-6 ? 1 : 0;
                        enforceDemands.Add(new Order(OrderKind.DemandTribute, actor.Id, targetPact.SubordinateCamp, -1, (int)targetPact.Form * 3 + tier));
                    }
                }
            }

            // ---- Step (a2): Slice D IssueDirective & PeacefulAnnex Orders ----
            if (govEnabled && (directiveOrders.Count > 0 || annexOrders.Count > 0))
            {
                bool anyGovChange = false;
                for (int i = 0; i < directiveOrders.Count; i++)
                {
                    var o = directiveOrders[i];
                    if (!campsById.TryGetValue(o.Entity, out var actor) || actor.Population <= 0) continue;
                    if (subPact.ContainsKey(actor.Id)) continue;
                    if (!subPact.TryGetValue(o.Target, out var targetPact) || targetPact.OverlordCamp != actor.Id) continue;
                    if (!campsById.TryGetValue(o.Target, out var sub) || sub.Population <= 0) continue;
                    if (!Enum.IsDefined(typeof(SubordinateDirective), o.Population)) continue;
                    var dir = (SubordinateDirective)o.Population;
                    if (!GovernanceEconomy.IsDirectiveAllowed(targetPact, dir)) continue;

                    targetPact.DirectiveKind = (int)dir;
                    targetPact.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, actor, sub, targetPact);
                    plan.GraphMutations.Add(new PolityGraphMutation
                    {
                        Kind = PolityMutationKind.DirectiveUpdate,
                        PolityId = targetPact.Id,
                        CampA = actor.Id,
                        CampB = sub.Id,
                        DirectiveKind = (int)dir,
                        BandwidthCost = targetPact.BandwidthCost
                    });
                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "DirectiveIssued",
                        ActorCamp = actor.Id,
                        TargetCamp = sub.Id,
                        PolityId = targetPact.Id,
                        PactKind = targetPact.Kind,
                        Quantity = (int)dir,
                        Detail = dir.ToString()
                    });
                    anyGovChange = true;
                }

                Dictionary<int, List<TributePact>> peacefulSubsByOverlord = null;
                for (int i = 0; i < annexOrders.Count; i++)
                {
                    var o = annexOrders[i];
                    if (o.Population != (int)ConquestMode.PeacefulAnnex) continue;
                    if (!campsById.TryGetValue(o.Entity, out var actor) || actor.Population <= 0) continue;
                    if (!campsById.TryGetValue(o.Target, out var target) || target.Population <= 0 || actor.Id == target.Id) continue;
                    if (subPact.ContainsKey(actor.Id)) continue;
                    if (!subPact.TryGetValue(o.Target, out var targetPact) || targetPact.OverlordCamp != actor.Id) continue;
                    if (targetPact.DirectlyIntegrated || targetPact.Kind == PactKind.DirectAnnexed) continue;

                    if (peacefulSubsByOverlord == null)
                    {
                        peacefulSubsByOverlord = new Dictionary<int, List<TributePact>>();
                        foreach (var wp in workPacts.Values)
                        {
                            if (removedPacts.Contains(wp.Id)) continue;
                            if (!peacefulSubsByOverlord.TryGetValue(wp.OverlordCamp, out var sl))
                                peacefulSubsByOverlord[wp.OverlordCamp] = sl = new List<TributePact>(4);
                            sl.Add(wp);
                        }
                    }

                    if (!GovernanceEconomy.CanDirectAnnex(w, actor, target, peaceful: true, campsById, campLeague, subPact, peacefulSubsByOverlord, out _))
                        continue;

                    double truceEnd = turnEndDays + ch.TributeTruceYears * cfg.DaysPerYear;
                    targetPact.Kind = PactKind.DirectAnnexed;
                    targetPact.DirectlyIntegrated = true;
                    targetPact.AnnualBurdenShare = Numbers.Clamp(targetPact.AnnualBurdenShare > 0 ? targetPact.AnnualBurdenShare : ch.TributeTierStandard, 0.12, 0.22);
                    targetPact.Loyalty = Math.Max(ClampFinite(targetPact.Loyalty, 0.0, 1.0), 0.78);
                    targetPact.PatronCredibility = Math.Max(ClampFinite(targetPact.PatronCredibility, 0.0, 1.0), 0.70);
                    targetPact.DefensiveLevyOwed = true;
                    targetPact.FamineReliefPromised = true;
                    targetPact.ConsecutiveDefaults = 0;
                    targetPact.NonAggressionUntilDays = Math.Max(targetPact.NonAggressionUntilDays, truceEnd);
                    targetPact.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, actor, target, targetPact);

                    plan.GraphMutations.Add(new PolityGraphMutation
                    {
                        Kind = PolityMutationKind.DirectAnnexUpgrade,
                        PolityId = targetPact.Id,
                        CampA = actor.Id,
                        CampB = target.Id,
                        PactKind = PactKind.DirectAnnexed,
                        TributeForm = targetPact.Form,
                        BurdenShare = targetPact.AnnualBurdenShare,
                        Loyalty = targetPact.Loyalty,
                        Credibility = targetPact.PatronCredibility,
                        DirectlyIntegrated = true,
                        DirectiveKind = targetPact.DirectiveKind,
                        BandwidthCost = targetPact.BandwidthCost,
                        EndDays = truceEnd
                    });
                    trucePairs.Add(PolityPlan.PairKey(actor.Id, target.Id));
                    plan.GraphMutations.Add(new PolityGraphMutation
                    {
                        Kind = PolityMutationKind.TruceAdd,
                        CampA = Math.Min(actor.Id, target.Id),
                        CampB = Math.Max(actor.Id, target.Id),
                        EndDays = truceEnd,
                        Reason = "Submission"
                    });
                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "DirectAnnexed",
                        ActorCamp = actor.Id,
                        TargetCamp = target.Id,
                        PolityId = targetPact.Id,
                        PactKind = PactKind.DirectAnnexed,
                        TributeForm = targetPact.Form,
                        Quantity = targetPact.AnnualBurdenShare,
                        Detail = "Peaceful"
                    });
                    anyGovChange = true;
                }

                if (anyGovChange)
                    RefreshOpeningGovernanceAndLevy();
            }

            // ---- Step (b): Voluntary ProposeConfederacy & ProposePatronage ----
            var confPairsProposed = new HashSet<long>();
            for (int i = 0; i < confOrders.Count; i++)
                confPairsProposed.Add(PolityPlan.DirectedPairKey(confOrders[i].Entity, confOrders[i].Target));

            var handledConfPairs = new HashSet<long>();
            for (int i = 0; i < confOrders.Count; i++)
            {
                var o = confOrders[i];
                long pairKey = PolityPlan.PairKey(o.Entity, o.Target);
                if (!handledConfPairs.Add(pairKey)) continue;
                if (!campsById.TryGetValue(o.Entity, out var a) || a.Population <= 0) continue;
                if (!campsById.TryGetValue(o.Target, out var b) || b.Population <= 0 || a.Id == b.Id) continue;
                if (subPact.ContainsKey(a.Id) || subPact.ContainsKey(b.Id)) continue;
                if (cooldownPairs.Contains(pairKey)) continue;

                CorridorFlags(w, a, b, out int hexDist, out bool sameRiver, out bool sameSea);
                int rConf = ConfederacyRange(cfg, sameRiver, sameSea);
                if (hexDist > rConf) continue;
                if (!sameRiver && !sameSea && !HasLandPathWithin(w, a.Tile, b.Tile, ch.ConfederacyBaseRange))
                    continue;

                campLeague.TryGetValue(a.Id, out var la);
                campLeague.TryGetValue(b.Id, out var lb);
                bool isMerge = la != null && lb != null;
                Confederacy keepLeague = null;
                Confederacy absorbLeague = null;
                if (isMerge)
                {
                    if (la.Id == lb.Id) continue;
                    if (trucePairs.Contains(pairKey)) continue;
                    if (la.Members.Count + lb.Members.Count > ch.MaxConfederacyMembers) continue;
                    keepLeague = la.Members.Count > lb.Members.Count
                        || (la.Members.Count == lb.Members.Count && la.Id < lb.Id)
                        ? la : lb;
                    absorbLeague = ReferenceEquals(keepLeague, la) ? lb : la;
                    if (!campsById.TryGetValue(keepLeague.AnchorCamp, out var keepAnchor) || keepAnchor.Population <= 0)
                        continue;
                    bool mergeValid = true;
                    for (int mi = 0; mi < absorbLeague.Members.Count; mi++)
                    {
                        int mId = absorbLeague.Members[mi];
                        if (!campsById.TryGetValue(mId, out var mc) || mc.Population <= 0 || subPact.ContainsKey(mId)
                            || w.Map.Distance(keepAnchor.Tile, mc.Tile) > ch.ConfederacyMaxSpan)
                        {
                            mergeValid = false;
                            break;
                        }
                    }
                    if (!mergeValid) continue;
                }
                var targetLeague = la ?? lb;
                var joiner = la != null ? b : a;
                if (!isMerge && targetLeague != null)
                {
                    if (targetLeague.Members.Count >= ch.MaxConfederacyMembers) continue;
                    if (campsById.TryGetValue(targetLeague.AnchorCamp, out var anchor)
                        && w.Map.Distance(anchor.Tile, joiner.Tile) > ch.ConfederacyMaxSpan)
                        continue;
                }

                bool mutual = confPairsProposed.Contains(PolityPlan.DirectedPairKey(b.Id, a.Id))
                    || HasPendingOffer(existingOffers, b.Id, a.Id, PolityOfferKind.ConfederacyInvite);
                bool bRequiresMutual = effectiveMutual.TryGetValue(b.Id, out bool rm) && rm;
                double sharedThreatB = SharedThreatSignal(w, b, campsById, campLeague);
                bool accepted = mutual || (!bRequiresMutual && EvaluateConfederacyAcceptance(w, b, a, sharedThreatB,
                    isMerge: isMerge,
                    joiningExisting: !isMerge && targetLeague != null,
                    sharedCorridor: sameRiver || sameSea,
                    leagueThreatHint: Math.Max(la?.SharedThreatMemory ?? 0.0, lb?.SharedThreatMemory ?? 0.0) * 0.50));

                if (accepted)
                {
                    bool crisisAid = o.Population == 1;
                    if (isMerge)
                    {
                        int wKeep = keepLeague.Members.Count;
                        int wAbs = absorbLeague.Members.Count;
                        double denom = Math.Max(1.0, (double)(wKeep + wAbs));
                        double blendedCoh = Numbers.Clamp((keepLeague.Cohesion * wKeep + absorbLeague.Cohesion * wAbs) / denom, 0.0, 1.0);
                        double blendedThreat = Numbers.Clamp((keepLeague.SharedThreatMemory * wKeep + absorbLeague.SharedThreatMemory * wAbs) / denom, 0.0, 1.0);
                        bool blendedAid = keepLeague.CrisisAidEnabled || absorbLeague.CrisisAidEnabled;

                        for (int mi = 0; mi < absorbLeague.Members.Count; mi++)
                        {
                            int mId = absorbLeague.Members[mi];
                            if (!keepLeague.Members.Contains(mId)) keepLeague.Members.Add(mId);
                            campLeague[mId] = keepLeague;
                        }
                        keepLeague.Members.Sort();
                        keepLeague.Cohesion = blendedCoh;
                        keepLeague.SharedThreatMemory = blendedThreat;
                        keepLeague.CrisisAidEnabled = blendedAid;
                        workLeagues.Remove(absorbLeague.Id);

                        plan.GraphMutations.Add(new PolityGraphMutation
                        {
                            Kind = PolityMutationKind.ConfederacyMerge,
                            PolityId = keepLeague.Id,
                            SecondaryPolityId = absorbLeague.Id,
                            CampA = a.Id,
                            CampB = b.Id,
                            Cohesion = blendedCoh,
                            ThreatMemory = blendedThreat,
                            Flag = blendedAid
                        });
                        plan.PlannedReports.Add(new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "ConfederacyMerged",
                            ActorCamp = a.Id,
                            TargetCamp = b.Id,
                            PolityId = keepLeague.Id,
                            Quantity = keepLeague.Members.Count
                        });
                    }
                    else if (targetLeague == null)
                    {
                        int id = nextVirtualId++;
                        int anchorId = Math.Min(a.Id, b.Id);
                        var created = new Confederacy
                        {
                            Id = id,
                            FoundedTurn = w.Turn,
                            FoundedDays = w.Days,
                            AnchorCamp = anchorId,
                            Members = new List<int> { anchorId, Math.Max(a.Id, b.Id) },
                            Cohesion = 0.65,
                            SharedThreatMemory = Math.Max(0.40, sharedThreatB),
                            LeadingMemberCamp = -1,
                            HegemonicDrift = 0,
                            CrisisAidEnabled = crisisAid
                        };
                        workLeagues[id] = created;
                        campLeague[a.Id] = created;
                        campLeague[b.Id] = created;
                        plan.GraphMutations.Add(new PolityGraphMutation
                        {
                            Kind = PolityMutationKind.ConfederacyFound,
                            PolityId = id,
                            CampA = a.Id,
                            CampB = b.Id,
                            Flag = crisisAid,
                            Cohesion = created.Cohesion,
                            ThreatMemory = created.SharedThreatMemory
                        });
                        plan.PlannedReports.Add(new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "ConfederacyFounded",
                            ActorCamp = a.Id,
                            TargetCamp = b.Id,
                            PolityId = id
                        });
                    }
                    else
                    {
                        targetLeague.Members.Add(joiner.Id);
                        targetLeague.Members.Sort();
                        campLeague[joiner.Id] = targetLeague;
                        plan.GraphMutations.Add(new PolityGraphMutation
                        {
                            Kind = PolityMutationKind.ConfederacyJoin,
                            PolityId = targetLeague.Id,
                            CampA = joiner.Id,
                            CampB = targetLeague.AnchorCamp
                        });
                        plan.PlannedReports.Add(new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "ConfederacyJoined",
                            ActorCamp = joiner.Id,
                            TargetCamp = targetLeague.AnchorCamp,
                            PolityId = targetLeague.Id
                        });
                    }
                }
                else if (bRequiresMutual)
                {
                    plan.GraphMutations.Add(new PolityGraphMutation
                    {
                        Kind = PolityMutationKind.OfferAdd,
                        CampA = a.Id,
                        CampB = b.Id,
                        OfferKind = PolityOfferKind.ConfederacyInvite,
                        Flag = o.Population == 1,
                        EndDays = turnEndDays + days
                    });
                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "PolityOfferSent",
                        ActorCamp = a.Id,
                        TargetCamp = b.Id
                    });
                }
                else
                {
                    if (ch.PolityProposalCooldownTurns > 0)
                        AddProposalCooldown(plan, cooldownPairs, a.Id, b.Id, turnEndDays + ch.PolityProposalCooldownTurns * days);
                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "PolityOfferDeclined",
                        ActorCamp = a.Id,
                        TargetCamp = b.Id
                    });
                }
            }

            // Voluntary ProposePatronage
            var patProposed = new Dictionary<long, int>(); // directed key -> mode
            for (int i = 0; i < patOrders.Count; i++)
                patProposed[PolityPlan.DirectedPairKey(patOrders[i].Entity, patOrders[i].Target)] = patOrders[i].Population;

            var handledPatPairs = new HashSet<long>();
            for (int i = 0; i < patOrders.Count; i++)
            {
                var o = patOrders[i];
                long pairKey = PolityPlan.PairKey(o.Entity, o.Target);
                if (!handledPatPairs.Add(pairKey)) continue;
                if (!campsById.TryGetValue(o.Entity, out var initiator) || initiator.Population <= 0) continue;
                if (!campsById.TryGetValue(o.Target, out var responder) || responder.Population <= 0 || initiator.Id == responder.Id) continue;
                if (cooldownPairs.Contains(pairKey)) continue;

                int mode = o.Population;
                bool initiatorIsPatron = mode == 0 || mode == 1;
                var patron = initiatorIsPatron ? initiator : responder;
                var client = initiatorIsPatron ? responder : initiator;
                bool wealthPatronage = mode == 1 || (!initiatorIsPatron && HasCopperSurplus(w, patron, years));

                // Single-tier & range validation (allow strong non-predatory patron to peel a weak town from a small league)
                if (subPact.ContainsKey(patron.Id) || subPact.ContainsKey(client.Id)) continue;
                if (subCount.TryGetValue(client.Id, out int clientSubs) && clientSubs > 0) continue;
                Confederacy clientLeague = null;
                if (campLeague.TryGetValue(client.Id, out clientLeague))
                {
                    if (campLeague.ContainsKey(patron.Id)) continue;
                    if (clientLeague.Members.Count > 3) continue;
                    bool clientLeagueWeak = clientLeague.Cohesion < 0.60
                        || SharedThreatSignal(w, client, campsById, campLeague) >= 0.35;
                    if (!clientLeagueWeak) continue;
                    if (WarfareEconomy.ComputeMilitaryBand(w, patron) < WarfareEconomy.ComputeMilitaryBand(w, client) + 2) continue;
                    if (patron.PredatorReputation >= 0.30) continue;
                }
                int patronSubs = subCount.TryGetValue(patron.Id, out int ps) ? ps : 0;
                if (!CanAcceptAdditionalSubordinate(w, patron, PactKind.PatronClient, patronSubs, knownIndependent: true)) continue;

                CorridorFlags(w, patron, client, out int hexDist, out bool sameRiver, out bool sameSea);
                if (hexDist > WealthTributeRange(cfg, sameRiver, sameSea)) continue;
                if (!sameRiver && !sameSea && !HasLandPathWithin(w, patron.Tile, client.Tile, ch.WealthTributeOverlandRange))
                    continue;

                bool mutual = false;
                if (patProposed.TryGetValue(PolityPlan.DirectedPairKey(responder.Id, initiator.Id), out int revMode))
                    mutual = initiatorIsPatron ? (revMode == 2) : (revMode == 0 || revMode == 1);
                if (!mutual)
                {
                    var expectedOfferKind = initiatorIsPatron ? PolityOfferKind.ClientRequest : PolityOfferKind.PatronOffer;
                    mutual = HasPendingOffer(existingOffers, responder.Id, initiator.Id, expectedOfferKind);
                }

                bool respRequiresMutual = effectiveMutual.TryGetValue(responder.Id, out bool rrm) && rrm;
                bool accepted = mutual || (!respRequiresMutual && EvaluatePatronageAcceptance(w, patron, client, initiatorIsPatron, wealthPatronage, campsById, campLeague, inSmallLeague: clientLeague != null, sharedCorridor: sameRiver || sameSea));

                if (accepted)
                {
                    if (clientLeague != null)
                    {
                        clientLeague.Members.Remove(client.Id);
                        campLeague.Remove(client.Id);
                        if (clientLeague.Members.Count < 2)
                        {
                            for (int mi = 0; mi < clientLeague.Members.Count; mi++)
                                campLeague.Remove(clientLeague.Members[mi]);
                            workLeagues.Remove(clientLeague.Id);
                        }
                        else if (clientLeague.AnchorCamp == client.Id)
                        {
                            clientLeague.AnchorCamp = clientLeague.Members[0];
                        }
                        plan.GraphMutations.Add(new PolityGraphMutation
                        {
                            Kind = PolityMutationKind.ConfederacyLeave,
                            PolityId = clientLeague.Id,
                            CampA = client.Id
                        });
                    }
                    int pactId = nextVirtualId++;
                    var form = BestDefaultForm(w, patron, client, ownedAnimals);
                    double cred = Math.Max(0.75, ClampFinite(patron.PatronReputation, 0, 1));
                    var created = new TributePact
                    {
                        Id = pactId,
                        OverlordCamp = patron.Id,
                        SubordinateCamp = client.Id,
                        Kind = PactKind.PatronClient,
                        Form = form,
                        AnnualBurdenShare = ch.TributeTierModest,
                        Loyalty = 0.80,
                        PatronCredibility = cred,
                        FoundedDays = w.Days,
                        LastUpdatedDays = w.Days,
                        NonAggressionUntilDays = turnEndDays + ch.TributeTruceYears * cfg.DaysPerYear,
                        DefensiveLevyOwed = true,
                        FamineReliefPromised = true,
                        WealthPatronageActive = wealthPatronage
                    };
                    if (govEnabled)
                        created.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, patron, client, created);
                    workPacts[pactId] = created;
                    subPact[client.Id] = created;
                    subCount[patron.Id] = patronSubs + 1;
                    plan.GraphMutations.Add(new PolityGraphMutation
                    {
                        Kind = PolityMutationKind.PactCreate,
                        PolityId = pactId,
                        CampA = patron.Id,
                        CampB = client.Id,
                        PactKind = PactKind.PatronClient,
                        TributeForm = form,
                        BurdenShare = created.AnnualBurdenShare,
                        Loyalty = created.Loyalty,
                        Credibility = created.PatronCredibility,
                        Flag = wealthPatronage,
                        BandwidthCost = created.BandwidthCost,
                        EndDays = created.NonAggressionUntilDays
                    });
                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "PatronPactFormed",
                        ActorCamp = patron.Id,
                        TargetCamp = client.Id,
                        PolityId = pactId,
                        PactKind = PactKind.PatronClient,
                        TributeForm = form,
                        Quantity = created.AnnualBurdenShare
                    });
                }
                else if (respRequiresMutual)
                {
                    plan.GraphMutations.Add(new PolityGraphMutation
                    {
                        Kind = PolityMutationKind.OfferAdd,
                        CampA = initiator.Id,
                        CampB = responder.Id,
                        OfferKind = initiatorIsPatron ? PolityOfferKind.PatronOffer : PolityOfferKind.ClientRequest,
                        Flag = wealthPatronage,
                        EndDays = turnEndDays + days
                    });
                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "PolityOfferSent",
                        ActorCamp = initiator.Id,
                        TargetCamp = responder.Id
                    });
                }
                else
                {
                    if (ch.PolityProposalCooldownTurns > 0)
                        AddProposalCooldown(plan, cooldownPairs, initiator.Id, responder.Id, turnEndDays + ch.PolityProposalCooldownTurns * days);
                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "PolityOfferDeclined",
                        ActorCamp = initiator.Id,
                        TargetCamp = responder.Id
                    });
                }
            }

            // ---- Step (c): Coercive Tribute Handshake ("Pay or Be Raided" -> Submit / Resist / Exit) & Slice D Conquests ----
            var allDemands = new List<Order>(demandOrders.Count + enforceDemands.Count);
            allDemands.AddRange(demandOrders);
            allDemands.AddRange(enforceDemands);

            // Order by strongest projected offense first (tie-break lowest attacker Id, then target Id)
            var scoredDemands = new List<(Order Order, double ProjOff, double DEff, bool River, bool Sea, TributeForm Form, double Share, bool IsEnforce, int ConquestMode, double GovDist)>(allDemands.Count + annexOrders.Count);
            for (int i = 0; i < allDemands.Count; i++)
            {
                var o = allDemands[i];
                bool isEnforce = i >= demandOrders.Count;
                if (!campsById.TryGetValue(o.Entity, out var att) || att.Population <= 0) continue;
                if (!campsById.TryGetValue(o.Target, out var def) || def.Population <= 0 || att.Id == def.Id) continue;
                if (subPact.ContainsKey(att.Id)) continue;
                if (!isEnforce)
                {
                    if (campLeague.TryGetValue(att.Id, out var la) && campLeague.TryGetValue(def.Id, out var lb) && la.Id == lb.Id) continue;
                    if (trucePairs.Contains(PolityPlan.PairKey(att.Id, def.Id))) continue;
                    bool alreadySub = subPact.TryGetValue(def.Id, out var existingP) && existingP.OverlordCamp == att.Id;
                    int attSubs = subCount.TryGetValue(att.Id, out int sc) ? sc : 0;
                    if (!alreadySub && !CanAcceptAdditionalSubordinate(w, att, PactKind.CoercedVassal, attSubs, knownIndependent: true)) continue;
                }

                int formIdx = o.Population / 3;
                int tierIdx = o.Population % 3;
                if (!Enum.IsDefined(typeof(TributeForm), formIdx)) continue;
                var form = (TributeForm)formIdx;
                double share = TributeTierShare(cfg, tierIdx);

                int allowedMask = AllowedTributeFormMask(w, att, def);
                if ((allowedMask & (1 << formIdx)) == 0) continue;

                double dEff = PolityWarfareSeam.EffectiveDistance(w, att, def, out bool reachable, out bool river, out bool sea);
                if (!reachable)
                {
                    double rugged = WarfareEconomy.OverlandDistance(w, att.Tile, def.Tile, Math.Max(ch.WealthTributeOverlandRange * 2, 16));
                    if (double.IsInfinity(rugged)) continue;
                    reachable = true;
                    dEff = rugged;
                }
                double baseOff = WarfareEconomy.ProjectedOffensivePower(w, att, att.Tile);
                double levy = plan.LevyBonusByOverlord.TryGetValue(att.Id, out double lv) ? lv : 0.0;
                double projOff = baseOff * WarfareEconomy.ProjectionFactor(cfg, dEff) * (1.0 + levy);
                if (projOff < ch.MinCoercionProjectionPower) continue;

                scoredDemands.Add((o, projOff, dEff, river, sea, form, share, isEnforce, 0, dEff));
            }

            if (govEnabled && annexOrders.Count > 0)
            {
                Dictionary<int, List<TributePact>> conquestSubsByOverlord = null;
                for (int i = 0; i < annexOrders.Count; i++)
                {
                    var o = annexOrders[i];
                    int modeVal = o.Population;
                    if (modeVal < (int)ConquestMode.ConquerAnnex || modeVal > (int)ConquestMode.ConquerHarshSubjugate)
                        continue;
                    if (!campsById.TryGetValue(o.Entity, out var att) || att.Population <= 0) continue;
                    if (!campsById.TryGetValue(o.Target, out var def) || def.Population <= 0 || att.Id == def.Id) continue;
                    if (subPact.ContainsKey(att.Id)) continue;
                    if (campLeague.TryGetValue(att.Id, out var la) && campLeague.TryGetValue(def.Id, out var lb) && la.Id == lb.Id) continue;
                    if (trucePairs.Contains(PolityPlan.PairKey(att.Id, def.Id))) continue;
                    bool alreadySub = subPact.TryGetValue(def.Id, out var existingP) && existingP.OverlordCamp == att.Id;
                    if (alreadySub && (existingP.DirectlyIntegrated || existingP.Kind == PactKind.DirectAnnexed)) continue;

                    double govDist = GovernanceEconomy.EffectiveDistance(w, att, def, out bool govReach, out bool govRiv, out bool govSea);
                    if (!govReach) continue;
                    if (w.Map.Distance(att.Tile, def.Tile) > WealthTributeRange(cfg, govRiv, govSea)) continue;

                    if (modeVal == (int)ConquestMode.ConquerAnnex)
                    {
                        if (conquestSubsByOverlord == null)
                        {
                            conquestSubsByOverlord = new Dictionary<int, List<TributePact>>();
                            foreach (var wp in workPacts.Values)
                            {
                                if (removedPacts.Contains(wp.Id)) continue;
                                if (!conquestSubsByOverlord.TryGetValue(wp.OverlordCamp, out var sl))
                                    conquestSubsByOverlord[wp.OverlordCamp] = sl = new List<TributePact>(4);
                                sl.Add(wp);
                            }
                        }
                        if (!GovernanceEconomy.CanDirectAnnex(w, att, def, peaceful: false, campsById, campLeague, subPact, conquestSubsByOverlord, out _))
                            continue;
                    }
                    else if (modeVal == (int)ConquestMode.ConquerNucleate)
                    {
                        if (govDist > ch.NucleationMaxEffectiveDistance + 1e-9)
                            continue;
                    }
                    else
                    {
                        int attSubs = subCount.TryGetValue(att.Id, out int sc) ? sc : 0;
                        if (!alreadySub && !CanAcceptAdditionalSubordinate(w, att, PactKind.CoercedVassal, attSubs, knownIndependent: true))
                            continue;
                    }

                    double raidDist = PolityWarfareSeam.EffectiveDistance(w, att, def, out bool raidReach, out bool raidRiv, out bool raidSea);
                    if (!raidReach)
                    {
                        double rugged = WarfareEconomy.OverlandDistance(w, att.Tile, def.Tile, Math.Max(ch.WealthTributeOverlandRange * 2, 16));
                        if (!double.IsInfinity(rugged))
                        {
                            raidDist = rugged;
                        }
                        else
                        {
                            raidDist = govDist;
                            raidRiv = govRiv;
                            raidSea = govSea;
                        }
                    }

                    double baseOff = WarfareEconomy.ProjectedOffensivePower(w, att, att.Tile);
                    double levy = plan.LevyBonusByOverlord.TryGetValue(att.Id, out double lv) ? lv : 0.0;
                    double projOff = baseOff * WarfareEconomy.ProjectionFactor(cfg, raidDist) * (1.0 + levy);
                    if (projOff < ch.MinCoercionProjectionPower) continue;

                    var form = BestDefaultForm(w, att, def, ownedAnimals);
                    double share = modeVal == (int)ConquestMode.ConquerHarshSubjugate
                        ? ch.TributeTierHeavy : ch.TributeTierStandard;
                    scoredDemands.Add((o, projOff, raidDist, raidRiv, raidSea, form, share, false, modeVal, govDist));
                }
            }

            scoredDemands.Sort((x, y) =>
            {
                int cmp = y.ProjOff.CompareTo(x.ProjOff);
                if (cmp != 0) return cmp;
                cmp = x.Order.Entity.CompareTo(y.Order.Entity);
                return cmp != 0 ? cmp : x.Order.Target.CompareTo(y.Order.Target);
            });

            var resolvedDemandTargets = new HashSet<int>();
            var usedAttackers = new HashSet<int>();

            for (int i = 0; i < scoredDemands.Count; i++)
            {
                var d = scoredDemands[i];
                var att = campsById[d.Order.Entity];
                var def = campsById[d.Order.Target];
                if (!usedAttackers.Add(att.Id)) continue;
                if (!resolvedDemandTargets.Add(def.Id))
                {
                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "CoercionCancelled",
                        ActorCamp = att.Id,
                        TargetCamp = def.Id,
                        Outcome = CoercionOutcome.InvalidOrCancelled
                    });
                    continue;
                }

                double dOwn = PolityWarfareSeam.LocalDefense(w, def);
                double dAllies = ComputeAlliedDefense(w, def, att, campLeague, subPact, underAttack, campsById,
                    out int patronCamp, out double patronDef, openingEtaByOverlord);
                if (dAllies > 0)
                    plan.AlliedDefensePowerByTarget[def.Id] = dAllies;
                if (patronCamp >= 0)
                {
                    plan.DefendingPatronByTarget[def.Id] = patronCamp;
                    plan.PatronDefenseCommittedByTarget[def.Id] = patronDef;
                }

                if (d.ConquestMode != 0)
                {
                    plan.ConquestPlans.Add(new PolityConquestPlan
                    {
                        AttackerCamp = att.Id,
                        TargetCamp = def.Id,
                        Mode = (ConquestMode)d.ConquestMode,
                        EffectiveDistance = d.GovDist,
                        RiverCorridor = d.River,
                        SailingCorridor = d.Sea
                    });
                    plan.BackedRaids.Add(new PolityBackedRaid
                    {
                        AttackerCamp = att.Id,
                        TargetCamp = def.Id,
                        PlannedTargetTile = def.Tile,
                        DemandedForm = d.Form,
                        DemandedShare = d.Share,
                        EffectiveDistance = d.DEff,
                        RiverCorridor = d.River,
                        SailingCorridor = d.Sea,
                        AlliedDefensePower = dAllies,
                        PatronDefenseCommitted = patronDef,
                        PatronCamp = patronCamp,
                        ConquestMode = d.ConquestMode
                    });
                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "ConquestLaunched",
                        ActorCamp = att.Id,
                        TargetCamp = def.Id,
                        TributeForm = d.Form,
                        Outcome = CoercionOutcome.Resisted,
                        Quantity = d.Share,
                        Detail = ((ConquestMode)d.ConquestMode).ToString()
                    });
                    continue;
                }

                var decision = DecideCoercionResponse(w, att, def, d.Form, d.Share, d.DEff, dOwn, dAllies,
                    effectivePosture[def.Id], voluntaryMoves, campsByTile, canalsByOp, years, out int escapeTile, out bool voluntaryExit);

                if (decision == CoercionOutcome.TargetExited)
                {
                    if (escapeTile >= 0)
                    {
                        plan.ExitMoves.Add(new PolityExitMove
                        {
                            Camp = def.Id,
                            FromTile = def.Tile,
                            EscapeTile = escapeTile,
                            AggressorCamp = att.Id,
                            DemandedForm = d.Form,
                            DemandedShare = d.Share,
                            VoluntaryMove = voluntaryExit
                        });
                    }
                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "CoercionExited",
                        ActorCamp = att.Id,
                        TargetCamp = def.Id,
                        TributeForm = d.Form,
                        Outcome = CoercionOutcome.TargetExited,
                        Quantity = d.Share
                    });
                }
                else if (decision == CoercionOutcome.Submitted)
                {
                    // Single-tier hierarchy cleanup on newly submitted camp
                    RemoveCampFromLeague(def.Id);
                    ReleaseSubordinatesOf(def.Id, emitMutations: false);
                    if (subPact.TryGetValue(def.Id, out var priorPact) && priorPact.OverlordCamp != att.Id)
                    {
                        workPacts.Remove(priorPact.Id);
                        subPact.Remove(def.Id);
                        removedPacts.Add(priorPact.Id);
                        if (subCount.TryGetValue(priorPact.OverlordCamp, out int psc) && psc > 0)
                            subCount[priorPact.OverlordCamp] = psc - 1;
                        plan.GraphMutations.Add(new PolityGraphMutation
                        {
                            Kind = PolityMutationKind.PactRemove,
                            PolityId = priorPact.Id,
                            CampA = priorPact.OverlordCamp,
                            CampB = def.Id
                        });
                    }

                    double truceEnd = turnEndDays + ch.TributeTruceYears * cfg.DaysPerYear;
                    TributePact activePact;
                    int scheduleIdx = plan.TributeSchedules.Count;

                    if (subPact.TryGetValue(def.Id, out var existingOwn) && existingOwn.OverlordCamp == att.Id)
                    {
                        existingOwn.Form = d.Form;
                        existingOwn.AnnualBurdenShare = d.Share;
                        existingOwn.Loyalty = Math.Max(existingOwn.Loyalty, 0.55);
                        existingOwn.ConsecutiveDefaults = 0;
                        existingOwn.NonAggressionUntilDays = truceEnd;
                        if (govEnabled)
                            existingOwn.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, att, def, existingOwn);
                        activePact = existingOwn;
                        plan.GraphMutations.Add(new PolityGraphMutation
                        {
                            Kind = PolityMutationKind.PactUpdate,
                            PolityId = existingOwn.Id,
                            TributeForm = d.Form,
                            BurdenShare = d.Share,
                            Loyalty = existingOwn.Loyalty,
                            Flag = existingOwn.WealthPatronageActive,
                            EndDays = truceEnd
                        });
                    }
                    else
                    {
                        int pactId = nextVirtualId++;
                        activePact = new TributePact
                        {
                            Id = pactId,
                            OverlordCamp = att.Id,
                            SubordinateCamp = def.Id,
                            Kind = PactKind.CoercedVassal,
                            Form = d.Form,
                            AnnualBurdenShare = d.Share,
                            Loyalty = Numbers.Clamp(0.65 - 0.60 * d.Share, 0.35, 0.70),
                            PatronCredibility = 0.40,
                            FoundedDays = w.Days,
                            LastUpdatedDays = w.Days,
                            NonAggressionUntilDays = truceEnd,
                            DefensiveLevyOwed = false,
                            FamineReliefPromised = false,
                            WealthPatronageActive = false
                        };
                        if (govEnabled)
                            activePact.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, att, def, activePact);
                        workPacts[pactId] = activePact;
                        subPact[def.Id] = activePact;
                        subCount[att.Id] = (subCount.TryGetValue(att.Id, out int sc) ? sc : 0) + 1;
                        plan.GraphMutations.Add(new PolityGraphMutation
                        {
                            Kind = PolityMutationKind.PactCreate,
                            PolityId = pactId,
                            CampA = att.Id,
                            CampB = def.Id,
                            PactKind = PactKind.CoercedVassal,
                            TributeForm = d.Form,
                            BurdenShare = d.Share,
                            Loyalty = activePact.Loyalty,
                            Credibility = activePact.PatronCredibility,
                            BandwidthCost = activePact.BandwidthCost,
                            EndDays = truceEnd,
                            ScheduleIndex = scheduleIdx
                        });
                    }

                    trucePairs.Add(PolityPlan.PairKey(att.Id, def.Id));
                    plan.GraphMutations.Add(new PolityGraphMutation
                    {
                        Kind = PolityMutationKind.TruceAdd,
                        CampA = Math.Min(att.Id, def.Id),
                        CampB = Math.Max(att.Id, def.Id),
                        EndDays = truceEnd,
                        Reason = "Submission"
                    });

                    newSubmissionTargets.Add(def.Id);
                    double submitCompliance = govEnabled && openingEtaByOverlord != null
                        && openingEtaByOverlord.TryGetValue(att.Id, out double attEta)
                        ? Math.Min(1.0, 0.50 + 0.50 * attEta)
                        : 1.0;
                    var sched = BuildTributeSchedule(w, att, def, activePact, submitCompliance, false, true, years, recipes,
                        ownedAnimals, transferableAnimals);
                    plan.TributeSchedules.Add(sched);
                    ApplyScheduleToPlan(plan, sched, years);

                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "CoercionSubmitted",
                        ActorCamp = att.Id,
                        TargetCamp = def.Id,
                        PolityId = activePact.Id,
                        PactKind = activePact.Kind,
                        TributeForm = d.Form,
                        Outcome = CoercionOutcome.Submitted,
                        Quantity = d.Share
                    });
                }
                else // Resisted -> BackedRaid
                {
                    plan.BackedRaids.Add(new PolityBackedRaid
                    {
                        AttackerCamp = att.Id,
                        TargetCamp = def.Id,
                        PlannedTargetTile = def.Tile,
                        DemandedForm = d.Form,
                        DemandedShare = d.Share,
                        EffectiveDistance = d.DEff,
                        RiverCorridor = d.River,
                        SailingCorridor = d.Sea,
                        AlliedDefensePower = dAllies,
                        PatronDefenseCommitted = patronDef,
                        PatronCamp = patronCamp
                    });
                    plan.PlannedReports.Add(new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "CoercionResisted",
                        ActorCamp = att.Id,
                        TargetCamp = def.Id,
                        TributeForm = d.Form,
                        Outcome = CoercionOutcome.Resisted,
                        Quantity = d.Share
                    });
                }
            }

            // Compute allied defense reinforcement for explicit Slice B LaunchRaid orders as well
            for (int i = 0; i < explicitRaids.Count; i++)
            {
                var o = explicitRaids[i];
                if (!campsById.TryGetValue(o.Entity, out var att) || att.Population <= 0) continue;
                if (!campsById.TryGetValue(o.Target, out var def) || def.Population <= 0) continue;
                if (plan.AlliedDefensePowerByTarget.ContainsKey(def.Id)) continue;
                double dAllies = ComputeAlliedDefense(w, def, att, campLeague, subPact, underAttack, campsById,
                    out int patronCamp, out double patronDef, openingEtaByOverlord);
                if (dAllies > 0) plan.AlliedDefensePowerByTarget[def.Id] = dAllies;
                if (patronCamp >= 0)
                {
                    plan.DefendingPatronByTarget[def.Id] = patronCamp;
                    plan.PatronDefenseCommittedByTarget[def.Id] = patronDef;
                }
            }

            // ---- Step (d): Confederacy Crisis Aid, Patron Famine Relief & Wealth-Finance Copper Gifts ----
            double foodPerPersonYear = Math.Max(1.0, PhysicalDemography.FoodPerPersonYear(cfg));
            double minStorageYears = Math.Max(1.0, cfg.MinimumStorageYears);
            var lastProd = Trade.LastProduction(w);
            var spareFood = new Dictionary<int, double>(aliveCamps.Count);
            for (int i = 0; i < aliveCamps.Count; i++)
            {
                var c = aliveCamps[i];
                double prod = lastProd.TryGetValue(c.Id, out double lp) && lp > 0 ? lp : 0.0;
                double consumption = c.Population * foodPerPersonYear * years;
                double reserveFloor = c.Population * foodPerPersonYear * (minStorageYears * 0.5);
                double needFloor = consumption + reserveFloor;
                double envelopeSurplus = Math.Max(0, workingFood[c.Id] + prod - needFloor);
                double safeKeepStock = Math.Max(0, consumption - prod * 0.75)
                    + c.Population * foodPerPersonYear * Math.Min(years * 0.25, 2.0);
                double stockAvail = Math.Max(0, workingFood[c.Id] - safeKeepStock);
                spareFood[c.Id] = Math.Min(envelopeSurplus, stockAvail);
            }

            // Confederacy Crisis Aid (canonical league order, member order)
            foreach (var league in workLeagues.Values.OrderBy(l => l.Id))
            {
                if (!league.CrisisAidEnabled || league.Members.Count < 2) continue;
                for (int vi = 0; vi < league.Members.Count; vi++)
                {
                    int vId = league.Members[vi];
                    if (!campsById.TryGetValue(vId, out var v) || v.Population <= 0) continue;
                    double vProd = lastProd.TryGetValue(v.Id, out double vlp) && vlp > 0 ? vlp : 0.0;
                    double targetFloor = v.Population * foodPerPersonYear * (years + minStorageYears * 0.25);
                    double granaryCrisisFloor = v.Population * foodPerPersonYear * Math.Min(years * 0.15, 3.0);
                    double vEnvelope = workingFood[v.Id] + vProd;
                    bool hungry = v.FoodNeedsMetRatio < 0.92
                        || v.DeficitTurns > 0
                        || workingFood[v.Id] < granaryCrisisFloor
                        || vEnvelope < targetFloor;
                    if (!hungry) continue;
                    double deficitGap = v.FoodNeedsMetRatio < 0.92
                        ? (1.0 - Math.Max(0.0, v.FoodNeedsMetRatio)) * v.Population * foodPerPersonYear * years : 0.0;
                    double granaryGap = Math.Max(0.0, granaryCrisisFloor - workingFood[v.Id]);
                    double shortfall = Math.Max(Math.Max(0.0, targetFloor - vEnvelope), Math.Max(deficitGap, granaryGap));
                    if (!(shortfall > 1e-6)) continue;

                    for (int mi = 0; mi < league.Members.Count && shortfall > 1e-6; mi++)
                    {
                        int mId = league.Members[mi];
                        if (mId == vId || !campsById.TryGetValue(mId, out var m) || m.Population <= 0) continue;
                        double spare = spareFood.TryGetValue(mId, out double sp) ? sp : 0;
                        if (!(spare > 1e-6)) continue;
                        CorridorFlags(w, m, v, out int hexDist, out bool sameRiver, out bool sameSea);
                        if (hexDist > ConfederacyRange(cfg, sameRiver, sameSea)) continue;
                        double eta = CorridorTransportFactor(cfg, hexDist, sameRiver, sameSea);
                        double donation = Math.Min(shortfall, spare * ch.ConfederacyCrisisAidMaxShare * eta);
                        if (!(donation > 1e-6)) continue;

                        spareFood[mId] = Math.Max(0, spare - donation);
                        workingFood[mId] = Math.Max(0, workingFood[mId] - donation);
                        workingFood[vId] += donation;
                        shortfall -= donation;

                        plan.FamineAid.Add(new PolityAidTransfer
                        {
                            FromCamp = mId,
                            ToCamp = vId,
                            PolityId = league.Id,
                            IsPatronRelief = false,
                            TargetFood = donation,
                            EffectiveDistance = CorridorEffectiveDistance(hexDist, sameRiver, sameSea)
                        });
                        AddDelta(plan.OpeningFoodDelta, mId, -donation);
                        AddDelta(plan.OpeningFoodDelta, vId, +donation);
                        GetOrCreateObligation(plan, mId).SentFamineAidFood += donation;
                        GetOrCreateObligation(plan, vId).ReceivedFamineAidFood += donation;
                    }
                }
            }

            // Patron Famine Relief & Wealth-Finance Copper Patronage
            var famineWaivedPacts = new HashSet<int>();
            foreach (var p in workPacts.Values.OrderBy(x => x.Id))
            {
                if (!campsById.TryGetValue(p.OverlordCamp, out var ov) || ov.Population <= 0) continue;
                if (!campsById.TryGetValue(p.SubordinateCamp, out var sub) || sub.Population <= 0) continue;
                CorridorFlags(w, ov, sub, out int hexDist, out bool sameRiver, out bool sameSea);
                if (hexDist > WealthTributeRange(cfg, sameRiver, sameSea)) continue;

                if (p.FamineReliefPromised)
                {
                    double subProd = lastProd.TryGetValue(sub.Id, out double slp) && slp > 0 ? slp : 0.0;
                    double clientFloor = sub.Population * foodPerPersonYear * (years + minStorageYears * 0.25);
                    double granaryCrisisFloor = sub.Population * foodPerPersonYear * Math.Min(years * 0.15, 3.0);
                    double subEnvelope = workingFood[sub.Id] + subProd;
                    bool hungry = sub.FoodNeedsMetRatio < 0.92
                        || sub.DeficitTurns > 0
                        || workingFood[sub.Id] < granaryCrisisFloor
                        || subEnvelope < clientFloor;
                    if (hungry)
                    {
                        famineWaivedPacts.Add(p.Id);
                        double spare = spareFood.TryGetValue(ov.Id, out double sp) ? sp : 0;
                        double deficitGap = sub.FoodNeedsMetRatio < 0.92
                            ? (1.0 - Math.Max(0.0, sub.FoodNeedsMetRatio)) * sub.Population * foodPerPersonYear * years : 0.0;
                        double granaryGap = Math.Max(0.0, granaryCrisisFloor - workingFood[sub.Id]);
                        double shortfall = Math.Max(Math.Max(0.0, clientFloor - subEnvelope), Math.Max(deficitGap, granaryGap));
                        if (spare > 1e-6 && shortfall > 1e-6)
                        {
                            double eta = CorridorTransportFactor(cfg, hexDist, sameRiver, sameSea);
                            double donation = Math.Min(shortfall, spare * ch.PatronFamineReliefMaxShare * eta);
                            if (donation > 1e-6)
                            {
                                spareFood[ov.Id] = Math.Max(0, spare - donation);
                                workingFood[ov.Id] = Math.Max(0, workingFood[ov.Id] - donation);
                                workingFood[sub.Id] += donation;
                                plan.FamineAid.Add(new PolityAidTransfer
                                {
                                    FromCamp = ov.Id,
                                    ToCamp = sub.Id,
                                    PolityId = p.Id,
                                    PactId = p.Id,
                                    IsPatronRelief = true,
                                    TargetFood = donation,
                                    EffectiveDistance = CorridorEffectiveDistance(hexDist, sameRiver, sameSea)
                                });
                                AddDelta(plan.OpeningFoodDelta, ov.Id, -donation);
                                AddDelta(plan.OpeningFoodDelta, sub.Id, +donation);
                                GetOrCreateObligation(plan, ov.Id).SentFamineAidFood += donation;
                                GetOrCreateObligation(plan, sub.Id).ReceivedFamineAidFood += donation;
                            }
                        }
                    }
                }

                if (p.WealthPatronageActive && ch.PatronGiftIngotsPerYear > 0)
                {
                    double domFloor = CopperEconomy.TargetCopperTools(w, ov, years) * ch.IngotsPerCopperTool;
                    double surplus = Math.Max(0, workingIngots[ov.Id] - domFloor);
                    double gift = Math.Min(ch.PatronGiftIngotsPerYear * years, 0.20 * surplus);
                    if (gift > 1e-6)
                    {
                        workingIngots[ov.Id] = Math.Max(0, workingIngots[ov.Id] - gift);
                        workingIngots[sub.Id] += gift;
                        plan.PatronGifts.Add(new PolityPatronGift
                        {
                            FromCamp = ov.Id,
                            ToCamp = sub.Id,
                            PactId = p.Id,
                            TargetIngots = gift
                        });
                        AddDelta(plan.OpeningIngotDelta, ov.Id, -gift);
                        AddDelta(plan.OpeningIngotDelta, sub.Id, +gift);
                        GetOrCreateObligation(plan, ov.Id).SentPatronIngots += gift;
                        GetOrCreateObligation(plan, sub.Id).ReceivedPatronIngots += gift;
                    }
                }
            }

            // ---- Step (e): Slice D Capital Metrics / Directives & Auto-Renewing TributePact Turn Schedules ----
            Dictionary<int, CapitalGovernanceMetrics> finalMetricsByOverlord = null;
            if (govEnabled)
            {
                var finalSubsByOverlord = new Dictionary<int, List<TributePact>>();
                foreach (var p in workPacts.Values)
                {
                    if (removedPacts.Contains(p.Id)) continue;
                    if (!campsById.TryGetValue(p.OverlordCamp, out var ovC) || ovC.Population <= 0) continue;
                    if (!campsById.TryGetValue(p.SubordinateCamp, out var sbC) || sbC.Population <= 0) continue;
                    if (!finalSubsByOverlord.TryGetValue(p.OverlordCamp, out var list))
                        finalSubsByOverlord[p.OverlordCamp] = list = new List<TributePact>(4);
                    list.Add(p);
                }

                finalMetricsByOverlord = new Dictionary<int, CapitalGovernanceMetrics>(finalSubsByOverlord.Count);
                var ovIds = new List<int>(finalSubsByOverlord.Keys);
                ovIds.Sort();
                for (int i = 0; i < ovIds.Count; i++)
                {
                    int ovId = ovIds[i];
                    var ov = campsById[ovId];
                    campLeague.TryGetValue(ovId, out var ovLeague);
                    var metrics = GovernanceEconomy.ComputeCapitalMetrics(w, ov, campsById, ovLeague, finalSubsByOverlord[ovId]);
                    finalMetricsByOverlord[ovId] = metrics;

                    plan.CapitalOverextension[ovId] = metrics.OverextensionRatio;
                    plan.CapitalEnforcementEfficacy[ovId] = metrics.EnforcementEfficacy;

                    int shockPosture = 0;
                    double recentShock = 0.0;
                    if (capitalStateByCamp != null && capitalStateByCamp.TryGetValue(ovId, out var capSt) && capSt != null)
                    {
                        shockPosture = capSt.ShockPostureApplied;
                        recentShock = ClampFinite(capSt.RecentShockSeverity, 0.0, 1.0);
                    }
                    plan.CapitalShockPosture[ovId] = shockPosture;
                    plan.CapitalRecentShockSeverity[ovId] = recentShock;

                    var capObl = GetOrCreateObligation(plan, ovId);
                    capObl.EnforcementEfficacy = metrics.EnforcementEfficacy;
                    capObl.DesiredPoliticalStewards = metrics.DesiredPoliticalStewards;
                    capObl.OverextensionRatio = metrics.OverextensionRatio;
                    capObl.ShockPostureApplied = shockPosture;
                }
            }

            foreach (var p in workPacts.Values.OrderBy(x => x.Id))
            {
                if (removedPacts.Contains(p.Id)) continue;
                if (!campsById.TryGetValue(p.OverlordCamp, out var ov) || ov.Population <= 0) continue;
                if (!campsById.TryGetValue(p.SubordinateCamp, out var sub) || sub.Population <= 0) continue;

                double eta = 1.0;
                if (govEnabled && finalMetricsByOverlord != null && finalMetricsByOverlord.TryGetValue(ov.Id, out var ovMetrics))
                    eta = ovMetrics.EnforcementEfficacy;

                if (govEnabled)
                {
                    var spec = GovernanceEconomy.DirectiveSpecFor(w, p, eta);
                    bool integrated = p.DirectlyIntegrated || p.Kind == PactKind.DirectAnnexed;
                    if (spec.IsActive)
                        plan.SubordinateDirectives[sub.Id] = spec;
                    var subObl = GetOrCreateObligation(plan, sub.Id);
                    subObl.OverlordCamp = ov.Id;
                    subObl.PactId = p.Id;
                    subObl.PactKind = p.Kind;
                    subObl.DirectlyIntegrated = integrated;
                    subObl.ActiveDirectiveKind = (int)spec.Directive;
                    subObl.EnforcementEfficacy = eta;
                    subObl.DirectiveSpec = spec;
                }

                if (newSubmissionTargets.Contains(p.SubordinateCamp)) continue; // Already scheduled on Submit
                if ((AllowedTributeFormMask(w, ov, sub) & (1 << (int)p.Form)) == 0) continue;

                double phi = govEnabled
                    ? GovernanceEconomy.EffectiveComplianceMultiplier(w, p, eta)
                    : ComplianceMultiplier(cfg, p.Loyalty);
                if (!(phi > 1e-9)) continue;
                bool waived = famineWaivedPacts.Contains(p.Id);

                var sched = BuildTributeSchedule(w, ov, sub, p, phi, waived, false, years, recipes,
                    ownedAnimals, transferableAnimals);
                plan.TributeSchedules.Add(sched);
                ApplyScheduleToPlan(plan, sched, years);
            }

            // ---- Step (f): Bilateral Trade Modifiers & Deterministic 64-bit CampStamps ----
            foreach (var league in workLeagues.Values.OrderBy(l => l.Id))
            {
                if (league.Members.Count < 2) continue;
                double mult = Numbers.Clamp(1.0 - ch.ConfederacyTradeMarginReduction * ClampFinite(league.Cohesion, 0, 1), 0.20, 1.0);
                var mod = new PolityTradeModifier(ch.ConfederacyTradeRangeBonus, mult, true, false);
                for (int i = 0; i < league.Members.Count; i++)
                    for (int j = i + 1; j < league.Members.Count; j++)
                        plan.TradeModifiers[PolityPlan.PairKey(league.Members[i], league.Members[j])] = mod;
            }
            foreach (var p in workPacts.Values.OrderBy(x => x.Id))
            {
                if (govEnabled)
                {
                    bool integrated = p.DirectlyIntegrated || p.Kind == PactKind.DirectAnnexed;
                    double eta = finalMetricsByOverlord != null && finalMetricsByOverlord.TryGetValue(p.OverlordCamp, out var ovM)
                        ? ovM.EnforcementEfficacy : 1.0;
                    var dirSpec = GovernanceEconomy.DirectiveSpecFor(w, p, eta);
                    double exportAffinity = dirSpec.Directive == SubordinateDirective.ExportCopperOrCraft
                        ? dirSpec.CapitalTradeAffinityBonus : 0.0;

                    if (integrated)
                    {
                        plan.TradeModifiers[PolityPlan.PairKey(p.OverlordCamp, p.SubordinateCamp)]
                            = GovernanceEconomy.IntegratedTradeModifier(w, eta, exportAffinity);
                    }
                    else if (p.Kind != PactKind.CoercedVassal)
                    {
                        double mult = Numbers.Clamp(1.0 - ch.PatronTradeMarginReduction, 0.20, 1.0);
                        plan.TradeModifiers[PolityPlan.PairKey(p.OverlordCamp, p.SubordinateCamp)]
                            = new PolityTradeModifier(ch.PatronTradeRangeBonus, mult, true, false, exportAffinity);
                    }
                    else if (exportAffinity > Epsilon)
                    {
                        plan.TradeModifiers[PolityPlan.PairKey(p.OverlordCamp, p.SubordinateCamp)]
                            = new PolityTradeModifier(0, 1.0, false, false, exportAffinity);
                    }
                    continue;
                }
                if (p.Kind == PactKind.CoercedVassal && !p.DirectlyIntegrated) continue;
                double multC = Numbers.Clamp(1.0 - ch.PatronTradeMarginReduction, 0.20, 1.0);
                plan.TradeModifiers[PolityPlan.PairKey(p.OverlordCamp, p.SubordinateCamp)]
                    = new PolityTradeModifier(ch.PatronTradeRangeBonus, multC, true, p.DirectlyIntegrated);
            }

            RecomputeAllCampStamps(plan, aliveCamps);
            return plan;
        }

        // Called in TurnPlanning.Prepare right after CampPlacement.Resolve and BEFORE Trade.Plan / DemandControl.
        internal static void ReconcileBlockedExits(WorldState w, PolityPlan plan, CampPlacement placement)
        {
            if (placement == null) return;
            ReconcileBlockedExits(w, plan, placement.Destinations, placement.Blocked);
        }

        public static void ReconcileBlockedExits(WorldState w, PolityPlan plan,
            IReadOnlyDictionary<int, int> resolvedDestinations, IReadOnlyCollection<int> blockedCamps)
        {
            if (!Enabled(w) || plan == null || plan.ExitMoves.Count == 0) return;

            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            for (int i = 0; i < w.Camps.Count; i++)
                if (w.Camps[i] != null) campsById[w.Camps[i].Id] = w.Camps[i];

            for (int i = 0; i < plan.ExitMoves.Count; i++)
            {
                var ex = plan.ExitMoves[i];
                if (ex == null) continue;
                bool isBlocked = (blockedCamps != null && blockedCamps.Contains(ex.Camp))
                    || (resolvedDestinations != null && resolvedDestinations.TryGetValue(ex.Camp, out int dest) && dest == ex.FromTile);
                if (!isBlocked) continue;

                ex.Blocked = true;
                plan.BlockedExitCamps.Add(ex.Camp);

                // Replace the earlier CoercionExited report with BlockedExitFission
                for (int r = plan.PlannedReports.Count - 1; r >= 0; r--)
                {
                    var rep = plan.PlannedReports[r];
                    if (rep.Kind == "CoercionExited" && rep.TargetCamp == ex.Camp && rep.ActorCamp == ex.AggressorCamp)
                    {
                        rep.Kind = "BlockedExitFission";
                        rep.Outcome = CoercionOutcome.BlockedExitFission;
                        break;
                    }
                }

                // Fallback to Resist (BackedRaid) so the aggressor's demand resolves physically on-tile,
                // while Close-phase Fission reads camp.EmergencyExitFission for distress-fission escape.
                if (campsById.TryGetValue(ex.AggressorCamp, out var att) && att.Population > 0
                    && campsById.TryGetValue(ex.Camp, out var def) && def.Population > 0)
                {
                    double dEff = PolityWarfareSeam.EffectiveDistance(w, att, def, out bool reachable, out bool river, out bool sea);
                    if (!reachable)
                    {
                        double rugged = WarfareEconomy.OverlandDistance(w, att.Tile, def.Tile, Math.Max(w.Config.Chalcolithic.WealthTributeOverlandRange * 2, 16));
                        if (!double.IsInfinity(rugged))
                        {
                            reachable = true;
                            dEff = rugged;
                        }
                    }
                    if (reachable)
                    {
                        plan.AlliedDefensePowerByTarget.TryGetValue(def.Id, out double allies);
                        plan.PatronDefenseCommittedByTarget.TryGetValue(def.Id, out double patDef);
                        int patCamp = plan.DefendingPatronByTarget.TryGetValue(def.Id, out int pc) ? pc : -1;
                        plan.BackedRaids.Add(new PolityBackedRaid
                        {
                            AttackerCamp = att.Id,
                            TargetCamp = def.Id,
                            PlannedTargetTile = def.Tile,
                            DemandedForm = ex.DemandedForm,
                            DemandedShare = ex.DemandedShare,
                            EffectiveDistance = dEff,
                            RiverCorridor = river,
                            SailingCorridor = sea,
                            AlliedDefensePower = allies,
                            PatronDefenseCommitted = patDef,
                            PatronCamp = patCamp
                        });
                    }
                }
                plan.CampStamps[ex.Camp] = ComputeCampStamp(plan, ex.Camp);
            }
        }

        // ---- Resolve Open (TurnResolver.Resolve, BEFORE Trade.Settle & Dispatch) ----
        public static PolitySettlement Open(WorldState w, PolityPlan plan, TurnRecord record)
        {
            if (!Enabled(w) || plan == null) return null;
            var settlement = new PolitySettlement(plan);
            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            for (int i = 0; i < w.Camps.Count; i++)
            {
                var c = w.Camps[i];
                if (c == null) continue;
                campsById[c.Id] = c;
                c.TributeExports = null;
                c.TributeOwed = null;
                c.PolityObligation = null;
                c.CorveeBuilderYears = 0;
                c.EmergencyExitFission = false;
            }

            // 1. Apply TributePosture policy orders
            for (int i = 0; i < plan.PostureChanges.Count; i++)
            {
                var chg = plan.PostureChanges[i];
                if (campsById.TryGetValue(chg.Camp, out var c))
                {
                    c.TributePosture = chg.Posture;
                    c.RequireMutualPolityConsent = chg.RequireMutualConsent;
                }
            }

            // 2. Commit planned graph mutations canonically onto WorldState.Polities (strictly O(C + |L| + |P| + |T| + M))
            var virtualToRealId = new Dictionary<int, int>();
            int MapPolityId(int id) => virtualToRealId.TryGetValue(id, out int realId) ? realId : id;
            if (plan.GraphMutations.Count > 0)
            {
                var graph = EnsureGraph(w);
                var cfg = w.Config;
                var ch = cfg.Chalcolithic;

                var confById = new Dictionary<int, Confederacy>(graph.Confederacies.Count);
                var confByCamp = new Dictionary<int, Confederacy>(graph.Confederacies.Count * 4);
                for (int i = 0; i < graph.Confederacies.Count; i++)
                {
                    var l = graph.Confederacies[i];
                    if (l == null) continue;
                    confById[l.Id] = l;
                    for (int j = 0; j < l.Members.Count; j++)
                        confByCamp[l.Members[j]] = l;
                }

                var pactById = new Dictionary<int, TributePact>(graph.Pacts.Count);
                var pactBySub = new Dictionary<int, TributePact>(graph.Pacts.Count);
                var subsByOverlord = new Dictionary<int, List<TributePact>>();
                for (int i = 0; i < graph.Pacts.Count; i++)
                {
                    var p = graph.Pacts[i];
                    if (p == null) continue;
                    pactById[p.Id] = p;
                    pactBySub[p.SubordinateCamp] = p;
                    if (!subsByOverlord.TryGetValue(p.OverlordCamp, out var sl))
                        subsByOverlord[p.OverlordCamp] = sl = new List<TributePact>(4);
                    sl.Add(p);
                }

                var truceByKey = new Dictionary<(int, int, string), DiplomaticTruce>(graph.Truces.Count);
                for (int i = 0; i < graph.Truces.Count; i++)
                {
                    var t = graph.Truces[i];
                    if (t == null) continue;
                    truceByKey[(t.CampA, t.CampB, t.Reason ?? "Truce")] = t;
                }

                var offerByKey = new Dictionary<(int, int, PolityOfferKind), PolityOffer>(graph.Offers.Count);
                var incomingOffers = new Dictionary<int, int>();
                for (int i = 0; i < graph.Offers.Count; i++)
                {
                    var o = graph.Offers[i];
                    if (o == null) continue;
                    offerByKey[(o.FromCamp, o.ToCamp, o.Kind)] = o;
                    incomingOffers[o.ToCamp] = (incomingOffers.TryGetValue(o.ToCamp, out int prior) ? prior : 0) + 1;
                }

                HashSet<int> removedLeagues = null;
                HashSet<int> removedPacts = null;

                void RemovePactIndexed(TributePact p)
                {
                    if (p == null) return;
                    removedPacts ??= new HashSet<int>();
                    if (!removedPacts.Add(p.Id)) return;
                    pactById.Remove(p.Id);
                    if (pactBySub.TryGetValue(p.SubordinateCamp, out var cur) && ReferenceEquals(cur, p))
                        pactBySub.Remove(p.SubordinateCamp);
                    if (subsByOverlord.TryGetValue(p.OverlordCamp, out var sl))
                        sl.Remove(p);
                }

                void DetachCampFromLeagueIndexed(int campId)
                {
                    if (!confByCamp.TryGetValue(campId, out var league)) return;
                    confByCamp.Remove(campId);
                    league.Members.Remove(campId);
                    if (league.Members.Count < 2)
                    {
                        removedLeagues ??= new HashSet<int>();
                        removedLeagues.Add(league.Id);
                        confById.Remove(league.Id);
                        for (int k = 0; k < league.Members.Count; k++)
                            confByCamp.Remove(league.Members[k]);
                    }
                    else if (league.AnchorCamp == campId)
                    {
                        league.AnchorCamp = league.Members[0];
                    }
                }

                for (int i = 0; i < plan.GraphMutations.Count; i++)
                {
                    var m = plan.GraphMutations[i];
                    int resolvedPolityId = MapPolityId(m.PolityId);
                    switch (m.Kind)
                    {
                        case PolityMutationKind.ConfederacyFound:
                            if (campsById.TryGetValue(m.CampA, out var ca) && ca.Population > 0
                                && campsById.TryGetValue(m.CampB, out var cb) && cb.Population > 0
                                && !confByCamp.ContainsKey(m.CampA) && !confByCamp.ContainsKey(m.CampB)
                                && !pactBySub.ContainsKey(m.CampA) && !pactBySub.ContainsKey(m.CampB))
                            {
                                int id = graph.NextPolityId++;
                                if (m.PolityId > 0) virtualToRealId[m.PolityId] = id;
                                int anchor = Math.Min(m.CampA, m.CampB);
                                var created = new Confederacy
                                {
                                    Id = id,
                                    FoundedTurn = w.Turn,
                                    FoundedDays = w.Days,
                                    AnchorCamp = anchor,
                                    Members = new List<int> { anchor, Math.Max(m.CampA, m.CampB) },
                                    Cohesion = ClampFinite(m.Cohesion, 0, 1),
                                    SharedThreatMemory = ClampFinite(m.ThreatMemory, 0, 1),
                                    LeadingMemberCamp = -1,
                                    HegemonicDrift = 0,
                                    CrisisAidEnabled = m.Flag
                                };
                                graph.Confederacies.Add(created);
                                confById[id] = created;
                                confByCamp[m.CampA] = created;
                                confByCamp[m.CampB] = created;
                            }
                            break;

                        case PolityMutationKind.ConfederacyJoin:
                            if (confById.TryGetValue(resolvedPolityId, out var joinLeague)
                                && joinLeague.Members.Count < ch.MaxConfederacyMembers
                                && campsById.TryGetValue(m.CampA, out var jc) && jc.Population > 0
                                && !confByCamp.ContainsKey(m.CampA) && !pactBySub.ContainsKey(m.CampA))
                            {
                                joinLeague.Members.Add(m.CampA);
                                joinLeague.Members.Sort();
                                confByCamp[m.CampA] = joinLeague;
                            }
                            break;

                        case PolityMutationKind.ConfederacyLeave:
                            if (confById.TryGetValue(resolvedPolityId, out var leaveLeague)
                                && leaveLeague.Members.Remove(m.CampA))
                            {
                                confByCamp.Remove(m.CampA);
                                if (leaveLeague.Members.Count < 2)
                                {
                                    removedLeagues ??= new HashSet<int>();
                                    removedLeagues.Add(leaveLeague.Id);
                                    confById.Remove(leaveLeague.Id);
                                    for (int k = 0; k < leaveLeague.Members.Count; k++)
                                        confByCamp.Remove(leaveLeague.Members[k]);
                                }
                                else if (leaveLeague.AnchorCamp == m.CampA)
                                {
                                    leaveLeague.AnchorCamp = leaveLeague.Members[0];
                                }
                            }
                            break;

                        case PolityMutationKind.ConfederacyMerge:
                            {
                                int absorbId = MapPolityId(m.SecondaryPolityId);
                                if (resolvedPolityId != absorbId
                                    && confById.TryGetValue(resolvedPolityId, out var keepL)
                                    && confById.TryGetValue(absorbId, out var absorbL)
                                    && keepL.Members.Count + absorbL.Members.Count <= ch.MaxConfederacyMembers)
                                {
                                    for (int k = 0; k < absorbL.Members.Count; k++)
                                    {
                                        int memId = absorbL.Members[k];
                                        if (campsById.TryGetValue(memId, out var mc) && mc.Population > 0 && !pactBySub.ContainsKey(memId))
                                        {
                                            if (!keepL.Members.Contains(memId)) keepL.Members.Add(memId);
                                            confByCamp[memId] = keepL;
                                        }
                                        else
                                        {
                                            confByCamp.Remove(memId);
                                        }
                                    }
                                    keepL.Members.Sort();
                                    keepL.Cohesion = ClampFinite(m.Cohesion, 0, 1);
                                    keepL.SharedThreatMemory = ClampFinite(m.ThreatMemory, 0, 1);
                                    keepL.CrisisAidEnabled = m.Flag;
                                    removedLeagues ??= new HashSet<int>();
                                    removedLeagues.Add(absorbL.Id);
                                    confById.Remove(absorbL.Id);
                                }
                            }
                            break;

                        case PolityMutationKind.PactCreate:
                            if (campsById.TryGetValue(m.CampA, out var ov) && ov.Population > 0
                                && campsById.TryGetValue(m.CampB, out var sb) && sb.Population > 0
                                && m.CampA != m.CampB)
                            {
                                // Enforce single-tier hierarchy invariant cleanly in O(1)
                                DetachCampFromLeagueIndexed(m.CampB);
                                List<TributePact> formerBSubs = null;
                                if (subsByOverlord.TryGetValue(m.CampB, out var bSubs) && bSubs.Count > 0)
                                {
                                    if (m.PactKind == PactKind.CoercedVassal)
                                    {
                                        formerBSubs = new List<TributePact>(bSubs.Count);
                                        for (int k = 0; k < bSubs.Count; k++)
                                            if (bSubs[k] != null) formerBSubs.Add(bSubs[k].Copy());
                                    }
                                    for (int k = bSubs.Count - 1; k >= 0; k--)
                                        RemovePactIndexed(bSubs[k]);
                                }
                                if (pactBySub.TryGetValue(m.CampB, out var priorSub))
                                    RemovePactIndexed(priorSub);

                                int ovSubCount = subsByOverlord.TryGetValue(m.CampA, out var ovList) ? ovList.Count : 0;
                                if (!pactBySub.ContainsKey(m.CampA)
                                    && CanAcceptAdditionalSubordinate(w, ov, m.PactKind, ovSubCount, knownIndependent: true))
                                {
                                    int id = graph.NextPolityId++;
                                    if (m.PolityId > 0) virtualToRealId[m.PolityId] = id;
                                    var pact = new TributePact
                                    {
                                        Id = id,
                                        OverlordCamp = m.CampA,
                                        SubordinateCamp = m.CampB,
                                        Kind = m.PactKind,
                                        Form = m.TributeForm,
                                        AnnualBurdenShare = Numbers.Clamp(m.BurdenShare, 0.02, 0.45),
                                        Loyalty = ClampFinite(m.Loyalty, 0, 1),
                                        PatronCredibility = ClampFinite(m.Credibility, 0, 1),
                                        FoundedDays = w.Days,
                                        LastUpdatedDays = w.Days,
                                        NonAggressionUntilDays = Math.Max(w.Days, m.EndDays),
                                        DefensiveLevyOwed = m.PactKind != PactKind.CoercedVassal,
                                        FamineReliefPromised = m.PactKind != PactKind.CoercedVassal,
                                        WealthPatronageActive = m.Flag,
                                        DirectlyIntegrated = GovernanceEconomy.Enabled(w) && m.PactKind == PactKind.DirectAnnexed,
                                        DirectiveKind = GovernanceEconomy.Enabled(w) ? (int)GovernanceEconomy.NormalizeDirective(m.DirectiveKind) : 0
                                    };
                                    if (GovernanceEconomy.Enabled(w))
                                        pact.BandwidthCost = m.BandwidthCost > 0
                                            ? NonNegativeFinite(m.BandwidthCost)
                                            : GovernanceEconomy.PactBandwidthCost(w, ov, sb, pact);
                                    graph.Pacts.Add(pact);
                                    pactById[id] = pact;
                                    pactBySub[m.CampB] = pact;
                                    if (ovList == null) subsByOverlord[m.CampA] = ovList = new List<TributePact>(4);
                                    ovList.Add(pact);
                                    if (m.ScheduleIndex >= 0)
                                        settlement.ResolvedPactIdByScheduleIndex[m.ScheduleIndex] = id;

                                    if (formerBSubs != null && formerBSubs.Count > 0)
                                    {
                                        var inherited = TryInheritFormerSubordinatesIndexed(w, ov, sb, formerBSubs, campsById, confByCamp, pactBySub, subsByOverlord, record, truceByKey);
                                        for (int ih = 0; ih < inherited.Count; ih++)
                                        {
                                            var ip = inherited[ih];
                                            pactById[ip.Id] = ip;
                                            pactBySub[ip.SubordinateCamp] = ip;
                                            ovList.Add(ip);
                                        }
                                    }
                                }
                            }
                            break;

                        case PolityMutationKind.PactUpdate:
                            if (pactById.TryGetValue(resolvedPolityId, out var updPact))
                            {
                                if (m.BurdenShare > 0) updPact.AnnualBurdenShare = Numbers.Clamp(m.BurdenShare, 0.02, 0.45);
                                updPact.Loyalty = ClampFinite(m.Loyalty, 0, 1);
                                updPact.WealthPatronageActive = m.Flag;
                                if (m.EndDays > updPact.NonAggressionUntilDays) updPact.NonAggressionUntilDays = m.EndDays;
                                if (m.EndDays > 0) updPact.ConsecutiveDefaults = 0;
                            }
                            break;

                        case PolityMutationKind.PactRemove:
                            if (pactById.TryGetValue(resolvedPolityId, out var remPact))
                                RemovePactIndexed(remPact);
                            break;

                        case PolityMutationKind.TruceAdd:
                            if (m.CampA != m.CampB)
                            {
                                int lo = Math.Min(m.CampA, m.CampB);
                                int hi = Math.Max(m.CampA, m.CampB);
                                string tag = m.Reason ?? "Truce";
                                var tk = (lo, hi, tag);
                                if (truceByKey.TryGetValue(tk, out var existingTruce))
                                {
                                    if (m.EndDays > existingTruce.EndDays) existingTruce.EndDays = m.EndDays;
                                }
                                else
                                {
                                    var nt = new DiplomaticTruce { CampA = lo, CampB = hi, EndDays = m.EndDays, Reason = tag };
                                    graph.Truces.Add(nt);
                                    truceByKey[tk] = nt;
                                }
                            }
                            break;

                        case PolityMutationKind.OfferAdd:
                            if (m.CampA != m.CampB)
                            {
                                var ok = (m.CampA, m.CampB, m.OfferKind);
                                if (offerByKey.TryGetValue(ok, out var existingOffer))
                                {
                                    existingOffer.Flag = m.Flag;
                                    existingOffer.CreatedTurn = w.Turn;
                                    existingOffer.ExpiresDays = m.EndDays;
                                }
                                else
                                {
                                    int curIn = incomingOffers.TryGetValue(m.CampB, out int ci) ? ci : 0;
                                    if (curIn < ch.MaxIncomingPolityOffers)
                                    {
                                        var no = new PolityOffer
                                        {
                                            FromCamp = m.CampA,
                                            ToCamp = m.CampB,
                                            Kind = m.OfferKind,
                                            Flag = m.Flag,
                                            CreatedTurn = w.Turn,
                                            ExpiresDays = m.EndDays
                                        };
                                        graph.Offers.Add(no);
                                        offerByKey[ok] = no;
                                        incomingOffers[m.CampB] = curIn + 1;
                                    }
                                }
                            }
                            break;

                        case PolityMutationKind.DirectiveUpdate:
                            if (GovernanceEconomy.Enabled(w) && pactById.TryGetValue(resolvedPolityId, out var dirPact))
                            {
                                var dir = GovernanceEconomy.NormalizeDirective(m.DirectiveKind);
                                if (GovernanceEconomy.IsDirectiveAllowed(dirPact, dir))
                                {
                                    dirPact.DirectiveKind = (int)dir;
                                    dirPact.LastUpdatedDays = w.Days;
                                    if (m.BandwidthCost > 0)
                                        dirPact.BandwidthCost = NonNegativeFinite(m.BandwidthCost);
                                    else if (campsById.TryGetValue(dirPact.OverlordCamp, out var dOv)
                                        && campsById.TryGetValue(dirPact.SubordinateCamp, out var dSub))
                                        dirPact.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, dOv, dSub, dirPact);
                                }
                            }
                            break;

                        case PolityMutationKind.DirectAnnexUpgrade:
                            if (GovernanceEconomy.Enabled(w) && pactById.TryGetValue(resolvedPolityId, out var annexPact)
                                && campsById.TryGetValue(annexPact.OverlordCamp, out var aOv) && aOv.Population > 0
                                && campsById.TryGetValue(annexPact.SubordinateCamp, out var aSub) && aSub.Population > 0)
                            {
                                annexPact.Kind = PactKind.DirectAnnexed;
                                annexPact.DirectlyIntegrated = true;
                                if (m.BurdenShare > 0) annexPact.AnnualBurdenShare = Numbers.Clamp(m.BurdenShare, 0.12, 0.22);
                                annexPact.Loyalty = Math.Max(ClampFinite(annexPact.Loyalty, 0, 1), ClampFinite(m.Loyalty, 0, 1));
                                annexPact.PatronCredibility = Math.Max(ClampFinite(annexPact.PatronCredibility, 0, 1), ClampFinite(m.Credibility, 0, 1));
                                annexPact.DefensiveLevyOwed = true;
                                annexPact.FamineReliefPromised = true;
                                annexPact.ConsecutiveDefaults = 0;
                                annexPact.LastUpdatedDays = w.Days;
                                if (m.EndDays > annexPact.NonAggressionUntilDays) annexPact.NonAggressionUntilDays = m.EndDays;
                                annexPact.BandwidthCost = m.BandwidthCost > 0
                                    ? NonNegativeFinite(m.BandwidthCost)
                                    : GovernanceEconomy.PactBandwidthCost(w, aOv, aSub, annexPact);
                            }
                            break;
                    }
                }

                if (removedLeagues != null && removedLeagues.Count > 0)
                    graph.Confederacies.RemoveAll(l => l == null || removedLeagues.Contains(l.Id));
                if (removedPacts != null && removedPacts.Count > 0)
                    graph.Pacts.RemoveAll(p => p == null || removedPacts.Contains(p.Id));
            }

            // Map any virtual PactIds on TributeSchedules created this turn
            for (int i = 0; i < plan.TributeSchedules.Count; i++)
            {
                var sched = plan.TributeSchedules[i];
                if (!settlement.ResolvedPactIdByScheduleIndex.ContainsKey(i) && sched.PactId > 0)
                    settlement.ResolvedPactIdByScheduleIndex[i] = MapPolityId(sched.PactId);
            }

            // 3. Emit planned reports (remapping any virtual PolityId)
            for (int i = 0; i < plan.PlannedReports.Count; i++)
            {
                var rep = plan.PlannedReports[i].Copy();
                if (rep.PolityId > 0) rep.PolityId = MapPolityId(rep.PolityId);
                AppendReport(record, rep);
            }

            // 4. Attach transient Camp polity fields
            foreach (var pair in plan.TributeExports)
            {
                if (campsById.TryGetValue(pair.Key, out var c) && pair.Value != null)
                {
                    c.TributeExports = (double[])pair.Value.Clone();
                    c.TributeOwed = (double[])pair.Value.Clone();
                }
            }
            foreach (var pair in plan.Obligations)
            {
                if (campsById.TryGetValue(pair.Key, out var c) && pair.Value != null)
                {
                    var obl = pair.Value.Copy();
                    if (obl.PactId > 0) obl.PactId = MapPolityId(obl.PactId);
                    c.PolityObligation = obl;
                    c.CorveeBuilderYears = Math.Max(0, obl.ReceivedCorveeBuilderYears);
                }
            }
            foreach (int blockedId in plan.BlockedExitCamps)
                if (campsById.TryGetValue(blockedId, out var c))
                    c.EmergencyExitFission = true;

            // 5. Settle conserved opening FamineAid (Confederacy Crisis Aid & Patron Famine Relief)
            for (int i = 0; i < plan.FamineAid.Count; i++)
            {
                var aid = plan.FamineAid[i];
                if (!campsById.TryGetValue(aid.FromCamp, out var from) || from.Population <= 0) continue;
                if (!campsById.TryGetValue(aid.ToCamp, out var to) || to.Population <= 0) continue;
                double actual = TransferTypedFood(from, to, aid.TargetFood);
                if (actual > 1e-9)
                {
                    int aidPactId = MapPolityId(aid.PactId);
                    int aidPolityId = MapPolityId(aid.PolityId);
                    AddDelta(settlement.OpeningFoodDeltaByCamp, from.Id, -actual);
                    AddDelta(settlement.OpeningFoodDeltaByCamp, to.Id, +actual);
                    if (aid.IsPatronRelief && aidPactId > 0)
                        settlement.FamineAidSentByPatron.Add(aidPactId);
                    AppendReport(record, new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = aid.IsPatronRelief ? "PatronFamineRelief" : "ConfederacyCrisisAid",
                        ActorCamp = from.Id,
                        TargetCamp = to.Id,
                        PolityId = aidPolityId,
                        TributeForm = TributeForm.StapleFood,
                        Quantity = actual
                    });
                }
            }

            // 6. Settle conserved opening Wealth-Finance Patronage (CopperIngots)
            for (int i = 0; i < plan.PatronGifts.Count; i++)
            {
                var gift = plan.PatronGifts[i];
                if (!campsById.TryGetValue(gift.FromCamp, out var from) || from.Population <= 0 || from.Inventory == null) continue;
                if (!campsById.TryGetValue(gift.ToCamp, out var to) || to.Population <= 0 || to.Inventory == null) continue;
                double actual = Math.Min(gift.TargetIngots, Math.Max(0, from.Inventory.CopperIngots));
                if (actual > 1e-9)
                {
                    int giftPactId = MapPolityId(gift.PactId);
                    from.Inventory.CopperIngots = Math.Max(0, from.Inventory.CopperIngots - actual);
                    to.Inventory.CopperIngots += actual;
                    if (giftPactId > 0) settlement.WealthPatronageDelivered.Add(giftPactId);
                    AppendReport(record, new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "WealthPatronage",
                        ActorCamp = from.Id,
                        TargetCamp = to.Id,
                        PolityId = giftPactId,
                        TributeForm = TributeForm.PortableWealth,
                        Quantity = actual
                    });
                }
            }

            // 7. Escrow stock parts of PortableWealth tribute schedules (strictly conserved)
            for (int i = 0; i < plan.TributeSchedules.Count; i++)
            {
                var sched = plan.TributeSchedules[i];
                if (sched.Form != TributeForm.PortableWealth || sched.StockGoods == null) continue;
                if (!campsById.TryGetValue(sched.SubordinateCamp, out var sub) || sub.Population <= 0 || sub.Inventory == null) continue;
                var held = new double[CraftGoodCount];
                bool anyHeld = false;
                for (int g = 0; g < PortableWealthGoods.Length; g++)
                {
                    var good = PortableWealthGoods[g];
                    int idx = (int)good;
                    double want = idx < sched.StockGoods.Length ? sched.StockGoods[idx] : 0;
                    if (!(want > Epsilon)) continue;
                    double avail = GetPortableStock(sub, good);
                    double take = Math.Min(want, avail);
                    if (take > Epsilon)
                    {
                        SetPortableStock(sub, good, Math.Max(0, avail - take));
                        held[idx] = take;
                        anyHeld = true;
                    }
                }
                if (anyHeld)
                {
                    settlement.Escrows.Add(new PolityScheduleEscrow
                    {
                        ScheduleIndex = i,
                        SubordinateCamp = sched.SubordinateCamp,
                        OverlordCamp = sched.OverlordCamp,
                        HeldGoods = held
                    });
                }
            }

            // 8. Index BackedRaids for Close outcome pairing
            for (int i = 0; i < plan.BackedRaids.Count; i++)
            {
                var br = plan.BackedRaids[i];
                settlement.BackedRaidsByPair[PolityPlan.DirectedPairKey(br.AttackerCamp, br.TargetCamp)] = br;
            }

            return settlement;
        }

        // ---- Resolve SettleAfterProduction (GenerationalEconomy, AFTER Trade.SettleAfterProduction, BEFORE ResolveNeeds) ----
        public static void SettleAfterProduction(WorldState w, PolitySettlement settlement, TurnRecord record)
        {
            if (!Enabled(w) || settlement == null || w.Camps == null) return;
            var plan = settlement.Plan;
            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            var foodBefore = new Dictionary<int, double>(w.Camps.Count);
            for (int i = 0; i < w.Camps.Count; i++)
            {
                var c = w.Camps[i];
                if (c == null) continue;
                campsById[c.Id] = c;
                foodBefore[c.Id] = c.Food;
            }

            var escrowBySchedule = new Dictionary<int, PolityScheduleEscrow>(settlement.Escrows.Count);
            for (int i = 0; i < settlement.Escrows.Count; i++)
                escrowBySchedule[settlement.Escrows[i].ScheduleIndex] = settlement.Escrows[i];

            var recipes = new Dictionary<CraftGood, CraftRecipe>();
            var recipeList = NeolithicProduction.Recipes(w.Config);
            for (int i = 0; i < recipeList.Length; i++)
                recipes[recipeList[i].Good] = recipeList[i];

            for (int i = 0; i < plan.TributeSchedules.Count; i++)
            {
                var sched = plan.TributeSchedules[i];
                int pactId = settlement.ResolvedPactIdByScheduleIndex.TryGetValue(i, out int resolvedId)
                    ? resolvedId : sched.PactId;
                escrowBySchedule.TryGetValue(i, out var escrow);

                Camp sub = null, ov = null;
                bool bothAlive = campsById.TryGetValue(sched.SubordinateCamp, out sub) && sub.Population > 0
                    && campsById.TryGetValue(sched.OverlordCamp, out ov) && ov.Population > 0;

                if (!bothAlive)
                {
                    // Refund any held escrow to surviving subordinate so zero goods ever vanish
                    if (escrow != null && campsById.TryGetValue(sched.SubordinateCamp, out var refundSub))
                        RefundEscrow(refundSub, escrow);
                    if (escrow != null) escrow.HeldGoods = null;
                    continue;
                }

                if (sched.Form == TributeForm.PortableWealth)
                {
                    double valDemanded = Math.Max(0, sched.PortableWealthTargetValue);
                    double valDelivered = 0;
                    double unitsDelivered = 0;

                    for (int g = 0; g < PortableWealthGoods.Length; g++)
                    {
                        var good = PortableWealthGoods[g];
                        int idx = (int)good;
                        double unitVal = PortableGoodLaborValue(w.Config, good, recipes);

                        // 1. Release escrowed stock (respecting receiver GoodsStorage, refunding overflow to sub)
                        double held = escrow?.HeldGoods != null ? escrow.HeldGoods[idx] : 0;
                        if (held > Epsilon)
                        {
                            double accept = LimitByGoodsStorage(ov, good, held);
                            double refund = Math.Max(0, held - accept);
                            if (accept > Epsilon)
                            {
                                SetPortableStock(ov, good, GetPortableStock(ov, good) + accept);
                                valDelivered += accept * unitVal;
                                unitsDelivered += accept;
                            }
                            if (refund > Epsilon)
                                SetPortableStock(sub, good, GetPortableStock(sub, good) + refund);
                            escrow.HeldGoods[idx] = 0;
                        }

                        // 2. Deliver made-to-order goods from post-production inventory
                        double madeWant = sched.MadeGoods != null && idx < sched.MadeGoods.Length ? sched.MadeGoods[idx] : 0;
                        if (madeWant > Epsilon)
                        {
                            double subAvail = GetPortableStock(sub, good);
                            double transfer = Math.Min(madeWant, subAvail);
                            transfer = LimitByGoodsStorage(ov, good, transfer);
                            if (transfer > Epsilon)
                            {
                                SetPortableStock(sub, good, Math.Max(0, subAvail - transfer));
                                SetPortableStock(ov, good, GetPortableStock(ov, good) + transfer);
                                valDelivered += transfer * unitVal;
                                unitsDelivered += transfer;
                            }
                        }
                    }

                    double ratio = valDemanded > Epsilon ? Numbers.Clamp(valDelivered / valDemanded, 0.0, 1.0) : 1.0;
                    if (pactId > 0) settlement.DeliveredRatioByPact[pactId] = ratio;
                    AppendReport(record, new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = ratio >= 0.95 ? "TributePaid" : "TributeDefault",
                        ActorCamp = sub.Id,
                        TargetCamp = ov.Id,
                        PolityId = pactId,
                        PactKind = sched.Kind,
                        TributeForm = TributeForm.PortableWealth,
                        Quantity = unitsDelivered,
                        DeliveredRatio = ratio
                    });
                }
                else if (sched.Form == TributeForm.StapleFood)
                {
                    if (sched.FamineWaived)
                    {
                        if (pactId > 0) settlement.DeliveredRatioByPact[pactId] = 1.0;
                        continue;
                    }
                    // Strict survival-meal sanctity: meals were already escrowed/debited in SustainGeneration.
                    // Never take food from a camp whose meals were not fully met!
                    double safeFood = (sub.FoodDeficit > 1e-8 || sub.FoodNeedsMetRatio < 0.99)
                        ? 0.0 : Math.Max(0.0, sub.Food);
                    double want = Math.Max(0, sched.StapleFoodTarget);
                    double actual = TransferTypedFood(sub, ov, Math.Min(want, safeFood));
                    double ratio = want > Epsilon ? Numbers.Clamp(actual / want, 0.0, 1.0) : 1.0;
                    if (pactId > 0) settlement.DeliveredRatioByPact[pactId] = ratio;
                    AppendReport(record, new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = ratio >= 0.95 ? "TributePaid" : "TributeDefault",
                        ActorCamp = sub.Id,
                        TargetCamp = ov.Id,
                        PolityId = pactId,
                        PactKind = sched.Kind,
                        TributeForm = TributeForm.StapleFood,
                        Quantity = actual,
                        DeliveredRatio = ratio
                    });
                }
                else if (sched.Form == TributeForm.CorveeLabor)
                {
                    double ratio = sched.CorveeWorkers > 0 && sub.FoodNeedsMetRatio >= 0.85 ? 1.0 : (sched.CorveeWorkers > 0 ? 0.5 : 1.0);
                    if (pactId > 0) settlement.DeliveredRatioByPact[pactId] = ratio;
                    if (sched.CorveeBuilderYears > Epsilon)
                    {
                        AppendReport(record, new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "CorveeDelivered",
                            ActorCamp = sub.Id,
                            TargetCamp = ov.Id,
                            PolityId = pactId,
                            PactKind = sched.Kind,
                            TributeForm = TributeForm.CorveeLabor,
                            Quantity = sched.CorveeBuilderYears,
                            DeliveredRatio = ratio
                        });
                    }
                }
            }

            // Refund any unconsumed escrow safely
            for (int i = 0; i < settlement.Escrows.Count; i++)
            {
                var esc = settlement.Escrows[i];
                if (esc.HeldGoods != null && campsById.TryGetValue(esc.SubordinateCamp, out var sub))
                    RefundEscrow(sub, esc);
                esc.HeldGoods = null;
            }

            // Record exact post-production TributeFood deltas onto DemographicReport so the food ledger balances
            if (record?.Demographics != null)
            {
                for (int i = 0; i < record.Demographics.Count; i++)
                {
                    var d = record.Demographics[i];
                    if (foodBefore.TryGetValue(d.Camp, out double before) && campsById.TryGetValue(d.Camp, out var c))
                        d.TributeFood += c.Food - before;
                }
            }

            for (int i = 0; i < w.Camps.Count; i++)
            {
                var c = w.Camps[i];
                if (c == null) continue;
                c.TributeExports = null;
                c.TributeOwed = null;
            }
        }

        // ---- Resolve Close (TurnResolver.Resolve, AFTER CivicGovernance.Close & WarfareEconomy.Close, BEFORE Immigration/Fission) ----
        public static void Close(WorldState w, PolitySettlement settlement, TurnRecord record, double horizonYears)
        {
            if (!Enabled(w) || w.Camps == null) return;
            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            double dt = NonNegativeFinite(horizonYears);

            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            for (int i = 0; i < w.Camps.Count; i++)
                if (w.Camps[i] != null) campsById[w.Camps[i].Id] = w.Camps[i];

            var plan = settlement?.Plan;

            // 1. Conserved post-demography Livestock & Captives tribute transfers
            if (settlement != null && plan != null && plan.TributeSchedules.Count > 0)
            {
                for (int i = 0; i < plan.TributeSchedules.Count; i++)
                {
                    var sched = plan.TributeSchedules[i];
                    if (sched.Form != TributeForm.Livestock && sched.Form != TributeForm.Captives) continue;
                    int pactId = settlement.ResolvedPactIdByScheduleIndex.TryGetValue(i, out int rid) ? rid : sched.PactId;
                    if (!campsById.TryGetValue(sched.SubordinateCamp, out var sub) || sub.Population <= 0) continue;
                    if (!campsById.TryGetValue(sched.OverlordCamp, out var ov) || ov.Population <= 0) continue;

                    if (sched.Form == TributeForm.Livestock && sched.LivestockTarget > 0)
                    {
                        int moved = PolityWarfareSeam.TransferLivestock(w, sub, ov, sched.LivestockTarget, record);
                        double ratio = Numbers.Clamp(moved / (double)sched.LivestockTarget, 0, 1);
                        if (pactId > 0) settlement.DeliveredRatioByPact[pactId] = ratio;
                        AppendReport(record, new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = moved > 0 ? "LivestockTribute" : "TributeDefault",
                            ActorCamp = sub.Id,
                            TargetCamp = ov.Id,
                            PolityId = pactId,
                            PactKind = sched.Kind,
                            TributeForm = TributeForm.Livestock,
                            Quantity = moved,
                            DeliveredRatio = ratio
                        });
                    }
                    else if (sched.Form == TributeForm.Captives && sched.CaptiveTarget > 0)
                    {
                        int moved = PolityWarfareSeam.TransferCaptives(w, sub, ov, sched.CaptiveTarget, record, sched.AnnualBurdenShare);
                        double ratio = Numbers.Clamp(moved / (double)sched.CaptiveTarget, 0, 1);
                        if (pactId > 0) settlement.DeliveredRatioByPact[pactId] = ratio;
                        AppendReport(record, new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = moved > 0 ? "CaptiveTribute" : "TributeDefault",
                            ActorCamp = sub.Id,
                            TargetCamp = ov.Id,
                            PolityId = pactId,
                            PactKind = sched.Kind,
                            TributeForm = TributeForm.Captives,
                            Quantity = moved,
                            DeliveredRatio = ratio
                        });
                    }
                }
            }

            // 2. Process Slice B raid outcomes (BackedRaids, Patron defense success/failure, Overlord defeat)
            bool govEnabled = GovernanceEconomy.Enabled(w);
            var defeatedCamps = new HashSet<int>();
            var raidedCamps = new HashSet<int>();
            var demandTargetCamps = new HashSet<int>();
            var failedPatronPacts = new HashSet<int>();
            var failedPatronOverlords = govEnabled ? new HashSet<int>() : null;
            var defendedClientPacts = new HashSet<int>();
            var newlyCreatedInClose = new HashSet<int>();

            if (plan != null)
            {
                for (int i = 0; i < plan.BackedRaids.Count; i++)
                    demandTargetCamps.Add(plan.BackedRaids[i].TargetCamp);
                for (int i = 0; i < plan.ExitMoves.Count; i++)
                    demandTargetCamps.Add(plan.ExitMoves[i].Camp);
            }

            var outcomes = PolityWarfareSeam.ReadRaidOutcomes(record, settlement);
            Dictionary<int, TributePact> outcomePactBySub = null;
            if (outcomes.Count > 0 && w.Polities?.Pacts != null && w.Polities.Pacts.Count > 0)
            {
                outcomePactBySub = new Dictionary<int, TributePact>(w.Polities.Pacts.Count);
                for (int i = 0; i < w.Polities.Pacts.Count; i++)
                {
                    var p = w.Polities.Pacts[i];
                    if (p != null) outcomePactBySub[p.SubordinateCamp] = p;
                }
            }
            for (int i = 0; i < outcomes.Count; i++)
            {
                var oc = outcomes[i];
                if (oc.Status == "Aborted") continue;
                if (oc.Status != "Evaded")
                    raidedCamps.Add(oc.DefenderCamp);
                if (oc.BreachIntensity >= 0.35)
                    defeatedCamps.Add(oc.DefenderCamp);

                campsById.TryGetValue(oc.AttackerCamp, out var att);
                campsById.TryGetValue(oc.DefenderCamp, out var def);

                if (oc.FromCoerciveDemand && att != null && def != null && att.Population > 0 && def.Population > 0)
                {
                    if (oc.BreachIntensity >= ch.VassalSubjugationBreachThreshold)
                    {
                        var created = OnDecisiveCoerciveVictory(w, att, def, oc, record);
                        if (created != null)
                        {
                            newlyCreatedInClose.Add(created.Id);
                            if (outcomePactBySub != null) outcomePactBySub[created.SubordinateCamp] = created;
                        }
                    }
                    else if (oc.Status == "Repulsed")
                    {
                        UpsertTruce(EnsureGraph(w), att.Id, def.Id, w.Days + ch.TributeTruceYears * cfg.DaysPerYear, "RepelledRaid");
                    }
                }

                // Patron third-party defense evaluation (Contract §4.3)
                TributePact clientPact = null;
                outcomePactBySub?.TryGetValue(oc.DefenderCamp, out clientPact);
                if (clientPact != null && clientPact.OverlordCamp != oc.AttackerCamp
                    && campsById.TryGetValue(clientPact.OverlordCamp, out var patron) && patron.Population > 0)
                {
                    if (oc.Status == "Repulsed" && oc.PatronDefenseCommitted > Epsilon)
                    {
                        defendedClientPacts.Add(clientPact.Id);
                        PolityWarfareSeam.RecordPatronReliability(patron, +0.18, dt);
                        AppendReport(record, new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "PatronDefenseSuccess",
                            ActorCamp = patron.Id,
                            TargetCamp = oc.DefenderCamp,
                            PolityId = clientPact.Id
                        });
                    }
                    else if (oc.BreachIntensity > 0.15 && oc.PatronDefenseCommitted < 0.35 * oc.AttackerPower)
                    {
                        failedPatronPacts.Add(clientPact.Id);
                        failedPatronOverlords?.Add(patron.Id);
                        PolityWarfareSeam.RecordPatronReliability(patron, -ch.PatronFailureCredibilityShock, dt);
                        AppendReport(record, new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "PatronDefenseFailed",
                            ActorCamp = patron.Id,
                            TargetCamp = oc.DefenderCamp,
                            PolityId = clientPact.Id
                        });
                    }
                }
            }

            var graph = w.Polities;
            if (graph != null)
            {
                // Slice D: Generational succession, legitimacy ODE, and shock fracture BEFORE VassalLoyalty relaxation (Contract D §5.1)
                Dictionary<int, CapitalGovernanceMetrics> closeMetricsByOverlord = null;
                if (govEnabled)
                {
                    if (graph.Pacts != null && graph.Pacts.Count > 0)
                    {
                        double preFoodPerYr = Math.Max(1.0, PhysicalDemography.FoodPerPersonYear(cfg));
                        double preMinResYr = Math.Max(1.0, cfg.MinimumStorageYears);
                        for (int i = 0; i < graph.Pacts.Count; i++)
                        {
                            var fp = graph.Pacts[i];
                            if (fp == null || !fp.FamineReliefPromised || newlyCreatedInClose.Contains(fp.Id)) continue;
                            if (!campsById.TryGetValue(fp.OverlordCamp, out var fOv) || fOv.Population <= 0) continue;
                            if (!campsById.TryGetValue(fp.SubordinateCamp, out var fSub) || fSub.Population <= 0) continue;
                            if (fSub.FoodNeedsMetRatio < 0.80 && (settlement == null || !settlement.FamineAidSentByPatron.Contains(fp.Id)))
                            {
                                double ovSpare = Math.Max(0, fOv.Food - fOv.Population * preFoodPerYr * (preMinResYr * 0.5));
                                if (ovSpare > fSub.Population * cfg.Consumption * 0.25)
                                    failedPatronOverlords.Add(fOv.Id);
                            }
                        }
                    }

                    GovernanceEconomy.AdvanceGenerationalCycling(w, record, dt, defeatedCamps, failedPatronOverlords);

                    var confByCampClose = GovernanceEconomy.BuildConfederacyMap(graph);
                    var subsByOverlordClose = GovernanceEconomy.BuildSubordinatesMap(graph, campsById);
                    closeMetricsByOverlord = new Dictionary<int, CapitalGovernanceMetrics>(subsByOverlordClose.Count);
                    foreach (var kv in subsByOverlordClose)
                    {
                        if (!campsById.TryGetValue(kv.Key, out var ovC) || ovC.Population <= 0) continue;
                        confByCampClose.TryGetValue(kv.Key, out var ovLeague);
                        closeMetricsByOverlord[kv.Key] = GovernanceEconomy.ComputeCapitalMetrics(w, ovC, campsById, ovLeague, kv.Value);
                    }
                }

                // Precompute levy bonuses, truce map, and O(1) removal tracking once for Close
                var levyBonusByOverlord = new Dictionary<int, double>();
                for (int i = 0; i < graph.Pacts.Count; i++)
                {
                    var p = graph.Pacts[i];
                    if (p == null) continue;
                    if (!govEnabled && (!p.DefensiveLevyOwed || !(p.Loyalty > 0))) continue;
                    if (!campsById.TryGetValue(p.OverlordCamp, out var ov) || ov.Population <= 0) continue;
                    if (!campsById.TryGetValue(p.SubordinateCamp, out var sb) || sb.Population <= 0) continue;
                    double contrib;
                    if (govEnabled)
                    {
                        double eta = closeMetricsByOverlord != null && closeMetricsByOverlord.TryGetValue(ov.Id, out var om)
                            ? om.EnforcementEfficacy : 1.0;
                        contrib = GovernanceEconomy.SubordinateLevyContribution(w, p, eta);
                        if (!(contrib > Epsilon)) continue;
                    }
                    else
                    {
                        contrib = 0.15 * ClampFinite(p.Loyalty, 0, 1);
                    }
                    CorridorFlags(w, ov, sb, out int hexDist, out bool sameRiver, out bool sameSea);
                    if (hexDist <= ConfederacyRange(cfg, sameRiver, sameSea))
                    {
                        levyBonusByOverlord.TryGetValue(ov.Id, out double cur);
                        levyBonusByOverlord[ov.Id] = Math.Min(0.50, cur + contrib);
                    }
                }

                var truceByKey = new Dictionary<(int, int, string), DiplomaticTruce>(graph.Truces.Count);
                for (int i = 0; i < graph.Truces.Count; i++)
                {
                    var t = graph.Truces[i];
                    if (t != null) truceByKey[(t.CampA, t.CampB, t.Reason ?? "Truce")] = t;
                }

                void UpsertTruceIndexed(int campA, int campB, double endDays, string reason)
                {
                    if (campA == campB) return;
                    int lo = Math.Min(campA, campB);
                    int hi = Math.Max(campA, campB);
                    string tag = reason ?? "Truce";
                    var key = (lo, hi, tag);
                    if (truceByKey.TryGetValue(key, out var existing))
                    {
                        if (endDays > existing.EndDays) existing.EndDays = endDays;
                    }
                    else
                    {
                        var nt = new DiplomaticTruce { CampA = lo, CampB = hi, EndDays = endDays, Reason = tag };
                        graph.Truces.Add(nt);
                        truceByKey[key] = nt;
                    }
                }

                // 3. Pact shocks, dt-invariant Loyalty relaxation, Patron failure defection & quiet secession
                double foodPerYr = Math.Max(1.0, PhysicalDemography.FoodPerPersonYear(cfg));
                double minResYr = Math.Max(1.0, cfg.MinimumStorageYears);

                var pactsSnapshot = graph.Pacts.Where(p => p != null).OrderBy(p => p.Id).ToArray();
                HashSet<int> removedPacts = null;
                for (int i = 0; i < pactsSnapshot.Length; i++)
                {
                    var pact = pactsSnapshot[i];
                    if (removedPacts != null && removedPacts.Contains(pact.Id)) continue;
                    if (!campsById.TryGetValue(pact.OverlordCamp, out var overlord) || overlord.Population <= 0
                        || !campsById.TryGetValue(pact.SubordinateCamp, out var sub) || sub.Population <= 0)
                    {
                        removedPacts ??= new HashSet<int>();
                        removedPacts.Add(pact.Id);
                        continue;
                    }

                    CorridorFlags(w, overlord, sub, out int hexDist, out bool sameRiver, out bool sameSea);
                    if (hexDist > WealthTributeRange(cfg, sameRiver, sameSea))
                    {
                        removedPacts ??= new HashSet<int>();
                        removedPacts.Add(pact.Id);
                        AppendReport(record, new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "PactOutOfRange",
                            ActorCamp = sub.Id,
                            TargetCamp = overlord.Id,
                            PolityId = pact.Id
                        });
                        continue;
                    }

                    if (newlyCreatedInClose.Contains(pact.Id))
                    {
                        pact.LastUpdatedDays = w.Days;
                        continue;
                    }

                    double delivered = 1.0;
                    bool hadSchedule = settlement != null && settlement.DeliveredRatioByPact.TryGetValue(pact.Id, out delivered);
                    if (hadSchedule)
                    {
                        if (delivered >= 0.95) pact.ConsecutiveDefaults = 0;
                        else pact.ConsecutiveDefaults++;
                    }
                    else if (pact.Loyalty < ch.VassalRebellionThreshold)
                    {
                        pact.ConsecutiveDefaults++;
                    }

                    // Patron famine relief failure check (Contract §4.3)
                    if (pact.FamineReliefPromised && sub.FoodNeedsMetRatio < 0.80
                        && (settlement == null || !settlement.FamineAidSentByPatron.Contains(pact.Id)))
                    {
                        double overlordSpare = Math.Max(0, overlord.Food - overlord.Population * foodPerYr * (minResYr * 0.5));
                        if (overlordSpare > sub.Population * cfg.Consumption * 0.25)
                        {
                            failedPatronPacts.Add(pact.Id);
                            PolityWarfareSeam.RecordPatronReliability(overlord, -ch.PatronFailureCredibilityShock, dt);
                            AppendReport(record, new PolityReport
                            {
                                Turn = w.Turn,
                                Kind = "PatronDefenseFailed",
                                ActorCamp = overlord.Id,
                                TargetCamp = sub.Id,
                                PolityId = pact.Id,
                                Detail = "FamineReliefBroken"
                            });
                        }
                    }

                    // Discrete shocks before continuous relaxation
                    if (failedPatronPacts.Contains(pact.Id))
                    {
                        pact.PatronCredibility = Math.Max(0.0, pact.PatronCredibility - ch.PatronFailureCredibilityShock);
                        pact.Loyalty = Math.Max(0.0, pact.Loyalty - ch.PatronFailureLoyaltyShock);
                    }
                    if (defeatedCamps.Contains(overlord.Id))
                        pact.Loyalty -= ch.VassalOverlordDefeatShock;
                    if (sub.FoodNeedsMetRatio < 0.85 && hadSchedule && delivered > 0.05)
                        pact.Loyalty -= 0.15 * (1.0 - ClampFinite(sub.FoodNeedsMetRatio, 0, 1));
                    if (defendedClientPacts.Contains(pact.Id))
                    {
                        pact.Loyalty += 0.18;
                        pact.PatronCredibility = Math.Min(1.0, pact.PatronCredibility + 0.15);
                    }
                    if (settlement != null && settlement.WealthPatronageDelivered.Contains(pact.Id))
                        pact.Loyalty += 0.12;
                    if (hadSchedule && delivered >= 0.95 && pact.Kind != PactKind.CoercedVassal && pact.AnnualBurdenShare <= 0.12)
                        pact.Loyalty += 0.04;

                    pact.Loyalty = ClampFinite(pact.Loyalty, 0, 1);
                    pact.PatronCredibility = ClampFinite(pact.PatronCredibility, 0, 1);

                    // Immediate defection on Patron failure (Contract §4.3)
                    if (failedPatronPacts.Contains(pact.Id)
                        && (pact.Loyalty < ch.VassalRebellionThreshold || pact.PatronCredibility < 0.25))
                    {
                        removedPacts ??= new HashSet<int>();
                        removedPacts.Add(pact.Id);
                        UpsertTruceIndexed(sub.Id, overlord.Id, w.Days + ch.TributeTruceYears * cfg.DaysPerYear, "PatronFailure");
                        AppendReport(record, new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "ClientDefected",
                            ActorCamp = sub.Id,
                            TargetCamp = overlord.Id,
                            PolityId = pact.Id,
                            PactKind = pact.Kind
                        });
                        continue;
                    }

                    // Distance-parity equilibrium loyalty L_eq & dt-invariant exponential relaxation (Contract C §4.4 & D §3.4/§4.2)
                    double pProj = ProjectOffenseWithLevy(w, overlord, sub, levyBonusByOverlord);
                    double dSub = PolityWarfareSeam.LocalDefense(w, sub);
                    double rhoDeter = pProj / (pProj + dSub + 1e-6);
                    double rExt = Numbers.Clamp((pact.AnnualBurdenShare - 0.08) / 0.22, 0.0, 1.0);
                    double etaClose = 1.0;
                    double omegaClose = 0.0;
                    if (govEnabled && closeMetricsByOverlord != null && closeMetricsByOverlord.TryGetValue(overlord.Id, out var ovMetrics))
                    {
                        etaClose = ovMetrics.EnforcementEfficacy;
                        omegaClose = ovMetrics.OverextensionRatio;
                    }
                    if (govEnabled)
                        rExt *= GovernanceEconomy.ExtractionFrictionFactor(w, pact, etaClose);
                    double tauBilateral = BilateralTradeSignal(sub, overlord);
                    double kinAff = Kinship.Affinity(overlord.People, sub.People);
                    double bPat = 0.35 * pact.PatronCredibility * (pact.Kind != PactKind.CoercedVassal ? 1.0 : 0.0)
                        + (pact.WealthPatronageActive ? 0.25 : 0.0)
                        + 0.20 * tauBilateral
                        + 0.15 * kinAff;
                    double overext = govEnabled
                        ? GovernanceEconomy.OverextensionPenalty(w, overlord, pact, omegaClose, campsById)
                        : OverextensionPenalty(w, overlord, pact);
                    double dirResent = govEnabled ? GovernanceEconomy.DirectiveResentment(w, pact) : 0.0;
                    double lEq = Numbers.Clamp(0.15 + 0.70 * rhoDeter + bPat - 0.55 * rExt - overext - dirResent, 0.0, 1.0);

                    if (dt > 0)
                        pact.Loyalty = Numbers.Clamp(CivicGovernance.Relax(pact.Loyalty, lEq, ch.VassalLoyaltyRelaxRate, dt), 0.0, 1.0);
                    pact.LastUpdatedDays = w.Days;

                    // Dubious vassal quiet secession
                    if (pact.Loyalty < ch.VassalRebellionThreshold && (rhoDeter < 0.35 || pact.ConsecutiveDefaults >= 2))
                    {
                        removedPacts ??= new HashSet<int>();
                        removedPacts.Add(pact.Id);
                        UpsertTruceIndexed(sub.Id, overlord.Id, w.Days + dt * cfg.DaysPerYear, "Secession");
                        AppendReport(record, new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "VassalSeceded",
                            ActorCamp = sub.Id,
                            TargetCamp = overlord.Id,
                            PolityId = pact.Id,
                            PactKind = pact.Kind
                        });
                    }
                }
                if (removedPacts != null && removedPacts.Count > 0)
                    graph.Pacts.RemoveAll(p => p == null || removedPacts.Contains(p.Id));

                // 4. Confederacy trajectories: Threat Memory, Cohesion, Dissolution, Endurance & Delian-League Drift
                var activeSubs = new HashSet<int>(graph.Pacts.Count);
                var subListsByOverlord = new Dictionary<int, List<TributePact>>();
                for (int i = 0; i < graph.Pacts.Count; i++)
                {
                    var p = graph.Pacts[i];
                    if (p == null) continue;
                    activeSubs.Add(p.SubordinateCamp);
                    if (!subListsByOverlord.TryGetValue(p.OverlordCamp, out var sl))
                        subListsByOverlord[p.OverlordCamp] = sl = new List<TributePact>(4);
                    sl.Add(p);
                }

                var leaguesSnapshot = graph.Confederacies.Where(l => l != null).OrderBy(l => l.Id).ToArray();
                HashSet<int> removedLeagues = null;
                HashSet<int> delianRemovedPacts = null;
                for (int i = 0; i < leaguesSnapshot.Length; i++)
                {
                    var league = leaguesSnapshot[i];
                    if (removedLeagues != null && removedLeagues.Contains(league.Id)) continue;

                    league.Members.RemoveAll(m => !campsById.TryGetValue(m, out var mc) || mc.Population <= 0 || activeSubs.Contains(m));
                    league.Members.Sort();
                    if (league.Members.Count < 2)
                    {
                        removedLeagues ??= new HashSet<int>();
                        removedLeagues.Add(league.Id);
                        AppendReport(record, new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "ConfederacyDissolved",
                            ActorCamp = league.AnchorCamp,
                            PolityId = league.Id,
                            Quantity = league.Cohesion
                        });
                        continue;
                    }
                    if (!league.Members.Contains(league.AnchorCamp))
                        league.AnchorCamp = league.Members[0];

                    int kCount = league.Members.Count;
                    var memberSet = new HashSet<int>(league.Members);

                    // Step A: Target shared threat T_now
                    bool anyAttacked = false;
                    int threatenedCount = 0;
                    for (int m = 0; m < kCount; m++)
                    {
                        int mId = league.Members[m];
                        if (raidedCamps.Contains(mId) || demandTargetCamps.Contains(mId))
                            anyAttacked = true;
                        if (HasExternalThreatContact(w, campsById[mId], memberSet))
                            threatenedCount++;
                    }
                    double tNow = anyAttacked ? 1.0 : 0.5 * (threatenedCount / (double)kCount);

                    // Step B: Composite power weights, institutional cohesion I_L, exact dt-invariant coupled relaxation
                    var sPow = new double[kCount];
                    var nPop = new double[kCount];
                    var vVal = new double[kCount];
                    double sumS = 0, sumN = 0, sumV = 0;
                    double sumP = 0, sumM = 0;
                    for (int m = 0; m < kCount; m++)
                    {
                        var mc = campsById[league.Members[m]];
                        sPow[m] = PolityWarfareSeam.LocalDefense(w, mc);
                        nPop[m] = mc.Population;
                        vVal[m] = NonNegativeFinite(mc.RecentTradeVolume)
                            + NonNegativeFinite(mc.Inventory?.CopperIngots ?? 0)
                            + 10.0 * CopperEconomy.SmelterCapacity(w, mc, w.Days);
                        sumS += sPow[m];
                        sumN += nPop[m];
                        sumV += vVal[m];
                        sumP += ClampFinite(mc.CivicStratification, -1, 1);
                        sumM += PolityWarfareSeam.MartialEthos(w, mc);
                    }

                    int hStar = league.Members[0];
                    double wStar = -1.0, wSecond = 0.0;
                    for (int m = 0; m < kCount; m++)
                    {
                        double wm = 0.50 * (sPow[m] / Math.Max(1e-9, sumS))
                            + 0.30 * (nPop[m] / Math.Max(1.0, sumN))
                            + 0.20 * (vVal[m] / Math.Max(1.0, sumV));
                        if (wm > wStar + 1e-12)
                        {
                            wSecond = Math.Max(0, wStar);
                            wStar = wm;
                            hStar = league.Members[m];
                        }
                        else if (wm > wSecond)
                        {
                            wSecond = wm;
                        }
                    }

                    double sumTau = 0, sumKin = 0;
                    int pairs = 0;
                    for (int a = 0; a < kCount; a++)
                    {
                        var ca = campsById[league.Members[a]];
                        for (int b = a + 1; b < kCount; b++)
                        {
                            var cb = campsById[league.Members[b]];
                            sumTau += 0.5 * (BilateralTradeSignal(ca, cb) + BilateralTradeSignal(cb, ca));
                            sumKin += Kinship.Affinity(ca.People, cb.People);
                            pairs++;
                        }
                    }
                    double barTau = pairs > 0 ? sumTau / pairs : 0.0;
                    double barKin = pairs > 0 ? sumKin / pairs : 0.0;
                    double barP = sumP / kCount;
                    double barM = sumM / kCount;
                    double asymPen = Math.Max(0.0, wStar - 0.50);

                    double instL = Numbers.Clamp(
                        0.45 * barTau
                        + 0.25 * barKin
                        + 0.20 * Math.Max(0.0, -barP)
                        + 0.15 * Math.Max(0.0, -barM)
                        + (barP < 0 && barM > 0 ? 0.15 : 0.0), 0.0, 1.0);

                    double cBase = 0.65 * instL - 0.35 * asymPen;
                    double t0 = ClampFinite(league.SharedThreatMemory, 0, 1);
                    double c0 = ClampFinite(league.Cohesion, 0, 1);
                    AdvanceCoupledConfederacyState(t0, c0, tNow, cBase, 0.75,
                        ch.ConfederacyThreatDecayRate, ch.ConfederacyCohesionRelaxRate, dt,
                        out double tNext, out double cNext);
                    league.SharedThreatMemory = tNext;
                    league.Cohesion = cNext;

                    // (a) Natural dissolution
                    if (league.Cohesion < ch.ConfederacyDissolutionThreshold)
                    {
                        removedLeagues ??= new HashSet<int>();
                        removedLeagues.Add(league.Id);
                        AppendReport(record, new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "ConfederacyDissolved",
                            ActorCamp = league.AnchorCamp,
                            PolityId = league.Id,
                            Quantity = league.Cohesion
                        });
                        continue;
                    }

                    // (c) Delian-League hegemonic drift (require sharper dominance for 2-member leagues so small pairs don't flip prematurely)
                    double domRatio = wStar / Math.Max(0.05, wSecond);
                    double reqShare = kCount == 2 ? Math.Max(ch.HegemonicPowerShareThreshold, 0.72) : ch.HegemonicPowerShareThreshold;
                    double reqDom = kCount == 2 ? Math.Max(ch.HegemonicDominanceRatio, 2.6) : ch.HegemonicDominanceRatio;
                    if (wStar >= reqShare && domRatio >= reqDom)
                    {
                        league.LeadingMemberCamp = hStar;
                        var heg = campsById[hStar];
                        double pH = ClampFinite(heg.CivicStratification, -1, 1);
                        double mH = PolityWarfareSeam.MartialEthos(w, heg);
                        double alphaH = Numbers.Clamp(0.50 + 0.50 * (pH + 0.50 * mH + 0.40), 0.25, 1.50);
                        double rDrift = ch.HegemonicDriftRatePerYear
                            * ((wStar - reqShare) / Math.Max(0.05, 1.0 - reqShare))
                            * alphaH;
                        league.HegemonicDrift = Numbers.Clamp(league.HegemonicDrift + rDrift * dt, 0.0, 1.0);
                    }
                    else
                    {
                        if (wStar < 0.45) league.LeadingMemberCamp = -1;
                        league.HegemonicDrift = Numbers.Clamp(CivicGovernance.Relax(league.HegemonicDrift, 0.0, 0.03, dt), 0.0, 1.0);
                    }

                    if (league.HegemonicDrift >= 1.0 - 1e-9)
                    {
                        var heg = campsById[hStar];
                        removedLeagues ??= new HashSet<int>();
                        removedLeagues.Add(league.Id);
                        bool hegCopper = HasCopperSurplus(w, heg, dt);

                        for (int m = 0; m < league.Members.Count; m++)
                        {
                            int peerId = league.Members[m];
                            if (peerId == hStar) continue;
                            var peer = campsById[peerId];
                            CorridorFlags(w, heg, peer, out int hDist, out bool sRiv, out bool sSea);
                            bool inRange = hDist <= WealthTributeRange(cfg, sRiv, sSea);
                            bool defiant = peer.TributePosture == TributeResponsePosture.Resist
                                || peer.TributePosture == TributeResponsePosture.Exit;
                            bool forcedIn = wStar > 0.70 && ClampFinite(peer.LastCircumscription, 0, 1) >= 0.45;
                            int hegSubCount = subListsByOverlord.TryGetValue(hStar, out var hegList) ? hegList.Count : 0;
                            bool joinsHegemony = inRange && (!defiant || forcedIn)
                                && !activeSubs.Contains(hStar)
                                && CanAcceptAdditionalSubordinate(w, heg, PactKind.HegemonicClient, hegSubCount, knownIndependent: true);

                            if (joinsHegemony)
                            {
                                if (subListsByOverlord.TryGetValue(peerId, out var peerSubs) && peerSubs.Count > 0)
                                {
                                    delianRemovedPacts ??= new HashSet<int>();
                                    for (int ps = 0; ps < peerSubs.Count; ps++)
                                    {
                                        delianRemovedPacts.Add(peerSubs[ps].Id);
                                        activeSubs.Remove(peerSubs[ps].SubordinateCamp);
                                    }
                                    peerSubs.Clear();
                                }
                                int pactId = graph.NextPolityId++;
                                var form = BestDefaultForm(w, heg, peer);
                                var np = new TributePact
                                {
                                    Id = pactId,
                                    OverlordCamp = hStar,
                                    SubordinateCamp = peerId,
                                    Kind = PactKind.HegemonicClient,
                                    Form = form,
                                    AnnualBurdenShare = Numbers.Clamp(ch.TributeTierModest * 1.25, 0.08, 0.14),
                                    Loyalty = 0.72,
                                    PatronCredibility = 0.75,
                                    FoundedDays = w.Days,
                                    LastUpdatedDays = w.Days,
                                    NonAggressionUntilDays = w.Days + ch.TributeTruceYears * cfg.DaysPerYear,
                                    DefensiveLevyOwed = true,
                                    FamineReliefPromised = true,
                                    WealthPatronageActive = hegCopper
                                };
                                if (govEnabled)
                                    np.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, heg, peer, np);
                                graph.Pacts.Add(np);
                                activeSubs.Add(peerId);
                                if (hegList == null) subListsByOverlord[hStar] = hegList = new List<TributePact>(4);
                                hegList.Add(np);
                            }
                            else
                            {
                                UpsertTruceIndexed(hStar, peerId, w.Days + Math.Max(1.0, dt) * cfg.DaysPerYear, "LeagueBreakup");
                                AppendReport(record, new PolityReport
                                {
                                    Turn = w.Turn,
                                    Kind = "DelianSecession",
                                    ActorCamp = peerId,
                                    TargetCamp = hStar,
                                    PolityId = league.Id
                                });
                            }
                        }

                        AppendReport(record, new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "DelianLeagueConversion",
                            ActorCamp = hStar,
                            TargetCamp = -1,
                            PolityId = league.Id
                        });
                    }
                }
                if (removedLeagues != null && removedLeagues.Count > 0)
                    graph.Confederacies.RemoveAll(l => l == null || removedLeagues.Contains(l.Id));
                if (delianRemovedPacts != null && delianRemovedPacts.Count > 0)
                    graph.Pacts.RemoveAll(p => p == null || delianRemovedPacts.Contains(p.Id));

                // 5. Single-tier hierarchy cleanup, expiry pruning & canonical sorting
                EnforceSingleTierAndCleanup(w, graph, campsById);
                if (govEnabled)
                    GovernanceEconomy.UpdateCapitalStates(w);
            }

            // 6. Clear transient per-turn Camp polity fields (keep EmergencyExitFission for Close-phase Fission.Resolve)
            for (int i = 0; i < w.Camps.Count; i++)
            {
                var c = w.Camps[i];
                if (c == null) continue;
                c.TributeExports = null;
                c.TributeOwed = null;
                c.PolityObligation = null;
                c.CorveeBuilderYears = 0;
                if (!cfg.FissionEnabled || c.Population <= 0)
                    c.EmergencyExitFission = false;
            }
        }

        // Exact closed-form analytical solution for coupled (SharedThreatMemory, Cohesion) ODE:
        // dT/dt = lambdaT * (T_now - T), dC/dt = lambdaC * (Clamp(cBase + beta * T, 0, 1) - C).
        // Semigroup-exact across arbitrary SmoothCalendar turn splits (1x20 == 2x10 == 4x5 to ~1e-13).
        private static void AdvanceCoupledConfederacyState(
            double t0, double c0, double tNow, double cBase, double beta,
            double lambdaT, double lambdaC, double dt,
            out double tEnd, out double cEnd)
        {
            tEnd = Numbers.Clamp(CivicGovernance.Relax(t0, tNow, lambdaT, dt), 0.0, 1.0);
            if (!(dt > 0) || !(lambdaC > 0))
            {
                cEnd = Numbers.Clamp(c0, 0.0, 1.0);
                return;
            }

            double eq0 = cBase + beta * t0;
            double eqEnd = cBase + beta * tEnd;

            // If target stays clamped at 0 or 1 over the entire step, exact 1D relaxation applies.
            if (eq0 <= 0.0 && eqEnd <= 0.0)
            {
                cEnd = Numbers.Clamp(CivicGovernance.Relax(c0, 0.0, lambdaC, dt), 0.0, 1.0);
                return;
            }
            if (eq0 >= 1.0 && eqEnd >= 1.0)
            {
                cEnd = Numbers.Clamp(CivicGovernance.Relax(c0, 1.0, lambdaC, dt), 0.0, 1.0);
                return;
            }

            // If target crosses 0 or 1 inside (0, dt), split analytically at the exact crossing instant(s).
            double deltaT = t0 - tNow;
            if (Math.Abs(deltaT) > 1e-12 && lambdaT > 0 && beta > 0)
            {
                double tHit = double.PositiveInfinity;
                double[] bounds = { 0.0, 1.0 };
                for (int b = 0; b < 2; b++)
                {
                    double tTarget = (bounds[b] - cBase) / beta;
                    double ratio = (tTarget - tNow) / deltaT;
                    if (ratio > 0.0 && ratio < 1.0)
                    {
                        double candidate = -Math.Log(ratio) / lambdaT;
                        if (candidate > 1e-12 && candidate < dt - 1e-12 && candidate < tHit)
                            tHit = candidate;
                    }
                }
                if (!double.IsInfinity(tHit))
                {
                    AdvanceCoupledConfederacyState(t0, c0, tNow, cBase, beta, lambdaT, lambdaC, tHit, out double tMid, out double cMid);
                    AdvanceCoupledConfederacyState(tMid, cMid, tNow, cBase, beta, lambdaT, lambdaC, dt - tHit, out tEnd, out cEnd);
                    return;
                }
            }

            // Unclamped interior segment: exact analytical integral of linear coupled system.
            double cInf = cBase + beta * tNow;
            double expC = Math.Exp(-lambdaC * dt);
            double coupling;
            if (Math.Abs(lambdaC - lambdaT) > 1e-9)
                coupling = lambdaC * (Math.Exp(-lambdaT * dt) - expC) / (lambdaC - lambdaT);
            else
                coupling = lambdaC * dt * expC;

            cEnd = Numbers.Clamp(cInf + (c0 - cInf) * expC + beta * deltaT * coupling, 0.0, 1.0);
        }

        // ---- Slice D Governance Seam Hooks (Contract C §8.2 & Contract D §3–§4) ----
        internal static double OverextensionPenalty(WorldState w, Camp overlord)
            => GovernanceEconomy.Enabled(w) ? GovernanceEconomy.OverextensionPenalty(w, overlord) : 0.0;

        // Distance-aware edge overload called in PolityEconomy.Close (Slice D #25 seam).
        internal static double OverextensionPenalty(WorldState w, Camp overlord, TributePact pact)
            => GovernanceEconomy.Enabled(w) ? GovernanceEconomy.OverextensionPenalty(w, overlord, pact) : 0.0;

        internal static bool CanAcceptAdditionalSubordinate(WorldState w, Camp overlord, PactKind kind,
            int currentSubordinateCount = -1, bool knownIndependent = false)
        {
            if (!Enabled(w) || overlord == null || overlord.Population <= 0) return false;
            if (!knownIndependent && OverlordOf(w, overlord.Id) >= 0) return false;
            var ch = w.Config.Chalcolithic;
            int count = currentSubordinateCount >= 0 ? currentSubordinateCount : SubordinateCount(w, overlord.Id);
            if (count >= ch.MaxTributariesPerOverlord) return false;
            if (kind == PactKind.DirectAnnexed)
            {
                if (!GovernanceEconomy.Enabled(w)) return false;
                if (!GovernanceEconomy.CanDirectAnnexCivicGate(w, overlord, out _)) return false;
                double bCap = GovernanceEconomy.BandwidthCapacity(w, overlord);
                if (ch.BandwidthCostDirectAnnexed / Math.Max(0.25, bCap) > ch.AnnexMaxProjectedOverextension + 1e-9)
                    return false;
            }
            return true;
        }

        // Source-compatible Slice C §8.2 seam hook (Slice D routes directives through PolityTurnObligation inside DemandControl;
        // never mutates an already-compiled Allocation post-hoc so Survival meals and Protected clothing remain inviolate).
        internal static void ApplySubordinateDirectives(WorldState w, Camp sub, TributePact pact, DemandController.Allocation alloc)
        {
            if (pact == null || pact.DirectiveKind == 0) return;
        }

        // O(1) canonical Slice D directive lookup called inside DemandController.Plan during request construction.
        internal static GovernanceDirectiveSpec ActiveDirectiveFor(WorldState w, Camp sub)
        {
            if (!GovernanceEconomy.Enabled(w) || sub?.PolityObligation == null)
                return GovernanceDirectiveSpec.None;
            var obl = sub.PolityObligation;
            if (obl.DirectiveSpec.IsActive)
                return obl.DirectiveSpec;
            if (obl.ActiveDirectiveKind != 0)
            {
                var synthetic = new TributePact
                {
                    Kind = obl.DirectlyIntegrated ? PactKind.DirectAnnexed : obl.PactKind,
                    DirectlyIntegrated = obl.DirectlyIntegrated,
                    DirectiveKind = obl.ActiveDirectiveKind
                };
                return GovernanceEconomy.DirectiveSpecFor(w, synthetic, obl.EnforcementEfficacy);
            }
            return GovernanceDirectiveSpec.None;
        }

        // Single-tier conquest vassal inheritance: transfers eligible alive former subordinates of a defeated
        // rival Overlord to the victor as indirect CoercedVassals (Loyalty = 0.45) within WealthTributeRange,
        // MaxTributariesPerOverlord, and projected Omega <= 1.05; leaves ineligible subordinates free.
        internal static int TryInheritFormerSubordinates(WorldState w, Camp victor, Camp defeatedOverlord,
            List<TributePact> formerSubs, TurnRecord record)
        {
            if (!Enabled(w) || victor == null || victor.Population <= 0 || formerSubs == null || formerSubs.Count == 0)
                return 0;
            if (OverlordPactOf(w, victor.Id) != null) return 0;

            var graph = EnsureGraph(w);
            var campsById = new Dictionary<int, Camp>(w.Camps != null ? w.Camps.Count : 0);
            if (w.Camps != null)
            {
                for (int i = 0; i < w.Camps.Count; i++)
                    if (w.Camps[i] != null) campsById[w.Camps[i].Id] = w.Camps[i];
            }
            var confByCamp = new Dictionary<int, Confederacy>();
            if (graph.Confederacies != null)
            {
                for (int i = 0; i < graph.Confederacies.Count; i++)
                {
                    var l = graph.Confederacies[i];
                    if (l?.Members == null) continue;
                    for (int m = 0; m < l.Members.Count; m++)
                        confByCamp[l.Members[m]] = l;
                }
            }
            var pactBySub = new Dictionary<int, TributePact>(graph.Pacts.Count);
            var subsByOverlord = new Dictionary<int, List<TributePact>>();
            for (int i = 0; i < graph.Pacts.Count; i++)
            {
                var p = graph.Pacts[i];
                if (p == null) continue;
                pactBySub[p.SubordinateCamp] = p;
                if (!subsByOverlord.TryGetValue(p.OverlordCamp, out var sl))
                    subsByOverlord[p.OverlordCamp] = sl = new List<TributePact>(4);
                sl.Add(p);
            }
            return TryInheritFormerSubordinatesIndexed(w, victor, defeatedOverlord, formerSubs,
                campsById, confByCamp, pactBySub, subsByOverlord, record).Count;
        }

        private static List<TributePact> TryInheritFormerSubordinatesIndexed(
            WorldState w, Camp victor, Camp defeatedOverlord, List<TributePact> formerSubs,
            IReadOnlyDictionary<int, Camp> campsById,
            IReadOnlyDictionary<int, Confederacy> confByCamp,
            IReadOnlyDictionary<int, TributePact> pactBySub,
            IReadOnlyDictionary<int, List<TributePact>> subsByOverlord,
            TurnRecord record,
            Dictionary<(int, int, string), DiplomaticTruce> truceByKey = null)
        {
            var inherited = new List<TributePact>();
            if (!Enabled(w) || victor == null || victor.Population <= 0 || formerSubs == null || formerSubs.Count == 0)
                return inherited;
            if (pactBySub != null && pactBySub.ContainsKey(victor.Id))
                return inherited;

            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            var graph = EnsureGraph(w);
            bool govEnabled = GovernanceEconomy.Enabled(w);

            Confederacy victorLeague = null;
            confByCamp?.TryGetValue(victor.Id, out victorLeague);

            IReadOnlyList<TributePact> curSubs = subsByOverlord != null && subsByOverlord.TryGetValue(victor.Id, out var vl) ? vl : null;
            int subCount = curSubs != null ? curSubs.Count : 0;
            double bCap = 0.0, curLoad = 0.0;
            if (govEnabled)
            {
                var metrics = GovernanceEconomy.ComputeCapitalMetrics(w, victor, campsById, victorLeague, curSubs);
                bCap = Math.Max(0.25, metrics.BandwidthCapacity);
                curLoad = metrics.BandwidthLoad;
            }

            if (formerSubs.Count > 1)
                formerSubs.Sort((a, b) => a.SubordinateCamp.CompareTo(b.SubordinateCamp));

            int defId = defeatedOverlord != null ? defeatedOverlord.Id : -1;
            double truceEnd = w.Days + ch.TributeTruceYears * cfg.DaysPerYear;
            double cred = Math.Max(0.45, ClampFinite(victor.PatronReputation, 0, 1));

            for (int i = 0; i < formerSubs.Count; i++)
            {
                if (subCount >= ch.MaxTributariesPerOverlord) break;
                var oldPact = formerSubs[i];
                if (oldPact == null) continue;
                int subId = oldPact.SubordinateCamp;
                if (subId == victor.Id || subId == defId) continue;
                if (campsById == null || !campsById.TryGetValue(subId, out var sub) || sub == null || sub.Population <= 0) continue;
                if (victorLeague != null && victorLeague.Members != null && victorLeague.Members.BinarySearch(subId) >= 0) continue;
                if (pactBySub != null && pactBySub.ContainsKey(subId)) continue;

                CorridorFlags(w, victor, sub, out int hd, out bool sr, out bool ss);
                if (hd > WealthTributeRange(cfg, sr, ss)) continue;
                if (!sr && !ss && !HasLandPathWithin(w, victor.Tile, sub.Tile, ch.WealthTributeOverlandRange)) continue;

                var candPact = new TributePact
                {
                    Id = graph.NextPolityId, // Assign on commit below
                    OverlordCamp = victor.Id,
                    SubordinateCamp = subId,
                    Kind = PactKind.CoercedVassal,
                    Form = BestDefaultForm(w, victor, sub),
                    AnnualBurdenShare = Numbers.Clamp(ch.TributeTierModest, 0.02, 0.45),
                    Loyalty = 0.45,
                    PatronCredibility = cred,
                    FoundedDays = w.Days,
                    LastUpdatedDays = w.Days,
                    NonAggressionUntilDays = truceEnd,
                    DefensiveLevyOwed = false,
                    FamineReliefPromised = false,
                    WealthPatronageActive = false,
                    DirectiveKind = (int)SubordinateDirective.None,
                    DirectlyIntegrated = false
                };

                double candCost = 0.0;
                if (govEnabled)
                {
                    candCost = GovernanceEconomy.PactBandwidthCost(w, victor, sub, candPact);
                    if ((curLoad + candCost) / bCap > 1.05 + 1e-9)
                        continue;
                }

                candPact.Id = graph.NextPolityId++;
                candPact.BandwidthCost = candCost;
                graph.Pacts.Add(candPact);
                inherited.Add(candPact);
                subCount++;
                curLoad += candCost;
                if (truceByKey != null)
                {
                    int lo = Math.Min(victor.Id, subId);
                    int hi = Math.Max(victor.Id, subId);
                    var tk = (lo, hi, "Submission");
                    if (truceByKey.TryGetValue(tk, out var existingTruce))
                    {
                        if (truceEnd > existingTruce.EndDays) existingTruce.EndDays = truceEnd;
                    }
                    else
                    {
                        var nt = new DiplomaticTruce { CampA = lo, CampB = hi, EndDays = truceEnd, Reason = "Submission" };
                        graph.Truces.Add(nt);
                        truceByKey[tk] = nt;
                    }
                }
                else
                {
                    UpsertTruce(graph, victor.Id, subId, truceEnd, "Submission");
                }
                AppendReport(record, new PolityReport
                {
                    Turn = w.Turn,
                    Kind = "VassalInherited",
                    ActorCamp = victor.Id,
                    TargetCamp = subId,
                    PolityId = candPact.Id,
                    PactKind = PactKind.CoercedVassal,
                    TributeForm = candPact.Form,
                    Quantity = candPact.AnnualBurdenShare,
                    Detail = "Inherited"
                });
            }
            return inherited;
        }

        // Slice D dispatches DirectAnnexation / ForcedNucleation / HarshSubjugation from this single entry point.
        internal static TributePact OnDecisiveCoerciveVictory(WorldState w, Camp attacker, Camp target, PolityRaidOutcome raid, TurnRecord record)
        {
            if (!Enabled(w) || attacker == null || target == null || attacker.Population <= 0 || target.Population <= 0 || attacker.Id == target.Id)
                return null;
            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            bool govEnabled = GovernanceEconomy.Enabled(w);
            int conquestMode = govEnabled && raid != null ? raid.ConquestMode : 0;

            if (govEnabled && conquestMode == (int)ConquestMode.ConquerAnnex)
            {
                if (GovernanceEconomy.CanDirectAnnex(w, attacker, target, peaceful: false, out _))
                {
                    TributeForm annexForm = (AllowedTributeFormMask(w, attacker, target) & (1 << (int)raid.DemandedForm)) != 0
                        ? raid.DemandedForm : BestDefaultForm(w, attacker, target);
                    return GovernanceEconomy.ApplyDirectAnnexation(w, attacker, target, peaceful: false, annexForm, record);
                }
            }

            bool harshSubjugation = govEnabled && conquestMode == (int)ConquestMode.ConquerHarshSubjugate;
            if (govEnabled && conquestMode == (int)ConquestMode.ConquerNucleate)
            {
                if (GovernanceEconomy.CanForcedNucleate(w, attacker, target, raid.BreachIntensity, out _)
                    && GovernanceEconomy.ExecuteForcedNucleation(w, attacker, target, raid, record))
                    return null;
                // Contract D §4.1.2: when breach lies in [VassalSubjugationBreachThreshold, ForcedNucleationBreachThreshold)
                // or nucleation preconditions fail, fall back cleanly to HarshSubjugation.
                harshSubjugation = true;
            }

            var graph = EnsureGraph(w);

            DetachFromConfederacy(graph, target.Id);
            List<TributePact> formerSubs = null;
            if (graph.Pacts != null)
            {
                for (int i = 0; i < graph.Pacts.Count; i++)
                {
                    var p = graph.Pacts[i];
                    if (p != null && p.OverlordCamp == target.Id)
                        (formerSubs ??= new List<TributePact>(4)).Add(p.Copy());
                }
            }
            ReleaseAllSubordinates(graph, target.Id);
            graph.Pacts.RemoveAll(p => p.SubordinateCamp == target.Id && p.OverlordCamp != attacker.Id);

            double truceEnd = w.Days + ch.TributeTruceYears * cfg.DaysPerYear;
            var existing = graph.Pacts.FirstOrDefault(p => p.SubordinateCamp == target.Id && p.OverlordCamp == attacker.Id);
            TributeForm resolvedForm = raid != null && (!govEnabled || (AllowedTributeFormMask(w, attacker, target) & (1 << (int)raid.DemandedForm)) != 0)
                ? raid.DemandedForm : BestDefaultForm(w, attacker, target);

            TributePact resultPact;
            if (harshSubjugation)
            {
                if (existing != null)
                {
                    existing.Kind = PactKind.CoercedVassal;
                    existing.DirectlyIntegrated = false;
                    existing.DirectiveKind = (int)SubordinateDirective.None;
                    existing.Form = resolvedForm;
                    existing.AnnualBurdenShare = Numbers.Clamp(ch.TributeTierHeavy, 0.02, 0.45);
                    existing.Loyalty = ClampFinite(ch.HarshSubjugationInitialLoyalty, 0.0, 1.0);
                    existing.PatronCredibility = 0.25;
                    existing.DefensiveLevyOwed = false;
                    existing.FamineReliefPromised = false;
                    existing.WealthPatronageActive = false;
                    existing.ConsecutiveDefaults = 0;
                    existing.LastUpdatedDays = w.Days;
                    existing.NonAggressionUntilDays = truceEnd;
                    existing.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, attacker, target, existing);
                    UpsertTruce(graph, attacker.Id, target.Id, truceEnd, "Submission");
                    AppendReport(record, new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "HarshSubjugation",
                        ActorCamp = attacker.Id,
                        TargetCamp = target.Id,
                        PolityId = existing.Id,
                        PactKind = PactKind.CoercedVassal,
                        TributeForm = existing.Form,
                        Quantity = existing.AnnualBurdenShare,
                        Detail = "HarshSubjugation"
                    });
                    resultPact = existing;
                }
                else
                {
                    if (OverlordPactOf(w, attacker.Id) != null || !CanAcceptAdditionalSubordinate(w, attacker, PactKind.CoercedVassal))
                        return null;

                    var harshPact = new TributePact
                    {
                        Id = graph.NextPolityId++,
                        OverlordCamp = attacker.Id,
                        SubordinateCamp = target.Id,
                        Kind = PactKind.CoercedVassal,
                        Form = resolvedForm,
                        AnnualBurdenShare = Numbers.Clamp(ch.TributeTierHeavy, 0.02, 0.45),
                        Loyalty = ClampFinite(ch.HarshSubjugationInitialLoyalty, 0.0, 1.0),
                        PatronCredibility = 0.25,
                        FoundedDays = w.Days,
                        LastUpdatedDays = w.Days,
                        NonAggressionUntilDays = truceEnd,
                        DefensiveLevyOwed = false,
                        FamineReliefPromised = false,
                        WealthPatronageActive = false,
                        DirectiveKind = (int)SubordinateDirective.None,
                        DirectlyIntegrated = false
                    };
                    harshPact.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, attacker, target, harshPact);
                    graph.Pacts.Add(harshPact);
                    UpsertTruce(graph, attacker.Id, target.Id, truceEnd, "Submission");
                    AppendReport(record, new PolityReport
                    {
                        Turn = w.Turn,
                        Kind = "HarshSubjugation",
                        ActorCamp = attacker.Id,
                        TargetCamp = target.Id,
                        PolityId = harshPact.Id,
                        PactKind = PactKind.CoercedVassal,
                        TributeForm = harshPact.Form,
                        Quantity = harshPact.AnnualBurdenShare,
                        Detail = "HarshSubjugation"
                    });
                    resultPact = harshPact;
                }
            }
            else if (existing != null)
            {
                existing.Kind = PactKind.CoercedVassal;
                existing.DirectlyIntegrated = false;
                existing.Form = resolvedForm;
                existing.AnnualBurdenShare = Numbers.Clamp(raid != null && raid.DemandedShare > 0 ? raid.DemandedShare : ch.TributeTierStandard, 0.02, 0.45);
                existing.Loyalty = Numbers.Clamp(0.50 - 0.40 * existing.AnnualBurdenShare, 0.30, 0.55);
                existing.ConsecutiveDefaults = 0;
                existing.LastUpdatedDays = w.Days;
                existing.NonAggressionUntilDays = truceEnd;
                if (govEnabled)
                    existing.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, attacker, target, existing);
                UpsertTruce(graph, attacker.Id, target.Id, truceEnd, "Submission");
                AppendReport(record, new PolityReport
                {
                    Turn = w.Turn,
                    Kind = "VassalSubjugated",
                    ActorCamp = attacker.Id,
                    TargetCamp = target.Id,
                    PolityId = existing.Id,
                    PactKind = PactKind.CoercedVassal,
                    TributeForm = existing.Form,
                    Quantity = existing.AnnualBurdenShare
                });
                resultPact = existing;
            }
            else
            {
                if (OverlordPactOf(w, attacker.Id) != null || !CanAcceptAdditionalSubordinate(w, attacker, PactKind.CoercedVassal))
                    return null;

                double share = Numbers.Clamp(raid != null && raid.DemandedShare > 0 ? raid.DemandedShare : ch.TributeTierStandard, 0.02, 0.45);
                var pact = new TributePact
                {
                    Id = graph.NextPolityId++,
                    OverlordCamp = attacker.Id,
                    SubordinateCamp = target.Id,
                    Kind = PactKind.CoercedVassal,
                    Form = resolvedForm,
                    AnnualBurdenShare = share,
                    Loyalty = Numbers.Clamp(0.50 - 0.40 * share, 0.30, 0.55),
                    PatronCredibility = 0.30,
                    FoundedDays = w.Days,
                    LastUpdatedDays = w.Days,
                    NonAggressionUntilDays = truceEnd,
                    DefensiveLevyOwed = false,
                    FamineReliefPromised = false,
                    WealthPatronageActive = false
                };
                if (govEnabled)
                    pact.BandwidthCost = GovernanceEconomy.PactBandwidthCost(w, attacker, target, pact);
                graph.Pacts.Add(pact);
                UpsertTruce(graph, attacker.Id, target.Id, truceEnd, "Submission");
                AppendReport(record, new PolityReport
                {
                    Turn = w.Turn,
                    Kind = "VassalSubjugated",
                    ActorCamp = attacker.Id,
                    TargetCamp = target.Id,
                    PolityId = pact.Id,
                    PactKind = PactKind.CoercedVassal,
                    TributeForm = pact.Form,
                    Quantity = share
                });
                resultPact = pact;
            }

            if (formerSubs != null && formerSubs.Count > 0)
                TryInheritFormerSubordinates(w, attacker, target, formerSubs, record);
            return resultPact;
        }

        // ---- Structural Validation & Invariants (SaveCodec & TurnResolver.Invariants) ----
        public static void Validate(WorldState w)
        {
            if (w == null) return;
            if (!TryValidateAll(w, out string message))
                throw new InvalidOperationException(message);
        }

        internal static void ValidateLoaded(WorldState w)
        {
            if (w == null) return;
            if (!TryValidateAll(w, out string message))
                throw new InvalidDataException(message);
        }

        internal static void ValidateLoadedCamp(Camp c)
        {
            if (!IsValidCampPolity(c, out string message))
                throw new InvalidDataException(message);
        }

        internal static void ValidateLoadedSociety(Society s)
        {
            if (!IsValidSocietyPolity(s, out string message))
                throw new InvalidDataException(message);
        }

        private static bool TryValidateAll(WorldState w, out string message)
        {
            if (w.Camps != null)
            {
                for (int i = 0; i < w.Camps.Count; i++)
                    if (!IsValidCampPolity(w.Camps[i], out message))
                        return false;
            }
            if (w.Societies != null)
            {
                for (int i = 0; i < w.Societies.Count; i++)
                    if (!IsValidSocietyPolity(w.Societies[i], out message))
                        return false;
            }
            return IsValidPolityGraph(w, out message);
        }

        private static bool IsValidCampPolity(Camp c, out string message)
        {
            if (c == null) { message = "Missing camp."; return false; }
            if (!Enum.IsDefined(typeof(TributeResponsePosture), c.TributePosture)
                || !FiniteInRange(c.NegotiateTributeCap, 0.02, 0.45))
            {
                message = "Invalid camp polity posture or NegotiateTributeCap.";
                return false;
            }
            message = null;
            return true;
        }

        private static bool IsValidSocietyPolity(Society s, out string message)
        {
            if (s == null) { message = "Missing society."; return false; }
            var contacts = s.Memory?.Contacts;
            if (contacts != null)
            {
                for (int i = 0; i < contacts.Count; i++)
                {
                    var k = contacts[i];
                    if (k == null) continue;
                    if (k.ObservedOverlordCamp < 0
                        || k.ObservedConfederacySizeBand < 0 || k.ObservedConfederacySizeBand > 3)
                    {
                        message = "Invalid settlement contact Slice C polity band.";
                        return false;
                    }
                }
            }
            message = null;
            return true;
        }

        private static bool IsValidPolityGraph(WorldState w, out string message)
        {
            var g = w.Polities;
            if (g == null) { message = null; return true; }
            if (!Enabled(w))
            {
                message = "WorldState.Polities must be null when PolitiesEnabled is false.";
                return false;
            }
            var ch = w.Config.Chalcolithic;
            if (g.NextPolityId < 1)
            {
                message = "PolityGraph.NextPolityId must be at least 1.";
                return false;
            }

            var aliveCamps = new HashSet<int>();
            if (w.Camps != null)
                for (int i = 0; i < w.Camps.Count; i++)
                    if (w.Camps[i] != null && w.Camps[i].Population > 0)
                        aliveCamps.Add(w.Camps[i].Id);

            // Confederacies
            var confMembers = new HashSet<int>();
            if (g.Confederacies != null)
            {
                int prevId = 0;
                for (int i = 0; i < g.Confederacies.Count; i++)
                {
                    var l = g.Confederacies[i];
                    if (l == null || l.Id <= prevId || l.Id >= g.NextPolityId)
                    {
                        message = "Confederacy Id must be positive, ascending, and below NextPolityId.";
                        return false;
                    }
                    prevId = l.Id;
                    if (l.Members == null || l.Members.Count < 2 || l.Members.Count > ch.MaxConfederacyMembers)
                    {
                        message = "Confederacy member count out of bounds.";
                        return false;
                    }
                    int prevMember = -1;
                    bool hasAnchor = false;
                    bool hasLeader = l.LeadingMemberCamp == -1;
                    for (int j = 0; j < l.Members.Count; j++)
                    {
                        int m = l.Members[j];
                        if (m <= prevMember || !aliveCamps.Contains(m) || !confMembers.Add(m))
                        {
                            message = "Invalid, unsorted, dead, or duplicate Confederacy member.";
                            return false;
                        }
                        prevMember = m;
                        if (m == l.AnchorCamp) hasAnchor = true;
                        if (m == l.LeadingMemberCamp) hasLeader = true;
                    }
                    if (!hasAnchor || !hasLeader)
                    {
                        message = "Confederacy AnchorCamp or LeadingMemberCamp must be a member.";
                        return false;
                    }
                    if (!FiniteInRange(l.Cohesion, 0, 1)
                        || !FiniteInRange(l.SharedThreatMemory, 0, 1)
                        || !FiniteInRange(l.HegemonicDrift, 0, 1)
                        || !FiniteNonNegative(l.FoundedDays) || l.FoundedDays > w.Days + 1e-6)
                    {
                        message = "Invalid Confederacy continuous state.";
                        return false;
                    }
                }
            }

            // TributePacts (Single-Tier Vertical Hierarchy Invariant)
            if (g.Pacts != null)
            {
                int prevId = 0;
                var subSet = new HashSet<int>();
                var overlordCounts = new Dictionary<int, int>();
                for (int i = 0; i < g.Pacts.Count; i++)
                {
                    var p = g.Pacts[i];
                    if (p == null || p.Id <= prevId || p.Id >= g.NextPolityId)
                    {
                        message = "TributePact Id must be positive, ascending, and below NextPolityId.";
                        return false;
                    }
                    prevId = p.Id;
                    if (p.OverlordCamp == p.SubordinateCamp
                        || !aliveCamps.Contains(p.OverlordCamp)
                        || !aliveCamps.Contains(p.SubordinateCamp))
                    {
                        message = "TributePact must connect two distinct living camps.";
                        return false;
                    }
                    if (!subSet.Add(p.SubordinateCamp))
                    {
                        message = "Duplicate SubordinateCamp in TributePacts.";
                        return false;
                    }
                    if (confMembers.Contains(p.SubordinateCamp))
                    {
                        message = "SubordinateCamp cannot belong to a Confederacy.";
                        return false;
                    }
                    int oc = (overlordCounts.TryGetValue(p.OverlordCamp, out int prior) ? prior : 0) + 1;
                    if (oc > ch.MaxTributariesPerOverlord)
                    {
                        message = "Overlord exceeds MaxTributariesPerOverlord.";
                        return false;
                    }
                    overlordCounts[p.OverlordCamp] = oc;

                    if (!Enum.IsDefined(typeof(PactKind), p.Kind)
                        || !Enum.IsDefined(typeof(TributeForm), p.Form)
                        || !FiniteInRange(p.AnnualBurdenShare, 1e-9, 0.50)
                        || !FiniteInRange(p.Loyalty, 0, 1)
                        || !FiniteInRange(p.PatronCredibility, 0, 1)
                        || p.ConsecutiveDefaults < 0
                        || !FiniteNonNegative(p.FoundedDays) || p.FoundedDays > w.Days + 1e-6
                        || !FiniteNonNegative(p.LastUpdatedDays) || p.LastUpdatedDays > w.Days + 1e-6
                        || !FiniteNonNegative(p.NonAggressionUntilDays)
                        || p.DirectiveKind < 0
                        || !FiniteNonNegative(p.BandwidthCost))
                    {
                        message = "Invalid TributePact field values.";
                        return false;
                    }
                }
                foreach (int ov in overlordCounts.Keys)
                {
                    if (subSet.Contains(ov))
                    {
                        message = "Single-tier vertical hierarchy violated: an OverlordCamp is also a SubordinateCamp.";
                        return false;
                    }
                }
            }

            // Truces
            if (g.Truces != null)
            {
                for (int i = 0; i < g.Truces.Count; i++)
                {
                    var t = g.Truces[i];
                    if (t == null || t.CampA >= t.CampB || !Finite(t.EndDays))
                    {
                        message = "Invalid DiplomaticTruce (requires CampA < CampB and finite EndDays).";
                        return false;
                    }
                }
            }

            // Offers
            if (g.Offers != null)
            {
                var incomingCounts = new Dictionary<int, int>();
                for (int i = 0; i < g.Offers.Count; i++)
                {
                    var o = g.Offers[i];
                    if (o == null || o.FromCamp == o.ToCamp
                        || !Enum.IsDefined(typeof(PolityOfferKind), o.Kind)
                        || !Finite(o.ExpiresDays))
                    {
                        message = "Invalid PolityOffer.";
                        return false;
                    }
                    int cnt = (incomingCounts.TryGetValue(o.ToCamp, out int prior) ? prior : 0) + 1;
                    if (cnt > ch.MaxIncomingPolityOffers)
                    {
                        message = "Incoming PolityOffers exceed MaxIncomingPolityOffers.";
                        return false;
                    }
                    incomingCounts[o.ToCamp] = cnt;
                }
            }

            // Inert Slice D CapitalStates validation when present
            if (g.CapitalStates != null)
            {
                int prevCamp = -1;
                for (int i = 0; i < g.CapitalStates.Count; i++)
                {
                    var st = g.CapitalStates[i];
                    if (st == null || st.Camp <= prevCamp
                        || !FiniteNonNegative(st.BandwidthCapacity)
                        || !FiniteNonNegative(st.BandwidthLoad)
                        || !FiniteNonNegative(st.OverextensionRatio)
                        || !FiniteNonNegative(st.ReignYears)
                        || !FiniteInRange(st.Legitimacy, 0, 1)
                        || st.SuccessionCount < 0
                        || !FiniteInRange(st.RecentShockSeverity, 0, 1)
                        || !FiniteInRange(st.LastEnforcementEfficacy, 0, 1))
                    {
                        message = "Invalid PolityCapitalState.";
                        return false;
                    }
                    prevCamp = st.Camp;
                }
            }

            message = null;
            return true;
        }

        // ---- Internal Plan / Resolution Helpers ----
        private static double ComputeAlliedDefense(WorldState w, Camp defender, Camp aggressor,
            Dictionary<int, Confederacy> campLeague, Dictionary<int, TributePact> subPact,
            HashSet<int> underAttack, Dictionary<int, Camp> campsById,
            out int patronCamp, out double patronDef,
            Dictionary<int, double> etaByOverlord = null)
        {
            patronCamp = -1;
            patronDef = 0.0;
            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            double total = 0.0;

            // 1. Confederacy mutual defense reinforcement (Contract §4.2.1)
            if (campLeague.TryGetValue(defender.Id, out var league) && league.Members.BinarySearch(aggressor.Id) < 0)
            {
                double sumContrib = 0.0;
                double sumBaseProj = 0.0;
                for (int i = 0; i < league.Members.Count; i++)
                {
                    int mId = league.Members[i];
                    if (mId == defender.Id || mId == aggressor.Id || underAttack.Contains(mId)) continue;
                    if (!campsById.TryGetValue(mId, out var ally) || ally.Population <= 0) continue;
                    if (ally.FoodNeedsMetRatio < 0.70) continue;
                    CorridorFlags(w, ally, defender, out int hexDist, out bool sameRiver, out bool sameSea);
                    if (hexDist > ConfederacyRange(cfg, sameRiver, sameSea)) continue;
                    double proj = PolityWarfareSeam.ProjectDefense(w, ally, defender);
                    if (proj > Epsilon)
                    {
                        sumBaseProj += proj;
                        sumContrib += ch.ConfederacyReinforcementShare * ClampFinite(league.Cohesion, 0, 1) * proj;
                    }
                }
                if (sumContrib > Epsilon)
                    total += Math.Min(sumContrib, sumBaseProj * ch.ConfederacyMaxDefenseMultiplier);
            }

            // 2. Third-party Patron / Integrated Capital defense reinforcement (Contract C §4.3.1 & D §4.2.2)
            if (subPact.TryGetValue(defender.Id, out var pact) && pact.OverlordCamp != aggressor.Id
                && (pact.Kind == PactKind.PatronClient || pact.Kind == PactKind.HegemonicClient || pact.DirectlyIntegrated || pact.Kind == PactKind.DirectAnnexed)
                && campsById.TryGetValue(pact.OverlordCamp, out var patron) && patron.Population > 0)
            {
                patronCamp = patron.Id;
                if (!underAttack.Contains(patron.Id) && patron.FoodNeedsMetRatio >= 0.70)
                {
                    CorridorFlags(w, patron, defender, out int hexDist, out bool sameRiver, out bool sameSea);
                    if (hexDist <= WealthTributeRange(cfg, sameRiver, sameSea))
                    {
                        double proj = PolityWarfareSeam.ProjectDefense(w, patron, defender);
                        if (proj > Epsilon)
                        {
                            if (GovernanceEconomy.Enabled(w) && (pact.DirectlyIntegrated || pact.Kind == PactKind.DirectAnnexed))
                            {
                                double eta = etaByOverlord != null && etaByOverlord.TryGetValue(patron.Id, out double e)
                                    ? e : GovernanceEconomy.EnforcementEfficacy(w, patron);
                                patronDef = GovernanceEconomy.IntegratedDefenseShareFor(w, eta) * proj;
                            }
                            else
                            {
                                patronDef = ch.PatronDefenseShare * ClampFinite(pact.PatronCredibility, 0, 1) * proj;
                            }
                            total += patronDef;
                        }
                    }
                }
            }

            return total;
        }

        private static CoercionOutcome DecideCoercionResponse(WorldState w, Camp aggressor, Camp target,
            TributeForm form, double demandedShare, double dEff, double dOwn, double dAllies,
            TributeResponsePosture posture, Dictionary<int, int> voluntaryMoves, Dictionary<int, Camp> campsByTile,
            Dictionary<int, double> canalsByOp, double years, out int escapeTile, out bool voluntaryExit)
        {
            voluntaryExit = false;
            escapeTile = -1;

            // Already submitted voluntary Move away from aggressor -> Exit
            if (voluntaryMoves.TryGetValue(target.Id, out int mvTile)
                && w.Map.Distance(mvTile, aggressor.Tile) > w.Map.Distance(target.Tile, aggressor.Tile))
            {
                voluntaryExit = true;
                escapeTile = mvTile;
                return CoercionOutcome.TargetExited;
            }

            escapeTile = FindEscapeTile(w, target, aggressor, campsByTile);
            if (posture == TributeResponsePosture.Resist)
                return CoercionOutcome.Resisted;
            if (posture == TributeResponsePosture.Exit)
                return escapeTile >= 0 ? CoercionOutcome.TargetExited : CoercionOutcome.Resisted;
            if (posture == TributeResponsePosture.CallConfederacy && dAllies > Epsilon)
                return CoercionOutcome.Resisted;

            bool mealsThreatened = WouldTributeThreatenMeals(w, target, form, demandedShare, years);
            double submitPenalty = 0.0;
            if (posture == TributeResponsePosture.NegotiateUpToShare)
            {
                if (demandedShare <= target.NegotiateTributeCap + 1e-9 && !mealsThreatened)
                    return CoercionOutcome.Submitted;
                submitPenalty = 0.30;
            }

            // Observation-safe threat estimate T_att from target's dated contact intel or direct sight
            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            int milBand = 0, sizeBand = 0, copperBand = 0;
            if (w.Map.Distance(target.Tile, aggressor.Tile) <= cfg.VisionRadius)
            {
                milBand = WarfareEconomy.ComputeMilitaryBand(w, aggressor);
                sizeBand = WarfareEconomy.ComputeSizeBand(aggressor);
                copperBand = WarfareEconomy.ComputeCopperArmingBand(w, aggressor);
            }
            else
            {
                var contact = target.People?.Memory?.Find(aggressor.Id);
                if (contact != null)
                {
                    milBand = contact.MilitaryBand;
                    sizeBand = contact.SizeBand;
                    copperBand = contact.CopperArmingBand;
                }
            }
            int ownMilBand = WarfareEconomy.ComputeMilitaryBand(w, target);
            double bandPower = milBand <= 1 ? 18.0 : milBand == 2 ? 48.0 : milBand == 3 ? 110.0 : 240.0;
            if (sizeBand >= 4) bandPower *= 1.35;
            if (copperBand >= 2) bandPower *= 1.25;
            if (milBand > ownMilBand && dOwn > Epsilon)
                bandPower = Math.Max(bandPower, dOwn * (1.0 + 0.75 * (milBand - ownMilBand)));
            double tAtt = Math.Max(ch.MinCoercionProjectionPower, bandPower * WarfareEconomy.ProjectionFactor(cfg, dEff));

            double dTot = Math.Max(0.0, dOwn + dAllies);
            double pLose = (tAtt * tAtt) / (tAtt * tAtt + dTot * dTot + 1e-6);
            double kSunk = ComputeSunkCapitalShare(w, target, canalsByOp);
            double mB = PolityWarfareSeam.MartialEthos(w, target);
            double pB = ClampFinite(target.CivicStratification, -1, 1);

            double cResist = pLose * (0.40 + 0.45 * kSunk)
                + (1.0 - pLose) * 0.12 * (tAtt / (tAtt + dTot + 1e-6))
                - 0.10 * mB;
            double cSubmit = 1.35 * demandedShare
                + 0.08 * Math.Max(0.0, mB)
                + 0.06 * Math.Max(0.0, -pB)
                + (mealsThreatened ? 0.50 : 0.0)
                + submitPenalty;
            double cExit = escapeTile < 0
                ? double.PositiveInfinity
                : (0.10 + 0.55 * ClampFinite(target.LastCircumscription, 0, 1) + 0.50 * kSunk + (target.IsVillage ? 0.15 : 0.0));

            // Lowest cost wins; tie-break Resist < Submit < Exit (Contract §5.2)
            if (cResist <= cSubmit + 1e-12 && cResist <= cExit + 1e-12)
                return CoercionOutcome.Resisted;
            if (cSubmit <= cExit + 1e-12)
                return CoercionOutcome.Submitted;
            return CoercionOutcome.TargetExited;
        }

        private static bool WouldTributeThreatenMeals(WorldState w, Camp target, TributeForm form, double burdenShare, double years)
        {
            if (target == null || target.Population <= 0) return true;
            if (target.DeficitTurns > 0 || target.FoodNeedsMetRatio < 0.85) return true;
            if (form != TributeForm.StapleFood) return false;
            double annualNeed = target.Population * Math.Max(1.0, PhysicalDemography.FoodPerPersonYear(w.Config));
            double tributeFood = annualNeed * burdenShare * years;
            double mealFloor = annualNeed * years * 0.90;
            return target.Food + target.StepFoodIncome - tributeFood < mealFloor;
        }

        private static double SharedThreatSignal(WorldState w, Camp observer, Dictionary<int, Camp> campsById,
            Dictionary<int, Confederacy> campLeague)
        {
            var contacts = observer?.People?.Memory?.Contacts;
            if (contacts == null || contacts.Count == 0) return 0.0;
            var cfg = w.Config;
            int ownMil = WarfareEconomy.ComputeMilitaryBand(w, observer);
            campLeague.TryGetValue(observer.Id, out var myLeague);
            var corridors = TradeCorridorIndex.For(w);
            bool sailing = FishingEconomy.SailingEnabled(w, observer);

            for (int i = 0; i < contacts.Count; i++)
            {
                var k = contacts[i];
                if (k == null || k.Moved || k.Tile < 0 || k.Camp == observer.Id || k.Owner == observer.Player) continue;
                if (myLeague != null && myLeague.Members.BinarySearch(k.Camp) >= 0) continue;
                if (k.PredatorBand < 2 && k.MilitaryBand < ownMil + 1) continue;
                int dist = w.Map.Distance(observer.Tile, k.Tile);
                bool sameRiver = corridors != null && corridors.SameRiverBasin(observer.Tile, k.Tile);
                bool sameSea = sailing && corridors != null && corridors.SharesSeaComponent(observer.Tile, k.Tile);
                if (dist <= WealthTributeRange(cfg, sameRiver, sameSea))
                    return 1.0;
            }
            return 0.0;
        }

        private static bool HasExternalThreatContact(WorldState w, Camp observer, HashSet<int> leagueMemberSet)
        {
            var contacts = observer?.People?.Memory?.Contacts;
            if (contacts == null || contacts.Count == 0) return false;
            int ownMil = WarfareEconomy.ComputeMilitaryBand(w, observer);
            var corridors = TradeCorridorIndex.For(w);
            bool sailing = FishingEconomy.SailingEnabled(w, observer);
            for (int i = 0; i < contacts.Count; i++)
            {
                var k = contacts[i];
                if (k == null || k.Moved || k.Tile < 0 || k.Camp == observer.Id || k.Owner == observer.Player) continue;
                if (leagueMemberSet.Contains(k.Camp)) continue;
                if (k.PredatorBand < 2 && k.MilitaryBand < ownMil + 1) continue;
                int dist = w.Map.Distance(observer.Tile, k.Tile);
                bool sameRiver = corridors != null && corridors.SameRiverBasin(observer.Tile, k.Tile);
                bool sameSea = sailing && corridors != null && corridors.SharesSeaComponent(observer.Tile, k.Tile);
                if (dist <= WealthTributeRange(w.Config, sameRiver, sameSea))
                    return true;
            }
            return false;
        }

        private static bool EvaluateConfederacyAcceptance(WorldState w, Camp b, Camp a, double sharedThreatB,
            bool isMerge = false, bool joiningExisting = false, bool sharedCorridor = false, double leagueThreatHint = 0.0)
        {
            double pB = ClampFinite(b.CivicStratification, -1, 1);
            double mB = PolityWarfareSeam.MartialEthos(w, b);
            double defA = Math.Max(1.0, PolityWarfareSeam.LocalDefense(w, a));
            double defB = PolityWarfareSeam.LocalDefense(w, b);
            if (defB > 2.5 * defA && pB > 0.20) return false;

            double effThreat = Math.Max(sharedThreatB, leagueThreatHint);
            double kappa = Kinship.Affinity(a.People, b.People);
            double tau = BilateralTradeSignal(b, a);
            double phiCult = 0.20 * Math.Max(0.0, -pB)
                + 0.18 * Math.Max(0.0, -mB)
                + (pB < 0 && mB > 0 ? 0.22 : 0.0)
                - 0.35 * Math.Max(0.0, pB) * Math.Max(0.0, mB);
            double score = 0.45 * effThreat + 0.30 * kappa + 0.25 * tau + phiCult
                + (isMerge ? 0.25 : joiningExisting ? 0.15 : 0.0)
                + (sharedCorridor ? 0.10 : 0.0);
            return score >= 0.42;
        }

        private static bool EvaluatePatronageAcceptance(WorldState w, Camp patron, Camp client,
            bool responderIsClient, bool wealthPatronage, Dictionary<int, Camp> campsById,
            Dictionary<int, Confederacy> campLeague, bool inSmallLeague = false, bool sharedCorridor = false)
        {
            double defP = PolityWarfareSeam.LocalDefense(w, patron);
            double defC = Math.Max(1.0, PolityWarfareSeam.LocalDefense(w, client));
            double kappa = Kinship.Affinity(patron.People, client.People);
            double tau = 0.5 * (BilateralTradeSignal(patron, client) + BilateralTradeSignal(client, patron));

            if (responderIsClient)
            {
                if (defP < defC * 1.15) return false;
                if (ClampFinite(patron.PredatorReputation, 0, 1) >= 0.55) return false;
                double threat = SharedThreatSignal(w, client, campsById, campLeague);
                double cred = ClampFinite(patron.PatronReputation, 0, 1);
                double coop = PolityWarfareSeam.CooperativeTrust(patron);
                double powerProtection = 0.18 * Numbers.Clamp(Math.Log(defP / defC) / Math.Log(4.0), 0.0, 1.0);
                double score = 0.40 * threat + 0.25 * tau + 0.20 * kappa
                    + (wealthPatronage ? 0.20 : 0.0) + 0.15 * cred + 0.12 * (coop - 0.5)
                    + powerProtection + (sharedCorridor ? 0.08 : 0.0);
                return score >= (inSmallLeague ? 0.55 : 0.45);
            }
            else
            {
                if (defP < defC * 1.05) return false;
                double pPat = ClampFinite(patron.CivicStratification, -1, 1);
                double score = 0.35 + 0.25 * tau + 0.20 * kappa + 0.15 * Math.Max(0.0, pPat);
                return score >= 0.45;
            }
        }

        private static PolityTributeSchedule BuildTributeSchedule(WorldState w, Camp overlord, Camp sub,
            TributePact pact, double complianceFactor, bool famineWaived, bool fromNewSubmission, double years,
            Dictionary<CraftGood, CraftRecipe> recipes, Dictionary<int, int> ownedAnimals, Dictionary<int, int> transferableAnimals)
        {
            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            CorridorFlags(w, overlord, sub, out int hexDist, out bool sameRiver, out bool sameSea);
            double dEff = CorridorEffectiveDistance(hexDist, sameRiver, sameSea);
            double burden = ClampFinite(pact.AnnualBurdenShare, 0.02, 0.45) * ClampFinite(complianceFactor, 0, 1);

            var sched = new PolityTributeSchedule
            {
                PactId = pact.Id,
                OverlordCamp = overlord.Id,
                SubordinateCamp = sub.Id,
                Kind = pact.Kind,
                Form = pact.Form,
                AnnualBurdenShare = pact.AnnualBurdenShare,
                ComplianceFactor = complianceFactor,
                EffectiveDistance = dEff,
                RiverCorridor = sameRiver,
                SailingCorridor = sameSea,
                FamineWaived = famineWaived,
                FromNewSubmission = fromNewSubmission
            };

            switch (pact.Form)
            {
                case TributeForm.StapleFood:
                    if (!famineWaived)
                    {
                        double foodPerYr = Math.Max(1.0, PhysicalDemography.FoodPerPersonYear(cfg));
                        sched.StapleFoodTarget = sub.Population * foodPerYr * burden * years;
                    }
                    break;

                case TributeForm.CorveeLabor:
                    {
                        double share = Math.Min(ch.MaxCorveeWorkforceShare, burden * 0.5);
                        int maxSpare = Math.Max(0, sub.Population - Math.Max(cfg.MinimumCamp, (int)Math.Ceiling(sub.Population * 0.50)));
                        int workers = Math.Min(maxSpare, (int)Math.Floor(sub.Population * share));
                        if (workers <= 0 && maxSpare > 0 && burden > 0.02) workers = 1;
                        double eff = Math.Max(0.25, 1.0 - ch.CorveeDistanceEfficiencyLoss * dEff);
                        sched.CorveeWorkers = workers;
                        sched.CorveeEfficiency = eff;
                        sched.CorveeBuilderYears = workers * years * eff;
                    }
                    break;

                case TributeForm.PortableWealth:
                    {
                        double targetVal = sub.Population * 0.35 * burden * years;
                        sched.PortableWealthTargetValue = targetVal;
                        double remVal = targetVal;
                        double[] stock = null;
                        double[] made = null;

                        // Priority 1: Opening stock waterfall (CopperIngots -> Cloth -> AnimalFabric -> CopperTools -> Pots)
                        for (int g = 0; g < PortableWealthGoods.Length && remVal > 1e-6; g++)
                        {
                            var good = PortableWealthGoods[g];
                            double held = GetPortableStock(sub, good);
                            double domKeep = DomesticKeepFloor(w, sub, good, years);
                            double spare = Math.Max(0, held - domKeep);
                            if (!(spare > 1e-6)) continue;
                            double unitVal = PortableGoodLaborValue(cfg, good, recipes);
                            double takeUnits = Math.Min(spare, remVal / unitVal);
                            if (takeUnits > 1e-6)
                            {
                                stock ??= new double[CraftGoodCount];
                                stock[(int)good] = takeUnits;
                                remVal = Math.Max(0, remVal - takeUnits * unitVal);
                            }
                        }

                        // Priority 2: Made-to-order TributeExports on goods sub can make (first eligible good in waterfall)
                        if (remVal > 1e-6)
                        {
                            for (int g = 0; g < PortableWealthGoods.Length && remVal > 1e-6; g++)
                            {
                                var good = PortableWealthGoods[g];
                                if (!CanMakePortableGood(w, sub, good)) continue;
                                double unitVal = PortableGoodLaborValue(cfg, good, recipes);
                                double wantUnits = remVal / unitVal;
                                // Cap made-to-order claim to realistic workforce output so camp doesn't lock up
                                double maxWorkYears = Math.Max(1.0, sub.Population * 0.25 * years);
                                double capUnits = maxWorkYears / Math.Max(0.15, unitVal);
                                double orderUnits = Math.Min(wantUnits, capUnits);
                                if (orderUnits > 1e-6)
                                {
                                    made ??= new double[CraftGoodCount];
                                    made[(int)good] = orderUnits;
                                    remVal = Math.Max(0, remVal - orderUnits * unitVal);
                                }
                            }
                        }

                        sched.StockGoods = stock;
                        sched.MadeGoods = made;
                    }
                    break;

                case TributeForm.Livestock:
                    {
                        ownedAnimals.TryGetValue(sub.Id, out int totalAnimals);
                        transferableAnimals.TryGetValue(sub.Id, out int safeAnimals);
                        if (safeAnimals > 0 && burden > 0)
                        {
                            double frac = Math.Min(0.35, burden * 0.05 * years);
                            int want = Math.Max(1, (int)Math.Floor(totalAnimals * frac));
                            sched.LivestockTarget = Math.Min(safeAnimals, want);
                        }
                    }
                    break;

                case TributeForm.Captives:
                    {
                        int fromCap = 0;
                        if (sub.Captives > 0 && burden > 0)
                        {
                            double frac = Math.Min(0.50, burden * 0.10 * years);
                            fromCap = Math.Min(sub.Captives, Math.Max(1, (int)Math.Ceiling(sub.Captives * frac)));
                        }
                        int fromFree = 0;
                        if (fromCap == 0 && pact.AnnualBurdenShare >= ch.TributeTierStandard - 1e-9 && ch.MaxCaptiveTributeResidentShare > 0)
                        {
                            int freePop = WarfareEconomy.FreePopulation(sub);
                            int maxFree = (int)Math.Floor(freePop * Math.Min(ch.MaxCaptiveTributeResidentShare, burden * 0.015 * years));
                            int spare = Math.Max(0, freePop - cfg.MinimumCamp);
                            fromFree = Math.Min(maxFree, spare);
                        }
                        sched.CaptiveTarget = fromCap + fromFree;
                    }
                    break;
            }

            return sched;
        }

        private static double DomesticKeepFloor(WorldState w, Camp sub, CraftGood good, double years)
        {
            switch (good)
            {
                case CraftGood.CopperSmelting:
                    return 0.5 * CopperEconomy.TargetCopperTools(w, sub, years) * w.Config.Chalcolithic.IngotsPerCopperTool;
                case CraftGood.CopperTools:
                    return 0.75 * CopperEconomy.TargetCopperTools(w, sub, years);
                case CraftGood.Cloth:
                case CraftGood.AnimalFabric:
                    return sub.Population * 0.25;
                case CraftGood.Pots:
                    return sub.Population * 0.15;
                default:
                    return 0;
            }
        }

        private static void ApplyScheduleToPlan(PolityPlan plan, PolityTributeSchedule sched, double years)
        {
            var subObl = GetOrCreateObligation(plan, sched.SubordinateCamp);
            subObl.OverlordCamp = sched.OverlordCamp;
            subObl.PactId = sched.PactId;
            subObl.PactKind = sched.Kind;
            subObl.Form = sched.Form;
            subObl.ComplianceFactor = sched.ComplianceFactor;
            subObl.AnnualBurdenShare = sched.AnnualBurdenShare;
            subObl.FamineWaived = sched.FamineWaived;
            subObl.FromNewSubmission = sched.FromNewSubmission;
            subObl.StapleFoodTarget += sched.StapleFoodTarget;
            subObl.CorveeWorkersRequested += sched.CorveeWorkers;
            subObl.CorveeEfficiency = sched.CorveeEfficiency;
            subObl.CorveeDeliveredBuilderYears += sched.CorveeBuilderYears;
            subObl.PortableWealthTargetValue += sched.PortableWealthTargetValue;
            subObl.LivestockTargetAnimals += sched.LivestockTarget;
            subObl.CaptiveTargetCount += sched.CaptiveTarget;

            if (sched.CorveeBuilderYears > Epsilon)
                GetOrCreateObligation(plan, sched.OverlordCamp).ReceivedCorveeBuilderYears += sched.CorveeBuilderYears;

            if (sched.StockGoods != null)
            {
                if (!plan.TributeStockEscrow.TryGetValue(sched.SubordinateCamp, out var arr))
                    plan.TributeStockEscrow[sched.SubordinateCamp] = arr = new double[CraftGoodCount];
                for (int i = 0; i < sched.StockGoods.Length; i++)
                    arr[i] += sched.StockGoods[i];
            }
            if (sched.MadeGoods != null)
            {
                if (!plan.TributeExports.TryGetValue(sched.SubordinateCamp, out var arr))
                    plan.TributeExports[sched.SubordinateCamp] = arr = new double[CraftGoodCount];
                for (int i = 0; i < sched.MadeGoods.Length; i++)
                    arr[i] += sched.MadeGoods[i];
            }
        }

        private static PolityTurnObligation GetOrCreateObligation(PolityPlan plan, int campId)
        {
            if (!plan.Obligations.TryGetValue(campId, out var obl))
                plan.Obligations[campId] = obl = new PolityTurnObligation();
            return obl;
        }

        private static void AddDelta(Dictionary<int, double> map, int campId, double delta)
            => map[campId] = (map.TryGetValue(campId, out double prior) ? prior : 0.0) + delta;

        private static double TransferTypedFood(Camp from, Camp to, double amount)
        {
            if (from == null || to == null || !(amount > Epsilon)) return 0.0;
            double total = Math.Max(0, from.Food);
            if (!(total > Epsilon)) return 0.0;
            double actual = Math.Min(amount, total);
            double frac = Numbers.Clamp(actual / total, 0.0, 1.0);
            double dp = Math.Max(0, from.PlantFood) * frac;
            double da = Math.Max(0, from.AnimalFood) * frac;
            double dq = Math.Max(0, from.AquaticFood) * frac;
            from.PlantFood = Math.Max(0, from.PlantFood - dp);
            from.AnimalFood = Math.Max(0, from.AnimalFood - da);
            from.AquaticFood = Math.Max(0, from.AquaticFood - dq);
            to.PlantFood += dp;
            to.AnimalFood += da;
            to.AquaticFood += dq;
            return dp + da + dq;
        }

        private static double LimitByGoodsStorage(Camp receiver, CraftGood good, double want)
        {
            if (!(want > Epsilon) || receiver?.GoodsStorage == null) return Math.Max(0, want);
            if (GoodsStorage.Index(good) < 0) return want;
            return Math.Max(0, receiver.GoodsStorage.Limit(receiver, good, want));
        }

        private static void RefundEscrow(Camp sub, PolityScheduleEscrow escrow)
        {
            if (sub?.Inventory == null || escrow?.HeldGoods == null) return;
            for (int g = 0; g < PortableWealthGoods.Length; g++)
            {
                var good = PortableWealthGoods[g];
                int idx = (int)good;
                if (idx < escrow.HeldGoods.Length && escrow.HeldGoods[idx] > Epsilon)
                {
                    SetPortableStock(sub, good, GetPortableStock(sub, good) + escrow.HeldGoods[idx]);
                    escrow.HeldGoods[idx] = 0;
                }
            }
        }

        private static bool HasPendingOffer(Dictionary<long, List<PolityOffer>> offers, int fromCamp, int toCamp, PolityOfferKind kind)
        {
            if (!offers.TryGetValue(PolityPlan.DirectedPairKey(fromCamp, toCamp), out var list))
                return false;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Kind == kind) return true;
            return false;
        }

        private static void AddProposalCooldown(PolityPlan plan, HashSet<long> cooldownPairs, int campA, int campB, double endDays)
        {
            long pairKey = PolityPlan.PairKey(campA, campB);
            cooldownPairs.Add(pairKey);
            plan.GraphMutations.Add(new PolityGraphMutation
            {
                Kind = PolityMutationKind.TruceAdd,
                CampA = Math.Min(campA, campB),
                CampB = Math.Max(campA, campB),
                EndDays = endDays,
                Reason = "ProposalCooldown"
            });
        }

        private static void UpsertTruce(PolityGraph graph, int campA, int campB, double endDays, string reason)
        {
            if (graph == null || campA == campB) return;
            int lo = Math.Min(campA, campB);
            int hi = Math.Max(campA, campB);
            string tag = reason ?? "Truce";
            for (int i = 0; i < graph.Truces.Count; i++)
            {
                var t = graph.Truces[i];
                if (t != null && t.CampA == lo && t.CampB == hi && string.Equals(t.Reason, tag, StringComparison.Ordinal))
                {
                    if (endDays > t.EndDays) t.EndDays = endDays;
                    return;
                }
            }
            graph.Truces.Add(new DiplomaticTruce { CampA = lo, CampB = hi, EndDays = endDays, Reason = tag });
        }

        private static void AddOffer(PolityGraph graph, int fromCamp, int toCamp, PolityOfferKind kind, bool flag,
            int turn, double expiresDays, int maxIncoming)
        {
            if (graph == null || fromCamp == toCamp) return;
            graph.Offers.RemoveAll(o => o != null && o.FromCamp == fromCamp && o.ToCamp == toCamp && o.Kind == kind);
            int existing = 0;
            for (int i = 0; i < graph.Offers.Count; i++)
                if (graph.Offers[i] != null && graph.Offers[i].ToCamp == toCamp) existing++;
            if (existing >= maxIncoming) return;
            graph.Offers.Add(new PolityOffer
            {
                FromCamp = fromCamp,
                ToCamp = toCamp,
                Kind = kind,
                Flag = flag,
                CreatedTurn = turn,
                ExpiresDays = expiresDays
            });
        }

        private static void DetachFromConfederacy(PolityGraph graph, int campId)
        {
            if (graph?.Confederacies == null) return;
            for (int i = graph.Confederacies.Count - 1; i >= 0; i--)
            {
                var l = graph.Confederacies[i];
                if (l == null || !l.Members.Remove(campId)) continue;
                if (l.Members.Count < 2) graph.Confederacies.RemoveAt(i);
                else if (l.AnchorCamp == campId) l.AnchorCamp = l.Members[0];
            }
        }

        private static void ReleaseAllSubordinates(PolityGraph graph, int overlordCampId)
        {
            graph?.Pacts?.RemoveAll(p => p != null && p.OverlordCamp == overlordCampId);
        }

        private static void EnforceSingleTierAndCleanup(WorldState w, PolityGraph graph, Dictionary<int, Camp> campsById)
        {
            // Remove pacts with dead endpoints
            graph.Pacts.RemoveAll(p => p == null
                || !campsById.TryGetValue(p.OverlordCamp, out var ov) || ov.Population <= 0
                || !campsById.TryGetValue(p.SubordinateCamp, out var sb) || sb.Population <= 0);

            // Enforce single-tier vertical invariant: no OverlordCamp may also be a SubordinateCamp
            var subs = new HashSet<int>();
            for (int i = 0; i < graph.Pacts.Count; i++) subs.Add(graph.Pacts[i].SubordinateCamp);
            graph.Pacts.RemoveAll(p => subs.Contains(p.OverlordCamp));

            // Rebuild sub set & remove any subordinate from Confederacies
            subs.Clear();
            for (int i = 0; i < graph.Pacts.Count; i++) subs.Add(graph.Pacts[i].SubordinateCamp);
            for (int i = graph.Confederacies.Count - 1; i >= 0; i--)
            {
                var l = graph.Confederacies[i];
                if (l == null) { graph.Confederacies.RemoveAt(i); continue; }
                l.Members.RemoveAll(m => !campsById.TryGetValue(m, out var mc) || mc.Population <= 0 || subs.Contains(m));
                l.Members.Sort();
                if (l.Members.Count < 2) { graph.Confederacies.RemoveAt(i); continue; }
                if (!l.Members.Contains(l.AnchorCamp)) l.AnchorCamp = l.Members[0];
                if (l.LeadingMemberCamp != -1 && !l.Members.Contains(l.LeadingMemberCamp)) l.LeadingMemberCamp = -1;
            }

            // Prune expired truces and expired/invalid offers
            graph.Truces.RemoveAll(t => t == null || t.EndDays <= w.Days + 1e-9);
            graph.Offers.RemoveAll(o => o == null || o.ExpiresDays <= w.Days + 1e-9
                || !campsById.TryGetValue(o.FromCamp, out var fc) || fc.Population <= 0
                || !campsById.TryGetValue(o.ToCamp, out var tc) || tc.Population <= 0);

            // Canonical ordering
            graph.Confederacies.Sort((a, b) => a.Id.CompareTo(b.Id));
            graph.Pacts.Sort((a, b) => a.Id.CompareTo(b.Id));
            graph.Truces.Sort((a, b) =>
            {
                int cmp = a.CampA.CompareTo(b.CampA);
                if (cmp != 0) return cmp;
                cmp = a.CampB.CompareTo(b.CampB);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.Reason, b.Reason);
            });
            graph.Offers.Sort((a, b) =>
            {
                int cmp = a.ToCamp.CompareTo(b.ToCamp);
                if (cmp != 0) return cmp;
                cmp = a.FromCamp.CompareTo(b.FromCamp);
                return cmp != 0 ? cmp : ((int)a.Kind).CompareTo((int)b.Kind);
            });
        }

        private static void RecomputeAllCampStamps(PolityPlan plan, List<Camp> aliveCamps)
        {
            for (int i = 0; i < aliveCamps.Count; i++)
            {
                int id = aliveCamps[i].Id;
                if (plan.Changes(id))
                    plan.CampStamps[id] = ComputeCampStamp(plan, id);
            }
        }

        private static ulong ComputeCampStamp(PolityPlan plan, int campId)
        {
            unchecked
            {
                ulong h = 14695981039346656037UL;
                void Mix(ulong v) { h ^= v; h *= 1099511628211UL; }
                void MixDouble(double v) => Mix((ulong)BitConverter.DoubleToInt64Bits(Math.Abs(v) < 1e-12 ? 0.0 : v));

                if (plan.Obligations.TryGetValue(campId, out var obl) && obl != null)
                {
                    Mix((ulong)(uint)obl.OverlordCamp);
                    Mix((ulong)(uint)obl.PactId);
                    Mix((ulong)(uint)obl.Form);
                    MixDouble(obl.StapleFoodTarget);
                    MixDouble(obl.CorveeWorkersRequested);
                    MixDouble(obl.ReceivedCorveeBuilderYears);
                    MixDouble(obl.PortableWealthTargetValue);
                    Mix((ulong)(uint)obl.LivestockTargetAnimals);
                    Mix((ulong)(uint)obl.CaptiveTargetCount);
                    Mix((ulong)(uint)obl.ActiveDirectiveKind);
                    MixDouble(obl.EnforcementEfficacy);
                    Mix((ulong)(uint)obl.DesiredPoliticalStewards);
                    Mix(obl.DirectlyIntegrated ? 1UL : 0UL);
                    MixDouble(obl.OverextensionRatio);
                    Mix((ulong)(uint)obl.ShockPostureApplied);
                    if (obl.DirectiveSpec.IsActive)
                    {
                        Mix((ulong)(uint)obl.DirectiveSpec.Directive);
                        MixDouble(obl.DirectiveSpec.EnforcementEfficacy);
                        MixDouble(obl.DirectiveSpec.FortifyPriorityMultiplier);
                        MixDouble(obl.DirectiveSpec.FortifyContinuityGapShare);
                        MixDouble(obl.DirectiveSpec.ExportPriorityMultiplier);
                        MixDouble(obl.DirectiveSpec.LevyRetinueTargetFraction);
                        MixDouble(obl.DirectiveSpec.DevelopmentThrottleFactor);
                    }
                }
                if (plan.SubordinateDirectives.TryGetValue(campId, out var subDir) && subDir.IsActive)
                {
                    Mix(0xD1ECUL);
                    Mix((ulong)(uint)subDir.Directive);
                    MixDouble(subDir.EnforcementEfficacy);
                }
                if (plan.TributeExports.TryGetValue(campId, out var exp) && exp != null)
                    for (int i = 0; i < exp.Length; i++) if (exp[i] > 0) { Mix((ulong)i); MixDouble(exp[i]); }
                if (plan.TributeStockEscrow.TryGetValue(campId, out var esc) && esc != null)
                    for (int i = 0; i < esc.Length; i++) if (esc[i] > 0) { Mix((ulong)(i + 1000)); MixDouble(esc[i]); }
                if (plan.OpeningFoodDelta.TryGetValue(campId, out double fd)) MixDouble(fd);
                if (plan.OpeningIngotDelta.TryGetValue(campId, out double id)) MixDouble(id);
                if (plan.BlockedExitCamps.Contains(campId)) Mix(0xBEEFUL);
                return h;
            }
        }

        private static void AppendReport(TurnRecord record, PolityReport report)
        {
            if (record == null || report == null) return;
            record.PolityReports ??= new List<PolityReport>();
            record.PolityReports.Add(report);
        }

        private static double ClampFinite(double v, double lo, double hi)
            => double.IsNaN(v) ? 0.0 : (double.IsInfinity(v) ? (v > 0 ? hi : lo) : Numbers.Clamp(v, lo, hi));

        private static double NonNegativeFinite(double v)
            => double.IsNaN(v) || v <= 0 ? 0.0 : (double.IsInfinity(v) ? double.MaxValue : v);

        private static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        private static bool FiniteInRange(double v, double lo, double hi)
            => Finite(v) && v >= lo && v <= hi;

        private static bool FiniteNonNegative(double v)
            => Finite(v) && v >= 0.0;
    }
}
