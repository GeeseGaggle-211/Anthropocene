using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    // One immutable-position index per planning phase; discard at the movement barrier.
    // Contains authoritative references internally, and is never exposed to a policy.
    public sealed class PlanningIndex
    {
        private readonly WorldState world;
        internal WorldState World => world;
        private readonly Dictionary<int, Camp[]> campsByPlayer, campsByTile;
        private readonly Dictionary<int, Hunter[]> huntersByPlayer, huntersByTile, huntersByCamp;
        private readonly Dictionary<int, Herd[]> herdsByTile, herdsByCamp;
        private readonly Dictionary<int, Transfer[]> extractionByEntity;
        private readonly Dictionary<int, SubsistenceClaim[]> subsistenceByTile;
        private readonly Dictionary<int, SubsistenceReceipt[]> subsistenceByCamp;
        private readonly Dictionary<int, ManagedHerdReport[]> managedReportsByCamp;
        private readonly Dictionary<int,PastureAgreement[]> pastureAgreements;
        private readonly Dictionary<int,PastureReport[]> pastureReports;
        private readonly Dictionary<int,LivestockReceipt[]> livestockReceipts;
        private readonly Dictionary<int,TractionReceipt[]> tractionReceipts;
        private readonly Dictionary<int,LivestockSavingsReceipt[]> livestockSavings;
        private readonly Dictionary<int, ExpeditionReport[]> expeditionReports;
        private readonly Dictionary<int, TradeRecord[]> ownTradesByCamp;
        private readonly Dictionary<int, RaidReport[]> ownRaidsByCamp;
        private readonly Dictionary<int, PolityReport[]> ownPolityReportsByCamp;
        private readonly Dictionary<int, Confederacy> confederacyByCamp;
        private readonly Dictionary<int, TributePact> overlordPactByCamp;
        private readonly Dictionary<int, TributePact[]> subordinatesByCamp;
        private readonly Dictionary<int, PolityOffer[]> incomingPolityOffersByCamp;
        private readonly Dictionary<int, int[]> activeTrucesByCamp;
        private readonly Dictionary<int, PolityCapitalState> capitalStateByCamp;
        internal readonly HashSet<long> ActiveTrucePairs;
        internal readonly HashSet<long> ProposalCooldownPairs;
        private readonly ConcurrentDictionary<int, EcologyView> ecology = new ConcurrentDictionary<int, EcologyView>();
        private readonly ConcurrentDictionary<int, HashSet<int>> visibility = new ConcurrentDictionary<int, HashSet<int>>();
        private readonly ConcurrentDictionary<int, ColonySiteTarget[]> colonyTargetsByCamp = new ConcurrentDictionary<int, ColonySiteTarget[]>();
        private bool[] spacingBlocked;
        internal bool[] SpacingBlockedTiles() => spacingBlocked ?? (spacingBlocked = Colonization.BuildSpacingBlockedGrid(world));
        internal ColonySiteTarget[] ColonyTargetsFor(Camp c)
        {
            if (c == null) return Array.Empty<ColonySiteTarget>();
            if (colonyTargetsByCamp.TryGetValue(c.Id, out var cached)) return cached;
            Colonization.ComputeObservationTargets(world, c, this, Camps, confederacyByCamp, overlordPactByCamp, SubordinatesOf(c.Id), out cached);
            return colonyTargetsByCamp.GetOrAdd(c.Id, cached);
        }
        internal readonly Dictionary<int, Camp> Camps;
        private readonly Dictionary<int, Society> societiesById;
        private readonly Dictionary<int, Society[]> daughtersByParent;
        public PlanningIndex(WorldState w)
        {
            livestockReceipts=(w.History.LastOrDefault()?.Livestock??new List<LivestockReceipt>()).SelectMany(r=>new[]{(Camp:r.Seller,Report:r),(Camp:r.Buyer,Report:r)}).GroupBy(x=>x.Camp).ToDictionary(g=>g.Key,g=>g.Select(x=>x.Report).ToArray());
            livestockSavings=(w.History.LastOrDefault()?.LivestockSavings??new List<LivestockSavingsReceipt>()).GroupBy(r=>r.Camp).ToDictionary(g=>g.Key,g=>g.ToArray());
            tractionReceipts=(w.History.LastOrDefault()?.Traction??new List<TractionReceipt>()).GroupBy(r=>r.Camp).ToDictionary(g=>g.Key,g=>g.ToArray());
            expeditionReports = (w.History.LastOrDefault()?.ExpeditionReports ?? new List<ExpeditionReport>()).GroupBy(r => r.Camp).ToDictionary(g => g.Key, g => g.ToArray());
            ownTradesByCamp = (w.History.LastOrDefault()?.Trades ?? new List<TradeRecord>())
                .Where(t => t != null)
                .SelectMany(t => t.Requester == t.Responder
                    ? new[] { (Camp: t.Requester, Record: t) }
                    : new[] { (Camp: t.Requester, Record: t), (Camp: t.Responder, Record: t) })
                .GroupBy(x => x.Camp)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Record).ToArray());
            var lastRaids = w.History.LastOrDefault()?.Raids;
            ownRaidsByCamp = lastRaids == null || lastRaids.Count == 0
                ? new Dictionary<int, RaidReport[]>()
                : lastRaids.Where(r => r != null)
                    .SelectMany(r => r.Attacker == r.Defender
                        ? new[] { (Camp: r.Attacker, Report: r) }
                        : new[] { (Camp: r.Attacker, Report: r), (Camp: r.Defender, Report: r) })
                    .GroupBy(x => x.Camp)
                    .ToDictionary(g => g.Key, g => g.Select(x => x.Report).ToArray());
            ActiveTrucePairs = new HashSet<long>();
            ProposalCooldownPairs = new HashSet<long>();
            if (PolityEconomy.Enabled(w))
            {
                var lastPolityReports = w.History.LastOrDefault()?.PolityReports;
                ownPolityReportsByCamp = lastPolityReports == null || lastPolityReports.Count == 0
                    ? new Dictionary<int, PolityReport[]>()
                    : lastPolityReports.Where(r => r != null)
                        .SelectMany(r => r.TargetCamp >= 0 && r.TargetCamp != r.ActorCamp
                            ? new[] { (Camp: r.ActorCamp, Report: r), (Camp: r.TargetCamp, Report: r) }
                            : new[] { (Camp: r.ActorCamp, Report: r) })
                        .GroupBy(x => x.Camp)
                        .ToDictionary(g => g.Key, g => g.Select(x => x.Report).ToArray());
                confederacyByCamp = new Dictionary<int, Confederacy>();
                if (w.Polities?.Confederacies != null)
                {
                    for (int i = 0; i < w.Polities.Confederacies.Count; i++)
                    {
                        var league = w.Polities.Confederacies[i];
                        if (league?.Members == null) continue;
                        for (int j = 0; j < league.Members.Count; j++)
                            confederacyByCamp[league.Members[j]] = league;
                    }
                }
                overlordPactByCamp = new Dictionary<int, TributePact>();
                var subLists = new Dictionary<int, List<TributePact>>();
                if (w.Polities?.Pacts != null)
                {
                    for (int i = 0; i < w.Polities.Pacts.Count; i++)
                    {
                        var pact = w.Polities.Pacts[i];
                        if (pact == null) continue;
                        overlordPactByCamp[pact.SubordinateCamp] = pact;
                        if (!subLists.TryGetValue(pact.OverlordCamp, out var list))
                            subLists[pact.OverlordCamp] = list = new List<TributePact>(4);
                        list.Add(pact);
                    }
                }
                subordinatesByCamp = new Dictionary<int, TributePact[]>(subLists.Count);
                foreach (var pair in subLists)
                {
                    pair.Value.Sort((a, b) => a.SubordinateCamp.CompareTo(b.SubordinateCamp));
                    subordinatesByCamp[pair.Key] = pair.Value.ToArray();
                }
                incomingPolityOffersByCamp = w.Polities?.Offers == null || w.Polities.Offers.Count == 0
                    ? new Dictionary<int, PolityOffer[]>()
                    : w.Polities.Offers.Where(o => o != null && o.ExpiresDays > w.Days + 1e-9)
                        .GroupBy(o => o.ToCamp)
                        .ToDictionary(g => g.Key, g => g.OrderBy(o => o.FromCamp).ThenBy(o => (int)o.Kind).ToArray());
                var truceLists = new Dictionary<int, List<int>>();
                if (w.Polities?.Truces != null)
                {
                    for (int i = 0; i < w.Polities.Truces.Count; i++)
                    {
                        var t = w.Polities.Truces[i];
                        if (t == null || !(t.EndDays > w.Days + 1e-9)) continue;
                        long pairKey = PolityPlan.PairKey(t.CampA, t.CampB);
                        if (string.Equals(t.Reason, "ProposalCooldown", StringComparison.Ordinal))
                        {
                            ProposalCooldownPairs.Add(pairKey);
                            continue;
                        }
                        ActiveTrucePairs.Add(pairKey);
                        if (!truceLists.TryGetValue(t.CampA, out var la)) truceLists[t.CampA] = la = new List<int>(4);
                        if (!la.Contains(t.CampB)) la.Add(t.CampB);
                        if (!truceLists.TryGetValue(t.CampB, out var lb)) truceLists[t.CampB] = lb = new List<int>(4);
                        if (!lb.Contains(t.CampA)) lb.Add(t.CampA);
                    }
                }
                activeTrucesByCamp = new Dictionary<int, int[]>(truceLists.Count);
                foreach (var pair in truceLists)
                {
                    pair.Value.Sort();
                    activeTrucesByCamp[pair.Key] = pair.Value.ToArray();
                }
                if (GovernanceEconomy.Enabled(w) && w.Polities?.CapitalStates != null && w.Polities.CapitalStates.Count > 0)
                {
                    capitalStateByCamp = new Dictionary<int, PolityCapitalState>(w.Polities.CapitalStates.Count);
                    for (int i = 0; i < w.Polities.CapitalStates.Count; i++)
                    {
                        var st = w.Polities.CapitalStates[i];
                        if (st != null) capitalStateByCamp[st.Camp] = st;
                    }
                }
            }
            else
            {
                ownPolityReportsByCamp = new Dictionary<int, PolityReport[]>();
                confederacyByCamp = new Dictionary<int, Confederacy>();
                overlordPactByCamp = new Dictionary<int, TributePact>();
                subordinatesByCamp = new Dictionary<int, TributePact[]>();
                incomingPolityOffersByCamp = new Dictionary<int, PolityOffer[]>();
                activeTrucesByCamp = new Dictionary<int, int[]>();
            }
            world = w; Camps = w.Camps.ToDictionary(c => c.Id);
            pastureAgreements=(w.PastureAgreements??new List<PastureAgreement>()).SelectMany(a=>new[]{(Camp:a.Host,Agreement:a),(Camp:a.Visitor,Agreement:a)}).GroupBy(x=>x.Camp).ToDictionary(g=>g.Key,g=>g.Select(x=>x.Agreement).ToArray());
            pastureReports=(w.History.LastOrDefault()?.Pastures??new List<PastureReport>()).SelectMany(r=>new[]{(Camp:r.Host,Report:r),(Camp:r.Camp,Report:r)}).GroupBy(x=>x.Camp).ToDictionary(g=>g.Key,g=>g.Select(x=>x.Report).ToArray());
            managedReportsByCamp = (w.History.LastOrDefault()?.ManagedHerds ?? new List<ManagedHerdReport>()).GroupBy(r => r.Camp).ToDictionary(g => g.Key, g => g.ToArray());
            subsistenceByTile = (w.SubsistenceClaims ?? new List<SubsistenceClaim>()).GroupBy(c => c.Tile).ToDictionary(g => g.Key, g => g.ToArray());
            subsistenceByCamp = (w.History.LastOrDefault()?.SubsistenceReceipts ?? new List<SubsistenceReceipt>())
                .SelectMany(r => (r.Detected && r.Claimant >= 0 && r.Claimant != r.Visitor ? new[] { r.Visitor, r.Claimant } : new[] { r.Visitor })
                    .Select(c => (Camp: c, Receipt: r))).GroupBy(x => x.Camp).ToDictionary(g => g.Key, g => g.Select(x => x.Receipt).ToArray());
            societiesById = w.Societies.ToDictionary(s => s.Id);
            daughtersByParent = w.Societies.Where(s => s.ParentSociety > 0).GroupBy(s => s.ParentSociety).ToDictionary(g => g.Key, g => g.OrderBy(s => s.Id).ToArray());
            project = n => LazyEcology.ProjectEcology(world, n, world.Days);
            campsByPlayer = w.Camps.GroupBy(c => c.Player).ToDictionary(g => g.Key, g => g.OrderBy(c => c.Id).ToArray());
            campsByTile = w.Camps.GroupBy(c => c.Tile).ToDictionary(g => g.Key, g => g.OrderBy(c => c.Id).ToArray());
            huntersByPlayer = w.Hunters.GroupBy(h => h.Player).ToDictionary(g => g.Key, g => g.OrderBy(h => h.Id).ToArray());
            huntersByTile = w.Hunters.GroupBy(h => h.Tile).ToDictionary(g => g.Key, g => g.OrderBy(h => h.Id).ToArray());
            huntersByCamp = w.Hunters.GroupBy(h => h.SourceCamp).ToDictionary(g => g.Key, g => g.OrderBy(h => h.Id).ToArray());
            herdsByTile = w.Herds.GroupBy(h => h.Tile).ToDictionary(g => g.Key, g => g.OrderBy(h => h.Id).ToArray());
            herdsByCamp = w.Herds.Where(h => h.DomesticCamp >= 0).GroupBy(h => h.DomesticCamp)
                .ToDictionary(g => g.Key, g => g.OrderBy(h => h.Id).ToArray());
            extractionByEntity = (w.History.LastOrDefault()?.Transfers ?? new List<Transfer>()).GroupBy(t => t.Entity).ToDictionary(g => g.Key, g => g.ToArray());
        }
        private static T[] At<T>(Dictionary<int, T[]> map, int id) => map.TryGetValue(id, out var result) ? result : Array.Empty<T>();
        internal IEnumerable<SubsistenceClaim> VisibleSubsistenceClaims(IEnumerable<int> tiles)
            => tiles.OrderBy(t => t).SelectMany(t => At(subsistenceByTile, t));
        internal IEnumerable<SubsistenceReceipt> OwnSubsistenceReceipts(int player)
            => OwnCamps(player).SelectMany(c => At(subsistenceByCamp, c.Id)).Distinct();
        internal PastureAgreement[] PastureAgreements(int camp)=>At(pastureAgreements,camp);
        internal LivestockReceipt[] LivestockReceipts(int camp)=>At(livestockReceipts,camp);
        internal LivestockSavingsReceipt[] LivestockSavings(int camp)=>At(livestockSavings,camp);
        internal TractionReceipt[] TractionReceipts(int camp)=>At(tractionReceipts,camp);
        internal PastureReport[] PastureReports(int camp)=>At(pastureReports,camp);
        internal ExpeditionReport[] ExpeditionReports(int camp) => At(expeditionReports, camp);
        internal TradeRecord[] OwnTrades(int camp) => At(ownTradesByCamp, camp);
        internal RaidReport[] OwnRaids(int camp) => At(ownRaidsByCamp, camp);
        internal PolityReport[] OwnPolityReports(int camp) => At(ownPolityReportsByCamp, camp);
        internal Confederacy ConfederacyOf(int camp) => confederacyByCamp.TryGetValue(camp, out var l) ? l : null;
        internal TributePact OverlordPactOf(int camp) => overlordPactByCamp.TryGetValue(camp, out var p) ? p : null;
        internal IReadOnlyDictionary<int, Confederacy> ConfederacyByCamp => confederacyByCamp;
        internal IReadOnlyDictionary<int, TributePact> OverlordPactByCamp => overlordPactByCamp;
        internal TributePact[] SubordinatesOf(int camp) => At(subordinatesByCamp, camp);
        internal PolityOffer[] IncomingPolityOffers(int camp) => At(incomingPolityOffersByCamp, camp);
        internal int[] ActiveTruceCamps(int camp) => At(activeTrucesByCamp, camp);
        internal PolityCapitalState CapitalStateOf(int camp) => capitalStateByCamp != null && capitalStateByCamp.TryGetValue(camp, out var st) ? st : null;
        internal ManagedHerdReport[] ManagedReports(int camp) => At(managedReportsByCamp, camp);
        internal SubsistenceReceipt[] CampSubsistenceReceipts(int camp) => At(subsistenceByCamp, camp);
        internal Camp[] OwnCamps(int player) => At(campsByPlayer, player);
        internal Society SocietyById(int id) => societiesById.TryGetValue(id, out var s) ? s : null;
        internal Society[] Daughters(int parentSociety) => At(daughtersByParent, parentSociety);
        internal Hunter[] OwnHunters(int player) => At(huntersByPlayer, player);
        internal Hunter[] CampHunters(int camp) => At(huntersByCamp, camp);
        internal IEnumerable<Camp> VisibleCamps(IEnumerable<int> tiles) => tiles.SelectMany(n => At(campsByTile, n)).OrderBy(c => c.Id);
        internal IEnumerable<Hunter> VisibleHunters(IEnumerable<int> tiles) => tiles.SelectMany(n => At(huntersByTile, n)).OrderBy(h => h.Id);
        internal IEnumerable<Herd> VisibleHerds(IEnumerable<int> tiles) => tiles.SelectMany(n => At(herdsByTile, n)).OrderBy(h => h.Id);
        internal Herd[] CampHerds(int camp) => At(herdsByCamp, camp);
        internal bool TryFisherySite(int tile, out FisherySite site)
        {
            var sites = world.FisherySites;
            int low = 0, high = (sites?.Count ?? 0) - 1;
            while (low <= high)
            {
                int middle = low + ((high - low) >> 1);
                int comparison = sites[middle].TileId.CompareTo(tile);
                if (comparison == 0) { site = sites[middle]; return true; }
                if (comparison < 0) low = middle + 1;
                else high = middle - 1;
            }
            site = null;
            return false;
        }
        internal IEnumerable<Transfer> Extraction(IEnumerable<int> entities) => entities.OrderBy(n => n).SelectMany(n => At(extractionByEntity, n));
        internal int Population(Camp c) => c.Population + CampHunters(c.Id).Sum(h => h.Population);
        private readonly Func<int, EcologyView> project;
        // Projection is pure, so a racing duplicate computes the same view.
        public EcologyView Ecology(int tile)
            => ecology.TryGetValue(tile, out var view) ? view : ecology.GetOrAdd(tile, project);
        private readonly ConcurrentDictionary<int, RememberedTileObservation[]> remembered = new ConcurrentDictionary<int, RememberedTileObservation[]>();
        // Shared by every camp of the Society in this planning phase. Pure: static geography only.
        internal RememberedTileObservation[] Remembered(Society society, int player)
            => society.Memory == null ? Array.Empty<RememberedTileObservation>() : remembered.GetOrAdd(society.Id, _ => ContactKnowledge.Remembered(world, society, VisibleCached(player)));
        public HashSet<int> Visible(int player) => new HashSet<int>(VisibleCached(player));
        internal HashSet<int> VisibleCached(int player) => visibility.GetOrAdd(player, p => BuildVisible(p));
        private HashSet<int> BuildVisible(int player)
        {
            var tiles = new HashSet<int>();
            foreach (var c in OwnCamps(player).Where(c => Population(c) > 0)) tiles.UnionWith(world.Map.Radius(c.Tile, world.Config.VisionRadius));
            foreach (var h in OwnHunters(player).Where(h => h.Population > 0)) tiles.UnionWith(world.Map.Radius(h.Tile, world.Config.VisionRadius));
            return tiles;
        }
    }
    [Serializable]
    public sealed class PolicyState
    {
        public double HuntingInclination = 1, GatheringInclination = 1.15, FishingInclination = 1;
        public static PolicyState Seeded(int seed) => new PolicyState
        {
            HuntingInclination = .4 + Numbers.Random(seed, 191, 0), GatheringInclination = .85 + .6 * Numbers.Random(seed, 192, 0), FishingInclination = .4 + Numbers.Random(seed, 193, 0)
        };
    }
    public sealed class SettlementObservation
    {
        public readonly int Id, Tile, Population, Gatherers, LinkedPopulation, FisherPopulation, FishingVillageMaturity, FishingVillageMealSupport, StewardPopulation;
        public readonly double FishingTools, DairyFood, MilkingWorkerYears, KilnCapacity;
        public readonly double CopperOre, CopperIngots, CopperTools, SmelterCapacity, CopperMastery;
        public readonly TradeRecord[] OwnTrades;
        // Owner-only Chalcolithic Slice B warfare, fortification, captives & martial ethos state.
        public readonly bool WarfareEnabled;
        public readonly int RetinuePopulation, Captives, FreePopulation, FreeGatherers, FortificationTier;
        public readonly double CopperWeapons, FortificationCapital, FortificationCoverage;
        public readonly double CivicMartialEthos, LastEnvironmentalMartialEthos, PredatorReputation, PatronReputation, RecentRaidExposure;
        public readonly MartialFocus MartialFocus;
        public readonly SecurityPosture SecurityPosture;
        public readonly int[] RaidTargetCamps;
        public readonly RaidReport[] OwnRaids;
        // Owner-only Chalcolithic Slice C polity state & pre-validated diplomatic targets (SchemaVersion = 32).
        public readonly TributeResponsePosture TributePosture;
        public readonly bool RequireMutualPolityConsent, CanProjectCoercion;
        public readonly double NegotiateTributeCap, LastCircumscription;
        public readonly int ConfederacyId, ConfederacyAnchorCamp, ConfederacyLeaderCamp;
        public readonly int[] ConfederacyMembers;
        public readonly double ConfederacyCohesion, ConfederacySharedThreat, ConfederacyHegemonicDrift;
        public readonly int OverlordCamp;
        public readonly PactKind OverlordPactKind;
        public readonly TributeForm OverlordTributeForm;
        public readonly double OverlordBurdenShare, OverlordLoyalty, OverlordCredibility;
        public readonly ObservedSubordinateDto[] Subordinates;
        public readonly int[] PolityConfederacyTargets, PolityPatronageTargets, ActiveTruceCamps;
        public readonly PolityTributeTarget[] PolityTributeTargets;
        public readonly PolityOffer[] IncomingPolityOffers;
        public readonly PolityReport[] PolityReports;
        // Owner-only Chalcolithic Slice D governance bandwidth, cycling & pre-validated targets (SchemaVersion = 32).
        public readonly double BandwidthCapacity, BandwidthLoad, OverextensionRatio, EnforcementEfficacy;
        public readonly double PolityLegitimacy, ReignYears, InstitutionalDurability, RecentShockSeverity;
        public readonly int SuccessionCount;
        public readonly bool CanDirectAnnexCivicGate;
        public readonly SubordinateDirective ActiveOverlordDirective;
        public readonly double ActiveOverlordDirectiveEfficacy;
        public readonly ObservedIntegratedSubordinateDto[] IntegratedSubordinates;
        public readonly GovernanceDirectiveTarget[] GovernanceDirectiveTargets;
        public readonly int[] GovernancePeacefulAnnexTargets;
        public readonly GovernanceConquestTarget[] GovernanceConquestTargets;
        // Owner-only Chalcolithic urban colonization targets & cooldown (SchemaVersion = 32).
        public readonly ColonySiteTarget[] ColonyTargets;
        public readonly double ColonyCooldownUntilDays;
        public readonly bool SubsistenceEnabled, PastureEnabled, LivestockEnabled;
        public readonly string[] LivestockSpecies;
        public readonly LivestockPolicy LivestockPolicy;
        public readonly LivestockReceipt[] LivestockReceipts;
        public readonly TractionReceipt[] TractionReceipts;
        public readonly LivestockSavingsReceipt[] LivestockSavings;
        public readonly int PastureMaximumDistance;
        public readonly PasturePolicy PasturePolicy;
        public readonly PastureAgreement[] PastureAgreements;
        public readonly PastureReport[] PastureReports;
        public readonly bool ExpeditionEnabled;
        public readonly int MaxExpeditionCrewPercent;
        public readonly ExpeditionPolicy ExpeditionPolicy;
        public readonly ExpeditionSite[] ExpeditionSites;
        public readonly InformationNeed[] InformationNeeds;
        public readonly ExpeditionReport[] ExpeditionReports;
        internal readonly double CampFoodReserveTurns, ProvisionSurplusFood;
        internal readonly int EffectiveExpeditionRange, CampDeficitTurns;
        public readonly SubsistenceGrievance[] SubsistenceGrievances;
        public readonly double AnimalFabric, LightHousing, HerdingTools, FixedHousing, HousingMaterial;
        // Owner-only physical demography and welfare diagnostics from the last committed turn.
        public readonly double QoL, Nutrition, ClothingCoverage, HousingCoverage, FoodDeficitYears;
        public readonly double EffectiveFertilityRate, EffectiveMortalityRate, ExposureMortalityRate, CrowdingMortalityRate, DiseaseMortalityRate, StarvationMortalityRate;
        public readonly bool RecentlyMoved;
        public readonly bool IsVillage;
        public readonly bool Agriculture, Husbandry, FishingEnabled, StewardEnabled;
        public readonly string[] Technologies;
        public readonly EconomicIntent Economy;
        public readonly EconomicIntent RecommendedEconomy;
        // Owner-only fission state (WP10a): the camp's policy and its cached destination tile (-1 when none).
        public readonly FissionPolicy FissionPolicy;
        public readonly int FissionDestination;
        // Owner-only civic governance state (Docs/CivicGovernance.md §5 Choice #9.3).
        public readonly double CivicComplexity, CivicStratification, LastEnvironmentalComplexity, LastEnvironmentalStratification;
        public readonly double CivicCapital, CivicCoverage, SanitationCapital, SanitationCoverage, SanitationWaterRatio;
        public readonly ImmigrationPolicy ImmigrationPolicy;
        public readonly CivicFocus CivicFocus;
        public readonly string[] CivicPrecedents;
        public readonly CivicPolicyOption[] CivicPolicyOptions;
        public readonly MaterialSourceObservation[] MaterialSources;
        internal static TradeRecord CopyTrade(TradeRecord t) => t == null ? null : new TradeRecord
        {
            Turn = t.Turn, Requester = t.Requester, Responder = t.Responder,
            RequesterSociety = t.RequesterSociety, ResponderSociety = t.ResponderSociety,
            Distance = t.Distance, Want = t.Want, Give = t.Give,
            WantQuantity = t.WantQuantity, GiveQuantity = t.GiveQuantity,
            Ratio = t.Ratio, Affinity = t.Affinity,
            RequesterGain = t.RequesterGain, ResponderGain = t.ResponderGain,
            Delivered = t.Delivered, Countered = t.Countered,
            GiveDelivered = t.GiveDelivered, WantMadeToOrder = t.WantMadeToOrder, GiveMadeToOrder = t.GiveMadeToOrder
        };
        internal static RaidReport CopyRaid(RaidReport r) => r == null ? null : new RaidReport
        {
            Turn = r.Turn, Attacker = r.Attacker, Defender = r.Defender,
            AttackerTile = r.AttackerTile, TargetTile = r.TargetTile, Status = r.Status,
            EffectiveDistance = r.EffectiveDistance, RiverCorridor = r.RiverCorridor, SailingCorridor = r.SailingCorridor,
            AttackerRetinue = r.AttackerRetinue, AttackerMilitia = r.AttackerMilitia,
            DefenderRetinue = r.DefenderRetinue, DefenderMilitia = r.DefenderMilitia,
            DefenderFortificationTier = r.DefenderFortificationTier, DefenderFortificationCoverage = r.DefenderFortificationCoverage,
            OffensivePower = r.OffensivePower, DefensivePower = r.DefensivePower,
            ForceRatio = r.ForceRatio, BreachIntensity = r.BreachIntensity,
            AnimalsTaken = r.AnimalsTaken, AnimalsSlaughteredForFood = r.AnimalsSlaughteredForFood,
            CaptivesTaken = r.CaptivesTaken,
            CopperOreLooted = r.CopperOreLooted, CopperIngotsLooted = r.CopperIngotsLooted,
            CopperToolsLooted = r.CopperToolsLooted, CopperWeaponsLooted = r.CopperWeaponsLooted,
            ClothLooted = r.ClothLooted, AnimalFabricLooted = r.AnimalFabricLooted,
            PotsLooted = r.PotsLooted, FoodLooted = r.FoodLooted,
            FoodBurned = r.FoodBurned, PotsDestroyed = r.PotsDestroyed,
            FixedHousingDestroyed = r.FixedHousingDestroyed, LightHousingDestroyed = r.LightHousingDestroyed,
            FortificationDestroyed = r.FortificationDestroyed, KilnDestroyed = r.KilnDestroyed,
            SmelterDestroyed = r.SmelterDestroyed, CultivationDisrupted = r.CultivationDisrupted,
            AttackerMortalityRate = r.AttackerMortalityRate, DefenderMortalityRate = r.DefenderMortalityRate,
            AttackerWeaponsWorn = r.AttackerWeaponsWorn, AttackerIngotsRecovered = r.AttackerIngotsRecovered,
            DefenderWeaponsWorn = r.DefenderWeaponsWorn, DefenderIngotsRecovered = r.DefenderIngotsRecovered
        };
        // forValidation (order validation only): MaterialSources is empty and FixedHousing 0; OrderRules.Validate reads neither.
        public SettlementObservation(Camp c, PlanningIndex index, bool recommendEconomy = false, bool forValidation = false)
        {
            Id = c.Id; Tile = c.Tile; Population = c.Population; Gatherers = c.GathererPopulation; LinkedPopulation = index.Population(c);
            FisherPopulation = c.Workforce.Assignments.Where(a => a.Role == WorkforceRoles.Fisher).Sum(a => a.Population);
            StewardPopulation = c.Workforce.Assignments.Where(a => a.Role == WorkforceRoles.Steward).Sum(a => a.Population);
            RetinuePopulation = c.Workforce.Assignments.Where(a => a.Role == WorkforceRoles.Retinue).Sum(a => a.Population);
            Captives = Math.Max(0, c.Captives);
            FreePopulation = WarfareEconomy.FreePopulation(c);
            FreeGatherers = WarfareEconomy.FreeGatherers(c);
            FishingTools = c.Inventory.FishingTools;
            KilnCapacity = KilnEconomy.Capacity(index.World, c, index.World.Days);
            CopperOre = c.Inventory.CopperOre;
            CopperIngots = c.Inventory.CopperIngots;
            CopperTools = c.Inventory.CopperTools;
            CopperWeapons = c.Inventory.CopperWeapons;
            SmelterCapacity = CopperEconomy.SmelterCapacity(index.World, c, index.World.Days);
            CopperMastery = CopperEconomy.Mastery(index.World, c);
            OwnTrades = forValidation ? Array.Empty<TradeRecord>() : index.OwnTrades(c.Id).Select(CopyTrade).ToArray();
            WarfareEnabled = WarfareEconomy.Enabled(index.World);
            if (WarfareEnabled)
            {
                FortificationCapital = WarfareEconomy.FortificationCapital(index.World, c, index.World.Days, out int fortTier);
                FortificationTier = fortTier;
                FortificationCoverage = WarfareEconomy.FortificationCoverage(index.World, c, useActiveIfSet: false);
                CivicMartialEthos = c.CivicMartialEthos;
                LastEnvironmentalMartialEthos = c.LastEnvironmentalMartialEthos;
                PredatorReputation = c.PredatorReputation;
                PatronReputation = c.PatronReputation;
                RecentRaidExposure = c.RecentRaidExposure;
                MartialFocus = c.MartialFocus;
                SecurityPosture = c.SecurityPosture;
                // Populated even when forValidation == true (mirroring ExpeditionSites)
                // because TurnPlanner.Prepare's BuildForValidation leaves KnownSettlements empty.
                RaidTargetCamps = WarfareEconomy.ReachableRaidTargets(index.World, c);
                OwnRaids = forValidation ? Array.Empty<RaidReport>() : index.OwnRaids(c.Id).Select(CopyRaid).ToArray();
            }
            else
            {
                RaidTargetCamps = Array.Empty<int>();
                OwnRaids = Array.Empty<RaidReport>();
            }
            TributePosture = c.TributePosture;
            RequireMutualPolityConsent = c.RequireMutualPolityConsent;
            NegotiateTributeCap = c.NegotiateTributeCap;
            LastCircumscription = c.LastCircumscription;
            if (PolityEconomy.Enabled(index.World))
            {
                CanProjectCoercion = PolityWarfareSeam.CanProjectCoercion(index.World, c);
                var league = index.ConfederacyOf(c.Id);
                if (league != null)
                {
                    ConfederacyId = league.Id;
                    ConfederacyAnchorCamp = league.AnchorCamp;
                    ConfederacyLeaderCamp = league.LeadingMemberCamp;
                    ConfederacyMembers = league.Members != null ? league.Members.ToArray() : Array.Empty<int>();
                    ConfederacyCohesion = league.Cohesion;
                    ConfederacySharedThreat = league.SharedThreatMemory;
                    ConfederacyHegemonicDrift = league.HegemonicDrift;
                }
                else
                {
                    ConfederacyId = 0;
                    ConfederacyAnchorCamp = -1;
                    ConfederacyLeaderCamp = -1;
                    ConfederacyMembers = Array.Empty<int>();
                }
                var overlordPact = index.OverlordPactOf(c.Id);
                if (overlordPact != null)
                {
                    OverlordCamp = overlordPact.OverlordCamp;
                    OverlordPactKind = overlordPact.Kind;
                    OverlordTributeForm = overlordPact.Form;
                    OverlordBurdenShare = overlordPact.AnnualBurdenShare;
                    OverlordLoyalty = overlordPact.Loyalty;
                    OverlordCredibility = overlordPact.PatronCredibility;
                }
                else
                {
                    OverlordCamp = -1;
                }
                var subPacts = index.SubordinatesOf(c.Id);
                bool govEnabled = GovernanceEconomy.Enabled(index.World);
                if (subPacts.Length > 0)
                {
                    var subDtos = new ObservedSubordinateDto[subPacts.Length];
                    for (int i = 0; i < subPacts.Length; i++)
                    {
                        var sp = subPacts[i];
                        int dirKind = 0;
                        double bwCost = 0.0;
                        bool directlyIntegrated = false;
                        if (govEnabled)
                        {
                            var dir = GovernanceEconomy.NormalizeDirective(sp.DirectiveKind);
                            if (!GovernanceEconomy.IsDirectiveAllowed(sp, dir)) dir = SubordinateDirective.None;
                            dirKind = (int)dir;
                            directlyIntegrated = sp.DirectlyIntegrated || sp.Kind == PactKind.DirectAnnexed;
                            bwCost = sp.BandwidthCost;
                            if (!forValidation && index.Camps.TryGetValue(sp.SubordinateCamp, out var subCamp)
                                && subCamp != null && subCamp.Population > 0)
                                bwCost = GovernanceEconomy.PactBandwidthCost(index.World, c, subCamp, sp);
                        }
                        subDtos[i] = new ObservedSubordinateDto
                        {
                            Camp = sp.SubordinateCamp,
                            Kind = sp.Kind,
                            Form = sp.Form,
                            BurdenShare = sp.AnnualBurdenShare,
                            LoyaltyBand = PolityEconomy.ComputeLoyaltyBand(sp.Loyalty),
                            ConsecutiveDefaults = sp.ConsecutiveDefaults,
                            WealthPatronageActive = sp.WealthPatronageActive,
                            DirectiveKind = dirKind,
                            BandwidthCost = bwCost,
                            DirectlyIntegrated = directlyIntegrated
                        };
                    }
                    Subordinates = subDtos;
                }
                else
                {
                    Subordinates = Array.Empty<ObservedSubordinateDto>();
                }
                // Populated even when forValidation == true (mirroring RaidTargetCamps)
                // so BuildForValidation matches Build identically while keeping KnownSettlements empty.
                PolityEconomy.ComputeObservationTargets(index.World, c,
                    index.Camps, index.ConfederacyByCamp, index.OverlordPactByCamp, subPacts.Length,
                    index.ActiveTrucePairs, index.ProposalCooldownPairs,
                    out PolityConfederacyTargets, out PolityPatronageTargets, out PolityTributeTargets);
                var truces = index.ActiveTruceCamps(c.Id);
                ActiveTruceCamps = truces.Length == 0 ? Array.Empty<int>() : (int[])truces.Clone();
                IncomingPolityOffers = forValidation ? Array.Empty<PolityOffer>() : index.IncomingPolityOffers(c.Id).Select(o => o.Copy()).ToArray();
                PolityReports = forValidation ? Array.Empty<PolityReport>() : index.OwnPolityReports(c.Id).Select(r => r.Copy()).ToArray();
                if (govEnabled)
                {
                    // Populated even when forValidation == true so BuildForValidation matches Build identically
                    // while keeping BuildForValidation.KnownSettlements empty.
                    GovernanceEconomy.ComputeGovernanceObservationTargets(index.World, c,
                        index.Camps, index.ConfederacyByCamp, index.OverlordPactByCamp, subPacts,
                        index.ActiveTrucePairs,
                        out CanDirectAnnexCivicGate,
                        out GovernanceDirectiveTargets,
                        out GovernancePeacefulAnnexTargets,
                        out GovernanceConquestTargets);
                    if (!forValidation)
                    {
                        var metrics = GovernanceEconomy.ComputeCapitalMetrics(index.World, c, index.Camps, league, subPacts);
                        BandwidthCapacity = metrics.BandwidthCapacity;
                        BandwidthLoad = metrics.BandwidthLoad;
                        OverextensionRatio = metrics.OverextensionRatio;
                        EnforcementEfficacy = metrics.EnforcementEfficacy;
                        InstitutionalDurability = metrics.InstitutionalDurability;
                        var capState = index.CapitalStateOf(c.Id);
                        if (capState != null)
                        {
                            PolityLegitimacy = capState.Legitimacy;
                            ReignYears = capState.ReignYears;
                            RecentShockSeverity = capState.RecentShockSeverity;
                            SuccessionCount = capState.SuccessionCount;
                        }
                        else
                        {
                            PolityLegitimacy = 0.75;
                        }
                        if (overlordPact != null)
                        {
                            var ovDir = GovernanceEconomy.NormalizeDirective(overlordPact.DirectiveKind);
                            if (!GovernanceEconomy.IsDirectiveAllowed(overlordPact, ovDir)) ovDir = SubordinateDirective.None;
                            ActiveOverlordDirective = ovDir;
                            if (ovDir != SubordinateDirective.None)
                            {
                                var ovState = index.CapitalStateOf(overlordPact.OverlordCamp);
                                if (ovState != null)
                                    ActiveOverlordDirectiveEfficacy = ovState.LastEnforcementEfficacy;
                                else if (index.Camps.TryGetValue(overlordPact.OverlordCamp, out var ovCamp)
                                    && ovCamp != null && ovCamp.Population > 0)
                                    ActiveOverlordDirectiveEfficacy = GovernanceEconomy.ComputeCapitalMetrics(
                                        index.World, ovCamp, index.Camps, index.ConfederacyOf(ovCamp.Id), index.SubordinatesOf(ovCamp.Id)).EnforcementEfficacy;
                                else
                                    ActiveOverlordDirectiveEfficacy = 1.0;
                            }
                        }
                        IntegratedSubordinates = GovernanceEconomy.BuildIntegratedSubordinateDtos(
                            index.World, c, index.Camps, subPacts, EnforcementEfficacy);
                    }
                    else
                    {
                        IntegratedSubordinates = Array.Empty<ObservedIntegratedSubordinateDto>();
                    }
                }
                else
                {
                    IntegratedSubordinates = Array.Empty<ObservedIntegratedSubordinateDto>();
                    GovernanceDirectiveTargets = Array.Empty<GovernanceDirectiveTarget>();
                    GovernancePeacefulAnnexTargets = Array.Empty<int>();
                    GovernanceConquestTargets = Array.Empty<GovernanceConquestTarget>();
                }
            }
            else
            {
                CanProjectCoercion = false;
                ConfederacyId = 0;
                ConfederacyAnchorCamp = -1;
                ConfederacyLeaderCamp = -1;
                ConfederacyMembers = Array.Empty<int>();
                OverlordCamp = -1;
                Subordinates = Array.Empty<ObservedSubordinateDto>();
                PolityConfederacyTargets = Array.Empty<int>();
                PolityPatronageTargets = Array.Empty<int>();
                ActiveTruceCamps = Array.Empty<int>();
                PolityTributeTargets = Array.Empty<PolityTributeTarget>();
                IncomingPolityOffers = Array.Empty<PolityOffer>();
                PolityReports = Array.Empty<PolityReport>();
                IntegratedSubordinates = Array.Empty<ObservedIntegratedSubordinateDto>();
                GovernanceDirectiveTargets = Array.Empty<GovernanceDirectiveTarget>();
                GovernancePeacefulAnnexTargets = Array.Empty<int>();
                GovernanceConquestTargets = Array.Empty<GovernanceConquestTarget>();
            }
            ColonyCooldownUntilDays = c.ColonyCooldownUntilDays;
            ColonyTargets = Colonization.Enabled(index.World)
                ? index.ColonyTargetsFor(c)
                : Array.Empty<ColonySiteTarget>();
            DairyFood = forValidation ? 0 : index.ManagedReports(c.Id).Sum(r => r.DairyFood);
            MilkingWorkerYears = forValidation ? 0 : index.ManagedReports(c.Id).Sum(r => r.MilkingWorkerYears);
            SubsistenceEnabled = SubsistenceClaims.Enabled(index.World);
            LivestockEnabled=LivestockEconomy.Enabled(index.World);LivestockSpecies=index.World.Config.Species.Select(s=>s.Id).ToArray();
            LivestockPolicy=LivestockEconomy.Policy(c).Copy();LivestockReceipts=index.LivestockReceipts(c.Id).Select(r=>r.Copy()).ToArray();TractionReceipts=index.TractionReceipts(c.Id).Select(r=>r.Copy()).ToArray();LivestockSavings=index.LivestockSavings(c.Id).Select(r=>r.Copy()).ToArray();
            PastureEnabled=PastureEconomy.Enabled(index.World);PastureMaximumDistance=index.World.Config.Pastures?.MaximumDistance??0;
            PasturePolicy=PastureEconomy.Policy(c).Copy();
            PastureAgreements=index.PastureAgreements(c.Id).Select(a=>a.Copy()).ToArray();
            PastureReports=index.PastureReports(c.Id).Select(r=>{var copy=r.Copy();if(copy.Camp!=c.Id){copy.TravelWorkerYears=copy.AwayHerderYears=copy.CrewWaterRequested=copy.AwayYears=copy.RefundedFood=0;copy.Forage=copy.ContractedForage;copy.Distance=0;}return copy;}).ToArray();
            ExpeditionEnabled = ExpeditionEconomy.Enabled(index.World);
            MaxExpeditionCrewPercent = ExpeditionEconomy.MaxCrewPercent(index.World);
            ExpeditionPolicy = ExpeditionEconomy.Policy(index.World, c).Copy();
            ExpeditionSites = ExpeditionEnabled ? ExpeditionEconomy.LegalSites(index.World, c, index) : Array.Empty<ExpeditionSite>();
            InformationNeeds = !forValidation && ExpeditionEnabled ? ExpeditionEconomy.ObserveInformationNeeds(index.World, c, index) : Array.Empty<InformationNeed>();
            ExpeditionReports = !forValidation && ExpeditionEnabled ? index.ExpeditionReports(c.Id).Select(r => r.Copy()).ToArray() : Array.Empty<ExpeditionReport>();
            double campTurnNeed = Math.Max(1e-9, c.Population * index.World.Config.Consumption * index.World.Config.GenerationIntervals);
            CampFoodReserveTurns = c.Population > 0 ? Math.Max(0, c.Food) / campTurnNeed : 0;
            ProvisionSurplusFood = c.Population > 0 ? Math.Max(0, c.Food - campTurnNeed * index.World.Config.CampProvisionReserveTurns) : 0;
            EffectiveExpeditionRange = ExpeditionEnabled ? ExpeditionEconomy.EffectiveRange(index.World, c) : 0;
            CampDeficitTurns = c.DeficitTurns;
            SubsistenceGrievances = (c.SubsistenceGrievances ?? new List<SubsistenceGrievance>()).Select(g => g.Copy()).ToArray();
            AnimalFabric = c.Inventory.AnimalFabric; LightHousing = c.Inventory.LightHousingUnits; HerdingTools = c.Inventory.HerdingTools; HousingMaterial = c.Inventory.HousingMaterial;
            FixedHousing = forValidation ? 0 : NeolithicProduction.FixedHousingAt(index.World, c, index.World.Days);
            QoL = c.QoL; Nutrition = c.FoodNeedsMetRatio; ClothingCoverage = c.ClothPerCapita; HousingCoverage = c.HousingPerCapita; FoodDeficitYears = c.FoodDeficitYears;
            EffectiveFertilityRate = c.EffectiveFertilityRate; EffectiveMortalityRate = c.EffectiveMortalityRate; ExposureMortalityRate = c.ExposureMortalityRate;
            CrowdingMortalityRate = c.CrowdingMortalityRate; DiseaseMortalityRate = c.DiseaseMortalityRate; StarvationMortalityRate = c.StarvationMortalityRate;
            RecentlyMoved = c.Moves > 0 && c.StationaryTurns == 0; IsVillage = c.IsVillage; FissionPolicy = c.FissionPolicy; FissionDestination = c.FissionDestination == null ? -1 : c.FissionDestination.Tile;
            Agriculture = CultivationEconomy.Enabled(c); Husbandry = CultivationEconomy.HusbandryEnabled(c);
            // Economy capability is a society flag, not a prediction that a
            // currently eligible ground will produce. Ground access belongs
            // to the prepared Fishing plan, so action masks cannot reveal
            // hidden water quality or route/source availability.
            FishingEnabled = index.World.Config.NeolithicFishingEnabled && c.Technologies[(int)Technology.Watercraft];
            StewardEnabled = CivicGovernance.StewardAvailable(index.World, c);
            CivicComplexity = c.CivicComplexity;
            CivicStratification = c.CivicStratification;
            LastEnvironmentalComplexity = c.LastEnvironmentalComplexity;
            LastEnvironmentalStratification = c.LastEnvironmentalStratification;
            CivicCapital = c.CivicCapital;
            CivicCoverage = CivicGovernance.Enabled(index.World.Config) ? CivicGovernance.CivicCoverage(index.World, c) : 0;
            SanitationCapital = c.SanitationCapital;
            SanitationCoverage = CivicGovernance.SanitationEnabled(index.World.Config) ? CivicGovernance.SanitationCoverage(index.World, c) : 0;
            SanitationWaterRatio = c.SanitationWaterRatio;
            ImmigrationPolicy = c.ImmigrationPolicy;
            CivicFocus = c.CivicFocus;
            CivicPrecedents = (c.People.CivicPrecedents ?? new List<string>()).ToArray();
            CivicPolicyOptions = forValidation ? Array.Empty<CivicPolicyOption>() : CivicCooperation.PolicyOptions(index.World, c);
            var lastReport = forValidation ? null : index.World.History.LastOrDefault()?.Demographics?.FirstOrDefault(d => d.Camp == c.Id);
            FishingVillageMaturity = Knowledge.Band(lastReport?.FishingVillageMaturity ?? 0, 1, index.World.Config);
            FishingVillageMealSupport = Knowledge.Band(lastReport?.FishingVillageMealSupport ?? 0, 1, index.World.Config);
            Technologies = c.People.NeolithicTechnologies.ToArray(); Economy = EconomicIntent.From(c);
            RecommendedEconomy = recommendEconomy && (Agriculture || Husbandry || FishingEnabled) ? EconomicIntents.Automatic(index.World, c, true, index) : Economy.Copy();
            MaterialSources = !forValidation && (Agriculture || Husbandry || FishingEnabled) ? MaterialEconomy.Observe(index.World, c, index.World.Days) : Array.Empty<MaterialSourceObservation>();
        }
    }
}
