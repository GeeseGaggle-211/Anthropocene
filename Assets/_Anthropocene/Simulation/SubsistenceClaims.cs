using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    [Serializable]
    public sealed class SubsistenceSettings
    {
        public bool ClaimsEnabled = true, NetmakingEnabled = true, DairyingEnabled = true;
        // Optional revision switches: absent saved fields retain the original rules.
        [System.Runtime.Serialization.OptionalField] public bool RelaxMobileCampSpacing, IdentifyVisibleFishingCrews, EfficientNetCrafting;
        [System.Runtime.Serialization.OptionalField] public bool GrowthAwareCampMobility;
        public double NetHarvestMultiplier = 1.5, NetFiber = .5;
        public double DairyFoodMultiplier = 1.5, MilkingLaborShare = .2, DairyForageMultiplier = 1.15;
        public void Validate()
        {
            var values = new[] { NetHarvestMultiplier, NetFiber, DairyFoodMultiplier, MilkingLaborShare, DairyForageMultiplier };
            if (values.Any(v => double.IsNaN(v) || double.IsInfinity(v) || v < 0) ||
                NetHarvestMultiplier < 1 || DairyFoodMultiplier < 1 || DairyForageMultiplier < 1 || MilkingLaborShare >= 1)
                throw new ArgumentException("Invalid subsistence settings.");
        }
    }
    public enum SubsistenceResource { Fish, Pasture }
    [Serializable]
    public sealed class SubsistencePolicy
    {
        public int FishHomePercent = 70, PastureHomePercent = 70;
        public bool OveruseFish, OverusePasture, Automatic;
        public SubsistencePolicy Copy() => (SubsistencePolicy)MemberwiseClone();
        public int Percent(SubsistenceResource r) => r == SubsistenceResource.Fish ? FishHomePercent : PastureHomePercent;
        public bool Overuse(SubsistenceResource r) => r == SubsistenceResource.Fish ? OveruseFish : OverusePasture;
        public bool Valid => FishHomePercent >= 0 && FishHomePercent <= 100 && PastureHomePercent >= 0 && PastureHomePercent <= 100;
        public string Stamp => FishHomePercent + "," + PastureHomePercent + "," + OveruseFish + "," + OverusePasture + "," + Automatic;
    }
    [Serializable]
    public sealed class SubsistenceClaim
    {
        public int Tile, Camp, Percent;
        public SubsistenceResource Resource;
        public double Home, Common, Stock, Days;
        public SubsistenceClaim Copy() => (SubsistenceClaim)MemberwiseClone();
    }
    [Serializable]
    public sealed class SubsistenceReceipt
    {
        public int Tile, Claimant, Visitor;
        public SubsistenceResource Resource;
        public double Requested, Authorized, Realized, Excess;
        [System.Runtime.Serialization.OptionalField] public int PastureAgreement;
        [System.Runtime.Serialization.OptionalField] public double ContractedForage;
        [System.Runtime.Serialization.OptionalField] public bool SeasonalPasture;
        public bool Detected;
        public SubsistenceReceipt Copy() => (SubsistenceReceipt)MemberwiseClone();
    }
    [Serializable]
    public sealed class SubsistenceGrievance
    {
        public int Visitor;
        public SubsistenceResource Resource;
        public double Amount, LastDays;
        public SubsistenceGrievance Copy() => (SubsistenceGrievance)MemberwiseClone();
    }
    public static class SubsistenceClaims
    {
        public static int MobileSpacing(SimulationConfig config) => config.Subsistence?.RelaxMobileCampSpacing == true
            ? 1 : Math.Max(1, config.MinimumCampSpacing);
        public static bool Enabled(WorldState w) => w?.Config.Subsistence?.ClaimsEnabled == true;
        private static double Stock(EcologyView v, SubsistenceResource r) => Math.Max(0, r == SubsistenceResource.Fish ? v.Food : v.PotentialFood);
        private static double Amount(Demand d, SubsistenceResource r) => r == SubsistenceResource.Fish ? d.Food : d.PotentialFood;
        private static void Set(Demand d, SubsistenceResource r, double v) { if (r == SubsistenceResource.Fish) d.Food = v; else d.PotentialFood = v; }
        public static SubsistencePolicy Policy(Camp c) => c.SubsistencePolicy ?? new SubsistencePolicy();

        // Pure, owner-local policy. Each resource responds to its own prior shortfall,
        // with civic direction and successful cooperation as bounded modifiers.
        public static SubsistencePolicy ChoosePolicy(WorldState w, Camp c, SubsistencePolicy prior, PlanningIndex index = null)
        {
            var p = (prior ?? new SubsistencePolicy()).Copy();
            if (!Enabled(w) || !p.Automatic) return p;
            double pressure = Numbers.Clamp(1 - c.FoodNeedsMetRatio, 0, 1);
            double cooperation = CivicCooperation.Signals(c).cooperation;
            double civic = CivicGovernance.Enabled(w.Config) ? c.CivicStratification : 0;
            int baseline = (int)Math.Round(Numbers.Clamp(60 + 25 * civic - 15 * cooperation + 30 * pressure, 0, 100));
            var last = index != null ? index.CampSubsistenceReceipts(c.Id) : w.History.LastOrDefault()?.SubsistenceReceipts?.ToArray();
            int Reserve(SubsistenceResource r)
            {
                var own = last?.Where(x => x.Visitor == c.Id && x.Resource == r).ToArray();
                double demand = own?.Sum(x => x.Requested) ?? 0, got = own?.Sum(x => x.Realized) ?? 0;
                return Math.Min(100, baseline + (demand > 0 ? (int)Math.Round(15 * Math.Max(0, 1 - got / demand)) : 0));
            }
            p.FishHomePercent = Reserve(SubsistenceResource.Fish); p.PastureHomePercent = Reserve(SubsistenceResource.Pasture);
            return p;
        }

        internal sealed class Entry
        {
            internal Demand Demand;
            internal SubsistenceClaim Claim;
            internal PastureAgreement Contract;
            internal int Camp;
            internal double Requested, Feasible, Authorized, HomeUsed;
            internal bool Overuse, Detected;
        }
        internal sealed class Batch
        {
            internal List<Entry> Entries = new List<Entry>();
            internal Dictionary<int, double> Supply = new Dictionary<int, double>();
            internal Dictionary<(int, SubsistenceResource), double> Renewal = new Dictionary<(int, SubsistenceResource), double>();
            internal Dictionary<int, HashSet<int>> Visible = new Dictionary<int, HashSet<int>>();
        }

        // Call only at the resolution boundary, after accepted movement. Read paths
        // never acquire claims. Incumbency is a recognition rule, not harvest priority.
        internal static void Recognize(WorldState w, double start)
        {
            if (!Enabled(w)) return;
            var old = (w.SubsistenceClaims ?? new List<SubsistenceClaim>()).ToDictionary(x => (x.Tile, x.Resource));
            var candidates = new Dictionary<(int, SubsistenceResource), List<Camp>>();
            foreach (var c in w.Camps.Where(c => c.IsVillage && c.Population > 0).OrderBy(c => c.Id))
            {
                foreach (int tile in w.Map.Radius(c.Tile, 1).Concat(c.LastSelectedFishingGrounds ?? new List<int>()).Distinct())
                {
                    var t = w.Tiles[tile];
                    if (!t.Aquatic && (!t.TraversableLand || w.Map.Distance(c.Tile, tile) > 1)) continue;
                    var key = (tile, t.Aquatic ? SubsistenceResource.Fish : SubsistenceResource.Pasture);
                    if (!candidates.TryGetValue(key, out var list)) candidates[key] = list = new List<Camp>();
                    list.Add(c);
                }
            }
            var next = new List<SubsistenceClaim>();
            foreach (var pair in candidates.OrderBy(x => x.Key.Item1).ThenBy(x => x.Key.Item2))
            {
                old.TryGetValue(pair.Key, out var prior);
                var camp = pair.Value.FirstOrDefault(c => c.Id == prior?.Camp) ?? pair.Value
                    .OrderBy(c => w.Map.Distance(c.Tile, pair.Key.Item1)).ThenBy(c => c.Id).First();
                int percent = Policy(camp).Percent(pair.Key.Item2);
                double stock = Stock(LazyEcology.ProjectEcology(w, pair.Key.Item1, start), pair.Key.Item2);
                var claim = prior?.Camp == camp.Id ? prior : new SubsistenceClaim
                    { Tile = pair.Key.Item1, Resource = pair.Key.Item2, Camp = camp.Id, Percent = percent,
                      Stock = stock, Home = stock * percent / 100, Common = stock * (100 - percent) / 100 };
                if (claim.Percent != percent)
                { claim.Home = stock * percent / 100; claim.Common = stock - claim.Home; claim.Percent = percent; }
                else
                {
                    double gain = Math.Max(0, stock - claim.Stock);
                    claim.Home += gain * percent / 100; claim.Common += gain * (100 - percent) / 100;
                    Cap(claim, stock);
                }
                claim.Stock = stock; claim.Days = start; next.Add(claim);
            }
            w.SubsistenceClaims = next;
        }
        private static void Cap(SubsistenceClaim claim, double stock)
        {
            double sum = claim.Home + claim.Common;
            if (sum > stock && sum > 0) { claim.Home *= stock / sum; claim.Common *= stock / sum; }
        }

        // Proportional weights are locally feasible effective demand. The lawful
        // split is retained separately even when an actor deliberately exceeds it.
        internal static Batch Prepare(WorldState w, List<Demand> demands, double start, double days,
            Func<int, Demand[], TileEcologyResult> preview)
        {
            var batch = new Batch();
            if (!Enabled(w)) return batch;
            Recognize(w, start);
            var sites = w.SubsistenceClaims.ToDictionary(x => (x.Tile, x.Resource));
            var contracts=(w.PastureAgreements??new List<PastureAgreement>()).Where(a=>a.StartDays<=start&&a.EndDays>start).ToDictionary(a=>a.Id);
            var camps = w.Camps.ToDictionary(c => c.Id);
            var herds = w.Herds.ToDictionary(h => h.Id);
            var hunters = w.Hunters.ToDictionary(h => h.Id);
            var sight = new PlanningIndex(w);
            int Actor(Demand d) => d.Kind == "Herd" ? (herds.TryGetValue(d.Entity, out var h) ? h.DomesticCamp : -1)
                : d.Kind == "Fishing" || d.Kind == "Foraging" ? (hunters.TryGetValue(d.Entity, out var hunter) ? hunter.SourceCamp : -1) : d.Entity;
            var demandsByTile = demands.GroupBy(d => d.Tile).ToDictionary(g => g.Key, g => g.ToArray());
            foreach (var group in demandsByTile.OrderBy(g => g.Key))
            {
                var resource = w.Tiles[group.Key].Aquatic ? SubsistenceResource.Fish : SubsistenceResource.Pasture;
                var all = group.Value.OrderBy(d => d.Entity).ThenBy(d => d.Kind, StringComparer.Ordinal).ToArray();
                double requested = all.Sum(d => Amount(d, resource));
                if (requested <= 0) continue;
                var physical = preview(group.Key, all);
                double supply = physical.Transfers.Sum(t => resource == SubsistenceResource.Fish ? t.Food : t.PotentialFood);
                batch.Supply[group.Key] = supply;
                sites.TryGetValue((group.Key, resource), out var claim);
                if (claim != null)
                {
                    // Annual/coupled flow may replace harvested material during the
                    // horizon. Legacy land recovery is available next turn only.
                    double renewal = resource == SubsistenceResource.Fish ? physical.GrossNaturalFoodInput + physical.ManagedRenewalInput
                        : w.Config.AnnualLandFoodEnabled ? physical.GrossNaturalFoodInput + physical.GrossNaturalNonfoodInput + physical.ManagedRenewalInput : 0;
                    batch.Renewal[(claim.Tile, resource)] = renewal;
                }
                var demandByActor = all.GroupBy(Actor).ToDictionary(g => g.Key, g => g.Sum(d => Amount(d, resource)));
                foreach (var d in all.Where(d => Amount(d, resource) > 0))
                {
                    int actor = Actor(d);
                    var entry = new Entry { Demand = d, Claim = claim, Camp = actor, Requested = Amount(d, resource),
                        Feasible = Amount(d, resource) * Math.Min(1, supply / Math.Max(1e-12, demandByActor[actor])) };
                    entry.Authorized = entry.Feasible;
                    if(PastureEconomy.Enabled(w)&&resource==SubsistenceResource.Pasture&&d.SeasonalPasture&&
                        contracts.TryGetValue(d.PastureAgreement,out var contract)&&contract.Visitor==actor&&contract.Host==claim?.Camp&&
                        camps.TryGetValue(actor,out var fundedVisitor)&&fundedVisitor.PastureRuntime?.Agreement?.Id==contract.Id)
                        entry.Contract=contract;
                    if (claim != null && actor >= 0 && camps.TryGetValue(actor, out var visitor))
                    {
                        entry.Overuse = actor != claim.Camp && Policy(visitor).Overuse(resource);
                        if (!batch.Visible.TryGetValue(claim.Camp, out var visible))
                            batch.Visible[claim.Camp] = visible = sight.VisibleCached(camps[claim.Camp].Player);
                        // Actual fish harvest identifies the visible party across resident,
                        // hunter and passive paths. Positive realization is checked at Commit.
                        entry.Detected = visible.Contains(d.Tile) && (visible.Contains(visitor.Tile) ||
                            w.Config.Subsistence.IdentifyVisibleFishingCrews && resource == SubsistenceResource.Fish);
                    }
                    batch.Entries.Add(entry);
                }
            }
            var entriesByTile = batch.Entries.GroupBy(e => e.Demand.Tile).ToDictionary(g => g.Key, g => g.ToArray());
            var territories = w.SubsistenceClaims.GroupBy(x => (x.Camp, x.Resource)).ToDictionary(g => g.Key, g => g.ToArray());
            foreach (var group in batch.Entries.Where(e => e.Claim != null && e.Camp >= 0)
                .GroupBy(e => (e.Claim.Camp, e.Claim.Resource)))
            {
                var territory = territories[group.Key];
                double home = territory.Sum(x => x.Home), common = territory.Sum(x => x.Common);
                var entries = group.ToArray();
                int[] tiles = entries.Select(e => e.Demand.Tile).Distinct().OrderBy(id => id).ToArray();
                double fraction = territory[0].Percent / 100.0;
                double upper = territory.Sum(c => batch.Renewal.TryGetValue((c.Tile, c.Resource), out double v) ? v : 0);
                void Grant(double renewal)
                {
                    var remaining = tiles.ToDictionary(id => id, id => batch.Supply[id]);
                    foreach(var e in entries){e.HomeUsed=0;e.Authorized=0;}
                    double reserved=home+fraction*renewal;
                    foreach(var contract in entries.Where(e=>e.Contract!=null).GroupBy(e=>e.Contract.Id).OrderBy(g=>g.Key))
                    {
                        var contracted=contract.ToArray();var agreement=contracted[0].Contract;
                        double cap=Math.Min(reserved,Math.Min(contracted.Min(e=>e.Demand.PastureAllowance),Math.Max(0,agreement.ForageAllowance-agreement.UsedForage)));
                        Allocate(contracted,e=>e.Feasible,cap,remaining,(e,v)=>{e.HomeUsed=v;e.Authorized=v;});
                        reserved=Math.Max(0,reserved-contracted.Sum(e=>e.HomeUsed));
                    }
                    Allocate(entries.Where(e=>e.Camp==e.Claim.Camp).ToArray(), e => e.Feasible, reserved, remaining,
                        (e, v) => { e.HomeUsed = v; e.Authorized = v; });
                    Allocate(entries, e => Math.Max(0, e.Feasible - e.HomeUsed), common + (1 - fraction) * renewal, remaining,
                        (e, v) => e.Authorized += v);
                }
                double granted = 0;
                Grant(0);
                var openingAuthorization = entries.Select(e => e.Authorized).ToArray();
                Grant(upper);
                bool renewalNeeded = entries.Where((e, i) => Math.Abs(e.Authorized - openingAuthorization[i]) > 1e-10).Any();
                if (upper > 1e-10 && renewalNeeded)
                {
                    // Gross forcing is only a search bound. Credits must be
                    // backed by actual net regeneration under the allowed plan.
                    // Otherwise visitors could spend home stock that merely had
                    // the potential to regrow. These are pure capacity probes;
                    // only the caller's final integration commits ecology.
                    var clones = tiles.SelectMany(id => demandsByTile[id]).ToDictionary(d => d, d => new Demand
                    { Tile = d.Tile, Entity = d.Entity, Kind = d.Kind, Manufacturing = d.Manufacturing,
                      Food = d.Food, PotentialFood = d.PotentialFood, Freshwater = d.Freshwater, ImpactMultiplier = d.ImpactMultiplier });
                    var trials = tiles.ToDictionary(id => id, id => demandsByTile[id].Select(d => clones[d]).ToArray());
                    double RealRenewal()
                    {
                        double renewal = 0;
                        foreach (int id in tiles)
                        {
                            foreach (var e in entriesByTile[id])
                                Set(clones[e.Demand], group.Key.Resource, e.Overuse || e.Camp < 0 ? e.Feasible : e.Authorized);
                            var balance = preview(id, trials[id]).Balance;
                            renewal += Math.Max(0, group.Key.Resource == SubsistenceResource.Fish
                                ? balance.FoodRecharge - balance.FoodOverflow : balance.BiomassRecharge - balance.BiomassOverflow);
                        }
                        return renewal;
                    }
                    double lo = 0, hi = upper;
                    Grant(hi);
                    if (hi <= RealRenewal()) lo = hi;
                    else for (int iteration = 0; iteration < 24; iteration++)
                    {
                        double mid = (lo + hi) * .5; Grant(mid);
                        if (mid <= RealRenewal()) lo = mid; else hi = mid;
                    }
                    granted = lo;
                }
                Grant(granted);
                foreach (var c in territory)
                {
                    double share = batch.Renewal.TryGetValue((c.Tile, c.Resource), out double gross) && upper > 0 ? gross / upper : 0;
                    double renewal = granted * share;
                    if (batch.Renewal.ContainsKey((c.Tile, c.Resource))) batch.Renewal[(c.Tile, c.Resource)] = renewal;
                    c.Home += renewal * fraction; c.Common += renewal * (1 - fraction);
                }
            }
            foreach (var e in batch.Entries)
            {
                var r = w.Tiles[e.Demand.Tile].Aquatic ? SubsistenceResource.Fish : SubsistenceResource.Pasture;
                Set(e.Demand, r, e.Overuse || e.Camp < 0 ? e.Feasible : e.Authorized);
            }
            return batch;
        }

        // Capped proportional water filling. Local saturation releases unused
        // common allowance to other feasible sites in the same territory. A fixed
        // numerical solve is independent of time, map area and population.
        private static void Allocate(Entry[] entries, Func<Entry, double> demand, double budget,
            Dictionary<int, double> remaining, Action<Entry, double> award)
        {
            var byTile = entries.GroupBy(e => e.Demand.Tile).ToDictionary(g => g.Key, g => g.ToArray());
            var totals = byTile.ToDictionary(p => p.Key, p => p.Value.Sum(demand));
            double all = totals.Values.Sum();
            double lo = all > 0 ? Math.Min(1, budget / all) : 0, hi = 1;
            if (totals.Any(p => p.Value * lo > remaining[p.Key]))
            {
                if (totals.Sum(p => Math.Min(remaining[p.Key], p.Value)) <= budget) lo = 1;
                else for (int i = 0; i < 48; i++)
                {
                    double mid = (lo + hi) * .5;
                    double total = totals.Sum(p => Math.Min(remaining[p.Key], p.Value * mid));
                    if (total > budget) hi = mid; else lo = mid;
                }
            }
            foreach (var pair in byTile)
            {
                double total = totals[pair.Key];
                double used = Math.Min(remaining[pair.Key], total * lo);
                foreach (var e in pair.Value) award(e, total > 0 ? used * demand(e) / total : 0);
                remaining[pair.Key] = Math.Max(0, remaining[pair.Key] - used);
            }
        }

        internal static void Commit(WorldState w, Batch batch, IReadOnlyList<TileEcologyResult> results, TurnRecord record, double end)
        {
            if (!Enabled(w)) return;
            var receipts = results.SelectMany(x => x.Transfers).GroupBy(t => (t.Tile, t.Entity, t.Kind))
                .ToDictionary(g => g.Key, g => (Food: g.Sum(t => t.Food), Forage: g.Sum(t => t.PotentialFood)));
            var requested = batch.Entries.GroupBy(e => (e.Demand.Tile, e.Demand.Entity, e.Demand.Kind))
                .ToDictionary(g => g.Key, g => g.Sum(e => Amount(e.Demand, w.Tiles[e.Demand.Tile].Aquatic ? SubsistenceResource.Fish : SubsistenceResource.Pasture)));
            record.SubsistenceReceipts = new List<SubsistenceReceipt>();
            var use = new Dictionary<(int, SubsistenceResource), (double home, double common)>();
            var camps = w.Camps.ToDictionary(c => c.Id);
            foreach (var e in batch.Entries)
            {
                var resource = w.Tiles[e.Demand.Tile].Aquatic ? SubsistenceResource.Fish : SubsistenceResource.Pasture;
                var key = (e.Demand.Tile, e.Demand.Entity, e.Demand.Kind);
                receipts.TryGetValue(key, out var receipt);
                double total = resource == SubsistenceResource.Fish ? receipt.Food : receipt.Forage;
                double realized = requested[key] > 0 ? total * Amount(e.Demand, resource) / requested[key] : 0;
                if (e.Claim != null)
                {
                    var territory = (e.Claim.Camp, resource);
                    use.TryGetValue(territory, out var used);
                    double home = e.Camp == e.Claim.Camp || e.Contract!=null ? Math.Min(realized, e.HomeUsed) : 0;
                    use[territory] = (used.home + home, used.common + realized - home);
                }
                if (e.Camp < 0) continue;
                var r = new SubsistenceReceipt { Tile = e.Demand.Tile, Claimant = e.Claim?.Camp ?? -1,
                    Visitor = e.Camp, Resource = resource, Requested = e.Requested, Authorized = e.Authorized, Realized = realized,
                    Excess = e.Overuse ? Math.Max(0, realized - e.Authorized) : 0, Detected = e.Detected && realized > 1e-8,
                    SeasonalPasture=e.Demand.SeasonalPasture,PastureAgreement=e.Contract?.Id??0,ContractedForage=e.Contract!=null?Math.Min(realized,e.HomeUsed):0 };
                record.SubsistenceReceipts.Add(r);
                if (r.Excess > 1e-8 && r.Detected)
                {
                    var c = camps[r.Claimant];
                    c.SubsistenceGrievances ??= new List<SubsistenceGrievance>();
                    var g = c.SubsistenceGrievances.FirstOrDefault(x => x.Visitor == r.Visitor && x.Resource == r.Resource);
                    if (g == null) { g = new SubsistenceGrievance { Visitor = r.Visitor, Resource = r.Resource }; c.SubsistenceGrievances.Add(g); }
                    g.Amount += r.Excess; g.LastDays = end;
                    c.SubsistenceGrievances = c.SubsistenceGrievances.OrderByDescending(x => x.LastDays).ThenBy(x => x.Visitor)
                        .ThenBy(x => x.Resource).Take(64).ToList();
                }
            }
            var resultsByTile = results.ToDictionary(r => r.Balance.Tile);
            foreach (var group in w.SubsistenceClaims.GroupBy(c => (c.Camp, c.Resource)))
            {
                use.TryGetValue(group.Key, out var used);
                double home = Math.Max(0, group.Sum(c => c.Home) - used.home);
                double common = group.Sum(c => c.Common) - used.common;
                // Unlawful/wild extraction can consume reserved physical stock.
                if (common < 0) { home = Math.Max(0, home + common); common = 0; }
                var closing = group.ToDictionary(c => c.Tile, c => Stock(LazyEcology.ProjectEcology(w, c.Tile, end), c.Resource));
                double stock = closing.Values.Sum();
                // Unused sites and harvest-first recovery accrue only actual net
                // additions; active coupled forcing was already credited above.
                double gain = group.Sum(c => batch.Renewal.ContainsKey((c.Tile, c.Resource)) &&
                    (c.Resource == SubsistenceResource.Fish || w.Config.AnnualLandFoodEnabled) ? 0
                    : resultsByTile.TryGetValue(c.Tile, out var physical) ? Math.Max(0, c.Resource == SubsistenceResource.Fish
                        ? physical.Balance.FoodRecharge : physical.Balance.BiomassRecharge)
                    : Math.Max(0, closing[c.Tile] - c.Stock));
                double fraction = group.First().Percent / 100.0;
                home += gain * fraction; common += gain * (1 - fraction);
                // Capital can expose previously inaccessible fish; initialize
                // rights to that new accessibility once, without making stock.
                double unassigned = Math.Max(0, stock - home - common);
                home += unassigned * fraction; common += unassigned * (1 - fraction);
                double scale = home + common > stock ? stock / Math.Max(1e-12, home + common) : 1;
                foreach (var c in group)
                {
                    c.Stock = closing[c.Tile]; c.Home = stock > 0 ? home * scale * c.Stock / stock : 0;
                    c.Common = stock > 0 ? common * scale * c.Stock / stock : 0; c.Days = end;
                }
            }
        }

        public static SubsistenceClaim[] ObserveClaims(WorldState w, int player, HashSet<int> visible, PlanningIndex index = null)
            => !Enabled(w) ? Array.Empty<SubsistenceClaim>() : (index ?? new PlanningIndex(w)).VisibleSubsistenceClaims(visible).Select(c => new SubsistenceClaim
                { Tile = c.Tile, Camp = c.Camp, Resource = c.Resource, Percent = c.Percent }).ToArray();
        public static SubsistenceReceipt[] ObserveReceipts(WorldState w, int player, PlanningIndex index = null)
        {
            if (!Enabled(w)) return Array.Empty<SubsistenceReceipt>();
            index ??= new PlanningIndex(w);
            var own = index.OwnCamps(player).Select(c => c.Id).ToHashSet();
            return index.OwnSubsistenceReceipts(player).OrderBy(r => r.Tile).ThenBy(r => r.Visitor).ThenBy(r => r.Resource)
                .Select(r =>
                {
                    var copy = r.Copy();
                    // An observed extraction is not permission to disclose the
                    // visitor's unfulfilled private work or planning request.
                    if (!own.Contains(r.Visitor)) copy.Requested = copy.Authorized = 0;
                    return copy;
                }).ToArray();
        }
        internal static void Validate(WorldState w)
        {
            foreach (var c in w.Camps)
            {
                if (c.SubsistencePolicy != null && !c.SubsistencePolicy.Valid) throw new ArgumentException("Invalid subsistence policy.");
                if (c.SubsistenceGrievances != null && (c.SubsistenceGrievances.Count > 64 ||
                    c.SubsistenceGrievances.Any(g => g == null || g.Visitor < 0 || !Enum.IsDefined(typeof(SubsistenceResource), g.Resource) ||
                        new[] { g.Amount, g.LastDays }.Any(v => double.IsNaN(v) || double.IsInfinity(v) || v < 0) || g.LastDays > w.Days + 1e-8) ||
                    c.SubsistenceGrievances.GroupBy(g => (g.Visitor, g.Resource)).Any(g => g.Count() > 1)))
                    throw new ArgumentException("Invalid subsistence grievance memory.");
            }
            var claims = w.SubsistenceClaims;
            if (claims == null) return;
            var campIds = w.Camps.Select(c => c.Id).ToHashSet();
            if (claims.Any(c => c == null || c.Tile < 0 || c.Tile >= w.Tiles.Length || !Enum.IsDefined(typeof(SubsistenceResource), c.Resource) ||
                !campIds.Contains(c.Camp) || c.Percent < 0 || c.Percent > 100 || c.Days > w.Days + 1e-8 ||
                (c.Resource == SubsistenceResource.Fish ? !w.Tiles[c.Tile].Aquatic : !w.Tiles[c.Tile].TraversableLand) || new[] { c.Home, c.Common, c.Stock, c.Days }.Any(v => double.IsNaN(v) || double.IsInfinity(v) || v < 0) ||
                c.Home + c.Common > c.Stock + 1e-6 * Math.Max(1, c.Stock)) || claims.GroupBy(c => (c.Tile, c.Resource)).Any(g => g.Count() != 1))
                throw new ArgumentException("Invalid subsistence claims.");
        }
    }
}
