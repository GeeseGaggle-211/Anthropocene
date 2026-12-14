using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Anthropocene.Simulation;

internal static class Program
{
    public static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (args.SequenceEqual(new[] { "--measure" })) return Measure.Run();
        if (args.SequenceEqual(new[] { "--self-test" })) return HostChecks.Run();
        if (args.Length != 0 && !args.SequenceEqual(new[] { "--privileged" })) return 2;
        var host = new DecisionSession(args.Length == 1);
        while (Console.ReadLine() is string line) Console.WriteLine(host.Execute(line));
        return 0;
    }
}

// Single-writer trusted research coordinator. Every published frame has immutable save bytes.
// Only a private thaw can resolve. A read cache may build indexes but never becomes a successor.
internal sealed class DecisionSession
{
    private const int Version = 1;
    private static readonly string Build = typeof(DecisionSession).Module.ModuleVersionId.ToString("N");
    private static readonly JsonSerializerOptions Objects = new JsonSerializerOptions
    {
        IncludeFields = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { FieldContract } },
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new NamedEnumConverter() }
    };
    // The stock enum converter accepts comma-separated flag combinations even for
    // ordinary enums. Reject noncanonical spellings before they can change an action.
    private sealed class NamedEnumConverter : JsonConverterFactory
    {
        public override bool CanConvert(Type type) => type.IsEnum;
        public override JsonConverter CreateConverter(Type type, JsonSerializerOptions options)
            => (JsonConverter)Activator.CreateInstance(typeof(Codec<>).MakeGenericType(type));

        private sealed class Codec<T> : JsonConverter<T> where T : struct, Enum
        {
            public override T Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
            {
                if (reader.TokenType != JsonTokenType.String) throw new JsonException();
                string name = reader.GetString();
                if (!Enum.TryParse<T>(name, out var value) || Enum.GetName(value) != name) throw new JsonException();
                return value;
            }

            public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
                => writer.WriteStringValue(Enum.GetName(value) ?? throw new JsonException());
        }
    }

    private static void FieldContract(JsonTypeInfo type)
    {
        if (type.Type.Namespace != typeof(WorldState).Namespace || type.Kind != JsonTypeInfoKind.Object) return;
        for (int i = type.Properties.Count - 1; i >= 0; i--)
        {
            var member = type.Properties[i];
            if (member.AttributeProvider is System.Reflection.PropertyInfo)
                type.Properties.RemoveAt(i);
            else if (type.Type == typeof(Order) && member.Name is "Entity" or "Kind" ||
                type.Type == typeof(ElderWork) && member.Name is "Good" or "Quantity" ||
                type.Type == typeof(ElderPlan) && member.Name is "Camp" or "Intent" ||
                type.Type == typeof(ElderForaging.GroundRequest) && member.Name is "Tile" or "Effort" ||
                type.Type == typeof(EconomicIntent) && member.Name == "Assignments" ||
                type.Type == typeof(ElderExtraction))
                member.IsRequired = true;
        }
    }

    private static readonly JsonSerializerOptions Observations = new JsonSerializerOptions { IncludeFields = true };
    private readonly bool privileged;
    private readonly Dictionary<string, byte[]> snapshots = new Dictionary<string, byte[]>();
    private WorldState readView;
    private PlanningIndex index;
    private byte[] current;
    private string frame, previousFrame, lastNonce, lastRequest, lastReply;
    private int[] players;
    internal Exception Failure { get; private set; } // Test diagnostics. Never sent to the client.

    public DecisionSession(bool privileged) { this.privileged = privileged; }

    private sealed class InvalidRequest : Exception
    {
        internal InvalidRequest(string code) : base(code) { }
    }

    private static void Require(bool value, string code = "invalid_request")
    {
        if (!value) throw new InvalidRequest(code);
    }

    private static void Unique(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in value.EnumerateObject())
            {
                Require(names.Add(p.Name), "duplicate_key");
                Unique(p.Value);
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
            foreach (var row in value.EnumerateArray()) Unique(row);
    }

    private static void Fields(JsonElement obj, params string[] names)
    {
        foreach (var p in obj.EnumerateObject())
            Require(p.Name == "op" || names.Contains(p.Name), "unknown_field");
    }

    private static Dictionary<int, T> Map<T>(JsonElement obj, string name)
    {
        var result = new Dictionary<int, T>();
        if (obj.TryGetProperty(name, out var rows))
            foreach (var p in rows.EnumerateObject())
            {
                Require(int.TryParse(p.Name, out int id) && id >= 0 && id.ToString() == p.Name);
                Require(p.Value.ValueKind != JsonValueKind.Null);
                result.Add(id, p.Value.Deserialize<T>(Objects));
            }
        return result;
    }

    private static string Reply(object result) => JsonSerializer.Serialize(result, Objects);
    private static string Handle() => Guid.NewGuid().ToString("N");

    public string Execute(string line)
    {
        Failure = null;
        try
        {
            using var doc = JsonDocument.Parse(line);
            Unique(doc.RootElement);
            return Dispatch(doc.RootElement, line);
        }
        catch (InvalidRequest ex) { return Reply(new { ok = false, error = ex.Message }); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Failure = ex;
            return Reply(new { ok = false, error = ex is JsonException || ex is KeyNotFoundException ? "invalid_request" : "rejected" });
        }
    }

    private string Dispatch(JsonElement q, string line)
    {
        string op = q.GetProperty("op").GetString();
        if (op is "save" or "load" or "critic" or "history") Require(privileged, "privilege_required");
        switch (op)
        {
            case "hello":
                Fields(q);
                return Reply(new { ok = true, version = Version, build = Build, privileged });
            case "reset":
                Fields(q, "profile", "seed", "players");
                int seed = q.TryGetProperty("seed", out var value) ? value.GetInt32() : 1;
                RequireDevelopmentSeed(seed);
                var initial = Scenarios.Generate(
                    q.TryGetProperty("profile", out var p) ? p.GetString() : "opening",
                    seed, q.TryGetProperty("players", out var n) ? n.GetInt32() : null);
                return Publish(SaveCodec.Save(initial));
            case "load":
                Fields(q, "checkpoint");
                string[] parts = q.GetProperty("checkpoint").GetString().Split(':');
                Require(parts.Length == 4 && parts[0] == Version.ToString() && parts[1] == Build, "checkpoint_incompatible");
                var bytes = Convert.FromBase64String(parts[3]);
                Require(Convert.ToHexString(SHA256.HashData(bytes)) == parts[2], "checkpoint_corrupt");
                return Publish(bytes);
            case "restore":
            case "fork":
            case "drop":
                Fields(q, "snapshot");
                string key = q.GetProperty("snapshot").GetString();
                Require(snapshots.TryGetValue(key, out var image), "unknown_snapshot");
                if (op != "drop") return Publish(image);
                snapshots.Remove(key);
                return Reply(new { ok = true });
        }

        string requested = q.GetProperty("frame").GetString();
        if (op == "step" && previousFrame != null && requested == previousFrame && q.GetProperty("nonce").GetString() == lastNonce)
        {
            Require(line == lastRequest, "nonce_conflict");
            return lastReply;
        }
        Require(frame != null && requested == frame, "stale_frame");

        switch (op)
        {
            case "capture":
                Fields(q, "frame");
                string snapshot = Handle();
                snapshots.Add(snapshot, current);
                return Reply(new { ok = true, snapshot });
            case "save":
                Fields(q, "frame");
                string checkpoint = Encode(current);
                return Reply(new { ok = true, checkpoint });
            case "critic":
                Fields(q, "frame");
                return Reply(new { ok = true, critic = Critic(SaveCodec.Load(current)) });
            case "history":
                Fields(q, "frame", "turn");
                int turn = q.GetProperty("turn").GetInt32();
                var r = readView.History.SingleOrDefault(t => t.Turn == turn);
                Require(r != null, "unknown_turn");
                return Reply(new { ok = true, record = new { r.Turn, r.StartDays, r.Duration, r.Orders, r.Deaths, r.Growth, r.Fissions, r.Migrations, r.Trades, r.TradeActivity,
                    Demographics = r.Demographics.Select(d => new { d.Camp, d.PersonYears, d.QoL, d.GrossBirths, d.GrossDeaths }) } });
            case "observe":
                Fields(q, "frame", "player");
                int owner = Owner(q);
                var observation = ElderObservation.Build(readView, owner, index ??= new PlanningIndex(readView));
                return JsonSerializer.Serialize(new { ok = true, observation }, Observations);
            case "project":
                Fields(q, "frame", "player", "plan");
                int player = Owner(q);
                var plan = q.GetProperty("plan").Deserialize<ElderPlan>(Objects);
                Require(plan != null && readView.Camps.Any(c => c.Id == plan.Camp && c.Player == player), "unknown_camp");
                var outlook = ElderOutlook.Project(readView, player, plan, index ??= new PlanningIndex(readView));
                return Reply(new { ok = true, outlook });
            case "step":
                Fields(q, "frame", "orders", "plans", "hunts", "native", "nonce");
                return Step(q, line);
            default: throw new InvalidRequest("unknown_op");
        }
    }

    // Docs/DecisionInterface/Current_System_Audit.md reserves these confirmation seeds.
    private static void RequireDevelopmentSeed(int seed)
        => Require(seed < 3000 || seed > 3059, "sealed_seed");

    internal static string Encode(byte[] image)
        => string.Join(":", Version, Build, Convert.ToHexString(SHA256.HashData(image)), Convert.ToBase64String(image));

    private int Owner(JsonElement q)
    {
        int owner = q.GetProperty("player").GetInt32();
        Require(players.Contains(owner), "unknown_player");
        return owner;
    }

    private static object Critic(WorldState w) => new
    {
        w.Turn, w.Days, WorldFingerprint = SaveCodec.Fingerprint(w),
        Settlements = w.Camps.OrderBy(c => c.Id).Select(c => new
        {
            Camp = c.Id, c.Player, c.Tile, Society = c.SocietyId, c.People.ParentSociety, c.Population, c.QoL,
            c.PlantFood, c.AnimalFood, c.AquaticFood, c.CivicCapital, c.CivicStratification, c.Inventory
        })
    };

    private string Step(JsonElement q, string line)
    {
        string nonce = q.GetProperty("nonce").GetString();
        Require(!string.IsNullOrWhiteSpace(nonce) && players.Length > 0);
        var orders = Map<List<Order>>(q, "orders");
        var plans = Map<ElderPlan[]>(q, "plans");
        var hunts = Map<ElderForaging.HuntMode>(q, "hunts");
        int[] native = q.TryGetProperty("native", out var list) ? list.Deserialize<int[]>(Objects) : Array.Empty<int>();
        var manual = orders.Keys.Union(plans.Keys).OrderBy(k => k).ToArray();
        Require(manual.Concat(native).OrderBy(k => k).SequenceEqual(players), "owner_coverage");
        var w = SaveCodec.Load(current);
        var owners = w.Camps.ToDictionary(c => c.Id, c => c.Player);
        var hunters = w.Hunters.ToDictionary(h => h.Id, h => h.Player);
        foreach (var entry in orders)
            foreach (var order in entry.Value)
                Require(order != null && order.Kind != OrderKind.Economy && order.Economy == null &&
                    (owners.TryGetValue(order.Entity, out int campOwner) && campOwner == entry.Key ||
                     hunters.TryGetValue(order.Entity, out int hunterOwner) && hunterOwner == entry.Key), "invalid_order");
        foreach (var entry in plans)
            Require(entry.Value.Length > 0 && entry.Value.All(plan => plan != null &&
                owners.TryGetValue(plan.Camp, out int owner) && owner == entry.Key), "invalid_plan");
        var controllers = manual.ToHashSet();
        var commanded = plans.Values.SelectMany(p => p).Select(p => p.Camp).ToHashSet();
        var actions = orders.Values.SelectMany(p => p).Where(o => !TurnPlanner.IsPolicyOrder(o.Kind))
            .ToDictionary(o => o.Entity);
        foreach (var c in w.Camps.Where(c => controllers.Contains(c.Player) && c.Population > 0))
            if (CultivationEconomy.EconomyEnabled(w, c) && !commanded.Contains(c.Id))
                Require(actions.TryGetValue(c.Id, out var action) && action.Kind is OrderKind.Move or OrderKind.Dispatch, "missing_plan");

        foreach (var pair in hunts)
            Require(hunters.TryGetValue(pair.Key, out int owner) && controllers.Contains(owner) &&
                pair.Value != ElderForaging.HuntMode.Legacy, "invalid_hunter");
        // Omission on a manually controlled party is a wait with no incidental harvest.
        foreach (var h in w.Hunters.Where(h => h.Population > 0 && controllers.Contains(h.Player)))
        {
            if (!actions.TryGetValue(h.Id, out var action))
            {
                if (!orders.TryGetValue(h.Player, out var issued)) orders.Add(h.Player, issued = new List<Order>());
                issued.Add(action = new Order(OrderKind.NoOp, h.Id));
            }
            if (action.Kind == OrderKind.Hunt) hunts.TryAdd(h.Id, ElderForaging.HuntMode.NamedOnly);
            if (action.Kind is OrderKind.NoOp or OrderKind.Move) hunts.TryAdd(h.Id, ElderForaging.HuntMode.Abstain);
        }

        // Preserve native internal metadata and decision traces. All policies see this same boundary.
        var ai = native.Length == 0 ? null : AiPlanning.Decide(w);
        foreach (int owner in native) orders.Add(owner, ai.Orders[owner]);
        var prepared = ElderDecision.Prepare(w, orders, plans, hunts: hunts, controlledPlayers: controllers);
        if (ai != null) prepared.Traces.AddRange(ai.Traces.Where(t => native.Contains(t.Player)).OrderBy(t => t.Player));
        Require(prepared.Rejections.Count == 0, "invalid_order");
        var resolver = new TurnResolver();
        var record = resolver.Resolve(w, prepared);
        var receipts = ElderDecision.Receipts(prepared, record, manual);
        var settled = w.Camps.ToDictionary(c => c.Id, c => c.Tile);
        foreach (var h in w.Hunters) settled[h.Id] = h.Tile;
        var huntLookup = resolver.LastHunts.ToLookup(h => h.Player);
        var fishLookup = resolver.LastFishing.ToLookup(f => f.Player);
        var fishingReceipts = manual.ToDictionary(owner => owner, owner => fishLookup[owner].ToArray());
        var huntReceipts = manual.ToDictionary(owner => owner, owner => huntLookup[owner].ToArray());
        var orderReceipts = manual.ToDictionary(owner => owner, owner =>
            (orders.GetValueOrDefault(owner) ?? new List<Order>()).OrderBy(o => o.Entity).ThenBy(o => o.Kind)
                .Select(o => new
                {
                    o.Kind, o.Entity, o.Target, o.Destination, o.Population,
                    FinalTile = settled.TryGetValue(o.Entity, out int tile) ? (int?)tile : null,
                    Automated = prepared.AutomatedCamps.Contains(o.Entity)
                }).ToArray());
        return Publish(SaveCodec.Save(w), record.Duration, receipts, nonce, line, huntReceipts, orderReceipts, fishingReceipts);
    }

    // Deserialize and serialize the entire reply before replacing the live handle. A rejected
    // proposal, corrupt checkpoint, failed resolution or bad receipt cannot partially commit.
    private string Publish(byte[] bytes, double? duration = null, object receipts = null, string nonce = null, string request = null,
        object huntReceipts = null, object orderReceipts = null, object fishingReceipts = null)
    {
        var next = SaveCodec.Load(bytes);
        RequireDevelopmentSeed(next.Seed);
        int[] active = next.Camps.Where(c => c.Population > 0).Select(c => c.Player)
            .Union(next.Hunters.Where(h => h.Population > 0).Select(h => h.Player)).OrderBy(p => p).ToArray();
        string fresh = Handle();
        string reply = Reply(new
        {
            ok = true, frame = fresh, players = active, turn = next.Turn, days = next.Days,
            turnDays = next.Config.TurnDays, daysPerYear = next.Config.DaysPerYear, duration, receipts, huntReceipts, orderReceipts, fishingReceipts
        });
        previousFrame = request == null ? null : frame;
        lastNonce = nonce;
        lastRequest = request;
        lastReply = reply;
        frame = fresh;
        readView = next;
        current = bytes;
        players = active;
        index = null;
        return reply;
    }
}
