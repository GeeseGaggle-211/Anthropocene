using System;
using System.Collections.Generic;
using System.Linq;
using Anthropocene.Simulation;
internal static class LivestockChecks
{
    private static int checks;
    private static void Check(bool x,string why){checks++;if(!x)throw new Exception("Livestock: "+why);}
    private static void Near(double a,double b,string why)=>Check(double.IsFinite(a)&&Math.Abs(a-b)<1e-7*Math.Max(1,Math.Abs(b)),why+$" ({a} vs {b})");
    internal static WorldState Fixture()
    {
        var w=SubsistenceChecks.Fixture(false);w.Config.Pastures=null;w.Config.Livestock=new LivestockSettings();w.Config.Agriculture=new AgriculturalTechnologySettings{PloughEnabled=true};
        w.Config.TradeEnabled=w.Config.TradeFoodEnabled=true;w.Config.TurnDays=w.Config.DaysPerYear;w.Config.CropHarvestingOnly=true;w.Config.AnnualLandFoodEnabled=true;
        foreach(var species in w.Config.Species)species.GrowthRate=0;
        foreach(var t in w.Tiles)
        {
            t.Food=100;t.PotentialFood=1000;t.Freshwater=10000;
            for(int i=0;i<4;i++){t.Seasons[i].MaxFood=0;t.Seasons[i].MaxPotentialFood=1000;t.Seasons[i].MaxFreshwater=10000;t.Seasons[i].FoodRecoveryPerDay=.01f;t.Seasons[i].BiomassRecoveryPerDay=.01f;}
        }
        w.Herds.Clear();var seller=w.Camps[0];w.Herds.Add(new Herd{Id=601,DomesticCamp=seller.Id,OwnerSociety=seller.SocietyId,Tile=seller.Tile,Species="cattle",Animals=20,GrowthRemainder=.6,DeathRemainder=.4});
        foreach(var c in w.Camps)
        {
            c.IsVillage=true;c.EconomyAutomationTurns=0;c.PlantFood=10000;c.AnimalFood=1000;c.AquaticFood=1000;c.Inventory.FarmTools=1000;c.Inventory.Cloth=c.Inventory.LightHousingUnits=10000;
            c.People.NeolithicTechnologies.Add(NeolithicTech.Plough);c.LivestockPolicy=new LivestockPolicy{Automatic=false,Buy=c!=seller,Sell=c==seller,TargetAnimals=8,MaximumSalePercent=50};
            c.Workforce=new PopulationLedger{Assignments=new List<PopulationAssignment>{new PopulationAssignment{Role=WorkforceRoles.Farmer,Population=2},new PopulationAssignment{Role=WorkforceRoles.Herder,Population=4}}};c.EconomicLabor=new EconomicLaborPlan();
            var t=w.Tiles[c.Tile];t.CultivationCapital=1;t.CultivationOperator=c.Id;t.CultivationOperatingFraction=1;
            if(c!=seller)ContactKnowledge.RecordTrade(w,c.People,seller);
        }
        seller.LivestockPolicy.UseTraction=false;return w;
    }
    private static double[] Foods(WorldState w)=>new[]{w.Camps.Sum(c=>c.PlantFood),w.Camps.Sum(c=>c.AnimalFood),w.Camps.Sum(c=>c.AquaticFood)};
    private static void Exchange()
    {
        var w=Fixture();string before=SaveCodec.Fingerprint(w);var plan=LivestockEconomy.Attach(w,new TradePlan());
        Check(SaveCodec.Fingerprint(w)==before,"handshake is pure");Check(plan.Livestock.Sum(a=>a.Animals)==10,"simultaneous commitments reserve source animals once");
        var food=Foods(w);var record=new TurnRecord();var settlement=Trade.Settle(w,plan,record);var source=w.Herds.Single();source.Animals=6;
        LivestockEconomy.Close(w,settlement,record);
        Check(w.Herds.Sum(h=>h.Animals)==6&&record.Livestock.Sum(r=>r.Delivered)==6,"partial delivery conserves remaining live animals");
        Check(record.Livestock.Any(r=>r.Status=="Partial delivery")&&record.Livestock.Any(r=>r.Status=="Delivery failed"),"canonical short delivery is explained");
        Near(record.Livestock.Sum(r=>r.Payment),900,"only delivered animals are paid for");Near(record.Livestock.Sum(r=>r.Refund),600,"undelivered commitments are refunded");
        for(int i=0;i<3;i++)Near(Foods(w)[i],food[i],"exchange conserves typed food "+i);
        Near(w.Herds.Sum(h=>h.GrowthRemainder),.6,"partial split conserves growth remainder");Near(w.Herds.Sum(h=>h.DeathRemainder),.4,"partial split conserves mortality remainder");
        LivestockEconomy.Close(w,settlement,record);Near(record.Livestock.Sum(r=>r.Payment),900,"closing settlement is idempotent");
        w=Fixture();plan=LivestockEconomy.Attach(w,new TradePlan());food=Foods(w);record=new TurnRecord();settlement=Trade.Settle(w,plan,record);w.Herds.Single().DomesticCamp=3;
        LivestockEconomy.Close(w,settlement,record);Check(record.Livestock.All(r=>r.Delivered==0),"changed ownership cannot deliver another village's animals");for(int i=0;i<3;i++)Near(Foods(w)[i],food[i],"failed ownership refunds typed payment "+i);
        w=Fixture();plan=LivestockEconomy.Attach(w,new TradePlan());foreach(var c in w.Camps.Skip(1))c.Food=0;record=new TurnRecord();settlement=Trade.Settle(w,plan,record);LivestockEconomy.Close(w,settlement,record);
        Check(w.Herds.Sum(h=>h.Animals)==20&&record.Livestock.All(r=>r.Status=="Payment failed"),"unfunded delivery transfers no animals");
        w=Fixture();w.Camps[0].LivestockPolicy.Sell=false;Check(LivestockEconomy.Attach(w,new TradePlan()).Livestock.Count==0,"seller can refuse");
        w=Fixture();w.Camps[1].LivestockPolicy.Automatic=true;Check(!LivestockEconomy.Attach(w,new TradePlan()).Livestock.Any(a=>a.Buyer==2),"native policy refuses a poor mixed-field purchase despite affordable stores");
    }
    private static WorldState Farm()
    {
        var w=Fixture();var buyer=w.Camps[1];var source=w.Herds.Single();source.DomesticCamp=buyer.Id;source.OwnerSociety=buyer.SocietyId;buyer.Tile=w.Map.At(2,2);source.Tile=buyer.Tile;source.Animals=4;
        buyer.Workforce.Assignments.Single(a=>a.Role==WorkforceRoles.Farmer).Population=4;buyer.Workforce.Assignments.Single(a=>a.Role==WorkforceRoles.Herder).Population=2;
        foreach(int id in CultivationEconomy.Footprint(w,buyer)){w.Tiles[id].CultivationCapital=1;w.Tiles[id].CultivationOperator=buyer.Id;w.Tiles[id].CultivationOperatingFraction=1;}
        foreach(var c in w.Camps)c.LivestockPolicy.Buy=c.LivestockPolicy.Sell=false;return w;
    }
    private static void Traction()
    {
        var w=Farm();var c=w.Camps[1];var h=w.Herds.Single();double human= CultivationEconomy.HarvestProductivity(w,c);double humanMaintenance=AgriculturalTechnology.MaintenanceEfficiency(w,c);
        string before=SaveCodec.Fingerprint(w);var plan=LivestockEconomy.Attach(w,new TradePlan());Check(SaveCodec.Fingerprint(w)==before,"draft quotation is pure");Check(plan.Drafts.ContainsKey(c.Id),"fed cattle and plough form a complete draft bundle");
        var p=plan.Drafts[c.Id];double stock=c.PlantFood,water=w.Tiles.Sum(t=>t.Freshwater);var record=new TurnRecord();var settlement=Trade.Settle(w,plan,record);
        Near(stock-c.PlantFood,p.Feed,"draft feed is paid once");Near(water-w.Tiles.Sum(t=>t.Freshwater),p.Water,"draft water leaves actual stock once");
        Check(CultivationEconomy.HarvestProductivity(w,c)>human&&AgriculturalTechnology.MaintenanceEfficiency(w,c)>humanMaintenance,"funded draft service improves eligible plough work");
        double animal= CultivationEconomy.HarvestProductivity(w,c);double annualBase=w.Config.GatherPerPerson*w.Config.DaysPerYear/w.Config.BaseDays;double target=p.Animals*p.Years/w.Config.Livestock.AnimalsPerFarmer*animal*annualBase;
        Console.WriteLine("TRACTION_FIXED_OUTPUT "+System.Text.Json.JsonSerializer.Serialize(new{cropOutput=target,humanFarmerYears=target/(human*annualBase),draftFarmerYears=target/(animal*annualBase),totalDraftLaborYears=target/(animal*annualBase)+CultivationEconomy.Workers(c,WorkforceRoles.Herder)*p.Years,feedReplacementGathererYears=p.Feed/annualBase,wholeHerdCareYears=CultivationEconomy.Workers(c,WorkforceRoles.Herder)*p.Years,ploughUnits=p.Animals*p.Years/w.Config.Livestock.AnimalsPerFarmer/w.Config.Neolithic.FarmToolFarmerYearsPerUnit,careWorkerYears=p.CareWorkerYears,feed=p.Feed,workFeed=p.WorkFeed,water=p.Water,animalYears=p.Animals*p.Years,farmerYears=p.Animals*p.Years/w.Config.Livestock.AnimalsPerFarmer}));
        Check(target/animal<target/human,"fixed crop output requires less eligible farmer work");
        var view=c.WithPrivateInventory();view.DraftRuntime=null;Near(LivestockEconomy.Provision(c,h.Id,80,4),40,"funded half of herd leaves ordinary requests");
        Near(LivestockEconomy.Fraction(c,h),.5,"same animal-time is withheld from products and breeding");
        w=Farm();c=w.Camps[1];c.PlantFood=0;Check(LivestockEconomy.Attach(w,new TradePlan()).Drafts.Count==0,"scarce feed disables the draft bonus");
        Near(CultivationEconomy.HarvestProductivity(w,c),human,"human-powered plough remains available without feed");
        w=Farm();foreach(var t in w.Tiles)t.Freshwater=0;Check(LivestockEconomy.Attach(w,new TradePlan()).Drafts.Count==0,"scarce opening water disables traction");
        w=Farm();c=w.Camps[1];c.Inventory.FarmTools=0;Check(LivestockEconomy.Attach(w,new TradePlan()).Drafts.Count==0,"animals cannot replace the plough");
        w=Farm();w.Herds.Single().Species="goat";Check(LivestockEconomy.Attach(w,new TradePlan()).Drafts.Count==0,"goats are not draft cattle");
        w=Farm();w.Camps[1].Workforce.Assignments.RemoveAll(a=>a.Role==WorkforceRoles.Herder);Check(LivestockEconomy.Attach(w,new TradePlan()).Drafts.Count==0,"draft animals require assigned care");
        w=Farm();plan=LivestockEconomy.Attach(w,new TradePlan());w.Camps[1].Workforce.Assignments.RemoveAll(a=>a.Role==WorkforceRoles.Farmer);record=new TurnRecord();Trade.Settle(w,plan,record);Check(w.Camps[1].DraftRuntime==null,"changed field staffing cannot activate unstaffed traction");
    }
    private static void MatchedHarvest()
    {
        var rows=new List<object>();double? target=null;
        foreach(bool draft in new[]{false,true})
        {
            var w=Farm();var c=w.Camps[1];w.Camps.RemoveAll(x=>x.Id!=c.Id);c.Population=200;
            c.Workforce.Assignments.Single(a=>a.Role==WorkforceRoles.Farmer).Population=draft?4:8;
            c.LivestockPolicy.UseTraction=draft;c.AnimalFood=c.AquaticFood=0;c.PlantFood=draft?6.600277777777778:.01;
            if(!draft){w.Herds.Clear();c.Workforce.Assignments.RemoveAll(a=>a.Role==WorkforceRoles.Herder);}
            var record=new TurnResolver().Resolve(w,new Dictionary<int,List<Order>>());
            double crop=record.Transfers.Where(t=>t.Entity==c.Id&&t.Kind=="Cultivation").Sum(t=>t.Food);
            if(target.HasValue)Near(crop,target.Value,"matched human and animal turns deliver equal actual crop harvest");else target=crop;
            Check(crop>100,"matched comparison realizes useful crop output");
            rows.Add(new{draft,crop,farmerYears=draft?4:8,herderYears=draft?2:0,animals=w.Herds.Sum(h=>h.Animals),feed=record.Traction?.Sum(r=>r.Feed)??0,water=record.Traction?.Sum(r=>r.Water)??0,forgoneAnimalFood=record.Traction?.Sum(r=>r.AnimalFoodForgone)??0});
        }
        Console.WriteLine("TRACTION_MATCHED_HARVEST "+System.Text.Json.JsonSerializer.Serialize(rows));
    }
    private static void FundingAndTime()
    {
        var w=Farm();var c=w.Camps[1];var plan=LivestockEconomy.Attach(w,new TradePlan());var full=plan.Drafts[c.Id];
        w.Config.TurnDays/=2;var half=LivestockEconomy.Attach(w,new TradePlan()).Drafts[c.Id];
        Near(half.Feed*2,full.Feed,"feed follows physical duration");Near(half.Water*2,full.Water,"water follows physical duration");Near(half.Animals*half.Years*2,full.Animals*full.Years,"draft animal-time subdivides without annual loops");
        w=Farm();c=w.Camps[1];plan=LivestockEconomy.Attach(w,new TradePlan());full=plan.Drafts[c.Id];c.PlantFood=full.Feed/2;
        var record=new TurnRecord();Trade.Settle(w,plan,record);Near(record.Traction.Single().Feed,full.Feed/2,"partial available fodder funds partial service");Near(c.DraftRuntime.Animals,full.Animals/2,"partial payment cannot earn full traction");
        w=Farm();var herd=w.Herds.Single();double feed=herd.Animals*w.Config.GetSpecies(herd.Species).FoodConsumption*w.Config.TurnDays/w.Config.BaseDays;
        double water=herd.Animals*w.Config.GetSpecies(herd.Species).FreshwaterConsumption*w.Config.TurnDays/w.Config.BaseDays;
        record=new TurnResolver().Resolve(w,new Dictionary<int,List<Order>>());var traction=record.Traction.Single();
        Near(record.Transfers.Where(t=>t.Kind=="Herd").Sum(t=>t.PotentialFood)+traction.Feed-traction.WorkFeed,feed,"funded feed replaces ordinary grazing exactly once");
        Near(record.Transfers.Where(t=>t.Kind=="Herd").Sum(t=>t.Freshwater)+traction.Water,water,"funded water replaces ordinary herd water exactly once");
        Check(traction.AnimalFoodForgone>0,"actual draft work withholds competing animal products");
        w=Fixture();c=w.Camps[1];c.Tile=w.Map.At(5,8);c.LivestockPolicy.Automatic=true;c.LivestockPolicy.TargetAnimals=4;c.Workforce.Assignments.Single(x=>x.Role==WorkforceRoles.Farmer).Population=4;
        foreach(int id in CultivationEconomy.Footprint(w,c)){w.Tiles[id].CultivationCapital=1;w.Tiles[id].CultivationOperator=c.Id;}
        c.Workforce.Assignments.RemoveAll(x=>x.Role==WorkforceRoles.Herder);w.Camps[0].LivestockPolicy.Automatic=true;
        Check(LivestockEconomy.Attach(w,new TradePlan()).Livestock.Any(x=>x.Buyer==c.Id),"native farmer can acquire a starter herd before staffing its next turn");
    }
    private static void Saving()
    {
        var w=Farm();var c=w.Camps[1];w.Camps.RemoveAll(x=>x.Id!=c.Id);c.Population=200;c.PlantFood=c.AnimalFood=c.AquaticFood=0;
        c.LivestockPolicy.Automatic=true;w.Config.DemographicModel=DemographicModel.PhysicalMortalityV1;
        var plan=LivestockEconomy.Attach(w,new TradePlan());Check(plan.Drafts.Count==0&&plan.LivestockSavings.TryGetValue(c.Id,out double target)&&target>0,"AI plans next-turn fodder before it has opening stores");
        var r=new TurnResolver().Resolve(w,new Dictionary<int,List<Order>>());
        Check(c.PlantFood>0&&r.LivestockSavings.Single().PlantHeld>0,"useful fodder is retained from actual food after meals");
        Check(r.Demographics.Single().Nutrition>.99,"future fodder does not displace funded current meals");
        plan=LivestockEconomy.Attach(w,new TradePlan());Check(plan.Drafts.ContainsKey(c.Id),"retained fodder funds the next opening's draft service");
        var loaded=SaveCodec.Load(SaveCodec.Save(w));new TurnResolver().Resolve(w,new Dictionary<int,List<Order>>());new TurnResolver().Resolve(loaded,new Dictionary<int,List<Order>>());
        Check(SaveCodec.Fingerprint(w)==SaveCodec.Fingerprint(loaded),"livestock savings and following service survive save continuation");
        w=Farm();c=w.Camps[1];c.LivestockPolicy.Automatic=true;c.PlantFood=c.AnimalFood=c.AquaticFood=0;w.Camps.RemoveAll(x=>x.Id!=c.Id);
        foreach(var t in w.Tiles){t.Food=t.PotentialFood=0;for(int i=0;i<4;i++)t.Seasons[i].MaxFood=t.Seasons[i].MaxPotentialFood=0;}
        r=new TurnResolver().Resolve(w,new Dictionary<int,List<Order>>());Near(c.PlantFood,0,"short meals create no imaginary fodder reserve");
        w=Fixture();c=w.Camps[1];c.Tile=w.Map.At(5,8);c.LivestockPolicy.Automatic=true;c.LivestockPolicy.TargetAnimals=4;c.PlantFood=c.AnimalFood=c.AquaticFood=0;c.Workforce.Assignments.Single(x=>x.Role==WorkforceRoles.Farmer).Population=4;w.Camps[2].LivestockPolicy.Buy=false;
        foreach(int id in CultivationEconomy.Footprint(w,c)){w.Tiles[id].CultivationCapital=1;w.Tiles[id].CultivationOperator=c.Id;}
        plan=LivestockEconomy.Attach(w,new TradePlan());Check(plan.Livestock.Count==0&&plan.LivestockSavings.TryGetValue(c.Id,out double cash)&&cash>0,"AI can save toward a beneficial unaffordable offer without receiving free animals");
        w=Farm();c=w.Camps[1];c.LivestockPolicy.Automatic=true;c.Population=2000;
        foreach(var t in w.Tiles)t.Freshwater=20;
        plan=LivestockEconomy.Attach(w,new TradePlan());Check(plan.Drafts.ContainsKey(c.Id)&&plan.Drafts[c.Id].Water<plan.Drafts[c.Id].WaterSources.Keys.Sum(t=>w.Tiles[t].Freshwater),"limited opening water supports a bounded share while leaving stock for ordinary claims");
    }
    private static void EndToEnd()
    {
        var w=Fixture();w.Camps[2].LivestockPolicy.Buy=false;var r=new TurnResolver().Resolve(w,new Dictionary<int,List<Order>>());
        Check(r.Livestock.Any(x=>x.Buyer==2&&x.Delivered>0),"pastoral village delivers live cattle to farmer");
        Check(r.Traction.All(x=>x.Camp!=2),"arriving cattle cannot work in the seller's turn");
        w.Camps[1].LivestockPolicy.Buy=false;var loaded=SaveCodec.Load(SaveCodec.Save(w));
        r=new TurnResolver().Resolve(w,new Dictionary<int,List<Order>>());new TurnResolver(new PhaseExecution(4,1,true,1)).Resolve(loaded,new Dictionary<int,List<Order>>());
        Check(r.Traction.Any(x=>x.Camp==2&&x.Feed>0&&x.Water>0),"buyer puts purchased cattle to funded work next turn");
        Check(SaveCodec.Fingerprint(w)==SaveCodec.Fingerprint(loaded),"exchange and traction save continuation is deterministic");
        string before=SaveCodec.Fingerprint(w);var o=new AgentObservationBuilder().Build(w,1);var own=o.Settlements.Single(c=>c.Id==2);
        Check(own.LivestockEnabled&&own.TractionReceipts.Length==1,"owner observes paid traction costs");
        var dto=ObservationContract.Deserialize(ObservationContract.Serialize(o,w.Camps[1].Mandate));Check(dto.Schema==31&&dto.Settlements.Single(c=>c.Id==2).TractionReceipts.Length==1,"schema 31 carries traction receipts");
        own.LivestockPolicy.TargetAnimals=99;own.TractionReceipts[0].Feed=99;Check(SaveCodec.Fingerprint(w)==before,"observations are detached and pure");
        var e=EconomicIntent.From(w.Camps[1]);e.Livestock.MaximumSalePercent=101;Check(EconomicIntents.Validate(o,own,e)!=null,"invalid sale fraction is rejected");
        w.Camps[1].LivestockPolicy.Species="missing-species";bool rejected=false;
        try{SaveCodec.Load(SaveCodec.Save(w));}catch(InvalidOperationException){rejected=true;}
        Check(rejected,"invalid saved livestock policy is rejected on load");
    }
    public static int Run(){checks=0;Exchange();Traction();MatchedHarvest();FundingAndTime();Saving();EndToEnd();Console.WriteLine("PASS: "+checks+" livestock and traction assertions");return checks;}
}
