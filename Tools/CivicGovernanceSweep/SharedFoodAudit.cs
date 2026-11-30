using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;
internal static class SharedFoodAudit
{
    internal static void Run(string[] args)
    {
        string Arg(string name,string fallback=null)=>args.FirstOrDefault(a=>a.StartsWith(name+"=",StringComparison.Ordinal))?.Substring(name.Length+1)??fallback;
        if(args.Contains("--scale")){Scale(Arg("--output"));return;}
        if(args.Contains("--timing")){Timing(Arg("--input"),Arg("--output"));return;}
        using var stream=File.OpenRead(Arg("--input"));var w=SaveCodec.Load(stream);
        if(args.Contains("--outcomes"))
        {
            int arrivals=0,starvingArrivals=0,cohorts=0,starvingCohorts=0,daughters=0,starvingDaughters=0;
            for(int i=0;i+1<w.History.Count;i++)
            {
                var current=w.History[i];var next=w.History[i+1].Demographics.ToDictionary(d=>d.Camp);
                foreach(var m in current.Migrations)
                    if(next.TryGetValue(m.DestinationCamp,out var d))
                    {arrivals+=m.Migrants;cohorts++;if(d.Nutrition<.5){starvingArrivals+=m.Migrants;starvingCohorts++;}}
                foreach(var f in current.Fissions)
                    if(next.TryGetValue(f.DaughterCamp,out var d))
                    {daughters++;if(d.Nutrition<.5)starvingDaughters++;}
            }
            File.WriteAllText(Arg("--output"),JsonSerializer.Serialize(new{w.Seed,w.Turn,arrivals,starvingArrivals,cohorts,starvingCohorts,daughters,starvingDaughters},new JsonSerializerOptions{WriteIndented=true})+"\n");return;
        }
        int id=int.Parse(Arg("--camp","1830"));var c=w.Camps.Single(c=>c.Id==id);
        SocialServiceForecast Forecast(bool shared)
        {
            w.Config.SharedRelocationFoodEnabled=shared;
            var cache=new SocialRelocationForecastCache(w,w.Camps);
            return cache.Forecast(SocialRelocationForecastCache.Existing(c,c.Population,c.PlantFood,c.AnimalFood,c.AquaticFood,c.Workforce));
        }
        var isolated=Forecast(false);var corrected=Forecast(true);
        File.WriteAllText(Arg("--output"),JsonSerializer.Serialize(new {w.Seed,w.Turn,camp=id,isolated,corrected},new JsonSerializerOptions{IncludeFields=true,WriteIndented=true})+"\n");
    }
    private static void Timing(string input,string output)
    {
        var rows=new List<object>();
        foreach(bool enabled in new[]{false,true})for(int repeat=0;repeat<4;repeat++)
        {
            var w=SaveCodec.Load(File.ReadAllBytes(input));w.Config.SharedRelocationFoodEnabled=enabled;
            GC.Collect();long bytes=GC.GetTotalAllocatedBytes(true);var timer=Stopwatch.StartNew();
            var prepared=SubsistencePlaythrough.Prepare(w,"full");double prepare=timer.Elapsed.TotalSeconds;
            var resolver=new TurnResolver();resolver.Resolve(w,prepared);timer.Stop();
            var m=resolver.LastMetrics;
            rows.Add(new{enabled,repeat,camps=w.Camps.Count,prepareSeconds=prepare,resolveSeconds=timer.Elapsed.TotalSeconds-prepare,
                allocatedBytes=GC.GetTotalAllocatedBytes(true)-bytes,m.ImmigrationMilliseconds,m.FissionMilliseconds,
                m.SocialForecasts,m.SocialForecastCacheBuilds,m.SocialForecastCacheHits});
        }
        File.WriteAllText(output,JsonSerializer.Serialize(rows,new JsonSerializerOptions{IncludeFields=true,WriteIndented=true})+"\n");
    }
    private static void Scale(string output)
    {
        var rows=new List<object>();
        foreach(int side in new[]{8,16,32})foreach(double years in new[]{20.0,100.0})
        {
            var cfg=SimulationConfig.Small(1);cfg.Width=side*4;cfg.Height=side*5;
            cfg.TurnDays=years*cfg.DaysPerYear;cfg.SharedRelocationFoodEnabled=true;
            cfg.AnnualLandFoodEnabled=true;
            var w=new WorldState{Config=cfg,Tiles=new Tile[cfg.Width*cfg.Height]};
            for(int i=0;i<w.Tiles.Length;i++)
            {
                var t=new Tile{Id=i,ElevationLevel=1,Terrain=Terrain.Grassland,Food=1000,PotentialFood=10000};
                for(int j=0;j<4;j++)t.Seasons[j]=new SeasonData{Temperature=18,Moisture=.5f,MaxFood=1000,MaxPotentialFood=10000};
                w.Tiles[i]=t;
            }
            for(int y=0;y<side*5/4;y++)for(int x=0;x<side;x++)
                w.Camps.Add(new Camp{Id=w.Camps.Count+1,Player=w.Camps.Count,Tile=w.Map.At(x*4,y*4),Population=100});
            // Warm the same code path before recording active-state cost.
            _=new SharedRelocationFood(w).Plant(w.Camps[0],w.Camps[0]);
            long bytes=GC.GetTotalAllocatedBytes(true);var timer=Stopwatch.StartNew();
            var service=new SharedRelocationFood(w);double food=0;
            foreach(var c in w.Camps)food+=service.Plant(c,c);
            timer.Stop();bytes=GC.GetTotalAllocatedBytes(true)-bytes;
            rows.Add(new{camps=w.Camps.Count,tiles=w.Tiles.Length,years,seconds=timer.Elapsed.TotalSeconds,allocatedBytes=bytes,food});
        }
        File.WriteAllText(output,JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true})+"\n");
    }
}
