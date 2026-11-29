using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Anthropocene.Simulation;

internal static class SettlementAudit
{
    // Reverse committed events from the saved endpoint. This avoids treating
    // requested/cancelled Move orders as actual travel and needs no inferred
    // initial positions or extra simulation.
    internal static object Measure(WorldState w)
    {
        var positions = w.Camps.ToDictionary(c => c.Id, c => c.Tile);
        var births = new Dictionary<int, FissionReport>();
        var distances = new Dictionary<int, int>();
        var moves = new List<(int camp, int turn, int from, int to)>();
        var pattern = new Regex(@"^Camp (\d+) moved from (\d+) to (\d+)\.$", RegexOptions.CultureInvariant);
        foreach (var record in w.History.AsEnumerable().Reverse())
        {
            foreach (var f in (record.Fissions ?? new List<FissionReport>()).AsEnumerable().Reverse())
            {
                if (!positions.TryGetValue(f.DaughterCamp, out int birthTile) || birthTile != f.Tile)
                    throw new Exception("Daughter position does not match committed fission");
                distances[f.DaughterCamp] = w.Map.Distance(positions[f.ParentCamp], f.Tile);
                births[f.DaughterCamp] = f;
                positions.Remove(f.DaughterCamp);
            }
            foreach (var ev in record.Events.AsEnumerable().Reverse())
            {
                var match = pattern.Match(ev); if (!match.Success) continue;
                int id = int.Parse(match.Groups[1].Value), from = int.Parse(match.Groups[2].Value), to = int.Parse(match.Groups[3].Value);
                if (positions[id] != to) throw new Exception("Committed movement chain does not match endpoint");
                moves.Add((id, record.Turn, from, to)); positions[id] = from;
            }
        }
        var byCamp = w.Camps.ToDictionary(c => c.Id);
        var villageTiles = w.Camps.Where(c => c.Population > 0 && c.IsVillage).Select(c => c.Tile).ToHashSet();
        var reversals = new Dictionary<int, int>();
        foreach (var group in moves.GroupBy(m => m.camp))
        {
            var chronological = group.OrderBy(m => m.turn).ToArray(); int count = 0;
            for (int i = 1; i < chronological.Length; i++)
                if (chronological[i].turn == chronological[i - 1].turn + 1 && chronological[i].to == chronological[i - 1].from)
                    count++;
            reversals[group.Key] = count;
        }
        return new {
            reconstructedFounders = positions.Count, movementChainVerified = true,
            committedMoves = moves.Count, immediateReturns = reversals.Values.Sum(),
            foundingDistances = distances.Values.GroupBy(d => d).OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.Count()),
            twoStepChoices = w.History.Sum(r => r.Decisions.Sum(d => d.Candidates.Count(c => c.Selected && c.Plan.StartsWith("Move:") && c.Components.Contains(" + Steps=2 +")))),
            camps = w.Camps.Where(c => c.Population > 0).OrderBy(c => c.Id).Select(c => {
                births.TryGetValue(c.Id, out var f);
                var land = w.Map.Radius(c.Tile, 1).Where(t => w.Tiles[t].TraversableLand).ToArray();
                double intensity = land.Length == 0 ? 0 : land.Sum(t => w.Tiles[t].CultivationOperator == c.Id
                    ? CultivationEconomy.Intensity(w.Config, w.Tiles[t].CultivationCapital) : 0) / land.Length;
                return new { c.Id, c.Tile, c.Population, c.IsVillage, c.Moves, c.StationaryTurns,
                    c.FoodNeedsMetRatio, parent = f?.ParentCamp, birthTurn = f?.Turn,
                    birthDistance = f == null ? -1 : distances[c.Id],
                    distanceFromBirth = f == null ? -1 : w.Map.Distance(c.Tile, f.Tile),
                    parentDistance = f == null ? -1 : w.Map.Distance(c.Tile, byCamp[f.ParentCamp].Tile),
                    withinVillageExclusion = w.Map.Radius(c.Tile, w.Config.MinimumCampSpacing - 1).Any(villageTiles.Contains),
                    intensity, immediateReturns = reversals.GetValueOrDefault(c.Id) };
            }).ToArray()
        };
    }
}
