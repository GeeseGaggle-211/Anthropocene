using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;

internal static class ExpeditionChecks
{
    private static int checks;

    private static void Check(bool condition, string why)
    {
        checks++;
        if (!condition) throw new Exception("Expeditions: " + why);
    }

    private static void ExpectThrows<TException>(Action action, string why) where TException : Exception
    {
        checks++;
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }
        throw new Exception("Expeditions: expected " + typeof(TException).Name + " — " + why);
    }

    private static WorldState SmallFixture(bool enableExpeditions = true)
    {
        var cfg = new SimulationConfig
        {
            Width = 24,
            Height = 16,
            Players = 2,
            StartSeparation = 6,
            Expeditions = enableExpeditions ? new ExpeditionSettings() : null
        };
        var w = new WorldState
        {
            Seed = 11,
            Config = cfg,
            PlayerCount = 2,
            NextId = 100,
            Generation = new GenerationReport { GeneratorVersion = WorldState.GeneratorVersion },
            Tiles = new Tile[cfg.Width * cfg.Height]
        };
        for (int i = 0; i < w.Tiles.Length; i++)
        {
            var t = new Tile
            {
                Id = i,
                Environment = EnvironmentKind.Grassland,
                NaturalVegetationPotential = VegetationTier.Medium,
                CurrentVegetation = VegetationTier.Medium,
                Elevation = 0.52f,
                ElevationLevel = 2,
                Relief = Relief.Lowland,
                WaterBody = WaterKind.None,
                FreshwaterSource = FreshwaterSource.River,
                Food = 80,
                PotentialFood = 160,
                Freshwater = 80,
                LandCondition = 1,
                AquaticCondition = 1
            };
            for (int s = 0; s < 4; s++)
            {
                t.Seasons[s] = new SeasonData
                {
                    Temperature = 16,
                    Rain = 0.4f,
                    Moisture = 0.5f,
                    RegionalMoisture = 0.5f,
                    AccessibleFreshwater = 80,
                    MaxFood = 80,
                    MaxPotentialFood = 160,
                    MaxFreshwater = 80,
                    FoodRecoveryPerDay = 0.02f,
                    BiomassRecoveryPerDay = 0.02f,
                    WaterRecoveryPerDay = 0.2f,
                    Habitat = 0.8f
                };
            }
            w.Tiles[i] = t;
        }

        var s0 = new Society { Id = 1, Player = 0, Technology = Technology.Cultivation, Memory = new ContactMemory(cfg.Width) };
        s0.Technologies[(int)Technology.Cultivation] = true;
        s0.Progression.Era = Era.Neolithic;
        var c0 = new Camp
        {
            Id = 10,
            Player = 0,
            SocietyId = 1,
            Tile = w.Map.At(4, 4),
            Population = 40,
            IsVillage = true,
            PlantFood = 500,
            AnimalFood = 100,
            AquaticFood = 100
        };
        c0.Bind(s0);

        var s1 = new Society { Id = 2, Player = 1, Technology = Technology.Cultivation, Memory = new ContactMemory(cfg.Width) };
        s1.Technologies[(int)Technology.Cultivation] = true;
        s1.Progression.Era = Era.Neolithic;
        var c1 = new Camp
        {
            Id = 11,
            Player = 1,
            SocietyId = 2,
            Tile = w.Map.At(14, 10),
            Population = 40,
            IsVillage = true,
            PlantFood = 500,
            AnimalFood = 100,
            AquaticFood = 100
        };
        c1.Bind(s1);

        w.Societies.Add(s0);
        w.Societies.Add(s1);
        w.Camps.Add(c0);
        w.Camps.Add(c1);
        Ownership.Bind(w);
        return w;
    }

    private static void SettingsValidation()
    {
        var defaults = new ExpeditionSettings();
        defaults.Validate();
        Check(defaults.ProspectRadius == 1
            && defaults.SurveyMemoryYears == 100
            && defaults.MaxSurveyEntriesPerSociety == 256
            && defaults.BaseExpeditionRange == 4
            && defaults.PotteryRangeBonus == 2
            && defaults.HardMaxRange == 8
            && defaults.TravelDaysPerHex == 4
            && defaults.RuggednessTravelScale == 0.5
            && defaults.TripCycleDays == 91.25
            && defaults.BaseHaulPerWorkerYear == 8.0
            && defaults.LossPerExtraHex == 0.08
            && defaults.MaxTransitLoss == 0.60
            && defaults.PotteryCarryBonus == 0.50
            && defaults.PotsPerResident == 0.10
            && defaults.ExtraProvisionFoodPerWorkerYear == 0.15
            && defaults.MaxExpeditionCrewFraction == 0.25
            && defaults.ExpeditionHazardRatePerYear == 0.0
            && defaults.ScoutUrgencyThreshold == 0.25,
            "default ExpeditionSettings match plan §6 values");

        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { ProspectRadius = -1 }.Validate(), "negative ProspectRadius rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { ProspectRadius = 5 }.Validate(), "ProspectRadius > 4 rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { SurveyMemoryYears = 0 }.Validate(), "zero SurveyMemoryYears rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { SurveyMemoryYears = double.NaN }.Validate(), "NaN SurveyMemoryYears rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { MaxSurveyEntriesPerSociety = 0 }.Validate(), "zero MaxSurveyEntriesPerSociety rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { BaseExpeditionRange = 1 }.Validate(), "BaseExpeditionRange < 2 rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { BaseExpeditionRange = 9, HardMaxRange = 8 }.Validate(), "BaseExpeditionRange > HardMaxRange rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { PotteryRangeBonus = -1 }.Validate(), "negative PotteryRangeBonus rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { HardMaxRange = 17 }.Validate(), "HardMaxRange > 16 rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { TravelDaysPerHex = 0 }.Validate(), "zero TravelDaysPerHex rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { TravelDaysPerHex = double.PositiveInfinity }.Validate(), "Inf TravelDaysPerHex rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { RuggednessTravelScale = -0.1 }.Validate(), "negative RuggednessTravelScale rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { TripCycleDays = -1 }.Validate(), "negative TripCycleDays rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { BaseHaulPerWorkerYear = 0 }.Validate(), "zero BaseHaulPerWorkerYear rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { LossPerExtraHex = 1.1 }.Validate(), "LossPerExtraHex > 1 rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { MaxTransitLoss = 1.0 }.Validate(), "MaxTransitLoss >= 1 rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { PotteryCarryBonus = -0.1 }.Validate(), "negative PotteryCarryBonus rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { PotsPerResident = 0 }.Validate(), "zero PotsPerResident rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { ExtraProvisionFoodPerWorkerYear = -0.01 }.Validate(), "negative ExtraProvisionFoodPerWorkerYear rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { MaxExpeditionCrewFraction = 0.51 }.Validate(), "MaxExpeditionCrewFraction > 0.5 rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { MaxExpeditionCrewFraction = 0 }.Validate(), "zero MaxExpeditionCrewFraction rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { ExpeditionHazardRatePerYear = -0.01 }.Validate(), "negative ExpeditionHazardRatePerYear rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { ExpeditionHazardRatePerYear = 1.0 }.Validate(), "ExpeditionHazardRatePerYear >= 1 rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { ScoutUrgencyThreshold = 1.1 }.Validate(), "ScoutUrgencyThreshold > 1 rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { ScoutUrgencyThreshold = double.NaN }.Validate(), "NaN ScoutUrgencyThreshold rejected");

        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { PotteryRangeBonus = 17 }.Validate(), "PotteryRangeBonus > 16 rejected");
        ExpectThrows<InvalidOperationException>(() => new ExpeditionSettings { PotteryRangeBonus = int.MaxValue }.Validate(), "int.MaxValue PotteryRangeBonus rejected");

        var cfg = new SimulationConfig { Expeditions = new ExpeditionSettings { BaseHaulPerWorkerYear = double.NaN } };
        ExpectThrows<InvalidOperationException>(() => cfg.Validate(), "SimulationConfig.Validate forwards ExpeditionSettings.Validate");

        // ResourceCatalog.Discoverable(MaterialId.None, ...) must return false without throwing
        Check(!ResourceCatalog.Discoverable(MaterialId.None, null), "ResourceCatalog.Discoverable(None, null) returns false");
        Check(!ResourceCatalog.Discoverable(MaterialId.None, new HashSet<string> { "CopperWorking", "IronWorking" }),
            "ResourceCatalog.Discoverable(None, techs) returns false");

        // EffectiveRange must never overflow signed int even on an unvalidated huge PotteryRangeBonus
        var overflowWorld = SmallFixture(true);
        overflowWorld.Config.Expeditions.PotteryRangeBonus = int.MaxValue;
        overflowWorld.Societies[0].NeolithicTechnologies.Add(NeolithicTech.Pottery);
        overflowWorld.Camps[0].Inventory.Pots = 100;
        int effRange = ExpeditionEconomy.EffectiveRange(overflowWorld, overflowWorld.Camps[0]);
        Check(effRange == overflowWorld.Config.Expeditions.HardMaxRange && effRange > 0,
            "EffectiveRange clamps without signed-int overflow when PotteryRangeBonus is int.MaxValue");
    }

    private static void OpeningConfigProfiles()
    {
        var options = new JsonSerializerOptions { IncludeFields = true };
        string root = Directory.Exists("Assets/_Anthropocene/Resources")
            ? "Assets/_Anthropocene/Resources"
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/_Anthropocene/Resources"));

        var opening = JsonSerializer.Deserialize<SimulationConfig>(File.ReadAllText(Path.Combine(root, "OpeningConfig.json")), options);
        Check(opening != null && opening.Expeditions == null, "OpeningConfig.json keeps Expeditions null");

        foreach (string profile in new[] { "CivicGovernanceOpeningConfig.json", "AnnualLandFoodOpeningConfig.json" })
        {
            var cfg = JsonSerializer.Deserialize<SimulationConfig>(File.ReadAllText(Path.Combine(root, profile)), options);
            Check(cfg != null && cfg.Expeditions != null, profile + " enables Expeditions");
            cfg.Expeditions.Validate();
            Check(cfg.Expeditions.ProspectRadius == 1
                && cfg.Expeditions.SurveyMemoryYears == 100
                && cfg.Expeditions.MaxSurveyEntriesPerSociety == 256
                && cfg.Expeditions.BaseExpeditionRange == 4
                && cfg.Expeditions.PotteryRangeBonus == 2
                && cfg.Expeditions.HardMaxRange == 8
                && cfg.Expeditions.MaxExpeditionCrewFraction == 0.25
                && cfg.Expeditions.ExpeditionHazardRatePerYear == 0.0,
                profile + " Expeditions block matches plan §6 defaults");
        }
    }

    private static void DisabledParity()
    {
        var w1 = SmallFixture(false);
        var w2 = SaveCodec.Load(SaveCodec.Save(w1));
        Check(!ExpeditionEconomy.Enabled(w1) && !ExpeditionEconomy.Enabled(w2), "disabled world keeps Expeditions off across save/load");
        Check(SaveCodec.Fingerprint(w1) == SaveCodec.Fingerprint(w2), "disabled save/load fingerprint parity");

        var r1 = new TurnResolver().Resolve(w1, new Dictionary<int, List<Order>>());
        var r2 = new TurnResolver().Resolve(w2, new Dictionary<int, List<Order>>());
        Check(r1.ExpeditionReports == null && r2.ExpeditionReports == null, "disabled turns leave ExpeditionReports null");
        Check(w1.Societies.All(s => s.SurveyMemory == null || s.SurveyMemory.Count == 0), "disabled worlds leave SurveyMemory empty");
        Check(SaveCodec.Fingerprint(w1) == SaveCodec.Fingerprint(w2), "disabled turn resolution is deterministic across save/load");

        var camp = w1.Camps[0];
        var intent = EconomicIntent.From(camp);
        Check(intent.Expedition == null && !intent.Stamp.Contains(":expedition="), "null ExpeditionPolicy preserves exact EconomicIntent.Stamp");
    }

    private static void PersistenceAndFingerprinting()
    {
        var w = SmallFixture(true);
        var c0 = w.Camps[0];
        var s0 = w.Societies[0];
        int targetTile = w.Map.At(7, 4);
        c0.ExpeditionPolicy = new ExpeditionPolicy
        {
            Mode = ExpeditionMode.Target,
            TargetTile = targetTile,
            TargetMaterial = MaterialId.Stone,
            MaxCrewPercent = 20,
            AllowScouting = false
        };

        var h0 = new Hunter
        {
            Id = w.NextId++,
            Player = 0,
            SocietyId = s0.Id,
            SourceCamp = c0.Id,
            Tile = c0.Tile,
            Population = 4,
            ScoutObjective = ScoutObjective.MaterialSearch,
            ScoutTargetTile = 0, // Tile 0 must be preserved as 0, distinct from unset -1
            ScoutHomeReturn = true
        };
        var h1 = new Hunter
        {
            Id = w.NextId++,
            Player = 0,
            SocietyId = s0.Id,
            SourceCamp = c0.Id,
            Tile = c0.Tile,
            Population = 4,
            ScoutObjective = ScoutObjective.None,
            ScoutTargetTile = -1,
            ScoutHomeReturn = false
        };
        w.Hunters.Add(h0);
        w.Hunters.Add(h1);

        s0.SurveyMemory = new List<TileSurveySnapshot>
        {
            new TileSurveySnapshot
            {
                Tile = targetTile,
                SurveyedDays = 3650,
                FreshwaterSource = FreshwaterSource.River,
                FreshwaterBand = 3,
                PastureForageBand = 2,
                WildHerdSpecies = "antelope",
                WildHerdBand = 1,
                SiteSupportBand = 4,
                HasObservedClaim = true
            },
            new TileSurveySnapshot
            {
                Tile = w.Map.At(6, 4),
                SurveyedDays = 1825,
                FreshwaterSource = FreshwaterSource.Lake,
                FreshwaterBand = 4,
                PastureForageBand = 3,
                SiteSupportBand = 3
            }
        };

        w.MaterialKnowledge.Add(new MaterialKnowledge
        {
            Society = s0.Id,
            Tile = targetTile,
            Source = "surface:" + targetTile + ":1",
            Material = MaterialId.Stone,
            DiscoveredDays = 1000,
            SurveyedDays = 3650,
            ObservedBand = 3
        });
        // Legacy-style entry with Material == 0 must resolve cleanly from Source suffix
        w.MaterialKnowledge.Add(new MaterialKnowledge
        {
            Society = s0.Id,
            Tile = w.Map.At(5, 4),
            Source = "surface:" + w.Map.At(5, 4) + ":2"
        });

        w.History.Add(new TurnRecord
        {
            Turn = 0,
            Seed = w.Seed,
            ExpeditionReports = new List<ExpeditionReport>
            {
                new ExpeditionReport
                {
                    Camp = c0.Id,
                    Source = "surface:" + targetTile + ":1",
                    Tile = targetTile,
                    Material = MaterialId.Stone,
                    Distance = 3,
                    EffectiveDistance = 3.5,
                    Crew = 5,
                    Status = "Completed",
                    Reason = "Delivered",
                    RequestedGross = 12,
                    RealizedGross = 10,
                    Delivered = 8.4,
                    TransitLoss = 1.6,
                    ProvisionFood = 3.2,
                    RefundedFood = 0.5,
                    WorkFraction = 0.7,
                    HazardMortalityAdded = 0
                }
            }
        });

        string fpBefore = SaveCodec.Fingerprint(w);
        Check(SaveCodec.LegacyFingerprint(w) == fpBefore, "LegacyFingerprint matches Fingerprint with SurveyMemory present");
        var loaded = SaveCodec.Load(SaveCodec.Save(w));
        Check(SaveCodec.Fingerprint(loaded) == fpBefore, "save/load round-trip preserves exact Fingerprint");

        var lc0 = loaded.Camps.Single(c => c.Id == c0.Id);
        Check(lc0.ExpeditionPolicy != null
            && lc0.ExpeditionPolicy.Mode == ExpeditionMode.Target
            && lc0.ExpeditionPolicy.TargetTile == targetTile
            && lc0.ExpeditionPolicy.TargetMaterial == MaterialId.Stone
            && lc0.ExpeditionPolicy.MaxCrewPercent == 20
            && !lc0.ExpeditionPolicy.AllowScouting,
            "ExpeditionPolicy round-trips through SaveCodec");

        var lh0 = loaded.Hunters.Single(h => h.Id == h0.Id);
        var lh1 = loaded.Hunters.Single(h => h.Id == h1.Id);
        Check(lh0.ScoutObjective == ScoutObjective.MaterialSearch && lh0.ScoutTargetTile == 0 && lh0.ScoutHomeReturn,
            "Hunter scout metadata round-trips including ScoutTargetTile == 0");
        Check(lh1.ScoutObjective == ScoutObjective.None && lh1.ScoutTargetTile == -1 && !lh1.ScoutHomeReturn,
            "Hunter unset ScoutTargetTile == -1 round-trips cleanly");

        var ls0 = loaded.Societies.Single(s => s.Id == s0.Id);
        Check(ls0.SurveyMemory != null && ls0.SurveyMemory.Count == 2 && ls0.SurveyMemory.Any(s => s.Tile == targetTile && s.WildHerdSpecies == "antelope" && s.HasObservedClaim),
            "Society.SurveyMemory round-trips through SaveCodec");

        var stoneKnow = loaded.MaterialKnowledge.Single(k => k.Tile == targetTile);
        var legacyKnow = loaded.MaterialKnowledge.Single(k => k.Tile == w.Map.At(5, 4));
        Check(stoneKnow.Material == MaterialId.Stone && stoneKnow.DiscoveredDays == 1000 && stoneKnow.SurveyedDays == 3650 && stoneKnow.ObservedBand == 3,
            "extended MaterialKnowledge fields round-trip");
        Check(legacyKnow.Material == 0 && legacyKnow.ResolvedMaterial == MaterialId.Clay,
            "legacy MaterialKnowledge entry resolves MaterialId from Source string");

        var report = loaded.History.Single().ExpeditionReports.Single();
        Check(report.Camp == c0.Id && report.Delivered == 8.4 && report.TransitLoss == 1.6 && report.Status == "Completed",
            "TurnRecord.ExpeditionReports round-trips");

        // Canonical ordering invariance without mutating WorldState in place
        int firstSurveyTileBefore = ls0.SurveyMemory[0].Tile;
        int firstKnowTileBefore = loaded.MaterialKnowledge[0].Tile;
        ls0.SurveyMemory.Reverse();
        loaded.MaterialKnowledge.Reverse();
        int reversedFirstSurvey = ls0.SurveyMemory[0].Tile;
        int reversedFirstKnow = loaded.MaterialKnowledge[0].Tile;
        Check(SaveCodec.Fingerprint(loaded) == fpBefore, "Fingerprint is invariant to SurveyMemory and MaterialKnowledge insertion order");
        Check(ls0.SurveyMemory[0].Tile == reversedFirstSurvey && loaded.MaterialKnowledge[0].Tile == reversedFirstKnow,
            "Fingerprint canonicalization does not mutate WorldState lists in place");
        Check(firstSurveyTileBefore != reversedFirstSurvey && firstKnowTileBefore != reversedFirstKnow,
            "ordering test actually exercised reversed list order");

        // Corrupted saved states must be rejected on SaveCodec.Load with InvalidOperationException
        var badCrew = SaveCodec.Load(SaveCodec.Save(w));
        badCrew.Camps[0].ExpeditionPolicy.MaxCrewPercent = 60;
        ExpectThrows<InvalidOperationException>(() => SaveCodec.Load(SaveCodec.Save(badCrew)),
            "saved ExpeditionPolicy exceeding MaxExpeditionCrewFraction is rejected on load");

        var badMaterial = SaveCodec.Load(SaveCodec.Save(w));
        badMaterial.Camps[0].ExpeditionPolicy.TargetMaterial = MaterialId.Copper;
        ExpectThrows<InvalidOperationException>(() => SaveCodec.Load(SaveCodec.Save(badMaterial)),
            "saved Target ExpeditionPolicy with non-Stone/Clay/Wood material is rejected on load");

        var badMode = SaveCodec.Load(SaveCodec.Save(w));
        badMode.Camps[0].ExpeditionPolicy.Mode = (ExpeditionMode)99;
        Check(!badMode.Camps[0].ExpeditionPolicy.Valid, "invalid ExpeditionMode fails ExpeditionPolicy.Valid");
        ExpectThrows<InvalidOperationException>(() => TurnResolver.Invariants(badMode),
            "ExpeditionPolicy with invalid enum mode is rejected by Invariants/Validate");

        var badScout = SaveCodec.Load(SaveCodec.Save(w));
        badScout.Hunters[0].ScoutTargetTile = badScout.Tiles.Length + 5;
        ExpectThrows<InvalidOperationException>(() => SaveCodec.Load(SaveCodec.Save(badScout)),
            "saved Hunter with out-of-bounds ScoutTargetTile is rejected on load");

        var badSurvey = SaveCodec.Load(SaveCodec.Save(w));
        badSurvey.Societies[0].SurveyMemory[0].SurveyedDays = -10;
        ExpectThrows<InvalidOperationException>(() => SaveCodec.Load(SaveCodec.Save(badSurvey)),
            "saved SurveyMemory with negative SurveyedDays is rejected on load");

        var badKnowledge = SaveCodec.Load(SaveCodec.Save(w));
        badKnowledge.MaterialKnowledge[0].ObservedBand = -1;
        ExpectThrows<InvalidOperationException>(() => SaveCodec.Load(SaveCodec.Save(badKnowledge)),
            "saved MaterialKnowledge with negative ObservedBand is rejected on load");

        // Duplicate Tile in Society.SurveyMemory must be rejected by Validate and SaveCodec.Load
        var dupSurvey = SaveCodec.Load(SaveCodec.Save(w));
        dupSurvey.Societies[0].SurveyMemory.Add(new TileSurveySnapshot
        {
            Tile = targetTile,
            SurveyedDays = 5000,
            FreshwaterSource = FreshwaterSource.River,
            FreshwaterBand = 2,
            PastureForageBand = 2,
            SiteSupportBand = 2
        });
        ExpectThrows<InvalidOperationException>(() => ExpeditionEconomy.Validate(dupSurvey),
            "duplicate Tile in SurveyMemory is rejected by ExpeditionEconomy.Validate");
        byte[] dupSurveyBytes = SaveCodec.Save(dupSurvey);
        ExpectThrows<InvalidOperationException>(() => SaveCodec.Load(dupSurveyBytes),
            "duplicate Tile in SurveyMemory is rejected on SaveCodec.Load");

        // Null-safe SaveCodec.Save on in-memory null items (Load still rejects with InvalidOperationException)
        var nullSurvey = SaveCodec.Load(SaveCodec.Save(w));
        nullSurvey.Societies[0].SurveyMemory.Add(null);
        byte[] nullSurveyBytes = SaveCodec.Save(nullSurvey);
        ExpectThrows<InvalidOperationException>(() => SaveCodec.Load(nullSurveyBytes),
            "null SurveyMemory entry serializes without NRE and is rejected on SaveCodec.Load");

        var nullKnow = SaveCodec.Load(SaveCodec.Save(w));
        nullKnow.MaterialKnowledge.Add(null);
        byte[] nullKnowBytes = SaveCodec.Save(nullKnow);
        ExpectThrows<InvalidOperationException>(() => SaveCodec.Load(nullKnowBytes),
            "null MaterialKnowledge entry serializes without NRE and is rejected on SaveCodec.Load");
    }

    private static void ObservationSchema32AndPrivacy()
    {
        var w = SmallFixture(true);
        var c0 = w.Camps[0];
        var c1 = w.Camps[1];
        var s0 = w.Societies[0];
        var s1 = w.Societies[1];

        int distantTile0 = w.Map.At(7, 4); // distance 3 from (4,4)
        foreach (int step in new[] { w.Map.At(5, 4), w.Map.At(6, 4), distantTile0 })
            s0.Memory.Explored.Add(step);
        int distantTile1 = w.Map.At(11, 10); // distance 3 from (14,10)
        foreach (int step in new[] { w.Map.At(13, 10), w.Map.At(12, 10), distantTile1 })
            s1.Memory.Explored.Add(step);

        w.MaterialKnowledge.Add(new MaterialKnowledge
        {
            Society = s0.Id,
            Tile = distantTile0,
            Source = "surface:" + distantTile0 + ":1",
            Material = MaterialId.Stone,
            DiscoveredDays = 500,
            SurveyedDays = 1000,
            ObservedBand = 3
        });
        w.MaterialKnowledge.Add(new MaterialKnowledge
        {
            Society = s1.Id,
            Tile = distantTile1,
            Source = "surface:" + distantTile1 + ":2",
            Material = MaterialId.Clay,
            DiscoveredDays = 600,
            SurveyedDays = 1200,
            ObservedBand = 4
        });

        s0.SurveyMemory = new List<TileSurveySnapshot>
        {
            new TileSurveySnapshot { Tile = distantTile0, SurveyedDays = 1000, FreshwaterSource = FreshwaterSource.River, FreshwaterBand = 3, PastureForageBand = 2, SiteSupportBand = 3 }
        };
        s1.SurveyMemory = new List<TileSurveySnapshot>
        {
            new TileSurveySnapshot { Tile = distantTile1, SurveyedDays = 1200, FreshwaterSource = FreshwaterSource.Oasis, FreshwaterBand = 4, PastureForageBand = 4, SiteSupportBand = 4 }
        };

        c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = distantTile0, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 15, AllowScouting = true };
        c1.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 10, AllowScouting = false };

        var ownHunter = new Hunter
        {
            Id = w.NextId++,
            Player = 0,
            SocietyId = s0.Id,
            SourceCamp = c0.Id,
            Tile = w.Map.At(5, 4),
            Population = 4,
            ScoutObjective = ScoutObjective.MaterialSearch,
            ScoutTargetTile = distantTile0,
            ScoutHomeReturn = true
        };
        // Foreign hunter inside player 0's live vision: private scout metadata MUST be redacted!
        var foreignHunter = new Hunter
        {
            Id = w.NextId++,
            Player = 1,
            SocietyId = s1.Id,
            SourceCamp = c1.Id,
            Tile = w.Map.At(4, 5),
            Population = 4,
            ScoutObjective = ScoutObjective.WaterSearch,
            ScoutTargetTile = distantTile1,
            ScoutHomeReturn = true
        };
        w.Hunters.Add(ownHunter);
        w.Hunters.Add(foreignHunter);

        w.History.Add(new TurnRecord
        {
            Turn = 0,
            Seed = w.Seed,
            ExpeditionReports = new List<ExpeditionReport>
            {
                new ExpeditionReport { Camp = c0.Id, Tile = distantTile0, Material = MaterialId.Stone, Crew = 3, Delivered = 5.5, Status = "Completed" },
                new ExpeditionReport { Camp = c1.Id, Tile = distantTile1, Material = MaterialId.Clay, Crew = 6, Delivered = 99.5, Status = "SecretRivalReport" }
            }
        });

        string fpBefore = SaveCodec.Fingerprint(w);
        var builder = new AgentObservationBuilder();
        var obs0 = builder.Build(w, 0);
        Check(AgentObservation.SchemaVersion == 32, "SchemaVersion bumped to 32");
        Check(obs0.ExpeditionsEnabled, "obs0 exposes ExpeditionsEnabled");
        Check(obs0.DiscoveredDistantSources.Length == 1 && obs0.DiscoveredDistantSources[0].Tile == distantTile0 && obs0.DiscoveredDistantSources[0].ObservedBand == 3,
            "obs0 exposes only owner society MaterialKnowledge");
        Check(obs0.SurveyedTiles.Length == 1 && obs0.SurveyedTiles[0].Tile == distantTile0,
            "obs0 exposes only owner society SurveyMemory");

        var ownCampObs = obs0.Settlements.Single(c => c.Id == c0.Id);
        Check(ownCampObs.ExpeditionEnabled && ownCampObs.MaxExpeditionCrewPercent == 25,
            "SettlementObservation exposes ExpeditionEnabled and MaxExpeditionCrewPercent");
        Check(ownCampObs.ExpeditionSites.Length == 1 && ownCampObs.ExpeditionSites[0].Tile == distantTile0 && ownCampObs.ExpeditionSites[0].Material == MaterialId.Stone && ownCampObs.ExpeditionSites[0].Distance == 3,
            "SettlementObservation exposes legal discovered distant site");
        Check(ownCampObs.ExpeditionReports.Length == 1 && ownCampObs.ExpeditionReports[0].Camp == c0.Id && ownCampObs.ExpeditionReports[0].Delivered == 5.5,
            "SettlementObservation exposes only own camp ExpeditionReports");

        var ownHunterObs = obs0.Hunters.Single(h => h.Id == ownHunter.Id);
        var foreignHunterObs = obs0.ForeignHunters.Single(h => h.Id == foreignHunter.Id);
        Check(ownHunterObs.ScoutObjective == ScoutObjective.MaterialSearch && ownHunterObs.ScoutTargetTile == distantTile0 && ownHunterObs.ScoutHomeReturn,
            "own Hunter observation carries scout metadata");
        Check(foreignHunterObs.ScoutObjective == ScoutObjective.None && foreignHunterObs.ScoutTargetTile == -1 && !foreignHunterObs.ScoutHomeReturn,
            "foreign Hunter scout metadata is strictly redacted");

        string json = ObservationContract.Serialize(obs0, c0.Mandate);
        Check(!json.Contains("SecretRivalReport") && !json.Contains("99.5"), "foreign expedition reports never leak into JSON DTO");
        var dto = ObservationContract.Deserialize(json);
        Check(dto.Schema == 32 && dto.ExpeditionsEnabled && dto.DiscoveredDistantSources.Length == 1 && dto.SurveyedTiles.Length == 1,
            "Schema 32 DTO round-trips top-level expedition fields");
        var dtoCamp = dto.Settlements.Single(c => c.Id == c0.Id);
        Check(dtoCamp.ExpeditionEnabled && dtoCamp.MaxExpeditionCrewPercent == 25 && dtoCamp.ExpeditionPolicy.TargetTile == distantTile0
            && dtoCamp.ExpeditionSites.Length == 1 && dtoCamp.ExpeditionReports.Length == 1,
            "Schema 32 DTO round-trips settlement expedition fields");
        var dtoForeign = dto.ForeignHunters.Single(h => h.Id == foreignHunter.Id);
        Check(dtoForeign.ScoutObjective == ScoutObjective.None && dtoForeign.ScoutTargetTile == -1 && !dtoForeign.ScoutHomeReturn,
            "Schema 32 DTO redacts foreign hunter scout fields");

        ExpectThrows<InvalidDataException>(() => ObservationContract.Deserialize(json.Replace("\"Schema\":32", "\"Schema\":31")),
            "ObservationContract.Deserialize rejects mismatched Schema 31");

        // Detached mutation purity
        obs0.DiscoveredDistantSources[0].ObservedBand = 99;
        obs0.SurveyedTiles[0].FreshwaterBand = 99;
        ownCampObs.ExpeditionPolicy.MaxCrewPercent = 99;
        ownCampObs.ExpeditionSites[0].Distance = 99;
        ownCampObs.ExpeditionReports[0].Delivered = 9999;
        Check(SaveCodec.Fingerprint(w) == fpBefore, "mutating returned observations leaves WorldState fingerprint unchanged");

        // Validation observation exposes ExpeditionsEnabled and ExpeditionSites accurately
        var valObs = builder.BuildForValidation(w, 0, new PlanningIndex(w));
        var valCamp = valObs.Settlements.Single(c => c.Id == c0.Id);
        Check(valObs.ExpeditionsEnabled && valCamp.ExpeditionEnabled && valCamp.ExpeditionSites.Length == 1 && valCamp.ExpeditionSites[0].Tile == distantTile0,
            "BuildForValidation exposes ExpeditionsEnabled and legal ExpeditionSites");
    }

    private static void OrderAndIntentContracts()
    {
        var w = SmallFixture(true);
        var c0 = w.Camps[0];
        var s0 = w.Societies[0];
        var hunter = new Hunter
        {
            Id = w.NextId++,
            Player = 0,
            SocietyId = s0.Id,
            SourceCamp = c0.Id,
            Tile = w.Map.At(5, 4),
            Population = 4
        };
        w.Hunters.Add(hunter);

        int localTile = w.Map.At(5, 4);    // distance 1 from (4,4)
        int dist3Tile = w.Map.At(7, 4);    // distance 3 from (4,4)
        int dist5Tile = w.Map.At(9, 4);    // distance 5 from (4,4) — needs Pottery range bonus
        int gapTile = w.Map.At(4, 8);      // distance 4 south; all ring-3 neighbors are outside VisionRadius=2 and unexplored
        int copperTile = w.Map.At(6, 4);   // distance 2 from (4,4)
        int hiddenTile = w.Map.At(20, 12); // far outside sight

        foreach (int t in new[] { w.Map.At(5, 4), w.Map.At(6, 4), dist3Tile, w.Map.At(8, 4), dist5Tile })
            s0.Memory.Explored.Add(t);
        s0.Memory.Explored.Add(gapTile); // Tile itself known, but disconnected across unexplored ring-3 fog

        w.MaterialKnowledge.Add(new MaterialKnowledge { Society = s0.Id, Tile = localTile, Source = "surface:" + localTile + ":1", Material = MaterialId.Stone });
        w.MaterialKnowledge.Add(new MaterialKnowledge { Society = s0.Id, Tile = dist3Tile, Source = "surface:" + dist3Tile + ":1", Material = MaterialId.Stone, ObservedBand = 3 });
        w.MaterialKnowledge.Add(new MaterialKnowledge { Society = s0.Id, Tile = dist5Tile, Source = "surface:" + dist5Tile + ":2", Material = MaterialId.Clay, ObservedBand = 3 });
        w.MaterialKnowledge.Add(new MaterialKnowledge { Society = s0.Id, Tile = gapTile, Source = "surface:" + gapTile + ":3", Material = MaterialId.Wood, ObservedBand = 2 });
        w.MaterialKnowledge.Add(new MaterialKnowledge { Society = s0.Id, Tile = copperTile, Source = "body:99:10", Material = MaterialId.Copper, ObservedBand = 2 });

        var builder = new AgentObservationBuilder();
        var obs = builder.Build(w, 0);
        var ownCamp = obs.Settlements.Single(c => c.Id == c0.Id);

        // 1. OrderKind.Prospect validation & LegalActions
        int reachableMove = w.Map.At(6, 4);
        var prospectInPlace = new Order(OrderKind.Prospect, hunter.Id);
        var prospectMove = new Order(OrderKind.Prospect, hunter.Id, destination: reachableMove);
        Check(OrderRules.Validate(obs, prospectInPlace) == null, "Hunter Prospect in place is legal");
        Check(OrderRules.Validate(obs, prospectMove) == null, "Hunter Prospect with reachable destination is legal");
        Check(OrderRules.Validate(obs, new Order(OrderKind.Prospect, c0.Id)) != null, "Camp cannot issue Prospect");
        Check(OrderRules.Validate(obs, new Order(OrderKind.Prospect, hunter.Id, target: reachableMove)) != null, "Prospect rejects non-negative Target");
        Check(OrderRules.Validate(obs, new Order(OrderKind.Prospect, hunter.Id, population: 1)) != null, "Prospect rejects nonzero Population");
        Check(OrderRules.Validate(obs, new Order(OrderKind.Prospect, hunter.Id, destination: hiddenTile)) != null, "Prospect rejects unreachable/unseen Destination");

        var masks = LegalActions.Build(obs);
        var hunterMask = masks.Single(m => m.Entity == hunter.Id);
        Check(hunterMask.Allows(prospectInPlace) && hunterMask.Allows(prospectMove), "LegalActions emits and allows Prospect orders for Hunter");

        // 2. EconomicIntent.Expedition validation
        var intent = EconomicIntent.From(c0);
        string stampWithout = intent.Stamp;
        intent.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 25, AllowScouting = true };
        Check(intent.Stamp != stampWithout && intent.Stamp.Contains(":expedition="), "EconomicIntent.Stamp incorporates ExpeditionPolicy");
        Check(EconomicIntents.Validate(obs, ownCamp, intent) == null, "Off ExpeditionPolicy validates");

        intent.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 25, AllowScouting = true };
        Check(EconomicIntents.Validate(obs, ownCamp, intent) == null, "Automatic ExpeditionPolicy at 25% validates");

        intent.Expedition.MaxCrewPercent = 26;
        Check(EconomicIntents.Validate(obs, ownCamp, intent) != null, "MaxCrewPercent above MaxExpeditionCrewFraction is rejected");

        intent.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = dist3Tile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20 };
        Check(EconomicIntents.Validate(obs, ownCamp, intent) == null, "Target mode on discovered reachable distant Stone site validates");

        intent.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = localTile, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20 };
        Check(EconomicIntents.Validate(obs, ownCamp, intent) != null, "Target mode rejects distance-1 local site");

        intent.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = w.Map.At(7, 5), TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20 };
        Check(EconomicIntents.Validate(obs, ownCamp, intent) != null, "Target mode rejects undiscovered site");

        intent.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = gapTile, TargetMaterial = MaterialId.Wood, MaxCrewPercent = 20 };
        Check(EconomicIntents.Validate(obs, ownCamp, intent) != null, "Target mode rejects site disconnected by unexplored fog gap");

        intent.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = copperTile, TargetMaterial = MaterialId.Copper, MaxCrewPercent = 20 };
        Check(EconomicIntents.Validate(obs, ownCamp, intent) != null, "Target mode rejects non-Stone/Clay/Wood material (Copper)");

        intent.Expedition = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = dist5Tile, TargetMaterial = MaterialId.Clay, MaxCrewPercent = 20 };
        Check(EconomicIntents.Validate(obs, ownCamp, intent) != null, "Target mode rejects distance-5 site without Pottery range bonus");

        // Pottery range bonus extends EffectiveRange from 4 to 6 -> distance-5 site becomes legal!
        s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
        c0.Inventory.Pots = 10; // >= 40 * 0.10 = 4 => full pottery coverage = 1.0 => +2 range
        var obsWithPots = builder.Build(w, 0);
        var ownCampWithPots = obsWithPots.Settlements.Single(c => c.Id == c0.Id);
        Check(EconomicIntents.Validate(obsWithPots, ownCampWithPots, intent) == null, "Pottery range bonus unlocks distance-5 site");

        // Copy / Apply / From round-trip & detachment
        var appliedCopy = intent.Copy();
        EconomicIntents.Apply(c0, appliedCopy);
        appliedCopy.Expedition.MaxCrewPercent = 5;
        Check(c0.ExpeditionPolicy != null && c0.ExpeditionPolicy.MaxCrewPercent == 20 && c0.ExpeditionPolicy.TargetTile == dist5Tile,
            "EconomicIntents.Apply stores detached ExpeditionPolicy on Camp");
        var roundTripped = EconomicIntent.From(c0);
        Check(roundTripped.Expedition != null && roundTripped.Expedition.Stamp == c0.ExpeditionPolicy.Stamp,
            "EconomicIntent.From restores ExpeditionPolicy from Camp");

        // Disabled world rejects both Prospect and ExpeditionPolicy
        var disabledWorld = SmallFixture(false);
        var dh = new Hunter { Id = disabledWorld.NextId++, Player = 0, SocietyId = 1, SourceCamp = disabledWorld.Camps[0].Id, Tile = disabledWorld.Camps[0].Tile, Population = 4 };
        disabledWorld.Hunters.Add(dh);
        var disabledObs = builder.Build(disabledWorld, 0);
        Check(OrderRules.Validate(disabledObs, new Order(OrderKind.Prospect, dh.Id)) != null, "Prospect rejected when Expeditions disabled");
        Check(LegalActions.Build(disabledObs).Single(m => m.Entity == dh.Id).Actions.All(a => a.Kind != OrderKind.Prospect),
            "LegalActions omits Prospect when Expeditions disabled");
        var badIntent = EconomicIntent.From(disabledWorld.Camps[0]);
        badIntent.Expedition = new ExpeditionPolicy();
        Check(EconomicIntents.Validate(disabledObs, disabledObs.Settlements.Single(), badIntent) != null,
            "EconomicIntent.Expedition rejected when Expeditions disabled");

        // OrderKind.Prospect excludes hunter from hunting on that turn
        var huntWorld = SmallFixture(true);
        var hc = huntWorld.Camps[0];
        var hh = new Hunter { Id = huntWorld.NextId++, Player = 0, SocietyId = hc.SocietyId, SourceCamp = hc.Id, Tile = w.Map.At(5, 4), Population = 6, CarriedFood = 100 };
        var herd = new Herd { Id = huntWorld.NextId++, Tile = hh.Tile, Animals = 40, Capacity = 100, DomesticCamp = -1, OwnerSociety = -1, Species = "antelope" };
        huntWorld.Hunters.Add(hh);
        huntWorld.Herds.Add(herd);
        var orders = new Dictionary<int, List<Order>> { { 0, new List<Order> { new Order(OrderKind.Prospect, hh.Id) } } };
        var record = new TurnResolver().Resolve(huntWorld, orders);
        Check(!record.Transfers.Any(t => t.Entity == hh.Id && t.Kind == "Hunting"),
            "OrderKind.Prospect prevents hunter from hunting on the same turn");

        // Custom MaxExpeditionCrewFraction < 0.25 clamps default observed ExpeditionPolicy.MaxCrewPercent
        var customCrewWorld = SmallFixture(true);
        customCrewWorld.Config.Expeditions.MaxExpeditionCrewFraction = 0.15;
        customCrewWorld.Camps[0].ExpeditionPolicy = null;
        var customObs = builder.Build(customCrewWorld, 0);
        var customCamp = customObs.Settlements.Single(c => c.Id == customCrewWorld.Camps[0].Id);
        Check(customCamp.MaxExpeditionCrewPercent == 15 && customCamp.ExpeditionPolicy != null && customCamp.ExpeditionPolicy.MaxCrewPercent == 15,
            "default observed ExpeditionPolicy clamps MaxCrewPercent to custom MaxExpeditionCrewFraction (15%)");
        var copiedObservedIntent = EconomicIntent.From(customCrewWorld.Camps[0]);
        copiedObservedIntent.Expedition = customCamp.ExpeditionPolicy.Copy();
        Check(EconomicIntents.Validate(customObs, customCamp, copiedObservedIntent) == null,
            "unedited observed default ExpeditionPolicy under custom 15% cap validates cleanly");
    }

    private static void AutomaticTargetSanitizationRegression()
    {
        // Trigger (a1 & a2): Pots decaying and population growth reducing EffectiveRange below saved Target
        var wPots = SmallFixture(true);
        var cPots = wPots.Camps[0];
        var sPots = wPots.Societies[0];
        cPots.EconomyAutomationTurns = -1;
        sPots.NeolithicTechnologies.Add(NeolithicTech.Pottery);
        cPots.Inventory.Pots = 4.0; // Pop=40, PotsPerResident=0.10 => target=4.0 => coverage=1.0 => EffectiveRange=6
        int dist5 = wPots.Map.At(9, 4);
        foreach (int x in new[] { 5, 6, 7, 8, 9 }) sPots.Memory.Explored.Add(wPots.Map.At(x, 4));
        wPots.MaterialKnowledge.Add(new MaterialKnowledge
        {
            Society = sPots.Id,
            Tile = dist5,
            Source = "surface:" + dist5 + ":2",
            Material = MaterialId.Clay,
            ObservedBand = 3
        });
        cPots.ExpeditionPolicy = new ExpeditionPolicy
        {
            Mode = ExpeditionMode.Target,
            TargetTile = dist5,
            TargetMaterial = MaterialId.Clay,
            MaxCrewPercent = 17,
            AllowScouting = false
        };
        var emptyOrders = new Dictionary<int, List<Order>>();

        // Control: while Pots sustain EffectiveRange=6, Target stays intact
        var validPrep = TurnPlanner.Prepare(wPots, emptyOrders);
        var validPol = validPrep.Orders.Single(o => o.Kind == OrderKind.Economy && o.Entity == cPots.Id).Economy.Expedition;
        Check(validPol != null && validPol.Mode == ExpeditionMode.Target && validPol.TargetTile == dist5
            && validPol.TargetMaterial == MaterialId.Clay && validPol.MaxCrewPercent == 17 && !validPol.AllowScouting,
            "automated camp keeps valid Target policy while Pots sustain EffectiveRange");

        // (a1) Pots decay to 0 -> EffectiveRange drops to 4 -> Prepare downgrades cleanly to Automatic
        cPots.Inventory.Pots = 0;
        var decayedPrep = TurnPlanner.Prepare(wPots, emptyOrders);
        var decayedPol = decayedPrep.Orders.Single(o => o.Kind == OrderKind.Economy && o.Entity == cPots.Id).Economy.Expedition;
        Check(decayedPol != null && decayedPol.Mode == ExpeditionMode.Automatic && decayedPol.TargetTile == -1
            && decayedPol.TargetMaterial == MaterialId.None && decayedPol.MaxCrewPercent == 17 && !decayedPol.AllowScouting,
            "Pot decay downgrades stale automated Target to Automatic while preserving MaxCrewPercent and AllowScouting");

        // (a2) Population grows (Pots=4, Pop=120 -> target=12, coverage=0.333, bonus=0 -> EffectiveRange=4)
        cPots.Inventory.Pots = 4.0;
        cPots.Population = 120;
        var grownPrep = TurnPlanner.Prepare(wPots, emptyOrders);
        var grownPol = grownPrep.Orders.Single(o => o.Kind == OrderKind.Economy && o.Entity == cPots.Id).Economy.Expedition;
        Check(grownPol != null && grownPol.Mode == ExpeditionMode.Automatic && grownPol.TargetTile == -1
            && grownPol.TargetMaterial == MaterialId.None && grownPol.MaxCrewPercent == 17 && !grownPol.AllowScouting,
            "population growth reducing PotteryCoverage downgrades stale automated Target to Automatic");

        // Trigger (b): Explored memory fog expiry breaks known path to saved Target
        var wFog = SmallFixture(true);
        var cFog = wFog.Camps[0];
        var sFog = wFog.Societies[0];
        cFog.EconomyAutomationTurns = -1;
        int dist4 = wFog.Map.At(8, 4); // distance 4 (ring-3 tile (7,4) is outside VisionRadius=2)
        foreach (int x in new[] { 5, 6, 7, 8 }) sFog.Memory.Explored.Add(wFog.Map.At(x, 4), 1);
        wFog.MaterialKnowledge.Add(new MaterialKnowledge
        {
            Society = sFog.Id,
            Tile = dist4,
            Source = "surface:" + dist4 + ":1",
            Material = MaterialId.Stone,
            ObservedBand = 3
        });
        cFog.ExpeditionPolicy = new ExpeditionPolicy
        {
            Mode = ExpeditionMode.Target,
            TargetTile = dist4,
            TargetMaterial = MaterialId.Stone,
            MaxCrewPercent = 19,
            AllowScouting = false
        };
        var fogValidPrep = TurnPlanner.Prepare(wFog, emptyOrders);
        Check(fogValidPrep.Orders.Single(o => o.Kind == OrderKind.Economy && o.Entity == cFog.Id).Economy.Expedition.Mode == ExpeditionMode.Target,
            "automated camp keeps Target while explored path is intact");

        int forgotten = sFog.Memory.Explored.Forget(1 + wFog.Config.ExploredMemoryTurns, wFog.Config.ExploredMemoryTurns);
        Check(forgotten > 0 && !sFog.Memory.Explored.Contains(dist4), "ExploredTiles.Forget expires explored fog blocks");
        var fogExpiredPrep = TurnPlanner.Prepare(wFog, emptyOrders);
        var fogPol = fogExpiredPrep.Orders.Single(o => o.Kind == OrderKind.Economy && o.Entity == cFog.Id).Economy.Expedition;
        Check(fogPol != null && fogPol.Mode == ExpeditionMode.Automatic && fogPol.TargetTile == -1
            && fogPol.TargetMaterial == MaterialId.None && fogPol.MaxCrewPercent == 19 && !fogPol.AllowScouting,
            "Explored fog expiry downgrades stale automated Target to Automatic");
        // Also verify TurnPlanner.Draft handles stale Target cleanly
        var fogDraft = TurnPlanner.Draft(wFog, -1);
        Check(fogDraft.Intents.TryGetValue(cFog.Id, out var draftIntent)
            && draftIntent.Order.Economy.Expedition.Mode == ExpeditionMode.Automatic,
            "TurnPlanner.Draft downgrades stale automated Target to Automatic");

        // Trigger (c1): Mobile camp moving adjacent (d=1) to Target
        var wMoveAdj = SmallFixture(true);
        var cAdj = wMoveAdj.Camps[0];
        var sAdj = wMoveAdj.Societies[0];
        cAdj.IsVillage = false;
        cAdj.EconomyAutomationTurns = -1;
        int dist2 = wMoveAdj.Map.At(6, 4);
        wMoveAdj.MaterialKnowledge.Add(new MaterialKnowledge
        {
            Society = sAdj.Id,
            Tile = dist2,
            Source = "surface:" + dist2 + ":1",
            Material = MaterialId.Stone,
            ObservedBand = 3
        });
        cAdj.ExpeditionPolicy = new ExpeditionPolicy
        {
            Mode = ExpeditionMode.Target,
            TargetTile = dist2,
            TargetMaterial = MaterialId.Stone,
            MaxCrewPercent = 18,
            AllowScouting = false
        };
        var adjMoveOrders = new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { new Order(OrderKind.Move, cAdj.Id, destination: wMoveAdj.Map.At(5, 4)) } }
        };
        var adjMovePrep = TurnPlanner.Prepare(wMoveAdj, adjMoveOrders);
        var adjMovePol = adjMovePrep.Orders.Single(o => o.Kind == OrderKind.Economy && o.Entity == cAdj.Id).Economy.Expedition;
        Check(adjMovePol != null && adjMovePol.Mode == ExpeditionMode.Automatic && adjMovePol.TargetTile == -1
            && adjMovePol.TargetMaterial == MaterialId.None && adjMovePol.MaxCrewPercent == 18 && !adjMovePol.AllowScouting,
            "mobile camp moving adjacent (d=1) downgrades Target to Automatic during move turn");
        // Resolve move turn and verify next turn after landing also prepares cleanly
        new TurnResolver().Resolve(wMoveAdj, adjMoveOrders);
        Check(cAdj.Tile == wMoveAdj.Map.At(5, 4) && cAdj.ExpeditionPolicy.Mode == ExpeditionMode.Automatic,
            "resolved mobile camp move persists downgraded Automatic policy cleanly");
        // Even if camp starts already adjacent with a stale Target saved, Prepare downgrades cleanly
        cAdj.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = dist2, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 18, AllowScouting = false };
        var adjNextPrep = TurnPlanner.Prepare(wMoveAdj, emptyOrders);
        Check(adjNextPrep.Orders.Single(o => o.Kind == OrderKind.Economy && o.Entity == cAdj.Id).Economy.Expedition.Mode == ExpeditionMode.Automatic,
            "mobile camp already adjacent (d=1) downgrades stale Target to Automatic");

        // Trigger (c2): Mobile camp moving out of range (d=5 > EffectiveRange=4)
        var wMoveFar = SmallFixture(true);
        var cFar = wMoveFar.Camps[0];
        var sFar = wMoveFar.Societies[0];
        cFar.IsVillage = false;
        cFar.EconomyAutomationTurns = -1;
        int dist4Far = wMoveFar.Map.At(8, 4);
        foreach (int x in new[] { 3, 4, 5, 6, 7, 8 }) sFar.Memory.Explored.Add(wMoveFar.Map.At(x, 4));
        wMoveFar.MaterialKnowledge.Add(new MaterialKnowledge
        {
            Society = sFar.Id,
            Tile = dist4Far,
            Source = "surface:" + dist4Far + ":1",
            Material = MaterialId.Stone,
            ObservedBand = 3
        });
        cFar.ExpeditionPolicy = new ExpeditionPolicy
        {
            Mode = ExpeditionMode.Target,
            TargetTile = dist4Far,
            TargetMaterial = MaterialId.Stone,
            MaxCrewPercent = 16,
            AllowScouting = false
        };
        var farMoveOrders = new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { new Order(OrderKind.Move, cFar.Id, destination: wMoveFar.Map.At(3, 4)) } }
        };
        var farMovePrep = TurnPlanner.Prepare(wMoveFar, farMoveOrders);
        var farMovePol = farMovePrep.Orders.Single(o => o.Kind == OrderKind.Economy && o.Entity == cFar.Id).Economy.Expedition;
        Check(farMovePol != null && farMovePol.Mode == ExpeditionMode.Automatic && farMovePol.TargetTile == -1
            && farMovePol.TargetMaterial == MaterialId.None && farMovePol.MaxCrewPercent == 16 && !farMovePol.AllowScouting,
            "mobile camp moving out of range (d=5 > 4) downgrades Target to Automatic");

        // Trigger (d): Config.Expeditions set to null on a save with a dormant Camp.ExpeditionPolicy
        var wDormant = SmallFixture(true);
        var cDormant = wDormant.Camps[0];
        cDormant.EconomyAutomationTurns = -1;
        cDormant.ExpeditionPolicy = new ExpeditionPolicy
        {
            Mode = ExpeditionMode.Target,
            TargetTile = wDormant.Map.At(7, 4),
            TargetMaterial = MaterialId.Stone,
            MaxCrewPercent = 20,
            AllowScouting = false
        };
        wDormant.Config.Expeditions = null;
        var dormantPrep = TurnPlanner.Prepare(wDormant, emptyOrders);
        var dormantOrder = dormantPrep.Orders.Single(o => o.Kind == OrderKind.Economy && o.Entity == cDormant.Id);
        Check(dormantOrder.Economy.Expedition == null,
            "turning Config.Expeditions off clears dormant Camp.ExpeditionPolicy to null in automatic plan");
    }

    private static void NonTargetPolicyParityRegression()
    {
        var w = SmallFixture(true);
        var c0 = w.Camps[0];
        var builder = new AgentObservationBuilder();
        var obs = builder.Build(w, 0);
        var ownCamp = obs.Settlements.Single(c => c.Id == c0.Id);

        // 1. OrderRules.Validate & EconomicIntents.Validate must reject non-Target modes with stray TargetTile or TargetMaterial
        var illegalNonTargetPolicies = new[]
        {
            new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, TargetTile = 999999, TargetMaterial = MaterialId.None, MaxCrewPercent = 20 },
            new ExpeditionPolicy { Mode = ExpeditionMode.Off, TargetTile = 999999, TargetMaterial = MaterialId.None, MaxCrewPercent = 20 },
            new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, TargetTile = 0, TargetMaterial = MaterialId.None, MaxCrewPercent = 20 },
            new ExpeditionPolicy { Mode = ExpeditionMode.Off, TargetTile = 0, TargetMaterial = MaterialId.None, MaxCrewPercent = 20 },
            new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, TargetTile = -1, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20 },
            new ExpeditionPolicy { Mode = ExpeditionMode.Off, TargetTile = -1, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20 },
            new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, TargetTile = -2, TargetMaterial = MaterialId.None, MaxCrewPercent = 20 },
            new ExpeditionPolicy { Mode = ExpeditionMode.Off, TargetTile = 0, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 20 }
        };

        foreach (var badPolicy in illegalNonTargetPolicies)
        {
            Check(!badPolicy.Valid,
                "non-Target policy with stray target fails Valid (" + badPolicy.Stamp + ")");

            var badIntent = EconomicIntent.From(c0);
            badIntent.Expedition = badPolicy.Copy();
            var badOrder = new Order(OrderKind.Economy, c0.Id) { Economy = badIntent };

            Check(EconomicIntents.Validate(obs, ownCamp, badIntent) != null,
                "EconomicIntents.Validate rejects non-Target policy (" + badPolicy.Stamp + ")");
            Check(OrderRules.Validate(obs, badOrder) != null,
                "OrderRules.Validate rejects non-Target OrderKind.Economy (" + badPolicy.Stamp + ")");

            // TurnPlanner.Prepare must reject into prepared.Rejections, and TurnResolver.Resolve must complete cleanly without crashing
            var wRun = SaveCodec.Load(SaveCodec.Save(w));
            var submitted = new Dictionary<int, List<Order>> { { 0, new List<Order> { badOrder } } };
            var prepared = TurnPlanner.Prepare(wRun, submitted);
            Check(prepared.Rejections.Any(r => r.Contains("Rejected " + c0.Id + ":") && r.Contains("expedition policy is invalid")),
                "TurnPlanner.Prepare rejects non-Target OrderKind.Economy into prepared.Rejections (" + badPolicy.Stamp + ")");
            Check(!prepared.Orders.Any(o => o.Kind == OrderKind.Economy && o.Entity == c0.Id && o.Economy?.Expedition?.Stamp == badPolicy.Stamp),
                "TurnPlanner.Prepare does not lock rejected non-Target OrderKind.Economy (" + badPolicy.Stamp + ")");
            var record = new TurnResolver().Resolve(wRun, submitted);
            Check(record != null && record.Events.Any(e => e.Contains("Rejected " + c0.Id + ":") && e.Contains("expedition policy is invalid")),
                "TurnResolver.Resolve completes cleanly without crashing on rejected non-Target OrderKind.Economy (" + badPolicy.Stamp + ")");

            // SaveCodec.Load / ExpeditionEconomy.Validate also reject corrupted saved non-Target policies
            var wCorrupt = SaveCodec.Load(SaveCodec.Save(w));
            wCorrupt.Camps[0].ExpeditionPolicy = badPolicy.Copy();
            ExpectThrows<InvalidOperationException>(() => SaveCodec.Load(SaveCodec.Save(wCorrupt)),
                "SaveCodec.Load rejects non-Target policy with stray target (" + badPolicy.Stamp + ")");
        }

        // 2. ExpeditionEconomy.SanitizePolicy normalizes leftover target fields in Off/Automatic without mutating input
        foreach (var mode in new[] { ExpeditionMode.Off, ExpeditionMode.Automatic })
        {
            var dirty = new ExpeditionPolicy
            {
                Mode = mode,
                TargetTile = 999999,
                TargetMaterial = MaterialId.Stone,
                MaxCrewPercent = 20,
                AllowScouting = false
            };
            var clean = ExpeditionEconomy.SanitizePolicy(dirty, true, 25, Array.Empty<ExpeditionSite>());
            Check(clean != null && clean.Valid
                && clean.Mode == mode
                && clean.TargetTile == -1
                && clean.TargetMaterial == MaterialId.None
                && clean.MaxCrewPercent == 20
                && !clean.AllowScouting,
                "SanitizePolicy normalizes " + mode + " leftover TargetTile=999999/Stone to -1/None");
            Check(dirty.TargetTile == 999999 && dirty.TargetMaterial == MaterialId.Stone,
                "SanitizePolicy does not mutate input " + mode + " policy");

            var dirtyInBounds = new ExpeditionPolicy
            {
                Mode = mode,
                TargetTile = 0,
                TargetMaterial = MaterialId.Clay,
                MaxCrewPercent = 120,
                AllowScouting = true
            };
            var cleanClamped = ExpeditionEconomy.SanitizePolicy(dirtyInBounds, true, 150, Array.Empty<ExpeditionSite>());
            Check(cleanClamped != null && cleanClamped.Valid
                && cleanClamped.Mode == mode
                && cleanClamped.TargetTile == -1
                && cleanClamped.TargetMaterial == MaterialId.None
                && cleanClamped.MaxCrewPercent == 100
                && cleanClamped.AllowScouting,
                "SanitizePolicy normalizes " + mode + " leftover TargetTile=0/Clay and clamps maxCrewPercent to 100");
            Check(dirtyInBounds.TargetTile == 0 && dirtyInBounds.TargetMaterial == MaterialId.Clay && dirtyInBounds.MaxCrewPercent == 120,
                "SanitizePolicy does not mutate input when clamping maxCrewPercent");
        }

        var negCapInput = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, MaxCrewPercent = 10 };
        var negCapClean = ExpeditionEconomy.SanitizePolicy(negCapInput, true, -5, Array.Empty<ExpeditionSite>());
        Check(negCapClean != null && negCapClean.Valid && negCapClean.MaxCrewPercent == 0,
            "SanitizePolicy clamps negative maxCrewPercent argument to 0");
    }

    private static WorldResourceState CreateTestResources(WorldState w, bool validDeepPool = true)
    {
        int count = w.Tiles.Length;
        var r = new WorldResourceState
        {
            Version = WorldResourceState.CurrentVersion,
            GenerationVersion = WorldResourceState.CurrentGenerationVersion,
            CoreGeneratorVersion = WorldState.GeneratorVersion,
            MaximumQuantity = WorldResourceState.LegacyMaximumQuantity,
            SurfaceUnit = WorldResourceState.SurfaceUnitFor(WorldResourceState.LegacyMaximumQuantity),
            WoodRecoveryPerYear = 0.05,
            DeepReserveMultiplier = 5.0,
            DeepMiningTechnology = "AdvancedMining",
            CatalogHash = ResourceCatalog.Hash,
            ProfileHash = GeologicalProfiles.Hash,
            ConfigurationHash = SaveCodec.ConfigurationHash(w.Config),
            Provinces = new[]
            {
                new GeologicalProvince
                {
                    Id = 1,
                    X = 0.5f,
                    Y = 0.5f,
                    RadiusX = 0.5f,
                    RadiusY = 0.5f,
                    Angle = 0f,
                    Host = HostRock.Granite
                }
            },
            Province = new ushort[count],
            History = new ushort[count],
            Host = new byte[count],
            Marine = new byte[count],
            Stone = new ushort[count],
            Clay = new ushort[count],
            Wood = new ushort[count],
            DeepStone = new ushort[count],
            DeepClay = new ushort[count],
            Concentrations = Enumerable.Repeat(1.0, 69).ToArray(),
            Bodies = Array.Empty<DepositBody>()
        };
        r.AccessibleParts[(int)MaterialId.Stone] = 10000;
        r.AccessibleParts[(int)MaterialId.Clay] = 10000;
        r.AccessibleParts[(int)MaterialId.Wood] = 10000;
        r.AccessibleParts[(int)MaterialId.Copper] = 10000;
        for (int i = 0; i < count; i++)
        {
            r.Province[i] = 1;
            r.Host[i] = (byte)HostRock.Granite;
            r.Marine[i] = (byte)(w.Tiles[i].Land ? MarineSetting.Land : MarineSetting.AbyssalPlain);
        }
        if (!validDeepPool) r.DeepReserveMultiplier = 5.0;
        return r;
    }

    private static DepositBody MakeValidBody(long id, int tile, MaterialId mat, double accessibleQty, BurialDepth burial, ushort exposure, DepositBody[] extra = null, MaterialId secondMat = MaterialId.None, double secondAccessibleQty = 0)
    {
        var comps = new List<DepositComponent>
        {
            new DepositComponent
            {
                Material = mat,
                PartsPerTenThousand = secondMat == MaterialId.None ? (ushort)10000 : (ushort)5000,
                InitialAccessibleQuantity = accessibleQty,
                AccessibleQuantity = accessibleQty,
                InitialDeepQuantity = accessibleQty * 5.0,
                DeepQuantity = accessibleQty * 5.0
            }
        };
        if (secondMat != MaterialId.None)
        {
            comps.Add(new DepositComponent
            {
                Material = secondMat,
                PartsPerTenThousand = 5000,
                InitialAccessibleQuantity = secondAccessibleQty,
                AccessibleQuantity = secondAccessibleQty,
                InitialDeepQuantity = secondAccessibleQty * 5.0,
                DeepQuantity = secondAccessibleQty * 5.0
            });
        }
        double initQty = Math.Max(1000.0, Math.Max(accessibleQty, secondAccessibleQty) * 4.0);
        var site = new DepositSite
        {
            Tile = tile,
            Share = 10000,
            Exposure = exposure,
            Burial = burial,
            Setting = MarineSetting.Land
        };
        return new DepositBody
        {
            Id = id,
            Profile = GeologicalProfiles.All[0].Id,
            OriginTile = tile,
            Quantity = initQty,
            InitialQuantity = initQty,
            Concentration = MineralConcentration.Deposit,
            Shape = DepositShape.Lens,
            Components = comps.ToArray(),
            Sites = new[] { site },
            SiteExposureWeightTotal = Math.Max(1.0, (double)site.Share * Math.Max((ushort)1, site.Exposure)),
            TransportPath = Array.Empty<int>()
        };
    }

    private static void InformationNeedsAllFiveCategoriesAndRanking()
    {
        // 1. MaterialSearch (Stone | Clay | Wood) in both DemandController.Plan and SettlementObservation
        var w = SmallFixture(true);
        w.Resources = CreateTestResources(w);
        var c0 = w.Camps[0];
        var s0 = w.Societies[0];
        s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
        s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
        s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
        s0.NeolithicTechnologies.Add(NeolithicTech.Carpentry);
        c0.Inventory.Stone = 0;
        c0.Inventory.Clay = 0;
        c0.Inventory.Wood = 0;
        c0.Inventory.Pots = 0;
        c0.Inventory.HandTools = 0;
        c0.Inventory.Tools = 0;

        // Add distant discovered Stone sites at distance 3 and distance 2 to verify nearest hint tie-break
        int stoneHintFar = w.Map.At(7, 4);  // dist 3
        int stoneHintNearA = w.Map.At(6, 4); // dist 2
        int stoneHintNearB = w.Map.At(2, 4); // dist 2 (smaller Tile ID)
        w.MaterialKnowledge.Add(new MaterialKnowledge { Society = s0.Id, Tile = stoneHintFar, Source = "surface:" + stoneHintFar + ":1", Material = MaterialId.Stone, ObservedBand = 3 });
        w.MaterialKnowledge.Add(new MaterialKnowledge { Society = s0.Id, Tile = stoneHintNearA, Source = "surface:" + stoneHintNearA + ":1", Material = MaterialId.Stone, ObservedBand = 3 });
        w.MaterialKnowledge.Add(new MaterialKnowledge { Society = s0.Id, Tile = stoneHintNearB, Source = "surface:" + stoneHintNearB + ":1", Material = MaterialId.Stone, ObservedBand = 3 });

        var settings = EconomicIntent.From(c0);
        settings.AutomationTurns = -1;
        DemandController.Plan(w, c0, settings, out _, out var alloc);
        Check(alloc.InformationNeeds != null && alloc.InformationNeeds.Length > 0,
            "DemandController.Plan populates InformationNeeds when Expeditions enabled");

        var stoneNeed = alloc.InformationNeeds.FirstOrDefault(n => n.Kind == InformationNeedKind.MaterialSearch && n.Material == MaterialId.Stone);
        var clayNeed = alloc.InformationNeeds.FirstOrDefault(n => n.Kind == InformationNeedKind.MaterialSearch && n.Material == MaterialId.Clay);
        var woodNeed = alloc.InformationNeeds.FirstOrDefault(n => n.Kind == InformationNeedKind.MaterialSearch && n.Material == MaterialId.Wood);
        Check(stoneNeed != null && stoneNeed.Urgency > 0 && stoneNeed.Urgency <= 1 && !string.IsNullOrWhiteSpace(stoneNeed.Reason),
            "MaterialSearch(Stone) emitted from DemandController.Plan");
        Check(clayNeed != null && clayNeed.Urgency > 0 && clayNeed.Urgency <= 1,
            "MaterialSearch(Clay) emitted from DemandController.Plan");
        Check(woodNeed != null && woodNeed.Urgency > 0 && woodNeed.Urgency <= 1,
            "MaterialSearch(Wood) emitted from DemandController.Plan");
        Check(stoneNeed.TargetHintTile == Math.Min(stoneHintNearA, stoneHintNearB),
            "MaterialSearch TargetHintTile picks nearest discovered distant site with deterministic smallest-Tile tie-break");

        // Verify SettlementObservation also emits Stone, Clay, Wood MaterialSearch and deterministic sort
        var builder = new AgentObservationBuilder();
        var obs = builder.Build(w, 0);
        var campObs = obs.Settlements.Single(c => c.Id == c0.Id);
        Check(campObs.InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Material == MaterialId.Stone)
            && campObs.InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Material == MaterialId.Clay)
            && campObs.InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Material == MaterialId.Wood),
            "SettlementObservation emits MaterialSearch for Stone, Clay, and Wood");

        // Verify BuildForValidation keeps InformationNeeds empty
        var valObs = builder.BuildForValidation(w, 0, new PlanningIndex(w));
        Check(valObs.Settlements.Single(c => c.Id == c0.Id).InformationNeeds.Length == 0,
            "BuildForValidation leaves InformationNeeds empty");

        // Abundant local Stone/Clay/Wood should NOT emit MaterialSearch
        var wRich = SmallFixture(true);
        wRich.Resources = CreateTestResources(wRich);
        wRich.Resources.Stone[wRich.Camps[0].Tile] = 500;
        wRich.Resources.Clay[wRich.Camps[0].Tile] = 500;
        wRich.Resources.Wood[wRich.Camps[0].Tile] = 500;
        wRich.Societies[0].NeolithicTechnologies.Add(NeolithicTech.Pottery);
        wRich.Societies[0].NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
        DemandController.Plan(wRich, wRich.Camps[0], EconomicIntent.From(wRich.Camps[0]), out _, out var richAlloc);
        Check(!richAlloc.InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch),
            "abundant local Stone/Clay/Wood emits zero MaterialSearch needs");

        // 2. PastureSearch: managed herd over sustainable forage / poor nutrition, suppressed once better pasture known
        var wPasture = SmallFixture(true);
        var cp = wPasture.Camps[0];
        var sp = wPasture.Societies[0];
        sp.Technologies[(int)Technology.AnimalHusbandry] = true;
        cp.Technologies[(int)Technology.AnimalHusbandry] = true;
        var herd = new Herd
        {
            Id = wPasture.NextId++,
            Tile = cp.Tile,
            Animals = 220,
            Capacity = 250,
            DomesticCamp = cp.Id,
            OwnerSociety = sp.Id,
            Species = wPasture.Config.Species[0].Id,
            NutritionInitialized = true,
            LastFoodNutrition = 0.72,
            LastWaterNutrition = 1.0
        };
        wPasture.Herds.Add(herd);
        DemandController.Plan(wPasture, cp, EconomicIntent.From(cp), out _, out var pastureAlloc);
        var pastureNeedPlan = pastureAlloc.InformationNeeds.FirstOrDefault(n => n.Kind == InformationNeedKind.PastureSearch);
        var pastureObs = builder.Build(wPasture, 0).Settlements.Single(c => c.Id == cp.Id);
        var pastureNeedObs = pastureObs.InformationNeeds.FirstOrDefault(n => n.Kind == InformationNeedKind.PastureSearch);
        Check(pastureNeedPlan != null && pastureNeedPlan.Urgency > 0 && pastureNeedPlan.Urgency <= 1,
            "PastureSearch emitted in DemandController.Plan when managed herd exceeds sustainable home forage / nutrition < 0.95");
        Check(pastureNeedObs != null && pastureNeedObs.Urgency > 0,
            "PastureSearch emitted in SettlementObservation");

        // Add a better surveyed pasture within range -> suppresses PastureSearch
        sp.SurveyMemory.Add(new TileSurveySnapshot
        {
            Tile = wPasture.Map.At(7, 4), // dist 3 <= pastureRange(4)
            SurveyedDays = wPasture.Days,
            FreshwaterSource = FreshwaterSource.River,
            FreshwaterBand = 3,
            PastureForageBand = 4,
            SiteSupportBand = 3,
            HasObservedClaim = false
        });
        DemandController.Plan(wPasture, cp, EconomicIntent.From(cp), out _, out var pastureSolvedAlloc);
        Check(!pastureSolvedAlloc.InformationNeeds.Any(n => n.Kind == InformationNeedKind.PastureSearch),
            "PastureSearch clears once a better unclaimed pasture is known in SurveyMemory");

        // 3. WaterSearch: drinking, herd water, sanitation, and irrigation water deficits
        var wWater = SmallFixture(true);
        var cw = wWater.Camps[0];
        var sw = wWater.Societies[0];
        int waterHint = wWater.Map.At(6, 4);
        sw.SurveyMemory.Add(new TileSurveySnapshot
        {
            Tile = waterHint,
            SurveyedDays = wWater.Days,
            FreshwaterSource = FreshwaterSource.River,
            FreshwaterBand = 4,
            PastureForageBand = 2,
            SiteSupportBand = 3
        });

        // 3a. Drinking water below target
        cw.WaterNeedsMetRatio = 0.65;
        var drinkNeeds = ExpeditionEconomy.ComputeInformationNeeds(wWater, cw, null, null);
        var drinkNeed = drinkNeeds.FirstOrDefault(n => n.Kind == InformationNeedKind.WaterSearch);
        Check(drinkNeed != null && drinkNeed.Urgency >= 0.40 && drinkNeed.TargetHintTile == waterHint,
            "WaterSearch emits for drinking water deficit with surveyed freshwater hint");

        // 3b. Herd water below target
        cw.WaterNeedsMetRatio = 1.0;
        var thirstyHerd = new Herd
        {
            Id = wWater.NextId++,
            Tile = cw.Tile,
            Animals = 20,
            Capacity = 50,
            DomesticCamp = cw.Id,
            OwnerSociety = sw.Id,
            Species = wWater.Config.Species[0].Id,
            NutritionInitialized = true,
            LastFoodNutrition = 1.0,
            LastWaterNutrition = 0.60
        };
        wWater.Herds.Add(thirstyHerd);
        var herdWaterNeed = ExpeditionEconomy.ComputeInformationNeeds(wWater, cw, null, null)
            .FirstOrDefault(n => n.Kind == InformationNeedKind.WaterSearch);
        Check(herdWaterNeed != null && herdWaterNeed.Reason.Contains("herd"),
            "WaterSearch emits for managed herd water deficit");
        thirstyHerd.LastWaterNutrition = 1.0;

        // 3c. Sanitation water below target
        wWater.Config.Civic = new CivicGovernanceSettings { Enabled = true, SanitationEnabled = true };
        cw.SanitationCapital = 5.0;
        cw.SanitationWaterRatio = 0.55;
        var sanWaterNeed = ExpeditionEconomy.ComputeInformationNeeds(wWater, cw, null, null)
            .FirstOrDefault(n => n.Kind == InformationNeedKind.WaterSearch);
        Check(sanWaterNeed != null && sanWaterNeed.Reason.Contains("Sanitation"),
            "WaterSearch emits for civic sanitation water deficit");
        cw.SanitationWaterRatio = 1.0;
        cw.SanitationCapital = 0;

        // 3d. Irrigation water below target
        wWater.Config.Agriculture = new AgriculturalTechnologySettings { IrrigationEnabled = true };
        wWater.IrrigatedFields = new List<IrrigatedField>
        {
            new IrrigatedField
            {
                Tile = cw.Tile,
                Operator = cw.Id,
                Area = 1.0,
                LastUpdatedDays = 100,
                WaterService = 0.50
            }
        };
        var irrWaterNeed = ExpeditionEconomy.ComputeInformationNeeds(wWater, cw, null, null)
            .FirstOrDefault(n => n.Kind == InformationNeedKind.WaterSearch);
        Check(irrWaterNeed != null && irrWaterNeed.Reason.Contains("Irrigation"),
            "WaterSearch emits for irrigation water deficit");

        // 4. SettlementSiteSearch: crowding & distress push with no cached FissionDestination; clears when cached
        var wSite = SmallFixture(true);
        var cs = wSite.Camps[0];
        cs.Population = 180;
        cs.FissionDestination = null;
        cs.CrowdingMortalityRate = 0.01;
        var siteNeedCrowd = ExpeditionEconomy.ComputeInformationNeeds(wSite, cs, null, null)
            .FirstOrDefault(n => n.Kind == InformationNeedKind.SettlementSiteSearch);
        Check(siteNeedCrowd != null && siteNeedCrowd.Urgency > 0.25 && siteNeedCrowd.Urgency <= 1.0,
            "SettlementSiteSearch emits under crowding push when FissionDestination is null");

        cs.CrowdingMortalityRate = 0;
        cs.Population = 60;
        cs.FoodNeedsMetRatio = 0.60;
        var siteNeedDistress = ExpeditionEconomy.ComputeInformationNeeds(wSite, cs, null, null)
            .FirstOrDefault(n => n.Kind == InformationNeedKind.SettlementSiteSearch);
        Check(siteNeedDistress != null && siteNeedDistress.Urgency > 0.25,
            "SettlementSiteSearch emits under distress push when FissionDestination is null");

        cs.FissionDestination = new FissionTarget { Tile = wSite.Map.At(10, 4), Turn = 0 };
        Check(!ExpeditionEconomy.ComputeInformationNeeds(wSite, cs, null, null).Any(n => n.Kind == InformationNeedKind.SettlementSiteSearch),
            "SettlementSiteSearch does not emit when a cached FissionDestination exists");

        // 5. ContactRouteSearch: zero known partners AND high civic partner concentration
        var wContact = SmallFixture(true);
        var cc = wContact.Camps[0];
        var sc = wContact.Societies[0];
        sc.Memory.Contacts.Clear();
        var noPartnerNeed = ExpeditionEconomy.ComputeInformationNeeds(wContact, cc, null, null)
            .FirstOrDefault(n => n.Kind == InformationNeedKind.ContactRouteSearch);
        Check(noPartnerNeed != null && noPartnerNeed.Urgency > 0 && noPartnerNeed.Urgency <= 1.0,
            "ContactRouteSearch emits for Neolithic settlement with zero known partners");

        sc.Memory.Contacts.Add(new SettlementContact { Camp = wContact.Camps[1].Id, Owner = 1, Tile = wContact.Camps[1].Tile, Moved = false });
        Check(!ExpeditionEconomy.ComputeInformationNeeds(wContact, cc, null, null).Any(n => n.Kind == InformationNeedKind.ContactRouteSearch),
            "ContactRouteSearch clears once an active foreign partner is known without civic concentration");

        wContact.Config.Civic = new CivicGovernanceSettings { Enabled = true };
        cc.CivicSocialMemory = new CivicSocialMemory
        {
            Partners = new List<CivicTradePartner> { new CivicTradePartner { Camp = wContact.Camps[1].Id, AnnualVolume = 100.0 } }
        };
        var concNeed = ExpeditionEconomy.ComputeInformationNeeds(wContact, cc, null, null)
            .FirstOrDefault(n => n.Kind == InformationNeedKind.ContactRouteSearch);
        Check(concNeed != null && concNeed.Reason.Contains("concentration"),
            "ContactRouteSearch emits under high civic partner concentration");

        // 6. Deterministic sort order & detached mutation purity & disabled parity
        var wSort = SmallFixture(true);
        wSort.Resources = CreateTestResources(wSort);
        var cSort = wSort.Camps[0];
        wSort.Societies[0].NeolithicTechnologies.Add(NeolithicTech.Pottery);
        wSort.Societies[0].NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
        wSort.Societies[0].NeolithicTechnologies.Add(NeolithicTech.Carpentry);
        cSort.WaterNeedsMetRatio = 0.50;
        cSort.Population = 160;
        cSort.CrowdingMortalityRate = 0.01;
        string fpSortBefore = SaveCodec.Fingerprint(wSort);
        var sortObs = builder.Build(wSort, 0);
        var sortedNeeds = sortObs.Settlements.Single(c => c.Id == cSort.Id).InformationNeeds;
        Check(sortedNeeds.Length >= 4, "combined shortfall fixture emits multiple ranked InformationNeeds");
        for (int i = 1; i < sortedNeeds.Length; i++)
        {
            var prev = sortedNeeds[i - 1];
            var cur = sortedNeeds[i];
            Check(prev.Urgency > cur.Urgency
                || (prev.Urgency == cur.Urgency && (int)prev.Kind < (int)cur.Kind)
                || (prev.Urgency == cur.Urgency && prev.Kind == cur.Kind && (int)prev.Material <= (int)cur.Material),
                "InformationNeeds deterministically sorted by Urgency desc, Kind asc, Material asc");
            Check(cur.Urgency >= 0 && cur.Urgency <= 1 && !double.IsNaN(cur.Urgency) && !double.IsInfinity(cur.Urgency),
                "InformationNeed urgency is finite and clamped in [0, 1]");
        }
        sortedNeeds[0].Urgency = -999;
        sortedNeeds[0].Reason = "mutated";
        Check(SaveCodec.Fingerprint(wSort) == fpSortBefore,
            "mutating returned InformationNeeds never mutates WorldState");

        // Disabled world produces empty InformationNeeds in both DemandControl and Observation
        var wOff = SmallFixture(false);
        wOff.Camps[0].WaterNeedsMetRatio = 0.40;
        DemandController.Plan(wOff, wOff.Camps[0], EconomicIntent.From(wOff.Camps[0]), out _, out var offAlloc);
        var offObs = builder.Build(wOff, 0).Settlements.Single(c => c.Id == wOff.Camps[0].Id);
        Check(offAlloc.InformationNeeds.Length == 0 && offObs.InformationNeeds.Length == 0,
            "disabled Expeditions keeps InformationNeeds empty");
    }

    private static void InformationNeedsZeroOmnisciencePairedHiddenMap()
    {
        var wA = SmallFixture(true);
        wA.Resources = CreateTestResources(wA);
        var c0 = wA.Camps[0];
        var s0 = wA.Societies[0];
        s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
        s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
        s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
        s0.Technologies[(int)Technology.AnimalHusbandry] = true;
        c0.Technologies[(int)Technology.AnimalHusbandry] = true;
        c0.WaterNeedsMetRatio = 0.80;
        c0.Population = 120;
        c0.CrowdingMortalityRate = 0.008;
        wA.Herds.Add(new Herd
        {
            Id = wA.NextId++,
            Tile = c0.Tile,
            Animals = 140,
            Capacity = 200,
            DomesticCamp = c0.Id,
            OwnerSociety = s0.Id,
            Species = wA.Config.Species[0].Id,
            NutritionInitialized = true,
            LastFoodNutrition = 0.75,
            LastWaterNutrition = 0.85
        });

        var wB = SaveCodec.Load(SaveCodec.Save(wA));
        var visible0 = Knowledge.Visible(wA, 0);

        // Heavily mutate unseen tiles in wB: surface deposits, deposit bodies, elevation, food/freshwater, wild herds, foreign camps & claims
        var unseenTiles = Enumerable.Range(0, wB.Tiles.Length).Where(t => !visible0.Contains(t)).ToArray();
        Check(unseenTiles.Length > 50, "paired hidden-map fixture has plenty of unseen tiles");
        int hiddenRich1 = unseenTiles[10];
        int hiddenRich2 = unseenTiles[25];
        int hiddenClaimTile = unseenTiles[40];
        foreach (int t in unseenTiles)
        {
            wB.Tiles[t].Elevation = 0.92f;
            wB.Tiles[t].ElevationLevel = 8;
            wB.Tiles[t].Food = 10;
            wB.Tiles[t].PotentialFood = 500;
            wB.Tiles[t].Freshwater = 0;
            for (int si = 0; si < 4; si++)
            {
                wB.Tiles[t].Seasons[si].MaxFood = 10;
                wB.Tiles[t].Seasons[si].MaxPotentialFood = 500;
                wB.Tiles[t].Seasons[si].AccessibleFreshwater = 0;
            }
            wB.Resources.Stone[t] = 400;
            wB.Resources.Clay[t] = 400;
            wB.Resources.Wood[t] = 400;
        }
        wB.Resources.Bodies = new[]
        {
            MakeValidBody(5001, hiddenRich1, MaterialId.Stone, 300, BurialDepth.Surface, 10000, secondMat: MaterialId.Copper, secondAccessibleQty: 200),
            MakeValidBody(5002, hiddenRich2, MaterialId.Clay, 400, BurialDepth.Shallow, 9000)
        };
        wB.MaterialIndex = null;
        wB.Herds.Add(new Herd { Id = wB.NextId++, Tile = hiddenRich1, Animals = 90, Capacity = 120, DomesticCamp = -1, OwnerSociety = -1, Species = wB.Config.Species[0].Id });
        if (wB.SubsistenceClaims == null) wB.SubsistenceClaims = new List<SubsistenceClaim>();
        wB.SubsistenceClaims.Add(new SubsistenceClaim { Camp = wB.Camps[1].Id, Tile = hiddenClaimTile, Resource = SubsistenceResource.Pasture, Percent = 100, Days = 0 });
        wB.Camps[1].Population = 250;
        wB.Camps[1].PlantFood = 9999;
        wB.Societies[1].SurveyMemory.Add(new TileSurveySnapshot { Tile = hiddenRich2, SurveyedDays = 0, FreshwaterSource = FreshwaterSource.River, FreshwaterBand = 4, PastureForageBand = 4, SiteSupportBand = 4 });
        wB.MaterialKnowledge.Add(new MaterialKnowledge { Society = wB.Societies[1].Id, Tile = hiddenRich1, Source = "body:5001:1", Material = MaterialId.Stone, ObservedBand = 4 });

        var builder = new AgentObservationBuilder();
        var obsA = builder.Build(wA, 0);
        var obsB = builder.Build(wB, 0);
        string jsonA = ObservationContract.Serialize(obsA, wA.Camps[0].Mandate);
        string jsonB = ObservationContract.Serialize(obsB, wB.Camps[0].Mandate);
        Check(string.Equals(jsonA, jsonB, StringComparison.Ordinal),
            "paired-hidden-map mutation produces byte-identical serialized Schema 32 observations");

        DemandController.Plan(wA, wA.Camps[0], EconomicIntent.From(wA.Camps[0]), out _, out var allocA);
        DemandController.Plan(wB, wB.Camps[0], EconomicIntent.From(wB.Camps[0]), out _, out var allocB);
        Check(allocA.InformationNeeds.Length == allocB.InformationNeeds.Length && allocA.InformationNeeds.Length >= 3,
            "paired-hidden-map mutation produces identical InformationNeeds count in DemandControl.Plan");
        for (int i = 0; i < allocA.InformationNeeds.Length; i++)
        {
            var na = allocA.InformationNeeds[i];
            var nb = allocB.InformationNeeds[i];
            Check(na.Kind == nb.Kind && na.Material == nb.Material
                && na.Urgency == nb.Urgency && na.Severity == nb.Severity
                && na.Reason == nb.Reason && na.TargetHintTile == nb.TargetHintTile,
                "paired-hidden-map InformationNeed[" + i + "] is bit-identical");
        }
    }

    private static void SpatialHunterProspectingAndGuards()
    {
        // 1. Active OrderKind.Prospect (with move) surveys radius 1 traversable tiles, skipping peaks & deep water
        var w = SmallFixture(true);
        w.Resources = CreateTestResources(w);
        var c0 = w.Camps[0];
        var s0 = w.Societies[0];
        int dest = w.Map.At(7, 4); // distance 3 from camp (4,4)
        var ring = w.Map.Radius(dest, 1).OrderBy(id => id).ToArray();
        int peakTile = ring.First(t => t != dest);
        int deepWaterTile = ring.First(t => t != dest && t != peakTile);
        int landSurveyTile = ring.First(t => t != dest && t != peakTile && t != deepWaterTile);

        w.Tiles[peakTile].ElevationLevel = 10;
        w.Tiles[peakTile].Elevation = 0.99f;
        w.Tiles[deepWaterTile].WaterBody = WaterKind.Saltwater;
        w.Tiles[deepWaterTile].Environment = EnvironmentKind.Ocean;
        w.Tiles[deepWaterTile].Elevation = 0.1f;
        w.Tiles[deepWaterTile].ElevationLevel = 0;
        w.Tiles[deepWaterTile].FreshwaterSource = FreshwaterSource.None;

        // Place Stone on landSurveyTile AND on peakTile (peak must NOT be surveyed!)
        w.Resources.Stone[landSurveyTile] = 20;
        w.Resources.Stone[peakTile] = 20;

        var hActive = new Hunter
        {
            Id = w.NextId++,
            Player = 0,
            SocietyId = s0.Id,
            SourceCamp = c0.Id,
            Tile = w.Map.At(6, 4), // adjacent to dest, distance 2 from camp
            Population = 6,
            CarriedFood = 200
        };
        // Stationary hunter inside camp radius-1 (distance 1): must NOT passively survey
        var hStayNear = new Hunter
        {
            Id = w.NextId++,
            Player = 0,
            SocietyId = s0.Id,
            SourceCamp = c0.Id,
            Tile = w.Map.At(4, 5),
            Population = 4,
            CarriedFood = 100
        };
        w.Hunters.Add(hActive);
        w.Hunters.Add(hStayNear);

        var orders = new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { new Order(OrderKind.Prospect, hActive.Id, destination: dest) } }
        };
        new TurnResolver().Resolve(w, orders);

        Check(hActive.Tile == dest, "Prospect with Destination moves hunter before prospecting in Close");
        var surveyedSet = new HashSet<int>(s0.SurveyMemory.Select(sn => sn.Tile));
        Check(surveyedSet.Contains(dest) && surveyedSet.Contains(landSurveyTile),
            "active Prospect surveys destination and traversable radius-1 neighbors");
        Check(!surveyedSet.Contains(peakTile) && !surveyedSet.Contains(deepWaterTile),
            "active Prospect skips non-traversable peak (elevation>=10) and deep water tiles");
        Check(!surveyedSet.Contains(hStayNear.Tile),
            "stationary hunter inside camp radius-1 without Prospect does NOT passively survey");
        Check(w.MaterialKnowledge.Any(k => k.Society == s0.Id && k.Tile == landSurveyTile && k.Material == MaterialId.Stone)
            && !w.MaterialKnowledge.Any(k => k.Society == s0.Id && k.Tile == peakTile),
            "active Prospect discovers materials on traversable tiles only, skipping peak");

        // 2. Passive radius-0 survey: moved hunter surveys ONLY h.Tile; distant stationary hunter surveys ONLY h.Tile
        var wPass = SmallFixture(true);
        wPass.Resources = CreateTestResources(wPass);
        var cp = wPass.Camps[0];
        var sp = wPass.Societies[0];
        int moveStart = wPass.Map.At(4, 4);
        int moveEnd = wPass.Map.At(5, 4);   // dist 1 from camp, moved this turn -> passive radius 0 on moveEnd only
        int distantTile = wPass.Map.At(9, 4); // dist 5 from camp, stationary -> passive radius 0 on distantTile only
        int moveEndNeighbor = wPass.Map.At(6, 4);
        int distantNeighbor = wPass.Map.At(10, 4);
        wPass.Resources.Stone[moveEnd] = 15;
        wPass.Resources.Stone[moveEndNeighbor] = 15;
        wPass.Resources.Clay[distantTile] = 15;
        wPass.Resources.Clay[distantNeighbor] = 15;

        var hMover = new Hunter { Id = wPass.NextId++, Player = 0, SocietyId = sp.Id, SourceCamp = cp.Id, Tile = moveStart, Population = 4, CarriedFood = 200 };
        var hDistant = new Hunter { Id = wPass.NextId++, Player = 0, SocietyId = sp.Id, SourceCamp = cp.Id, Tile = distantTile, Population = 4, CarriedFood = 200 };
        wPass.Hunters.Add(hMover);
        wPass.Hunters.Add(hDistant);

        var passOrders = new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { new Order(OrderKind.Move, hMover.Id, destination: moveEnd) } }
        };
        new TurnResolver().Resolve(wPass, passOrders);
        var passTiles = new HashSet<int>(sp.SurveyMemory.Select(sn => sn.Tile));
        Check(passTiles.Contains(moveEnd) && !passTiles.Contains(moveEndNeighbor),
            "moved hunter passively surveys radius-0 tile only, not neighbors");
        Check(passTiles.Contains(distantTile) && !passTiles.Contains(distantNeighbor),
            "stationary hunter outside camp radius-1 passively surveys radius-0 tile only, not neighbors");
        Check(wPass.MaterialKnowledge.Any(k => k.Tile == moveEnd && k.Material == MaterialId.Stone)
            && !wPass.MaterialKnowledge.Any(k => k.Tile == moveEndNeighbor)
            && wPass.MaterialKnowledge.Any(k => k.Tile == distantTile && k.Material == MaterialId.Clay)
            && !wPass.MaterialKnowledge.Any(k => k.Tile == distantNeighbor),
            "passive radius-0 survey discovers materials strictly on hunter tile");

        // 3. Dead & Reintegrated hunters MUST NOT prospect
        var wDeadReint = SmallFixture(true);
        wDeadReint.Resources = CreateTestResources(wDeadReint);
        var cdr = wDeadReint.Camps[0];
        var sdr = wDeadReint.Societies[0];
        int deadTile = wDeadReint.Map.At(9, 6);
        wDeadReint.Resources.Stone[cdr.Tile] = 20;
        wDeadReint.Resources.Stone[deadTile] = 20;
        var hReint = new Hunter { Id = wDeadReint.NextId++, Player = 0, SocietyId = sdr.Id, SourceCamp = cdr.Id, Tile = cdr.Tile, Population = 4, CarriedFood = 100 };
        var hDead = new Hunter { Id = wDeadReint.NextId++, Player = 0, SocietyId = sdr.Id, SourceCamp = cdr.Id, Tile = deadTile, Population = 0, CarriedFood = 0 };
        wDeadReint.Hunters.Add(hReint);
        wDeadReint.Hunters.Add(hDead);
        var drOrders = new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { new Order(OrderKind.Reintegrate, hReint.Id, target: cdr.Id) } }
        };
        new TurnResolver().Resolve(wDeadReint, drOrders);
        Check(wDeadReint.Hunters.Count == 0 && sdr.SurveyMemory.Count == 0 && wDeadReint.MaterialKnowledge.Count == 0,
            "reintegrated and dead hunters do NOT prospect");

        // 4. Mutual exclusion with BOTH Hunt AND Fish
        var wExcl = SmallFixture(true);
        var ce = wExcl.Camps[0];
        var se = wExcl.Societies[0];
        int hunterTile = wExcl.Map.At(6, 4);
        int fishTile = wExcl.Map.At(7, 4);
        wExcl.Tiles[fishTile].WaterBody = WaterKind.Freshwater;
        wExcl.Tiles[fishTile].Environment = EnvironmentKind.Lake;
        wExcl.Tiles[fishTile].Food = 80;
        wExcl.Tiles[fishTile].PotentialFood = 120;
        var hExcl = new Hunter { Id = wExcl.NextId++, Player = 0, SocietyId = se.Id, SourceCamp = ce.Id, Tile = hunterTile, Population = 6, CarriedFood = 200 };
        var wildHerd = new Herd { Id = wExcl.NextId++, Tile = hunterTile, Animals = 40, Capacity = 100, DomesticCamp = -1, OwnerSociety = -1, Species = wExcl.Config.Species[0].Id };
        wExcl.Hunters.Add(hExcl);
        wExcl.Herds.Add(wildHerd);

        // Submitting BOTH Prospect and Fish for the same hunter must be rejected as conflicting orders
        var conflictPrep = TurnPlanner.Prepare(wExcl, new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { new Order(OrderKind.Prospect, hExcl.Id), new Order(OrderKind.Fish, hExcl.Id, target: fishTile) } }
        });
        Check(conflictPrep.Rejections.Any(r => r.Contains("Rejected conflicting orders for " + hExcl.Id))
            && !conflictPrep.Orders.Any(o => o.Entity == hExcl.Id),
            "submitting both Prospect and Fish for the same hunter is rejected as conflicting");

        // Submitting Prospect produces ZERO Hunting AND ZERO Fishing transfers
        var exclRecord = new TurnResolver().Resolve(wExcl, new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { new Order(OrderKind.Prospect, hExcl.Id) } }
        });
        Check(!exclRecord.Transfers.Any(t => t.Entity == hExcl.Id && (t.Kind == "Hunting" || t.Kind == "Fishing")),
            "OrderKind.Prospect prevents both Hunting and Fishing on the same turn");

        // 5. EconomicTransition.Begin scout guard (Societies.cs:178)
        var wGuard = SmallFixture(true);
        var cg = wGuard.Camps[0];
        var sg = wGuard.Societies[0];
        var hScout = new Hunter
        {
            Id = wGuard.NextId++,
            Player = 0,
            SocietyId = sg.Id,
            SourceCamp = cg.Id,
            Tile = wGuard.Map.At(7, 4),
            Population = 4,
            ScoutObjective = ScoutObjective.MaterialSearch,
            ScoutTargetTile = wGuard.Map.At(9, 4)
        };
        var hRegular = new Hunter
        {
            Id = wGuard.NextId++,
            Player = 0,
            SocietyId = sg.Id,
            SourceCamp = cg.Id,
            Tile = wGuard.Map.At(6, 4),
            Population = 4,
            ScoutObjective = ScoutObjective.None
        };
        wGuard.Hunters.Add(hScout);
        wGuard.Hunters.Add(hRegular);
        EconomicTransition.Begin(wGuard, sg);
        Check(!hScout.EconomicTransitionRecall,
            "EconomicTransition.Begin NEVER tags active scouting hunter (ScoutObjective != None) for recall");
        Check(hRegular.EconomicTransitionRecall,
            "EconomicTransition.Begin preserves recall tagging for ordinary non-scouting hunters");
    }

    private static void CopperReadyPermanentMaterialKnowledge()
    {
        var w = SmallFixture(true);
        var res = CreateTestResources(w);
        w.Resources = res;
        var c0 = w.Camps[0];
        var s0 = w.Societies[0];

        int tileCenter = w.Map.At(8, 4);
        var ring = w.Map.Radius(tileCenter, 1).Where(t => t != tileCenter).OrderBy(id => id).ToArray();
        int tileSurface = tileCenter;
        int tileMultiSite = ring[0];
        int tileDeepOnly = ring[1];

        // Surface accessible Stone/Clay/Wood on tileSurface
        res.Stone[tileSurface] = 30;
        res.Clay[tileSurface] = 20;
        res.Wood[tileSurface] = 15;

        // Multi-site DepositBody on tileMultiSite where Sites[0] has Exposure=0 & Burial=Deep
        // and Sites[1] has Exposure=8000 & Burial=Shallow — directly exercising the tileGroup.First() fix!
        var multiSiteBody = new DepositBody
        {
            Id = 7001,
            Profile = GeologicalProfiles.All[0].Id,
            OriginTile = tileMultiSite,
            Quantity = 2000,
            InitialQuantity = 2000,
            Concentration = MineralConcentration.Deposit,
            Shape = DepositShape.Lens,
            Components = new[]
            {
                new DepositComponent
                {
                    Material = MaterialId.Stone,
                    PartsPerTenThousand = 5000,
                    InitialAccessibleQuantity = 250,
                    AccessibleQuantity = 250,
                    InitialDeepQuantity = 1250,
                    DeepQuantity = 1250
                },
                new DepositComponent
                {
                    Material = MaterialId.Copper,
                    PartsPerTenThousand = 5000,
                    InitialAccessibleQuantity = 150,
                    AccessibleQuantity = 150,
                    InitialDeepQuantity = 750,
                    DeepQuantity = 750
                }
            },
            Sites = new[]
            {
                new DepositSite { Tile = tileMultiSite, Share = 5000, Exposure = 0, Burial = BurialDepth.Deep, Setting = MarineSetting.Land },
                new DepositSite { Tile = tileMultiSite, Share = 5000, Exposure = 8000, Burial = BurialDepth.Shallow, Setting = MarineSetting.Land }
            },
            SiteExposureWeightTotal = 5000.0 * 8000.0,
            TransportPath = Array.Empty<int>()
        };

        // Deep-only DepositBody on tileDeepOnly (Burial=Deep, huge DeepQuantity, zero accessible exposure)
        var deepBody = new DepositBody
        {
            Id = 7002,
            Profile = GeologicalProfiles.All[0].Id,
            OriginTile = tileDeepOnly,
            Quantity = 5000,
            InitialQuantity = 5000,
            Concentration = MineralConcentration.Deposit,
            Shape = DepositShape.Lens,
            Components = new[]
            {
                new DepositComponent
                {
                    Material = MaterialId.Stone,
                    PartsPerTenThousand = 10000,
                    InitialAccessibleQuantity = 0,
                    AccessibleQuantity = 0,
                    InitialDeepQuantity = 10000,
                    DeepQuantity = 10000
                }
            },
            Sites = new[]
            {
                new DepositSite { Tile = tileDeepOnly, Share = 10000, Exposure = 10000, Burial = BurialDepth.Deep, Setting = MarineSetting.Land }
            },
            SiteExposureWeightTotal = 10000.0 * 10000.0,
            TransportPath = Array.Empty<int>()
        };
        // Also populate DeepStone / DeepClay on tileDeepOnly while surface Stone/Clay are 0
        res.DeepStone[tileDeepOnly] = 500;
        res.DeepClay[tileDeepOnly] = 500;

        res.Bodies = new[] { multiSiteBody, deepBody };
        w.MaterialIndex = null;

        var h = new Hunter
        {
            Id = w.NextId++,
            Player = 0,
            SocietyId = s0.Id,
            SourceCamp = c0.Id,
            Tile = tileCenter,
            Population = 6,
            CarriedFood = 400
        };
        w.Hunters.Add(h);

        // Turn 1: Prospect BEFORE unlocking CopperWorking
        var resolver = new TurnResolver();
        resolver.Resolve(w, new Dictionary<int, List<Order>> { { 0, new List<Order> { new Order(OrderKind.Prospect, h.Id) } } });
        double turn1Days = w.Days;

        Check(w.MaterialKnowledge.Any(k => k.Society == s0.Id && k.Source == "surface:" + tileSurface + ":1" && k.Material == MaterialId.Stone && k.ObservedBand > 0),
            "surface accessible Stone discovered on prospected tile");
        Check(w.MaterialKnowledge.Any(k => k.Society == s0.Id && k.Source == "surface:" + tileSurface + ":2" && k.Material == MaterialId.Clay && k.ObservedBand > 0),
            "surface accessible Clay discovered on prospected tile");
        Check(w.MaterialKnowledge.Any(k => k.Society == s0.Id && k.Source == "surface:" + tileSurface + ":3" && k.Material == MaterialId.Wood && k.ObservedBand > 0),
            "surface accessible Wood discovered on prospected tile");

        var stoneBodyKnow = w.MaterialKnowledge.FirstOrDefault(k => k.Society == s0.Id && k.Source == "body:7001:1" && k.Tile == tileMultiSite);
        Check(stoneBodyKnow != null && stoneBodyKnow.Material == MaterialId.Stone && stoneBodyKnow.ObservedBand == 3
            && Math.Abs(stoneBodyKnow.DiscoveredDays - turn1Days) < 1e-8 && Math.Abs(stoneBodyKnow.SurveyedDays - turn1Days) < 1e-8,
            "multi-site DepositBody discovers exposed non-deep Site[1] Stone despite unexposed Deep Site[0] (tileGroup.First fix)");

        Check(!w.MaterialKnowledge.Any(k => k.Society == s0.Id && k.Material == MaterialId.Copper),
            "Copper is NOT discovered before CopperWorking technology is unlocked");
        Check(!w.MaterialKnowledge.Any(k => k.Society == s0.Id && k.Tile == tileDeepOnly),
            "BurialDepth.Deep, DeepQuantity, and DeepStone/DeepClay are NEVER exposed by prospecting");

        // Turn 2: Partially deplete Stone body state, unlock CopperWorking, and re-prospect
        w.MaterialSources.Add(new MaterialSourceState { Id = "body:7001:1", Material = MaterialId.Stone, Initial = 250, Remaining = 10, LastDays = turn1Days });
        s0.NeolithicTechnologies.Add("CopperWorking");
        resolver.Resolve(w, new Dictionary<int, List<Order>> { { 0, new List<Order> { new Order(OrderKind.Prospect, h.Id) } } });
        double turn2Days = w.Days;
        Check(turn2Days > turn1Days, "turn 2 advances physical days");

        var copperKnow = w.MaterialKnowledge.FirstOrDefault(k => k.Society == s0.Id && k.Source == "body:7001:10" && k.Tile == tileMultiSite);
        Check(copperKnow != null && copperKnow.Material == MaterialId.Copper && copperKnow.ObservedBand > 0
            && Math.Abs(copperKnow.DiscoveredDays - turn2Days) < 1e-8,
            "exposed non-deep Copper IS discovered once CopperWorking is unlocked");

        var refreshedStone = w.MaterialKnowledge.Single(k => k.Society == s0.Id && k.Source == "body:7001:1" && k.Tile == tileMultiSite);
        Check(Math.Abs(refreshedStone.DiscoveredDays - turn1Days) < 1e-8,
            "revisiting source preserves earliest DiscoveredDays");
        Check(Math.Abs(refreshedStone.SurveyedDays - turn2Days) < 1e-8 && refreshedStone.ObservedBand == 1,
            "revisiting source updates SurveyedDays and refreshes ObservedBand from remaining stock");

        // Verify canonical order & MaterialAccessIndex.KnownBySociety consistency
        var bySoc = MaterialAccessIndex.For(w).KnownBySociety(s0.Id);
        Check(bySoc.Count == w.MaterialKnowledge.Count(k => k.Society == s0.Id),
            "MaterialAccessIndex.KnownBySociety matches WorldState.MaterialKnowledge for society");
        for (int i = 1; i < w.MaterialKnowledge.Count; i++)
        {
            var prev = w.MaterialKnowledge[i - 1];
            var cur = w.MaterialKnowledge[i];
            int cmp = prev.Society.CompareTo(cur.Society);
            if (cmp == 0) cmp = prev.Tile.CompareTo(cur.Tile);
            if (cmp == 0) cmp = string.Compare(prev.Source, cur.Source, StringComparison.Ordinal);
            Check(cmp <= 0, "WorldState.MaterialKnowledge remains in canonical (Society, Tile, Source) order");
        }

        // Verify permanence across fog expiry
        s0.Memory.Explored.Add(tileMultiSite, 1);
        s0.Memory.Explored.Forget(1 + w.Config.ExploredMemoryTurns + 5, w.Config.ExploredMemoryTurns);
        Check(!s0.Memory.Explored.Contains(tileMultiSite), "fog tile expired from Explored");
        resolver.Resolve(w, new Dictionary<int, List<Order>>());
        Check(w.MaterialKnowledge.Any(k => k.Society == s0.Id && k.Source == "body:7001:10")
            && w.MaterialKnowledge.Any(k => k.Society == s0.Id && k.Source == "body:7001:1"),
            "MaterialKnowledge is permanent and never expires on fog timer");
    }

    private static void SurveyMemoryLruExpiryAndFissionInheritance()
    {
        // 1. All TileSurveySnapshot fields populated (including AnnualLandFood-aware SiteSupportBand, wild herd tie-break, observed claim)
        foreach (bool annualLand in new[] { false, true })
        {
            var wSnap = SmallFixture(true);
            wSnap.Config.AnnualLandFoodEnabled = annualLand;
            var cs = wSnap.Camps[0];
            var ss = wSnap.Societies[0];
            int target = wSnap.Map.At(8, 5);
            wSnap.Tiles[target].FreshwaterSource = FreshwaterSource.Lake;
            wSnap.Tiles[target].Freshwater = 95;
            for (int si = 0; si < 4; si++) { wSnap.Tiles[target].Seasons[si].AccessibleFreshwater = 95; wSnap.Tiles[target].Seasons[si].MaxFreshwater = 95; }
            string species0 = wSnap.Config.Species[0].Id;
            string species1 = wSnap.Config.Species[wSnap.Config.Species.Count > 1 ? 1 : 0].Id;
            var smallHerd = new Herd { Id = wSnap.NextId++, Tile = target, Animals = 20, Capacity = 80, DomesticCamp = -1, OwnerSociety = -1, Species = species0 };
            var bigHerd = new Herd { Id = wSnap.NextId++, Tile = target, Animals = 60, Capacity = 100, DomesticCamp = -1, OwnerSociety = -1, Species = species1 };
            wSnap.Herds.Add(smallHerd);
            wSnap.Herds.Add(bigHerd);
            if (wSnap.SubsistenceClaims == null) wSnap.SubsistenceClaims = new List<SubsistenceClaim>();
            wSnap.SubsistenceClaims.Add(new SubsistenceClaim { Camp = wSnap.Camps[1].Id, Tile = target, Resource = SubsistenceResource.Pasture, Percent = 50, Days = 0 });
            // Start hunter 2 hexes away (>1 threat range so wild herds stay put when HerdDestination runs), then move+Prospect onto target
            var h = new Hunter { Id = wSnap.NextId++, Player = 0, SocietyId = ss.Id, SourceCamp = cs.Id, Tile = wSnap.Map.At(6, 5), Population = 4, CarriedFood = 200 };
            wSnap.Hunters.Add(h);

            new TurnResolver().Resolve(wSnap, new Dictionary<int, List<Order>> { { 0, new List<Order> { new Order(OrderKind.Prospect, h.Id, destination: target) } } });
            var snap = ss.SurveyMemory.Single(s => s.Tile == target);
            var herdSnap = ss.SurveyMemory.Single(s => s.Tile == bigHerd.Tile);
            Check(snap.FreshwaterSource == FreshwaterSource.Lake && snap.FreshwaterBand > 0
                && snap.PastureForageBand > 0 && snap.SiteSupportBand > 0
                && snap.HasObservedClaim && Math.Abs(snap.SurveyedDays - wSnap.Days) < 1e-8
                && herdSnap.WildHerdBand > 0 && herdSnap.WildHerdSpecies == species1,
                "TileSurveySnapshot populates all fields cleanly (AnnualLandFood=" + annualLand + ")");
            ExpeditionEconomy.Validate(wSnap);
        }

        // 2. 257-tile hard LRU cap: evicts oldest SurveyedDays, tie-break smallest Tile, keeps Tile ascending order
        var wLru = SmallFixture(true);
        wLru.Config.Expeditions.MaxSurveyEntriesPerSociety = 256;
        wLru.Config.Expeditions.SurveyMemoryYears = 500;
        var cLru = wLru.Camps[0];
        var sLru = wLru.Societies[0];
        int surveyTarget = wLru.Map.At(12, 8); // tile 204
        // Seed 256 distinct tiles excluding surveyTarget; give two tiles (5 and 12) tied oldest SurveyedDays = 100
        int seeded = 0;
        for (int t = 0; t < wLru.Tiles.Length && seeded < 256; t++)
        {
            if (t == surveyTarget) continue;
            double day = (t == 5 || t == 12) ? 100.0 : 500.0 + seeded;
            sLru.SurveyMemory.Add(new TileSurveySnapshot
            {
                Tile = t,
                SurveyedDays = day,
                FreshwaterSource = FreshwaterSource.River,
                FreshwaterBand = 2,
                PastureForageBand = 2,
                SiteSupportBand = 2
            });
            seeded++;
        }
        Check(sLru.SurveyMemory.Count == 256, "seeded exactly 256 survey memory entries");
        var hLru = new Hunter { Id = wLru.NextId++, Player = 0, SocietyId = sLru.Id, SourceCamp = cLru.Id, Tile = surveyTarget, Population = 4, CarriedFood = 200 };
        wLru.Hunters.Add(hLru);
        // Distant stationary hunter passively surveys 1 tile (surveyTarget) -> total 257 -> must evict tile 5 (tied oldest 100, smallest Tile)
        new TurnResolver().Resolve(wLru, new Dictionary<int, List<Order>>());
        Check(sLru.SurveyMemory.Count == 256, "LRU cap enforces MaxSurveyEntriesPerSociety (256)");
        Check(sLru.SurveyMemory.Any(sn => sn.Tile == surveyTarget), "new 257th surveyed tile is retained");
        Check(!sLru.SurveyMemory.Any(sn => sn.Tile == 5) && sLru.SurveyMemory.Any(sn => sn.Tile == 12),
            "LRU evicts oldest SurveyedDays with deterministic smallest-Tile tie-break (tile 5 evicted, tile 12 kept)");
        for (int i = 1; i < sLru.SurveyMemory.Count; i++)
            Check(sLru.SurveyMemory[i - 1].Tile < sLru.SurveyMemory[i].Tile, "SurveyMemory stays sorted by Tile ascending after LRU eviction");

        // 3. Physical-year expiry parity (20-year turns vs 2x10-year turns, plus SmoothCalendar live progression)
        WorldState MakeExpiryWorld(double turnYears)
        {
            var we = SmallFixture(true);
            we.Config.Expeditions.SurveyMemoryYears = 20;
            we.Config.TurnDays = turnYears * we.Config.DaysPerYear;
            we.Societies[0].SurveyMemory.Add(new TileSurveySnapshot
            {
                Tile = we.Map.At(10, 8),
                SurveyedDays = 0,
                FreshwaterSource = FreshwaterSource.River,
                FreshwaterBand = 3,
                PastureForageBand = 3,
                SiteSupportBand = 3
            });
            return we;
        }

        var w20 = MakeExpiryWorld(20);
        var w10 = MakeExpiryWorld(10);
        var res20 = new TurnResolver();
        var res10 = new TurnResolver();

        // Advance 20 physical years: 1x20yr vs 2x10yr -> both at w.Days == 7300 -> snapshot still within 20yr limit
        res20.Resolve(w20, new Dictionary<int, List<Order>>());
        res10.Resolve(w10, new Dictionary<int, List<Order>>());
        res10.Resolve(w10, new Dictionary<int, List<Order>>());
        Check(Math.Abs(w20.Days - w10.Days) < 1e-6 && w20.Societies[0].SurveyMemory.Count == 1 && w10.Societies[0].SurveyMemory.Count == 1,
            "at exact physical SurveyMemoryYears boundary (20 yr), 1x20yr and 2x10yr both retain SurveyMemory");

        // Advance past 20 physical years -> both prune expired snapshot
        res20.Resolve(w20, new Dictionary<int, List<Order>>());
        res10.Resolve(w10, new Dictionary<int, List<Order>>());
        Check(w20.Societies[0].SurveyMemory.Count == 0 && w10.Societies[0].SurveyMemory.Count == 0,
            "beyond physical SurveyMemoryYears (20 yr), both 20-year and 10-year calendars prune SurveyMemory");

        // Also verify SmoothCalendar variable turn duration prunes strictly by physical years
        var wSmooth = SmallFixture(true);
        wSmooth.Config.SmoothCalendar = new SmoothCalendarSettings { Started = true, EpochDays = 0 };
        wSmooth.Config.Expeditions.SurveyMemoryYears = 30;
        SmoothCalendar.CommitNextBoundary(wSmooth);
        wSmooth.Societies[0].SurveyMemory.Add(new TileSurveySnapshot
        {
            Tile = wSmooth.Map.At(10, 8),
            SurveyedDays = 0,
            FreshwaterSource = FreshwaterSource.River,
            FreshwaterBand = 3,
            PastureForageBand = 3,
            SiteSupportBand = 3
        });
        var smoothRes = new TurnResolver();
        smoothRes.Resolve(wSmooth, new Dictionary<int, List<Order>>()); // ~20 yr (< 30 yr) -> retained
        Check(wSmooth.Societies[0].SurveyMemory.Count == 1, "SmoothCalendar retains SurveyMemory below SurveyMemoryYears");
        smoothRes.Resolve(wSmooth, new Dictionary<int, List<Order>>()); // ~40 yr (> 30 yr) -> pruned
        Check(wSmooth.Societies[0].SurveyMemory.Count == 0, "SmoothCalendar prunes SurveyMemory strictly by elapsed physical years");

        // 4. Fission.Found inheritance of extended MaterialKnowledge + detached SurveyMemory
        var wFis = SmallFixture(true);
        wFis.Config.FissionEnabled = true;
        wFis.Config.FissionGainThreshold = wFis.Config.FissionGainDiscourage = wFis.Config.FissionGainEncourage = 0;
        wFis.Config.ImmigrationEnabled = false;
        wFis.Config.DemographicModel = DemographicModel.LegacyQoLNetGrowth;
        for (int i = 0; i < wFis.Tiles.Length; i++)
        {
            wFis.Tiles[i].Food = 1000;
            wFis.Tiles[i].PotentialFood = 8000;
            for (int si = 0; si < 4; si++) { wFis.Tiles[i].Seasons[si].MaxFood = 1000; wFis.Tiles[i].Seasons[si].MaxPotentialFood = 8000; }
        }
        var parentCamp = wFis.Camps[0];
        var parentSoc = wFis.Societies[0];
        parentCamp.Population = 100;
        parentCamp.PlantFood = 12000;
        parentCamp.AnimalFood = 1000;
        parentCamp.FissionPolicy = FissionPolicy.Encourage;
        int knowTile = wFis.Map.At(9, 4);
        foreach (int t in wFis.Map.Radius(parentCamp.Tile, 6)) parentSoc.Memory.Explored.Add(t);
        wFis.MaterialKnowledge.Add(new MaterialKnowledge
        {
            Society = parentSoc.Id,
            Tile = knowTile,
            Source = "body:9001:1",
            Material = MaterialId.Stone,
            DiscoveredDays = 3650,
            SurveyedDays = 7300,
            ObservedBand = 4
        });
        parentSoc.SurveyMemory.Add(new TileSurveySnapshot
        {
            Tile = knowTile,
            SurveyedDays = 7300,
            FreshwaterSource = FreshwaterSource.Oasis,
            FreshwaterBand = 3,
            PastureForageBand = 4,
            WildHerdSpecies = "antelope",
            WildHerdBand = 2,
            SiteSupportBand = 4,
            HasObservedClaim = false
        });
        int socCountBefore = wFis.Societies.Count;
        new TurnResolver().Resolve(wFis, new Dictionary<int, List<Order>>());
        var daughterSoc = wFis.Societies.FirstOrDefault(s => s.ParentSociety == parentSoc.Id);
        Check(wFis.Societies.Count > socCountBefore && daughterSoc != null,
            "fission fixture founded a daughter society");

        var daughterKnow = wFis.MaterialKnowledge.FirstOrDefault(k => k.Society == daughterSoc.Id && k.Source == "body:9001:1" && k.Tile == knowTile);
        Check(daughterKnow != null && daughterKnow.Material == MaterialId.Stone
            && daughterKnow.DiscoveredDays == 3650 && daughterKnow.SurveyedDays == 7300 && daughterKnow.ObservedBand == 4,
            "Fission.Found copies all extended MaterialKnowledge fields (Material, DiscoveredDays, SurveyedDays, ObservedBand) to daughter");

        var daughterSnap = daughterSoc.SurveyMemory.FirstOrDefault(s => s.Tile == knowTile);
        Check(daughterSnap != null && daughterSnap.FreshwaterSource == FreshwaterSource.Oasis
            && daughterSnap.PastureForageBand == 4 && daughterSnap.WildHerdSpecies == "antelope",
            "Fission.Found copies SurveyMemory snapshots to daughter society");

        // Verify SurveyMemory copy is detached
        parentSoc.SurveyMemory.Single(s => s.Tile == knowTile).FreshwaterBand = 0;
        daughterSnap.PastureForageBand = 1;
        Check(daughterSoc.SurveyMemory.Single(s => s.Tile == knowTile).FreshwaterBand == 3
            && parentSoc.SurveyMemory.Single(s => s.Tile == knowTile).PastureForageBand == 4,
            "Fission.Found daughter SurveyMemory is a detached deep copy");
    }

    private static void PotteryCarryEnduranceAndDepreciatePots()
    {
        // 1. Disabled vs Enabled carry capacity and real-food provisioning
        var wOff = SmallFixture(false);
        var wOn = SmallFixture(true);
        foreach (var w in new[] { wOff, wOn })
        {
            var c = w.Camps[0];
            var s = w.Societies[0];
            s.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            c.Inventory.Pots = 20; // Pop=40, PotsPerResident=0.10 -> target=4 -> full coverage 1.0
            c.PlantFood = 10000;
            c.AnimalFood = 0;
            c.AquaticFood = 0;
            w.Hunters.Add(new Hunter { Id = w.NextId++, Player = 0, SocietyId = s.Id, SourceCamp = c.Id, Tile = c.Tile, Population = 6, CarriedFood = 0 });
        }
        double capOff = Supply.Capacity(wOff, wOff.Hunters[0]);
        double capOn = Supply.Capacity(wOn, wOn.Hunters[0]);
        Check(Math.Abs(ExpeditionEconomy.EnduranceMultiplier(wOff, wOff.Camps[0]) - 1.0) < 1e-12,
            "EnduranceMultiplier is 1.0 when Expeditions disabled");
        Check(Math.Abs(ExpeditionEconomy.EnduranceMultiplier(wOn, wOn.Camps[0]) - 1.5) < 1e-12,
            "EnduranceMultiplier is 1.5 at full Pottery coverage with default PotteryCarryBonus=0.50");
        Check(Math.Abs(capOn - capOff * 1.5) < 1e-8,
            "Supply.Capacity scales by EnduranceMultiplier when Expeditions enabled");

        double campFoodBeforeOff = wOff.Camps[0].Food;
        double campFoodBeforeOn = wOn.Camps[0].Food;
        var recOff = new TurnRecord();
        var recOn = new TurnRecord();
        int stepOut = wOn.Map.At(5, 4);
        Supply.ProvisionDepartures(wOff, new List<Order> { new Order(OrderKind.Move, wOff.Hunters[0].Id, destination: stepOut) }, recOff);
        Supply.ProvisionDepartures(wOn, new List<Order> { new Order(OrderKind.Move, wOn.Hunters[0].Id, destination: stepOut) }, recOn);

        Check(wOn.Hunters[0].CarriedFood > wOff.Hunters[0].CarriedFood * 1.45,
            "enabled Pottery carry bonus increases hunter provisioned food");
        Check(Math.Abs((campFoodBeforeOn - wOn.Camps[0].Food) - wOn.Hunters[0].CarriedFood) < 1e-8
            && Math.Abs((campFoodBeforeOff - wOff.Camps[0].Food) - wOff.Hunters[0].CarriedFood) < 1e-8,
            "ProvisionDepartures strictly conserves real camp food (no phantom food created)");

        // Camp at or below reserve must load zero food (no phantom food)
        var wDry = SmallFixture(true);
        wDry.Societies[0].NeolithicTechnologies.Add(NeolithicTech.Pottery);
        wDry.Camps[0].Inventory.Pots = 20;
        wDry.Camps[0].PlantFood = 1;
        wDry.Camps[0].AnimalFood = 0;
        wDry.Camps[0].AquaticFood = 0;
        var hDry = new Hunter { Id = wDry.NextId++, Player = 0, SocietyId = wDry.Societies[0].Id, SourceCamp = wDry.Camps[0].Id, Tile = wDry.Camps[0].Tile, Population = 6, CarriedFood = 0 };
        wDry.Hunters.Add(hDry);
        Supply.ProvisionDepartures(wDry, new List<Order> { new Order(OrderKind.Move, hDry.Id, destination: wDry.Map.At(5, 4)) }, new TurnRecord());
        Check(hDry.CarriedFood == 0 && Math.Abs(wDry.Camps[0].Food - 1) < 1e-9,
            "camp below CampProvisionReserveTurns loads zero food even with full Pottery coverage");

        // 2. Hazard 2: Mid-turn DepreciatePots (home camp Pots -> ~0) must survive TurnResolver.Invariants
        // under BOTH LegacyQoLNetGrowth AND PhysicalMortalityV1!
        foreach (var model in new[] { DemographicModel.LegacyQoLNetGrowth, DemographicModel.PhysicalMortalityV1 })
        {
            var wDep = SmallFixture(true);
            wDep.Config.DemographicModel = model;
            wDep.Config.SupplyRange = 1;
            wDep.Config.Neolithic.PotDecayPerReferenceTurn = 0.999999; // Severe decay so Pots drop to ~0 mid-turn
            var cDep = wDep.Camps[0];
            var sDep = wDep.Societies[0];
            sDep.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            cDep.Inventory.Pots = 10.0; // Full pottery coverage at turn open -> 1.5x hunter load
            cDep.PlantFood = 20000;
            cDep.AnimalFood = 5000;
            cDep.AquaticFood = 2000;
            int outOfSupply = wDep.Map.At(6, 4); // distance 2 > SupplyRange(1), within HunterMovement(2)
            var hDep = new Hunter
            {
                Id = wDep.NextId++,
                Player = 0,
                SocietyId = sDep.Id,
                SourceCamp = cDep.Id,
                Tile = cDep.Tile,
                Population = 6,
                CarriedFood = 0
            };
            wDep.Hunters.Add(hDep);
            double baseCapBefore = hDep.Population * Math.Max(wDep.Config.CarryingCapacityPerHunter,
                wDep.Config.Consumption * wDep.Config.GenerationIntervals * wDep.Config.HunterCarryGenerations);
            var depOrders = new Dictionary<int, List<Order>>
            {
                { 0, new List<Order> { new Order(OrderKind.Move, hDep.Id, destination: outOfSupply) } }
            };
            var depRec = new TurnResolver().Resolve(wDep, depOrders);
            Check(depRec != null && cDep.Inventory.Pots < 1e-3,
                "DepreciatePots decayed home camp Pots to ~0 mid-turn (" + model + ")");
            Check(hDep.Tile == outOfSupply && hDep.CarriedFood > 0 && hDep.CarriedFood <= Supply.CommittedCapacity(wDep, hDep) + 1e-8,
                "detached hunter survives DepreciatePots without tripping Invariants (" + model + ")");
            // Also verify explicit Pots = 0 passes TurnResolver.Invariants directly
            cDep.Inventory.Pots = 0;
            TurnResolver.Invariants(wDep);
            Check(depRec.Logistics.Any(l => l.Hunter == hDep.Id && l.ProvisionsLoaded > baseCapBefore),
                "detached hunter loaded >1.0x base capacity via Pottery bonus before home Pots decayed (" + model + ")");
        }
    }

    private static void PotteryCarrySmoothCalendarShrinkingTurns()
    {
        WorldState BuildSmoothWorld(bool enableExpeditions, DemographicModel model, SmoothCalendarCurve curve,
            double neolithicStartYear, double startDays, int campPop, double pots, int hunterPop,
            double potDecay, bool addHerds)
        {
            var w = SmallFixture(enableExpeditions);
            w.Config.DemographicModel = model;
            w.Config.SupplyRange = 1;
            if (potDecay > 0) w.Config.Neolithic.PotDecayPerReferenceTurn = potDecay;
            w.Days = startDays;
            for (int i = 0; i < w.Tiles.Length; i++)
            {
                var t = w.Tiles[i];
                t.Food = 200;
                t.PotentialFood = 400;
                t.Freshwater = 120;
                t.LastEcologyUpdateDays = startDays;
                for (int si = 0; si < 4; si++)
                {
                    t.Seasons[si].MaxFood = 200;
                    t.Seasons[si].MaxPotentialFood = 400;
                    t.Seasons[si].AccessibleFreshwater = 120;
                    t.Seasons[si].MaxFreshwater = 120;
                }
            }
            w.Config.SmoothCalendar = new SmoothCalendarSettings
            {
                Curve = curve,
                NeolithicStartYear = neolithicStartYear,
                Started = true,
                EpochDays = 0
            };
            SmoothCalendar.CommitNextBoundary(w);

            var c = w.Camps[0];
            var s = w.Societies[0];
            s.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            c.Population = campPop;
            c.Inventory.Pots = pots;
            c.PlantFood = 500000;
            c.AnimalFood = 100000;
            c.AquaticFood = 50000;

            w.Hunters.Add(new Hunter
            {
                Id = w.NextId++,
                Player = 0,
                SocietyId = s.Id,
                SourceCamp = c.Id,
                Tile = c.Tile,
                Population = hunterPop,
                CarriedFood = 0
            });

            if (addHerds)
            {
                foreach (int tx in new[] { 6, 7, 8 })
                {
                    w.Herds.Add(new Herd
                    {
                        Id = w.NextId++,
                        Tile = w.Map.At(tx, 4),
                        Animals = 80,
                        Capacity = 120,
                        DomesticCamp = -1,
                        OwnerSociety = -1,
                        Species = w.Config.Species[0].Id
                    });
                }
            }
            return w;
        }

        void RunShrinkingSequence(string label, bool enableExpeditions, DemographicModel model,
            SmoothCalendarCurve curve, double neolithicStartYear, double startDays,
            int campPop, double pots, int hunterPop, double potDecay, bool addHerds,
            bool expectShrinkClampOnTurn1)
        {
            var w = BuildSmoothWorld(enableExpeditions, model, curve, neolithicStartYear, startDays,
                campPop, pots, hunterPop, potDecay, addHerds);
            var resolver = new TurnResolver();
            int[] route = new[] { w.Map.At(6, 4), w.Map.At(7, 4), w.Map.At(8, 4) };
            double prevDuration = double.PositiveInfinity;

            for (int turn = 0; turn < route.Length; turn++)
            {
                double turnDuration = w.Config.TurnDays;
                if (turn > 0)
                    Check(turnDuration < prevDuration - 1e-6,
                        label + " Turn " + turn + " shrinks TurnDays (" + turnDuration + " < " + prevDuration + ")");
                prevDuration = turnDuration;

                var h = w.Hunters[0];
                var orders = new Dictionary<int, List<Order>>
                {
                    { 0, new List<Order> { new Order(OrderKind.Move, h.Id, destination: route[turn]) } }
                };
                var rec = resolver.Resolve(w, orders);
                Check(rec != null && Math.Abs(rec.Duration - turnDuration) < 1e-6,
                    label + " Turn " + turn + " resolved cleanly with expected duration");

                // SaveCodec round-trip + Invariants at the post-CommitNextBoundary boundary (D_{T+1} < D_T)
                var reloaded = SaveCodec.Load(SaveCodec.Save(w));
                TurnResolver.Invariants(reloaded);
                Check(SaveCodec.Fingerprint(reloaded) == SaveCodec.Fingerprint(w),
                    label + " Turn " + turn + " SaveCodec round-trip preserves Fingerprint under shrinking SmoothCalendar");

                var hAfter = reloaded.Hunters[0];
                Check(hAfter.Population > 0 && hAfter.Tile == route[turn] && !Supply.Connected(reloaded, hAfter),
                    label + " Turn " + turn + " hunter remains alive and out of supply");
                Check(hAfter.CarriedFood >= 0 && hAfter.CarriedFood <= Supply.CommittedCapacity(reloaded, hAfter) + 1e-8,
                    label + " Turn " + turn + " carried food satisfies post-boundary CommittedCapacity");

                if (turn == 0 && expectShrinkClampOnTurn1)
                {
                    // After Turn 0 commits, w.Config.TurnDays is already D_1 < D_0.
                    // Verifying CarriedFood > MaxCapacity(D_1) proves Turn 1 genuinely exercises the shrink-clamp path!
                    Check(hAfter.CarriedFood > Supply.MaxCapacity(reloaded, hAfter) + 1e-6,
                        label + " Turn 0 end CarriedFood exceeds Turn 1 MaxCapacity (genuinely triggers shrinking clamp on Turn 1)");
                }
                if (turn == 1 && expectShrinkClampOnTurn1 && enableExpeditions)
                {
                    var log = rec.Logistics.FirstOrDefault(l => l.Hunter == h.Id);
                    Check(log != null && log.InventoryLoss > 0,
                        label + " Turn 1 cleanly records shrinking-turn carry overflow to InventoryLoss");
                }
                w = reloaded;
            }
        }

        // 1. LegacyQoLNetGrowth + HistoricalExponential steep shrink (D_0 > D_1 > D_2) with & without severe DepreciatePots + null control
        RunShrinkingSequence("Legacy+HistExp+ExpON", true, DemographicModel.LegacyQoLNetGrowth,
            SmoothCalendarCurve.HistoricalExponential, 1000, 750 * 365, 40, 20, 6, 0, false, true);
        RunShrinkingSequence("Legacy+HistExp+DeprecPots+ExpON", true, DemographicModel.LegacyQoLNetGrowth,
            SmoothCalendarCurve.HistoricalExponential, 1000, 750 * 365, 40, 20, 6, 0.999999, false, true);
        RunShrinkingSequence("Legacy+HistExp+ExpOFF", false, DemographicModel.LegacyQoLNetGrowth,
            SmoothCalendarCurve.HistoricalExponential, 1000, 750 * 365, 40, 20, 6, 0, false, true);

        // 2a. PhysicalMortalityV1 + HistoricalExponential steep shrink (D_0 > D_1 > D_2), zero demographic overrides + null control
        RunShrinkingSequence("Physical+HistExp+ExpON", true, DemographicModel.PhysicalMortalityV1,
            SmoothCalendarCurve.HistoricalExponential, 1300, 450 * 365, 1500, 500, 12, 0, true, true);
        RunShrinkingSequence("Physical+HistExp+ExpOFF", false, DemographicModel.PhysicalMortalityV1,
            SmoothCalendarCurve.HistoricalExponential, 1300, 450 * 365, 1500, 500, 12, 0, true, true);

        // 2b. PhysicalMortalityV1 + DEFAULT EarlyExponential (-5000, D_0=7300 -> D_1=7216.15 -> D_2=7134.21), zero demographic overrides + null control
        RunShrinkingSequence("Physical+DefaultEarlyExp+ExpON", true, DemographicModel.PhysicalMortalityV1,
            SmoothCalendarCurve.EarlyExponential, -5000, 0, 1500, 500, 10, 0, true, true);
        RunShrinkingSequence("Physical+DefaultEarlyExp+ExpOFF", false, DemographicModel.PhysicalMortalityV1,
            SmoothCalendarCurve.EarlyExponential, -5000, 0, 1500, 500, 10, 0, true, true);

        // 3. Expanding turn (D_T > D_{T-1}: 3650 -> 7300 days) sanity check under both Legacy and Physical + null control
        foreach (var model in new[] { DemographicModel.LegacyQoLNetGrowth, DemographicModel.PhysicalMortalityV1 })
        {
            foreach (bool expOn in new[] { false, true })
            {
                var wExp = SmallFixture(expOn);
                wExp.Config.DemographicModel = model;
                wExp.Config.SupplyRange = 1;
                wExp.Config.TurnDays = 3650; // 10 yr Turn 0
                for (int i = 0; i < wExp.Tiles.Length; i++)
                {
                    wExp.Tiles[i].Food = 200;
                    wExp.Tiles[i].PotentialFood = 400;
                    for (int si = 0; si < 4; si++) { wExp.Tiles[i].Seasons[si].MaxFood = 200; wExp.Tiles[i].Seasons[si].MaxPotentialFood = 400; }
                }
                var ce = wExp.Camps[0];
                wExp.Societies[0].NeolithicTechnologies.Add(NeolithicTech.Pottery);
                ce.Population = model == DemographicModel.PhysicalMortalityV1 ? 1500 : 40;
                ce.Inventory.Pots = 500;
                ce.PlantFood = 500000;
                var he = new Hunter { Id = wExp.NextId++, Player = 0, SocietyId = wExp.Societies[0].Id, SourceCamp = ce.Id, Tile = ce.Tile, Population = 8, CarriedFood = 0 };
                wExp.Hunters.Add(he);

                var res = new TurnResolver();
                res.Resolve(wExp, new Dictionary<int, List<Order>> { { 0, new List<Order> { new Order(OrderKind.Move, he.Id, destination: wExp.Map.At(6, 4)) } } });
                double carriedTurn0 = wExp.Hunters[0].CarriedFood;
                wExp = SaveCodec.Load(SaveCodec.Save(wExp));
                TurnResolver.Invariants(wExp);

                // Expand Turn 1 duration (3650 -> 7300 days)
                wExp.Config.TurnDays = 7300;
                res.Resolve(wExp, new Dictionary<int, List<Order>> { { 0, new List<Order> { new Order(OrderKind.Move, wExp.Hunters[0].Id, destination: wExp.Map.At(7, 4)) } } });
                wExp = SaveCodec.Load(SaveCodec.Save(wExp));
                TurnResolver.Invariants(wExp);
                Check(carriedTurn0 > 0 && wExp.Hunters[0].CarriedFood >= 0
                    && wExp.Hunters[0].CarriedFood <= Supply.CommittedCapacity(wExp, wExp.Hunters[0]) + 1e-8,
                    "expanding turn (3650 -> 7300) preserves carry invariants (" + model + ", Exp=" + expOn + ")");
            }
        }
    }

    private static void M2SaveLoadAndWorkerDeterminism()
    {
        WorldState BuildScenario()
        {
            var w = SmallFixture(true);
            var res = CreateTestResources(w);
            w.Resources = res;
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            var c1 = w.Camps[1];
            var s1 = w.Societies[1];
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add("CopperWorking");
            c0.Inventory.Pots = 10;
            c0.PlantFood = 8000;
            c0.EconomyAutomationTurns = -1;
            c1.EconomyAutomationTurns = -1;

            int tA = w.Map.At(6, 4);
            int tB = w.Map.At(7, 4);
            int tC = w.Map.At(12, 10);
            res.Stone[tA] = 25;
            res.Clay[tB] = 35;
            res.Wood[tC] = 40;
            res.Bodies = new[]
            {
                MakeValidBody(8101, tB, MaterialId.Copper, 120, BurialDepth.Shallow, 8000),
                MakeValidBody(8102, tC, MaterialId.Stone, 200, BurialDepth.Surface, 10000)
            };
            w.MaterialIndex = null;

            w.Hunters.Add(new Hunter { Id = w.NextId++, Player = 0, SocietyId = s0.Id, SourceCamp = c0.Id, Tile = c0.Tile, Population = 6, CarriedFood = 0, ScoutObjective = ScoutObjective.MaterialSearch, ScoutTargetTile = tB });
            w.Hunters.Add(new Hunter { Id = w.NextId++, Player = 1, SocietyId = s1.Id, SourceCamp = c1.Id, Tile = w.Map.At(13, 10), Population = 6, CarriedFood = 200 });
            return w;
        }

        Dictionary<int, List<Order>> TurnOrders(WorldState w, int turn)
        {
            var h0 = w.Hunters.First(h => h.Player == 0);
            var h1 = w.Hunters.First(h => h.Player == 1);
            if (turn == 0)
            {
                return new Dictionary<int, List<Order>>
                {
                    { 0, new List<Order> { new Order(OrderKind.Prospect, h0.Id, destination: w.Map.At(6, 4)) } },
                    { 1, new List<Order> { new Order(OrderKind.Move, h1.Id, destination: w.Map.At(12, 10)) } }
                };
            }
            return new Dictionary<int, List<Order>>
            {
                { 0, new List<Order> { new Order(OrderKind.Prospect, h0.Id, destination: w.Map.At(7, 4)) } },
                { 1, new List<Order> { new Order(OrderKind.Prospect, h1.Id) } }
            };
        }

        var wSeq = BuildScenario();
        var wPar = BuildScenario();
        var wSave = BuildScenario();

        var seqResolver = new TurnResolver(new PhaseExecution(1));
        var parResolver = new TurnResolver(new PhaseExecution(4, 1, false, 1));
        var saveResolver = new TurnResolver(new PhaseExecution(1));

        for (int turn = 0; turn < 2; turn++)
        {
            seqResolver.Resolve(wSeq, TurnOrders(wSeq, turn));
            parResolver.Resolve(wPar, TurnOrders(wPar, turn));
            saveResolver.Resolve(wSave, TurnOrders(wSave, turn));
            if (turn == 0)
                wSave = SaveCodec.Load(SaveCodec.Save(wSave));
        }

        string fpSeq = SaveCodec.Fingerprint(wSeq);
        string fpPar = SaveCodec.Fingerprint(wPar);
        string fpSave = SaveCodec.Fingerprint(wSave);
        Check(fpSeq == fpPar, "1-worker vs 4-worker PhaseExecution determinism matches exact Fingerprint with M2 active");
        Check(fpSeq == fpSave, "mid-run SaveCodec round-trip continuation matches continuous run Fingerprint with M2 active");
        Check(wSeq.MaterialKnowledge.Any(k => k.Society == wSeq.Societies[0].Id && k.Material == MaterialId.Copper),
            "determinism scenario genuinely discovered Copper via Prospect");
        Check(wSeq.Societies[0].SurveyMemory.Count >= 7 && wSeq.Societies[1].SurveyMemory.Count >= 1,
            "determinism scenario genuinely populated SurveyMemory for both societies");
    }

    public static int Run()
    {
        checks = 0;
        SettingsValidation();
        OpeningConfigProfiles();
        DisabledParity();
        PersistenceAndFingerprinting();
        ObservationSchema32AndPrivacy();
        OrderAndIntentContracts();
        AutomaticTargetSanitizationRegression();
        NonTargetPolicyParityRegression();
        InformationNeedsAllFiveCategoriesAndRanking();
        InformationNeedsZeroOmnisciencePairedHiddenMap();
        SpatialHunterProspectingAndGuards();
        CopperReadyPermanentMaterialKnowledge();
        SurveyMemoryLruExpiryAndFissionInheritance();
        PotteryCarryEnduranceAndDepreciatePots();
        PotteryCarrySmoothCalendarShrinkingTurns();
        M2SaveLoadAndWorkerDeterminism();
        Console.WriteLine("PASS: " + checks + " expedition assertions");
        return checks;
    }
}
