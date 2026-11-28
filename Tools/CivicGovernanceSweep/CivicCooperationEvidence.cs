using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;
internal static class CivicCooperationEvidence
{
    private static string Group(double c,double p) => c<=.05?"incipient":p<-.25?"egalitarian":p>.25?"stratified":"mixed";
    public sealed class SocialTotals
    {
        public double SettlementYears,TradeSettlementYears,PersonYears;
        public long Trades,Arrivals,Departures;
    }
    public static void Run(string[] args)
    {
        var results=new List<object>();
        foreach(int seed in new[]{11,23,47,101,1729})
        {
            var initial=SaveCodec.Load(File.ReadAllBytes($"TestResults/CivicAudit/baseline/seed-{seed}-checkpoint.anthro"));
            foreach(string variant in new[]{"feedback","cooperation"})
            {
                string dir=seed==101||seed==1729?"b":"a",root=variant=="feedback"?"CivicFeedback":"CivicCooperation";
                var w=SaveCodec.Load(File.ReadAllBytes($"TestResults/{root}/{dir}/seed-{seed}-annual-final.anthro"));
                var history=w.History.Where(r=>r.StartDays>=initial.Days-1e-7).ToArray();
                double years=history.Sum(r=>r.Duration)/w.Config.DaysPerYear;
                if(Math.Abs(years-(w.Days-initial.Days)/w.Config.DaysPerYear)>1e-7)throw new Exception("Incomplete history");
                var social=new Dictionary<string,SocialTotals>();
                SocialTotals Get(string g) {if(!social.TryGetValue(g,out var s))social[g]=s=new SocialTotals();return s;}
                long tradeCount=0,mutualFull=0,migrationEvents=0,migrants=0,fissions=0;
                foreach(var r in history)
                {
                    var civic=r.CivicReports.ToDictionary(c=>c.Camp);var demography=r.Demographics.ToDictionary(d=>d.Camp);
                    foreach(var c in civic.Values)
                    {
                        var s=Get(Group(c.ComplexityAfter,c.StratificationAfter));s.SettlementYears+=r.Duration/w.Config.DaysPerYear;
                        Get(Group(c.ComplexityBefore,c.StratificationBefore)).TradeSettlementYears+=r.Duration/w.Config.DaysPerYear;
                        if(demography.TryGetValue(c.Camp,out var d))s.PersonYears+=d.PersonYears;
                    }
                    foreach(var t in r.Trades)
                    {
                        tradeCount++;
                        if(t.RequesterGain>0&&t.ResponderGain>0&&t.Delivered>=1-1e-9&&t.GiveDelivered>=1-1e-9)mutualFull++;
                        foreach(int id in new[]{t.Requester,t.Responder})
                        {var c=civic[id];Get(Group(c.ComplexityBefore,c.StratificationBefore)).Trades++;}
                    }
                    foreach(var m in r.Migrations)
                    {
                        migrationEvents++;migrants+=m.Migrants;
                        var a=civic[m.SourceCamp];var b=civic[m.DestinationCamp];
                        Get(Group(a.ComplexityAfter,a.StratificationAfter)).Departures+=m.Migrants;
                        Get(Group(b.ComplexityAfter,b.StratificationAfter)).Arrivals+=m.Migrants;
                    }
                    fissions+=r.Fissions.Count;
                }
                var villages=w.Camps.Where(c=>c.Population>0&&c.IsVillage).Select(c=>new {
                    id=c.Id,population=c.Population,complexity=c.CivicComplexity,stratification=c.CivicStratification,
                    group=Group(c.CivicComplexity,c.CivicStratification),focus=c.CivicFocus.ToString(),immigration=c.ImmigrationPolicy.ToString(),
                    accounting=c.People.HasCivicPrecedent(CivicPrecedents.TokensAndAccounting),
                    irrigating=w.IrrigatedFields.Any(f=>f.Operator==c.Id&&f.WaterService>1e-8&&f.LastUpdatedDays>=w.Days-1e-7),
                    activity=CivicCooperation.Signals(c).activity,diversity=CivicCooperation.Signals(c).diversity,
                    reinforcement=CivicCooperation.Signals(c).cooperation,partners=c.CivicSocialMemory?.Partners.Count??0,
                    migrationRate=c.CivicSocialMemory?.MigrationRate??0,daughterRate=c.CivicSocialMemory?.DaughterRate??0
                }).ToArray();
                var result=JsonSerializer.Deserialize<JsonElement>(File.ReadAllText($"TestResults/{root}/{dir}/seed-{seed}-annual-result.json"));
                var manifest=JsonSerializer.Deserialize<JsonElement>(File.ReadAllText($"TestResults/{root}/{dir}/manifest.json"));
                results.Add(new {seed,variant,years,tradeCount,mutualFull,migrationEvents,migrants,fissions,social,
                    population=w.Camps.Sum(c=>(long)c.Population)+w.Hunters.Sum(h=>(long)h.Population),villages,result,manifest});
                Console.WriteLine($"{seed} {variant}: trade={tradeCount} movements={migrants} villages={villages.Length}");
            }
        }
        string output="TestResults/CivicCooperation/report/evidence.json";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllText(output,JsonSerializer.Serialize(results,new JsonSerializerOptions {IncludeFields=true,WriteIndented=true}));
    }
}
