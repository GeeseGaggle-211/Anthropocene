using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;

namespace Anthropocene.Simulation
{
    // Pure conservative terrestrial-food check. Foreign positions are public;
    // foreign population, inventory, roles and technology are never queried.
    internal sealed class SharedRelocationFood
    {
        private readonly struct TileClaimKey : IEquatable<TileClaimKey>
        {
            private readonly int tile, observerPlayer, excludeCampId, claimantId, count;
            private readonly long food0, imp0, food1, imp1;
            private readonly string kind0, kind1;
            private readonly bool mfg0, mfg1;

            internal TileClaimKey(int tile, int observerPlayer, int excludeCampId, int claimantId, Demand[] claims)
            {
                this.tile = tile;
                this.observerPlayer = observerPlayer;
                this.excludeCampId = excludeCampId;
                this.claimantId = claimantId;
                count = claims.Length;
                if (count >= 1)
                {
                    var d0 = claims[0];
                    food0 = BitConverter.DoubleToInt64Bits(d0.Food);
                    imp0 = BitConverter.DoubleToInt64Bits(d0.ImpactMultiplier);
                    kind0 = d0.Kind ?? "";
                    mfg0 = d0.Manufacturing;
                }
                else { food0 = 0; imp0 = 0; kind0 = ""; mfg0 = false; }
                if (count >= 2)
                {
                    var d1 = claims[1];
                    food1 = BitConverter.DoubleToInt64Bits(d1.Food);
                    imp1 = BitConverter.DoubleToInt64Bits(d1.ImpactMultiplier);
                    kind1 = d1.Kind ?? "";
                    mfg1 = d1.Manufacturing;
                }
                else { food1 = 0; imp1 = 0; kind1 = ""; mfg1 = false; }
            }

            public bool Equals(TileClaimKey other)
                => tile == other.tile
                && observerPlayer == other.observerPlayer
                && excludeCampId == other.excludeCampId
                && claimantId == other.claimantId
                && count == other.count
                && food0 == other.food0
                && imp0 == other.imp0
                && mfg0 == other.mfg0
                && food1 == other.food1
                && imp1 == other.imp1
                && mfg1 == other.mfg1
                && StringComparer.Ordinal.Equals(kind0, other.kind0)
                && StringComparer.Ordinal.Equals(kind1, other.kind1);

            public override bool Equals(object obj) => obj is TileClaimKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = 17;
                    h = h * 31 + tile;
                    h = h * 31 + observerPlayer;
                    h = h * 31 + excludeCampId;
                    h = h * 31 + claimantId;
                    h = h * 31 + count;
                    h = h * 31 + food0.GetHashCode();
                    h = h * 31 + imp0.GetHashCode();
                    h = h * 31 + (mfg0 ? 1 : 0);
                    h = h * 31 + StringComparer.Ordinal.GetHashCode(kind0 ?? "");
                    if (count >= 2)
                    {
                        h = h * 31 + food1.GetHashCode();
                        h = h * 31 + imp1.GetHashCode();
                        h = h * 31 + (mfg1 ? 1 : 0);
                        h = h * 31 + StringComparer.Ordinal.GetHashCode(kind1 ?? "");
                    }
                    return h;
                }
            }
        }

        private readonly WorldState world;
        private readonly ConcurrentDictionary<(int Tile,int Operation),double> availability=new ConcurrentDictionary<(int,int),double>();
        private readonly ConcurrentDictionary<TileClaimKey,double> tileReceipts=new ConcurrentDictionary<TileClaimKey,double>();
        private readonly Dictionary<int,List<(int Id,int Player)>> at=new Dictionary<int,List<(int,int)>>();
        private readonly Dictionary<int,List<Camp>> ownCamps=new Dictionary<int,List<Camp>>();
        private readonly Dictionary<int,Hunter[]> ownHunters;
        private readonly Dictionary<int,Hunter[]> campHunters;
        private readonly Dictionary<int,HashSet<int>> visibility=new Dictionary<int,HashSet<int>>();
        internal SharedRelocationFood(WorldState w)
        {
            world=w;
            ownHunters=w.Hunters.GroupBy(h=>h.Player).ToDictionary(g=>g.Key,g=>g.ToArray());
            campHunters=w.Hunters.GroupBy(h=>h.SourceCamp).ToDictionary(g=>g.Key,g=>g.ToArray());
            foreach(var c in w.Camps)
            {
                if(!at.TryGetValue(c.Tile,out var list))at[c.Tile]=list=new List<(int,int)>();
                list.Add((c.Id,c.Player));
                if(!ownCamps.TryGetValue(c.Player,out var owned))ownCamps[c.Player]=owned=new List<Camp>();
                owned.Add(c);
            }
        }
        internal void Add(Camp c)
        {
            if(!at.TryGetValue(c.Tile,out var list))at[c.Tile]=list=new List<(int,int)>();
            if(!list.Any(p=>p.Id==c.Id))list.Add((c.Id,c.Player));
            if(!ownCamps.TryGetValue(c.Player,out var owned))ownCamps[c.Player]=owned=new List<Camp>();
            if(!owned.Any(p=>p.Id==c.Id))owned.Add(c);
            visibility.Clear();availability.Clear();tileReceipts.Clear();
        }
        private HashSet<int> Visible(int player)
        {
            lock(visibility)
            {
                if(!visibility.TryGetValue(player,out var v))
                {
                    visibility[player]=v=new HashSet<int>();
                    if(ownCamps.TryGetValue(player,out var owned))foreach(var c in owned)
                        if(c.Population+(campHunters.TryGetValue(c.Id,out var linked)?linked.Sum(h=>h.Population):0)>0)
                            v.UnionWith(world.Map.Radius(c.Tile,world.Config.VisionRadius));
                    if(ownHunters.TryGetValue(player,out var hunters))foreach(var h in hunters)
                        if(h.Population>0)v.UnionWith(world.Map.Radius(h.Tile,world.Config.VisionRadius));
                }
                return v;
            }
        }
        private double Available(int tile,int operation) => availability.GetOrAdd((tile,operation),
            key=>LazyEcology.AccessibleAvailability(world,key.Tile,world.Days,world.Config.TurnDays,key.Operation));
        internal Demand[] Claims(Camp c,HashSet<int> visible)
        {
            double days=world.Config.TurnDays,years=days/world.Config.DaysPerYear,intervals=days/world.Config.BaseDays;
            var claims=new List<Demand>();
            double Supply(int id)=>visible.Contains(id)?Available(id,world.Tiles[id].CultivationOperator==c.Id?1:0):0;
            var footprint=CultivationEconomy.Enabled(c)?CultivationEconomy.Footprint(world,c).Where(visible.Contains).ToArray():Array.Empty<int>();
            var labor=CultivationEconomy.CalculateLabor(world,c,footprint,segmentYears:years);
            if(CultivationEconomy.Enabled(c))
            {
                var scratch=new TurnResolver.AgriculturalClaimScratch(world,c,footprint);
                TurnResolver.AddAgriculturalClaims(world,c,labor,intervals,double.MaxValue,0,Supply,claims,scratch);
            }
            else TurnResolver.AddPassiveCampClaims(world,c,labor.FoodGatherers,world.Days,days,intervals,false,Supply,claims);
            // Transient daughter IDs are negative; real newborn IDs follow every
            // existing consumer. Never let a forecast daughter jump the queue.
            if(c.Id<0)foreach(var d in claims)d.Entity=int.MaxValue;
            return claims.Where(d=>d.Food>0&&world.Tiles[d.Tile].Land&&visible.Contains(d.Tile)).ToArray();
        }
        internal double Plant(Camp c,Camp observer,Func<int,Camp> counterpart=null,Camp additional=null)
        {
            var seen=Visible(observer.Player);
            var own=Claims(c,seen);
            if(own.Length==0)return 0;
            var known=new Dictionary<int,Demand[]>();
            var ownByTile=own.GroupBy(d=>d.Tile).ToDictionary(g=>g.Key,g=>g.ToArray());
            double total=0;
            bool cacheable=counterpart==null&&additional==null;
            int id=c.Id<0?int.MaxValue:c.Id;
            foreach(var entry in ownByTile.OrderBy(p=>p.Key))
            {
                int tile=entry.Key;
                bool useTileCache=cacheable&&entry.Value.Length<=2;
                TileClaimKey key=default;
                if(useTileCache)
                {
                    key=new TileClaimKey(tile,observer.Player,c.Id,id,entry.Value);
                    if(tileReceipts.TryGetValue(key,out double cachedReceipt))
                    {
                        total+=cachedReceipt;
                        continue;
                    }
                }
                var claims=new List<Demand>(entry.Value);
                var present=new HashSet<int>();
                foreach(int center in world.Map.Radius(tile,world.Config.GatherRadius))
                {
                    if(!seen.Contains(center)||!at.TryGetValue(center,out var neighbors))continue;
                    foreach(var neighbor in neighbors.OrderBy(n=>n.Id))
                    {
                        if(neighbor.Id==c.Id||!present.Add(neighbor.Id))continue;
                        var partner=counterpart?.Invoke(neighbor.Id);
                        if(partner!=null)
                        {
                            if(!known.TryGetValue(neighbor.Id,out var fixedClaims))known[neighbor.Id]=fixedClaims=Claims(partner,seen);
                            claims.AddRange(fixedClaims.Where(d=>d.Tile==tile));
                        }
                        else
                        {
                            double envelope=Available(tile,1);
                            if(envelope>0)claims.Add(new Demand{Entity=neighbor.Id,Tile=tile,Kind=PassiveGathering.Kind(world.Tiles[tile]),Food=envelope});
                        }
                    }
                }
                if(additional!=null&&additional.Id!=c.Id)
                {
                    if(!known.TryGetValue(additional.Id,out var extra))known[additional.Id]=extra=Claims(additional,seen);
                    claims.AddRange(extra.Where(d=>d.Tile==tile));
                }
                var result=FoodHorizonForecast.Tile(world,tile,world.Days,world.Config.TurnDays,claims);
                double tileFood=result.Transfers.Where(t=>t.Entity==id).Sum(t=>t.Food);
                if(useTileCache)tileReceipts.TryAdd(key,tileFood);
                total+=tileFood;
            }
            return total;
        }
    }
}
