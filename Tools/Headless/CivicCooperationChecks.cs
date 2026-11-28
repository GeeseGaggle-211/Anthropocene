using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Anthropocene.Simulation;

internal static class CivicCooperationChecks
{
    private static int checks;
    private static void Check(bool ok,string why) { checks++; if(!ok)throw new Exception("Civic cooperation: "+why); }
    private static void Near(double a,double b,string why) => Check(Math.Abs(a-b)<1e-10*Math.Max(1,Math.Abs(b)),why+" "+a+" != "+b);
    private static WorldState Fixture()
    {
        var w=AgriculturalTechnologyChecks.Fixture(); w.Resources=null;
        w.Config.Civic=new CivicGovernanceSettings {Enabled=true,SanitationEnabled=true,StratificationFeedbackStrength=.2,CooperativeInstitutionsEnabled=true};
        var c=w.Camps[0];c.Population=500;c.StationaryYears=100;c.StationaryTurns=10;
        c.People.CivicPrecedents.AddRange(CivicPrecedents.All);
        c.CivicComplexity=.75;c.CivicStratification=0;c.LastEnvironmentalComplexity=.75;c.LastEnvironmentalStratification=0;
        c.CivicCapital=200;c.SanitationCapital=100;c.SanitationWaterRatio=1;
        c.FoodNeedsMetRatio=1;c.ClothPerCapita=1;c.HousingPerCapita=1;
        w.FixedHousing.Clear();w.FixedHousing.Add(new FixedHousingStock {CampId=c.Id,Tile=c.Tile,
            Units=c.Population/w.Config.Neolithic.HousingPeoplePerUnit,LastUpdatedDays=w.Days});
        NeolithicProduction.FixedHousingChanged(w);
        c.Workforce=new PopulationLedger();c.Workforce.Assign(WorkforceRoles.Steward,50,c.Population);
        ContactKnowledge.MemoryOf(w,c.People).Contacts.Add(new SettlementContact {Camp=999,Owner=c.Player+1,Tile=w.Map.Neighbors(c.Tile).First(),Turn=w.Turn});
        return w;
    }
    public static int Run()
    {
        checks=0;
        var w=Fixture();var c=w.Camps[0];
        var one=new CivicSocialMemory(); var many=new CivicSocialMemory();
        var single=new Dictionary<int,double>{{1,100}};var distributed=new Dictionary<int,double>{{1,25},{2,25},{3,25},{4,25}};
        CivicCooperation.AdvanceMemory(one,single,0,0,.025,40);
        CivicCooperation.AdvanceMemory(many,distributed,0,0,.025,40);
        c.CivicSocialMemory=one;var a=CivicCooperation.Signals(c);
        c.CivicSocialMemory=many;var b=CivicCooperation.Signals(c);
        Near(a.activity,b.activity,"same volume means same activity");Check(a.diversity==0&&b.diversity>.999,"counterparty diversity distinguishes monopoly from distributed exchange");
        Check(b.cooperation>a.cooperation,"distributed mutual exchange reinforces cooperation");
        c.CivicSocialMemory=one;var concentratedEnv=CivicGovernance.EvaluateEnvironment(w,c);
        c.CivicSocialMemory=many;var diverseEnv=CivicGovernance.EvaluateEnvironment(w,c);
        Check(diverseEnv.EnvironmentalStratification<concentratedEnv.EnvironmentalStratification,"diverse realized exchange lowers the actual civic target");
        Near(diverseEnv.EnvironmentalComplexity,concentratedEnv.EnvironmentalComplexity,"cooperation does not directly erase sophistication");
        var whole=new CivicSocialMemory();var parts=new CivicSocialMemory();
        CivicCooperation.AdvanceMemory(whole,distributed,.003,.002,.025,20);
        for(int i=0;i<20;i++)CivicCooperation.AdvanceMemory(parts,distributed,.003,.002,.025,1);
        for(int i=0;i<4;i++)Near(whole.Partners[i].AnnualVolume,parts.Partners[i].AnnualVolume,"partner flow semigroup");
        Near(whole.MigrationRate,parts.MigrationRate,"migration physical-time semigroup");Near(whole.DaughterRate,parts.DaughterRate,"daughter physical-time semigroup");
        CivicCooperation.AdvanceMemory(parts,null,0,0,.025,100);
        Check(parts.MigrationRate<whole.MigrationRate*.1,"old cooperation fades without new success");
        var heavy=Enumerable.Range(1,100).ToDictionary(x=>x,x=>1.0);
        var bounded=new CivicSocialMemory();CivicCooperation.AdvanceMemory(bounded,heavy,0,0,.025,40);
        Check(bounded.Partners.Count==8&&CivicCooperation.Valid(bounded),"memory bounded with 100 counterparties");
        Near(bounded.Partners.Sum(p=>p.AnnualVolume)+bounded.OtherAnnualVolume,one.Partners[0].AnnualVolume,"overflow conserves total exchange activity");
        var permuted=new CivicSocialMemory();CivicCooperation.AdvanceMemory(permuted,heavy.Reverse().ToDictionary(p=>p.Key,p=>p.Value),0,0,.025,40);
        Check(bounded.Partners.Select(p=>p.Camp).SequenceEqual(permuted.Partners.Select(p=>p.Camp)),"canonical selection under input permutation");
        c.CivicSocialMemory=new CivicSocialMemory {OtherAnnualVolume=100,Partners=new List<CivicTradePartner>{new CivicTradePartner {Camp=1,AnnualVolume=10}}};
        Near(CivicCooperation.Signals(c).diversity,0,"overflow cannot create diversity on partner reentry");
        var copy=many.Copy();copy.Partners[0].AnnualVolume=999;Check(many.Partners[0].AnnualVolume!=999,"deep copy isolates forecast state");

        // Receipts and following-turn confirmation: forecasts alone are insufficient.
        w=Fixture();c=w.Camps[0];var other=new Camp {Id=999,Population=500};w.Camps.Add(other);
        var record=new TurnRecord {Duration=3650};
        record.Trades.Add(new TradeRecord {Requester=c.Id,Responder=other.Id,Want=TradeGood.Food,Give=TradeGood.Wood,WantQuantity=100,GiveQuantity=100,RequesterGain=1,ResponderGain=1,Delivered=.5,GiveDelivered=1});
        CivicCooperation.Record(w,record,10);Check(c.CivicSocialMemory==null,"partial delivery earns no cooperative credit");
        record.Trades[0].Delivered=1;record.Trades[0].RequesterGain=-1;
        CivicCooperation.Record(w,record,10);Check(c.CivicSocialMemory==null,"non-mutual forecast earns no credit");
        record.Trades[0].RequesterGain=1;CivicCooperation.Record(w,record,10);
        Check(c.CivicSocialMemory.Partners.Count==1&&other.CivicSocialMemory.Partners.Count==1,"full mutual delivery credited to both participants");
        var prior=new TurnRecord {Duration=3650};
        prior.Migrations.Add(new MigrationReport {SourceCamp=c.Id,DestinationCamp=other.Id,SourceBefore=500,DestinationBefore=500,Migrants=20,MoverUtilityChange=.1,AggregateWelfareChange=1});
        prior.Fissions.Add(new FissionReport {ParentCamp=c.Id,DaughterCamp=other.Id,ParentBefore=500,Daughter=100,MoverUtilityChange=.1,AggregateWelfareChange=1});
        w.History.Add(prior);record.Trades.Clear();
        record.Demographics.Add(new DemographicReport {Camp=c.Id,EndingPopulation=500,Nutrition=1});
        record.Demographics.Add(new DemographicReport {Camp=other.Id,EndingPopulation=500,Nutrition=.5});
        CivicCooperation.Record(w,record,10);Check(c.CivicSocialMemory.MigrationRate==0&&c.CivicSocialMemory.DaughterRate==0,"poor realized provisioning blocks migration/daughter reinforcement");
        record.Demographics[1].Nutrition=1;CivicCooperation.Record(w,record,10);
        Check(c.CivicSocialMemory.MigrationRate>0&&c.CivicSocialMemory.DaughterRate>0,"healthy next turn confirms relocation cooperation");
        w.Config.Civic.CooperativeInstitutionsEnabled=false;double stored=c.CivicSocialMemory.MigrationRate;
        CivicCooperation.Record(w,record,10);Near(c.CivicSocialMemory.MigrationRate,stored,"feature off preserves state");

        w=Fixture();c=w.Camps[0];c.CivicSocialMemory=many;
        string fp=SaveCodec.Fingerprint(w);
        var options=CivicCooperation.PolicyOptions(w,c);
        Check(options.Length==9,"nine bounded policy alternatives");
        var best=options.OrderByDescending(x=>x.Score).First();
        Check(options.Where(x=>x.Immigration==ImmigrationPolicy.Neutral).OrderByDescending(x=>x.Score).First().Focus==CivicFocus.Communal,
            "healthy neutral village can prefer communal institutions without an admission opportunity");
        Check(best.Immigration==ImmigrationPolicy.Open,"healthy neutral village can proactively welcome migrants");
        Check(fp==SaveCodec.Fingerprint(w),"policy lookahead is pure");
        c.FoodNeedsMetRatio=.5;c.CrowdingMortalityRate=.08;c.DiseaseMortalityRate=.08;
        best=CivicCooperation.PolicyOptions(w,c).OrderByDescending(x=>x.Score).First();
        Check(best.Immigration!=ImmigrationPolicy.Open,"service failure prevents indiscriminate openness");
        Check(best.Focus==CivicFocus.Centralized,"severe service mortality can favor centralized mitigation");
        c.FoodNeedsMetRatio=1;c.CrowdingMortalityRate=0;c.DiseaseMortalityRate=0;
        var contact=ContactKnowledge.MemoryOf(w,c.People).Contacts[0];ContactKnowledge.MemoryOf(w,c.People).Contacts.Clear();
        var o=new AgentObservationBuilder().Build(w,c.Player);var decision=new HeuristicTribePolicy().Decide(o,c.Mandate);
        Check(decision.Orders.Any(x=>x.Kind==OrderKind.CivicFocus&&x.Target==(int)CivicFocus.Communal),"AI emits beneficial communal choice");
        ContactKnowledge.MemoryOf(w,c.People).Contacts.Add(contact);o=new AgentObservationBuilder().Build(w,c.Player);
        decision=new HeuristicTribePolicy().Decide(o,c.Mandate);
        Check(decision.Orders.Any(x=>x.Kind==OrderKind.ImmigrationPolicy&&x.Target==(int)ImmigrationPolicy.Open),"AI emits beneficial open choice");
        var dto=ObservationContract.Deserialize(ObservationContract.Serialize(o,c.Mandate));
        Check(dto.Settlements[0].CivicPolicyOptions.Length==9,"owner decision alternatives exported to RL DTO");
        Near(dto.Settlements[0].CivicPolicyOptions[0].Score,o.Settlements[0].CivicPolicyOptions[0].Score,"policy scores survive DTO serialization");
        Check(!typeof(UnitObservation).GetFields().Any(f=>f.Name.Contains("CivicPolicy")),"rival unit view exposes no private policy scores");
        byte[] save=SaveCodec.Save(w);var loaded=SaveCodec.Load(save);
        Check(SaveCodec.Fingerprint(w)==SaveCodec.Fingerprint(loaded),"social memory and enabled flag roundtrip");
        var privacy=SaveCodec.Load(save);var rival=SaveCodec.Load(save).Camps[0];
        rival.Id+=100;rival.Player+=1;rival.SocietyId+=100;rival.People.Id+=100;rival.People.Player+=1;
        rival.Tile=privacy.Map.Radius(c.Tile,3).Last();privacy.Societies.Add(rival.People);privacy.Camps.Add(rival);
        var ownScores=new AgentObservationBuilder().Build(privacy,c.Player).Settlements.Single().CivicPolicyOptions.Select(x=>x.Score).ToArray();
        rival.Food=999999;rival.CivicSocialMemory=new CivicSocialMemory {MigrationRate=100};rival.CivicCapital=999999;
        var afterPrivateEdit=new AgentObservationBuilder().Build(privacy,c.Player).Settlements.Single().CivicPolicyOptions.Select(x=>x.Score);
        Check(ownScores.SequenceEqual(afterPrivateEdit),"active policy scores never read rival stores, capital or cooperation memory");
        loaded.Camps[0].CivicSocialMemory.Partners[0].AnnualVolume=double.NaN;
        bool rejected=false;try { SaveCodec.Load(SaveCodec.Save(loaded)); } catch(System.IO.InvalidDataException) { rejected=true; }
        Check(rejected,"invalid saved social memory is rejected"); loaded=SaveCodec.Load(save);
        var strip=typeof(CivicGovernanceChecks).GetMethod("StripXmlElements",BindingFlags.NonPublic|BindingFlags.Static);
        byte[] oldBytes=(byte[])strip.Invoke(null,new object[]{save,new HashSet<string>{"CivicSocialMemory","CooperativeInstitutionsEnabled"}});
        var old=SaveCodec.Load(oldBytes);Check(!old.Config.Civic.CooperativeInstitutionsEnabled&&old.Camps[0].CivicSocialMemory==null,"absent state and flag retain old dynamics");
        var daughter=new Camp();CivicGovernance.InitializeDaughterView(w,c,daughter);Check(daughter.CivicSocialMemory==null,"daughter does not inherit parent's trade partners");
        for(int i=0;i<5;i++)
        {
            var ai=AiPlanning.Decide(w);var bi=AiPlanning.Decide(loaded,new PhaseExecution(4,1,true,1));
            new TurnResolver(new PhaseExecution(1)).Resolve(w,TurnPlanner.Prepare(w,ai.Orders,ai.Traces));
            new TurnResolver(new PhaseExecution(4,1,true,1)).Resolve(loaded,TurnPlanner.Prepare(loaded,bi.Orders,bi.Traces));
            Check(SaveCodec.Fingerprint(w)==SaveCodec.Fingerprint(loaded),"social policy scalar/worker/save replay");
        }
        var watch=Stopwatch.StartNew();long bytes=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<10000;i++)CivicCooperation.PolicyOptions(w,w.Camps[0]);
        Console.WriteLine($"cooperative policy 10000 settlements ms={watch.Elapsed.TotalMilliseconds:F1} bytes={GC.GetAllocatedBytesForCurrentThread()-bytes}");
        Console.WriteLine("PASS: "+checks+" civic cooperation assertions");return checks;
    }
}
