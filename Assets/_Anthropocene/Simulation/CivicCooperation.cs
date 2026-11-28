using System;
using System.Collections.Generic;
using System.Linq;

namespace Anthropocene.Simulation
{
    [Serializable]
    public sealed class CivicTradePartner
    {
        public int Camp;
        public double AnnualVolume;
        public CivicTradePartner Copy() => new CivicTradePartner { Camp = Camp, AnnualVolume = AnnualVolume };
    }
    [Serializable]
    public sealed class CivicSocialMemory
    {
        public List<CivicTradePartner> Partners = new List<CivicTradePartner>();
        // Unknown evicted volume is conservatively attributed to the largest known partner.
        public double OtherAnnualVolume, MigrationRate, DaughterRate;
        public CivicSocialMemory Copy() => new CivicSocialMemory { Partners = Partners.Select(p => p.Copy()).ToList(),
            OtherAnnualVolume = OtherAnnualVolume, MigrationRate = MigrationRate, DaughterRate = DaughterRate };
    }
    [Serializable]
    public readonly struct CivicPolicyOption
    {
        public readonly CivicFocus Focus;
        public readonly ImmigrationPolicy Immigration;
        public readonly double Score, Stratification, StewardShare, CrowdingRate, DiseaseRate, AdmissionValue;
        public CivicPolicyOption(CivicFocus focus, ImmigrationPolicy immigration, double score, double p,
            double stewards, double crowding, double disease, double admission)
        { Focus = focus; Immigration = immigration; Score = score; Stratification = p; StewardShare = stewards;
          CrowdingRate = crowding; DiseaseRate = disease; AdmissionValue = admission; }
    }
    // Bounded owner-local receipts. No world-history scan, neighbor private state, or annual loop.
    public static class CivicCooperation
    {
        public const int PartnerLimit = 8;
        public static bool Enabled(SimulationConfig cfg) => CivicGovernance.Enabled(cfg) && cfg.Civic.CooperativeInstitutionsEnabled;
        private static double Unit(double x) => double.IsNaN(x) ? 0 : Numbers.Clamp(x, 0, 1);
        private static bool Nonnegative(double x) => !double.IsNaN(x) && !double.IsInfinity(x) && x >= 0;
        public static bool Valid(CivicSocialMemory m)
            => m == null || (m.Partners != null && m.Partners.Count <= PartnerLimit &&
                m.Partners.All(p => p != null && p.Camp >= 0 && Nonnegative(p.AnnualVolume)) &&
                m.Partners.Select(p => p.Camp).Distinct().Count() == m.Partners.Count &&
                Nonnegative(m.OtherAnnualVolume) && Nonnegative(m.MigrationRate) && Nonnegative(m.DaughterRate));

        public static (double activity, double diversity, double cooperation) Signals(Camp c)
        {
            var m = c?.CivicSocialMemory;
            if (m == null) return (0, 0, 0);
            double scale = Math.Max(m.OtherAnnualVolume,m.Partners.Count == 0 ? 0 : m.Partners.Max(p=>p.AnnualVolume));
            double total = scale > 0 ? m.OtherAnnualVolume/scale + m.Partners.Sum(p=>p.AnnualVolume/scale) : 0;
            double largest = scale > 0 && m.Partners.Count > 0 ? m.Partners.Max(p=>p.AnnualVolume)/scale : 0;
            double other = scale > 0 ? m.OtherAnnualVolume/scale : 0;
            double concentration = total > 0 ? (Math.Pow(largest+other,2)-largest*largest
                + m.Partners.Sum(p=>Math.Pow(p.AnnualVolume/scale,2)))/(total*total) : 1;
            double activity = total > 0 ? 1/(1+(.15*Math.Max(50,c.Population)/scale)/total) : 0;
            double diversity = Unit((1 - concentration) / .75); // four equal partners saturate
            double cooperation = .12 * activity * diversity + .10 * m.MigrationRate / (.01 + m.MigrationRate)
                + .08 * m.DaughterRate / (.005 + m.DaughterRate);
            return (activity, diversity, cooperation);
        }

        // Annual flows held fixed over dt; exact exponential updates before bounded compression.
        // Canonical edge ordering plus O(8) insertion per touched edge; independent of map/population/dt.
        public static void AdvanceMemory(CivicSocialMemory m, IReadOnlyDictionary<int,double> annualFlows,
            double migrationRate, double daughterRate, double rate, double dt)
        {
            if (!(dt > 0)) return;
            var values = new Dictionary<int,double>();
            foreach (var p in m.Partners) values[p.Camp] = CivicGovernance.Relax(p.AnnualVolume, 0, rate, dt);
            if (annualFlows != null)
                foreach (var p in annualFlows)
                {
                    values.TryGetValue(p.Key, out double prior);
                    values[p.Key] = prior + CivicGovernance.Relax(0, p.Value, rate, dt);
                }
            var keep = new List<CivicTradePartner>(PartnerLimit + 1);
            double other = CivicGovernance.Relax(m.OtherAnnualVolume, 0, rate, dt);
            foreach (var p in values.OrderBy(p => p.Key))
            {
                if (!(p.Value > 0)) continue;
                int at = keep.FindIndex(x => x.AnnualVolume < p.Value || x.AnnualVolume == p.Value && x.Camp > p.Key);
                var item = new CivicTradePartner { Camp = p.Key, AnnualVolume = p.Value };
                if (at < 0) keep.Add(item); else keep.Insert(at, item);
                if (keep.Count > PartnerLimit) { other += keep[PartnerLimit].AnnualVolume; keep.RemoveAt(PartnerLimit); }
            }
            m.Partners = keep.OrderBy(p => p.Camp).ToList(); m.OtherAnnualVolume = other;
            m.MigrationRate = CivicGovernance.Relax(m.MigrationRate, migrationRate, rate, dt);
            m.DaughterRate = CivicGovernance.Relax(m.DaughterRate, daughterRate, rate, dt);
        }

        public static void Record(WorldState w, TurnRecord record, double dt)
        {
            if (!Enabled(w.Config) || record == null || !(dt > 0)) return;
            var flows = new Dictionary<int,Dictionary<int,double>>();
            void Add(int camp, int partner, double volume)
            {
                if (camp == partner || !(volume > 0)) return;
                if (!flows.TryGetValue(camp,out var f)) flows[camp] = f = new Dictionary<int,double>();
                f.TryGetValue(partner,out double prior); f[partner] = prior + volume / dt;
            }
            foreach (var t in record.Trades.OrderBy(t => t.Requester).ThenBy(t => t.Responder).ThenBy(t => t.Want).ThenBy(t => t.Give))
                if (t.RequesterGain > 0 && t.ResponderGain > 0 && t.Delivered >= 1-1e-9 && t.GiveDelivered >= 1-1e-9)
                {
                    double volume = CivicGovernance.TradeRecordVolumePersonYears(w.Config,t);
                    Add(t.Requester,t.Responder,volume); Add(t.Responder,t.Requester,volume);
                }
            // A move earns reinforcement only after both communities survive and eat
            // adequately through the following turn, not merely when a forecast promises it.
            var priorTurn = w.History.LastOrDefault();
            var health = record.Demographics.ToDictionary(d => d.Camp);
            bool Healthy(int id) => health.TryGetValue(id,out var d) && d.EndingPopulation > 0 && d.Nutrition >= .9;
            var migration = new Dictionary<int,double>(); var daughters = new Dictionary<int,double>();
            double priorYears = priorTurn?.Duration / w.Config.DaysPerYear ?? 0;
            void Credit(Dictionary<int,double> dest,int id,int people,int population)
            { dest.TryGetValue(id,out double old); dest[id] = old + people / (Math.Max(1.0,population)*priorYears); }
            if (priorYears > 0)
            {
                foreach (var m in priorTurn.Migrations.OrderBy(m=>m.SourceCamp).ThenBy(m=>m.DestinationCamp))
                    if (m.MoverUtilityChange > 0 && m.AggregateWelfareChange > 0 && Healthy(m.SourceCamp) && Healthy(m.DestinationCamp))
                    {
                        Credit(migration,m.SourceCamp,m.Migrants,m.SourceBefore);
                        Credit(migration,m.DestinationCamp,m.Migrants,m.DestinationBefore);
                    }
                foreach (var f in priorTurn.Fissions.OrderBy(f=>f.ParentCamp))
                    if (f.MoverUtilityChange > 0 && f.AggregateWelfareChange > 0 && Healthy(f.ParentCamp) && Healthy(f.DaughterCamp))
                    {
                        Credit(daughters,f.ParentCamp,f.Daughter,f.ParentBefore);
                        Credit(daughters,f.DaughterCamp,f.Daughter,f.Daughter);
                    }
            }
            foreach (var c in w.Camps.OrderBy(c=>c.Id))
            {
                flows.TryGetValue(c.Id,out var f); migration.TryGetValue(c.Id,out double m); daughters.TryGetValue(c.Id,out double d);
                if (c.CivicSocialMemory == null && f == null && m == 0 && d == 0) continue;
                c.CivicSocialMemory ??= new CivicSocialMemory();
                AdvanceMemory(c.CivicSocialMemory,f,m,d,w.Config.Civic.TradeVolumeRelaxationRate,dt);
            }
        }

        // Nine fixed-horizon local comparisons; a decision aid, not a full world rollout.
        // Public owner observations receive only these immutable scores, never raw world access.
        public static CivicPolicyOption[] PolicyOptions(WorldState w, Camp c)
        {
            if (!Enabled(w.Config) || !c.IsVillage || c.Population <= 0) return Array.Empty<CivicPolicyOption>();
            var cfg = w.Config; var s = cfg.Civic; const double horizon = 40;
            double complexity = Math.Max(c.CivicComplexity,CivicGovernance.NextComplexity(w,c,horizon));
            double n = c.Population;
            bool accounting = CivicGovernance.HasAccounting(w,c);
            double oldCrowding = Math.Max(.01,CivicGovernance.CrowdingMitigation(w,c));
            double oldDisease = Math.Max(.01,CivicGovernance.DiseaseMitigation(w,c));
            double housingShare = NeolithicProduction.HousingShare(cfg.Neolithic,NeolithicProduction.HousingCapacity(w,c,w.Days),n);
            bool contact = c.People?.Memory?.Contacts?.Any(k=>!k.Moved && k.Owner!=c.Player && k.Camp!=c.Id
                && k.Tile>=0 && k.Tile<w.Tiles.Length && w.Map.Distance(c.Tile,k.Tile)<=cfg.TradeRange) ?? false;
            double readiness = Unit((Math.Min(c.FoodNeedsMetRatio,Math.Min(c.ClothPerCapita,c.HousingPerCapita))-.85)/.15);
            var options = new List<CivicPolicyOption>(9);
            foreach (CivicFocus focus in new[]{CivicFocus.Auto,CivicFocus.Communal,CivicFocus.Centralized})
            foreach (ImmigrationPolicy immigration in new[]{ImmigrationPolicy.Neutral,ImmigrationPolicy.Open,ImmigrationPolicy.Restricted})
            {
                double target = CivicGovernance.TargetStratification(cfg,c.LastEnvironmentalStratification,c.FissionPolicy,immigration,focus);
                double p = CivicGovernance.AdvanceStratification(cfg,c.CivicStratification,target,horizon);
                double required = CivicGovernance.RequiredStewards(cfg,n,complexity,p,accounting,c.LastEnvironmentalStratification);
                double capital = CivicGovernance.RequiredCivicCapital(cfg,n,complexity,p);
                double upkeepShare = capital*s.CivicCapitalDecayPerYear*s.CivicMaintainBuilderYears/n;
                // Price attainable construction instead of assuming today's capital
                // can never adapt to a different policy. No resources are granted.
                double investment = Math.Min(Math.Max(0,capital-c.CivicCapital),
                    horizon*n*Math.Max(0,.05-upkeepShare)/s.CivicBuildBuilderYears);
                double constructionShare = investment*s.CivicBuildBuilderYears/(n*horizon);
                double coverage = Unit((c.CivicCapital+investment)/Math.Max(1e-9,capital))
                    * Unit(.15*n/Math.Max(1e-9,required));
                double crowding = c.CrowdingMortalityRate * CivicGovernance.CrowdingMitigationFor(cfg,complexity,p,coverage)/oldCrowding;
                double disease = c.DiseaseMortalityRate * CivicGovernance.DiseaseMitigationFor(cfg,complexity,p,CivicGovernance.SanitationCoverage(w,c))/oldDisease;
                double equality = CivicGovernance.QoLEqualityMultiplierFor(cfg,complexity,p,coverage);
                double cohesion = NeolithicProduction.SocialCohesion(cfg.Neolithic,housingShare,n,
                    CivicGovernance.CohesionMultiplierFor(cfg,complexity,p,coverage));
                // Value a small possible inflow from known contacts against incumbent
                // service pressure. Actual admission still passes the relocation solver.
                double admission = !contact ? 0 : .04*readiness - 1.5*crowding - .20*(1-Unit(c.FoodNeedsMetRatio));
                double policyValue = immigration==ImmigrationPolicy.Open ? admission : immigration==ImmigrationPolicy.Restricted ? -admission*.5 : 0;
                double score = Math.Log(Math.Max(.01,Math.Min(1,equality*cohesion))) - 20*(crowding+disease)
                    - required/n - upkeepShare - constructionShare + policyValue;
                if (focus!=c.CivicFocus) score-=.005;
                if (immigration!=c.ImmigrationPolicy) score-=.005;
                options.Add(new CivicPolicyOption(focus,immigration,score,p,required/n,crowding,disease,admission));
            }
            return options.ToArray();
        }
    }
}
