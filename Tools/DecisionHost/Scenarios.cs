using System;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;

internal static class Scenarios
{
    public static WorldState Generate(string profile, int seed, int? players)
    {
        if (profile == "fixture")
        {
            if (players.HasValue && players != 1) throw new ArgumentException();
            return Village(seed);
        }
        string resource = profile switch
        {
            "opening" => "OpeningConfig.json",
            "annual" => "AnnualLandFoodOpeningConfig.json",
            "civic" => "CivicGovernanceOpeningConfig.json",
            "smooth" => "SmoothCalendarOpeningConfig.json",
            _ => throw new ArgumentException()
        };
        using var stream = typeof(Scenarios).Assembly.GetManifestResourceStream(resource);
        var config = JsonSerializer.Deserialize<SimulationConfig>(stream, new JsonSerializerOptions { IncludeFields = true });
        config.Width = 96;
        config.Height = 48;
        config.StartSeparation = 9;
        config.Players = players ?? 2;
        return new WorldGenerator().Generate(seed, config);
    }

    // Small deterministic settlement patterned after AgriculturalTechnologyChecks.Fixture.
    // It exercises an immediately controllable village without a scripted sequence of turns.
    internal static WorldState Village(int seed, int side = 1)
    {
        int owners = Math.Min(side * side, 64);
        var config = SimulationConfig.Small(owners);
        config.Width = side == 1 ? 24 : side * 10;
        config.Height = side == 1 ? 16 : side * 10;
        config.Agriculture = new AgriculturalTechnologySettings { PloughEnabled = true, IrrigationEnabled = true };
        config.CropHarvestingOnly = true;
        config.CropMoistureReference = .5;
        config.Validate();
        var w = new WorldState
        {
            Config = config, Seed = seed, Generation = new GenerationReport(),
            Tiles = new Tile[config.Width * config.Height]
        };
        for (int i = 0; i < w.Tiles.Length; i++)
        {
            var t = new Tile
            {
                Id = i, Elevation = .1f, ElevationLevel = 1, Terrain = Terrain.Grassland,
                FreshwaterSource = FreshwaterSource.RainPool, Freshwater = 100, PotentialFood = 800, Food = 80
            };
            for (int s = 0; s < 4; s++)
                t.Seasons[s] = new SeasonData
                {
                    Temperature = 18, Moisture = .55f, RegionalMoisture = .5f, MaxFood = 80, MaxPotentialFood = 800,
                    MaxFreshwater = 100, FoodRecoveryPerDay = .004f, BiomassRecoveryPerDay = .004f,
                    WaterRecoveryPerDay = .004f, Habitat = .6f
                };
            w.Tiles[i] = t;
        }
        for (int i = 0; i < side * side; i++)
        {
            int tile = side == 1 ? 200 : w.Map.At(5 + i % side * 10, 5 + i / side * 10);
            w.Camps.Add(new Camp
            {
                Id = w.NextId++, Player = i % owners, Tile = tile, Population = 100, PlantFood = 12000,
                IsVillage = true, EconomicLabor = new EconomicLaborPlan()
            });
        }
        Ownership.Bind(w);
        foreach (var c in w.Camps) Equip(w, c);
        return w;
    }

    private static void Equip(WorldState w, Camp camp)
    {
        camp.Technology = Technology.Cultivation;
        camp.Technologies[(int)Technology.Cultivation] = true;
        camp.People.Progression.Era = Era.Neolithic;
        if (!camp.People.HasTech(NeolithicTech.Irrigation))
            camp.People.NeolithicTechnologies.AddRange(new[] { NeolithicTech.Carpentry, NeolithicTech.Construction, NeolithicTech.Irrigation });
        camp.Inventory.HousingMaterial = 1000;
        camp.Inventory.Tools = 1000;
        camp.Inventory.FarmTools = 40;
        foreach (int id in CultivationEconomy.Footprint(w, camp))
        {
            Tile t = w.Tiles[id];
            t.Cultivated = true;
            t.Cultivation = .4f;
            t.CultivationCapital = 1;
            t.CultivationOperator = camp.Id;
        }
        Tile source = w.Tiles[w.Map.Neighbors(camp.Tile).First()];
        source.FreshwaterSource = FreshwaterSource.River;
        source.Elevation = .2f;
        for (int i = 0; i < 4; i++) w.Tiles[camp.Tile].Seasons[i].Moisture = .1f;
    }
}
