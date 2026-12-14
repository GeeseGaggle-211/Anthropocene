using System;
using System.Collections.Generic;
using System.Linq;
using Anthropocene.Simulation;

internal static class FoodPreservationChecks
{
    private static int checks;
    private static void Check(bool ok, string message) { checks++; if (!ok) throw new Exception("Preservation: " + message); }
    private static void Near(double a, double b, string message) => Check(Math.Abs(a-b) < 1e-8 * Math.Max(1, Math.Abs(b)), message + " actual=" + a + " expected=" + b);
    private static WorldState Fixture(bool learned = false)
    {
        var w = FishingEconomyChecks.Fixture(100); var c = w.Camps[0];
        w.Config.Preservation = new FoodPreservationSettings();
        w.Config.FissionEnabled = w.Config.ImmigrationEnabled = w.Config.TradeEnabled = false;
        c.IsVillage = true; c.Inventory.Pots = 10;
        c.People.NeolithicTechnologies.Add(NeolithicTech.Pottery);
        if (learned) c.People.NeolithicTechnologies.Add(NeolithicTech.FoodPreservation);
        return w;
    }
    private static TurnRecord Evidence(WorldState w, double years = 20, bool surplus = false)
        => new TurnRecord { Demographics = new List<DemographicReport> { new DemographicReport {
            Camp = w.Camps[0].Id, StartingPopulation = 100, Years = years,
            FoodRequired = 100, FoodReceived = surplus ? 200 : 100, FoodConsumed = 100,
            FinalReserves = surplus ? NeolithicProduction.DesiredReserveFood(w,100) : 0 } } };
    private static double Progress(WorldState w) => w.Camps[0].People.CraftExperience.TryGetValue(NeolithicTech.FoodPreservation,out double p) ? p : 0;
    private static void Discovery()
    {
        var w = Fixture(); var c = w.Camps[0];
        FoodPreservation.Close(w,Evidence(w)); Near(Progress(w),20,"reserve pressure with supplied pottery grants annual practice");
        var half = Fixture(); half.Camps[0].Inventory.Pots = 5;
        FoodPreservation.Close(half,Evidence(half)); Near(Progress(half),10,"pottery supply scales practice");
        var surplus = Fixture(); FoodPreservation.Close(surplus,Evidence(surplus,surplus:true));
        Near(Progress(surplus),20,"surplus grants practice even with a full reserve");
        var split = Fixture(); FoodPreservation.Close(split,Evidence(split,10)); FoodPreservation.Close(split,Evidence(split,10));
        Near(Progress(split),Progress(w),"same exposure does not depend on number of turns");
        foreach (string reason in new[]{"no pots","no pottery","mobile","no handling","no motive","disabled","manufacturing"})
        {
            var x=Fixture(); var camp=x.Camps[0]; var evidence=Evidence(x);
            if(reason=="no pots")camp.Inventory.Pots=0;
            if(reason=="no pottery")camp.People.NeolithicTechnologies.Remove(NeolithicTech.Pottery);
            if(reason=="mobile")camp.IsVillage=false;
            if(reason=="no handling")evidence.Demographics[0].FoodReceived=0;
            if(reason=="no motive")evidence.Demographics[0].FinalReserves=NeolithicProduction.DesiredReserveFood(x,100);
            if(reason=="disabled")x.Config.Preservation=null;
            if(reason=="manufacturing") { evidence=Evidence(x,surplus:true);evidence.Demographics[0].ManufacturingFood=100; }
            FoodPreservation.Close(x,evidence);Near(Progress(x),0,"no progress: "+reason);
        }
        c.People.CraftExperience[NeolithicTech.FoodPreservation]=w.Config.Neolithic.CraftMasteryThreshold-1;
        FoodPreservation.Close(w,Evidence(w)); Check(FoodPreservation.Learned(w,c),"threshold unlocks without grants");
        var bytes=SaveCodec.Save(w);var saved=SaveCodec.Load(bytes);
        Check(FoodPreservation.Learned(saved,saved.Camps[0]),"knowledge and settings persist");
        Near(Progress(saved),Progress(w),"practice persists");
        w.Config.Preservation=null;
        var legacy=SaveCodec.Load(SaveCodec.Save(w));Check(legacy.Config.Preservation==null,"absent settings stay disabled");
        Near(FoodPreservation.StorageMultiplier(legacy,legacy.Camps[0]),1,"saved knowledge alone cannot enable feature");
    }
    private static void Benefits()
    {
        var w=Fixture(true);var c=w.Camps[0];
        Near(FishingEconomy.DistanceFactor(w,c,2),.875,"full pottery halves ordinary per-step loss");
        c.Inventory.Pots=5;Near(FishingEconomy.DistanceFactor(w,c,2),.8125,"partial pottery interpolates loss");
        c.Inventory.Pots=0;Near(FishingEconomy.DistanceFactor(w,c,2),.75,"no pots gives no distance benefit");
        c.Inventory.Pots=10;w.Config.NeolithicSailingEnabled=true;c.People.NeolithicTechnologies.Add(NeolithicTech.Sailing);
        Near(FishingEconomy.DistanceFactor(w,c,5),Math.Pow(.95,4),"preservation stacks with Sailing");
        Near(FishingEconomy.DistanceFactor(w,c,1),1,"no adjacent catch multiplier");
        Near(FishingEconomy.DistanceFactor(w,c,6),0,"no range extension");
        for(int x=11;x<=12;x++)
        {
            var tile=w.Tiles[w.Map.At(x,8)];tile.Environment=EnvironmentKind.Shallows;tile.Terrain=Terrain.Shallows;
            tile.ElevationLevel=0;tile.WaterBody=WaterKind.Saltwater;tile.Food=1000;tile.PotentialFood=2000;
            for(int season=0;season<4;season++)tile.Seasons[season]=new SeasonData{MaxFood=1000,MaxPotentialFood=2000,BiomassRecoveryPerDay=.02f};
        }
        var access=FishingEconomy.BuildAccess(w,c,c.Tile,c.Population,w.Days,w.Config.TurnDays);
        var distant=access.Candidates.Single(g=>g.TileId==w.Map.At(12,8));
        Near(distant.DistanceFactor,.95,"access-plan ground uses preservation retention");
        c.Inventory.Pots=0;
        var frozen=FishingEconomy.PreparePlan(w,c,access,100,0,w.Config.TurnDays,false);
        Near(frozen.Grounds.Single(g=>g.TileId==distant.TileId).DistanceFactor,.95,"prepared factors do not change after pot stock changes");
        Near(FishingEconomy.BuildAccess(w,c,c.Tile,c.Population,w.Days,w.Config.TurnDays).Candidates.Single(g=>g.TileId==distant.TileId).DistanceFactor,.9,"new preparation reads lost pottery support");
        c.Inventory.Pots=10;
        c.IsVillage=false;Near(FishingEconomy.DistanceFactor(w,c,2),.9,"mobile crews receive no village preservation logistics");c.IsVillage=true;
        double natural=NeolithicProduction.NaturalStorageCapacity(w,c,0);
        Near(NeolithicProduction.StorageCapacity(w,c,0),natural+1600,"food capacity doubles per pot");
        Near(NeolithicProduction.StorageCapacity(w,c,100),natural+1600,"storage is independent of turn length");
        Near(NeolithicProduction.StorageCapacityAfterPotDepreciation(w,c,0,20),natural+1440,"forecast uses improved capacity after pot decay");
        double learnedTarget=NeolithicProduction.TargetPots(w,c,20);
        c.People.NeolithicTechnologies.Remove(NeolithicTech.FoodPreservation);
        Near(NeolithicProduction.TargetPots(w,c,20),2*learnedTarget,"planner requests fewer pots for same reserve");
        c.People.NeolithicTechnologies.Add(NeolithicTech.FoodPreservation);
        w.Config.GoodsStorageEnabled=true;w.Config.GrowthReserveYears=0;w.Config.GoodsBaseStoragePerResident=0;
        var storage=GoodsStorage.Begin(w,c,0,c.Population,0,0,true);
        Near(storage.Capacity(0,10),800,"preservation does not enlarge goods volume");
        Near(storage.Capacity(natural+800,10),400,"food density leaves appropriate shared pot space");
        Near(storage.FoodCapacity(10,200),natural+1200,"goods use physical space before food density conversion");
        Near(storage.FoodCapacity(0,0),natural,"no pots cannot create capacity");
        var fingerprint=SaveCodec.Fingerprint(w);FoodPreservation.PotteryCoverage(w,c);NeolithicProduction.TargetPots(w,c,20);
        FishingEconomy.DistanceFactor(w,c,5);Check(fingerprint==SaveCodec.Fingerprint(w),"benefit and forecast reads are pure");
        foreach(var bad in new[]{double.NaN,double.PositiveInfinity,-1.0}) {
            var s=new FoodPreservationSettings{StorageMultiplier=bad};bool rejected=false;try{s.Validate();}catch(ArgumentException){rejected=true;}Check(rejected,"invalid settings rejected");
        }
    }
    private static void Replay()
    {
        var w=Fixture();var c=w.Camps[0];
        w.Config.Neolithic.CraftMasteryThreshold=.000001;
        c.PlantFood=0;
        // Ordinary prepare/resolve must supply the discovery evidence itself.
        var orders=new Dictionary<int,List<Order>>{{c.Player,new List<Order>()}};
        var replay=SaveCodec.Load(SaveCodec.Save(w));
        var prepared=TurnPlanner.Prepare(w,orders);
        var r=new TurnResolver(new PhaseExecution(1)).Resolve(w,prepared);
        new TurnResolver(new PhaseExecution(4)).Resolve(replay,TurnPlanner.Prepare(replay,orders));
        Check(r.Demographics.Single().FoodReceived>0,"native receipt supplies real food handling");
        Check(FoodPreservation.Learned(w,c),"ordinary Close discovers preservation");
        Check(SaveCodec.Fingerprint(w)==SaveCodec.Fingerprint(replay),"scalar/worker saved replay agrees");
        var restored=SaveCodec.Load(SaveCodec.Save(w));
        new TurnResolver().Resolve(w,TurnPlanner.Prepare(w,orders));
        new TurnResolver().Resolve(restored,TurnPlanner.Prepare(restored,orders));
        Check(SaveCodec.Fingerprint(w)==SaveCodec.Fingerprint(restored),"learned next-turn continuation agrees");
    }
    public static int Run() { checks=0;Discovery();Benefits();Replay();Console.WriteLine("PASS: "+checks+" food preservation assertions");return checks; }
}
