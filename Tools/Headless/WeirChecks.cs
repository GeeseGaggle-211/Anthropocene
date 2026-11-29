using System;
using System.Collections.Generic;
using System.Linq;
using Anthropocene.Simulation;

internal static class WeirChecks
{
    private static int checks;
    private static void Check(bool ok,string why){checks++;if(!ok)throw new Exception("Weir: "+why);}
    private static void Near(double a,double b,string why)=>Check(double.IsFinite(a)&&Math.Abs(a-b)<1e-7*Math.Max(1,Math.Abs(b)),why+$" ({a:R} vs {b:R})");
    internal static WorldState Fixture(bool learned=true)
    {
        var w=SubsistenceChecks.Fixture(true);var c=w.Camps[0];
        w.Config.Weirs=new WeirSettings();w.Config.Neolithic.SpecialistScaleMaxBonus=0;
        w.Config.BaseDays=91.25;w.Config.TurnDays=20*w.Config.DaysPerYear;
        w.Config.AnnualHumanGrowthRate=0;w.Config.DemographicModel=DemographicModel.LegacyQoLNetGrowth;
        int site=Site(w);var tile=w.Tiles[site];tile.Terrain=Terrain.Lake;tile.ElevationLevel=1;tile.WaterBody=WaterKind.Freshwater;
        tile.Food=100000;tile.PotentialFood=1000000;
        for(int k=0;k<4;k++){tile.Seasons[k].MaxFood=100000;tile.Seasons[k].MaxPotentialFood=1000000;tile.Seasons[k].Temperature=18;}
        var corners=new HexCorners(w.Config.Width,w.Config.Height);
        var edge=new RiverEdge {Id=0,FromVertex=corners.Corner(site,0),ToVertex=corners.Corner(site,1),Mouth=true,Flow=100,Width=1,FromSurface=2,ToSurface=1};
        ulong key=HexCorners.EdgeKey(edge.FromVertex,edge.ToVertex);
        foreach(int id in w.Map.Radius(site,1))for(int s=0;s<6;s++)
            if(HexCorners.EdgeKey(corners.Corner(id,s),corners.Corner(id,(s+1)%6))==key)
            {w.Tiles[id].RiverEdges??=Enumerable.Repeat(-1,6).ToArray();w.Tiles[id].RiverEdges[s]=0;
             if(edge.TileA<0){edge.TileA=id;edge.SideA=s;}else{edge.TileB=id;edge.SideB=s;}}
        w.Rivers.Add(edge);
        w.FisherySites.Add(new FisherySite {TileId=site,OperatorCampId=c.Id,Capital=2,LastUpdatedDays=w.Days});
        c.Inventory.Wood=c.Inventory.Clay=c.Inventory.Stone=c.Inventory.HandTools=10000;
        c.Inventory.Cloth=10000;c.PlantFood=100000;c.StationaryYears=100;c.StationaryTurns=5;c.EconomyAutomationTurns=-1;
        foreach(var camp in w.Camps){camp.People.Progression.Era=Era.Neolithic;camp.People.Memory.Explored.Add(site,w.Turn);}
        if(learned)c.People.NeolithicTechnologies.Add(WeirEconomy.Technology);
        return w;
    }
    private static int Site(WorldState w)=>w.Tiles.Single(t=>t.Aquatic).Id;
    private static ProductionOrder Order(int tile,double amount)
    {var order=new ProductionOrder(new[]{CraftGood.WeirConstruction},new Dictionary<CraftGood,double>());order.WeirTile=tile;order.WeirConstruction=amount;return order;}
    private static void Install(WorldState w,double capacity=1)=>WeirEconomy.Commit(w,w.Camps[0],Order(Site(w),capacity),capacity,w.Days);
    private static FishingAccessPlan Access(WorldState w,double years=20)=>FishingEconomy.BuildAccess(w,w.Camps[0],w.Camps[0].Tile,w.Camps[0].Population,w.Days,years*w.Config.DaysPerYear);
    private static TurnRecord Harvest(WorldState w,double owner,double visitor,double days)
    {
        int tile=Site(w);var claims=new[]{new Demand{Tile=tile,Entity=w.Camps[0].Id,Kind="FisheryHarvest",Food=owner},new Demand{Tile=tile,Entity=w.Camps[1].Id,Kind="FisheryHarvest",Food=visitor}}.ToList();
        TileEcologyResult Preview(int id,Demand[] d)=>EcologicalPressure.Integrate(w,id,d,w.Days,days,projectWood:false);
        var batch=SubsistenceClaims.Prepare(w,claims,w.Days,days,Preview);
        var result=Preview(tile,claims.ToArray());result.View.Commit(w.Tiles[tile]);
        var r=new TurnRecord{StartDays=w.Days,Duration=days};SubsistenceClaims.Commit(w,batch,new[]{result},r,w.Days+days);r.Transfers.AddRange(result.Transfers);
        var b=result.Balance;Near(b.StartingFood+b.FoodRecharge,b.EndingFood+b.FoodHarvest+b.FoodOverflow,"shared stock conservation");
        w.Days+=days;w.Turn++;w.History.Add(r);return r;
    }
    public static int Run()
    {
        checks=0;var w=Fixture(false);var c=w.Camps[0];int tile=Site(w);
        Check(WeirEconomy.Suitable(w,tile),"river mouth touches lake");
        w.Rivers[0].Mouth=false;Check(!WeirEconomy.Suitable(w,tile),"unconnected lake rejected");w.Rivers[0].Mouth=true;
        Check(!WeirEconomy.Suitable(w,c.Tile),"terrestrial river has no fish stock");
        WeirEconomy.Record(w,c,tile,0,100);Check(!c.People.CraftExperience.ContainsKey(WeirEconomy.Technology),"idle earns no progress");
        WeirEconomy.Record(w,c,c.Tile,100,100);Check(!c.People.CraftExperience.ContainsKey(WeirEconomy.Technology),"ineligible catch earns no progress");
        WeirEconomy.Record(w,c,tile,104,20);Near(c.People.CraftExperience[WeirEconomy.Technology],10,"progress bounded by realized useful catch");
        var copy=SaveCodec.Load(SaveCodec.Save(w));Near(copy.Camps[0].People.CraftExperience[WeirEconomy.Technology],10,"partial progress persists");
        w.Config.Neolithic.CraftMasteryThreshold=10;WeirEconomy.Close(w,new TurnRecord());Check(c.People.HasTech(WeirEconomy.Technology),"practice unlock at Close");
        Near(WeirEconomy.Multiplier(w,c,tile,20),1,"knowledge without structure gives no bonus");

        w=Fixture();c=w.Camps[0];tile=Site(w);var order=Order(tile,1);
        var recipe=NeolithicProduction.Recipes(w.Config).Single(r=>r.Good==CraftGood.WeirConstruction);
        double tools=10000,wood=c.Inventory.Wood,handTools=c.Inventory.HandTools,intervals=w.Config.TurnDays/w.Config.BaseDays;
        var r=new TurnRecord{Duration=w.Config.TurnDays};
        NeolithicProduction.Produce(w,c,recipe,WorkforceRoles.Craftsperson,1000,intervals,1,ref tools,r,order:order);
        Check(r.Production.Count==0,"only Builders manufacture weirs");
        double labor=NeolithicProduction.Produce(w,c,recipe,WorkforceRoles.Builder,1000,intervals,1,ref tools,r,order:order);
        Near(labor*w.Config.BaseDays/w.Config.DaysPerYear,5,"five direct Builder-years");
        Near(wood-c.Inventory.Wood,10,"ten Wood paid");Near(handTools-c.Inventory.HandTools,1,"tool service paid");
        Near(WeirEconomy.Multiplier(w,c,tile,20),1,"production receipt alone grants no retroactive service");
        WeirEconomy.Commit(w,c,order,r.Production.Single().Output,r.Duration);w.Days=r.Duration;
        Near(WeirEconomy.Capacity(w,c,tile,w.Days),1,"paid capital commits at boundary");
        double full=WeirEconomy.Multiplier(w,c,tile,40),first=WeirEconomy.Multiplier(w,c,tile,20);
        w.Days+=20*w.Config.DaysPerYear;Near(WeirEconomy.Capacity(w,c,tile,w.Days),.5,"decay without repair");
        Near((first+WeirEconomy.Multiplier(w,c,tile,20))/2,full,"integrated tending service subdivides");
        Near(WeirEconomy.Multiplier(w,w.Camps[1],tile,20),1,"neighbor receives no owned-structure bonus");
        copy=SaveCodec.Load(SaveCodec.Save(w));Near(WeirEconomy.Multiplier(copy,copy.Camps[0],tile,20),WeirEconomy.Multiplier(w,c,tile,20),"site age persists");
        order=Order(tile,.25);r=new TurnRecord{StartDays=w.Days,Duration=w.Config.TurnDays};wood=c.Inventory.Wood;
        NeolithicProduction.Produce(w,c,recipe,WorkforceRoles.Builder,1000,intervals,.25,ref tools,r,order:order);
        Near(wood-c.Inventory.Wood,2.5,"partial repair pays proportional Wood");
        WeirEconomy.Commit(w,c,order,r.Production.Single().Output,w.Days+r.Duration);w.Days+=r.Duration;
        Near(WeirEconomy.Capacity(w,c,tile,w.Days),.5,"partial repair adds to retained capacity");
        var ownerView=new AgentObservationBuilder().Build(w,c.Player);
        Near(ownerView.FishingGrounds.Single(g=>g.Tile==tile).WeirCapacity,.5,"owner observes installed capacity");
        var neighborView=new AgentObservationBuilder().Build(w,w.Camps[1].Player);
        Near(neighborView.FishingGrounds.Single(g=>g.Tile==tile).WeirCapacity,0,"neighbor cannot read private weir capacity");
        var dto=ObservationContract.Deserialize(ObservationContract.Serialize(ownerView,c.Mandate));
        Near(dto.FishingGrounds.Single(g=>g.Tile==tile).WeirCapacity,.5,"owner capacity survives schema 29 DTO");

        w=Fixture();c=w.Camps[0];tile=Site(w);c.Inventory.Wood=0;r=new TurnRecord{Duration=w.Config.TurnDays};
        NeolithicProduction.Produce(w,c,recipe,WorkforceRoles.Builder,1000,intervals,1,ref tools,r,order:Order(tile,1));
        Check(r.Production.Count==0&&WeirEconomy.Capacity(w,c,tile,w.Days)==0,"unfunded construction creates no capital");

        w=Fixture();c=w.Camps[0];tile=Site(w);
        var access=Access(w);Check(access.Grounds.Any(g=>g.OperatorCamp==c.Id),"visible operator retained in plan");
        var buy=WeirEconomy.Investment(w,c,access,20,7.5);
        Check(buy.Amount>0&&buy.Tile==tile,"productive ground repays real construction");
        Near(WeirEconomy.Investment(w,c,access,1,1000).Amount,0,"marginal investment rejected");
        c.PlantFood=0;
        var before=SaveCodec.Fingerprint(w);var ai=DemandController.Plan(w,c,EconomicIntent.From(c),out var aiOrder,out var allocation);
        Check(SaveCodec.Fingerprint(w)==before,"AI investment planning is pure");
        Check(aiOrder.WeirConstruction>0,"ordinary AI funds Builders (Fishers="+ai.Assignments.Where(a=>a.Role==WorkforceRoles.Fisher).Sum(a=>a.Population)+", request="+allocation.Requests.FirstOrDefault(q=>q.Good==CraftGood.WeirConstruction)?.Units+")");
        var prepared=TurnPlanner.Prepare(w,new Dictionary<int,List<Order>>());
        double authorized=prepared.Needs[c.Id].Production.GetValueOrDefault(CraftGood.WeirConstruction);
        Check(authorized>0,"automatic construction executable");
        var record=new TurnResolver().Resolve(w,prepared);
        Near(record.Production.Where(p=>p.Camp==c.Id&&p.Good==CraftGood.WeirConstruction).Sum(p=>p.Output),authorized,"funded output delivered");
        Near(WeirEconomy.Capacity(w,c,tile,w.Days),authorized,"only paid Builder output installs capital");
        copy=SaveCodec.Load(SaveCodec.Save(w));var parallel=new PhaseExecution(4,1,true,1);
        new TurnResolver().Resolve(w,TurnPlanner.Prepare(w,new Dictionary<int,List<Order>>()));
        new TurnResolver(parallel).Resolve(copy,TurnPlanner.Prepare(copy,new Dictionary<int,List<Order>>(),null,parallel));
        Check(SaveCodec.Fingerprint(w)==SaveCodec.Fingerprint(copy),"saved scalar/reversed-worker continuation");

        // Fixed edible target, existing improved ground, and a competing visitor.
        var ordinary=Fixture();var improved=SaveCodec.Load(SaveCodec.Save(ordinary));Install(improved);
        double multiplier=WeirEconomy.Multiplier(improved,improved.Camps[0],Site(improved),20);
        FishingAccessPlan Target(WorldState state,double yield)
        {var g=new FishingGroundPlan(Site(state),FishingRoute.Lake,1,FishingKnowledgeSource.Visible,true,1,1000,10000,1,2,1000,1000,new[]{0d,0d,0d,0d},yield);
         return new FishingAccessPlan(state.Camps[0].Id,state.Camps[0].Tile,100,state.Days,20*state.Config.DaysPerYear,20,20,1,new[]{g},new[]{g});}
        Near(Target(ordinary,10).CatchEnvelope(5),1000,"ordinary five Fishers deliver fixed target");
        Near(Target(improved,10*multiplier).CatchEnvelope(3),1000,"weir three Fishers deliver same target");
        var plainReceipt=Harvest(ordinary,1000,300,20*ordinary.Config.DaysPerYear);
        var weirReceipt=Harvest(improved,1000,300,20*improved.Config.DaysPerYear);
        Near(weirReceipt.Transfers.Sum(t=>t.Food),plainReceipt.Transfers.Sum(t=>t.Food),"equal realized catch with visitor");
        Near(improved.Tiles[Site(improved)].Food,ordinary.Tiles[Site(ordinary)].Food,"same depleted fish stock");
        Check(weirReceipt.Transfers.Any(t=>t.Entity==improved.Camps[1].Id&&t.Food>0),"visitor retains existing access");
        Near(WeirEconomy.Capacity(improved,improved.Camps[0],Site(improved),improved.Days),.5,"equal catch still charges deterioration");
        // Replenish exactly the lost half at the next boundary, and repeat the
        // equal-catch stock experiment. Costs include first assembly and repair.
        var repair=new TurnRecord{StartDays=improved.Days};var ic=improved.Camps[0];
        var repairOrder=Order(Site(improved),.5);double repairTools=ic.Inventory.HandTools;
        NeolithicProduction.Produce(improved,ic,recipe,WorkforceRoles.Builder,1000,intervals,.5,ref repairTools,repair,order:repairOrder);
        Near(repair.Production.Single().Output,.5,"half-capacity replacement paid");
        WeirEconomy.Commit(improved,ic,repairOrder,.5,improved.Days);
        Near(WeirEconomy.Multiplier(improved,ic,Site(improved),20),multiplier,"paid repair restores next-period tending service");
        var plainAgain=Harvest(ordinary,1000,300,20*ordinary.Config.DaysPerYear);
        var weirAgain=Harvest(improved,1000,300,20*improved.Config.DaysPerYear);
        Near(plainAgain.Transfers.Sum(t=>t.Food),weirAgain.Transfers.Sum(t=>t.Food),"replacement period equal realized catch");
        Near(ordinary.Tiles[Site(ordinary)].Food,improved.Tiles[Site(improved)].Food,"replacement period equal depletion and recovery");
        double yr=improved.Config.DaysPerYear/improved.Config.BaseDays;
        double woodYield=SpecialistProductivity.ExtractionRate(improved,ic,MaterialId.Wood,WorkforceRoles.Woodcutter)*yr;
        double stoneYield=SpecialistProductivity.ExtractionRate(improved,ic,MaterialId.Stone,WorkforceRoles.Stonecutter)*yr;
        var toolRecipe=NeolithicProduction.Recipes(improved.Config).Single(p=>p.Good==CraftGood.HandTools);
        double toolYield=SpecialistProductivity.CraftRate(improved,ic,toolRecipe,WorkforceRoles.Toolmaker)*yr;
        double upstream=15/woodYield+1.5/toolYield+1.5*toolRecipe.Stone/stoneYield;
        Check(120+7.5+upstream<200,"full 40-year construction/replacement bundle repays at productive equal-catch site");
        Check(WeirEconomy.SavedYears(improved.Config.Weirs,1,40)*.1<5+10/woodYield+1/toolYield+toolRecipe.Stone/stoneYield,
            "low-work site cannot repay complete construction bundle");
        Console.WriteLine($"WEIR_MATCH years=40 target=2000 plainFisherYears=200 weirFisherYears=120 builderYears=7.5 wood=15 handTools=1.5 extractionAndToolYears={upstream:R} remainingCapacity=.5 stockEqual=true visitor=true");
        // Synthetic dictionary occupancy probe of the O(1) service query only;
        // geography, validation and whole-game throughput are measured separately.
        foreach(int sites in new[]{80,1000,10000})
        {
            var scale=Fixture();var sc=scale.Camps[0];scale.Weirs=new Dictionary<int,WeirSite>();
            for(int i=0;i<sites;i++)scale.Weirs[i]=new WeirSite{Camp=sc.Id,Tile=i,Capacity=.5};
            foreach(double years in new[]{20d,2000d})
            {
                var clock=System.Diagnostics.Stopwatch.StartNew();long allocated=GC.GetAllocatedBytesForCurrentThread();double sum=0;
                for(int i=0;i<100000;i++)sum+=WeirEconomy.Multiplier(scale,sc,0,years);
                allocated=GC.GetAllocatedBytesForCurrentThread()-allocated;clock.Stop();
                Near(sum/100000,WeirEconomy.Multiplier(scale,sc,0,years),"sparse service scale "+sites+"/"+years);
                Console.WriteLine($"WEIR_SCALE sites={sites} years={years} queries=100000 ms={clock.Elapsed.TotalMilliseconds:F3} allocated={allocated}");
            }
        }
        Console.WriteLine("PASS: "+checks+" river-lake weir assertions");return checks;
    }
}
