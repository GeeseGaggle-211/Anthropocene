using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Anthropocene.Simulation;

// One world per process. Run twice on the same endpoint and compare fingerprints.
// This verifies saved-state replay, not an unavailable pre-save live continuation.
if (args.Length < 2 || args.Length > 3 || args.Length == 3 && args[2] != "--settlement-audit")
    throw new ArgumentException("Usage: NativeSaveReplay <save> <result.json> [--settlement-audit]");
string HashFile(string path)
{
    using var file = File.OpenRead(path);
    return Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant();
}
var timer = Stopwatch.StartNew();
string inputSha256 = HashFile(args[0]);
var world = SaveCodec.Load(File.ReadAllBytes(args[0]));
GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
Console.WriteLine($"Loaded turn={world.Turn} camps={world.Camps.Count} history={world.History.Count}");
object settlementAudit = args.Length == 3 ? SettlementAudit.Measure(world) : null;
int initialTurn = world.Turn, historyCount = world.History.Count;
double initialDays = world.Days;
long population = world.Camps.Sum(c => (long)c.Population) + world.Hunters.Sum(h => (long)h.Population);
int[] survivingSocieties = world.Camps.Where(c => c.Population > 0).Select(c => c.SocietyId)
    .Concat(world.Hunters.Where(h => h.Population > 0).Select(h => h.SocietyId)).Distinct().OrderBy(x => x).ToArray();
TurnResolver.Invariants(world);
string initialFingerprint = SaveCodec.Fingerprint(world);
var ai = AiPlanning.Decide(world);
var prepared = TurnPlanner.Prepare(world, ai.Orders, ai.Traces);
if (prepared.Rejections.Count != 0) throw new Exception("Native replay rejected orders");
if (initialFingerprint != SaveCodec.Fingerprint(world)) throw new Exception("Replay Prepare changed state");
Console.WriteLine("Prepare purity passed; resolving one native turn");
new TurnResolver().Resolve(world, prepared);
TurnResolver.Invariants(world);
string nextFingerprint = SaveCodec.Fingerprint(world);
File.WriteAllText(args[1], JsonSerializer.Serialize(new {
    inputSha256, initialFingerprint, nextFingerprint, initialTurn, initialDays, historyCount, population,
    survivingSocieties, settlementAudit, nextTurn = world.Turn, nextDays = world.Days, preparePure = true, invariants = true,
    rejectedOrders = 0, seconds = timer.Elapsed.TotalSeconds,
    peakWorkingSetBytes = Process.GetCurrentProcess().PeakWorkingSet64,
    simulationAssemblySha256 = HashFile(typeof(WorldState).Assembly.Location)
}, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine("PASS saved endpoint replay: " + args[1]);
