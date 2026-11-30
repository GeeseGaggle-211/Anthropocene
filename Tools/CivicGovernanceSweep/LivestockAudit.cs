using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;
internal static class LivestockAudit
{
    // Read-only audit of the private native quote; never supplies information to an agent.
    private static object DraftEconomics(WorldState w,Camp c)
    {
        if(!LivestockEconomy.Enabled(w))return null;
        var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
        var owned=w.Herds.Where(h=>h.DomesticCamp==c.Id).OrderBy(h=>h.Id).ToArray();
        var quote=(DraftPlan)typeof(LivestockEconomy).GetMethod("QuoteDraft",flags).Invoke(null,new object[]{w,c,owned,new Dictionary<int,double>(),new PlanningIndex(w).VisibleCached(c.Player),true});
        if(quote==null)return new{eligible=false};
        double benefit=(double)typeof(LivestockEconomy).GetMethod("DraftBenefit",flags).Invoke(null,new object[]{w,c,quote});
        double product=(double)typeof(LivestockEconomy).GetMethod("AnnualProduct",flags).Invoke(null,new object[]{w,c,"cattle"});
        double opportunity=quote.Animals*(product+w.Config.GetSpecies("cattle").GrowthRate*c.ManagedBreedingIntensity*w.Config.GetSpecies("cattle").FoodYield);
        return new{eligible=true,quote.Animals,quote.Feed,quote.Water,annualFieldValue=benefit,annualFeed=quote.Feed/quote.Years,annualAnimalOpportunity=opportunity,worthwhile=benefit>quote.Feed/quote.Years+opportunity};
    }
    internal static void Run(string[] args)
    {
        string Arg(string name)=>args.FirstOrDefault(a=>a.StartsWith(name+"=",StringComparison.Ordinal))?.Substring(name.Length+1);
        var rows=new List<object>();string input=Arg("--input");
        if(args.Contains("--witness"))
        {
            var w=SaveCodec.Load(File.ReadAllBytes(input));w.Config.Livestock=new LivestockSettings();var rowsWitness=new List<object>();
            for(int i=0;i<3;i++)
            {
                var prepared=SubsistencePlaythrough.Prepare(w,"full");var r=new TurnResolver().Resolve(w,prepared);
                rowsWitness.Add(new{w.Seed,w.Turn,years=r.Duration/w.Config.DaysPerYear,population=w.Camps.Sum(c=>c.Population),
                    savings=(r.LivestockSavings??new List<LivestockSavingsReceipt>()).Count(x=>x.PlantHeld>1e-6),plantHeld=(r.LivestockSavings??new List<LivestockSavingsReceipt>()).Sum(x=>x.PlantHeld),
                    drafts=r.Traction?.Count??0,materialDrafts=r.Traction?.Count(x=>x.FarmerYears>=.01)??0,farmerYears=r.Traction?.Sum(x=>x.FarmerYears)??0,
                    feed=r.Traction?.Sum(x=>x.Feed)??0,water=r.Traction?.Sum(x=>x.Water)??0,offers=r.Livestock?.Count??0,delivered=r.Livestock?.Sum(x=>x.Delivered)??0});
            }
            File.WriteAllText(Arg("--output"),JsonSerializer.Serialize(rowsWitness,new JsonSerializerOptions{WriteIndented=true})+"\n");return;
        }
        if(args.Contains("--opportunities"))
        {
            var w=SaveCodec.Load(File.ReadAllBytes(input));var camps=w.Camps.ToDictionary(c=>c.Id);
            var cattle=w.Herds.Where(h=>h.DomesticCamp>=0&&h.Species=="cattle"&&h.Animals>0).ToArray();
            var plan=LivestockEconomy.Attach(w,new TradePlan());
            var report=new{w.Seed,w.Turn,camps=w.Camps.Count,ploughVillages=w.Camps.Count(c=>c.IsVillage&&AgriculturalTechnology.Plough(w,c)),
                cattleGroups=cattle.Length,cattleAnimals=cattle.Sum(h=>h.Animals),cattleOwners=cattle.Select(h=>h.DomesticCamp).Distinct().Count(),
                cattleOnPloughFarms=cattle.Where(h=>camps.TryGetValue(h.DomesticCamp,out var c)&&c.IsVillage&&AgriculturalTechnology.Plough(w,c)).Sum(h=>h.Animals),
                historicalCattleReports=w.History.Sum(r=>r.ManagedHerds.Count(h=>h.Species=="cattle")),
                historicalDrafts=w.History.Sum(r=>r.Traction?.Count??0),historicalOffers=w.History.Sum(r=>r.Livestock?.Count??0),
                currentOffers=plan.Livestock.Count,currentDrafts=plan.Drafts.Count,currentSavingPlans=plan.LivestockSavings.Count,
                owners=cattle.GroupBy(h=>h.DomesticCamp).Select(g=>{var c=camps[g.Key];return new{c.Id,c.IsVillage,c.Population,c.PlantFood,c.AnimalFood,c.Inventory.FarmTools,
                    farmers=CultivationEconomy.Workers(c,WorkforceRoles.Farmer),operatingFarmers=AgriculturalTechnology.OperatingFarmers(c),herders=CultivationEconomy.Workers(c,WorkforceRoles.Herder),
                    fields=CultivationEconomy.Footprint(w,c).Count(t=>w.Tiles[t].CultivationOperator==c.Id&&w.Tiles[t].CultivationCapital>0),
                    cattle=g.Sum(h=>h.Animals),c.FoodNeedsMetRatio,plough=AgriculturalTechnology.Plough(w,c),husbandry=CultivationEconomy.HusbandryEnabled(c),
                    draftEconomics=DraftEconomics(w,c),openingWater=w.Map.Radius(c.Tile,1).Select(t=>FreshwaterAccess.Source(w,t)).Distinct().Sum(t=>LazyEcology.ProjectEcology(w,t,w.Days).Freshwater)};}).ToArray()};
            File.WriteAllText(Arg("--output"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true})+"\n");return;
        }
        if(input!=null)
        {
            var saved=File.ReadAllBytes(input);
            foreach(bool enabled in new[]{false,true})for(int repeat=0;repeat<4;repeat++)
            {
                var w=SaveCodec.Load(saved);w.Config.Livestock=enabled?new LivestockSettings():null;
                GC.Collect();long bytes=GC.GetTotalAllocatedBytes(true);var timer=Stopwatch.StartNew();
                var prepared=SubsistencePlaythrough.Prepare(w,"full");double prepare=timer.Elapsed.TotalSeconds;
                var r=new TurnResolver().Resolve(w,prepared);timer.Stop();
                rows.Add(new{enabled,repeat,camps=w.Camps.Count,prepareSeconds=prepare,resolveSeconds=timer.Elapsed.TotalSeconds-prepare,
                    allocatedBytes=GC.GetTotalAllocatedBytes(true)-bytes,drafts=r.Traction?.Count??0,offers=r.Livestock?.Count??0});
            }
        }
        else foreach(int side in new[]{8,16,32})foreach(double years in new[]{20.0,100.0})foreach(bool automatic in new[]{false,true})
        {
            var cfg=SimulationConfig.Small(1);cfg.Width=side*4;cfg.Height=side*5;cfg.Players=side*side*5/4;
            cfg.TurnDays=years*cfg.DaysPerYear;cfg.AnnualLandFoodEnabled=true;cfg.Livestock=new LivestockSettings();cfg.TradeEnabled=cfg.TradeFoodEnabled=true;cfg.Agriculture=new AgriculturalTechnologySettings{PloughEnabled=true};cfg.Subsistence=new SubsistenceSettings();
            var w=new WorldState{Config=cfg,PlayerCount=cfg.Players,Tiles=new Tile[cfg.Width*cfg.Height]};
            for(int i=0;i<w.Tiles.Length;i++)
            {
                var t=new Tile{Id=i,ElevationLevel=1,Terrain=Terrain.Grassland,Food=100,PotentialFood=10000,Freshwater=10000,FreshwaterSource=FreshwaterSource.River};
                for(int j=0;j<4;j++)t.Seasons[j]=new SeasonData{Temperature=18,Moisture=.5f,MaxFood=100,MaxPotentialFood=10000,MaxFreshwater=10000};
                w.Tiles[i]=t;
            }
            for(int y=0;y<side*5/4;y++)for(int x=0;x<side;x++)
            {
                int id=w.Camps.Count+1;var society=new Society{Id=id,Player=id-1,Memory=new ContactMemory(cfg.Width)};w.Societies.Add(society);
                var c=new Camp{Id=id,Player=id-1,SocietyId=id,Tile=w.Map.At(x*4,y*4),Population=100,IsVillage=true,PlantFood=100000};c.Bind(society);
                c.People.Technology=Technology.Cultivation;c.People.Technologies[(int)Technology.AnimalHusbandry]=true;c.People.Technologies[(int)Technology.Cultivation]=true;
                c.Workforce.Assign(WorkforceRoles.Herder,10,100);c.Workforce.Assign(WorkforceRoles.Farmer,8,100);c.Inventory.FarmTools=10000;c.LivestockPolicy=new LivestockPolicy{Automatic=automatic};c.People.NeolithicTechnologies.Add(NeolithicTech.Plough);w.Camps.Add(c);w.Tiles[c.Tile].CultivationCapital=1;w.Tiles[c.Tile].CultivationOperator=c.Id;
                if(id%2==0)w.Herds.Add(new Herd{Id=100000+id,DomesticCamp=id,Tile=c.Tile,Species="cattle",Animals=20});
            }
            w.NextId=200000;for(int i=0;i+1<w.Camps.Count;i+=2)ContactKnowledge.RecordTrade(w,w.Camps[i].People,w.Camps[i+1]);
            _=LivestockEconomy.Attach(w,new TradePlan());
            long bytes=GC.GetTotalAllocatedBytes(true);var timer=Stopwatch.StartNew();var plan=LivestockEconomy.Attach(w,new TradePlan());double prepare=timer.Elapsed.TotalSeconds;
            int animals=w.Herds.Sum(h=>h.Animals);double food=w.Camps.Sum(c=>c.Food);var record=new TurnRecord();var settlement=Trade.Settle(w,plan,record);LivestockEconomy.Close(w,settlement,record);timer.Stop();
            if(animals!=w.Herds.Sum(h=>h.Animals)||Math.Abs(food-w.Camps.Sum(c=>c.Food)-record.Traction.Sum(r=>r.Feed))>1e-4)throw new Exception("Scale settlement did not conserve animals/food");
            rows.Add(new{automatic,camps=w.Camps.Count,tiles=w.Tiles.Length,years,prepareSeconds=prepare,settleSeconds=timer.Elapsed.TotalSeconds-prepare,allocatedBytes=GC.GetTotalAllocatedBytes(true)-bytes,drafts=plan.Drafts.Count,offers=plan.Livestock.Count,delivered=record.Livestock.Sum(r=>r.Delivered)});
        }
        File.WriteAllText(Arg("--output"),JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true})+"\n");
    }
}
