using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;

namespace Anthropocene.Simulation
{
    // Shared physical counterfactual for immigration and fission
    // (Docs/UnifiedSocialRelocationContract-v0.2.md).  Authoritative state stays in
    // Camp, PopulationLedger, inventory, herds and the demographic ledgers; every
    // type in this file is a transient read-only forecast or a pure calculation.
    //
    // Temporal abstraction: one bounded turn-horizon service envelope.  The
    // forecast does not advance the economy, ecology or demographic integrator.
    // It reads one cached local physical-capacity projection per settlement, caps
    // it by the workforce in the counterfactual, runs the bounded material recipe
    // forecast, and analytically integrates constant hazard bands.  Candidate work
    // is O(recipes + workforce roles); local ecology/source discovery is cached per
    // settlement or performed once for the selected daughter site.

    public enum SocialRelocationDestination { ExistingSettlement, NewDaughter }

    // Transient, typed ecological envelope for a prospective founding site.
    // These are uncapped physical supplies over the turn horizon, before the
    // daughter's transferred workforce and accessibility limits are applied.
    // Herd coverage is kept separate from human food so pasture can constrain a
    // pastoral move without becoming edible plant food.
    internal readonly struct SocialNewSiteCapacity
    {
        internal readonly double RepeatableLandFood, AquaticFood, ManagedLandFood;
        internal readonly double HerdForageCoverage, HerdWaterCoverage;
        internal SocialNewSiteCapacity(double repeatableLandFood, double aquaticFood,
            double managedLandFood = 0, double herdForageCoverage = 1,
            double herdWaterCoverage = 1)
        {
            RepeatableLandFood = Math.Max(0, repeatableLandFood);
            AquaticFood = Math.Max(0, aquaticFood);
            ManagedLandFood = Math.Max(0, managedLandFood);
            HerdForageCoverage = Numbers.Clamp(herdForageCoverage, 0, 1);
            HerdWaterCoverage = Numbers.Clamp(herdWaterCoverage, 0, 1);
        }
        internal double TerrestrialFood => RepeatableLandFood + ManagedLandFood;
        internal double HumanFood => TerrestrialFood + AquaticFood;
    }

    [Flags]
    public enum SocialForecastConfidence
    {
        None = 0,
        LocalPhysicalCapacity = 1,
        WorkforceBound = 2,
        FiniteStocks = 4,
        CommittedTrade = 8,
        MaterialInputs = 16,
        NewSiteEstimate = 32,
        WaterObserved = 64
    }

    // Future-only opportunity contract.  Every ceiling is a count of positions.
    // A position is credible only up to the minimum of demand, funding, tools,
    // inputs and workplace capacity, after filled and reserved positions.  Output
    // terms are physical additions per matched worker; preference is not aggregate
    // welfare and has zero weight in current Neolithic gameplay.
    public sealed class EmploymentOpportunityRecord
    {
        public readonly string Role;
        public readonly int Demand, Funding, ToolCapacity, InputCapacity, WorkplaceCapacity, Filled, Reserved;
        public readonly double PreferencePerWorker, FoodPerWorker, ClothingPerWorker, ShelterPeoplePerWorker, VerifiedSurplusPerWorker;
        public EmploymentOpportunityRecord(string role, int demand, int funding, int toolCapacity, int inputCapacity,
            int workplaceCapacity, int filled = 0, int reserved = 0, double preferencePerWorker = 0,
            double foodPerWorker = 0, double clothingPerWorker = 0, double shelterPeoplePerWorker = 0,
            double verifiedSurplusPerWorker = 0)
        {
            Role = role ?? ""; Demand = demand; Funding = funding; ToolCapacity = toolCapacity;
            InputCapacity = inputCapacity; WorkplaceCapacity = workplaceCapacity; Filled = filled; Reserved = reserved;
            PreferencePerWorker = preferencePerWorker; FoodPerWorker = foodPerWorker;
            ClothingPerWorker = clothingPerWorker; ShelterPeoplePerWorker = shelterPeoplePerWorker;
            VerifiedSurplusPerWorker = verifiedSurplusPerWorker;
        }
    }

    public sealed class EmploymentOpportunityRequest
    {
        public readonly int SourceCamp, DestinationCamp, Movers;
        public readonly SocialRelocationDestination DestinationKind;
        public readonly IReadOnlyDictionary<string, int> QualifiedWorkers;
        public readonly IReadOnlyDictionary<string, int> PendingReservations;
        public EmploymentOpportunityRequest(int sourceCamp, int destinationCamp, int movers,
            SocialRelocationDestination destinationKind, IReadOnlyDictionary<string, int> qualifiedWorkers,
            IReadOnlyDictionary<string, int> pendingReservations = null)
        {
            SourceCamp = sourceCamp; DestinationCamp = destinationCamp; Movers = Math.Max(0, movers);
            DestinationKind = destinationKind;
            QualifiedWorkers = qualifiedWorkers ?? new Dictionary<string, int>();
            PendingReservations = pendingReservations ?? new Dictionary<string, int>();
        }
    }

    public interface IEmploymentOpportunityProvider
    {
        IReadOnlyList<EmploymentOpportunityRecord> Opportunities(EmploymentOpportunityRequest request);
    }

    public sealed class NeutralEmploymentOpportunityProvider : IEmploymentOpportunityProvider
    {
        public static readonly NeutralEmploymentOpportunityProvider Instance = new NeutralEmploymentOpportunityProvider();
        private static readonly EmploymentOpportunityRecord[] Empty = Array.Empty<EmploymentOpportunityRecord>();
        private NeutralEmploymentOpportunityProvider() { }
        public IReadOnlyList<EmploymentOpportunityRecord> Opportunities(EmploymentOpportunityRequest request) => Empty;
    }

    public sealed class EmploymentOpportunityMatch
    {
        public readonly int Matched;
        public readonly double Preference, Food, Clothing, ShelterPeople, VerifiedSurplus;
        public readonly IReadOnlyDictionary<string, int> Reservations;
        internal EmploymentOpportunityMatch(int matched, double preference, double food, double clothing,
            double shelterPeople, double verifiedSurplus, IReadOnlyDictionary<string, int> reservations)
        {
            Matched = matched; Preference = preference; Food = food; Clothing = clothing;
            ShelterPeople = shelterPeople; VerifiedSurplus = verifiedSurplus; Reservations = reservations;
        }
        public static readonly EmploymentOpportunityMatch Zero = new EmploymentOpportunityMatch(0, 0, 0, 0, 0, 0,
            new Dictionary<string, int>());

        internal static EmploymentOpportunityMatch Combine(EmploymentOpportunityMatch left,
            EmploymentOpportunityMatch right)
        {
            left = left ?? Zero; right = right ?? Zero;
            if (left.Matched == 0) return right;
            if (right.Matched == 0) return left;
            var reservations = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var pair in left.Reservations.Concat(right.Reservations))
                reservations[pair.Key] = (reservations.TryGetValue(pair.Key, out int prior) ? prior : 0) + pair.Value;
            return new EmploymentOpportunityMatch(left.Matched + right.Matched,
                left.Preference + right.Preference, left.Food + right.Food,
                left.Clothing + right.Clothing, left.ShelterPeople + right.ShelterPeople,
                left.VerifiedSurplus + right.VerifiedSurplus, reservations);
        }

        // Exact inverse of Combine for one constituent match.  Joint migration
        // forecasting aggregates all arrivals at an endpoint once, then removes
        // the candidate's own contribution for its X0 counterfactual.  Match
        // fields are additive here (Preference is already the per-request value
        // emitted by Match), so this remains O(bounded roles) and avoids rescanning
        // every other incoming flow for each candidate.
        internal static EmploymentOpportunityMatch Subtract(EmploymentOpportunityMatch total,
            EmploymentOpportunityMatch part)
        {
            total = total ?? Zero; part = part ?? Zero;
            if (part.Matched == 0) return total;
            int matched = total.Matched - part.Matched;
            if (matched <= 0) return Zero;
            var reservations = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var pair in total.Reservations)
            {
                part.Reservations.TryGetValue(pair.Key, out int removed);
                int remaining = pair.Value - removed;
                if (remaining > 0) reservations[pair.Key] = remaining;
            }
            return new EmploymentOpportunityMatch(matched,
                total.Preference - part.Preference, total.Food - part.Food,
                total.Clothing - part.Clothing, total.ShelterPeople - part.ShelterPeople,
                total.VerifiedSurplus - part.VerifiedSurplus, reservations);
        }
    }

    public static class EmploymentOpportunityMatcher
    {
        private static int Nonnegative(int value) => Math.Max(0, value);
        private static double FiniteNonnegative(double value)
            => double.IsNaN(value) || double.IsInfinity(value) ? 0 : Math.Max(0, value);

        // Pure deterministic matching.  Roles are canonical and a worker can fill
        // at most one position even if a provider emits duplicate records.
        public static EmploymentOpportunityMatch Match(IEmploymentOpportunityProvider provider,
            EmploymentOpportunityRequest request)
        {
            provider = provider ?? NeutralEmploymentOpportunityProvider.Instance;
            var records = provider.Opportunities(request) ?? Array.Empty<EmploymentOpportunityRecord>();
            if (records.Count == 0 || request.Movers <= 0) return EmploymentOpportunityMatch.Zero;
            var qualified = request.QualifiedWorkers.ToDictionary(p => p.Key, p => Nonnegative(p.Value), StringComparer.Ordinal);
            var reservations = new Dictionary<string, int>(StringComparer.Ordinal);
            int total = 0; double preference = 0, food = 0, clothing = 0, shelter = 0, surplus = 0;
            foreach (var record in records.Where(r => r != null).OrderBy(r => r.Role, StringComparer.Ordinal))
            {
                string role = record.Role ?? "";
                qualified.TryGetValue(role, out int workers);
                request.PendingReservations.TryGetValue(role, out int pending);
                int capacity = new[] { record.Demand, record.Funding, record.ToolCapacity, record.InputCapacity, record.WorkplaceCapacity }.Min();
                int available = Math.Max(0, capacity - Nonnegative(record.Filled) - Nonnegative(record.Reserved) - Nonnegative(pending));
                int matched = Math.Min(Math.Min(workers, available), request.Movers - total);
                if (matched <= 0) continue;
                qualified[role] = workers - matched; total += matched;
                reservations[role] = (reservations.TryGetValue(role, out int prior) ? prior : 0) + matched;
                preference += matched * FiniteNonnegative(record.PreferencePerWorker);
                food += matched * FiniteNonnegative(record.FoodPerWorker);
                clothing += matched * FiniteNonnegative(record.ClothingPerWorker);
                shelter += matched * FiniteNonnegative(record.ShelterPeoplePerWorker);
                surplus += matched * FiniteNonnegative(record.VerifiedSurplusPerWorker);
                if (total == request.Movers) break;
            }
            return total == 0 ? EmploymentOpportunityMatch.Zero
                : new EmploymentOpportunityMatch(total, preference / request.Movers, food, clothing, shelter, surplus, reservations);
        }
    }

    // Immutable service envelope.  QoL is the forecast of the existing experienced
    // welfare function; mortality inputs and hazards remain explicit and separate.
    public sealed class SocialServiceForecast
    {
        public readonly int Camp, Population;
        public readonly double HorizonYears, FoodAvailable, FoodNeed, Nutrition;
        public readonly double ClothingAvailable, ClothingNeed, ClothingCoverage;
        public readonly double ShelterCapacity, HousingCoverage, WaterCoverage;
        public readonly double QoL, MortalityRisk, PersonYears, EndPopulation;
        public readonly double BirthRate, MortalityRate, ExposureRate, CrowdingRate, DiseaseRate, StarvationRate;
        public readonly double ExposureDeaths, CrowdingDeaths, DiseaseDeaths, StarvationDeaths;
        public readonly double PlantFoodProduction, AnimalFoodProduction, AquaticFoodProduction;
        public readonly double RenewableFoodRatio, RenewableFoodCoverage, RenewableClothingCoverage, Stability;
        public readonly double HerdForageCoverage, HerdWaterCoverage;
        public readonly SocialForecastConfidence Confidence;
        public SocialServiceForecast(int camp, int population, double horizonYears, double foodAvailable, double foodNeed,
            double nutrition, double clothingAvailable, double clothingNeed, double clothingCoverage,
            double shelterCapacity, double housingCoverage, double waterCoverage, double qoL, double mortalityRisk,
            double personYears, double endPopulation, double birthRate, double mortalityRate, double exposureRate,
            double crowdingRate, double diseaseRate, double starvationRate, double exposureDeaths,
            double crowdingDeaths, double diseaseDeaths, double starvationDeaths, double plantFoodProduction,
            double animalFoodProduction, double aquaticFoodProduction, double renewableFoodRatio,
            double renewableFoodCoverage, double renewableClothingCoverage, double stability,
            double herdForageCoverage, double herdWaterCoverage, SocialForecastConfidence confidence)
        {
            Camp = camp; Population = population; HorizonYears = horizonYears; FoodAvailable = foodAvailable;
            FoodNeed = foodNeed; Nutrition = nutrition; ClothingAvailable = clothingAvailable; ClothingNeed = clothingNeed;
            ClothingCoverage = clothingCoverage; ShelterCapacity = shelterCapacity; HousingCoverage = housingCoverage;
            WaterCoverage = waterCoverage; QoL = qoL; MortalityRisk = mortalityRisk; PersonYears = personYears;
            EndPopulation = endPopulation; BirthRate = birthRate; MortalityRate = mortalityRate;
            ExposureRate = exposureRate; CrowdingRate = crowdingRate; DiseaseRate = diseaseRate;
            StarvationRate = starvationRate; ExposureDeaths = exposureDeaths; CrowdingDeaths = crowdingDeaths;
            DiseaseDeaths = diseaseDeaths; StarvationDeaths = starvationDeaths;
            PlantFoodProduction = plantFoodProduction; AnimalFoodProduction = animalFoodProduction;
            AquaticFoodProduction = aquaticFoodProduction; RenewableFoodRatio = renewableFoodRatio;
            RenewableFoodCoverage = renewableFoodCoverage; RenewableClothingCoverage = renewableClothingCoverage;
            Stability = stability; HerdForageCoverage = herdForageCoverage;
            HerdWaterCoverage = herdWaterCoverage; Confidence = confidence;
        }

        public static SocialServiceForecast Empty(int camp, double years)
            => new SocialServiceForecast(camp: camp, population: 0, horizonYears: years,
                foodAvailable: 0, foodNeed: 0, nutrition: 1,
                clothingAvailable: 0, clothingNeed: 0, clothingCoverage: 1,
                shelterCapacity: 0, housingCoverage: 1, waterCoverage: 1,
                qoL: 0, mortalityRisk: 0, personYears: 0, endPopulation: 0,
                birthRate: 0, mortalityRate: 0, exposureRate: 0, crowdingRate: 0,
                diseaseRate: 0, starvationRate: 0, exposureDeaths: 0, crowdingDeaths: 0,
                diseaseDeaths: 0, starvationDeaths: 0, plantFoodProduction: 0,
                animalFoodProduction: 0, aquaticFoodProduction: 0, renewableFoodRatio: 1,
                renewableFoodCoverage: 1, renewableClothingCoverage: 1, stability: 1,
                herdForageCoverage: 1, herdWaterCoverage: 1,
                confidence: SocialForecastConfidence.None);
    }

    public sealed class SocialRelocationPolicy
    {
        public readonly double MoverThreshold, AggregateThreshold, SourceHarmTolerance, IncumbentHarmTolerance;
        public readonly double WelfareWeight, MortalityWeight, JobWeight, PrivateCost, RealCost;
        public SocialRelocationPolicy(double moverThreshold, double aggregateThreshold, double sourceHarmTolerance,
            double incumbentHarmTolerance, double mortalityWeight = 1, double jobWeight = 0,
            double privateCost = 0, double realCost = 0, double welfareWeight = 1)
        {
            MoverThreshold = moverThreshold; AggregateThreshold = aggregateThreshold;
            SourceHarmTolerance = sourceHarmTolerance; IncumbentHarmTolerance = incumbentHarmTolerance;
            WelfareWeight = welfareWeight; MortalityWeight = mortalityWeight; JobWeight = jobWeight;
            PrivateCost = privateCost; RealCost = realCost;
        }
    }

    public sealed class SocialRelocationEvaluation
    {
        public readonly SocialRelocationDestination DestinationKind;
        public readonly SocialServiceForecast SourceNoMove, SourceAfter, DestinationNoMove, DestinationAfter;
        public readonly double MoverUtilityChange, SourceUtilityChange, IncumbentUtilityChange, AggregateWelfareChange;
        public readonly double MoverUtilityBefore, MoverUtilityAfter;
        public readonly bool MoverPass, AggregatePass, SourcePass, IncumbentPass, Accepted;
        public readonly EmploymentOpportunityMatch Opportunity;
        // True when the mover gate was decided by an exact utility upper bound
        // (SocialRelocationEvaluator.BoundRejected); destination forecasts are null.
        public bool BoundPruned { get; internal set; }
        internal SocialRelocationEvaluation(SocialRelocationDestination destinationKind,
            SocialServiceForecast sourceNoMove, SocialServiceForecast sourceAfter,
            SocialServiceForecast destinationNoMove, SocialServiceForecast destinationAfter,
            double moverUtilityChange, double sourceUtilityChange, double incumbentUtilityChange,
            double aggregateWelfareChange, double moverUtilityBefore, double moverUtilityAfter,
            bool moverPass, bool aggregatePass, bool sourcePass, bool incumbentPass,
            EmploymentOpportunityMatch opportunity)
        {
            DestinationKind = destinationKind; SourceNoMove = sourceNoMove; SourceAfter = sourceAfter;
            DestinationNoMove = destinationNoMove; DestinationAfter = destinationAfter;
            MoverUtilityChange = moverUtilityChange; SourceUtilityChange = sourceUtilityChange;
            IncumbentUtilityChange = incumbentUtilityChange; AggregateWelfareChange = aggregateWelfareChange;
            MoverUtilityBefore = moverUtilityBefore; MoverUtilityAfter = moverUtilityAfter;
            MoverPass = moverPass; AggregatePass = aggregatePass; SourcePass = sourcePass;
            IncumbentPass = incumbentPass; Accepted = moverPass && aggregatePass && sourcePass && incumbentPass;
            Opportunity = opportunity ?? EmploymentOpportunityMatch.Zero;
        }
    }

    public static class SocialRelocationEvaluator
    {
        // A candidate whose mover utility upper bound already misses the mover
        // threshold. The exact evaluation would reject it on the mover gate; the
        // destination forecasts are not built, so the destination and aggregate
        // gates are reported as not evaluated (passing) and MoverUtilityChange is
        // the bound itself, which is below the threshold exactly as the true value.
        internal static SocialRelocationEvaluation BoundRejected(SocialRelocationDestination kind,
            SocialServiceForecast sourceNoMove, SocialServiceForecast sourceAfter, SocialRelocationPolicy policy,
            double moverBound, EmploymentOpportunityMatch opportunity)
        {
            double before = Utility(sourceNoMove, policy, 0);
            double source = Utility(sourceAfter, policy, 0) - before;
            const double tolerance = 1e-12;
            return new SocialRelocationEvaluation(kind, sourceNoMove, sourceAfter, null, null,
                moverBound, source, 0, 0, before, moverBound + before, false, true,
                source + tolerance >= -policy.SourceHarmTolerance, true, opportunity) { BoundPruned = true };
        }

        // Upper bound on the mover's utility change given an upper bound on the
        // destination's utility (before private cost).
        internal static double MoverBound(SocialServiceForecast sourceNoMove, SocialRelocationPolicy policy,
            double destinationUtilityBound)
            => destinationUtilityBound - policy.PrivateCost - Utility(sourceNoMove, policy, 0);

        private static double Utility(SocialServiceForecast forecast, SocialRelocationPolicy policy, double jobPreference)
            => policy.WelfareWeight * forecast.QoL - policy.MortalityWeight * forecast.MortalityRisk
                + policy.JobWeight * jobPreference;

        // Pure shared acceptance rule.  The mover's X0 is the source no-move
        // envelope; source stayers and receiver incumbents compare their own X1
        // and X0 envelopes.  Aggregate welfare contains only forecast experienced
        // QoL, verified surplus and a real cost paid once; job preference never
        // appears in aggregate benefit.
        public static SocialRelocationEvaluation Evaluate(SocialRelocationDestination kind,
            SocialServiceForecast sourceNoMove, SocialServiceForecast sourceAfter,
            SocialServiceForecast destinationNoMove, SocialServiceForecast destinationAfter,
            SocialRelocationPolicy policy, EmploymentOpportunityMatch opportunity = null,
            double sourceForegoneJobPreference = 0)
        {
            opportunity = opportunity ?? EmploymentOpportunityMatch.Zero;
            double before = Utility(sourceNoMove, policy, sourceForegoneJobPreference);
            double after = Utility(destinationAfter, policy, opportunity.Preference) - policy.PrivateCost;
            double mover = after - before;
            double source = Utility(sourceAfter, policy, 0) - Utility(sourceNoMove, policy, 0);
            double incumbent = kind == SocialRelocationDestination.NewDaughter ? 0
                : Utility(destinationAfter, policy, 0) - Utility(destinationNoMove, policy, 0);
            double initial = sourceNoMove.Population + (kind == SocialRelocationDestination.ExistingSettlement ? destinationNoMove.Population : 0);
            double horizon = Math.Max(1e-12, sourceNoMove.HorizonYears);
            double beforeWelfare = sourceNoMove.PersonYears * sourceNoMove.QoL
                + (kind == SocialRelocationDestination.ExistingSettlement ? destinationNoMove.PersonYears * destinationNoMove.QoL : 0);
            double afterWelfare = sourceAfter.PersonYears * sourceAfter.QoL + destinationAfter.PersonYears * destinationAfter.QoL;
            double aggregate = initial > 0
                ? (afterWelfare - beforeWelfare + opportunity.VerifiedSurplus - policy.RealCost) / (horizon * initial)
                : 0;
            const double tolerance = 1e-12;
            bool moverPass = mover + tolerance >= policy.MoverThreshold;
            bool aggregatePass = aggregate + tolerance >= policy.AggregateThreshold;
            bool sourcePass = source + tolerance >= -policy.SourceHarmTolerance;
            bool incumbentPass = kind == SocialRelocationDestination.NewDaughter
                || incumbent + tolerance >= -policy.IncumbentHarmTolerance;
            return new SocialRelocationEvaluation(kind, sourceNoMove, sourceAfter, destinationNoMove, destinationAfter,
                mover, source, incumbent, aggregate, before, after, moverPass, aggregatePass, sourcePass,
                incumbentPass, opportunity);
        }
    }

    public sealed class WorkforceTransfer
    {
        public readonly PopulationLedger Stayers, Movers;
        public readonly IReadOnlyDictionary<string, int> MoverComposition;
        private WorkforceTransfer(PopulationLedger stayers, PopulationLedger movers, IReadOnlyDictionary<string, int> composition)
        { Stayers = stayers; Movers = movers; MoverComposition = composition; }

        public static PopulationLedger Copy(PopulationLedger ledger)
        {
            var copy = new PopulationLedger();
            if (ledger?.Assignments != null)
                copy.Assignments = ledger.Assignments.Where(a => a != null && a.Population > 0)
                    .Select(a => new PopulationAssignment { Role = a.Role, Population = a.Population }).ToList();
            return copy;
        }

        // Same largest-remainder rule previously local to fission and used by
        // ApplyCasualties.  The mover ledger is retained so immigration does not
        // silently destroy assigned workforce composition.
        public static WorkforceTransfer Split(PopulationLedger ledger, int residents, int take,
            bool daughterFarmersBecomeGatherers = false)
        {
            if (residents < 0 || take < 0 || take > residents) throw new ArgumentException("Invalid workforce transfer.");
            var source = Copy(ledger); source.Normalize(residents);
            var roles = source.Assignments.OrderBy(a => a.Role, StringComparer.Ordinal).ToArray();
            var counts = new[] { source.Gatherers(residents) }.Concat(roles.Select(a => a.Population)).ToArray();
            long total = counts.Sum(c => (long)c);
            var share = counts.Select(c => total <= 0 ? 0 : (int)(take * (long)c / total)).ToArray();
            int remainder = take - share.Sum();
            foreach (int i in Enumerable.Range(0, counts.Length)
                .OrderByDescending(i => total <= 0 ? 0 : take * (long)counts[i] % total).ThenBy(i => i))
                if (remainder > 0 && share[i] < counts[i]) { share[i]++; remainder--; }
            var movers = new PopulationLedger();
            var composition = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                [WorkforceRoles.Gatherer] = share[0]
            };
            for (int i = 0; i < roles.Length; i++)
            {
                int moved = share[i + 1]; roles[i].Population -= moved;
                string role = daughterFarmersBecomeGatherers && (roles[i].Role == WorkforceRoles.Farmer || roles[i].Role == WorkforceRoles.Steward)
                    ? WorkforceRoles.Gatherer : roles[i].Role;
                if (moved <= 0) continue;
                composition[role] = (composition.TryGetValue(role, out int prior) ? prior : 0) + moved;
                if (role != WorkforceRoles.Gatherer)
                    movers.Assignments.Add(new PopulationAssignment { Role = role, Population = moved });
            }
            source.Normalize(residents - take); movers.Normalize(take);
            return new WorkforceTransfer(source, movers, composition);
        }

        public static PopulationLedger Merge(PopulationLedger residents, PopulationLedger arrivals, int finalPopulation)
        {
            var result = Copy(residents);
            foreach (var assignment in arrivals?.Assignments ?? new List<PopulationAssignment>())
            {
                var existing = result.Assignments.FirstOrDefault(a => a.Role == assignment.Role);
                if (existing == null) result.Assignments.Add(new PopulationAssignment { Role = assignment.Role, Population = assignment.Population });
                else existing.Population += assignment.Population;
            }
            result.Normalize(finalPopulation); return result;
        }
    }

    // Counterfactual camp view plus optional new-site capacity.  Views always own
    // their inventory and workforce; no forecast may mutate the authoritative camp.
    internal sealed class SocialSettlementState
    {
        internal Camp Origin, View;
        internal Func<int,Camp> CompetingView;
        internal Camp AdditionalCompetitor;
        internal EmploymentOpportunityMatch SharedFoodOpportunity;
        internal double? SharedPlant;
        internal double DeficitYears, WaterCoverage, DensityPopulationOffset;
        internal double ManagedAnimalFraction = 1;
        internal bool NewSite;
        internal SocialNewSiteCapacity SiteCapacity;
        internal SocialForecastConfidence Confidence;
    }

    internal sealed class SocialRelocationForecastCache
    {
        private sealed class Capacity
        {
            internal bool Cultivation, Husbandry;
            internal double ForageSupply, TerrestrialSupply, ManagedHumanFoodDisplaced;
            internal double ManagedAnimalFood, HarvestProductivity;
            internal int ReservedHerders;
            internal KnownMaterialSource[] Sources;
            internal CraftRecipe[] Recipes;
            internal double FixedHousingNow, FixedHousingEnd;
            internal double SourceStone, SourceClay, SourceWood;
            internal CraftRecipe ClothRecipe, AnimalFabricRecipe, HousingRecipe, LightHousingRecipe;
        }

        private static void PopulateCapacityMetadata(Capacity cap)
        {
            double stone = 0, clay = 0, wood = 0;
            var sources = cap.Sources;
            if (sources != null && sources.Length > 0)
            {
                // Exact match to Material -> GroupBy(Id) -> Sum(Max(0, Available)): duplicate IDs are summed identically.
                for (int i = 0; i < sources.Length; i++)
                {
                    var s = sources[i];
                    if (s == null) continue;
                    double avail = Math.Max(0, s.Available);
                    if (s.Material == MaterialId.Stone) stone += avail;
                    else if (s.Material == MaterialId.Clay) clay += avail;
                    else if (s.Material == MaterialId.Wood) wood += avail;
                }
            }
            cap.SourceStone = stone;
            cap.SourceClay = clay;
            cap.SourceWood = wood;

            var recipes = cap.Recipes;
            if (recipes != null)
            {
                for (int i = 0; i < recipes.Length; i++)
                {
                    var r = recipes[i];
                    if (r == null) continue;
                    if (r.Good == CraftGood.Cloth) cap.ClothRecipe = r;
                    else if (r.Good == CraftGood.AnimalFabric) cap.AnimalFabricRecipe = r;
                    else if (r.Good == CraftGood.Housing) cap.HousingRecipe = r;
                    else if (r.Good == CraftGood.LightHousing) cap.LightHousingRecipe = r;
                }
            }
        }

        private static readonly FieldInfo[] InventoryFields = typeof(CampInventory).GetFields()
            .Where(f => f.FieldType == typeof(double)).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();
        private readonly WorldState world;
        private readonly SharedRelocationFood sharedFood;
        private readonly Dictionary<int, Lazy<Capacity>> capacity = new Dictionary<int, Lazy<Capacity>>();
        private readonly Dictionary<int, Lazy<SocialServiceForecast>> baseline = new Dictionary<int, Lazy<SocialServiceForecast>>();
        private readonly Dictionary<(int Parent, int Tile, int Population, long LandBits, long AquaticBits,
            long ManagedBits), Capacity> newSiteCapacity
            = new Dictionary<(int Parent, int Tile, int Population, long LandBits, long AquaticBits,
                long ManagedBits), Capacity>();
        private readonly Dictionary<int, int> densityOffsets;
        private long forecasts, hits, builds;
        internal long Forecasts => Interlocked.Read(ref forecasts);
        internal long CacheHits => Interlocked.Read(ref hits);
        internal long Builds => Interlocked.Read(ref builds);

        internal SocialRelocationForecastCache(WorldState world, IEnumerable<Camp> camps)
        {
            this.world = world;
            sharedFood=world.Config.SharedRelocationFoodEnabled?new SharedRelocationFood(world):null;
            densityOffsets = world.Hunters.GroupBy(h => h.SourceCamp)
                .ToDictionary(g => g.Key, g => g.Sum(h => Math.Max(0, h.Population)));
            // Capacity and baseline entries are installed on first use.  Most
            // settlements fail the O(1) fission pressure screen and have no
            // immigration candidate, so eagerly allocating two Lazy objects per
            // camp made the close pass scale with every settlement even when no
            // physical counterfactual was requested.
            _ = camps;
        }

        internal void RefreshCompetition(Camp added)
        {
            sharedFood?.Add(added);
            // Canonical Close only: no parallel forecast can still be running.
            capacity.Clear();baseline.Clear();newSiteCapacity.Clear();
        }

        private Capacity Build(Camp camp)
        {
            Interlocked.Increment(ref builds);
            var physical = CampProductionDemand.BuildPhysical(world, camp, EconomicIntent.From(camp), false);
            var cap = new Capacity
            {
                Cultivation = physical.CultivationEnabled, Husbandry = physical.HusbandryEnabled,
                ForageSupply = Math.Max(0, physical.ForageSupply),
                TerrestrialSupply = Math.Max(0, physical.PlantSupply),
                ManagedHumanFoodDisplaced = Math.Max(0, physical.ManagedFood.HumanFoodDisplaced),
                ManagedAnimalFood = Math.Max(0, physical.ManagedFood.AnimalFood),
                HarvestProductivity = Math.Max(0, physical.HarvestProductivity),
                ReservedHerders = Math.Max(0, physical.ReservedHerders), Sources = physical.Sources,
                Recipes = physical.Recipes,
                FixedHousingNow = NeolithicProduction.FixedHousingAt(world, camp, world.Days),
                FixedHousingEnd = NeolithicProduction.FixedHousingAt(world, camp, world.Days + world.Config.TurnDays)
            };
            PopulateCapacityMetadata(cap);
            return cap;
        }

        private Capacity ExistingCapacity(Camp camp)
        {
            Lazy<Capacity> value;
            lock (capacity)
            {
                if (!capacity.TryGetValue(camp.Id, out value))
                {
                    Camp captured = camp;
                    capacity[camp.Id] = value = new Lazy<Capacity>(() => Build(captured),
                        LazyThreadSafetyMode.ExecutionAndPublication);
                }
            }
            bool hit = value.IsValueCreated;
            Capacity result = value.Value;
            if (hit) Interlocked.Increment(ref hits);
            return result;
        }

        internal SocialServiceForecast Baseline(Camp camp)
        {
            Lazy<SocialServiceForecast> value;
            lock (baseline)
            {
                if (!baseline.TryGetValue(camp.Id, out value))
                {
                    Camp captured = camp;
                    baseline[camp.Id] = value = new Lazy<SocialServiceForecast>(() =>
                    {
                        var state = Existing(captured, captured.Population, captured.PlantFood, captured.AnimalFood,
                            captured.AquaticFood, captured.Workforce,
                            densityPopulationOffset: DensityOffset(captured));
                        return Forecast(state);
                    }, LazyThreadSafetyMode.ExecutionAndPublication);
                }
            }
            bool hit = value.IsValueCreated;
            SocialServiceForecast result = value.Value;
            if (hit) Interlocked.Increment(ref hits);
            return result;
        }

        internal static CampInventory ProportionalInventory(CampInventory inventory, double fraction)
        {
            var result = new CampInventory(); fraction = Numbers.Clamp(fraction, 0, 1);
            foreach (var field in InventoryFields) field.SetValue(result, Math.Max(0, (double)field.GetValue(inventory)) * fraction);
            return result;
        }

        internal static CampInventory RemainingInventory(CampInventory inventory, double fraction)
        {
            var result = new CampInventory(); fraction = Numbers.Clamp(fraction, 0, 1);
            foreach (var field in InventoryFields) field.SetValue(result, Math.Max(0, (double)field.GetValue(inventory)) * (1 - fraction));
            return result;
        }

        internal double DensityOffset(Camp camp)
            => densityOffsets.TryGetValue(camp.Id, out int population) ? population : 0;

        internal static SocialSettlementState Existing(Camp camp, int population, double plant, double animal,
            double aquatic, PopulationLedger workforce, CampInventory inventory = null, double? deficitYears = null,
            double densityPopulationOffset = 0, double managedAnimalFraction = 1)
        {
            var view = camp.WithPrivateInventory();
            view.Population = Math.Max(0, population); view.PlantFood = Math.Max(0, plant);
            view.AnimalFood = Math.Max(0, animal); view.AquaticFood = Math.Max(0, aquatic);
            view.Workforce = WorkforceTransfer.Copy(workforce);
            if (inventory != null) view.Inventory = inventory.Copy();
            view.Workforce.Normalize(view.Population);
            return new SocialSettlementState
            {
                Origin = camp, View = view, DeficitYears = Math.Max(0, deficitYears ?? camp.FoodDeficitYears),
                WaterCoverage = Numbers.Clamp(camp.WaterNeedsMetRatio, 0, 1),
                DensityPopulationOffset = Math.Max(0, densityPopulationOffset),
                ManagedAnimalFraction = Numbers.Clamp(managedAnimalFraction, 0, 1),
                Confidence = SocialForecastConfidence.LocalPhysicalCapacity | SocialForecastConfidence.WorkforceBound
                    | SocialForecastConfidence.FiniteStocks | SocialForecastConfidence.CommittedTrade
                    | SocialForecastConfidence.MaterialInputs | SocialForecastConfidence.WaterObserved
            };
        }

        internal SocialSettlementState Daughter(Camp parent, int population, int tile, CampInventory inventory,
            PopulationLedger workforce, double plant, double animal, double aquatic,
            SocialNewSiteCapacity siteCapacity)
        {
            // Negative transient ID guarantees that the daughter cannot borrow the
            // parent's fixed-housing index entry.
            var view = parent.WithPrivateInventory();
            view.Id = -1 - parent.Id; view.Tile = tile; view.Population = Math.Max(0, population);
            view.PlantFood = Math.Max(0, plant); view.AnimalFood = Math.Max(0, animal);
            view.AquaticFood = Math.Max(0, aquatic); view.Inventory = inventory.Copy();
            view.Inventory.HousingUnits = 0; view.Workforce = WorkforceTransfer.Copy(workforce);
            view.Workforce.Normalize(view.Population); view.EconomicLabor = null; view.IsVillage = false;
            CivicGovernance.InitializeDaughterView(world, parent, view);
            WarfareEconomy.InitializeDaughterView(world, parent, view);
            return new SocialSettlementState
            {
                Origin = parent, View = view, DeficitYears = Math.Max(0, parent.FoodDeficitYears),
                WaterCoverage = 1, NewSite = true, SiteCapacity = siteCapacity,
                Confidence = SocialForecastConfidence.WorkforceBound | SocialForecastConfidence.FiniteStocks
                    | SocialForecastConfidence.MaterialInputs | SocialForecastConfidence.NewSiteEstimate
            };
        }

        private Capacity NewSiteCapacity(SocialSettlementState state)
        {
            var c = state.View;
            var site = state.SiteCapacity;
            var key = (state.Origin.Id, c.Tile, c.Population,
                BitConverter.DoubleToInt64Bits(site.RepeatableLandFood),
                BitConverter.DoubleToInt64Bits(site.AquaticFood),
                BitConverter.DoubleToInt64Bits(site.ManagedLandFood));
            lock (newSiteCapacity)
            {
                if (newSiteCapacity.TryGetValue(key, out var cached)) { Interlocked.Increment(ref hits); return cached; }
                Interlocked.Increment(ref builds);
                var cap = new Capacity
                {
                    Cultivation = CultivationEconomy.Enabled(c), Husbandry = CultivationEconomy.HusbandryEnabled(c),
                    ForageSupply = site.HumanFood,
                    TerrestrialSupply = site.TerrestrialFood, ManagedHumanFoodDisplaced = 0,
                    ManagedAnimalFood = 0,
                    HarvestProductivity = 1, ReservedHerders = CultivationEconomy.Workers(c, WorkforceRoles.Herder),
                    Sources = MaterialEconomy.KnownSources(world, c, world.Days), Recipes = NeolithicProduction.Recipes(world.Config),
                    FixedHousingNow = 0, FixedHousingEnd = 0
                };
                PopulateCapacityMetadata(cap);
                return newSiteCapacity[key] = cap;
            }
        }

        private static Camp ReserveOpportunityWorkers(Camp source, EmploymentOpportunityMatch opportunity)
        {
            if (opportunity == null || opportunity.Matched <= 0 || opportunity.Reservations.Count == 0)
                return source;
            var view = source.WithPrivateInventory();
            view.Workforce = WorkforceTransfer.Copy(source.Workforce);
            int reserved = 0;
            foreach (var pair in opportunity.Reservations.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                int remaining = Math.Max(0, pair.Value);
                if (pair.Key == WorkforceRoles.Gatherer)
                {
                    int implicitGatherers = view.Workforce.Gatherers(view.Population);
                    int take = Math.Min(remaining, implicitGatherers);
                    reserved += take; remaining -= take;
                }
                foreach (var assignment in view.Workforce.Assignments
                    .Where(a => a.Role == pair.Key).OrderBy(a => a.Role, StringComparer.Ordinal))
                {
                    int take = Math.Min(remaining, assignment.Population);
                    assignment.Population -= take; remaining -= take; reserved += take;
                    if (remaining == 0) break;
                }
            }
            if (reserved > 0)
                view.Workforce.Assignments.Add(new PopulationAssignment
                    { Role = "__SocialOpportunity", Population = reserved });
            view.Workforce.Normalize(view.Population);
            return view;
        }

        private readonly struct MaterialBudget
        {
            internal readonly double Stone, Clay, Wood;
            internal MaterialBudget(double stone, double clay, double wood)
            { Stone = stone; Clay = clay; Wood = wood; }
        }

        // Pure finite raw-input envelope. A first bounded recipe pass supplies
        // demand only; this method then allocates opening stock, local finite
        // sources, material-specific specialists and the one shared generalist
        // extraction pool. The second recipe pass below is authoritative for the
        // social forecast and debits these budgets in production order.
        private MaterialBudget RealizableMaterials(Camp c, Capacity cap, CraftRecipe[] recipes,
            IReadOnlyDictionary<CraftGood, double> requested, double intervals, out bool rawMaterialsUnbound)
        {
            double stockStone = Math.Max(0, MaterialEconomy.Inventory(c, MaterialId.Stone));
            double stockClay = Math.Max(0, MaterialEconomy.Inventory(c, MaterialId.Clay));
            double stockWood = Math.Max(0, MaterialEconomy.Inventory(c, MaterialId.Wood));
            double srcStone = cap.SourceStone, srcClay = cap.SourceClay, srcWood = cap.SourceWood;

            double rawStone = 0, rawClay = 0, rawWood = 0, construction = 0;
            for (int i = 0; i < recipes.Length; i++)
            {
                var recipe = recipes[i];
                requested.TryGetValue(recipe.Good, out double output);
                if (!(output > 0)) continue;
                rawStone += output * recipe.Stone;
                rawClay += output * recipe.Clay;
                rawWood += output * recipe.Wood;
                construction += output * recipe.ConstructionMaterial;
            }
            double woodPotential = stockWood + srcWood;
            double clayPotential = stockClay + srcClay;
            double constructionPotential = woodPotential + clayPotential;
            double woodShare = constructionPotential > 0 ? woodPotential / constructionPotential : .5;
            double demandStone = rawStone;
            double demandWood = rawWood + construction * woodShare;
            double demandClay = rawClay + construction * (1 - woodShare);

            double extStone, extClay, extWood;
            double leftStone, leftClay, leftWood;
            {
                string role = MaterialEconomy.Specialist(MaterialId.Stone);
                double labor = CultivationEconomy.Workers(c, role) * intervals;
                double rate = SpecialistProductivity.ExtractionRate(world, c, MaterialId.Stone, role, c.Population);
                extStone = Math.Min(srcStone, Math.Max(0, labor * rate));
                leftStone = srcStone - extStone;
            }
            {
                string role = MaterialEconomy.Specialist(MaterialId.Clay);
                double labor = CultivationEconomy.Workers(c, role) * intervals;
                double rate = SpecialistProductivity.ExtractionRate(world, c, MaterialId.Clay, role, c.Population);
                extClay = Math.Min(srcClay, Math.Max(0, labor * rate));
                leftClay = srcClay - extClay;
            }
            {
                string role = MaterialEconomy.Specialist(MaterialId.Wood);
                double labor = CultivationEconomy.Workers(c, role) * intervals;
                double rate = SpecialistProductivity.ExtractionRate(world, c, MaterialId.Wood, role, c.Population);
                extWood = Math.Min(srcWood, Math.Max(0, labor * rate));
                leftWood = srcWood - extWood;
            }

            double generalists = Math.Min(c.GathererPopulation,
                Math.Max(0, c.EconomicLabor?.MaterialGatherers ?? 0));
            double generalistLabor = generalists * intervals;
            if (generalistLabor > 0)
            {
                double scoreStone = Math.Max(0, demandStone - stockStone - extStone) * c.StonePriority;
                double scoreClay = Math.Max(0, demandClay - stockClay - extClay) * c.ClayPriority;
                double scoreWood = Math.Max(0, demandWood - stockWood - extWood) * c.WoodPriority;
                int id0 = (int)MaterialId.Stone, id1 = (int)MaterialId.Clay, id2 = (int)MaterialId.Wood;
                MaterialId m0 = MaterialId.Stone, m1 = MaterialId.Clay, m2 = MaterialId.Wood;
                double s0 = scoreStone, s1 = scoreClay, s2 = scoreWood;
                // Deterministic 3-element sort matching OrderByDescending(score).ThenBy((int)m).
                if (s1 > s0 || (s1 == s0 && id1 < id0))
                { var tm = m0; m0 = m1; m1 = tm; var ts = s0; s0 = s1; s1 = ts; var ti = id0; id0 = id1; id1 = ti; }
                if (s2 > s1 || (s2 == s1 && id2 < id1))
                { var tm = m1; m1 = m2; m2 = tm; var ts = s1; s1 = s2; s2 = ts; var ti = id1; id1 = id2; id2 = ti; }
                if (s1 > s0 || (s1 == s0 && id1 < id0))
                { var tm = m0; m0 = m1; m1 = tm; }

                for (int pass = 0; pass < 3 && generalistLabor > 0; pass++)
                {
                    MaterialId material = pass == 0 ? m0 : pass == 1 ? m1 : m2;
                    double rate = SpecialistProductivity.ExtractionRate(world, c, material,
                        WorkforceRoles.Gatherer, c.Population);
                    if (!(rate > 0)) continue;
                    if (material == MaterialId.Stone)
                    {
                        double shortfall = Math.Max(0, demandStone - stockStone - extStone);
                        double amount = Math.Min(leftStone, Math.Min(shortfall, generalistLabor * rate));
                        extStone += amount; generalistLabor -= amount / rate;
                    }
                    else if (material == MaterialId.Clay)
                    {
                        double shortfall = Math.Max(0, demandClay - stockClay - extClay);
                        double amount = Math.Min(leftClay, Math.Min(shortfall, generalistLabor * rate));
                        extClay += amount; generalistLabor -= amount / rate;
                    }
                    else
                    {
                        double shortfall = Math.Max(0, demandWood - stockWood - extWood);
                        double amount = Math.Min(leftWood, Math.Min(shortfall, generalistLabor * rate));
                        extWood += amount; generalistLabor -= amount / rate;
                    }
                }
            }
            var budget = new MaterialBudget(stockStone + extStone, stockClay + extClay, stockWood + extWood);
            rawMaterialsUnbound = rawStone + Math.Max(1e-9, rawStone * 1e-9) <= budget.Stone
                && rawClay + Math.Max(1e-9, rawClay * 1e-9) <= budget.Clay
                && rawWood + construction + Math.Max(1e-9, (rawWood + construction) * 1e-9) <= budget.Wood;
            return budget;
        }

        // Food stage shared by the exact forecast and its utility bound: the
        // cohort's typed production, need and nutrition. Nothing here depends on
        // manufacturing, so the bound below reads exactly the values the forecast
        // would use.
        private sealed class FoodStage
        {
            internal Camp Camp; internal Capacity Capacity;
            internal double Years, Intervals, PlantProduction, AnimalProduction, AquaticProduction;
            internal double Production, FoodAvailable, Fertility, ServicePersonYears, FoodNeed, Nutrition;
        }

        private FoodStage Food(SocialSettlementState state, EmploymentOpportunityMatch opportunity)
        {
            var cfg = world.Config;
            var c = ReserveOpportunityWorkers(state.View, opportunity);
            double years = cfg.TurnDays / cfg.DaysPerYear, intervals = cfg.GenerationIntervals;
            var f = new FoodStage { Camp = c, Years = years, Intervals = intervals };
            if (c.Population <= 0) return f;
            var cap = f.Capacity = state.NewSite ? NewSiteCapacity(state) : ExistingCapacity(state.Origin);
            double plantProduction, animalProduction, aquaticProduction;
            {
                int explicitGatherers = CultivationEconomy.Workers(c, WorkforceRoles.Gatherer);
                double gatherers = c.GathererPopulation + explicitGatherers;
                gatherers = Math.Max(0, gatherers - Math.Max(0, c.EconomicLabor?.MaterialGatherers ?? 0));
                double gatherCapacity = gatherers * cfg.GatherPerPerson * intervals;
                double herdDisplacement = cap.ManagedHumanFoodDisplaced * state.ManagedAnimalFraction;
                double forageAfterHerds = Math.Max(0, cap.ForageSupply - herdDisplacement);
                double terrestrial = Math.Max(0, cap.TerrestrialSupply - herdDisplacement);
                double aquatic = Math.Max(0, forageAfterHerds - terrestrial);
                if (cap.Cultivation)
                {
                    double farmCapacity = CultivationEconomy.Workers(c, WorkforceRoles.Farmer)
                        * cap.HarvestProductivity * cfg.GatherPerPerson * intervals;
                    double farm = Math.Min(terrestrial, farmCapacity);
                    double gatheredLand = Math.Min(Math.Max(0, terrestrial - farm), gatherCapacity);
                    plantProduction = farm + gatheredLand;
                    aquaticProduction = Math.Min(aquatic, Math.Max(0, gatherCapacity - gatheredLand));
                }
                else
                {
                    double access = forageAfterHerds * Math.Min(1,
                        Numbers.Fraction(cfg.GatherFraction, intervals) * gatherers / Math.Max(1e-12, cfg.PopulationScale));
                    double gathered = Math.Min(access, gatherCapacity);
                    double plantShare = forageAfterHerds > 0 ? terrestrial / forageAfterHerds : 1;
                    plantProduction = gathered * Numbers.Clamp(plantShare, 0, 1);
                    aquaticProduction = gathered - plantProduction;
                }
                int herders = CultivationEconomy.Workers(c, WorkforceRoles.Herder);
                double reservedHerders = cap.ReservedHerders * state.ManagedAnimalFraction;
                double herdFulfilment = reservedHerders > 0 ? Math.Min(1, herders / reservedHerders)
                    : cap.Husbandry ? (herders > 0 ? 1 : 0) : 1;
                animalProduction = cap.ManagedAnimalFood * state.ManagedAnimalFraction * herdFulfilment;
            }
            if(sharedFood!=null)
            {
                if(!state.SharedPlant.HasValue||!ReferenceEquals(state.SharedFoodOpportunity,opportunity))
                {
                    state.SharedPlant=sharedFood.Plant(c,state.Origin,state.CompetingView,state.AdditionalCompetitor);
                    state.SharedFoodOpportunity=opportunity;
                }
                plantProduction=Math.Min(plantProduction,state.SharedPlant.Value);
            }
            plantProduction = Math.Max(0, plantProduction) + opportunity.Food;
            double production = plantProduction + animalProduction + aquaticProduction;
            double foodAvailable = Math.Max(0, c.Food) + production;
            // A finite stock must cover the people who can exist throughout the
            // horizon, not merely the opening headcount. Birth-only person-years
            // are a bounded upper envelope because every physical death hazard is
            // nonnegative and full-nutrition fertility is the maximum birth rate.
            // This avoids an authoritative per-candidate demographic solve while
            // ensuring the service envelope can never spend unfunded food/textile.
            double fertility = PhysicalDemography.FertilityFactor(world, c);
            double servicePersonYears = PhysicalDemography.BirthOnlyPersonYears(c.Population,
                cfg.BaseBirthRate * fertility, years);
            double foodNeed = servicePersonYears * PhysicalDemography.FoodPerPersonYear(cfg);
            double nutrition = foodNeed > 0 ? Math.Min(1, foodAvailable / foodNeed) : 1;

            f.PlantProduction = plantProduction; f.AnimalProduction = animalProduction;
            f.AquaticProduction = aquaticProduction; f.Production = production; f.FoodAvailable = foodAvailable;
            f.Fertility = fertility; f.ServicePersonYears = servicePersonYears; f.FoodNeed = foodNeed;
            f.Nutrition = nutrition;
            return f;
        }

        private static double Expectation(NeolithicConfig n, Camp c)
            => c.RudimentaryExpectation > 0 ? c.RudimentaryExpectation
                : n.RudimentaryExpectationFloor + (1 - n.RudimentaryExpectationFloor)
                    * Numbers.Clamp(c.StationaryYears / n.RudimentaryExpectationRampYears, 0, 1);

        internal static long BoundEvaluations, BoundPruned;
        // Opt-in soundness audit for checks: every bound is compared with the
        // exact forecast it stands in for. Never set in play.
        internal static volatile bool AuditBounds;

        // Exact upper bound on SocialRelocationEvaluator's destination utility
        // W*QoL - M*MortalityRisk + J*preference for this state. It evaluates
        // only the food stage: protection, cohesion and the exposure hazard are
        // taken at their most favourable corners (clothing and housing coverage
        // 0 or 1; QoL and exposure are monotone or linear in each), so no
        // manufacturing forecast is needed. Returns +infinity whenever a sign
        // assumption does not hold, which disables pruning rather than guessing.
        private static bool IsFiniteValue(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        internal double UtilityUpperBound(SocialSettlementState state, EmploymentOpportunityMatch opportunity,
            SocialRelocationPolicy policy, double jobPreference)
        {
            Interlocked.Increment(ref BoundEvaluations);
            if (!(policy.WelfareWeight >= 0) || !(policy.MortalityWeight >= 0)) return double.PositiveInfinity;
            opportunity = opportunity ?? EmploymentOpportunityMatch.Zero;
            var cfg = world.Config; var n = cfg.Neolithic;
            var f = Food(state, opportunity);
            var c = f.Camp;
            if (c.Population <= 0) return double.PositiveInfinity;
            var cap = f.Capacity;

            double clothingCovMax = 1.0, housingCovMax = 1.0, housingShareMax = 1.0, shelterMaxTotal = c.Population;
            {
                double plantPool = Math.Max(0, c.PlantFood) + f.PlantProduction;
                double animalPool = Math.Max(0, c.AnimalFood) + f.AnimalProduction;
                double aquaticPool = Math.Max(0, c.AquaticFood) + f.AquaticProduction;
                double afterMeals = Math.Max(0, plantPool + animalPool + aquaticPool - f.FoodNeed);
                double plantBudget = Math.Min(plantPool, afterMeals);
                double animalBudget = Math.Min(animalPool, Math.Max(0, afterMeals - plantBudget));
                bool chalco = CopperEconomy.Enabled(cfg);
                double maxClothToolMult = chalco ? Math.Max(1.0, cfg.Chalcolithic.CopperCraftMultiplier) : 1.0;
                double maxHousingToolMult = Math.Max(1.0, Math.Max(n.HandToolsHousingMultiplier,
                    Math.Max(n.ImprovedToolsHousingMultiplier,
                        chalco ? cfg.Chalcolithic.CopperBuilderMultiplier : n.CopperToolsHousingMultiplier)));

                double weaverLabor = (CultivationEconomy.Workers(c, WorkforceRoles.Weaver)
                    + CultivationEconomy.Workers(c, WorkforceRoles.Craftsperson)) * f.Intervals;
                if (PolityEconomy.Enabled(world) && c.CorveeBuilderYears > 1e-12 && f.Years > 1e-12
                    && (c.People == null || !c.People.HasTech(NeolithicTech.Construction)))
                    weaverLabor += c.CorveeBuilderYears * (f.Intervals / f.Years);
                double maxClothProduced = 0;
                if (cap.ClothRecipe != null && NeolithicProduction.RecipeAvailable(world, c, cap.ClothRecipe))
                {
                    double rate = Math.Max(
                        c.People != null && c.People.HasTech(cap.ClothRecipe.Track)
                            ? SpecialistProductivity.CraftRate(world, c, cap.ClothRecipe, WorkforceRoles.Weaver) : 0,
                        cap.ClothRecipe.SpecialistOnly ? 0
                            : SpecialistProductivity.CraftRate(world, c, cap.ClothRecipe, WorkforceRoles.Craftsperson));
                    double byFood = cap.ClothRecipe.PlantFood > 0 ? plantBudget / cap.ClothRecipe.PlantFood : double.PositiveInfinity;
                    maxClothProduced = Math.Max(0, Math.Min(byFood, weaverLabor * Math.Max(0, rate) * maxClothToolMult));
                }
                double maxAfProduced = 0;
                if (cap.AnimalFabricRecipe != null && NeolithicProduction.RecipeAvailable(world, c, cap.AnimalFabricRecipe))
                {
                    double rate = Math.Max(
                        c.People != null && c.People.HasTech(cap.AnimalFabricRecipe.Track)
                            ? SpecialistProductivity.CraftRate(world, c, cap.AnimalFabricRecipe, WorkforceRoles.Weaver) : 0,
                        cap.AnimalFabricRecipe.SpecialistOnly ? 0
                            : SpecialistProductivity.CraftRate(world, c, cap.AnimalFabricRecipe, WorkforceRoles.Craftsperson));
                    double byFood = cap.AnimalFabricRecipe.AnimalFood > 0 ? animalBudget / cap.AnimalFabricRecipe.AnimalFood : double.PositiveInfinity;
                    maxAfProduced = Math.Max(0, Math.Min(byFood, weaverLabor * Math.Max(0, rate) * maxClothToolMult));
                }
                double clothMax = Math.Max(0, c.Inventory.Cloth + c.TradeImport(CraftGood.Cloth) + maxClothProduced - c.TradeExport(CraftGood.Cloth));
                double afMax = Math.Max(0, c.Inventory.AnimalFabric + c.TradeImport(CraftGood.AnimalFabric) + maxAfProduced - c.TradeExport(CraftGood.AnimalFabric));
                double clothingNeed = f.ServicePersonYears * PhysicalDemography.ClothingPerPersonYear(cfg);
                double rawClothCov = clothingNeed > 0 ? Math.Min(1.0, (clothMax + afMax + opportunity.Clothing) / clothingNeed) : 1.0;

                double builderLabor = (CultivationEconomy.Workers(c, WorkforceRoles.Builder)
                    + CultivationEconomy.Workers(c, WorkforceRoles.Craftsperson)) * f.Intervals;
                if (PolityEconomy.Enabled(world) && c.CorveeBuilderYears > 1e-12 && f.Years > 1e-12)
                    builderLabor += c.CorveeBuilderYears * (f.Intervals / f.Years);
                double maxFixedBuilt = 0;
                if (cap.HousingRecipe != null && NeolithicProduction.RecipeAvailable(world, c, cap.HousingRecipe))
                {
                    double rate = Math.Max(
                        c.People != null && c.People.HasTech(cap.HousingRecipe.Track)
                            ? SpecialistProductivity.CraftRate(world, c, cap.HousingRecipe, WorkforceRoles.Builder) : 0,
                        cap.HousingRecipe.SpecialistOnly ? 0
                            : SpecialistProductivity.CraftRate(world, c, cap.HousingRecipe, WorkforceRoles.Craftsperson));
                    maxFixedBuilt = Math.Max(0, builderLabor * Math.Max(0, rate) * maxHousingToolMult);
                }
                double maxLightBuilt = 0;
                if (cap.LightHousingRecipe != null && NeolithicProduction.RecipeAvailable(world, c, cap.LightHousingRecipe))
                {
                    double rate = Math.Max(
                        c.People != null && c.People.HasTech(cap.LightHousingRecipe.Track)
                            ? SpecialistProductivity.CraftRate(world, c, cap.LightHousingRecipe, WorkforceRoles.Builder) : 0,
                        cap.LightHousingRecipe.SpecialistOnly ? 0
                            : SpecialistProductivity.CraftRate(world, c, cap.LightHousingRecipe, WorkforceRoles.Craftsperson));
                    double maxLightByAf = cap.LightHousingRecipe.AnimalFabric > 0
                        ? (Math.Max(0, c.Inventory.AnimalFabric) + maxAfProduced) / cap.LightHousingRecipe.AnimalFabric
                        : double.PositiveInfinity;
                    maxLightBuilt = Math.Max(0, Math.Min(builderLabor * Math.Max(0, rate) * maxHousingToolMult, Math.Max(0, maxLightByAf)));
                }
                double fixedPeopleMax = (state.NewSite ? 0.0 : cap.FixedHousingEnd) * n.HousingPeoplePerUnit
                    + maxFixedBuilt * n.HousingPeoplePerUnit;
                double retainedLight = Math.Max(0, c.Inventory.LightHousingUnits)
                    * Math.Pow(1 - n.LightHousingDecayPerReferenceTurn, Math.Max(0, f.Years) / n.ReferenceTurnYears)
                    * n.LightHousingPeoplePerUnit;
                double lightPeopleMax = retainedLight + maxLightBuilt * n.LightHousingPeoplePerUnit + opportunity.ShelterPeople;
                if (IsFiniteValue(rawClothCov) && IsFiniteValue(fixedPeopleMax) && IsFiniteValue(lightPeopleMax))
                {
                    var shelterMax = new NeolithicProduction.ShelterCapacity(fixedPeopleMax, lightPeopleMax);
                    clothingCovMax = Numbers.Clamp(rawClothCov, 0, 1);
                    housingCovMax = NeolithicProduction.HousingCoverage(shelterMax, c.Population);
                    housingShareMax = NeolithicProduction.HousingShare(n, shelterMax, c.Population);
                    shelterMaxTotal = shelterMax.Total;
                }
            }

            double e = Expectation(n, c);
            double protection = Math.Max(n.RudimentaryWeightClothing * (1 - e), n.RudimentaryWeightClothing * (1 - e * (1 - clothingCovMax)))
                + Math.Max(n.RudimentaryWeightHousing * (1 - e), n.RudimentaryWeightHousing * (1 - e * (1 - housingCovMax)));
            bool civicEnabled = CivicGovernance.Enabled(cfg);
            bool warfareEnabled = WarfareEconomy.Enabled(cfg);
            bool civicCredit = civicEnabled && !state.NewSite && Immigration.ChalcolithicScalingEnabled(cfg)
                && c.IsVillage && c.Population > 0 && c.CivicComplexity > 1e-9
                && PhysicalDemography.CrowdingMitigationOverride == null
                && PhysicalDemography.DiseaseMitigationOverride == null;
            double civicMult, eqMult, crowding, disease;
            if (civicCredit)
            {
                double covLo = CivicGovernance.CivicCoverage(world, c);
                double covHi = 1.0;
                civicMult = CivicGovernance.CohesionMultiplierFor(cfg, c.CivicComplexity, c.CivicStratification, covHi);
                eqMult = Math.Max(
                    CivicGovernance.QoLEqualityMultiplierFor(cfg, c.CivicComplexity, c.CivicStratification, covLo),
                    CivicGovernance.QoLEqualityMultiplierFor(cfg, c.CivicComplexity, c.CivicStratification, covHi));
                crowding = CivicGovernance.CrowdingMitigationFor(cfg, c.CivicComplexity, c.CivicStratification, covHi);
                if (warfareEnabled)
                {
                    double idlePenalty = WarfareEconomy.IdleWarriorCrowdingPenalty(world, c);
                    if (idlePenalty > 0) crowding += idlePenalty;
                }
                double waterRatio = IsFiniteValue(c.SanitationWaterRatio) ? Numbers.Clamp(c.SanitationWaterRatio, 0, 1) : 0;
                disease = CivicGovernance.SanitationRecipesAvailable(world, c)
                    ? CivicGovernance.DiseaseMitigationFor(cfg, c.CivicComplexity, c.CivicStratification, waterRatio)
                    : 1.0;
            }
            else
            {
                civicMult = civicEnabled ? CivicGovernance.CohesionMultiplier(world, c) : 1;
                eqMult = civicEnabled ? CivicGovernance.QoLEqualityMultiplier(world, c) : 1;
                crowding = PhysicalDemography.CrowdingMitigation(world, c);
                disease = PhysicalDemography.DiseaseMitigation(world, c);
            }
            if (warfareEnabled) civicMult *= WarfareEconomy.CohesionMultiplier(world, c);
            if (warfareEnabled) eqMult *= WarfareEconomy.AusterityQoLMultiplier(world, c);
            if (!(civicMult > 0) || double.IsNaN(civicMult) || double.IsInfinity(civicMult) ||
                !(eqMult >= 0) || double.IsNaN(eqMult) || double.IsInfinity(eqMult))
                return double.PositiveInfinity;
            double scaleLow = NeolithicProduction.CohesionScale(n, 0, civicMult), scaleHigh = NeolithicProduction.CohesionScale(n, housingShareMax, civicMult);
            if (!(scaleLow > 0) || double.IsInfinity(scaleLow) || !(scaleHigh > 0) || double.IsInfinity(scaleHigh) || !(n.SocialCohesionExponent > 0))
                return double.PositiveInfinity;
            double cohesion = Math.Max(NeolithicProduction.SocialCohesion(n, 0, c.Population, civicMult),
                NeolithicProduction.SocialCohesion(n, housingShareMax, c.Population, civicMult));
            double baseQoL = f.Nutrition * state.WaterCoverage * Math.Max(0, protection) * cohesion;
            double qoL = Numbers.Clamp((civicEnabled || warfareEnabled) ? baseQoL * eqMult : baseQoL, 0, 1);

            bool deficient = f.Nutrition < 1 - 1e-12;
            double years = f.Years;
            double graceRemaining = deficient
                ? Math.Max(0, PhysicalDemography.StarvationGraceYears(cfg) - state.DeficitYears) : years;
            double firstYears = Math.Min(years, graceRemaining);
            double additional = PhysicalDemography.AdditionalMortality(world, c);
            double MinimumDeath(bool legacyStarvation)
            {
                double best = double.PositiveInfinity;
                foreach (double clothing in new[] { 0.0, clothingCovMax })
                    foreach (double housing in new[] { 0.0, shelterMaxTotal })
                        best = Math.Min(best, PhysicalDemography.Rates(cfg, c.Population, f.Nutrition, clothing,
                            housing, legacyStarvation, state.DensityPopulationOffset, crowding, disease,
                            f.Fertility, additional).Death);
                return best;
            }
            double firstDeath = MinimumDeath(false);
            double secondDeath = deficient && firstYears < years ? MinimumDeath(true) : firstDeath;
            double hazard = firstDeath * firstYears + secondDeath * (years - firstYears);
            double risk = 1 - Math.Exp(-Math.Max(0, hazard));
            return policy.WelfareWeight * qoL - policy.MortalityWeight * risk + policy.JobWeight * jobPreference;
        }

        internal SocialServiceForecast Forecast(SocialSettlementState state,
            EmploymentOpportunityMatch opportunity = null)
        {
            Interlocked.Increment(ref forecasts);
            opportunity = opportunity ?? EmploymentOpportunityMatch.Zero;
            var cfg = world.Config; var n = cfg.Neolithic;
            var f = Food(state, opportunity);
            var c = f.Camp; double years = f.Years, intervals = f.Intervals;
            if (c.Population <= 0) return SocialServiceForecast.Empty(c.Id, years);
            var cap = f.Capacity;
            double plantProduction = f.PlantProduction, animalProduction = f.AnimalProduction;
            double aquaticProduction = f.AquaticProduction, production = f.Production;
            double foodAvailable = f.FoodAvailable, fertility = f.Fertility;
            double servicePersonYears = f.ServicePersonYears, foodNeed = f.FoodNeed, nutrition = f.Nutrition;

            // Production gets only the typed food left after the cohort's physical
            // consumption requirement.  This is deliberately conservative and
            // prevents a cloth forecast from spending the same food as survival.
            double plantPool = Math.Max(0, c.PlantFood) + plantProduction;
            double animalPool = Math.Max(0, c.AnimalFood) + animalProduction;
            double aquaticPool = Math.Max(0, c.AquaticFood) + aquaticProduction;
            double afterMeals = Math.Max(0, plantPool + animalPool + aquaticPool - foodNeed);
            double plantBudget = Math.Min(plantPool, afterMeals);
            double animalBudget = Math.Min(animalPool, Math.Max(0, afterMeals - plantBudget));
            var recipes = cap.Recipes ?? NeolithicProduction.Recipes(cfg);
            var tools = new ToolCoverageBudget(world, c, intervals);
            // Both passes read the same camp view, cohort, horizon, sources and
            // (absent) order, so each good's useful demand is identical; only the
            // raw-material budgets differ, and demand does not read them.
            var demand = new Dictionary<CraftGood, double>();
            var requested = MaterialEconomy.Forecast(world, c, recipes, intervals, years, tools.Remaining,
                false, c.Population, false, false, plantBudget, animalBudget, cap.Sources, null,
                demandMemo: demand);
            var material = RealizableMaterials(c, cap, recipes, requested, intervals, out bool rawMaterialsUnbound);
            var outputs = rawMaterialsUnbound
                ? requested
                : MaterialEconomy.Forecast(world, c, recipes, intervals, years, tools.Remaining,
                    false, c.Population, false, false, plantBudget, animalBudget, cap.Sources, null,
                    material.Stone, material.Clay, material.Wood, demand);
            double Produced(CraftGood good) => outputs.TryGetValue(good, out double amount) ? Math.Max(0, amount) : 0;
            double cloth = Math.Max(0, c.Inventory.Cloth + c.TradeImport(CraftGood.Cloth)
                + Produced(CraftGood.Cloth) - c.TradeExport(CraftGood.Cloth));
            double animalFabric = Math.Max(0, c.Inventory.AnimalFabric + c.TradeImport(CraftGood.AnimalFabric)
                + Produced(CraftGood.AnimalFabric) - c.TradeExport(CraftGood.AnimalFabric)
                - Produced(CraftGood.LightHousing) * n.AnimalFabricPerLightHousing);
            double clothingAvailable = cloth + animalFabric + opportunity.Clothing;
            double clothingNeed = servicePersonYears * PhysicalDemography.ClothingPerPersonYear(cfg);
            double clothingCoverage = clothingNeed > 0 ? Math.Min(1, clothingAvailable / clothingNeed) : 1;

            NeolithicProduction.ShelterCapacity shelter;
            {
                double fixedPeople = (state.NewSite ? 0.0 : cap.FixedHousingEnd) * n.HousingPeoplePerUnit
                    + Produced(CraftGood.Housing) * n.HousingPeoplePerUnit;
                double retainedLight = Math.Max(0, c.Inventory.LightHousingUnits)
                    * Math.Pow(1 - n.LightHousingDecayPerReferenceTurn, Math.Max(0, years) / n.ReferenceTurnYears)
                    * n.LightHousingPeoplePerUnit;
                double lightPeople = retainedLight + Produced(CraftGood.LightHousing) * n.LightHousingPeoplePerUnit
                    + opportunity.ShelterPeople;
                shelter = new NeolithicProduction.ShelterCapacity(fixedPeople, lightPeople);
            }
            bool civicEnabled = CivicGovernance.Enabled(cfg);
            bool warfareEnabled = WarfareEconomy.Enabled(cfg);
            bool civicCredit = civicEnabled && !state.NewSite && Immigration.ChalcolithicScalingEnabled(cfg)
                && c.IsVillage && c.Population > 0 && c.CivicComplexity > 1e-9
                && PhysicalDemography.CrowdingMitigationOverride == null
                && PhysicalDemography.DiseaseMitigationOverride == null;
            double civicMult, eqMult, crowding, disease;
            if (civicCredit)
            {
                var s = cfg.Civic;
                double remBuilder = (CultivationEconomy.Workers(c, WorkforceRoles.Builder)
                    + CultivationEconomy.Workers(c, WorkforceRoles.Craftsperson)) * years;
                if (PolityEconomy.Enabled(world) && c.CorveeBuilderYears > 1e-12)
                    remBuilder += c.CorveeBuilderYears;
                double intervalsPerYear = years > 1e-12 ? intervals / years : 0;
                double housingBuilt = Produced(CraftGood.Housing);
                double hmBuilt = Produced(CraftGood.HousingMaterial);
                if (intervalsPerYear > 0)
                {
                    if (cap.HousingRecipe != null && cap.HousingRecipe.Rate > 0 && housingBuilt > 0)
                        remBuilder -= housingBuilt / (cap.HousingRecipe.Rate * intervalsPerYear);
                    if (hmBuilt > 0)
                    {
                        double hmRate = 2 * n.BuilderHousingOutputPerBaseDays;
                        if (hmRate > 0) remBuilder -= hmBuilt / (hmRate * intervalsPerYear);
                    }
                }
                double hmPerHousing = cap.HousingRecipe != null ? cap.HousingRecipe.HousingMaterial : 1.0;
                double remHM = Math.Max(0, c.Inventory.HousingMaterial + c.TradeImport(CraftGood.HousingMaterial)
                    - c.TradeExport(CraftGood.HousingMaterial) + hmBuilt - housingBuilt * hmPerHousing);
                double usedWood = 0, usedClay = 0, usedConstruction = 0;
                for (int i = 0; i < recipes.Length; i++)
                {
                    var r = recipes[i];
                    outputs.TryGetValue(r.Good, out double amt);
                    if (!(amt > 0)) continue;
                    usedWood += amt * r.Wood;
                    usedClay += amt * r.Clay;
                    usedConstruction += amt * r.ConstructionMaterial;
                }
                double unusedRaw = (material.Wood + material.Clay) - (usedWood + usedClay + usedConstruction);
                if (unusedRaw > 0 && IsFiniteValue(unusedRaw) && n.HousingMaterialUnitsPerHousing > 0)
                    remHM += unusedRaw / n.HousingMaterialUnitsPerHousing;

                bool sanitAvailable = CivicGovernance.SanitationRecipesAvailable(world, c);
                double civicMaint = c.CivicCapital * s.CivicCapitalDecayPerYear * years;
                double sanitMaint = sanitAvailable ? CivicGovernance.ActiveSanitationCapital(c) * s.SanitationCapitalDecayPerYear * years : 0;
                remBuilder = Math.Max(0, remBuilder - civicMaint * s.CivicMaintainBuilderYears - sanitMaint * s.SanitationMaintainBuilderYears);
                remHM = Math.Max(0, remHM - civicMaint * s.CivicMaintainHousingMaterials - sanitMaint * s.SanitationMaintainHousingMaterials);

                double reqCivic = CivicGovernance.RequiredCivicCapital(world, c);
                double civicGap = Math.Max(0, reqCivic - c.CivicCapital);
                double civicBuilt = CivicGovernance.CivicRecipesAvailable(world, c) && remBuilder > 0 && remHM > 0 && s.CivicBuildBuilderYears > 0
                    ? Math.Min(civicGap, Math.Min(remBuilder / s.CivicBuildBuilderYears,
                        s.CivicBuildHousingMaterials > 0 ? remHM / s.CivicBuildHousingMaterials : double.PositiveInfinity))
                    : 0;
                remBuilder = Math.Max(0, remBuilder - civicBuilt * s.CivicBuildBuilderYears);
                remHM = Math.Max(0, remHM - civicBuilt * s.CivicBuildHousingMaterials);
                double projCivicCap = c.CivicCapital + civicBuilt;

                int curStewards = c.Workforce != null ? CultivationEconomy.Workers(c, WorkforceRoles.Steward) : 0;
                double reqStewards = CivicGovernance.RequiredStewards(world, c);
                double projStewards = curStewards;
                if (nutrition >= 1 - 1e-9 && reqStewards > curStewards)
                {
                    double foodSurplusRatio = foodNeed > 0 ? Math.Max(0, (foodAvailable - foodNeed) / Math.Max(1e-9, production)) : 0;
                    double extra = Math.Min(Math.Max(0, 0.15 * c.Population - curStewards),
                        Math.Min(reqStewards - curStewards, c.GathererPopulation * Math.Min(0.5, foodSurplusRatio)));
                    projStewards = curStewards + Math.Max(0, extra);
                }
                double projCivicCov = reqCivic > 1e-9 && reqStewards > 1e-9
                    ? Numbers.Clamp(Math.Min(Math.Min(1.0, projCivicCap / reqCivic), Math.Min(1.0, projStewards / reqStewards)), 0, 1)
                    : 0;
                projCivicCov = Math.Max(CivicGovernance.CivicCoverage(world, c), projCivicCov);

                double projSanitCov = 0;
                if (sanitAvailable)
                {
                    double reqSanit = CivicGovernance.RequiredSanitationCapital(cfg, c.Population);
                    double curSanit = CivicGovernance.ActiveSanitationCapital(c);
                    double sanitGap = Math.Max(0, reqSanit - curSanit);
                    double sanitBuilt = remBuilder > 0 && remHM > 0 && s.SanitationBuildBuilderYears > 0
                        ? Math.Min(sanitGap, Math.Min(remBuilder / s.SanitationBuildBuilderYears,
                            s.SanitationBuildHousingMaterials > 0 ? remHM / s.SanitationBuildHousingMaterials : double.PositiveInfinity))
                        : 0;
                    double waterRatio = IsFiniteValue(c.SanitationWaterRatio) ? Numbers.Clamp(c.SanitationWaterRatio, 0, 1) : 0;
                    projSanitCov = reqSanit > 1e-9
                        ? Numbers.Clamp(Math.Min(1.0, (curSanit + sanitBuilt) / reqSanit) * waterRatio, 0, 1)
                        : 0;
                    projSanitCov = Math.Max(CivicGovernance.SanitationCoverage(world, c), projSanitCov);
                }

                civicMult = CivicGovernance.CohesionMultiplierFor(cfg, c.CivicComplexity, c.CivicStratification, projCivicCov);
                eqMult = CivicGovernance.QoLEqualityMultiplierFor(cfg, c.CivicComplexity, c.CivicStratification, projCivicCov);
                crowding = CivicGovernance.CrowdingMitigationFor(cfg, c.CivicComplexity, c.CivicStratification, projCivicCov);
                if (warfareEnabled)
                {
                    double idlePenalty = WarfareEconomy.IdleWarriorCrowdingPenalty(world, c);
                    if (idlePenalty > 0) crowding += idlePenalty;
                }
                disease = sanitAvailable
                    ? CivicGovernance.DiseaseMitigationFor(cfg, c.CivicComplexity, c.CivicStratification, projSanitCov)
                    : 1.0;
            }
            else
            {
                civicMult = civicEnabled ? CivicGovernance.CohesionMultiplier(world, c) : 1;
                eqMult = civicEnabled ? CivicGovernance.QoLEqualityMultiplier(world, c) : 1;
                crowding = PhysicalDemography.CrowdingMitigation(world, c);
                disease = PhysicalDemography.DiseaseMitigation(world, c);
            }
            if (warfareEnabled) civicMult *= WarfareEconomy.CohesionMultiplier(world, c);
            if (warfareEnabled) eqMult *= WarfareEconomy.AusterityQoLMultiplier(world, c);
            double housingCoverage = NeolithicProduction.HousingCoverage(shelter, c.Population);
            double housingShare = NeolithicProduction.HousingShare(n, shelter, c.Population);
            double expectation = Expectation(n, c);
            double protection = n.RudimentaryWeightClothing * (1 - expectation * (1 - clothingCoverage))
                + n.RudimentaryWeightHousing * (1 - expectation * (1 - housingCoverage));
            double qoL = nutrition * state.WaterCoverage * protection
                * NeolithicProduction.SocialCohesion(n, housingShare, c.Population, civicMult);
            if (civicEnabled || warfareEnabled) qoL *= eqMult;

            bool deficient = nutrition < 1 - 1e-12;
            double graceRemaining = deficient
                ? Math.Max(0, PhysicalDemography.StarvationGraceYears(cfg) - state.DeficitYears) : years;
            double firstYears = Math.Min(years, graceRemaining);
            double additional = PhysicalDemography.AdditionalMortality(world, c);
            var first = PhysicalDemography.Rates(cfg, c.Population, nutrition, clothingCoverage,
                shelter.Total, false, state.DensityPopulationOffset, crowding, disease, fertility, additional);
            var second = deficient && firstYears < years
                ? PhysicalDemography.Rates(cfg, c.Population, nutrition, clothingCoverage, shelter.Total, true,
                    state.DensityPopulationOffset, crowding, disease, fertility, additional)
                : first;
            double population = c.Population, personYears = 0, exposureDeaths = 0, crowdingDeaths = 0, diseaseDeaths = 0, starvationDeaths = 0;
            void Segment(double duration, DemographicRates rates)
            {
                if (!(duration > 0) || !(population > 0)) return;
                double net = rates.Net;
                double py = Math.Abs(net) < 1e-12 ? population * duration
                    : population * (Math.Exp(net * duration) - 1) / net;
                py = Math.Max(0, py); personYears += py;
                exposureDeaths += py * rates.Exposure; crowdingDeaths += py * rates.Crowding;
                diseaseDeaths += py * rates.Disease; starvationDeaths += py * rates.LegacyStarvation;
                population *= Math.Exp(net * duration);
            }
            Segment(firstYears, first); Segment(years - firstYears, second);
            double integratedDeathHazard = first.Death * firstYears + second.Death * (years - firstYears);
            double mortalityRisk = 1 - Math.Exp(-Math.Max(0, integratedDeathHazard));
            double averageBirth = years > 0 ? (first.Birth * firstYears + second.Birth * (years - firstYears)) / years : first.Birth;
            double averageExposure = years > 0 ? (first.Exposure * firstYears + second.Exposure * (years - firstYears)) / years : first.Exposure;
            double averageCrowding = years > 0 ? (first.Crowding * firstYears + second.Crowding * (years - firstYears)) / years : first.Crowding;
            double averageDisease = years > 0 ? (first.Disease * firstYears + second.Disease * (years - firstYears)) / years : first.Disease;
            double averageStarvation = years > 0 ? (first.LegacyStarvation * firstYears + second.LegacyStarvation * (years - firstYears)) / years : first.LegacyStarvation;
            double mortality = averageExposure + averageCrowding + averageDisease + averageStarvation
                + (years > 0 ? (first.Additional * firstYears + second.Additional * (years - firstYears)) / years : first.Additional);
            double renewableFoodRatio = foodNeed > 0 ? production / foodNeed : 1;
            double renewableFood = Math.Min(1, renewableFoodRatio);
            double renewableClothing = clothingNeed > 0
                ? Math.Min(1, (Produced(CraftGood.Cloth) + Produced(CraftGood.AnimalFabric) + opportunity.Clothing) / clothingNeed) : 1;
            double stability = Math.Min(renewableFood, Math.Min(renewableClothing, housingCoverage));
            return new SocialServiceForecast(c.Id, c.Population, years, foodAvailable, foodNeed, nutrition,
                clothingAvailable, clothingNeed, clothingCoverage, shelter.Total, housingCoverage,
                state.WaterCoverage, Numbers.Clamp(qoL, 0, 1), mortalityRisk, personYears, population,
                averageBirth, mortality, averageExposure, averageCrowding, averageDisease, averageStarvation,
                exposureDeaths, crowdingDeaths, diseaseDeaths, starvationDeaths, plantProduction,
                animalProduction, aquaticProduction, renewableFoodRatio, renewableFood,
                renewableClothing, stability, state.NewSite ? state.SiteCapacity.HerdForageCoverage : 1,
                state.NewSite ? state.SiteCapacity.HerdWaterCoverage : 1, state.Confidence);
        }
    }
}
