using System;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;

internal static class ElderObservationChecks
{
    public static int Run()
    {
        int asserts = 0;
        void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("Elder observation: " + message);
            asserts++;
        }
        var json = new JsonSerializerOptions { IncludeFields = true };
        string Encode(ElderObservation x) => JsonSerializer.Serialize(x, json);
        var w = SubsistenceChecks.Fixture(true);
        var c = w.Camps[0];
        c.PlantFood = 987.125;
        SubsistenceClaims.Recognize(w, w.Days);
        string Read() => Encode(ElderObservation.Build(w, c.Player));
        string before = SaveCodec.Fingerprint(w);
        var index = new PlanningIndex(w);
        var obs = ElderObservation.Build(w, c.Player, index);
        var wire = Encode(obs);
        Check(wire == Read() && before == SaveCodec.Fingerprint(w), "index parity and read purity");
        Check(wire == Encode(JsonSerializer.Deserialize<ElderObservation>(wire, json)), "JSON roundtrip");
        Check(obs.Entities.Single(e => e.Kind == ElderEntityKind.Account && e.Concept == "PlantFood")
            .Fields.Single().Value == 987.125, "exact owned balance");
        Check(obs.Entities.Any(e => e.Kind == ElderEntityKind.Claim) &&
            obs.Entities.Any(e => e.Kind == ElderEntityKind.Herd), "claims and animals");
        Check(obs.Candidates.Any(x => x.Family == "fish"), "visible ground");
        obs.Entities.First(e => e.Fields.Length > 0).Fields[0].Value = -123;
        obs.Candidates[0].Family = "changed";
        Check(wire == Read(), "detached rows");
        var other = w.Camps[1];
        other.PlantFood += 9999;
        other.Inventory.Tools += 177;
        other.CivicStratification = .53;
        other.Population += 19;
        w.NextId += 43;
        var unseen = w.Tiles.First(t => !index.VisibleCached(c.Player).Contains(t.Id));
        unseen.Food += 111;
        Check(wire == Read(), "rival secrets, allocator state and hidden ecology");
        c.PlantFood += .25;
        Check(wire != Read(), "positive control for owned changes");

        var farm = AgriculturalTechnologyChecks.Fixture();
        var farmer = farm.Camps[0];
        farmer.People.NeolithicTechnologies.Add(NeolithicTech.Irrigation);
        var fertile = ElderObservation.Build(farm, farmer.Player);
        Check(fertile.Candidates.Any(x => x.Family == "CanalConstruction" && x.Route.Length > 1 &&
            x.Target == x.Route.Last()), "canal routes");
        Check(fertile.Edges.Any(x => x.Kind == ElderRelation.Consumes), "input edges");
        Check(Encode(fertile) == Encode(ElderObservation.Build(SaveCodec.Load(SaveCodec.Save(farm)), farmer.Player)), "save parity");
        var source = farm.Tiles[farm.Map.Neighbors(farmer.Tile).First()];
        for (int season = 0; season < 4; season++) source.Seasons[season].WaterRecoveryPerDay = 0;
        Check(Encode(fertile) == Encode(ElderObservation.Build(farm, farmer.Player)), "hidden seasonal recovery");

        w.History.Add(new TurnRecord { Duration = w.Config.TurnDays });
        var last = w.History.Last();
        last.Production.Add(new ProductionReceipt { Camp = c.Id, Good = CraftGood.Tools, Output = 2 });
        string withHistory = Read();
        last.Production.Insert(0, new ProductionReceipt { Camp = other.Id, Good = CraftGood.Tools, Output = 50 });
        last.Events.Add("private");
        Check(withHistory == Read() && withHistory.Contains("production.Tools"), "scoped receipt order");
        var kiln = KilnChecks.Fixture();
        Check(ElderObservation.Build(kiln, kiln.Camps[0].Player).Entities.Any(x => x.Kind == ElderEntityKind.Activity &&
            x.Concept == "KilnConstruction"), "kiln recipe");
        var weir = WeirChecks.Fixture();
        Check(ElderObservation.Build(weir, weir.Camps[0].Player).Candidates.Any(x => x.Family == "WeirConstruction"), "weir site");
        var herd = LivestockChecks.Fixture();
        var buyer = ElderObservation.Build(herd, herd.Camps[1].Player);
        Check(buyer.Entities.Any(x => x.Kind == ElderEntityKind.Contact) && buyer.Candidates.Any(x => x.Family == "livestock") &&
            buyer.Candidates.Any(x => x.Family == "value"), "livestock contracts, trade and known counterparties");
        var pasture = PastureChecks.Fixture();
        Check(ElderObservation.Build(pasture, pasture.Camps[1].Player).Candidates.Any(x => x.Family == "pasture"),
            "known pasture destinations");
        return asserts;
    }
}
