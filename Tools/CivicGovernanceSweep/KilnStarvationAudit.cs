using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;

internal static class KilnStarvationAudit
{
    internal static void Run(string[] args)
    {
        string Arg(string name) => args.Single(a=>a.StartsWith(name+"=",StringComparison.Ordinal)).Substring(name.Length+1);
        string input=Arg("--input"),output=Arg("--output");
        using var stream=File.OpenRead(input);
        var w=SaveCodec.Load(stream);
        using var writer=new StreamWriter(output);
        var j=new JsonSerializerOptions {IncludeFields=true};
        string detail=args.FirstOrDefault(a=>a.StartsWith("--camp=",StringComparison.Ordinal));
        if(detail!=null)
        {
            int camp=int.Parse(detail.Substring(7));
            foreach(var r in w.History.OrderBy(r=>r.Turn))
            {
                var d=r.Demographics.FirstOrDefault(x=>x.Camp==camp);if(d==null)continue;
                var own=r.Transfers.Where(t=>t.Entity==camp).ToArray();var tiles=own.Select(t=>t.Tile).ToHashSet();
                writer.WriteLine(JsonSerializer.Serialize(new {r.Turn,startYear=r.StartDays/w.Config.DaysPerYear,
                    endYear=(r.StartDays+r.Duration)/w.Config.DaysPerYear,demography=d,
                    incoming=r.Migrations.Where(m=>m.DestinationCamp==camp),outgoing=r.Migrations.Where(m=>m.SourceCamp==camp),
                    orders=r.Orders.Where(o=>o.Split(':').Skip(1).FirstOrDefault()==camp.ToString()),
                    own,shared=r.Transfers.Where(t=>tiles.Contains(t.Tile)),changes=r.Changes.Where(t=>tiles.Contains(t.Tile)),
                    production=r.Production.Where(p=>p.Camp==camp)},j));
            }
            Console.WriteLine("DETAIL "+camp);return;
        }
        foreach(var r in w.History.OrderBy(r=>r.Turn))
        {
            var production=r.Production.ToLookup(p=>p.Camp);
            foreach(var d in r.Demographics.OrderBy(d=>d.Camp))
            {
                var p=production[d.Camp];
                writer.WriteLine(JsonSerializer.Serialize(new {
                    turn=r.Turn, startYear=r.StartDays/w.Config.DaysPerYear,endYear=(r.StartDays+r.Duration)/w.Config.DaysPerYear,
                    d.Camp,d.StartingPopulation,d.EndingPopulation,d.Years,d.PersonYears,d.Nutrition,d.StarvationDeaths,
                    d.ExposureDeaths,d.CrowdingDeaths,d.DiseaseDeaths,d.ContinuousBirths,d.ContinuousDeaths,
                    d.FoodProduced,d.FoodReceived,d.TradeFood,d.FoodRequired,d.FoodConsumed,d.InitialReserves,d.FinalReserves,
                    d.ManufacturingFood,d.DiscardedInventory,d.TerrestrialFood,d.AnimalFood,d.SlaughterFood,
                    d.ClothingCoverage,d.HousingCoverage,d.SplitOff,d.Emigrated,d.Immigrated,d.LimitingFactor,
                    kilnBuild=p.Where(x=>x.Good==CraftGood.KilnConstruction).Sum(x=>x.Output),
                    kilnPots=p.Where(x=>x.Good==CraftGood.KilnPots).Sum(x=>x.Output),
                    ordinaryPots=p.Where(x=>x.Good==CraftGood.Pots).Sum(x=>x.Output),
                    kilnBuilderYears=p.Where(x=>x.Good==CraftGood.KilnConstruction).Sum(x=>x.WorkerIntervals)*w.Config.BaseDays/w.Config.DaysPerYear,
                    potteryYears=p.Where(x=>x.Good==CraftGood.KilnPots||x.Good==CraftGood.Pots).Sum(x=>x.WorkerIntervals)*w.Config.BaseDays/w.Config.DaysPerYear
                },j));
            }
        }
        File.WriteAllText(output+".meta.json",JsonSerializer.Serialize(new {w.Seed,w.Turn,w.Days,
            history=w.History.Count,starvation=w.History.Sum(r=>r.Demographics.Sum(d=>d.StarvationDeaths)),
            fissions=w.History.SelectMany(r=>r.Fissions),camps=w.Camps.Select(c=>new {c.Id,c.SocietyId,c.Tile,c.IsVillage}),
            societies=w.Societies.Select(s=>new {s.Id,s.ParentSociety})},j));
        Console.WriteLine($"AUDIT seed={w.Seed} rows={w.History.Sum(r=>r.Demographics.Count)} starvation={w.History.Sum(r=>r.Demographics.Sum(d=>d.StarvationDeaths)):R}");
    }
}
