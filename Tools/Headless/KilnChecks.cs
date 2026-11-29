using System;
using System.Collections.Generic;
using System.Linq;
using Anthropocene.Simulation;

internal static class KilnChecks
{
    private static int checks;
    private static void Check(bool ok, string why) { checks++; if (!ok) throw new Exception("Kiln: " + why); }
    private static void Near(double a, double b, string why) => Check(double.IsFinite(a) && Math.Abs(a-b) < 1e-7 * Math.Max(1,Math.Abs(b)), why + $" ({a:R} vs {b:R})");
    internal static WorldState Fixture(bool learned = true)
    {
        var w = NeolithicChecks.Fixture(); var c = w.Camps[0];
        w.Config.Kilns = new KilnSettings(); w.Config.Neolithic.SpecialistScaleMaxBonus = 0;
        w.Config.EconomicAllocation = EconomicAllocationStrategy.DemandControl;
        c.IsVillage = true; c.StationaryTurns = 5; c.StationaryYears = 100;
        c.People.NeolithicTechnologies.AddRange(NeolithicTech.FirstTier);
        if (learned) c.People.NeolithicTechnologies.Add(NeolithicTech.KilnFiring);
        c.Inventory.Clay = c.Inventory.Wood = c.Inventory.Stone = c.Inventory.HandTools = 10000;
        c.Inventory.HousingMaterial = 100; c.Inventory.Cloth = 1000;
        c.PlantFood = 100000; c.EconomyAutomationTurns = -1;
        return w;
    }
    private static double Produce(WorldState w, CraftGood good, double demand, TurnRecord r, string role = WorkforceRoles.Potter, ProductionOrder order = null)
    {
        var recipe = NeolithicProduction.Recipes(w.Config).Single(x => x.Good == good);
        double intervals = r.Duration / w.Config.BaseDays, equipment = 100000;
        return NeolithicProduction.Produce(w,w.Camps[0],recipe,role,10000,intervals,demand,ref equipment,r,order:order);
    }
    public static int Run()
    {
        checks=0;
        var w=Fixture(false); var c=w.Camps[0];
        var r=new TurnRecord { StartDays=w.Days,Duration=w.Config.TurnDays };
        Produce(w,CraftGood.Pots,0,r); Check(!c.People.CraftExperience.ContainsKey(NeolithicTech.KilnFiring),"idle earns nothing");
        Produce(w,CraftGood.Pots,2,r,WorkforceRoles.Craftsperson); Check(!c.People.CraftExperience.ContainsKey(NeolithicTech.KilnFiring),"generalist does not earn kiln discovery");
        Produce(w,CraftGood.Pots,3,r); Near(c.People.CraftExperience[NeolithicTech.KilnFiring],3,"useful Potter work");
        var copy=SaveCodec.Load(SaveCodec.Save(w)); Near(copy.Camps[0].People.CraftExperience[NeolithicTech.KilnFiring],3,"partial progress saved");
        c.Inventory.Pots=NeolithicProduction.TargetPots(w,c,20); Produce(w,CraftGood.Pots,1000,r);
        Near(c.People.CraftExperience[NeolithicTech.KilnFiring],3,"excess target earns nothing");
        w.Config.Neolithic.CraftMasteryThreshold=3; KilnEconomy.Close(w,r); Check(c.People.HasTech(NeolithicTech.KilnFiring),"Close unlock");

        w=Fixture();c=w.Camps[0];r=new TurnRecord { Duration=w.Config.TurnDays };
        Produce(w,CraftGood.KilnPots,100,r); Near(c.Inventory.Pots,0,"knowledge without equipment has no effect");
        KilnEconomy.Commit(w,c,1,w.Days);
        double service=KilnEconomy.Service(w,c,20); Check(service>18 && service<20,"finite decaying service");
        double fuel=c.Inventory.Wood, clay=c.Inventory.Clay, tools=c.Inventory.HandTools;
        double work=Produce(w,CraftGood.KilnPots,10,r);
        Near(c.Inventory.Pots,10,"kiln makes ordinary Pots"); Near(fuel-c.Inventory.Wood,1,"fuel charged"); Near(clay-c.Inventory.Clay,10,"clay charged"); Near(tools-c.Inventory.HandTools,10,"tool output service charged");
        var ordinary=Fixture(); double plain=Produce(ordinary,CraftGood.Pots,10,new TurnRecord { Duration=w.Config.TurnDays });
        Near(work,plain/2,"equal storage output halves Potter labor");
        Near(NeolithicProduction.StorageCapacity(w,c,0),NeolithicProduction.StorageCapacity(ordinary,ordinary.Camps[0],0),"equal realized storage");
        Produce(w,CraftGood.KilnPots,100,r); Near(c.Inventory.Pots,service,"repeated receipts cannot reuse capacity");
        c.Inventory.Wood=0; double before=c.Inventory.Pots; Produce(w,CraftGood.KilnPots,100,r);Near(c.Inventory.Pots,before,"no fuel no firing");
        Produce(w,CraftGood.Pots,1,r);Near(c.Inventory.Pots,before+1,"ordinary firing remains possible");
        double first=KilnEconomy.Service(w,c,10); w.Days+=10*w.Config.DaysPerYear;
        Near(first+KilnEconomy.Service(w,c,10),service,"service subdivision");
        Near(KilnEconomy.Capacity(w,c,80*w.Config.DaysPerYear),.5,"80-year half-life");
        int old=c.Tile;c.Tile++;Near(KilnEconomy.Capacity(w,c,w.Days),0,"moving leaves kiln behind");c.Tile=old;
        copy=SaveCodec.Load(SaveCodec.Save(w));Near(KilnEconomy.Capacity(copy,copy.Camps[0],copy.Days),KilnEconomy.Capacity(w,c,w.Days),"site continuation");

        w=Fixture();c=w.Camps[0];
        string fingerprint=SaveCodec.Fingerprint(w);
        var intent=DemandController.Plan(w,c,EconomicIntent.From(c),out var order,out var allocation);
        Check(SaveCodec.Fingerprint(w)==fingerprint,"AI plan is pure");
        var request=allocation.Requests.SingleOrDefault(q=>q.Good==CraftGood.KilnConstruction);
        Check(request!=null && request.Granted>0,"AI funds useful kiln investment");
        Check(intent.Assignments.Any(a=>a.Role==WorkforceRoles.Builder && a.Population>0),"AI staffs Builders");
        var prepared=TurnPlanner.Prepare(w,new Dictionary<int,List<Order>>());
        double authorized=prepared.Needs[c.Id].Production.GetValueOrDefault(CraftGood.KilnConstruction);
        Check(authorized>0,"prepared construction is executable");
        r=new TurnResolver().Resolve(w,prepared);
        double built=r.Production.Where(p=>p.Good==CraftGood.KilnConstruction).Sum(p=>p.Output);
        Near(built,authorized,"builder grant delivered");Near(KilnEconomy.Capacity(w,c,w.Days),built,"only paid capital exists");
        Near(r.Production.Where(p=>p.Good==CraftGood.KilnPots).Sum(p=>p.Output),0,"new construction has no retroactive firing");
        var buildReceipt=r.Production.Single(p=>p.Good==CraftGood.KilnConstruction);
        Near(buildReceipt.HousingMaterial,built*w.Config.Kilns.HousingMaterials,"builder material paid");
        copy=SaveCodec.Load(SaveCodec.Save(w));
        new TurnResolver().Resolve(w,TurnPlanner.Prepare(w,new Dictionary<int,List<Order>>()));
        new TurnResolver().Resolve(copy,TurnPlanner.Prepare(copy,new Dictionary<int,List<Order>>()));
        Check(SaveCodec.Fingerprint(w)==SaveCodec.Fingerprint(copy),"exact saved next turn");
        w=Fixture();c=w.Camps[0];c.Inventory.Pots=1000000;
        // A storage-sufficient site has no target and cannot justify a kiln.
        w.Config.GrowthReserveYears=0;
        DemandController.Plan(w,c,EconomicIntent.From(c),out order,out allocation);
        Near(order.KilnConstruction,0,"no useful storage demand no construction");
        w=Fixture();c=w.Camps[0];KilnEconomy.Commit(w,c,10,w.Days);
        c.Workforce.Assign(WorkforceRoles.Craftsperson,1,c.Population);
        c.CraftingPriorities = new CraftingPriorities { HandTools=0, Pots=1, Cloth=0, FarmTools=0, Housing=0, Tools=0 };
        double intervals=w.Config.TurnDays/w.Config.BaseDays;
        var forecast=MaterialEconomy.Forecast(w,c,NeolithicProduction.Recipes(w.Config),intervals,20,10000);
        Check(forecast[CraftGood.Pots]>0 && forecast[CraftGood.KilnPots]==0,"manual generalists retain ordinary firing beside an idle kiln");
        var parallel=new PhaseExecution(4,1,true,1);
        copy=SaveCodec.Load(SaveCodec.Save(w));
        new TurnResolver().Resolve(w,TurnPlanner.Prepare(w,new Dictionary<int,List<Order>>()));
        new TurnResolver(parallel).Resolve(copy,TurnPlanner.Prepare(copy,new Dictionary<int,List<Order>>(),null,parallel));
        Check(SaveCodec.Fingerprint(w)==SaveCodec.Fingerprint(copy),"scalar and reversed workers agree with installed kilns");
        ScaleProbe();
        Console.WriteLine("PASS: "+checks+" kiln capital assertions");return checks;
    }

    // Isolate the new sparse mechanic; this is not a whole mature-world benchmark.
    private static void ScaleProbe()
    {
        foreach (int sites in new[] {80,1000,10000})
        {
            var w=Fixture(); var c=w.Camps[0];
            w.Config.Width=128; w.Config.Height=128;
            w.Tiles=Enumerable.Range(0,128*128).Select(i=>new Tile {Id=i}).ToArray();
            w.Kilns=new Dictionary<int,KilnSite>();
            for (int i=0;i<sites;i++) w.Kilns[i]=new KilnSite {Camp=c.Id,Tile=i,Capacity=1};
            c.Tile=0; c.Population=sites*1000;
            KilnEconomy.Validate(w);
            foreach (double years in new[] {.25,20,2000})
            {
                double sum=0, expected=KilnEconomy.Service(w,c,years);
                var clock=System.Diagnostics.Stopwatch.StartNew();
                long allocated=GC.GetAllocatedBytesForCurrentThread();
                for (int i=0;i<100000;i++) sum+=KilnEconomy.Service(w,c,years);
                allocated=GC.GetAllocatedBytesForCurrentThread()-allocated;
                clock.Stop();
                Near(sum/100000,expected,"sparse service scale "+sites+"/"+years);
                Console.WriteLine($"KILN_SCALE sites={sites} population={c.Population} years={years} queries=100000 ms={clock.Elapsed.TotalMilliseconds:F3} allocated={allocated}");
            }
        }
    }
}
