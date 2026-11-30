using System;
using System.Collections.Generic;
using System.Linq;
using Anthropocene.Simulation;

internal static class SharedRelocationFoodChecks
{
    private static int checks;
    private static void Check(bool ok,string message){checks++;if(!ok)throw new Exception("Shared relocation food: "+message);}
    private static void Near(double a,double b,string message)=>Check(double.IsFinite(a)&&Math.Abs(a-b)<1e-8*Math.Max(1,Math.Abs(b)),message+$" ({a:R}, {b:R})");
    internal static WorldState Fixture()
    {
        var w=SubsistenceChecks.Fixture(false);w.Herds.Clear();w.Camps.RemoveAt(1);
        w.Config.SharedRelocationFoodEnabled=true;w.Config.DemographicModel=DemographicModel.PhysicalMortalityV1;
        w.Config.GatherFraction=1;w.Config.GatherPerPerson=100;w.Config.PopulationScale=1;
        w.Config.AnnualLandFoodEnabled=true;w.Config.LandUseDamagePerYear=0;w.Config.ConditionRecoveryPerYear=0;
        w.Config.TurnDays=20*w.Config.DaysPerYear;
        foreach(var c in w.Camps)
        {
            c.IsVillage=false;c.PlantFood=c.AnimalFood=c.AquaticFood=0;c.Workforce=new PopulationLedger();
            Array.Clear(c.Technologies,0,c.Technologies.Length);c.People.Technology=Technology.None;
        }
        var tile=w.Tiles[w.Camps[0].Tile];tile.Food=1000;tile.PotentialFood=10000;
        for(int i=0;i<4;i++){tile.Seasons[i].MaxFood=1000;tile.Seasons[i].MaxPotentialFood=10000;}
        return w;
    }
    private static SocialSettlementState State(Camp c)=>SocialRelocationForecastCache.Existing(c,c.Population,c.PlantFood,c.AnimalFood,c.AquaticFood,c.Workforce);
    public static int Run()
    {
        checks=0;var w=Fixture();var first=w.Camps[0];var last=w.Camps[1];
        var service=new SharedRelocationFood(w);string before=SaveCodec.Fingerprint(w);
        double own=service.Plant(last,last);
        Near(own,0,"late-ID camp cannot claim food already exposed to an earlier neighbor");
        var requests=service.Claims(first,Knowledge.Visible(w,first.Player)).Concat(service.Claims(last,Knowledge.Visible(w,last.Player))).ToArray();
        double receipt=requests.GroupBy(d=>d.Tile).Sum(g=>FoodHorizonForecast.Tile(w,g.Key,w.Days,w.Config.TurnDays,g).Transfers.Where(t=>t.Entity==last.Id).Sum(t=>t.Food));
        Near(own,receipt,"crowded forecast matches authoritative fixed-claim receipt");
        Near(service.Plant(first,first),1000,"earlier camp receives the one finite stock");
        Check(SaveCodec.Fingerprint(w)==before,"queries leave state and ecology unchanged");
        var cache=new SocialRelocationForecastCache(w,w.Camps);var fixedForecast=cache.Forecast(State(last));
        w.Config.SharedRelocationFoodEnabled=false;
        var optimistic=new SocialRelocationForecastCache(w,w.Camps).Forecast(State(last));
        Check(optimistic.PlantFoodProduction>fixedForecast.PlantFoodProduction+100,"regression catches isolated-envelope overstatement");
        Check(optimistic.Nutrition>fixedForecast.Nutrition,"shared food reaches nutrition forecast");
        w.Config.SharedRelocationFoodEnabled=true;
        first.Population=5000;first.Inventory.Cloth=987654;first.PlantFood=987654;
        first.Workforce.Assignments=new List<PopulationAssignment>{new PopulationAssignment{Role=WorkforceRoles.Craftsperson,Population=5000}};
        Near(new SharedRelocationFood(w).Plant(last,last),own,"private foreign headcount, workforce and stores do not change pressure");
        var idle=first.WithPrivateInventory();idle.Workforce=new PopulationLedger{Assignments=new List<PopulationAssignment>{new PopulationAssignment{Role=WorkforceRoles.Craftsperson,Population=5000}}};
        Near(new SharedRelocationFood(w).Plant(last,last,id=>id==first.Id?idle:null),1000,"agreed counterpart departure releases its own labor-bound claim");
        w=Fixture();last=w.Camps[1];first=w.Camps[0];w.Camps.Remove(first);
        Near(new SharedRelocationFood(w).Plant(last,last),1000,"isolated catchment retains its physical food");
        w.Camps.Add(first);first.Tile=w.Map.At(0,0);
        Near(new SharedRelocationFood(w).Plant(last,last),1000,"hidden distant camp does not change food");
        w.Tiles[first.Tile].Food=999999;first.Population=999999;
        Near(new SharedRelocationFood(w).Plant(last,last),1000,"hidden stocks and population remain irrelevant");
        w=Fixture();first=w.Camps[0];last=w.Camps[1];w.Camps.Remove(last);
        var daughter=first.WithPrivateInventory();daughter.Id=-first.Id-1;daughter.Workforce=new PopulationLedger();
        double source=new SharedRelocationFood(w).Plant(first,first,additional:daughter);
        double child=new SharedRelocationFood(w).Plant(daughter,first,id=>id==first.Id?first:null);
        Near(source+child,1000,"parent and daughter share one food budget");Near(child,0,"new daughter does not gain negative-ID priority");
        w=Fixture();var saved=SaveCodec.Load(SaveCodec.Save(w));
        Near(new SharedRelocationFood(saved).Plant(saved.Camps[1],saved.Camps[1]),new SharedRelocationFood(w).Plant(w.Camps[1],w.Camps[1]),"saved configuration and forecast continuation");
        var parallel=new PhaseExecution(4,1,true,1);
        var scalar=w.Camps.Select(c=>new SocialRelocationForecastCache(w,w.Camps).Forecast(State(c)).PlantFoodProduction).ToArray();
        var sharedCache=new SocialRelocationForecastCache(w,w.Camps);
        var worker=parallel.Map(w.Camps.ToArray(),c=>sharedCache.Forecast(State(c)).PlantFoodProduction);
        Check(scalar.SequenceEqual(worker),"shared cache scalar and reversed-worker equality");
        var a=SocialRelocationChecks.World(3);a.Config.SharedRelocationFoodEnabled=true;
        a.Config.FissionEnabled=true;a.Config.GatherPerPerson=20;
        a.Camps[0].WaterNeedsMetRatio=.1;a.Camps[1].WaterNeedsMetRatio=.2;
        var b=SaveCodec.Load(SaveCodec.Save(a));b.Camps.Reverse();b.Societies.Reverse();
        var ra=new TurnResolver();var rb=new TurnResolver(new PhaseExecution(4,1,true,1));
        for(int turn=0;turn<3;turn++)
        {
            ra.Resolve(a,new Dictionary<int,List<Order>>());rb.Resolve(b,new Dictionary<int,List<Order>>());
            Check(SaveCodec.Fingerprint(a)==SaveCodec.Fingerprint(b),"enabled full-turn saved and reversed-worker replay "+turn);
            TurnResolver.Invariants(a);TurnResolver.Invariants(b);
        }
        a=FissionChecks.Busy();a.Config.DemographicModel=DemographicModel.PhysicalMortalityV1;
        a.Config.SharedRelocationFoodEnabled=true;a.Config.FissionSiteSelection=FissionSiteSelection.AcceptedRenewableFood;
        b=SaveCodec.Load(SaveCodec.Save(a));b.Camps.Reverse();b.Societies.Reverse();
        int founded=0;long searches=0;
        for(int turn=0;turn<3;turn++)
        {
            ra.Resolve(a,new Dictionary<int,List<Order>>());rb.Resolve(b,new Dictionary<int,List<Order>>());
            founded+=a.History.Last().Fissions.Count;searches+=ra.LastMetrics.FissionShortlists;
            Check(SaveCodec.Fingerprint(a)==SaveCodec.Fingerprint(b),"enabled fission saved and reversed-worker replay "+turn);
            TurnResolver.Invariants(a);
        }
        Check(searches>0,"enabled replay evaluates actual daughter sites");
        Check(founded>0,"enabled replay commits daughter settlements");
        Console.WriteLine("PASS: "+checks+" shared relocation food assertions");return checks;
    }
}
