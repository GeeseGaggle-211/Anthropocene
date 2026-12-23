using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
#pragma warning disable SYSLIB0050 // OptionalField supports DataContractSerializer Slice-C/D save compatibility, not BinaryFormatter.

namespace Anthropocene.Simulation
{
    public enum PactKind
    {
        PatronClient = 0,     // Voluntary negotiated mutual bargain
        HegemonicClient = 1,  // Converted from peer Confederacy via Delian-League drift
        CoercedVassal = 2,    // Imposed via backed coercive threat or raid defeat
        DirectAnnexed = 3     // Slice D civic-gated integrated core town
    }

    // Stored in TributePact.DirectiveKind (existing [OptionalField] int):
    public enum SubordinateDirective
    {
        None = 0,                // Autonomous local Elder (zero directive bandwidth surcharge)
        FortifyPriority = 1,     // Elevate FortificationConstruction/Maintenance priority
        ExportCopperOrCraft = 2, // Elevate CopperOre/Ingots/Tools & Cloth output/export
        LevyMobilization = 3,    // Raise Retinue/militia levy boost to Overlord defense/projection
        TributeFocus = 4         // Prioritize full tribute delivery above local Development
    }

    // Encoded in Order.Population for OrderKind.AnnexOrSubjugate (Destination == -1):
    public enum ConquestMode
    {
        PeacefulAnnex = 0,        // Integrate willing loyal nearby subordinate (no raid)
        ConquerAnnex = 1,         // Backed conquest campaign -> DirectAnnexed if civic gate holds
        ConquerNucleate = 2,      // Backed conquest campaign -> Raze / Forced Nucleation (synoecism)
        ConquerHarshSubjugate = 3 // Backed conquest campaign -> Heavy CoercedVassal (early/low-civic)
    }

    public enum TributeForm
    {
        StapleFood = 0,       // Short-range bulky food (<= StapleTributeRange)
        CorveeLabor = 1,      // Short-range conserved Builder worker-years (<= CorveeRange)
        PortableWealth = 2,   // Longer-range CopperIngots / Cloth / AnimalFabric / CopperTools / Pots
        Livestock = 3,        // Longer-range conserved domestic Herd transfer
        Captives = 4          // Longer-range conserved Captives / resident transfer
    }

    public enum TributeResponsePosture
    {
        Auto = 0,               // Physical utility comparison (Submit vs Resist vs Exit)
        Resist = 1,             // Always refuse & mobilize defenders
        NegotiateUpToShare = 2, // Submit iff burden <= NegotiateTributeCap & survival meals safe
        CallConfederacy = 3,    // Mobilize Confederacy/Patron defense; fall back to Auto if isolated
        Exit = 4                // Emergency camp relocation / distress fission away from aggressor
    }

    public enum CoercionOutcome
    {
        None = 0,
        Submitted = 1,
        Resisted = 2,
        TargetExited = 3,
        BlockedExitFission = 4,
        InvalidOrCancelled = 5
    }

    public enum PolityOfferKind
    {
        ConfederacyInvite = 0,
        PatronOffer = 1,
        ClientRequest = 2
    }

    [Serializable]
    public sealed class Confederacy
    {
        public int Id;
        public int FoundedTurn;
        public double FoundedDays;
        public int AnchorCamp;                    // Stable regional anchor camp (lowest/founding member, reassigned if anchor exits)
        public List<int> Members = new List<int>(); // Sorted ascending Camp.Id; 2 <= Count <= MaxConfederacyMembers
        public double Cohesion;                   // [0, 1]
        public double SharedThreatMemory;         // [0, 1]
        public int LeadingMemberCamp = -1;        // Camp with highest composite power share (-1 if balanced)
        public double HegemonicDrift;             // [0, 1]; >= 1.0 triggers Delian-League conversion
        public bool CrisisAidEnabled = true;

        public Confederacy Copy()
        {
            var c = (Confederacy)MemberwiseClone();
            c.Members = Members == null ? new List<int>() : new List<int>(Members);
            return c;
        }
    }

    [Serializable]
    public sealed class TributePact
    {
        public int Id;
        public int OverlordCamp;                  // Patron / Hegemon / Suzerain Camp.Id
        public int SubordinateCamp;               // Client / Vassal Camp.Id (UNIQUE across all active Pacts)
        public PactKind Kind;
        public TributeForm Form;
        public double AnnualBurdenShare;          // [0.02, 0.45]
        public double Loyalty;                    // [0, 1]
        public double PatronCredibility;          // [0, 1]
        public double FoundedDays;
        public double LastUpdatedDays;
        public double NonAggressionUntilDays;
        public int ConsecutiveDefaults;
        public bool DefensiveLevyOwed;
        public bool FamineReliefPromised;
        public bool WealthPatronageActive;
        // --- Slice D Governance Fields (0 / false when GovernanceEnabled == false) ---
        [OptionalField] public int DirectiveKind;
        [OptionalField] public double BandwidthCost;
        [OptionalField] public bool DirectlyIntegrated;

        public TributePact Copy() => (TributePact)MemberwiseClone();
    }

    [Serializable]
    public sealed class DiplomaticTruce
    {
        public int CampA, CampB;                  // Canonical invariant: CampA < CampB
        public double EndDays;
        public string Reason;                     // "Submission", "RepelledRaid", "Secession", "ProposalCooldown", "LeagueBreakup", "PatronFailure", "Fracture"

        public DiplomaticTruce Copy() => (DiplomaticTruce)MemberwiseClone();
    }

    [Serializable]
    public sealed class PolityOffer
    {
        public int FromCamp, ToCamp;
        public PolityOfferKind Kind;
        public bool Flag;                         // CrisisAid (Confederacy) or WealthPatronage (PatronOffer)
        public int CreatedTurn;
        public double ExpiresDays;

        public PolityOffer Copy() => (PolityOffer)MemberwiseClone();
    }

    // Sparse authoritative capital bandwidth & generational cycling state (null when GovernanceEnabled == false).
    [Serializable]
    public sealed class PolityCapitalState
    {
        public int Camp;
        public double BandwidthCapacity, BandwidthLoad, OverextensionRatio;
        [OptionalField] public double ReignYears;
        [OptionalField] public double Legitimacy = 0.75;
        [OptionalField] public int SuccessionCount;
        [OptionalField] public double RecentShockSeverity;
        [OptionalField] public double LastEnforcementEfficacy = 1.0;
        [OptionalField] public int ShockPostureApplied; // 0=None, 1=Martial, 2=Mercantile

        [OnDeserializing]
        private void InitializeGovernanceDefaults(StreamingContext context)
        {
            ReignYears = 0.0;
            Legitimacy = 0.75;
            SuccessionCount = 0;
            RecentShockSeverity = 0.0;
            LastEnforcementEfficacy = 1.0;
            ShockPostureApplied = 0;
        }

        public PolityCapitalState Copy() => (PolityCapitalState)MemberwiseClone();
    }

    [Serializable]
    public sealed class PolityGraph
    {
        [OptionalField] public int NextPolityId = 1;
        [OptionalField] public List<Confederacy> Confederacies = new List<Confederacy>();
        [OptionalField] public List<TributePact> Pacts = new List<TributePact>();
        [OptionalField] public List<DiplomaticTruce> Truces = new List<DiplomaticTruce>();
        [OptionalField] public List<PolityOffer> Offers = new List<PolityOffer>();
        // --- Slice D Sparse Capital States (null when GovernanceEnabled == false) ---
        [OptionalField] public List<PolityCapitalState> CapitalStates;

        [OnDeserializing]
        private void InitializeDefaults(StreamingContext context)
        {
            NextPolityId = 1;
            Confederacies = new List<Confederacy>();
            Pacts = new List<TributePact>();
            Truces = new List<DiplomaticTruce>();
            Offers = new List<PolityOffer>();
            CapitalStates = null;
        }

        public PolityGraph CanonicalCopy() => new PolityGraph
        {
            NextPolityId = NextPolityId,
            Confederacies = Confederacies == null ? new List<Confederacy>()
                : Confederacies.Where(l => l != null).OrderBy(l => l.Id)
                    .Select(l => { var c = l.Copy(); c.Members.Sort(); return c; }).ToList(),
            Pacts = Pacts == null ? new List<TributePact>()
                : Pacts.Where(p => p != null).OrderBy(p => p.Id).Select(p => p.Copy()).ToList(),
            Truces = Truces == null ? new List<DiplomaticTruce>()
                : Truces.Where(t => t != null).OrderBy(t => t.CampA).ThenBy(t => t.CampB)
                    .ThenBy(t => t.Reason, StringComparer.Ordinal).Select(t => t.Copy()).ToList(),
            Offers = Offers == null ? new List<PolityOffer>()
                : Offers.Where(o => o != null).OrderBy(o => o.ToCamp).ThenBy(o => o.FromCamp)
                    .ThenBy(o => (int)o.Kind).Select(o => o.Copy()).ToList(),
            CapitalStates = CapitalStates == null ? null
                : CapitalStates.Where(s => s != null).OrderBy(s => s.Camp).Select(s => s.Copy()).ToList()
        };
    }

    [Serializable]
    public sealed class PolityReport
    {
        public int Turn;
        public string Kind;
        public int ActorCamp;
        public int TargetCamp = -1;
        public int PolityId;
        public PactKind PactKind;
        public TributeForm TributeForm;
        public CoercionOutcome Outcome;
        public double Quantity;
        public double DeliveredRatio = 1.0;
        public string Detail;

        public PolityReport Copy() => (PolityReport)MemberwiseClone();
    }

    // Observation-safe pre-validated coercion target with corridor-legal TributeForm bitmask.
    [Serializable]
    public sealed class PolityTributeTarget
    {
        public int Camp;
        public int AllowedFormMask; // Bit (1 << (int)TributeForm) set iff corridor-legal

        public PolityTributeTarget Copy() => new PolityTributeTarget
        {
            Camp = Camp,
            AllowedFormMask = AllowedFormMask
        };
    }

    // Observation-safe pre-validated Slice D directive target with legal SubordinateDirective bitmask.
    [Serializable]
    public sealed class GovernanceDirectiveTarget
    {
        public int Camp;
        public int AllowedDirectiveMask; // Bit (1 << (int)SubordinateDirective) set iff legal

        public GovernanceDirectiveTarget Copy() => new GovernanceDirectiveTarget
        {
            Camp = Camp,
            AllowedDirectiveMask = AllowedDirectiveMask
        };
    }

    // Observation-safe pre-validated Slice D conquest target with legal ConquestMode (1..3) bitmask.
    [Serializable]
    public sealed class GovernanceConquestTarget
    {
        public int Camp;
        public int AllowedModeMask; // Bit (1 << (int)ConquestMode) set iff legal for mode in 1..3
        public double EffectiveDistance;
        public bool RiverCorridor;
        public bool SailingCorridor;

        public GovernanceConquestTarget Copy() => new GovernanceConquestTarget
        {
            Camp = Camp,
            AllowedModeMask = AllowedModeMask,
            EffectiveDistance = EffectiveDistance,
            RiverCorridor = RiverCorridor,
            SailingCorridor = SailingCorridor
        };
    }

    // Owner-only unified multi-settlement governance telemetry for DirectlyIntegrated core towns ONLY (SchemaVersion = 32).
    [Serializable]
    public sealed class ObservedIntegratedSubordinateDto
    {
        public int Camp;
        public int Tile;
        public int Population;
        public int FoodCondition;
        public int DeficitTurns;
        public int FortificationTier;
        public double FortificationCoverage;
        public double CopperIngots;
        public double CopperWeapons;
        public double SmelterCapacity;
        public int RetinuePopulation;
        public SubordinateDirective ActiveDirective;
        public double DirectiveCompliance;
        public int LoyaltyBand;
        public double BandwidthCost;
        public double EffectiveDistance;
        public bool RiverCorridor;
        public bool SailingCorridor;

        public ObservedIntegratedSubordinateDto Copy() => (ObservedIntegratedSubordinateDto)MemberwiseClone();
    }

    // Pure per-turn directive specification passed into DemandControl and Trade via Camp.PolityObligation.
    // Transient: never saved or fingerprinted.
    public readonly struct GovernanceDirectiveSpec : IEquatable<GovernanceDirectiveSpec>
    {
        public readonly SubordinateDirective Directive;
        public readonly double EnforcementEfficacy;
        public readonly bool DirectlyIntegrated;
        public readonly double FortifyPriorityMultiplier;
        public readonly double FortifyContinuityGapShare;
        public readonly double ExportPriorityMultiplier;
        public readonly double CapitalTradeAffinityBonus;
        public readonly double LevyRetinueTargetFraction;
        public readonly double DevelopmentThrottleFactor;
        public readonly double ComplianceFloorBonus;

        public GovernanceDirectiveSpec(
            SubordinateDirective directive,
            double enforcementEfficacy,
            bool directlyIntegrated,
            double fortifyPriorityMultiplier,
            double fortifyContinuityGapShare,
            double exportPriorityMultiplier,
            double capitalTradeAffinityBonus,
            double levyRetinueTargetFraction,
            double developmentThrottleFactor,
            double complianceFloorBonus)
        {
            Directive = directive;
            EnforcementEfficacy = enforcementEfficacy;
            DirectlyIntegrated = directlyIntegrated;
            FortifyPriorityMultiplier = fortifyPriorityMultiplier;
            FortifyContinuityGapShare = fortifyContinuityGapShare;
            ExportPriorityMultiplier = exportPriorityMultiplier;
            CapitalTradeAffinityBonus = capitalTradeAffinityBonus;
            LevyRetinueTargetFraction = levyRetinueTargetFraction;
            DevelopmentThrottleFactor = developmentThrottleFactor;
            ComplianceFloorBonus = complianceFloorBonus;
        }

        public bool IsActive => Directive != SubordinateDirective.None;

        public static readonly GovernanceDirectiveSpec None = new GovernanceDirectiveSpec(
            SubordinateDirective.None, 1.0, false, 1.0, 0.0, 1.0, 0.0, 0.0, 1.0, 0.0);

        public bool Equals(GovernanceDirectiveSpec other)
            => Directive == other.Directive
               && DirectlyIntegrated == other.DirectlyIntegrated
               && Math.Abs(EnforcementEfficacy - other.EnforcementEfficacy) <= 1e-12
               && Math.Abs(FortifyPriorityMultiplier - other.FortifyPriorityMultiplier) <= 1e-12
               && Math.Abs(FortifyContinuityGapShare - other.FortifyContinuityGapShare) <= 1e-12
               && Math.Abs(ExportPriorityMultiplier - other.ExportPriorityMultiplier) <= 1e-12
               && Math.Abs(CapitalTradeAffinityBonus - other.CapitalTradeAffinityBonus) <= 1e-12
               && Math.Abs(LevyRetinueTargetFraction - other.LevyRetinueTargetFraction) <= 1e-12
               && Math.Abs(DevelopmentThrottleFactor - other.DevelopmentThrottleFactor) <= 1e-12
               && Math.Abs(ComplianceFloorBonus - other.ComplianceFloorBonus) <= 1e-12;

        public override bool Equals(object obj) => obj is GovernanceDirectiveSpec other && Equals(other);

        public override int GetHashCode()
            => ((int)Directive * 397) ^ (DirectlyIntegrated ? 1024 : 0) ^ BitConverter.DoubleToInt64Bits(EnforcementEfficacy).GetHashCode();
    }

    // Transient per-turn bilateral trade modifier from Confederacy / Patron-Client / DirectAnnexed ties.
    public readonly struct PolityTradeModifier : IEquatable<PolityTradeModifier>
    {
        public readonly int RangeBonus;
        public readonly double MarginMultiplier; // Multiplicative factor on bilateral trade margin (<= 1.0)
        public readonly bool IsAllied;
        public readonly bool DirectlyIntegrated;
        public readonly double ExportCopperAffinityBonus; // Slice D ExportCopperOrCraft valuation tie-break affinity

        public PolityTradeModifier(int rangeBonus, double marginMultiplier, bool isAllied,
            bool directlyIntegrated = false, double exportCopperAffinityBonus = 0.0)
        {
            RangeBonus = rangeBonus;
            MarginMultiplier = marginMultiplier;
            IsAllied = isAllied;
            DirectlyIntegrated = directlyIntegrated;
            ExportCopperAffinityBonus = exportCopperAffinityBonus;
        }

        public static readonly PolityTradeModifier None = new PolityTradeModifier(0, 1.0, false, false, 0.0);

        public bool Equals(PolityTradeModifier other)
            => RangeBonus == other.RangeBonus
               && Math.Abs(MarginMultiplier - other.MarginMultiplier) <= 1e-12
               && IsAllied == other.IsAllied
               && DirectlyIntegrated == other.DirectlyIntegrated
               && Math.Abs(ExportCopperAffinityBonus - other.ExportCopperAffinityBonus) <= 1e-12;

        public override bool Equals(object obj) => obj is PolityTradeModifier other && Equals(other);

        public override int GetHashCode()
            => RangeBonus ^ (IsAllied ? 1024 : 0) ^ (DirectlyIntegrated ? 2048 : 0)
               ^ BitConverter.DoubleToInt64Bits(MarginMultiplier).GetHashCode()
               ^ BitConverter.DoubleToInt64Bits(ExportCopperAffinityBonus).GetHashCode();
    }

    // Transient per-turn polity obligation attached to Camp.PolityObligation during planning and resolution.
    // Never saved or fingerprinted.
    public sealed class PolityTurnObligation
    {
        public int OverlordCamp = -1;
        public int PactId;
        public PactKind PactKind;
        public TributeForm Form;
        public double ComplianceFactor = 1.0;
        public double AnnualBurdenShare;
        public double StapleFoodTarget;
        public double CorveeWorkersRequested;
        public double CorveeEfficiency = 1.0;
        public double CorveeDeliveredBuilderYears;
        public double PortableWealthTargetValue;
        public int LivestockTargetAnimals;
        public int CaptiveTargetCount;
        public double ReceivedCorveeBuilderYears;
        public double ReceivedFamineAidFood;
        public double SentFamineAidFood;
        public double ReceivedPatronIngots;
        public double SentPatronIngots;
        public bool FamineWaived;
        public bool FromNewSubmission;
        // --- Slice D Governance Transient Fields (0 / 1.0 / None when GovernanceEnabled == false) ---
        public int ActiveDirectiveKind;
        public double EnforcementEfficacy = 1.0;
        public int DesiredPoliticalStewards;
        public bool DirectlyIntegrated;
        public GovernanceDirectiveSpec DirectiveSpec = GovernanceDirectiveSpec.None;
        public double OverextensionRatio;
        public int ShockPostureApplied;

        public PolityTurnObligation Copy() => (PolityTurnObligation)MemberwiseClone();
    }

    public sealed class PolityPostureChange
    {
        public int Camp;
        public TributeResponsePosture Posture;
        public bool RequireMutualConsent;
    }

    public sealed class PolityExitMove
    {
        public int Camp;
        public int FromTile;
        public int EscapeTile;
        public int AggressorCamp;
        public TributeForm DemandedForm;
        public double DemandedShare;
        public bool VoluntaryMove;
        public bool Blocked;
    }

    public sealed class PolityBackedRaid
    {
        public int AttackerCamp;
        public int TargetCamp;
        public int PlannedTargetTile;
        public TributeForm DemandedForm;
        public double DemandedShare;
        public double EffectiveDistance;
        public bool RiverCorridor;
        public bool SailingCorridor;
        public double AlliedDefensePower;
        public double PatronDefenseCommitted;
        public int PatronCamp = -1;
        public int ConquestMode; // 0 = standard Vassal in Slice C; Slice D ConquestMode (1..3)
    }

    // Transient per-turn Slice D conquest campaign intent attached to PolityPlan.
    public sealed class PolityConquestPlan
    {
        public int AttackerCamp;
        public int TargetCamp;
        public ConquestMode Mode;
        public double EffectiveDistance;
        public bool RiverCorridor;
        public bool SailingCorridor;
    }

    public sealed class PolityTributeSchedule
    {
        public int PactId; // 0 if newly created on Submit in Open
        public int OverlordCamp;
        public int SubordinateCamp;
        public PactKind Kind;
        public TributeForm Form;
        public double AnnualBurdenShare;
        public double ComplianceFactor = 1.0;
        public double EffectiveDistance;
        public bool RiverCorridor;
        public bool SailingCorridor;
        public bool FamineWaived;
        public bool FromNewSubmission;
        public double StapleFoodTarget;
        public double CorveeWorkers;
        public double CorveeEfficiency = 1.0;
        public double CorveeBuilderYears;
        public double PortableWealthTargetValue;
        public int LivestockTarget;
        public int CaptiveTarget;
        // Indexed by (int)CraftGood when non-null.
        public double[] StockGoods;
        public double[] MadeGoods;
    }

    public sealed class PolityAidTransfer
    {
        public int FromCamp;
        public int ToCamp;
        public int PolityId;
        public int PactId;
        public bool IsPatronRelief;
        public double TargetFood;
        public double EffectiveDistance;
    }

    public sealed class PolityPatronGift
    {
        public int FromCamp;
        public int ToCamp;
        public int PactId;
        public double TargetIngots;
    }

    public enum PolityMutationKind
    {
        ConfederacyFound = 0,
        ConfederacyJoin = 1,
        ConfederacyLeave = 2,
        PactCreate = 3,
        PactUpdate = 4,
        PactRemove = 5,
        TruceAdd = 6,
        OfferAdd = 7,
        DirectiveUpdate = 8,
        DirectAnnexUpgrade = 9,
        ConfederacyMerge = 10
    }

    public sealed class PolityGraphMutation
    {
        public PolityMutationKind Kind;
        public int PolityId;
        public int SecondaryPolityId;
        public int CampA;
        public int CampB;
        public PactKind PactKind;
        public TributeForm TributeForm;
        public PolityOfferKind OfferKind;
        public bool Flag;
        public double BurdenShare;
        public double Loyalty;
        public double Credibility;
        public double Cohesion;
        public double ThreatMemory;
        public double EndDays;
        public string Reason;
        public int ScheduleIndex = -1; // Links newly created submission pact to its schedule
        // Slice D governance mutation payload
        public int DirectiveKind;
        public bool DirectlyIntegrated;
        public double BandwidthCost;
    }

    // Pure per-turn political handshake output frozen in TurnPlanner.Prepare / Draft.
    // Transient: never saved or fingerprinted.
    public sealed class PolityPlan
    {
        public static readonly PolityPlan Empty = new PolityPlan();

        public readonly List<PolityPostureChange> PostureChanges = new List<PolityPostureChange>();
        public readonly List<PolityExitMove> ExitMoves = new List<PolityExitMove>();
        public readonly List<PolityBackedRaid> BackedRaids = new List<PolityBackedRaid>();
        public readonly List<PolityConquestPlan> ConquestPlans = new List<PolityConquestPlan>();
        public readonly List<PolityTributeSchedule> TributeSchedules = new List<PolityTributeSchedule>();
        public readonly List<PolityAidTransfer> FamineAid = new List<PolityAidTransfer>();
        public readonly List<PolityPatronGift> PatronGifts = new List<PolityPatronGift>();
        public readonly List<PolityGraphMutation> GraphMutations = new List<PolityGraphMutation>();
        public readonly List<PolityReport> PlannedReports = new List<PolityReport>();
        public readonly Dictionary<long, PolityTradeModifier> TradeModifiers = new Dictionary<long, PolityTradeModifier>();
        // Made-to-order tribute claims indexed by (int)CraftGood, mirroring TradePlan.Exports.
        public readonly Dictionary<int, double[]> TributeExports = new Dictionary<int, double[]>();
        // Opening stock tribute parts escrowed at Open, indexed by (int)CraftGood.
        public readonly Dictionary<int, double[]> TributeStockEscrow = new Dictionary<int, double[]>();
        public readonly Dictionary<int, PolityTurnObligation> Obligations = new Dictionary<int, PolityTurnObligation>();
        public readonly Dictionary<int, double> AlliedDefensePowerByTarget = new Dictionary<int, double>();
        public readonly Dictionary<int, double> PatronDefenseCommittedByTarget = new Dictionary<int, double>();
        public readonly Dictionary<int, int> DefendingPatronByTarget = new Dictionary<int, int>();
        public readonly Dictionary<int, double> LevyBonusByOverlord = new Dictionary<int, double>();
        public readonly HashSet<int> BlockedExitCamps = new HashSet<int>();
        public readonly Dictionary<int, ulong> CampStamps = new Dictionary<int, ulong>();
        public readonly Dictionary<int, double> OpeningFoodDelta = new Dictionary<int, double>();
        public readonly Dictionary<int, double> OpeningIngotDelta = new Dictionary<int, double>();
        // Slice D transient capital & directive planning maps
        public readonly Dictionary<int, double> CapitalOverextension = new Dictionary<int, double>();
        public readonly Dictionary<int, double> CapitalEnforcementEfficacy = new Dictionary<int, double>();
        public readonly Dictionary<int, int> CapitalShockPosture = new Dictionary<int, int>();
        public readonly Dictionary<int, double> CapitalRecentShockSeverity = new Dictionary<int, double>();
        public readonly Dictionary<int, GovernanceDirectiveSpec> SubordinateDirectives = new Dictionary<int, GovernanceDirectiveSpec>();

        public bool HasAfterProductionSettlement => TributeSchedules.Count > 0;

        public ulong StampOf(int campId) => CampStamps.TryGetValue(campId, out ulong s) ? s : 0UL;

        public IEnumerable<Order> ExitOrdersForPlacement()
        {
            for (int i = 0; i < ExitMoves.Count; i++)
            {
                var ex = ExitMoves[i];
                if (ex != null && !ex.VoluntaryMove && ex.EscapeTile >= 0)
                    yield return new Order(OrderKind.Move, ex.Camp, destination: ex.EscapeTile);
            }
        }

        public PolityTradeModifier TradeModifierFor(int campA, int campB)
            => TradeModifiers.TryGetValue(PairKey(campA, campB), out var m) ? m : PolityTradeModifier.None;

        public bool Changes(int campId)
            => Obligations.ContainsKey(campId)
               || SubordinateDirectives.ContainsKey(campId)
               || TributeExports.ContainsKey(campId)
               || TributeStockEscrow.ContainsKey(campId)
               || OpeningFoodDelta.ContainsKey(campId)
               || OpeningIngotDelta.ContainsKey(campId)
               || BlockedExitCamps.Contains(campId);

        public static long PairKey(int a, int b)
        {
            int lo = a < b ? a : b;
            int hi = a < b ? b : a;
            return ((long)lo << 32) | (uint)hi;
        }

        public static long DirectedPairKey(int from, int to)
            => ((long)from << 32) | (uint)to;

        public static bool TradeModifiersEqual(PolityPlan a, PolityPlan b)
        {
            var ma = a?.TradeModifiers;
            var mb = b?.TradeModifiers;
            int ca = ma?.Count ?? 0;
            int cb = mb?.Count ?? 0;
            if (ca != cb) return false;
            if (ca == 0) return true;
            foreach (var pair in ma)
                if (!mb.TryGetValue(pair.Key, out var other) || !pair.Value.Equals(other))
                    return false;
            return true;
        }

        public static bool TributeExportsEqual(PolityPlan a, PolityPlan b)
        {
            if (!GoodsMapEqual(a?.TributeExports, b?.TributeExports)) return false;
            if (!GoodsMapEqual(a?.TributeStockEscrow, b?.TributeStockEscrow)) return false;
            return true;
        }

        private static bool GoodsMapEqual(Dictionary<int, double[]> a, Dictionary<int, double[]> b)
        {
            int ca = a?.Count ?? 0;
            int cb = b?.Count ?? 0;
            if (ca != cb) return false;
            if (ca == 0) return true;
            foreach (var pair in a)
            {
                if (!b.TryGetValue(pair.Key, out var other)) return false;
                var arr = pair.Value;
                if (arr == null && other == null) continue;
                if (arr == null || other == null || arr.Length != other.Length) return false;
                for (int i = 0; i < arr.Length; i++)
                    if (Math.Abs(arr[i] - other[i]) > 1e-12) return false;
            }
            return true;
        }

        // Mirrors Trade.ApplyToPlanningCamp: applies opening food/ingot/stock escrow deltas,
        // made-to-order TributeExports, PolityObligation, CorveeBuilderYears, and EmergencyExitFission
        // onto a private planning view without mutating authoritative WorldState.
        public static void ApplyToPlanningCamp(Camp view, PolityPlan plan)
        {
            if (view == null || plan == null) return;
            if (plan.OpeningFoodDelta.TryGetValue(view.Id, out double foodDelta) && Math.Abs(foodDelta) > 1e-12)
            {
                if (foodDelta < 0)
                {
                    double take = Math.Min(-foodDelta, Math.Max(0, view.Food));
                    double total = view.Food;
                    if (total > 1e-12 && take > 0)
                    {
                        double keep = Math.Max(0, 1.0 - take / total);
                        view.PlantFood *= keep;
                        view.AnimalFood *= keep;
                        view.AquaticFood *= keep;
                    }
                }
                else
                {
                    view.PlantFood += foodDelta;
                }
            }
            if (plan.OpeningIngotDelta.TryGetValue(view.Id, out double ingotDelta) && Math.Abs(ingotDelta) > 1e-12 && view.Inventory != null)
                view.Inventory.CopperIngots = Math.Max(0, view.Inventory.CopperIngots + ingotDelta);

            if (plan.TributeStockEscrow.TryGetValue(view.Id, out var escrow) && escrow != null && view.Inventory != null)
            {
                for (int i = 0; i < PolityEconomy.PortableWealthGoods.Length; i++)
                {
                    var g = PolityEconomy.PortableWealthGoods[i];
                    int idx = (int)g;
                    if (idx < escrow.Length && escrow[idx] > 1e-12)
                    {
                        double held = PolityEconomy.GetPortableStock(view, g);
                        PolityEconomy.SetPortableStock(view, g, Math.Max(0, held - escrow[idx]));
                    }
                }
            }
            if (plan.TributeExports.TryGetValue(view.Id, out var exports) && exports != null)
                view.TributeExports = (double[])exports.Clone();
            if (plan.Obligations.TryGetValue(view.Id, out var obl) && obl != null)
            {
                view.PolityObligation = obl.Copy();
                view.CorveeBuilderYears = Math.Max(0, obl.ReceivedCorveeBuilderYears);
            }
            if (plan.BlockedExitCamps.Contains(view.Id))
                view.EmergencyExitFission = true;
        }
    }

    public sealed class PolityScheduleEscrow
    {
        public int ScheduleIndex;
        public int SubordinateCamp;
        public int OverlordCamp;
        public double[] HeldGoods; // Indexed by (int)CraftGood
    }

    // Transient resolver state held across Open -> SettleAfterProduction -> Close.
    public sealed class PolitySettlement
    {
        public readonly PolityPlan Plan;
        public readonly List<PolityScheduleEscrow> Escrows = new List<PolityScheduleEscrow>();
        public readonly Dictionary<int, int> ResolvedPactIdByScheduleIndex = new Dictionary<int, int>();
        public readonly Dictionary<int, double> DeliveredRatioByPact = new Dictionary<int, double>();
        public readonly HashSet<int> FamineAidSentByPatron = new HashSet<int>();
        public readonly HashSet<int> WealthPatronageDelivered = new HashSet<int>();
        public readonly Dictionary<long, PolityBackedRaid> BackedRaidsByPair = new Dictionary<long, PolityBackedRaid>();
        public readonly Dictionary<int, double> OpeningFoodDeltaByCamp = new Dictionary<int, double>();

        public PolitySettlement(PolityPlan plan)
        {
            Plan = plan ?? PolityPlan.Empty;
        }
    }

    // Paired raid outcome read by PolityEconomy.Close from Slice B's TurnRecord.Raids.
    public sealed class PolityRaidOutcome
    {
        public int AttackerCamp;
        public int DefenderCamp;
        public string Status;
        public double AttackerPower;
        public double DefensivePower;
        public double ForceRatio;
        public double BreachIntensity;
        public bool FromCoerciveDemand;
        public TributeForm DemandedForm;
        public double DemandedShare;
        public int PatronCamp = -1;
        public double PatronDefenseCommitted;
        public int ConquestMode;
        public RaidReport Report;
    }

    // Narrow 1-to-1 binding adapter between Slice C Polities and Slice B WarfareEconomy (Contract §8.1).
    public static class PolityWarfareSeam
    {
        private const double Epsilon = 1e-12;

        public static double MartialEthos(Camp c)
            => c == null ? 0.0 : ClampFinite(c.CivicMartialEthos, -1.0, 1.0);

        public static double MartialEthos(WorldState w, Camp c)
            => WarfareEconomy.Enabled(w) ? MartialEthos(c) : 0.0;

        public static double CooperativeTrust(Camp c)
            => WarfareEconomy.CooperativeTrustFactor(c);

        // Unified corridor-aware distance spanning both Slice B raid ranges and Slice C polity ranges
        // (<= WealthTributeOverlandRange overland, <= Wealth + River/Sailing bonuses on corridors).
        // Delegates to WarfareEconomy.EffectiveDistance within raid range and uses WarfareEconomy.OverlandDistance
        // (zero-alloc TLS scratch) beyond BaseRaidRange while forbidding ocean crossings without Sailing.
        public static double EffectiveDistance(WorldState w, Camp a, Camp b,
            out bool reachable, out bool river, out bool sea)
        {
            reachable = false;
            river = false;
            sea = false;
            if (w?.Tiles == null || a == null || b == null || !WarfareEconomy.Enabled(w.Config))
                return double.PositiveInfinity;
            if (a.Tile < 0 || a.Tile >= w.Tiles.Length || b.Tile < 0 || b.Tile >= w.Tiles.Length)
                return double.PositiveInfinity;
            if (a.Tile == b.Tile)
            {
                reachable = true;
                return 0.0;
            }

            bool sailing = FishingEconomy.SailingEnabled(w, a) || FishingEconomy.SailingEnabled(w, b);
            double raidDist = WarfareEconomy.EffectiveDistance(w, a.Tile, b.Tile, sailing,
                out bool raidReachable, out bool raidRiver, out bool raidSea);
            if (raidReachable)
            {
                reachable = true;
                river = raidRiver;
                sea = raidSea;
                return raidDist;
            }

            var ch = w.Config.Chalcolithic;
            int hexDist = w.Map.Distance(a.Tile, b.Tile);
            var corridors = TradeCorridorIndex.For(w);
            int maxOverland = Math.Max(ch.BaseRaidRange, Math.Max(ch.WealthTributeOverlandRange, ch.ConfederacyBaseRange));
            int maxRiver = Math.Max(ch.BaseRaidRange + ch.RiverRaidRangeBonus,
                Math.Max(ch.WealthTributeOverlandRange, ch.ConfederacyBaseRange) + ch.RiverTradeRangeBonus);
            int maxSea = Math.Max(ch.BaseRaidRange + ch.SailingRaidRangeBonus,
                Math.Max(ch.WealthTributeOverlandRange, ch.ConfederacyBaseRange) + ch.SailingTradeRangeBonus);

            river = corridors != null && corridors.SameRiverBasin(a.Tile, b.Tile) && hexDist <= maxRiver;
            sea = sailing && corridors != null && corridors.SharesSeaComponent(a.Tile, b.Tile) && hexDist <= maxSea;
            if (river || sea)
            {
                double best = double.PositiveInfinity;
                if (river) best = Math.Min(best, hexDist * ch.RiverRaidDistanceMultiplier);
                if (sea) best = Math.Min(best, hexDist * ch.SailingRaidDistanceMultiplier);
                reachable = true;
                return best;
            }

            if (hexDist > maxOverland)
                return double.PositiveInfinity;

            double overland = WarfareEconomy.OverlandDistance(w, a.Tile, b.Tile, maxOverland);
            if (double.IsInfinity(overland))
                return double.PositiveInfinity;

            reachable = true;
            return overland;
        }

        public static double LocalDefense(WorldState w, Camp c)
            => WarfareEconomy.Enabled(w) && c != null ? WarfareEconomy.DefensivePower(w, c, 0.0) : 0.0;

        public static double ProjectOffense(WorldState w, Camp from, Camp to)
        {
            if (!WarfareEconomy.Enabled(w) || from == null || to == null || from.Population <= 0)
                return 0.0;
            if (from.Tile == to.Tile)
                return WarfareEconomy.ProjectedOffensivePower(w, from, from.Tile);

            double dEff = EffectiveDistance(w, from, to, out bool reachable, out _, out _);
            if (!reachable) return 0.0;
            double baseOff = WarfareEconomy.ProjectedOffensivePower(w, from, from.Tile);
            if (!(baseOff > Epsilon)) return 0.0;
            return baseOff * WarfareEconomy.ProjectionFactor(w.Config, dEff);
        }

        public static double ProjectDefense(WorldState w, Camp ally, Camp defended)
            => ProjectOffense(w, ally, defended);

        public static double NormalizedFortification(WorldState w, Camp c)
            => WarfareEconomy.Enabled(w) && c != null ? WarfareEconomy.FortificationCoverage(w, c) : 0.0;

        public static bool CanProjectCoercion(WorldState w, Camp c)
            => PolityEconomy.Enabled(w)
               && c != null
               && c.Population > 0
               && WarfareEconomy.FreePopulation(c) >= w.Config.MinimumCamp
               && WarfareEconomy.ProjectedOffensivePower(w, c, c.Tile) >= w.Config.Chalcolithic.MinCoercionProjectionPower;

        public static double AlliedDefensePowerFor(PolityPlan polityPlan, int defenderCamp)
            => polityPlan != null && polityPlan.AlliedDefensePowerByTarget.TryGetValue(defenderCamp, out double p)
                ? Math.Max(0.0, p) : 0.0;

        // Merges resisted PolityPlan.BackedRaids into Slice B's RaidPlan list, deduplicating by AttackerCamp.
        public static void AttachBackedRaidsAndDefenders(WorldState w, PolityPlan polityPlan, List<RaidPlan> raids)
        {
            if (w == null || polityPlan == null || raids == null || polityPlan.BackedRaids.Count == 0)
                return;

            var existingAttackers = new HashSet<int>();
            for (int i = 0; i < raids.Count; i++)
                if (raids[i] != null) existingAttackers.Add(raids[i].AttackerCamp);

            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            for (int i = 0; i < w.Camps.Count; i++)
                if (w.Camps[i] != null) campsById[w.Camps[i].Id] = w.Camps[i];

            for (int i = 0; i < polityPlan.BackedRaids.Count; i++)
            {
                var br = polityPlan.BackedRaids[i];
                if (br == null || !existingAttackers.Add(br.AttackerCamp)) continue;
                if (!campsById.TryGetValue(br.AttackerCamp, out var att) || att.Population <= 0) continue;
                if (!campsById.TryGetValue(br.TargetCamp, out var def) || def.Population <= 0) continue;

                raids.Add(new RaidPlan
                {
                    AttackerCamp = br.AttackerCamp,
                    TargetCamp = br.TargetCamp,
                    PlannedTargetTile = br.PlannedTargetTile >= 0 ? br.PlannedTargetTile : def.Tile,
                    MobilizedMilitia = WarfareEconomy.ComputeOffensiveMilitia(w, att),
                    EffectiveDistance = br.EffectiveDistance,
                    RiverCorridor = br.RiverCorridor,
                    SailingCorridor = br.SailingCorridor
                });
            }

            raids.Sort((a, b) =>
            {
                int cmp = a.TargetCamp.CompareTo(b.TargetCamp);
                return cmp != 0 ? cmp : a.AttackerCamp.CompareTo(b.AttackerCamp);
            });
        }

        public static List<PolityRaidOutcome> ReadRaidOutcomes(TurnRecord record, PolitySettlement settlement)
        {
            var outcomes = new List<PolityRaidOutcome>();
            if (record?.Raids == null || record.Raids.Count == 0) return outcomes;
            var plan = settlement?.Plan;

            for (int i = 0; i < record.Raids.Count; i++)
            {
                var r = record.Raids[i];
                if (r == null) continue;
                PolityBackedRaid backed = null;
                settlement?.BackedRaidsByPair.TryGetValue(PolityPlan.DirectedPairKey(r.Attacker, r.Defender), out backed);

                int patronCamp = -1;
                double patronDef = 0;
                if (backed != null)
                {
                    patronCamp = backed.PatronCamp;
                    patronDef = backed.PatronDefenseCommitted;
                }
                else if (plan != null)
                {
                    if (plan.DefendingPatronByTarget.TryGetValue(r.Defender, out int pc)) patronCamp = pc;
                    if (plan.PatronDefenseCommittedByTarget.TryGetValue(r.Defender, out double pd)) patronDef = pd;
                }

                outcomes.Add(new PolityRaidOutcome
                {
                    AttackerCamp = r.Attacker,
                    DefenderCamp = r.Defender,
                    Status = r.Status,
                    AttackerPower = r.OffensivePower,
                    DefensivePower = r.DefensivePower,
                    ForceRatio = r.ForceRatio,
                    BreachIntensity = r.BreachIntensity,
                    FromCoerciveDemand = backed != null,
                    DemandedForm = backed != null ? backed.DemandedForm : TributeForm.PortableWealth,
                    DemandedShare = backed != null ? backed.DemandedShare : 0.0,
                    PatronCamp = patronCamp,
                    PatronDefenseCommitted = patronDef,
                    ConquestMode = backed != null ? backed.ConquestMode : 0,
                    Report = r
                });
            }
            return outcomes;
        }

        public static void RecordPatronReliability(Camp patron, double delta, double years)
            => WarfareEconomy.RecordPatronAction(patron, delta, years);

        // Conserved post-demography Captives tribute transfer (Contract §5.3.4 & §8.1):
        // draws existing Captives first, then up to floor(FreePopulation * MaxCaptiveTributeResidentShare)
        // free residents (when burden >= TributeTierStandard) while strictly preserving MinimumCamp.
        public static int TransferCaptives(WorldState w, Camp from, Camp to, int count, TurnRecord record, double annualBurdenShare = 0.0)
        {
            if (w == null || from == null || to == null || from.Id == to.Id || count <= 0 || from.Population <= 0 || to.Population <= 0)
                return 0;

            int moved = 0;
            int remaining = count;
            if (from.Captives > 0)
            {
                int takeCap = Math.Min(remaining, Math.Min(from.Captives, from.Population));
                if (takeCap > 0)
                {
                    int actual = WarfareEconomy.TransferPeople(w, from, to, takeCap, true, true, record, "CaptiveTribute");
                    moved += actual;
                    remaining -= actual;
                }
            }

            var ch = w.Config?.Chalcolithic;
            if (remaining > 0 && ch != null && annualBurdenShare >= ch.TributeTierStandard - 1e-9 && ch.MaxCaptiveTributeResidentShare > 0)
            {
                int freePop = WarfareEconomy.FreePopulation(from);
                int maxFromFree = (int)Math.Floor(freePop * ch.MaxCaptiveTributeResidentShare);
                int spareAboveFloor = Math.Max(0, freePop - w.Config.MinimumCamp);
                int takeFree = Math.Min(remaining, Math.Min(maxFromFree, spareAboveFloor));
                if (takeFree > 0)
                {
                    int actual = WarfareEconomy.TransferPeople(w, from, to, takeFree, false, true, record, "CaptiveTribute");
                    moved += actual;
                }
            }
            return moved;
        }

        // Conserved post-demography Livestock tribute transfer preserving >= 2 breeding animals in any herd of size >= 3.
        public static int TransferLivestock(WorldState w, Camp from, Camp to, int maxAnimals, TurnRecord record)
        {
            if (w?.Herds == null || from == null || to == null || from.Id == to.Id || maxAnimals <= 0)
                return 0;

            var herds = w.Herds.Where(h => h != null && h.DomesticCamp == from.Id && h.Animals >= 3)
                .OrderBy(h => h.Id).ToArray();
            if (herds.Length == 0) return 0;

            int safeTotal = 0;
            for (int i = 0; i < herds.Length; i++)
                safeTotal += herds[i].Animals - 2;
            int want = Math.Min(maxAnimals, safeTotal);
            if (want <= 0) return 0;

            // Fast path: when the first herd alone covers `want` while keeping >= 2 breeding animals,
            // delegate directly to Slice B's WarfareEconomy.TransferLivestock.
            if (herds[0].Animals - 2 >= want)
                return WarfareEconomy.TransferLivestock(w, from, to, want, record);

            // Multi-herd path: take up to (h.Animals - 2) per herd preserving exact animal conservation.
            bool toHusbandry = CultivationEconomy.HusbandryEnabled(to);
            int remaining = want;
            int totalMoved = 0;
            for (int i = 0; i < herds.Length && remaining > 0; i++)
            {
                var h = herds[i];
                int avail = Math.Max(0, h.Animals - 2);
                int take = Math.Min(remaining, avail);
                if (take <= 0) continue;

                double frac = h.Animals > 0 ? take / (double)h.Animals : 0.0;
                double gMove = h.GrowthRemainder * frac;
                double dMove = h.DeathRemainder * frac;

                if (toHusbandry)
                {
                    h.Animals -= take;
                    h.GrowthRemainder = Math.Max(0, h.GrowthRemainder - gMove);
                    h.DeathRemainder = Math.Max(0, h.DeathRemainder - dMove);

                    Herd dest = null;
                    for (int j = 0; j < w.Herds.Count; j++)
                    {
                        var cand = w.Herds[j];
                        if (cand != null && cand.DomesticCamp == to.Id && cand.Species == h.Species)
                        {
                            if (dest == null || cand.Id < dest.Id) dest = cand;
                        }
                    }
                    if (dest != null)
                    {
                        dest.Tile = to.Tile;
                        dest.Animals += take;
                        dest.GrowthRemainder += gMove;
                        dest.DeathRemainder += dMove;
                    }
                    else
                    {
                        var species = w.Config.GetSpecies(h.Species);
                        w.Herds.Add(new Herd
                        {
                            Id = w.NextId++,
                            Tile = to.Tile,
                            Animals = take,
                            Capacity = Math.Max(species.MaximumAnimals, species.MaximumHerdSize),
                            DomesticCamp = to.Id,
                            OwnerSociety = to.SocietyId,
                            Species = h.Species,
                            GrowthRemainder = gMove,
                            DeathRemainder = dMove,
                            LastNutrition = 1,
                            LastFoodNutrition = 1,
                            LastWaterNutrition = 1,
                            ManagementFulfillment = 1,
                            NutritionInitialized = true
                        });
                    }
                }
                else
                {
                    var species = w.Config.GetSpecies(h.Species);
                    h.Animals -= take;
                    h.GrowthRemainder = Math.Max(0, h.GrowthRemainder - gMove);
                    h.DeathRemainder = Math.Max(0, h.DeathRemainder - dMove);
                    to.AnimalFood += take * species.FoodYield;
                }
                totalMoved += take;
                remaining -= take;
            }
            if (totalMoved > 0)
                record?.Log("Livestock tribute: " + totalMoved + " animals from camp " + from.Id + " to camp " + to.Id + ".");
            return totalMoved;
        }

        private static double ClampFinite(double v, double lo, double hi)
            => double.IsNaN(v) ? 0.0 : (double.IsInfinity(v) ? (v > 0 ? hi : lo) : Numbers.Clamp(v, lo, hi));
    }
}
