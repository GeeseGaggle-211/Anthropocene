using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
namespace Anthropocene.Simulation
{
    [Serializable] public sealed class LivestockSettings
    {
        public double SuitableFraction=.5, AnimalsPerFarmer=.5, MaintenanceMultiplier=2, HarvestMultiplier=2, WorkFeedSurcharge=.25, FoodBudgetFraction=.1, TradePaybackYears=40;
        public void Validate()
        {
            if(new[]{SuitableFraction,AnimalsPerFarmer,MaintenanceMultiplier,HarvestMultiplier,WorkFeedSurcharge,FoodBudgetFraction,TradePaybackYears}.Any(x=>!PasturePolicy.Finite(x)||x<0)||
                SuitableFraction>1||AnimalsPerFarmer<=0||MaintenanceMultiplier<1||HarvestMultiplier<1||FoodBudgetFraction>1||TradePaybackYears<=0)throw new ArgumentException("Invalid livestock calibration.");
        }
    }
    [Serializable] public sealed class LivestockPolicy
    {
        public bool Buy=true,Sell=true,UseTraction=true,Automatic=true;
        public string Species="cattle";
        public int TargetAnimals=4,MaximumSalePercent=10;
        public double MaximumFoodPerAnimal=200,MinimumFoodPerAnimal=150;
        [System.Runtime.Serialization.OptionalField] public double SavingsFraction;
        public LivestockPolicy Copy()=>(LivestockPolicy)MemberwiseClone();
        public bool Valid=>!string.IsNullOrEmpty(Species)&&TargetAnimals>=0&&TargetAnimals<=1000000&&MaximumSalePercent>=0&&MaximumSalePercent<=100&&
            PasturePolicy.Finite(MaximumFoodPerAnimal)&&MaximumFoodPerAnimal>=0&&PasturePolicy.Finite(MinimumFoodPerAnimal)&&MinimumFoodPerAnimal>=0&&
            PasturePolicy.Finite(SavingsFraction)&&SavingsFraction>=0&&SavingsFraction<=1;
        public string Stamp=>Buy+":"+Sell+":"+UseTraction+":"+Automatic+":"+Species+":"+TargetAnimals+":"+MaximumSalePercent+":"+MaximumFoodPerAnimal.ToString("R",CultureInfo.InvariantCulture)+":"+MinimumFoodPerAnimal.ToString("R",CultureInfo.InvariantCulture)+(SavingsFraction>0?":"+SavingsFraction.ToString("R",CultureInfo.InvariantCulture):"");
    }
    [Serializable] public sealed class LivestockReceipt
    {
        public int Seller,Buyer,SourceHerd,DeliveredHerd,Ordered,Delivered;
        public string Species,Status;
        public double FoodPerAnimal,Payment,Refund;
        public LivestockReceipt Copy()=>(LivestockReceipt)MemberwiseClone();
    }
    [Serializable] public sealed class TractionReceipt
    {
        public int Camp;public double AnimalYears,FarmerYears,Feed,WorkFeed,Water,CareWorkerYears,AnimalFoodForgone;
        public TractionReceipt Copy()=>(TractionReceipt)MemberwiseClone();
    }
    [Serializable] public sealed class LivestockSavingsReceipt
    {
        public int Camp;public double Target,PlantHeld;
        public LivestockSavingsReceipt Copy()=>(LivestockSavingsReceipt)MemberwiseClone();
    }
    internal sealed class LivestockOffer
    {
        internal int Seller,Buyer,Herd,Animals;internal string Species;internal double Price;internal double[] Payment;
    }
    internal sealed class DraftPlan
    {
        internal int Camp,Home;internal double Years,Animals,Feed,WorkFeed,Water,CareWorkerYears;
        internal readonly Dictionary<int,double> HerdAnimals=new Dictionary<int,double>(),HerdCounts=new Dictionary<int,double>(),WaterSources=new Dictionary<int,double>();
    }
    public static class LivestockEconomy
    {
        public static bool Enabled(WorldState w)=>w.Config.Livestock!=null&&w.Config.Agriculture!=null;
        public static LivestockPolicy Policy(Camp c)=>c.LivestockPolicy??new LivestockPolicy();
        internal static bool Eligible(Camp c)=>c.IsVillage&&c.Population>0&&CultivationEconomy.HusbandryEnabled(c);
        internal static TradePlan Attach(WorldState w,TradePlan plan)
        {
            if(!Enabled(w))return plan;if(ReferenceEquals(plan,TradePlan.Empty))plan=new TradePlan();
            var index=new PlanningIndex(w);var camps=index.Camps;var owned=w.Herds.Where(h=>h.DomesticCamp>=0&&h.Animals>0).OrderBy(h=>h.Id).GroupBy(h=>h.DomesticCamp).ToDictionary(g=>g.Key,g=>g.ToArray());
            double years=w.Config.TurnDays/w.Config.DaysPerYear;var waterReserved=new Dictionary<int,double>();var draftGains=new Dictionary<int,double>();
            foreach(var c in w.Camps.Where(Eligible).OrderBy(c=>c.Id))
            {
                var view=c.WithPrivateInventory();Trade.ApplyToPlanningCamp(view,plan);
                if(owned.TryGetValue(c.Id,out var herds))
                {
                    bool Worth(DraftPlan candidate)=>candidate!=null&&DraftBenefit(w,view,candidate)>candidate.Feed/candidate.Years+candidate.Animals*(AnnualProduct(w,view,"cattle")+w.Config.GetSpecies("cattle").GrowthRate*view.ManagedBreedingIntensity*w.Config.GetSpecies("cattle").FoodYield);
                    var draft=QuoteDraft(w,view,herds,waterReserved,index.VisibleCached(c.Player));
                    if(Policy(c).Automatic)
                    {
                        if(!Worth(draft))draft=null;
                        var future=QuoteDraft(w,view,herds,waterReserved,index.VisibleCached(c.Player),ignoreStoredFood:true);
                        if(Worth(future))
                        {
                            plan.LivestockSavings[c.Id]=future.Feed;
                            double net=DraftBenefit(w,view,future)-future.Feed/future.Years-future.Animals*(AnnualProduct(w,view,"cattle")+w.Config.GetSpecies("cattle").GrowthRate*view.ManagedBreedingIntensity*w.Config.GetSpecies("cattle").FoodYield);
                            draftGains[c.Id]=net/Math.Max(1,herds.Where(h=>h.Species=="cattle").Sum(h=>h.Animals));
                        }
                    }
                    if(draft!=null){plan.Drafts[c.Id]=draft;plan.Send(c.Id,TradeGood.Food,new[]{draft.Feed,0.0,0.0},0);foreach(var x in draft.WaterSources)waterReserved[x.Key]=(waterReserved.TryGetValue(x.Key,out double a)?a:0)+x.Value;}
                }
            }
            foreach(var saver in w.Camps.Where(Eligible).OrderBy(c=>c.Id))
            {
                var p=Policy(saver);
                if(!p.Automatic&&p.SavingsFraction>0)
                {
                    var view=saver.WithPrivateInventory();Trade.ApplyToPlanningCamp(view,plan);
                    double reserve=p.SavingsFraction*Math.Max(0,view.PlantFood);
                    if(reserve>1e-9)plan.LivestockSavings[saver.Id]=Math.Max(plan.LivestockSavings.TryGetValue(saver.Id,out double prior)?prior:0,reserve);
                }
            }
            if(!w.Config.TradeEnabled||!w.Config.TradeFoodEnabled)return plan;
            var reserved=new Dictionary<int,int>();
            foreach(var buyer in w.Camps.Where(Eligible).OrderBy(c=>c.Id))
            {
                var policy=Policy(buyer);if(!policy.Buy||policy.Automatic&&(policy.Species!="cattle"||!AgriculturalTechnology.Plough(w,buyer)||AgriculturalTechnology.OperatingFarmers(buyer)<=0||!CultivationEconomy.Footprint(w,buyer).Any(t=>w.Tiles[t].CultivationOperator==buyer.Id&&w.Tiles[t].CultivationCapital>0)))continue;
                int held=owned.TryGetValue(buyer.Id,out var buyerHerds)?buyerHerds.Where(h=>h.Species==policy.Species).Sum(h=>h.Animals):0;
                int wanted=Math.Max(0,policy.TargetAnimals-held);if(wanted==0)continue;
                var view=buyer.WithPrivateInventory();Trade.ApplyToPlanningCamp(view,plan);
                double budget=policy.Automatic?view.Food*w.Config.Livestock.FoodBudgetFraction:view.Food;
                double willing=policy.Automatic?Math.Min(policy.MaximumFoodPerAnimal,PurchaseValue(w,view,held,policy.TargetAnimals,buyerHerds??Array.Empty<Herd>(),index.VisibleCached(buyer.Player))):policy.MaximumFoodPerAnimal;
                if(willing<=0||policy.Automatic&&w.Config.Livestock.FoodBudgetFraction<=0)continue;
                double savingPrice=double.PositiveInfinity;
                if(policy.Automatic&&(buyer.FoodNeedsMetRatio<.9||buyer.Inventory.FarmTools<=0))continue;
                var partners=buyer.People.Memory.Contacts.Where(k=>!k.Moved&&camps.ContainsKey(k.Camp)&&k.Tile>=0)
                    .Select(k=>new{Camp=camps[k.Camp],Distance=w.Map.Distance(buyer.Tile,k.Tile)})
                    .Where(x=>x.Camp.SocietyId!=buyer.SocietyId&&x.Distance<=w.Config.TradeRange+CivicGovernance.ExtraTradeRange(w,buyer))
                    .OrderBy(x=>x.Distance).ThenBy(x=>x.Camp.Id).Take(w.Config.TradeRequisitionsPerCamp+CivicGovernance.ExtraTradeRequisitions(w,buyer));
                foreach(var partner in partners)
                {
                    var seller=partner.Camp;var consent=Policy(seller);
                    if(!Eligible(seller)||!consent.Sell||!owned.TryGetValue(seller.Id,out var source))continue;
                    // Private seller state is used only to construct the seller's consenting offer.
                    double price=Math.Max(consent.MinimumFoodPerAnimal,w.Config.GetSpecies(policy.Species).FoodYield);
                    if(consent.Automatic)
                    {
                        double management=HerdingTooling.Plan(w,seller,years,animalsOverride:source.Sum(h=>h.Animals)).Fulfillment;
                        var offered=source.Where(h=>h.Species==policy.Species).ToArray();double count=offered.Sum(h=>h.Animals);
                        double nutrition=count>0?offered.Sum(h=>h.Animals*h.LastNutrition)/count:0;
                        double income=AnnualProduct(w,seller,policy.Species)*Math.Pow(nutrition,w.Config.AnimalFoodNutritionExponent)*Math.Pow(management,w.Config.AnimalManagementExponent);
                        double care=AnnualGather(w)/Math.Max(1e-9,w.Config.AnimalsPerHerder);
                        double replacements=w.Config.GetSpecies(policy.Species).GrowthRate*seller.ManagedBreedingIntensity*nutrition*w.Config.GetSpecies(policy.Species).FoodYield;
                        price=Math.Max(price,Math.Max(0,income-care+replacements+(policy.Species=="cattle"&&draftGains.TryGetValue(seller.Id,out double fieldGain)?fieldGain:0))*w.Config.Livestock.TradePaybackYears);
                    }
                    if(price>willing)continue;
                    foreach(var h in source.Where(h=>h.Species==policy.Species))
                    {
                        int committed=reserved.TryGetValue(h.Id,out int r)?r:0;
                        int available=Math.Max(0,Math.Min(h.Animals-2,(int)Math.Floor(h.Animals*consent.MaximumSalePercent/100.0))-committed);
                        if(available>0)savingPrice=Math.Min(savingPrice,price);
                        int take=Math.Min(wanted,Math.Min(available,price>0?(int)Math.Min(int.MaxValue,Math.Floor(budget/price)):wanted));if(take<=0)continue;
                        double payment=take*price;double[] parts={view.PlantFood,view.AnimalFood,view.AquaticFood};double total=parts.Sum();for(int i=0;i<3;i++)parts[i]=total>0?parts[i]*payment/total:0;
                        plan.Livestock.Add(new LivestockOffer{Seller=seller.Id,Buyer=buyer.Id,Herd=h.Id,Species=h.Species,Animals=take,Price=price,Payment=parts});plan.Send(buyer.Id,TradeGood.Food,parts,0);
                        view.PlantFood-=parts[0];view.AnimalFood-=parts[1];view.AquaticFood-=parts[2];budget-=payment;wanted-=take;reserved[h.Id]=committed+take;
                        if(wanted<=0)break;
                    }
                    if(wanted<=0)break;
                }
                if(policy.Automatic&&wanted>0&&PasturePolicy.Finite(savingPrice))
                    plan.LivestockSavings[buyer.Id]=Math.Max(plan.LivestockSavings.TryGetValue(buyer.Id,out double prior)?prior:0,wanted*savingPrice/w.Config.Livestock.FoodBudgetFraction);
            }
            return plan;
        }
        private static double AnnualGather(WorldState w)=>w.Config.GatherPerPerson*w.Config.DaysPerYear/w.Config.BaseDays;
        private static double AnnualProduct(WorldState w,Camp c,string species)
            =>w.Config.AnimalFoodPerManagedAnimal*w.Config.Consumption*w.Config.DaysPerYear/w.Config.BaseDays*SubsistenceTechnology.FoodMultiplier(w,c,species);
        // Value extra field output as equivalent human field work, priced at local gathering labor.
        // This is a bounded marginal heuristic, not a promise of future realized harvest.
        private static double DraftBenefit(WorldState w,Camp c,DraftPlan draft)
        {
            var view=c.WithPrivateInventory();view.DraftRuntime=null;var footprint=CultivationEconomy.Footprint(w,c);
            var baseline=CultivationEconomy.CalculateLabor(w,view,footprint,segmentYears:draft.Years);view.DraftRuntime=draft;
            var improved=CultivationEconomy.CalculateLabor(w,view,footprint,segmentYears:draft.Years);
            double harvest=baseline.HarvestProductivity>0?Math.Max(0,AgriculturalTechnology.OperatingFarmers(c)*(improved.HarvestProductivity/baseline.HarvestProductivity-1)):0;
            double maintenance=Math.Max(0,baseline.MaintenanceFarmerWorkerYears-improved.MaintenanceFarmerWorkerYears)/draft.Years;
            // The same Farmer service can maintain and harvest; do not add both savings.
            return Math.Max(harvest,maintenance)*AnnualGather(w);
        }
        private static double PurchaseValue(WorldState w,Camp c,int held,int target,Herd[] owned,HashSet<int> visible)
        {
            if(target<=held)return 0;var cfg=w.Config.Livestock;double years=w.Config.TurnDays/w.Config.DaysPerYear;
            double farmers=Math.Min(AgriculturalTechnology.OperatingFarmers(c),c.Inventory.FarmTools*w.Config.Neolithic.FarmToolFarmerYearsPerUnit/years);
            var species=w.Config.GetSpecies("cattle");double home=Math.Max(0,1-(c.PastureRuntime?.AwayFraction??0)-(c.PastureRuntime?.TravelFraction??0));
            var supply=LocalHerdEcology.Survey(w,c.Tile,1,w.Config.TurnDays,null,visible);
            double openingWater=w.Map.Radius(c.Tile,1).Select(t=>FreshwaterAccess.Source(w,t)).Distinct().Where(visible.Contains).Sum(t=>Math.Max(0,LazyEcology.ProjectEcology(w,t,w.Days).Freshwater));
            double othersFood=owned.Where(h=>h.Species!="cattle").Sum(h=>h.Animals*w.Config.GetSpecies(h.Species).FoodConsumption*SubsistenceTechnology.ForageMultiplier(w,c,h.Species))*w.Config.TurnDays/w.Config.BaseDays;
            double othersWater=owned.Where(h=>h.Species!="cattle").Sum(h=>h.Animals*w.Config.GetSpecies(h.Species).FreshwaterConsumption)*w.Config.TurnDays/w.Config.BaseDays;
            double Net(int count)
            {
                double animals=count*cfg.SuitableFraction>=2?Math.Min(count*cfg.SuitableFraction*home,farmers*cfg.AnimalsPerFarmer):0;
                double unitFeed=species.FoodConsumption*w.Config.DaysPerYear/w.Config.BaseDays*SubsistenceTechnology.ForageMultiplier(w,c,"cattle")*(1+cfg.WorkFeedSurcharge);
                if(unitFeed>0)animals=Math.Min(animals,c.Population*w.Config.Consumption*w.Config.DaysPerYear/w.Config.BaseDays*cfg.FoodBudgetFraction/unitFeed);
                double desired=animals*species.FreshwaterConsumption*w.Config.TurnDays/w.Config.BaseDays;
                double human=c.Population*w.Config.Agriculture.AnnualDrinkingPerPerson*years;
                if(desired>0)animals*=Math.Min(1,openingWater/Math.Max(1e-12,human+desired));
                double feed=animals*unitFeed;
                double grazing=(count-animals)*species.FoodConsumption*w.Config.TurnDays/w.Config.BaseDays*SubsistenceTechnology.ForageMultiplier(w,c,"cattle");
                double water=count*species.FreshwaterConsumption*w.Config.TurnDays/w.Config.BaseDays+c.Population*w.Config.Agriculture.AnnualDrinkingPerPerson*years;
                if(grazing+othersFood>supply.NonhumanFood||water+othersWater>supply.Water)return double.NegativeInfinity;
                var draft=new DraftPlan{Camp=c.Id,Home=c.Tile,Years=years,Animals=animals};
                double care=count/Math.Max(1e-9,w.Config.AnimalsPerHerder)*AnnualGather(w);
                return DraftBenefit(w,c,draft)+(count-animals)*AnnualProduct(w,c,"cattle")-care-feed;
            }
            double benefit=Net(target)-Net(held);
            return PasturePolicy.Finite(benefit)?Math.Max(0,benefit)*cfg.TradePaybackYears/(target-held):0;
        }
        private static DraftPlan QuoteDraft(WorldState w,Camp c,Herd[] owned,Dictionary<int,double> reserved,HashSet<int> seen,bool ignoreStoredFood=false)
        {
            if(!Policy(c).UseTraction||!AgriculturalTechnology.Plough(w,c)||Policy(c).Automatic&&c.FoodNeedsMetRatio<.9||!CultivationEconomy.Footprint(w,c).Any(t=>w.Tiles[t].CultivationOperator==c.Id&&w.Tiles[t].CultivationCapital>0))return null;
            double years=w.Config.TurnDays/w.Config.DaysPerYear;var cfg=w.Config.Livestock;var cattle=owned.Where(h=>h.Species=="cattle").ToArray();
            if(cattle.Sum(h=>h.Animals)*cfg.SuitableFraction<2)return null;
            double farmers=AgriculturalTechnology.OperatingFarmers(c),home=Math.Max(0,1-(c.PastureRuntime?.AwayFraction??0)-(c.PastureRuntime?.TravelFraction??0));
            double management=HerdingTooling.Plan(w,c,years,animalsOverride:owned.Sum(h=>h.Animals)).Fulfillment;
            double animals=Math.Min(cattle.Sum(h=>h.Animals)*cfg.SuitableFraction*home*management,
                Math.Min(farmers,Math.Max(0,c.Inventory.FarmTools)*w.Config.Neolithic.FarmToolFarmerYearsPerUnit/years)*cfg.AnimalsPerFarmer);
            if(animals<=0)return null;
            var species=w.Config.GetSpecies("cattle");double baseFeed=species.FoodConsumption*years*w.Config.DaysPerYear/w.Config.BaseDays*SubsistenceTechnology.ForageMultiplier(w,c,"cattle");
            double feed=baseFeed*(1+cfg.WorkFeedSurcharge),water=species.FreshwaterConsumption*years*w.Config.DaysPerYear/w.Config.BaseDays;
            if(Policy(c).Automatic&&feed>0)animals=Math.Min(animals,c.Population*w.Config.Consumption*years*w.Config.DaysPerYear/w.Config.BaseDays*cfg.FoodBudgetFraction/feed);
            double desiredWater=animals*water;
            if(!ignoreStoredFood&&feed>0)animals=Math.Min(animals,Math.Max(0,c.PlantFood)/feed);
            var sources=w.Map.Radius(c.Tile,1).Select(t=>FreshwaterAccess.Source(w,t)).Distinct().Where(seen.Contains).OrderBy(t=>t).ToArray();
            var supply=sources.ToDictionary(t=>t,t=>Math.Max(0,LazyEcology.ProjectEcology(w,t,w.Days).Freshwater-(reserved.TryGetValue(t,out double a)?a:0)));
            // Reserve only a proportional share of actual opening water. Future recharge
            // still belongs to the ordinary horizon kernel; it is never prepaid here.
            double human=c.Population*w.Config.Agriculture.AnnualDrinkingPerPerson*years;
            double waterBudget=human+desiredWater>0?supply.Values.Sum()*desiredWater/(human+desiredWater):0;
            animals=Math.Min(animals,water>0?waterBudget/water:animals);
            if(animals<=1e-9)return null;
            var p=new DraftPlan{Camp=c.Id,Home=c.Tile,Years=years,Animals=animals,Feed=animals*feed,WorkFeed=animals*baseFeed*cfg.WorkFeedSurcharge,Water=animals*water,
                CareWorkerYears=animals/Math.Max(1e-9,w.Config.AnimalsPerHerder)*years};
            double left=animals;foreach(var h in cattle){double take=Math.Min(left,h.Animals*cfg.SuitableFraction*home*management);p.HerdAnimals[h.Id]=take;p.HerdCounts[h.Id]=h.Animals;left-=take;}
            double waterLeft=p.Water;foreach(int t in sources){double take=Math.Min(waterLeft,supply[t]);if(take>0)p.WaterSources[t]=take;waterLeft-=take;}
            return p;
        }
        internal static double Fraction(Camp c,Herd h)=>c?.DraftRuntime!=null&&c.DraftRuntime.HerdAnimals.TryGetValue(h.Id,out double animals)?Math.Min(1,animals/Math.Max(1,c.DraftRuntime.HerdCounts[h.Id])):0;
        internal static double Provision(Camp c,int herd,double requested,int animals)
            =>c?.DraftRuntime!=null&&c.DraftRuntime.HerdAnimals.TryGetValue(herd,out double n)?requested*Math.Min(1,n/Math.Max(1,animals)):0;
        internal static double Multiplier(WorldState w,Camp c,bool harvest)
        {
            if(c.DraftRuntime==null||c.DraftRuntime.Home!=c.Tile||!c.IsVillage||!Enabled(w))return 1;
            double farmers=Math.Min(AgriculturalTechnology.OperatingFarmers(c),Math.Max(0,c.Inventory.FarmTools)*w.Config.Neolithic.FarmToolFarmerYearsPerUnit/c.DraftRuntime.Years);if(farmers<=0)return 1;
            double share=Math.Min(1,c.DraftRuntime.Animals/(w.Config.Livestock.AnimalsPerFarmer*farmers));
            return 1+share*((harvest?w.Config.Livestock.HarvestMultiplier:w.Config.Livestock.MaintenanceMultiplier)-1);
        }
        private static DraftPlan Scale(DraftPlan source,double scale)
        {
            var p=new DraftPlan{Camp=source.Camp,Home=source.Home,Years=source.Years,Animals=source.Animals*scale,Feed=source.Feed*scale,WorkFeed=source.WorkFeed*scale,Water=source.Water*scale,CareWorkerYears=source.CareWorkerYears*scale};
            foreach(var x in source.HerdAnimals)p.HerdAnimals[x.Key]=x.Value*scale;
            foreach(var x in source.HerdCounts)p.HerdCounts[x.Key]=x.Value;
            foreach(var x in source.WaterSources)p.WaterSources[x.Key]=x.Value*scale;
            return p;
        }
        internal static void Open(WorldState w,TradeSettlement settlement,TurnRecord record,IReadOnlyCollection<int> abandoning=null)
        {
            foreach(var c in w.Camps){c.DraftRuntime=null;c.LivestockSavingsTarget=0;}if(!Enabled(w)||settlement==null)return;
            var camps=w.Camps.ToDictionary(c=>c.Id);var groups=w.Herds.ToDictionary(h=>h.Id);
            var ownedGroups=w.Herds.Where(h=>h.DomesticCamp>=0).GroupBy(h=>h.DomesticCamp).ToDictionary(g=>g.Key,g=>g.ToArray());
            record.Livestock=new List<LivestockReceipt>();record.Traction=new List<TractionReceipt>();
            foreach(var saving in settlement.Plan.LivestockSavings)
                if(abandoning?.Contains(saving.Key)!=true&&camps.TryGetValue(saving.Key,out var c)&&Eligible(c)&&
                    (Policy(c).Automatic&&AgriculturalTechnology.Plough(w,c)&&AgriculturalTechnology.OperatingFarmers(c)>0||
                     !Policy(c).Automatic&&Policy(c).SavingsFraction>0))c.LivestockSavingsTarget=saving.Value;
            foreach(var quoted in settlement.Plan.Drafts.Values.OrderBy(p=>p.Camp))
            {
                if(abandoning?.Contains(quoted.Camp)==true||!camps.TryGetValue(quoted.Camp,out var c)||c.Tile!=quoted.Home||!Eligible(c)||!Policy(c).UseTraction||!AgriculturalTechnology.Plough(w,c))continue;
                var owned=ownedGroups.TryGetValue(c.Id,out var local)?local:Array.Empty<Herd>();
                if(owned.Where(h=>h.Species=="cattle").Sum(h=>h.Animals)*w.Config.Livestock.SuitableFraction<2||quoted.HerdAnimals.Any(x=>!groups.TryGetValue(x.Key,out var h)||h.DomesticCamp!=c.Id||h.Species!="cattle"))continue;
                double capacity=HerdingTooling.Plan(w,c,quoted.Years,animalsOverride:owned.Sum(h=>h.Animals)).Fulfillment;
                double home=Math.Max(0,1-(c.PastureRuntime?.AwayFraction??0)-(c.PastureRuntime?.TravelFraction??0));
                double scale=Math.Min(1,Math.Min(AgriculturalTechnology.OperatingFarmers(c),c.Inventory.FarmTools*w.Config.Neolithic.FarmToolFarmerYearsPerUnit/quoted.Years)*w.Config.Livestock.AnimalsPerFarmer/quoted.Animals);
                if(quoted.Feed>0)scale=Math.Min(scale,Math.Max(0,c.PlantFood)/quoted.Feed);
                foreach(var x in quoted.HerdAnimals.Where(x=>x.Value>0))scale=Math.Min(scale,groups[x.Key].Animals*w.Config.Livestock.SuitableFraction*capacity*home/x.Value);
                foreach(var x in quoted.WaterSources.Where(x=>x.Value>0))scale=Math.Min(scale,Math.Max(0,LazyEcology.ProjectEcology(w,x.Key,w.Days).Freshwater)/x.Value);
                if(scale<=1e-9)continue;
                var p=Scale(quoted,scale);
                c.PlantFood-=p.Feed;c.DraftRuntime=p;
                foreach(var source in p.WaterSources){var v=LazyEcology.MaterializeEcology(w,source.Key,w.Days);v.Freshwater=Math.Max(0,v.Freshwater-source.Value);v.Commit(w.Tiles[source.Key]);record.Transfers.Add(new Transfer{Tile=source.Key,Entity=c.Id,Kind="Draft provisioning",Freshwater=source.Value});}
                record.Traction.Add(new TractionReceipt{Camp=c.Id,AnimalYears=p.Animals*p.Years,FarmerYears=p.Animals*p.Years/w.Config.Livestock.AnimalsPerFarmer,Feed=p.Feed,WorkFeed=p.WorkFeed,Water=p.Water,CareWorkerYears=p.CareWorkerYears});
            }
            for(int i=0;i<settlement.Plan.Livestock.Count;i++)
            {
                var a=settlement.Plan.Livestock[i];var r=new LivestockReceipt{Seller=a.Seller,Buyer=a.Buyer,SourceHerd=a.Herd,Species=a.Species,Ordered=a.Animals,FoodPerAnimal=a.Price,Status="Payment failed"};record.Livestock.Add(r);
                if(!camps.TryGetValue(a.Buyer,out var c)||!camps.ContainsKey(a.Seller)||!groups.TryGetValue(a.Herd,out var h)||h.DomesticCamp!=a.Seller||h.Species!=a.Species||c.PlantFood+1e-8<a.Payment[0]||c.AnimalFood+1e-8<a.Payment[1]||c.AquaticFood+1e-8<a.Payment[2])continue;
                c.PlantFood-=a.Payment[0];c.AnimalFood-=a.Payment[1];c.AquaticFood-=a.Payment[2];settlement.LivestockEscrow[i]=(double[])a.Payment.Clone();r.Status="Funded";
            }
        }
        internal static void Close(WorldState w,TradeSettlement settlement,TurnRecord record,ResolutionMetrics metrics=null)
        {
            if(settlement==null||!Enabled(w))return;var camps=w.Camps.ToDictionary(c=>c.Id);var herds=w.Herds.ToDictionary(h=>h.Id);var reports=record.Demographics.ToDictionary(d=>d.Camp);var emptied=new HashSet<int>();
            foreach(int i in settlement.LivestockEscrow.Keys.OrderBy(i=>i).ToArray())
            {
                var a=settlement.Plan.Livestock[i];var escrow=settlement.LivestockEscrow[i];var r=record.Livestock[i];int delivered=0;
                if(camps.TryGetValue(a.Buyer,out var buyer)&&Eligible(buyer)&&camps.TryGetValue(a.Seller,out var seller)&&Eligible(seller)&&herds.TryGetValue(a.Herd,out var h)&&h.DomesticCamp==a.Seller&&h.Species==a.Species)
                {
                    delivered=Math.Min(a.Animals,Math.Max(0,h.Animals));
                    if(delivered>0)
                    {
                        double fraction=(double)delivered/h.Animals;
                        var moved=new Herd{Id=w.NextId++,DomesticCamp=buyer.Id,OwnerSociety=buyer.SocietyId,Tile=buyer.Tile,Species=h.Species,Animals=delivered,Capacity=h.Capacity,
                            GrowthRemainder=h.GrowthRemainder*fraction,DeathRemainder=h.DeathRemainder*fraction,DeficitTurns=h.DeficitTurns,DeficitSeverity=h.DeficitSeverity,
                            LastNutrition=h.LastNutrition,LastFoodNutrition=h.LastFoodNutrition,LastWaterNutrition=h.LastWaterNutrition,ManagementFulfillment=h.ManagementFulfillment,NutritionInitialized=h.NutritionInitialized};
                        h.Animals-=delivered;if(h.Animals==0)emptied.Add(h.Id);h.GrowthRemainder*=1-fraction;h.DeathRemainder*=1-fraction;w.Herds.Add(moved);r.DeliveredHerd=moved.Id;
                        if(metrics?.EconomicCapture==true)metrics.EconomicTransfers.Add(new Dictionary<string,object>(StringComparer.Ordinal)
                        {["kind"]="fission-herd",["phase"]="after-final-trade",["sourceCamp"]=seller.Id,["destinationCamp"]=buyer.Id,
                            ["parentHerdId"]=h.Id,["childHerdId"]=moved.Id,["animals"]=delivered});
                        double ratio=(double)delivered/a.Animals;seller.PlantFood+=escrow[0]*ratio;seller.AnimalFood+=escrow[1]*ratio;seller.AquaticFood+=escrow[2]*ratio;
                        if(reports.TryGetValue(seller.Id,out var sellerReport)){sellerReport.TradeFood+=delivered*a.Price;sellerReport.FinalReserves+=delivered*a.Price;}
                        ContactKnowledge.RecordTrade(w,buyer.People,seller);ContactKnowledge.RecordTrade(w,seller.People,buyer);
                    }
                }
                double refund=1-(double)delivered/a.Animals;
                if(camps.TryGetValue(a.Buyer,out var payer)){payer.PlantFood+=escrow[0]*refund;payer.AnimalFood+=escrow[1]*refund;payer.AquaticFood+=escrow[2]*refund;if(reports.TryGetValue(payer.Id,out var d)){d.TradeFood+=escrow.Sum()*refund;d.FinalReserves+=escrow.Sum()*refund;}}
                r.Delivered=delivered;r.Payment=delivered*a.Price;r.Refund=escrow.Sum()*refund;r.Status=delivered==a.Animals?"Delivered":delivered>0?"Partial delivery":"Delivery failed";settlement.LivestockEscrow.Remove(i);
            }
            if(emptied.Count>0)w.Herds.RemoveAll(h=>emptied.Contains(h.Id));
            record.LivestockSavings=w.Camps.Where(c=>c.LivestockSavingsTarget>0).OrderBy(c=>c.Id).Select(c=>new LivestockSavingsReceipt{Camp=c.Id,Target=c.LivestockSavingsTarget,PlantHeld=Math.Min(c.LivestockSavingsTarget,Math.Max(0,c.PlantFood))}).ToList();
        }
        internal static void Validate(WorldState w)
        {
            foreach(var c in w.Camps)if(c.LivestockPolicy!=null&&(!c.LivestockPolicy.Valid||!w.Config.Species.Any(s=>s.Id==c.LivestockPolicy.Species)))throw new InvalidOperationException("Invalid livestock policy.");
        }
    }
}
