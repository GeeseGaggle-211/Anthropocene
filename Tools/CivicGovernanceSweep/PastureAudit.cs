using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;
internal static class PastureAudit
{
    internal static void Run(string[] args)
    {
        string Arg(string name)=>args.FirstOrDefault(a=>a.StartsWith(name+"=",StringComparison.Ordinal))?.Substring(name.Length+1);
        var rows=new List<object>();string input=Arg("--input");
        if(input!=null)
        {
            var saved=File.ReadAllBytes(input);
            foreach(bool enabled in new[]{false,true})for(int repeat=0;repeat<4;repeat++)
            {
                var w=SaveCodec.Load(saved);w.Config.Pastures=enabled?new PastureSettings():null;
                GC.Collect();long bytes=GC.GetTotalAllocatedBytes(true);var timer=Stopwatch.StartNew();
                var prepared=SubsistencePlaythrough.Prepare(w,"full");double prepare=timer.Elapsed.TotalSeconds;
                var r=new TurnResolver().Resolve(w,prepared);timer.Stop();
                rows.Add(new{enabled,repeat,camps=w.Camps.Count,prepareSeconds=prepare,resolveSeconds=timer.Elapsed.TotalSeconds-prepare,
                    allocatedBytes=GC.GetTotalAllocatedBytes(true)-bytes,trips=r.Pastures?.Count(x=>x.Status=="Open"||x.Status=="Accepted")??0});
            }
        }
        else foreach(int side in new[]{8,16,32})foreach(double years in new[]{20.0,100.0})
        {
            var cfg=SimulationConfig.Small(1);cfg.Width=side*4;cfg.Height=side*5;cfg.Players=side*side*5/4;
            cfg.TurnDays=years*cfg.DaysPerYear;cfg.AnnualLandFoodEnabled=true;cfg.Pastures=new PastureSettings();cfg.Agriculture=new AgriculturalTechnologySettings();cfg.Subsistence=new SubsistenceSettings();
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
                var c=new Camp{Id=id,Player=id-1,SocietyId=id,Tile=w.Map.At(x*4,y*4),Population=100,IsVillage=true,PlantFood=1000};c.Bind(society);
                c.People.Technologies[(int)Technology.AnimalHusbandry]=true;c.People.Technologies[(int)Technology.Cultivation]=true;
                c.Workforce.Assign(WorkforceRoles.Herder,10,100);w.Camps.Add(c);
                w.Herds.Add(new Herd{Id=100000+id,DomesticCamp=id,Tile=c.Tile,Species="goat",Animals=100});
            }
            SubsistenceClaims.Recognize(w,w.Days);_=PastureEconomy.Attach(w,new TradePlan());
            long bytes=GC.GetTotalAllocatedBytes(true);var timer=Stopwatch.StartNew();var plan=PastureEconomy.Attach(w,new TradePlan());timer.Stop();
            rows.Add(new{camps=w.Camps.Count,tiles=w.Tiles.Length,years,seconds=timer.Elapsed.TotalSeconds,allocatedBytes=GC.GetTotalAllocatedBytes(true)-bytes,trips=plan.Pastures.Count});
        }
        File.WriteAllText(Arg("--output"),JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true})+"\n");
    }
}
