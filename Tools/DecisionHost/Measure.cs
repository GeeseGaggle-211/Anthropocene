using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;

// Exercise sparse projection and JSON size separately from generation,
// policy execution, stepping, checkpoints, pipes and learner inference.
internal static class Measure
{
    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };

    internal static int Run()
    {
        Sweep(Scenarios.Village(11), false);
        foreach (int side in new[] { 8, 16, 32 })
            Sweep(Scenarios.Village(11, side), true);
        return 0;
    }

    private static void Sweep(WorldState w, bool report)
    {
        int[] owners = w.Camps.Select(c => c.Player).Distinct().OrderBy(p => p).ToArray();
        GC.Collect();
        long start = GC.GetTotalAllocatedBytes(true);
        var timer = Stopwatch.StartNew();
        var index = new PlanningIndex(w);
        long bytes = 0, entities = 0, edges = 0, candidates = 0;
        var encode = new Stopwatch();
        foreach (int player in owners)
        {
            var view = ElderObservation.Build(w, player, index);
            entities += view.Entities.Length;
            edges += view.Edges.Length;
            candidates += view.Candidates.Length;
            encode.Start();
            bytes += JsonSerializer.SerializeToUtf8Bytes(view, Json).LongLength;
            encode.Stop();
        }
        timer.Stop();
        long allocated = GC.GetTotalAllocatedBytes(true) - start;
        if (report) Console.WriteLine(JsonSerializer.Serialize(new {
            camps = w.Camps.Count, owners = owners.Length, tiles = w.Tiles.Length, entities, edges,
            candidates, bytes, allocated, projectionMs = (timer.Elapsed - encode.Elapsed).TotalMilliseconds,
            encodeMs = encode.Elapsed.TotalMilliseconds, processPeakBytes = Process.GetCurrentProcess().PeakWorkingSet64
        }));
    }
}
