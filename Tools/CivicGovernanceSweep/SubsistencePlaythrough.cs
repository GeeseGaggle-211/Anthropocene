using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Anthropocene.Simulation;

// Native AI -> validated Prepare -> Resolve continuations. No stock, population,
// equipment, workforce or new-technology grants. Policy arms submit normal orders.
internal static class SubsistencePlaythrough
{
    private static readonly JsonSerializerOptions J = new JsonSerializerOptions { IncludeFields = true };
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static void Add(Dictionary<string, double> values, string key, double value)
        => values[key] = values.TryGetValue(key, out double prior) ? prior + value : value;
    private static PreparedTurn Prepare(WorldState w, string arm)
    {
        var ai = AiPlanning.Decide(w);
        var orders = ai.Orders.ToDictionary(p => p.Key, p => p.Value.ToList());
        if (arm == "open" || arm == "closed" || arm == "reserved" || arm == "overuse" || arm == "closed-overuse")
            foreach (var c in w.Camps.Where(c => c.Population > 0 && (CultivationEconomy.Enabled(c) || CultivationEconomy.HusbandryEnabled(c) || FishingEconomy.FeatureEnabled(w, c))))
            {
                if (!orders.TryGetValue(c.Player, out var playerOrders)) orders[c.Player] = playerOrders = new List<Order>();
                var ordinary = playerOrders.FirstOrDefault(o => o.Entity == c.Id && !TurnPlanner.IsPolicyOrder(o.Kind));
                // The public contract permits one ordinary order per camp.
                // Let native relocation/dispatch finish; set access on its next
                // stationary economy decision instead of suppressing movement.
                if (ordinary != null && ordinary.Kind != OrderKind.NoOp && ordinary.Kind != OrderKind.Economy) continue;
                var intent = ordinary?.Economy?.Copy() ?? EconomicIntent.From(c);
                // Request fresh automated staffing, not yesterday's labor
                // reservations (which may exceed a shrunken resident cohort).
                intent.Assignments.Clear(); intent.Labor = null;
                intent.AutomationTurns = -1;
                intent.Subsistence = new SubsistencePolicy { FishHomePercent = arm == "open" ? 0 : (arm == "closed" || arm == "closed-overuse") ? 100 : 70,
                    PastureHomePercent = arm == "open" ? 0 : (arm == "closed" || arm == "closed-overuse") ? 100 : 70,
                    OveruseFish = arm == "overuse" || arm == "closed-overuse", OverusePasture = arm == "overuse" || arm == "closed-overuse" };
                playerOrders.RemoveAll(o => o.Entity == c.Id && !TurnPlanner.IsPolicyOrder(o.Kind));
                playerOrders.Add(new Order(OrderKind.Economy, c.Id) { Economy = intent });
            }
        var prepared = TurnPlanner.Prepare(w, orders, ai.Traces);
        if (prepared.Rejections.Count > 0) throw new InvalidOperationException(string.Join("; ", prepared.Rejections));
        return prepared;
    }
    private static object Census(WorldState w, double start, HashSet<int> original)
    {
        var index = new PlanningIndex(w);
        var claims = w.SubsistenceClaims ?? new List<SubsistenceClaim>();
        var sites = claims.Select(c => c.Tile).Distinct().ToDictionary(id => id, id => LazyEcology.ProjectEcology(w, id, w.Days));
        return new {
            years = (w.Days-start)/w.Config.DaysPerYear,
            population = w.Camps.Sum(c => (long)c.Population) + w.Hunters.Sum(h => (long)h.Population),
            villages = w.Camps.Count(c => c.IsVillage && c.Population > 0),
            aquaticStock = w.Tiles.Where(t => t.Aquatic).Sum(t => LazyEcology.ProjectEcology(w, t.Id, w.Days).Food),
            landBiomass = w.Tiles.Where(t => t.TraversableLand).Sum(t => LazyEcology.ProjectEcology(w, t.Id, w.Days).PotentialFood),
            claimedFish = claims.Where(c => c.Resource == SubsistenceResource.Fish).Sum(c => sites[c.Tile].Food),
            claimedPasture = claims.Where(c => c.Resource == SubsistenceResource.Pasture).Sum(c => sites[c.Tile].PotentialFood),
            mobileCamps = w.Camps.Count(c => !c.IsVillage && c.Population > 0),
            closeCampPairs = w.Camps.Where(c => c.Population > 0).Sum(c => w.Camps.Count(d => d.Population > 0 && d.Id > c.Id && w.Map.Distance(c.Tile,d.Tile) < w.Config.MinimumCampSpacing)),
            closeVillagePairs = w.Camps.Where(c => c.IsVillage && c.Population > 0).Sum(c => w.Camps.Count(d => d.IsVillage && d.Population > 0 && d.Id > c.Id && w.Map.Distance(c.Tile,d.Tile) < w.Config.MinimumCampSpacing)),
            grievances = w.Camps.Sum(c => c.SubsistenceGrievances?.Sum(g => g.Amount) ?? 0),
            camps = w.Camps.Where(c => c.Population > 0).OrderBy(c => c.Id).Select(c => {
                var herd = index.CampHerds(c.Id);
                var policy = SubsistenceClaims.Policy(c);
                var access = FishingEconomy.FeatureEnabled(w,c) ? FishingEconomy.BuildAccess(w,c,c.Tile,c.Population,w.Days,w.Config.TurnDays) : null;
                return new { c.Id, c.Tile, c.Population, c.IsVillage, original = original.Contains(c.Id), c.SocietyId,
                    agriculture = CultivationEconomy.Enabled(c), watercraft = c.People.Technologies[(int)Technology.Watercraft],
                    fisher = CultivationEconomy.Workers(c,WorkforceRoles.Fisher), herder = CultivationEconomy.Workers(c,WorkforceRoles.Herder),
                    weaver = CultivationEconomy.Workers(c,WorkforceRoles.Weaver), c.Inventory.FishingTools,
                    animals = herd.Sum(h=>h.Animals), eligibleDairyAnimals = herd.Where(h=>SubsistenceTechnology.DairySpecies(h.Species)).Sum(h=>h.Animals),
                    netmaking = c.People.HasTech(SubsistenceTechnology.Netmaking), dairying = c.People.HasTech(SubsistenceTechnology.Dairying),
                    netExperience = c.People.CraftExperience.TryGetValue(SubsistenceTechnology.Netmaking,out double nx) ? nx : 0,
                    dairyExperience = c.People.CraftExperience.TryGetValue(SubsistenceTechnology.Dairying,out double dx) ? dx : 0,
                    c.FoodNeedsMetRatio, food = c.Food, c.CivicStratification, c.CivicComplexity,
                    policy.FishHomePercent, policy.PastureHomePercent, policy.Automatic,
                    claims = claims.Count(x=>x.Camp==c.Id),
                    knownGrounds = access?.Grounds.Length ?? 0,
                    fishAtSites = (c.LastSelectedFishingGrounds ?? new List<int>()).Sum(id=>LazyEcology.ProjectEcology(w,id,w.Days).Food)
                };
            }).ToArray()
        };
    }
    public static void Run(string[] args)
    {
        string Arg(string name,string fallback) => args.FirstOrDefault(a=>a.StartsWith(name+"="))?.Substring(name.Length+1) ?? fallback;
        string output=Arg("--output","TestResults/SubsistenceNative"); Directory.CreateDirectory(output);
        string baseline=Arg("--baseline","TestResults/SubsistenceNative/checkpoints"); Directory.CreateDirectory(baseline);
        int[] seeds=Arg("--seeds","11,23,47,101,1729").Split(',').Select(int.Parse).ToArray();
        string startFile=Arg("--start",null);
        if(startFile!=null && seeds.Length!=1) throw new ArgumentException("A saved encounter requires exactly one seed");
        bool policyTechniques=args.Contains("--policy-techniques");
        string revision=Arg("--revision","original");
        if(!new[]{"original","spacing","detection","nets","revised"}.Contains(revision)) throw new ArgumentException("Unknown revision");
        string[] arms=Arg("--arms","prior,fishing,claims,net,dairy,full").Split(',');
        ResolutionMetrics.CaptureCraftWorkDiagnostics = args.Contains("--craft-diagnostics");
        double years=double.Parse(Arg("--years","2000"),System.Globalization.CultureInfo.InvariantCulture);
        if(arms.Any(a=>!new[]{"prior","fishing","claims","net","dairy","full","open","closed","reserved","overuse","closed-overuse"}.Contains(a))) throw new ArgumentException("Unknown arm");
        string manifest=Path.Combine(output,"manifest.json");
        if(File.Exists(manifest)) throw new IOException("Use a fresh output directory");
        File.WriteAllText(manifest,JsonSerializer.Serialize(new { seeds,arms,years,revision,startFile,policyTechniques,createdUtc=DateTime.UtcNow,binarySha256=Hash(File.ReadAllBytes(typeof(SubsistencePlaythrough).Assembly.Location)),
            method=(startFile!=null ? "Native saved-encounter continuation; no grants. " : "")+"Recreated 96x48 four-founder organic opening plus 600 years, with historical Plough/Irrigation grant at checkpoint. Annual food plus full PR53 civics enabled for all continuations. No new technology/workforce/stock grants. prior keeps resident fishing off; all other arms enable its two prerequisites. Policy arms submit ordinary economic orders each turn."},J));
        foreach(int seed in seeds)
        {
            byte[] checkpoint=startFile==null ? Program.Checkpoint(seed,600,baseline,96,48,4) : File.ReadAllBytes(startFile);
            foreach(string arm in arms)
            {
                var w=SaveCodec.Load(checkpoint);
                if(startFile!=null && w.Seed!=seed) throw new ArgumentException("Saved encounter seed does not match");
                var profile=JsonSerializer.Deserialize<SimulationConfig>(File.ReadAllText("Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json"),J);
                w.Config.Civic=profile.Civic; w.Config.Civic.StratificationFeedbackStrength=.2; w.Config.Civic.CooperativeInstitutionsEnabled=true;
                w.Config.AnnualLandFoodEnabled=true;
                w.Config.NeolithicFishingEnabled=w.Config.CorrectedAquaticSeasonalPressureEnabled=arm!="prior";
                w.Config.Subsistence=arm=="prior"||arm=="fishing" ? null : new SubsistenceSettings {
                    RelaxMobileCampSpacing=revision=="spacing"||revision=="revised",
                    IdentifyVisibleFishingCrews=revision=="detection"||revision=="revised",
                    EfficientNetCrafting=revision=="nets"||revision=="revised",
                    ClaimsEnabled=true,NetmakingEnabled=policyTechniques||arm=="net"||arm=="full",DairyingEnabled=policyTechniques||arm=="dairy"||arm=="full" };
                w.Config.Validate();
                double start=w.Days,next=0; int turns=0; var timer=Stopwatch.StartNew();
                var totals=new Dictionary<string,double>(); var first=new Dictionary<string,double>();
                var original=w.Camps.Select(c=>c.Id).ToHashSet();
                using var census=new StreamWriter(Path.Combine(output,$"seed-{seed}-{arm}-census.jsonl"));
                using var receipts=new StreamWriter(Path.Combine(output,$"seed-{seed}-{arm}-turns.jsonl"));
                while((w.Days-start)/w.Config.DaysPerYear<years)
                {
                    var prepared=Prepare(w,arm);
                    if((w.Days-start)/w.Config.DaysPerYear>=next)
                    { census.WriteLine(JsonSerializer.Serialize(Census(w,start,original),J)); census.Flush(); next+=100; }
                    var economic=prepared.Orders.Where(o=>o.Kind==OrderKind.Economy).GroupBy(o=>o.Entity).ToDictionary(g=>g.Key,g=>g.Last().Economy);
                    double herderYears=w.Camps.Sum(c=>(economic.TryGetValue(c.Id,out var e)?e.Assignments:c.Workforce.Assignments).Where(a=>a.Role==WorkforceRoles.Herder).Sum(a=>a.Population))*prepared.Horizon.Years;
                    var grounds=prepared.FishingPlans.Values.SelectMany(p=>p.Grounds).ToArray();
                    var openingNet=w.Camps.Where(c=>c.People.HasTech(SubsistenceTechnology.Netmaking)).Select(c=>c.Id).ToHashSet();
                    var openingDairy=w.Camps.Where(c=>c.People.HasTech(SubsistenceTechnology.Dairying)).Select(c=>c.Id).ToHashSet();
                    double fishers=grounds.Sum(g=>g.AssignedFisherYears),covered=grounds.Sum(g=>g.ToolCoveredHarvestWorkerYears);
                    var r=new TurnResolver().Resolve(w,prepared); turns++;
                    if(w.Config.Subsistence?.RelaxMobileCampSpacing == true)
                    {
                        var villageTiles = w.Camps.Where(c=>c.IsVillage && c.Population>0).Select(c=>c.Tile).ToHashSet();
                        if(w.Camps.Select(c=>c.Tile).Distinct().Count()!=w.Camps.Count || villageTiles.Any(t=>w.Map.Radius(t,w.Config.MinimumCampSpacing-1).Any(n=>n!=t && villageTiles.Contains(n))))
                            throw new Exception("Camp occupancy or village spacing violated");
                    }
                    var flows=r.SubsistenceReceipts ?? new List<SubsistenceReceipt>();
                    var stats=new Dictionary<string,double> {
                        ["residentFish"]=r.Transfers.Where(t=>t.Kind=="FisheryHarvest").Sum(t=>t.Food),
                        ["allAquaticFood"]=r.Transfers.Where(t=>w.Tiles[t.Tile].Aquatic).Sum(t=>t.Food),
                        ["forage"]=r.Transfers.Where(t=>t.Kind=="Herd").Sum(t=>t.PotentialFood),
                        ["managedForage"]=r.Transfers.Where(t=>t.Kind=="Herd"&&r.ManagedHerds.Any(h=>h.Herd==t.Entity)).Sum(t=>t.PotentialFood),
                        ["animalFood"]=r.ManagedHerds.Sum(h=>h.AcceptedFood),["dairyFood"]=r.ManagedHerds.Sum(h=>h.DairyFood),
                        ["milkingYears"]=r.ManagedHerds.Sum(h=>h.MilkingWorkerYears),["herderYears"]=herderYears,
                        ["fisherYears"]=fishers,["coveredFisherYears"]=covered,
                        ["fishingToolsUsed"]=covered/w.Config.Neolithic.FishingToolFisherYearsPerUnit,
                        ["gearMade"]=r.Production.Where(p=>p.Good==CraftGood.FishingTools).Sum(p=>p.Output),
                        ["gearFiber"]=r.Production.Where(p=>p.Good==CraftGood.FishingTools).Sum(p=>p.PlantFood),
                        ["gearCraftYears"]=r.Production.Where(p=>p.Good==CraftGood.FishingTools).Sum(p=>p.WorkerIntervals)*w.Config.BaseDays/w.Config.DaysPerYear,
                        ["slaughter"]=r.ManagedHerds.Sum(h=>h.Slaughtered),["slaughterFood"]=r.ManagedHerds.Sum(h=>h.SlaughterFood),
                        ["herdStarvationDeaths"]=r.ManagedHerds.Sum(h=>h.StarvationDeaths),
                        ["visitorFish"]=flows.Where(x=>x.Claimant>=0&&x.Visitor!=x.Claimant&&x.Resource==SubsistenceResource.Fish).Sum(x=>x.Realized),
                        ["visitorForage"]=flows.Where(x=>x.Claimant>=0&&x.Visitor!=x.Claimant&&x.Resource==SubsistenceResource.Pasture).Sum(x=>x.Realized),
                        ["visitorFishRequested"]=flows.Where(x=>x.Claimant>=0&&x.Visitor!=x.Claimant&&x.Resource==SubsistenceResource.Fish).Sum(x=>x.Requested),
                        ["visitorForageRequested"]=flows.Where(x=>x.Claimant>=0&&x.Visitor!=x.Claimant&&x.Resource==SubsistenceResource.Pasture).Sum(x=>x.Requested),
                        ["excess"]=flows.Sum(x=>x.Excess),["observedExcess"]=flows.Where(x=>x.Detected).Sum(x=>x.Excess),
                        ["personYears"]=r.Demographics.Sum(d=>d.PersonYears),["starvationDeaths"]=r.Demographics.Sum(d=>d.StarvationDeaths),
                        ["fissions"]=r.Fissions?.Count??0,["migrants"]=r.Migrations?.Sum(m=>m.Migrants)??0,
                        ["rejectedOrders"]=prepared.Rejections.Count
                    };
                    foreach(var pair in stats)Add(totals,pair.Key,pair.Value);
                    double elapsed=(w.Days-start)/w.Config.DaysPerYear;
                    foreach(string tech in new[]{SubsistenceTechnology.Netmaking,SubsistenceTechnology.Dairying})
                        if(!first.ContainsKey(tech)&&w.Societies.Any(s=>s.HasTech(tech)))first[tech]=elapsed;
                    receipts.WriteLine(JsonSerializer.Serialize(new {turn=w.Turn,years=elapsed,stats,
                        discoveries=w.Camps.Where(c=>(c.People.HasTech(SubsistenceTechnology.Netmaking)&&!openingNet.Contains(c.Id)) ||
                            (c.People.HasTech(SubsistenceTechnology.Dairying)&&!openingDairy.Contains(c.Id))).Select(c=>new {c.Id,c.SocietyId,
                                net=c.People.HasTech(SubsistenceTechnology.Netmaking)&&!openingNet.Contains(c.Id),
                                dairy=c.People.HasTech(SubsistenceTechnology.Dairying)&&!openingDairy.Contains(c.Id)}),
                        craftLimits=r.ProductionLimits.Where(p=>p.Good==CraftGood.FishingTools).Select(p=>new {p.Camp,p.Role,p.Requested,p.LaborToolLimit,p.MaterialLimit,p.FoodLimit,p.DependencyLimit,p.StorageLimit,p.OpeningStone,p.OpeningWood,p.OpeningPlantFood}),
                        managed=r.ManagedHerds,flows,gear=r.Production.Where(p=>p.Good==CraftGood.FishingTools),
                        fish=prepared.FishingPlans.Values.Select(p=>new {p.CampId,p.FisherCount,net=openingNet.Contains(p.CampId),
                            realized=r.Transfers.Where(t=>t.Entity==p.CampId&&t.Kind=="FisheryHarvest").Sum(t=>t.Food),
                            work=p.Grounds.Sum(g=>g.AssignedFisherYears),covered=p.Grounds.Sum(g=>g.ToolCoveredHarvestWorkerYears)})},J));
                    if(turns%100==0){receipts.Flush();Console.WriteLine($"seed={seed} arm={arm} years={elapsed:F0} pop={w.Camps.Sum(c=>c.Population)} fish={totals["residentFish"]:F0} dairy={totals["dairyFood"]:F0}");}
                }
                string before=SaveCodec.Fingerprint(w);var endpoint=Census(w,start,original);Prepare(w,arm);
                if(before!=SaveCodec.Fingerprint(w))throw new Exception("Census/Prepare changed authoritative state");
                TurnResolver.Invariants(w);census.WriteLine(JsonSerializer.Serialize(endpoint,J));census.Flush();receipts.Flush();
                byte[] final=SaveCodec.Save(w);File.WriteAllBytes(Path.Combine(output,$"seed-{seed}-{arm}-final.anthro"),final);
                var loaded=SaveCodec.Load(final);new TurnResolver().Resolve(w,Prepare(w,arm));new TurnResolver().Resolve(loaded,Prepare(loaded,arm));
                if(SaveCodec.Fingerprint(w)!=SaveCodec.Fingerprint(loaded))throw new Exception("Save continuation diverged");
                File.WriteAllText(Path.Combine(output,$"seed-{seed}-{arm}-result.json"),JsonSerializer.Serialize(new {seed,arm,revision,turns,checkpointSha256=Hash(checkpoint),finalSha256=Hash(final),first,totals,endpoint,censusPure=true,saveContinuation=true,seconds=timer.Elapsed.TotalSeconds},J));
                Console.WriteLine($"PASS seed={seed} arm={arm} turns={turns} seconds={timer.Elapsed.TotalSeconds:F1}");
            }
        }
    }
}
