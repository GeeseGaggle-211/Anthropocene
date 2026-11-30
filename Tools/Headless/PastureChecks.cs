using System;
using System.Collections.Generic;
using System.Linq;
using Anthropocene.Simulation;

internal static class PastureChecks
{
    private static int checks;
    private static void Check(bool ok,string why){checks++;if(!ok)throw new Exception("Pasture: "+why);}
    private static void Near(double a,double b,string why)=>Check(double.IsFinite(a)&&Math.Abs(a-b)<1e-7*Math.Max(1,Math.Abs(b)),why+$" ({a:R} vs {b:R})");
    internal static WorldState Fixture(PastureMode mode=PastureMode.Destination,int reserve=100)
    {
        var w=SubsistenceChecks.Fixture(false,reserve);
        w.Config.Pastures=new PastureSettings();w.Config.Agriculture=new AgriculturalTechnologySettings();
        w.Config.TradeEnabled=w.Config.TradeFoodEnabled=true;w.Config.TurnDays=w.Config.DaysPerYear;
        w.Config.DemographicModel=DemographicModel.PhysicalMortalityV1;
        w.Config.AnnualLandFoodEnabled=true;w.Config.LandUseDamagePerYear=w.Config.ConditionRecoveryPerYear=0;
        w.Camps.RemoveAt(1);var host=w.Camps[0];var visitor=w.Camps[1];
        int site=w.Tiles.Single(t=>t.PotentialFood>0).Id;
        visitor.Tile=w.Map.Radius(site,2).Where(t=>w.Map.Distance(site,t)==2&&w.Map.Distance(host.Tile,t)>2&&w.Tiles[t].TraversableLand).OrderBy(t=>t).First();
        w.Herds.RemoveAll(h=>h.DomesticCamp!=visitor.Id);
        foreach(var h in w.Herds){h.Tile=visitor.Tile;h.Animals=10;}
        foreach(var species in w.Config.Species)species.GrowthRate=0;
        foreach(var c in w.Camps)
        {
            c.IsVillage=true;c.EconomyAutomationTurns=0;c.PlantFood=100;c.AnimalFood=c.AquaticFood=0;
            c.Inventory.Cloth=1000;c.Inventory.LightHousingUnits=1000;
            c.SubsistencePolicy=new SubsistencePolicy{Automatic=false,PastureHomePercent=c==host?reserve:70};
            c.Workforce=new PopulationLedger{Assignments=new List<PopulationAssignment>{new PopulationAssignment{Role=WorkforceRoles.Farmer,Population=10},new PopulationAssignment{Role=WorkforceRoles.Potter,Population=2}}};
        }
        var field=w.Tiles[host.Tile];field.Food=field.PotentialFood=50;field.CultivationOperator=host.Id;field.CultivationCapital=.2;field.CultivationOperatingFraction=1;
        for(int season=0;season<4;season++){field.Seasons[season].MaxFood=5;field.Seasons[season].MaxPotentialFood=50;}
        visitor.Workforce.Assignments.Add(new PopulationAssignment{Role=WorkforceRoles.Herder,Population=6});
        visitor.PasturePolicy=new PasturePolicy{Mode=mode,Destination=site};
        host.PasturePolicy=new PasturePolicy{Mode=PastureMode.Home};
        SubsistenceClaims.Recognize(w,w.Days);
        return w;
    }
    private static TurnRecord Advance(WorldState w,PhaseExecution execution=null)=>new TurnResolver(execution).Resolve(w,new Dictionary<int,List<Order>>());
    private static double Food(WorldState w)=>w.Camps.Sum(c=>c.Food);
    private static void Rights()
    {
        var w=SubsistenceChecks.Fixture(false,70);w.Config.Pastures=new PastureSettings();w.Config.Agriculture=new AgriculturalTechnologySettings();
        int tile=w.Tiles.Single(t=>t.PotentialFood>0).Id;var guest=w.Camps[1];guest.IsVillage=true;guest.PlantFood=10;
        guest.Workforce.Assignments.Add(new PopulationAssignment{Role=WorkforceRoles.Herder,Population=5});
        var a=new PastureAgreement{Id=1,Host=1,Visitor=2,Tile=tile,EndDays=w.Days+365,StartDays=w.Days,ForageAllowance=20,FoodPerForage=.01};
        w.PastureAgreements=new List<PastureAgreement>{a};w.NextPastureAgreement=2;
        var p=new PasturePlan{Camp=2,Home=guest.Tile,Tile=tile,Agreement=a,Years=1,AwayFraction=.5,ForageLimit=20,RemoteForageLimit=20,PaymentLimit=.2,
            PaymentParts=new[]{.2,0.0,0.0},Report=new PastureReport{Camp=2,Host=1,Tile=tile,Agreement=1,Status="Accepted"}};
        var plan=new TradePlan();plan.Pastures[2]=p;plan.PastureReports.Add(p.Report);var record=new TurnRecord();double food=Food(w);
        var settlement=Trade.Settle(w,plan,record);
        var claims=new List<Demand>{new Demand{Entity=601,Tile=tile,Kind="Herd",PotentialFood=50},
            new Demand{Entity=602,Tile=tile,Kind="Herd",PotentialFood=20,SeasonalPasture=true,PastureAgreement=1,PastureAllowance=20},
            new Demand{Entity=603,Tile=tile,Kind="Herd",PotentialFood=30}};
        TileEcologyResult Preview(int id,Demand[] d)=>EcologicalPressure.Integrate(w,id,d,w.Days,90,projectWood:false);
        var batch=SubsistenceClaims.Prepare(w,claims,w.Days,90,Preview);
        var result=Preview(tile,claims.ToArray());result.View.Commit(w.Tiles[tile]);
        SubsistenceClaims.Commit(w,batch,new[]{result},record,w.Days+90);
        Near(record.SubsistenceReceipts.Single(r=>r.Visitor==1).Realized,50,"home receives its remaining reservation");
        Near(record.SubsistenceReceipts.Single(r=>r.Visitor==2).ContractedForage,20,"contract draws twenty from the same home reservation");
        Near(record.SubsistenceReceipts.Single(r=>r.Visitor==3).Realized,30,"ordinary visitor retains the common allowance");
        Near(result.Transfers.Sum(t=>t.PotentialFood),100,"three claimants consume one finite physical stock");
        PastureEconomy.AfterResources(w,settlement,record);
        Near(a.UsedForage,20,"paid contract consumes its cumulative allowance once");Near(a.PaidFood,.2,"paid contract delivers consideration");Near(Food(w),food,"rights settlement conserves food");
        PastureEconomy.AfterResources(w,settlement,record);Near(a.PaidFood,.2,"settlement cannot release escrow twice");
        w.Days+=90;SubsistenceClaims.Validate(w);PastureEconomy.Validate(w);
    }
    private static void Simultaneous()
    {
        var w=SubsistenceChecks.Fixture(false,70);w.Config.Pastures=new PastureSettings();w.Config.Agriculture=new AgriculturalTechnologySettings();
        int tile=w.Tiles.Single(t=>t.PotentialFood>0).Id;var plan=new TradePlan();
        foreach(var c in w.Camps.Skip(1))
        {
            c.IsVillage=true;c.PlantFood=4;c.AnimalFood=3;c.AquaticFood=3;
            c.Workforce.Assignments.Add(new PopulationAssignment{Role=WorkforceRoles.Herder,Population=5});
            var a=new PastureAgreement{Id=c.Id,Host=1,Visitor=c.Id,Tile=tile,EndDays=w.Days+365,StartDays=w.Days,ForageAllowance=50,FoodPerForage=.1};
            w.PastureAgreements??=new List<PastureAgreement>();w.PastureAgreements.Add(a);
            var p=new PasturePlan{Camp=c.Id,Home=c.Tile,Tile=tile,Agreement=a,Years=1,AwayFraction=.5,ForageLimit=50,RemoteForageLimit=50,PaymentLimit=5,
                PaymentParts=new[]{2.0,1.5,1.5},Report=new PastureReport{Camp=c.Id,Host=1,Tile=tile,Agreement=c.Id,Status="Accepted"}};
            plan.Pastures[c.Id]=p;plan.PastureReports.Add(p.Report);
        }
        double[] opening={w.Camps.Sum(c=>c.PlantFood),w.Camps.Sum(c=>c.AnimalFood),w.Camps.Sum(c=>c.AquaticFood)};
        var record=new TurnRecord();var settlement=Trade.Settle(w,plan,record);
        var claims=w.Camps.Skip(1).Select(c=>new Demand{Tile=tile,Entity=600+c.Id,Kind="Herd",PotentialFood=50,SeasonalPasture=true,PastureAgreement=c.Id,PastureAllowance=50}).ToArray();
        TileEcologyResult Preview(int id,Demand[] ds)=>EcologicalPressure.Integrate(w,id,ds,w.Days,90,projectWood:false);
        var batch=SubsistenceClaims.Prepare(w,claims.ToList(),w.Days,90,Preview);var result=Preview(tile,claims);
        SubsistenceClaims.Commit(w,batch,new[]{result},record,w.Days+90);PastureEconomy.AfterResources(w,settlement,record);
        Near(record.Pastures.Sum(r=>r.ContractedForage),70,"simultaneous contracts share the finite home reservation");
        Near(record.Pastures.Sum(r=>r.Payment),7,"payment follows only contracted delivery");
        Near(record.Pastures.Sum(r=>r.RefundedFood),3,"partial simultaneous delivery refunds unused escrow");
        Near(w.Camps.Sum(c=>c.PlantFood),opening[0],"partial payment conserves plant food");
        Near(w.Camps.Sum(c=>c.AnimalFood),opening[1],"partial payment conserves animal food");
        Near(w.Camps.Sum(c=>c.AquaticFood),opening[2],"partial payment conserves aquatic food");
    }
    private static void ExpiryAndRefund()
    {
        var w=Fixture();var c=w.Camps.Last();var a=Trade.Plan(w).Pastures[c.Id].Agreement.Copy();a.EndDays=w.Days+.5*w.Config.DaysPerYear;
        w.PastureAgreements=new List<PastureAgreement>{a};w.NextPastureAgreement=a.Id+1;
        var full=Trade.Plan(w).Pastures[c.Id];double exposure=full.Years*full.AwayFraction,travel=full.Years*full.TravelFraction,payment=full.PaymentLimit;
        w.Config.TurnDays=.25*w.Config.DaysPerYear;var first=Trade.Plan(w).Pastures[c.Id];w.Days+=w.Config.TurnDays;var second=Trade.Plan(w).Pastures[c.Id];
        Near(first.Years*first.AwayFraction+second.Years*second.AwayFraction,exposure,"expiry-limited pasture exposure subdivides in physical time");
        Near(first.Years*first.TravelFraction+second.Years*second.TravelFraction,travel,"recurring travel cost subdivides");
        Near(first.PaymentLimit+second.PaymentLimit,payment,"reserved consideration subdivides before allowance depletion");
        w=Fixture();c=w.Camps.Last();a=Trade.Plan(w).Pastures[c.Id].Agreement.Copy();a.EndDays=w.Days+.5*w.Config.DaysPerYear;
        w.PastureAgreements=new List<PastureAgreement>{a};w.NextPastureAgreement=a.Id+1;
        var record=Advance(w);
        Check(w.PastureAgreements.Count==0&&record.Pastures.Any(r=>r.Status=="Expired"&&r.ForageAllowance>0&&r.EndDays==a.EndDays),"expiry inside a long turn ends the right and preserves its terms");
        Near(record.Pastures.Single(r=>r.Status=="Accepted").AwayYears,exposure,"actual away time stops at expiry");
        w=Fixture();int site=w.Camps.Last().PasturePolicy.Destination;
        var funded=Trade.Plan(w);record=new TurnRecord();double openingFood=Food(w);
        var escrow=Trade.Settle(w,funded,record);var trip=funded.Pastures[w.Camps.Last().Id];
        // Isolate delivery failure after escrow: physical stock is unavailable at allocation.
        w.Tiles[site].PotentialFood=0;
        var claims=new List<Demand>{new Demand{Tile=site,Entity=w.Herds.Single().Id,Kind="Herd",PotentialFood=trip.ForageLimit,
            SeasonalPasture=true,PastureAgreement=trip.Agreement.Id,PastureAllowance=trip.ForageLimit}};
        TileEcologyResult Preview(int id,Demand[] ds)=>EcologicalPressure.Integrate(w,id,ds,w.Days,w.Config.TurnDays,projectWood:false);
        var batch=SubsistenceClaims.Prepare(w,claims,w.Days,w.Config.TurnDays,Preview);var result=Preview(site,claims.ToArray());
        SubsistenceClaims.Commit(w,batch,new[]{result},record,w.Days+w.Config.TurnDays);PastureEconomy.AfterResources(w,escrow,record);
        var r=record.Pastures.Single(r=>r.Status=="Accepted");
        Near(r.ContractedForage,0,"physical depletion prevents delivery");Near(r.Payment,0,"undelivered forage earns no payment");
        Check(r.RefundedFood>0,"unused consideration returns to the payer");Near(Food(w),openingFood,"failed delivery refunds the full food escrow");
        w=Fixture();var plan=Trade.Plan(w);w.Camps.Last().Workforce.Assignments.RemoveAll(x=>x.Role==WorkforceRoles.Herder);
        var opening=new TurnRecord();Trade.Settle(w,plan,opening);
        Check(w.Camps.Last().PastureRuntime==null&&opening.Pastures.Any(x=>x.Reason=="No herding crew assigned"),"herds cannot leave without assigned herders");
    }
    private static object Outcome(string arm,WorldState w,TurnRecord r)
    {
        var visitor=w.Camps.Last();var herd=r.ManagedHerds.Where(h=>h.Camp==visitor.Id).ToArray();
        return new{arm,years=r.Duration/w.Config.DaysPerYear,animals=w.Herds.Where(h=>h.DomesticCamp==visitor.Id).Sum(h=>h.Animals),
            animalFood=herd.Sum(h=>h.AcceptedFood),herdStarvation=herd.Sum(h=>h.StarvationDeaths),herdNutrition=herd.Select(h=>h.Nutrition).DefaultIfEmpty(0).Average(),
            cropFood=(r.AgriculturalFood??new List<AgriculturalFoodReceipt>()).Sum(x=>x.CropFood),
            forage=r.Transfers.Where(t=>t.Kind=="Herd").Sum(t=>t.PotentialFood),
            travelWorkerYears=(r.Pastures??new List<PastureReport>()).Sum(x=>x.TravelWorkerYears),
            homeHerderYearsForgone=(r.Pastures??new List<PastureReport>()).Sum(x=>x.TravelWorkerYears+x.AwayHerderYears),
            payment=(r.Pastures??new List<PastureReport>()).Sum(x=>x.Payment),
            farmers=w.Camps.Sum(c=>c.Workforce.Assignments.Where(a=>a.Role==WorkforceRoles.Farmer).Sum(a=>a.Population))};
    }
    private static void ObservationAndPolicy()
    {
        var w=Fixture();Advance(w);var guest=w.Camps.Last();var host=w.Camps[0];
        string fingerprint=SaveCodec.Fingerprint(w);
        var observation=new AgentObservationBuilder().Build(w,guest.Player);var own=observation.Settlements.Single(c=>c.Id==guest.Id);
        Check(own.PastureEnabled&&own.PastureAgreements.Length==1&&own.PastureReports.Any(r=>r.TravelWorkerYears>0),"owner sees agreement and actual travel");
        var hostView=new AgentObservationBuilder().Build(w,host.Player).Settlements.Single(c=>c.Id==host.Id);
        Check(hostView.PastureAgreements.Length==1&&hostView.PastureReports.All(r=>r.TravelWorkerYears==0&&r.AwayHerderYears==0),"counterparty sees terms without private foreign staffing");
        var dto=ObservationContract.Deserialize(ObservationContract.Serialize(observation,guest.Mandate));
        Check(dto.Schema==31&&dto.Settlements.Single(c=>c.Id==guest.Id).PastureAgreements.Length==1,"owner pasture state survives the public DTO");
        own.PastureAgreements[0].ForageAllowance+=100;own.PasturePolicy.MaximumFoodPerForage=99;
        Check(SaveCodec.Fingerprint(w)==fingerprint,"observation and detached policy/term edits leave the world unchanged");
        var e=EconomicIntent.From(guest);e.Pasture.AwayPercent=101;
        Check(EconomicIntents.Validate(observation,own,e)!=null,"invalid seasonal fractions are rejected");
        e=EconomicIntent.From(guest);e.Pasture.Destination=w.Tiles.First(t=>!observation.Tiles.ContainsKey(t.Id)).Id;
        Check(EconomicIntents.Validate(observation,own,e)!=null,"hidden destinations are rejected");
        var clone=w.Camps[0].WithPrivateInventory();clone.Id=4;clone.Player=3;clone.SocietyId=104;clone.Tile=w.Map.At(0,0);clone.IsVillage=false;
        var society=new Society{Id=104,Player=3,Memory=new ContactMemory(w.Config.Width)};clone.Bind(society);w.Societies.Add(society);w.Camps.Add(clone);w.PlayerCount=4;w.Config.Players=4;
        var unrelated=new AgentObservationBuilder().Build(w,3);
        Check(unrelated.Settlements.All(c=>c.PastureAgreements.Length==0&&c.PastureReports.Length==0),"unrelated observers receive no private agreements");
    }
    public static int Run()
    {
        checks=0;
        var w=Fixture();var visitor=w.Camps.Last();int tile=visitor.Tile;
        string before=SaveCodec.Fingerprint(w);var plan=Trade.Plan(w);
        Check(plan.Pastures.Count==1,"a paid pasture offer is accepted (enabled="+PastureEconomy.Enabled(w)+", vision="+w.Config.VisionRadius+", known="+Knowledge.Visible(w,visitor.Player).Contains(visitor.PasturePolicy.Destination)+", distance="+w.Map.Distance(visitor.Tile,visitor.PasturePolicy.Destination)+", claims="+string.Join(";",w.SubsistenceClaims.Where(x=>x.Tile==visitor.PasturePolicy.Destination).Select(x=>x.Camp+":"+x.Home+":"+x.Common))+", reports="+string.Join(";",plan.PastureReports.Select(r=>r.Status+":"+r.Reason))+")");
        Check(SaveCodec.Fingerprint(w)==before&&visitor.PastureRuntime==null,"handshake is pure");
        var p=plan.Pastures[visitor.Id];Check(p.Agreement!=null&&p.Agreement.Host==w.Camps[0].Id,"agreement records counterparties");
        var view=visitor.WithPrivateInventory();Trade.ApplyToPlanningCamp(view,plan);
        Check(view.PastureRuntime!=null&&view.Food<visitor.Food,"planning receives destination and reserved payment");
        Check(HerdingTooling.AnimalsManagedBy(w,view,1,6)<HerdingTooling.AnimalsManagedBy(w,visitor,1,6),"travel reduces care capacity");
        var water=IrrigationEconomy.DrinkingClaims(w,1).Sum(d=>d.Freshwater);
        var opening=new TurnRecord();var settlement=Trade.Settle(w,plan,opening);
        Near(IrrigationEconomy.DrinkingClaims(w,1).Sum(d=>d.Freshwater),water,"crew water is shifted, not duplicated");
        Check(IrrigationEconomy.DrinkingClaims(w,1).Any(d=>d.Entity==visitor.Id&&d.SeasonalPasture&&d.Freshwater>0),"crew draws remote drinking water");
        Check(visitor.Tile==tile&&visitor.Workforce.Assignments.Where(a=>a.Role==WorkforceRoles.Farmer).Sum(a=>a.Population)==10,"village and home farmers remain in place");
        w=Fixture(PastureMode.Home);var home=Advance(w);double homeFood=home.ManagedHerds.Sum(h=>h.AcceptedFood);var homeOutcome=Outcome("home",w,home);
        w=Fixture(PastureMode.Destination,0);var open=Advance(w);double openFood=open.ManagedHerds.Sum(h=>h.AcceptedFood);var openOutcome=Outcome("open",w,open);
        Check(open.Pastures.Any(r=>r.Status=="Open"&&r.Forage>0),"open pasture realizes forage");
        Check(openFood>homeFood,"open pasture improves accepted animal food over depleted home");
        w=Fixture();visitor=w.Camps.Last();tile=visitor.Tile;var paid=Advance(w);
        var paidOutcome=Outcome("paid",w,paid);
        Console.WriteLine("PASTURE_MATCHED "+System.Text.Json.JsonSerializer.Serialize(new[]{homeOutcome,openOutcome,paidOutcome}));
        var report=paid.Pastures.Single(r=>r.Status=="Accepted");var agreement=w.PastureAgreements.Single();
        Check(report.ContractedForage>0&&report.Payment>0,"paid pasture realizes both access and consideration");
        Near(report.Payment,report.ContractedForage*agreement.FoodPerForage,"payment follows realized contracted forage");
        Near(agreement.UsedForage,report.ContractedForage,"agreement allowance debits realized use once");
        Check(report.TravelWorkerYears>0&&report.AwayHerderYears>0,"physical travel and crew time reported");
        Check(visitor.Tile==tile,"village never moves during seasonal use");
        Check(paid.SubsistenceReceipts.Where(r=>r.PastureAgreement==agreement.Id).All(r=>r.Excess<1e-8),"lawful contract use is not a breach");
        Near(paid.ManagedHerds.Sum(h=>h.AcceptedFood),openFood,"open and paid access use the same physical pasture");
        var loaded=SaveCodec.Load(SaveCodec.Save(w));Advance(w);Advance(loaded,new PhaseExecution(4,1,true,1));
        Check(SaveCodec.Fingerprint(w)==SaveCodec.Fingerprint(loaded),"agreement saved continuation equals reversed-worker replay");
        w=Fixture();w.Camps[0].PasturePolicy.AcceptPaidAccess=false;plan=Trade.Plan(w);
        Check(plan.Pastures.Count==0&&plan.PastureReports.Any(r=>r.Status=="Refused"),"host can refuse closed-pasture access");
        w=Fixture();w.Camps[0].FoodNeedsMetRatio=.1;plan=Trade.Plan(w);
        Check(plan.Pastures.Count==0,"host subsistence pressure can refuse access");
        w=Fixture(PastureMode.Automatic);plan=Trade.Plan(w);
        Check(plan.Pastures.Count==1,"native automatic policy selects useful paid pasture");
        w=Fixture();plan=Trade.Plan(w);w.Camps.Last().PlantFood=0;opening=new TurnRecord();settlement=Trade.Settle(w,plan,opening);
        Check(w.Camps.Last().PastureRuntime==null&&w.PastureAgreements.Count==0,"failed payment activates no agreement");
        Check(opening.Pastures.Any(r=>r.Status=="Refused"&&r.Reason=="Payment unavailable"),"failed payment is explained");
        Rights();Simultaneous();ExpiryAndRefund();ObservationAndPolicy();
        Console.WriteLine("PASS: "+checks+" seasonal pasture assertions");return checks;
    }
}
