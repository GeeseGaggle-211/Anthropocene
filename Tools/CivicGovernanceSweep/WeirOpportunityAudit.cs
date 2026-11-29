using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Anthropocene.Simulation;

// Read-only developer census, deliberately not a player/AI observation.
internal static class WeirOpportunityAudit
{
    internal static void Run(string[] args)
    {
        string Arg(string name)=>args.Single(a=>a.StartsWith(name+"=",StringComparison.Ordinal)).Substring(name.Length+1);
        using var stream=File.OpenRead(Arg("--input"));var w=SaveCodec.Load(stream);
        var lakes=w.Tiles.Where(t=>t.Terrain==Terrain.Lake).Select(t=>t.Id).ToArray();
        var eligible=lakes.Where(t=>WeirEconomy.Suitable(w,t)).ToHashSet();
        var historic=w.History.SelectMany(r=>r.Transfers).Where(t=>t.Kind=="FisheryHarvest"&&eligible.Contains(t.Tile)&&t.Food>0).ToArray();
        var camps=w.Camps.Where(c=>c.Population>0).OrderBy(c=>c.Id).Select(c=>{
            var nearby=w.Map.Radius(c.Tile,3).Where(eligible.Contains).OrderBy(t=>t).ToArray();
            var access=FishingEconomy.FeatureEnabled(w,c)?FishingEconomy.BuildAccess(w,c,c.Tile,c.Population,w.Days,w.Config.TurnDays):null;
            return new {c.Id,c.Tile,c.Population,c.IsVillage,nearbyEligibleLakes=nearby,
                fishingEnabled=FishingEconomy.FeatureEnabled(w,c),
                knownEligibleGrounds=access?.Candidates.Where(g=>eligible.Contains(g.TileId)).Select(g=>g.TileId).ToArray()??Array.Empty<int>(),
                selectedEligibleGrounds=access?.Grounds.Where(g=>eligible.Contains(g.TileId)).Select(g=>g.TileId).ToArray()??Array.Empty<int>(),
                fishers=CultivationEconomy.Workers(c,WorkforceRoles.Fisher),
                weirKnowledge=c.People.HasTech(WeirEconomy.Technology),
                weirExperience=c.People.CraftExperience.TryGetValue(WeirEconomy.Technology,out double xp)?xp:0};
        }).ToArray();
        File.WriteAllText(Arg("--output"),JsonSerializer.Serialize(new {w.Seed,w.Turn,years=w.Days/w.Config.DaysPerYear,
            lakeTiles=lakes.Length,riverConnectedLakeTiles=eligible.Count,
            historicEligibleResidentFishingReceipts=historic.Length,historicEligibleResidentFish=historic.Sum(t=>t.Food),
            campsNearEligibleLake=camps.Count(c=>c.nearbyEligibleLakes.Length>0),
            fishingCampsNearEligibleLake=camps.Count(c=>c.fishingEnabled&&c.nearbyEligibleLakes.Length>0),
            campsWithKnownEligibleGround=camps.Count(c=>c.knownEligibleGrounds.Length>0),
            camps=camps.Where(c=>c.nearbyEligibleLakes.Length>0||c.weirExperience>0||c.weirKnowledge).ToArray()},
            new JsonSerializerOptions{IncludeFields=true,WriteIndented=true})+"\n");
    }
}
