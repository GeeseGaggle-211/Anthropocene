using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;

// Exercise the actual wire codec and host API, including a continuous native baseline.
internal static class HostChecks
{
    private static int checks;
    private static void Check(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException(name);
        checks++;
    }

    private static JsonElement Ask(DecisionSession host, object request, string error = null)
    {
        string message = request as string ?? JsonSerializer.Serialize(request);
        string answer = host.Execute(message);
        using var doc = JsonDocument.Parse(answer);
        var root = doc.RootElement;
        if (root.GetProperty("ok").GetBoolean() != (error == null))
            throw new InvalidOperationException(message.Substring(0, Math.Min(message.Length, 240))
                + " response " + answer.Substring(0, Math.Min(answer.Length, 150)), host.Failure);
        if (error != null) Check(root.GetProperty("error").GetString() == error, "Expected " + error + " received " + answer);
        return root.Clone();
    }

    private static string Frame(JsonElement reply) => reply.GetProperty("frame").GetString();
    private static string Hash(DecisionSession host, string frame)
        => Ask(host, new { op = "critic", frame }).GetProperty("critic").GetProperty("WorldFingerprint").GetString();

    private static void SessionChecks()
    {
        var restricted = new DecisionSession(false);
        foreach (var op in new[] { "save", "load", "critic", "history" })
            Ask(restricted, new { op }, "privilege_required");
        var host = new DecisionSession(true);
        var hello = Ask(host, new { op = "hello" });
        Check(hello.GetProperty("version").GetInt32() == 1 && hello.GetProperty("privileged").GetBoolean(), "wire handshake");
        Ask(host, "{\"op\":\"hello\",\"op\":\"reset\"}", "duplicate_key");
        Ask(host, new { op = "reset", seed = 3000 }, "sealed_seed");
        var initial = Ask(host, new { op = "reset", profile = "fixture", seed = 11 });
        string frame = Frame(initial);
        string hash = Hash(host, frame);
        string checkpoint = Ask(host, new { op = "save", frame }).GetProperty("checkpoint").GetString();
        string snapshot = Ask(host, new { op = "capture", frame }).GetProperty("snapshot").GetString();
        var observe = new { op = "observe", frame, player = 0 };
        string original = Ask(host, observe).GetRawText();
        Check(!original.Contains("WorldFingerprint") && !original.Contains("critic") && !original.Contains("players"), "no privileged envelope");
        Ask(host, new { op = "observe", frame, player = 1 }, "unknown_player");
        Ask(host, new { op = "observe", frame, player = 0, privileged = true }, "unknown_field");

        object Plan(int count) => new
        {
            Camp = 1, Intent = new { Assignments = new[] { new { Role = "Gatherer", Population = count } }, Labor = new { } },
            Work = Array.Empty<object>(), Idle = 0, Grounds = Array.Empty<object>()
        };
        object Step(string frame, int count) => new { op = "step", frame, nonce = "n", plans = new Dictionary<int, object[]> { [0] = new[] { Plan(count) } } };
        Ask(host, new { op = "project", frame, player = 0, plan = new { Camp = 1, Intent = new { } } }, "invalid_request");
        Ask(host, new { op = "project", frame, player = 0, plan = new { Camp = 1, Intent = new { Assignments = Array.Empty<object>() }, Work = new[] { new { Quantity = 1 } } } }, "invalid_request");
        Ask(host, new { op = "project", frame, player = 0, plan = new { Camp = 1, Intent = new { Assignments = Array.Empty<object>() }, Grounds = new[] { new { Effort = 1 } } } }, "invalid_request");
        var project = new { op = "project", frame, player = 0, plan = Plan(100) };
        string projected = Ask(host, project).GetRawText();
        Check(projected.Contains("Shortfall") && projected == Ask(host, project).GetRawText(), "detached repeatable outlook");
        Ask(host, new { op = "step", frame, nonce = "empty", native = Array.Empty<int>() }, "owner_coverage");
        Ask(host, new { op = "step", frame, nonce = "empty", orders = new Dictionary<int, int[]> { [0] = Array.Empty<int>() } }, "missing_plan");
        Check(!JsonSerializer.Deserialize<JsonElement>(host.Execute(JsonSerializer.Serialize(Step(frame, 101)))).GetProperty("ok").GetBoolean(), "reject over-allocation");
        Check(original == Ask(host, observe).GetRawText() && hash == Hash(host, frame), "queries and failures leave root unchanged");

        var first = Ask(host, Step(frame, 100));
        Check(first.GetRawText() == Ask(host, Step(frame, 100)).GetRawText(), "idempotent retry");
        Check(first.GetProperty("receipts").GetProperty("0")[0].GetProperty("Camp").GetInt32() == 1, "owner receipt");
        Check(first.GetProperty("duration").GetDouble() == first.GetProperty("days").GetDouble(), "elapsed days");
        Ask(host, Step(frame, 99), "nonce_conflict");
        Ask(host, observe, "stale_frame");
        string firstHash = Hash(host, Frame(first));
        var history = Ask(host, new { op = "history", frame = Frame(first), turn = 1 });
        Check(history.GetProperty("record").GetProperty("Duration").GetDouble() == initial.GetProperty("turnDays").GetDouble(), "history duration");
        var fork = Ask(host, new { op = "fork", snapshot });
        Check(Frame(fork) != frame && Hash(host, Frame(fork)) == hash, "independent fork");
        Check(Hash(host, Frame(Ask(host, new { op = "step", frame = Frame(fork), nonce = "alt", native = new[] { 0 } }))) != firstHash,
            "native alternative affects state");
        string restored = Frame(Ask(host, new { op = "restore", snapshot }));
        var replay = Ask(host, Step(restored, 100));
        Check(Hash(host, Frame(replay)) == firstHash &&
            replay.GetProperty("receipts").GetRawText() == first.GetProperty("receipts").GetRawText(), "branch replay");
        Ask(host, new { op = "drop", snapshot });
        Ask(host, new { op = "restore", snapshot }, "unknown_snapshot");

        var fresh = new DecisionSession(true);
        Ask(fresh, new { op = "load", checkpoint = "2" + checkpoint.Substring(1) }, "checkpoint_incompatible");
        string[] parts = checkpoint.Split(':');
        parts[2] = "wrong";
        Ask(fresh, new { op = "load", checkpoint = string.Join(":", parts) }, "checkpoint_corrupt");
        string imported = Frame(Ask(fresh, new { op = "load", checkpoint }));
        Ask(fresh, new { op = "restore", snapshot }, "unknown_snapshot");
        Check(Hash(fresh, imported) == hash && firstHash == Hash(fresh, Frame(Ask(fresh, Step(imported, 100)))), "cross-session parity");
    }

    private static void ControlledActions()
    {
        var host = new DecisionSession(true);
        var w = Scenarios.Generate("fixture", 11, null);
        var camp = w.Camps.Single();
        camp.EconomyAutomationTurns = -1;
        ContactKnowledge.MemoryOf(w, camp.People);
        string Load() => Frame(Ask(host, new { op = "load", checkpoint = DecisionSession.Encode(SaveCodec.Save(w)) }));
        string frame = Load();
        object Command(object order) => new { op = "step", frame, nonce = "m", orders = new Dictionary<int, object[]> { [0] = new[] { order } } };
        Ask(host, Command(new { Entity = 1 }), "invalid_request");
        Ask(host, Command(new { Entity = 1, Kind = "Move, Dispatch" }), "invalid_request");
        Ask(host, Command(new { Entity = 1, Kind = "Move" }), "invalid_order");
        Ask(host, Command(new { Entity = 1, Kind = "Dispatch", Population = 500 }), "invalid_order");
        var dispatch = Ask(host, Command(new { Entity = 1, Kind = "Dispatch", Population = 20 }));
        Check(!dispatch.GetProperty("orderReceipts").GetProperty("0")[0].GetProperty("Automated").GetBoolean(),
            "manual dispatch cannot trigger stored native automation");
        var record = Ask(host, new { op = "history", frame = Frame(dispatch), turn = 1 }).GetProperty("record");
        Check(record.GetProperty("TradeActivity").GetProperty("Eligible").GetInt32() == 1 && Trade.Plan(w).Summary.Eligible == 0,
            "manual player zero enters ordinary trade eligibility");
        frame = Load();
        var move = Ask(host, Command(new { Entity = 1, Kind = "Move", Destination = w.Map.Neighbors(camp.Tile).First() }));
        Check(!move.GetProperty("orderReceipts").GetProperty("0")[0].GetProperty("Automated").GetBoolean(),
            "manual move cannot trigger stored native automation");

        // A detached party still commands the otherwise empty settlement slot.
        camp.Population = 0;
        w.Hunters.Add(new Hunter { Id = w.NextId++, Player = 0, SocietyId = camp.SocietyId,
            SourceCamp = camp.Id, Tile = camp.Tile, Population = 20 });
        frame = Load();
        Ask(host, new { op = "observe", frame, player = 0 });
        var wait = Ask(host, new { op = "step", frame, nonce = "w", orders = new Dictionary<int, int[]> { [0] = Array.Empty<int>() } });
        Check(wait.GetProperty("huntReceipts").GetProperty("0")[0].GetProperty("Status").GetString() == "Abstained",
            "no implicit harvest on omitted party order");
    }

    private static void NativeParity(string profile)
    {
        var host = new DecisionSession(true);
        const int seed = 11;
        var reply = Ask(host, new { op = "reset", seed, profile, players = 2 });
        var w = Scenarios.Generate(profile, seed, 2);
        if (profile == "opening")
        {
            string frame = Frame(reply);
            var snapshot = Ask(host, new { op = "capture", frame }).GetProperty("snapshot").GetString();
            Ask(host, new { op = "step", frame, nonce = "foreign", native = new[] { 1 }, orders = new Dictionary<int, object[]>
                { [0] = new object[] { new { Entity = w.Camps.First(c => c.Player == 1).Id, Kind = "NoOp" } } } }, "invalid_order");
            var mixed = Ask(host, new { op = "step", frame, nonce = "mixed", native = new[] { 1 },
                orders = new Dictionary<int, int[]> { [0] = Array.Empty<int>() } });
            foreach (var key in new[] { "receipts", "huntReceipts", "orderReceipts", "fishingReceipts" })
                Check(mixed.GetProperty(key).EnumerateObject().Single().Name == "0", "manual owner only " + key);
            reply = Ask(host, new { op = "restore", snapshot });
        }
        Check(Hash(host, Frame(reply)) == SaveCodec.Fingerprint(w), profile + " reset parity");
        for (int i = 0; i < 2; i++)
        {
            int[] native = reply.GetProperty("players").Deserialize<int[]>();
            foreach (int player in native) Ask(host, new { op = "observe", frame = Frame(reply), player });
            var ai = AiPlanning.Decide(w);
            var record = new TurnResolver().Resolve(w, TurnPlanner.Prepare(w, ai.Orders, ai.Traces));
            reply = Ask(host, new { op = "step", frame = Frame(reply), nonce = i.ToString(), native });
            Check(reply.GetProperty("duration").GetDouble() == record.Duration, profile + " calendar");
            Check(Hash(host, Frame(reply)) == SaveCodec.Fingerprint(w), profile + " uninterrupted parity " + i);
        }
    }

    private static void ScheduleChecks()
    {
        var w = Scenarios.Village(11);
        var camp = w.Camps.Single();
        ContactKnowledge.MemoryOf(w, camp.People);
        var price = new TradeValueSchedule { Good = TradeGood.Clay, Exponential = true, V = 3, N = 1, K = 1 };
        var labor = new EconomicLaborPlan { TradeValues = new List<TradeValueSchedule> { price } };
        var plan = new ElderPlan { Camp = camp.Id, Intent = new EconomicIntent { Labor = labor } };
        var prepared = ElderDecision.Prepare(w, new Dictionary<int, List<Order>>(),
            new Dictionary<int, ElderPlan[]> { [0] = new[] { plan } });
        Check(Trade.Published(camp) == null && prepared.Trade.Summary.Eligible == 1,
            "pending schedule absent at opening handshake");
        price.V = 7;
        new TurnResolver().Resolve(w, prepared);
        var restored = SaveCodec.Load(SaveCodec.Save(w));
        Check(Trade.Published(restored.Camps.Single())["Clay"].V == 3,
            "frozen schedule reaches next boundary through save");
        var view = ElderObservation.Build(restored, 0);
        Check(view.Entities.Single(e => e.Concept == "valuation").Fields.Single(f => f.Name == "V").Value == 3,
            "next public decision sees committed terms");
    }

    private static void GraphChecks()
    {
        var w = Scenarios.Village(11, 2);
        w.Config.TradeEnabled = true;
        var camp = w.Camps[0];
        var quote = new TradeValueSchedule { Good = TradeGood.Clay, Ends = new[] { 4d, 8d }, Values = new[] { 2d, 1d } };
        w.Camps[1].EconomicLabor.TradeValues = new List<TradeValueSchedule> { quote };
        var view = ElderObservation.Build(w, camp.Player);
        Check(view.Minor == 1 && !view.Entities.Any(e => e.Concept == "valuation"), "foreign schedule isolated");
        Check(view.Edges.Where(e => e.Kind == ElderRelation.Neighbors).Select(e =>
            e.Fields.Single(f => f.Name == "direction").Value).Distinct().Count() == 6, "six directions");
        camp.EconomicLabor.TradeValues = new List<TradeValueSchedule> { quote };
        view = ElderObservation.Build(w, camp.Player);
        Check(view.Entities.Count(e => e.Concept == "valuation") == 1 &&
            view.Entities.Count(e => e.Concept == "band") == 2, "committed valuation bands");
        w.Config.TradeFoodEnabled = false;
        var shared = quote.Copy();
        shared.Good = TradeGood.Cloth;
        camp.EconomicLabor.TradeValues.Add(shared);
        var market = ElderObservation.Build(w, camp.Player);
        Check(!market.Candidates.Any(c => c.Family == "value" && c.Target.EndsWith("/Food")), "disabled food");
        var clothing = market.Entities.Single(e => e.Concept == "valuation" && e.Key.EndsWith("/Clothing"));
        Check(market.Edges.Count(e => e.From == clothing.Key && e.Kind == ElderRelation.Targets) == 2, "shared clothing curve");
        quote.Values[0] = 3;
        Check(view.Entities.Where(e => e.Concept == "band").Max(e =>
            e.Fields.Single(f => f.Name == "price").Value) == 2, "detached price");
    }

    public static int Run()
    {
        ScheduleChecks();
        GraphChecks();
        SessionChecks();
        ControlledActions();
        foreach (string profile in new[] { "opening", "annual", "civic", "smooth" }) NativeParity(profile);
        Console.WriteLine("PASS " + checks + " decision host checks");
        return 0;
    }
}
