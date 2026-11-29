using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    [Serializable]
    public sealed class WeirSettings
    {
        public double TendingMultiplier=2, BuilderYears=5, Wood=10, HalfLifeYears=20, PaybackYears=40;
        public void Validate()
        {
            foreach(double x in new[]{TendingMultiplier,BuilderYears,Wood,HalfLifeYears,PaybackYears})
                if(double.IsNaN(x)||double.IsInfinity(x)||x<=0)throw new ArgumentException("Invalid weir setting.");
            if(TendingMultiplier<=1)throw new ArgumentException("Weir productivity must exceed one.");
        }
    }
    [Serializable]
    public sealed class WeirSite
    {
        public int Camp,Tile;
        public double Capacity,LastUpdatedDays;
    }
    internal readonly struct WeirInvestment
    {
        internal readonly int Tile;
        internal readonly double Amount,Score;
        internal WeirInvestment(int tile,double amount,double score){Tile=tile;Amount=amount;Score=score;}
    }
    public static class WeirEconomy
    {
        public const string Technology="FishWeirs";
        public static bool Enabled(WorldState w,Camp c)=>w.Config.Weirs!=null&&c!=null&&c.People.HasTech(Technology);
        // A bounded geometry query, not a river-list scan. A river ending at a
        // lake corner uses that lake's existing stock, including all other users.
        public static bool Suitable(WorldState w,int tile)
        {
            if(tile<0||tile>=w.Tiles.Length||w.Tiles[tile].Terrain!=Terrain.Lake)return false;
            var corners=new HexCorners(w.Config.Width,w.Config.Height);
            var vertices=new HashSet<int>(Enumerable.Range(0,6).Select(s=>corners.Corner(tile,s)));
            foreach(int n in w.Map.Radius(tile,1))
                foreach(int id in w.Tiles[n].RiverEdges??Array.Empty<int>())
                    if(id>=0&&id<w.Rivers.Count)
                    {var e=w.Rivers[id];if(e.Mouth&&e.Flow>0&&vertices.Contains(e.ToVertex))return true;}
            return false;
        }
        public static double Capacity(WorldState w,Camp c,int tile,double days)
        {
            if(w.Config.Weirs==null||c==null||w.Weirs==null||!w.Weirs.TryGetValue(tile,out var s)||s.Camp!=c.Id)return 0;
            return s.Capacity*Math.Exp(-Math.Log(2)/w.Config.Weirs.HalfLifeYears*Math.Max(0,days-s.LastUpdatedDays)/w.Config.DaysPerYear);
        }
        public static double Multiplier(WorldState w,Camp c,int tile,double years,double startDays=-1)
        {
            if(!Enabled(w,c)||years<=0)return 1;
            double k=Math.Log(2)/w.Config.Weirs.HalfLifeYears;
            double mean=Capacity(w,c,tile,startDays<0?w.Days:startDays)*(1-Math.Exp(-k*years))/(k*years);
            return 1+(w.Config.Weirs.TendingMultiplier-1)*mean;
        }
        // Integrated fraction of ordinary labor saved for a constant edible target.
        internal static double SavedYears(WeirSettings s,double capacity,double years)
        {
            double k=Math.Log(2)/s.HalfLifeYears,a=(s.TendingMultiplier-1)*capacity;
            return Math.Log((1+a)/(1+a*Math.Exp(-k*years)))/k;
        }
        internal static WeirInvestment Investment(WorldState w,Camp c,FishingAccessPlan access,int fishers,double unitCost)
        {
            var best=new WeirInvestment(-1,0,0);
            if(!Enabled(w,c)||!c.IsVillage||access==null||fishers<=0||unitCost<=0||c.CraftingPriorities.FishingTools<=0)return best;
            double years=access.HorizonYears;
            if(years<=0)return best;
            var plan=FishingEconomy.PreparePlan(w,c,access,fishers,c.Inventory.FishingTools,access.HorizonDays,false);
            foreach(var g in plan.Grounds.OrderBy(g=>g.TileId))
            {
                bool existing=w.Weirs!=null&&w.Weirs.TryGetValue(g.TileId,out var site)&&site.Camp==c.Id;
                if(w.Weirs!=null&&w.Weirs.TryGetValue(g.TileId,out var foreign)&&foreign.Camp!=c.Id)continue;
                if(!existing&&(g.KnowledgeSource!=FishingKnowledgeSource.Visible||g.OperatorCamp!=c.Id))continue;
                if(!Suitable(w,g.TileId)||g.RequestedCatch<=0||g.YieldPerFisherYear<=0)continue;
                double retained=Capacity(w,c,g.TileId,w.Days+access.HorizonDays),amount=Math.Max(0,1-retained);
                double baseYield=g.YieldPerFisherYear/Multiplier(w,c,g.TileId,years);
                // Use fully equipped ordinary tending as the conservative alternative.
                baseYield*=Math.Max(1,SubsistenceTechnology.NetMultiplier(w,c));
                double work=g.RequestedCatch/years/baseYield;
                double saving=work*(SavedYears(w.Config.Weirs,1,w.Config.Weirs.PaybackYears)-SavedYears(w.Config.Weirs,retained,w.Config.Weirs.PaybackYears));
                double cost=amount*unitCost,score=saving/Math.Max(1e-12,cost);
                if(amount>1e-9&&score>1&&score>best.Score)best=new WeirInvestment(g.TileId,amount,score);
            }
            return best;
        }
        internal static double ConstructionLimit(WorldState w,Camp c,ProductionOrder order,double endDays)
        {
            if(!Enabled(w,c)||order==null||order.WeirTile<0||!Suitable(w,order.WeirTile))return 0;
            if(w.Weirs!=null&&w.Weirs.TryGetValue(order.WeirTile,out var other)&&other.Camp!=c.Id)return 0;
            return Math.Min(Math.Max(0,order.WeirConstruction),Math.Max(0,1-Capacity(w,c,order.WeirTile,endDays)));
        }
        internal static void Commit(WorldState w,Camp c,ProductionOrder order,double amount,double endDays)
        {
            if(amount<=0)return;
            double limit=ConstructionLimit(w,c,order,endDays);
            if(amount>limit+1e-8)throw new InvalidOperationException("Invalid paid weir construction.");
            double retained=Capacity(w,c,order.WeirTile,endDays);
            w.Weirs??=new Dictionary<int,WeirSite>();
            w.Weirs[order.WeirTile]=new WeirSite {Camp=c.Id,Tile=order.WeirTile,Capacity=Math.Min(1,retained+amount),LastUpdatedDays=endDays};
        }
        internal static void Record(WorldState w,Camp c,int tile,double food,double workerYears)
        {
            if(w.Config.Weirs==null||c.People.HasTech(Technology)||food<=0||workerYears<=0||!Suitable(w,tile))return;
            double rate=w.Config.FishPerPerson*w.Config.DaysPerYear/w.Config.BaseDays;
            double work=Math.Min(workerYears,food/Math.Max(1e-12,rate));
            c.People.CraftExperience.TryGetValue(Technology,out double old);c.People.CraftExperience[Technology]=old+work;
        }
        internal static void Close(WorldState w,TurnRecord record)
        {
            if(w.Config.Weirs==null)return;
            foreach(var s in w.Societies.OrderBy(s=>s.Id))
                if(!s.HasTech(Technology)&&s.CraftExperience.TryGetValue(Technology,out double work)&&work>=w.Config.Neolithic.CraftMasteryThreshold)
                {s.NeolithicTechnologies.Add(Technology);record.Log("Society "+s.Id+" attained Fish Weirs through useful river-connected lake fishing.");}
        }
        internal static void Validate(WorldState w)
        {
            if(w.Weirs==null)return;
            foreach(var pair in w.Weirs)
            {
                var s=pair.Value;
                if(s==null||pair.Key!=s.Tile||s.Tile<0||s.Tile>=w.Config.Width*w.Config.Height||s.Camp<0||
                    double.IsNaN(s.Capacity)||double.IsInfinity(s.Capacity)||s.Capacity<0||s.Capacity>1||
                    double.IsNaN(s.LastUpdatedDays)||double.IsInfinity(s.LastUpdatedDays)||s.LastUpdatedDays<0||s.LastUpdatedDays>w.Days+1e-6)
                    throw new ArgumentException("Invalid weir site.");
                if(w.Tiles!=null&&w.Tiles.Length>0&&!Suitable(w,s.Tile))
                    throw new ArgumentException("Weir site is not a river-connected lake.");
            }
        }
    }
}
