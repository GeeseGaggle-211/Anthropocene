using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace Anthropocene.Simulation
{
    public enum ContactSource { Sighting, Trade, Kin, Migration, Raid, Scout, Diplomacy }

    // A snapshot of where one foreign camp was last known. It carries location
    // and, when Chalcolithic warfare is enabled, dated qualitative intelligence
    // bands only: no exact population, stores, raw internal ethos, orders or
    // movement. Tile is -1 once the camp was found to have left its recorded tile.
    [Serializable]
    public sealed class SettlementContact
    {
        public int Camp, Owner, Tile, Turn;
        public ContactSource Source;
        public bool Moved;
#pragma warning disable SYSLIB0050
        [OptionalField] public int IntelTurn;
        [OptionalField] public int SizeBand;          // 0=unknown, 1:<40, 2:40..149, 3:150..499, 4:500..1499, 5:1500..3999, 6:4000..9999, 7:10000+
        [OptionalField] public int FortificationBand; // 0=none/unknown, 1=Palisade, 2=Ramparts
        [OptionalField] public int MilitaryBand;      // 0=unknown, 1:<25, 2:25..64, 3:65..139, 4:140..399, 5:400..1099, 6:1100..2999, 7:3000+
        [OptionalField] public int CopperArmingBand;  // 0=none/unknown, 1=Sparse, 2=Copper-Armed
        [OptionalField] public int WealthBand;        // 0=unknown, 1=Lean, 2=Modest, 3=Rich, 4=Prosperous
        [OptionalField] public int PredatorBand;      // 0=peaceful/unknown, 1=Opportunist, 2=Predator, 3=Chronic Raider
        [OptionalField] public int PatronBand;        // 0=none/unknown, 1=Fair Partner, 2=Reliable Patron (Slice C seam)
        [OptionalField] public int PolityId;          // 0=independent (Slice C seam)
        [OptionalField] public int ObservedOverlordCamp;       // 0=independent/unknown, >0=Overlord Camp.Id (Slice C)
        [OptionalField] public int ObservedConfederacySizeBand; // 0=none, 1=Small(2-3), 2=Medium(4-6), 3=Large(7+) (Slice C)
#pragma warning restore SYSLIB0050
        public SettlementContact Copy() => (SettlementContact)MemberwiseClone();
    }

    // Sparse explored-tile set. Tiles are grouped into 8x8 map blocks; a block
    // costs one sorted key, one 64-bit word and one last-refreshed turn, and only
    // blocks that contain an explored tile exist, so memory follows explored area,
    // not map size. Keys and words are kept in ascending key order so saves,
    // fingerprints and iteration are deterministic.
    //
    // Decaying memory: Turns[i] is the last turn block i was refreshed (a tile in it seen or
    // inside a hinterland). A block not refreshed for ExploredMemoryTurns is forgotten whole,
    // so memory is block-granular: a tile can outlive its own last refresh by up to the block's
    // other tiles being refreshed, a deliberate approximation that keeps cost and memory per block.
    // A negative or absent stamp (saves that predate decay, or Add without a turn) is stamped at
    // the next end-of-turn update, so nothing is forgotten the moment a save is loaded.
    [Serializable]
    public sealed class ExploredTiles
    {
        public int Width;
        public List<int> Chunks = new List<int>();
        public List<ulong> Words = new List<ulong>();
#pragma warning disable SYSLIB0050
        [OptionalField] public List<int> Turns;
#pragma warning restore SYSLIB0050
        public ExploredTiles(int width) { Width = width; }
        private int Locate(int tile, out ulong mask)
        {
            int x = tile % Width, y = tile / Width;
            mask = 1UL << (((y & 7) << 3) | (x & 7));
            return (y >> 3) * ((Width + 7) >> 3) + (x >> 3);
        }
        public bool Contains(int tile)
        {
            int key = Locate(tile, out ulong mask), at = Chunks.BinarySearch(key);
            return at >= 0 && (Words[at] & mask) != 0;
        }
        // Marks a tile without a refresh stamp: an existing block keeps its stamp, a new one is unstamped (-1).
        public void Add(int tile) => Add(tile, -1);
        // Marks a tile and refreshes its block's last-refreshed turn (never moves it backwards).
        public void Add(int tile, int turn)
        {
            EnsureTurns();
            int key = Locate(tile, out ulong mask), at = Chunks.BinarySearch(key);
            if (at >= 0) { Words[at] |= mask; if (turn > Turns[at]) Turns[at] = turn; }
            else { Chunks.Insert(~at, key); Words.Insert(~at, mask); Turns.Insert(~at, turn); }
        }
        private void EnsureTurns()
        {
            if (Turns == null) Turns = new List<int>();
            while (Turns.Count < Chunks.Count) Turns.Add(-1);
        }
        public int TurnOf(int tile)
        {
            int key = Locate(tile, out _), at = Chunks.BinarySearch(key);
            return at >= 0 && Turns != null && at < Turns.Count ? Turns[at] : -1;
        }
        // Stamps every unstamped block with the given turn.
        public void StampUnstamped(int turn)
        {
            EnsureTurns();
            for (int i = 0; i < Turns.Count; i++) if (Turns[i] < 0) Turns[i] = turn;
        }
        // Drops every block whose stamp is at least `memoryTurns` old; returns the number dropped. O(blocks).
        public int Forget(int turn, int memoryTurns)
        {
            EnsureTurns();
            int keep = 0, dropped = 0;
            for (int i = 0; i < Chunks.Count; i++)
            {
                if (Turns[i] >= 0 && turn - Turns[i] >= memoryTurns) { dropped++; continue; }
                if (keep != i) { Chunks[keep] = Chunks[i]; Words[keep] = Words[i]; Turns[keep] = Turns[i]; }
                keep++;
            }
            if (dropped > 0) { Chunks.RemoveRange(keep, dropped); Words.RemoveRange(keep, dropped); Turns.RemoveRange(keep, dropped); }
            return dropped;
        }
        public int Count
        {
            get
            {
                int total = 0;
                foreach (ulong word in Words) { ulong v = word; while (v != 0) { v &= v - 1; total++; } }
                return total;
            }
        }
        // Deterministic order: ascending block, then ascending bit within the block.
        public IEnumerable<int> Tiles()
        {
            int perRow = (Width + 7) >> 3;
            for (int i = 0; i < Chunks.Count; i++)
            {
                int cx = Chunks[i] % perRow, cy = Chunks[i] / perRow;
                for (int bit = 0; bit < 64; bit++)
                    if ((Words[i] & (1UL << bit)) != 0) yield return ((cy << 3) + (bit >> 3)) * Width + (cx << 3) + (bit & 7);
            }
        }
        public long ApproximateBytes => (long)Chunks.Count * 16;
        public ExploredTiles Clone() { var c = new ExploredTiles(Width) { Chunks = new List<int>(Chunks), Words = new List<ulong>(Words) }; if (Turns != null) c.Turns = new List<int>(Turns); return c; }
    }

    // Saved, optional, per-Society memory. Null on Societies that have not
    // passed their first breakthrough and on saves that predate it.
    [Serializable]
    public sealed class ContactMemory
    {
        public ExploredTiles Explored;
        public List<SettlementContact> Contacts = new List<SettlementContact>();
        public ContactMemory(int width) { Explored = new ExploredTiles(width); }
        public ContactMemory Clone() => new ContactMemory(Explored.Width) { Explored = Explored.Clone(), Contacts = Contacts.Select(c => c.Copy()).ToList() };
        public SettlementContact Find(int camp)
        {
            int at = Index(camp); return at >= 0 ? Contacts[at] : null;
        }
        private int Index(int camp)
        {
            int lo = 0, hi = Contacts.Count - 1;
            while (lo <= hi) { int mid = (lo + hi) >> 1, c = Contacts[mid].Camp.CompareTo(camp); if (c == 0) return mid; if (c < 0) lo = mid + 1; else hi = mid - 1; }
            return ~lo;
        }
        internal void Upsert(int camp, int owner, int tile, int turn, ContactSource source)
            => UpsertAndGet(camp, owner, tile, turn, source);
        internal SettlementContact UpsertAndGet(int camp, int owner, int tile, int turn, ContactSource source)
        {
            int at = Index(camp);
            if (at >= 0) { var c = Contacts[at]; c.Owner = owner; c.Tile = tile; c.Turn = turn; c.Source = source; c.Moved = false; return c; }
            var created = new SettlementContact { Camp = camp, Owner = owner, Tile = tile, Turn = turn, Source = source };
            Contacts.Insert(~at, created);
            return created;
        }
    }

    // A remembered tile: static geography only. It deliberately has no
    // vegetation state, stocks, herds, occupants or freshwater amounts.
    public sealed class RememberedTileObservation
    {
        public readonly int Id, ElevationLevel, RidgeMask;
        public readonly EnvironmentKind Environment;
        public readonly Relief Relief;
        public readonly float Elevation;
        public readonly WaterKind WaterBody;
        public readonly bool Land, Aquatic, River;
        public readonly IReadOnlyList<RiverObservation> Rivers;
        internal RememberedTileObservation(WorldState w, Tile tile, HexCorners corners)
        {
            Id = tile.Id; Environment = tile.Environment; Relief = tile.Relief; Elevation = tile.Elevation; ElevationLevel = tile.ElevationLevel; RidgeMask = tile.RidgeMask;
            WaterBody = tile.WaterBody; Land = tile.Land; Aquatic = tile.Aquatic; River = tile.River;
            Rivers = Array.AsReadOnly(tile.RiverEdges == null ? new RiverObservation[0] : tile.RiverEdges.Select((id, side) => new { id, side }).Where(x => x.id >= 0).Select(x => new RiverObservation(x.side, w.Rivers[x.id], tile.Id, corners)).ToArray());
        }
    }

    // A known settlement snapshot. Tile is -1 when the camp moved and its
    // location is unknown; Turn is when it was last learned or refreshed.
    public sealed class SettlementContactObservation
    {
        public readonly int Camp, Owner, Tile, Turn;
        public readonly ContactSource Source;
        public readonly bool Moved;
        public readonly int IntelTurn, SizeBand, FortificationBand, MilitaryBand, CopperArmingBand, WealthBand, PredatorBand, PatronBand, PolityId, ObservedOverlordCamp, ObservedConfederacySizeBand;
        public readonly bool RiverCorridor, SailingCorridor;
        internal SettlementContactObservation(SettlementContact c, bool riverCorridor = false, bool sailingCorridor = false)
        {
            Camp = c.Camp; Owner = c.Owner; Tile = c.Moved ? -1 : c.Tile; Turn = c.Turn; Source = c.Source; Moved = c.Moved;
            IntelTurn = c.IntelTurn;
            SizeBand = c.SizeBand;
            FortificationBand = c.FortificationBand;
            MilitaryBand = c.MilitaryBand;
            CopperArmingBand = c.CopperArmingBand;
            WealthBand = c.WealthBand;
            PredatorBand = c.PredatorBand;
            PatronBand = c.PatronBand;
            PolityId = c.PolityId;
            ObservedOverlordCamp = c.ObservedOverlordCamp;
            ObservedConfederacySizeBand = c.ObservedConfederacySizeBand;
            RiverCorridor = !c.Moved && riverCorridor;
            SailingCorridor = !c.Moved && sailingCorridor;
        }
    }

    // Remembered knowledge: explored static geography and known-settlement
    // snapshots gained after a Society's first breakthrough. The end-of-turn
    // update is pure over the frozen post-turn state (per-Society work may run on
    // bounded workers) followed by a canonical commit in Society-ID order.
    //
    // Cost: O(camps + hunters) indexing, O(sum of R_h^2) hinterland tiles per remembering Society (R_h <= HinterlandMaxRadius, so at most
    // 3 r^2 + 3 r + 1 per camp), O(log explored-blocks) per tile mark, O(explored blocks) for the forgetting sweep and O(contacts) per
    // Society; nothing scales with elapsed years or map size. Memory: 16 bytes per occupied 8x8 block plus ~32 bytes per contact, per Society.
    public static class ContactKnowledge
    {
        public static bool Remembers(Society s) => s.Progression.Era != Era.Paleolithic || s.Technology != Technology.None;
        public static ContactMemory MemoryOf(WorldState w, Society s) => s.Memory ?? (s.Memory = new ContactMemory(w.Config.Width));

        private sealed class Sighting { public int Camp, Owner, Tile; public ContactSource Source; public bool DirectVision; }
        private sealed class Update { public Society Society; public int[] Tiles; public HashSet<int> Vision; public Sighting[] Seen; }

        // Hinterland radius of a camp that has stayed `stationaryTurns` turns with `population` residents: it grows by HinterlandRingsPerTurn
        // per stationary turn from the vision radius, up to VisionRadius * sqrt(N / HinterlandReferencePopulation) (area worked proportional
        // to people) and HinterlandMaxRadius, and never falls below the vision radius. A move (StationaryTurns = 0) resets it.
        public static int HinterlandRadius(SimulationConfig cfg, int stationaryTurns, int population)
        {
            int vision = cfg.VisionRadius;
            long grown = vision + (long)cfg.HinterlandRingsPerTurn * Math.Max(0, stationaryTurns);
            int cap = (int)Math.Floor(vision * Math.Sqrt(Math.Max(0, population) / (double)cfg.HinterlandReferencePopulation) + 1e-9);
            return Math.Max(vision, (int)Math.Min(Math.Min(grown, cap), cfg.HinterlandMaxRadius));
        }

        public static void EndTurn(WorldState w, PhaseExecution execution = null, IReadOnlyList<Order> lockedOrders = null)
        {
            var societies = w.Societies.Where(Remembers).OrderBy(s => s.Id).ToArray();
            if (societies.Length == 0) return;
            execution = execution ?? new PhaseExecution();
            // Frozen post-turn sources, built once. A camp sees only while it has people, including its hunters.
            var hunterPeople = new Dictionary<int, int>();
            foreach (var h in w.Hunters) if (h.Population > 0) { hunterPeople.TryGetValue(h.SourceCamp, out int n); hunterPeople[h.SourceCamp] = n + h.Population; }
            var sources = new Dictionary<int, List<int[]>>();
            int radius = w.Config.VisionRadius; var map = w.Map;
            // A source is (tile, hinterland radius): a camp's radius grows with its stationary turns and people; hunters see only their vision.
            void AddSource(int society, int tile, int reach) { if (!sources.TryGetValue(society, out var list)) sources[society] = list = new List<int[]>(); list.Add(new[] { tile, reach }); }
            foreach (var c in w.Camps) { hunterPeople.TryGetValue(c.Id, out int n); if (c.Population + n > 0) AddSource(c.SocietyId, c.Tile, HinterlandRadius(w.Config, c.StationaryTurns, c.Population)); }
            foreach (var h in w.Hunters) if (h.Population > 0) AddSource(h.SocietyId, h.Tile, radius);
            var campsByTile = new Dictionary<int, List<Camp>>();
            foreach (var c in w.Camps) { if (!campsByTile.TryGetValue(c.Tile, out var list)) campsByTile[c.Tile] = list = new List<Camp>(); list.Add(c); }
            bool chalcolithic = CopperEconomy.Enabled(w);
            bool warfare = WarfareEconomy.Enabled(w);
            bool polities = PolityEconomy.Enabled(w);
            bool colonization = Colonization.Enabled(w);
            TradeCorridorIndex corridors = null;
            Dictionary<int, List<Camp>> activeCampsBySociety = null;
            int riverContactRange = 0, sailingContactRange = 0;
            int colonyReconRiverRange = 0, colonyReconSailingRange = 0;
            if (chalcolithic)
            {
                corridors = TradeCorridorIndex.For(w);
                riverContactRange = w.Config.Chalcolithic.RiverContactRange;
                sailingContactRange = w.Config.Chalcolithic.SailingContactRange;
                if (colonization)
                {
                    colonyReconRiverRange = w.Config.Chalcolithic.ColonyReconRiverRange;
                    colonyReconSailingRange = w.Config.Chalcolithic.ColonyReconSailingRange;
                }
                activeCampsBySociety = new Dictionary<int, List<Camp>>();
                foreach (var c in w.Camps)
                {
                    hunterPeople.TryGetValue(c.Id, out int n);
                    if (c.Population + n <= 0) continue;
                    if (!activeCampsBySociety.TryGetValue(c.SocietyId, out var list))
                        activeCampsBySociety[c.SocietyId] = list = new List<Camp>(2);
                    list.Add(c);
                }
            }
            Dictionary<int, List<int>> scoutSources = null;
            Dictionary<int, Camp> campsById = null;
            Dictionary<int, int> domesticAnimalsByCamp = null;
            Dictionary<int, List<int>> diplomaticPartnersBySociety = null;
            Dictionary<int, int> polityTagByCamp = null;
            Dictionary<int, int> overlordByCamp = null;
            Dictionary<int, int> confSizeBandByCamp = null;
            if (warfare)
            {
                HashSet<int> prospectHunters = null;
                if (lockedOrders != null)
                {
                    for (int i = 0; i < lockedOrders.Count; i++)
                    {
                        var o = lockedOrders[i];
                        if (o != null && o.Kind == OrderKind.Prospect)
                        {
                            if (prospectHunters == null) prospectHunters = new HashSet<int>();
                            prospectHunters.Add(o.Entity);
                        }
                    }
                }
                for (int i = 0; i < w.Hunters.Count; i++)
                {
                    var h = w.Hunters[i];
                    if (h == null || h.Population <= 0) continue;
                    if (h.ScoutObjective == ScoutObjective.None && (prospectHunters == null || !prospectHunters.Contains(h.Id)))
                        continue;
                    if (scoutSources == null) scoutSources = new Dictionary<int, List<int>>();
                    if (!scoutSources.TryGetValue(h.SocietyId, out var list))
                        scoutSources[h.SocietyId] = list = new List<int>(2);
                    list.Add(h.Tile);
                }
                campsById = new Dictionary<int, Camp>(w.Camps.Count);
                for (int i = 0; i < w.Camps.Count; i++)
                    if (w.Camps[i] != null) campsById[w.Camps[i].Id] = w.Camps[i];
                domesticAnimalsByCamp = new Dictionary<int, int>();
                if (w.Herds != null)
                {
                    for (int i = 0; i < w.Herds.Count; i++)
                    {
                        var h = w.Herds[i];
                        if (h != null && h.DomesticCamp >= 0 && h.Animals > 0)
                        {
                            domesticAnimalsByCamp.TryGetValue(h.DomesticCamp, out int prior);
                            domesticAnimalsByCamp[h.DomesticCamp] = prior + h.Animals;
                        }
                    }
                }
                if (polities)
                {
                    Dictionary<int, HashSet<int>> diplomaticPartnerSets = null;
                    void AddDiplomaticPartner(int observerSocietyId, int partnerCampId)
                    {
                        if (diplomaticPartnerSets == null)
                        {
                            diplomaticPartnerSets = new Dictionary<int, HashSet<int>>();
                            diplomaticPartnersBySociety = new Dictionary<int, List<int>>();
                        }
                        if (!diplomaticPartnerSets.TryGetValue(observerSocietyId, out var set))
                        {
                            diplomaticPartnerSets[observerSocietyId] = set = new HashSet<int>();
                            diplomaticPartnersBySociety[observerSocietyId] = new List<int>(4);
                        }
                        if (set.Add(partnerCampId))
                            diplomaticPartnersBySociety[observerSocietyId].Add(partnerCampId);
                    }
                    void AddMutualDiplomacy(int campAId, int campBId, bool skipIfBRelocated = false)
                    {
                        if (campAId == campBId) return;
                        if (!campsById.TryGetValue(campAId, out var campA) || campA.Population <= 0) return;
                        if (!campsById.TryGetValue(campBId, out var campB) || campB.Population <= 0) return;
                        if (campA.SocietyId == campB.SocietyId) return;
                        if (!(skipIfBRelocated && campB.Moves > 0 && campB.StationaryTurns == 0))
                            AddDiplomaticPartner(campA.SocietyId, campB.Id);
                        AddDiplomaticPartner(campB.SocietyId, campA.Id);
                    }
                    if (w.Polities != null)
                    {
                        // Build O(C) polity lookup maps once for O(1) UpsertPolityIntelIndexed per refreshed contact.
                        // Reverse precedence (Pacts first, Confederacies second) matches PolityEconomy.PolityTagOf identically.
                        int pactCount = w.Polities.Pacts?.Count ?? 0;
                        int confCount = w.Polities.Confederacies?.Count ?? 0;
                        if (pactCount > 0 || confCount > 0)
                        {
                            polityTagByCamp = new Dictionary<int, int>(pactCount * 2 + confCount * 4);
                            overlordByCamp = new Dictionary<int, int>(pactCount);
                            confSizeBandByCamp = new Dictionary<int, int>(confCount * 4);
                        }
                        if (w.Polities.Pacts != null)
                        {
                            for (int i = 0; i < w.Polities.Pacts.Count; i++)
                            {
                                var p = w.Polities.Pacts[i];
                                if (p == null) continue;
                                int ov = p.OverlordCamp > 0 ? p.OverlordCamp : 0;
                                overlordByCamp[p.SubordinateCamp] = ov;
                                polityTagByCamp[p.SubordinateCamp] = p.OverlordCamp;
                                if (!polityTagByCamp.ContainsKey(p.OverlordCamp))
                                    polityTagByCamp[p.OverlordCamp] = p.OverlordCamp;
                                AddMutualDiplomacy(p.OverlordCamp, p.SubordinateCamp);
                            }
                        }
                        if (w.Polities.Confederacies != null)
                        {
                            for (int i = 0; i < w.Polities.Confederacies.Count; i++)
                            {
                                var league = w.Polities.Confederacies[i];
                                if (league?.Members == null) continue;
                                int sizeBand = PolityEconomy.ComputeConfederacySizeBand(league.Members.Count);
                                for (int a = 0; a < league.Members.Count; a++)
                                {
                                    int memberId = league.Members[a];
                                    confSizeBandByCamp[memberId] = sizeBand;
                                    polityTagByCamp[memberId] = league.Id;
                                    for (int b = a + 1; b < league.Members.Count; b++)
                                        AddMutualDiplomacy(memberId, league.Members[b]);
                                }
                            }
                        }
                        if (w.Polities.Offers != null)
                        {
                            for (int i = 0; i < w.Polities.Offers.Count; i++)
                            {
                                var offer = w.Polities.Offers[i];
                                if (offer != null) AddMutualDiplomacy(offer.FromCamp, offer.ToCamp);
                            }
                        }
                    }
                    if (lockedOrders != null)
                    {
                        for (int i = 0; i < lockedOrders.Count; i++)
                        {
                            var ord = lockedOrders[i];
                            if (ord == null) continue;
                            if (ord.Kind == OrderKind.ProposeConfederacy || ord.Kind == OrderKind.ProposePatronage || ord.Kind == OrderKind.RenegotiateOrSecede)
                                AddMutualDiplomacy(ord.Entity, ord.Target);
                            else if (ord.Kind == OrderKind.DemandTribute)
                                AddMutualDiplomacy(ord.Entity, ord.Target, skipIfBRelocated: true);
                        }
                    }
                    if (diplomaticPartnersBySociety != null)
                        foreach (var pair in diplomaticPartnersBySociety)
                            pair.Value.Sort();
                }
            }
            var updates = execution.Map(societies, s =>
            {
                var vision = new HashSet<int>();
                var explore = new HashSet<int>();
                if (sources.TryGetValue(s.Id, out var origins))
                    foreach (var origin in origins)
                    {
                        vision.UnionWith(map.Radius(origin[0], radius));
                        if (origin[1] > radius) explore.UnionWith(map.Radius(origin[0], origin[1]));
                    }
                explore.UnionWith(vision);
                HashSet<int> scoutVision = null;
                if (warfare && scoutSources != null && scoutSources.TryGetValue(s.Id, out var scouts))
                {
                    scoutVision = new HashSet<int>();
                    for (int i = 0; i < scouts.Count; i++)
                        scoutVision.UnionWith(map.Radius(scouts[i], radius));
                }
                var seen = new List<Sighting>();
                foreach (int tile in vision)
                    if (campsByTile.TryGetValue(tile, out var here))
                    {
                        var source = scoutVision != null && scoutVision.Contains(tile) ? ContactSource.Scout : ContactSource.Sighting;
                        foreach (var c in here)
                            if (c.SocietyId != s.Id)
                                seen.Add(new Sighting { Camp = c.Id, Owner = c.Player, Tile = tile, Source = source, DirectVision = true });
                    }
                if (chalcolithic && activeCampsBySociety.TryGetValue(s.Id, out var myCamps))
                {
                    HashSet<int> coarseTiles = null;
                    foreach (int tile in explore)
                    {
                        if (vision.Contains(tile)) continue;
                        if (campsByTile.TryGetValue(tile, out var here))
                        {
                            foreach (var c in here)
                                if (c.SocietyId != s.Id && c.IsVillage)
                                {
                                    seen.Add(new Sighting { Camp = c.Id, Owner = c.Player, Tile = tile, Source = ContactSource.Sighting, DirectVision = false });
                                    (coarseTiles ??= new HashSet<int>()).Add(tile);
                                }
                        }
                    }
                    HashSet<int> corridorTiles = null;
                    for (int i = 0; i < myCamps.Count; i++)
                    {
                        var c = myCamps[i];
                        if (riverContactRange > 0 && corridors.HasRiver(c.Tile))
                        {
                            if (corridorTiles == null) corridorTiles = new HashSet<int>();
                            corridors.CollectRiverCorridorTiles(w, c.Tile, riverContactRange, CopperEconomy.MaxRiverEdgesVisited, corridorTiles);
                        }
                        if (sailingContactRange > 0 && FishingEconomy.SailingEnabled(w, c) && corridors.IsCoastalShallows(c.Tile))
                        {
                            if (corridorTiles == null) corridorTiles = new HashSet<int>();
                            corridors.CollectSailingCorridorTiles(w, c.Tile, sailingContactRange, CopperEconomy.MaxCoastalVisit, corridorTiles);
                        }
                    }
                    if (corridorTiles != null)
                        foreach (int tile in corridorTiles)
                        {
                            if (vision.Contains(tile) || (coarseTiles != null && coarseTiles.Contains(tile))) continue;
                            if (campsByTile.TryGetValue(tile, out var here))
                                foreach (var c in here)
                                    if (c.SocietyId != s.Id)
                                        seen.Add(new Sighting { Camp = c.Id, Owner = c.Player, Tile = tile, Source = ContactSource.Sighting, DirectVision = false });
                        }
                    if (colonization && corridors != null && (colonyReconRiverRange > 0 || colonyReconSailingRange > 0))
                    {
                        HashSet<int> reconTiles = null;
                        for (int i = 0; i < myCamps.Count; i++)
                        {
                            var c = myCamps[i];
                            if (!c.IsVillage) continue;
                            if (colonyReconRiverRange > 0 && corridors.HasRiver(c.Tile))
                            {
                                reconTiles ??= new HashSet<int>();
                                corridors.CollectRiverCorridorTiles(w, c.Tile, colonyReconRiverRange, CopperEconomy.MaxRiverEdgesVisited, reconTiles);
                            }
                            if (colonyReconSailingRange > 0 && FishingEconomy.SailingEnabled(w, c) && corridors.IsCoastalShallows(c.Tile))
                            {
                                reconTiles ??= new HashSet<int>();
                                corridors.CollectSailingCorridorTiles(w, c.Tile, colonyReconSailingRange, CopperEconomy.MaxCoastalVisit, reconTiles);
                            }
                        }
                        if (reconTiles != null)
                            explore.UnionWith(reconTiles);
                    }
                }
                seen.Sort((a, b) => a.Camp.CompareTo(b.Camp));
                return new Update { Society = s, Tiles = explore.ToArray(), Vision = vision, Seen = seen.ToArray() };
            });
            int turn = w.Turn, expiry = w.Config.ContactExpiryTurns, forget = w.Config.ExploredMemoryTurns;
            foreach (var u in updates)
            {
                var memory = MemoryOf(w, u.Society);
                // Blocks stamped at the load turn (saves that predate decay) first, then this turn's marks, then forgetting.
                memory.Explored.StampUnstamped(turn);
                foreach (int tile in u.Tiles) memory.Explored.Add(tile, turn);
                foreach (var s in u.Seen)
                {
                    if (!warfare)
                    {
                        memory.Upsert(s.Camp, s.Owner, s.Tile, turn, ContactSource.Sighting);
                        continue;
                    }
                    var existing = memory.Find(s.Camp);
                    var source = existing != null && existing.Turn == turn
                        && (existing.Source == ContactSource.Raid || (!s.DirectVision && existing.Source == ContactSource.Trade))
                        ? existing.Source
                        : s.Source;
                    var contact = memory.UpsertAndGet(s.Camp, s.Owner, s.Tile, turn, source);
                    if (campsById.TryGetValue(s.Camp, out var targetCamp) && targetCamp.Population > 0)
                    {
                        domesticAnimalsByCamp.TryGetValue(targetCamp.Id, out int animals);
                        WarfareEconomy.PopulateIntel(w, contact, targetCamp, turn,
                            includeMilitary: s.DirectVision,
                            includeFortificationAndCopper: s.DirectVision,
                            domesticAnimals: animals);
                        if (polities) UpsertPolityIntelIndexed(contact, targetCamp, polityTagByCamp, overlordByCamp, confSizeBandByCamp);
                    }
                }
                if (polities && diplomaticPartnersBySociety != null && diplomaticPartnersBySociety.TryGetValue(u.Society.Id, out var partners))
                {
                    for (int i = 0; i < partners.Count; i++)
                    {
                        int partnerId = partners[i];
                        if (!campsById.TryGetValue(partnerId, out var partnerCamp) || partnerCamp.Population <= 0 || partnerCamp.SocietyId == u.Society.Id)
                            continue;
                        var existing = memory.Find(partnerId);
                        if (existing != null && existing.Turn == turn
                            && (existing.Source == ContactSource.Sighting || existing.Source == ContactSource.Scout || existing.Source == ContactSource.Raid || existing.Source == ContactSource.Trade))
                        {
                            UpsertPolityIntelIndexed(existing, partnerCamp, polityTagByCamp, overlordByCamp, confSizeBandByCamp);
                            continue;
                        }
                        var contact = memory.UpsertAndGet(partnerCamp.Id, partnerCamp.Player, partnerCamp.Tile, turn, ContactSource.Diplomacy);
                        domesticAnimalsByCamp.TryGetValue(partnerCamp.Id, out int animals);
                        WarfareEconomy.PopulateIntel(w, contact, partnerCamp, turn,
                            includeMilitary: false,
                            includeFortificationAndCopper: true,
                            domesticAnimals: animals);
                        UpsertPolityIntelIndexed(contact, partnerCamp, polityTagByCamp, overlordByCamp, confSizeBandByCamp);
                    }
                }
                // A recorded tile now in view without its camp means the camp moved away.
                foreach (var c in memory.Contacts)
                    if (c.Turn != turn && !c.Moved && u.Vision.Contains(c.Tile)) { c.Moved = true; c.Tile = -1; }
                memory.Contacts.RemoveAll(c => turn - c.Turn >= expiry);
                memory.Explored.Forget(turn, forget);
            }

            if (polities && chalcolithic && activeCampsBySociety != null)
            {
                const int maxRelaysPerPartner = 4;
                var preRelayContactsBySociety = new Dictionary<int, List<(int Camp, int Tile, int Owner)>>(societies.Length);
                var tradePartnersBySociety = new Dictionary<int, List<int>>();
                for (int si = 0; si < societies.Length; si++)
                {
                    var soc = societies[si];
                    if (soc?.Memory?.Contacts == null || soc.Memory.Contacts.Count == 0) continue;
                    var snap = new List<(int Camp, int Tile, int Owner)>(soc.Memory.Contacts.Count);
                    List<int> tradePartners = null;
                    for (int ci = 0; ci < soc.Memory.Contacts.Count; ci++)
                    {
                        var kc = soc.Memory.Contacts[ci];
                        if (kc == null || kc.Moved || kc.Tile < 0) continue;
                        snap.Add((kc.Camp, kc.Tile, kc.Owner));
                        if (kc.Turn == turn && kc.Source == ContactSource.Trade)
                        {
                            tradePartners ??= new List<int>(4);
                            tradePartners.Add(kc.Camp);
                        }
                    }
                    if (snap.Count > 0)
                    {
                        snap.Sort((a, b) => a.Camp.CompareTo(b.Camp));
                        preRelayContactsBySociety[soc.Id] = snap;
                    }
                    if (tradePartners != null && tradePartners.Count > 0)
                    {
                        tradePartners.Sort();
                        tradePartnersBySociety[soc.Id] = tradePartners;
                    }
                }

                var orderedSocieties = societies.OrderBy(soc => soc.Id).ToArray();
                var candidateRelays = new List<(int Dist, int Camp, Camp Target)>(8);
                var partnerSet = new HashSet<int>();
                var partnerList = new List<int>(8);
                for (int si = 0; si < orderedSocieties.Length; si++)
                {
                    var soc = orderedSocieties[si];
                    if (!activeCampsBySociety.TryGetValue(soc.Id, out var myCamps) || myCamps.Count == 0) continue;
                    partnerSet.Clear();
                    partnerList.Clear();
                    if (diplomaticPartnersBySociety != null && diplomaticPartnersBySociety.TryGetValue(soc.Id, out var dipPartners))
                        for (int i = 0; i < dipPartners.Count; i++)
                            if (partnerSet.Add(dipPartners[i])) partnerList.Add(dipPartners[i]);
                    if (tradePartnersBySociety.TryGetValue(soc.Id, out var trPartners))
                        for (int i = 0; i < trPartners.Count; i++)
                            if (partnerSet.Add(trPartners[i])) partnerList.Add(trPartners[i]);
                    if (partnerList.Count == 0) continue;
                    partnerList.Sort();

                    var memory = MemoryOf(w, soc);
                    bool anyMySailing = false;
                    for (int mc = 0; mc < myCamps.Count; mc++)
                        if (FishingEconomy.SailingEnabled(w, myCamps[mc])) { anyMySailing = true; break; }

                    for (int pi = 0; pi < partnerList.Count; pi++)
                    {
                        int partnerId = partnerList[pi];
                        if (!campsById.TryGetValue(partnerId, out var partnerCamp) || partnerCamp.Population <= 0 || partnerCamp.SocietyId == soc.Id)
                            continue;
                        if (!preRelayContactsBySociety.TryGetValue(partnerCamp.SocietyId, out var pContacts))
                            continue;
                        candidateRelays.Clear();
                        for (int ri = 0; ri < pContacts.Count; ri++)
                        {
                            var rk = pContacts[ri];
                            if (rk.Owner == soc.Player) continue;
                            if (!campsById.TryGetValue(rk.Camp, out var targetCamp) || targetCamp.Population <= 0
                                || targetCamp.SocietyId == soc.Id || targetCamp.Tile != rk.Tile)
                                continue;
                            var existing = memory.Find(rk.Camp);
                            if (existing != null && existing.Turn == turn && !existing.Moved)
                                continue;

                            int bestDist = int.MaxValue;
                            bool inRange = false;
                            for (int mc = 0; mc < myCamps.Count; mc++)
                            {
                                var myCamp = myCamps[mc];
                                if (myCamp.Id == rk.Camp) { inRange = false; break; }
                                int d = map.Distance(myCamp.Tile, rk.Tile);
                                bool sr = corridors != null && corridors.SameRiverBasin(myCamp.Tile, rk.Tile);
                                bool ss = anyMySailing && corridors != null && FishingEconomy.SailingEnabled(w, myCamp)
                                    && corridors.SharesSeaComponent(myCamp.Tile, rk.Tile);
                                int maxR = Math.Max(PolityEconomy.WealthTributeRange(w.Config, sr, ss),
                                    PolityEconomy.ConfederacyRange(w.Config, sr, ss));
                                if (d <= maxR)
                                {
                                    inRange = true;
                                    if (d < bestDist) bestDist = d;
                                }
                            }
                            if (inRange)
                                candidateRelays.Add((bestDist, rk.Camp, targetCamp));
                        }
                        if (candidateRelays.Count == 0) continue;
                        if (candidateRelays.Count > 1)
                            candidateRelays.Sort((a, b) => a.Dist != b.Dist ? a.Dist.CompareTo(b.Dist) : a.Camp.CompareTo(b.Camp));
                        int take = Math.Min(maxRelaysPerPartner, candidateRelays.Count);
                        for (int k = 0; k < take; k++)
                        {
                            var targetCamp = candidateRelays[k].Target;
                            var existing = memory.Find(targetCamp.Id);
                            if (existing != null && existing.Turn == turn && !existing.Moved)
                                continue;
                            var contact = memory.UpsertAndGet(targetCamp.Id, targetCamp.Player, targetCamp.Tile, turn, ContactSource.Diplomacy);
                            domesticAnimalsByCamp.TryGetValue(targetCamp.Id, out int animals);
                            WarfareEconomy.PopulateIntel(w, contact, targetCamp, turn,
                                includeMilitary: false,
                                includeFortificationAndCopper: false,
                                domesticAnimals: animals);
                            UpsertPolityIntelIndexed(contact, targetCamp, polityTagByCamp, overlordByCamp, confSizeBandByCamp);
                        }
                    }
                }
            }
        }

        private static void UpsertPolityIntelIndexed(SettlementContact contact, Camp target,
            Dictionary<int, int> polityTagByCamp, Dictionary<int, int> overlordByCamp, Dictionary<int, int> confSizeBandByCamp)
        {
            if (contact == null || target == null || target.Population <= 0) return;
            contact.PolityId = polityTagByCamp != null && polityTagByCamp.TryGetValue(target.Id, out int tag) ? tag : 0;
            contact.ObservedOverlordCamp = overlordByCamp != null && overlordByCamp.TryGetValue(target.Id, out int ov) ? ov : 0;
            contact.ObservedConfederacySizeBand = confSizeBandByCamp != null && confSizeBandByCamp.TryGetValue(target.Id, out int cb) ? cb : 0;
            contact.PatronBand = WarfareEconomy.ComputePatronBand(target);
        }

        // Slice C dated polity intelligence refresh (Docs/ChalcolithicSliceCContract.md §6.2).
        // Invoked strictly on real contact events (Sighting, Trade, Kin, Migration, Raid, Scout, Diplomacy);
        // unrefreshed contacts stay frozen and uncontacted camps are never peeked at.
        public static void UpsertPolityIntel(WorldState w, SettlementContact contact, Camp target)
        {
            if (w == null || contact == null || target == null || target.Population <= 0 || !PolityEconomy.Enabled(w))
                return;
            contact.PolityId = PolityEconomy.PolityTagOf(w, target.Id);
            int overlord = PolityEconomy.OverlordOf(w, target.Id);
            contact.ObservedOverlordCamp = overlord > 0 ? overlord : 0;
            var league = PolityEconomy.ConfederacyOf(w, target.Id);
            contact.ObservedConfederacySizeBand = league != null ? PolityEconomy.ComputeConfederacySizeBand(league.Members.Count) : 0;
            contact.PatronBand = WarfareEconomy.ComputePatronBand(target);
        }

        // Trade hook (called by later trade work): society learns the partner camp's
        // current location. Call once per direction. Societies before their first breakthrough remember nothing.
        public static void RecordTrade(WorldState w, Society society, Camp partner)
        {
            if (w == null || society == null || partner == null || !Remembers(society) || partner.SocietyId == society.Id) return;
            var contact = MemoryOf(w, society).UpsertAndGet(partner.Id, partner.Player, partner.Tile, w.Turn, ContactSource.Trade);
            if (WarfareEconomy.Enabled(w) && partner.Population > 0)
            {
                WarfareEconomy.PopulateIntel(w, contact, partner, w.Turn, includeMilitary: false, includeFortificationAndCopper: true);
                if (PolityEconomy.Enabled(w)) UpsertPolityIntel(w, contact, partner);
            }
        }

        // Migration hook (WP10b): people moved between two known settlements, so each Society learns the other camp's
        // current location. Call once per direction. Societies before their first breakthrough remember nothing.
        public static void RecordMigration(WorldState w, Society society, Camp other)
        {
            if (!Remembers(society) || other.SocietyId == society.Id) return;
            var contact = MemoryOf(w, society).UpsertAndGet(other.Id, other.Player, other.Tile, w.Turn, ContactSource.Migration);
            if (PolityEconomy.Enabled(w) && other.Population > 0)
                UpsertPolityIntel(w, contact, other);
        }

        // Kin hook (called by later fission work). The daughter receives a plain copy of
        // the parent's explored tiles and contacts taken at fission (O(explored blocks +
        // contacts) once per fission; a copy-on-write share would save that memory but
        // needs ownership tracking for little gain at fission frequency), then parent and
        // daughter record each other's camps as kin.
        public static void RecordKin(WorldState w, Society parent, Society daughter, Camp parentCamp, Camp daughterCamp)
        {
            bool warfare = WarfareEconomy.Enabled(w);
            bool polities = PolityEconomy.Enabled(w);
            if (Remembers(parent))
            {
                var parentMemory = MemoryOf(w, parent);
                if (Remembers(daughter))
                {
                    var copy = parentMemory.Clone();
                    copy.Contacts.RemoveAll(c => c.Camp == daughterCamp.Id || c.Camp == parentCamp.Id);
                    daughter.Memory = copy;
                }
                var daughterContact = parentMemory.UpsertAndGet(daughterCamp.Id, daughterCamp.Player, daughterCamp.Tile, w.Turn, ContactSource.Kin);
                if (warfare && daughterCamp.Population > 0)
                {
                    WarfareEconomy.PopulateIntel(w, daughterContact, daughterCamp, w.Turn, includeMilitary: true, includeFortificationAndCopper: true);
                    if (polities) UpsertPolityIntel(w, daughterContact, daughterCamp);
                }
            }
            if (Remembers(daughter))
            {
                var parentContact = MemoryOf(w, daughter).UpsertAndGet(parentCamp.Id, parentCamp.Player, parentCamp.Tile, w.Turn, ContactSource.Kin);
                if (warfare && parentCamp.Population > 0)
                {
                    WarfareEconomy.PopulateIntel(w, parentContact, parentCamp, w.Turn, includeMilitary: true, includeFortificationAndCopper: true);
                    if (polities) UpsertPolityIntel(w, parentContact, parentCamp);
                }
            }
        }

        // Raid hook (Slice B): an active contact raid identifies the other settlement and refreshes
        // all dated qualitative intelligence bands even outside vision radius (never leaks raw M or exact stocks).
        public static void RecordRaid(WorldState w, Society observer, Camp other)
        {
            if (w == null || observer == null || other == null || !WarfareEconomy.Enabled(w)) return;
            if (!Remembers(observer) || other.SocietyId == observer.Id) return;
            var contact = MemoryOf(w, observer).UpsertAndGet(other.Id, other.Player, other.Tile, w.Turn, ContactSource.Raid);
            if (other.Population > 0)
            {
                WarfareEconomy.PopulateIntel(w, contact, other, w.Turn, includeMilitary: true, includeFortificationAndCopper: true);
                if (PolityEconomy.Enabled(w)) UpsertPolityIntel(w, contact, other);
            }
        }

        // Diplomacy hook (Slice C): bilateral diplomatic contact refreshes dated qualitative intelligence
        // and public polity affiliation bands (never leaks exact foreign stocks, troops, or continuous loyalty).
        public static void RecordDiplomacy(WorldState w, Society observer, Camp other)
        {
            if (w == null || observer == null || other == null || !PolityEconomy.Enabled(w)) return;
            if (!Remembers(observer) || other.SocietyId == observer.Id) return;
            var contact = MemoryOf(w, observer).UpsertAndGet(other.Id, other.Player, other.Tile, w.Turn, ContactSource.Diplomacy);
            if (other.Population > 0)
            {
                WarfareEconomy.PopulateIntel(w, contact, other, w.Turn, includeMilitary: false, includeFortificationAndCopper: true);
                UpsertPolityIntel(w, contact, other);
            }
        }

        // Read side for observations: remembered static geography outside current
        // vision, and the contact snapshots. Both are empty without memory.
        internal static RememberedTileObservation[] Remembered(WorldState w, Society s, HashSet<int> visible)
        {
            if (s.Memory == null) return Array.Empty<RememberedTileObservation>();
            var corners = new HexCorners(w.Config.Width, w.Config.Height);
            return s.Memory.Explored.Tiles().Where(t => !visible.Contains(t)).OrderBy(t => t).Select(t => new RememberedTileObservation(w, w.Tiles[t], corners)).ToArray();
        }
        internal static SettlementContactObservation[] Contacts(Society s)
            => s.Memory == null ? Array.Empty<SettlementContactObservation>() : s.Memory.Contacts.Select(c => new SettlementContactObservation(c)).ToArray();
        internal static SettlementContactObservation[] Contacts(WorldState w, Camp observer)
        {
            var s = observer?.People;
            if (s?.Memory == null || s.Memory.Contacts.Count == 0)
                return Array.Empty<SettlementContactObservation>();
            if (!WarfareEconomy.Enabled(w) || w.Tiles == null || observer.Tile < 0 || observer.Tile >= w.Tiles.Length)
                return Contacts(s);
            var corridors = TradeCorridorIndex.For(w);
            var ch = w.Config.Chalcolithic;
            bool sailingEnabled = FishingEconomy.SailingEnabled(w, observer);
            int riverMax = ch.BaseRaidRange + ch.RiverRaidRangeBonus;
            int sailingMax = ch.BaseRaidRange + ch.SailingRaidRangeBonus;
            if (PolityEconomy.Enabled(w))
            {
                riverMax = Math.Max(riverMax, Math.Max(PolityEconomy.WealthTributeRange(w.Config, true, false), PolityEconomy.ConfederacyRange(w.Config, true, false)));
                sailingMax = Math.Max(sailingMax, Math.Max(PolityEconomy.WealthTributeRange(w.Config, false, true), PolityEconomy.ConfederacyRange(w.Config, false, true)));
            }
            var result = new SettlementContactObservation[s.Memory.Contacts.Count];
            for (int i = 0; i < s.Memory.Contacts.Count; i++)
            {
                var c = s.Memory.Contacts[i];
                bool river = false, sailing = false;
                if (!c.Moved && c.Tile >= 0 && c.Tile < w.Tiles.Length)
                {
                    int hexDist = w.Map.Distance(observer.Tile, c.Tile);
                    river = corridors.SameRiverBasin(observer.Tile, c.Tile) && hexDist <= riverMax;
                    sailing = sailingEnabled && corridors.SharesSeaComponent(observer.Tile, c.Tile) && hexDist <= sailingMax;
                }
                result[i] = new SettlementContactObservation(c, river, sailing);
            }
            return result;
        }

        public struct Footprint { public int Societies, Blocks, Tiles, Contacts; public long Bytes; }
        // Transient measurement only; never saved or read by the simulation.
        public static Footprint Measure(WorldState w)
        {
            var f = new Footprint();
            foreach (var s in w.Societies.Where(s => s.Memory != null))
            { f.Societies++; f.Blocks += s.Memory.Explored.Chunks.Count; f.Tiles += s.Memory.Explored.Count; f.Contacts += s.Memory.Contacts.Count; f.Bytes += s.Memory.Explored.ApproximateBytes + 32L * s.Memory.Contacts.Count; }
            return f;
        }
    }
}
