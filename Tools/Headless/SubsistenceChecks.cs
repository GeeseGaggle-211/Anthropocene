using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Anthropocene.Simulation;

internal static class SubsistenceChecks
{
    private static int checks;
    private static void Check(bool ok, string why) { checks++; if (!ok) throw new Exception("Subsistence: " + why); }
    private static void Near(double a, double b, string why, double tolerance = 1e-8)
        => Check(double.IsFinite(a) && Math.Abs(a - b) <= tolerance * Math.Max(1, Math.Abs(b)), why + $" ({a:R} != {b:R})");
    internal static WorldState Fixture(bool fish, int reservation = 70)
    {
        var w = FishingEconomyChecks.Fixture(100);
        w.Config.Subsistence = new SubsistenceSettings();
        w.Config.AquaticUseDamagePerYear = 0;
        w.Config.FissionEnabled = w.Config.ImmigrationEnabled = w.Config.TradeEnabled = false;
        w.Config.StarvationGraceTurns = 100;
        foreach (var t in w.Tiles)
        {
            t.Food = t.PotentialFood = 0;
            for (int k = 0; k < 4; k++) { t.Seasons[k].MaxFood = t.Seasons[k].MaxPotentialFood = 0; t.Seasons[k].FoodRecoveryPerDay = t.Seasons[k].BiomassRecoveryPerDay = 0; }
        }
        var home = w.Camps[0]; home.IsVillage = true;
        home.SubsistencePolicy = new SubsistencePolicy { FishHomePercent = reservation, PastureHomePercent = reservation };
        var adjacent = w.Map.Neighbors(home.Tile).OrderBy(x => x).ToArray();
        int site = adjacent[0];
        var tile = w.Tiles[site];
        tile.Food = fish ? 100 : 0; tile.PotentialFood = 100;
        if (fish) { tile.Terrain = Terrain.Shallows; tile.ElevationLevel = 0; tile.WaterBody = WaterKind.Saltwater; tile.FreshwaterSource = FreshwaterSource.None; tile.Freshwater = 0; }
        for (int k = 0; k < 4; k++) { tile.Seasons[k].MaxFood = fish ? 100 : 0; tile.Seasons[k].MaxPotentialFood = 100; if (fish) tile.Seasons[k].MaxFreshwater = 0; }
        for (int i = 1; i <= 2; i++)
        {
            w.Societies.Add(new Society { Id = 100 + i, Player = i, Policy = new PolicyState(), Memory = new ContactMemory(w.Config.Width) });
            w.Camps.Add(new Camp { Id = i + 1, SocietyId = 100 + i, Player = i, Tile = adjacent[i], Population = 100 });
        }
        w.PlayerCount = 3; w.NextId = 700; Ownership.Bind(w);
        foreach (var c in w.Camps)
        {
            c.People.Technologies[(int)Technology.Watercraft] = true;
            c.People.Technologies[(int)Technology.AnimalHusbandry] = true;
            c.People.Technologies[(int)Technology.Cultivation] = true;
            c.People.Technology = Technology.Cultivation;
            c.People.NeolithicTechnologies.AddRange(NeolithicTech.FirstTier);
            c.FoodNeedsMetRatio = 1;
            w.Herds.Add(new Herd { Id = 600 + c.Id, Tile = c.Tile, DomesticCamp = c.Id, Species = "goat", Animals = 10 });
        }
        return SaveCodec.Load(SaveCodec.Save(w));
    }
    private static int Site(WorldState w) => w.Tiles.Single(t => t.PotentialFood > 0).Id;
    private static List<Demand> Requests(WorldState w, bool fish, double each = 20, double home = 0)
    {
        int tile = Site(w);
        return w.Camps.Where(c => c.Id != 1 || home > 0).Select(c => new Demand { Tile = tile,
            Entity = fish ? c.Id : 600 + c.Id, Kind = fish ? "FisheryHarvest" : "Herd",
            Food = fish ? c.Id == 1 ? home : each : 0,
            PotentialFood = fish ? 0 : c.Id == 1 ? home : each }).ToList();
    }
    private static TurnRecord Harvest(WorldState w, List<Demand> requests, double days = 90)
    {
        TileEcologyResult Preview(int id, Demand[] d) => EcologicalPressure.Integrate(w, id, d, w.Days, days, projectWood: false);
        var batch = SubsistenceClaims.Prepare(w, requests, w.Days, days, Preview);
        var results = requests.GroupBy(d => d.Tile).OrderBy(g => g.Key).Select(g => Preview(g.Key, g.ToArray())).ToArray();
        foreach (var result in results) result.View.Commit(w.Tiles[result.Balance.Tile]);
        var record = new TurnRecord { StartDays = w.Days, Duration = days };
        SubsistenceClaims.Commit(w, batch, results, record, w.Days + days);
        record.Transfers.AddRange(results.SelectMany(r => r.Transfers));
        foreach (var r in results)
        {
            var b = r.Balance;
            Near(b.StartingBiomass + b.BiomassRecharge, b.EndingBiomass + b.BiomassHarvest + b.BiomassOverflow, "biomass mass balance");
            Near(b.StartingFood + b.FoodRecharge, b.EndingFood + b.FoodHarvest + b.FoodOverflow, "food mass balance");
        }
        w.Days += days; w.Turn++; w.History.Add(record); SubsistenceClaims.Validate(w);
        return record;
    }
    private static void Rights()
    {
        foreach (bool fish in new[] { true, false })
        {
            var w = Fixture(fish); int site = Site(w);
            var r = Harvest(w, Requests(w, fish));
            foreach (var receipt in r.SubsistenceReceipts) Near(receipt.Realized, 15, "100/70 two visitors get 15 each " + fish);
            Near(w.Tiles[site].PotentialFood, 70, "unused home reservation stays physical");
            r = Harvest(w, Requests(w, fish)); Near(r.SubsistenceReceipts.Sum(x => x.Realized), 0, "next turn cannot reset visitor rights");
            w = Fixture(fish); r = Harvest(w, Requests(w, fish, 20, 70));
            Near(r.SubsistenceReceipts.Single(x => x.Visitor == 1).Realized, 70, "home reservation and shared allowance reconcile");
            Near(r.SubsistenceReceipts.Where(x => x.Visitor != 1).Sum(x => x.Realized), 30, "visitor collective budget");
            w = Fixture(fish, 0); r = Harvest(w, Requests(w, fish, 80, 80));
            foreach (var receipt in r.SubsistenceReceipts) Near(receipt.Realized, 100.0 / 3, "zero is common access including home");
            w = Fixture(fish, 100); r = Harvest(w, Requests(w, fish)); Near(r.SubsistenceReceipts.Sum(x => x.Realized), 0, "closed to visitors");
            w = Fixture(fish); w.Camps[0].IsVillage = false; r = Harvest(w, Requests(w, fish, 80));
            foreach (var receipt in r.SubsistenceReceipts) Near(receipt.Realized, 50, "unclaimed sites are proportional open access");
            w = Fixture(fish); w.Camps[1].SubsistencePolicy = new SubsistencePolicy { OveruseFish = true, OverusePasture = true };
            r = Harvest(w, Requests(w, fish));
            Near(r.SubsistenceReceipts.Single(x => x.Visitor == 2).Realized, 20, "deliberate visitor harvest");
            Near(r.SubsistenceReceipts.Single(x => x.Visitor == 2).Excess, 5, "excess from actual receipt");
            Check(r.SubsistenceReceipts.Single(x => x.Visitor == 2).Detected, "visible breach detected");
            Near(w.Camps[0].SubsistenceGrievances.Sum(x => x.Amount), 5, "grievance attributed to responsible visitor");
            Check(SubsistenceClaims.ObserveReceipts(w, 0).Where(x => x.Visitor == 2)
                .All(x => x.Requested == 0 && x.Authorized == 0 && x.Excess == 5), "observed breach hides foreign planning requests");
            Near(w.Tiles[Site(w)].PotentialFood, 65, "violation debits physical stock once");
            w = Fixture(fish); w.Camps[1].Tile = w.Map.At(0, 0);
            w.Camps[1].SubsistencePolicy = new SubsistencePolicy { OveruseFish = true, OverusePasture = true };
            r = Harvest(w, Requests(w, fish));
            Check(!r.SubsistenceReceipts.Single(x => x.Visitor == 2).Detected, "unidentified visitor stays private");
            Check(w.Camps[0].SubsistenceGrievances == null, "hidden breach does not create grievance");
            Check(!SubsistenceClaims.ObserveReceipts(w, 0).Any(x => x.Visitor == 2), "claimant observation hides unidentified action");
            Check(SubsistenceClaims.ObserveReceipts(w, 1).Any(x => x.Excess > 0), "actor sees own overuse");
            // Same stock under finer cadence: requests scale with physical time.
            var whole = Fixture(fish); var split = Fixture(fish);
            Harvest(whole, Requests(whole, fish, 40), 180);
            Harvest(split, Requests(split, fish, 20), 90); Harvest(split, Requests(split, fish, 20), 90);
            Near(split.Tiles[Site(split)].PotentialFood, whole.Tiles[Site(whole)].PotentialFood, "subdivision does not renew stock rights");
            Near(split.SubsistenceClaims.Sum(x => x.Common), whole.SubsistenceClaims.Sum(x => x.Common), "carried visitor credit subdivision");
            // Submission order and actor labels cannot buy extra harvest.
            w = Fixture(fish); var reverse = Requests(w, fish); reverse.Reverse(); r = Harvest(w, reverse);
            foreach (var receipt in r.SubsistenceReceipts) Near(receipt.Realized, 15, "request permutation invariance");
            var loaded = SaveCodec.Load(SaveCodec.Save(w));
            Near(loaded.SubsistenceClaims.Sum(x => x.Home), w.SubsistenceClaims.Sum(x => x.Home), "rights save round trip");
            Harvest(w, Requests(w, fish)); Harvest(loaded, Requests(loaded, fish));
            Check(SaveCodec.Fingerprint(w) == SaveCodec.Fingerprint(loaded), "save continuation exactly matches");
            string fp = SaveCodec.Fingerprint(w);
            var obs = new AgentObservationBuilder().Build(w, 0);
            Check(obs.SubsistenceClaims.All(x => x.Home == 0 && x.Common == 0 && x.Stock == 0), "claim observations disclose no private credits");
            Check(SaveCodec.Fingerprint(w) == fp, "observation is pure");
        }
    }
    private static void RevisedDetection()
    {
        foreach(bool fish in new[]{true,false})
        {
            var w=Fixture(fish); w.Config.Subsistence.IdentifyVisibleFishingCrews=true;
            w.Camps[1].Tile=w.Map.At(0,0);
            w.Camps[1].SubsistencePolicy=new SubsistencePolicy {OveruseFish=true,OverusePasture=true};
            var r=Harvest(w,Requests(w,fish));
            Check(r.SubsistenceReceipts.Single(x=>x.Visitor==2).Detected==fish,
                "visible resident fishing crew identifies source; private herd owner remains hidden");
            var observed=SubsistenceClaims.ObserveReceipts(w,0).Where(x=>x.Visitor==2).ToArray();
            Check(fish ? observed.Length==1 && observed[0].Requested==0 && observed[0].Authorized==0 && observed[0].Excess>0 : observed.Length==0,
                "witnessed actual catch exposes no private request or herd association");
            if(fish) Check(w.Camps[0].SubsistenceGrievances.Single(g=>g.Visitor==2).Amount>0,"witnessed violation creates grievance");
        }
        foreach(string kind in new[]{"Camp","Fishing","Foraging"})
        {
            var w=Fixture(true);w.Config.Subsistence.IdentifyVisibleFishingCrews=true;
            var visitor=w.Camps[1];visitor.Tile=w.Map.At(0,0);
            visitor.SubsistencePolicy=new SubsistencePolicy{OveruseFish=true};
            var requests=Requests(w,true);
            var demand=requests.Single(d=>d.Entity==visitor.Id);demand.Kind=kind;
            if(kind!="Camp")
            {
                var hunter=new Hunter{Id=710,SourceCamp=visitor.Id,Tile=Site(w),Population=10,Player=visitor.Player,SocietyId=visitor.SocietyId};
                w.Hunters.Add(hunter);demand.Entity=hunter.Id;
            }
            var observed=Harvest(w,requests).SubsistenceReceipts.Single(x=>x.Visitor==visitor.Id);
            Check(observed.Detected && observed.Excess>0,"visible actual fishing identifies the party across "+kind);
            Check(SubsistenceClaims.ObserveReceipts(w,0).Single(x=>x.Visitor==visitor.Id).Requested==0,"party attribution keeps intent private for "+kind);
        }
        var closed=Fixture(true,100);closed.Config.Subsistence.IdentifyVisibleFishingCrews=true;
        closed.Camps[1].Tile=closed.Map.At(0,0);
        var none=Harvest(closed,Requests(closed,true));
        Check(none.SubsistenceReceipts.All(x=>!x.Detected),"zero-catch requests do not reveal visiting crews");
        Check(!SubsistenceClaims.ObserveReceipts(closed,0).Any(x=>x.Visitor==2),"claimant cannot see hidden zero-output intent");
        var hidden=Fixture(true);hidden.Config.Subsistence.IdentifyVisibleFishingCrews=true;
        int site=Site(hidden), far=hidden.Map.Radius(hidden.Camps[0].Tile,3).First(t=>hidden.Map.Distance(t,hidden.Camps[0].Tile)==3);
        var source=hidden.Tiles[site]; var destination=hidden.Tiles[far];
        destination.Terrain=source.Terrain;destination.ElevationLevel=source.ElevationLevel;
        destination.WaterBody=source.WaterBody;destination.Food=destination.PotentialFood=100;
        for(int k=0;k<4;k++) destination.Seasons[k]=source.Seasons[k];
        source.Food=source.PotentialFood=0;
        hidden.Camps[0].LastSelectedFishingGrounds=new List<int>{far};
        hidden.Camps[1].SubsistencePolicy=new SubsistencePolicy{OveruseFish=true};
        var unseen=Harvest(hidden,Requests(hidden,true));
        Check(unseen.SubsistenceReceipts.Any(x=>x.Visitor==2 && x.Claimant==1 && x.Realized>0),"hidden-ground privacy check includes actual claimed catch");
        Check(unseen.SubsistenceReceipts.Where(x=>x.Visitor==2).All(x=>!x.Detected),"fishing outside claimant vision stays unobserved");
    }
    private static void EfficientNets()
    {
        var w=Fixture(true);var c=w.Camps[0];
        var original=NeolithicProduction.Recipes(w.Config).Single(r=>r.Good==CraftGood.FishingTools);
        w.Config.Subsistence.EfficientNetCrafting=true;
        var net=NeolithicProduction.Recipes(w.Config).Single(r=>r.Good==CraftGood.FishingTools);
        Near(net.PlantFood,original.PlantFood*.5,"revised net uses half the fiber");
        Near(net.Stone,original.Stone*.5,"revised net uses half the stone");
        Near(net.Wood,original.Wood*.5,"revised net uses half the wood");
        Near(net.Rate,original.Rate*1.25,"revised net is 25 percent faster to weave");
        c.Inventory.Wood=c.Inventory.Stone=c.Inventory.Tools=100;c.PlantFood=100;c.Inventory.FishingTools=0;
        var record=new TurnRecord();double equipment=100;
        NeolithicProduction.Produce(w,c,net,WorkforceRoles.Weaver,100,1,4,ref equipment,record,new ToolCoverageBudget(w,c,1));
        Near(record.Production.Sum(r=>r.Output),4,"actual revised net production meets demand");
        Near(100-c.PlantFood,4*net.PlantFood,"actual revised fiber debit matches recipe");
        Near(100-c.Inventory.Stone,4*net.Stone,"actual revised stone debit matches recipe");
        Near(100-c.Inventory.Wood,4*net.Wood,"actual revised wood debit matches recipe");
        var loaded=SaveCodec.Load(SaveCodec.Save(w));
        Check(loaded.Config.Subsistence.EfficientNetCrafting,"crafting switch persists");
        w.Config.Subsistence.NetmakingEnabled=false;
        var plain=NeolithicProduction.Recipes(w.Config).Single(r=>r.Good==CraftGood.FishingTools);
        Near(plain.PlantFood,0,"ordinary fishing gear retains original recipe");Near(plain.Wood,1,"ordinary gear gets no net material discount");
    }

    private static void Technologies()
    {
        var w = Fixture(true); var c = w.Camps[0];
        c.Workforce.Assign(WorkforceRoles.Fisher, 10, c.Population); c.Inventory.FishingTools = 100;
        int site = Site(w); w.Tiles[site].Food = w.Tiles[site].PotentialFood = 100000;
        for (int k = 0; k < 4; k++) w.Tiles[site].Seasons[k].MaxFood = w.Tiles[site].Seasons[k].MaxPotentialFood = 100000;
        var plain = FishingEconomy.BuildAccess(w, c, c.Tile, c.Population, w.Days, w.Config.TurnDays);
        double before = plain.CatchEnvelope(2, 100);
        c.People.NeolithicTechnologies.Add(SubsistenceTechnology.Netmaking);
        var net = FishingEconomy.BuildAccess(w, c, c.Tile, c.Population, w.Days, w.Config.TurnDays);
        double after = net.CatchEnvelope(2, 100);
        Check(after > before, "net technique increases equipped catch in real fishing envelope");
        Near(plain.CatchEnvelope(3, 100), after, "two equipped net fishers meet the same target as three ordinary equipped fishers");
        Near(net.CatchEnvelope(2, 0), plain.CatchEnvelope(2, 0), "un-equipped fishers receive no net bonus");
        var recipe = NeolithicProduction.Recipes(w.Config).Single(x => x.Good == CraftGood.FishingTools);
        Check(recipe.PlantFood > 0 && recipe.Specialist == WorkforceRoles.Weaver, "nets require fiber and weaving labor");
        c.Inventory.Wood = c.Inventory.Stone = 100; c.PlantFood = 10000; c.Inventory.FishingTools = 0; c.Inventory.Tools = 100;
        c.People.NeolithicTechnologies.Remove(SubsistenceTechnology.Netmaking);
        w.Config.Neolithic.CraftMasteryThreshold = .01;
        var record = new TurnRecord(); double tools = 100;
        double fiberBefore = c.PlantFood;
        NeolithicProduction.Produce(w, c, recipe, WorkforceRoles.Weaver, 1000, 1, 1, ref tools, record, new ToolCoverageBudget(w, c, 1));
        Near(fiberBefore - c.PlantFood, record.Production.Sum(x => x.PlantFood), "actual net fiber debit equals receipt");
        Check(record.Production.Sum(x => x.WorkerIntervals) > 0, "actual net craft work");
        Check(!c.People.HasTech(SubsistenceTechnology.Netmaking), "useful craft discovery waits for Close");
        SubsistenceTechnology.Close(w, record);
        Check(c.People.HasTech(SubsistenceTechnology.Netmaking), "mixed agricultural fisher discovers netmaking through craft path");
        c.Workforce.Assign(WorkforceRoles.Herder, 10, c.Population);
        var oldPlan = HerdingTooling.Plan(w, c, 1, 10);
        c.People.NeolithicTechnologies.Add(SubsistenceTechnology.Dairying);
        var newPlan = HerdingTooling.Plan(w, c, 1, 10);
        Check(newPlan.Capacity <= oldPlan.Capacity, "milking cannot create extra herding labor");
        Near(SubsistenceTechnology.ForageMultiplier(w, c, "goat"), 1.15, "dairy forage priced");
        Near(SubsistenceTechnology.FoodMultiplier(w, c, "antelope"), 1, "ineligible species gets no dairy food");
        c.People.NeolithicTechnologies.Remove(SubsistenceTechnology.Dairying);
        SubsistenceTechnology.RecordDairy(w, c, "goat", 0, 10000);
        Check(!c.People.CraftExperience.ContainsKey(SubsistenceTechnology.Dairying), "no dairy discovery from unusable output");
        SubsistenceTechnology.RecordDairy(w, c, "goat", 100000, 10000);
        SubsistenceTechnology.Close(w, record); Check(c.People.HasTech(SubsistenceTechnology.Dairying), "agricultural herd owner discovers dairying");
        var intent = EconomicIntent.From(c); intent.Subsistence = new SubsistencePolicy { FishHomePercent = 101 };
        var observation = new AgentObservationBuilder().Build(w, c.Player);
        Check(OrderRules.Validate(observation, new Order(OrderKind.Economy, c.Id) { Economy = intent }) != null, "invalid reservation rejected through action contract");
        intent.Subsistence.FishHomePercent = 0;
        Check(OrderRules.Validate(observation, new Order(OrderKind.Economy, c.Id) { Economy = intent }) == null, "valid policy accepted through action contract");
        var p = new SubsistencePolicy { Automatic = true }; c.CivicStratification = 0;
        var healthy = SubsistenceClaims.ChoosePolicy(w, c, p); c.FoodNeedsMetRatio = .5;
        var hungry = SubsistenceClaims.ChoosePolicy(w, c, p);
        Check(hungry.FishHomePercent > healthy.FishHomePercent, "local subsistence pressure changes policy");
        Console.WriteLine($"NET fixed labor: catch {before:R} -> {after:R}; fixed target labor ratio {before / after:R}");
    }
    private static void SharedFishingPaths()
    {
        var w = Fixture(true); int tile = Site(w);
        w.Hunters.Add(new Hunter { Id = 500, SourceCamp = 2, Player = 1, SocietyId = 101, Tile = tile, Population = 10 });
        var r = Harvest(w, new List<Demand>
        {
            new Demand { Tile = tile, Entity = 2, Kind = "FisheryHarvest", Food = 10 },
            new Demand { Tile = tile, Entity = 500, Kind = "Fishing", Food = 5 },
            new Demand { Tile = tile, Entity = 500, Kind = "Foraging", Food = 5 },
            new Demand { Tile = tile, Entity = 3, Kind = "Gathering", Food = 20 }
        });
        Near(r.SubsistenceReceipts.Where(x => x.Visitor == 2).Sum(x => x.Realized), 15,
            "resident and expedition paths share their owner's allowance");
        Near(r.SubsistenceReceipts.Where(x => x.Visitor == 3).Sum(x => x.Realized), 15,
            "passive aquatic gathering participates in the same common allowance");
        Near(w.Tiles[tile].PotentialFood, 70, "all fishing paths debit the one stock once");
    }
    private static void SharedTerritory()
    {
        foreach (bool fish in new[] { true, false })
        {
            var w = Fixture(fish); int first = Site(w);
            int second = w.Map.Neighbors(w.Camps[0].Tile).First(id => id != first && w.Camps.All(c => c.Tile != id));
            var t = w.Tiles[second];
            if (fish) { t.Terrain = Terrain.Shallows; t.ElevationLevel = 0; t.WaterBody = WaterKind.Saltwater; t.FreshwaterSource = FreshwaterSource.None; t.Freshwater = 0; }
            foreach (int id in new[] { first, second })
            {
                w.Tiles[id].Food = fish ? 50 : 0; w.Tiles[id].PotentialFood = 50;
                for (int k = 0; k < 4; k++) { w.Tiles[id].Seasons[k].MaxFood = fish ? 50 : 0; w.Tiles[id].Seasons[k].MaxPotentialFood = 50; if (fish) w.Tiles[id].Seasons[k].MaxFreshwater = 0; }
            }
            var demands = new List<Demand>();
            for (int c = 2; c <= 3; c++) foreach (int id in new[] { first, second })
                demands.Add(new Demand { Entity = fish ? c : 600 + c, Tile = id, Kind = fish ? "FisheryHarvest" : "Herd", Food = fish ? 20 : 0, PotentialFood = fish ? 0 : 20 });
            var r = Harvest(w, demands);
            Near(r.SubsistenceReceipts.Sum(x => x.Realized), 30, "two sites share one 30-unit visitor budget");
            foreach (var g in r.SubsistenceReceipts.GroupBy(x => x.Visitor)) Near(g.Sum(x => x.Realized), 15, "splitting demand across tiles cannot multiply rights");
            w.Camps[1].IsVillage = true;
            SubsistenceClaims.Recognize(w, w.Days);
            Check(w.SubsistenceClaims.GroupBy(x => (x.Tile, x.Resource)).All(g => g.Count() == 1), "disputed sites have one claimant");
            Check(w.SubsistenceClaims.Single(x => x.Tile == first).Camp == 1, "eligible incumbent retains recognition");
            w.Camps[0].SubsistencePolicy.FishHomePercent = w.Camps[0].SubsistencePolicy.PastureHomePercent = 0;
            SubsistenceClaims.Recognize(w, w.Days);
            Near(w.SubsistenceClaims.Where(x => x.Camp == 1).Sum(x => x.Home), 0, "explicit reservation release reassigns existing rights");
        }
    }
    private static void RenewingRights()
    {
        foreach (bool fish in new[] { true, false })
        {
            var w = Fixture(fish); int site = Site(w);
            if (!fish) w.Config.AnnualLandFoodEnabled = true;
            for (int k = 0; k < 4; k++)
            {
                w.Tiles[site].Seasons[k].FoodRecoveryPerDay = .001f;
                w.Tiles[site].Seasons[k].BiomassRecoveryPerDay = .001f;
            }
            var record = Harvest(w, Requests(w, fish, 1000));
            double used = record.SubsistenceReceipts.Sum(r => r.Realized);
            double actualNew = w.Tiles[site].PotentialFood + used - 100;
            Check(actualNew >= 0, "renewing fixture actually regenerates");
            Check(used <= 30 + .3 * actualNew + 1e-7, "visitor credits backed by realized renewal, never gross potential");
            Check(w.Tiles[site].PotentialFood >= 70 - 1e-8, "compliant renewal cannot consume unused home reserve");
            Near(record.SubsistenceReceipts[0].Realized, record.SubsistenceReceipts[1].Realized, "renewal remains shared proportionally");
            // Every shorter interval obeys the same cumulative credit ledger.
            var split = Fixture(fish); if (!fish) split.Config.AnnualLandFoodEnabled = true;
            for (int k = 0; k < 4; k++) split.Tiles[site].Seasons[k] = w.Tiles[site].Seasons[k];
            double total = 0;
            for (int step = 0; step < 3; step++)
            {
                total += Harvest(split, Requests(split, fish, 1000.0 / 3), 30).SubsistenceReceipts.Sum(r => r.Realized);
                double growth = split.Tiles[site].PotentialFood + total - 100;
                Check(total <= 30 + .3 * growth + 1e-7, "subdivision cannot mint extra rights from existing stock");
            }
        }
    }

    internal static WorldState Mixed(int seed = 11)
    {
        var w = Fixture(true); w.Seed = seed;
        w.Config.AnnualLandFoodEnabled = true;
        w.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
        w.Config.Agriculture = new AgriculturalTechnologySettings { PloughEnabled = true, IrrigationEnabled = true };
        w.Config.Civic = new CivicGovernanceSettings { Enabled = true, StratificationFeedbackStrength = .2, CooperativeInstitutionsEnabled = true };
        w.Config.TurnDays = 365; w.Config.SharedCropHerdAllocationEnabled = true;
        w.Config.HerdLabourEnabled = true; w.Config.SurplusFundedBirths = true;
        foreach (var t in w.Tiles)
        {
            t.Food = t.Aquatic ? 1000 : 200; t.PotentialFood = 3000;
            t.Freshwater = t.Aquatic ? 0 : 10000;
            for (int k = 0; k < 4; k++)
            {
                t.Seasons[k].MaxFood = (float)t.Food; t.Seasons[k].MaxPotentialFood = 3000;
                t.Seasons[k].MaxFreshwater = (float)t.Freshwater;
                t.Seasons[k].BiomassRecoveryPerDay = .001f;
                t.Seasons[k].FoodRecoveryPerDay = .001f;
                t.Seasons[k].WaterRecoveryPerDay = t.Aquatic ? 0 : .01f;
                t.Seasons[k].Moisture = .6f; t.Seasons[k].RegionalMoisture = .5f;
            }
        }
        foreach (var c in w.Camps)
        {
            c.People.Progression.Era = Era.Neolithic;
            c.IsVillage = true; c.StationaryYears = 100; c.StationaryTurns = 5;
            c.People.CivicPrecedents.AddRange(CivicPrecedents.All);
            c.CivicStratification = c.Id == 1 ? -.4 : .4;
            c.CivicComplexity = .5; c.CivicCapital = 100;
            c.Inventory.Tools = 100; c.Inventory.FishingTools = 10; c.Inventory.HerdingTools = 10;
            c.Inventory.FarmTools = 10; c.Inventory.Wood = c.Inventory.Stone = c.Inventory.Clay = 100;
            c.Inventory.Cloth = 100; c.PlantFood = c.AnimalFood = c.AquaticFood = 0;
            c.SubsistencePolicy = new SubsistencePolicy { FishHomePercent = 70, PastureHomePercent = 70 };
            c.Workforce = new PopulationLedger();
            c.Workforce.Assign(WorkforceRoles.Fisher, c.Id == 2 ? 30 : c.Id == 1 ? 10 : 0, c.Population);
            c.Workforce.Assign(WorkforceRoles.Farmer, c.Id == 1 ? 20 : 0, c.Population);
            c.Workforce.Assign(WorkforceRoles.Herder, c.Id == 3 ? 30 : 10, c.Population);
            c.Workforce.Assign(WorkforceRoles.Weaver, 5, c.Population);
            c.EconomicLabor = new EconomicLaborPlan();
            c.ManagedBreedingIntensity = 0;
            w.Herds.Single(h => h.DomesticCamp == c.Id).Animals = c.Id == 3 ? 60 : 20;
        }
        foreach (int id in CultivationEconomy.Footprint(w, w.Camps[0]))
        { w.Tiles[id].CultivationCapital = 1; w.Tiles[id].CultivationOperator = 1; w.Tiles[id].Cultivated = true; }
        return SaveCodec.Load(SaveCodec.Save(w));
    }
    private static TurnRecord Step(WorldState w, PhaseExecution execution = null)
    {
        execution ??= new PhaseExecution();
        var orders = w.Camps.GroupBy(c => c.Player).ToDictionary(g => g.Key, g => g.Select(c => new Order(OrderKind.NoOp, c.Id)).ToList());
        string before = SaveCodec.Fingerprint(w);
        var prepared = TurnPlanner.Prepare(w, orders, null, execution);
        Check(before == SaveCodec.Fingerprint(w), "Prepare preserves authoritative state");
        return new TurnResolver(execution).Resolve(w, prepared);
    }
    private static void Replay()
    {
        var a = Mixed(); var b = SaveCodec.Load(SaveCodec.Save(a));
        var parallel = new PhaseExecution(4, 1, true, 1);
        b.Camps.Reverse(); b.Herds.Reverse(); b.Societies.Reverse();
        for (int turn = 0; turn < 3; turn++)
        {
            var r = Step(a); Step(b, parallel);
            Check(SaveCodec.Fingerprint(a) == SaveCodec.Fingerprint(b), "scalar/reversed four-worker mixed replay " + turn);
            Check(r.SubsistenceReceipts.Count > 0, "normal resolver emits access receipts");
            Check(r.Transfers.Any(t => t.Kind == "FisheryHarvest" && t.Food > 0), "normal resident fishing realizes shared fish");
            Check(r.Transfers.Any(t => t.Kind == "Herd" && t.PotentialFood > 0), "normal managed animals realize forage");
        }
        var loaded = SaveCodec.Load(SaveCodec.Save(a)); Step(a); Step(loaded);
        Check(SaveCodec.Fingerprint(a) == SaveCodec.Fingerprint(loaded), "mixed full-turn save continuation");
    }
    private static void DairyTarget()
    {
        var baseline = Mixed(); var dairy = Mixed();
        var c0 = baseline.Camps.Single(c => c.Id == 3); var c1 = dairy.Camps.Single(c => c.Id == 3);
        baseline.Herds.Single(h => h.DomesticCamp == 3).Animals = 20;
        dairy.Herds.Single(h => h.DomesticCamp == 3).Animals = 14;
        c0.Workforce.Assignments.Single(x => x.Role == WorkforceRoles.Herder).Population = 8;
        c1.Workforce.Assignments.Single(x => x.Role == WorkforceRoles.Herder).Population = 7;
        c1.People.NeolithicTechnologies.Add(SubsistenceTechnology.Dairying);
        var a = Step(baseline).ManagedHerds.Single(h => h.Camp == 3);
        var b = Step(dairy).ManagedHerds.Single(h => h.Camp == 3);
        Check(b.AcceptedFood >= a.AcceptedFood && a.AcceptedFood > 0, "dairy meets fixed food target with seven rather than eight herders");
        Check(b.MilkingWorkerYears > 0 && b.MilkingWorkerYears <= 7, "milking is charged inside assigned worker time");
        Near(b.DairyFood, b.AcceptedFood / 3, "incremental dairy is a part of the single animal-product receipt");
        Check(a.Slaughtered == 0 && b.Slaughtered == 0, "fixed target supported by living animals");
        Console.WriteLine($"DAIRY fixed target {a.AcceptedFood:R}: food {b.AcceptedFood:R}, herders 8 -> 7, animals 20 -> 14, milking years {b.MilkingWorkerYears:R}, slaughter 0 -> 0");
        var organic = Mixed(); organic.Config.Neolithic.CraftMasteryThreshold = .01;
        var r = Step(organic);
        Check(r.ManagedHerds.All(h => h.DairyFood == 0), "discovery cannot improve the receipt that earned it");
        Check(organic.Camps.All(c => c.People.HasTech(SubsistenceTechnology.Dairying)), "normal mixed-village resolution discovers dairying from useful production");
        r = Step(organic); Check(r.ManagedHerds.Any(h => h.DairyFood > 0), "discovered dairying operates next turn");
    }
    public static void Playthrough(string directory)
    {
        System.IO.Directory.CreateDirectory(directory);
        var rows = new List<object>();
        foreach (int seed in new[] { 11, 23, 47 })
            foreach (string arm in new[] { "open", "reserved", "overuse", "techniques" })
            {
                var w = Mixed(seed);
                foreach (var c in w.Camps)
                {
                    if (arm == "open") c.SubsistencePolicy.FishHomePercent = c.SubsistencePolicy.PastureHomePercent = 0;
                    if (arm == "techniques") c.People.NeolithicTechnologies.AddRange(new[] { SubsistenceTechnology.Netmaking, SubsistenceTechnology.Dairying });
                    if (arm == "overuse" && c.Id != 1) c.SubsistencePolicy.OveruseFish = c.SubsistencePolicy.OverusePasture = true;
                }
                for (int turn = 0; turn < 8; turn++)
                {
                    var r = Step(w);
                    rows.Add(new { seed, arm, turn = w.Turn, population = w.Camps.Sum(c => c.Population),
                        fish = r.Transfers.Where(t => t.Kind == "FisheryHarvest" || t.Kind == "Fishing").Sum(t => t.Food),
                        forage = r.Transfers.Where(t => t.Kind == "Herd").Sum(t => t.PotentialFood),
                        animalFood = r.ManagedHerds.Sum(h => h.AcceptedFood), dairyFood = r.ManagedHerds.Sum(h => h.DairyFood), milkingWorkerYears = r.ManagedHerds.Sum(h => h.MilkingWorkerYears), slaughter = r.ManagedHerds.Sum(h => h.Slaughtered),
                        toolsUsed = r.ManagedHerds.Sum(h => h.HerdingToolsConsumed),
                        remainingFish = w.Tiles.Where(t => t.Aquatic).Sum(t => t.Food),
                        remainingBiomass = w.SubsistenceClaims.Where(c => c.Resource == SubsistenceResource.Pasture).Sum(c => c.Stock),
                        visitorFish = r.SubsistenceReceipts.Where(x => x.Resource == SubsistenceResource.Fish && x.Visitor != x.Claimant && x.Claimant >= 0).Sum(x => x.Realized),
                        visitorForage = r.SubsistenceReceipts.Where(x => x.Resource == SubsistenceResource.Pasture && x.Visitor != x.Claimant && x.Claimant >= 0).Sum(x => x.Realized),
                        observedExcess = r.SubsistenceReceipts.Where(x => x.Detected).Sum(x => x.Excess),
                        grievances = w.Camps.Sum(c => c.SubsistenceGrievances?.Sum(g => g.Amount) ?? 0),
                        workforce = w.Camps.Select(c => new { c.Id, Fishers = CultivationEconomy.Workers(c, WorkforceRoles.Fisher), Herders = CultivationEconomy.Workers(c, WorkforceRoles.Herder) }).ToArray() });
                }
                var loaded = SaveCodec.Load(SaveCodec.Save(w)); Step(w); Step(loaded);
                Check(SaveCodec.Fingerprint(w) == SaveCodec.Fingerprint(loaded), "playthrough save continuation");
            }
        System.IO.File.WriteAllText(System.IO.Path.Combine(directory, "mixed-playthrough.json"),
            System.Text.Json.JsonSerializer.Serialize(rows, new System.Text.Json.JsonSerializerOptions { WriteIndented = true, IncludeFields = true }));
        Console.WriteLine("PASS: 12 matched mixed-village playthroughs (8 turns each), save continuation; " + directory);
    }
    public static void Scale()
    {
        // Isolate the new claim path, including recognition, visibility, real
        // ecological capacity previews. This is not whole-world AI
        // throughput: demands are supplied as already prepared local work.
        foreach (int count in new[] { 80, 320, 10000 })
        {
            int side = (int)Math.Ceiling(Math.Sqrt(count));
            var config = SimulationConfig.Small(1); config.Width = config.Height = side * 3 + 3;
            config.Subsistence = new SubsistenceSettings(); config.AquaticUseDamagePerYear = 0;
            var w = new WorldState { Config = config, Seed = 11, Generation = new GenerationReport(),
                Tiles = new Tile[config.Width * config.Height], NextId = count + 1, PlayerCount = count };
            for (int tile = 0; tile < w.Tiles.Length; tile++) w.Tiles[tile] = new Tile { Id = tile, Terrain = Terrain.Grassland, ElevationLevel = 1 };
            var requests = new List<Demand>();
            for (int i = 0; i < count; i++)
            {
                int tile = w.Map.At(1 + 3 * (i % side), 1 + 3 * (i / side));
                int fish = w.Map.At(2 + 3 * (i % side), 1 + 3 * (i / side));
                w.Camps.Add(new Camp { Id = i + 1, Player = i, Tile = tile, Population = 100, IsVillage = true });
                var t = w.Tiles[fish]; t.Terrain = Terrain.Shallows; t.ElevationLevel = 0;
                t.Food = t.PotentialFood = 100; t.WaterBody = WaterKind.Saltwater;
                for (int k = 0; k < 4; k++) { t.Seasons[k].MaxFood = t.Seasons[k].MaxPotentialFood = 100; }
                requests.Add(new Demand { Tile = fish, Entity = i + 1, Kind = "FisheryHarvest", Food = 70 });
                requests.Add(new Demand { Tile = fish, Entity = (i + 1) % count + 1, Kind = "FisheryHarvest", Food = 20 });
            }
            Ownership.Bind(w);
            foreach (bool renewable in new[] { false, true })
            foreach (double years in new[] { 1.0, 2000.0 })
            {
                foreach (var d in requests)
                    for (int k = 0; k < 4; k++) w.Tiles[d.Tile].Seasons[k].FoodRecoveryPerDay =
                        w.Tiles[d.Tile].Seasons[k].BiomassRecoveryPerDay = renewable ? .001f : 0;
                w.SubsistenceClaims = null;
                double days = years * config.DaysPerYear;
                var copy = requests.Select(d => new Demand { Tile = d.Tile, Entity = d.Entity, Kind = d.Kind, Food = renewable ? 10000000 : d.Food }).ToList();
                GC.Collect(); long allocated = GC.GetAllocatedBytesForCurrentThread();
                var timer = Stopwatch.StartNew(); int kernels = 0;
                TileEcologyResult Preview(int id, Demand[] claims) { kernels++; return EcologicalPressure.Integrate(w, id, claims, 0, days, projectWood: false); }
                var batch = SubsistenceClaims.Prepare(w, copy, 0, days, Preview);
                timer.Stop(); allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
                if (!renewable) Near(batch.Entries.Sum(e => e.Authorized), count * 90.0, "scale allocation conserves lawful demand");
                Check(kernels <= 26 * count, "capacity previews bounded independent of horizon");
                Console.WriteLine($"SUBSISTENCE_SCALE camps={count} claims={copy.Count} recognized={w.SubsistenceClaims.Count} renewable={renewable} years={years} previews={kernels} ms={timer.Elapsed.TotalMilliseconds:F2} bytes={allocated}");
            }
        }
    }
    public static int Run()
    {
        checks = 0; RevisedDetection(); EfficientNets(); Rights(); SharedTerritory(); RenewingRights(); SharedFishingPaths(); Technologies(); Replay(); DairyTarget();
        Console.WriteLine("PASS: " + checks + " subsistence assertions"); return checks;
    }
}
