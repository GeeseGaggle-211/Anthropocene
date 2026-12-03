using System;
using System.Linq;
using Anthropocene.Simulation;

internal static class CampGrowthMobilityChecks
{
    private static int checks;
    private static void Check(bool ok, string message)
    { checks++; if (!ok) throw new Exception("Camp growth mobility: " + message); }

    private static WorldState Fixture(bool crowded, bool animals = true)
    {
        var w = NeolithicChecks.Fixture(); var c = w.Camps[0];
        w.Config.Subsistence = new SubsistenceSettings { GrowthAwareCampMobility = true, RelaxMobileCampSpacing = true };
        c.Technologies[(int)Technology.AnimalHusbandry] = true;
        c.Mandate.Mobility = 1;
        if (animals) w.Herds.Add(new Herd { Id = w.NextId++, Tile = c.Tile,
            Species = w.Config.Species[0].Id, Animals = 100, Capacity = 1000,
            DomesticCamp = c.Id, OwnerSociety = c.SocietyId });
        if (crowded)
        {
            var other = new Camp { Id = w.NextId++, Player = 1, Tile = w.Map.At(c.Tile % w.Map.Width - 1, c.Tile / w.Map.Width), Population = 100, PlantFood = 12000 };
            w.Camps.Add(other); w.PlayerCount = 2; Ownership.Bind(w);
            if (animals) w.Herds.Add(new Herd { Id = w.NextId++, Tile = other.Tile,
                Species = w.Config.Species[0].Id, Animals = 1000, Capacity = 2000,
                DomesticCamp = other.Id, OwnerSociety = other.SocietyId });
        }
        return w;
    }

    public static int Run()
    {
        checks = 0;
        var builder = new AgentObservationBuilder(); var policy = new HeuristicTribePolicy();
        var alone = Fixture(false); var c = alone.Camps[0];
        string before = SaveCodec.Fingerprint(alone);
        var a = builder.Build(alone, c.Player);
        Check(a.GrowthProspects.Count > 7 && a.GrowthProspects.Count <= 19, "bounded two-step survey");
        Check(a.GrowthProspects.All(p => a.Tiles.ContainsKey(p.Tile) && p.KnownFraction <= 1 && p.KnownFraction > 0), "no destinations outside current sight");
        Check(policy.Decide(a, c.Mandate).Orders.Single(o => o.Entity == c.Id).Kind == OrderKind.NoOp, "adequate unshared pasture does not force dispersal");
        Check(before == SaveCodec.Fingerprint(alone), "planning is pure");
        c.Inventory.HousingUnits = 7;
        foreach (int tile in alone.Map.Radius(c.Tile, 2))
            Check(NeolithicProduction.FixedHousingAt(alone, c, tile, alone.Days) ==
                NeolithicProduction.FixedHousingAt(alone, c.Id, tile, alone.Days),
                "indexed candidate housing preserves the legacy fallback");
        c.Inventory.HousingUnits = 0;
        var dto = ObservationContract.Deserialize(ObservationContract.Serialize(a, c.Mandate));
        Check(dto.Schema == 32 && dto.GrowthProspects.Length == a.GrowthProspects.Count &&
            dto.GrowthProspects.Select(p => p.GrowthSupport).SequenceEqual(a.GrowthProspects.Select(p => p.GrowthSupport)), "RL DTO retains growth prospects");

        var crowded = Fixture(true); c = crowded.Camps[0];
        var view = builder.Build(crowded, c.Player);
        var home = view.GrowthProspects.Single(p => p.Tile == c.Tile);
        Check(home.PastureSupport < a.GrowthProspects.Single(p => p.Tile == alone.Camps[0].Tile).PastureSupport, "visible competing herd reduces available pasture");
        var decision = policy.Decide(view, c.Mandate);
        var move = decision.Orders.Single(o => o.Entity == c.Id);
        Check(move.Kind == OrderKind.Move && crowded.Map.Distance(c.Tile, move.Destination) == 1 && OrderRules.Validate(view, move) == null,
            "crowded pasture prompts one legal step toward a visible alternative");
        string json = ObservationContract.Serialize(view, c.Mandate);
        int hidden = Enumerable.Range(0, crowded.Tiles.Length).First(t => !view.Tiles.ContainsKey(t));
        crowded.Tiles[hidden].PotentialFood = crowded.Tiles[hidden].Food = 99999999;
        crowded.Camps[1].Population += 10000; crowded.Camps[1].PlantFood += 999999;
        crowded.Herds[1].Animals++;
        Check(json == ObservationContract.Serialize(builder.Build(crowded, c.Player), c.Mandate), "hidden resources/private rivals/within-band herd changes do not leak");
        crowded.Herds.Reverse(); crowded.Camps.Reverse();
        Check(json == ObservationContract.Serialize(builder.Build(crowded, c.Player), c.Mandate), "collection order does not affect planning");

        var ample = Fixture(true);
        foreach (var t in ample.Tiles)
        {
            t.Food *= 100; t.PotentialFood *= 100; t.Freshwater *= 100;
            for (int season = 0; season < 4; season++) { t.Seasons[season].MaxFood *= 100; t.Seasons[season].MaxPotentialFood *= 100; t.Seasons[season].MaxFreshwater *= 100; }
        }
        c = ample.Camps[0]; var sharing = builder.Build(ample, c.Player);
        Check(sharing.GrowthProspects.Single(p => p.Tile == c.Tile).Sharing > 0 &&
            policy.Decide(sharing, c.Mandate).Orders.Single(o => o.Entity == c.Id).Kind == OrderKind.NoOp,
            "adequate shared pasture remains preferable to an unnecessary move");

        void ExpectedEqualsKnown(CampGrowthProspect p)
        {
            p.ExpectedFoodSupport = p.FoodSupport; p.ExpectedGrowthSupport = p.GrowthSupport;
            p.ExpectedPastureSupport = p.PastureSupport; p.ExpectedWaterSupport = p.WaterSupport;
            p.ExpectedAbsolutePastureSupport = p.AbsolutePastureSupport;
            p.ExpectedFoodAfterHerd = p.FoodAfterHerd; p.ExpectedGrowthAfterHerd = p.GrowthAfterHerd;
        }
        Check(a.GrowthProspects.Where(p => p.KnownFraction < 1).Any(p => p.ExpectedGrowthSupport > p.GrowthSupport || p.ExpectedPastureSupport > p.PastureSupport),
            "a visible frontier informs a discounted natural-resource prior without becoming guaranteed supply");
        Check(a.GrowthProspects.Where(p => p.KnownFraction == 1).All(p => p.ExpectedPastureSupport == p.PastureSupport && p.ExpectedGrowthSupport == p.GrowthSupport),
            "a complete survey needs no unseen-resource extrapolation");

        // Policy contract: accept a temporarily worse first step only when the
        // surveyed destination repays it; the order never jumps two hexes.
        c = alone.Camps[0]; var routeView = builder.Build(alone, c.Player);
        foreach (var p in routeView.GrowthProspects)
        {
            p.KnownFraction = p.FoodSupport = p.GrowthSupport = p.PastureSupport = 1;
            p.WaterSupport = 3; p.RebuildCost = p.HousingLoss = 0;
            p.AbsolutePastureSupport = p.FoodAfterHerd = p.GrowthAfterHerd = 0;
            ExpectedEqualsKnown(p);
        }
        var destination = routeView.GrowthProspects.First(p => p.Steps == 2);
        var intermediate = routeView.GrowthProspects.Single(p => p.Tile == destination.FirstStep);
        intermediate.GrowthSupport = intermediate.PastureSupport = .5;
        destination.GrowthSupport = destination.PastureSupport = 3;
        ExpectedEqualsKnown(destination); ExpectedEqualsKnown(intermediate);
        var routed = policy.Decide(routeView, c.Mandate).Orders.Single(o => o.Entity == c.Id);
        Check(routed.Kind == OrderKind.Move && routed.Destination == destination.FirstStep && routed.Destination != destination.Tile,
            "visible long-term gain can repay a temporarily inferior waypoint");
        destination.GrowthSupport = destination.PastureSupport = 1.05; ExpectedEqualsKnown(destination);
        Check(policy.Decide(routeView, c.Mandate).Orders.Single(o => o.Entity == c.Id).Kind == OrderKind.NoOp,
            "small forecast fluctuations do not amortize away relocation inertia");
        var edible = new CampGrowthProspect { KnownFraction = 1, FoodSupport = 3, GrowthSupport = 3,
            PastureSupport = 0, WaterSupport = 3, AbsolutePastureSupport = 3, FoodAfterHerd = 2, GrowthAfterHerd = 2 };
        var displacing = new CampGrowthProspect { KnownFraction = 1, FoodSupport = 3, GrowthSupport = 3,
            PastureSupport = 0, WaterSupport = 3, AbsolutePastureSupport = 3, FoodAfterHerd = 0, GrowthAfterHerd = 0 };
        ExpectedEqualsKnown(edible); ExpectedEqualsKnown(displacing);
        Check(CampGrowthMobility.Value(edible, true) > CampGrowthMobility.Value(displacing, true),
            "edible grazing is valuable only with its displaced human-food cost");
        double wateredValue = CampGrowthMobility.Value(edible, true);
        edible.WaterSupport = 0; ExpectedEqualsKnown(edible);
        Check(CampGrowthMobility.Value(edible, true) < wateredValue,
            "food abundance cannot replace missing drinking water for livestock");

        var farmland = Fixture(true, false); c = farmland.Camps[0];
        var f = builder.Build(farmland, c.Player);
        Check(f.GrowthProspects.Single(p => p.Tile == c.Tile).Sharing > 0 &&
            f.GrowthProspects.Any(p => p.GrowthSupport > f.GrowthProspects.Single(h => h.Tile == c.Tile).GrowthSupport), "farming camps observe shared-food opportunity cost without livestock");
        c.Workforce.Assign(WorkforceRoles.Farmer, 60, c.Population);
        foreach (int tile in farmland.Map.Radius(c.Tile, 1))
        {
            farmland.Tiles[tile].CultivationCapital = 1;
            farmland.Tiles[tile].CultivationOperator = farmland.Camps[1].Id;
        }
        var foreignFields = builder.Build(farmland, c.Player);
        Check(foreignFields.GrowthProspects.Single(p => p.Tile == c.Tile).RebuildCost == 0,
            "existing foreign fields are not offered as free development sites");
        string fieldView = ObservationContract.Serialize(foreignFields, c.Mandate);
        foreach (int tile in farmland.Map.Radius(c.Tile, 1)) farmland.Tiles[tile].CultivationOperator = 99999;
        Check(fieldView == ObservationContract.Serialize(builder.Build(farmland, c.Player), c.Mandate),
            "private foreign field owner identity cannot alter growth prospects");
        farmland.Config.Subsistence.GrowthAwareCampMobility = false;
        Check(builder.Build(farmland, c.Player).GrowthProspects.Count == 0, "disabled setting preserves old policy inputs");
        farmland.Config.Subsistence.GrowthAwareCampMobility = true; c.IsVillage = true;
        Check(builder.Build(farmland, c.Player).GrowthProspects.Count == 0, "settled villages retain the existing abandonment policy");

        var coast = Fixture(true, false); var coastalCamp = coast.Camps[0];
        coast.Config.NeolithicFishingEnabled = coast.Config.CorrectedAquaticSeasonalPressureEnabled = true;
        coastalCamp.Technologies[(int)Technology.Watercraft] = true;
        coastalCamp.PlantFood = 0; coastalCamp.Workforce.Assign(WorkforceRoles.Fisher, 60, coastalCamp.Population);
        foreach (var t in coast.Tiles)
        {
            t.Food = t.PotentialFood = 0;
            for (int s = 0; s < 4; s++) t.Seasons[s].MaxFood = t.Seasons[s].MaxPotentialFood = 0;
        }
        int shore = coast.Map.At(coastalCamp.Tile % coast.Map.Width + 1, coastalCamp.Tile / coast.Map.Width);
        var sea = coast.Tiles[shore]; sea.Terrain = Terrain.Shallows; sea.ElevationLevel = 0;
        sea.WaterBody = WaterKind.Saltwater; sea.FreshwaterSource = FreshwaterSource.None;
        sea.Food = sea.PotentialFood = 10000;
        for (int s = 0; s < 4; s++) sea.Seasons[s].MaxFood = sea.Seasons[s].MaxPotentialFood = 10000;
        coast.SubsistenceClaims = new System.Collections.Generic.List<SubsistenceClaim> {
            new SubsistenceClaim { Tile = shore, Camp = coast.Camps[1].Id, Resource = SubsistenceResource.Fish, Percent = 0 } };
        var openWater = builder.Build(coast, coastalCamp.Player).GrowthProspects.Single(p => p.Tile == coastalCamp.Tile);
        coast.SubsistenceClaims[0].Percent = 100;
        var closedWater = builder.Build(coast, coastalCamp.Player).GrowthProspects.Single(p => p.Tile == coastalCamp.Tile);
        Check(openWater.FoodSupport > closedWater.FoodSupport && closedWater.GrowthSupport == 0,
            "visible closed fishing reservations do not advertise unavailable food");

        // Native AI -> Prepare -> Resolve, not a scored-site simulation.
        var native = Fixture(true); c = native.Camps[0]; int start = c.Tile;
        var ai = AiPlanning.Decide(native);
        var prepared = TurnPlanner.Prepare(native, ai.Orders, ai.Traces);
        Check(prepared.Rejections.Count == 0, "native AI orders accepted");
        new TurnResolver().Resolve(native, prepared); TurnResolver.Invariants(native);
        Check(c.Tile != start && native.Map.Distance(start, c.Tile) == 1, "native relocation commits a single step");
        var restored = SaveCodec.Load(SaveCodec.Save(native));
        Check(restored.Config.Subsistence.GrowthAwareCampMobility && SaveCodec.Fingerprint(restored) == SaveCodec.Fingerprint(native), "setting and native result survive exact save reload");
        Console.WriteLine("PASS: " + checks + " camp growth mobility assertions"); return checks;
    }
}
