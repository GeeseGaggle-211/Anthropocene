using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Anthropocene.Simulation
{
    public enum PastureMode { Home, Automatic, Destination }
    [Serializable]
    public sealed class PastureSettings
    {
        public int MaximumDistance=4;
        public double TravelDaysPerHex=4, AgreementYears=40, FoodPerForage=.01;
        public void Validate()
        {
            if(MaximumDistance<1||MaximumDistance>12||!PasturePolicy.Finite(TravelDaysPerHex)||TravelDaysPerHex<0||
                !PasturePolicy.Finite(AgreementYears)||AgreementYears<=0||!PasturePolicy.Finite(FoodPerForage)||FoodPerForage<0)
                throw new ArgumentException("Invalid seasonal pasture settings.");
        }
    }
    [Serializable]
    public sealed class PasturePolicy
    {
        public PastureMode Mode=PastureMode.Automatic;
        public int Destination=-1, AwayPercent=50;
        public bool AcceptPaidAccess=true;
        public double MaximumFoodPerForage=.05;
        public PasturePolicy Copy()=>(PasturePolicy)MemberwiseClone();
        internal static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        public bool Valid=>Enum.IsDefined(typeof(PastureMode),Mode)&&Destination>=-1&&AwayPercent>=0&&AwayPercent<=80&&Finite(MaximumFoodPerForage)&&MaximumFoodPerForage>=0;
        public string Stamp=>Mode+":"+Destination+":"+AwayPercent+":"+AcceptPaidAccess+":"+MaximumFoodPerForage.ToString("R",CultureInfo.InvariantCulture);
    }
    [Serializable]
    public sealed class PastureAgreement
    {
        public int Id, Host, Visitor, Tile;
        public double StartDays, EndDays, ForageAllowance, UsedForage, FoodPerForage, PaidFood;
        public PastureAgreement Copy()=>(PastureAgreement)MemberwiseClone();
    }
    [Serializable]
    public sealed class PastureReport
    {
        public int Camp, Host=-1, Tile, Agreement, Distance;
        public string Status, Reason;
        public bool NewAgreement;
        public double AwayYears, TravelWorkerYears, AwayHerderYears, Forage, ContractedForage, Payment, RefundedFood, CrewWaterRequested;
        public double StartDays, EndDays, ForageAllowance, FoodPerForage, CumulativeUsedForage, CumulativePaidFood;
        public PastureReport Copy()=>(PastureReport)MemberwiseClone();
    }
    internal sealed class PasturePlan
    {
        internal int Camp, Home, Tile, Distance;
        internal double AwayFraction, TravelFraction, Years, PaymentLimit, ForageLimit, RemoteForageLimit;
        internal double[] PaymentParts=new double[3];
        internal PastureAgreement Agreement;
        internal bool NewAgreement;
        internal PastureReport Report;
    }
    public static class PastureEconomy
    {
        public static bool Enabled(WorldState w)=>w.Config.Pastures!=null&&w.Config.Agriculture!=null&&SubsistenceClaims.Enabled(w);
        public static PasturePolicy Policy(Camp c)=>c.PasturePolicy??new PasturePolicy();
        internal static double WorkFraction(Camp c)=>Math.Max(0,1-(c.PastureRuntime?.TravelFraction??0));
        private static double Need(WorldState w,Camp c,IEnumerable<Herd> herds,double years)
            =>herds.Sum(h=>h.Animals*w.Config.GetSpecies(h.Species).FoodConsumption*SubsistenceTechnology.ForageMultiplier(w,c,h.Species))*years*w.Config.DaysPerYear/w.Config.BaseDays;
        private static Dictionary<int,int> Routes(HexMap map,int origin,int maximum,Func<int,bool> passable)
        {
            var distances=new Dictionary<int,int>{{origin,0}};var queue=new Queue<int>();queue.Enqueue(origin);
            while(queue.Count>0)
            {
                int at=queue.Dequeue();if(distances[at]>=maximum)continue;
                foreach(int next in map.Neighbors(at))
                    if(passable(next)&&!distances.ContainsKey(next)){distances[next]=distances[at]+1;queue.Enqueue(next);}
            }
            return distances;
        }
        internal static Dictionary<int,int> Reachable(WorldState w,Camp c,HashSet<int> seen)
            =>Routes(w.Map,c.Tile,w.Config.Pastures.MaximumDistance,t=>seen.Contains(t)&&w.Tiles[t].TraversableLand);
        public static int[] KnownDestinations(AgentObservation o,SettlementObservation c)
            =>Routes(o.Map,c.Tile,c.PastureMaximumDistance,t=>o.Tiles.TryGetValue(t,out var tile)&&tile.Land&&tile.ElevationLevel<10)
                .Keys.Where(t=>t!=c.Tile).OrderBy(t=>t).ToArray();
        // One pure, committed-boundary handshake. New submitted policies apply next Prepare.
        internal static TradePlan Attach(WorldState w,TradePlan trade)
        {
            if(!Enabled(w))return trade;
            if(ReferenceEquals(trade,TradePlan.Empty))trade=new TradePlan();
            var sight=new PlanningIndex(w);
            var claims=(w.SubsistenceClaims??new List<SubsistenceClaim>()).Where(x=>x.Resource==SubsistenceResource.Pasture).ToDictionary(x=>x.Tile);
            var camps=w.Camps.ToDictionary(c=>c.Id);
            var territoryBudgets=claims.Values.OrderBy(x=>x.Tile).GroupBy(x=>x.Camp).ToDictionary(g=>g.Key,g=>g.Sum(x=>Math.Max(0,x.Home)));
            var herds=w.Herds.Where(h=>h.DomesticCamp>=0&&h.Animals>0).OrderBy(h=>h.Id).GroupBy(h=>h.DomesticCamp).ToDictionary(g=>g.Key,g=>g.ToArray());
            var agreements=(w.PastureAgreements??new List<PastureAgreement>()).Where(a=>a.EndDays>w.Days&&a.UsedForage<a.ForageAllowance).GroupBy(a=>a.Visitor).ToDictionary(g=>g.Key,g=>g.OrderBy(a=>a.Id).ToArray());
            var reserved=new Dictionary<int,double>();
            int next=Math.Max(Math.Max(w.NextPastureAgreement,1),(w.PastureAgreements??new List<PastureAgreement>()).Select(a=>a.Id).DefaultIfEmpty(0).Max()+1);double years=w.Config.TurnDays/w.Config.DaysPerYear;
            var projected=new Dictionary<int,double>();
            double Supply(int tile)
            {
                if(!projected.TryGetValue(tile,out double value))
                {var e=LazyEcology.ProjectEcology(w,tile,w.Days);projected[tile]=value=Math.Max(0,e.PotentialFood-e.Food);}
                return value;
            }
            foreach(var c in w.Camps.Where(c=>c.IsVillage&&c.Population>0&&CultivationEconomy.HusbandryEnabled(c)).OrderBy(c=>c.Id))
            {
                var policy=Policy(c);if(policy.Mode==PastureMode.Home||policy.AwayPercent==0||!herds.TryGetValue(c.Id,out var owned))continue;
                var seen=sight.VisibleCached(c.Player);var paths=Reachable(w,c,seen);
                double need=Need(w,c,owned,years);if(need<=0)continue;
                var homeTiles=w.Map.Radius(c.Tile,1).Where(seen.Contains).ToHashSet();
                double home=homeTiles.Sum(Supply);
                var view=c.WithPrivateInventory();Trade.ApplyToPlanningCamp(view,trade);
                int crew=Math.Max(1,c.Workforce.Assignments.Where(a=>a.Role==WorkforceRoles.Herder).Sum(a=>a.Population));
                double intervals=years*w.Config.DaysPerYear/w.Config.BaseDays;
                double Value(PasturePlan trip)
                {
                    var candidateView=view.WithPrivateInventory();candidateView.PastureRuntime=trip;
                    var forecast=TurnResolver.ForecastManagedAnimalFood(w,candidateView,crew,intervals,years,index:sight,includeHumanWater:true);
                    return forecast.AnimalFood-forecast.HumanFoodDisplaced;
                }
                double? homeValue=null;
                PasturePlan best=null;double bestGain=0;PastureReport refused=null;
                var candidates=paths.Where(p=>p.Value>0&&p.Key!=c.Tile&&
                    (policy.Mode!=PastureMode.Destination||p.Key==policy.Destination))
                    .Select(p=>new{Tile=p.Key,Distance=p.Value,Supply=w.Map.Radius(p.Key,1).Where(seen.Contains).Sum(Supply),Overlap=w.Map.Radius(p.Key,1).Where(homeTiles.Contains).Sum(Supply)})
                    .OrderByDescending(p=>p.Supply-p.Overlap).ThenBy(p=>p.Distance).ThenBy(p=>p.Tile).Take(policy.Mode==PastureMode.Destination?1:4);
                foreach(var candidate in candidates)
                {
                    double travel=2*candidate.Distance*w.Config.Pastures.TravelDaysPerHex/w.Config.DaysPerYear;
                    double away=Math.Max(0,policy.AwayPercent/100.0-travel);if(away<=0)continue;
                    // No water credit is invented for remote sites.
                    int water=FreshwaterAccess.Source(w,candidate.Tile);
                    if(!seen.Contains(water)||LazyEcology.ProjectEcology(w,water,w.Days).Freshwater<=0)continue;
                    claims.TryGetValue(candidate.Tile,out var territory);
                    int host=territory?.Camp??-1;
                    var active=agreements.TryGetValue(c.Id,out var existing)?existing.FirstOrDefault(a=>a.Tile==candidate.Tile&&a.Host==host):null;
                    double open=0;
                    foreach(int tile in w.Map.Radius(candidate.Tile,1).Where(seen.Contains))
                    {
                        double supply=Supply(tile);
                        if(claims.TryGetValue(tile,out var claim)&&claim.Camp!=c.Id)supply=Math.Min(supply,Math.Max(0,claim.Common));
                        open+=supply;
                    }
                    for(int negotiated=0;negotiated<2;negotiated++)
                    {
                        var agreement=negotiated==1?active?.Copy():null;
                        double fraction=away,price=0,allowance=0;
                        if(negotiated==1)
                        {
                            if(host<0||host==c.Id||!w.Config.TradeEnabled||!w.Config.TradeFoodEnabled||!camps.TryGetValue(host,out var owner))continue;
                            if(agreement==null)
                            {
                                var hostPolicy=Policy(owner);
                                double pressure=Math.Max(0,Math.Max(1-owner.FoodNeedsMetRatio,1-owner.WaterNeedsMetRatio));
                                price=w.Config.Pastures.FoodPerForage*(1+.5*Math.Max(0,owner.CivicStratification)-.25*CivicCooperation.Signals(owner).cooperation);
                                double homeBudget=territoryBudgets.TryGetValue(host,out double budget)?budget:0;
                                double hostNeed=herds.TryGetValue(host,out var hostHerds)?Need(w,owner,hostHerds,years):0;
                                double spare=Math.Max(0,homeBudget-hostNeed*(1+pressure)-(reserved.TryGetValue(host,out double held)?held:0));
                                if(!hostPolicy.AcceptPaidAccess||pressure>.5||price>policy.MaximumFoodPerForage||spare<=0)
                                {refused=new PastureReport{Camp=c.Id,Host=host,Tile=candidate.Tile,Status="Refused",Reason="Host policy, subsistence pressure, allowance or price"};continue;}
                                allowance=Math.Min(need*away,spare);
                                agreement=new PastureAgreement{Id=next,Host=host,Visitor=c.Id,Tile=candidate.Tile,StartDays=w.Days,
                                    EndDays=w.Days+w.Config.Pastures.AgreementYears*w.Config.DaysPerYear,
                                    ForageAllowance=allowance*w.Config.Pastures.AgreementYears/years,FoodPerForage=price};
                            }
                            price=agreement.FoodPerForage;
                            double activeYears=Math.Min(years,Math.Max(0,(agreement.EndDays-w.Days)/w.Config.DaysPerYear));
                            fraction*=activeYears/years;
                            allowance=Math.Min(Math.Max(0,agreement.ForageAllowance-agreement.UsedForage),need*fraction);
                        }
                        double homeTake=Math.Min(home,need*(1-fraction));
                        double distinctSupply=candidate.Supply-candidate.Overlap+Math.Min(candidate.Overlap,Math.Max(0,home-homeTake));
                        double remote=Math.Min(distinctSupply,open+allowance);
                        if(remote<=0)continue;
                        double payment=price*allowance;
                        if(payment>view.Food+1e-8)continue;
                        double activeTravel=travel*(away>0?fraction/away:0);
                        var proposal=new PasturePlan{Camp=c.Id,Home=c.Tile,Tile=candidate.Tile,Distance=candidate.Distance,Years=years,
                            AwayFraction=fraction,TravelFraction=activeTravel,Agreement=agreement,NewAgreement=agreement!=null&&active==null,PaymentLimit=payment,ForageLimit=allowance,RemoteForageLimit=Math.Min(remote,need*fraction),
                            Report=new PastureReport{Camp=c.Id,Host=agreement?.Host??-1,Tile=candidate.Tile,Distance=candidate.Distance,
                                Agreement=agreement?.Id??0,NewAgreement=agreement!=null&&active==null,Status=agreement==null?"Open":"Accepted",AwayYears=years*fraction,
                                StartDays=agreement?.StartDays??w.Days,EndDays=agreement?.EndDays??(w.Days+w.Config.TurnDays),ForageAllowance=agreement?.ForageAllowance??0,FoodPerForage=agreement?.FoodPerForage??0}};
                        homeValue??=Value(null);
                        double gain=Value(proposal)-homeValue.Value-payment;
                        if(policy.Mode==PastureMode.Destination&&best==null)bestGain=double.NegativeInfinity;
                        if(gain<=bestGain+1e-8)continue;
                        bestGain=gain;best=proposal;
                    }
                }
                if(best==null){if(refused!=null)trade.PastureReports.Add(refused);continue;}
                if(best.NewAgreement)next++;
                if(best.Agreement!=null)
                {
                    int host=best.Agreement.Host;reserved[host]=(reserved.TryGetValue(host,out double held)?held:0)+Math.Min(need*best.AwayFraction,best.Agreement.ForageAllowance-best.Agreement.UsedForage);
                    double ratio=view.Food>0?best.PaymentLimit/view.Food:0;
                    best.PaymentParts=new[]{view.PlantFood*ratio,view.AnimalFood*ratio,view.AquaticFood*ratio};
                    trade.Send(c.Id,TradeGood.Food,best.PaymentParts,0);
                }
                trade.Pastures[c.Id]=best;trade.PastureReports.Add(best.Report);
            }
            return trade;
        }
        internal static void Open(WorldState w,TradeSettlement settlement,TurnRecord record)
        {
            foreach(var c in w.Camps)c.PastureRuntime=null;
            if(!Enabled(w)||settlement==null)return;
            var plan=settlement.Plan;var camps=w.Camps.ToDictionary(c=>c.Id);
            record.Pastures=plan.PastureReports.Select(r=>r.Copy()).ToList();
            w.PastureAgreements??=new List<PastureAgreement>();
            foreach(var old in w.PastureAgreements.Where(a=>a.EndDays<=w.Days).OrderBy(a=>a.Id))
                record.Pastures.Add(Expiry(old));
            w.PastureAgreements.RemoveAll(a=>a.EndDays<=w.Days);
            foreach(var p in plan.Pastures.Values.OrderBy(p=>p.Camp))
            {
                var report=record.Pastures.First(r=>r.Camp==p.Camp);
                if(!camps.TryGetValue(p.Camp,out var c)||!c.IsVillage||c.Tile!=p.Home||c.Population<=0)
                {report.Status="Refused";report.Reason="Village moved or no longer active";continue;}
                if(!c.Workforce.Assignments.Any(a=>a.Role==WorkforceRoles.Herder&&a.Population>0))
                {report.Status="Refused";report.Reason="No herding crew assigned";continue;}
                if(c.PlantFood+1e-8<p.PaymentParts[0]||c.AnimalFood+1e-8<p.PaymentParts[1]||c.AquaticFood+1e-8<p.PaymentParts[2])
                {report.Status="Refused";report.Reason="Payment unavailable";continue;}
                c.PlantFood-=p.PaymentParts[0];c.AnimalFood-=p.PaymentParts[1];c.AquaticFood-=p.PaymentParts[2];
                settlement.PastureEscrow[c.Id]=(double[])p.PaymentParts.Clone();c.PastureRuntime=p;
                if(p.NewAgreement)
                {w.PastureAgreements.Add(p.Agreement.Copy());w.NextPastureAgreement=Math.Max(w.NextPastureAgreement,p.Agreement.Id+1);}
                double workers=c.Workforce.Assignments.Where(a=>a.Role==WorkforceRoles.Herder).Sum(a=>a.Population);
                report.TravelWorkerYears=workers*p.TravelFraction*p.Years;report.AwayHerderYears=workers*p.AwayFraction*p.Years;
                report.CrewWaterRequested=report.AwayHerderYears*(w.Config.Agriculture?.AnnualDrinkingPerPerson??0);
            }
        }
        private static PastureReport Expiry(PastureAgreement a)=>new PastureReport{Camp=a.Visitor,Host=a.Host,Tile=a.Tile,Agreement=a.Id,Status="Expired",
            StartDays=a.StartDays,EndDays=a.EndDays,ForageAllowance=a.ForageAllowance,FoodPerForage=a.FoodPerForage,CumulativeUsedForage=a.UsedForage,CumulativePaidFood=a.PaidFood};
        internal static void Close(WorldState w,TurnRecord record)
        {
            if(!Enabled(w)||w.PastureAgreements==null)return;
            record.Pastures??=new List<PastureReport>();
            foreach(var a in w.PastureAgreements.Where(a=>a.EndDays<=w.Days).OrderBy(a=>a.Id))record.Pastures.Add(Expiry(a));
            w.PastureAgreements.RemoveAll(a=>a.EndDays<=w.Days);
        }
        internal static void Validate(WorldState w)
        {
            var ids=new HashSet<int>();var camps=w.Camps.Select(c=>c.Id).ToHashSet();
            foreach(var a in w.PastureAgreements??new List<PastureAgreement>())
                if(a==null||a.Id<=0||!ids.Add(a.Id)||a.Host==a.Visitor||!camps.Contains(a.Host)||!camps.Contains(a.Visitor)||a.Tile<0||a.Tile>=w.Config.Width*w.Config.Height||
                    new[]{a.StartDays,a.EndDays,a.ForageAllowance,a.UsedForage,a.FoodPerForage,a.PaidFood}.Any(x=>!PasturePolicy.Finite(x)||x<0)||
                    a.EndDays<=a.StartDays||a.UsedForage>a.ForageAllowance+1e-7*Math.Max(1,a.ForageAllowance)||a.PaidFood>a.UsedForage*a.FoodPerForage+1e-7*Math.Max(1,a.PaidFood))
                    throw new InvalidOperationException("Invalid seasonal pasture agreement.");
            if(w.Camps.Any(c=>c.PasturePolicy!=null&&!c.PasturePolicy.Valid))throw new InvalidOperationException("Invalid seasonal pasture policy.");
        }
        internal static void Append(WorldState w,Camp c,int home,int herd,double food,double water,double days,List<Demand> claims,HashSet<int> visible=null,IReadOnlyList<Demand> existing=null)
        {
            var p=c?.PastureRuntime;
            double away=p!=null&&p.Home==home?p.AwayFraction:0;
            double funded=c?.DraftRuntime!=null&&c.DraftRuntime.HerdAnimals.TryGetValue(herd,out double animalTime)?Math.Min(1,animalTime/Math.Max(1,c.DraftRuntime.HerdCounts[herd])):0;
            ManagedHerdLocalClaims.Append(w,home,herd,food*Math.Max(0,1-away-funded),water*Math.Max(0,1-away-funded),days,claims,visible,existing);
            if(away<=0)return;
            int start=claims.Count;
            ManagedHerdLocalClaims.Append(w,p.Tile,herd,food*away,water*away,days,claims,visible,existing);
            for(int i=start;i<claims.Count;i++){claims[i].SeasonalPasture=true;claims[i].PastureAgreement=p.Agreement?.Id??0;claims[i].PastureAllowance=p.ForageLimit;}
        }
        internal static void BoundClaims(Camp c,IEnumerable<Demand> claims)
        {
            var p=c?.PastureRuntime;if(p==null)return;
            var remote=claims.Where(d=>d.SeasonalPasture&&d.PotentialFood>0).ToArray();
            double total=remote.Sum(d=>d.PotentialFood),scale=total>0?Math.Min(1,p.RemoteForageLimit/total):0;
            foreach(var d in remote)d.PotentialFood*=scale;
        }
        internal static void BoundAll(WorldState w,List<Demand> claims)
        {
            if(!Enabled(w))return;
            var owners=w.Herds.Where(h=>h.DomesticCamp>=0).ToDictionary(h=>h.Id,h=>h.DomesticCamp);
            var camps=w.Camps.ToDictionary(c=>c.Id);
            foreach(var group in claims.Where(d=>d.SeasonalPasture&&owners.ContainsKey(d.Entity)).GroupBy(d=>owners[d.Entity]))
                if(camps.TryGetValue(group.Key,out var c))BoundClaims(c,group);
        }
        internal static void AfterResources(WorldState w,TradeSettlement settlement,TurnRecord record)
        {
            if(settlement==null||!Enabled(w))return;
            var camps=w.Camps.ToDictionary(c=>c.Id);var agreements=w.PastureAgreements.ToDictionary(a=>a.Id);
            foreach(var p in settlement.Plan.Pastures.Values.OrderBy(p=>p.Camp))
            {
                if(!settlement.PastureEscrow.TryGetValue(p.Camp,out var escrow)||!camps.TryGetValue(p.Camp,out var c))continue;
                var report=record.Pastures.First(r=>r.Camp==p.Camp);
                var receipts=record.SubsistenceReceipts.Where(r=>r.Visitor==c.Id&&r.SeasonalPasture).ToArray();
                report.Forage=receipts.Sum(r=>r.Realized);
                double paid=0;
                if(p.Agreement!=null&&agreements.TryGetValue(p.Agreement.Id,out var agreement)&&camps.TryGetValue(agreement.Host,out var host))
                {
                    double delivered=Math.Min(Math.Max(0,agreement.ForageAllowance-agreement.UsedForage),receipts.Where(r=>r.PastureAgreement==agreement.Id).Sum(r=>r.ContractedForage));
                    paid=Math.Min(escrow.Sum(),delivered*agreement.FoodPerForage);
                    agreement.UsedForage+=delivered;agreement.PaidFood+=paid;report.ContractedForage=delivered;report.Payment=paid;
                    double paidFraction=escrow.Sum()>0?paid/escrow.Sum():0;
                    host.PlantFood+=escrow[0]*paidFraction;host.AnimalFood+=escrow[1]*paidFraction;host.AquaticFood+=escrow[2]*paidFraction;
                    var hd=record.Demographics.FirstOrDefault(d=>d.Camp==host.Id);if(hd!=null)hd.TradeFood+=paid;
                    ContactKnowledge.RecordTrade(w,c.People,host);ContactKnowledge.RecordTrade(w,host.People,c);
                }
                double fraction=escrow.Sum()>0?Math.Max(0,1-paid/escrow.Sum()):0;
                c.PlantFood+=escrow[0]*fraction;c.AnimalFood+=escrow[1]*fraction;c.AquaticFood+=escrow[2]*fraction;
                report.RefundedFood=escrow.Sum()*fraction;
                var cd=record.Demographics.FirstOrDefault(d=>d.Camp==c.Id);if(cd!=null)cd.TradeFood+=report.RefundedFood;
                settlement.PastureEscrow.Remove(c.Id);
            }
        }
    }
}
