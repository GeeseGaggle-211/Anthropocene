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
    internal static PreparedTurn Prepare(WorldState w, string arm, PhaseExecution execution = null)
    {
        var ai = AiPlanning.Decide(w, execution);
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
        var prepared = TurnPlanner.Prepare(w, orders, ai.Traces, execution);
        if (prepared.Rejections.Count > 0) throw new InvalidOperationException(string.Join("; ", prepared.Rejections));
        return prepared;
    }
    private static int CountDistantMaterialKnowledge(WorldState w)
    {
        if (w.MaterialKnowledge == null || w.MaterialKnowledge.Count == 0) return 0;
        var campTilesBySoc = w.Camps.Where(c => c.Population > 0)
            .GroupBy(c => c.SocietyId).ToDictionary(g => g.Key, g => g.Select(c => c.Tile).ToArray());
        int count = 0;
        for (int i = 0; i < w.MaterialKnowledge.Count; i++)
        {
            var k = w.MaterialKnowledge[i];
            if (k == null) continue;
            if (!campTilesBySoc.TryGetValue(k.Society, out var tiles) || tiles.All(t => w.Map.Distance(t, k.Tile) >= 2))
                count++;
        }
        return count;
    }
    private static int CountSocietiesWithDistantKnowledge(WorldState w)
    {
        if (w.MaterialKnowledge == null || w.MaterialKnowledge.Count == 0) return 0;
        var campTilesBySoc = w.Camps.Where(c => c.Population > 0)
            .GroupBy(c => c.SocietyId).ToDictionary(g => g.Key, g => g.Select(c => c.Tile).ToArray());
        var societies = new HashSet<int>();
        for (int i = 0; i < w.MaterialKnowledge.Count; i++)
        {
            var k = w.MaterialKnowledge[i];
            if (k == null) continue;
            if (!campTilesBySoc.TryGetValue(k.Society, out var tiles) || tiles.All(t => w.Map.Distance(t, k.Tile) >= 2))
                societies.Add(k.Society);
        }
        return societies.Count;
    }
    private static object Census(WorldState w, double start, HashSet<int> original)
    {
        var index = new PlanningIndex(w);
        var weirs=(w.Weirs?.Values ?? Enumerable.Empty<WeirSite>()).GroupBy(s=>s.Camp).ToDictionary(g=>g.Key,g=>g.ToArray());
        var claims = w.SubsistenceClaims ?? new List<SubsistenceClaim>();
        var sites = claims.Select(c => c.Tile).Distinct().ToDictionary(id => id, id => LazyEcology.ProjectEcology(w, id, w.Days));
        return new {
            years = (w.Days-start)/w.Config.DaysPerYear,
            population = w.Camps.Sum(c => (long)c.Population) + w.Hunters.Sum(h => (long)h.Population),
            villages = w.Camps.Count(c => c.IsVillage && c.Population > 0),
            activeScouts = w.Hunters.Count(h => h.Population > 0 && h.ScoutObjective != ScoutObjective.None),
            materialKnowledgeEntries = w.MaterialKnowledge?.Count ?? 0,
            distantMaterialKnowledgeEntries = CountDistantMaterialKnowledge(w),
            surveyMemoryEntries = w.Societies.Sum(s => s.SurveyMemory?.Count ?? 0),
            maxSurveyMemoryPerSociety = w.Societies.Count == 0 ? 0 : w.Societies.Max(s => s.SurveyMemory?.Count ?? 0),
            societiesWithSurveyMemory = w.Societies.Count(s => (s.SurveyMemory?.Count ?? 0) > 0),
            societiesWithDistantMaterialKnowledge = CountSocietiesWithDistantKnowledge(w),
            eligibleWeirGrounds=w.FisherySites.Count(s=>WeirEconomy.Suitable(w,s.TileId)),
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
                    pastureAgreements=index.PastureAgreements(c.Id).Where(a=>a.Visitor==c.Id).Select(a=>new{a.Id,a.Host,a.Tile,a.EndDays,a.ForageAllowance,a.UsedForage,a.PaidFood}).ToArray(),
                    weirKnowledge=c.People.HasTech(WeirEconomy.Technology),
                    weirs=weirs.TryGetValue(c.Id,out var ownedWeirs)?ownedWeirs.Select(s=>new {tile=s.Tile,capacity=WeirEconomy.Capacity(w,c,s.Tile,w.Days)}).ToArray():Array.Empty<object>(),
                    kilnCapacity = KilnEconomy.Capacity(w,c,w.Days), kilnFiring = c.People.HasTech(NeolithicTech.KilnFiring), pots = c.Inventory.Pots,
                    netmaking = c.People.HasTech(SubsistenceTechnology.Netmaking), dairying = c.People.HasTech(SubsistenceTechnology.Dairying),
                    netExperience = c.People.CraftExperience.TryGetValue(SubsistenceTechnology.Netmaking,out double nx) ? nx : 0,
                    dairyExperience = c.People.CraftExperience.TryGetValue(SubsistenceTechnology.Dairying,out double dx) ? dx : 0,
                    c.FoodNeedsMetRatio, food = c.Food, c.CivicStratification, c.CivicComplexity,
                    sailing = c.People.HasTech(NeolithicTech.Sailing),
                    preservation = FoodPreservation.Learned(w,c), potteryCoverage = FoodPreservation.PotteryCoverage(w,c), c.Inventory.Pots,
                    preservationExperience = c.People.CraftExperience.TryGetValue(NeolithicTech.FoodPreservation, out double px) ? px : 0,
                    sailingExperience = c.People.CraftExperience.TryGetValue(NeolithicTech.Sailing, out double sx) ? sx : 0,
                    cultivatedTiles = w.Map.Radius(c.Tile, 1).Count(t => w.Tiles[t].CultivationOperator == c.Id && w.Tiles[t].CultivationCapital > 1e-9),
                    policy.FishHomePercent, policy.PastureHomePercent, policy.Automatic,
                    claims = claims.Count(x=>x.Camp==c.Id),
                    knownGrounds = access?.Grounds.Length ?? 0,
                    fishAtSites = (c.LastSelectedFishingGrounds ?? new List<int>()).Sum(id=>LazyEcology.ProjectEcology(w,id,w.Days).Food)
                };
            }).ToArray()
        };
    }
    private static byte[] NativeStart(int seed, int tribes, string directory, WorldShape shape)
    {
        string path=Path.Combine(directory,$"native-standard-{shape.ToString().ToLowerInvariant()}-{tribes}-seed-{seed}.anthro");
        if(File.Exists(path)) return File.ReadAllBytes(path);
        var config=JsonSerializer.Deserialize<SimulationConfig>(File.ReadAllText("Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json"),J);
        config.Width=1024;config.Height=512;config.Players=tribes;config.Shape=shape;config.StartSeparation=12;
        config.NeolithicSailingEnabled=false;
        config.Subsistence.GrowthAwareCampMobility=config.Subsistence.RelaxMobileCampSpacing=config.Subsistence.IdentifyVisibleFishingCrews=config.Subsistence.EfficientNetCrafting=false;
        config.Kilns=null;config.Weirs=null;config.Pastures=null;config.Livestock=null;config.Expeditions=null;config.SharedRelocationFoodEnabled=false;
        config.Validate();
        Console.WriteLine($"Generating Standard {shape} seed={seed} founders={tribes}");
        var timer=Stopwatch.StartNew();var w=new WorldGenerator().Generate(seed,config);
        if(w.Camps.Count!=tribes || w.Camps.Select(c=>c.SocietyId).Distinct().Count()!=tribes || w.History.Count!=0)
            throw new Exception("Native start does not contain the requested independent founding tribes");
        var bytes=SaveCodec.Save(w);File.WriteAllBytes(path,bytes);
        Console.WriteLine($"Generated seed={seed} camps={w.Camps.Count} population={w.Camps.Sum(c=>c.Population)} seconds={timer.Elapsed.TotalSeconds:F1} bytes={bytes.Length}");
        return bytes;
    }
    public static void Run(string[] args)
    {
        string Arg(string name,string fallback) => args.FirstOrDefault(a=>a.StartsWith(name+"="))?.Substring(name.Length+1) ?? fallback;
        string output=Arg("--output","TestResults/SubsistenceNative"); Directory.CreateDirectory(output);
        string baseline=Arg("--baseline","TestResults/SubsistenceNative/checkpoints"); Directory.CreateDirectory(baseline);
        int[] seeds=Arg("--seeds","11,23,47,101,1729").Split(',').Select(int.Parse).ToArray();
        int freshTribes=int.Parse(Arg("--fresh-tribes","0"));
        if (!Enum.TryParse(Arg("--shape", "Continents"), true, out WorldShape shape) || !Enum.IsDefined(typeof(WorldShape), shape))
            throw new ArgumentException("Unknown native world shape");
        if (args.Any(a => a.StartsWith("--shape=")) && freshTribes == 0)
            throw new ArgumentException("--shape requires --fresh-tribes");
        int progressEvery=int.Parse(Arg("--progress-every","100"));
        string startFile=Arg("--start",null);
        if(freshTribes<0 || progressEvery<1 || freshTribes>0 && startFile!=null) throw new ArgumentException("Invalid native-start/progress options");
        if(startFile!=null && seeds.Length!=1) throw new ArgumentException("A saved encounter requires exactly one seed");
        bool policyTechniques=args.Contains("--policy-techniques");
        bool expeditions = Arg("--expeditions", "0") == "1" || args.Contains("--expeditions");
        string revision=Arg("--revision","original");
        if(!new[]{"original","spacing","detection","nets","revised"}.Contains(revision)) throw new ArgumentException("Unknown revision");
        string[] arms=Arg("--arms","prior,fishing,claims,net,dairy,full").Split(',');
        ResolutionMetrics.CaptureCraftWorkDiagnostics = args.Contains("--craft-diagnostics");
        double years=double.Parse(Arg("--years","2000"),System.Globalization.CultureInfo.InvariantCulture);
        if(arms.Any(a=>!new[]{"prior","fishing","claims","net","dairy","full","open","closed","reserved","overuse","closed-overuse"}.Contains(a))) throw new ArgumentException("Unknown arm");
        string manifest=Path.Combine(output,"manifest.json");
        if(File.Exists(manifest)) throw new IOException("Use a fresh output directory");
        File.WriteAllText(manifest,JsonSerializer.Serialize(new { seeds,arms,years,revision,startFile,freshTribes,shape=freshTribes>0 ? shape.ToString() : null,policyTechniques,kilns=Arg("--kilns","0"),weirs=Arg("--weirs","0"),sharedFood=Arg("--shared-food","0"),pastures=Arg("--pastures","0"),livestock=Arg("--livestock","0"),expeditions=expeditions?"1":"0",growthAwareMobility=args.Contains("--growth-aware-mobility"),sailing=args.Contains("--sailing"),preservation=args.Contains("--preservation"),createdUtc=DateTime.UtcNow,binarySha256=Hash(File.ReadAllBytes(typeof(SubsistencePlaythrough).Assembly.Location)),
            method=freshTribes>0 ? $"Native turn-one Standard 1024x512 {shape} with {freshTribes} independent tribes; identical generated save bytes per seed. Full AI/Prepare/Resolve, no technology, workforce or resource grants. Annual food and full PR53 civic cooperation/feedback enabled." : (startFile!=null ? "Native saved-encounter continuation; no grants. " : "")+"Recreated 96x48 four-founder organic opening plus 600 years, with historical Plough/Irrigation grant at checkpoint. Annual food plus full PR53 civics enabled for all continuations. No new technology/workforce/stock grants. prior keeps resident fishing off; all other arms enable its two prerequisites. Policy arms submit ordinary economic orders each turn."},J));
        foreach(int seed in seeds)
        {
            byte[] checkpoint=freshTribes>0 ? NativeStart(seed,freshTribes,baseline,shape) : startFile==null ? Program.Checkpoint(seed,600,baseline,96,48,4) : File.ReadAllBytes(startFile);
            foreach(string arm in arms)
            {
                var w=SaveCodec.Load(checkpoint);
                if(startFile!=null && w.Seed!=seed) throw new ArgumentException("Saved encounter seed does not match");
                var profile=JsonSerializer.Deserialize<SimulationConfig>(File.ReadAllText("Assets/_Anthropocene/Resources/CivicGovernanceOpeningConfig.json"),J);
                w.Config.Kilns=Arg("--kilns","0")=="1" ? profile.Kilns ?? new KilnSettings() : null;
                w.Config.Weirs=Arg("--weirs","0")=="1" ? profile.Weirs ?? new WeirSettings() : null;
                w.Config.SharedRelocationFoodEnabled=Arg("--shared-food","0")=="1";
                w.Config.Pastures=Arg("--pastures","0")=="1"?profile.Pastures??new PastureSettings():null;
                w.Config.Livestock=Arg("--livestock","0")=="1"?profile.Livestock??new LivestockSettings():null;
                w.Config.Expeditions = expeditions ? (profile.Expeditions ?? new ExpeditionSettings()) : null;
                w.Config.Civic=profile.Civic; w.Config.Civic.StratificationFeedbackStrength=.2; w.Config.Civic.CooperativeInstitutionsEnabled=true;
                w.Config.AnnualLandFoodEnabled=true;
                w.Config.NeolithicFishingEnabled=w.Config.CorrectedAquaticSeasonalPressureEnabled=arm!="prior";
                w.Config.NeolithicSailingEnabled=args.Contains("--sailing");
                w.Config.Preservation=args.Contains("--preservation") ? new FoodPreservationSettings() : null;
                w.Config.Subsistence=arm=="prior"||arm=="fishing" ? null : new SubsistenceSettings {
                    RelaxMobileCampSpacing=revision=="spacing"||revision=="revised",
                    IdentifyVisibleFishingCrews=revision=="detection"||revision=="revised",
                    EfficientNetCrafting=revision=="nets"||revision=="revised",
                    GrowthAwareCampMobility=args.Contains("--growth-aware-mobility"),
                    ClaimsEnabled=true,NetmakingEnabled=policyTechniques||arm=="net"||arm=="full",DairyingEnabled=policyTechniques||arm=="dairy"||arm=="full" };
                w.Config.Validate();
                if(freshTribes>0 && (w.Camps.Count!=freshTribes || w.History.Count!=0 || w.Config.Width!=1024 || w.Config.Height!=512 || w.Config.Shape!=shape || w.Seed!=seed))
                    throw new Exception("Cached native start does not match the requested world");
                int initialCamps=w.Camps.Count;var founders=w.Camps.Select(c=>c.SocietyId).ToHashSet();
                double prepareSeconds=0,resolveSeconds=0,censusSeconds=0;
                double start=w.Days,next=0; int turns=0; var timer=Stopwatch.StartNew();
                var totals=new Dictionary<string,double>(); var first=new Dictionary<string,double>();
                var original=w.Camps.Select(c=>c.Id).ToHashSet();
                using var census=new StreamWriter(Path.Combine(output,$"seed-{seed}-{arm}-census.jsonl"));
                using var receipts=new StreamWriter(Path.Combine(output,$"seed-{seed}-{arm}-turns.jsonl"));
                while((w.Days-start)/w.Config.DaysPerYear<years)
                {
                    var phase=Stopwatch.StartNew();var prepared=Prepare(w,arm);prepareSeconds+=phase.Elapsed.TotalSeconds;
                    phase.Restart();
                    if((w.Days-start)/w.Config.DaysPerYear>=next)
                    { census.WriteLine(JsonSerializer.Serialize(Census(w,start,original),J)); census.Flush(); next+=100; }
                    censusSeconds+=phase.Elapsed.TotalSeconds;
                    var economic=prepared.Orders.Where(o=>o.Kind==OrderKind.Economy).GroupBy(o=>o.Entity).ToDictionary(g=>g.Key,g=>g.Last().Economy);
                    double herderYears=w.Camps.Sum(c=>(economic.TryGetValue(c.Id,out var e)?e.Assignments:c.Workforce.Assignments).Where(a=>a.Role==WorkforceRoles.Herder).Sum(a=>a.Population))*prepared.Horizon.Years;
                    var grounds=prepared.FishingPlans.Values.SelectMany(p=>p.Grounds).ToArray();
                    var openingNet=w.Camps.Where(c=>c.People.HasTech(SubsistenceTechnology.Netmaking)).Select(c=>c.Id).ToHashSet();
                    var openingSailing=w.Camps.Where(c=>c.People.HasTech(NeolithicTech.Sailing)).Select(c=>c.Id).ToHashSet();
                    var openingDairy=w.Camps.Where(c=>c.People.HasTech(SubsistenceTechnology.Dairying)).Select(c=>c.Id).ToHashSet();
                    double fishers=grounds.Sum(g=>g.AssignedFisherYears),covered=grounds.Sum(g=>g.ToolCoveredHarvestWorkerYears);
                    var campById=w.Camps.ToDictionary(c=>c.Id);
                    var openingWeirs=prepared.FishingPlans.Values.SelectMany(p=>p.Grounds.Where(g=>WeirEconomy.Multiplier(w,campById[p.CampId],g.TileId,prepared.Horizon.Years)>1).Select(g=>(p.CampId,g.TileId))).ToHashSet();
                    double weirYears=prepared.FishingPlans.Values.Sum(p=>p.Grounds.Where(g=>openingWeirs.Contains((p.CampId,g.TileId))).Sum(g=>g.AssignedFisherYears));
                    var openingMobile = w.Camps.Where(c=>!c.IsVillage).ToDictionary(c=>c.Id,c=>c.Tile);
                    int scoutsDispatched = prepared.Orders.Count(o => o.Kind == OrderKind.Dispatch && o.HasScoutMetadata && o.ScoutObjective != ScoutObjective.None);
                    int prospectOrders = prepared.Orders.Count(o => o.Kind == OrderKind.Prospect);
                    int plannedExpeditions = prepared.ExpeditionPlans?.Count ?? 0;
                    phase.Restart();var r=new TurnResolver().Resolve(w,prepared);resolveSeconds+=phase.Elapsed.TotalSeconds; turns++;
                    if(w.Config.Subsistence?.RelaxMobileCampSpacing == true)
                    {
                        var villageTiles = w.Camps.Where(c=>c.IsVillage && c.Population>0).Select(c=>c.Tile).ToHashSet();
                        if(w.Camps.Select(c=>c.Tile).Distinct().Count()!=w.Camps.Count || villageTiles.Any(t=>w.Map.Radius(t,w.Config.MinimumCampSpacing-1).Any(n=>n!=t && villageTiles.Contains(n))))
                            throw new Exception("Camp occupancy or village spacing violated");
                    }
                    var flows=r.SubsistenceReceipts ?? new List<SubsistenceReceipt>();
                    var expReports = r.ExpeditionReports ?? new List<ExpeditionReport>();
                    int activeScoutsTurn = w.Hunters.Count(h => h.Population > 0 && h.ScoutObjective != ScoutObjective.None);
                    int tilesSurveyedTurn = ExpeditionEconomy.Enabled(w)
                        ? w.Societies.Sum(s => s.SurveyMemory?.Count(sn => sn != null && Math.Abs(sn.SurveyedDays - w.Days) <= 1e-6) ?? 0)
                        : 0;
                    int materialDiscoveriesTurn = 0, distantDiscoveriesTurn = 0;
                    if (ExpeditionEconomy.Enabled(w) && w.MaterialKnowledge != null && w.MaterialKnowledge.Count > 0)
                    {
                        Dictionary<int, int[]> campTilesBySoc = null;
                        for (int ki = 0; ki < w.MaterialKnowledge.Count; ki++)
                        {
                            var mk = w.MaterialKnowledge[ki];
                            if (mk == null || !(mk.DiscoveredDays > 0) || Math.Abs(mk.DiscoveredDays - w.Days) > 1e-6) continue;
                            materialDiscoveriesTurn++;
                            campTilesBySoc ??= w.Camps.Where(c => c.Population > 0).GroupBy(c => c.SocietyId).ToDictionary(g => g.Key, g => g.Select(c => c.Tile).ToArray());
                            if (!campTilesBySoc.TryGetValue(mk.Society, out var tiles) || tiles.All(t => w.Map.Distance(t, mk.Tile) >= 2))
                                distantDiscoveriesTurn++;
                        }
                    }
                    var stats=new Dictionary<string,double> {
                        ["livestockOffers"]=(r.Livestock??new List<LivestockReceipt>()).Count,
                        ["livestockDelivered"]=(r.Livestock??new List<LivestockReceipt>()).Sum(x=>x.Delivered),
                        ["livestockPayment"]=(r.Livestock??new List<LivestockReceipt>()).Sum(x=>x.Payment),
                        ["livestockRefund"]=(r.Livestock??new List<LivestockReceipt>()).Sum(x=>x.Refund),
                        ["livestockSavingTurns"]=(r.LivestockSavings??new List<LivestockSavingsReceipt>()).Count(x=>x.PlantHeld>1e-6),
                        ["materialDraftUses"]=(r.Traction??new List<TractionReceipt>()).Count(x=>x.FarmerYears>=.01),
                        ["draftUses"]=(r.Traction??new List<TractionReceipt>()).Count,
                        ["draftAnimalYears"]=(r.Traction??new List<TractionReceipt>()).Sum(x=>x.AnimalYears),
                        ["draftFarmerYears"]=(r.Traction??new List<TractionReceipt>()).Sum(x=>x.FarmerYears),
                        ["draftFeed"]=(r.Traction??new List<TractionReceipt>()).Sum(x=>x.Feed),
                        ["draftWater"]=(r.Traction??new List<TractionReceipt>()).Sum(x=>x.Water),
                        ["draftAnimalFoodForgone"]=(r.Traction??new List<TractionReceipt>()).Sum(x=>x.AnimalFoodForgone),
                        ["pastureTrips"]=(r.Pastures??new List<PastureReport>()).Count(p=>p.Status=="Accepted"||p.Status=="Open"),
                        ["pastureAgreements"]=(r.Pastures??new List<PastureReport>()).Count(p=>p.Status=="Accepted"&&p.NewAgreement),
                        ["pastureRefusals"]=(r.Pastures??new List<PastureReport>()).Count(p=>p.Status=="Refused"),
                        ["pastureForage"]=(r.Pastures??new List<PastureReport>()).Sum(p=>p.Forage),
                        ["pastureContractedForage"]=(r.Pastures??new List<PastureReport>()).Sum(p=>p.ContractedForage),
                        ["pasturePayment"]=(r.Pastures??new List<PastureReport>()).Sum(p=>p.Payment),
                        ["pastureRefunds"]=(r.Pastures??new List<PastureReport>()).Sum(p=>p.RefundedFood),
                        ["pastureTravelYears"]=(r.Pastures??new List<PastureReport>()).Sum(p=>p.TravelWorkerYears),
                        ["pastureAwayHerderYears"]=(r.Pastures??new List<PastureReport>()).Sum(p=>p.AwayHerderYears),
                        ["mobileMoves"]=w.Camps.Count(c=>openingMobile.TryGetValue(c.Id,out var oldTile)&&oldTile!=c.Tile),
                        ["growthMoveChoices"]=r.Decisions.Sum(d=>d.Candidates.Count(c=>c.Selected&&c.Plan.StartsWith("Move:")&&c.Components.StartsWith("SharedCatchmentGrowth"))),
                        ["growthTwoStepChoices"]=r.Decisions.Sum(d=>d.Candidates.Count(c=>c.Selected&&c.Plan.StartsWith("Move:")&&c.Components.Contains(" + Steps=2 +"))),
                        ["residentFish"]=r.Transfers.Where(t=>t.Kind=="FisheryHarvest").Sum(t=>t.Food),
                        ["offshoreFish"]=r.Transfers.Where(t=>t.Kind=="FisheryHarvest"&&w.Tiles[t.Tile].Environment==EnvironmentKind.Ocean).Sum(t=>t.Food),
                        ["sailingCampFish"]=r.Transfers.Where(t=>t.Kind=="FisheryHarvest"&&openingSailing.Contains(t.Entity)).Sum(t=>t.Food),
                        ["extendedRangeFish"]=r.Transfers.Where(t=>t.Kind=="FisheryHarvest"&&prepared.FishingPlans.TryGetValue(t.Entity,out var plan)&&plan.Grounds.Any(g=>g.TileId==t.Tile&&g.Distance>FishingEconomy.GroundRange)).Sum(t=>t.Food),
                        ["allAquaticFood"]=r.Transfers.Where(t=>w.Tiles[t.Tile].Aquatic).Sum(t=>t.Food),
                        ["forage"]=r.Transfers.Where(t=>t.Kind=="Herd").Sum(t=>t.PotentialFood),
                        ["managedForage"]=r.Transfers.Where(t=>t.Kind=="Herd"&&r.ManagedHerds.Any(h=>h.Herd==t.Entity)).Sum(t=>t.PotentialFood),
                        ["animalFood"]=r.ManagedHerds.Sum(h=>h.AcceptedFood),["dairyFood"]=r.ManagedHerds.Sum(h=>h.DairyFood),
                        ["milkingYears"]=r.ManagedHerds.Sum(h=>h.MilkingWorkerYears),["herderYears"]=herderYears,
                        ["fisherYears"]=fishers,["coveredFisherYears"]=covered,
                        ["fishingToolsUsed"]=covered/w.Config.Neolithic.FishingToolFisherYearsPerUnit,
                        ["weirCapacityBuilt"]=r.Production.Where(p=>p.Good==CraftGood.WeirConstruction).Sum(p=>p.Output),
                        ["weirBuilderYears"]=r.Production.Where(p=>p.Good==CraftGood.WeirConstruction).Sum(p=>p.WorkerIntervals)*w.Config.BaseDays/w.Config.DaysPerYear,
                        ["weirWood"]=r.Production.Where(p=>p.Good==CraftGood.WeirConstruction).Sum(p=>p.Wood),
                        ["weirSupportedCatch"]=r.Transfers.Where(t=>t.Kind=="FisheryHarvest"&&openingWeirs.Contains((t.Entity,t.Tile))).Sum(t=>t.Food),
                        ["weirFisherYears"]=weirYears,
                        ["kilnCapacityBuilt"]=r.Production.Where(p=>p.Good==CraftGood.KilnConstruction).Sum(p=>p.Output),
                        ["kilnBuilderYears"]=r.Production.Where(p=>p.Good==CraftGood.KilnConstruction).Sum(p=>p.WorkerIntervals)*w.Config.BaseDays/w.Config.DaysPerYear,
                        ["kilnHousingMaterials"]=r.Production.Where(p=>p.Good==CraftGood.KilnConstruction).Sum(p=>p.HousingMaterial),
                        ["kilnPots"]=r.Production.Where(p=>p.Good==CraftGood.KilnPots).Sum(p=>p.Output),
                        ["kilnFuel"]=r.Production.Where(p=>p.Good==CraftGood.KilnPots).Sum(p=>p.Wood),
                        ["ordinaryPots"]=r.Production.Where(p=>p.Good==CraftGood.Pots).Sum(p=>p.Output),
                        ["potteryWorkerYears"]=r.Production.Where(p=>p.Good==CraftGood.Pots||p.Good==CraftGood.KilnPots).Sum(p=>p.WorkerIntervals)*w.Config.BaseDays/w.Config.DaysPerYear,
                        ["potteryClay"]=r.Production.Where(p=>p.Good==CraftGood.Pots||p.Good==CraftGood.KilnPots).Sum(p=>p.Clay),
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
                        ["rejectedOrders"]=prepared.Rejections.Count,
                        ["scoutsDispatched"]=scoutsDispatched,
                        ["activeScouts"]=activeScoutsTurn,
                        ["prospectOrders"]=prospectOrders,
                        ["tilesSurveyed"]=tilesSurveyedTurn,
                        ["materialDiscoveries"]=materialDiscoveriesTurn,
                        ["distantDiscoveries"]=distantDiscoveriesTurn,
                        ["expeditionPlans"]=plannedExpeditions,
                        ["expeditionCompleted"]=expReports.Count(e=>e.Status=="Completed"||e.Status=="Contested"),
                        ["expeditionContested"]=expReports.Count(e=>e.Status=="Contested"),
                        ["expeditionExhausted"]=expReports.Count(e=>e.Status=="Exhausted"),
                        ["expeditionCancelled"]=expReports.Count(e=>e.Status=="Cancelled"),
                        ["expeditionCrewYears"]=expReports.Where(e=>e.Status=="Completed"||e.Status=="Contested").Sum(e=>e.Crew)*prepared.Horizon.Years,
                        ["expeditionRequestedGross"]=expReports.Sum(e=>e.RequestedGross),
                        ["expeditionRealizedGross"]=expReports.Sum(e=>e.RealizedGross),
                        ["expeditionDelivered"]=expReports.Sum(e=>e.Delivered),
                        ["expeditionStoneDelivered"]=expReports.Where(e=>e.Material==MaterialId.Stone).Sum(e=>e.Delivered),
                        ["expeditionClayDelivered"]=expReports.Where(e=>e.Material==MaterialId.Clay).Sum(e=>e.Delivered),
                        ["expeditionWoodDelivered"]=expReports.Where(e=>e.Material==MaterialId.Wood).Sum(e=>e.Delivered),
                        ["expeditionTransitLoss"]=expReports.Sum(e=>e.TransitLoss),
                        ["expeditionProvisionFood"]=expReports.Sum(e=>e.ProvisionFood),
                        ["expeditionRefundedFood"]=expReports.Sum(e=>e.RefundedFood),
                        ["expeditionNetFoodPaid"]=expReports.Sum(e=>Math.Max(0,e.ProvisionFood-e.RefundedFood))
                    };
                    foreach(var pair in stats)Add(totals,pair.Key,pair.Value);
                    double elapsed=(w.Days-start)/w.Config.DaysPerYear;
                    foreach(string tech in new[]{SubsistenceTechnology.Netmaking,SubsistenceTechnology.Dairying,NeolithicTech.KilnFiring,WeirEconomy.Technology,NeolithicTech.Sailing,NeolithicTech.FoodPreservation})
                        if(!first.ContainsKey(tech)&&w.Societies.Any(s=>s.HasTech(tech)))first[tech]=elapsed;
                    if (!first.ContainsKey("ScoutDispatched") && scoutsDispatched > 0) first["ScoutDispatched"] = elapsed;
                    if (!first.ContainsKey("DistantDiscovery") && distantDiscoveriesTurn > 0) first["DistantDiscovery"] = elapsed;
                    if (!first.ContainsKey("ExpeditionCompleted") && expReports.Any(e => e.Status == "Completed" || e.Status == "Contested")) first["ExpeditionCompleted"] = elapsed;
                    receipts.WriteLine(JsonSerializer.Serialize(new {turn=w.Turn,years=elapsed,stats,
                        discoveries=w.Camps.Where(c=>(c.People.HasTech(NeolithicTech.Sailing)&&!openingSailing.Contains(c.Id)) || (c.People.HasTech(SubsistenceTechnology.Netmaking)&&!openingNet.Contains(c.Id)) ||
                            (c.People.HasTech(SubsistenceTechnology.Dairying)&&!openingDairy.Contains(c.Id))).Select(c=>new {c.Id,c.SocietyId,
                                net=c.People.HasTech(SubsistenceTechnology.Netmaking)&&!openingNet.Contains(c.Id),
                                dairy=c.People.HasTech(SubsistenceTechnology.Dairying)&&!openingDairy.Contains(c.Id),
                                sailing=c.People.HasTech(NeolithicTech.Sailing)&&!openingSailing.Contains(c.Id)}),
                        craftLimits=r.ProductionLimits.Where(p=>p.Good==CraftGood.FishingTools).Select(p=>new {p.Camp,p.Role,p.Requested,p.LaborToolLimit,p.MaterialLimit,p.FoodLimit,p.DependencyLimit,p.StorageLimit,p.OpeningStone,p.OpeningWood,p.OpeningPlantFood}),
                        livestock=r.Livestock,traction=r.Traction,livestockSavings=r.LivestockSavings,pastures=r.Pastures,expeditions=r.ExpeditionReports,managed=r.ManagedHerds,flows,gear=r.Production.Where(p=>p.Good==CraftGood.FishingTools),
                        fish=prepared.FishingPlans.Values.Select(p=>new {p.CampId,p.FisherCount,sailing=openingSailing.Contains(p.CampId),net=openingNet.Contains(p.CampId),
                            realized=r.Transfers.Where(t=>t.Entity==p.CampId&&t.Kind=="FisheryHarvest").Sum(t=>t.Food),
                            grounds=p.Grounds.Select(g=>new {g.TileId,g.Distance,g.Offshore,g.RequestedCatch,
                                realized=r.Transfers.Where(t=>t.Entity==p.CampId&&t.Tile==g.TileId&&t.Kind=="FisheryHarvest").Sum(t=>t.Food)}),
                            work=p.Grounds.Sum(g=>g.AssignedFisherYears),covered=p.Grounds.Sum(g=>g.ToolCoveredHarvestWorkerYears)})},J));
                    if(turns%progressEvery==0){receipts.Flush();Console.WriteLine($"seed={seed} arm={arm} years={elapsed:F0} pop={w.Camps.Sum(c=>c.Population)} fish={totals["residentFish"]:F0} dairy={totals["dairyFood"]:F0}" + (expeditions ? $" scouts={totals["scoutsDispatched"]:F0} exp={totals["expeditionCompleted"]:F0}" : ""));}
                }
                int foundersSurviving=w.Camps.Where(c=>c.Population>0).Select(c=>c.SocietyId).Concat(w.Hunters.Where(h=>h.Population>0).Select(h=>h.SocietyId)).Distinct().Count(founders.Contains);
                string before=SaveCodec.Fingerprint(w);var endpoint=Census(w,start,original);Prepare(w,arm);
                if(before!=SaveCodec.Fingerprint(w))throw new Exception("Census/Prepare changed authoritative state");
                TurnResolver.Invariants(w);census.WriteLine(JsonSerializer.Serialize(endpoint,J));census.Flush();receipts.Flush();
                string finalPath=Path.Combine(output,$"seed-{seed}-{arm}-final.anthro");
                byte[] final=SaveCodec.Save(w);File.WriteAllBytes(finalPath,final);
                int width=w.Config.Width,height=w.Config.Height; string actualShape=w.Config.Shape.ToString();
                string checkpointSha256=Hash(checkpoint),finalSha256=Hash(final),liveNextFingerprint=null;
                final=null;GC.Collect();
                void Evidence(string suffix,bool verified) => File.WriteAllText(Path.Combine(output,$"seed-{seed}-{arm}-{suffix}.json"),
                    JsonSerializer.Serialize(new {seed,arm,revision,turns,freshTribes,initialCamps,foundersSurviving,width,height,shape=actualShape,
                        prepareSeconds,resolveSeconds,censusSeconds,peakWorkingSetBytes=Process.GetCurrentProcess().PeakWorkingSet64,
                        checkpointSha256,finalSha256,first,totals,endpoint,censusPure=true,saveContinuation=verified,workerContinuation=verified,
                        liveNextFingerprint,seconds=timer.Elapsed.TotalSeconds},J));
                // Persist measurements and the live comparator even if a very large reload fails.
                Evidence("pending",false);
                new TurnResolver().Resolve(w,Prepare(w,arm));liveNextFingerprint=SaveCodec.Fingerprint(w);
                Evidence("pending",false);
                // A mature Standard world can exceed the managed heap limit when duplicated.
                // The fingerprint is sufficient for comparison; retain only one world at a time.
                w=null;GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
                var loaded=SaveCodec.Load(File.ReadAllBytes(finalPath));GC.Collect();
                new TurnResolver().Resolve(loaded,Prepare(loaded,arm));
                if(liveNextFingerprint!=SaveCodec.Fingerprint(loaded))throw new Exception("Save continuation diverged");
                loaded = null; GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                var loadedParallel = SaveCodec.Load(File.ReadAllBytes(finalPath)); GC.Collect();
                var parallelExec = new PhaseExecution(workers: 4, partitionSize: 16, reversePartitions: true, parallelThreshold: 1);
                new TurnResolver(parallelExec).Resolve(loadedParallel, Prepare(loadedParallel, arm, parallelExec));
                if (liveNextFingerprint != SaveCodec.Fingerprint(loadedParallel)) throw new Exception("Worker continuation diverged");
                loadedParallel = null;
                Evidence("result",true);
                Console.WriteLine($"PASS seed={seed} arm={arm} turns={turns} seconds={timer.Elapsed.TotalSeconds:F1}");
            }
        }
    }
}
