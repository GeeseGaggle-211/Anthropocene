using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Anthropocene.Simulation;

// C3 Gate: Contract 14 Schema-33 Core[138] + 18 wire sets + Critic-Only Privileged v2 (9 families / 71 rows).
internal static class ElderModel9PrivilegedChecks
{
    private static int checks;
    private static void Check(bool ok, string message) { checks++; if (!ok) throw new Exception("ElderModel9Privileged: " + message); }

    public static int Run()
    {
        checks = 0;
        Layout();
        int herdingOnly = 1 << (int)Technology.Cultivation | 1 << (int)Technology.Watercraft;
        var snapshot = ElderModel9Environment.GenerateOpening(31, 8, out _, 40, herdingOnly);
        Emission(snapshot);
        Perturbation(snapshot);
        Overflow(snapshot);
        Filtering(snapshot);
        LifecycleAndHorizonChecks(snapshot);
        Console.WriteLine("PASS: " + checks + " model9 privileged-v2 & schema-14 assertions");
        return checks;
    }

    private static void Layout()
    {
        var f = ElderModel9Privileged.Families;
        Check(ElderModel9Contract.PrivilegedSchemaVersion == 2, "privileged schema version 2");
        Check(f.Select(x => x.Name).SequenceEqual(new[]
            { "core", "fields", "herds", "unlocks", "economy", "neighbors_inflow", "canals_infra", "deposits_hidden", "contracts_wild" }),
            "privileged v2 family order matches r6_privileged.py");
        Check(ElderModel9Privileged.BaseRows == 63 && ElderModel9Privileged.OverflowRows == 8 && ElderModel9Privileged.TotalRows == 71,
            "privileged v2 row budget is exact: 63 base + 8 overflow = 71 total");
        Check(f[0].Width == 18 && f[0].Features.Take(10).SequenceEqual(ElderModel9Contract.PrivilegedFeatures),
            "family 0 preserves legacy 10 floats and extends to 18");
        Check(f[1].Cap == 16 && f[1].Width == 23 &&
              f[2].Cap == 8 && f[2].Width == 28 &&
              f[3].Cap == 1 && f[3].Width == 54 &&
              f[4].Cap == 1 && f[4].Width == 102 &&
              f[5].Cap == 8 && f[5].Width == 14 &&
              f[6].Cap == 8 && f[6].Width == 10 &&
              f[7].Cap == 12 && f[7].Width == 10 &&
              f[8].Cap == 8 && f[8].Width == 10 &&
              f.Skip(1).All(x => x.Overflow && x.Rows == x.Cap + 1),
            "all 9 privileged v2 family caps and widths match r6_privileged.py");
        Check(ElderModel9Privileged.LayoutDigest == "6943e5b88628a8a0519477e43aff63e81664fd70111ed8924c501ea5d09738a7",
            "Privileged v2 layout SHA-256 digest matches Python PRIVILEGED_LAYOUT_V2_DIGEST bit-for-bit (got " + ElderModel9Privileged.LayoutDigest + ")");
        foreach (var family in f)
            Check(family.Features.Distinct().Count() == family.Width, family.Name + " features are unique");
        Check(ElderModel9ContractV14.CoreFeatureNames.Length == 138 &&
              ElderModel9ContractV14.CoreFeatureNames.Distinct().Count() == 138 &&
              !ElderModel9ContractV14.CoreFeatureNames.Any(n => string.Equals(n, "days", StringComparison.OrdinalIgnoreCase) || string.Equals(n, "world_days", StringComparison.OrdinalIgnoreCase)),
            "Core[138] has 138 unique names and strictly excludes raw Days");
        Check(ElderModel9ContractV14.WireSets.Length == 18 &&
              ElderModel9ContractV14.WireSets.Single(s => s.Name == "trade_groups").Rows == 7 &&
              ElderModel9ContractV14.WireSets.Single(s => s.Name == "capabilities").Rows == 22 &&
              ElderActorLaborContract.CapabilityIds.Contains("Sailing") &&
              ElderActorLaborContract.CapabilityIds.Contains("FoodPreservation"),
            "Schema-14 wire sets bind 18 families including trade_groups[7] and capabilities[22] with active Sailing & FoodPreservation");
        Check(ElderModel9Contract.NextDecisionFields.Contains("PrivilegedView") && ElderModel9Contract.NextDecisionFields.Contains("Observation") &&
            ElderModel9Contract.ExecutedTransitionFields.Contains("Welfare") && !ElderModel9Contract.ExecutedTransitionFields.Contains("PrivilegedView"),
            "the row schema pairs privileged state with the observation, not with the reward");
        var villageFields = typeof(ElderModel9Village).GetFields().Select(x => x.Name).ToHashSet();
        Check(ElderModel9Contract.ExecutedTransitionFields.Concat(ElderModel9Contract.NextDecisionFields).All(villageFields.Contains),
            "every row-schema field exists on the village row");
    }

    private static float[] Legacy(WorldState w, Camp camp, int priorPopulation, int age)
    {
        var cfg = w.Config;
        double meals = Math.Max(1e-9, Math.Max(1, camp.Population) * cfg.Consumption * cfg.GenerationIntervals);
        var profile = HerdConsumptionProfile.Owned(w, camp);
        var site = SettlementSiteEvaluation.Evaluate(w, camp, camp.Tile, camp.Population, profile);
        double potential = 0, food = 0;
        foreach (int tile in w.Map.Radius(camp.Tile, 1))
        {
            var ecology = LazyEcology.ProjectEcology(w, tile, w.Days);
            potential += Math.Max(0, ecology.PotentialFood); food += Math.Max(0, ecology.Food);
        }
        double animals = Math.Max(1, profile.Animals);
        int daughters = w.Societies.Count(s => s.ParentSociety == camp.SocietyId);
        double housing = NeolithicProduction.FixedHousingAt(w, camp, w.Days) * cfg.Neolithic.HousingPeoplePerUnit / Math.Max(1, camp.Population);
        double growth = priorPopulation > 0 ? camp.Population / (double)priorPopulation - 1 : 0;
        return new[] { Math.Log(1 + Math.Max(0, camp.Population)), age, site.HumanFood / meals, potential / meals, food / meals,
            site.SustainableHerdCapacity / animals, site.AbsoluteHerdCapacity / animals, growth, daughters, housing }
            .Select(v => (float)(ElderRLContract.Finite(v) ? v : 0)).ToArray();
    }

    private static int Column(int family, string name) => Array.IndexOf(ElderModel9Privileged.Families[family].Features, name);

    private static void Emission(byte[] snapshot)
    {
        var environment = new ElderModel9Environment { EmitV14Observation = true };
        var step = environment.Reset(snapshot, true);
        int startTurn = environment.World.Turn, herdRows = 0, fieldRows = 0, partnerRows = 0;
        var prior = new Dictionary<int, int>();
        for (int turn = 0; turn <= 6; turn++)
        {
            if (turn > 0) { prior = environment.World.Camps.ToDictionary(c => c.Id, c => c.Population); step = environment.Step(new Dictionary<int, ElderDirective>()); }
            var w = environment.World;
            var index = new ElderModel9Privileged.Index(w);
            foreach (var v in step.Villages.Where(v => v.Observation != null))
            {
                var camp = w.Camps.First(c => c.Id == v.Camp);
                var view = v.PrivilegedView;
                Check(view != null && view.SchemaVersion == 2 &&
                    v.PrivilegedSchemaVersion == 2 && v.RowSchemaVersion == ElderModel9Contract.RowSchemaVersion,
                    "every observed row carries Privileged v2 view and schema version");
                Check(v.ObservationV14 != null && v.ObservationV14.Core.Length == 138 &&
                    ElderModel9ContractV14.WireSets.All(s => v.ObservationV14.Sets[s.Name].Length == s.Rows * s.Width && v.ObservationV14.RowPresent[s.Name].Length == s.Rows),
                    "every active row carries Schema-14 Core[138] and all 18 wire sets with exact shapes");
                for (int f = 0; f < ElderModel9Privileged.Families.Length; f++)
                {
                    var family = ElderModel9Privileged.Families[f];
                    Check(view.Rows[f].Length == family.Rows * family.Width && view.Present[f].Length == family.Rows, family.Name + " has its fixed shape");
                    for (int r = 0; r < family.Rows; r++)
                        if (!view.Present[f][r]) Check(Enumerable.Range(0, family.Width).All(c => view.Rows[f][r * family.Width + c] == 0), "absent rows are zero");
                }
                int before = prior.TryGetValue(v.Camp, out int p) ? p : camp.Population;
                var legacy = Legacy(w, camp, turn == 0 ? camp.Population : before, w.Turn - startTurn);
                Check(legacy.SequenceEqual(v.Privileged) && legacy.SequenceEqual(view.Rows[0].Take(10)), "family 0 prefix is the legacy ten-float vector, bit for bit");
                var again = ElderModel9Privileged.Build(w, camp, turn == 0 ? camp.Population : before, w.Turn - startTurn, index, step.CumulativeEpisodeYears);
                Check(Enumerable.Range(0, view.Rows.Length).All(f => again.Rows[f].SequenceEqual(view.Rows[f]) && again.Present[f].SequenceEqual(view.Present[f])),
                    "the emitted view is the decision-boundary state (rebuilding it at the boundary is identical)");
                var owned = w.Herds.Where(h => h.DomesticCamp == camp.Id).OrderBy(h => h.Id).ToArray();
                int width = ElderModel9Privileged.Families[2].Width;
                for (int r = 0; r < Math.Min(8, owned.Length); r++)
                {
                    herdRows++;
                    Check(view.Present[2][r] && view.Rows[2][r * width + Column(2, "animals")] == owned[r].Animals &&
                        view.Rows[2][r * width + Column(2, "growth-remainder")] == (float)owned[r].GrowthRemainder &&
                        view.Rows[2][r * width + Column(2, "death-remainder")] == (float)owned[r].DeathRemainder, "herd rows carry exact counts and remainders");
                }
                Check(view.Present[2].Take(8).Count(x => x) == Math.Min(8, owned.Length) && view.Present[2][8] == owned.Length > 8, "herd presence follows ownership");
                int fw = ElderModel9Privileged.Families[1].Width;
                int footprint = CultivationEconomy.Footprint(w, camp).Length;
                Check(view.Present[1].Take(16).Count(x => x) >= footprint, "every footprint tile is a field row");
                for (int r = 0; r < 16 && view.Present[1][r]; r++)
                {
                    fieldRows++;
                    Check(view.Rows[1][r * fw] == 1 && view.Rows[1][r * fw + Column(1, "distance-hex")] <= 2, "field rows are local");
                }
                Check(view.Present[3][0] && !view.Present[3][1] && view.Present[4][0] && !view.Present[4][1], "unlock and economy rows are present without overflow");
                Check(view.Rows[4][Column(4, "residents")] == camp.Population && view.Rows[4][Column(4, "food")] == (float)camp.Food,
                    "the economy row carries exact residents and food");
                if (view.Rows[4][Column(4, "trade-partners")] > 0) partnerRows++;
                Check(view.Rows[3][Column(3, "era-neolithic")] == (camp.People.Progression.Era == Era.Neolithic ? 1 : 0), "the unlock row carries the era");
            }
        }
        Check(herdRows > 0 && fieldRows > 0, "the fixture exercises herd and field rows");
        Console.WriteLine("ElderModel9Privileged: " + herdRows + " herd rows, " + fieldRows + " field rows, " + partnerRows + " rows with trade partners");
    }

    private static byte[] Bytes(ElderModel9Tensor t)
    {
        var bytes = new List<byte>();
        foreach (var x in t.Core) bytes.AddRange(BitConverter.GetBytes(x));
        foreach (var set in t.Sets) foreach (var x in set) bytes.AddRange(BitConverter.GetBytes(x));
        foreach (var mask in new[] { t.CorePresent, t.MovementMask, t.ClothingRouteMask, t.ShelterRouteMask, t.EconomyMixMask, t.RegionMovementMask, new[] { t.CommitmentHoldMask } }
            .Concat(t.RowPresent)) foreach (var x in mask) bytes.Add((byte)(x ? 1 : 0));
        return bytes.ToArray();
    }

    private static byte[] BytesV14(ElderModel9TensorV14 t)
    {
        var bytes = new List<byte>();
        foreach (var x in t.Core) bytes.AddRange(BitConverter.GetBytes(x));
        foreach (var x in t.CorePresent) bytes.Add((byte)(x ? 1 : 0));
        foreach (var spec in ElderModel9ContractV14.WireSets)
        {
            foreach (var x in t.Sets[spec.Name]) bytes.AddRange(BitConverter.GetBytes(x));
            foreach (var x in t.RowPresent[spec.Name]) bytes.Add((byte)(x ? 1 : 0));
        }
        foreach (var x in t.ResourcesHistory) bytes.AddRange(BitConverter.GetBytes(x));
        return bytes.ToArray();
    }

    // Hidden state read only by Privileged v2: owned-herd growth remainders, partner private stocks,
    // and hidden deep deposits. Perturbing them changes PrivilegedView v2 while leaving Observation,
    // ObservationV14 (Core[138] + 18 sets), and LaborCatalog 100% byte-identical (actor_obs_diff == 0.0).
    private static void Perturbation(byte[] snapshot)
    {
        var environment = new ElderModel9Environment { ActorLaborEnabled = true };
        environment.Reset(snapshot, true);
        for (int t = 0; t < 4; t++) environment.StepLabor(new Dictionary<int, ElderDirective>(), null);
        environment.Fork(out var clean);
        var w = environment.World;
        int perturbedHerds = 0, perturbedPartners = 0, perturbedDeposits = 0;
        var touched = new HashSet<int>();
        foreach (var herd in w.Herds.Where(h => h.DomesticCamp >= 0).OrderBy(h => h.Id)) { herd.GrowthRemainder = (herd.GrowthRemainder + .37) % 1; perturbedHerds++; touched.Add(herd.DomesticCamp); }
        var index = new ElderModel9Privileged.Index(w);
        var partnerOwners = new HashSet<int>();
        foreach (var camp in w.Camps.Where(c => c.Population > 0 && Trade.Eligible(w, c)).OrderBy(c => c.Id))
            foreach (var k in camp.People.Memory.Contacts.Where(k => !k.Moved && k.Tile >= 0 && index.Camps.ContainsKey(k.Camp)))
            {
                var partner = index.Camps[k.Camp];
                if (partner.SocietyId == camp.SocietyId || !Trade.Eligible(w, partner) || w.Map.Distance(camp.Tile, k.Tile) > w.Config.TradeRange) continue;
                partnerOwners.Add(partner.Id); touched.Add(camp.Id);
            }
        foreach (int id in partnerOwners.OrderBy(id => id)) { index.Camps[id].Inventory.Cloth += 5; perturbedPartners++; }
        if (w.Resources?.DeepStone != null)
            for (int i = 0; i < w.Resources.DeepStone.Length; i++)
                if (w.Resources.DeepStone[i] > 0) { w.Resources.DeepStone[i] += 77; perturbedDeposits++; }
        environment.Fork(out var perturbed);
        Check(perturbedHerds > 0, "the perturbation fixture owns herds");
        var cleanRows = clean.Villages.Where(v => v.Observation != null).ToDictionary(v => v.Camp);
        int compared = 0, changed = 0;
        foreach (var v in perturbed.Villages.Where(v => v.Observation != null && touched.Contains(v.Camp) && !partnerOwners.Contains(v.Camp)))
        {
            var c = cleanRows[v.Camp];
            compared++;
            Check(Bytes(c.Observation).SequenceEqual(Bytes(v.Observation)),
                "privileged-only perturbation leaves legacy actor tensor byte-identical (camp " + v.Camp + ")");
            Check(c.ObservationV14 != null && v.ObservationV14 != null && BytesV14(c.ObservationV14).SequenceEqual(BytesV14(v.ObservationV14)),
                "privileged-only perturbation leaves Schema-14 Core[138] + 18 sets byte-identical (actor_obs_diff == 0.0, camp " + v.Camp + ")");
            Check(c.LaborCatalog != null && v.LaborCatalog != null && c.LaborCatalog.Digest == v.LaborCatalog.Digest &&
                c.LaborCatalog.SpecialtyMask.SequenceEqual(v.LaborCatalog.SpecialtyMask) &&
                c.LaborCatalog.ActivityMask.Zip(v.LaborCatalog.ActivityMask, (x, y) => x.SequenceEqual(y)).All(x => x),
                "privileged-only perturbation leaves the actor-labor catalog and its masks identical");
            if (Enumerable.Range(0, v.PrivilegedView.Rows.Length).Any(f => !v.PrivilegedView.Rows[f].SequenceEqual(c.PrivilegedView.Rows[f]))) changed++;
        }
        Check(compared > 0 && changed == compared, "the perturbation reaches the privileged v2 view of every compared village");
        Console.WriteLine("ElderModel9Privileged: perturbed " + perturbedHerds + " herds, " + perturbedPartners + " partner stores, " + perturbedDeposits + " hidden deposits; " + compared + " villages compared (0.0 actor diff)");
    }

    private static void Overflow(byte[] snapshot)
    {
        var environment = new ElderModel9Environment();
        environment.Reset(snapshot, true);
        var w = environment.World;
        var camp = w.Camps.Where(c => c.Population > 0 && CultivationEconomy.EconomyEnabled(w, c)).OrderBy(c => c.Id).First();
        var species = w.Config.Species.First(s => s.Domesticable).Id;
        for (int i = 0; i < 11; i++)
            w.Herds.Add(new Herd { Id = w.NextId++, Tile = camp.Tile, DomesticCamp = camp.Id, OwnerSociety = camp.SocietyId, Species = species, Animals = 3 + i, LastNutrition = 0.5 });
        var view = ElderModel9Privileged.Build(w, camp, camp.Population, 0, new ElderModel9Privileged.Index(w));
        var owned = w.Herds.Where(h => h.DomesticCamp == camp.Id).OrderBy(h => h.Id).ToArray();
        int width = ElderModel9Privileged.Families[2].Width;
        Check(owned.Length > 8 && view.Present[2].Take(8).All(x => x) && view.Present[2][8], "an overflowing herd family fills its cap and its overflow row");
        Check(view.Rows[2][8 * width] == owned.Length - 8 && view.Rows[2][8 * width + Column(2, "animals")] == owned.Skip(8).Sum(h => h.Animals),
            "the overflow row sums additive stock/count columns");
        float overflowNutr = view.Rows[2][8 * width + Column(2, "nutrition")];
        float expectedMeanNutr = (float)owned.Skip(8).Average(h => h.LastNutrition);
        Check(Math.Abs(overflowNutr - expectedMeanNutr) < 1e-5f,
            "the overflow row uses weighted mean for rate/ratio columns (not sum)");
    }

    private static IEnumerable<Type> Reachable(Type root)
    {
        var seen = new HashSet<Type>(); var queue = new Queue<Type>(); queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var t = queue.Dequeue();
            if (t == null || !seen.Add(t)) continue;
            yield return t;
            if (t.IsArray) { queue.Enqueue(t.GetElementType()); continue; }
            if (t.IsGenericType) foreach (var a in t.GetGenericArguments()) queue.Enqueue(a);
            if (t.Namespace != "Anthropocene.Simulation") continue;
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)) queue.Enqueue(f.FieldType);
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance)) queue.Enqueue(p.PropertyType);
        }
    }

    private static void Filtering(byte[] snapshot)
    {
        foreach (var root in new[] { typeof(ElderObservation), typeof(ElderModel9Tensor), typeof(ElderModel9TensorV14), typeof(ElderActorLaborCatalog), typeof(AgentObservation), typeof(ObservationDto) })
        {
            var types = Reachable(root).ToArray();
            Check(!types.Contains(typeof(ElderModel9PrivilegedView)), root.Name + " cannot hold the privileged view");
            Check(types.Where(t => t.Namespace == "Anthropocene.Simulation").SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                .All(f => f.Name.IndexOf("privileged", StringComparison.OrdinalIgnoreCase) < 0), root.Name + " has no privileged field");
        }
        var environment = new ElderModel9Environment();
        environment.Reset(snapshot, true);
        environment.Step(new Dictionary<int, ElderDirective>());
        var w = environment.World;
        string fingerprint = SaveCodec.Fingerprint(w);
        var builder = new AgentObservationBuilder();
        string Observations() => string.Join("\n", Enumerable.Range(0, w.LivePlayers).Select(p =>
        {
            var camp = w.Camps.FirstOrDefault(c => c.Player == p);
            return camp == null ? "" : ObservationContract.Serialize(builder.Build(w, p), camp.People.Mandate);
        }));
        string before = Observations();
        var index = new ElderModel9Privileged.Index(w);
        var views = environment.Villages().Select(id => w.Camps.First(c => c.Id == id))
            .Select(c => ElderModel9Privileged.Build(w, c, c.Population, 1, index)).ToArray();
        Check(views.Length > 0 && SaveCodec.Fingerprint(w) == fingerprint, "emitting the privileged view does not change the world");
        Check(Observations() == before, "every player/AI filtered observation is unchanged by emitting the privileged view");
        Check(before.IndexOf("privileged", StringComparison.OrdinalIgnoreCase) < 0, "no serialized player/AI observation names a privileged field");
    }

    private static void LifecycleAndHorizonChecks(byte[] snapshot)
    {
        // 1. SmoothCalendar + EpisodeHorizonYears truncation check
        var env = new ElderModel9Environment { EmitV14Observation = true, EpisodeHorizonYears = 15.0 };
        var reset = env.Reset(snapshot, true);
        Check(reset.CumulativeEpisodeYears == 0 && !reset.HorizonTruncated && reset.NextIntervalYears > 0 &&
              reset.Villages.All(v => v.EpisodeStart && !v.IsDormant),
            "reset stamps EpisodeStart=true, CumulativeEpisodeYears=0, HorizonTruncated=false");
        ElderModel9Step stepped = reset;
        for (int t = 0; t < 4 && !stepped.HorizonTruncated; t++)
            stepped = env.Step(new Dictionary<int, ElderDirective>());
        Check(stepped.CumulativeEpisodeYears >= 15.0 && stepped.HorizonTruncated,
            "EpisodeHorizonYears sets HorizonTruncated=true once CumulativeEpisodeYears reaches horizon");

        // 2. Dormant camp lifecycle check (Population == 0, LinkedPopulation > 0 -> IsDormant=true, Observation=null, !Terminated)
        var dormantEnv = new ElderModel9Environment { EmitV14Observation = true };
        var dReset = dormantEnv.Reset(snapshot, true);
        var target = dormantEnv.World.Camps.First(c => c.Population > 0 && CultivationEconomy.EconomyEnabled(dormantEnv.World, c));
        int targetId = target.Id;
        dormantEnv.World.Hunters.Add(new Hunter { Id = dormantEnv.World.NextId++, Player = target.Player, SocietyId = target.SocietyId, SourceCamp = targetId, Tile = target.Tile, Population = 10 });
        target.Population = 0;
        var dStep = dormantEnv.Step(new Dictionary<int, ElderDirective>());
        var dormantRow = dStep.Villages.FirstOrDefault(v => v.Camp == targetId);
        Check(dormantRow != null && !dormantRow.Terminated && (dormantRow.IsDormant || dormantRow.Population > 0),
            "a camp with zero residents and surviving linked hunters is dormant (or returned), never falsely terminated");
        if (dormantRow != null && dormantRow.IsDormant)
            Check(dormantRow.Observation == null && dormantRow.ObservationV14 == null,
                "dormant camp emits Observation=null and ObservationV14=null");
    }
}
