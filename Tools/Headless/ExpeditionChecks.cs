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

    private static void ExploreTiles(WorldState w, Society soc, IEnumerable<int> tiles)
    {
        if (soc.Memory == null) soc.Memory = new ContactMemory(w.Config.Width);
        foreach (int t in tiles) soc.Memory.Explored.Add(t);
    }

    private static void AddSurfaceResourceAndKnowledge(WorldState w, Society soc, int tile, MaterialId material, double qty, int band = 3)
    {
        if (w.Resources == null) w.Resources = CreateTestResources(w);
        int unit = Math.Max(1, w.Resources.SurfaceUnit);
        ushort raw = (ushort)Math.Min(ushort.MaxValue, Math.Max(0, (int)Math.Round(qty / unit)));
        if (material == MaterialId.Stone) w.Resources.Stone[tile] = raw;
        else if (material == MaterialId.Clay) w.Resources.Clay[tile] = raw;
        else if (material == MaterialId.Wood) w.Resources.Wood[tile] = raw;
        w.MaterialIndex = null;
        string sourceId = "surface:" + tile + ":" + (int)material;
        w.MaterialKnowledge.Add(new MaterialKnowledge
        {
            Society = soc.Id,
            Source = sourceId,
            Tile = tile,
            Material = material,
            DiscoveredDays = w.Days,
            SurveyedDays = w.Days,
            ObservedBand = band
        });
        MaterialAccessIndex.For(w).RefreshKnowledge(w);
    }

    private static Order TargetExpeditionOrder(Camp c, int tile, MaterialId material, int maxCrewPct = 25, int automationTurns = 0, List<PopulationAssignment> assignments = null)
    {
        var intent = EconomicIntent.From(c);
        intent.AutomationTurns = automationTurns;
        if (assignments != null) intent.Assignments = assignments;
        intent.Expedition = new ExpeditionPolicy
        {
            Mode = ExpeditionMode.Target,
            TargetTile = tile,
            TargetMaterial = material,
            MaxCrewPercent = maxCrewPct,
            AllowScouting = true
        };
        return new Order(OrderKind.Economy, c.Id) { Economy = intent };
    }

    private static void RoutingFitKnownRuggednessAndZeroOmniscience()
    {
        WorldState BuildWorld(bool ruggedCorridor, bool mutateUnseen)
        {
            var w = SmallFixture(true);
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            c0.Tile = w.Map.At(4, 6);
            c0.Population = 40;
            c0.PlantFood = 5000;
            c0.AnimalFood = 1000;
            c0.AquaticFood = 1000;
            w.Camps[1].Tile = w.Map.At(18, 12);
            w.Camps[1].PlantFood = 5000;

            int t1 = w.Map.At(5, 6);
            int t2 = w.Map.At(6, 6);
            int t3 = w.Map.At(7, 6);
            int tGap = w.Map.At(4, 9); // dist 3 from (4,6) via (4,7),(4,8),(4,9) with (4,8) left unexplored

            var knownCorridor = new List<int>();
            foreach (int t in w.Map.Radius(c0.Tile, 2)) knownCorridor.Add(t);
            knownCorridor.Add(t1);
            knownCorridor.Add(t2);
            knownCorridor.Add(t3);
            if (ruggedCorridor)
            {
                // Make known tiles along and beside the corridor genuinely rugged (non-planar elevations).
                foreach (int n in w.Map.Radius(t2, 1)) knownCorridor.Add(n);
                w.Tiles[t1].Elevation = 0.55f;
                w.Tiles[t2].Elevation = 0.85f;
                w.Tiles[w.Map.At(6, 5)].Elevation = 0.25f;
                w.Tiles[w.Map.At(6, 7)].Elevation = 0.25f;
                w.Tiles[t3].Elevation = 0.45f;
            }
            ExploreTiles(w, s0, knownCorridor);
            // Also mark tGap's resource as known in MaterialKnowledge, but leave intermediate tile (4,8) unexplored!
            AddSurfaceResourceAndKnowledge(w, s0, t3, MaterialId.Stone, 500);
            AddSurfaceResourceAndKnowledge(w, s0, tGap, MaterialId.Stone, 500);

            if (mutateUnseen)
            {
                var vis = Knowledge.Visible(w, c0.Player);
                var exp = s0.Memory.Explored;
                for (int i = 0; i < w.Tiles.Length; i++)
                {
                    if (vis.Contains(i) || exp.Contains(i) || i == w.Camps[1].Tile) continue;
                    // Extreme jagged elevations right outside known corridor (within FitWorld radius 4!)
                    w.Tiles[i].Elevation = (i % 2 == 0) ? 0.99f : 0.02f;
                    w.Tiles[i].ElevationLevel = (i % 3 == 0) ? 10 : 2;
                    w.Resources.Stone[i] = 9999;
                    w.Resources.Clay[i] = 9999;
                }
                w.MaterialIndex = null;
            }
            return w;
        }

        var wFlat = BuildWorld(false, false);
        var wFlatMut = BuildWorld(false, true);
        var wRugged = BuildWorld(true, false);

        int t3 = wFlat.Map.At(7, 6);
        int tGap = wFlat.Map.At(4, 9);

        var costsFlat = ExpeditionEconomy.ReachableKnownCosts(wFlat, wFlat.Camps[0]);
        var costsFlatMut = ExpeditionEconomy.ReachableKnownCosts(wFlatMut, wFlatMut.Camps[0]);
        var costsRugged = ExpeditionEconomy.ReachableKnownCosts(wRugged, wRugged.Camps[0]);

        Check(costsFlat.ContainsKey(t3) && costsFlat[t3].Distance == 3, "known corridor tile at d=3 is reachable");
        Check(!costsFlat.ContainsKey(tGap), "fog-blocked tile behind unexplored gap is strictly unreachable even at hex dist <= EffectiveRange");
        Check(Math.Abs(costsFlat[t3].EffectiveDistance - 3.0) < 1e-9, "flat known corridor has normalized ruggedness 0 -> EffectiveDistance == 3.0");
        Check(costsRugged.ContainsKey(t3) && costsRugged[t3].EffectiveDistance > costsFlat[t3].EffectiveDistance + 1e-4
            && costsRugged[t3].EffectiveDistance <= 3.0 * (1.0 + wRugged.Config.Expeditions.RuggednessTravelScale) + 1e-6,
            "rugged known corridor increases EffectiveDistance using normalized Ruggedness/100 in [1.0, 1.5] per hex");

        // Zero-omniscience paired-hidden-map check: FitKnown must produce BIT-IDENTICAL costs & turn outcomes.
        Check(costsFlat.Count == costsFlatMut.Count, "unseen elevation/terrain mutation leaves reachable tile count unchanged");
        foreach (var kv in costsFlat)
        {
            Check(costsFlatMut.TryGetValue(kv.Key, out var mutCost)
                && mutCost.Distance == kv.Value.Distance
                && BitConverter.DoubleToInt64Bits(mutCost.EffectiveDistance) == BitConverter.DoubleToInt64Bits(kv.Value.EffectiveDistance),
                "FitKnown routing is bit-identical under arbitrary unseen radius-4 elevation mutations (zero omniscience)");
        }

        var resolver = new TurnResolver(new PhaseExecution(1));
        var rFlat = resolver.Resolve(wFlat, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(wFlat.Camps[0], t3, MaterialId.Stone) } } });
        var rFlatMut = resolver.Resolve(wFlatMut, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(wFlatMut.Camps[0], t3, MaterialId.Stone) } } });
        var rRugged = resolver.Resolve(wRugged, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(wRugged.Camps[0], t3, MaterialId.Stone) } } });

        var repFlat = rFlat.ExpeditionReports.Single(r => r.Camp == wFlat.Camps[0].Id);
        var repFlatMut = rFlatMut.ExpeditionReports.Single(r => r.Camp == wFlatMut.Camps[0].Id);
        var repRugged = rRugged.ExpeditionReports.Single(r => r.Camp == wRugged.Camps[0].Id);

        Check(BitConverter.DoubleToInt64Bits(repFlat.EffectiveDistance) == BitConverter.DoubleToInt64Bits(repFlatMut.EffectiveDistance)
            && BitConverter.DoubleToInt64Bits(repFlat.Delivered) == BitConverter.DoubleToInt64Bits(repFlatMut.Delivered)
            && BitConverter.DoubleToInt64Bits(repFlat.ProvisionFood) == BitConverter.DoubleToInt64Bits(repFlatMut.ProvisionFood)
            && BitConverter.DoubleToInt64Bits(wFlat.Camps[0].Inventory.Stone) == BitConverter.DoubleToInt64Bits(wFlatMut.Camps[0].Inventory.Stone),
            "paired hidden-map mutation yields bit-identical ExpeditionReport and Camp.Inventory");

        Check(repRugged.EffectiveDistance > repFlat.EffectiveDistance, "rugged corridor increases report EffectiveDistance");
        Check(repRugged.WorkFraction < repFlat.WorkFraction, "rugged corridor reduces WorkFraction");
        Check(repRugged.Delivered < repFlat.Delivered, "rugged corridor delivers less net Stone");
        Check(repRugged.ProvisionFood > repFlat.ProvisionFood, "rugged corridor costs more ProvisionFood");
    }

    private static void WatercraftShallowsCrossing()
    {
        WorldState BuildStrait(bool hasWatercraft)
        {
            var w = SmallFixture(true);
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            c0.Tile = w.Map.At(4, 6);
            c0.Population = 40;
            c0.PlantFood = 5000;
            if (hasWatercraft) s0.Technologies[(int)Technology.Watercraft] = true;

            // Create a vertical Shallows strait at q = 5 across all rows so reaching q = 6 requires crossing Shallows.
            for (int r = 0; r < w.Config.Height; r++)
            {
                var tile = w.Tiles[w.Map.At(5, r)];
                tile.Elevation = 0.45f;
                tile.ElevationLevel = 0;
                tile.WaterBody = WaterKind.Saltwater;
                tile.FreshwaterSource = FreshwaterSource.None;
                tile.Freshwater = 0;
                tile.Terrain = Terrain.Shallows;
                for (int s = 0; s < 4; s++) { tile.Seasons[s].MaxFreshwater = 0; tile.Seasons[s].AccessibleFreshwater = 0; }
            }
            int target = w.Map.At(6, 6); // 1 Shallows + 1 Land = 2 hops
            var known = new List<int>();
            foreach (int t in w.Map.Radius(c0.Tile, 3)) known.Add(t);
            ExploreTiles(w, s0, known);
            AddSurfaceResourceAndKnowledge(w, s0, target, MaterialId.Stone, 400);
            return w;
        }

        var wNoBoat = BuildStrait(false);
        var wBoat = BuildStrait(true);
        int targetTile = wBoat.Map.At(6, 6);

        var legalNoBoat = ExpeditionEconomy.LegalSites(wNoBoat, wNoBoat.Camps[0]);
        var legalBoat = ExpeditionEconomy.LegalSites(wBoat, wBoat.Camps[0]);
        Check(!legalNoBoat.Any(s => s.Tile == targetTile), "Shallows-separated target is unreachable without Watercraft");
        Check(legalBoat.Any(s => s.Tile == targetTile), "Shallows-separated target becomes reachable with Watercraft");

        var costsBoat = ExpeditionEconomy.ReachableKnownCosts(wBoat, wBoat.Camps[0]);
        Check(costsBoat.ContainsKey(targetTile) && costsBoat[targetTile].Distance == 2, "Watercraft crosses Shallows in 2 hops");
        int waterCost = Math.Max(1, wBoat.Config.HunterMovement / Math.Max(1, wBoat.Config.WaterMovement));
        Check(costsBoat[targetTile].EffectiveDistance >= waterCost + 1.0 - 1e-6,
            "Watercraft Shallows step is weighted by WaterMovementCost (HunterMovement / WaterMovement)");

        var rec = new TurnResolver(new PhaseExecution(1)).Resolve(wBoat,
            new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(wBoat.Camps[0], targetTile, MaterialId.Stone) } } });
        var rep = rec.ExpeditionReports.Single(r => r.Camp == wBoat.Camps[0].Id);
        Check(rep.Status == "Completed" && rep.Delivered > 0 && wBoat.Camps[0].Inventory.Stone >= rep.Delivered - 1e-9,
            "Watercraft expedition successfully crosses Shallows and delivers Stone");
    }

    private static void PotteryRangeLossProvisionsAndHardMaxRange()
    {
        WorldState BuildPotWorld(double pots, int potteryRangeBonus, int targetDist)
        {
            var w = SmallFixture(true);
            w.Config.Expeditions.PotteryRangeBonus = potteryRangeBonus;
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            c0.Tile = w.Map.At(4, 6);
            c0.Population = 40;
            c0.PlantFood = 5000;
            c0.AnimalFood = 1000;
            if (pots > 0)
            {
                s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
                c0.Inventory.Pots = pots;
            }
            var known = new List<int>();
            for (int d = 0; d <= Math.Max(targetDist, 9); d++) known.Add(w.Map.At(4 + d, 6));
            ExploreTiles(w, s0, known);
            int target = w.Map.At(4 + targetDist, 6);
            AddSurfaceResourceAndKnowledge(w, s0, target, MaterialId.Stone, 1000);
            return w;
        }

        // Range expansion 4 -> 6 unlocks distance-5 site.
        var wNoPotD5 = BuildPotWorld(0, 2, 5);
        var wFullPotD5 = BuildPotWorld(40 * 0.10, 2, 5);
        int d5Tile = wNoPotD5.Map.At(9, 6);
        Check(ExpeditionEconomy.EffectiveRange(wNoPotD5, wNoPotD5.Camps[0]) == 4, "zero Pottery EffectiveRange == BaseExpeditionRange (4)");
        Check(ExpeditionEconomy.EffectiveRange(wFullPotD5, wFullPotD5.Camps[0]) == 6, "full Pottery EffectiveRange == 4 + 2 (6)");
        Check(!ExpeditionEconomy.LegalSites(wNoPotD5, wNoPotD5.Camps[0]).Any(s => s.Tile == d5Tile), "distance-5 site unreachable without Pottery");
        Check(ExpeditionEconomy.LegalSites(wFullPotD5, wFullPotD5.Camps[0]).Any(s => s.Tile == d5Tile), "distance-5 site unlocked with full Pottery");

        // HardMaxRange = 8 cap even when PotteryRangeBonus = 10.
        var wCap = BuildPotWorld(40 * 0.10, 10, 9);
        int d8Tile = wCap.Map.At(12, 6);
        int d9Tile = wCap.Map.At(13, 6);
        AddSurfaceResourceAndKnowledge(wCap, wCap.Societies[0], d8Tile, MaterialId.Stone, 500);
        Check(ExpeditionEconomy.EffectiveRange(wCap, wCap.Camps[0]) == 8, "EffectiveRange caps strictly at HardMaxRange (8)");
        var capSites = ExpeditionEconomy.LegalSites(wCap, wCap.Camps[0]);
        Check(capSites.Any(s => s.Tile == d8Tile) && !capSites.Any(s => s.Tile == d9Tile), "HardMaxRange permits d=8 and blocks d=9");

        // Compare 0 vs full Pottery at shared distance 4: WorkFraction up, LossRate down, ProvisionFood down, Delivered up.
        var wNoPotD4 = BuildPotWorld(0, 2, 4);
        var wFullPotD4 = BuildPotWorld(40 * 0.10, 2, 4);
        int d4Tile = wNoPotD4.Map.At(8, 6);
        var resolver = new TurnResolver(new PhaseExecution(1));
        var rNo = resolver.Resolve(wNoPotD4, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(wNoPotD4.Camps[0], d4Tile, MaterialId.Stone) } } });
        var rPot = resolver.Resolve(wFullPotD4, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(wFullPotD4.Camps[0], d4Tile, MaterialId.Stone) } } });
        var repNo = rNo.ExpeditionReports.Single(r => r.Camp == wNoPotD4.Camps[0].Id);
        var repPot = rPot.ExpeditionReports.Single(r => r.Camp == wFullPotD4.Camps[0].Id);

        Check(repNo.Crew == repPot.Crew && repPot.Crew > 0, "equal crew for 0 vs full Pottery comparison");
        Check(repPot.WorkFraction > repNo.WorkFraction, "Pottery coverage increases WorkFraction");
        Check(repPot.TransitLoss / repPot.RealizedGross < repNo.TransitLoss / repNo.RealizedGross, "Pottery coverage decreases TransitLoss rate");
        Check(repPot.ProvisionFood < repNo.ProvisionFood, "Pottery coverage decreases ProvisionFood per crew-year");
        Check(repPot.Delivered > repNo.Delivered, "Pottery coverage increases net Delivered material");
    }

    private static void SmoothCalendarDurationConsistency()
    {
        WorldState BuildWorld(double turnDays)
        {
            var w = SmallFixture(true);
            w.Config.TurnDays = turnDays;
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            c0.Tile = w.Map.At(4, 6);
            c0.Population = 40;
            c0.PlantFood = 8000;
            c0.AnimalFood = 2000;
            c0.AquaticFood = 2000;
            int target = w.Map.At(7, 6); // d = 3
            ExploreTiles(w, s0, new[] { w.Map.At(5, 6), w.Map.At(6, 6), target });
            AddSurfaceResourceAndKnowledge(w, s0, target, MaterialId.Stone, 5000);
            return w;
        }

        var w20 = BuildWorld(7300.0);
        var w10 = BuildWorld(3650.0);
        int targetTile = w20.Map.At(7, 6);
        var resolver = new TurnResolver(new PhaseExecution(1));

        var rec20 = resolver.Resolve(w20, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(w20.Camps[0], targetTile, MaterialId.Stone) } } });
        var rep20 = rec20.ExpeditionReports.Single(r => r.Camp == w20.Camps[0].Id);

        // Lock population to 40 across the two 10-year halves so crew count is matched cleanly.
        var rec10a = resolver.Resolve(w10, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(w10.Camps[0], targetTile, MaterialId.Stone) } } });
        w10.Camps[0].Population = 40;
        var rec10b = resolver.Resolve(w10, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(w10.Camps[0], targetTile, MaterialId.Stone) } } });
        var rep10a = rec10a.ExpeditionReports.Single(r => r.Camp == w10.Camps[0].Id);
        var rep10b = rec10b.ExpeditionReports.Single(r => r.Camp == w10.Camps[0].Id);

        Check(Math.Abs(rep20.WorkFraction - rep10a.WorkFraction) < 1e-12 && Math.Abs(rep20.WorkFraction - rep10b.WorkFraction) < 1e-12,
            "WorkFraction is invariant to dt (20 yr vs 2 x 10 yr)");
        Check(Math.Abs(rep20.RequestedGross - (rep10a.RequestedGross + rep10b.RequestedGross)) < 1e-9,
            "RequestedGross sums linearly across 2 x 10 yr == 1 x 20 yr");
        Check(Math.Abs(rep20.RealizedGross - (rep10a.RealizedGross + rep10b.RealizedGross)) < 1e-9,
            "RealizedGross sums linearly across 2 x 10 yr == 1 x 20 yr");
        Check(Math.Abs(rep20.Delivered - (rep10a.Delivered + rep10b.Delivered)) < 1e-9,
            "Delivered sums linearly across 2 x 10 yr == 1 x 20 yr");
        Check(Math.Abs(rep20.TransitLoss - (rep10a.TransitLoss + rep10b.TransitLoss)) < 1e-9,
            "TransitLoss sums linearly across 2 x 10 yr == 1 x 20 yr");
        Check(Math.Abs(rep20.ProvisionFood - (rep10a.ProvisionFood + rep10b.ProvisionFood)) < 1e-9,
            "ProvisionFood sums linearly across 2 x 10 yr == 1 x 20 yr");

        // Live SmoothCalendar (EarlyExponential) shrinking turns pass all invariants cleanly.
        var wSmooth = BuildWorld(7300.0);
        wSmooth.Societies[0].NeolithicTechnologies.Add(NeolithicTech.Pottery);
        wSmooth.Camps[0].Inventory.Pots = 30;
        wSmooth.Camps[0].Inventory.Cloth = 200;
        for (int i = 0; i < wSmooth.Tiles.Length; i++)
        {
            wSmooth.Tiles[i].Food = 1200;
            wSmooth.Tiles[i].PotentialFood = 2400;
            for (int s = 0; s < 4; s++) { wSmooth.Tiles[i].Seasons[s].MaxFood = 1200; wSmooth.Tiles[i].Seasons[s].MaxPotentialFood = 2400; }
        }
        wSmooth.Config.SmoothCalendar = new SmoothCalendarSettings
        {
            Started = true,
            EpochDays = 0,
            Curve = SmoothCalendarCurve.EarlyExponential
        };
        SmoothCalendar.CommitNextBoundary(wSmooth);
        double prevTurnDays = double.PositiveInfinity;
        for (int turn = 0; turn < 3; turn++)
        {
            double dtDays = wSmooth.Config.TurnDays;
            var recS = resolver.Resolve(wSmooth, new Dictionary<int, List<Order>>
            {
                { 0, new List<Order> { TargetExpeditionOrder(wSmooth.Camps[0], targetTile, MaterialId.Stone) } }
            });
            var repS = recS.ExpeditionReports.Single(r => r.Camp == wSmooth.Camps[0].Id);
            Check(repS.Status == "Completed" && repS.Delivered > 0,
                "SmoothCalendar shrinking turn " + turn + " completes expedition cleanly (got Status=" + repS.Status + ", Reason=" + repS.Reason + ", Crew=" + repS.Crew + ", Food=" + wSmooth.Camps[0].Food.ToString("F1") + ")");
            Check(dtDays < prevTurnDays + 1e-9, "SmoothCalendar turn duration shrinks smoothly");
            prevTurnDays = dtDays;
        }
    }

    private static void LocalDominanceOverDistantExpedition()
    {
        WorldState BuildDist(int dist)
        {
            var w = SmallFixture(true);
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            c0.Tile = w.Map.At(4, 6);
            c0.Population = 40;
            c0.PlantFood = 5000;
            c0.AnimalFood = 1000;
            int target = w.Map.At(4 + dist, 6);
            for (int d = 1; d <= dist; d++) ExploreTiles(w, s0, new[] { w.Map.At(4 + d, 6) });
            AddSurfaceResourceAndKnowledge(w, s0, target, MaterialId.Stone, 2000);
            return w;
        }

        // Local d=1 Gatherer annual extraction rate: SpecialistProductivity.ExtractionRate(..., Gatherer) * (DaysPerYear / BaseDays).
        var wLocal = BuildDist(1);
        double localPerWorkerYear = SpecialistProductivity.ExtractionRate(wLocal, wLocal.Camps[0], MaterialId.Stone, WorkforceRoles.Gatherer)
            * (wLocal.Config.DaysPerYear / wLocal.Config.BaseDays);

        var wD2 = BuildDist(2);
        var wD4 = BuildDist(4);
        var resolver = new TurnResolver(new PhaseExecution(1));
        var rD2 = resolver.Resolve(wD2, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(wD2.Camps[0], wD2.Map.At(6, 6), MaterialId.Stone) } } });
        var rD4 = resolver.Resolve(wD4, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(wD4.Camps[0], wD4.Map.At(8, 6), MaterialId.Stone) } } });
        var rep2 = rD2.ExpeditionReports.Single(r => r.Camp == wD2.Camps[0].Id);
        var rep4 = rD4.ExpeditionReports.Single(r => r.Camp == wD4.Camps[0].Id);

        double years = wD2.Config.TurnDays / wD2.Config.DaysPerYear;
        double d2PerWorkerYear = rep2.Delivered / (rep2.Crew * years);
        double d4PerWorkerYear = rep4.Delivered / (rep4.Crew * years);

        Check(localPerWorkerYear > d2PerWorkerYear && d2PerWorkerYear > d4PerWorkerYear,
            "strict local dominance: local d<=1 (" + localPerWorkerYear.ToString("F3") + ") > distant d=2 (" + d2PerWorkerYear.ToString("F3") + ") > distant d=4 (" + d4PerWorkerYear.ToString("F3") + ")");
        Check(rep2.TransitLoss > 0 && rep2.ProvisionFood > 0 && rep4.TransitLoss > 0 && rep4.ProvisionFood > 0,
            "distant expeditions incur positive transit loss and food provisions unlike local gathering");
    }

    private static void BudgetScalingCancellationAndProtections()
    {
        var resolver = new TurnResolver(new PhaseExecution(1));

        // (a) Tight food on barren tiles scales crew down cleanly so meals & ProtectedClothing are 100% funded.
        var wTight = SmallFixture(true);
        var cT = wTight.Camps[0];
        var sT = wTight.Societies[0];
        cT.Tile = wTight.Map.At(4, 6);
        cT.Population = 40;
        // Make all tiles barren so camp must live off opening food only.
        for (int i = 0; i < wTight.Tiles.Length; i++)
        {
            wTight.Tiles[i].Food = 0;
            wTight.Tiles[i].PotentialFood = 0;
            for (int s = 0; s < 4; s++) { wTight.Tiles[i].Seasons[s].MaxFood = 0; wTight.Tiles[i].Seasons[s].MaxPotentialFood = 0; }
        }
        int targetT = wTight.Map.At(7, 6);
        ExploreTiles(wTight, sT, new[] { wTight.Map.At(5, 6), wTight.Map.At(6, 6), targetT });
        AddSurfaceResourceAndKnowledge(wTight, sT, targetT, MaterialId.Stone, 500);
        double intervals = wTight.Config.TurnDays / wTight.Config.BaseDays;
        double years = wTight.Config.TurnDays / wTight.Config.DaysPerYear;
        double mealsNeeded = cT.Population * wTight.Config.Consumption * intervals;
        double provPerCrew = years * wTight.Config.Expeditions.ExtraProvisionFoodPerWorkerYear * 3.0;
        // Give enough for meals + 2 crew provisions (out of max 10 crew) + existing clothing stock so clothing is already met.
        cT.Inventory.Cloth = 200;
        cT.PlantFood = mealsNeeded + provPerCrew * 2.5;
        cT.AnimalFood = 0;
        cT.AquaticFood = 0;
        wTight.Camps[1].PlantFood = 5000;
        var rTight = resolver.Resolve(wTight, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(cT, targetT, MaterialId.Stone, 25) } } });
        var repTight = rTight.ExpeditionReports.Single(r => r.Camp == cT.Id);
        Check(repTight.Status == "Completed" && repTight.Crew == 2,
            "tight food scales crew down cleanly from max 10 to affordable 2 (got " + repTight.Crew + ")");
        Check(cT.FoodNeedsMetRatio >= 1.0 - 1e-6, "meals remain 100% funded after crew scaling");

        // (b) Zero food surplus cancels cleanly with explicit Status/Reason.
        var wZero = SmallFixture(true);
        var cZ = wZero.Camps[0];
        var sZ = wZero.Societies[0];
        cZ.Tile = wZero.Map.At(4, 6);
        cZ.Population = 40;
        for (int i = 0; i < wZero.Tiles.Length; i++)
        {
            wZero.Tiles[i].Food = 0;
            wZero.Tiles[i].PotentialFood = 0;
            for (int s = 0; s < 4; s++) { wZero.Tiles[i].Seasons[s].MaxFood = 0; wZero.Tiles[i].Seasons[s].MaxPotentialFood = 0; }
        }
        int targetZ = wZero.Map.At(7, 6);
        ExploreTiles(wZero, sZ, new[] { wZero.Map.At(5, 6), wZero.Map.At(6, 6), targetZ });
        AddSurfaceResourceAndKnowledge(wZero, sZ, targetZ, MaterialId.Stone, 500);
        cZ.Inventory.Cloth = 200;
        cZ.PlantFood = mealsNeeded;
        cZ.AnimalFood = 0;
        cZ.AquaticFood = 0;
        wZero.Camps[1].PlantFood = 5000;
        var rZero = resolver.Resolve(wZero, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(cZ, targetZ, MaterialId.Stone, 25) } } });
        var repZero = rZero.ExpeditionReports.Single(r => r.Camp == cZ.Id);
        Check(repZero.Status == "Cancelled" && repZero.Crew == 0 && repZero.Delivered == 0 && !string.IsNullOrWhiteSpace(repZero.Reason),
            "zero food surplus cancels expedition cleanly with explicit Status and Reason");

        // (c) MinimumCamp, locked specialists, and same-turn Dispatch protections.
        var wMin = SmallFixture(true);
        wMin.Config.MinimumCamp = 6;
        wMin.Config.Expeditions.MaxExpeditionCrewFraction = 0.50;
        var cM = wMin.Camps[0];
        var sM = wMin.Societies[0];
        cM.Tile = wMin.Map.At(4, 6);
        cM.Population = 10; // above MinimumCamp = 4, whereas 50% cap = 5 -> MinimumCamp must bind at 4!
        cM.PlantFood = 5000;
        int targetM = wMin.Map.At(7, 6);
        ExploreTiles(wMin, sM, new[] { wMin.Map.At(5, 6), wMin.Map.At(6, 6), targetM });
        AddSurfaceResourceAndKnowledge(wMin, sM, targetM, MaterialId.Stone, 500);
        var rMin = resolver.Resolve(wMin, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(cM, targetM, MaterialId.Stone, 50) } } });
        var repMin = rMin.ExpeditionReports.Single(r => r.Camp == cM.Id);
        Check(repMin.Crew == 4, "MinimumCamp (6) strictly bounds Pop=10 expedition crew to <= 4 (got " + repMin.Crew + ")");

        // Locked specialists: 34/40 assigned to Craftsperson -> only 6 Gatherers uncommitted (vs 25% cap = 10).
        var wSpec = SmallFixture(true);
        wSpec.Config.FissionEnabled = false;
        var cSp = wSpec.Camps[0];
        var sSp = wSpec.Societies[0];
        cSp.Tile = wSpec.Map.At(4, 6);
        cSp.Population = 40;
        cSp.PlantFood = 5000;
        int targetSp = wSpec.Map.At(7, 6);
        ExploreTiles(wSpec, sSp, new[] { wSpec.Map.At(5, 6), wSpec.Map.At(6, 6), targetSp });
        AddSurfaceResourceAndKnowledge(wSpec, sSp, targetSp, MaterialId.Stone, 500);
        var specOrder = TargetExpeditionOrder(cSp, targetSp, MaterialId.Stone, 25, 0,
            new List<PopulationAssignment> { new PopulationAssignment { Role = WorkforceRoles.Craftsperson, Population = 34 } });
        var rSpec = resolver.Resolve(wSpec, new Dictionary<int, List<Order>> { { 0, new List<Order> { specOrder } } });
        var repSpec = rSpec.ExpeditionReports.Single(r => r.Camp == cSp.Id);
        int craftAssigned = cSp.Workforce.Assignments.Where(a => a.Role == WorkforceRoles.Craftsperson).Sum(a => a.Population);
        Check(repSpec.Crew == 6 && craftAssigned == 34,
            "locked specialists (34/40) are never stolen and crew caps cleanly at 6 uncommitted Gatherers (got Crew=" + repSpec.Crew + ", Status=" + repSpec.Status + ", Reason=" + repSpec.Reason + ", Craftsperson=" + craftAssigned + ", Orders=" + string.Join(";", rSpec.Orders) + ")");

        // Same-turn OrderKind.Dispatch shrinks residents from 16 -> 10, capping 25% crew to 2.
        var wDisp = SmallFixture(true);
        var cD = wDisp.Camps[0];
        var sD = wDisp.Societies[0];
        cD.Tile = wDisp.Map.At(4, 6);
        cD.Population = 16;
        cD.PlantFood = 5000;
        int targetD = wDisp.Map.At(7, 6);
        ExploreTiles(wDisp, sD, new[] { wDisp.Map.At(5, 6), wDisp.Map.At(6, 6), targetD });
        AddSurfaceResourceAndKnowledge(wDisp, sD, targetD, MaterialId.Stone, 500);
        cD.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = targetD, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25 };
        var rDisp = resolver.Resolve(wDisp, new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { new Order(OrderKind.Dispatch, cD.Id, population: 6) } }
        });
        var repDisp = rDisp.ExpeditionReports.Single(r => r.Camp == cD.Id);
        Check(repDisp.Crew == 2, "same-turn Dispatch (16 -> 10 residents) rescales expedition crew cleanly to floor(10*0.25)=2");

        // (d) Drinking water shift conservation in IrrigationEconomy.DrinkingClaims.
        var wWater = SmallFixture(true);
        wWater.Config.Agriculture = new AgriculturalTechnologySettings();
        var cW = wWater.Camps[0];
        cW.Tile = wWater.Map.At(4, 6);
        cW.Population = 40;
        int destWater = wWater.Map.At(7, 6);
        cW.ExpeditionRuntime = new ExpeditionPlan { Camp = cW.Id, Home = cW.Tile, Tile = destWater, Crew = 10, AwayFraction = 1.0 };
        var claims = IrrigationEconomy.DrinkingClaims(wWater, 20.0).Where(d => d.Entity == cW.Id).ToArray();
        double expectedTotalWater = cW.Population * wWater.Config.Agriculture.AnnualDrinkingPerPerson * 20.0;
        double actualTotalWater = claims.Sum(d => d.Freshwater);
        Check(claims.Length == 2 && Math.Abs(actualTotalWater - expectedTotalWater) < 1e-9,
            "IrrigationEconomy.DrinkingClaims shifts away crew drinking water while conserving exact total camp drinking demand");
        Check(claims.Any(d => d.Tile == FreshwaterAccess.Source(wWater, destWater) && Math.Abs(d.Freshwater - 10 * wWater.Config.Agriculture.AnnualDrinkingPerPerson * 20.0) < 1e-9),
            "shifted expedition drinking water claim lands on destination tile freshwater source");

        // (e) Warm wet zero-Pot camp with opening food == 1x meals and healthy harvest funds expedition cleanly
        //     (Trap 2), while VerifyFoodMargin protects meals when harvest unexpectedly falls short (Trap 3).
        var wWarm = SmallFixture(true);
        var cWarm = wWarm.Camps[0];
        var sWarm = wWarm.Societies[0];
        cWarm.Tile = wWarm.Map.At(4, 6);
        cWarm.Population = 40;
        cWarm.Inventory.Pots = 0;
        cWarm.Inventory.Cloth = 200;
        for (int i = 0; i < wWarm.Tiles.Length; i++)
        {
            wWarm.Tiles[i].Food = 500;
            wWarm.Tiles[i].PotentialFood = 1000;
            for (int s = 0; s < 4; s++) { wWarm.Tiles[i].Seasons[s].MaxFood = 500; wWarm.Tiles[i].Seasons[s].MaxPotentialFood = 1000; }
        }
        cWarm.PlantFood = mealsNeeded; // exactly 1.0x meals (warm wet zero-Pot storage cap!)
        cWarm.AnimalFood = 0;
        cWarm.AquaticFood = 0;
        int targetWarm = wWarm.Map.At(7, 6);
        ExploreTiles(wWarm, sWarm, new[] { wWarm.Map.At(5, 6), wWarm.Map.At(6, 6), targetWarm });
        AddSurfaceResourceAndKnowledge(wWarm, sWarm, targetWarm, MaterialId.Stone, 500);
        var rWarm = resolver.Resolve(wWarm, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(cWarm, targetWarm, MaterialId.Stone, 25) } } });
        var repWarm = rWarm.ExpeditionReports.Single(r => r.Camp == cWarm.Id);
        Check(repWarm.Status == "Completed" && repWarm.Crew == 10 && repWarm.Delivered > 0 && cWarm.FoodNeedsMetRatio >= 1.0 - 1e-6,
            "warm wet zero-Pot camp at 1x opening meals funds full Perform Expedition from healthy turn harvest without starving meals");

        // (f) Post-harvest VerifyFoodMargin trigger: camp expects local forage to cover meals + provisions,
        //     but a lower-ID rival camp strips the shared forage during CommitHorizonResources; VerifyFoodMargin
        //     scales/cancels cleanly, refunds PaymentParts (+ demo.TradeFood), and keeps meals 100% funded.
        var wMargin = SmallFixture(true);
        wMargin.Config.FissionEnabled = false;
        var cRival = wMargin.Camps[0]; // Id = 10 (served first on contested land tile)
        var cMarg = wMargin.Camps[1];  // Id = 11
        var sMarg = wMargin.Societies[1];
        cRival.Tile = wMargin.Map.At(5, 6);
        cRival.Population = 40;
        cRival.PlantFood = 0;
        cRival.AnimalFood = 0;
        cRival.AquaticFood = 0;
        cMarg.Tile = wMargin.Map.At(4, 6);
        cMarg.Population = 40;
        cMarg.Inventory.Cloth = 200;
        for (int i = 0; i < wMargin.Tiles.Length; i++)
        {
            wMargin.Tiles[i].Food = 0;
            wMargin.Tiles[i].PotentialFood = 0;
            for (int s = 0; s < 4; s++) { wMargin.Tiles[i].Seasons[s].MaxFood = 0; wMargin.Tiles[i].Seasons[s].MaxPotentialFood = 0; }
        }
        // Only tile (5,6) has ~140 horizon food (enough solo for Crew=10 provisions=90, but stripped by rival Id=10!).
        int sharedForageTile = wMargin.Map.At(5, 6);
        wMargin.Tiles[sharedForageTile].Food = 140;
        wMargin.Tiles[sharedForageTile].PotentialFood = 140;
        for (int s = 0; s < 4; s++)
        {
            wMargin.Tiles[sharedForageTile].Seasons[s].MaxFood = 140;
            wMargin.Tiles[sharedForageTile].Seasons[s].MaxPotentialFood = 140;
            wMargin.Tiles[sharedForageTile].Seasons[s].FoodRecoveryPerDay = 0.00001f;
            wMargin.Tiles[sharedForageTile].Seasons[s].BiomassRecoveryPerDay = 0.00001f;
        }
        cMarg.PlantFood = mealsNeeded; // exactly 1.0x meals -> needs local harvest to afford expedition
        cMarg.AnimalFood = 0;
        cMarg.AquaticFood = 0;
        int targetMarg = wMargin.Map.At(7, 6);
        ExploreTiles(wMargin, sMarg, new[] { sharedForageTile, wMargin.Map.At(6, 6), targetMarg });
        AddSurfaceResourceAndKnowledge(wMargin, sMarg, targetMarg, MaterialId.Stone, 500);
        var rMarg = resolver.Resolve(wMargin, new Dictionary<int, List<Order>> { { cMarg.Player, new List<Order> { TargetExpeditionOrder(cMarg, targetMarg, MaterialId.Stone, 25) } } });
        var repMarg = rMarg.ExpeditionReports.Single(r => r.Camp == cMarg.Id);
        var demoMarg = rMarg.Demographics.Single(d => d.Camp == cMarg.Id);
        Check(repMarg.Crew < 10 && repMarg.RefundedFood > 0 && cMarg.FoodNeedsMetRatio >= 1.0 - 1e-6,
            "VerifyFoodMargin scales/cancels expedition on unexpected harvest shortfall, refunds food cleanly, and protects 100% of meals (Crew=" + repMarg.Crew + ", Prov=" + repMarg.ProvisionFood.ToString("F2") + ", Refunded=" + repMarg.RefundedFood.ToString("F2") + ", Recv=" + demoMarg.FoodReceived.ToString("F2") + ", Req=" + demoMarg.FoodRequired.ToString("F2") + ", Met=" + cMarg.FoodNeedsMetRatio.ToString("F4") + ")");
    }

    private static void ThreeStepBarrierLocalPriorityContentionAndConservation()
    {
        (TurnRecord rec, WorldState w, int idA, int idB, int idLocal) RunContention(bool swapAB)
        {
            var w = SmallFixture(true);
            w.PlayerCount = 3;
            w.Config.Players = 3;
            var s0 = w.Societies[0];
            var s1 = w.Societies[1];
            var s2 = new Society { Id = 3, Player = 2, Technology = Technology.Cultivation, Memory = new ContactMemory(w.Config.Width) };
            s2.Technologies[(int)Technology.Cultivation] = true;
            s2.Progression.Era = Era.Neolithic;
            w.Societies.Add(s2);

            int tileSource = w.Map.At(10, 6);
            int tileLocal = w.Map.At(10, 5); // d = 1 from source
            int tileA = w.Map.At(7, 6);      // d = 3 from source
            int tileB = w.Map.At(13, 6);     // d = 3 from source

            var cLocal = new Camp { Id = 12, Player = 2, SocietyId = s2.Id, Tile = tileLocal, Population = 20, IsVillage = true, PlantFood = 5000, AnimalFood = 1000 };
            cLocal.Bind(s2);
            w.Camps.Add(cLocal);

            // Swap Camp A and Camp B's Entity IDs and Player/Society IDs to prove strict ID-swap invariance!
            var cA = w.Camps[0];
            var cB = w.Camps[1];
            if (!swapAB)
            {
                cA.Tile = tileA; cA.Population = 40; cA.PlantFood = 5000; cA.AnimalFood = 1000;
                cB.Tile = tileB; cB.Population = 24; cB.PlantFood = 5000; cB.AnimalFood = 1000;
            }
            else
            {
                // Same physical camps at tileA (pop 40) and tileB (pop 24), but with swapped Camp.Id / Player / SocietyId!
                cA.Tile = tileB; cA.Population = 24; cA.PlantFood = 5000; cA.AnimalFood = 1000;
                cB.Tile = tileA; cB.Population = 40; cB.PlantFood = 5000; cB.AnimalFood = 1000;
            }
            var campAtA = swapAB ? cB : cA;
            var campAtB = swapAB ? cA : cB;
            var socAtA = swapAB ? s1 : s0;
            var socAtB = swapAB ? s0 : s1;

            ExploreTiles(w, socAtA, new[] { w.Map.At(8, 6), w.Map.At(9, 6), tileSource });
            ExploreTiles(w, socAtB, new[] { w.Map.At(12, 6), w.Map.At(11, 6), tileSource });
            // Finite 100 Stone at tileSource; Local Camp L has Craftspersons needing Stone for HandTools so Step 4a debits first!
            AddSurfaceResourceAndKnowledge(w, socAtA, tileSource, MaterialId.Stone, 100.0);
            w.MaterialKnowledge.Add(new MaterialKnowledge { Society = socAtB.Id, Source = "surface:" + tileSource + ":" + (int)MaterialId.Stone, Tile = tileSource, Material = MaterialId.Stone, DiscoveredDays = 0, SurveyedDays = 0, ObservedBand = 3 });
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            Ownership.Bind(w);

            var orders = new Dictionary<int, List<Order>>
            {
                { campAtA.Player, new List<Order> { TargetExpeditionOrder(campAtA, tileSource, MaterialId.Stone, 25) } },
                { campAtB.Player, new List<Order> { TargetExpeditionOrder(campAtB, tileSource, MaterialId.Stone, 25) } },
                { cLocal.Player, new List<Order> { new Order(OrderKind.Economy, cLocal.Id) { Economy = new EconomicIntent { AutomationTurns = 0, Assignments = new List<PopulationAssignment> { new PopulationAssignment { Role = WorkforceRoles.Craftsperson, Population = 4 } } } } } }
            };
            var rec = new TurnResolver(new PhaseExecution(1)).Resolve(w, orders);
            return (rec, w, campAtA.Id, campAtB.Id, cLocal.Id);
        }

        var run1 = RunContention(false);
        var run2 = RunContention(true);
        int srcTile = run1.w.Map.At(10, 6);
        string srcId = "surface:" + srcTile + ":" + (int)MaterialId.Stone;

        double localDebited = run1.rec.MaterialTransfers.Where(t => t.Camp == run1.idLocal && t.Source == srcId).Sum(t => t.Amount);
        var repA1 = run1.rec.ExpeditionReports.Single(r => r.Camp == run1.idA);
        var repB1 = run1.rec.ExpeditionReports.Single(r => r.Camp == run1.idB);
        var repA2 = run2.rec.ExpeditionReports.Single(r => r.Camp == run2.idA);
        var repB2 = run2.rec.ExpeditionReports.Single(r => r.Camp == run2.idB);

        var state1 = MaterialEconomy.SourceState(run1.w, srcId);
        Check(localDebited > 0, "Step 4a local radius-1 camp extracted finite Stone first");
        Check(repA1.Status == "Contested" && repB1.Status == "Contested",
            "competing distant camps share remaining finite stock as Contested (localDebited=" + localDebited.ToString("F2")
            + ", A=" + repA1.Status + "/" + repA1.Reason + " req=" + repA1.RequestedGross.ToString("F2") + " real=" + repA1.RealizedGross.ToString("F2")
            + ", B=" + repB1.Status + "/" + repB1.Reason + " req=" + repB1.RequestedGross.ToString("F2") + " real=" + repB1.RealizedGross.ToString("F2") + ")");
        Check(Math.Abs(state1.Remaining + localDebited + repA1.RealizedGross + repB1.RealizedGross - 100.0) < 1e-9,
            "exact finite-stock conservation across Step 4a + Step 4b (Remaining + local + sum(RealizedGross) == 100)");
        Check(Math.Abs(repA1.RealizedGross - (repA1.Delivered + repA1.TransitLoss)) < 1e-9
            && Math.Abs(repB1.RealizedGross - (repB1.Delivered + repB1.TransitLoss)) < 1e-9,
            "exact mass conservation (RealizedGross == Delivered + TransitLoss)");
        double ratioReal = repA1.RealizedGross / repB1.RealizedGross;
        double ratioReq = repA1.RequestedGross / repB1.RequestedGross;
        Check(Math.Abs(ratioReal - ratioReq) < 1e-9, "competing distant camps split remaining stock strictly proportionally to RequestedGross");
        Check(run1.rec.MaterialTransfers.All(t => Math.Abs(t.Before - t.After - t.Amount) < 1e-9),
            "all MaterialReceipt entries (local + Expedition) satisfy Before - After == Amount");
        Check(repA1.RefundedFood > 0 && repB1.RefundedFood > 0, "scaled-down contested expeditions refund unused ProvisionFood");

        // Strict entity-ID & player-ID swap invariance (bit-identical!).
        Check(BitConverter.DoubleToInt64Bits(repA1.RealizedGross) == BitConverter.DoubleToInt64Bits(repA2.RealizedGross)
            && BitConverter.DoubleToInt64Bits(repB1.RealizedGross) == BitConverter.DoubleToInt64Bits(repB2.RealizedGross)
            && BitConverter.DoubleToInt64Bits(repA1.Delivered) == BitConverter.DoubleToInt64Bits(repA2.Delivered)
            && BitConverter.DoubleToInt64Bits(repB1.Delivered) == BitConverter.DoubleToInt64Bits(repB2.Delivered)
            && BitConverter.DoubleToInt64Bits(repA1.RefundedFood) == BitConverter.DoubleToInt64Bits(repA2.RefundedFood)
            && BitConverter.DoubleToInt64Bits(repB1.RefundedFood) == BitConverter.DoubleToInt64Bits(repB2.RefundedFood),
            "proportional contention is bit-invariant under entity-ID and player-ID swaps");

        // Exhaustion case: already-exhausted distant source discovered on arrival -> 100% RefundedFood & ObservedBand == 0.
        var wEx = SmallFixture(true);
        var cEx = wEx.Camps[0];
        var sEx = wEx.Societies[0];
        cEx.Tile = wEx.Map.At(4, 6);
        cEx.Population = 40;
        cEx.PlantFood = 5000;
        int exTile = wEx.Map.At(7, 6);
        ExploreTiles(wEx, sEx, new[] { wEx.Map.At(5, 6), wEx.Map.At(6, 6), exTile });
        AddSurfaceResourceAndKnowledge(wEx, sEx, exTile, MaterialId.Stone, 100.0, band: 3);
        string exId = "surface:" + exTile + ":" + (int)MaterialId.Stone;
        var exhaustedState = new MaterialSourceState { Id = exId, Material = MaterialId.Stone, Initial = 100.0, Remaining = 0.0, LastDays = 0 };
        wEx.MaterialSources.Add(exhaustedState);
        MaterialEconomy.RegisterSourceState(wEx, exhaustedState);
        var rEx = new TurnResolver(new PhaseExecution(1)).Resolve(wEx,
            new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(cEx, exTile, MaterialId.Stone) } } });
        var repEx = rEx.ExpeditionReports.Single(r => r.Camp == cEx.Id);
        Check(repEx.Status == "Exhausted" && repEx.RealizedGross == 0 && repEx.Delivered == 0,
            "exhausted source discovered on arrival reports Exhausted with zero delivery");
        Check(Math.Abs(repEx.RefundedFood - repEx.ProvisionFood) < 1e-9 && repEx.ProvisionFood > 0,
            "exhausted source refunds 100% of ProvisionFood");
        var refreshedK = wEx.MaterialKnowledge.Single(k => k.Society == sEx.Id && k.Source == exId && k.Tile == exTile);
        Check(refreshedK.ObservedBand == 0 && Math.Abs(refreshedK.SurveyedDays - wEx.Days) < 1e-6,
            "exhausted source refreshes MaterialKnowledge ObservedBand to 0 at current w.Days");

        // Multi-tile DepositBody conservation: two distant camps target two different exposed tiles of ONE shared body.
        var wBody = SmallFixture(true);
        var cB0 = wBody.Camps[0];
        var cB1 = wBody.Camps[1];
        var sB0 = wBody.Societies[0];
        var sB1 = wBody.Societies[1];
        cB0.Tile = wBody.Map.At(4, 6); cB0.Population = 40; cB0.PlantFood = 5000;
        cB1.Tile = wBody.Map.At(11, 6); cB1.Population = 40; cB1.PlantFood = 5000;
        int bt0 = wBody.Map.At(7, 6); // d=3 from cB0
        int bt1 = wBody.Map.At(8, 6); // d=3 from cB1
        ExploreTiles(wBody, sB0, new[] { wBody.Map.At(5, 6), wBody.Map.At(6, 6), bt0 });
        ExploreTiles(wBody, sB1, new[] { wBody.Map.At(10, 6), wBody.Map.At(9, 6), bt1 });
        wBody.Resources = CreateTestResources(wBody);
        var site0 = new DepositSite { Tile = bt0, Share = 4000, Exposure = 10000, Burial = BurialDepth.Surface, Setting = MarineSetting.Land };
        var site1 = new DepositSite { Tile = bt1, Share = 6000, Exposure = 10000, Burial = BurialDepth.Surface, Setting = MarineSetting.Land };
        var sharedBody = new DepositBody
        {
            Id = 9001,
            Profile = GeologicalProfiles.All[0].Id,
            OriginTile = bt0,
            Quantity = 1000.0,
            InitialQuantity = 1000.0,
            Concentration = MineralConcentration.Deposit,
            Shape = DepositShape.Lens,
            Components = new[]
            {
                new DepositComponent
                {
                    Material = MaterialId.Stone,
                    PartsPerTenThousand = 10000,
                    InitialAccessibleQuantity = 100.0,
                    AccessibleQuantity = 100.0,
                    InitialDeepQuantity = 500.0,
                    DeepQuantity = 500.0
                }
            },
            Sites = new[] { site0, site1 },
            SiteExposureWeightTotal = (double)site0.Share * site0.Exposure + (double)site1.Share * site1.Exposure,
            TransportPath = Array.Empty<int>()
        };
        wBody.Resources.Bodies = new[] { sharedBody };
        wBody.MaterialIndex = null;
        string bodySrcId = "body:9001:" + (int)MaterialId.Stone;
        wBody.MaterialKnowledge.Add(new MaterialKnowledge { Society = sB0.Id, Source = bodySrcId, Tile = bt0, Material = MaterialId.Stone, DiscoveredDays = 0, SurveyedDays = 0, ObservedBand = 2 });
        wBody.MaterialKnowledge.Add(new MaterialKnowledge { Society = sB1.Id, Source = bodySrcId, Tile = bt1, Material = MaterialId.Stone, DiscoveredDays = 0, SurveyedDays = 0, ObservedBand = 2 });
        MaterialAccessIndex.For(wBody).RefreshKnowledge(wBody);
        var rBody = new TurnResolver(new PhaseExecution(1)).Resolve(wBody, new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { TargetExpeditionOrder(cB0, bt0, MaterialId.Stone, 25) } },
            { 1, new List<Order> { TargetExpeditionOrder(cB1, bt1, MaterialId.Stone, 25) } }
        });
        var repBody0 = rBody.ExpeditionReports.Single(r => r.Camp == cB0.Id);
        var repBody1 = rBody.ExpeditionReports.Single(r => r.Camp == cB1.Id);
        var bodyState = MaterialEconomy.SourceState(wBody, bodySrcId);
        Check(Math.Abs(repBody0.RealizedGross - 40.0) < 1e-6 && Math.Abs(repBody1.RealizedGross - 60.0) < 1e-6,
            "multi-tile DepositBody caps each tile group at openingRemaining * share_t (40 vs 60)");
        Check(Math.Abs(bodyState.Remaining + repBody0.RealizedGross + repBody1.RealizedGross - 100.0) < 1e-9,
            "multi-tile DepositBody obeys exact body-level conservation");
        // Fix 5 regression: post-Step-4b MaterialKnowledge refresh runs AFTER all sibling tiles finish debiting,
        // so BOTH the lower tile ID (bt0) and higher tile ID (bt1) record ObservedBand == 0 when exhausted.
        Check(bt0 < bt1, "multi-tile DepositBody fixture has bt0 < bt1 to catch tile-order stale ObservedBand");
        var kBody0 = wBody.MaterialKnowledge.Single(k => k.Society == sB0.Id && k.Source == bodySrcId && k.Tile == bt0);
        var kBody1 = wBody.MaterialKnowledge.Single(k => k.Society == sB1.Id && k.Source == bodySrcId && k.Tile == bt1);
        Check(bodyState.Remaining <= 1e-9 && kBody0.ObservedBand == 0 && kBody1.ObservedBand == 0,
            "exhausted multi-tile DepositBody refreshes ObservedBand == 0 on BOTH lower and higher tile IDs (bt0=" + kBody0.ObservedBand + ", bt1=" + kBody1.ObservedBand + ")");
        Check(Math.Abs(kBody0.SurveyedDays - wBody.Days) < 1e-6 && Math.Abs(kBody1.SurveyedDays - wBody.Days) < 1e-6,
            "exhausted multi-tile DepositBody refreshes SurveyedDays == w.Days on both tiles");
    }

    private static void WoodRegrowthProjectionObservationAndExtraction()
    {
        var w = SmallFixture(true);
        var c0 = w.Camps[0];
        var s0 = w.Societies[0];
        c0.Tile = w.Map.At(4, 6);
        c0.Population = 40;
        c0.PlantFood = 5000;
        int woodTile = w.Map.At(7, 6);
        w.Tiles[woodTile].NaturalVegetationPotential = VegetationTier.High;
        w.Tiles[woodTile].CurrentVegetation = VegetationTier.High;
        ExploreTiles(w, s0, new[] { w.Map.At(5, 6), w.Map.At(6, 6), woodTile });
        AddSurfaceResourceAndKnowledge(w, s0, woodTile, MaterialId.Wood, 200.0, band: 1);
        string woodId = "surface:" + woodTile + ":" + (int)MaterialId.Wood;
        // Simulate previously harvested renewable Wood at day 0 with Remaining = 5 (band 1) out of Initial = 200.
        var woodState = new MaterialSourceState { Id = woodId, Material = MaterialId.Wood, Initial = 200.0, Remaining = 5.0, LastDays = 0 };
        w.MaterialSources.Add(woodState);
        MaterialEconomy.RegisterSourceState(w, woodState);

        // Advance physical clock by 40 years so renewable Wood projects substantial regrowth (> 25 -> band >= 2).
        w.Days = 40.0 * w.Config.DaysPerYear;
        double projected = ExpeditionEconomy.ProjectSurfaceWoodAvailable(w, woodTile, 200.0, w.Days);
        Check(projected > 25.0 && projected <= 200.0 + 1e-6,
            "ProjectSurfaceWoodAvailable projects renewable Wood regrowth cleanly (" + projected.ToString("F2") + ")");

        // M2 carry-forward: ResolveProspecting observes regrown Wood band (>= 2, not stale band 1 from Remaining=5).
        var h = new Hunter { Id = w.NextId++, Player = 0, SocietyId = s0.Id, SourceCamp = c0.Id, Tile = woodTile, Population = 4, CarriedFood = 200 };
        w.Hunters.Add(h);
        var rec1 = new TurnResolver(new PhaseExecution(1)).Resolve(w, new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { new Order(OrderKind.Prospect, h.Id) } }
        });
        var kAfterProspect = w.MaterialKnowledge.Single(k => k.Society == s0.Id && k.Source == woodId && k.Tile == woodTile);
        Check(kAfterProspect.ObservedBand >= 2,
            "ResolveProspecting uses ProjectWoodSource to observe regrown renewable Wood band (>= 2, got " + kAfterProspect.ObservedBand + ")");

        // Now run Step 4b distant Wood extraction: must materialize & project regrowth before debiting (yielding > 5!).
        c0.PlantFood = 5000;
        c0.Inventory.Cloth = 200;
        var rec2 = new TurnResolver(new PhaseExecution(1)).Resolve(w, new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { TargetExpeditionOrder(c0, woodTile, MaterialId.Wood, 25) } }
        });
        var repWood = rec2.ExpeditionReports.Single(r => r.Camp == c0.Id);
        var stateAfter = MaterialEconomy.SourceState(w, woodId);
        Check(repWood.Status == "Completed" && repWood.RealizedGross > 5.0 && repWood.Delivered > 0,
            "Step 4b distant Wood extraction materializes regrowth and extracts > stale 5.0 (got Status=" + repWood.Status + ", Reason=" + repWood.Reason + ", Gross=" + repWood.RealizedGross.ToString("F2") + ")");
        Check(stateAfter.Remaining <= stateAfter.Initial + 1e-8 && Math.Abs(stateAfter.LastDays - w.Days) < 1e-6,
            "distant Wood extraction preserves Remaining <= Initial and LastDays == w.Days");
        Check(rec2.Changes.Any(ch => ch.Tile == woodTile), "distant Wood tile was touched for ecology invariance");
    }

    private static void SameTurnCraftingToolsPotsHousing()
    {
        void VerifySameTurn(MaterialId mat, bool automated)
        {
            var w = SmallFixture(true);
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            c0.Tile = w.Map.At(4, 6);
            c0.Population = 40;
            c0.PlantFood = 5000;
            c0.AnimalFood = 1000;
            c0.AquaticFood = 1000;
            c0.Inventory.HandTools = 0;
            c0.Inventory.Tools = 0;
            c0.Inventory.Pots = 0;
            c0.Inventory.Cloth = 0;
            c0.Inventory.HousingUnits = 0;
            c0.Inventory.HousingMaterial = 0;
            c0.Inventory.Stone = 0;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = 0;
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
            s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
            // Zero local resources anywhere in radius 1!
            w.Resources = CreateTestResources(w);
            int target = w.Map.At(6, 6); // d = 2
            ExploreTiles(w, s0, new[] { w.Map.At(5, 6), target });
            AddSurfaceResourceAndKnowledge(w, s0, target, mat, 1000.0);
            if (mat == MaterialId.Clay || mat == MaterialId.Wood)
            {
                // Give plenty of HandTools (OutputsPerHandTool = 1) so Cloth does not exhaust tool coverage before Housing/Pots craft.
                c0.Inventory.HandTools = 500;
            }
            if (mat == MaterialId.Stone)
            {
                // Give Wood (required alongside Stone for Tools) and Clay so Toolmaking is demanded by active recipes under DemandControl.
                c0.Inventory.Wood = 50;
                c0.Inventory.Clay = 50;
            }

            List<PopulationAssignment> manualAssign = null;
            if (!automated)
            {
                manualAssign = new List<PopulationAssignment>
                {
                    new PopulationAssignment { Role = WorkforceRoles.Toolmaker, Population = 4 },
                    new PopulationAssignment { Role = WorkforceRoles.Potter, Population = 1 },
                    new PopulationAssignment { Role = WorkforceRoles.Builder, Population = 8 },
                    new PopulationAssignment { Role = WorkforceRoles.Weaver, Population = 4 }
                };
            }
            var order = TargetExpeditionOrder(c0, target, mat, 25, automated ? -1 : 0, manualAssign);
            var rec = new TurnResolver(new PhaseExecution(1)).Resolve(w, new Dictionary<int, List<Order>> { { 0, new List<Order> { order } } });
            var rep = rec.ExpeditionReports.Single(r => r.Camp == c0.Id);
            Check(rep.Status == "Completed" && rep.Delivered > 0,
                "same-turn crafting (" + mat + ", auto=" + automated + ") delivered distant material");

            if (mat == MaterialId.Stone)
            {
                double toolsMade = rec.Production.Where(p => p.Camp == c0.Id && (p.Good == CraftGood.Tools || p.Good == CraftGood.HandTools)).Sum(p => p.Output);
                Check(toolsMade > 0, "distant Stone crafts Tools/HandTools on the SAME turn (auto=" + automated + ")");
            }
            else if (mat == MaterialId.Clay)
            {
                double potsMade = rec.Production.Where(p => p.Camp == c0.Id && p.Good == CraftGood.Pots).Sum(p => p.Output);
                double hmMade = rec.Production.Where(p => p.Camp == c0.Id && p.Good == CraftGood.HousingMaterial).Sum(p => p.Output);
                double housingMade = rec.Production.Where(p => p.Camp == c0.Id && p.Good == CraftGood.Housing).Sum(p => p.Output);
                Check(potsMade > 0, "distant Clay crafts Pots on the SAME turn (auto=" + automated + ", deliv=" + rep.Delivered.ToString("F1") + ")");
                Check(housingMade > 0, "distant Clay crafts HousingMaterial -> Housing on the SAME turn via Step 4c PlanHousingMaterials refresh (auto=" + automated + ", deliv=" + rep.Delivered.ToString("F1") + ", pots=" + potsMade.ToString("F1") + ", hm=" + hmMade.ToString("F1") + ", clayLeft=" + c0.Inventory.Clay.ToString("F1") + ")");
            }
            else if (mat == MaterialId.Wood)
            {
                double housingMade = rec.Production.Where(p => p.Camp == c0.Id && p.Good == CraftGood.Housing).Sum(p => p.Output);
                Check(housingMade > 0, "distant Wood crafts HousingMaterial -> Housing on the SAME turn via Step 4c PlanHousingMaterials refresh (auto=" + automated + ", deliv=" + rep.Delivered.ToString("F1") + ")");
            }
        }

        VerifySameTurn(MaterialId.Stone, false);
        VerifySameTurn(MaterialId.Stone, true);
        VerifySameTurn(MaterialId.Clay, false);
        VerifySameTurn(MaterialId.Clay, true);
        VerifySameTurn(MaterialId.Wood, false);
        VerifySameTurn(MaterialId.Wood, true);
    }

    private static void GoodsStorageCompatibility()
    {
        var w = SmallFixture(true);
        w.Config.GoodsStorageEnabled = true;
        var c0 = w.Camps[0];
        var s0 = w.Societies[0];
        c0.Tile = w.Map.At(4, 6);
        c0.Population = 40;
        c0.PlantFood = 5000;
        c0.Inventory.HandTools = 200; // fill finished-goods storage tightly
        c0.Inventory.Cloth = 200;
        c0.Inventory.Pots = 0;
        c0.Inventory.Clay = 0;
        s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
        w.Resources = CreateTestResources(w);
        int clayTile = w.Map.At(6, 6);
        ExploreTiles(w, s0, new[] { w.Map.At(5, 6), clayTile });
        AddSurfaceResourceAndKnowledge(w, s0, clayTile, MaterialId.Clay, 500.0);

        var order = TargetExpeditionOrder(c0, clayTile, MaterialId.Clay, 25, 0,
            new List<PopulationAssignment> { new PopulationAssignment { Role = WorkforceRoles.Potter, Population = 6 } });
        var rec = new TurnResolver(new PhaseExecution(1)).Resolve(w, new Dictionary<int, List<Order>> { { 0, new List<Order> { order } } });
        var rep = rec.ExpeditionReports.Single(r => r.Camp == c0.Id);
        double potsMade = rec.Production.Where(p => p.Camp == c0.Id && p.Good == CraftGood.Pots).Sum(p => p.Output);
        double clayConsumed = potsMade * w.Config.Neolithic.ClayPerPot;
        Check(rep.Status == "Completed" && rep.Delivered > 0, "GoodsStorageEnabled=true permits full raw Clay expedition delivery");
        Check(potsMade > 0 && c0.Inventory.Pots > 0, "GoodsStorageEnabled=true never blocks Pot crafting from delivered Clay");
        Check(Math.Abs(c0.Inventory.Clay + clayConsumed - rep.Delivered) < 1e-6,
            "GoodsStorageEnabled=true destroys zero delivered raw Clay stock");
    }

    private static void ExpeditionHazardMortalityAndConservedDemography()
    {
        WorldState BuildPhysWorld(double hazardRate)
        {
            var w = SmallFixture(true);
            w.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
            w.Config.Expeditions.ExpeditionHazardRatePerYear = hazardRate;
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            c0.Tile = w.Map.At(4, 6);
            c0.Population = 80;
            c0.PlantFood = 8000;
            c0.AnimalFood = 2000;
            c0.Inventory.Cloth = 400;
            c0.Inventory.HousingUnits = 20;
            int target = w.Map.At(6, 6);
            ExploreTiles(w, s0, new[] { w.Map.At(5, 6), target });
            AddSurfaceResourceAndKnowledge(w, s0, target, MaterialId.Stone, 5000.0);
            w.Camps[1].PlantFood = 8000;
            w.Camps[1].Inventory.Cloth = 400;
            return w;
        }

        var wZero = BuildPhysWorld(0.0);
        var wHaz = BuildPhysWorld(0.05);
        int targetTile = wZero.Map.At(6, 6);
        var resolver = new TurnResolver(new PhaseExecution(1));

        int popBefore0 = wZero.Camps.Sum(wZero.LinkedPopulation);
        int popBeforeH = wHaz.Camps.Sum(wHaz.LinkedPopulation);
        var rZero = resolver.Resolve(wZero, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(wZero.Camps[0], targetTile, MaterialId.Stone, 25) } } });
        var rHaz = resolver.Resolve(wHaz, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(wHaz.Camps[0], targetTile, MaterialId.Stone, 25) } } });

        var repZero = rZero.ExpeditionReports.Single(r => r.Camp == wZero.Camps[0].Id);
        var repHaz = rHaz.ExpeditionReports.Single(r => r.Camp == wHaz.Camps[0].Id);
        var demoZero = rZero.Demographics.Single(d => d.Camp == wZero.Camps[0].Id);
        var demoHaz = rHaz.Demographics.Single(d => d.Camp == wHaz.Camps[0].Id);

        Check(repZero.HazardMortalityAdded == 0.0 && demoZero.AdditionalDeaths == 0.0,
            "ExpeditionHazardRatePerYear == 0.0 adds exact 0.0 HazardMortalityAdded and 0.0 AdditionalDeaths");
        double expectedRate = 0.05 * ((double)repHaz.Crew / 80.0);
        Check(Math.Abs(repHaz.HazardMortalityAdded - expectedRate) < 1e-12,
            "ExpeditionHazardRatePerYear == 0.05 records exact proportional HazardMortalityAdded");
        Check(demoHaz.AdditionalDeaths > 0.0 && demoHaz.ContinuousDeaths > demoZero.ContinuousDeaths,
            "positive ExpeditionHazardRatePerYear produces positive AdditionalDeaths and higher ContinuousDeaths");
        Check(wZero.Camps.Sum(wZero.LinkedPopulation) == popBefore0 + rZero.Growth - rZero.Deaths
            && wHaz.Camps.Sum(wHaz.LinkedPopulation) == popBeforeH + rHaz.Growth - rHaz.Deaths,
            "integer demographic ledger is strictly conserved under PhysicalMortalityV1");

        // Multi-turn SaveCodec round-trip with positive hazard stays valid & conserved.
        var reloaded = SaveCodec.Load(SaveCodec.Save(wHaz));
        int popMid = reloaded.Camps.Sum(reloaded.LinkedPopulation);
        var rHaz2 = resolver.Resolve(reloaded, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(reloaded.Camps[0], targetTile, MaterialId.Stone, 25) } } });
        Check(reloaded.Camps.Sum(reloaded.LinkedPopulation) == popMid + rHaz2.Growth - rHaz2.Deaths,
            "multi-turn SaveCodec round-trip with expedition hazard preserves integer population conservation");
    }

    private static void DisabledAndZeroPlanBitIdentity()
    {
        WorldState Build(bool enabled)
        {
            var w = SmallFixture(enabled);
            w.Camps[0].PlantFood = 2000;
            w.Camps[1].PlantFood = 2000;
            w.Resources = CreateTestResources(w);
            w.Resources.Stone[w.Camps[0].Tile] = 200;
            w.Resources.Clay[w.Camps[0].Tile] = 200;
            w.MaterialIndex = null;
            if (enabled)
            {
                w.Camps[0].ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off };
                w.Camps[1].ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off };
            }
            return w;
        }

        var wOff = Build(false);
        var wZeroPlan = Build(true);
        var resolver = new TurnResolver(new PhaseExecution(1));
        var rOff = resolver.Resolve(wOff, new Dictionary<int, List<Order>>());
        var rZero = resolver.Resolve(wZeroPlan, new Dictionary<int, List<Order>>());

        Check(rOff.ExpeditionReports == null, "disabled Expeditions keeps TurnRecord.ExpeditionReports == null");
        Check(rZero.ExpeditionReports == null, "enabled Expeditions with zero active plans keeps TurnRecord.ExpeditionReports == null");
        Check(BitConverter.DoubleToInt64Bits(wOff.Camps[0].Inventory.Stone) == BitConverter.DoubleToInt64Bits(wZeroPlan.Camps[0].Inventory.Stone)
            && BitConverter.DoubleToInt64Bits(wOff.Camps[0].Inventory.Clay) == BitConverter.DoubleToInt64Bits(wZeroPlan.Camps[0].Inventory.Clay)
            && BitConverter.DoubleToInt64Bits(wOff.Camps[0].Food) == BitConverter.DoubleToInt64Bits(wZeroPlan.Camps[0].Food)
            && rOff.Production.Count == rZero.Production.Count
            && rOff.MaterialTransfers.Count == rZero.MaterialTransfers.Count
            && rOff.Demographics[0].FinalReserves == rZero.Demographics[0].FinalReserves,
            "zero-plan fast path is bit-identical to disabled PR #64 baseline");
    }

    private static void DraftPrepareResolveParityStaleTargetAndLegacy()
    {
        // (a) Draft -> Prepare(..., draft) -> Resolve matches Prepare(..., null) -> Resolve bit-identically,
        //     and calling Prepare twice with the same draft never mutates the draft!
        WorldState BuildDraftWorld()
        {
            var w = SmallFixture(true);
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            c0.Tile = w.Map.At(4, 6);
            c0.Population = 40;
            c0.PlantFood = 5000;
            c0.EconomyAutomationTurns = -1;
            int target = w.Map.At(6, 6);
            ExploreTiles(w, s0, new[] { w.Map.At(5, 6), target });
            AddSurfaceResourceAndKnowledge(w, s0, target, MaterialId.Stone, 500);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = target, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25 };
            w.Camps[1].PlantFood = 5000;
            return w;
        }

        var wDirect = BuildDraftWorld();
        var wDraft = BuildDraftWorld();
        var emptyOrders = new Dictionary<int, List<Order>>();
        var draft = TurnPlanner.Draft(wDraft, excludedPlayer: 0);
        var prepDraft1 = TurnPlanner.Prepare(wDraft, emptyOrders, null, new PhaseExecution(1), draft);
        var prepDraft2 = TurnPlanner.Prepare(wDraft, emptyOrders, null, new PhaseExecution(1), draft);
        Check(prepDraft1.ExpeditionPlans.ContainsKey(wDraft.Camps[0].Id) && prepDraft2.ExpeditionPlans.ContainsKey(wDraft.Camps[0].Id),
            "Draft reuse preserves automated Target ExpeditionPlan across repeated Prepare calls");
        Check(prepDraft1.ExpeditionPlans[wDraft.Camps[0].Id].Crew == prepDraft2.ExpeditionPlans[wDraft.Camps[0].Id].Crew
            && !ReferenceEquals(prepDraft1.ExpeditionPlans[wDraft.Camps[0].Id], prepDraft2.ExpeditionPlans[wDraft.Camps[0].Id]),
            "Draft reuse clones ExpeditionPlan cleanly without mutating cached draft");

        var prepDirect = TurnPlanner.Prepare(wDirect, emptyOrders, null, new PhaseExecution(1), null);
        var resolver = new TurnResolver(new PhaseExecution(1));
        resolver.Resolve(wDirect, prepDirect);
        resolver.Resolve(wDraft, prepDraft1);
        Check(SaveCodec.Fingerprint(wDirect) == SaveCodec.Fingerprint(wDraft),
            "Draft -> Prepare(..., draft) -> Resolve matches Prepare(..., null) -> Resolve bit-identically");

        // (b) Stale saved Target on manual camp (Pottery decayed out of range) downgrades cleanly via SanitizePolicy;
        //     relocating camp with legal Target cancels WITHOUT downgrading saved policy.
        var wStale = SmallFixture(true);
        var cStale = wStale.Camps[0];
        var sStale = wStale.Societies[0];
        cStale.Tile = wStale.Map.At(4, 6);
        cStale.Population = 40;
        cStale.PlantFood = 5000;
        cStale.EconomyAutomationTurns = 0;
        int d5 = wStale.Map.At(9, 6); // d = 5, requires Pottery, but Pots == 0!
        ExploreTiles(wStale, sStale, new[] { wStale.Map.At(5, 6), wStale.Map.At(6, 6), wStale.Map.At(7, 6), wStale.Map.At(8, 6), d5 });
        AddSurfaceResourceAndKnowledge(wStale, sStale, d5, MaterialId.Stone, 500);
        cStale.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = d5, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25 };
        var rStale = resolver.Resolve(wStale, new Dictionary<int, List<Order>>());
        Check(cStale.ExpeditionPolicy.Mode == ExpeditionMode.Automatic && cStale.ExpeditionPolicy.TargetTile == -1,
            "stale out-of-range saved Target on manual camp is downgraded cleanly via SanitizePolicy");
        Check(rStale.ExpeditionReports != null && rStale.ExpeditionReports.Any(r => r.Camp == cStale.Id && r.Status == "Cancelled"),
            "stale saved Target emits explicit Cancelled report without crashing");

        var wMove = SmallFixture(true);
        var cMove = wMove.Camps[0];
        var sMove = wMove.Societies[0];
        cMove.Tile = wMove.Map.At(4, 6);
        cMove.Population = 40;
        cMove.PlantFood = 5000;
        cMove.IsVillage = false;
        int d3 = wMove.Map.At(7, 6);
        ExploreTiles(wMove, sMove, new[] { wMove.Map.At(5, 6), wMove.Map.At(6, 6), d3 });
        AddSurfaceResourceAndKnowledge(wMove, sMove, d3, MaterialId.Stone, 500);
        cMove.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = d3, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25 };
        var rMove = resolver.Resolve(wMove, new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { new Order(OrderKind.Move, cMove.Id, destination: wMove.Map.At(4, 5)) } }
        });
        Check(cMove.ExpeditionPolicy.Mode == ExpeditionMode.Target && cMove.ExpeditionPolicy.TargetTile == d3,
            "relocating camp preserves its legal saved Target policy while cancelling this turn's expedition");
        Check(rMove.ExpeditionReports != null && rMove.ExpeditionReports.Any(r => r.Camp == cMove.Id && r.Status == "Cancelled"),
            "relocating camp emits Cancelled report");

        // (c) EconomicAllocationStrategy.Legacy camp with Mode == Target executes Perform Expedition cleanly.
        var wLeg = BuildDraftWorld();
        wLeg.Config.EconomicAllocation = EconomicAllocationStrategy.Legacy;
        var rLeg = resolver.Resolve(wLeg, new Dictionary<int, List<Order>>());
        var repLeg = rLeg.ExpeditionReports.Single(r => r.Camp == wLeg.Camps[0].Id);
        Check(repLeg.Status == "Completed" && repLeg.Delivered > 0 && wLeg.Camps[0].Inventory.Stone >= repLeg.Delivered - 1e-9,
            "EconomicAllocationStrategy.Legacy camp executes Perform Expedition cleanly");
    }

    private static void M3SaveLoadAndFourWorkerReversedDeterminism()
    {
        WorldState BuildScenario()
        {
            var w = SmallFixture(true);
            w.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
            w.Config.Expeditions.ExpeditionHazardRatePerYear = 0.02;
            w.PlayerCount = 3;
            w.Config.Players = 3;
            var s0 = w.Societies[0];
            var s1 = w.Societies[1];
            var s2 = new Society { Id = 3, Player = 2, Technology = Technology.Cultivation, Memory = new ContactMemory(w.Config.Width) };
            s2.Technologies[(int)Technology.Cultivation] = true;
            s2.Progression.Era = Era.Neolithic;
            w.Societies.Add(s2);

            s0.Technologies[(int)Technology.Watercraft] = true;
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s1.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s1.NeolithicTechnologies.Add(NeolithicTech.Construction);
            s2.NeolithicTechnologies.Add(NeolithicTech.Construction);

            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(4, 6); c0.Population = 44; c0.PlantFood = 6000; c0.AnimalFood = 1000;
            c0.Inventory.Pots = 6; c0.Inventory.Cloth = 200; c0.EconomyAutomationTurns = -1;
            var c1 = w.Camps[1];
            c1.Tile = w.Map.At(10, 6); c1.Population = 36; c1.PlantFood = 6000; c1.AnimalFood = 1000;
            c1.Inventory.Pots = 4; c1.Inventory.Cloth = 200; c1.EconomyAutomationTurns = -1;
            var c2 = new Camp { Id = 12, Player = 2, SocietyId = s2.Id, Tile = w.Map.At(14, 10), Population = 32, IsVillage = true, PlantFood = 6000, AnimalFood = 1000, EconomyAutomationTurns = 0 };
            c2.Inventory.Cloth = 200;
            c2.Bind(s2);
            w.Camps.Add(c2);

            // Shallows tile between c0 (4,6) and shared stone (7,6) at (5,6)
            int shallow = w.Map.At(5, 6);
            w.Tiles[shallow].Elevation = 0.45f;
            w.Tiles[shallow].ElevationLevel = 0;
            w.Tiles[shallow].WaterBody = WaterKind.Saltwater;
            w.Tiles[shallow].FreshwaterSource = FreshwaterSource.None;
            w.Tiles[shallow].Freshwater = 0;
            w.Tiles[shallow].Terrain = Terrain.Shallows;
            for (int s = 0; s < 4; s++) { w.Tiles[shallow].Seasons[s].MaxFreshwater = 0; w.Tiles[shallow].Seasons[s].AccessibleFreshwater = 0; }

            int sharedStone = w.Map.At(7, 6); // d=3 from c0 (via Shallows) and d=3 from c1
            int distantWood = w.Map.At(17, 10); // d=3 from c2
            w.Resources = CreateTestResources(w);
            ExploreTiles(w, s0, new[] { shallow, w.Map.At(6, 6), sharedStone });
            ExploreTiles(w, s1, new[] { w.Map.At(9, 6), w.Map.At(8, 6), sharedStone });
            ExploreTiles(w, s2, new[] { w.Map.At(15, 10), w.Map.At(16, 10), distantWood });

            AddSurfaceResourceAndKnowledge(w, s0, sharedStone, MaterialId.Stone, 220.0);
            w.MaterialKnowledge.Add(new MaterialKnowledge { Society = s1.Id, Source = "surface:" + sharedStone + ":" + (int)MaterialId.Stone, Tile = sharedStone, Material = MaterialId.Stone, DiscoveredDays = 0, SurveyedDays = 0, ObservedBand = 3 });
            AddSurfaceResourceAndKnowledge(w, s2, distantWood, MaterialId.Wood, 300.0);
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            Ownership.Bind(w);
            return w;
        }

        Dictionary<int, List<Order>> OrdersFor(WorldState w)
        {
            int sharedStone = w.Map.At(7, 6);
            int distantWood = w.Map.At(17, 10);
            return new Dictionary<int, List<Order>>
            {
                { 0, new List<Order> { TargetExpeditionOrder(w.Camps[0], sharedStone, MaterialId.Stone, 25, -1) } },
                { 1, new List<Order> { TargetExpeditionOrder(w.Camps[1], sharedStone, MaterialId.Stone, 25, -1) } },
                { 2, new List<Order> { TargetExpeditionOrder(w.Camps[2], distantWood, MaterialId.Wood, 25, 0, new List<PopulationAssignment> { new PopulationAssignment { Role = WorkforceRoles.Builder, Population = 6 } }) } }
            };
        }

        var wSeq = BuildScenario();
        var wPar = BuildScenario();
        var wSave = BuildScenario();

        var seqResolver = new TurnResolver(new PhaseExecution(1));
        var parResolver = new TurnResolver(new PhaseExecution(4, 1, reversePartitions: true, parallelThreshold: 1));
        var saveResolver = new TurnResolver(new PhaseExecution(1));

        for (int turn = 0; turn < 2; turn++)
        {
            seqResolver.Resolve(wSeq, OrdersFor(wSeq));
            parResolver.Resolve(wPar, OrdersFor(wPar));
            saveResolver.Resolve(wSave, OrdersFor(wSave));
            if (turn == 0)
                wSave = SaveCodec.Load(SaveCodec.Save(wSave));
        }

        string fpSeq = SaveCodec.Fingerprint(wSeq);
        string fpPar = SaveCodec.Fingerprint(wPar);
        string fpSave = SaveCodec.Fingerprint(wSave);
        Check(fpSeq == fpPar, "1-worker vs 4-worker reversed PhaseExecution determinism matches exact Fingerprint with M3 active");
        Check(fpSeq == fpSave, "mid-run SaveCodec round-trip continuation matches continuous run Fingerprint with M3 active");
        Check(wSeq.History[0].ExpeditionReports != null && wSeq.History[0].ExpeditionReports.Count == 3,
            "M3 determinism scenario persisted canonical ExpeditionReports for all 3 camps");
    }

    private static void ReachableKnownCostsHopCapAndMirrorSymmetryRegression()
    {
        WorldState BuildMirror(bool northDetour, double rugScale)
        {
            var w = SmallFixture(true);
            w.Config.Expeditions.BaseExpeditionRange = 4;
            w.Config.Expeditions.RuggednessTravelScale = rugScale;
            w.Config.HunterMovement = 2;
            w.Config.WaterMovement = 1;
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            c0.Tile = w.Map.At(4, 6);
            c0.Population = 40;
            c0.PlantFood = 5000;
            c0.Inventory.Pots = 0; // EffectiveRange == 4
            s0.Technologies[(int)Technology.Watercraft] = true;
            w.Camps[1].Tile = w.Map.At(20, 14);
            w.Camps[1].PlantFood = 5000;

            // Block every tile with Peak except the two explicit corridors:
            //   4-hop Shallows path (legal): (4,6) -> s1(5,6) -> s2(6,6) -> v(7,6) -> z(8,6)
            //   5-hop Land detour (illegal at BaseExpeditionRange = 4):
            //     North (a3 < v): (4,6) -> (5,5) -> (6,5) -> a3(7,5) -> v(7,6) -> z(8,6)
            //     South (v < a3): (4,6) -> (4,7) -> (5,7) -> a3(6,7) -> v(7,6) -> z(8,6)
            for (int i = 0; i < w.Tiles.Length; i++)
            {
                if (i == c0.Tile || i == w.Camps[1].Tile) continue;
                w.Tiles[i].Elevation = 0.90f;
                w.Tiles[i].ElevationLevel = 10;
                w.Tiles[i].Terrain = Terrain.Mountain;
            }

            int s1 = w.Map.At(5, 6);
            int s2 = w.Map.At(6, 6);
            int v = w.Map.At(7, 6);
            int z = w.Map.At(8, 6);
            int[] detour = northDetour
                ? new[] { w.Map.At(5, 5), w.Map.At(6, 5), w.Map.At(7, 5) }
                : new[] { w.Map.At(4, 7), w.Map.At(5, 7), w.Map.At(6, 7) };

            void MakeShallows(int t)
            {
                w.Tiles[t].Elevation = 0.45f;
                w.Tiles[t].ElevationLevel = 0;
                w.Tiles[t].WaterBody = WaterKind.Saltwater;
                w.Tiles[t].FreshwaterSource = FreshwaterSource.None;
                w.Tiles[t].Freshwater = 0;
                w.Tiles[t].Terrain = Terrain.Shallows;
                for (int s = 0; s < 4; s++) { w.Tiles[t].Seasons[s].MaxFreshwater = 0; w.Tiles[t].Seasons[s].AccessibleFreshwater = 0; }
            }
            void MakeLand(int t)
            {
                w.Tiles[t].Elevation = 0.52f;
                w.Tiles[t].ElevationLevel = 2;
                w.Tiles[t].WaterBody = WaterKind.None;
                w.Tiles[t].Terrain = Terrain.Grassland;
            }

            MakeShallows(s1);
            MakeShallows(s2);
            MakeLand(v);
            MakeLand(z);
            for (int i = 0; i < detour.Length; i++) MakeLand(detour[i]);

            var known = new List<int> { c0.Tile, s1, s2, v, z };
            known.AddRange(detour);
            ExploreTiles(w, s0, known);
            AddSurfaceResourceAndKnowledge(w, s0, z, MaterialId.Stone, 1000.0);
            return w;
        }

        foreach (double rugScale in new[] { 0.0, 0.5 })
        {
            var wNorth = BuildMirror(true, rugScale);
            var wSouth = BuildMirror(false, rugScale);
            int v = wNorth.Map.At(7, 6);
            int z = wNorth.Map.At(8, 6);
            int a3North = wNorth.Map.At(7, 5);
            int a3South = wSouth.Map.At(6, 7);
            Check(a3North < v && v < a3South, "North/South mirror layout brackets v in tile-ID order (a3North < v < a3South)");

            var routesN = ExpeditionEconomy.ReachableKnownCosts(wNorth, wNorth.Camps[0]);
            var routesS = ExpeditionEconomy.ReachableKnownCosts(wSouth, wSouth.Camps[0]);
            Check(routesN.ContainsKey(z) && routesS.ContainsKey(z), "z is reachable in 4 hops via Shallows on both mirrors");
            Check(routesN[z].Distance == 4 && routesS[z].Distance == 4, "z reports exact Distance == 4 on both mirrors");
            if (rugScale == 0.0)
            {
                // 4-hop Shallows path costs 2 + 2 + 1 + 1 = 6.0; the illegal 5-hop land detour (cost 5.0) MUST NOT leak!
                Check(Math.Abs(routesN[z].EffectiveDistance - 6.0) < 1e-9 && Math.Abs(routesS[z].EffectiveDistance - 6.0) < 1e-9,
                    "5-hop land detour cannot cascade past BaseExpeditionRange=4 (N=" + routesN[z].EffectiveDistance.ToString("F4") + ", S=" + routesS[z].EffectiveDistance.ToString("F4") + ")");
            }
            Check(BitConverter.DoubleToInt64Bits(routesN[z].EffectiveDistance) == BitConverter.DoubleToInt64Bits(routesS[z].EffectiveDistance),
                "North and South mirror maps yield bit-identical EffectiveDistance (rugScale=" + rugScale + ")");

            var resolver = new TurnResolver(new PhaseExecution(1));
            var rN = resolver.Resolve(wNorth, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(wNorth.Camps[0], z, MaterialId.Stone, 25) } } });
            var rS = resolver.Resolve(wSouth, new Dictionary<int, List<Order>> { { 0, new List<Order> { TargetExpeditionOrder(wSouth.Camps[0], z, MaterialId.Stone, 25) } } });
            var repN = rN.ExpeditionReports.Single(r => r.Camp == wNorth.Camps[0].Id);
            var repS = rS.ExpeditionReports.Single(r => r.Camp == wSouth.Camps[0].Id);
            Check(repN.Distance == repS.Distance
                && BitConverter.DoubleToInt64Bits(repN.EffectiveDistance) == BitConverter.DoubleToInt64Bits(repS.EffectiveDistance)
                && BitConverter.DoubleToInt64Bits(repN.Delivered) == BitConverter.DoubleToInt64Bits(repS.Delivered)
                && BitConverter.DoubleToInt64Bits(repN.ProvisionFood) == BitConverter.DoubleToInt64Bits(repS.ProvisionFood),
                "North and South mirror maps yield bit-identical Distance, EffectiveDistance, ProvisionFood, and Delivered (rugScale=" + rugScale + ", N=" + repN.Delivered.ToString("F4") + ", S=" + repS.Delivered.ToString("F4") + ")");
        }
    }

    private static void CultivatedUnharvestedWoodTileNoDuplicateSourceStateRegression()
    {
        var w = SmallFixture(true);
        var c0 = w.Camps[0];
        var s0 = w.Societies[0];
        c0.Tile = w.Map.At(4, 6);
        c0.Population = 40;
        c0.PlantFood = 5000;
        c0.Inventory.Cloth = 200;
        int woodTile = w.Map.At(7, 6); // d = 3
        w.Tiles[woodTile].NaturalVegetationPotential = VegetationTier.High;
        w.Tiles[woodTile].CurrentVegetation = VegetationTier.High;
        w.Tiles[woodTile].CultivationCapital = 0.25f;
        w.Tiles[woodTile].Cultivation = (float)CultivationEconomy.Intensity(w.Config, 0.25);
        ExploreTiles(w, s0, new[] { w.Map.At(5, 6), w.Map.At(6, 6), woodTile });
        AddSurfaceResourceAndKnowledge(w, s0, woodTile, MaterialId.Wood, 30.0);
        string woodId = "surface:" + woodTile + ":" + (int)MaterialId.Wood;
        Check(w.MaterialSources.Count(s => s.Id == woodId) == 0,
            "cultivated distant Wood tile starts with no prior MaterialSourceState");

        double expectedOpening = ExpeditionEconomy.ProjectSurfaceWoodAvailable(w, woodTile, 30.0, w.Days + w.Config.TurnDays);
        var rec = new TurnResolver(new PhaseExecution(1)).Resolve(w, new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { TargetExpeditionOrder(c0, woodTile, MaterialId.Wood, 25) } }
        });
        var rep = rec.ExpeditionReports.Single(r => r.Camp == c0.Id);
        int stateCount = w.MaterialSources.Count(s => s.Id == woodId);
        var state = MaterialEconomy.SourceState(w, woodId);
        Check(stateCount == 1,
            "distant Wood extraction on cultivated unharvested tile creates exactly 1 MaterialSourceState (no duplicate crash, count=" + stateCount + ")");
        Check(rep.RealizedGross > 0 && rep.Delivered > 0,
            "cultivated distant Wood tile extracts and delivers Wood cleanly");
        Check(state != null && Math.Abs(state.Remaining + rep.RealizedGross - expectedOpening) < 1e-6,
            "cultivated distant Wood tile obeys exact stock conservation (rem=" + (state?.Remaining ?? -1).ToString("F4") + ", gross=" + rep.RealizedGross.ToString("F4") + ", exp=" + expectedOpening.ToString("F4") + ")");
        Check(Math.Abs(state.LastDays - w.Days) < 1e-6,
            "cultivated distant Wood state LastDays matches w.Days");
    }

    private static void TypedClothingProtectionNoProtectedFoodRaidingRegression()
    {
        WorldState BuildProbe5C(double aquaticOpening)
        {
            var w = SmallFixture(true);
            w.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
            w.Config.EconomicAllocation = EconomicAllocationStrategy.DemandControl;
            w.Config.ElderKernelSplit = true;
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            s0.Technologies[(int)Technology.AnimalHusbandry] = true;
            s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            c0.Tile = w.Map.At(4, 6);
            c0.Population = 40;
            c0.EconomyAutomationTurns = -1;
            c0.Inventory.Cloth = 0;
            c0.Inventory.AnimalFabric = 0;
            c0.Inventory.Pots = 8;
            c0.CraftingPriorities.AnimalFabric = 0;
            // Zero plant forage on surrounding tiles, high PotentialFood for managed domestic herd AnimalFood harvest.
            foreach (int t in w.Map.Radius(c0.Tile, 2))
            {
                w.Tiles[t].Food = 0;
                w.Tiles[t].PotentialFood = 240;
                for (int s = 0; s < 4; s++) { w.Tiles[t].Seasons[s].MaxFood = 0; w.Tiles[t].Seasons[s].FoodRecoveryPerDay = 0; w.Tiles[t].Seasons[s].MaxPotentialFood = 240; }
            }
            w.Herds.Add(new Herd { Id = w.NextId++, Species = w.Config.Species[0].Id, Tile = c0.Tile, Animals = 200, DomesticCamp = c0.Id });

            double years = w.Config.TurnDays / w.Config.DaysPerYear;
            double exactPlant = c0.Population * w.Config.Neolithic.FabricConsumptionPerPersonTurn * years
                / w.Config.Neolithic.ReferenceTurnYears * w.Config.Neolithic.PlantFoodPerFabricUnit;
            c0.PlantFood = exactPlant;
            c0.AnimalFood = 0;
            c0.AquaticFood = aquaticOpening;

            int target = w.Map.At(6, 6); // d = 2
            ExploreTiles(w, s0, new[] { w.Map.At(5, 6), target });
            AddSurfaceResourceAndKnowledge(w, s0, target, MaterialId.Stone, 1000.0);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = target, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25 };
            w.Camps[1].PlantFood = 5000;
            return w;
        }

        var resolver = new TurnResolver(new PhaseExecution(1));

        // Variant A (exact Probe 5C: AquaticFood = 2.0 < provPerCrew -> zero PlantFood raided, cancels cleanly at Crew = 0).
        var wSmallQ = BuildProbe5C(2.0);
        var prepSmallQ = TurnPlanner.Prepare(wSmallQ, new Dictionary<int, List<Order>>(), null, new PhaseExecution(1));
        Check(!prepSmallQ.ExpeditionPlans.ContainsKey(wSmallQ.Camps[0].Id),
            "Probe 5C (AquaticFood=2.0 < 1-crew prov): cancels cleanly without raiding protected PlantFood");
        var rSmallQ = resolver.Resolve(wSmallQ, prepSmallQ);
        var repSmallQ = rSmallQ.ExpeditionReports.Single(r => r.Camp == wSmallQ.Camps[0].Id);
        Check(repSmallQ.Status == "Cancelled" && repSmallQ.Crew == 0 && repSmallQ.ProvisionFood == 0,
            "Probe 5C (AquaticFood=2.0): emits Cancelled with Crew=0 and zero PlantFood stolen");

        // Variant B (AquaticFood = 10.0 >= 2-crew prov -> scales crew cleanly to free AquaticFood, PaymentParts[0] == 0, zero VerifyFoodMargin clawback).
        var wMidQ = BuildProbe5C(10.0);
        var prepMidQ = TurnPlanner.Prepare(wMidQ, new Dictionary<int, List<Order>>(), null, new PhaseExecution(1));
        Check(prepMidQ.ExpeditionPlans.TryGetValue(wMidQ.Camps[0].Id, out var planMidQ) && planMidQ.Crew > 0,
            "Probe 5C (AquaticFood=10.0): scales crew cleanly to free opening AquaticFood");
        Check(planMidQ.PaymentParts[0] == 0.0 && planMidQ.PaymentParts[1] == 0.0 && planMidQ.PaymentParts[2] <= 10.0 + 1e-9,
            "Probe 5C (AquaticFood=10.0): PaymentParts[0] == 0 (zero protected PlantFood raided, paid purely from AquaticFood)");
        var rMidQ = resolver.Resolve(wMidQ, prepMidQ);
        var repMidQ = rMidQ.ExpeditionReports.Single(r => r.Camp == wMidQ.Camps[0].Id);
        Check(repMidQ.Status == "Completed" && repMidQ.Crew == planMidQ.Crew && repMidQ.RefundedFood <= 1e-9,
            "Probe 5C (AquaticFood=10.0): completes at planned crew with zero retroactive VerifyFoodMargin clawback (Crew=" + repMidQ.Crew + ", Refund=" + repMidQ.RefundedFood.ToString("F4") + ")");
    }

    private static void OpenAuthoritativeNeedsAndPreKernelClothingRoutesRegression()
    {
        var resolver = new TurnResolver(new PhaseExecution(1));

        // Case 3A: Mobile herding camp with PortableShelterFabricNeed (AnimalTextileNeedApplies) + AquaticFood surplus.
        // openingAnimal < need.AnimalClothingFeedstock -> PaymentParts[1] MUST be 0.0 (zero AnimalFood touched).
        var w3A = SmallFixture(true);
        w3A.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
        w3A.Config.EconomicAllocation = EconomicAllocationStrategy.DemandControl;
        w3A.Config.ElderKernelSplit = true;
        w3A.Config.AnimalTextileNeedFirst = true;
        var c3A = w3A.Camps[0];
        var s3A = w3A.Societies[0];
        s3A.Technologies[(int)Technology.AnimalHusbandry] = true;
        s3A.NeolithicTechnologies.Add(NeolithicTech.Pottery);
        c3A.Tile = w3A.Map.At(4, 6);
        c3A.IsVillage = false;
        c3A.Population = 60;
        c3A.EconomyAutomationTurns = -1;
        c3A.Inventory.LightHousingUnits = 1;
        c3A.Inventory.HousingUnits = 0;
        c3A.Inventory.Cloth = 0;
        c3A.Inventory.AnimalFabric = 0;
        c3A.Inventory.Pots = 10;
        c3A.CraftingPriorities.Cloth = 0;
        c3A.PlantFood = 0;
        c3A.AnimalFood = 65.0;
        c3A.AquaticFood = 5000.0;
        foreach (int t in w3A.Map.Radius(c3A.Tile, 2))
        {
            w3A.Tiles[t].Food = 0;
            for (int s = 0; s < 4; s++) { w3A.Tiles[t].Seasons[s].MaxFood = 0; w3A.Tiles[t].Seasons[s].FoodRecoveryPerDay = 0; }
        }
        w3A.Herds.Add(new Herd { Id = w3A.NextId++, Species = w3A.Config.Species[0].Id, Tile = c3A.Tile, Animals = 1, DomesticCamp = c3A.Id });
        int target3A = w3A.Map.At(6, 6);
        ExploreTiles(w3A, s3A, new[] { w3A.Map.At(5, 6), target3A });
        AddSurfaceResourceAndKnowledge(w3A, s3A, target3A, MaterialId.Stone, 1000.0);
        c3A.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = target3A, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25 };
        w3A.Camps[1].PlantFood = 5000;

        var prep3A = TurnPlanner.Prepare(w3A, new Dictionary<int, List<Order>>(), null, new PhaseExecution(1));
        var need3A = prep3A.Needs[c3A.Id];
        Check(NeolithicProduction.AnimalTextileNeedApplies(w3A, c3A) && need3A.AnimalClothingFeedstock > 65.0,
            "Case 3A fixture activates AnimalTextileNeedApplies with AnimalClothingFeedstock > openingAnimal (need=" + need3A.AnimalClothingFeedstock.ToString("F2") + ")");
        Check(prep3A.ExpeditionPlans.TryGetValue(c3A.Id, out var plan3A) && plan3A.Crew > 0,
            "Case 3A plans full expedition funded by AquaticFood surplus");
        Check(plan3A.ProtectedAnimalFood >= need3A.AnimalClothingFeedstock - 1e-6 && plan3A.PaymentParts[1] == 0.0,
            "Case 3A protects PortableShelterFabricNeed so PaymentParts[1] == 0.0 (protA=" + plan3A.ProtectedAnimalFood.ToString("F2") + ", payA=" + plan3A.PaymentParts[1].ToString("F4") + ")");
        var r3A = resolver.Resolve(w3A, prep3A);
        var rep3A = r3A.ExpeditionReports.Single(r => r.Camp == c3A.Id);
        Check(rep3A.Status == "Completed" && rep3A.Delivered > 0,
            "Case 3A completes expedition cleanly using AquaticFood without touching protected AnimalFood");

        // Case 3B: Weaving + AnimalHusbandry where PlantFood < AnimalFood yet DemandControl picks Cloth + AquaticFood surplus.
        WorldState BuildCase3B(double plantOpening)
        {
            var w = SmallFixture(true);
            w.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
            w.Config.EconomicAllocation = EconomicAllocationStrategy.DemandControl;
            w.Config.ElderKernelSplit = true;
            var c = w.Camps[0];
            var s = w.Societies[0];
            s.Technologies[(int)Technology.AnimalHusbandry] = true;
            s.NeolithicTechnologies.Add(NeolithicTech.Weaving);
            s.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            c.Tile = w.Map.At(4, 6);
            c.Population = 100;
            c.EconomyAutomationTurns = -1;
            c.Inventory.Cloth = 0.01; // plantTextileCapital -> DemandControl selects Cloth despite PlantFood < AnimalFood
            c.Inventory.AnimalFabric = 0;
            c.Inventory.Pots = 20;
            c.PlantFood = plantOpening;
            c.AnimalFood = 250.0;
            c.AquaticFood = 8300.0;
            int target = w.Map.At(6, 6);
            ExploreTiles(w, s, new[] { w.Map.At(5, 6), target });
            AddSurfaceResourceAndKnowledge(w, s, target, MaterialId.Stone, 1000.0);
            c.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = target, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25 };
            w.Camps[1].PlantFood = 5000;
            return w;
        }

        // Subcase 3B-1: PlantFood (150) < need.PlantClothingFeedstock (~162) < AnimalFood (250) -> PaymentParts[0] == 0.0!
        var w3BExact = BuildCase3B(150.0);
        var prep3BExact = TurnPlanner.Prepare(w3BExact, new Dictionary<int, List<Order>>(), null, new PhaseExecution(1));
        var need3BExact = prep3BExact.Needs[w3BExact.Camps[0].Id];
        var plan3BExact = prep3BExact.ExpeditionPlans[w3BExact.Camps[0].Id];
        Check(need3BExact.ProtectedClothing && need3BExact.PlantClothingFeedstock > 150.0,
            "Case 3B-1 selects Cloth route with PlantClothingFeedstock > 150 (need=" + need3BExact.PlantClothingFeedstock.ToString("F2") + ")");
        Check(plan3BExact.ProtectedPlantFood >= need3BExact.PlantClothingFeedstock - 1e-6 && plan3BExact.PaymentParts[0] == 0.0,
            "Case 3B-1 aligns plan.ProtectedPlantFood with DemandControl Cloth route so PaymentParts[0] == 0.0 (protP=" + plan3BExact.ProtectedPlantFood.ToString("F2") + ", payP=" + plan3BExact.PaymentParts[0].ToString("F4") + ")");
        var r3BExact = resolver.Resolve(w3BExact, prep3BExact);
        Check(r3BExact.ExpeditionReports.Single(r => r.Camp == w3BExact.Camps[0].Id).Status == "Completed",
            "Case 3B-1 resolves cleanly without touching protected PlantFood");

        // Subcase 3B-2: PlantFood (199.99) < AnimalFood (250.0), PlantFood > need.PlantClothingFeedstock -> remaining PlantFood >= need.PlantClothingFeedstock.
        var w3BSpare = BuildCase3B(199.99);
        var prep3BSpare = TurnPlanner.Prepare(w3BSpare, new Dictionary<int, List<Order>>(), null, new PhaseExecution(1));
        var need3BSpare = prep3BSpare.Needs[w3BSpare.Camps[0].Id];
        var plan3BSpare = prep3BSpare.ExpeditionPlans[w3BSpare.Camps[0].Id];
        Check(plan3BSpare.ProtectedPlantFood >= need3BSpare.PlantClothingFeedstock - 1e-6
            && 199.99 - plan3BSpare.PaymentParts[0] >= need3BSpare.PlantClothingFeedstock - 1e-6,
            "Case 3B-2 never touches protected PlantFood (remP=" + (199.99 - plan3BSpare.PaymentParts[0]).ToString("F2") + " >= need=" + need3BSpare.PlantClothingFeedstock.ToString("F2") + ")");

        // Direct Open guard check: even if a prepared ExpeditionPlan has stale ProtectedPlantFood = 0 and PaymentParts = [prov, 0, 0],
        // Open MUST reject usePlannedParts against authoritative prepared.Needs.PlantClothingFeedstock and pay from AquaticFood!
        var wOpenGuard = BuildCase3B(150.0);
        var prepOpenGuard = TurnPlanner.Prepare(wOpenGuard, new Dictionary<int, List<Order>>(), null, new PhaseExecution(1));
        var pGuard = prepOpenGuard.ExpeditionPlans[wOpenGuard.Camps[0].Id];
        pGuard.ProtectedPlantFood = 0;
        pGuard.PaymentParts = new[] { pGuard.ProvisionFood, 0.0, 0.0 };
        var openRec = new TurnRecord { StartDays = wOpenGuard.Days, Duration = prepOpenGuard.Horizon.Days };
        ExpeditionEconomy.Open(wOpenGuard, prepOpenGuard, openRec);
        var rtGuard = wOpenGuard.Camps[0].ExpeditionRuntime;
        Check(rtGuard != null && rtGuard.PaymentParts[0] == 0.0 && Math.Abs(wOpenGuard.Camps[0].PlantFood - 150.0) < 1e-9,
            "ExpeditionEconomy.Open rejects stale usePlannedParts that would violate authoritative prepared.Needs.PlantClothingFeedstock");
    }

    private static void RelocatingAutomatedMobileCampNoPhantomReservationRegression()
    {
        var w = SmallFixture(true);
        w.Config.EconomicAllocation = EconomicAllocationStrategy.DemandControl;
        var c0 = w.Camps[0];
        var s0 = w.Societies[0];
        s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
        s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
        c0.Tile = w.Map.At(4, 6);
        c0.IsVillage = false;
        c0.Population = 40;
        c0.PlantFood = 5000;
        c0.AnimalFood = 1000;
        c0.Inventory.Cloth = 200;
        c0.Inventory.HandTools = 0;
        c0.Inventory.Tools = 0;
        c0.Inventory.Stone = 0;
        c0.Inventory.Wood = 50;
        c0.Inventory.Clay = 50;
        c0.EconomyAutomationTurns = -1;
        w.Resources = CreateTestResources(w); // zero local Stone!
        int moveDest = w.Map.At(4, 5); // legal 1-hex move
        int targetStone = w.Map.At(7, 6); // d=3 from (4,6) AND d=3 from (4,5)
        ExploreTiles(w, s0, new[] { moveDest, w.Map.At(5, 6), w.Map.At(6, 6), w.Map.At(5, 5), w.Map.At(6, 5), targetStone });
        AddSurfaceResourceAndKnowledge(w, s0, targetStone, MaterialId.Stone, 500.0);
        c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = targetStone, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25 };
        w.Camps[1].PlantFood = 5000;

        bool prevCapture = ResolutionMetrics.CaptureDemandAllocations;
        PreparedTurn prepared;
        try
        {
            ResolutionMetrics.CaptureDemandAllocations = true;
            prepared = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>
            {
                { 0, new List<Order> { new Order(OrderKind.Move, c0.Id, destination: moveDest) } }
            }, null, new PhaseExecution(1));
        }
        finally
        {
            ResolutionMetrics.CaptureDemandAllocations = prevCapture;
        }

        Check(prepared.DemandAllocations.TryGetValue(c0.Id, out var alloc) && alloc != null,
            "relocating automated mobile camp produced a DemandControl Allocation");
        Check(alloc.ExpeditionPlan == null,
            "relocating automated mobile camp leaves alloc.ExpeditionPlan == null (zero phantom expedition planning)");
        Check(!prepared.ExpeditionPlans.ContainsKey(c0.Id),
            "relocating automated mobile camp schedules zero active ExpeditionPlan");
        int toolmakers = alloc.Staff.TryGetValue(WorkforceRoles.Toolmaker, out int tm) ? tm : 0;
        Check(toolmakers == 0,
            "relocating automated mobile camp staffs zero phantom Toolmakers against unshipped distant Stone (toolmakers=" + toolmakers + ")");
        var econOrder = prepared.Orders.Single(o => o.Kind == OrderKind.Economy && o.Entity == c0.Id);
        Check(econOrder.Economy.Expedition != null && econOrder.Economy.Expedition.Mode == ExpeditionMode.Target && econOrder.Economy.Expedition.TargetTile == targetStone,
            "relocating automated mobile camp preserves its valid Target ExpeditionPolicy");

        var rec = new TurnResolver(new PhaseExecution(1)).Resolve(w, prepared);
        Check(c0.Tile == moveDest && c0.ExpeditionPolicy.Mode == ExpeditionMode.Target && c0.ExpeditionPolicy.TargetTile == targetStone,
            "relocating automated mobile camp arrives at destination with Target ExpeditionPolicy intact");
        Check(rec.ExpeditionReports != null && rec.ExpeditionReports.Any(r => r.Camp == c0.Id && r.Status == "Cancelled" && r.Reason == "Camp is relocating or abandoning"),
            "relocating automated mobile camp emits clean Cancelled ExpeditionReport");
    }

    private static void KilnSameTurnFiringAndConstructionFromDistantWoodRegression()
    {
        WorldState BuildKilnWoodWorld(bool withExistingKiln, bool withOpeningWood)
        {
            var w = SmallFixture(true);
            w.Config.Kilns = new KilnSettings();
            w.Config.EconomicAllocation = EconomicAllocationStrategy.DemandControl;
            w.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
            w.Config.ElderKernelSplit = true;
            for (int i = 0; i < w.Tiles.Length; i++)
            {
                w.Tiles[i].Food = 600f;
                w.Tiles[i].PotentialFood = 600f;
                for (int s = 0; s < 4; s++)
                {
                    w.Tiles[i].Seasons[s].MaxFood = 600f;
                    w.Tiles[i].Seasons[s].MaxPotentialFood = 600f;
                }
            }

            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            s0.NeolithicTechnologies.AddRange(NeolithicTech.FirstTier);
            s0.NeolithicTechnologies.Add(NeolithicTech.KilnFiring);

            c0.Tile = w.Map.At(4, 6);
            c0.IsVillage = true;
            c0.StationaryTurns = 5;
            c0.Population = 60;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = 50000;
            c0.AnimalFood = 1000;
            c0.AquaticFood = 1000;
            c0.Inventory.HandTools = 200;
            c0.Inventory.Tools = 50;
            c0.Inventory.Cloth = 200;
            c0.Inventory.Pots = 0;
            c0.Inventory.Stone = 0;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = withOpeningWood ? 500.0 : 0.0;
            w.FixedHousing.Add(new FixedHousingStock { CampId = c0.Id, Tile = c0.Tile, Units = 200, LastUpdatedDays = w.Days });

            // Zero local Wood; local Clay at home tile.
            w.Resources = CreateTestResources(w);
            AddSurfaceResourceAndKnowledge(w, s0, c0.Tile, MaterialId.Clay, 1000.0);

            if (!withOpeningWood)
            {
                int distWoodTile = w.Map.At(7, 6); // d = 3
                ExploreTiles(w, s0, new[] { w.Map.At(5, 6), w.Map.At(6, 6), distWoodTile });
                AddSurfaceResourceAndKnowledge(w, s0, distWoodTile, MaterialId.Wood, 2000.0);
                c0.ExpeditionPolicy = new ExpeditionPolicy
                {
                    Mode = ExpeditionMode.Target,
                    TargetTile = distWoodTile,
                    TargetMaterial = MaterialId.Wood,
                    MaxCrewPercent = 25,
                    AllowScouting = true
                };
            }

            if (withExistingKiln)
            {
                w.Kilns = new Dictionary<int, KilnSite>
                {
                    [c0.Tile] = new KilnSite { Camp = c0.Id, Tile = c0.Tile, Capacity = 10.0, LastUpdatedDays = w.Days }
                };
            }

            w.Camps[1].PlantFood = 5000;
            return w;
        }

        var resolver = new TurnResolver(new PhaseExecution(1));

        // Case A: Existing KilnSite + zero local/opening Wood + distant Wood expedition -> same-turn KilnPots (zero deadlock!).
        var wPotsExp = BuildKilnWoodWorld(withExistingKiln: true, withOpeningWood: false);
        var wPotsOpen = BuildKilnWoodWorld(withExistingKiln: true, withOpeningWood: true);
        var prepPotsExp = TurnPlanner.Prepare(wPotsExp, new Dictionary<int, List<Order>>(), null, new PhaseExecution(1));
        var prepPotsOpen = TurnPlanner.Prepare(wPotsOpen, new Dictionary<int, List<Order>>(), null, new PhaseExecution(1));

        Check(prepPotsExp.ProductionOrders.TryGetValue(wPotsExp.Camps[0].Id, out var ordPotsExp)
            && ordPotsExp.Ceiling(CraftGood.KilnPots) > 0,
            "Case A: DemandControl sets positive KilnPots ceiling when distant Wood expedition supplies kiln fuel");
        Check(prepPotsExp.Needs[wPotsExp.Camps[0].Id].Production[CraftGood.KilnPots] > 0,
            "Case A: ComputeNeeds forecasts positive KilnPots matching DemandControl ProductionOrder");

        var recPotsExp = resolver.Resolve(wPotsExp, prepPotsExp);
        var recPotsOpen = resolver.Resolve(wPotsOpen, prepPotsOpen);
        var expRepA = recPotsExp.ExpeditionReports.Single(r => r.Camp == wPotsExp.Camps[0].Id);
        double kilnPotsExp = recPotsExp.Production.Where(p => p.Camp == wPotsExp.Camps[0].Id && p.Good == CraftGood.KilnPots).Sum(p => p.Output);
        double normalPotsExp = recPotsExp.Production.Where(p => p.Camp == wPotsExp.Camps[0].Id && p.Good == CraftGood.Pots).Sum(p => p.Output);
        double kilnPotsOpen = recPotsOpen.Production.Where(p => p.Camp == wPotsOpen.Camps[0].Id && p.Good == CraftGood.KilnPots).Sum(p => p.Output);
        double normalPotsOpen = recPotsOpen.Production.Where(p => p.Camp == wPotsOpen.Camps[0].Id && p.Good == CraftGood.Pots).Sum(p => p.Output);

        Check(expRepA.Status == "Completed" && expRepA.Delivered > 100.0,
            "Case A: distant Wood expedition completes and delivers fuel on Turn 1 (deliv=" + expRepA.Delivered.ToString("F2") + ")");
        Check(kilnPotsExp > 0 && Math.Abs(kilnPotsExp - kilnPotsOpen) < 1e-6 && normalPotsExp == 0 && normalPotsOpen == 0,
            "Case A: distant Wood expedition crafts full same-turn KilnPots matching opening-Wood camp with zero deadlock (exp=" + kilnPotsExp.ToString("F2") + ", open=" + kilnPotsOpen.ToString("F2") + ", normal=" + normalPotsExp.ToString("F2") + ")");
        Check(wPotsExp.Camps[0].Inventory.Pots > 0 && Math.Abs(wPotsExp.Camps[0].Inventory.Pots - wPotsOpen.Camps[0].Inventory.Pots) < 1e-6,
            "Case A: village ends Turn 1 with full kiln-fired Pots inventory matching paired opening-Wood camp");
        TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(wPotsExp)));

        // Case A2: Partial distant Wood fuel (1 crew delivering ~33 Wood at FuelPerPot=2.0 -> ~16.5 KilnPots < 30 potNeed)
        // splits potNeed cleanly between KilnPots and ordinary Pots using exact expWood quantity with zero deadlock.
        var wPotsPartial = BuildKilnWoodWorld(withExistingKiln: true, withOpeningWood: false);
        wPotsPartial.Config.Kilns.FuelPerPot = 2.0;
        wPotsPartial.Camps[0].ExpeditionPolicy.MaxCrewPercent = 2; // 1 crew out of 60
        var recPotsPartial = resolver.Resolve(wPotsPartial, new Dictionary<int, List<Order>>());
        var expRepA2 = recPotsPartial.ExpeditionReports.Single(r => r.Camp == wPotsPartial.Camps[0].Id);
        double kilnPotsPart = recPotsPartial.Production.Where(p => p.Camp == wPotsPartial.Camps[0].Id && p.Good == CraftGood.KilnPots).Sum(p => p.Output);
        double normalPotsPart = recPotsPartial.Production.Where(p => p.Camp == wPotsPartial.Camps[0].Id && p.Good == CraftGood.Pots).Sum(p => p.Output);
        double expectedPartialKiln = expRepA2.Delivered / wPotsPartial.Config.Kilns.FuelPerPot;
        Check(expRepA2.Status == "Completed" && expectedPartialKiln > 1.0 && expectedPartialKiln < kilnPotsOpen - 1.0,
            "Case A2: 1-crew distant Wood expedition delivers partial fuel (deliv=" + expRepA2.Delivered.ToString("F2") + ", fuelPots=" + expectedPartialKiln.ToString("F2") + ", total=" + kilnPotsOpen.ToString("F2") + ")");
        Check(kilnPotsPart > 0 && normalPotsPart > 0
            && Math.Abs(kilnPotsPart - expectedPartialKiln) < 1e-3
            && Math.Abs((kilnPotsPart + normalPotsPart) - kilnPotsOpen) < 1e-3,
            "Case A2: partial distant Wood fuel cleanly crafts both KilnPots and ordinary Pots to full potNeed (kiln=" + kilnPotsPart.ToString("F2") + ", normal=" + normalPotsPart.ToString("F2") + ", total=" + kilnPotsOpen.ToString("F2") + ")");

        // Case B: No existing KilnSite + zero local/opening Wood + distant Wood expedition -> same-turn Turn 1 KilnConstruction!
        var wBuildExp = BuildKilnWoodWorld(withExistingKiln: false, withOpeningWood: false);
        var wBuildOpen = BuildKilnWoodWorld(withExistingKiln: false, withOpeningWood: true);
        var prepBuildExp = TurnPlanner.Prepare(wBuildExp, new Dictionary<int, List<Order>>(), null, new PhaseExecution(1));
        var prepBuildOpen = TurnPlanner.Prepare(wBuildOpen, new Dictionary<int, List<Order>>(), null, new PhaseExecution(1));

        Check(prepBuildExp.ProductionOrders.TryGetValue(wBuildExp.Camps[0].Id, out var ordBuildExp)
            && ordBuildExp.KilnConstruction > 0,
            "Case B: DemandControl authorizes Turn 1 KilnConstruction when distant Wood expedition delivers Wood");

        var recBuildExpT1 = resolver.Resolve(wBuildExp, prepBuildExp);
        var recBuildOpenT1 = resolver.Resolve(wBuildOpen, prepBuildOpen);
        var expRepB = recBuildExpT1.ExpeditionReports.Single(r => r.Camp == wBuildExp.Camps[0].Id);
        double kilnBuiltExpT1 = recBuildExpT1.Production.Where(p => p.Camp == wBuildExp.Camps[0].Id && p.Good == CraftGood.KilnConstruction).Sum(p => p.Output);
        double kilnBuiltOpenT1 = recBuildOpenT1.Production.Where(p => p.Camp == wBuildOpen.Camps[0].Id && p.Good == CraftGood.KilnConstruction).Sum(p => p.Output);

        Check(expRepB.Status == "Completed" && expRepB.Delivered > 100.0,
            "Case B: distant Wood expedition completes and delivers Wood on Turn 1 (deliv=" + expRepB.Delivered.ToString("F2") + ")");
        Check(kilnBuiltExpT1 > 0 && kilnBuiltOpenT1 > 0,
            "Case B: distant Wood expedition builds KilnConstruction on Turn 1 with zero 1-turn delay (expT1=" + kilnBuiltExpT1.ToString("F4") + ", openT1=" + kilnBuiltOpenT1.ToString("F4") + ")");
        Check(wBuildExp.Kilns != null && wBuildExp.Kilns.TryGetValue(wBuildExp.Camps[0].Tile, out var builtSite) && builtSite.Capacity > 0,
            "Case B: Turn 1 KilnConstruction commits a live KilnSite with positive Capacity on Turn 1");
        TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(wBuildExp)));
    }

    private static void MakeSustainableVillageFood(WorldState w, Camp camp, bool cultivate = true)
    {
        foreach (int t in w.Map.Radius(camp.Tile, 1))
        {
            w.Tiles[t].Environment = EnvironmentKind.Temperate;
            w.Tiles[t].Food = 320;
            w.Tiles[t].PotentialFood = 960;
            w.Tiles[t].Freshwater = 240;
            for (int si = 0; si < 4; si++)
            {
                w.Tiles[t].Seasons[si].MaxFood = 320;
                w.Tiles[t].Seasons[si].MaxPotentialFood = 960;
                w.Tiles[t].Seasons[si].MaxFreshwater = 240;
                w.Tiles[t].Seasons[si].AccessibleFreshwater = 240;
                w.Tiles[t].Seasons[si].FoodRecoveryPerDay = 0.06f;
                w.Tiles[t].Seasons[si].BiomassRecoveryPerDay = 0.06f;
                w.Tiles[t].Seasons[si].Habitat = 1.0f;
            }
            if (cultivate)
            {
                w.Tiles[t].CultivationCapital = 0.25;
                w.Tiles[t].CultivationOperator = camp.Id;
            }
        }
    }

    private static void ControlledScarcityWitnessEndToEnd()
    {
        var w = SmallFixture(true);
        w.Config.TurnDays = 365.0 * 5.0;
        w.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
        w.Config.FissionEnabled = false;
        w.Config.TradeEnabled = false;
        w.Config.ImmigrationEnabled = false;

        var s0 = w.Societies[0];
        var c0 = w.Camps[0];
        c0.Tile = w.Map.At(4, 8);
        c0.Population = 36;
        c0.IsVillage = true;
        c0.EconomyAutomationTurns = -1;
        c0.PlantFood = 2400;
        c0.AnimalFood = 400;
        c0.AquaticFood = 200;
        c0.Inventory.Stone = 0;
        c0.Inventory.Clay = 0;
        c0.Inventory.Wood = 80;
        c0.Inventory.HandTools = 0;
        c0.Inventory.Tools = 0;
        c0.Inventory.Pots = 0;
        c0.Inventory.Cloth = 200;
        c0.Inventory.HousingUnits = 0;
        s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
        s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
        s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
        s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
        s0.NeolithicTechnologies.Add(NeolithicTech.Carpentry);
        c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
        s0.Memory = new ContactMemory(w.Config.Width);
        w.MaterialKnowledge.Clear();
        MakeSustainableVillageFood(w, c0, cultivate: true);

        // Keep rival camp far away and well-supplied so it does not interfere.
        var c1 = w.Camps[1];
        c1.Tile = w.Map.At(18, 12);
        c1.Population = 40;
        c1.PlantFood = 8000;
        c1.AnimalFood = 1000;
        c1.AquaticFood = 500;
        c1.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
        MakeSustainableVillageFood(w, c1, cultivate: true);

        // Zero local Stone or Clay anywhere within radius 2 of c0 (local Wood available); place distant Stone & Clay outcrops strictly in fog at d = 3.
        w.Resources = CreateTestResources(w);
        int unit = Math.Max(1, w.Resources.SurfaceUnit);
        ushort rawQty = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(500.0 / unit)));
        w.Resources.Wood[c0.Tile] = rawQty;
        var visible0 = Knowledge.Visible(w, 0);
        int ringOutcrops = 0;
        foreach (int t in w.Map.Radius(c0.Tile, 3))
        {
            if (w.Map.Distance(c0.Tile, t) != 3) continue;
            w.Tiles[t].Relief = Relief.Hills;
            w.Tiles[t].ElevationLevel = 5;
            w.Resources.Stone[t] = rawQty;
            w.Resources.Clay[t] = rawQty;
            ringOutcrops++;
        }
        w.MaterialIndex = null;
        MaterialAccessIndex.For(w).RefreshKnowledge(w);

        Check(ringOutcrops > 0, "WP4 scarcity witness placed distant d=3 Stone/Clay outcrops");
        Check(!visible0.Any(t => w.Resources.SurfaceAccessible(t, MaterialId.Stone) > 0 || w.Resources.SurfaceAccessible(t, MaterialId.Clay) > 0),
            "WP4 scarcity witness Turn 0 has zero visible Stone or Clay (hidden in fog)");
        Check(w.MaterialKnowledge.Count == 0, "WP4 scarcity witness starts with zero MaterialKnowledge (no grants)");
        Check(s0.Memory.Explored.Count == 0, "WP4 scarcity witness starts with zero pre-explored target tiles");

        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);
        bool sawScoutDispatched = false;
        bool sawProspectOrder = false;
        bool sawStoneDiscovery = false;
        bool sawClayDiscovery = false;
        bool sawScoutReturnedAndReintegrated = false;
        bool sawPaidStoneExpedition = false;
        bool sawPaidClayExpedition = false;
        bool sawCraftedTools = false;
        bool sawCraftedPots = false;
        int maxConcurrentScouts = 0;
        int rejectedOrders = 0;

        for (int turn = 0; turn < 16; turn++)
        {
            var ai = AiPlanning.Decide(w, exec);
            var rec = resolver.Resolve(w, ai.Orders, ai.Traces);

            if (rec.Events != null)
                rejectedOrders += rec.Events.Count(ev => ev != null && ev.StartsWith("Rejected ", StringComparison.Ordinal));
            if (rec.Orders != null)
            {
                if (rec.Orders.Any(r => r != null && r.StartsWith("0:Prospect:", StringComparison.Ordinal) && r.EndsWith(":accepted", StringComparison.Ordinal)))
                    sawProspectOrder = true;
                if (rec.Orders.Any(r => r != null && r.StartsWith("0:Reintegrate:", StringComparison.Ordinal) && r.EndsWith(":accepted", StringComparison.Ordinal)))
                    sawScoutReturnedAndReintegrated = true;
            }

            var activeScouts = w.Hunters.Where(h => h.SourceCamp == c0.Id && h.ScoutObjective != ScoutObjective.None).ToList();
            if (activeScouts.Count > maxConcurrentScouts) maxConcurrentScouts = activeScouts.Count;
            if (activeScouts.Count > 0)
            {
                sawScoutDispatched = true;
                Check(activeScouts.All(h => h.ScoutObjective == ScoutObjective.MaterialSearch && !h.EconomicTransitionRecall),
                    "WP4 scarcity witness scout has MaterialSearch objective and never EconomicTransitionRecall");
            }

            if (w.MaterialKnowledge.Any(k => k.Society == s0.Id && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Stone && w.Map.Distance(c0.Tile, k.Tile) >= 2 && k.DiscoveredDays > 0))
                sawStoneDiscovery = true;
            if (w.MaterialKnowledge.Any(k => k.Society == s0.Id && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Clay && w.Map.Distance(c0.Tile, k.Tile) >= 2 && k.DiscoveredDays > 0))
                sawClayDiscovery = true;

            if (rec.ExpeditionReports != null)
            {
                foreach (var rep in rec.ExpeditionReports.Where(r => r.Camp == c0.Id && r.Status == "Completed"))
                {
                    Check(c0.ExpeditionPolicy.Mode == ExpeditionMode.Automatic, "WP4 scarcity witness runs strictly in ExpeditionMode.Automatic");
                    Check(rep.Distance >= 2 && rep.Crew > 0 && rep.ProvisionFood > 0 && rep.TransitLoss > 0 && rep.Delivered > 0,
                        "WP4 scarcity witness paid expedition has distance>=2, crew>0, provisionFood>0, transitLoss>0, delivered>0");
                    if (rep.Material == MaterialId.Stone) sawPaidStoneExpedition = true;
                    if (rep.Material == MaterialId.Clay) sawPaidClayExpedition = true;
                }
            }

            if (rec.Production != null)
            {
                if (rec.Production.Any(p => p.Camp == c0.Id && (p.Good == CraftGood.Tools || p.Good == CraftGood.HandTools) && p.Output > 0))
                    sawCraftedTools = true;
                if (rec.Production.Any(p => p.Camp == c0.Id && (p.Good == CraftGood.Pots || p.Good == CraftGood.KilnPots) && p.Output > 0))
                    sawCraftedPots = true;
            }

            if (sawScoutDispatched && sawProspectOrder && sawStoneDiscovery && sawClayDiscovery
                && sawScoutReturnedAndReintegrated && sawPaidStoneExpedition && sawPaidClayExpedition
                && sawCraftedTools && sawCraftedPots && activeScouts.Count == 0)
                break;
        }

        Check(rejectedOrders == 0, "WP4 scarcity witness emitted zero illegal/rejected orders (rejected=" + rejectedOrders + ")");
        Check(sawScoutDispatched, "WP4 scarcity witness: Native AI dispatched bounded MaterialSearch scout");
        Check(maxConcurrentScouts <= 1, "WP4 scarcity witness: at most 1 concurrent scout per camp (max=" + maxConcurrentScouts + ")");
        Check(sawProspectOrder, "WP4 scarcity witness: scout issued accepted OrderKind.Prospect");
        Check(sawStoneDiscovery && sawClayDiscovery, "WP4 scarcity witness: scout discovered fog-hidden distant Stone and Clay into MaterialKnowledge");
        Check(sawScoutReturnedAndReintegrated, "WP4 scarcity witness: scout safely returned and Reintegrated into home camp");
        Check(sawPaidStoneExpedition, "WP4 scarcity witness: Automatic Perform Expedition fetched distant Stone with paid crew/food/loss");
        Check(sawPaidClayExpedition, "WP4 scarcity witness: Automatic Perform Expedition fetched distant Clay with paid crew/food/loss");
        Check(sawCraftedTools, "WP4 scarcity witness: camp crafted Stone Tools/HandTools from expedition delivery with zero grants");
        Check(sawCraftedPots, "WP4 scarcity witness: camp crafted Clay Pots from expedition delivery with zero grants");
        TurnResolver.Invariants(w);
    }

    private static void ScoutDispatchCapAndSafetyGuards()
    {
        WorldState MakeScarceCampWorld(bool enableExpeditions = true)
        {
            var w = SmallFixture(enableExpeditions);
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(4, 8);
            c0.Population = 48;
            c0.PlantFood = 5000;
            c0.AnimalFood = 1000;
            c0.AquaticFood = 500;
            c0.Inventory.Stone = 0;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = 80;
            c0.Inventory.HandTools = 0;
            c0.Inventory.Tools = 0;
            c0.Inventory.Pots = 0;
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            c0.ExpeditionPolicy = enableExpeditions ? new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 } : null;
            w.Resources = CreateTestResources(w);
            w.MaterialIndex = null;
            return w;
        }

        // Baseline: verify this scarce setup actually dispatches a scout when guards pass.
        {
            var w = MakeScarceCampWorld(true);
            var obs = new AgentObservationBuilder().Build(w, 0);
            var dec = new HeuristicTribePolicy().Decide(obs, w.Camps[0].Mandate);
            var disp = dec.Orders.FirstOrDefault(o => o.Entity == w.Camps[0].Id && o.Kind == OrderKind.Dispatch);
            Check(disp != null && disp.HasScoutMetadata && disp.ScoutObjective == ScoutObjective.MaterialSearch,
                "WP4 guard baseline: scarce camp dispatches MaterialSearch scout");
            Check(OrderRules.Validate(obs, disp) == null, "WP4 guard baseline: scout dispatch is valid under OrderRules");
        }

        // 1. MaxActiveScoutsPerCamp = 1 cap.
        {
            var w = MakeScarceCampWorld(true);
            w.Camps[0].Population = 60;
            w.Hunters.Add(new Hunter
            {
                Id = w.NextId++,
                Player = 0,
                SocietyId = w.Camps[0].SocietyId,
                SourceCamp = w.Camps[0].Id,
                Tile = w.Map.At(5, 8),
                Population = 3,
                ScoutObjective = ScoutObjective.MaterialSearch,
                ScoutTargetTile = w.Map.At(7, 8)
            });
            var obs = new AgentObservationBuilder().Build(w, 0);
            var dec = new HeuristicTribePolicy().Decide(obs, w.Camps[0].Mandate);
            Check(!dec.Orders.Any(o => o.Entity == w.Camps[0].Id && o.Kind == OrderKind.Dispatch),
                "WP4 guard 1: camp with 1 active scout never dispatches a 2nd scout");
        }

        // 2. AllowScouting = false guard.
        {
            var w = MakeScarceCampWorld(true);
            w.Camps[0].ExpeditionPolicy.AllowScouting = false;
            var obs = new AgentObservationBuilder().Build(w, 0);
            var dec = new HeuristicTribePolicy().Decide(obs, w.Camps[0].Mandate);
            Check(!dec.Orders.Any(o => o.Entity == w.Camps[0].Id && o.Kind == OrderKind.Dispatch),
                "WP4 guard 2: AllowScouting=false suppresses scout dispatch");
        }

        // 3. Expeditions == null guard.
        {
            var w = MakeScarceCampWorld(false);
            var obs = new AgentObservationBuilder().Build(w, 0);
            var dec = new HeuristicTribePolicy().Decide(obs, w.Camps[0].Mandate);
            Check(!dec.Orders.Any(o => o.HasScoutMetadata || o.Kind == OrderKind.Prospect),
                "WP4 guard 3: Expeditions==null emits zero scout dispatches and zero Prospect orders");
        }

        // 4. ContactRouteSearch-only non-dispatch guard.
        {
            var w = SmallFixture(true);
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(4, 8);
            c0.Population = 30;
            c0.PlantFood = 5000;
            c0.AnimalFood = 1000;
            c0.AquaticFood = 500;
            c0.Inventory.Stone = 50;
            c0.Inventory.Clay = 50;
            c0.Inventory.Wood = 50;
            c0.Inventory.Tools = 10;
            c0.Inventory.Pots = 10;
            c0.Inventory.Cloth = 100;
            c0.Inventory.HousingUnits = 10;
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            w.Resources = CreateTestResources(w);
            int u = Math.Max(1, w.Resources.SurfaceUnit);
            ushort rich = (ushort)Math.Min(ushort.MaxValue, (int)Math.Round(1000.0 / u));
            w.Resources.Stone[c0.Tile] = rich;
            w.Resources.Clay[c0.Tile] = rich;
            w.Resources.Wood[c0.Tile] = rich;
            w.MaterialIndex = null;
            var obs = new AgentObservationBuilder().Build(w, 0);
            var sObs = obs.Settlements.First(s => s.Id == c0.Id);
            Check(sObs.InformationNeeds.Length > 0 && sObs.InformationNeeds.All(n => n.Kind == InformationNeedKind.ContactRouteSearch),
                "WP4 guard 4: fixture emits ONLY ContactRouteSearch need (count=" + sObs.InformationNeeds.Length + ")");
            var dec = new HeuristicTribePolicy().Decide(obs, c0.Mandate);
            Check(!dec.Orders.Any(o => o.Entity == c0.Id && o.Kind == OrderKind.Dispatch),
                "WP4 guard 4: ContactRouteSearch-only never triggers Native AI scout dispatch");
        }

        // 5. ScoutUrgencyThreshold guard.
        {
            var w = MakeScarceCampWorld(true);
            // Validate allows <= 1.0, so use 0.99 and verify need urgency is below 0.99 when inventory partially covers.
            w.Config.Expeditions.ScoutUrgencyThreshold = 0.99;
            w.Camps[0].Inventory.Stone = 5;
            w.Camps[0].Inventory.Clay = 5;
            w.Camps[0].Inventory.HandTools = 20;
            w.Camps[0].Inventory.Pots = 20;
            w.Camps[0].Inventory.Cloth = 200;
            w.Camps[0].Inventory.HousingUnits = 10;
            var obs = new AgentObservationBuilder().Build(w, 0);
            var sObs = obs.Settlements.First(s => s.Id == w.Camps[0].Id);
            Check(sObs.InformationNeeds.Any(n => n.Kind == InformationNeedKind.MaterialSearch && n.Urgency < 0.99),
                "WP4 guard 5: fixture has sub-threshold MaterialSearch urgency");
            var dec = new HeuristicTribePolicy().Decide(obs, w.Camps[0].Mandate);
            Check(!dec.Orders.Any(o => o.Entity == w.Camps[0].Id && o.Kind == OrderKind.Dispatch),
                "WP4 guard 5: urgency below ScoutUrgencyThreshold suppresses scout dispatch");
        }

        // 6. MinimumCamp + safety margin guard.
        {
            var w = MakeScarceCampWorld(true);
            w.Camps[0].Population = w.Config.MinimumCamp + 2;
            var obs = new AgentObservationBuilder().Build(w, 0);
            var dec = new HeuristicTribePolicy().Decide(obs, w.Camps[0].Mandate);
            Check(!dec.Orders.Any(o => o.Entity == w.Camps[0].Id && o.Kind == OrderKind.Dispatch),
                "WP4 guard 6: Population <= MinimumCamp + safety margin suppresses scout dispatch");
        }

        // 7. CampProvisionReserveTurns food-reserve guard.
        {
            var w = MakeScarceCampWorld(true);
            w.Camps[0].PlantFood = 5;
            w.Camps[0].AnimalFood = 0;
            w.Camps[0].AquaticFood = 0;
            var obs = new AgentObservationBuilder().Build(w, 0);
            var dec = new HeuristicTribePolicy().Decide(obs, w.Camps[0].Mandate);
            Check(!dec.Orders.Any(o => o.Entity == w.Camps[0].Id && o.Kind == OrderKind.Dispatch),
                "WP4 guard 7: camp food below CampProvisionReserveTurns suppresses scout dispatch");
        }

        // 8. Same-turn breakthrough EconomicTransitionRecall isolation + ExpeditionEconomy.Validate invariant.
        {
            var w = SmallFixture(true);
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            s0.Progression.Era = Era.Paleolithic;
            s0.Technology = Technology.None;
            for (int i = 0; i < s0.Technologies.Length; i++) s0.Technologies[i] = false;
            c0.IsVillage = false;
            c0.Population = 48;
            c0.PlantFood = 5000;
            c0.Experience[(int)Domain.Gathering] = w.Config.ExperienceThreshold + 10.0;
            var ordinary = new Hunter
            {
                Id = w.NextId++,
                Player = 0,
                SocietyId = c0.SocietyId,
                SourceCamp = c0.Id,
                Tile = w.Map.At(5, 4),
                Population = 4,
                CarriedFood = 200,
                ScoutObjective = ScoutObjective.None
            };
            w.Hunters.Add(ordinary);
            var scoutDispatch = new Order(OrderKind.Dispatch, c0.Id, population: 3)
            {
                HasScoutMetadata = true,
                ScoutObjective = ScoutObjective.MaterialSearch,
                ScoutTargetTile = w.Map.At(7, 4),
                ScoutHomeReturn = false
            };
            var submitted = new Dictionary<int, List<Order>> { [0] = new List<Order> { scoutDispatch } };
            new TurnResolver(new PhaseExecution(1)).Resolve(w, submitted);

            Check(c0.Technology != Technology.None, "WP4 guard 8: same-turn Paleolithic breakthrough triggered");
            var ordAfter = w.Hunters.FirstOrDefault(h => h.Id == ordinary.Id);
            var scoutAfter = w.Hunters.FirstOrDefault(h => h.Id != ordinary.Id && h.SourceCamp == c0.Id);
            Check(ordAfter != null && ordAfter.EconomicTransitionRecall,
                "WP4 guard 8: pre-existing ordinary hunter received EconomicTransitionRecall on breakthrough");
            Check(scoutAfter != null && scoutAfter.ScoutObjective == ScoutObjective.MaterialSearch && !scoutAfter.EconomicTransitionRecall,
                "WP4 guard 8: scout dispatched on breakthrough turn has ScoutObjective set and EconomicTransitionRecall == false");

            // Validate invariant rejects corrupted scout with EconomicTransitionRecall == true.
            scoutAfter.EconomicTransitionRecall = true;
            ExpectThrows<InvalidOperationException>(() => ExpeditionEconomy.Validate(w),
                "WP4 guard 8: ExpeditionEconomy.Validate rejects ScoutObjective != None && EconomicTransitionRecall");
            scoutAfter.EconomicTransitionRecall = false;
            ExpeditionEconomy.Validate(w);
        }
    }

    private static void NativeAiScoutingAndAutoExpeditionZeroOmnisciencePairedHiddenMap()
    {
        var wA = SmallFixture(true);
        var s0 = wA.Societies[0];
        var c0 = wA.Camps[0];
        c0.Tile = wA.Map.At(4, 8);
        c0.Population = 48;
        c0.IsVillage = true;
        c0.EconomyAutomationTurns = -1;
        c0.PlantFood = 6000;
        c0.AnimalFood = 1000;
        c0.AquaticFood = 500;
        c0.Inventory.Stone = 0;
        c0.Inventory.Clay = 0;
        c0.Inventory.Wood = 0;
        c0.Inventory.HandTools = 4;
        c0.Inventory.Tools = 0;
        c0.Inventory.Pots = 0;
        c0.Inventory.Cloth = 200;
        c0.Inventory.HousingUnits = 0;
        s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
        s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
        s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
        s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
        c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
        MakeSustainableVillageFood(wA, c0, cultivate: true);

        wA.Resources = CreateTestResources(wA);
        // Discovered distant Wood at d = 2 (for Automatic Perform Expedition) plus an explored-but-not-visible tile at d = 3.
        int distantWoodTile = wA.Map.At(6, 8);
        int exploredOutsideVision = wA.Map.At(4, 5);
        ExploreTiles(wA, s0, new[] { c0.Tile, wA.Map.At(5, 8), distantWoodTile, wA.Map.At(4, 7), wA.Map.At(4, 6), exploredOutsideVision });
        AddSurfaceResourceAndKnowledge(wA, s0, distantWoodTile, MaterialId.Wood, 600, 3);
        AddSurfaceResourceAndKnowledge(wA, s0, exploredOutsideVision, MaterialId.Stone, 400, 3);
        wA.Hunters.Add(new Hunter
        {
            Id = wA.NextId++,
            Player = 0,
            SocietyId = s0.Id,
            SourceCamp = c0.Id,
            Tile = wA.Map.At(6, 8),
            Population = 3,
            CarriedFood = 250,
            ScoutObjective = ScoutObjective.MaterialSearch,
            ScoutTargetTile = wA.Map.At(8, 8),
            ScoutHomeReturn = false
        });

        var wB = SaveCodec.Load(SaveCodec.Save(wA));
        var visible0 = Knowledge.Visible(wA, 0);
        var known0 = new HashSet<int>(visible0);
        for (int t = 0; t < wA.Tiles.Length; t++)
            if (s0.Memory.Explored.Contains(t)) known0.Add(t);

        // Heavily mutate every unseen/unexplored tile in wB.
        int unit = Math.Max(1, wB.Resources.SurfaceUnit);
        ushort rich = (ushort)Math.Min(ushort.MaxValue, (int)Math.Round(1200.0 / unit));
        var extraBodies = new List<DepositBody>();
        long bodyId = 9000;
        for (int t = 0; t < wB.Tiles.Length; t++)
        {
            if (known0.Contains(t)) continue;
            wB.Tiles[t].Elevation = 0.88f;
            wB.Tiles[t].ElevationLevel = 7;
            wB.Tiles[t].Relief = Relief.Highland;
            wB.Tiles[t].Environment = EnvironmentKind.Temperate;
            wB.Tiles[t].FreshwaterSource = FreshwaterSource.River;
            wB.Tiles[t].Food = 240;
            wB.Tiles[t].PotentialFood = 480;
            wB.Tiles[t].Freshwater = 240;
            wB.Resources.Stone[t] = rich;
            wB.Resources.Clay[t] = rich;
            wB.Resources.Wood[t] = rich;
            if (extraBodies.Count < 4)
                extraBodies.Add(MakeValidBody(bodyId++, t, MaterialId.Copper, 400, BurialDepth.Surface, 10000));
        }
        wB.Resources.Bodies = extraBodies.ToArray();
        // Also mutate live stocks on explored-but-not-visible tile while keeping static geography identical.
        if (!visible0.Contains(exploredOutsideVision))
        {
            wB.Tiles[exploredOutsideVision].Food = 5;
            wB.Tiles[exploredOutsideVision].PotentialFood = 10;
            wB.Resources.Stone[exploredOutsideVision] = (ushort)Math.Max(1, (int)Math.Round(20.0 / unit));
        }
        wB.Herds.Add(new Herd { Id = wB.NextId++, Tile = wB.Map.At(12, 8), Animals = 80, Species = "antelope" });
        wB.Camps[1].Population = 77;
        wB.MaterialIndex = null;
        MaterialAccessIndex.For(wB).RefreshKnowledge(wB);

        var obsA = new AgentObservationBuilder().Build(wA, 0);
        var obsB = new AgentObservationBuilder().Build(wB, 0);
        Check(ObservationContract.Serialize(obsA, c0.Mandate) == ObservationContract.Serialize(obsB, wB.Camps[0].Mandate),
            "WP4 zero-omniscience: Schema 32 observation is byte-identical across hidden-map mutations");

        var decA = new HeuristicTribePolicy().Decide(obsA, c0.Mandate);
        var decB = new HeuristicTribePolicy().Decide(obsB, wB.Camps[0].Mandate);
        Check(decA.Orders.Count == decB.Orders.Count && decA.Orders.Count >= 2,
            "WP4 zero-omniscience: identical order count including scout order");
        for (int i = 0; i < decA.Orders.Count; i++)
        {
            var oa = decA.Orders[i];
            var ob = decB.Orders[i];
            Check(oa.ToString() == ob.ToString()
                && oa.HasScoutMetadata == ob.HasScoutMetadata
                && oa.ScoutObjective == ob.ScoutObjective
                && oa.ScoutTargetTile == ob.ScoutTargetTile
                && oa.ScoutHomeReturn == ob.ScoutHomeReturn,
                "WP4 zero-omniscience: exact 1-for-1 AI order & scout metadata match at index " + i);
        }

        var prepA = TurnPlanner.Prepare(wA, new Dictionary<int, List<Order>> { [0] = decA.Orders }, null, new PhaseExecution(1));
        var prepB = TurnPlanner.Prepare(wB, new Dictionary<int, List<Order>> { [0] = decB.Orders }, null, new PhaseExecution(1));
        bool hasPlanA = prepA.ExpeditionPlans.TryGetValue(c0.Id, out var planA);
        bool hasPlanB = prepB.ExpeditionPlans.TryGetValue(c0.Id, out var planB);
        Check(hasPlanA && hasPlanB,
            "WP4 zero-omniscience: Automatic Perform Expedition fired on both paired worlds");
        Check(planA.Tile == planB.Tile
            && planA.Material == planB.Material
            && planA.SourceId == planB.SourceId
            && planA.Crew == planB.Crew
            && Math.Abs(planA.RequestedGross - planB.RequestedGross) < 1e-9
            && Math.Abs(planA.PlannedDelivered - planB.PlannedDelivered) < 1e-9
            && Math.Abs(planA.ProvisionFood - planB.ProvisionFood) < 1e-9
            && Math.Abs(planA.EffectiveDistance - planB.EffectiveDistance) < 1e-9,
            "WP4 zero-omniscience: Automatic ExpeditionPlan is bit-identical across hidden-map mutations");

        bool hasProdA = prepA.ProductionOrders.TryGetValue(c0.Id, out var prodA);
        bool hasProdB = prepB.ProductionOrders.TryGetValue(c0.Id, out var prodB);
        Check(hasProdA && hasProdB,
            "WP4 zero-omniscience: ProductionOrder present on both paired worlds");
        foreach (CraftGood g in Enum.GetValues(typeof(CraftGood)))
            Check(prodA.Ceiling(g) == prodB.Ceiling(g) || Math.Abs(prodA.Ceiling(g) - prodB.Ceiling(g)) < 1e-9,
                "WP4 zero-omniscience: identical ProductionOrder ceiling for " + g);
    }

    private static void AllFourActionableScoutCategoriesAndSafeReturnReintegrate()
    {
        WorldState BuildCategoryWorld(ScoutObjective category)
        {
            var w = SmallFixture(true);
            w.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;

            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(5, 8);
            c0.Population = 48;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = 6000;
            c0.AnimalFood = 1000;
            c0.AquaticFood = 500;
            c0.Inventory.Stone = 80;
            c0.Inventory.Clay = 80;
            c0.Inventory.Wood = 80;
            c0.Inventory.Tools = 20;
            c0.Inventory.Pots = 20;
            c0.Inventory.Cloth = 200;
            c0.Inventory.HousingUnits = 12;
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };

            w.Camps[1].Tile = w.Map.At(19, 12);
            w.Camps[1].PlantFood = 8000;
            w.Camps[1].ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false };
            if (category != ScoutObjective.PastureSearch) MakeSustainableVillageFood(w, c0, cultivate: true);
            MakeSustainableVillageFood(w, w.Camps[1], cultivate: true);

            w.Resources = CreateTestResources(w);
            int unit = Math.Max(1, w.Resources.SurfaceUnit);
            ushort rich = (ushort)Math.Min(ushort.MaxValue, (int)Math.Round(800.0 / unit));
            w.Resources.Stone[c0.Tile] = rich;
            w.Resources.Clay[c0.Tile] = rich;
            w.Resources.Wood[c0.Tile] = rich;

            if (category == ScoutObjective.MaterialSearch)
            {
                w.Resources.Stone[c0.Tile] = 0;
                c0.Inventory.Stone = 0;
                c0.Inventory.HandTools = 0;
                c0.Inventory.Tools = 0;
                s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
                foreach (int t in w.Map.Radius(c0.Tile, 3))
                    if (w.Map.Distance(c0.Tile, t) == 3)
                        w.Resources.Stone[t] = rich;
            }
            else if (category == ScoutObjective.SettlementSiteSearch)
            {
                c0.Population = 140;
                c0.PlantFood = 18000;
                c0.Inventory.Cloth = 600;
                c0.Inventory.HousingUnits = 40;
                c0.CrowdingMortalityRate = 0.008;
                c0.FissionDestination = null;
            }
            else if (category == ScoutObjective.PastureSearch)
            {
                s0.Technologies[(int)Technology.AnimalHusbandry] = true;
                // Low local forage around home, rich pasture at d = 3 so scout discovery satisfies PastureSearch.
                foreach (int t in w.Map.Radius(c0.Tile, 2))
                {
                    w.Tiles[t].Food = 25;
                    w.Tiles[t].PotentialFood = 30;
                    for (int si = 0; si < 4; si++) { w.Tiles[t].Seasons[si].MaxFood = 25; w.Tiles[t].Seasons[si].MaxPotentialFood = 30; }
                }
                foreach (int t in w.Map.Radius(c0.Tile, 4))
                {
                    if (w.Map.Distance(c0.Tile, t) < 3) continue;
                    w.Tiles[t].Food = 40;
                    w.Tiles[t].PotentialFood = 260;
                    for (int si = 0; si < 4; si++) { w.Tiles[t].Seasons[si].MaxFood = 40; w.Tiles[t].Seasons[si].MaxPotentialFood = 260; }
                }
                w.Herds.Add(new Herd
                {
                    Id = w.NextId++,
                    Tile = c0.Tile,
                    Animals = 140,
                    Capacity = 160,
                    DomesticCamp = c0.Id,
                    OwnerSociety = s0.Id,
                    Species = "antelope",
                    LastFoodNutrition = 0.70,
                    LastWaterNutrition = 1.0,
                    LastNutrition = 0.70,
                    NutritionInitialized = true
                });
            }
            else if (category == ScoutObjective.WaterSearch)
            {
                // Dry home radius-2, rich freshwater river at d = 3 so scout discovery satisfies WaterSearch.
                c0.Population = 20;
                w.FixedHousing.Add(new FixedHousingStock { CampId = c0.Id, Tile = c0.Tile, Units = 10, LastUpdatedDays = w.Days });
                foreach (int t in w.Map.Radius(c0.Tile, 2))
                {
                    w.Tiles[t].Freshwater = 0;
                    w.Tiles[t].FreshwaterSource = FreshwaterSource.None;
                    for (int si = 0; si < 4; si++) { w.Tiles[t].Seasons[si].AccessibleFreshwater = 0; w.Tiles[t].Seasons[si].MaxFreshwater = 0; }
                }
                c0.WaterNeedsMetRatio = 0.65;
            }

            w.MaterialIndex = null;
            Ownership.Bind(w);
            return w;
        }

        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);
        foreach (var category in new[] { ScoutObjective.MaterialSearch, ScoutObjective.SettlementSiteSearch, ScoutObjective.PastureSearch, ScoutObjective.WaterSearch })
        {
            var w = BuildCategoryWorld(category);
            var c0 = w.Camps[0];
            var obs0 = new AgentObservationBuilder().Build(w, 0);
            var dec0 = new HeuristicTribePolicy().Decide(obs0, c0.Mandate);
            var disp0 = dec0.Orders.FirstOrDefault(o => o.Entity == c0.Id && o.Kind == OrderKind.Dispatch);
            Check(disp0 != null && disp0.HasScoutMetadata && disp0.ScoutObjective == category,
                "WP4 category " + category + ": Turn 0 dispatches scout with matching ScoutObjective");
            Check(OrderRules.Validate(obs0, disp0) == null,
                "WP4 category " + category + ": Turn 0 scout dispatch is valid under OrderRules");

            var rec0 = resolver.Resolve(w, new Dictionary<int, List<Order>> { [0] = dec0.Orders });
            Check(rec0.Events.All(e => !e.StartsWith("Rejected ", StringComparison.Ordinal)),
                "WP4 category " + category + ": Turn 0 zero rejected orders");
            var activeAfter0 = w.Hunters.Where(h => h.SourceCamp == c0.Id && h.ScoutObjective != ScoutObjective.None).ToList();
            Check(activeAfter0.Count == 1 && activeAfter0[0].ScoutObjective == category && !activeAfter0[0].EconomicTransitionRecall,
                "WP4 category " + category + ": Turn 0 created exactly 1 scout with matching objective and no recall");

            int scoutId = activeAfter0[0].Id;
            bool sawOutward = false;
            bool sawReintegrate = false;
            int rejected = 0;
            for (int turn = 1; turn <= 12; turn++)
            {
                var obs = new AgentObservationBuilder().Build(w, 0);
                var dec = new HeuristicTribePolicy().Decide(obs, c0.Mandate);
                foreach (var o in dec.Orders)
                    Check(OrderRules.Validate(obs, o) == null,
                        "WP4 category " + category + " turn " + turn + ": every AI order validates under OrderRules (" + o + ")");
                var scoutOrder = dec.Orders.FirstOrDefault(o => o.Entity == scoutId);
                if (scoutOrder != null && (scoutOrder.Kind == OrderKind.Prospect || (scoutOrder.Kind == OrderKind.Move && !scoutOrder.ScoutHomeReturn)))
                    sawOutward = true;
                if (scoutOrder != null && scoutOrder.Kind == OrderKind.Reintegrate)
                    sawReintegrate = true;

                var rec = resolver.Resolve(w, new Dictionary<int, List<Order>> { [0] = dec.Orders });
                rejected += rec.Events.Count(e => e != null && e.StartsWith("Rejected ", StringComparison.Ordinal));
                if (sawReintegrate)
                {
                    Check(!w.Hunters.Any(h => h.Id == scoutId),
                        "WP4 category " + category + ": scout cleanly removed upon Reintegrate");
                    break;
                }
            }

            Check(rejected == 0, "WP4 category " + category + ": zero rejected orders across full scout lifecycle");
            Check(sawOutward, "WP4 category " + category + ": scout executed legal outward Move/Prospect");
            Check(sawReintegrate, "WP4 category " + category + ": scout safely returned and Reintegrated");
        }
    }

    private static void AutomaticPerformExpeditionValuationGuardsAndSameTurnCrafting()
    {
        WorldState BuildAutoWorld(MaterialId distantMat, double localStone, double localClay, double localWood, double distantQty = 600, bool enableKiln = false, bool ruggedCorridor = false, int distantBand = 3)
        {
            var w = SmallFixture(true);
            w.Config.DemographicModel = DemographicModel.PhysicalMortalityV1;
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            if (enableKiln) w.Config.Kilns = new KilnSettings();

            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(4, 8);
            c0.Population = 48;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = 6000;
            c0.AnimalFood = 1000;
            c0.AquaticFood = 500;
            c0.Inventory.Stone = 0;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = 0;
            c0.Inventory.HandTools = 0;
            c0.Inventory.Tools = 0;
            c0.Inventory.Pots = 0;
            c0.Inventory.Cloth = 200;
            c0.Inventory.HousingUnits = 0;
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
            s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
            s0.NeolithicTechnologies.Add(NeolithicTech.Carpentry);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            MakeSustainableVillageFood(w, c0, cultivate: true);

            w.Resources = CreateTestResources(w);
            int unit = Math.Max(1, w.Resources.SurfaceUnit);
            ushort Encode(double qty) => qty <= 0 ? (ushort)0 : (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(qty / unit)));
            w.Resources.Stone[c0.Tile] = Encode(localStone);
            w.Resources.Clay[c0.Tile] = Encode(localClay);
            w.Resources.Wood[c0.Tile] = Encode(localWood);

            int midTile = w.Map.At(5, 8);
            int distTile = w.Map.At(6, 8);
            ExploreTiles(w, s0, new[] { c0.Tile, midTile, distTile });
            if (ruggedCorridor)
            {
                // Make corridor extremely rugged at max distance so FullCapacityYieldPerCrewYear < 0.15 * localGatherRate.
                int t2 = w.Map.At(6, 8), t3 = w.Map.At(7, 8), t4 = w.Map.At(8, 8);
                ExploreTiles(w, s0, new[] { t2, t3, t4 });
                foreach (int nt in w.Map.Radius(t2, 1).Concat(w.Map.Radius(t3, 1)).Concat(w.Map.Radius(t4, 1)))
                {
                    ExploreTiles(w, s0, new[] { nt });
                    w.Tiles[nt].Elevation = (nt % 2 == 0) ? 0.99f : 0.01f;
                }
                distTile = t4;
                w.Config.Expeditions.RuggednessTravelScale = 4.0;
                w.Config.Expeditions.LossPerExtraHex = 0.20;
            }

            if (distantMat != MaterialId.None)
                AddSurfaceResourceAndKnowledge(w, s0, distTile, distantMat, distantQty, distantBand);
            w.MaterialIndex = null;
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            return w;
        }

        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);

        // A. Mode = Off suppresses automatic expedition.
        {
            var w = BuildAutoWorld(MaterialId.Stone, 0, 500, 500);
            w.Camps[0].ExpeditionPolicy.Mode = ExpeditionMode.Off;
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(!prep.ExpeditionPlans.ContainsKey(w.Camps[0].Id), "WP4 F13 A: Mode=Off suppresses automatic expedition plan");
            var rec = resolver.Resolve(w, prep);
            Check(rec.ExpeditionReports == null || !rec.ExpeditionReports.Any(r => r.Camp == w.Camps[0].Id),
                "WP4 F13 A: Mode=Off emits zero expedition reports");
        }

        // B. Mode = Target preserved untouched.
        {
            var w = BuildAutoWorld(MaterialId.Stone, 500, 500, 500); // abundant local Stone too, yet manual Target still executes!
            int targetTile = w.Map.At(6, 8);
            w.Camps[0].ExpeditionPolicy = new ExpeditionPolicy
            {
                Mode = ExpeditionMode.Target,
                TargetTile = targetTile,
                TargetMaterial = MaterialId.Stone,
                MaxCrewPercent = 20,
                AllowScouting = true
            };
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep.ExpeditionPlans.TryGetValue(w.Camps[0].Id, out var tPlan) && tPlan.Tile == targetTile && tPlan.Material == MaterialId.Stone && tPlan.Crew > 0,
                "WP4 F13 B: Mode=Target continues executing exact M3 manual target plan");
        }

        // C. ExpeditionPolicy == null defaults to Automatic without mutating Camp.ExpeditionPolicy to non-null.
        {
            var w = BuildAutoWorld(MaterialId.Stone, 0, 500, 500);
            w.Camps[0].ExpeditionPolicy = null;
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep.ExpeditionPlans.TryGetValue(w.Camps[0].Id, out var p) && p.Material == MaterialId.Stone && p.Crew > 0,
                "WP4 F13 C: unset ExpeditionPolicy==null defaults to Automatic and fires on bottleneck");
            Check(w.Camps[0].ExpeditionPolicy == null,
                "WP4 F13 C: unset Camp.ExpeditionPolicy remains null (not mutated)");
        }

        // D. Local d <= 1 dominance under Mode = Automatic.
        {
            var w = BuildAutoWorld(MaterialId.Stone, 800, 800, 800);
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(!prep.ExpeditionPlans.ContainsKey(w.Camps[0].Id),
                "WP4 F13 D: abundant local d<=1 resources dominate distant d=2 source under Mode=Automatic");
        }

        // E. Finite usefulShortfall cap under Mode = Automatic.
        {
            var w = BuildAutoWorld(MaterialId.Clay, 500, 0, 500, distantQty: 1200);
            var c0 = w.Camps[0];
            c0.Population = 60;
            c0.Inventory.HousingUnits = 20; // no Housing gap -> only Pots need Clay!
            c0.Inventory.Tools = 10;
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep.ExpeditionPlans.TryGetValue(c0.Id, out var clayPlan) && clayPlan.Material == MaterialId.Clay && clayPlan.Crew > 0,
                "WP4 F13 E: Automatic Clay expedition fires for blocked Pots");
            double potNeed = NeolithicProduction.PotDemand(w, c0, w.Config.TurnDays / w.Config.DaysPerYear, c0.Population);
            double expectedShortfall = potNeed * w.Config.Neolithic.ClayPerPot;
            double maxGrossForShortfall = expectedShortfall / Math.Max(1e-6, 1.0 - clayPlan.LossRate);
            Check(clayPlan.RequestedGross <= maxGrossForShortfall + 1e-4,
                "WP4 F13 E: finite usefulShortfall caps RequestedGross (" + clayPlan.RequestedGross.ToString("F2") + " <= " + maxGrossForShortfall.ToString("F2") + ")");
            Check(clayPlan.Crew < (int)Math.Floor(c0.Population * 0.25),
                "WP4 F13 E: finite usefulShortfall avoids dumping full 25% MaxCrewPercent (crew=" + clayPlan.Crew + ")");
        }

        // F. Food / Protected clothing / MinimumCamp safety guards under Mode = Automatic.
        {
            var wTight = BuildAutoWorld(MaterialId.Stone, 0, 500, 500);
            wTight.Camps[0].PlantFood = 10;
            wTight.Camps[0].AnimalFood = 0;
            wTight.Camps[0].AquaticFood = 0;
            wTight.Camps[0].Inventory.Cloth = 0;
            foreach (int t in wTight.Map.Radius(wTight.Camps[0].Tile, 1))
            {
                wTight.Tiles[t].Food = 2;
                wTight.Tiles[t].PotentialFood = 4;
                for (int si = 0; si < 4; si++) { wTight.Tiles[t].Seasons[si].MaxFood = 2; wTight.Tiles[t].Seasons[si].MaxPotentialFood = 4; }
            }
            var prepTight = TurnPlanner.Prepare(wTight, new Dictionary<int, List<Order>>(), null, exec);
            Check(!prepTight.ExpeditionPlans.ContainsKey(wTight.Camps[0].Id),
                "WP4 F13 F: survival-stressed food camp suppresses automatic expedition");

            var wMin = BuildAutoWorld(MaterialId.Stone, 0, 500, 500);
            wMin.Camps[0].Population = wMin.Config.MinimumCamp;
            var prepMin = TurnPlanner.Prepare(wMin, new Dictionary<int, List<Order>>(), null, exec);
            Check(!prepMin.ExpeditionPlans.ContainsKey(wMin.Camps[0].Id),
                "WP4 F13 F: camp at Population==MinimumCamp allocates zero automatic expedition crew");
        }

        // G. Uneconomic extreme ruggedness & depleted source (ObservedBand == 0) rejected automatically.
        {
            var wRugged = BuildAutoWorld(MaterialId.Clay, 500, 0, 500, ruggedCorridor: true);
            wRugged.Camps[0].Inventory.HousingUnits = 20;
            wRugged.Camps[0].Inventory.Tools = 10;
            var prepRugged = TurnPlanner.Prepare(wRugged, new Dictionary<int, List<Order>>(), null, exec);
            Check(!prepRugged.ExpeditionPlans.ContainsKey(wRugged.Camps[0].Id),
                "WP4 F13 G: uneconomic rugged low-yield route rejected automatically");

            var wDepleted = BuildAutoWorld(MaterialId.Stone, 0, 500, 500, distantBand: 0);
            var prepDepleted = TurnPlanner.Prepare(wDepleted, new Dictionary<int, List<Order>>(), null, exec);
            Check(!prepDepleted.ExpeditionPlans.ContainsKey(wDepleted.Camps[0].Id),
                "WP4 F13 G: known-depleted distant source (ObservedBand==0) rejected automatically");
        }

        // H. Same-turn crafting under Mode = Automatic: Tools/HandTools, Pots, Housing, KilnPots/KilnConstruction.
        {
            // H1: Distant Stone -> same-turn Tools/HandTools
            var wStone = BuildAutoWorld(MaterialId.Stone, 0, 500, 500);
            var prepStone = TurnPlanner.Prepare(wStone, new Dictionary<int, List<Order>>(), null, exec);
            Check(prepStone.ExpeditionPlans.TryGetValue(wStone.Camps[0].Id, out var pS) && pS.Material == MaterialId.Stone,
                "WP4 F13 H1: Automatic distant Stone plan created");
            var recStone = resolver.Resolve(wStone, prepStone);
            double toolsCrafted = recStone.Production.Where(p => p.Camp == wStone.Camps[0].Id && (p.Good == CraftGood.Tools || p.Good == CraftGood.HandTools)).Sum(p => p.Output);
            Check(toolsCrafted > 0, "WP4 F13 H1: same-turn Tools/HandTools crafted from automatic Stone expedition (" + toolsCrafted.ToString("F2") + ")");

            // H2: Distant Clay -> same-turn Pots
            var wClay = BuildAutoWorld(MaterialId.Clay, 500, 0, 500);
            wClay.Camps[0].Inventory.HousingUnits = 20;
            wClay.Camps[0].Inventory.Tools = 10;
            var prepClay = TurnPlanner.Prepare(wClay, new Dictionary<int, List<Order>>(), null, exec);
            Check(prepClay.ExpeditionPlans.TryGetValue(wClay.Camps[0].Id, out var pC) && pC.Material == MaterialId.Clay,
                "WP4 F13 H2: Automatic distant Clay plan created");
            var recClay = resolver.Resolve(wClay, prepClay);
            double potsCrafted = recClay.Production.Where(p => p.Camp == wClay.Camps[0].Id && p.Good == CraftGood.Pots).Sum(p => p.Output);
            Check(potsCrafted > 0, "WP4 F13 H2: same-turn Pots crafted from automatic Clay expedition (" + potsCrafted.ToString("F2") + ")");

            // H3: Distant Wood (zero local Wood & Clay, Kiln unlocked + existing kiln) -> same-turn Housing + KilnPots
            var wWood = BuildAutoWorld(MaterialId.Wood, 500, 500, 0, enableKiln: true);
            wWood.Societies[0].NeolithicTechnologies.Add(NeolithicTech.KilnFiring);
            wWood.Camps[0].Inventory.Tools = 10;
            wWood.Camps[0].Inventory.HousingUnits = 0;
            // Remove local Clay so Housing has a Wood/Clay construction bottleneck while KilnPots also benefits from delivered Wood; give Clay inventory for Pots!
            wWood.Resources.Clay[wWood.Camps[0].Tile] = 0;
            wWood.Camps[0].Inventory.Clay = 40;
            wWood.MaterialIndex = null;
            wWood.Kilns = new Dictionary<int, KilnSite>
            {
                [wWood.Camps[0].Tile] = new KilnSite { Camp = wWood.Camps[0].Id, Tile = wWood.Camps[0].Tile, Capacity = 100, LastUpdatedDays = wWood.Days }
            };
            var prepWood = TurnPlanner.Prepare(wWood, new Dictionary<int, List<Order>>(), null, exec);
            Check(prepWood.ExpeditionPlans.TryGetValue(wWood.Camps[0].Id, out var pW) && pW.Material == MaterialId.Wood,
                "WP4 F13 H3: Automatic distant Wood plan created");
            var recWood = resolver.Resolve(wWood, prepWood);
            double housingCrafted = recWood.Production.Where(p => p.Camp == wWood.Camps[0].Id && p.Good == CraftGood.Housing).Sum(p => p.Output);
            double kilnPotsCrafted = recWood.Production.Where(p => p.Camp == wWood.Camps[0].Id && p.Good == CraftGood.KilnPots).Sum(p => p.Output);
            Check(housingCrafted > 0 && kilnPotsCrafted > 0,
                "WP4 F13 H3: same-turn Housing (" + housingCrafted.ToString("F2") + ") and KilnPots (" + kilnPotsCrafted.ToString("F2") + ") crafted from automatic Wood expedition");
        }

        // I. Draft / Prepare / Resolve parity under Mode = Automatic (including repeated Prepare on same draft AND same-turn Dispatch).
        {
            var wDraft = BuildAutoWorld(MaterialId.Stone, 0, 500, 500);
            var wDirect = SaveCodec.Load(SaveCodec.Save(wDraft));
            var draft = TurnPlanner.Draft(wDraft, excludedPlayer: -1, execution: exec);
            var submitted = draft.Ai.Orders;
            var prepFromDraft1 = TurnPlanner.Prepare(wDraft, submitted, draft.Ai.Traces, exec, draft);
            var prepFromDraft2 = TurnPlanner.Prepare(wDraft, submitted, draft.Ai.Traces, exec, draft);
            var prepDirect = TurnPlanner.Prepare(wDirect, submitted, draft.Ai.Traces, exec, null);

            Check(prepFromDraft1.ExpeditionPlans.ContainsKey(wDraft.Camps[0].Id) && prepDirect.ExpeditionPlans.ContainsKey(wDirect.Camps[0].Id),
                "WP4 F13 I: Automatic ExpeditionPlan present in both Draft and Direct Prepare");
            Check(prepFromDraft1.ExpeditionPlans[wDraft.Camps[0].Id].Crew == prepFromDraft2.ExpeditionPlans[wDraft.Camps[0].Id].Crew
                && prepFromDraft1.ExpeditionPlans[wDraft.Camps[0].Id].Crew == prepDirect.ExpeditionPlans[wDirect.Camps[0].Id].Crew,
                "WP4 F13 I: Draft reuse (repeated) matches Direct Prepare crew");

            resolver.Resolve(wDraft, prepFromDraft2);
            resolver.Resolve(wDirect, prepDirect);
            Check(SaveCodec.Fingerprint(wDraft) == SaveCodec.Fingerprint(wDirect),
                "WP4 F13 I: Draft->Prepare->Resolve bit-identical to Direct Prepare->Resolve under Mode=Automatic");

            // I2: Same-turn OrderKind.Dispatch on automated camp invalidates DraftIntent Departing key and matches Direct Prepare bit-identically.
            var wDispDraft = BuildAutoWorld(MaterialId.Stone, 0, 500, 500);
            var wDispDirect = SaveCodec.Load(SaveCodec.Save(wDispDraft));
            var dispDraft = TurnPlanner.Draft(wDispDraft, excludedPlayer: 0, execution: exec);
            var dispSubmitted = new Dictionary<int, List<Order>>
            {
                [0] = new List<Order>
                {
                    new Order(OrderKind.Dispatch, wDispDraft.Camps[0].Id, population: 4)
                    {
                        HasScoutMetadata = true,
                        ScoutObjective = ScoutObjective.MaterialSearch,
                        ScoutTargetTile = wDispDraft.Map.At(7, 8)
                    }
                }
            };
            var prepDispDraft = TurnPlanner.Prepare(wDispDraft, dispSubmitted, null, exec, dispDraft);
            var prepDispDirect = TurnPlanner.Prepare(wDispDirect, dispSubmitted, null, exec, null);
            Check(prepDispDraft.ExpeditionPlans.ContainsKey(wDispDraft.Camps[0].Id) && prepDispDirect.ExpeditionPlans.ContainsKey(wDispDirect.Camps[0].Id),
                "WP4 F13 I2: Automatic ExpeditionPlan survives and rescales cleanly on same-turn Dispatch");
            resolver.Resolve(wDispDraft, prepDispDraft);
            resolver.Resolve(wDispDirect, prepDispDirect);
            Check(SaveCodec.Fingerprint(wDispDraft) == SaveCodec.Fingerprint(wDispDirect),
                "WP4 F13 I2: same-turn Dispatch Draft->Prepare->Resolve bit-identical to Direct Prepare->Resolve");
        }
    }

    private static void Wp4MultiTurnAiSaveLoadFourWorkerDeterminismAndDisabledBitIdentity()
    {
        // Part 1: 4-player Native AI world with Expeditions enabled — zero illegal orders,
        // mid-scout & post-expedition SaveCodec round-trip parity, and scalar vs 4-worker reversed determinism.
        WorldState BuildFourPlayerWp4World()
        {
            var cfg = new SimulationConfig
            {
                Width = 28,
                Height = 20,
                Players = 4,
                StartSeparation = 6,
                DemographicModel = DemographicModel.PhysicalMortalityV1,
                FissionEnabled = false,
                Expeditions = new ExpeditionSettings()
            };
            var w = new WorldState
            {
                Seed = 11,
                Config = cfg,
                PlayerCount = 4,
                NextId = 200,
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
                    Elevation = 0.50f + ((i * 17) % 10) * 0.01f,
                    ElevationLevel = 2,
                    Relief = (i % 7 == 0) ? Relief.Hills : Relief.Lowland,
                    WaterBody = WaterKind.None,
                    FreshwaterSource = FreshwaterSource.River,
                    Food = 85,
                    PotentialFood = 170,
                    Freshwater = 85,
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
                        AccessibleFreshwater = 85,
                        MaxFood = 85,
                        MaxPotentialFood = 170,
                        MaxFreshwater = 85,
                        FoodRecoveryPerDay = 0.02f,
                        BiomassRecoveryPerDay = 0.02f,
                        WaterRecoveryPerDay = 0.2f,
                        Habitat = 0.8f
                    };
                }
                w.Tiles[i] = t;
            }

            w.Resources = CreateTestResources(w);
            int unit = Math.Max(1, w.Resources.SurfaceUnit);
            ushort rich = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(600.0 / unit)));

            var coords = new[] { (4, 5), (20, 5), (4, 14), (20, 14) };
            for (int p = 0; p < 4; p++)
            {
                var soc = new Society { Id = p + 1, Player = p, Technology = Technology.Cultivation, Memory = new ContactMemory(cfg.Width) };
                soc.Technologies[(int)Technology.Cultivation] = true;
                soc.Progression.Era = Era.Neolithic;
                soc.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
                soc.NeolithicTechnologies.Add(NeolithicTech.Pottery);
                soc.NeolithicTechnologies.Add(NeolithicTech.Weaving);
                soc.NeolithicTechnologies.Add(NeolithicTech.Construction);
                int homeTile = w.Map.At(coords[p].Item1, coords[p].Item2);
                var camp = new Camp
                {
                    Id = 10 + p,
                    Player = p,
                    SocietyId = soc.Id,
                    Tile = homeTile,
                    Population = 30,
                    IsVillage = true,
                    EconomyAutomationTurns = -1,
                    PlantFood = 6000,
                    AnimalFood = 1000,
                    AquaticFood = 500,
                    ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 }
                };
                camp.Inventory.Wood = 80;
                camp.Inventory.Cloth = 200;
                camp.Inventory.Stone = 0;
                camp.Inventory.Clay = 0;
                camp.Bind(soc);
                w.Societies.Add(soc);
                w.Camps.Add(camp);
                MakeSustainableVillageFood(w, camp, cultivate: true);
                w.Resources.Wood[homeTile] = rich;

                // Players 0 & 2 start with fog-hidden outcrops at d = 3 (triggering scouting + discovery + auto-expedition);
                // Players 1 & 3 start with one known distant Stone source at d = 2 + fog-hidden Clay at d = 3 (triggering immediate auto-expedition + scouting!).
                foreach (int t in w.Map.Radius(homeTile, 3))
                {
                    if (w.Map.Distance(homeTile, t) == 3)
                    {
                        w.Resources.Stone[t] = rich;
                        w.Resources.Clay[t] = rich;
                    }
                }
                if (p == 1 || p == 3)
                {
                    int d2 = w.Map.At(coords[p].Item1 + 2, coords[p].Item2);
                    ExploreTiles(w, soc, new[] { homeTile, w.Map.At(coords[p].Item1 + 1, coords[p].Item2), d2 });
                    AddSurfaceResourceAndKnowledge(w, soc, d2, MaterialId.Stone, 600, 3);
                }
            }
            w.MaterialIndex = null;
            Ownership.Bind(w);
            return w;
        }

        var wSeq = BuildFourPlayerWp4World();
        var wPar = SaveCodec.Load(SaveCodec.Save(wSeq));
        var wSave = SaveCodec.Load(SaveCodec.Save(wSeq));

        var seqExec = new PhaseExecution(1);
        var parExec = new PhaseExecution(4, 1, reversePartitions: true, parallelThreshold: 1);
        var seqResolver = new TurnResolver(seqExec);
        var parResolver = new TurnResolver(parExec);

        bool exercisedScouting = false;
        bool exercisedAutoExpedition = false;
        int saveRoundTrips = 0;
        int totalRejected = 0;

        string CanonicalOrders(IReadOnlyDictionary<int, List<Order>> orders)
            => string.Join("|", orders.OrderBy(p => p.Key)
                .Select(p => p.Key + "=" + string.Join(",", p.Value.OrderBy(o => o.Entity).ThenBy(o => (int)o.Kind).Select(o => o.ToString() + ":" + o.HasScoutMetadata + ":" + o.ScoutObjective + ":" + o.ScoutTargetTile + ":" + o.ScoutHomeReturn))));

        for (int turn = 0; turn < 8; turn++)
        {
            wPar.Camps.Reverse();
            wPar.Hunters.Reverse();
            wPar.Herds.Reverse();

            var aiSeq = AiPlanning.Decide(wSeq, seqExec);
            var aiPar = AiPlanning.Decide(wPar, parExec);
            var aiSave = AiPlanning.Decide(wSave, seqExec);

            Check(CanonicalOrders(aiSeq.Orders) == CanonicalOrders(aiPar.Orders),
                "WP4 4-player turn " + turn + ": scalar vs 4-worker reversed AI orders (including scout metadata) match");
            Check(CanonicalOrders(aiSeq.Orders) == CanonicalOrders(aiSave.Orders),
                "WP4 4-player turn " + turn + ": save/load continuation AI orders match");

            var recSeq = seqResolver.Resolve(wSeq, aiSeq.Orders, aiSeq.Traces);
            var recPar = parResolver.Resolve(wPar, aiPar.Orders, aiPar.Traces);
            var recSave = seqResolver.Resolve(wSave, aiSave.Orders, aiSave.Traces);

            totalRejected += recSeq.Events.Count(e => e != null && e.StartsWith("Rejected ", StringComparison.Ordinal));
            if (wSeq.Hunters.Any(h => h.ScoutObjective != ScoutObjective.None))
            {
                exercisedScouting = true;
                Check(wSeq.Hunters.Where(h => h.ScoutObjective != ScoutObjective.None).All(h => !h.EconomicTransitionRecall),
                    "WP4 4-player turn " + turn + ": active scouts never tagged with EconomicTransitionRecall");
            }
            if (recSeq.ExpeditionReports != null && recSeq.ExpeditionReports.Any(r => r.Status == "Completed" && r.Delivered > 0))
                exercisedAutoExpedition = true;

            if (wSave.Hunters.Any(h => h.ScoutObjective != ScoutObjective.None)
                || (recSave.ExpeditionReports != null && recSave.ExpeditionReports.Count > 0)
                || turn == 2 || turn == 5)
            {
                wSave = SaveCodec.Load(SaveCodec.Save(wSave));
                saveRoundTrips++;
            }

            string fpSeq = SaveCodec.Fingerprint(wSeq);
            string fpPar = SaveCodec.Fingerprint(wPar);
            string fpSave = SaveCodec.Fingerprint(wSave);
            Check(fpSeq == fpPar, "WP4 4-player turn " + turn + ": scalar vs 4-worker reversed Fingerprint identical");
            Check(fpSeq == fpSave, "WP4 4-player turn " + turn + ": mid-scout/post-expedition SaveCodec Fingerprint identical");
        }

        Check(totalRejected == 0, "WP4 4-player multi-turn AI run emitted zero illegal/rejected orders");
        Check(exercisedScouting, "WP4 4-player determinism run genuinely exercised Native AI scouting");
        Check(exercisedAutoExpedition, "WP4 4-player determinism run genuinely exercised Automatic Perform Expedition");
        Check(saveRoundTrips >= 3, "WP4 4-player run performed multiple mid-scout/post-expedition SaveCodec round-trips (" + saveRoundTrips + ")");

        // Part 2: Disabled (Expeditions == null) PR #64 bit-identity across 6 multi-turn Native AI turns.
        var disCfg = SimulationConfig.Small(4);
        Check(disCfg.Expeditions == null, "WP4 disabled check: SimulationConfig.Small(4).Expeditions is null");
        var wDisSeq = new WorldGenerator().Generate(11, disCfg);
        var wDisPar = SaveCodec.Load(SaveCodec.Save(wDisSeq));
        var wDisSave = SaveCodec.Load(SaveCodec.Save(wDisSeq));
        for (int turn = 0; turn < 6; turn++)
        {
            wDisPar.Camps.Reverse();
            wDisPar.Hunters.Reverse();
            wDisPar.Herds.Reverse();
            var ai1 = AiPlanning.Decide(wDisSeq, seqExec);
            var ai2 = AiPlanning.Decide(wDisPar, parExec);
            var ai3 = AiPlanning.Decide(wDisSave, seqExec);
            var r1 = seqResolver.Resolve(wDisSeq, ai1.Orders, ai1.Traces);
            parResolver.Resolve(wDisPar, ai2.Orders, ai2.Traces);
            seqResolver.Resolve(wDisSave, ai3.Orders, ai3.Traces);
            if (turn == 2 || turn == 4) wDisSave = SaveCodec.Load(SaveCodec.Save(wDisSave));

            Check(r1.ExpeditionReports == null, "WP4 disabled turn " + turn + ": ExpeditionReports stays null");
            Check(wDisSeq.Hunters.All(h => h.ScoutObjective == ScoutObjective.None && h.ScoutTargetTile == -1 && !h.ScoutHomeReturn),
                "WP4 disabled turn " + turn + ": zero scout metadata on hunters");
            Check(wDisSeq.Societies.All(s => s.SurveyMemory == null || s.SurveyMemory.Count == 0),
                "WP4 disabled turn " + turn + ": SurveyMemory stays empty");
            string fp1 = SaveCodec.Fingerprint(wDisSeq);
            Check(fp1 == SaveCodec.Fingerprint(wDisPar), "WP4 disabled turn " + turn + ": scalar vs 4-worker reversed bit-identity");
            Check(fp1 == SaveCodec.Fingerprint(wDisSave), "WP4 disabled turn " + turn + ": SaveCodec round-trip bit-identity");
        }
    }

    private static void Wp4Iter2F13DualShortfallAndRejectionParadoxRegression()
    {
        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);

        WorldState BuildFlatDualWorld(int pop, double pf, double af, double aqf, int fixedHousing, double localClay, double pots, int stoneDist, bool addDistantClay)
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.Expeditions = new ExpeditionSettings();
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(5, 8);
            c0.Population = pop;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = pf;
            c0.AnimalFood = af;
            c0.AquaticFood = aqf;
            c0.Inventory.Stone = 0;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = 0;
            c0.Inventory.Cloth = 0;
            c0.Inventory.HandTools = 0;
            c0.Inventory.Tools = 0;
            c0.Inventory.Pots = pots;
            w.FixedHousing.Add(new FixedHousingStock { CampId = c0.Id, Tile = c0.Tile, Units = fixedHousing, LastUpdatedDays = w.Days });
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
            s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };

            foreach (int t in w.Map.Radius(c0.Tile, 1))
            {
                w.Tiles[t].Food = 500;
                w.Tiles[t].PotentialFood = 1000;
                w.Tiles[t].Freshwater = 240;
                for (int si = 0; si < 4; si++)
                {
                    w.Tiles[t].Seasons[si].Temperature = 16;
                    w.Tiles[t].Seasons[si].MaxFood = 500;
                    w.Tiles[t].Seasons[si].MaxPotentialFood = 1000;
                    w.Tiles[t].Seasons[si].MaxFreshwater = 240;
                    w.Tiles[t].Seasons[si].AccessibleFreshwater = 240;
                }
            }

            w.Resources = CreateTestResources(w);
            int unit = Math.Max(1, w.Resources.SurfaceUnit);
            ushort qty500 = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(500.0 / unit)));
            w.Resources.Wood[c0.Tile] = qty500;
            if (localClay > 0) w.Resources.Clay[c0.Tile] = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(localClay / unit)));

            var explore = new List<int> { c0.Tile };
            for (int dx = 1; dx <= stoneDist; dx++)
                explore.Add(w.Map.At(5 + dx, 8));
            ExploreTiles(w, s0, explore);

            int stoneTile = w.Map.At(5 + stoneDist, 8);
            AddSurfaceResourceAndKnowledge(w, s0, stoneTile, MaterialId.Stone, 500, 3);
            if (addDistantClay)
                AddSurfaceResourceAndKnowledge(w, s0, stoneTile, MaterialId.Clay, 500, 3);

            w.MaterialIndex = null;
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            Ownership.Bind(w);
            return w;
        }

        // Probe 1B-i: Single vs Dual shortage must honor strict 1.0x F13.3 finite shortfall (zero 2.5x inflation).
        var wSingle = BuildFlatDualWorld(40, 5000, 800, 400, 25, localClay: 500, pots: 80, stoneDist: 2, addDistantClay: true);
        var wDual = BuildFlatDualWorld(40, 5000, 800, 400, 25, localClay: 0, pots: 0, stoneDist: 2, addDistantClay: true);
        var prepSingle = TurnPlanner.Prepare(wSingle, new Dictionary<int, List<Order>>(), null, exec);
        var prepDual = TurnPlanner.Prepare(wDual, new Dictionary<int, List<Order>>(), null, exec);
        Check(prepSingle.ExpeditionPlans.TryGetValue(wSingle.Camps[0].Id, out var pSingle) && pSingle.Material == MaterialId.Stone,
            "WP4 Iter2 F13-1 (1B-i): single-shortage camp plans automatic Stone expedition");
        Check(prepDual.ExpeditionPlans.TryGetValue(wDual.Camps[0].Id, out var pDual) && pDual.Material == MaterialId.Stone,
            "WP4 Iter2 F13-1 (1B-i): dual-shortage camp plans automatic Stone expedition");
        double years1B = wDual.Config.TurnDays / wDual.Config.DaysPerYear;
        var n1B = wDual.Config.Neolithic;
        double clothDemand1B = NeolithicProduction.Demand(wDual, wDual.Camps[0], CraftGood.Cloth, years1B, 40, false, false, Array.Empty<KnownMaterialSource>());
        double clothToolStoneShortfall = (clothDemand1B / ToolCoverageBudget.OutputsPerTool) * n1B.StonePerTool;
        Check(pDual.Crew == pSingle.Crew,
            "WP4 Iter2 F13-1 (1B-i): dual-shortage Crew matches exact 1.0x single-shortage Crew (" + pDual.Crew + " == " + pSingle.Crew + ")");
        Check(pDual.PlannedDelivered <= clothToolStoneShortfall + 1e-4 && pSingle.PlannedDelivered <= clothToolStoneShortfall + 1e-4,
            "WP4 Iter2 F13-1 (1B-i): dual-shortage PlannedDelivered (" + pDual.PlannedDelivered.ToString("F4") + ") <= exact 1.0x Cloth shortfall (" + clothToolStoneShortfall.ToString("F4") + ")");
        double maxGross1B = clothToolStoneShortfall / Math.Max(1e-6, 1.0 - pDual.LossRate);
        Check(pDual.RequestedGross <= maxGross1B + 1e-4,
            "WP4 Iter2 F13-1 (1B-i): dual-shortage RequestedGross (" + pDual.RequestedGross.ToString("F4") + ") <= usefulShortfall / (1 - lossRate) (" + maxGross1B.ToString("F4") + ")");

        // Probe 1B-ii: Default-config 20-pop dual-shortage non-rejection paradox regression.
        var wParadox = BuildFlatDualWorld(20, 1200, 200, 100, 20, localClay: 0, pots: 0, stoneDist: 3, addDistantClay: false);
        Check(wParadox.Config.ElderKernelSplit && wParadox.Config.SurplusFundedBirths,
            "WP4 Iter2 F13-1 (1B-ii): uses default ElderKernelSplit + SurplusFundedBirths config");
        var prepParadox = TurnPlanner.Prepare(wParadox, new Dictionary<int, List<Order>>(), null, exec);
        Check(prepParadox.ExpeditionPlans.TryGetValue(wParadox.Camps[0].Id, out var pParadox)
            && pParadox.Material == MaterialId.Stone && pParadox.Crew == 1,
            "WP4 Iter2 F13-1 (1B-ii): 20-pop dual-shortage camp does NOT reject profitable 1-crew Stone expedition");
        var recParadox = resolver.Resolve(wParadox, prepParadox);
        double paradoxTools = recParadox.Production.Where(p => p.Camp == wParadox.Camps[0].Id && (p.Good == CraftGood.Tools || p.Good == CraftGood.HandTools)).Sum(p => p.Output);
        double paradoxCloth = recParadox.Production.Where(p => p.Camp == wParadox.Camps[0].Id && p.Good == CraftGood.Cloth).Sum(p => p.Output);
        Check(paradoxTools > 0 && paradoxCloth > 0 && wParadox.Camps[0].ClothPerCapita >= 0.99,
            "WP4 Iter2 F13-1 (1B-ii): dual-shortage 20-pop camp crafts Tools/Cloth and achieves ClothPerCapita=" + wParadox.Camps[0].ClothPerCapita.ToString("F3"));
    }

    private static void Wp4Iter2F13DualMaterialDeadlockBootstrapRegression()
    {
        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);

        WorldState BuildDeadlockWorld(bool unlockConstruction, int fixedHousing = 25)
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.Expeditions = new ExpeditionSettings();
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(5, 8);
            c0.Population = 40;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = 5000;
            c0.AnimalFood = 800;
            c0.AquaticFood = 400;
            c0.Inventory.Stone = 0;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = 0;
            c0.Inventory.Cloth = 240;
            c0.Inventory.HandTools = 0;
            c0.Inventory.Tools = 0;
            c0.Inventory.Pots = 0;
            w.FixedHousing.Add(new FixedHousingStock { CampId = c0.Id, Tile = c0.Tile, Units = fixedHousing, LastUpdatedDays = w.Days });
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
            if (unlockConstruction) s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            MakeSustainableVillageFood(w, c0, cultivate: false);
            foreach (int t in w.Map.Radius(c0.Tile, 1))
            {
                w.Tiles[t].Food = 1200;
                w.Tiles[t].PotentialFood = 2400;
                for (int si = 0; si < 4; si++)
                {
                    w.Tiles[t].Seasons[si].MaxFood = 1200;
                    w.Tiles[t].Seasons[si].MaxPotentialFood = 2400;
                    w.Tiles[t].Seasons[si].FoodRecoveryPerDay = 0.25f;
                    w.Tiles[t].Seasons[si].BiomassRecoveryPerDay = 0.25f;
                }
            }

            w.Resources = CreateTestResources(w);
            int unit = Math.Max(1, w.Resources.SurfaceUnit);
            ushort qty500 = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(500.0 / unit)));
            w.Resources.Wood[c0.Tile] = qty500;
            int d2Tile = w.Map.At(7, 8);
            ExploreTiles(w, s0, new[] { c0.Tile, w.Map.At(6, 8), d2Tile });
            AddSurfaceResourceAndKnowledge(w, s0, d2Tile, MaterialId.Stone, 500, 3);
            AddSurfaceResourceAndKnowledge(w, s0, d2Tile, MaterialId.Clay, 500, 3);
            w.MaterialIndex = null;
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            Ownership.Bind(w);
            return w;
        }

        // Case 2A (pure Probe 1B-deadlock): ONLY Pots is material-blocked (by Stone + Clay); Turn 0 bootstraps exact 1.0x Stone, Turn 1 fetches Clay and crafts Tools + Pots.
        {
            var w = BuildDeadlockWorld(unlockConstruction: false, fixedHousing: 25);
            var c0 = w.Camps[0];
            var prep0 = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep0.ExpeditionPlans.TryGetValue(c0.Id, out var plan0) && plan0.Material == MaterialId.Stone && plan0.Crew > 0,
                "WP4 Iter2 F13-2 (2A pure deadlock): Turn 0 breaks dual-material Pots deadlock by bootstrapping Stone (mat=" + (plan0 != null ? plan0.Material.ToString() : "null") + ", crew=" + (plan0 != null ? plan0.Crew : 0) + ")");
            double potDem0 = NeolithicProduction.PotDemand(w, c0, w.Config.TurnDays / w.Config.DaysPerYear, c0.Population);
            double maxStoneShortfall0 = (potDem0 / ToolCoverageBudget.OutputsPerTool) * w.Config.Neolithic.StonePerTool;
            double maxGross0 = maxStoneShortfall0 / Math.Max(1e-6, 1.0 - plan0.LossRate);
            Check(plan0.RequestedGross <= maxGross0 + 1e-4,
                "WP4 Iter2 F13-2 (2A): Turn 0 Stone bootstrap obeys strict 1.0x F13.3 finite shortfall (" + plan0.RequestedGross.ToString("F2") + " <= " + maxGross0.ToString("F2") + ")");
            resolver.Resolve(w, prep0);
            Check(c0.Inventory.Stone > 0,
                "WP4 Iter2 F13-2 (2A): Turn 0 Stone bootstrap banks delivered Stone into Inventory.Stone (" + c0.Inventory.Stone.ToString("F2") + ")");

            var prep1 = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep1.ExpeditionPlans.TryGetValue(c0.Id, out var plan1) && plan1.Material == MaterialId.Clay && plan1.Crew > 0,
                "WP4 Iter2 F13-2 (2A): Turn 1 immediately fetches distant Clay using banked Stone");
            var rec1 = resolver.Resolve(w, prep1);
            double tools1 = rec1.Production.Where(p => p.Camp == c0.Id && (p.Good == CraftGood.Tools || p.Good == CraftGood.HandTools)).Sum(p => p.Output);
            double pots1 = rec1.Production.Where(p => p.Camp == c0.Id && (p.Good == CraftGood.Pots || p.Good == CraftGood.KilnPots)).Sum(p => p.Output);
            Check(tools1 > 0 && pots1 > 0,
                "WP4 Iter2 F13-2 (2A): Turn 1 crafts BOTH Tools (" + tools1.ToString("F2") + ") and Pots (" + pots1.ToString("F2") + ") cleanly");
            TurnResolver.Invariants(w);
        }

        // Case 2B (recurring Housing replacement + starved Pots): Turn 0 banks exact 1.0x Clay, Turn 1 fetches Stone and crafts Tools + Housing + Pots.
        {
            var w = BuildDeadlockWorld(unlockConstruction: true, fixedHousing: 9);
            var c0 = w.Camps[0];
            var prep0 = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep0.ExpeditionPlans.TryGetValue(c0.Id, out var plan0) && plan0.Material == MaterialId.Clay && plan0.Crew > 0,
                "WP4 Iter2 F13-2 (2B Clay bootstrap): Turn 0 banks Clay for starved Pots instead of starving Pots behind minor Housing upkeep");
            double potDem0 = NeolithicProduction.PotDemand(w, c0, w.Config.TurnDays / w.Config.DaysPerYear, c0.Population);
            double maxGross0 = (potDem0 * w.Config.Neolithic.ClayPerPot) / Math.Max(1e-6, 1.0 - plan0.LossRate);
            Check(plan0.RequestedGross <= maxGross0 + 1e-4,
                "WP4 Iter2 F13-2 (2B): Turn 0 Clay bootstrap obeys strict 1.0x F13.3 finite shortfall");
            resolver.Resolve(w, prep0);
            Check(c0.Inventory.Clay > 0, "WP4 Iter2 F13-2 (2B): Turn 0 banks delivered Clay into Inventory.Clay");

            var prep1 = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep1.ExpeditionPlans.TryGetValue(c0.Id, out var plan1) && plan1.Material == MaterialId.Stone && plan1.Crew > 0,
                "WP4 Iter2 F13-2 (2B): Turn 1 fetches Stone using banked Clay");
            var rec1 = resolver.Resolve(w, prep1);
            double tools1 = rec1.Production.Where(p => p.Camp == c0.Id && (p.Good == CraftGood.Tools || p.Good == CraftGood.HandTools)).Sum(p => p.Output);
            double pots1 = rec1.Production.Where(p => p.Camp == c0.Id && (p.Good == CraftGood.Pots || p.Good == CraftGood.KilnPots)).Sum(p => p.Output);
            Check(tools1 > 0 && pots1 > 0,
                "WP4 Iter2 F13-2 (2B): Turn 1 crafts BOTH Tools (" + tools1.ToString("F2") + ") and Pots (" + pots1.ToString("F2") + ")");
            TurnResolver.Invariants(w);
        }
    }

    private static void Wp4Iter2F13KilnWoodFuelNonDoubleCountRegression()
    {
        var exec = new PhaseExecution(1);

        WorldState BuildKilnWoodWorld(double localClay, double invWood)
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.Kilns = new KilnSettings();
            w.Config.Expeditions = new ExpeditionSettings();
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(5, 8);
            c0.Population = 60;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = 8000;
            c0.AnimalFood = 1200;
            c0.AquaticFood = 600;
            c0.Inventory.Stone = 0;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = invWood;
            c0.Inventory.Cloth = 0;
            c0.Inventory.HandTools = 0;
            c0.Inventory.Tools = 0;
            c0.Inventory.Pots = 0;
            w.FixedHousing.Add(new FixedHousingStock { CampId = c0.Id, Tile = c0.Tile, Units = 40, LastUpdatedDays = w.Days });
            w.Kilns = new Dictionary<int, KilnSite>
            {
                [c0.Tile] = new KilnSite { Camp = c0.Id, Tile = c0.Tile, Capacity = 20.0, LastUpdatedDays = w.Days }
            };
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
            s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
            s0.NeolithicTechnologies.Add(NeolithicTech.KilnFiring);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            MakeSustainableVillageFood(w, c0, cultivate: false);

            w.Resources = CreateTestResources(w);
            int unit = Math.Max(1, w.Resources.SurfaceUnit);
            ushort qty500 = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(500.0 / unit)));
            w.Resources.Stone[c0.Tile] = qty500;
            if (localClay > 0) w.Resources.Clay[c0.Tile] = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(localClay / unit)));

            int d2Tile = w.Map.At(7, 8);
            ExploreTiles(w, s0, new[] { c0.Tile, w.Map.At(6, 8), d2Tile });
            AddSurfaceResourceAndKnowledge(w, s0, d2Tile, MaterialId.Wood, 500, 3);
            w.MaterialIndex = null;
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            Ownership.Bind(w);
            return w;
        }

        // Case A (Probe 1C): Pass-1 KilnPots Wood fuel (2.0 from Inventory.Wood=2.0) must NOT be double-counted.
        var wKiln = BuildKilnWoodWorld(localClay: 500, invWood: 2.0);
        var prepKiln = TurnPlanner.Prepare(wKiln, new Dictionary<int, List<Order>>(), null, exec);
        Check(prepKiln.ExpeditionPlans.TryGetValue(wKiln.Camps[0].Id, out var kilnPlan) && kilnPlan.Material == MaterialId.Wood && kilnPlan.Crew > 0,
            "WP4 Iter2 F13-3 (1C): Kiln camp plans automatic Wood expedition");
        double years = wKiln.Config.TurnDays / wKiln.Config.DaysPerYear;
        var n = wKiln.Config.Neolithic;
        double clothUnits = NeolithicProduction.Demand(wKiln, wKiln.Camps[0], CraftGood.Cloth, years, 60, false, false, Array.Empty<KnownMaterialSource>());
        double potUnits = NeolithicProduction.PotDemand(wKiln, wKiln.Camps[0], years, 60);
        double maxKilnPots = KilnEconomy.FiringDemand(wKiln, wKiln.Camps[0], years, potUnits, Array.Empty<KnownMaterialSource>(), planStaffing: true, extraWood: potUnits * wKiln.Config.Kilns.FuelPerPot);
        double exactToolsWood = ((clothUnits + potUnits) / ToolCoverageBudget.OutputsPerTool) * n.WoodPerTool;
        double exactShortfall1C = Math.Max(0, exactToolsWood + maxKilnPots * wKiln.Config.Kilns.FuelPerPot - 2.0);
        Check(kilnPlan.PlannedDelivered <= exactShortfall1C + 1e-3,
            "WP4 Iter2 F13-3 (1C): Wood PlannedDelivered (" + kilnPlan.PlannedDelivered.ToString("F4") + ") does NOT double-count Pass-1 KilnPots fuel (exact<=" + exactShortfall1C.ToString("F4") + ")");

        // Case B: Zero local Clay must NOT inflate Wood shortfall with uncraftable KilnPots fuel.
        var wNoClay = BuildKilnWoodWorld(localClay: 0, invWood: 0.0);
        var prepNoClay = TurnPlanner.Prepare(wNoClay, new Dictionary<int, List<Order>>(), null, exec);
        Check(prepNoClay.ExpeditionPlans.TryGetValue(wNoClay.Camps[0].Id, out var noClayPlan) && noClayPlan.Material == MaterialId.Wood && noClayPlan.Crew > 0,
            "WP4 Iter2 F13-3 (zero-Clay): camp with zero local Clay plans automatic Wood expedition for Cloth tools");
        double exactClothOnlyToolsWood = (clothUnits / ToolCoverageBudget.OutputsPerTool) * n.WoodPerTool;
        Check(noClayPlan.PlannedDelivered <= exactClothOnlyToolsWood + 1e-3,
            "WP4 Iter2 F13-3 (zero-Clay): zero-Clay camp adds ZERO uncraftable KilnPots Wood fuel (" + noClayPlan.PlannedDelivered.ToString("F4") + " <= " + exactClothOnlyToolsWood.ToString("F4") + ")");
    }

    private static void Wp4Iter2F12BoundedInSupplyScoutExcursionRegression()
    {
        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);

        // Probe 5D: Watercraft Shallows island — InSupply scout discovers Stone, hits bounded ScoutExcursionTurns cap, returns & Reintegrates (never orbits 25 turns).
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.Expeditions = new ExpeditionSettings();
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(6, 6);
            c0.Population = 48;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = 5000;
            c0.AnimalFood = 1000;
            c0.AquaticFood = 500;
            c0.Inventory.Stone = 0;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = 80;
            c0.Inventory.Cloth = 200;
            s0.Technologies[(int)Technology.Watercraft] = true;
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            MakeSustainableVillageFood(w, c0, cultivate: true);
            foreach (int nb in w.Map.Neighbors(c0.Tile))
            {
                w.Tiles[nb].Environment = EnvironmentKind.Shallows;
                w.Tiles[nb].WaterBody = WaterKind.Saltwater;
                w.Tiles[nb].FreshwaterSource = FreshwaterSource.None;
                w.Tiles[nb].Freshwater = 0;
                w.Tiles[nb].ElevationLevel = 0;
                w.Tiles[nb].CultivationCapital = 0;
                w.Tiles[nb].CultivationOperator = -1;
                for (int si = 0; si < 4; si++) { w.Tiles[nb].Seasons[si].MaxFreshwater = 0; w.Tiles[nb].Seasons[si].AccessibleFreshwater = 0; }
            }
            w.Resources = CreateTestResources(w);
            int u = Math.Max(1, w.Resources.SurfaceUnit);
            w.Resources.Wood[c0.Tile] = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(500.0 / u)));
            int stoneTile = w.Map.At(8, 6);
            w.Resources.Stone[stoneTile] = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(500.0 / u)));
            w.MaterialIndex = null;
            Ownership.Bind(w);

            bool sawDispatch = false, sawReintegrate = false, sawPositiveExcursionSave = false;
            int rejected = 0;
            int maxSingleScoutExcursion = 0;
            for (int turn = 0; turn < 14; turn++)
            {
                var ai = AiPlanning.Decide(w, exec);
                var rec = resolver.Resolve(w, ai.Orders, ai.Traces);
                rejected += rec.Events.Count(e => e != null && e.StartsWith("Rejected ", StringComparison.Ordinal));
                if (rec.Orders != null && rec.Orders.Any(r => r != null && r.StartsWith("0:Reintegrate:", StringComparison.Ordinal) && r.EndsWith(":accepted", StringComparison.Ordinal)))
                    sawReintegrate = true;
                var scout = w.Hunters.FirstOrDefault(h => h.SourceCamp == c0.Id && h.ScoutObjective != ScoutObjective.None);
                if (scout != null)
                {
                    sawDispatch = true;
                    if (scout.ScoutExcursionTurns > maxSingleScoutExcursion) maxSingleScoutExcursion = scout.ScoutExcursionTurns;
                    if (scout.ScoutExcursionTurns >= 2 && !sawPositiveExcursionSave)
                    {
                        var loaded = SaveCodec.Load(SaveCodec.Save(w));
                        var loadedScout = loaded.Hunters.First(h => h.Id == scout.Id);
                        Check(loadedScout.ScoutExcursionTurns == scout.ScoutExcursionTurns,
                            "WP4 Iter2 F12-1: SaveCodec preserves Hunter.ScoutExcursionTurns (" + loadedScout.ScoutExcursionTurns + ")");
                        sawPositiveExcursionSave = true;
                    }
                }
                if (sawDispatch && sawReintegrate) break;
            }
            Check(rejected == 0, "WP4 Iter2 F12-1 (5D): Watercraft Shallows scout emitted zero rejected orders");
            Check(sawDispatch && sawReintegrate && sawPositiveExcursionSave,
                "WP4 Iter2 F12-1 (5D): Watercraft Shallows InSupply scout bounded excursion and Reintegrated (maxExcursion=" + maxSingleScoutExcursion + ")");

            // Validate rejects negative ScoutExcursionTurns.
            var wBad = SaveCodec.Load(SaveCodec.Save(w));
            wBad.Hunters.Add(new Hunter { Id = wBad.NextId++, Player = 0, SocietyId = wBad.Societies[0].Id, SourceCamp = wBad.Camps[0].Id, Tile = wBad.Camps[0].Tile, Population = 2, ScoutObjective = ScoutObjective.MaterialSearch, ScoutExcursionTurns = -1 });
            bool threwNeg = false;
            try { ExpeditionEconomy.Validate(wBad); } catch (InvalidOperationException) { threwNeg = true; }
            Check(threwNeg, "WP4 Iter2 F12-1: ExpeditionEconomy.Validate rejects negative ScoutExcursionTurns");
        }

        // Probe 10A: Flat-land Neolithic village with ProvisionSurplusFood in [0.5, 1.0)x — InSupply scout returns & Reintegrates cleanly instead of orbiting forever.
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.Expeditions = new ExpeditionSettings();
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(10, 8);
            c0.Population = 32;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            double consPerTurn = w.Config.Consumption * w.Config.GenerationIntervals;
            double reserveFloor = c0.Population * consPerTurn * w.Config.CampProvisionReserveTurns;
            double targetSurplus = 4 * consPerTurn * 0.75; // strictly in [0.5, 1.0)x for scoutPop=4
            c0.PlantFood = reserveFloor + targetSurplus;
            c0.AnimalFood = 0;
            c0.AquaticFood = 0;
            c0.Inventory.Stone = 100;
            c0.Inventory.Wood = 100;
            c0.Inventory.Clay = 0;
            c0.Inventory.Pots = 10;
            c0.Inventory.Cloth = 200;
            w.FixedHousing.Add(new FixedHousingStock { CampId = c0.Id, Tile = c0.Tile, Units = 15, LastUpdatedDays = w.Days });
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            MakeSustainableVillageFood(w, c0, cultivate: true);
            w.Resources = CreateTestResources(w);
            int u = Math.Max(1, w.Resources.SurfaceUnit);
            ushort rich = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(600.0 / u)));
            w.Resources.Stone[c0.Tile] = rich;
            w.Resources.Wood[c0.Tile] = rich;
            w.MaterialIndex = null;
            Ownership.Bind(w);

            bool sawDispatch = false, sawReintegrate = false;
            int rejected = 0;
            for (int turn = 0; turn < 12; turn++)
            {
                var ai = AiPlanning.Decide(w, exec);
                var rec = resolver.Resolve(w, ai.Orders, ai.Traces);
                rejected += rec.Events.Count(e => e != null && e.StartsWith("Rejected ", StringComparison.Ordinal));
                if (w.Hunters.Any(h => h.SourceCamp == c0.Id && h.ScoutObjective != ScoutObjective.None)) sawDispatch = true;
                if (rec.Orders != null && rec.Orders.Any(r => r != null && r.StartsWith("0:Reintegrate:", StringComparison.Ordinal) && r.EndsWith(":accepted", StringComparison.Ordinal)))
                    sawReintegrate = true;
                if (sawDispatch && sawReintegrate) break;
            }
            Check(rejected == 0, "WP4 Iter2 F12-1 (10A): flat-land [0.5,1.0) surplus scout emitted zero rejected orders");
            Check(sawDispatch && sawReintegrate,
                "WP4 Iter2 F12-1 (10A): flat-land InSupply scout returned and Reintegrated within bounded turns instead of infinite orbit");
        }
    }

    private static void Wp4Iter2F12BoxedInCampZeroChurnRegression()
    {
        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);

        WorldState BuildBoxedCamp(Action<WorldState, int> ringMutator, bool watercraft = false)
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.Expeditions = new ExpeditionSettings();
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(6, 6);
            c0.Population = 40;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = 5000;
            c0.AnimalFood = 1000;
            c0.AquaticFood = 500;
            c0.Inventory.Stone = 0;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = 80;
            s0.Technologies[(int)Technology.Watercraft] = watercraft;
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            w.Resources = CreateTestResources(w);
            w.MaterialIndex = null;
            foreach (int nb in w.Map.Neighbors(c0.Tile))
                ringMutator(w, nb);
            Ownership.Bind(w);
            return w;
        }

        // 5A: Peak ring (ElevationLevel == 10).
        {
            var w = BuildBoxedCamp((world, t) => { world.Tiles[t].ElevationLevel = 10; world.Tiles[t].Relief = Relief.Mountain; });
            var obs = new AgentObservationBuilder().Build(w, 0);
            var dec = new HeuristicTribePolicy().Decide(obs, w.Camps[0].Mandate);
            Check(!dec.Orders.Any(o => o.Entity == w.Camps[0].Id && o.Kind == OrderKind.Dispatch),
                "WP4 Iter2 F12-2 (5A): Peak-ring boxed-in camp emits zero scout dispatches");
        }

        // 5B: Ocean island.
        {
            var w = BuildBoxedCamp((world, t) =>
            {
                world.Tiles[t].Environment = EnvironmentKind.Ocean;
                world.Tiles[t].WaterBody = WaterKind.Saltwater;
                world.Tiles[t].FreshwaterSource = FreshwaterSource.None;
                world.Tiles[t].Freshwater = 0;
                world.Tiles[t].ElevationLevel = 0;
                for (int si = 0; si < 4; si++) { world.Tiles[t].Seasons[si].MaxFreshwater = 0; world.Tiles[t].Seasons[si].AccessibleFreshwater = 0; }
            });
            var obs = new AgentObservationBuilder().Build(w, 0);
            var dec = new HeuristicTribePolicy().Decide(obs, w.Camps[0].Mandate);
            Check(!dec.Orders.Any(o => o.Entity == w.Camps[0].Id && o.Kind == OrderKind.Dispatch),
                "WP4 Iter2 F12-2 (5B): Ocean-island boxed-in camp emits zero scout dispatches");
        }

        // 5C: Shallows ring without Watercraft — 6 turns zero dispatches, zero hunters, zero NextId churn.
        {
            var w = BuildBoxedCamp((world, t) =>
            {
                world.Tiles[t].Environment = EnvironmentKind.Shallows;
                world.Tiles[t].WaterBody = WaterKind.Saltwater;
                world.Tiles[t].FreshwaterSource = FreshwaterSource.None;
                world.Tiles[t].Freshwater = 0;
                world.Tiles[t].ElevationLevel = 0;
                for (int si = 0; si < 4; si++) { world.Tiles[t].Seasons[si].MaxFreshwater = 0; world.Tiles[t].Seasons[si].AccessibleFreshwater = 0; }
            }, watercraft: false);
            int startNextId = w.NextId;
            int totalDispatches = 0;
            for (int turn = 0; turn < 6; turn++)
            {
                var ai = AiPlanning.Decide(w, exec);
                if (ai.Orders.TryGetValue(0, out var p0Orders))
                    totalDispatches += p0Orders.Count(o => o.Entity == w.Camps[0].Id && o.Kind == OrderKind.Dispatch);
                resolver.Resolve(w, ai.Orders, ai.Traces);
            }
            Check(totalDispatches == 0 && w.Hunters.Count(h => h.Player == 0) == 0 && w.NextId == startNextId,
                "WP4 Iter2 F12-2 (5C): Shallows-without-Watercraft boxed-in camp has zero dispatches and zero NextId churn across 6 turns");
        }
    }

    private static void Wp4Iter2F12ReturningScoutWaitAndConcaveUWallRegression()
    {
        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);

        // Probe 3C: Returning scout already standing on relocating camp's planned destination waits (NoOp) instead of stepping away, then Reintegrates next turn.
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.Expeditions = new ExpeditionSettings();
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(6, 6);
            c0.IsVillage = false;
            c0.Population = 24;
            c0.PlantFood = 500;
            c0.AnimalFood = 0;
            c0.AquaticFood = 0;
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            // Make camp tile barren and one adjacent tile lush so mobile camp deterministically chooses Move onto targetTile.
            int targetTile = w.Map.At(7, 6);
            foreach (int t in w.Map.Radius(c0.Tile, 2))
            {
                w.Tiles[t].Food = 2;
                w.Tiles[t].PotentialFood = 4;
                w.Tiles[t].Freshwater = 2;
                for (int si = 0; si < 4; si++) { w.Tiles[t].Seasons[si].MaxFood = 2; w.Tiles[t].Seasons[si].MaxPotentialFood = 4; w.Tiles[t].Seasons[si].MaxFreshwater = 2; w.Tiles[t].Seasons[si].AccessibleFreshwater = 2; }
            }
            foreach (int t in w.Map.Radius(targetTile, 1))
            {
                if (t == c0.Tile) continue;
                w.Tiles[t].Food = 260;
                w.Tiles[t].PotentialFood = 520;
                w.Tiles[t].Freshwater = 200;
                for (int si = 0; si < 4; si++) { w.Tiles[t].Seasons[si].MaxFood = 260; w.Tiles[t].Seasons[si].MaxPotentialFood = 520; w.Tiles[t].Seasons[si].MaxFreshwater = 200; w.Tiles[t].Seasons[si].AccessibleFreshwater = 200; }
            }
            var obsProbe = new AgentObservationBuilder().Build(w, 0);
            var decProbe = new HeuristicTribePolicy().Decide(obsProbe, c0.Mandate);
            var campMove = decProbe.Orders.FirstOrDefault(o => o.Entity == c0.Id && o.Kind == OrderKind.Move && o.Destination >= 0);
            Check(campMove != null, "WP4 Iter2 F12-3 (3C): mobile camp chooses to relocate to lush neighbor");
            int plannedDest = campMove.Destination;

            var returningScout = new Hunter
            {
                Id = w.NextId++,
                Player = 0,
                SocietyId = s0.Id,
                SourceCamp = c0.Id,
                Tile = plannedDest,
                Population = 3,
                ScoutObjective = ScoutObjective.MaterialSearch,
                ScoutTargetTile = plannedDest,
                ScoutHomeReturn = true
            };
            w.Hunters.Add(returningScout);
            Ownership.Bind(w);

            var obs1 = new AgentObservationBuilder().Build(w, 0);
            var dec1 = new HeuristicTribePolicy().Decide(obs1, c0.Mandate);
            var cOrder1 = dec1.Orders.FirstOrDefault(o => o.Entity == c0.Id);
            var sOrder1 = dec1.Orders.FirstOrDefault(o => o.Entity == returningScout.Id);
            Check(cOrder1 != null && cOrder1.Kind == OrderKind.Move && cOrder1.Destination == plannedDest,
                "WP4 Iter2 F12-3 (3C): camp still relocates onto plannedDest=" + plannedDest);
            Check(sOrder1 != null && sOrder1.Kind == OrderKind.NoOp && sOrder1.HasScoutMetadata && sOrder1.ScoutHomeReturn && sOrder1.ScoutTargetTile == plannedDest,
                "WP4 Iter2 F12-3 (3C): returning scout on relocating homeTile emits NoOp (waits) instead of stepping away");
            resolver.Resolve(w, new Dictionary<int, List<Order>> { [0] = dec1.Orders }, new[] { dec1.Trace });
            Check(c0.Tile == plannedDest && returningScout.Tile == plannedDest,
                "WP4 Iter2 F12-3 (3C): camp arrives on scout's tile cleanly");

            var obs2 = new AgentObservationBuilder().Build(w, 0);
            var dec2 = new HeuristicTribePolicy().Decide(obs2, c0.Mandate);
            var sOrder2 = dec2.Orders.FirstOrDefault(o => o.Entity == returningScout.Id);
            Check(sOrder2 != null && sOrder2.Kind == OrderKind.Reintegrate,
                "WP4 Iter2 F12-3 (3C): scout immediately Reintegrates on Turn 2");
        }

        // Probe 10B: Concave U-wall barrier with shortest known path > scoutMaxRange + 4 — returning scout exits pocket cleanly without oscillating and Reintegrates.
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.Expeditions = new ExpeditionSettings();
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(6, 8);
            c0.IsVillage = true;
            c0.Population = 30;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = 5000;
            c0.AnimalFood = 1000;
            c0.AquaticFood = 500;
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            MakeSustainableVillageFood(w, c0, cultivate: true);

            // Build U-shaped Elevation-10 mountain barrier: vertical spine x=9, y=5..11; top/bottom arms y=5 & y=11 for x=9..15.
            for (int y = 5; y <= 11; y++)
            {
                int t = w.Map.At(9, y);
                w.Tiles[t].ElevationLevel = 10;
                w.Tiles[t].Relief = Relief.Mountain;
            }
            for (int x = 9; x <= 15; x++)
            {
                int top = w.Map.At(x, 5);
                int bot = w.Map.At(x, 11);
                w.Tiles[top].ElevationLevel = 10; w.Tiles[top].Relief = Relief.Mountain;
                w.Tiles[bot].ElevationLevel = 10; w.Tiles[bot].Relief = Relief.Mountain;
            }
            // Explore entire map so known-graph path around x=16 is known.
            ExploreTiles(w, s0, Enumerable.Range(0, w.Tiles.Length));

            var scout = new Hunter
            {
                Id = w.NextId++,
                Player = 0,
                SocietyId = s0.Id,
                SourceCamp = c0.Id,
                Tile = w.Map.At(10, 8),
                Population = 3,
                CarriedFood = 2000,
                ScoutObjective = ScoutObjective.MaterialSearch,
                ScoutTargetTile = c0.Tile,
                ScoutHomeReturn = true
            };
            w.Hunters.Add(scout);
            Ownership.Bind(w);

            bool reintegrated = false;
            int rejected = 0;
            for (int turn = 0; turn < 18; turn++)
            {
                var ai = AiPlanning.Decide(w, exec);
                var rec = resolver.Resolve(w, ai.Orders, ai.Traces);
                rejected += rec.Events.Count(e => e != null && e.StartsWith("Rejected ", StringComparison.Ordinal));
                if (!w.Hunters.Any(h => h.Id == scout.Id))
                {
                    reintegrated = true;
                    break;
                }
            }
            Check(rejected == 0, "WP4 Iter2 F12-4 (10B): concave U-wall return emitted zero rejected orders");
            Check(reintegrated, "WP4 Iter2 F12-4 (10B): returning scout navigated around concave U-wall (>scoutMaxRange+4) and Reintegrated cleanly");
        }
    }

    private static void Wp4Iter3F13Case2BSafetyAndFallbackRegression()
    {
        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);

        WorldState BuildCase2BWorld(int pop, int fixedHousing, double cloth, double invStone, bool elderKernelSplit, bool unlockPottery, bool addClayD4, int clayDist = 2)
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.ElderKernelSplit = elderKernelSplit;
            w.Config.Expeditions = new ExpeditionSettings();
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(5, 8);
            c0.Population = pop;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = 5000;
            c0.AnimalFood = 800;
            c0.AquaticFood = 400;
            c0.Inventory.Stone = invStone;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = 0;
            c0.Inventory.Cloth = cloth;
            c0.Inventory.HandTools = 0;
            c0.Inventory.Tools = 0;
            c0.Inventory.Pots = 0;
            if (fixedHousing > 0)
                w.FixedHousing.Add(new FixedHousingStock { CampId = c0.Id, Tile = c0.Tile, Units = fixedHousing, LastUpdatedDays = w.Days });
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            if (unlockPottery) s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
            s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            MakeSustainableVillageFood(w, c0, cultivate: false);
            foreach (int t in w.Map.Radius(c0.Tile, 1))
            {
                w.Tiles[t].Food = 1500;
                w.Tiles[t].PotentialFood = 3000;
                for (int si = 0; si < 4; si++)
                {
                    w.Tiles[t].Seasons[si].MaxFood = 1500;
                    w.Tiles[t].Seasons[si].MaxPotentialFood = 3000;
                    w.Tiles[t].Seasons[si].FoodRecoveryPerDay = 0.25f;
                    w.Tiles[t].Seasons[si].BiomassRecoveryPerDay = 0.25f;
                }
            }

            w.Resources = CreateTestResources(w);
            int unit = Math.Max(1, w.Resources.SurfaceUnit);
            ushort qty500 = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(500.0 / unit)));
            w.Resources.Wood[c0.Tile] = qty500;
            int maxExplore = addClayD4 ? Math.Max(2, clayDist) : 2;
            var explored = new List<int> { c0.Tile };
            for (int dx = 1; dx <= maxExplore; dx++) explored.Add(w.Map.At(5 + dx, 8));
            ExploreTiles(w, s0, explored);
            AddSurfaceResourceAndKnowledge(w, s0, w.Map.At(7, 8), MaterialId.Stone, 500, 3);
            if (addClayD4)
                AddSurfaceResourceAndKnowledge(w, s0, w.Map.At(5 + clayDist, 8), MaterialId.Clay, 500, 3);
            w.MaterialIndex = null;
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            Ownership.Bind(w);
            return w;
        }

        // 1A: Default-config Pass-2 fallback to savedBest (discovering d=4 Clay must NEVER discard valid d=2 Stone).
        {
            var wNoClay = BuildCase2BWorld(pop: 36, fixedHousing: 7, cloth: 240, invStone: 0.0, elderKernelSplit: true, unlockPottery: true, addClayD4: false);
            var prepNoClay = TurnPlanner.Prepare(wNoClay, new Dictionary<int, List<Order>>(), null, exec);
            Check(prepNoClay.ExpeditionPlans.TryGetValue(wNoClay.Camps[0].Id, out var basePlan) && basePlan.Material == MaterialId.Stone && basePlan.Crew > 0,
                "WP4 Iter3 F13-1 (1A baseline): without d=4 Clay, default-config camp commits d=2 Stone expedition");

            var wWithClay = BuildCase2BWorld(pop: 36, fixedHousing: 7, cloth: 240, invStone: 0.0, elderKernelSplit: true, unlockPottery: true, addClayD4: true, clayDist: 4);
            var prepWithClay = TurnPlanner.Prepare(wWithClay, new Dictionary<int, List<Order>>(), null, exec);
            Check(prepWithClay.ExpeditionPlans.TryGetValue(wWithClay.Camps[0].Id, out var planWithClay) && planWithClay.Crew > 0 && planWithClay.PlannedDelivered > 0,
                "WP4 Iter3 F13-1 (1A fallback): discovering d=4 Clay NEVER discards valid savedBest expedition (got " + (planWithClay != null ? planWithClay.Material + " crew=" + planWithClay.Crew : "null") + ")");
            var rec = resolver.Resolve(wWithClay, prepWithClay);
            var rep = rec.ExpeditionReports.FirstOrDefault(r => r.Camp == wWithClay.Camps[0].Id);
            Check(rep != null && rep.Status == "Completed" && rep.Delivered > 0,
                "WP4 Iter3 F13-1 (1A fallback): retained/fallback expedition completes cleanly with positive delivery");
            TurnResolver.Invariants(wWithClay);

            // Tight-food Pass-2 fallback check: d=4 Clay incurs higher ProvisionFood than d=2 Stone; even when d=4 Clay cannot pass Pass 2, fallback recovers d=2 Stone instead of returning null.
            var wTightNoClay = BuildCase2BWorld(pop: 36, fixedHousing: 7, cloth: 240, invStone: 0.0, elderKernelSplit: true, unlockPottery: true, addClayD4: false);
            wTightNoClay.Camps[0].PlantFood = 2600;
            wTightNoClay.Camps[0].AnimalFood = 0;
            wTightNoClay.Camps[0].AquaticFood = 0;
            var prepTightBase = TurnPlanner.Prepare(wTightNoClay, new Dictionary<int, List<Order>>(), null, exec);
            Check(prepTightBase.ExpeditionPlans.TryGetValue(wTightNoClay.Camps[0].Id, out var tightBase) && tightBase.Material == MaterialId.Stone && tightBase.Crew > 0,
                "WP4 Iter3 F13-1 (1A tight-food baseline): tight-food camp without d=4 Clay commits d=2 Stone");

            var wTight = BuildCase2BWorld(pop: 36, fixedHousing: 7, cloth: 240, invStone: 0.0, elderKernelSplit: true, unlockPottery: true, addClayD4: true, clayDist: 4);
            wTight.Camps[0].PlantFood = 2600;
            wTight.Camps[0].AnimalFood = 0;
            wTight.Camps[0].AquaticFood = 0;
            var prepTight = TurnPlanner.Prepare(wTight, new Dictionary<int, List<Order>>(), null, exec);
            Check(prepTight.ExpeditionPlans.TryGetValue(wTight.Camps[0].Id, out var tightPlan) && tightPlan.Crew > 0 && tightPlan.PlannedDelivered > 0,
                "WP4 Iter3 F13-1 (1A tight-food fallback): camp still commits valid expedition instead of discarding savedBest");
            TurnResolver.Invariants(wTight);
        }

        // 1B: ElderKernelSplit == false with 0% Cloth must NEVER let Case 2B preempt clothing Stone expedition.
        {
            var w = BuildCase2BWorld(pop: 40, fixedHousing: 9, cloth: 0, invStone: 0, elderKernelSplit: false, unlockPottery: true, addClayD4: true, clayDist: 2);
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep.ExpeditionPlans.TryGetValue(w.Camps[0].Id, out var plan) && plan.Material == MaterialId.Stone && plan.Crew > 0,
                "WP4 Iter3 F13-1 (1B ElderKernelSplit=false): 0%-clothing camp chooses Stone, never preempted by Case 2B Clay (got " + (plan != null ? plan.Material.ToString() : "null") + ")");
            resolver.Resolve(w, prep);
            Check(w.Camps[0].ClothPerCapita > 0.5,
                "WP4 Iter3 F13-1 (1B ElderKernelSplit=false): camp crafts clothing cleanly instead of resolving 0.0000 (ClothPerCapita=" + w.Camps[0].ClothPerCapita.ToString("F3") + ")");
            TurnResolver.Invariants(w);
        }

        // 1C: TargetPots == 0 (natural storage already covers reserve) must NEVER trigger Case 2B or leak Housing into Clay bootReqs.
        {
            var w = BuildCase2BWorld(pop: 40, fixedHousing: 9, cloth: 240, invStone: 0, elderKernelSplit: true, unlockPottery: false, addClayD4: true, clayDist: 2);
            w.Config.GrowthReserveYears = 1.0;
            double rawTarget = NeolithicProduction.TargetPots(w, w.Camps[0], w.Config.TurnDays / w.Config.DaysPerYear, w.Camps[0].Population);
            Check(rawTarget <= 1e-9, "WP4 Iter3 F13-1 (1C): fixture has TargetPots == 0 (got " + rawTarget.ToString("F4") + ")");
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep.ExpeditionPlans.TryGetValue(w.Camps[0].Id, out var plan) && plan.Material == MaterialId.Stone && plan.Crew > 0,
                "WP4 Iter3 F13-1 (1C TargetPots==0): Case 2B never triggers when TargetPots == 0; camp fetches Stone for Housing (got " + (plan != null ? plan.Material.ToString() : "null") + ")");
            resolver.Resolve(w, prep);
            Check(w.Camps[0].Inventory.Clay <= 1e-9,
                "WP4 Iter3 F13-1 (1C TargetPots==0): zero raw Clay banked when TargetPots == 0");
            TurnResolver.Invariants(w);
        }
    }

    private static void Wp4Iter3F13Case2AResidualStoneDeadlockRegression()
    {
        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);

        WorldState BuildResidualWorld(double invStone, double handTools, bool uneconomicClay = false)
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.Expeditions = new ExpeditionSettings();
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(5, 8);
            c0.Population = 40;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = 5000;
            c0.AnimalFood = 800;
            c0.AquaticFood = 400;
            c0.Inventory.Stone = invStone;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = 0;
            c0.Inventory.Cloth = 400;
            c0.Inventory.HandTools = handTools;
            c0.Inventory.Tools = 0;
            c0.Inventory.Pots = 0;
            w.FixedHousing.Add(new FixedHousingStock { CampId = c0.Id, Tile = c0.Tile, Units = 25, LastUpdatedDays = w.Days });
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            MakeSustainableVillageFood(w, c0, cultivate: false);
            foreach (int t in w.Map.Radius(c0.Tile, 1))
            {
                w.Tiles[t].Food = 1200;
                w.Tiles[t].PotentialFood = 2400;
                for (int si = 0; si < 4; si++)
                {
                    w.Tiles[t].Seasons[si].MaxFood = 1200;
                    w.Tiles[t].Seasons[si].MaxPotentialFood = 2400;
                    w.Tiles[t].Seasons[si].FoodRecoveryPerDay = 0.25f;
                    w.Tiles[t].Seasons[si].BiomassRecoveryPerDay = 0.25f;
                }
            }

            w.Resources = CreateTestResources(w);
            int unit = Math.Max(1, w.Resources.SurfaceUnit);
            ushort qty500 = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(500.0 / unit)));
            w.Resources.Wood[c0.Tile] = qty500;
            int stoneTile = w.Map.At(7, 8);
            ExploreTiles(w, s0, new[] { c0.Tile, w.Map.At(6, 8), stoneTile });
            AddSurfaceResourceAndKnowledge(w, s0, stoneTile, MaterialId.Stone, 500, 3);
            if (!uneconomicClay)
            {
                AddSurfaceResourceAndKnowledge(w, s0, stoneTile, MaterialId.Clay, 500, 3);
            }
            else
            {
                // Place Clay at d=4 across steep ruggedness so routeYield < 0.15 * localClayRate while d=2 flat Stone stays economic.
                w.Config.Expeditions.RuggednessTravelScale = 40.0;
                w.Config.Expeditions.TravelDaysPerHex = 8.0;
                var clayPath = new[] { w.Map.At(4, 8), w.Map.At(3, 8), w.Map.At(2, 8), w.Map.At(1, 8) };
                w.Tiles[clayPath[0]].Elevation = 0.92f;
                w.Tiles[clayPath[1]].Elevation = 0.52f;
                w.Tiles[clayPath[2]].Elevation = 0.94f;
                w.Tiles[clayPath[3]].Elevation = 0.52f;
                ExploreTiles(w, s0, clayPath);
                AddSurfaceResourceAndKnowledge(w, s0, w.Map.At(1, 8), MaterialId.Clay, 500, 3);
            }
            w.MaterialIndex = null;
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            Ownership.Bind(w);
            return w;
        }

        // 2A: Residual Inventory.Stone = 0.5 resolves cleanly (Turn 0 Stone -> Turn 1 Clay -> crafts Tools + Pots).
        {
            var w = BuildResidualWorld(invStone: 0.5, handTools: 0.0);
            var c0 = w.Camps[0];
            var prep0 = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep0.ExpeditionPlans.TryGetValue(c0.Id, out var plan0) && plan0.Material == MaterialId.Stone && plan0.Crew > 0,
                "WP4 Iter3 F13-2 (2A invStone=0.5): Turn 0 bootstraps exact remaining Stone (got " + (plan0 != null ? plan0.Material.ToString() : "null") + ")");
            double potDem0 = NeolithicProduction.PotDemand(w, c0, w.Config.TurnDays / w.Config.DaysPerYear, c0.Population);
            double exactRemStone = Math.Max(0, (potDem0 / ToolCoverageBudget.OutputsPerTool) * w.Config.Neolithic.StonePerTool - 0.5);
            double maxGross0 = exactRemStone / Math.Max(1e-6, 1.0 - plan0.LossRate);
            Check(plan0.RequestedGross <= maxGross0 + 1e-4,
                "WP4 Iter3 F13-2 (2A invStone=0.5): Turn 0 Stone subtracts existing 0.5 Stone cleanly (" + plan0.RequestedGross.ToString("F2") + " <= " + maxGross0.ToString("F2") + ")");
            resolver.Resolve(w, prep0);
            Check(c0.Inventory.Stone > 0.5, "WP4 Iter3 F13-2 (2A invStone=0.5): Turn 0 banks delivered Stone");

            var prep1 = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep1.ExpeditionPlans.TryGetValue(c0.Id, out var plan1) && plan1.Material == MaterialId.Clay && plan1.Crew > 0,
                "WP4 Iter3 F13-2 (2A invStone=0.5): Turn 1 fetches Clay");
            var rec1 = resolver.Resolve(w, prep1);
            double tools1 = rec1.Production.Where(p => p.Camp == c0.Id && (p.Good == CraftGood.Tools || p.Good == CraftGood.HandTools)).Sum(p => p.Output);
            double pots1 = rec1.Production.Where(p => p.Camp == c0.Id && (p.Good == CraftGood.Pots || p.Good == CraftGood.KilnPots)).Sum(p => p.Output);
            Check(tools1 > 0 && pots1 > 0, "WP4 Iter3 F13-2 (2A invStone=0.5): Turn 1 crafts BOTH Tools (" + tools1.ToString("F2") + ") and Pots (" + pots1.ToString("F2") + ")");
            TurnResolver.Invariants(w);
        }

        // 2B: Residual HandTools = 0.1 resolves cleanly (Turn 0 Stone -> Turn 1 Clay -> crafts Tools + Pots).
        {
            var w = BuildResidualWorld(invStone: 0.0, handTools: 0.1);
            var c0 = w.Camps[0];
            var prep0 = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep0.ExpeditionPlans.TryGetValue(c0.Id, out var plan0) && plan0.Material == MaterialId.Stone && plan0.Crew > 0,
                "WP4 Iter3 F13-2 (2B handTools=0.1): Turn 0 bootstraps remaining Stone (got " + (plan0 != null ? plan0.Material.ToString() : "null") + ")");
            resolver.Resolve(w, prep0);

            var prep1 = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep1.ExpeditionPlans.TryGetValue(c0.Id, out var plan1) && plan1.Material == MaterialId.Clay && plan1.Crew > 0,
                "WP4 Iter3 F13-2 (2B handTools=0.1): Turn 1 fetches Clay");
            var rec1 = resolver.Resolve(w, prep1);
            double tools1 = rec1.Production.Where(p => p.Camp == c0.Id && (p.Good == CraftGood.Tools || p.Good == CraftGood.HandTools)).Sum(p => p.Output);
            double pots1 = rec1.Production.Where(p => p.Camp == c0.Id && (p.Good == CraftGood.Pots || p.Good == CraftGood.KilnPots)).Sum(p => p.Output);
            Check(tools1 > 0 && pots1 > 0, "WP4 Iter3 F13-2 (2B handTools=0.1): Turn 1 crafts BOTH Tools (" + tools1.ToString("F2") + ") and Pots (" + pots1.ToString("F2") + ")");
            TurnResolver.Invariants(w);
        }

        // 2C: Uneconomic distant Clay (below 15% yield floor) must NOT trigger wasteful Stone bootstrap.
        {
            var w = BuildResidualWorld(invStone: 0.0, handTools: 0.0, uneconomicClay: true);
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(!prep.ExpeditionPlans.TryGetValue(w.Camps[0].Id, out var plan) || plan.Crew == 0,
                "WP4 Iter3 F13-2 (2C complementary yield floor): uneconomic Clay (<15% yield floor) blocks wasteful Stone bootstrap");
        }
    }

    private static void Wp4Iter3F13OptimizeCrewPlanConvexityAndBimodalRegression()
    {
        var exec = new PhaseExecution(1);

        ExpeditionPlan RunAtCap(int pop, int capPercent, double baseHaul, double extraProv, double plantFood)
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.Expeditions = new ExpeditionSettings
            {
                BaseHaulPerWorkerYear = baseHaul,
                ExtraProvisionFoodPerWorkerYear = extraProv
            };
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(5, 8);
            c0.Population = pop;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = plantFood;
            c0.AnimalFood = 200;
            c0.AquaticFood = 100;
            c0.Inventory.Stone = 0;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = 0;
            c0.Inventory.Cloth = 0;
            c0.Inventory.HandTools = 0;
            c0.Inventory.Tools = 0;
            c0.Inventory.Pots = 100;
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
            s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = capPercent };
            float tileFoodAmt = pop > 100 ? 10000f : 800f;
            foreach (int t in w.Map.Radius(c0.Tile, 1))
            {
                w.Tiles[t].Food = tileFoodAmt;
                w.Tiles[t].PotentialFood = tileFoodAmt * 2;
                for (int si = 0; si < 4; si++)
                {
                    w.Tiles[t].Seasons[si].MaxFood = tileFoodAmt;
                    w.Tiles[t].Seasons[si].MaxPotentialFood = tileFoodAmt * 2;
                    w.Tiles[t].Seasons[si].FoodRecoveryPerDay = 0.25f;
                    w.Tiles[t].Seasons[si].BiomassRecoveryPerDay = 0.25f;
                }
            }
            w.Resources = CreateTestResources(w);
            int unit = Math.Max(1, w.Resources.SurfaceUnit);
            double localMatQty = pop > 100 ? 8000.0 : 500.0;
            ushort qtyLocal = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(localMatQty / unit)));
            w.Resources.Wood[c0.Tile] = qtyLocal;
            w.Resources.Clay[c0.Tile] = qtyLocal;
            int stoneTile = w.Map.At(7, 8);
            ExploreTiles(w, s0, new[] { c0.Tile, w.Map.At(6, 8), stoneTile });
            AddSurfaceResourceAndKnowledge(w, s0, stoneTile, MaterialId.Stone, pop > 100 ? 8000 : 2000, 3);
            w.MaterialIndex = null;
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            Ownership.Bind(w);

            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            return prep.ExpeditionPlans.TryGetValue(c0.Id, out var plan) ? plan : null;
        }

        // 3A: Challenger #2 Defect 4 bimodal OperatingReserve boundary (cap = 6 vs cap = 7..12 must never drop from crew=4 to crew=2).
        var p6 = RunAtCap(pop: 80, capPercent: 6, baseHaul: 0.5, extraProv: 2.0, plantFood: 10240);
        Check(p6 != null && p6.Crew > 0, "WP4 Iter3 F13-3 (3A): cap=6 commits profitable Stone expedition");
        int[] widerCaps = new[] { 7, 8, 10, 12 };
        for (int i = 0; i < widerCaps.Length; i++)
        {
            var pw = RunAtCap(pop: 80, capPercent: widerCaps[i], baseHaul: 0.5, extraProv: 2.0, plantFood: 10240);
            Check(pw != null && pw.Crew >= p6.Crew && pw.PlannedDelivered >= p6.PlannedDelivered - 1e-9,
                "WP4 Iter3 F13-3 (3A): widening MaxCrewPercent from 6 to " + widerCaps[i] + " never regresses to inferior local peak (cap6 crew=" + p6.Crew + " del=" + p6.PlannedDelivered.ToString("F2") + ", cap" + widerCaps[i] + " crew=" + (pw != null ? pw.Crew : 0) + " del=" + (pw != null ? pw.PlannedDelivered.ToString("F2") : "0") + ")");
        }

        // 3B: Large mature-empire crew > 32 kink-partition search (pop=1000, baseHaul=0.5 above 15% floor, cap=10 vs cap=20).
        var pLarge10 = RunAtCap(pop: 1000, capPercent: 10, baseHaul: 0.5, extraProv: 0.5, plantFood: 220000);
        var pLarge20 = RunAtCap(pop: 1000, capPercent: 20, baseHaul: 0.5, extraProv: 0.5, plantFood: 220000);
        Check(pLarge10 != null && pLarge10.Crew > 32 && pLarge20 != null && pLarge20.Crew >= pLarge10.Crew && pLarge20.PlannedDelivered >= pLarge10.PlannedDelivered - 1e-9,
            "WP4 Iter3 F13-3 (3B large crew > 32): kink-partitioned OptimizeCrewPlan scales cleanly without regression (cap10 crew=" + (pLarge10 != null ? pLarge10.Crew : 0) + ", cap20 crew=" + (pLarge20 != null ? pLarge20.Crew : 0) + ")");
    }

    private static void Wp4Iter3F13StonePartialLocalConstructionCapRegression()
    {
        var exec = new PhaseExecution(1);
        var w = SmallFixture(true);
        w.Config.FissionEnabled = false;
        w.Config.TradeEnabled = false;
        w.Config.ImmigrationEnabled = false;
        w.Config.Expeditions = new ExpeditionSettings();
        var s0 = w.Societies[0];
        var c0 = w.Camps[0];
        c0.Tile = w.Map.At(5, 8);
        c0.Population = 40; // Housing demand = 10 units (20 Construction), but only 5 local Wood!
        c0.IsVillage = true;
        c0.EconomyAutomationTurns = -1;
        c0.PlantFood = 5000;
        c0.AnimalFood = 800;
        c0.AquaticFood = 400;
        c0.Inventory.Stone = 0;
        c0.Inventory.Clay = 0;
        c0.Inventory.Wood = 5.0; // finite local Wood = 5.0 -> at most 2.5 Housing units craftable!
        c0.Inventory.Cloth = 400;
        c0.Inventory.HandTools = 0;
        c0.Inventory.Tools = 0;
        c0.Inventory.Pots = 100;
        s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
        s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
        s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
        c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
        MakeSustainableVillageFood(w, c0, cultivate: false);
        foreach (int t in w.Map.Radius(c0.Tile, 1))
        {
            w.Tiles[t].Food = 1200;
            w.Tiles[t].PotentialFood = 2400;
            for (int si = 0; si < 4; si++)
            {
                w.Tiles[t].Seasons[si].MaxFood = 1200;
                w.Tiles[t].Seasons[si].MaxPotentialFood = 2400;
                w.Tiles[t].Seasons[si].FoodRecoveryPerDay = 0.25f;
                w.Tiles[t].Seasons[si].BiomassRecoveryPerDay = 0.25f;
            }
        }
        w.Resources = CreateTestResources(w);
        int stoneTile = w.Map.At(7, 8);
        ExploreTiles(w, s0, new[] { c0.Tile, w.Map.At(6, 8), stoneTile });
        AddSurfaceResourceAndKnowledge(w, s0, stoneTile, MaterialId.Stone, 500, 3);
        w.MaterialIndex = null;
        MaterialAccessIndex.For(w).RefreshKnowledge(w);
        Ownership.Bind(w);

        var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
        Check(prep.ExpeditionPlans.TryGetValue(c0.Id, out var plan) && plan.Material == MaterialId.Stone && plan.Crew > 0,
            "WP4 Iter3 F13-4: camp with finite 5.0 local Wood plans automatic Stone expedition for craftable Housing");
        var n = w.Config.Neolithic;
        double constPerHousing = n.HousingMaterialUnitsPerHousing;
        double toolWoodPerHousing = (1.0 / ToolCoverageBudget.OutputsPerTool) * n.WoodPerTool;
        double maxCraftableHousing = 5.0 / (constPerHousing + toolWoodPerHousing);
        double maxStoneShortfall = (maxCraftableHousing / ToolCoverageBudget.OutputsPerTool) * n.StonePerTool;
        double maxGross = maxStoneShortfall / Math.Max(1e-6, 1.0 - plan.LossRate);
        Check(plan.PlannedDelivered <= maxStoneShortfall + 1e-4 && plan.RequestedGross <= maxGross + 1e-4,
            "WP4 Iter3 F13-4: Stone shortfall strictly capped by finite local Construction pool (" + plan.PlannedDelivered.ToString("F4") + " <= " + maxStoneShortfall.ToString("F4") + ", not uncapped 10-Housing over-haul)");
    }

    private static void Wp4Iter3F12OuterRingScoutingTransitAndZeroChurnRegression()
    {
        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);

        void RunOuterRingProbe(bool withPottery, int clayDist)
        {
            var cfg = new SimulationConfig
            {
                Width = 24,
                Height = 20,
                Players = 2,
                StartSeparation = 6,
                TurnDays = 365.0 * 10.0,
                FissionEnabled = false,
                TradeEnabled = false,
                ImmigrationEnabled = false,
                Expeditions = new ExpeditionSettings()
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
                    Food = 400,
                    PotentialFood = 800,
                    Freshwater = 200,
                    LandCondition = 1,
                    AquaticCondition = 1
                };
                for (int si = 0; si < 4; si++)
                {
                    t.Seasons[si] = new SeasonData
                    {
                        Temperature = 16,
                        Rain = 0.4f,
                        Moisture = 0.5f,
                        RegionalMoisture = 0.5f,
                        AccessibleFreshwater = 200,
                        MaxFood = 400,
                        MaxPotentialFood = 800,
                        MaxFreshwater = 200,
                        FoodRecoveryPerDay = 0.12f,
                        BiomassRecoveryPerDay = 0.12f,
                        WaterRecoveryPerDay = 0.25f,
                        Habitat = 0.8f
                    };
                }
                w.Tiles[i] = t;
            }
            var s0 = new Society { Id = 1, Player = 0, Technology = Technology.Cultivation, Memory = new ContactMemory(cfg.Width) };
            s0.Technologies[(int)Technology.Cultivation] = true;
            s0.Progression.Era = Era.Neolithic;
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);

            var c0 = new Camp
            {
                Id = 10,
                Player = 0,
                SocietyId = 1,
                Tile = w.Map.At(10, 10),
                Population = 60,
                IsVillage = true,
                EconomyAutomationTurns = -1,
                PlantFood = 5000,
                AnimalFood = 1000,
                AquaticFood = 500
            };
            c0.Inventory.Cloth = 240;
            c0.Inventory.Pots = withPottery ? 12 : 0;
            w.FixedHousing.Add(new FixedHousingStock { CampId = c0.Id, Tile = c0.Tile, Units = 18, LastUpdatedDays = w.Days });
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };

            var s1 = new Society { Id = 2, Player = 1, Technology = Technology.Cultivation, Memory = new ContactMemory(cfg.Width) };
            s1.Technologies[(int)Technology.Cultivation] = true;
            s1.Progression.Era = Era.Neolithic;
            var c1 = new Camp
            {
                Id = 11,
                Player = 1,
                SocietyId = 2,
                Tile = w.Map.At(2, 2),
                Population = 40,
                IsVillage = true,
                PlantFood = 5000,
                AnimalFood = 1000,
                AquaticFood = 500,
                ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, AllowScouting = false }
            };
            w.Societies.Add(s0);
            w.Societies.Add(s1);
            w.Camps.Add(c0);
            w.Camps.Add(c1);

            w.Resources = CreateTestResources(w);
            int unit = Math.Max(1, w.Resources.SurfaceUnit);
            ushort qty500 = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(500.0 / unit)));
            w.Resources.Stone[c0.Tile] = qty500;
            w.Resources.Wood[c0.Tile] = qty500;
            // Place outer-ring Clay across all tiles at exact distance clayDist so deterministic steering encounters real outer-ring Clay cleanly.
            foreach (int t in w.Map.Radius(c0.Tile, clayDist))
            {
                if (w.Map.Distance(c0.Tile, t) == clayDist)
                    w.Resources.Clay[t] = qty500;
            }
            // Pre-explore Radius(5) (mirrors mature village HinterlandMaxRadius) and survey Radius(3).
            ExploreTiles(w, s0, w.Map.Radius(c0.Tile, 5));
            s0.SurveyMemory = s0.SurveyMemory ?? new List<TileSurveySnapshot>();
            foreach (int t in w.Map.Radius(c0.Tile, 3))
                s0.SurveyMemory.Add(new TileSurveySnapshot { Tile = t, SurveyedDays = w.Days });
            w.MaterialIndex = null;
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            Ownership.Bind(w);

            int rejected = 0;
            int turn1Reintegrates = 0;
            int outwardMoves = 0;
            bool discoveredClay = false;
            bool sawReintegrateAfterOutward = false;
            for (int turn = 0; turn < 10; turn++)
            {
                var preHunters = w.Hunters.Where(h => h.SourceCamp == c0.Id && h.ScoutObjective != ScoutObjective.None)
                    .ToDictionary(h => h.Id, h => (h.Tile, h.ScoutExcursionTurns));
                var ai = AiPlanning.Decide(w, exec);
                if (ai.Orders.TryGetValue(0, out var p0Orders))
                {
                    foreach (var ord in p0Orders)
                    {
                        if (preHunters.TryGetValue(ord.Entity, out var pre))
                        {
                            if (ord.Kind == OrderKind.Reintegrate && pre.ScoutExcursionTurns == 0 && pre.Tile == c0.Tile)
                                turn1Reintegrates++;
                            if ((ord.Kind == OrderKind.Move || ord.Kind == OrderKind.Prospect) && ord.Destination >= 0 && ord.Destination != pre.Tile && !ord.ScoutHomeReturn)
                                outwardMoves++;
                            if (ord.Kind == OrderKind.Reintegrate && pre.ScoutExcursionTurns > 0)
                                sawReintegrateAfterOutward = true;
                        }
                    }
                }
                var rec = resolver.Resolve(w, ai.Orders, ai.Traces);
                rejected += rec.Events.Count(ev => ev != null && ev.StartsWith("Rejected ", StringComparison.Ordinal));
                if (w.MaterialKnowledge.Any(k => k.Society == s0.Id && ExpeditionEconomy.ResolveMaterial(k) == MaterialId.Clay && w.Map.Distance(c0.Tile, k.Tile) == clayDist))
                    discoveredClay = true;
                if (discoveredClay && sawReintegrateAfterOutward && !w.Hunters.Any(h => h.SourceCamp == c0.Id && h.ScoutObjective != ScoutObjective.None))
                    break;
            }
            string tag = "WP4 Iter3 F12-5 (pottery=" + withPottery + ", clayDist=" + clayDist + ")";
            Check(rejected == 0, tag + ": zero rejected orders (rejected=" + rejected + ")");
            Check(turn1Reintegrates == 0, tag + ": zero Turn-1 Dispatch<->Reintegrate churn (turn1Reintegrates=" + turn1Reintegrates + ")");
            Check(outwardMoves > 0, tag + ": scout takes outward transit/prospect steps across surveyed Radius(3) (outwardMoves=" + outwardMoves + ")");
            Check(discoveredClay, tag + ": scout reaches outer ring and discovers Clay at dist=" + clayDist);
            Check(sawReintegrateAfterOutward, tag + ": scout returns home and Reintegrates cleanly after outward excursion");
            TurnResolver.Invariants(w);
        }

        RunOuterRingProbe(withPottery: false, clayDist: 4);
        RunOuterRingProbe(withPottery: true, clayDist: 5);
    }

    private static void Wp4Iter4F13Case2AResidualClayDeadlockRegression()
    {
        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);

        WorldState BuildResidualClayWorld(double invClay, bool includeReachableClay)
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.Expeditions = new ExpeditionSettings();
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(5, 8);
            c0.Population = 40;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = 5000;
            c0.AnimalFood = 800;
            c0.AquaticFood = 400;
            c0.Inventory.Stone = 0;
            c0.Inventory.Clay = invClay;
            c0.Inventory.Wood = 0;
            c0.Inventory.Cloth = 400;
            c0.Inventory.HandTools = 0;
            c0.Inventory.Tools = 0;
            c0.Inventory.Pots = 0;
            w.FixedHousing.Add(new FixedHousingStock { CampId = c0.Id, Tile = c0.Tile, Units = 25, LastUpdatedDays = w.Days });
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            MakeSustainableVillageFood(w, c0, cultivate: false);
            foreach (int t in w.Map.Radius(c0.Tile, 1))
            {
                w.Tiles[t].Food = 1200;
                w.Tiles[t].PotentialFood = 2400;
                for (int si = 0; si < 4; si++)
                {
                    w.Tiles[t].Seasons[si].MaxFood = 1200;
                    w.Tiles[t].Seasons[si].MaxPotentialFood = 2400;
                    w.Tiles[t].Seasons[si].FoodRecoveryPerDay = 0.25f;
                    w.Tiles[t].Seasons[si].BiomassRecoveryPerDay = 0.25f;
                }
            }
            w.Resources = CreateTestResources(w);
            int unit = Math.Max(1, w.Resources.SurfaceUnit);
            ushort qty500 = (ushort)Math.Min(ushort.MaxValue, Math.Max(1, (int)Math.Round(500.0 / unit)));
            w.Resources.Wood[c0.Tile] = qty500;
            int stoneTile = w.Map.At(7, 8);
            ExploreTiles(w, s0, new[] { c0.Tile, w.Map.At(6, 8), stoneTile });
            AddSurfaceResourceAndKnowledge(w, s0, stoneTile, MaterialId.Stone, 500, 3);
            if (includeReachableClay)
                AddSurfaceResourceAndKnowledge(w, s0, stoneTile, MaterialId.Clay, 500, 3);
            w.MaterialIndex = null;
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            Ownership.Bind(w);
            return w;
        }

        // 1A: Residual Inventory.Clay = 0.5 and 0.1 with reachable Clay: Turn 0 fetches exact 1.0x Stone -> Turn 1 fetches Clay -> crafts Tools + Pots.
        double[] residualClays = new[] { 0.5, 0.1 };
        for (int i = 0; i < residualClays.Length; i++)
        {
            double invClay = residualClays[i];
            string tag = "WP4 Iter4 F13-1 (Case2A invClay=" + invClay.ToString("F1") + ")";
            var w = BuildResidualClayWorld(invClay, includeReachableClay: true);
            var c0 = w.Camps[0];
            var prep0 = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep0.ExpeditionPlans.TryGetValue(c0.Id, out var plan0) && plan0.Material == MaterialId.Stone && plan0.Crew > 0,
                tag + ": Turn 0 bootstraps Stone (got " + (plan0 != null ? plan0.Material.ToString() : "null") + ")");
            double potDem0 = NeolithicProduction.PotDemand(w, c0, w.Config.TurnDays / w.Config.DaysPerYear, c0.Population);
            double exactStone0 = (potDem0 / ToolCoverageBudget.OutputsPerTool) * w.Config.Neolithic.StonePerTool;
            double maxGross0 = exactStone0 / Math.Max(1e-6, 1.0 - plan0.LossRate);
            Check(plan0.RequestedGross <= maxGross0 + 1e-4,
                tag + ": Turn 0 Stone respects exact 1.0x shortfall (" + plan0.RequestedGross.ToString("F2") + " <= " + maxGross0.ToString("F2") + ")");
            resolver.Resolve(w, prep0);
            Check(c0.Inventory.Stone > 0, tag + ": Turn 0 banks delivered Stone (invStone=" + c0.Inventory.Stone.ToString("F2") + ")");

            var prep1 = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep1.ExpeditionPlans.TryGetValue(c0.Id, out var plan1) && plan1.Material == MaterialId.Clay && plan1.Crew > 0,
                tag + ": Turn 1 fetches Clay (got " + (plan1 != null ? plan1.Material.ToString() : "null") + ")");
            var rec1 = resolver.Resolve(w, prep1);
            double tools1 = rec1.Production.Where(p => p.Camp == c0.Id && (p.Good == CraftGood.Tools || p.Good == CraftGood.HandTools)).Sum(p => p.Output);
            double pots1 = rec1.Production.Where(p => p.Camp == c0.Id && (p.Good == CraftGood.Pots || p.Good == CraftGood.KilnPots)).Sum(p => p.Output);
            Check(tools1 > 0 && pots1 > 0, tag + ": Turn 1 crafts BOTH Tools (" + tools1.ToString("F2") + ") and Pots (" + pots1.ToString("F2") + ")");
            TurnResolver.Invariants(w);
        }

        // 1B: Same residual Inventory.Clay WITHOUT reachable Clay must NOT wastefully bootstrap Stone.
        for (int i = 0; i < residualClays.Length; i++)
        {
            double invClay = residualClays[i];
            var w = BuildResidualClayWorld(invClay, includeReachableClay: false);
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(!prep.ExpeditionPlans.TryGetValue(w.Camps[0].Id, out var plan) || plan.Crew == 0,
                "WP4 Iter4 F13-1 (Case2A invClay=" + invClay.ToString("F1") + " no reachable Clay): zero wasted Stone bootstrap");
        }
    }

    private static void Wp4Iter4F13SharedConstructionPoolNoDoubleSpendRegression()
    {
        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);

        WorldState BuildSharedPoolWorld(int pop, double plantFood, double animalFood, double aquaticFood, float tileFood,
            double invStone, double localWood, int cultivatedFields, double fieldCapital)
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = false;
            w.Config.ImmigrationEnabled = false;
            w.Config.Expeditions = new ExpeditionSettings();
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(5, 8);
            c0.Population = pop;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = plantFood;
            c0.AnimalFood = animalFood;
            c0.AquaticFood = aquaticFood;
            c0.Inventory.Stone = invStone;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = localWood;
            c0.Inventory.Cloth = pop * 3;
            c0.Inventory.Pots = pop * 3;
            c0.Inventory.HandTools = 0;
            c0.Inventory.Tools = 0;
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Carpentry);
            s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            MakeSustainableVillageFood(w, c0, cultivate: false);
            int fieldsPlaced = 0;
            foreach (int t in w.Map.Radius(c0.Tile, 1))
            {
                w.Tiles[t].Food = tileFood;
                w.Tiles[t].PotentialFood = tileFood * 2;
                for (int si = 0; si < 4; si++)
                {
                    w.Tiles[t].Seasons[si].MaxFood = tileFood;
                    w.Tiles[t].Seasons[si].MaxPotentialFood = tileFood * 2;
                    w.Tiles[t].Seasons[si].FoodRecoveryPerDay = 0.25f;
                    w.Tiles[t].Seasons[si].BiomassRecoveryPerDay = 0.25f;
                }
                if (fieldsPlaced < cultivatedFields)
                {
                    w.Tiles[t].CultivationCapital = fieldCapital;
                    w.Tiles[t].CultivationOperator = c0.Id;
                    fieldsPlaced++;
                }
            }
            w.Resources = CreateTestResources(w);
            int stoneTile = w.Map.At(7, 8);
            ExploreTiles(w, s0, new[] { c0.Tile, w.Map.At(6, 8), stoneTile });
            AddSurfaceResourceAndKnowledge(w, s0, stoneTile, MaterialId.Stone, 500, 3);
            w.MaterialIndex = null;
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            Ownership.Bind(w);
            return w;
        }

        // 5A-iii: pop=40, localWood=5.0, localClay=0, Housing + FarmTools, Stone@d=2 -> PlannedDelivered <= 1.0000, leftover Stone <= 1e-6.
        {
            var w = BuildSharedPoolWorld(pop: 40, plantFood: 5000, animalFood: 800, aquaticFood: 400, tileFood: 1200f,
                invStone: 0.0, localWood: 5.0, cultivatedFields: 2, fieldCapital: 0.8);
            var c0 = w.Camps[0];
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep.ExpeditionPlans.TryGetValue(c0.Id, out var plan) && plan.Material == MaterialId.Stone && plan.Crew > 0,
                "WP4 Iter4 F13-2 (5A-iii): plans Stone expedition for craftable Housing");
            Check(plan.PlannedDelivered <= 1.0000 + 1e-6,
                "WP4 Iter4 F13-2 (5A-iii): PlannedDelivered capped at 1.0000 Stone without double-spending localWood (" + plan.PlannedDelivered.ToString("F4") + ")");
            resolver.Resolve(w, prep);
            Check(c0.Inventory.Stone <= 1e-6,
                "WP4 Iter4 F13-2 (5A-iii): zero stranded Stone after resolution (invStone=" + c0.Inventory.Stone.ToString("F6") + ")");
            TurnResolver.Invariants(w);
        }

        // 5A-iv: pop=250, localWood=75.0, localClay=0, Housing + FarmTools, Stone@d=2 -> Crew == 1, PlannedDelivered <= 15.0000, leftover Stone <= 1e-6.
        {
            var w = BuildSharedPoolWorld(pop: 250, plantFood: 40000, animalFood: 4000, aquaticFood: 2000, tileFood: 6000f,
                invStone: 0.0, localWood: 75.0, cultivatedFields: 6, fieldCapital: 1.0);
            var c0 = w.Camps[0];
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep.ExpeditionPlans.TryGetValue(c0.Id, out var plan) && plan.Material == MaterialId.Stone,
                "WP4 Iter4 F13-2 (5A-iv): plans Stone expedition");
            Check(plan.Crew == 1 && plan.PlannedDelivered <= 15.0000 + 1e-6,
                "WP4 Iter4 F13-2 (5A-iv): single crew (Crew=" + plan.Crew + ") and PlannedDelivered <= 15.0000 (" + plan.PlannedDelivered.ToString("F4") + ")");
            resolver.Resolve(w, prep);
            Check(c0.Inventory.Stone <= 1e-6,
                "WP4 Iter4 F13-2 (5A-iv): zero stranded Stone after resolution (invStone=" + c0.Inventory.Stone.ToString("F6") + ")");
            TurnResolver.Invariants(w);
        }

        // 5A-v: pop=40, invStone=1.0, localWood=6.0, localClay=0, Housing + FarmTools, Stone@d=2 -> PlannedDelivered <= 0.2000 (or skipped if unprofitable), zero 7x over-haul.
        {
            var w = BuildSharedPoolWorld(pop: 40, plantFood: 5000, animalFood: 800, aquaticFood: 400, tileFood: 1200f,
                invStone: 1.0, localWood: 6.0, cultivatedFields: 2, fieldCapital: 0.8);
            var c0 = w.Camps[0];
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            bool hasPlan = prep.ExpeditionPlans.TryGetValue(c0.Id, out var plan) && plan.Crew > 0;
            Check(!hasPlan || plan.PlannedDelivered <= 0.2000 + 1e-6,
                "WP4 Iter4 F13-2 (5A-v): Pass-1 grantedConst1 debited cleanly so PlannedDelivered <= 0.2000 or skipped (hasPlan=" + hasPlan + ", del=" + (hasPlan ? plan.PlannedDelivered.ToString("F4") : "0") + ")");
            resolver.Resolve(w, prep);
            Check(c0.Inventory.Stone <= 1e-6,
                "WP4 Iter4 F13-2 (5A-v): zero stranded Stone after resolution (invStone=" + c0.Inventory.Stone.ToString("F6") + ")");
            TurnResolver.Invariants(w);
        }
    }

    private static void Wp4Iter5F13ClayWoodDisplacementNoOverhaulRegression()
    {
        var exec = new PhaseExecution(1);
        var resolver = new TurnResolver(exec);

        WorldState BuildClayDisplacementWorld(int pop, double plantFood, double animalFood, double aquaticFood, float tileFood,
            double invStone, double invWood, double cloth, double fixedHousing, int cultivatedFields, double clayStock)
        {
            var w = SmallFixture(true);
            var s0 = w.Societies[0];
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(5, 8);
            c0.Population = pop;
            c0.IsVillage = true;
            c0.EconomyAutomationTurns = -1;
            c0.PlantFood = plantFood;
            c0.AnimalFood = animalFood;
            c0.AquaticFood = aquaticFood;
            c0.Inventory.Stone = invStone;
            c0.Inventory.Clay = 0;
            c0.Inventory.Wood = invWood;
            c0.Inventory.Cloth = cloth;
            c0.Inventory.Pots = 0;
            c0.Inventory.HandTools = 0;
            c0.Inventory.Tools = 0;
            if (fixedHousing > 0)
                w.FixedHousing.Add(new FixedHousingStock { CampId = c0.Id, Tile = c0.Tile, Units = fixedHousing, LastUpdatedDays = w.Days });
            s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            s0.NeolithicTechnologies.Add(NeolithicTech.Carpentry);
            s0.NeolithicTechnologies.Add(NeolithicTech.Construction);
            c0.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Automatic, AllowScouting = true, MaxCrewPercent = 25 };
            MakeSustainableVillageFood(w, c0, cultivate: false);
            int fieldsPlaced = 0;
            foreach (int t in w.Map.Radius(c0.Tile, 1))
            {
                w.Tiles[t].Food = tileFood;
                w.Tiles[t].PotentialFood = tileFood * 2;
                for (int si = 0; si < 4; si++)
                {
                    w.Tiles[t].Seasons[si].MaxFood = tileFood;
                    w.Tiles[t].Seasons[si].MaxPotentialFood = tileFood * 2;
                    w.Tiles[t].Seasons[si].FoodRecoveryPerDay = 0.25f;
                    w.Tiles[t].Seasons[si].BiomassRecoveryPerDay = 0.25f;
                }
                if (fieldsPlaced < cultivatedFields)
                {
                    w.Tiles[t].CultivationCapital = 1.0;
                    w.Tiles[t].CultivationOperator = c0.Id;
                    fieldsPlaced++;
                }
            }
            w.Resources = CreateTestResources(w);
            int clayTile = w.Map.At(7, 8);
            ExploreTiles(w, s0, new[] { c0.Tile, w.Map.At(6, 8), clayTile });
            AddSurfaceResourceAndKnowledge(w, s0, clayTile, MaterialId.Clay, clayStock, 3);
            w.MaterialIndex = null;
            MaterialAccessIndex.For(w).RefreshKnowledge(w);
            Ownership.Bind(w);
            return w;
        }

        void RunCase(string tag, int pop, double plantFood, double animalFood, double aquaticFood, float tileFood,
            double invStone, double invWood, double cloth, double fixedHousing, int cultivatedFields, double clayStock,
            int expectedCrew, double maxPlannedDelivered)
        {
            var w = BuildClayDisplacementWorld(pop, plantFood, animalFood, aquaticFood, tileFood,
                invStone, invWood, cloth, fixedHousing, cultivatedFields, clayStock);
            var c0 = w.Camps[0];
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep.ExpeditionPlans.TryGetValue(c0.Id, out var plan) && plan.Material == MaterialId.Clay,
                tag + ": plans Clay expedition");
            Check(plan.Crew == expectedCrew,
                tag + ": exact Crew == " + expectedCrew + " (got " + plan.Crew + ")");
            Check(plan.PlannedDelivered <= maxPlannedDelivered + 1e-6,
                tag + ": PlannedDelivered <= " + maxPlannedDelivered.ToString("F4") + " (got " + plan.PlannedDelivered.ToString("F4") + ")");
            var rec = resolver.Resolve(w, prep);
            double farmToolsOut = rec.Production.Where(p => p.Camp == c0.Id && p.Good == CraftGood.FarmTools).Sum(p => p.Output);
            double totalCampClay = w.Camps.Where(x => x.Player == c0.Player).Sum(x => x.Inventory.Clay);
            Check(totalCampClay <= 1e-6,
                tag + ": zero stranded Clay after resolution (invClay=" + totalCampClay.ToString("F6") + ")");
            Check(farmToolsOut > 0,
                tag + ": FarmTools crafted cleanly from freed local Wood (farmTools=" + farmToolsOut.ToString("F4") + ")");
            TurnResolver.Invariants(w);
        }

        // 1F-ii: pop=40, localWood=5.0 -> Crew=1, PlannedDelivered <= 10.0000, 0 stranded Clay, FarmTools > 0.
        RunCase("WP4 Iter5 F13 (1F-ii)", pop: 40, plantFood: 5000, animalFood: 800, aquaticFood: 400, tileFood: 1200f,
            invStone: 100.0, invWood: 5.0, cloth: 120.0, fixedHousing: 0.0, cultivatedFields: 4, clayStock: 500.0,
            expectedCrew: 1, maxPlannedDelivered: 10.0000);

        // 1F-iii: pop=250, localWood=25.0 -> Crew=5, PlannedDelivered <= 62.5000, 0 stranded Clay, FarmTools > 0.
        RunCase("WP4 Iter5 F13 (1F-iii)", pop: 250, plantFood: 40000, animalFood: 4000, aquaticFood: 2000, tileFood: 6000f,
            invStone: 500.0, invWood: 25.0, cloth: 1000.0, fixedHousing: 0.0, cultivatedFields: 7, clayStock: 5000.0,
            expectedCrew: 5, maxPlannedDelivered: 62.5000);

        // 1F-iv: pop=250, localWood=40.0 -> Crew=5, PlannedDelivered <= 62.5000, 0 stranded Clay, FarmTools > 0.
        RunCase("WP4 Iter5 F13 (1F-iv)", pop: 250, plantFood: 40000, animalFood: 4000, aquaticFood: 2000, tileFood: 6000f,
            invStone: 500.0, invWood: 40.0, cloth: 1000.0, fixedHousing: 0.0, cultivatedFields: 7, clayStock: 5000.0,
            expectedCrew: 5, maxPlannedDelivered: 62.5000);

        // 1F-Variant3: pop=250, FixedHousing=60.0, localWood=10.0 -> Crew=1, PlannedDelivered <= 8.5000, 0 stranded Clay, FarmTools > 0.
        RunCase("WP4 Iter5 F13 (1F-Variant3)", pop: 250, plantFood: 40000, animalFood: 4000, aquaticFood: 2000, tileFood: 6000f,
            invStone: 500.0, invWood: 10.0, cloth: 1000.0, fixedHousing: 60.0, cultivatedFields: 7, clayStock: 5000.0,
            expectedCrew: 1, maxPlannedDelivered: 8.5000);

        // 1F-i sanity: pop=40, localWood=5.0, NO cultivated fields (Housing + Pots only) -> crafts Housing + Pots with 0 stranded Clay.
        {
            var w = BuildClayDisplacementWorld(pop: 40, plantFood: 5000, animalFood: 800, aquaticFood: 400, tileFood: 1200f,
                invStone: 100.0, invWood: 5.0, cloth: 120.0, fixedHousing: 0.0, cultivatedFields: 0, clayStock: 500.0);
            var c0 = w.Camps[0];
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep.ExpeditionPlans.TryGetValue(c0.Id, out var plan) && plan.Material == MaterialId.Clay && plan.Crew == 1,
                "WP4 Iter5 F13 (1F-i): plans Clay expedition for Housing + Pots");
            var rec = resolver.Resolve(w, prep);
            double potsOut = rec.Production.Where(p => p.Camp == c0.Id && (p.Good == CraftGood.Pots || p.Good == CraftGood.KilnPots)).Sum(p => p.Output);
            double totalCampClay = w.Camps.Where(x => x.Player == c0.Player).Sum(x => x.Inventory.Clay);
            Check(potsOut > 0 && totalCampClay <= 1e-6,
                "WP4 Iter5 F13 (1F-i): crafts Pots (" + potsOut.ToString("F4") + ") with zero stranded Clay (invClay=" + totalCampClay.ToString("F6") + ")");
            TurnResolver.Invariants(w);
        }

        // Pass-1 Housing 100% satisfied (not in pcrBlockedOrdered) while FarmTools is Wood-starved:
        // Clay still displaces Pass-1 Housing Construction Wood (8.50) to free Wood for FarmTools with 0 stranded Clay.
        RunCase("WP4 Iter5 F13 (Pass1HousingFull)", pop: 250, plantFood: 40000, animalFood: 4000, aquaticFood: 2000, tileFood: 6000f,
            invStone: 500.0, invWood: 12.0, cloth: 1000.0, fixedHousing: 60.0, cultivatedFields: 7, clayStock: 5000.0,
            expectedCrew: 1, maxPlannedDelivered: 8.5000);

        // Mature pop=2400 (crew > 32 kink loop): exercises AdvanceClaySliceKinks with Housing + FarmTools + Pots -> Crew=40 > 32, <= 600.0000 Clay, 0 stranded Clay.
        {
            var w = BuildClayDisplacementWorld(pop: 2400, plantFood: 400000, animalFood: 40000, aquaticFood: 20000, tileFood: 60000f,
                invStone: 5000.0, invWood: 170.0, cloth: 10000.0, fixedHousing: 0.0, cultivatedFields: 7, clayStock: 20000.0);
            var c0 = w.Camps[0];
            var prep = TurnPlanner.Prepare(w, new Dictionary<int, List<Order>>(), null, exec);
            Check(prep.ExpeditionPlans.TryGetValue(c0.Id, out var plan) && plan.Material == MaterialId.Clay && plan.Crew > 32,
                "WP4 Iter5 F13 (Mature crew>32): plans Clay expedition with Crew > 32 (got " + (plan != null ? plan.Crew.ToString() : "null") + ")");
            Check(plan.PlannedDelivered <= 600.0000 + 1e-6,
                "WP4 Iter5 F13 (Mature crew>32): PlannedDelivered <= 600.0000 (got " + plan.PlannedDelivered.ToString("F4") + ")");
            var rec = resolver.Resolve(w, prep);
            double farmToolsOut = rec.Production.Where(p => p.Camp == c0.Id && p.Good == CraftGood.FarmTools).Sum(p => p.Output);
            double totalCampClay = w.Camps.Where(x => x.Player == c0.Player).Sum(x => x.Inventory.Clay);
            Check(totalCampClay <= 1e-6 && farmToolsOut > 0,
                "WP4 Iter5 F13 (Mature crew>32): zero stranded Clay (" + totalCampClay.ToString("F6") + ") and FarmTools crafted (" + farmToolsOut.ToString("F4") + ")");
            TurnResolver.Invariants(w);
        }
    }

    private static void Wp5HoverDetailsAndPresentationContractChecks()
    {
        var builder = new AgentObservationBuilder();
        var resolver = new TurnResolver();
        var scalar = new PhaseExecution(1);

        // 1. Disabled parity: Expeditions == null emits zero expedition/survey/scout hover lines
        {
            var w = SmallFixture(false);
            w.Resources = CreateTestResources(w);
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            int remTile = w.Map.At(12, 4);
            s0.Memory.Explored.Add(remTile);
            var h0 = new Hunter
            {
                Id = w.NextId++,
                Player = 0,
                SocietyId = s0.Id,
                SourceCamp = c0.Id,
                Tile = c0.Tile,
                Population = 6,
                ScoutObjective = ScoutObjective.MaterialSearch,
                ScoutTargetTile = remTile
            };
            w.Hunters.Add(h0);
            Ownership.Bind(w);

            var obs = builder.Build(w, 0);
            Check(!obs.ExpeditionsEnabled, "WP5 disabled: obs.ExpeditionsEnabled is false");
            string ownDesc = TileDetails.Describe(obs, c0.Tile, Array.Empty<Order>());
            string remDesc = TileDetails.DescribeRemembered(obs, remTile);
            var occ = TileDetails.Occupants(obs, c0.Tile);
            Check(!ownDesc.Contains("DISCOVERED MATERIALS") && !ownDesc.Contains("SURVEY ·") && !ownDesc.Contains("EXPEDITION ·"),
                "WP5 disabled: visible Describe emits zero expedition lines");
            Check(remDesc.StartsWith("REMEMBERED", StringComparison.Ordinal)
                && !remDesc.Contains("DISCOVERED MATERIALS") && !remDesc.Contains("SURVEY ·") && !remDesc.Contains("EXPEDITION ·"),
                "WP5 disabled: DescribeRemembered emits zero expedition lines");
            Check(occ.All(o => !o.Description.Contains("scouting")),
                "WP5 disabled: Occupants omits scout tag when Expeditions is null");
        }

        // 2. Live & remembered discovered materials (including Copper-ready) + survey age
        {
            var w = SmallFixture(true);
            w.Resources = CreateTestResources(w);
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            s0.NeolithicTechnologies.Add("CopperWorking");
            int distTile = w.Map.At(10, 4);
            int hunterTile = w.Map.At(9, 4);
            w.Resources.Stone[distTile] = 400;
            w.Resources.Bodies = new[]
            {
                MakeValidBody(9001, distTile, MaterialId.Copper, 800.0, BurialDepth.Surface, 10000)
            };
            var h0 = new Hunter
            {
                Id = w.NextId++,
                Player = 0,
                SocietyId = s0.Id,
                SourceCamp = c0.Id,
                Tile = hunterTile,
                Population = 6,
                CarriedFood = 200
            };
            w.Hunters.Add(h0);
            Ownership.Bind(w);

            // Prospect from hunterTile (radius 1 covers distTile at distance 1)
            var orders = new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { new Order(OrderKind.Prospect, h0.Id) }
            };
            var prep = TurnPlanner.Prepare(w, orders, null, scalar);
            resolver.Resolve(w, prep);

            // While distTile is still visible (hunter is at hunterTile, distance 1)
            var obsVisible = builder.Build(w, 0);
            Check(obsVisible.Tiles.ContainsKey(distTile), "WP5 live: prospected tile is visible");
            string visDesc = TileDetails.Describe(obsVisible, distTile, Array.Empty<Order>());
            Check(visDesc.Contains("DISCOVERED MATERIALS ·") && visDesc.Contains("Stone (") && visDesc.Contains("Copper (") && visDesc.Contains("yr ago"),
                "WP5 live: visible Describe surfaces Stone and Copper-ready discovered material bands with survey age");
            Check(visDesc.Contains("SURVEY ·") && visDesc.Contains("yr ago"),
                "WP5 live: visible Describe surfaces SURVEY snapshot with survey age");

            // Move hunter back to camp so distTile leaves live vision and becomes Remembered; advance days so age > 0
            h0.Tile = c0.Tile;
            w.Days += w.Config.DaysPerYear * 20.0;
            var obsRem = builder.Build(w, 0);
            Check(TileDetails.IsRemembered(obsRem, distTile), "WP5 remembered: previously explored tile is remembered");
            string remDesc = TileDetails.DescribeRemembered(obsRem, distTile);
            string descViaDescribe = TileDetails.Describe(obsRem, distTile, Array.Empty<Order>());
            Check(remDesc == descViaDescribe, "WP5 remembered: Describe delegates remembered tiles to DescribeRemembered");
            Check(remDesc.Contains("DISCOVERED MATERIALS ·") && remDesc.Contains("Stone (") && remDesc.Contains("Copper (")
                && remDesc.Contains("surveyed 20 yr ago"),
                "WP5 remembered: DescribeRemembered surfaces permanent Stone & Copper bands with 20 yr survey age");

            // 3. Zero-omniscience on remembered tiles (paired hidden-map mutation)
            var saved = SaveCodec.Save(w);
            var wMut = SaveCodec.Load(saved);
            // Mutate live unseen stock, tile food/water/forage, add unseen rival camp/hunter/herd,
            // add BurialDepth.Deep deposit, add locked-tech Gold body, add foreign MaterialKnowledge & SurveyMemory
            foreach (var ms in wMut.MaterialSources)
                ms.Remaining = Math.Max(0, ms.Remaining * 0.1);
            wMut.Resources.Stone[distTile] = 1;
            wMut.Tiles[distTile].Food = 0.01;
            wMut.Tiles[distTile].Freshwater = 0.01;
            wMut.Tiles[distTile].PotentialFood = 0.01;
            var s1 = wMut.Societies[1];
            wMut.Camps[1].Tile = distTile;
            wMut.Hunters.Add(new Hunter
            {
                Id = wMut.NextId++,
                Player = 1,
                SocietyId = s1.Id,
                SourceCamp = wMut.Camps[1].Id,
                Tile = distTile,
                Population = 10,
                ScoutObjective = ScoutObjective.WaterSearch,
                ScoutTargetTile = c0.Tile
            });
            wMut.Herds.Add(new Herd
            {
                Id = wMut.NextId++,
                Species = "deer",
                Tile = distTile,
                Animals = 500,
                DomesticCamp = -1
            });
            var bodies = wMut.Resources.Bodies.ToList();
            bodies.Add(MakeValidBody(9002, distTile, MaterialId.Iron, 5000.0, BurialDepth.Deep, 0));
            bodies.Add(MakeValidBody(9003, distTile, MaterialId.Gold, 5000.0, BurialDepth.Surface, 10000));
            wMut.Resources.Bodies = bodies.ToArray();
            wMut.MaterialKnowledge.Add(new MaterialKnowledge
            {
                Society = s1.Id,
                Source = "foreign:999",
                Tile = distTile,
                Material = MaterialId.Clay,
                DiscoveredDays = wMut.Days,
                SurveyedDays = wMut.Days,
                ObservedBand = 4
            });
            s1.SurveyMemory.Add(new TileSurveySnapshot
            {
                Tile = distTile,
                SurveyedDays = wMut.Days,
                FreshwaterSource = FreshwaterSource.Lake,
                FreshwaterBand = 4,
                PastureForageBand = 4,
                WildHerdSpecies = "bison",
                WildHerdBand = 4,
                SiteSupportBand = 4,
                HasObservedClaim = true
            });
            Ownership.Bind(wMut);

            var obsMut = builder.Build(wMut, 0);
            string remDescMut = TileDetails.DescribeRemembered(obsMut, distTile);
            string descMut = TileDetails.Describe(obsMut, distTile, Array.Empty<Order>());
            Check(remDescMut == remDesc && descMut == remDesc,
                "WP5 zero-omniscience: hidden mutations on remembered tile leave DescribeRemembered and Describe bit-identical");
            Check(!remDescMut.Contains("Iron") && !remDescMut.Contains("Gold") && !remDescMut.Contains("Clay") && !remDescMut.Contains("bison"),
                "WP5 zero-omniscience: deep deposits, locked tech, and foreign knowledge never leak into hover");
        }

        // 4. SurveyMemory snapshot rendering & ContactKnowledgeChecks token safety
        {
            var w = SmallFixture(true);
            w.Resources = CreateTestResources(w);
            var s0 = w.Societies[0];
            int remTile = w.Map.At(14, 4);
            s0.Memory.Explored.Add(remTile);
            w.Days = w.Config.DaysPerYear * 40.0;
            s0.SurveyMemory.Add(new TileSurveySnapshot
            {
                Tile = remTile,
                SurveyedDays = w.Config.DaysPerYear * 25.0,
                FreshwaterSource = FreshwaterSource.River,
                FreshwaterBand = 3,
                PastureForageBand = 2,
                WildHerdSpecies = "aurochs",
                WildHerdBand = 2,
                SiteSupportBand = 3,
                HasObservedClaim = true
            });
            Ownership.Bind(w);
            var obs = builder.Build(w, 0);
            string remText = TileDetails.DescribeRemembered(obs, remTile);
            Check(remText.StartsWith("REMEMBERED", StringComparison.Ordinal), "WP5 survey: starts with REMEMBERED");
            Check(remText.Contains("SURVEY ·") && remText.Contains("surveyed 15 yr ago")
                && remText.Contains("water River (") && remText.Contains("pasture ")
                && remText.Contains("site support ") && remText.Contains("wildlife aurochs (")
                && remText.Contains("observed claim"),
                "WP5 survey: renders dated freshwater, pasture, site support, wildlife sighting, and observed claim");
            Check(!remText.Contains("FOOD") && !remText.Contains("VEGETATION") && !remText.Contains("OCCUPANTS")
                && !remText.Contains("HERD") && !remText.Contains("Cultivated"),
                "WP5 survey: preserves ContactKnowledgeChecks uppercase live-header exclusion contract");
        }

        // 5. Owner-only settlement EXPEDITION summary & rival privacy
        {
            var w = SmallFixture(true);
            w.Resources = CreateTestResources(w);
            var c0 = w.Camps[0];
            var c1 = w.Camps[1];
            // Place rival camp within player 0's live vision
            c1.Tile = w.Map.At(5, 4);
            c0.ExpeditionPolicy = new ExpeditionPolicy
            {
                Mode = ExpeditionMode.Automatic,
                MaxCrewPercent = 20,
                AllowScouting = true
            };
            c1.ExpeditionPolicy = new ExpeditionPolicy
            {
                Mode = ExpeditionMode.Automatic,
                MaxCrewPercent = 25,
                AllowScouting = false
            };
            w.History.Add(new TurnRecord
            {
                Turn = 1,
                ExpeditionReports = new List<ExpeditionReport>
                {
                    new ExpeditionReport
                    {
                        Camp = c0.Id,
                        Source = "surface:100:1",
                        Tile = w.Map.At(7, 4),
                        Material = MaterialId.Stone,
                        Distance = 3,
                        Crew = 4,
                        Status = "Completed",
                        Delivered = 12.5,
                        Reason = "Delivered"
                    },
                    new ExpeditionReport
                    {
                        Camp = c1.Id,
                        Source = "surface:101:2",
                        Tile = w.Map.At(8, 4),
                        Material = MaterialId.Clay,
                        Distance = 3,
                        Crew = 5,
                        Status = "Completed",
                        Delivered = 18.0,
                        Reason = "Delivered"
                    }
                }
            });
            Ownership.Bind(w);
            var obs0 = builder.Build(w, 0);
            string ownCampDesc = TileDetails.Describe(obs0, c0.Tile, Array.Empty<Order>());
            string rivalCampDescBefore = TileDetails.Describe(obs0, c1.Tile, Array.Empty<Order>());
            Check(ownCampDesc.Contains("EXPEDITION · Automatic · max crew 20% · scouting on")
                && ownCampDesc.Contains("last Completed Stone @ tile " + w.Map.At(7, 4) + " (crew 4, delivered 12.5)"),
                "WP5 settlement hover: own camp includes EXPEDITION summary and latest own report");
            Check(!rivalCampDescBefore.Contains("EXPEDITION ·") && !rivalCampDescBefore.Contains("delivered 18.0"),
                "WP5 settlement hover: visible rival camp never exposes rival EXPEDITION policy or reports");

            // Mutate rival policy & report; player 0's hover on rival tile must remain bit-identical
            c1.ExpeditionPolicy.Mode = ExpeditionMode.Off;
            c1.ExpeditionPolicy.MaxCrewPercent = 5;
            w.History[0].ExpeditionReports[1].Delivered = 99.9;
            var obs0After = builder.Build(w, 0);
            string rivalCampDescAfter = TileDetails.Describe(obs0After, c1.Tile, Array.Empty<Order>());
            Check(rivalCampDescAfter == rivalCampDescBefore,
                "WP5 settlement hover: visible rival tile hover is invariant to rival expedition policy/report mutations");
        }

        // 6. Owner-only scout occupant tag & queued OrderKind.Prospect rendering
        {
            var w = SmallFixture(true);
            w.Resources = CreateTestResources(w);
            var c0 = w.Camps[0];
            var c1 = w.Camps[1];
            int sharedTile = w.Map.At(5, 4);
            int targetTile = w.Map.At(6, 4);
            var ownScout = new Hunter
            {
                Id = w.NextId++,
                Player = 0,
                SocietyId = c0.SocietyId,
                SourceCamp = c0.Id,
                Tile = sharedTile,
                Population = 6,
                ScoutObjective = ScoutObjective.MaterialSearch,
                ScoutTargetTile = targetTile,
                ScoutHomeReturn = false
            };
            var ownReturning = new Hunter
            {
                Id = w.NextId++,
                Player = 0,
                SocietyId = c0.SocietyId,
                SourceCamp = c0.Id,
                Tile = sharedTile,
                Population = 6,
                ScoutObjective = ScoutObjective.WaterSearch,
                ScoutTargetTile = targetTile,
                ScoutHomeReturn = true
            };
            var rivalScout = new Hunter
            {
                Id = w.NextId++,
                Player = 1,
                SocietyId = c1.SocietyId,
                SourceCamp = c1.Id,
                Tile = sharedTile,
                Population = 6,
                ScoutObjective = ScoutObjective.SettlementSiteSearch,
                ScoutTargetTile = c0.Tile,
                ScoutHomeReturn = false
            };
            w.Hunters.Add(ownScout);
            w.Hunters.Add(ownReturning);
            w.Hunters.Add(rivalScout);
            Ownership.Bind(w);

            var obs = builder.Build(w, 0);
            var occupants = TileDetails.Occupants(obs, sharedTile);
            var ownScoutOcc = occupants.First(o => o.Id == ownScout.Id);
            var ownReturnOcc = occupants.First(o => o.Id == ownReturning.Id);
            var rivalOcc = occupants.First(o => o.Id == rivalScout.Id);
            Check(ownScoutOcc.Description.Contains("scouting MaterialSearch toward tile " + targetTile),
                "WP5 occupants: own outbound scout displays objective and target tile");
            Check(ownReturnOcc.Description.Contains("scouting WaterSearch (returning)"),
                "WP5 occupants: own returning scout displays returning state");
            Check(!rivalOcc.Description.Contains("scouting") && !rivalOcc.Description.Contains("SettlementSiteSearch"),
                "WP5 occupants: visible foreign hunter never exposes rival scout objective");

            var q1 = new[]
            {
                new Order(OrderKind.Prospect, ownScout.Id, destination: targetTile),
                new Order(OrderKind.Prospect, ownReturning.Id)
            };
            var q2 = q1.Reverse().ToArray();
            string dShared1 = TileDetails.Describe(obs, sharedTile, q1);
            string dShared2 = TileDetails.Describe(obs, sharedTile, q2);
            string dTarget = TileDetails.Describe(obs, targetTile, q1);
            Check(dShared1 == dShared2, "WP5 queued Prospect: rendering is deterministic across order-list permutation");
            Check(dShared1.Contains("QUEUED · Prospect by group " + ownScout.Id + " from here")
                && dShared1.Contains("QUEUED · Prospect by group " + ownReturning.Id + " from here"),
                "WP5 queued Prospect: origin tile displays both queued Prospect orders");
            Check(dTarget.Contains("QUEUED · Prospect by group " + ownScout.Id + " targeting here"),
                "WP5 queued Prospect: destination tile displays targeting Prospect order");
        }

        // 7. Unexplored tile & OpeningGame JsonUtility null-guard regex across all 3 opening profiles
        {
            var w = SmallFixture(true);
            w.Resources = CreateTestResources(w);
            Ownership.Bind(w);
            var obs = builder.Build(w, 0);
            int unexplored = w.Map.At(20, 12);
            Check(!obs.Tiles.ContainsKey(unexplored) && !TileDetails.IsRemembered(obs, unexplored),
                "WP5 unexplored: distant tile is neither visible nor remembered");
            Check(TileDetails.Describe(obs, unexplored, Array.Empty<Order>()) == ""
                && TileDetails.DescribeRemembered(obs, unexplored) == "",
                "WP5 unexplored: Describe and DescribeRemembered return empty string");

            string pattern = "\"Expeditions\"\\s*:\\s*\\{";
            string openingJson = File.ReadAllText(Path.Combine("Assets", "_Anthropocene", "Resources", "OpeningConfig.json"));
            string civicJson = File.ReadAllText(Path.Combine("Assets", "_Anthropocene", "Resources", "CivicGovernanceOpeningConfig.json"));
            string annualJson = File.ReadAllText(Path.Combine("Assets", "_Anthropocene", "Resources", "AnnualLandFoodOpeningConfig.json"));
            Check(!System.Text.RegularExpressions.Regex.IsMatch(openingJson, pattern),
                "WP5 OpeningGame regex: OpeningConfig.json does NOT match Expeditions block");
            Check(System.Text.RegularExpressions.Regex.IsMatch(civicJson, pattern),
                "WP5 OpeningGame regex: CivicGovernanceOpeningConfig.json matches Expeditions block");
            Check(System.Text.RegularExpressions.Regex.IsMatch(annualJson, pattern),
                "WP5 OpeningGame regex: AnnualLandFoodOpeningConfig.json matches Expeditions block");
        }

        // 8. Disabled parity regression: when Expeditions == null, AutomaticIntent does not deduct departing on Dispatch
        {
            var w = SmallFixture(false);
            w.Resources = CreateTestResources(w);
            var c0 = w.Camps[0];
            c0.IsVillage = true;
            c0.Population = 60;
            c0.EconomyAutomationTurns = -1;
            w.Societies[0].NeolithicTechnologies.Add(NeolithicTech.Pottery);
            w.Resources.Stone[c0.Tile] = 500;
            w.Resources.Clay[c0.Tile] = 500;
            w.Resources.Wood[c0.Tile] = 500;
            Ownership.Bind(w);
            var dispOrders = new Dictionary<int, List<Order>>
            {
                [0] = new List<Order> { new Order(OrderKind.Dispatch, c0.Id, population: 10) }
            };
            var noopOrders = new Dictionary<int, List<Order>>
            {
                [0] = new List<Order>()
            };
            var prepDisp = TurnPlanner.Prepare(w, dispOrders, null, scalar);
            var prepNoop = TurnPlanner.Prepare(w, noopOrders, null, scalar);
            var econDisp = prepDisp.Orders.First(o => o.Kind == OrderKind.Economy && o.Entity == c0.Id).Economy;
            var econNoop = prepNoop.Orders.First(o => o.Kind == OrderKind.Economy && o.Entity == c0.Id).Economy;
            Check(econDisp.Stamp == econNoop.Stamp,
                "WP5 disabled Dispatch parity: Expeditions == null keeps AutomaticIntent identical with/without Dispatch (PR #64 parity)");
            var draft = TurnPlanner.Draft(w, 1, scalar);
            var prepDraft = TurnPlanner.Prepare(w, dispOrders, null, scalar, draft);
            var econDraft = prepDraft.Orders.First(o => o.Kind == OrderKind.Economy && o.Entity == c0.Id).Economy;
            Check(econDraft.Stamp == econDisp.Stamp,
                "WP5 disabled Dispatch parity: Draft+Prepare matches direct Prepare");
        }

        // 9. Unsurveyed local-gather MaterialKnowledge sentinel vs genuinely depleted surveyed sites (WP5 Iter2)
        {
            var w = SmallFixture(true);
            w.Resources = CreateTestResources(w);
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            int visTile = c0.Tile;
            int remTile = w.Map.At(13, 4);
            int mixedTile = w.Map.At(14, 4);
            s0.Memory.Explored.Add(remTile);
            s0.Memory.Explored.Add(mixedTile);
            w.Days = w.Config.DaysPerYear * 200.0;
            w.Resources.Stone[visTile] = 500;
            w.Resources.Stone[remTile] = 500;

            // (a) Unsurveyed local-gather entries (Material=0, DiscoveredDays=0, SurveyedDays=0, ObservedBand=0)
            w.MaterialKnowledge.Add(new MaterialKnowledge
            {
                Society = s0.Id,
                Source = "surface:" + visTile + ":" + (ushort)MaterialId.Stone,
                Tile = visTile
            });
            w.MaterialKnowledge.Add(new MaterialKnowledge
            {
                Society = s0.Id,
                Source = "surface:" + remTile + ":" + (ushort)MaterialId.Stone,
                Tile = remTile
            });
            // (b) Genuinely depleted post-survey entry (DiscoveredDays > 0, SurveyedDays > 0, ObservedBand == 0)
            w.MaterialKnowledge.Add(new MaterialKnowledge
            {
                Society = s0.Id,
                Source = "surface:" + remTile + ":" + (ushort)MaterialId.Clay,
                Tile = remTile,
                Material = MaterialId.Clay,
                DiscoveredDays = w.Config.DaysPerYear * 150.0,
                SurveyedDays = w.Config.DaysPerYear * 180.0,
                ObservedBand = 0
            });
            // (c) Both unsurveyed (SurveyedDays == 0) and surveyed (SurveyedDays > 0, lexicographically later Source) on same (Tile, Material)
            w.MaterialKnowledge.Add(new MaterialKnowledge
            {
                Society = s0.Id,
                Source = "aaa:unsurveyed:" + mixedTile + ":" + (ushort)MaterialId.Stone,
                Tile = mixedTile
            });
            w.MaterialKnowledge.Add(new MaterialKnowledge
            {
                Society = s0.Id,
                Source = "zzz:surveyed:" + mixedTile + ":" + (ushort)MaterialId.Stone,
                Tile = mixedTile,
                Material = MaterialId.Stone,
                DiscoveredDays = w.Config.DaysPerYear * 185.0,
                SurveyedDays = w.Config.DaysPerYear * 185.0,
                ObservedBand = 0
            });
            w.MaterialKnowledge.Add(new MaterialKnowledge
            {
                Society = s0.Id,
                Source = "zzz:surveyed:" + mixedTile + ":" + (ushort)MaterialId.Clay,
                Tile = mixedTile,
                Material = MaterialId.Clay,
                DiscoveredDays = w.Config.DaysPerYear * 190.0,
                SurveyedDays = w.Config.DaysPerYear * 190.0,
                ObservedBand = 3
            });
            w.MaterialKnowledge.Add(new MaterialKnowledge
            {
                Society = s0.Id,
                Source = "aaa:unsurveyed:" + mixedTile + ":" + (ushort)MaterialId.Clay,
                Tile = mixedTile
            });
            Ownership.Bind(w);

            var obs = builder.Build(w, 0);
            string visDesc = TileDetails.Describe(obs, visTile, Array.Empty<Order>());
            string remDesc = TileDetails.DescribeRemembered(obs, remTile);
            string remViaDescribe = TileDetails.Describe(obs, remTile, Array.Empty<Order>());
            string mixedDesc = TileDetails.DescribeRemembered(obs, mixedTile);

            Check(visDesc.Contains("DISCOVERED MATERIALS · Stone (known, unsurveyed)")
                && !visDesc.Contains("Stone (Depleted") && !visDesc.Contains("surveyed 200 yr ago"),
                "WP5 Iter2 unsurveyed sentinel (visible): renders 'Stone (known, unsurveyed)' without false Depleted/200 yr ago");
            Check(remDesc == remViaDescribe
                && remDesc.Contains("Stone (known, unsurveyed)")
                && !remDesc.Contains("Stone (Depleted") && !remDesc.Contains("surveyed 200 yr ago"),
                "WP5 Iter2 unsurveyed sentinel (remembered): renders 'Stone (known, unsurveyed)' without false Depleted/200 yr ago");
            Check(remDesc.Contains("Clay (Depleted, surveyed 20 yr ago)"),
                "WP5 Iter2 genuinely depleted surveyed entry: retains 'Clay (Depleted, surveyed 20 yr ago)'");
            Check(mixedDesc.Contains("Stone (Depleted, surveyed 15 yr ago)")
                && !mixedDesc.Contains("Stone (known, unsurveyed)"),
                "WP5 Iter2 surveyed beats unsurveyed (depleted): surveyed Stone (SurveyedDays > 0) supersedes unsurveyed entry");
            Check(mixedDesc.Contains("Clay (" + Knowledge.Bands[3] + ", surveyed 10 yr ago)")
                && !mixedDesc.Contains("Clay (known, unsurveyed)"),
                "WP5 Iter2 surveyed beats unsurveyed (populated): surveyed Clay (SurveyedDays > 0) supersedes unsurveyed entry");
        }
    }

    private static void Tier5EconomyOrderClearingExpeditionNullRegression()
    {
        var resolver = new TurnResolver();
        var builder = new AgentObservationBuilder();

        // (a) Manual Target -> null: clearing Expedition = null must NOT execute the stale Target policy,
        //     and must commit camp.ExpeditionPolicy == null.
        {
            var w = SmallFixture(true);
            w.Resources = CreateTestResources(w);
            var c0 = w.Camps[0];
            var s0 = w.Societies[0];
            c0.Population = 40;
            c0.EconomyAutomationTurns = 0;
            c0.PlantFood = 5000;
            c0.Inventory.Cloth = 200;
            MakeSustainableVillageFood(w, c0, cultivate: true);

            int targetTile = w.Map.At(7, 4);
            ExploreTiles(w, s0, new[] { w.Map.At(5, 4), w.Map.At(6, 4), targetTile });
            AddSurfaceResourceAndKnowledge(w, s0, targetTile, MaterialId.Stone, 500);
            c0.ExpeditionPolicy = new ExpeditionPolicy
            {
                Mode = ExpeditionMode.Target,
                TargetTile = targetTile,
                TargetMaterial = MaterialId.Stone,
                MaxCrewPercent = 25,
                AllowScouting = true
            };

            var clearIntent = EconomicIntent.From(c0);
            clearIntent.AutomationTurns = 0;
            clearIntent.Expedition = null;
            var clearOrder = new Order(OrderKind.Economy, c0.Id) { Economy = clearIntent };
            var obs = builder.Build(w, 0);
            Check(OrderRules.Validate(obs, clearOrder) == null,
                "T5-1 manual Target->null: clearing Expedition=null validates cleanly");

            var rec = resolver.Resolve(w, new Dictionary<int, List<Order>> { { 0, new List<Order> { clearOrder } } });
            Check(!rec.Events.Any(e => e.StartsWith("Rejected", StringComparison.Ordinal)), "T5-1 manual Target->null: zero rejected orders");
            Check(c0.ExpeditionPolicy == null, "T5-1 manual Target->null: camp.ExpeditionPolicy cleared to null");
            Check(rec.ExpeditionReports == null || !rec.ExpeditionReports.Any(r => r.Camp == c0.Id),
                "T5-1 manual Target->null: stale Target expedition did NOT execute");
            Check(c0.Inventory.Stone < 1e-9, "T5-1 manual Target->null: zero Stone delivered from stale Target");
            TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(w)));
        }

        // (b) Automated Off -> null AND Automated Target -> null: both must match a fresh ExpeditionPolicy == null
        //     reference world bit-for-bit, actually executing DemandControl's automatic Stone expedition.
        {
            WorldState BuildAutoWorld(ExpeditionPolicy savedPolicy)
            {
                var w = SmallFixture(true);
                w.Config.FissionEnabled = false;
                w.Config.TradeEnabled = false;
                w.Resources = CreateTestResources(w);
                var c0 = w.Camps[0];
                var s0 = w.Societies[0];
                s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
                s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);
                c0.Population = 40;
                c0.EconomyAutomationTurns = -1;
                c0.PlantFood = 5000;
                c0.AnimalFood = 500;
                c0.AquaticFood = 500;
                c0.Inventory.Cloth = 200;
                c0.Inventory.Stone = 0;
                c0.Inventory.HandTools = 0;
                c0.Inventory.Tools = 0;
                c0.Inventory.FarmTools = 0;
                MakeSustainableVillageFood(w, c0, cultivate: true);

                // Local Clay + Wood only; zero local Stone; distant discovered Stone at d=2 and Clay at d=3.
                w.Resources.Clay[c0.Tile] = 500;
                w.Resources.Wood[c0.Tile] = 500;
                int stoneTile = w.Map.At(6, 4);
                int clayTile = w.Map.At(7, 4);
                ExploreTiles(w, s0, new[] { w.Map.At(5, 4), stoneTile, clayTile });
                AddSurfaceResourceAndKnowledge(w, s0, stoneTile, MaterialId.Stone, 500);
                AddSurfaceResourceAndKnowledge(w, s0, clayTile, MaterialId.Clay, 500);
                c0.ExpeditionPolicy = savedPolicy?.Copy();
                Ownership.Bind(w);
                return w;
            }

            int stoneTarget = SmallFixture(true).Map.At(6, 4);
            int staleClayTarget = SmallFixture(true).Map.At(7, 4);

            var wFresh = BuildAutoWorld(null);
            var wFromOff = BuildAutoWorld(new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 25, AllowScouting = true });
            var wFromTarget = BuildAutoWorld(new ExpeditionPolicy
            {
                Mode = ExpeditionMode.Target,
                TargetTile = staleClayTarget,
                TargetMaterial = MaterialId.Clay,
                MaxCrewPercent = 25,
                AllowScouting = true
            });

            TurnRecord ResolveClear(WorldState w, string tag)
            {
                var c0 = w.Camps[0];
                var intent = EconomicIntent.From(c0);
                intent.AutomationTurns = -1;
                intent.Expedition = null;
                var order = new Order(OrderKind.Economy, c0.Id) { Economy = intent };
                var obs = builder.Build(w, 0);
                Check(OrderRules.Validate(obs, order) == null, tag + ": Economy order clearing Expedition=null validates cleanly");
                var rec = resolver.Resolve(w, new Dictionary<int, List<Order>> { { 0, new List<Order> { order } } });
                Check(!rec.Events.Any(e => e.StartsWith("Rejected", StringComparison.Ordinal)), tag + ": zero rejections");
                TurnResolver.Invariants(w);
                return rec;
            }

            var rFresh = ResolveClear(wFresh, "T5-1 fresh null");
            var rFromOff = ResolveClear(wFromOff, "T5-1 auto Off->null");
            var rFromTarget = ResolveClear(wFromTarget, "T5-1 auto Target->null");

            var repFresh = rFresh.ExpeditionReports?.SingleOrDefault(r => r.Camp == wFresh.Camps[0].Id);
            var repFromOff = rFromOff.ExpeditionReports?.SingleOrDefault(r => r.Camp == wFromOff.Camps[0].Id);
            var repFromTarget = rFromTarget.ExpeditionReports?.SingleOrDefault(r => r.Camp == wFromTarget.Camps[0].Id);

            Check(repFresh != null && repFresh.Status == "Completed" && repFresh.Crew > 0 && repFresh.Delivered > 0
                && repFresh.Material == MaterialId.Stone && repFresh.Tile == stoneTarget,
                "T5-1 fresh null baseline executes automatic Stone expedition non-vacuously");
            Check(repFromOff != null && repFromOff.Status == "Completed" && repFromOff.Crew == repFresh.Crew
                && Math.Abs(repFromOff.Delivered - repFresh.Delivered) < 1e-12
                && repFromOff.Material == MaterialId.Stone && repFromOff.Tile == stoneTarget
                && wFromOff.Camps[0].ExpeditionPolicy == null,
                "T5-1 auto Off->null executes identical automatic Stone expedition and clears camp.ExpeditionPolicy");
            Check(repFromTarget != null && repFromTarget.Status == "Completed" && repFromTarget.Crew == repFresh.Crew
                && Math.Abs(repFromTarget.Delivered - repFresh.Delivered) < 1e-12
                && repFromTarget.Material == MaterialId.Stone && repFromTarget.Tile == stoneTarget
                && wFromTarget.Camps[0].ExpeditionPolicy == null,
                "T5-1 auto Target(Clay)->null drops stale Target and executes identical automatic Stone expedition");
            Check(SaveCodec.Fingerprint(wFromOff) == SaveCodec.Fingerprint(wFresh)
                && SaveCodec.Fingerprint(wFromTarget) == SaveCodec.Fingerprint(wFresh),
                "T5-1 auto Off->null and Target->null are bit-identical to fresh ExpeditionPolicy==null reference");

            // Also verify Draft vs Prepare parity when an automated camp already has ExpeditionPolicy == null.
            var wDraft = BuildAutoWorld(null);
            var wNoDraft = SaveCodec.Load(SaveCodec.Save(wDraft));
            var draft = TurnPlanner.Draft(wDraft, excludedPlayer: -1);
            var prepWithDraft = TurnPlanner.Prepare(wDraft, new Dictionary<int, List<Order>>(), null, null, draft);
            var prepNoDraft = TurnPlanner.Prepare(wNoDraft, new Dictionary<int, List<Order>>());
            resolver.Resolve(wDraft, prepWithDraft);
            resolver.Resolve(wNoDraft, prepNoDraft);
            Check(SaveCodec.Fingerprint(wDraft) == SaveCodec.Fingerprint(wNoDraft),
                "T5-1 Draft vs Prepare parity preserved for ExpeditionPolicy == null");
        }
    }

    private static void Tier5PrePotteryHunterSmoothCalendarCarryCapRegression()
    {
        var resolver = new TurnResolver();

        foreach (var model in new[] { DemographicModel.LegacyQoLNetGrowth, DemographicModel.PhysicalMortalityV1 })
        {
            string tag = "T5-2 pre-Pottery (" + model + ")";
            var w = SmallFixture(true);
            w.Config.DemographicModel = model;
            w.Config.SupplyRange = 1;
            w.Config.FissionEnabled = false;
            w.Config.SmoothCalendar = new SmoothCalendarSettings
            {
                Curve = SmoothCalendarCurve.HistoricalExponential,
                NeolithicStartYear = 1000,
                Started = true,
                EpochDays = 0
            };
            // Pick startDays right on the steep industrial-join shrink (D_0 > D_1 > D_2).
            w.Days = 750 * 365;
            for (int i = 0; i < w.Tiles.Length; i++)
            {
                w.Tiles[i].LastEcologyUpdateDays = w.Days;
                w.Tiles[i].Food = 200;
                w.Tiles[i].PotentialFood = 400;
                for (int si = 0; si < 4; si++)
                {
                    w.Tiles[i].Seasons[si].MaxFood = 200;
                    w.Tiles[i].Seasons[si].MaxPotentialFood = 400;
                }
            }
            SmoothCalendar.CommitNextBoundary(w);

            var s0 = w.Societies[0];
            s0.Progression.Era = Era.Paleolithic;
            s0.Technology = Technology.None;
            Array.Clear(s0.Technologies, 0, s0.Technologies.Length);
            s0.NeolithicTechnologies.Clear();
            var c0 = w.Camps[0];
            c0.IsVillage = false;
            c0.Population = 40;
            c0.Inventory.Pots = 0;
            c0.PlantFood = 500000;
            c0.AnimalFood = 100000;
            c0.AquaticFood = 50000;

            var h0 = new Hunter
            {
                Id = w.NextId++,
                Player = 0,
                SocietyId = s0.Id,
                SourceCamp = c0.Id,
                Tile = c0.Tile,
                Population = 10,
                CarriedFood = 0
            };
            w.Hunters.Add(h0);
            Ownership.Bind(w);

            // Verify MaxCapacity == Capacity == 1.0x BaseCapacity (zero phantom 1.50x Pottery bonus).
            Check(Math.Abs(Supply.MaxCapacity(w, h0) - Supply.Capacity(w, h0)) < 1e-9,
                tag + ": MaxCapacity equals 1.0x Capacity for Paleolithic pre-Pottery hunter");

            double d0 = w.Config.TurnDays;
            int tOut1 = w.Map.At(6, 4);
            int tOut2 = w.Map.At(7, 4);

            // Turn 1: depart out of supply carrying full d0 BaseCapacity.
            var r1 = resolver.Resolve(w, new Dictionary<int, List<Order>>
            {
                { 0, new List<Order> { new Order(OrderKind.Move, h0.Id, destination: tOut1) } }
            });
            Check(!r1.Events.Any(e => e.StartsWith("Rejected", StringComparison.Ordinal)), tag + " Turn 1: zero rejections");
            double d1 = w.Config.TurnDays;
            Check(d1 < d0 - 1e-6, tag + ": SmoothCalendar shrinks TurnDays (" + d1 + " < " + d0 + ")");
            TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(w)));

            // Turn 2: move further out of supply during shrunk TurnDays d1.
            // Supply.Finish MUST clamp CarriedFood to 1.0x d1 Capacity (NOT 1.50x!).
            var r2 = resolver.Resolve(w, new Dictionary<int, List<Order>>
            {
                { 0, new List<Order> { new Order(OrderKind.Move, h0.Id, destination: tOut2) } }
            });
            Check(!r2.Events.Any(e => e.StartsWith("Rejected", StringComparison.Ordinal)), tag + " Turn 2: zero rejections");
            Check(h0.Population > 0 && !Supply.Connected(w, h0), tag + " Turn 2: hunter stays alive out of supply");
            // Check against Turn 2's actual physical duration (d1) capacity (no phantom +50% Pottery carry).
            double turn2LegalCap = h0.Population * Math.Max(w.Config.CarryingCapacityPerHunter,
                w.Config.Consumption * d1 / w.Config.BaseDays * w.Config.HunterCarryGenerations);
            Check(h0.CarriedFood <= turn2LegalCap + 1e-8,
                tag + " Turn 2: pre-Pottery CarriedFood (" + h0.CarriedFood + ") never exceeds 1.0x turn-duration capacity (" + turn2LegalCap + ")");
            Check(Math.Abs(Supply.MaxCapacity(w, h0) - Supply.Capacity(w, h0)) < 1e-9,
                tag + " Turn 2: MaxCapacity remains strictly equal to 1.0x Capacity");
            TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(w)));

            // Also verify casualties while detached clamp CarriedFood to 1.0x post-casualty Capacity (not 1.50x).
            int shrunkPop = Math.Max(2, h0.Population - 4);
            h0.Population = shrunkPop;
            double overCap = Supply.Capacity(w, h0) * 1.40;
            h0.CarriedFood = overCap;
            var dummyRecord = new TurnRecord { Turn = w.Turn, StartDays = w.Days, Duration = w.Config.TurnDays };
            Supply.Finish(w, dummyRecord);
            Check(Math.Abs(h0.CarriedFood - Supply.Capacity(w, h0)) < 1e-8,
                tag + " casualties: Supply.Finish clamps detached pre-Pottery hunter to exact 1.0x Capacity");
        }

        // Verify Pottery-unlocked camp whose Pots decay completely still retains (1 + PotteryCarryBonus) headroom in
        // MaxCapacity/CommittedCapacity and passes TurnResolver.Invariants cleanly.
        {
            var wPot = SmallFixture(true);
            wPot.Config.SupplyRange = 1;
            wPot.Config.Neolithic.PotDecayPerReferenceTurn = 0.999999;
            var s0 = wPot.Societies[0];
            s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
            var c0 = wPot.Camps[0];
            c0.Population = 40;
            c0.Inventory.Pots = 100;
            c0.PlantFood = 500000;
            var h0 = new Hunter
            {
                Id = wPot.NextId++,
                Player = 0,
                SocietyId = s0.Id,
                SourceCamp = c0.Id,
                Tile = c0.Tile,
                Population = 8,
                CarriedFood = 0
            };
            wPot.Hunters.Add(h0);
            Ownership.Bind(wPot);

            double baseCap = h0.Population * Math.Max(wPot.Config.CarryingCapacityPerHunter,
                wPot.Config.Consumption * wPot.Config.GenerationIntervals * wPot.Config.HunterCarryGenerations);
            Check(Supply.MaxCapacity(wPot, h0) > baseCap * 1.49,
                "T5-2 Pottery camp: MaxCapacity includes PotteryCarryBonus");
            resolver.Resolve(wPot, new Dictionary<int, List<Order>>
            {
                { 0, new List<Order> { new Order(OrderKind.Move, h0.Id, destination: wPot.Map.At(6, 4)) } }
            });
            Check(c0.Inventory.Pots < 1.0, "T5-2 Pottery camp: home Pots decayed heavily");
            Check(Supply.MaxCapacity(wPot, h0) > baseCap * 1.49,
                "T5-2 Pottery camp: monotonic Pottery tech preserves MaxCapacity headroom after Pot decay");
            TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(wPot)));
        }
    }

    private static void Tier5SubEpsilonPerCampContentionRemainderRegression()
    {
        var w = SmallFixture(true);
        w.Config.FissionEnabled = false;
        w.Config.TradeEnabled = false;
        w.Resources = CreateTestResources(w);

        // Add a 3rd society + camp so 3 distant camps split Remaining = 2e-12 (~6.67e-13 each < 1e-12).
        var s2 = new Society { Id = 3, Player = 2, Technology = Technology.Cultivation, Memory = new ContactMemory(w.Config.Width) };
        s2.Technologies[(int)Technology.Cultivation] = true;
        s2.Progression.Era = Era.Neolithic;
        var c2 = new Camp
        {
            Id = 12,
            Player = 2,
            SocietyId = s2.Id,
            Tile = w.Map.At(11, 10),
            Population = 40,
            IsVillage = true,
            PlantFood = 5000,
            AnimalFood = 500,
            AquaticFood = 500
        };
        c2.Bind(s2);
        w.Societies.Add(s2);
        w.Camps.Add(c2);
        w.PlayerCount = 3;

        int stoneTile = w.Map.At(8, 7);
        var camps = new[] { w.Camps[0], w.Camps[1], c2 };
        int[] homes = new[] { w.Map.At(5, 7), w.Map.At(11, 7), w.Map.At(8, 10) };

        for (int i = 0; i < camps.Length; i++)
        {
            camps[i].Tile = homes[i];
            camps[i].Population = 40;
            camps[i].PlantFood = 5000;
            camps[i].AnimalFood = 500;
            camps[i].AquaticFood = 500;
            camps[i].Inventory.Cloth = 200;
            camps[i].Inventory.Stone = 0;
            camps[i].EconomyAutomationTurns = 0;
            MakeSustainableVillageFood(w, camps[i], cultivate: true);
            Check(w.Map.Distance(homes[i], stoneTile) == 3, "T5-3 camp " + i + " sits at exact distance 3 from stoneTile");
            foreach (int t in w.Map.Radius(stoneTile, 3))
                camps[i].People.Memory.Explored.Add(t);
            AddSurfaceResourceAndKnowledge(w, camps[i].People, stoneTile, MaterialId.Stone, 500);
        }

        string sourceId = "surface:" + stoneTile + ":" + (int)MaterialId.Stone;
        var state = new MaterialSourceState
        {
            Id = sourceId,
            Material = MaterialId.Stone,
            Initial = 500,
            Remaining = 2e-12,
            LastDays = 0
        };
        w.MaterialSources.Add(state);
        MaterialEconomy.RegisterSourceState(w, state);
        Ownership.Bind(w);

        var orders = new Dictionary<int, List<Order>>();
        for (int i = 0; i < camps.Length; i++)
            orders[camps[i].Player] = new List<Order> { TargetExpeditionOrder(camps[i], stoneTile, MaterialId.Stone, 25) };

        var rec = new TurnResolver().Resolve(w, orders);
        Check(!rec.Events.Any(e => e.StartsWith("Rejected", StringComparison.Ordinal)), "T5-3 sub-epsilon contention: zero rejected orders");
        Check(Math.Abs(state.Remaining - 2e-12) < 1e-24,
            "T5-3 sub-epsilon contention: state.Remaining preserved at exact 2e-12 (not silently debited to 0)");
        Check(rec.ExpeditionReports != null && rec.ExpeditionReports.Count == 3,
            "T5-3 sub-epsilon contention: all 3 camps emit ExpeditionReports");
        for (int i = 0; i < camps.Length; i++)
        {
            var rep = rec.ExpeditionReports.Single(r => r.Camp == camps[i].Id);
            Check(rep.Status == "Exhausted", "T5-3 camp " + i + ": Status is Exhausted");
            Check(rep.RealizedGross == 0 && rep.Delivered == 0 && rep.TransitLoss == 0,
                "T5-3 camp " + i + ": RealizedGross, Delivered, and TransitLoss are all exactly 0");
            Check(rep.ProvisionFood > 0 && Math.Abs(rep.RefundedFood - rep.ProvisionFood) < 1e-9,
                "T5-3 camp " + i + ": 100% of ProvisionFood refunded");
            Check(camps[i].Inventory.Stone == 0, "T5-3 camp " + i + ": Inventory.Stone remains 0");
        }
        Check(!rec.MaterialTransfers.Any(m => m.Source == sourceId && m.Role == "Expedition"),
            "T5-3 sub-epsilon contention: zero Expedition MaterialTransfers recorded");
        TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(w)));
    }

    private static void Tier5ThreeStepBarrierBystanderParityAndTradeGoodsStorageRegression()
    {
        var resolver = new TurnResolver();

        // (a) 3-step material barrier bystander parity: Camp B & Camp C must be bit-identical whether
        //     distant Camp A triggers the 3-step barrier (hasActiveExpeditions == true) or not (false),
        //     with BOTH GoodsStorageEnabled = true and TradeEnabled = true.
        {
            WorldState BuildParityWorld(bool enableCampAExpedition)
            {
                var w = SmallFixture(true);
                w.Config.FissionEnabled = false;
                w.Config.TradeEnabled = true;
                w.Config.GoodsStorageEnabled = true;
                w.Resources = CreateTestResources(w);

                // Add Camp C (Player 2, Society 3) near Camp B (Player 1) so B and C are active bystanders with local production + storage + trade.
                var s2 = new Society { Id = 3, Player = 2, Technology = Technology.Cultivation, Memory = new ContactMemory(w.Config.Width) };
                s2.Technologies[(int)Technology.Cultivation] = true;
                s2.Progression.Era = Era.Neolithic;
                var c2 = new Camp
                {
                    Id = 12,
                    Player = 2,
                    SocietyId = s2.Id,
                    Tile = w.Map.At(16, 10),
                    Population = 36,
                    IsVillage = true,
                    PlantFood = 3000,
                    AnimalFood = 400,
                    AquaticFood = 400
                };
                c2.Bind(s2);
                w.Societies.Add(s2);
                w.Camps.Add(c2);
                w.PlayerCount = 3;

                var cA = w.Camps[0]; // (4, 4), far from B(14, 10) and C(16, 10)
                var cB = w.Camps[1]; // (14, 10)
                var cC = c2;         // (16, 10)

                foreach (var c in new[] { cA, cB, cC })
                {
                    c.People.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
                    c.People.NeolithicTechnologies.Add(NeolithicTech.Pottery);
                    c.People.NeolithicTechnologies.Add(NeolithicTech.Weaving);
                    c.People.NeolithicTechnologies.Add(NeolithicTech.Construction);
                    c.Population = 36;
                    c.PlantFood = 3000;
                    c.AnimalFood = 400;
                    c.AquaticFood = 400;
                    c.Inventory.Pots = 25;
                    c.Inventory.Cloth = 80;
                    c.EconomyAutomationTurns = -1;
                    MakeSustainableVillageFood(w, c, cultivate: true);
                }

                // Local resources for B and C (independent of A).
                w.Resources.Stone[cB.Tile] = 400;
                w.Resources.Clay[cB.Tile] = 400;
                w.Resources.Wood[cB.Tile] = 400;
                w.Resources.Stone[cC.Tile] = 400;
                w.Resources.Clay[cC.Tile] = 400;
                w.Resources.Wood[cC.Tile] = 400;
                cB.Inventory.Cloth = 240;
                cC.Inventory.Cloth = 20;
                cC.Inventory.HousingMaterial = 120;
                cB.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 25, AllowScouting = false };
                cC.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 25, AllowScouting = false };

                // Mutual contact knowledge between B and C so Trade.Plan evaluates them.
                foreach (int t in w.Map.Radius(cC.Tile, 2)) cB.People.Memory.Explored.Add(t);
                foreach (int t in w.Map.Radius(cB.Tile, 2)) cC.People.Memory.Explored.Add(t);
                cB.People.Memory.Contacts.Add(new SettlementContact { Camp = cC.Id, Owner = cC.Player, Tile = cC.Tile, Turn = w.Turn, Source = ContactSource.Sighting });
                cC.People.Memory.Contacts.Add(new SettlementContact { Camp = cB.Id, Owner = cB.Player, Tile = cB.Tile, Turn = w.Turn, Source = ContactSource.Sighting });

                int distStoneA = w.Map.At(7, 4);
                ExploreTiles(w, cA.People, new[] { w.Map.At(5, 4), w.Map.At(6, 4), distStoneA });
                AddSurfaceResourceAndKnowledge(w, cA.People, distStoneA, MaterialId.Stone, 500);
                cA.ExpeditionPolicy = enableCampAExpedition
                    ? new ExpeditionPolicy { Mode = ExpeditionMode.Target, TargetTile = distStoneA, TargetMaterial = MaterialId.Stone, MaxCrewPercent = 25, AllowScouting = false }
                    : new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 25, AllowScouting = false };

                Ownership.Bind(w);
                return w;
            }

            var wExp = BuildParityWorld(enableCampAExpedition: true);
            var wNoExp = BuildParityWorld(enableCampAExpedition: false);

            var rExp = resolver.Resolve(wExp, new Dictionary<int, List<Order>>());
            var rNoExp = resolver.Resolve(wNoExp, new Dictionary<int, List<Order>>());

            var repA = rExp.ExpeditionReports?.SingleOrDefault(r => r.Camp == wExp.Camps[0].Id);
            Check(repA != null && repA.Status == "Completed" && repA.Delivered > 0,
                "T5-4a barrier bystander parity: Camp A genuinely triggers 3-step barrier with completed expedition");
            Check(rNoExp.ExpeditionReports == null || rNoExp.ExpeditionReports.Count == 0,
                "T5-4a barrier bystander parity: control world takes single-loop path with zero expeditions");

            string CampSig(Camp c) => string.Join("|",
                c.Population, c.PlantFood.ToString("R"), c.AnimalFood.ToString("R"), c.AquaticFood.ToString("R"),
                c.Inventory.Stone.ToString("R"), c.Inventory.Clay.ToString("R"), c.Inventory.Wood.ToString("R"),
                c.Inventory.Cloth.ToString("R"), c.Inventory.AnimalFabric.ToString("R"),
                c.Inventory.HousingMaterial.ToString("R"), c.Inventory.Pots.ToString("R"),
                c.Inventory.HandTools.ToString("R"), c.Inventory.Tools.ToString("R"),
                c.Inventory.FarmTools.ToString("R"), c.Inventory.HousingUnits.ToString("R"),
                c.QoL.ToString("R"));

            Check(CampSig(wExp.Camps[1]) == CampSig(wNoExp.Camps[1]),
                "T5-4a barrier bystander parity: Camp B is bit-identical across 3-step barrier vs single-loop");
            Check(CampSig(wExp.Camps[2]) == CampSig(wNoExp.Camps[2]),
                "T5-4a barrier bystander parity: Camp C is bit-identical across 3-step barrier vs single-loop");
            TurnResolver.Invariants(wExp);
            TurnResolver.Invariants(wNoExp);
        }

        // (b) Simultaneous Trade.SettleAfterProduction + GoodsStorageEnabled + active expedition on trading AI camp.
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Config.TradeEnabled = true;
            w.Config.TradeFoodEnabled = true;
            w.Config.GoodsStorageEnabled = true;
            w.Resources = CreateTestResources(w);

            // Player 1 (Camp 11) and Player 2 (Camp 12) are AI players so Trade.Plan runs between them.
            var s2 = new Society { Id = 3, Player = 2, Technology = Technology.Cultivation, Memory = new ContactMemory(w.Config.Width) };
            s2.Technologies[(int)Technology.Cultivation] = true;
            s2.Progression.Era = Era.Neolithic;
            var c2 = new Camp
            {
                Id = 12,
                Player = 2,
                SocietyId = s2.Id,
                Tile = w.Map.At(16, 10),
                Population = 40,
                IsVillage = true,
                PlantFood = 4000,
                AnimalFood = 400,
                AquaticFood = 400
            };
            c2.Bind(s2);
            w.Societies.Add(s2);
            w.Camps.Add(c2);
            w.PlayerCount = 3;

            var c1 = w.Camps[1]; // (14, 10)
            foreach (var c in new[] { c1, c2 })
            {
                c.People.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
                c.People.NeolithicTechnologies.Add(NeolithicTech.Pottery);
                c.People.NeolithicTechnologies.Add(NeolithicTech.Weaving);
                c.People.NeolithicTechnologies.Add(NeolithicTech.Construction);
                c.Population = 40;
                c.PlantFood = 4000;
                c.AnimalFood = 400;
                c.AquaticFood = 400;
                c.Inventory.Pots = 30;
                c.EconomyAutomationTurns = -1;
                MakeSustainableVillageFood(w, c, cultivate: true);
            }

            // Asymmetric goods to induce a real post-production goods trade between c1 (Cloth rich) and c2 (HousingMaterial rich).
            c1.Inventory.Cloth = 300;
            c1.Inventory.HousingMaterial = 0;
            c2.Inventory.Cloth = 0;
            c2.Inventory.HousingMaterial = 200;
            c2.Inventory.HousingUnits = 20;
            c1.Inventory.HousingUnits = 0;
            w.Resources.Clay[c1.Tile] = 400;
            w.Resources.Wood[c1.Tile] = 400;
            w.Resources.Stone[c2.Tile] = 400;
            w.Resources.Clay[c2.Tile] = 400;
            w.Resources.Wood[c2.Tile] = 400;

            foreach (int t in w.Map.Radius(c2.Tile, 2)) c1.People.Memory.Explored.Add(t);
            foreach (int t in w.Map.Radius(c1.Tile, 2)) c2.People.Memory.Explored.Add(t);
            c1.People.Memory.Contacts.Add(new SettlementContact { Camp = c2.Id, Owner = c2.Player, Tile = c2.Tile, Turn = w.Turn, Source = ContactSource.Sighting });
            c2.People.Memory.Contacts.Add(new SettlementContact { Camp = c1.Id, Owner = c1.Player, Tile = c1.Tile, Turn = w.Turn, Source = ContactSource.Sighting });

            int distStone1 = w.Map.At(11, 10);
            ExploreTiles(w, c1.People, new[] { w.Map.At(13, 10), w.Map.At(12, 10), distStone1 });
            AddSurfaceResourceAndKnowledge(w, c1.People, distStone1, MaterialId.Stone, 500);
            c1.ExpeditionPolicy = new ExpeditionPolicy
            {
                Mode = ExpeditionMode.Target,
                TargetTile = distStone1,
                TargetMaterial = MaterialId.Stone,
                MaxCrewPercent = 25,
                AllowScouting = false
            };
            Ownership.Bind(w);

            var rec = resolver.Resolve(w, new Dictionary<int, List<Order>>());
            var rep1 = rec.ExpeditionReports?.SingleOrDefault(r => r.Camp == c1.Id);
            Check(rep1 != null && rep1.Status == "Completed" && rep1.Delivered > 0,
                "T5-4b Trade+GoodsStorage+Expedition: trading camp completes distant Stone expedition");
            Check(rec.Trades != null && rec.Trades.Count > 0,
                "T5-4b Trade+GoodsStorage+Expedition: simultaneous Trade.SettleAfterProduction executes at least one trade");
            TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(w)));
        }
    }

    private static void Tier5SimultaneousPastureAndExpeditionDrinkingWaterRegression()
    {
        var w = SmallFixture(true);
        w.Config.Agriculture = new AgriculturalTechnologySettings();
        w.Config.Pastures = new PastureSettings();
        var c0 = w.Camps[0];
        int homeTile = w.Map.At(4, 6);
        int pastureTile = w.Map.At(4, 9);
        int expTile = w.Map.At(7, 6);
        c0.Tile = homeTile;
        c0.Population = 40;
        c0.Workforce.Assignments = new List<PopulationAssignment>
        {
            new PopulationAssignment { Role = WorkforceRoles.Herder, Population = 10 },
            new PopulationAssignment { Role = WorkforceRoles.Gatherer, Population = 30 }
        };
        c0.PastureRuntime = new PasturePlan { Camp = c0.Id, Home = homeTile, Tile = pastureTile, AwayFraction = 0.6 };
        c0.ExpeditionRuntime = new ExpeditionPlan { Camp = c0.Id, Home = homeTile, Tile = expTile, Crew = 10, AwayFraction = 0.5 };

        double years = 20.0;
        double rate = w.Config.Agriculture.AnnualDrinkingPerPerson * years;
        var claims = IrrigationEconomy.DrinkingClaims(w, years).Where(d => d.Entity == c0.Id).ToArray();
        Check(claims.Length == 3, "T5-5 3-way water: home + pasture + expedition emit 3 distinct DrinkingClaims");
        double total = claims.Sum(d => d.Freshwater);
        Check(Math.Abs(total - 40.0 * rate) < 1e-9,
            "T5-5 3-way water: total drinking water conserved exactly (" + total + " == " + (40.0 * rate) + ")");
        Check(claims.Any(d => d.Tile == FreshwaterAccess.Source(w, homeTile) && !d.SeasonalPasture && Math.Abs(d.Freshwater - 29.0 * rate) < 1e-9),
            "T5-5 3-way water: home residents claim exact 29-person drinking demand");
        Check(claims.Any(d => d.Tile == FreshwaterAccess.Source(w, pastureTile) && d.SeasonalPasture && Math.Abs(d.Freshwater - 6.0 * rate) < 1e-9),
            "T5-5 3-way water: away pasture herders claim exact 6-person drinking demand on pasture tile");
        Check(claims.Any(d => d.Tile == FreshwaterAccess.Source(w, expTile) && !d.SeasonalPasture && Math.Abs(d.Freshwater - 5.0 * rate) < 1e-9),
            "T5-5 3-way water: away expedition crew claim exact 5-person drinking demand on expedition tile");

        // Clamp check: away (9.0) + AwayCrew (6.0) > Population (12) -> expeditionAway clamped to 3.0, home = 0.0.
        c0.Population = 12;
        c0.PastureRuntime.AwayFraction = 0.9; // 9.0 away herders
        c0.ExpeditionRuntime.Crew = 6;
        c0.ExpeditionRuntime.AwayFraction = 1.0; // raw 6.0 -> clamped to 3.0
        var clamped = IrrigationEconomy.DrinkingClaims(w, years).Where(d => d.Entity == c0.Id).ToArray();
        Check(clamped.All(d => d.Freshwater >= -1e-12), "T5-5 clamp: zero negative drinking water claims");
        Check(Math.Abs(clamped.Sum(d => d.Freshwater) - 12.0 * rate) < 1e-9,
            "T5-5 clamp: exact conservation when away herders + expedition crew exceed camp population");
        Check(clamped.Any(d => d.Tile == FreshwaterAccess.Source(w, expTile) && Math.Abs(d.Freshwater - 3.0 * rate) < 1e-9),
            "T5-5 clamp: expedition drinking claim clamped cleanly to remaining (Population - away) = 3");

        // Dry distant expedition tile safety: FreshwaterSource == None, Freshwater == 0.
        var wDry = SmallFixture(true);
        wDry.Config.Agriculture = new AgriculturalTechnologySettings();
        wDry.Config.FissionEnabled = false;
        wDry.Resources = CreateTestResources(wDry);
        var cDry = wDry.Camps[0];
        cDry.Tile = wDry.Map.At(4, 6);
        cDry.Population = 40;
        cDry.PlantFood = 5000;
        cDry.Inventory.Cloth = 200;
        MakeSustainableVillageFood(wDry, cDry, cultivate: true);
        int dryTile = wDry.Map.At(7, 6);
        foreach (int t in wDry.Map.Radius(dryTile, 1))
        {
            wDry.Tiles[t].FreshwaterSource = FreshwaterSource.None;
            wDry.Tiles[t].Freshwater = 0;
            for (int si = 0; si < 4; si++) { wDry.Tiles[t].Seasons[si].AccessibleFreshwater = 0; wDry.Tiles[t].Seasons[si].MaxFreshwater = 0; }
        }
        ExploreTiles(wDry, cDry.People, new[] { wDry.Map.At(5, 6), wDry.Map.At(6, 6), dryTile });
        AddSurfaceResourceAndKnowledge(wDry, cDry.People, dryTile, MaterialId.Stone, 500);
        var rDry = new TurnResolver().Resolve(wDry, new Dictionary<int, List<Order>>
        {
            { 0, new List<Order> { TargetExpeditionOrder(cDry, dryTile, MaterialId.Stone, 25) } }
        });
        var repDry = rDry.ExpeditionReports?.SingleOrDefault(r => r.Camp == cDry.Id);
        Check(repDry != null && repDry.Status == "Completed" && repDry.Delivered > 0,
            "T5-5 dry distant tile: expedition completes safely without crashing water resolver");
        TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(wDry)));
    }

    private static void Tier5RenewableWoodMultiCampContentionAndRegrowthRegression()
    {
        var w = SmallFixture(true);
        w.Config.FissionEnabled = false;
        w.Config.TradeEnabled = false;
        w.Resources = CreateTestResources(w);

        // Add 3rd society + camp so we have 1 local camp (Step 4a) + 2 competing distant camps (Step 4b).
        var s2 = new Society { Id = 3, Player = 2, Technology = Technology.Cultivation, Memory = new ContactMemory(w.Config.Width) };
        s2.Technologies[(int)Technology.Cultivation] = true;
        s2.Progression.Era = Era.Neolithic;
        var c2 = new Camp
        {
            Id = 12,
            Player = 2,
            SocietyId = s2.Id,
            Tile = w.Map.At(11, 7),
            Population = 40,
            IsVillage = true,
            PlantFood = 5000,
            AnimalFood = 500,
            AquaticFood = 500
        };
        c2.Bind(s2);
        w.Societies.Add(s2);
        w.Camps.Add(c2);
        w.PlayerCount = 3;

        int woodTile = w.Map.At(8, 7);
        w.Tiles[woodTile].Environment = EnvironmentKind.Temperate;
        w.Tiles[woodTile].NaturalVegetationPotential = VegetationTier.High;
        w.Tiles[woodTile].CurrentVegetation = VegetationTier.High;
        for (int si = 0; si < 4; si++) w.Tiles[woodTile].Seasons[si].BiomassRecoveryPerDay = 0.04f;

        var cLocal = w.Camps[0];
        var cDist1 = w.Camps[1];
        var cDist2 = c2;
        cLocal.Tile = w.Map.At(7, 7); // distance 1 from woodTile (local Step 4a!)
        cDist1.Tile = w.Map.At(5, 7); // distance 3 from woodTile (distant Step 4b!)
        cDist2.Tile = w.Map.At(11, 7); // distance 3 from woodTile (distant Step 4b!)

        // Place finite opening renewable Wood capacity = 100 units (local Step 4a debits first, leaving < 2x distant demand so D1 & D2 strictly contend!).
        w.Resources.Wood[woodTile] = (ushort)Math.Round(100.0 / Math.Max(1, w.Resources.SurfaceUnit));
        w.MaterialIndex = null;

        foreach (var c in new[] { cLocal, cDist1, cDist2 })
        {
            c.Population = 40;
            c.PlantFood = 5000;
            c.AnimalFood = 500;
            c.AquaticFood = 500;
            c.Inventory.Cloth = 200;
            c.Inventory.Wood = 0;
            c.EconomyAutomationTurns = 0;
            MakeSustainableVillageFood(w, c, cultivate: true);
        }
        // Keep woodTile itself uncultivated forest so renewable Wood is intact for both local and distant harvesting.
        w.Tiles[woodTile].CultivationCapital = 0;
        w.Tiles[woodTile].CultivationOperator = -1;
        w.Tiles[woodTile].Environment = EnvironmentKind.Temperate;
        w.Tiles[woodTile].NaturalVegetationPotential = VegetationTier.High;
        w.Tiles[woodTile].CurrentVegetation = VegetationTier.High;
        for (int si = 0; si < 4; si++) w.Tiles[woodTile].Seasons[si].BiomassRecoveryPerDay = 0.04f;

        // Give cLocal HandTools + Farmer + Carpenter + Woodcutter + Carpentry so FarmTools actively harvests local Wood in Step 4a.
        cLocal.People.NeolithicTechnologies.Add(NeolithicTech.Carpentry);
        cLocal.Inventory.HandTools = 50;
        cLocal.CraftingPriorities.FarmTools = 1;
        cLocal.FarmToolsTarget = 30;
        cLocal.WoodPriority = 1;
        cLocal.Workforce.Assignments = new List<PopulationAssignment>
        {
            new PopulationAssignment { Role = WorkforceRoles.Farmer, Population = 6 },
            new PopulationAssignment { Role = WorkforceRoles.Woodcutter, Population = 1 },
            new PopulationAssignment { Role = WorkforceRoles.Carpenter, Population = 2 }
        };
        cLocal.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 25, AllowScouting = false };

        string woodSourceId = "surface:" + woodTile + ":" + (int)MaterialId.Wood;
        foreach (var c in new[] { cDist1, cDist2 })
        {
            foreach (int t in w.Map.Radius(woodTile, 3)) c.People.Memory.Explored.Add(t);
            w.MaterialKnowledge.Add(new MaterialKnowledge
            {
                Society = c.SocietyId,
                Source = woodSourceId,
                Tile = woodTile,
                Material = MaterialId.Wood,
                DiscoveredDays = w.Days,
                SurveyedDays = w.Days,
                ObservedBand = 2
            });
        }
        MaterialAccessIndex.For(w).RefreshKnowledge(w);
        Ownership.Bind(w);

        double openingWood = w.Resources.Wood[woodTile] * Math.Max(1, w.Resources.SurfaceUnit);
        var resolver = new TurnResolver();
        var r1 = resolver.Resolve(w, new Dictionary<int, List<Order>>
        {
            { cDist1.Player, new List<Order> { TargetExpeditionOrder(cDist1, woodTile, MaterialId.Wood, 25) } },
            { cDist2.Player, new List<Order> { TargetExpeditionOrder(cDist2, woodTile, MaterialId.Wood, 25) } }
        });

        double localExtracted = r1.MaterialTransfers
            .Where(m => m.Source == woodSourceId && m.Role != "Expedition")
            .Sum(m => m.Amount);
        var repD1 = r1.ExpeditionReports.Single(r => r.Camp == cDist1.Id);
        var repD2 = r1.ExpeditionReports.Single(r => r.Camp == cDist2.Id);
        double distExtracted = repD1.RealizedGross + repD2.RealizedGross;
        var woodState = MaterialEconomy.SourceState(w, woodSourceId);
        double remainingAfterT1 = woodState != null ? woodState.Remaining : openingWood;

        Check(localExtracted > 0, "T5-6 Wood contention: local camp harvests Wood first in Step 4a (" + localExtracted + ")");
        Check(repD1.Status == "Contested" && repD2.Status == "Contested",
            "T5-6 Wood contention: competing distant camps both report Contested");
        Check(repD1.RealizedGross > 0 && repD2.RealizedGross > 0 && Math.Abs(repD1.RealizedGross - repD2.RealizedGross) < 1e-9,
            "T5-6 Wood contention: symmetric distant camps receive equal proportional Wood shares");
        Check(Math.Abs(localExtracted + distExtracted + remainingAfterT1 - openingWood) < 1e-6,
            "T5-6 Wood contention: exact Wood conservation (local + distant + remaining == opening)");
        Check(Math.Abs(cDist1.Inventory.Wood - repD1.Delivered) < 1e-8 && Math.Abs(cDist2.Inventory.Wood - repD2.Delivered) < 1e-8,
            "T5-6 Wood contention: distant Inventory.Wood matches Delivered");
        TurnResolver.Invariants(w);

        // Turn 2: turn off extraction on all camps and verify renewable Wood regrows strictly.
        cLocal.Workforce.Assignments.Clear();
        cDist1.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 25, AllowScouting = false };
        cDist2.ExpeditionPolicy = new ExpeditionPolicy { Mode = ExpeditionMode.Off, MaxCrewPercent = 25, AllowScouting = false };
        resolver.Resolve(w, new Dictionary<int, List<Order>>());
        double regrown = ExpeditionEconomy.ProjectSurfaceWoodAvailable(w, woodTile, openingWood, w.Days);
        Check(regrown > remainingAfterT1 + 1e-3,
            "T5-6 Wood regrowth: renewable Wood stock regrows on subsequent turn (" + remainingAfterT1 + " -> " + regrown + ")");
        TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(w)));
    }

    private static void Tier5WrappingSeamAndNarrowMapRoutingZeroOmniscienceRegression()
    {
        // (a) Standard map wrapping longitude seam (x = 0 <-> x = Width - 1): Distance == 3,
        //     ruggedness elevation scaling across seam, and unseen-elevation zero-omniscience across seam.
        WorldState BuildWrapWorld(int width, int height, int campX, int campY, int targetX, int targetY,
            bool ruggedSeam, bool mutateUnseen)
        {
            var cfg = new SimulationConfig
            {
                Width = width,
                Height = height,
                Players = 1,
                StartSeparation = 2,
                Expeditions = new ExpeditionSettings()
            };
            var w = new WorldState
            {
                Seed = 17,
                Config = cfg,
                PlayerCount = 1,
                NextId = 100,
                Generation = new GenerationReport { GeneratorVersion = WorldState.GeneratorVersion },
                Tiles = new Tile[width * height]
            };
            for (int i = 0; i < w.Tiles.Length; i++)
            {
                var t = new Tile
                {
                    Id = i,
                    Environment = EnvironmentKind.Grassland,
                    NaturalVegetationPotential = VegetationTier.Medium,
                    CurrentVegetation = VegetationTier.Medium,
                    Elevation = 0.50f,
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
                    t.Seasons[s] = new SeasonData { Temperature = 16, Rain = 0.4f, Moisture = 0.5f, RegionalMoisture = 0.5f, AccessibleFreshwater = 80, MaxFood = 80, MaxPotentialFood = 160, MaxFreshwater = 80, FoodRecoveryPerDay = 0.02f, BiomassRecoveryPerDay = 0.02f, WaterRecoveryPerDay = 0.2f, Habitat = 0.8f };
                w.Tiles[i] = t;
            }
            var soc = new Society { Id = 1, Player = 0, Technology = Technology.Cultivation, Memory = new ContactMemory(width) };
            soc.Technologies[(int)Technology.Cultivation] = true;
            soc.Progression.Era = Era.Neolithic;
            var camp = new Camp { Id = 10, Player = 0, SocietyId = 1, Tile = w.Map.At(campX, campY), Population = 40, IsVillage = true, PlantFood = 1000 };
            camp.Bind(soc);
            w.Societies.Add(soc);
            w.Camps.Add(camp);
            w.Resources = CreateTestResources(w);

            int target = w.Map.At(targetX, targetY);
            // Explore wrapping corridor across x=0 <-> x=width-1.
            var explored = new HashSet<int> { camp.Tile, w.Map.At(0, campY), w.Map.At(width - 1, campY), target };
            // Also include live vision of camp so we know the exact known set.
            foreach (int t in w.Map.Radius(camp.Tile, cfg.VisionRadius)) explored.Add(t);
            ExploreTiles(w, soc, explored);
            AddSurfaceResourceAndKnowledge(w, soc, target, MaterialId.Stone, 400);

            if (ruggedSeam)
            {
                w.Tiles[w.Map.At(0, campY)].Elevation = 0.95f;
                w.Tiles[w.Map.At(0, campY)].ElevationLevel = 5;
                w.Tiles[w.Map.At(width - 1, campY)].Elevation = 0.20f;
                w.Tiles[w.Map.At(width - 1, campY)].ElevationLevel = 1;
            }

            if (mutateUnseen)
            {
                for (int i = 0; i < w.Tiles.Length; i++)
                {
                    if (explored.Contains(i)) continue;
                    w.Tiles[i].Elevation = (i % 2 == 0) ? 0.99f : 0.05f;
                    w.Tiles[i].ElevationLevel = (i % 2 == 0) ? 6 : 1;
                }
            }

            Ownership.Bind(w);
            return w;
        }

        // Standard width=24 seam: (1, 6) -> (0, 6) -> (23, 6) -> (22, 6), Distance == 3.
        {
            var wFlat = BuildWrapWorld(24, 16, 1, 6, 22, 6, ruggedSeam: false, mutateUnseen: false);
            var wFlatMut = BuildWrapWorld(24, 16, 1, 6, 22, 6, ruggedSeam: false, mutateUnseen: true);
            var wRugged = BuildWrapWorld(24, 16, 1, 6, 22, 6, ruggedSeam: true, mutateUnseen: false);
            var wRuggedMut = BuildWrapWorld(24, 16, 1, 6, 22, 6, ruggedSeam: true, mutateUnseen: true);

            int target = wFlat.Map.At(22, 6);
            var rFlat = ExpeditionEconomy.ReachableKnownCosts(wFlat, wFlat.Camps[0]);
            var rFlatMut = ExpeditionEconomy.ReachableKnownCosts(wFlatMut, wFlatMut.Camps[0]);
            var rRug = ExpeditionEconomy.ReachableKnownCosts(wRugged, wRugged.Camps[0]);
            var rRugMut = ExpeditionEconomy.ReachableKnownCosts(wRuggedMut, wRuggedMut.Camps[0]);

            Check(rFlat.TryGetValue(target, out var costFlat) && costFlat.Distance == 3,
                "T5-7a wrap seam: ReachableKnownCosts routes across x=0<->x=23 with Distance==3");
            Check(rRug.TryGetValue(target, out var costRug) && costRug.Distance == 3 && costRug.EffectiveDistance > costFlat.EffectiveDistance + 1e-6,
                "T5-7a wrap seam: known elevation gradient across seam increases EffectiveDistance (" + costFlat.EffectiveDistance + " -> " + costRug.EffectiveDistance + ")");
            Check(rFlatMut.TryGetValue(target, out var costFlatMut) && BitConverter.DoubleToInt64Bits(costFlat.EffectiveDistance) == BitConverter.DoubleToInt64Bits(costFlatMut.EffectiveDistance),
                "T5-7a wrap seam: unseen-elevation mutation yields bit-identical EffectiveDistance (flat)");
            Check(rRugMut.TryGetValue(target, out var costRugMut) && BitConverter.DoubleToInt64Bits(costRug.EffectiveDistance) == BitConverter.DoubleToInt64Bits(costRugMut.EffectiveDistance),
                "T5-7a wrap seam: unseen-elevation mutation yields bit-identical EffectiveDistance (rugged)");
            var sites = ExpeditionEconomy.LegalSites(wFlat, wFlat.Camps[0]);
            Check(sites.Any(s => s.Tile == target && s.Material == MaterialId.Stone && s.Distance == 3),
                "T5-7a wrap seam: LegalSites surfaces distant target across longitude seam at Distance==3");
        }

        // (b) Narrow map Width=6 (< 2*TerrainMetrics.NeighborhoodRadius+1 = 9 -> triggers narrowIds != null branch).
        {
            Check(6 < 2 * TerrainMetrics.NeighborhoodRadius + 1, "T5-7b narrow map: Width=6 genuinely enters narrowIds != null branch");
            var wNarrow = BuildWrapWorld(6, 10, 1, 4, 4, 4, ruggedSeam: true, mutateUnseen: false);
            var wNarrowMut = BuildWrapWorld(6, 10, 1, 4, 4, 4, ruggedSeam: true, mutateUnseen: true);
            int target = wNarrow.Map.At(4, 4);
            var rN = ExpeditionEconomy.ReachableKnownCosts(wNarrow, wNarrow.Camps[0]);
            var rNMut = ExpeditionEconomy.ReachableKnownCosts(wNarrowMut, wNarrowMut.Camps[0]);
            Check(rN.TryGetValue(target, out var cN) && cN.Distance == 3 && ExpeditionSettings.Finite(cN.EffectiveDistance) && cN.EffectiveDistance >= 3.0,
                "T5-7b narrow map: ReachableKnownCosts routes across narrow wrap seam with Distance==3");
            Check(rNMut.TryGetValue(target, out var cNMut) && BitConverter.DoubleToInt64Bits(cN.EffectiveDistance) == BitConverter.DoubleToInt64Bits(cNMut.EffectiveDistance),
                "T5-7b narrow map: unseen-elevation zero-omniscience holds bit-identically with narrowIds != null");
            var sitesN = ExpeditionEconomy.LegalSites(wNarrow, wNarrow.Camps[0]);
            Check(sitesN.Any(s => s.Tile == target && s.Material == MaterialId.Stone && s.Distance == 3),
                "T5-7b narrow map: LegalSites succeeds cleanly on narrow wrapping map");
        }
    }

    private static void Tier5MultiSettlementSinglePlayerSecondaryScoutDispatchRegression()
    {
        var w = SmallFixture(true);
        w.Config.FissionEnabled = false;
        w.Config.TradeEnabled = false;
        w.Resources = CreateTestResources(w);

        // Give Player 0 (Society 1) TWO settlements: primary c0 (rich local Stone/Clay/Wood) and secondary cSec (zero Stone -> acute MaterialSearch).
        var s0 = w.Societies[0];
        s0.NeolithicTechnologies.Add(NeolithicTech.Toolmaking);
        s0.NeolithicTechnologies.Add(NeolithicTech.Pottery);
        s0.NeolithicTechnologies.Add(NeolithicTech.Weaving);

        var cPrimary = w.Camps[0];
        cPrimary.Tile = w.Map.At(4, 4);
        cPrimary.Population = 45;
        cPrimary.PlantFood = 6000;
        cPrimary.AnimalFood = 600;
        cPrimary.AquaticFood = 600;
        cPrimary.Inventory.Cloth = 200;
        cPrimary.Inventory.Stone = 50;
        cPrimary.Inventory.Clay = 50;
        cPrimary.Inventory.Wood = 50;
        cPrimary.EconomyAutomationTurns = -1;
        MakeSustainableVillageFood(w, cPrimary, cultivate: true);
        w.Resources.Stone[cPrimary.Tile] = 500;
        w.Resources.Clay[cPrimary.Tile] = 500;
        w.Resources.Wood[cPrimary.Tile] = 500;

        var cSecondary = new Camp
        {
            Id = 15,
            Player = 0,
            SocietyId = s0.Id,
            Tile = w.Map.At(16, 4),
            Population = 45,
            IsVillage = true,
            PlantFood = 6000,
            AnimalFood = 600,
            AquaticFood = 600,
            EconomyAutomationTurns = -1
        };
        cSecondary.Inventory.Cloth = 200;
        cSecondary.Inventory.Stone = 0;
        cSecondary.Inventory.HandTools = 0;
        cSecondary.Inventory.Tools = 0;
        cSecondary.Inventory.FarmTools = 0;
        cSecondary.Bind(s0);
        w.Camps.Add(cSecondary);
        MakeSustainableVillageFood(w, cSecondary, cultivate: true);
        // Local Clay + Wood at cSecondary, ZERO local Stone -> acute MaterialSearch(Stone) on secondary camp only.
        w.Resources.Clay[cSecondary.Tile] = 500;
        w.Resources.Wood[cSecondary.Tile] = 500;
        w.MaterialIndex = null;
        Ownership.Bind(w);

        var builder = new AgentObservationBuilder();
        var policy = new HeuristicTribePolicy();
        var obs1 = builder.Build(w, 0);
        Check(obs1.Settlements.Count == 2 && obs1.CampId == cPrimary.Id,
            "T5-8 multi-settlement single-player: observation exposes primary + secondary settlement");

        var decision1 = policy.Decide(obs1, cPrimary.Mandate);
        var secDispatch = decision1.Orders.FirstOrDefault(o => o.Entity == cSecondary.Id && o.Kind == OrderKind.Dispatch);
        Check(secDispatch != null && secDispatch.ScoutObjective == ScoutObjective.MaterialSearch
            && secDispatch.RequestAutomaticEconomy,
            "T5-8 multi-settlement single-player: secondary camp dispatches bounded MaterialSearch scout with RequestAutomaticEconomy");
        foreach (var o in decision1.Orders)
            Check(OrderRules.Validate(obs1, o) == null, "T5-8 Turn 1 order validates cleanly: " + o);

        var resolver = new TurnResolver();
        var rec1 = resolver.Resolve(w, new Dictionary<int, List<Order>> { { 0, decision1.Orders } });
        Check(!rec1.Events.Any(e => e.StartsWith("Rejected", StringComparison.Ordinal)), "T5-8 Turn 1: zero rejected orders");
        int secScouts1 = w.Hunters.Count(h => h.SourceCamp == cSecondary.Id && h.ScoutObjective != ScoutObjective.None);
        Check(secScouts1 == 1, "T5-8 Turn 1: secondary camp has exactly 1 active scout");

        // Turn 2: secondary camp must NOT dispatch a second scout (<= 1 scout per camp cap).
        var obs2 = builder.Build(w, 0);
        var decision2 = policy.Decide(obs2, cPrimary.Mandate);
        Check(!decision2.Orders.Any(o => o.Entity == cSecondary.Id && o.Kind == OrderKind.Dispatch),
            "T5-8 Turn 2: secondary camp respects <= 1 active scout per camp cap");
        foreach (var o in decision2.Orders)
            Check(OrderRules.Validate(obs2, o) == null, "T5-8 Turn 2 order validates cleanly: " + o);
        var rec2 = resolver.Resolve(w, new Dictionary<int, List<Order>> { { 0, decision2.Orders } });
        Check(!rec2.Events.Any(e => e.StartsWith("Rejected", StringComparison.Ordinal)), "T5-8 Turn 2: zero rejected orders");
        TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(w)));
    }

    private static void Tier5ZeroPopCampRevivalScoutAndStrandedIslandScoutRegression()
    {
        var builder = new AgentObservationBuilder();
        var policy = new HeuristicTribePolicy();
        var resolver = new TurnResolver();

        // (a) Returning active scout reviving a 0-population home camp (camp.Population == 0 && LinkedPopulation > 0).
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Resources = CreateTestResources(w);
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(4, 4);
            c0.Population = 0;
            c0.PlantFood = 500;
            c0.AnimalFood = 100;
            c0.AquaticFood = 100;
            var scout = new Hunter
            {
                Id = w.NextId++,
                Player = 0,
                SocietyId = c0.SocietyId,
                SourceCamp = c0.Id,
                Tile = w.Map.At(6, 4),
                Population = 6,
                CarriedFood = 200,
                ScoutObjective = ScoutObjective.MaterialSearch,
                ScoutTargetTile = w.Map.At(8, 4),
                ScoutHomeReturn = false,
                ScoutExcursionTurns = 1
            };
            w.Hunters.Add(scout);
            ExploreTiles(w, c0.People, new[] { c0.Tile, w.Map.At(5, 4), w.Map.At(6, 4) });
            Ownership.Bind(w);

            bool revived = false;
            for (int turn = 0; turn < 5; turn++)
            {
                var obs = builder.Build(w, 0);
                var dec = policy.Decide(obs, c0.Mandate);
                foreach (var o in dec.Orders)
                    Check(OrderRules.Validate(obs, o) == null, "T5-9a revival turn " + turn + " order valid: " + o);
                var rec = resolver.Resolve(w, new Dictionary<int, List<Order>> { { 0, dec.Orders } });
                Check(!rec.Events.Any(e => e.StartsWith("Rejected", StringComparison.Ordinal)), "T5-9a revival turn " + turn + ": zero rejections");
                TurnResolver.Invariants(w);
                if (c0.Population > 0 && !w.Hunters.Any(h => h.Id == scout.Id))
                {
                    revived = true;
                    break;
                }
            }
            Check(revived, "T5-9a revival: returning active scout cleanly reintegrates into and revives 0-population home camp");
            TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(w)));
        }

        // (b) Stranded multi-tile island scout with ScoutHomeReturn == true: emits zero rejected orders across 3 turns.
        {
            var w = SmallFixture(true);
            w.Config.FissionEnabled = false;
            w.Resources = CreateTestResources(w);
            var c0 = w.Camps[0];
            c0.Tile = w.Map.At(4, 4);
            c0.Population = 40;
            c0.PlantFood = 5000;
            MakeSustainableVillageFood(w, c0, cultivate: true);

            // Make a 3-tile land island at (14, 6), (15, 6), (14, 7) completely surrounded by impassable Ocean.
            var island = new HashSet<int> { w.Map.At(14, 6), w.Map.At(15, 6), w.Map.At(14, 7) };
            foreach (int t in island)
            {
                foreach (int nb in w.Map.Neighbors(t))
                {
                    if (island.Contains(nb)) continue;
                    w.Tiles[nb].WaterBody = WaterKind.Saltwater;
                    w.Tiles[nb].Environment = EnvironmentKind.Ocean;
                    w.Tiles[nb].Elevation = 0.05f;
                    w.Tiles[nb].ElevationLevel = 0;
                    w.Tiles[nb].FreshwaterSource = FreshwaterSource.None;
                    w.Tiles[nb].Freshwater = 0;
                    for (int si = 0; si < 4; si++) { w.Tiles[nb].Seasons[si].AccessibleFreshwater = 0; w.Tiles[nb].Seasons[si].MaxFreshwater = 0; }
                }
            }
            int startIsland = w.Map.At(14, 6);
            var stranded = new Hunter
            {
                Id = w.NextId++,
                Player = 0,
                SocietyId = c0.SocietyId,
                SourceCamp = c0.Id,
                Tile = startIsland,
                Population = 6,
                CarriedFood = 2000,
                ScoutObjective = ScoutObjective.MaterialSearch,
                ScoutTargetTile = c0.Tile,
                ScoutHomeReturn = true,
                ScoutExcursionTurns = 5
            };
            w.Hunters.Add(stranded);
            ExploreTiles(w, c0.People, island);
            Ownership.Bind(w);

            for (int turn = 0; turn < 3; turn++)
            {
                var obs = builder.Build(w, 0);
                var dec = policy.Decide(obs, c0.Mandate);
                foreach (var o in dec.Orders)
                    Check(OrderRules.Validate(obs, o) == null, "T5-9b stranded turn " + turn + " order valid: " + o);
                var rec = resolver.Resolve(w, new Dictionary<int, List<Order>> { { 0, dec.Orders } });
                Check(!rec.Events.Any(e => e.StartsWith("Rejected", StringComparison.Ordinal)), "T5-9b stranded turn " + turn + ": zero rejected orders");
                TurnResolver.Invariants(w);
            }
            TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(w)));
        }
    }

    private static void Tier5CorruptedSaveValidationRejectionRegression()
    {
        void ExpectSaveAndInvariantsReject(WorldState bad, string label)
        {
            ExpectThrows<InvalidOperationException>(() => TurnResolver.Invariants(bad),
                label + " rejected by TurnResolver.Invariants");
            byte[] saved = SaveCodec.Save(bad);
            ExpectThrows<InvalidOperationException>(() => SaveCodec.Load(saved),
                label + " rejected by SaveCodec.Load");
        }

        // 1. Duplicate (Society, Source, Tile) in WorldState.MaterialKnowledge.
        {
            var w = SmallFixture(true);
            int tile = w.Map.At(7, 4);
            string src = "surface:" + tile + ":1";
            w.MaterialKnowledge.Add(new MaterialKnowledge { Society = w.Societies[0].Id, Source = src, Tile = tile, Material = MaterialId.Stone, DiscoveredDays = 0, SurveyedDays = 0, ObservedBand = 3 });
            w.MaterialKnowledge.Add(new MaterialKnowledge { Society = w.Societies[0].Id, Source = src, Tile = tile, Material = MaterialId.Stone, DiscoveredDays = 10, SurveyedDays = 100, ObservedBand = 4 });
            ExpectSaveAndInvariantsReject(w, "T5-10 duplicate (Society, Source, Tile) in MaterialKnowledge");

            // Distinct Society on same (Source, Tile) must remain valid.
            w.MaterialKnowledge[1].Society = w.Societies[1].Id;
            TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(w)));
            Check(true, "T5-10 distinct Society on same (Source, Tile) remains valid");
        }

        // 2. Society.SurveyMemory.Count > MaxSurveyEntriesPerSociety.
        {
            var w = SmallFixture(true);
            w.Config.Expeditions.MaxSurveyEntriesPerSociety = 3;
            for (int i = 0; i < 3; i++)
                w.Societies[0].SurveyMemory.Add(new TileSurveySnapshot { Tile = w.Map.At(5 + i, 4), SurveyedDays = 10 * i, FreshwaterSource = FreshwaterSource.River });
            TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(w)));
            Check(true, "T5-10 SurveyMemory.Count == MaxSurveyEntriesPerSociety passes validation");

            w.Societies[0].SurveyMemory.Add(new TileSurveySnapshot { Tile = w.Map.At(8, 4), SurveyedDays = 30, FreshwaterSource = FreshwaterSource.River });
            ExpectSaveAndInvariantsReject(w, "T5-10 SurveyMemory.Count > MaxSurveyEntriesPerSociety");
        }

        // 3. Corrupted TurnRecord.ExpeditionReports (null, out-of-range Tile, invalid Material, negative Distance/Crew/ProvisionFood,
        //    NaN Delivered, Inf EffectiveDistance, WorkFraction > 1 or < 0), plus valid Source==null preflight cancelled report.
        {
            WorldState WorldWithReport(ExpeditionReport report)
            {
                var w = SmallFixture(true);
                w.History.Add(new TurnRecord
                {
                    Turn = 0,
                    StartDays = 0,
                    Duration = w.Config.TurnDays,
                    ExpeditionReports = new List<ExpeditionReport> { report }
                });
                return w;
            }

            int validTile = SmallFixture(true).Map.At(7, 4);
            int tileCount = SmallFixture(true).Tiles.Length;

            // Valid preflight cancelled report with Source == null must pass cleanly.
            var wValidNullSource = WorldWithReport(new ExpeditionReport
            {
                Camp = 10,
                Source = null,
                Tile = validTile,
                Material = MaterialId.Stone,
                Distance = 0,
                Crew = 0,
                WorkFraction = 0,
                Status = "Cancelled",
                Reason = "Camp is relocating or abandoning"
            });
            TurnResolver.Invariants(SaveCodec.Load(SaveCodec.Save(wValidNullSource)));
            Check(true, "T5-10 valid cancelled ExpeditionReport with Source == null passes validation");

            ExpectSaveAndInvariantsReject(WorldWithReport(new ExpeditionReport { Camp = 10, Tile = -1, Material = MaterialId.Stone }),
                "T5-10 ExpeditionReport negative Tile");
            ExpectSaveAndInvariantsReject(WorldWithReport(new ExpeditionReport { Camp = 10, Tile = tileCount, Material = MaterialId.Stone }),
                "T5-10 ExpeditionReport out-of-bounds Tile");
            ExpectThrows<InvalidOperationException>(
                () => TurnResolver.Invariants(WorldWithReport(new ExpeditionReport { Camp = 10, Tile = validTile, Material = (MaterialId)999 })),
                "T5-10 ExpeditionReport undefined MaterialId rejected by TurnResolver.Invariants");
            ExpectSaveAndInvariantsReject(WorldWithReport(new ExpeditionReport { Camp = 10, Tile = validTile, Material = MaterialId.Stone, Distance = -1 }),
                "T5-10 ExpeditionReport negative Distance");
            ExpectSaveAndInvariantsReject(WorldWithReport(new ExpeditionReport { Camp = 10, Tile = validTile, Material = MaterialId.Stone, Crew = -2 }),
                "T5-10 ExpeditionReport negative Crew");
            ExpectSaveAndInvariantsReject(WorldWithReport(new ExpeditionReport { Camp = 10, Tile = validTile, Material = MaterialId.Stone, ProvisionFood = -10 }),
                "T5-10 ExpeditionReport negative ProvisionFood");
            ExpectSaveAndInvariantsReject(WorldWithReport(new ExpeditionReport { Camp = 10, Tile = validTile, Material = MaterialId.Stone, Delivered = double.NaN }),
                "T5-10 ExpeditionReport NaN Delivered");
            ExpectSaveAndInvariantsReject(WorldWithReport(new ExpeditionReport { Camp = 10, Tile = validTile, Material = MaterialId.Stone, EffectiveDistance = double.PositiveInfinity }),
                "T5-10 ExpeditionReport Infinity EffectiveDistance");
            ExpectSaveAndInvariantsReject(WorldWithReport(new ExpeditionReport { Camp = 10, Tile = validTile, Material = MaterialId.Stone, WorkFraction = 1.5 }),
                "T5-10 ExpeditionReport WorkFraction > 1");
            ExpectSaveAndInvariantsReject(WorldWithReport(new ExpeditionReport { Camp = 10, Tile = validTile, Material = MaterialId.Stone, WorkFraction = -0.1 }),
                "T5-10 ExpeditionReport negative WorkFraction");
        }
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
        // WP3 (F10 + F11) checks
        RoutingFitKnownRuggednessAndZeroOmniscience();
        WatercraftShallowsCrossing();
        PotteryRangeLossProvisionsAndHardMaxRange();
        SmoothCalendarDurationConsistency();
        LocalDominanceOverDistantExpedition();
        BudgetScalingCancellationAndProtections();
        ThreeStepBarrierLocalPriorityContentionAndConservation();
        WoodRegrowthProjectionObservationAndExtraction();
        SameTurnCraftingToolsPotsHousing();
        GoodsStorageCompatibility();
        ExpeditionHazardMortalityAndConservedDemography();
        DisabledAndZeroPlanBitIdentity();
        DraftPrepareResolveParityStaleTargetAndLegacy();
        M3SaveLoadAndFourWorkerReversedDeterminism();
        // WP3 Iteration 2 audit regressions (Fixes 1–6)
        ReachableKnownCostsHopCapAndMirrorSymmetryRegression();
        CultivatedUnharvestedWoodTileNoDuplicateSourceStateRegression();
        TypedClothingProtectionNoProtectedFoodRaidingRegression();
        OpenAuthoritativeNeedsAndPreKernelClothingRoutesRegression();
        RelocatingAutomatedMobileCampNoPhantomReservationRegression();
        // WP3 Iteration 3 audit regressions (Kiln expWood visibility)
        KilnSameTurnFiringAndConstructionFromDistantWoodRegression();
        // WP4 (F12 + F13) checks & Controlled Scarcity Witness
        ControlledScarcityWitnessEndToEnd();
        ScoutDispatchCapAndSafetyGuards();
        NativeAiScoutingAndAutoExpeditionZeroOmnisciencePairedHiddenMap();
        AllFourActionableScoutCategoriesAndSafeReturnReintegrate();
        AutomaticPerformExpeditionValuationGuardsAndSameTurnCrafting();
        Wp4MultiTurnAiSaveLoadFourWorkerDeterminismAndDisabledBitIdentity();
        // WP4 Iteration 2 audit regressions (F13-1..F13-3, F12-1..F12-4)
        Wp4Iter2F13DualShortfallAndRejectionParadoxRegression();
        Wp4Iter2F13DualMaterialDeadlockBootstrapRegression();
        Wp4Iter2F13KilnWoodFuelNonDoubleCountRegression();
        Wp4Iter2F12BoundedInSupplyScoutExcursionRegression();
        Wp4Iter2F12BoxedInCampZeroChurnRegression();
        Wp4Iter2F12ReturningScoutWaitAndConcaveUWallRegression();
        // WP4 Iteration 3 audit regressions (Iter3-1..Iter3-5)
        Wp4Iter3F13Case2BSafetyAndFallbackRegression();
        Wp4Iter3F13Case2AResidualStoneDeadlockRegression();
        Wp4Iter3F13OptimizeCrewPlanConvexityAndBimodalRegression();
        Wp4Iter3F13StonePartialLocalConstructionCapRegression();
        Wp4Iter3F12OuterRingScoutingTransitAndZeroChurnRegression();
        // WP4 Iteration 4 audit regressions (Iter4-1..Iter4-2)
        Wp4Iter4F13Case2AResidualClayDeadlockRegression();
        Wp4Iter4F13SharedConstructionPoolNoDoubleSpendRegression();
        // WP4 Iteration 5 audit regression (Iter5-1: Clay-for-Wood Construction displacement)
        Wp4Iter5F13ClayWoodDisplacementNoOverhaulRegression();
        // WP5 (F14) hover details, remembered hover, privacy & presentation contracts
        Wp5HoverDetailsAndPresentationContractChecks();
        // M6 Tier 5 white-box adversarial regressions (10 tests covering Bugs 1–6 & coverage gaps)
        Tier5EconomyOrderClearingExpeditionNullRegression();
        Tier5PrePotteryHunterSmoothCalendarCarryCapRegression();
        Tier5SubEpsilonPerCampContentionRemainderRegression();
        Tier5ThreeStepBarrierBystanderParityAndTradeGoodsStorageRegression();
        Tier5SimultaneousPastureAndExpeditionDrinkingWaterRegression();
        Tier5RenewableWoodMultiCampContentionAndRegrowthRegression();
        Tier5WrappingSeamAndNarrowMapRoutingZeroOmniscienceRegression();
        Tier5MultiSettlementSinglePlayerSecondaryScoutDispatchRegression();
        Tier5ZeroPopCampRevivalScoutAndStrandedIslandScoutRegression();
        Tier5CorruptedSaveValidationRejectionRegression();
        Console.WriteLine("PASS: " + checks + " expedition assertions");
        return checks;
    }
}
