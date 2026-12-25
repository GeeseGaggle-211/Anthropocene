using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Threading;
#pragma warning disable SYSLIB0050 // OptionalField supports DataContractSerializer Slice-A save compatibility, not BinaryFormatter.

namespace Anthropocene.Simulation
{
    [Serializable]
    public sealed class ChalcolithicSettings
    {
        public bool Enabled = false;

        // Unlock & Diffusion
        public double DiscoveryThreshold = 400.0;
        public double DiscoveryCraftWeight = 1.0;
        public double DiscoveryProspectWeight = 0.5;
        public double DiscoveryProspectCapPerTurn = 40.0;
        public double CopperTradeDiffusionBase = 120.0;
        public double GeneralTradeDiffusionPerVolume = 4.0;
        public double KilnFiringDiffusionMultiplier = 1.5;
        public int ContactDiffusionRange = 6;
        public double ContactDiffusionPerYear = 2.5;
        public int ContactDiffusionMaxPartners = 3;

        // Smelter Capital & Metallurgy
        public double SmelterBuilderYears = 1.0;
        public double SmelterHousingMaterials = 0.5;
        public double SmelterHalfLifeYears = 80.0;
        public double SmelterPaybackYears = 40.0;
        public double SmeltingOutputPerBaseDays = 0.5;
        public double OrePerIngot = 2.0;
        public double WoodFuelPerIngot = 6.0;
        public double IngotsPerCopperTool = 1.0;
        public double CopperToolOutputPerBaseDays = 1.0;

        // Wear, Recasting & Mastery
        public double OutputsPerCopperToolBase = 12.0;
        public double ArsenicalHardeningBonus = 0.50;
        public double MasteryThreshold = 400.0;
        public double RecastRecoveryFraction = 0.85;

        // Targeted Tool Productivity
        public double CopperBuilderMultiplier = 2.0;
        public double CopperCraftMultiplier = 1.35;
        public double CopperToolmakingMultiplier = 1.25;
        public double CopperWoodcuttingMultiplier = 1.60;
        public double CopperFishingMultiplier = 1.25;
        public double CopperForestClearingReduction = 0.60;
        public double CopperToolsPerUtilityWorker = 0.25;
        public double CopperWoodUnitsPerOutput = 8.0;
        public double CopperFishingWorkerYearsPerOutput = 10.0;
        public double CopperClearingEffortPerTool = 2.0;

        // DemandControl & Export Buffers
        public double CopperToolTargetPerResident = 0.08;
        public double MaxTargetCopperTools = 48.0;
        public double ExportIngotCapPerTurn = 16.0;
        public double MaxExportIngotStock = 30.0;
        public double MaxExportOreStock = 40.0;
        public double WoodFuelSafetyReserveFraction = 0.40;

        // Trade Reach, Parity & Arbitrage
        public bool PlayerZeroTradeEnabled = true;
        public int RiverTradeRangeBonus = 6;
        public double RiverTransportCostMultiplier = 0.50;
        public int RiverContactRange = 14;
        public int SailingTradeRangeBonus = 8;
        public double SailingTransportCostMultiplier = 0.45;
        public int SailingContactRange = 14;
        public bool RelayArbitrageEnabled = true;
        public int RelayMaxHops = 2;
        public double RelayBufferMax = 12.0;
        public double RelayBuyFactor = 1.25;
        public double RelayHopDecay = 0.90;
        public double ExportReservationDiscount = 0.65;

        // Mining Outpost Fission
        public double MiningOutpostSiteBonus = 0.15;
        public int MiningOutpostFissionRadius = 6;

        // ---- Slice B: Baseline & Copper Warfare, Fortifications, Captives & Martial Ethos ----
        [OptionalField] public bool WarfareEnabled = false;

        // Copper Weapons & Recasting
        [OptionalField] public double IngotsPerCopperWeapon = 1.0;
        [OptionalField] public double CopperWeaponOutputPerBaseDays = 1.0;
        [OptionalField] public double WeaponsPerRetinue = 1.0;
        [OptionalField] public double CopperWeaponRetinueBonus = 0.85;
        [OptionalField] public double ArsenicalWeaponBonus = 0.25;
        [OptionalField] public double CopperWeaponMilitiaBonus = 0.40;
        [OptionalField] public double WeaponCombatWearPerYear = 0.06;
        [OptionalField] public double WeaponPeacetimeWearPerYear = 0.008;

        // Fortification Capital (Tier 1 & Tier 2)
        [OptionalField] public double FortificationTier1PerSqrtPop = 2.0;
        [OptionalField] public double FortificationTier2PerSqrtPop = 4.5;
        [OptionalField] public double FortificationTier2MinComplexity = 0.25;
        [OptionalField] public int FortificationTier2NonCivicMinPop = 120;
        [OptionalField] public double FortificationTier1DecayPerYear = 0.030;
        [OptionalField] public double FortificationTier2DecayPerYear = 0.015;
        [OptionalField] public double FortificationBuildBuilderYears = 1.5;
        [OptionalField] public double FortificationBuildHousingMaterials = 0.75;
        [OptionalField] public double FortificationMaintainBuilderYears = 0.75;
        [OptionalField] public double FortificationMaintainHousingMaterials = 0.35;
        [OptionalField] public double FortificationTier1DefenseBonus = 0.75;
        [OptionalField] public double FortificationTier2DefenseBonus = 2.00;
        [OptionalField] public double FortificationTier1GarrisonFloor = 12.0;
        [OptionalField] public double FortificationTier2GarrisonFloor = 30.0;
        [OptionalField] public double FortificationPaybackYears = 40.0;

        // Three-Pillar Military & Raiding
        [OptionalField] public int BaseRaidRange = 5;
        [OptionalField] public int RiverRaidRangeBonus = 3;
        [OptionalField] public int SailingRaidRangeBonus = 4;
        [OptionalField] public double RiverRaidDistanceMultiplier = 0.55;
        [OptionalField] public double SailingRaidDistanceMultiplier = 0.50;
        [OptionalField] public double RaidProjectionScale = 5.5;
        [OptionalField] public double RaidOverlandFoodDecayScale = 1.6;
        [OptionalField] public double RaidCorridorFoodDecayScale = 5.0;
        [OptionalField] public double RetinueCombatWeight = 3.2;
        [OptionalField] public double MaxRetinueFraction = 0.15;
        [OptionalField] public double AusterityMaxRetinueFraction = 0.22;
        [OptionalField] public double RaidMilitiaLaborDutyShare = 0.20;
        [OptionalField] public double RaidCarryPerFighter = 1.2;
        [OptionalField] public double RaidFoodPerCarryUnit = 12.0;
        [OptionalField] public double RaidVarianceHalfWidth = 0.10;
        [OptionalField] public double RaidHerdLootRatePerYear = 0.035;
        [OptionalField] public double RaidMaxHerdLootFraction = 0.55;
        [OptionalField] public double RaidCaptureRatePerYear = 0.014;
        [OptionalField] public double RaidMaxCaptureFraction = 0.25;
        [OptionalField] public double RaidGoodsLootRatePerYear = 0.045;
        [OptionalField] public double RaidDestructionRatePerYear = 0.025;
        [OptionalField] public double RaidMaxDestructionFraction = 0.45;
        [OptionalField] public double RaidBaseCombatMortalityRate = 0.012;
        [OptionalField] public double RaidMaxMortalityRate = 0.045;

        // Captives & Unfree Labor
        [OptionalField] public double CaptivesPerGuardRetinue = 6.5;
        [OptionalField] public double CaptiveFortificationPolicingReduction = 0.40;
        [OptionalField] public double CaptiveBaseEscapeRatePerYear = 0.060;
        [OptionalField] public double CaptiveAssimilationRatePerYear = 0.025;
        [OptionalField] public double CaptiveStratificationPush = 0.30;
        [OptionalField] public int CaptiveEscapeReturnRange = 12;
        [OptionalField] public int CaptiveEscapeRefugeRange = 8;

        // Martial Ethos (M) & Pole Trade-Offs
        [OptionalField] public double MartialRelaxationRate = 0.022;
        [OptionalField] public double MartialFeedbackStrength = 0.20;
        [OptionalField] public double MartialFocusSteeringShift = 0.35;
        [OptionalField] public double DaughterMartialRetention = 0.60;
        [OptionalField] public double MartialTradeFrictionScale = 0.35;
        [OptionalField] public double PredatorTradeFrictionScale = 0.40;
        [OptionalField] public double MartialImmigrationFriction = 0.035;
        [OptionalField] public double PredatorImmigrationFriction = 0.040;
        [OptionalField] public double MartialCohesionSensitivity = 0.08;
        [OptionalField] public double IdleWarriorFeudPenalty = 0.14;
        [OptionalField] public double RaidExposureRelaxationRate = 0.025;

        // ---- Slice C: Coercive Tribute, Ad-Hoc Confederacies, Patron-Client Obligations & Dubious Vassals ----
        [OptionalField] public bool PolitiesEnabled = false;

        // Graph & Range Bounds
        [OptionalField] public int MaxConfederacyMembers = 12;
        [OptionalField] public int MaxTributariesPerOverlord = 12;
        [OptionalField] public int MaxIncomingPolityOffers = 4;
        [OptionalField] public int ConfederacyBaseRange = 9;
        [OptionalField] public int ConfederacyMaxSpan = 22;
        [OptionalField] public int StapleTributeOverlandRange = 3;
        [OptionalField] public int StapleTributeRiverBonus = 5;
        [OptionalField] public int StapleTributeSailingBonus = 6;
        [OptionalField] public int CorveeOverlandRange = 2;
        [OptionalField] public int CorveeRiverBonus = 3;
        [OptionalField] public int WealthTributeOverlandRange = 11;

        // Tribute Tiers & Physical Limits
        [OptionalField] public double TributeTierModest = 0.08;
        [OptionalField] public double TributeTierStandard = 0.15;
        [OptionalField] public double TributeTierHeavy = 0.24;
        [OptionalField] public double MaxCorveeWorkforceShare = 0.15;
        [OptionalField] public double CorveeDistanceEfficiencyLoss = 0.12;
        [OptionalField] public double MaxCaptiveTributeResidentShare = 0.05;
        [OptionalField] public double MinCoercionProjectionPower = 4.0;
        [OptionalField] public double VassalSubjugationBreachThreshold = 0.55;
        [OptionalField] public double TributeTruceYears = 20.0;

        // Confederacy Dynamics & Delian-League Drift
        [OptionalField] public double ConfederacyReinforcementShare = 0.45;
        [OptionalField] public double ConfederacyMaxDefenseMultiplier = 2.50;
        [OptionalField] public double ConfederacyTradeMarginReduction = 0.35;
        [OptionalField] public int ConfederacyTradeRangeBonus = 2;
        [OptionalField] public double ConfederacyCrisisAidMaxShare = 0.10;
        [OptionalField] public double ConfederacyThreatDecayRate = 0.035;
        [OptionalField] public double ConfederacyCohesionRelaxRate = 0.030;
        [OptionalField] public double ConfederacyDissolutionThreshold = 0.22;
        [OptionalField] public double HegemonicPowerShareThreshold = 0.55;
        [OptionalField] public double HegemonicDominanceRatio = 2.0;
        [OptionalField] public double HegemonicDriftRatePerYear = 0.045;

        // Patron-Client & Vassal Loyalty Dynamics
        [OptionalField] public double PatronDefenseShare = 0.65;
        [OptionalField] public double PatronTradeMarginReduction = 0.40;
        [OptionalField] public int PatronTradeRangeBonus = 2;
        [OptionalField] public double PatronFamineReliefMaxShare = 0.12;
        [OptionalField] public double PatronGiftIngotsPerYear = 0.15;
        [OptionalField] public double PatronFailureCredibilityShock = 0.35;
        [OptionalField] public double PatronFailureLoyaltyShock = 0.30;
        [OptionalField] public double VassalLoyaltyRelaxRate = 0.045;
        [OptionalField] public double VassalOverlordDefeatShock = 0.25;
        [OptionalField] public double VassalDubiousThreshold = 0.50;
        [OptionalField] public double VassalRebellionThreshold = 0.25;
        [OptionalField] public int PolityProposalCooldownTurns = 2;

        // ---- Slice D: Steward Political Bandwidth, Direct Directives, Civic-Gated Annexation, Forced Nucleation & Generational Cycling ----
        [OptionalField] public bool GovernanceEnabled = false;

        // Physical Steward Bandwidth
        [OptionalField] public double GovernanceBaseBandwidth = 2.0;
        [OptionalField] public double GovernanceBandwidthPerSteward = 0.45;
        [OptionalField] public double GovernanceDomesticStewardShare = 0.65;
        [OptionalField] public double GovernanceDomesticStewardSynergy = 0.35;
        [OptionalField] public double GovernanceComplexityGain = 1.20;
        [OptionalField] public double GovernanceAccountingMultiplier = 1.65;
        [OptionalField] public double MaxPoliticalStewardFraction = 0.08;

        // Bandwidth Cost Hierarchy
        [OptionalField] public double BandwidthCostConfederacy = 0.15;
        [OptionalField] public double BandwidthCostPatronClient = 0.45;
        [OptionalField] public double BandwidthCostHegemonicClient = 0.75;
        [OptionalField] public double BandwidthCostCoercedVassal = 1.10;
        [OptionalField] public double BandwidthCostDirectAnnexed = 2.20;
        [OptionalField] public double BandwidthIndirectDistanceSlope = 0.06;
        [OptionalField] public double BandwidthDirectDistanceSlope = 0.22;
        [OptionalField] public double BandwidthDirectDistanceQuad = 0.025;
        [OptionalField] public double BandwidthDirectiveFortify = 1.10;
        [OptionalField] public double BandwidthDirectiveExport = 1.45;
        [OptionalField] public double BandwidthDirectiveLevy = 1.60;
        [OptionalField] public double BandwidthDirectiveTribute = 1.30;
        [OptionalField] public double IntegratedDirectiveDiscount = 0.65;

        // Overextension Feedback
        [OptionalField] public double OverextensionEnforcementExponent = 1.15;
        [OptionalField] public double OverextensionLoyaltyPenaltyScale = 0.45;
        [OptionalField] public double OverextensionDistanceSlope = 0.12;
        [OptionalField] public double NonIntegratedDirectiveResentment = 0.08;

        // Conquest, Forced Nucleation & Civic-Gated Annexation
        [OptionalField] public double AnnexMinComplexity = 0.45;
        [OptionalField] public int AnnexMinStewards = 4;
        [OptionalField] public double AnnexMaxEffectiveDistance = 5.0;
        [OptionalField] public double AnnexMaxProjectedOverextension = 1.15;
        [OptionalField] public double PeacefulAnnexMinLoyalty = 0.72;
        [OptionalField] public double IntegratedExtractionFrictionFactor = 0.55;
        [OptionalField] public double IntegratedTradeMarginReduction = 0.60;
        [OptionalField] public int IntegratedTradeRangeBonus = 3;
        [OptionalField] public double IntegratedDefenseShare = 0.85;
        [OptionalField] public double ForcedNucleationBreachThreshold = 0.65;
        [OptionalField] public double NucleationMaxEffectiveDistance = 4.0;
        [OptionalField] public double NucleationCaptiveShare = 0.45;
        [OptionalField] public double NucleationCapitalFreeShare = 0.70;
        [OptionalField] public double HarshSubjugationInitialLoyalty = 0.35;

        // Generational Cycling & Cultural Shock Posture
        [OptionalField] public double MeanReignYears = 22.0;
        [OptionalField] public double SuccessionShockBase = 0.34;
        [OptionalField] public double LegitimacyRelaxRate = 0.040;
        [OptionalField] public double ShockMemoryRelaxRate = 0.045;
        [OptionalField] public double LegitimacyDefeatShock = 0.30;
        [OptionalField] public double LegitimacyFamineShock = 0.25;
        [OptionalField] public double PolityFractureLegitimacyThreshold = 0.25;
        [OptionalField] public double CoreDeintegrationLegitimacyThreshold = 0.15;
        [OptionalField] public double MartialShockTradeFriction = 0.15;

        // Urban Fission & Deliberate Colonization (opt-in; false by default in C# and legacy saves)
        [OptionalField] public bool ColonizationEnabled = false;
        [OptionalField] public int UrbanFissionCohortCap = 180;
        [OptionalField] public int FissionRiverRange = 7;
        [OptionalField] public int FissionSailingRange = 8;
        [OptionalField] public int ColonyReconRiverRange = 8;
        [OptionalField] public int ColonyReconSailingRange = 10;
        [OptionalField] public int ColonyMinFounderPopulation = 1100;
        [OptionalField] public double ColonyCohortFraction = 0.12;
        [OptionalField] public int ColonyMinCohort = 60;
        [OptionalField] public int ColonyMaxCohort = 180;
        [OptionalField] public int ColonyOverlandRange = 6;
        [OptionalField] public int ColonyRiverRange = 10;
        [OptionalField] public int ColonySailingRange = 12;
        [OptionalField] public int ColonyCopperRange = 8;
        [OptionalField] public double ColonyCooldownYears = 160.0;
        [OptionalField] public double ColonyMaxProjectedOverextension = 1.05;
        [OptionalField] public double ColonyStarterHousingMaterialPerCapita = 0.15;
        [OptionalField] public double ColonyStarterWoodPerCapita = 0.20;

        // Chalcolithic Immigration Cultural Dilution & Scaling (opt-in; false by default in C# and legacy saves)
        [OptionalField] public bool ImmigrationScalingEnabled = false;
        [OptionalField] public double ImmigrationCulturalDilutionWeight = 1.0;
        [OptionalField] public int ImmigrationRiverRangeBonus = 4;
        [OptionalField] public int ImmigrationSailingRangeBonus = 6;
        [OptionalField] public int ImmigrationPolityRangeBonus = 4;
        [OptionalField] public double ImmigrationCorridorDistanceMultiplier = 0.50;
        [OptionalField] public double ImmigrationFissionBlockMinShare = 0.08;

        [OnDeserializing]
        private void InitializeSliceDefaults(StreamingContext context)
        {
            // DataContractSerializer skips field initializers, so Slice-A / Slice-B / Slice-C saves missing
            // newer OptionalFields deserialize cleanly with opt-in flags false and valid defaults.
            WarfareEnabled = false;
            IngotsPerCopperWeapon = 1.0;
            CopperWeaponOutputPerBaseDays = 1.0;
            WeaponsPerRetinue = 1.0;
            CopperWeaponRetinueBonus = 0.85;
            ArsenicalWeaponBonus = 0.25;
            CopperWeaponMilitiaBonus = 0.40;
            WeaponCombatWearPerYear = 0.06;
            WeaponPeacetimeWearPerYear = 0.008;
            FortificationTier1PerSqrtPop = 2.0;
            FortificationTier2PerSqrtPop = 4.5;
            FortificationTier2MinComplexity = 0.25;
            FortificationTier2NonCivicMinPop = 120;
            FortificationTier1DecayPerYear = 0.030;
            FortificationTier2DecayPerYear = 0.015;
            FortificationBuildBuilderYears = 1.5;
            FortificationBuildHousingMaterials = 0.75;
            FortificationMaintainBuilderYears = 0.75;
            FortificationMaintainHousingMaterials = 0.35;
            FortificationTier1DefenseBonus = 0.75;
            FortificationTier2DefenseBonus = 2.00;
            FortificationTier1GarrisonFloor = 12.0;
            FortificationTier2GarrisonFloor = 30.0;
            FortificationPaybackYears = 40.0;
            BaseRaidRange = 5;
            RiverRaidRangeBonus = 3;
            SailingRaidRangeBonus = 4;
            RiverRaidDistanceMultiplier = 0.55;
            SailingRaidDistanceMultiplier = 0.50;
            RaidProjectionScale = 5.5;
            RaidOverlandFoodDecayScale = 1.6;
            RaidCorridorFoodDecayScale = 5.0;
            RetinueCombatWeight = 3.2;
            MaxRetinueFraction = 0.15;
            AusterityMaxRetinueFraction = 0.22;
            RaidMilitiaLaborDutyShare = 0.20;
            RaidCarryPerFighter = 1.2;
            RaidFoodPerCarryUnit = 12.0;
            RaidVarianceHalfWidth = 0.10;
            RaidHerdLootRatePerYear = 0.035;
            RaidMaxHerdLootFraction = 0.55;
            RaidCaptureRatePerYear = 0.014;
            RaidMaxCaptureFraction = 0.25;
            RaidGoodsLootRatePerYear = 0.045;
            RaidDestructionRatePerYear = 0.025;
            RaidMaxDestructionFraction = 0.45;
            RaidBaseCombatMortalityRate = 0.012;
            RaidMaxMortalityRate = 0.045;
            CaptivesPerGuardRetinue = 6.5;
            CaptiveFortificationPolicingReduction = 0.40;
            CaptiveBaseEscapeRatePerYear = 0.060;
            CaptiveAssimilationRatePerYear = 0.025;
            CaptiveStratificationPush = 0.30;
            CaptiveEscapeReturnRange = 12;
            CaptiveEscapeRefugeRange = 8;
            MartialRelaxationRate = 0.022;
            MartialFeedbackStrength = 0.20;
            MartialFocusSteeringShift = 0.35;
            DaughterMartialRetention = 0.60;
            MartialTradeFrictionScale = 0.35;
            PredatorTradeFrictionScale = 0.40;
            MartialImmigrationFriction = 0.035;
            PredatorImmigrationFriction = 0.040;
            MartialCohesionSensitivity = 0.08;
            IdleWarriorFeudPenalty = 0.14;
            RaidExposureRelaxationRate = 0.025;

            // Slice C defaults
            PolitiesEnabled = false;
            MaxConfederacyMembers = 12;
            MaxTributariesPerOverlord = 12;
            MaxIncomingPolityOffers = 4;
            ConfederacyBaseRange = 9;
            ConfederacyMaxSpan = 22;
            StapleTributeOverlandRange = 3;
            StapleTributeRiverBonus = 5;
            StapleTributeSailingBonus = 6;
            CorveeOverlandRange = 2;
            CorveeRiverBonus = 3;
            WealthTributeOverlandRange = 11;
            TributeTierModest = 0.08;
            TributeTierStandard = 0.15;
            TributeTierHeavy = 0.24;
            MaxCorveeWorkforceShare = 0.15;
            CorveeDistanceEfficiencyLoss = 0.12;
            MaxCaptiveTributeResidentShare = 0.05;
            MinCoercionProjectionPower = 4.0;
            VassalSubjugationBreachThreshold = 0.55;
            TributeTruceYears = 20.0;
            ConfederacyReinforcementShare = 0.45;
            ConfederacyMaxDefenseMultiplier = 2.50;
            ConfederacyTradeMarginReduction = 0.35;
            ConfederacyTradeRangeBonus = 2;
            ConfederacyCrisisAidMaxShare = 0.10;
            ConfederacyThreatDecayRate = 0.035;
            ConfederacyCohesionRelaxRate = 0.030;
            ConfederacyDissolutionThreshold = 0.22;
            HegemonicPowerShareThreshold = 0.55;
            HegemonicDominanceRatio = 2.0;
            HegemonicDriftRatePerYear = 0.045;
            PatronDefenseShare = 0.65;
            PatronTradeMarginReduction = 0.40;
            PatronTradeRangeBonus = 2;
            PatronFamineReliefMaxShare = 0.12;
            PatronGiftIngotsPerYear = 0.15;
            PatronFailureCredibilityShock = 0.35;
            PatronFailureLoyaltyShock = 0.30;
            VassalLoyaltyRelaxRate = 0.045;
            VassalOverlordDefeatShock = 0.25;
            VassalDubiousThreshold = 0.50;
            VassalRebellionThreshold = 0.25;
            PolityProposalCooldownTurns = 2;

            // Slice D defaults
            GovernanceEnabled = false;
            GovernanceBaseBandwidth = 2.0;
            GovernanceBandwidthPerSteward = 0.45;
            GovernanceDomesticStewardShare = 0.65;
            GovernanceDomesticStewardSynergy = 0.35;
            GovernanceComplexityGain = 1.20;
            GovernanceAccountingMultiplier = 1.65;
            MaxPoliticalStewardFraction = 0.08;
            BandwidthCostConfederacy = 0.15;
            BandwidthCostPatronClient = 0.45;
            BandwidthCostHegemonicClient = 0.75;
            BandwidthCostCoercedVassal = 1.10;
            BandwidthCostDirectAnnexed = 2.20;
            BandwidthIndirectDistanceSlope = 0.06;
            BandwidthDirectDistanceSlope = 0.22;
            BandwidthDirectDistanceQuad = 0.025;
            BandwidthDirectiveFortify = 1.10;
            BandwidthDirectiveExport = 1.45;
            BandwidthDirectiveLevy = 1.60;
            BandwidthDirectiveTribute = 1.30;
            IntegratedDirectiveDiscount = 0.65;
            OverextensionEnforcementExponent = 1.15;
            OverextensionLoyaltyPenaltyScale = 0.45;
            OverextensionDistanceSlope = 0.12;
            NonIntegratedDirectiveResentment = 0.08;
            AnnexMinComplexity = 0.45;
            AnnexMinStewards = 4;
            AnnexMaxEffectiveDistance = 5.0;
            AnnexMaxProjectedOverextension = 1.15;
            PeacefulAnnexMinLoyalty = 0.72;
            IntegratedExtractionFrictionFactor = 0.55;
            IntegratedTradeMarginReduction = 0.60;
            IntegratedTradeRangeBonus = 3;
            IntegratedDefenseShare = 0.85;
            ForcedNucleationBreachThreshold = 0.65;
            NucleationMaxEffectiveDistance = 4.0;
            NucleationCaptiveShare = 0.45;
            NucleationCapitalFreeShare = 0.70;
            HarshSubjugationInitialLoyalty = 0.35;
            MeanReignYears = 22.0;
            SuccessionShockBase = 0.34;
            LegitimacyRelaxRate = 0.040;
            ShockMemoryRelaxRate = 0.045;
            LegitimacyDefeatShock = 0.30;
            LegitimacyFamineShock = 0.25;
            PolityFractureLegitimacyThreshold = 0.25;
            CoreDeintegrationLegitimacyThreshold = 0.15;
            MartialShockTradeFriction = 0.15;
            ColonizationEnabled = false;
            UrbanFissionCohortCap = 180;
            FissionRiverRange = 7;
            FissionSailingRange = 8;
            ColonyReconRiverRange = 8;
            ColonyReconSailingRange = 10;
            ColonyMinFounderPopulation = 1100;
            ColonyCohortFraction = 0.12;
            ColonyMinCohort = 60;
            ColonyMaxCohort = 180;
            ColonyOverlandRange = 6;
            ColonyRiverRange = 10;
            ColonySailingRange = 12;
            ColonyCopperRange = 8;
            ColonyCooldownYears = 160.0;
            ColonyMaxProjectedOverextension = 1.05;
            ColonyStarterHousingMaterialPerCapita = 0.15;
            ColonyStarterWoodPerCapita = 0.20;
            ImmigrationScalingEnabled = false;
            ImmigrationCulturalDilutionWeight = 1.0;
            ImmigrationRiverRangeBonus = 4;
            ImmigrationSailingRangeBonus = 6;
            ImmigrationPolityRangeBonus = 4;
            ImmigrationCorridorDistanceMultiplier = 0.50;
            ImmigrationFissionBlockMinShare = 0.08;
        }

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        public void Validate(SimulationConfig cfg)
        {
            double[] positive =
            {
                DiscoveryThreshold, SmelterBuilderYears, SmelterHousingMaterials, SmelterHalfLifeYears, SmelterPaybackYears,
                SmeltingOutputPerBaseDays, OrePerIngot, WoodFuelPerIngot, IngotsPerCopperTool, CopperToolOutputPerBaseDays,
                OutputsPerCopperToolBase, MasteryThreshold, CopperToolsPerUtilityWorker, CopperWoodUnitsPerOutput,
                CopperFishingWorkerYearsPerOutput, CopperClearingEffortPerTool, CopperToolTargetPerResident
            };
            for (int i = 0; i < positive.Length; i++)
                if (!Finite(positive[i]) || !(positive[i] > 0))
                    throw new ArgumentException("Chalcolithic positive rate/threshold setting must be finite and greater than zero.");

            double[] nonNegative =
            {
                DiscoveryCraftWeight, DiscoveryProspectWeight, DiscoveryProspectCapPerTurn,
                CopperTradeDiffusionBase, GeneralTradeDiffusionPerVolume, ContactDiffusionPerYear,
                ExportIngotCapPerTurn, MaxExportIngotStock, MaxExportOreStock, RelayBufferMax
            };
            for (int i = 0; i < nonNegative.Length; i++)
                if (!Finite(nonNegative[i]) || nonNegative[i] < 0)
                    throw new ArgumentException("Chalcolithic weight/cap setting must be finite and nonnegative.");

            if (!Finite(KilnFiringDiffusionMultiplier) || KilnFiringDiffusionMultiplier < 1.0)
                throw new ArgumentException("KilnFiringDiffusionMultiplier must be finite and at least 1.0.");
            if (!Finite(ArsenicalHardeningBonus) || ArsenicalHardeningBonus < 0 || ArsenicalHardeningBonus > 2.0)
                throw new ArgumentException("ArsenicalHardeningBonus must lie in [0, 2.0].");
            if (!Finite(RecastRecoveryFraction) || RecastRecoveryFraction < 0 || RecastRecoveryFraction > 0.99)
                throw new ArgumentException("RecastRecoveryFraction must lie in [0, 0.99].");
            if (!Finite(CopperBuilderMultiplier) || CopperBuilderMultiplier < 1.0 || CopperBuilderMultiplier > 4.0)
                throw new ArgumentException("CopperBuilderMultiplier must lie in [1.0, 4.0].");
            if (!Finite(CopperWoodcuttingMultiplier) || CopperWoodcuttingMultiplier < 1.0 || CopperWoodcuttingMultiplier > 4.0)
                throw new ArgumentException("CopperWoodcuttingMultiplier must lie in [1.0, 4.0].");
            if (!Finite(CopperCraftMultiplier) || CopperCraftMultiplier < 1.0 || CopperCraftMultiplier > 3.0)
                throw new ArgumentException("CopperCraftMultiplier must lie in [1.0, 3.0].");
            if (!Finite(CopperToolmakingMultiplier) || CopperToolmakingMultiplier < 1.0 || CopperToolmakingMultiplier > 3.0)
                throw new ArgumentException("CopperToolmakingMultiplier must lie in [1.0, 3.0].");
            if (!Finite(CopperFishingMultiplier) || CopperFishingMultiplier < 1.0 || CopperFishingMultiplier > 3.0)
                throw new ArgumentException("CopperFishingMultiplier must lie in [1.0, 3.0].");
            if (!Finite(CopperForestClearingReduction) || CopperForestClearingReduction < 0 || CopperForestClearingReduction > 0.95)
                throw new ArgumentException("CopperForestClearingReduction must lie in [0, 0.95].");
            if (!Finite(MaxTargetCopperTools) || MaxTargetCopperTools < 2.0)
                throw new ArgumentException("MaxTargetCopperTools must be finite and at least 2.0.");
            if (!Finite(WoodFuelSafetyReserveFraction) || WoodFuelSafetyReserveFraction < 0 || WoodFuelSafetyReserveFraction > 1.0)
                throw new ArgumentException("WoodFuelSafetyReserveFraction must lie in [0, 1.0].");
            if (!Finite(RiverTransportCostMultiplier) || !(RiverTransportCostMultiplier > 0) || RiverTransportCostMultiplier > 1.0)
                throw new ArgumentException("RiverTransportCostMultiplier must lie in (0, 1.0].");
            if (!Finite(SailingTransportCostMultiplier) || !(SailingTransportCostMultiplier > 0) || SailingTransportCostMultiplier > 1.0)
                throw new ArgumentException("SailingTransportCostMultiplier must lie in (0, 1.0].");
            if (!Finite(RelayBuyFactor) || RelayBuyFactor < 1.0 || RelayBuyFactor > 3.0)
                throw new ArgumentException("RelayBuyFactor must lie in [1.0, 3.0].");
            if (!Finite(RelayHopDecay) || !(RelayHopDecay > 0.5) || RelayHopDecay > 0.99)
                throw new ArgumentException("RelayHopDecay must lie in (0.5, 0.99].");
            if (!Finite(ExportReservationDiscount) || !(ExportReservationDiscount > 0) || ExportReservationDiscount > 0.95)
                throw new ArgumentException("ExportReservationDiscount must lie in (0, 0.95].");
            if (!Finite(MiningOutpostSiteBonus) || MiningOutpostSiteBonus < 0 || MiningOutpostSiteBonus > 0.25)
                throw new ArgumentException("MiningOutpostSiteBonus must lie in [0, 0.25].");

            if (ContactDiffusionRange < 1 || ContactDiffusionRange > 20)
                throw new ArgumentException("ContactDiffusionRange must lie in [1, 20].");
            if (ContactDiffusionMaxPartners < 0 || ContactDiffusionMaxPartners > 16)
                throw new ArgumentException("ContactDiffusionMaxPartners must lie in [0, 16].");
            if (RiverTradeRangeBonus < 0 || RiverTradeRangeBonus > 16)
                throw new ArgumentException("RiverTradeRangeBonus must lie in [0, 16].");
            if (RiverContactRange < 0 || RiverContactRange > 20)
                throw new ArgumentException("RiverContactRange must lie in [0, 20].");
            if (SailingTradeRangeBonus < 0 || SailingTradeRangeBonus > 16)
                throw new ArgumentException("SailingTradeRangeBonus must lie in [0, 16].");
            if (SailingContactRange < 0 || SailingContactRange > 20)
                throw new ArgumentException("SailingContactRange must lie in [0, 20].");
            if (RelayMaxHops < 1 || RelayMaxHops > 4)
                throw new ArgumentException("RelayMaxHops must lie in [1, 4].");
            if (MiningOutpostFissionRadius < 1 || MiningOutpostFissionRadius > 8)
                throw new ArgumentException("MiningOutpostFissionRadius must lie in [1, 8].");

            if (RelayArbitrageEnabled)
            {
                double minRelayFactor = RelayBuyFactor * Math.Pow(RelayHopDecay, Math.Max(0, RelayMaxHops - 1));
                if (!(ExportReservationDiscount < minRelayFactor))
                    throw new ArgumentException("ExportReservationDiscount must be strictly below RelayBuyFactor * RelayHopDecay^(RelayMaxHops - 1).");
            }

            if (!Finite(ImmigrationCulturalDilutionWeight) || ImmigrationCulturalDilutionWeight < 0 || ImmigrationCulturalDilutionWeight > 1.0)
                throw new ArgumentException("ImmigrationCulturalDilutionWeight must lie in [0, 1.0].");
            if (ImmigrationRiverRangeBonus < 0 || ImmigrationRiverRangeBonus > 12)
                throw new ArgumentException("ImmigrationRiverRangeBonus must lie in [0, 12].");
            if (ImmigrationSailingRangeBonus < 0 || ImmigrationSailingRangeBonus > 14)
                throw new ArgumentException("ImmigrationSailingRangeBonus must lie in [0, 14].");
            if (ImmigrationPolityRangeBonus < 0 || ImmigrationPolityRangeBonus > 12)
                throw new ArgumentException("ImmigrationPolityRangeBonus must lie in [0, 12].");
            if (!Finite(ImmigrationCorridorDistanceMultiplier) || !(ImmigrationCorridorDistanceMultiplier > 0) || ImmigrationCorridorDistanceMultiplier > 1.0)
                throw new ArgumentException("ImmigrationCorridorDistanceMultiplier must lie in (0, 1.0].");
            if (!Finite(ImmigrationFissionBlockMinShare) || ImmigrationFissionBlockMinShare < 0 || ImmigrationFissionBlockMinShare > 0.25)
                throw new ArgumentException("ImmigrationFissionBlockMinShare must lie in [0, 0.25].");

            if (WarfareEnabled)
                ValidateWarfare();
            if (PolitiesEnabled)
                ValidatePolities();
            if (GovernanceEnabled)
                ValidateGovernance();
        }

        private void ValidateWarfare()
        {
            double[] positiveWarfare =
            {
                IngotsPerCopperWeapon, CopperWeaponOutputPerBaseDays, WeaponsPerRetinue,
                FortificationTier1PerSqrtPop, FortificationTier2PerSqrtPop,
                FortificationTier1DecayPerYear, FortificationTier2DecayPerYear,
                FortificationBuildBuilderYears, FortificationMaintainBuilderYears, FortificationPaybackYears,
                RaidProjectionScale, RaidOverlandFoodDecayScale, RaidCorridorFoodDecayScale,
                RaidCarryPerFighter, RaidFoodPerCarryUnit,
                CaptivesPerGuardRetinue, MartialRelaxationRate, RaidExposureRelaxationRate
            };
            for (int i = 0; i < positiveWarfare.Length; i++)
                if (!Finite(positiveWarfare[i]) || !(positiveWarfare[i] > 0))
                    throw new ArgumentException("Chalcolithic warfare positive setting must be finite and greater than zero.");

            double[] nonNegativeWarfare =
            {
                FortificationBuildHousingMaterials, FortificationMaintainHousingMaterials,
                FortificationTier1GarrisonFloor, FortificationTier2GarrisonFloor
            };
            for (int i = 0; i < nonNegativeWarfare.Length; i++)
                if (!Finite(nonNegativeWarfare[i]) || nonNegativeWarfare[i] < 0)
                    throw new ArgumentException("Chalcolithic warfare cost/floor setting must be finite and nonnegative.");

            if (!Finite(CopperWeaponRetinueBonus) || CopperWeaponRetinueBonus < 0 || CopperWeaponRetinueBonus > 3.0)
                throw new ArgumentException("CopperWeaponRetinueBonus must lie in [0, 3.0].");
            if (!Finite(ArsenicalWeaponBonus) || ArsenicalWeaponBonus < 0 || ArsenicalWeaponBonus > 1.5)
                throw new ArgumentException("ArsenicalWeaponBonus must lie in [0, 1.5].");
            if (!Finite(CopperWeaponMilitiaBonus) || CopperWeaponMilitiaBonus < 0 || CopperWeaponMilitiaBonus > 2.0)
                throw new ArgumentException("CopperWeaponMilitiaBonus must lie in [0, 2.0].");
            if (!Finite(WeaponCombatWearPerYear) || WeaponCombatWearPerYear < 0 || WeaponCombatWearPerYear > 0.50)
                throw new ArgumentException("WeaponCombatWearPerYear must lie in [0, 0.50].");
            if (!Finite(WeaponPeacetimeWearPerYear) || WeaponPeacetimeWearPerYear < 0 || WeaponPeacetimeWearPerYear > 0.20)
                throw new ArgumentException("WeaponPeacetimeWearPerYear must lie in [0, 0.20].");

            if (!(FortificationTier2PerSqrtPop > FortificationTier1PerSqrtPop))
                throw new ArgumentException("FortificationTier2PerSqrtPop must exceed FortificationTier1PerSqrtPop.");
            if (!Finite(FortificationTier2MinComplexity) || FortificationTier2MinComplexity < 0 || FortificationTier2MinComplexity > 1.0)
                throw new ArgumentException("FortificationTier2MinComplexity must lie in [0, 1.0].");
            if (FortificationTier2NonCivicMinPop < 20)
                throw new ArgumentException("FortificationTier2NonCivicMinPop must be at least 20.");
            if (!Finite(FortificationTier1DefenseBonus) || FortificationTier1DefenseBonus < 0 || FortificationTier1DefenseBonus > 3.0)
                throw new ArgumentException("FortificationTier1DefenseBonus must lie in [0, 3.0].");
            if (!Finite(FortificationTier2DefenseBonus) || FortificationTier2DefenseBonus < FortificationTier1DefenseBonus || FortificationTier2DefenseBonus > 5.0)
                throw new ArgumentException("FortificationTier2DefenseBonus must lie in [FortificationTier1DefenseBonus, 5.0].");
            if (FortificationTier2GarrisonFloor < FortificationTier1GarrisonFloor)
                throw new ArgumentException("FortificationTier2GarrisonFloor must be at least FortificationTier1GarrisonFloor.");

            if (BaseRaidRange < 2 || BaseRaidRange > 12)
                throw new ArgumentException("BaseRaidRange must lie in [2, 12].");
            if (RiverRaidRangeBonus < 0 || RiverRaidRangeBonus > 12)
                throw new ArgumentException("RiverRaidRangeBonus must lie in [0, 12].");
            if (SailingRaidRangeBonus < 0 || SailingRaidRangeBonus > 12)
                throw new ArgumentException("SailingRaidRangeBonus must lie in [0, 12].");
            if (!Finite(RiverRaidDistanceMultiplier) || !(RiverRaidDistanceMultiplier > 0) || RiverRaidDistanceMultiplier > 1.0)
                throw new ArgumentException("RiverRaidDistanceMultiplier must lie in (0, 1.0].");
            if (!Finite(SailingRaidDistanceMultiplier) || !(SailingRaidDistanceMultiplier > 0) || SailingRaidDistanceMultiplier > 1.0)
                throw new ArgumentException("SailingRaidDistanceMultiplier must lie in (0, 1.0].");
            if (!Finite(RetinueCombatWeight) || RetinueCombatWeight < 1.0 || RetinueCombatWeight > 10.0)
                throw new ArgumentException("RetinueCombatWeight must lie in [1.0, 10.0].");
            if (!Finite(MaxRetinueFraction) || !(MaxRetinueFraction > 0) || MaxRetinueFraction > 0.35)
                throw new ArgumentException("MaxRetinueFraction must lie in (0, 0.35].");
            if (!Finite(AusterityMaxRetinueFraction) || AusterityMaxRetinueFraction < MaxRetinueFraction || AusterityMaxRetinueFraction > 0.45)
                throw new ArgumentException("AusterityMaxRetinueFraction must lie in [MaxRetinueFraction, 0.45].");
            if (!Finite(RaidMilitiaLaborDutyShare) || RaidMilitiaLaborDutyShare < 0.05 || RaidMilitiaLaborDutyShare > 0.75)
                throw new ArgumentException("RaidMilitiaLaborDutyShare must lie in [0.05, 0.75].");
            if (!Finite(RaidVarianceHalfWidth) || RaidVarianceHalfWidth < 0 || RaidVarianceHalfWidth > 0.35)
                throw new ArgumentException("RaidVarianceHalfWidth must lie in [0, 0.35].");
            if (!Finite(RaidHerdLootRatePerYear) || RaidHerdLootRatePerYear < 0 || RaidHerdLootRatePerYear > 0.25)
                throw new ArgumentException("RaidHerdLootRatePerYear must lie in [0, 0.25].");
            if (!Finite(RaidMaxHerdLootFraction) || !(RaidMaxHerdLootFraction > 0) || RaidMaxHerdLootFraction > 0.90)
                throw new ArgumentException("RaidMaxHerdLootFraction must lie in (0, 0.90].");
            if (!Finite(RaidCaptureRatePerYear) || RaidCaptureRatePerYear < 0 || RaidCaptureRatePerYear > 0.15)
                throw new ArgumentException("RaidCaptureRatePerYear must lie in [0, 0.15].");
            if (!Finite(RaidMaxCaptureFraction) || !(RaidMaxCaptureFraction > 0) || RaidMaxCaptureFraction > 0.50)
                throw new ArgumentException("RaidMaxCaptureFraction must lie in (0, 0.50].");
            if (!Finite(RaidGoodsLootRatePerYear) || RaidGoodsLootRatePerYear < 0 || RaidGoodsLootRatePerYear > 0.25)
                throw new ArgumentException("RaidGoodsLootRatePerYear must lie in [0, 0.25].");
            if (!Finite(RaidDestructionRatePerYear) || RaidDestructionRatePerYear < 0 || RaidDestructionRatePerYear > 0.20)
                throw new ArgumentException("RaidDestructionRatePerYear must lie in [0, 0.20].");
            if (!Finite(RaidMaxDestructionFraction) || !(RaidMaxDestructionFraction > 0) || RaidMaxDestructionFraction > 0.80)
                throw new ArgumentException("RaidMaxDestructionFraction must lie in (0, 0.80].");
            if (!Finite(RaidBaseCombatMortalityRate) || RaidBaseCombatMortalityRate < 0 || RaidBaseCombatMortalityRate > 0.10)
                throw new ArgumentException("RaidBaseCombatMortalityRate must lie in [0, 0.10].");
            if (!Finite(RaidMaxMortalityRate) || RaidMaxMortalityRate < RaidBaseCombatMortalityRate || RaidMaxMortalityRate > 0.20)
                throw new ArgumentException("RaidMaxMortalityRate must lie in [RaidBaseCombatMortalityRate, 0.20].");

            if (!Finite(CaptiveFortificationPolicingReduction) || CaptiveFortificationPolicingReduction < 0 || CaptiveFortificationPolicingReduction > 0.75)
                throw new ArgumentException("CaptiveFortificationPolicingReduction must lie in [0, 0.75].");
            if (!Finite(CaptiveBaseEscapeRatePerYear) || CaptiveBaseEscapeRatePerYear < 0 || CaptiveBaseEscapeRatePerYear > 0.50)
                throw new ArgumentException("CaptiveBaseEscapeRatePerYear must lie in [0, 0.50].");
            if (!Finite(CaptiveAssimilationRatePerYear) || CaptiveAssimilationRatePerYear < 0 || CaptiveAssimilationRatePerYear > 0.20)
                throw new ArgumentException("CaptiveAssimilationRatePerYear must lie in [0, 0.20].");
            if (!Finite(CaptiveStratificationPush) || CaptiveStratificationPush < 0 || CaptiveStratificationPush > 0.60)
                throw new ArgumentException("CaptiveStratificationPush must lie in [0, 0.60].");
            if (CaptiveEscapeReturnRange < 1 || CaptiveEscapeReturnRange > 24)
                throw new ArgumentException("CaptiveEscapeReturnRange must lie in [1, 24].");
            if (CaptiveEscapeRefugeRange < 1 || CaptiveEscapeRefugeRange > 20)
                throw new ArgumentException("CaptiveEscapeRefugeRange must lie in [1, 20].");

            if (!Finite(MartialFeedbackStrength) || MartialFeedbackStrength < 0 || MartialFeedbackStrength > 0.30)
                throw new ArgumentException("MartialFeedbackStrength must lie in [0, 0.30].");
            if (!Finite(MartialFocusSteeringShift) || MartialFocusSteeringShift < 0 || MartialFocusSteeringShift > 0.75)
                throw new ArgumentException("MartialFocusSteeringShift must lie in [0, 0.75].");
            if (!Finite(DaughterMartialRetention) || DaughterMartialRetention < 0 || DaughterMartialRetention > 1.0)
                throw new ArgumentException("DaughterMartialRetention must lie in [0, 1.0].");
            if (!Finite(MartialTradeFrictionScale) || MartialTradeFrictionScale < 0 || MartialTradeFrictionScale > 0.75)
                throw new ArgumentException("MartialTradeFrictionScale must lie in [0, 0.75].");
            if (!Finite(PredatorTradeFrictionScale) || PredatorTradeFrictionScale < 0 || PredatorTradeFrictionScale > 1.0)
                throw new ArgumentException("PredatorTradeFrictionScale must lie in [0, 1.0].");
            if (!Finite(MartialImmigrationFriction) || MartialImmigrationFriction < 0 || MartialImmigrationFriction > 0.15)
                throw new ArgumentException("MartialImmigrationFriction must lie in [0, 0.15].");
            if (!Finite(PredatorImmigrationFriction) || PredatorImmigrationFriction < 0 || PredatorImmigrationFriction > 0.20)
                throw new ArgumentException("PredatorImmigrationFriction must lie in [0, 0.20].");
            if (!Finite(MartialCohesionSensitivity) || MartialCohesionSensitivity < 0 || MartialCohesionSensitivity > 0.25)
                throw new ArgumentException("MartialCohesionSensitivity must lie in [0, 0.25].");
            if (!Finite(IdleWarriorFeudPenalty) || IdleWarriorFeudPenalty < 0 || IdleWarriorFeudPenalty > 0.35)
                throw new ArgumentException("IdleWarriorFeudPenalty must lie in [0, 0.35].");
        }

        private void ValidatePolities()
        {
            if (MaxConfederacyMembers < 2 || MaxConfederacyMembers > 16)
                throw new ArgumentException("MaxConfederacyMembers must lie in [2, 16].");
            if (MaxTributariesPerOverlord < 1 || MaxTributariesPerOverlord > 32)
                throw new ArgumentException("MaxTributariesPerOverlord must lie in [1, 32].");
            if (MaxIncomingPolityOffers < 1 || MaxIncomingPolityOffers > 12)
                throw new ArgumentException("MaxIncomingPolityOffers must lie in [1, 12].");
            if (ConfederacyBaseRange < 2 || ConfederacyBaseRange > 16)
                throw new ArgumentException("ConfederacyBaseRange must lie in [2, 16].");
            if (ConfederacyMaxSpan < ConfederacyBaseRange || ConfederacyMaxSpan > 32)
                throw new ArgumentException("ConfederacyMaxSpan must lie in [ConfederacyBaseRange, 32].");
            if (StapleTributeOverlandRange < 1 || StapleTributeOverlandRange > 10)
                throw new ArgumentException("StapleTributeOverlandRange must lie in [1, 10].");
            if (StapleTributeRiverBonus < 0 || StapleTributeRiverBonus > 16)
                throw new ArgumentException("StapleTributeRiverBonus must lie in [0, 16].");
            if (StapleTributeSailingBonus < 0 || StapleTributeSailingBonus > 16)
                throw new ArgumentException("StapleTributeSailingBonus must lie in [0, 16].");
            if (CorveeOverlandRange < 1 || CorveeOverlandRange > 8)
                throw new ArgumentException("CorveeOverlandRange must lie in [1, 8].");
            if (CorveeRiverBonus < 0 || CorveeRiverBonus > 10)
                throw new ArgumentException("CorveeRiverBonus must lie in [0, 10].");
            if (WealthTributeOverlandRange < StapleTributeOverlandRange || WealthTributeOverlandRange > 20)
                throw new ArgumentException("WealthTributeOverlandRange must lie in [StapleTributeOverlandRange, 20].");

            if (!Finite(TributeTierModest) || !(TributeTierModest > 0) || TributeTierModest > 0.25)
                throw new ArgumentException("TributeTierModest must lie in (0, 0.25].");
            if (!Finite(TributeTierStandard) || !(TributeTierStandard > TributeTierModest) || TributeTierStandard > 0.35)
                throw new ArgumentException("TributeTierStandard must lie in (TributeTierModest, 0.35].");
            if (!Finite(TributeTierHeavy) || !(TributeTierHeavy > TributeTierStandard) || TributeTierHeavy > 0.45)
                throw new ArgumentException("TributeTierHeavy must lie in (TributeTierStandard, 0.45].");
            if (!Finite(MaxCorveeWorkforceShare) || !(MaxCorveeWorkforceShare > 0) || MaxCorveeWorkforceShare > 0.30)
                throw new ArgumentException("MaxCorveeWorkforceShare must lie in (0, 0.30].");
            if (!Finite(CorveeDistanceEfficiencyLoss) || CorveeDistanceEfficiencyLoss < 0 || CorveeDistanceEfficiencyLoss > 0.40)
                throw new ArgumentException("CorveeDistanceEfficiencyLoss must lie in [0, 0.40].");
            if (!Finite(MaxCaptiveTributeResidentShare) || MaxCaptiveTributeResidentShare < 0 || MaxCaptiveTributeResidentShare > 0.15)
                throw new ArgumentException("MaxCaptiveTributeResidentShare must lie in [0, 0.15].");
            if (!Finite(MinCoercionProjectionPower) || !(MinCoercionProjectionPower > 0))
                throw new ArgumentException("MinCoercionProjectionPower must be finite and greater than zero.");
            if (!Finite(VassalSubjugationBreachThreshold) || VassalSubjugationBreachThreshold < 0.25 || VassalSubjugationBreachThreshold > 1.0)
                throw new ArgumentException("VassalSubjugationBreachThreshold must lie in [0.25, 1.0].");
            if (!Finite(TributeTruceYears) || !(TributeTruceYears > 0))
                throw new ArgumentException("TributeTruceYears must be finite and greater than zero.");

            if (!Finite(ConfederacyReinforcementShare) || ConfederacyReinforcementShare < 0 || ConfederacyReinforcementShare > 1.0)
                throw new ArgumentException("ConfederacyReinforcementShare must lie in [0, 1.0].");
            if (!Finite(ConfederacyMaxDefenseMultiplier) || ConfederacyMaxDefenseMultiplier < 1.0 || ConfederacyMaxDefenseMultiplier > 5.0)
                throw new ArgumentException("ConfederacyMaxDefenseMultiplier must lie in [1.0, 5.0].");
            if (!Finite(ConfederacyTradeMarginReduction) || ConfederacyTradeMarginReduction < 0 || ConfederacyTradeMarginReduction > 0.80)
                throw new ArgumentException("ConfederacyTradeMarginReduction must lie in [0, 0.80].");
            if (ConfederacyTradeRangeBonus < 0 || ConfederacyTradeRangeBonus > 8)
                throw new ArgumentException("ConfederacyTradeRangeBonus must lie in [0, 8].");
            if (!Finite(ConfederacyCrisisAidMaxShare) || ConfederacyCrisisAidMaxShare < 0 || ConfederacyCrisisAidMaxShare > 0.30)
                throw new ArgumentException("ConfederacyCrisisAidMaxShare must lie in [0, 0.30].");
            if (!Finite(ConfederacyThreatDecayRate) || !(ConfederacyThreatDecayRate > 0))
                throw new ArgumentException("ConfederacyThreatDecayRate must be finite and greater than zero.");
            if (!Finite(ConfederacyCohesionRelaxRate) || !(ConfederacyCohesionRelaxRate > 0))
                throw new ArgumentException("ConfederacyCohesionRelaxRate must be finite and greater than zero.");
            if (!Finite(ConfederacyDissolutionThreshold) || !(ConfederacyDissolutionThreshold > 0) || ConfederacyDissolutionThreshold > 0.50)
                throw new ArgumentException("ConfederacyDissolutionThreshold must lie in (0, 0.50].");
            if (!Finite(HegemonicPowerShareThreshold) || HegemonicPowerShareThreshold < 0.40 || HegemonicPowerShareThreshold > 0.90)
                throw new ArgumentException("HegemonicPowerShareThreshold must lie in [0.40, 0.90].");
            if (!Finite(HegemonicDominanceRatio) || HegemonicDominanceRatio < 1.25 || HegemonicDominanceRatio > 5.0)
                throw new ArgumentException("HegemonicDominanceRatio must lie in [1.25, 5.0].");
            if (!Finite(HegemonicDriftRatePerYear) || HegemonicDriftRatePerYear < 0 || HegemonicDriftRatePerYear > 0.25)
                throw new ArgumentException("HegemonicDriftRatePerYear must lie in [0, 0.25].");

            if (!Finite(PatronDefenseShare) || PatronDefenseShare < 0 || PatronDefenseShare > 1.0)
                throw new ArgumentException("PatronDefenseShare must lie in [0, 1.0].");
            if (!Finite(PatronTradeMarginReduction) || PatronTradeMarginReduction < 0 || PatronTradeMarginReduction > 0.80)
                throw new ArgumentException("PatronTradeMarginReduction must lie in [0, 0.80].");
            if (PatronTradeRangeBonus < 0 || PatronTradeRangeBonus > 8)
                throw new ArgumentException("PatronTradeRangeBonus must lie in [0, 8].");
            if (!Finite(PatronFamineReliefMaxShare) || PatronFamineReliefMaxShare < 0 || PatronFamineReliefMaxShare > 0.30)
                throw new ArgumentException("PatronFamineReliefMaxShare must lie in [0, 0.30].");
            if (!Finite(PatronGiftIngotsPerYear) || PatronGiftIngotsPerYear < 0 || PatronGiftIngotsPerYear > 2.0)
                throw new ArgumentException("PatronGiftIngotsPerYear must lie in [0, 2.0].");
            if (!Finite(PatronFailureCredibilityShock) || PatronFailureCredibilityShock < 0 || PatronFailureCredibilityShock > 1.0)
                throw new ArgumentException("PatronFailureCredibilityShock must lie in [0, 1.0].");
            if (!Finite(PatronFailureLoyaltyShock) || PatronFailureLoyaltyShock < 0 || PatronFailureLoyaltyShock > 1.0)
                throw new ArgumentException("PatronFailureLoyaltyShock must lie in [0, 1.0].");
            if (!Finite(VassalLoyaltyRelaxRate) || !(VassalLoyaltyRelaxRate > 0))
                throw new ArgumentException("VassalLoyaltyRelaxRate must be finite and greater than zero.");
            if (!Finite(VassalOverlordDefeatShock) || VassalOverlordDefeatShock < 0 || VassalOverlordDefeatShock > 1.0)
                throw new ArgumentException("VassalOverlordDefeatShock must lie in [0, 1.0].");
            if (!Finite(VassalDubiousThreshold) || !(VassalDubiousThreshold > 0.25) || VassalDubiousThreshold > 0.80)
                throw new ArgumentException("VassalDubiousThreshold must lie in (0.25, 0.80].");
            if (!Finite(VassalRebellionThreshold) || !(VassalRebellionThreshold > 0) || !(VassalRebellionThreshold < VassalDubiousThreshold))
                throw new ArgumentException("VassalRebellionThreshold must lie in (0, VassalDubiousThreshold).");
            if (PolityProposalCooldownTurns < 0 || PolityProposalCooldownTurns > 10)
                throw new ArgumentException("PolityProposalCooldownTurns must lie in [0, 10].");
        }

        private void ValidateGovernance()
        {
            double[] positiveGovernance =
            {
                GovernanceBaseBandwidth, GovernanceBandwidthPerSteward,
                BandwidthCostConfederacy, BandwidthCostPatronClient,
                BandwidthCostHegemonicClient, BandwidthCostCoercedVassal,
                BandwidthDirectiveFortify, BandwidthDirectiveExport,
                BandwidthDirectiveLevy, BandwidthDirectiveTribute,
                LegitimacyRelaxRate, ShockMemoryRelaxRate
            };
            for (int i = 0; i < positiveGovernance.Length; i++)
                if (!Finite(positiveGovernance[i]) || !(positiveGovernance[i] > 0))
                    throw new ArgumentException("Chalcolithic governance positive setting must be finite and greater than zero.");

            if (!Finite(GovernanceDomesticStewardShare) || GovernanceDomesticStewardShare < 0 || GovernanceDomesticStewardShare > 1.0)
                throw new ArgumentException("GovernanceDomesticStewardShare must lie in [0, 1.0].");
            if (!Finite(GovernanceDomesticStewardSynergy) || GovernanceDomesticStewardSynergy < 0 || GovernanceDomesticStewardSynergy > 1.0)
                throw new ArgumentException("GovernanceDomesticStewardSynergy must lie in [0, 1.0].");
            if (!Finite(GovernanceComplexityGain) || GovernanceComplexityGain < 0 || GovernanceComplexityGain > 4.0)
                throw new ArgumentException("GovernanceComplexityGain must lie in [0, 4.0].");
            if (!Finite(GovernanceAccountingMultiplier) || GovernanceAccountingMultiplier < 1.0 || GovernanceAccountingMultiplier > 4.0)
                throw new ArgumentException("GovernanceAccountingMultiplier must lie in [1.0, 4.0].");
            if (!Finite(MaxPoliticalStewardFraction) || MaxPoliticalStewardFraction < 0 || MaxPoliticalStewardFraction > 0.25)
                throw new ArgumentException("MaxPoliticalStewardFraction must lie in [0, 0.25].");

            if (!Finite(BandwidthCostDirectAnnexed) || !(BandwidthCostDirectAnnexed > BandwidthCostCoercedVassal))
                throw new ArgumentException("BandwidthCostDirectAnnexed must be finite and exceed BandwidthCostCoercedVassal.");
            if (!Finite(BandwidthIndirectDistanceSlope) || BandwidthIndirectDistanceSlope < 0 || BandwidthIndirectDistanceSlope > 0.50)
                throw new ArgumentException("BandwidthIndirectDistanceSlope must lie in [0, 0.50].");
            if (!Finite(BandwidthDirectDistanceSlope) || BandwidthDirectDistanceSlope < BandwidthIndirectDistanceSlope || BandwidthDirectDistanceSlope > 1.0)
                throw new ArgumentException("BandwidthDirectDistanceSlope must lie in [BandwidthIndirectDistanceSlope, 1.0].");
            if (!Finite(BandwidthDirectDistanceQuad) || BandwidthDirectDistanceQuad < 0 || BandwidthDirectDistanceQuad > 0.25)
                throw new ArgumentException("BandwidthDirectDistanceQuad must lie in [0, 0.25].");
            if (!Finite(IntegratedDirectiveDiscount) || !(IntegratedDirectiveDiscount > 0.20) || IntegratedDirectiveDiscount > 1.0)
                throw new ArgumentException("IntegratedDirectiveDiscount must lie in (0.20, 1.0].");

            if (!Finite(OverextensionEnforcementExponent) || OverextensionEnforcementExponent < 0.5 || OverextensionEnforcementExponent > 3.0)
                throw new ArgumentException("OverextensionEnforcementExponent must lie in [0.5, 3.0].");
            if (!Finite(OverextensionLoyaltyPenaltyScale) || OverextensionLoyaltyPenaltyScale < 0 || OverextensionLoyaltyPenaltyScale > 2.0)
                throw new ArgumentException("OverextensionLoyaltyPenaltyScale must lie in [0, 2.0].");
            if (!Finite(OverextensionDistanceSlope) || OverextensionDistanceSlope < 0 || OverextensionDistanceSlope > 0.50)
                throw new ArgumentException("OverextensionDistanceSlope must lie in [0, 0.50].");
            if (!Finite(NonIntegratedDirectiveResentment) || NonIntegratedDirectiveResentment < 0 || NonIntegratedDirectiveResentment > 0.35)
                throw new ArgumentException("NonIntegratedDirectiveResentment must lie in [0, 0.35].");

            if (!Finite(AnnexMinComplexity) || AnnexMinComplexity < 0.10 || AnnexMinComplexity > 0.95)
                throw new ArgumentException("AnnexMinComplexity must lie in [0.10, 0.95].");
            if (AnnexMinStewards < 1 || AnnexMinStewards > 50)
                throw new ArgumentException("AnnexMinStewards must lie in [1, 50].");
            if (!Finite(AnnexMaxEffectiveDistance) || AnnexMaxEffectiveDistance < 1.5 || AnnexMaxEffectiveDistance > 10.0)
                throw new ArgumentException("AnnexMaxEffectiveDistance must lie in [1.5, 10.0].");
            if (!Finite(AnnexMaxProjectedOverextension) || AnnexMaxProjectedOverextension < 0.80 || AnnexMaxProjectedOverextension > 1.80)
                throw new ArgumentException("AnnexMaxProjectedOverextension must lie in [0.80, 1.80].");
            if (!Finite(PeacefulAnnexMinLoyalty) || PeacefulAnnexMinLoyalty < 0.50 || PeacefulAnnexMinLoyalty > 0.98)
                throw new ArgumentException("PeacefulAnnexMinLoyalty must lie in [0.50, 0.98].");
            if (!Finite(IntegratedExtractionFrictionFactor) || !(IntegratedExtractionFrictionFactor > 0.10) || IntegratedExtractionFrictionFactor > 1.0)
                throw new ArgumentException("IntegratedExtractionFrictionFactor must lie in (0.10, 1.0].");
            if (!Finite(IntegratedTradeMarginReduction) || IntegratedTradeMarginReduction < 0 || IntegratedTradeMarginReduction > 0.85)
                throw new ArgumentException("IntegratedTradeMarginReduction must lie in [0, 0.85].");
            if (IntegratedTradeRangeBonus < 0 || IntegratedTradeRangeBonus > 8)
                throw new ArgumentException("IntegratedTradeRangeBonus must lie in [0, 8].");
            if (!Finite(IntegratedDefenseShare) || IntegratedDefenseShare < PatronDefenseShare || IntegratedDefenseShare > 1.0)
                throw new ArgumentException("IntegratedDefenseShare must lie in [PatronDefenseShare, 1.0].");
            if (!Finite(ForcedNucleationBreachThreshold) || ForcedNucleationBreachThreshold < VassalSubjugationBreachThreshold || ForcedNucleationBreachThreshold > 1.0)
                throw new ArgumentException("ForcedNucleationBreachThreshold must lie in [VassalSubjugationBreachThreshold, 1.0].");
            if (!Finite(NucleationMaxEffectiveDistance) || NucleationMaxEffectiveDistance < 1.5 || NucleationMaxEffectiveDistance > 8.0)
                throw new ArgumentException("NucleationMaxEffectiveDistance must lie in [1.5, 8.0].");
            if (!Finite(NucleationCaptiveShare) || NucleationCaptiveShare < 0.10 || NucleationCaptiveShare > 0.85)
                throw new ArgumentException("NucleationCaptiveShare must lie in [0.10, 0.85].");
            if (!Finite(NucleationCapitalFreeShare) || NucleationCapitalFreeShare < 0.30 || NucleationCapitalFreeShare > 1.0)
                throw new ArgumentException("NucleationCapitalFreeShare must lie in [0.30, 1.0].");
            if (!Finite(HarshSubjugationInitialLoyalty) || HarshSubjugationInitialLoyalty < 0.15 || HarshSubjugationInitialLoyalty > 0.60)
                throw new ArgumentException("HarshSubjugationInitialLoyalty must lie in [0.15, 0.60].");

            if (!Finite(MeanReignYears) || MeanReignYears < 8.0 || MeanReignYears > 60.0)
                throw new ArgumentException("MeanReignYears must lie in [8.0, 60.0].");
            if (!Finite(SuccessionShockBase) || SuccessionShockBase < 0 || SuccessionShockBase > 0.80)
                throw new ArgumentException("SuccessionShockBase must lie in [0, 0.80].");
            if (!Finite(LegitimacyDefeatShock) || LegitimacyDefeatShock < 0 || LegitimacyDefeatShock > 0.80)
                throw new ArgumentException("LegitimacyDefeatShock must lie in [0, 0.80].");
            if (!Finite(LegitimacyFamineShock) || LegitimacyFamineShock < 0 || LegitimacyFamineShock > 0.80)
                throw new ArgumentException("LegitimacyFamineShock must lie in [0, 0.80].");
            if (!Finite(PolityFractureLegitimacyThreshold) || !(PolityFractureLegitimacyThreshold > 0.05) || PolityFractureLegitimacyThreshold > 0.60)
                throw new ArgumentException("PolityFractureLegitimacyThreshold must lie in (0.05, 0.60].");
            if (!Finite(CoreDeintegrationLegitimacyThreshold) || !(CoreDeintegrationLegitimacyThreshold > 0) || !(CoreDeintegrationLegitimacyThreshold < PolityFractureLegitimacyThreshold))
                throw new ArgumentException("CoreDeintegrationLegitimacyThreshold must lie in (0, PolityFractureLegitimacyThreshold).");
            if (!Finite(MartialShockTradeFriction) || MartialShockTradeFriction < 0 || MartialShockTradeFriction > 0.50)
                throw new ArgumentException("MartialShockTradeFriction must lie in [0, 0.50].");

            if (UrbanFissionCohortCap < 40 || UrbanFissionCohortCap > 600)
                throw new ArgumentException("UrbanFissionCohortCap must lie in [40, 600].");
            if (FissionRiverRange < 0 || FissionRiverRange > 16)
                throw new ArgumentException("FissionRiverRange must lie in [0, 16].");
            if (FissionSailingRange < 0 || FissionSailingRange > 16)
                throw new ArgumentException("FissionSailingRange must lie in [0, 16].");
            if (ColonyReconRiverRange < 0 || ColonyReconRiverRange > 16)
                throw new ArgumentException("ColonyReconRiverRange must lie in [0, 16].");
            if (ColonyReconSailingRange < 0 || ColonyReconSailingRange > 16)
                throw new ArgumentException("ColonyReconSailingRange must lie in [0, 16].");
            if (ColonyMinFounderPopulation < 80 || ColonyMinFounderPopulation > 2000)
                throw new ArgumentException("ColonyMinFounderPopulation must lie in [80, 2000].");
            if (!Finite(ColonyCohortFraction) || ColonyCohortFraction < 0.05 || ColonyCohortFraction > 0.35)
                throw new ArgumentException("ColonyCohortFraction must lie in [0.05, 0.35].");
            if (ColonyMinCohort < 20 || ColonyMinCohort > 200)
                throw new ArgumentException("ColonyMinCohort must lie in [20, 200].");
            if (ColonyMaxCohort < ColonyMinCohort || ColonyMaxCohort > 500)
                throw new ArgumentException("ColonyMaxCohort must lie in [ColonyMinCohort, 500].");
            if (ColonyOverlandRange < 3 || ColonyOverlandRange > 14)
                throw new ArgumentException("ColonyOverlandRange must lie in [3, 14].");
            if (ColonyRiverRange < 0 || ColonyRiverRange > 20)
                throw new ArgumentException("ColonyRiverRange must lie in [0, 20].");
            if (ColonySailingRange < 0 || ColonySailingRange > 20)
                throw new ArgumentException("ColonySailingRange must lie in [0, 20].");
            if (ColonyCopperRange < 3 || ColonyCopperRange > 16)
                throw new ArgumentException("ColonyCopperRange must lie in [3, 16].");
            if (!Finite(ColonyCooldownYears) || ColonyCooldownYears < 0 || ColonyCooldownYears > 200.0)
                throw new ArgumentException("ColonyCooldownYears must lie in [0, 200.0].");
            if (!Finite(ColonyMaxProjectedOverextension) || ColonyMaxProjectedOverextension < 0.75 || ColonyMaxProjectedOverextension > 1.50)
                throw new ArgumentException("ColonyMaxProjectedOverextension must lie in [0.75, 1.50].");
            if (!Finite(ColonyStarterHousingMaterialPerCapita) || ColonyStarterHousingMaterialPerCapita < 0 || ColonyStarterHousingMaterialPerCapita > 1.0)
                throw new ArgumentException("ColonyStarterHousingMaterialPerCapita must lie in [0, 1.0].");
            if (!Finite(ColonyStarterWoodPerCapita) || ColonyStarterWoodPerCapita < 0 || ColonyStarterWoodPerCapita > 1.0)
                throw new ArgumentException("ColonyStarterWoodPerCapita must lie in [0, 1.0].");
        }
    }

    [Serializable]
    public sealed class SmelterSite
    {
        public int Camp, Tile;
        public double Capacity, LastUpdatedDays;
    }

    // Immutable, non-authoritative corridor index built once lazily per world from
    // WorldState.Rivers and WorldState.Tiles. Provides O(1) river-basin and coastal-sea
    // component queries plus bounded corridor traversals for ContactKnowledge.EndTurn.
    internal sealed class TradeCorridorIndex
    {
        private readonly Tile[] tiles;
        private readonly int riverCount;
        private readonly int[] riverBasinByTile;
        private readonly Dictionary<int, int[]> extraRiverBasinsByTile;
        private readonly Dictionary<int, int[]> riverEdgesByVertex;
        private readonly Dictionary<int, int[]> riverEdgesByTile;
        private readonly int[] primarySeaByTile;
        private readonly Dictionary<int, int[]> extraSeasByTile;

        private TradeCorridorIndex(WorldState world)
        {
            tiles = world?.Tiles;
            var rivers = world?.Rivers;
            riverCount = rivers?.Count ?? 0;
            int n = tiles?.Length ?? 0;

            riverBasinByTile = new int[n];
            primarySeaByTile = new int[n];
            for (int i = 0; i < n; i++)
            {
                riverBasinByTile[i] = -1;
                primarySeaByTile[i] = -1;
            }
            extraRiverBasinsByTile = new Dictionary<int, int[]>();
            riverEdgesByVertex = new Dictionary<int, int[]>();
            riverEdgesByTile = new Dictionary<int, int[]>();
            extraSeasByTile = new Dictionary<int, int[]>();

            if (n == 0) return;

            // 1. River basins via union-find over directed river vertices (O(Rivers)).
            if (rivers != null && rivers.Count > 0)
            {
                var parent = new Dictionary<int, int>(rivers.Count * 2);
                int Find(int v)
                {
                    if (!parent.TryGetValue(v, out int p)) { parent[v] = v; return v; }
                    while (p != parent[p])
                    {
                        parent[p] = parent[parent[p]];
                        p = parent[p];
                    }
                    parent[v] = p;
                    return p;
                }
                void Union(int a, int b)
                {
                    int ra = Find(a), rb = Find(b);
                    if (ra == rb) return;
                    if (ra < rb) parent[rb] = ra;
                    else parent[ra] = rb;
                }

                var vAdj = new Dictionary<int, List<int>>(rivers.Count * 2);
                var tAdj = new Dictionary<int, List<int>>();
                void AddEdge(Dictionary<int, List<int>> dict, int key, int edgeIndex)
                {
                    if (!dict.TryGetValue(key, out var list)) dict[key] = list = new List<int>(3);
                    list.Add(edgeIndex);
                }

                for (int i = 0; i < rivers.Count; i++)
                {
                    var e = rivers[i];
                    if (e == null || !(e.Flow > 0)) continue;
                    Union(e.FromVertex, e.ToVertex);
                    AddEdge(vAdj, e.FromVertex, i);
                    AddEdge(vAdj, e.ToVertex, i);
                    if (e.TileA >= 0 && e.TileA < n && tiles[e.TileA].Land) AddEdge(tAdj, e.TileA, i);
                    if (e.TileB >= 0 && e.TileB < n && tiles[e.TileB].Land) AddEdge(tAdj, e.TileB, i);
                }

                foreach (var pair in vAdj)
                {
                    pair.Value.Sort((a, b) => rivers[a].Id.CompareTo(rivers[b].Id));
                    riverEdgesByVertex[pair.Key] = pair.Value.ToArray();
                }
                foreach (var pair in tAdj)
                {
                    pair.Value.Sort((a, b) => rivers[a].Id.CompareTo(rivers[b].Id));
                    riverEdgesByTile[pair.Key] = pair.Value.ToArray();
                }

                var extraBasinLists = new Dictionary<int, List<int>>();
                void AttachBasin(int tile, int basin)
                {
                    if (tile < 0 || tile >= n || !tiles[tile].Land) return;
                    if (riverBasinByTile[tile] < 0)
                    {
                        riverBasinByTile[tile] = basin;
                        return;
                    }
                    if (riverBasinByTile[tile] == basin) return;
                    if (!extraBasinLists.TryGetValue(tile, out var list)) extraBasinLists[tile] = list = new List<int>(2);
                    if (!list.Contains(basin)) list.Add(basin);
                }

                for (int i = 0; i < rivers.Count; i++)
                {
                    var e = rivers[i];
                    if (e == null || !(e.Flow > 0)) continue;
                    int basin = Find(e.FromVertex);
                    AttachBasin(e.TileA, basin);
                    AttachBasin(e.TileB, basin);
                }
                foreach (var pair in extraBasinLists)
                {
                    pair.Value.Sort();
                    extraRiverBasinsByTile[pair.Key] = pair.Value.ToArray();
                }
            }

            // 2. Coastal sea components via flood-fill over Shallows + Ocean (skipping Lake).
            var map = world.Map;
            var seaComp = new int[n];
            for (int i = 0; i < n; i++) seaComp[i] = -1;
            var queue = new Queue<int>();
            int nextComp = 0;
            for (int t = 0; t < n; t++)
            {
                if (seaComp[t] >= 0 || !IsSea(tiles[t])) continue;
                int comp = nextComp++;
                seaComp[t] = comp;
                queue.Enqueue(t);
                while (queue.Count > 0)
                {
                    int u = queue.Dequeue();
                    foreach (int v in map.Neighbors(u))
                    {
                        if (seaComp[v] >= 0 || !IsSea(tiles[v])) continue;
                        seaComp[v] = comp;
                        queue.Enqueue(v);
                    }
                }
            }

            var extraSeaLists = new Dictionary<int, List<int>>();
            for (int t = 0; t < n; t++)
            {
                if (!tiles[t].Land) continue;
                foreach (int nb in map.Neighbors(t))
                {
                    if (tiles[nb].Environment != EnvironmentKind.Shallows) continue;
                    int comp = seaComp[nb];
                    if (comp < 0) continue;
                    if (primarySeaByTile[t] < 0)
                    {
                        primarySeaByTile[t] = comp;
                    }
                    else if (primarySeaByTile[t] != comp)
                    {
                        if (!extraSeaLists.TryGetValue(t, out var list)) extraSeaLists[t] = list = new List<int>(2);
                        if (!list.Contains(comp)) list.Add(comp);
                    }
                }
            }
            foreach (var pair in extraSeaLists)
            {
                pair.Value.Sort();
                extraSeasByTile[pair.Key] = pair.Value.ToArray();
            }
        }

        private static bool IsSea(Tile tile)
            => tile != null && (tile.Environment == EnvironmentKind.Shallows || tile.Environment == EnvironmentKind.Ocean);

        internal static TradeCorridorIndex For(WorldState world)
        {
            if (world == null) return null;
            var index = world.TradeCorridors;
            int count = world.Rivers?.Count ?? 0;
            if (index == null || !ReferenceEquals(index.tiles, world.Tiles) || index.riverCount != count)
            {
                var created = new TradeCorridorIndex(world);
                if (index == null) Interlocked.CompareExchange(ref world.TradeCorridors, created, null);
                else world.TradeCorridors = created;
                index = world.TradeCorridors;
            }
            return index;
        }

        internal bool HasRiver(int tile)
            => tile >= 0 && tile < riverBasinByTile.Length && riverBasinByTile[tile] >= 0;

        internal bool SameRiverBasin(int tileA, int tileB)
        {
            if (tileA < 0 || tileA >= riverBasinByTile.Length || tileB < 0 || tileB >= riverBasinByTile.Length)
                return false;
            int a0 = riverBasinByTile[tileA];
            int b0 = riverBasinByTile[tileB];
            if (a0 < 0 || b0 < 0) return false;
            if (a0 == b0) return true;
            extraRiverBasinsByTile.TryGetValue(tileA, out var ea);
            extraRiverBasinsByTile.TryGetValue(tileB, out var eb);
            if (ea == null && eb == null) return false;
            if (eb != null && Array.IndexOf(eb, a0) >= 0) return true;
            if (ea != null && Array.IndexOf(ea, b0) >= 0) return true;
            if (ea != null && eb != null)
                for (int i = 0; i < ea.Length; i++)
                    if (Array.IndexOf(eb, ea[i]) >= 0) return true;
            return false;
        }

        internal bool IsCoastalShallows(int tile)
            => tile >= 0 && tile < primarySeaByTile.Length && primarySeaByTile[tile] >= 0;

        internal bool SharesSeaComponent(int tileA, int tileB)
        {
            if (tileA < 0 || tileA >= primarySeaByTile.Length || tileB < 0 || tileB >= primarySeaByTile.Length)
                return false;
            int a0 = primarySeaByTile[tileA];
            int b0 = primarySeaByTile[tileB];
            if (a0 < 0 || b0 < 0) return false;
            if (a0 == b0) return true;
            extraSeasByTile.TryGetValue(tileA, out var ea);
            extraSeasByTile.TryGetValue(tileB, out var eb);
            if (ea == null && eb == null) return false;
            if (eb != null && Array.IndexOf(eb, a0) >= 0) return true;
            if (ea != null && Array.IndexOf(ea, b0) >= 0) return true;
            if (ea != null && eb != null)
                for (int i = 0; i < ea.Length; i++)
                    if (Array.IndexOf(eb, ea[i]) >= 0) return true;
            return false;
        }

        // Bounded river-edge walk from `startTile` up to `maxSteps` connected edges and
        // strictly capped at `maxEdgesVisited` edges (default 40), collecting adjacent land tiles.
        internal void CollectRiverCorridorTiles(WorldState w, int startTile, int maxSteps, int maxEdgesVisited, HashSet<int> outLandTiles)
        {
            if (w?.Rivers == null || outLandTiles == null || maxSteps <= 0 || maxEdgesVisited <= 0) return;
            if (!riverEdgesByTile.TryGetValue(startTile, out var startEdges) || startEdges.Length == 0) return;

            var visitedEdges = new HashSet<int>();
            var queue = new Queue<(int EdgeIdx, int Step)>();
            for (int i = 0; i < startEdges.Length && visitedEdges.Count < maxEdgesVisited; i++)
            {
                int idx = startEdges[i];
                if (visitedEdges.Add(idx)) queue.Enqueue((idx, 1));
            }

            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                var edge = w.Rivers[cur.EdgeIdx];
                if (edge.TileA >= 0 && edge.TileA < tiles.Length && tiles[edge.TileA].Land && edge.TileA != startTile)
                    outLandTiles.Add(edge.TileA);
                if (edge.TileB >= 0 && edge.TileB < tiles.Length && tiles[edge.TileB].Land && edge.TileB != startTile)
                    outLandTiles.Add(edge.TileB);

                if (cur.Step >= maxSteps || visitedEdges.Count >= maxEdgesVisited) continue;
                int nextStep = cur.Step + 1;
                if (riverEdgesByVertex.TryGetValue(edge.FromVertex, out var fromAdj))
                    for (int i = 0; i < fromAdj.Length && visitedEdges.Count < maxEdgesVisited; i++)
                        if (visitedEdges.Add(fromAdj[i])) queue.Enqueue((fromAdj[i], nextStep));
                if (riverEdgesByVertex.TryGetValue(edge.ToVertex, out var toAdj))
                    for (int i = 0; i < toAdj.Length && visitedEdges.Count < maxEdgesVisited; i++)
                        if (visitedEdges.Add(toAdj[i])) queue.Enqueue((toAdj[i], nextStep));
            }
        }

        // Bounded coastal Sailing BFS over Shallows/Ocean within `maxHexRange`, hard-capped at
        // `maxWaterVisit` (default 96) water tiles visited, collecting adjacent land tiles.
        internal void CollectSailingCorridorTiles(WorldState w, int startTile, int maxHexRange, int maxWaterVisit, HashSet<int> outLandTiles)
        {
            if (w == null || outLandTiles == null || maxHexRange <= 0 || maxWaterVisit <= 0 || !IsCoastalShallows(startTile))
                return;
            var map = w.Map;
            var visitedWater = new HashSet<int>();
            var queue = new Queue<int>();

            foreach (int nb in map.Neighbors(startTile))
            {
                if (visitedWater.Count >= maxWaterVisit) break;
                if (tiles[nb].Environment == EnvironmentKind.Shallows && map.Distance(startTile, nb) <= maxHexRange && visitedWater.Add(nb))
                    queue.Enqueue(nb);
            }

            while (queue.Count > 0)
            {
                int u = queue.Dequeue();
                foreach (int nb in map.Neighbors(u))
                {
                    if (tiles[nb].Land)
                    {
                        if (nb != startTile) outLandTiles.Add(nb);
                    }
                    else if (IsSea(tiles[nb]) && visitedWater.Count < maxWaterVisit
                        && map.Distance(startTile, nb) <= maxHexRange && visitedWater.Add(nb))
                    {
                        queue.Enqueue(nb);
                    }
                }
            }
        }
    }

    public static class CopperEconomy
    {
        public const string MasteryKey = "CopperMastery";
        internal const int MaxRiverEdgesVisited = 40;
        internal const int MaxCoastalVisit = 96;
        private const double Epsilon = 1e-12;

        // ---- Master Opt-In Gates ----
        public static bool Enabled(SimulationConfig cfg) => cfg?.Chalcolithic != null && cfg.Chalcolithic.Enabled;
        public static bool Enabled(WorldState w) => w != null && Enabled(w.Config);
        public static bool Enabled(WorldState w, Camp c) => Enabled(w) && c != null && c.People != null && c.People.HasTech(NeolithicTech.CopperWorking);
        public static bool PlayerZeroTradeEnabled(SimulationConfig cfg) => Enabled(cfg) && cfg.Chalcolithic.PlayerZeroTradeEnabled;
        public static bool Infrastructure(CraftGood good) => good == CraftGood.SmelterConstruction;
        private static bool IsCopperWeaponsGood(CraftGood good)
            => (int)good > (int)CraftGood.CopperTools && good.ToString() == "CopperWeapons";

        public static bool IsCopperRecipe(CraftGood good)
            => good == CraftGood.SmelterConstruction || good == CraftGood.CopperSmelting || good == CraftGood.CopperTools
               || IsCopperWeaponsGood(good);

        // ---- Mastery & Durability ----
        public static double Mastery(WorldState w, Society s)
        {
            if (!Enabled(w) || s == null || s.CraftExperience == null || !s.HasTech(NeolithicTech.CopperWorking)) return 0;
            s.CraftExperience.TryGetValue(MasteryKey, out double exp);
            return Numbers.Clamp(exp / w.Config.Chalcolithic.MasteryThreshold, 0, 1);
        }

        public static double Mastery(WorldState w, Camp c) => c == null ? 0 : Mastery(w, c.People);

        public static double OutputsPerCopperTool(WorldState w, Camp c)
        {
            if (!Enabled(w)) return 0;
            var ch = w.Config.Chalcolithic;
            double m = c != null && c.People != null && c.People.HasTech(NeolithicTech.CopperWorking) ? Mastery(w, c.People) : 0;
            return ch.OutputsPerCopperToolBase * (1.0 + ch.ArsenicalHardeningBonus * m);
        }

        // ---- Targeted Productivity Classification & Coverage ----
        public static bool IsBuilderConstructionWork(CraftGood good)
            => ToolCoverageBudget.IsHousingWork(good) || NeolithicProduction.IsInfrastructureGood(good);

        public static bool IsCopperCraftWork(CraftGood good)
            => good == CraftGood.Cloth || good == CraftGood.AnimalFabric
               || good == CraftGood.Pots || good == CraftGood.KilnPots
               || good == CraftGood.FishingTools || good == CraftGood.FarmTools || good == CraftGood.HerdingTools;

        public static double CopperGradeMultiplier(SimulationConfig cfg, CraftGood good)
        {
            if (!Enabled(cfg)) return 1.0;
            var ch = cfg.Chalcolithic;
            if (IsBuilderConstructionWork(good)) return ch.CopperBuilderMultiplier;
            if (IsCopperCraftWork(good)) return ch.CopperCraftMultiplier;
            return 1.0;
        }

        public static double ToolSpeedMultiplier(WorldState w, Camp c, CraftGood good)
        {
            if (!Enabled(w) || c?.Inventory == null || !(c.Inventory.CopperTools > Epsilon)) return 1.0;
            double gradeMult = CopperGradeMultiplier(w.Config, good);
            if (!(gradeMult > 1.0)) return 1.0;
            double copperOut = Math.Max(0, c.Inventory.CopperTools) * OutputsPerCopperTool(w, c);
            double needOut = Math.Max(1.0, Math.Max(0, c.Population) * 0.15);
            double cov = Numbers.Clamp(copperOut / needOut, 0, 1);
            return 1.0 + (gradeMult - 1.0) * cov;
        }

        public static double UtilityCoverage(WorldState w, Camp c, double relevantWorkers)
        {
            if (!Enabled(w) || c?.Inventory == null) return 0;
            double tools = Math.Max(0, c.Inventory.CopperTools);
            if (!(tools > 0)) return 0;
            double denom = Math.Max(1.0, relevantWorkers) * w.Config.Chalcolithic.CopperToolsPerUtilityWorker;
            return denom > 0 ? Numbers.Clamp(tools / denom, 0, 1) : 0;
        }

        public static double WoodcuttingCoverage(WorldState w, Camp c, double residentPopulation = -1)
        {
            if (!Enabled(w) || c == null) return 0;
            double pop = residentPopulation < 0 ? c.Population : residentPopulation;
            double workers = Math.Max(1.0, Math.Max(CultivationEconomy.Workers(c, WorkforceRoles.Woodcutter), Math.Max(0, pop) * 0.10));
            return UtilityCoverage(w, c, workers);
        }

        public static double WoodcuttingMultiplier(WorldState w, Camp c, double residentPopulation = -1)
        {
            if (!Enabled(w) || c == null) return 1.0;
            double cov = WoodcuttingCoverage(w, c, residentPopulation);
            return cov > 0 ? 1.0 + (w.Config.Chalcolithic.CopperWoodcuttingMultiplier - 1.0) * cov : 1.0;
        }

        public static double ToolmakingCoverage(WorldState w, Camp c, double residentPopulation = -1)
        {
            if (!Enabled(w) || c == null) return 0;
            double pop = residentPopulation < 0 ? c.Population : residentPopulation;
            double workers = Math.Max(1.0, Math.Max(CultivationEconomy.Workers(c, WorkforceRoles.Toolmaker), Math.Max(0, pop) * 0.10));
            return UtilityCoverage(w, c, workers);
        }

        public static double ToolmakingMultiplier(WorldState w, Camp c, double residentPopulation = -1)
        {
            if (!Enabled(w) || c == null) return 1.0;
            double cov = ToolmakingCoverage(w, c, residentPopulation);
            return cov > 0 ? 1.0 + (w.Config.Chalcolithic.CopperToolmakingMultiplier - 1.0) * cov : 1.0;
        }

        public static double FishingCoverage(WorldState w, Camp c, double residents = -1)
        {
            if (!Enabled(w) || c == null) return 0;
            double pop = residents < 0 ? c.Population : residents;
            double fishers = Math.Max(1.0, Math.Max(CultivationEconomy.Workers(c, WorkforceRoles.Fisher), Math.Max(0, pop) * 0.15));
            return UtilityCoverage(w, c, fishers);
        }

        public static double FishingHookMultiplier(WorldState w, Camp c, double residents = -1)
        {
            if (!Enabled(w) || c == null) return 1.0;
            double cov = FishingCoverage(w, c, residents);
            return cov > 0 ? 1.0 + (w.Config.Chalcolithic.CopperFishingMultiplier - 1.0) * cov : 1.0;
        }

        public static double ClearingCoverage(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null) return 0;
            double farmers = Math.Max(1.0, Math.Max(CultivationEconomy.Workers(c, WorkforceRoles.Farmer), Math.Max(0, c.Population) * 0.15));
            return UtilityCoverage(w, c, farmers);
        }

        // ---- Conserved Wear & High-Recovery Recasting ----
        public static double ApplyToolWear(WorldState w, Camp c, double wornTools)
            => ApplyToolWear(w, c, wornTools, out _);

        public static double ApplyToolWear(WorldState w, Camp c, double wornTools, out double actualWorn)
        {
            actualWorn = 0;
            if (!Enabled(w) || c?.Inventory == null || !(wornTools > 0)) return 0;
            var ch = w.Config.Chalcolithic;
            actualWorn = Math.Min(Math.Max(0, c.Inventory.CopperTools), wornTools);
            if (!(actualWorn > 0)) return 0;
            c.Inventory.CopperTools = Math.Max(0, c.Inventory.CopperTools - actualWorn);
            double recovered = actualWorn * ch.RecastRecoveryFraction * ch.IngotsPerCopperTool;
            c.Inventory.CopperIngots += recovered;
            return recovered;
        }

        public static double ApplyWeaponWear(WorldState w, Camp c, double wornWeapons)
            => ApplyWeaponWear(w, c, wornWeapons, out _);

        public static double ApplyWeaponWear(WorldState w, Camp c, double wornWeapons, out double actualWorn)
        {
            actualWorn = 0;
            if (!WarfareEconomy.Enabled(w) || c?.Inventory == null || !(wornWeapons > 0)) return 0;
            var ch = w.Config.Chalcolithic;
            actualWorn = Math.Min(Math.Max(0, c.Inventory.CopperWeapons), wornWeapons);
            if (!(actualWorn > 0)) return 0;
            c.Inventory.CopperWeapons = Math.Max(0, c.Inventory.CopperWeapons - actualWorn);
            double recovered = actualWorn * ch.RecastRecoveryFraction * ch.IngotsPerCopperWeapon;
            c.Inventory.CopperIngots += recovered;
            return recovered;
        }

        // ---- Fixed Smelter Capital ----
        public static double SmelterCapacity(WorldState w, Camp c, double days)
        {
            if (!Enabled(w) || c == null || w.Smelters == null || !w.Smelters.TryGetValue(c.Tile, out var s) || s == null || s.Camp < 0 || s.Camp != c.Id)
                return 0;
            double k = Math.Log(2) / w.Config.Chalcolithic.SmelterHalfLifeYears;
            double elapsedYears = Math.Max(0, days - s.LastUpdatedDays) / w.Config.DaysPerYear;
            return s.Capacity * Math.Exp(-k * elapsedYears);
        }

        public static double SmelterService(WorldState w, Camp c, double years)
        {
            if (!Enabled(w, c) || !(years > 0)) return 0;
            double k = Math.Log(2) / w.Config.Chalcolithic.SmelterHalfLifeYears;
            return SmelterCapacity(w, c, w.Days) * (1.0 - Math.Exp(-k * years)) / k;
        }

        public static double TargetCopperTools(WorldState w, Camp c, double years, double residents = -1)
        {
            if (!Enabled(w) || c == null) return 0;
            double pop = Math.Max(0, residents < 0 ? c.Population : residents);
            if (!(pop > 0)) return 0;
            var ch = w.Config.Chalcolithic;
            return Numbers.Clamp(pop * ch.CopperToolTargetPerResident, 2.0, ch.MaxTargetCopperTools);
        }

        internal static bool HasActiveContact(Camp c)
        {
            var contacts = c?.People?.Memory?.Contacts;
            if (contacts == null || contacts.Count == 0) return false;
            for (int i = 0; i < contacts.Count; i++)
            {
                var k = contacts[i];
                if (k != null && !k.Moved && k.Tile >= 0) return true;
            }
            return false;
        }

        internal static double SmelterBuildDemand(WorldState w, Camp c, double years, KnownMaterialSource[] sources = null, double extraCopper = 0, double extraWood = 0)
        {
            if (!Enabled(w, c) || !c.IsVillage || !(years > 0) || c.CraftingPriorities.Tools <= 0) return 0;
            if (w.Smelters != null && w.Smelters.TryGetValue(c.Tile, out var other) && other != null && other.Camp >= 0 && other.Camp != c.Id)
                return 0;

            var ch = w.Config.Chalcolithic;
            var local = sources ?? MaterialEconomy.KnownSources(w, c, w.Days);
            double availCopper = Math.Max(0, c.Inventory.CopperOre) + Math.Max(0, extraCopper);
            double availWood = Math.Max(0, c.Inventory.Wood) + Math.Max(0, extraWood);
            for (int i = 0; i < local.Length; i++)
            {
                var src = local[i];
                if (src.Material == MaterialId.Copper) availCopper += Math.Max(0, src.Available);
                else if (src.Material == MaterialId.Wood && c.WoodPriority > 0) availWood += Math.Max(0, src.Available);
            }
            if (!(availCopper > Epsilon) || !(availWood > ch.WoodFuelPerIngot)) return 0;

            double refYears = Math.Max(1.0, w.Config.Neolithic.ReferenceTurnYears);
            double domesticIngots = TargetCopperTools(w, c, years, c.Population) * ch.IngotsPerCopperTool;
            double maxFromResources = Math.Min(availCopper / ch.OrePerIngot, availWood / ch.WoodFuelPerIngot) / refYears;
            double domesticAnnualIngots = Math.Min(domesticIngots / refYears, maxFromResources);

            double exportAnnualIngots = 0;
            if (HasActiveContact(c) && ch.ExportIngotCapPerTurn > 0)
            {
                double recurringDomesticIngots = domesticAnnualIngots * refYears * (1.0 - ch.RecastRecoveryFraction);
                double safeWoodIngots = Math.Max(0, availWood * ch.WoodFuelSafetyReserveFraction - recurringDomesticIngots * ch.WoodFuelPerIngot) / ch.WoodFuelPerIngot;
                double oreIngots = Math.Max(0, availCopper - recurringDomesticIngots * ch.OrePerIngot) / ch.OrePerIngot;
                exportAnnualIngots = Math.Min(ch.ExportIngotCapPerTurn, Math.Min(safeWoodIngots, oreIngots)) / refYears;
            }

            double targetCapacity = Math.Min(maxFromResources, domesticAnnualIngots + exportAnnualIngots);
            double endDays = w.Days + years * w.Config.DaysPerYear;
            return Math.Max(0, targetCapacity - SmelterCapacity(w, c, endDays));
        }

        internal static void CommitSmelter(WorldState w, Camp c, double amount, double endDays)
        {
            if (!(amount > 0) || !Enabled(w, c)) return;
            w.Smelters ??= new Dictionary<int, SmelterSite>();
            double retained = SmelterCapacity(w, c, endDays);
            if (w.Smelters.TryGetValue(c.Tile, out var s) && s != null && s.Camp >= 0 && s.Camp != c.Id)
                throw new InvalidOperationException("Foreign smelter construction.");
            w.Smelters[c.Tile] = new SmelterSite { Camp = c.Id, Tile = c.Tile, Capacity = retained + amount, LastUpdatedDays = endDays };
        }

        internal static void ReleaseAbandoned(WorldState w, Camp c)
        {
            if (w?.Smelters == null || c == null) return;
            if (w.Smelters.TryGetValue(c.Tile, out var site) && site != null && site.Camp == c.Id)
                site.Camp = -1;
        }

        // ---- Trade Valuation & Corridor Helpers ----
        internal static double ReferenceIngotLaborYears(SimulationConfig cfg)
        {
            if (!Enabled(cfg)) return 0;
            var ch = cfg.Chalcolithic;
            return ch.OrePerIngot / 4.0 + ch.WoodFuelPerIngot / 4.0 + 1.0 / (ch.SmeltingOutputPerBaseDays * 4.0);
        }

        internal static long EffectiveTradeRange(WorldState w, Camp c, int partnerTile, Camp partner, out bool riverCorridor, out bool sailingCorridor)
        {
            var cfg = w.Config;
            long baseRange = (long)cfg.TradeRange + CivicGovernance.ExtraTradeRange(w, c);
            riverCorridor = false;
            sailingCorridor = false;
            if (!Enabled(cfg)) return baseRange;

            var ch = cfg.Chalcolithic;
            var corridors = TradeCorridorIndex.For(w);
            riverCorridor = corridors.SameRiverBasin(c.Tile, partnerTile);
            bool sailingCapable = FishingEconomy.SailingEnabled(w, c) || (partner != null && FishingEconomy.SailingEnabled(w, partner));
            sailingCorridor = sailingCapable && corridors.SharesSeaComponent(c.Tile, partnerTile);
            long riverRange = riverCorridor ? baseRange + ch.RiverTradeRangeBonus : baseRange;
            long seaRange = sailingCorridor ? baseRange + ch.SailingTradeRangeBonus : baseRange;
            return Math.Max(riverRange, seaRange);
        }

        internal static double TransportCostMultiplier(SimulationConfig cfg, bool riverCorridor, bool sailingCorridor)
        {
            if (!Enabled(cfg)) return 1.0;
            var ch = cfg.Chalcolithic;
            double mult = 1.0;
            if (riverCorridor) mult = Math.Min(mult, ch.RiverTransportCostMultiplier);
            if (sailingCorridor) mult = Math.Min(mult, ch.SailingTransportCostMultiplier);
            return mult;
        }

        // ---- Discovery, Mastery & Diffusion ----
        internal static void RecordCraft(WorldState w, Camp c, CraftRecipe recipe, string role, double work)
        {
            if (!Enabled(w) || c?.People == null || recipe == null || !(work > 0)) return;
            var s = c.People;
            if (s.Progression.Era != Era.Neolithic) return;
            s.CraftExperience ??= new Dictionary<string, double>();
            var ch = w.Config.Chalcolithic;
            if (!s.HasTech(NeolithicTech.CopperWorking))
            {
                if (!s.HasTech(NeolithicTech.KilnFiring)) return;
                bool qualifies = (recipe.Good == CraftGood.KilnPots && role == WorkforceRoles.Potter)
                    || ((recipe.Good == CraftGood.Tools || recipe.Good == CraftGood.HandTools) && role == WorkforceRoles.Toolmaker);
                if (!qualifies || !(ch.DiscoveryCraftWeight > 0)) return;
                s.CraftExperience.TryGetValue(NeolithicTech.CopperWorking, out double prior);
                s.CraftExperience[NeolithicTech.CopperWorking] = prior + work * ch.DiscoveryCraftWeight;
            }
            else if (recipe.Good == CraftGood.CopperSmelting || recipe.Good == CraftGood.CopperTools || IsCopperWeaponsGood(recipe.Good))
            {
                s.CraftExperience.TryGetValue(MasteryKey, out double prior);
                s.CraftExperience[MasteryKey] = prior + work;
            }
        }

        internal static void RecordProspecting(WorldState w, Society society, Hunter hunter, TurnRecord record)
        {
            if (!Enabled(w) || society == null || hunter == null || record == null) return;
            if (society.Progression.Era != Era.Neolithic || !society.HasTech(NeolithicTech.KilnFiring) || society.HasTech(NeolithicTech.CopperWorking))
                return;
            var ch = w.Config.Chalcolithic;
            if (!(ch.DiscoveryProspectWeight > 0) || !(ch.DiscoveryProspectCapPerTurn > 0)) return;
            double horizonDays = record.Duration > 0 ? record.Duration : w.Config.TurnDays;
            double credit = Math.Min(ch.DiscoveryProspectCapPerTurn,
                Math.Max(0, hunter.Population) * (horizonDays / w.Config.BaseDays) * ch.DiscoveryProspectWeight);
            if (!(credit > 0)) return;
            society.CraftExperience ??= new Dictionary<string, double>();
            society.CraftExperience.TryGetValue(NeolithicTech.CopperWorking, out double prior);
            society.CraftExperience[NeolithicTech.CopperWorking] = prior + credit;
        }

        private static bool IsCopperTradeGood(TradeGood good)
        {
            if ((int)good <= (int)TradeGood.Wood) return false;
            string name = good.ToString();
            return name == "CopperOre" || name == "CopperIngots" || name == "CopperTools" || name == "CopperWeapons";
        }

        internal static void RecordTradeDiffusion(WorldState w, Society receiver, Society partner, TradeRecord tradeRecord, double civicVolume)
        {
            if (!Enabled(w) || receiver == null || partner == null || tradeRecord == null) return;
            if (receiver.Progression.Era != Era.Neolithic || receiver.HasTech(NeolithicTech.CopperWorking) || !partner.HasTech(NeolithicTech.CopperWorking))
                return;
            var ch = w.Config.Chalcolithic;
            bool isCopper = IsCopperTradeGood(tradeRecord.Want) || IsCopperTradeGood(tradeRecord.Give);
            double delivered = Math.Max(Math.Max(0, tradeRecord.Delivered), Math.Max(0, tradeRecord.GiveDelivered));
            double credit = isCopper
                ? ch.CopperTradeDiffusionBase * delivered
                : Math.Min(60.0, ch.GeneralTradeDiffusionPerVolume * Math.Max(0, civicVolume));
            if (!(credit > 0)) return;
            if (receiver.HasTech(NeolithicTech.KilnFiring))
                credit *= ch.KilnFiringDiffusionMultiplier;
            receiver.CraftExperience ??= new Dictionary<string, double>();
            receiver.CraftExperience.TryGetValue(NeolithicTech.CopperWorking, out double prior);
            receiver.CraftExperience[NeolithicTech.CopperWorking] = prior + credit;
        }

        internal static void Close(WorldState w, TurnRecord record, double horizonYears)
        {
            if (!Enabled(w)) return;
            var ch = w.Config.Chalcolithic;
            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            var activeCampsBySociety = new Dictionary<int, List<Camp>>();
            for (int i = 0; i < w.Camps.Count; i++)
            {
                var c = w.Camps[i];
                if (c == null) continue;
                campsById[c.Id] = c;
                if (c.Population > 0)
                {
                    if (!activeCampsBySociety.TryGetValue(c.SocietyId, out var list))
                        activeCampsBySociety[c.SocietyId] = list = new List<Camp>(2);
                    list.Add(c);
                }
            }

            if (w.Smelters != null)
            {
                foreach (var pair in w.Smelters)
                {
                    var site = pair.Value;
                    if (site != null && site.Camp >= 0 && (!campsById.TryGetValue(site.Camp, out var owner) || owner.Population <= 0 || owner.Tile != site.Tile))
                        site.Camp = -1;
                }
            }

            var societiesById = new Dictionary<int, Society>(w.Societies.Count);
            for (int i = 0; i < w.Societies.Count; i++)
            {
                var s = w.Societies[i];
                if (s != null) societiesById[s.Id] = s;
            }

            var map = w.Map;
            foreach (var s in w.Societies.OrderBy(soc => soc.Id))
            {
                if (s == null || s.Progression.Era != Era.Neolithic || s.HasTech(NeolithicTech.CopperWorking))
                    continue;

                if (horizonYears > 0 && ch.ContactDiffusionPerYear > 0 && ch.ContactDiffusionMaxPartners > 0
                    && s.Memory?.Contacts != null && s.Memory.Contacts.Count > 0
                    && activeCampsBySociety.TryGetValue(s.Id, out var myCamps) && myCamps.Count > 0)
                {
                    int partnerCount = 0;
                    var seenPartnerCamps = new HashSet<int>();
                    for (int ci = 0; ci < s.Memory.Contacts.Count && partnerCount < ch.ContactDiffusionMaxPartners; ci++)
                    {
                        var contact = s.Memory.Contacts[ci];
                        if (contact == null || contact.Moved || contact.Tile < 0) continue;
                        if (!seenPartnerCamps.Add(contact.Camp)) continue;
                        if (!campsById.TryGetValue(contact.Camp, out var otherCamp) || otherCamp.Population <= 0 || otherCamp.SocietyId == s.Id)
                            continue;
                        if (!societiesById.TryGetValue(otherCamp.SocietyId, out var otherSoc) || !otherSoc.HasTech(NeolithicTech.CopperWorking))
                            continue;

                        bool inRange = false;
                        for (int mi = 0; mi < myCamps.Count; mi++)
                        {
                            if (map.Distance(myCamps[mi].Tile, contact.Tile) <= ch.ContactDiffusionRange)
                            {
                                inRange = true;
                                break;
                            }
                        }
                        if (inRange) partnerCount++;
                    }

                    if (partnerCount > 0)
                    {
                        double mult = s.HasTech(NeolithicTech.KilnFiring) ? ch.KilnFiringDiffusionMultiplier : 1.0;
                        double credit = partnerCount * ch.ContactDiffusionPerYear * horizonYears * mult;
                        s.CraftExperience ??= new Dictionary<string, double>();
                        s.CraftExperience.TryGetValue(NeolithicTech.CopperWorking, out double prior);
                        s.CraftExperience[NeolithicTech.CopperWorking] = prior + credit;
                    }
                }

                if (s.CraftExperience != null
                    && s.CraftExperience.TryGetValue(NeolithicTech.CopperWorking, out double exp)
                    && exp >= ch.DiscoveryThreshold)
                {
                    s.NeolithicTechnologies ??= new List<string>();
                    if (!s.NeolithicTechnologies.Contains(NeolithicTech.CopperWorking))
                        s.NeolithicTechnologies.Add(NeolithicTech.CopperWorking);
                    record?.Log("Society " + s.Id + " discovered CopperWorking.");
                }
            }
        }

        internal static void Validate(WorldState w)
        {
            if (w?.Smelters == null) return;
            int tileCount = w.Tiles != null ? w.Tiles.Length : w.Config.Width * w.Config.Height;
            foreach (var pair in w.Smelters)
            {
                var s = pair.Value;
                if (s == null || pair.Key != s.Tile || s.Tile < 0 || s.Tile >= tileCount || s.Camp < -1
                    || double.IsNaN(s.Capacity) || double.IsInfinity(s.Capacity) || s.Capacity < 0
                    || double.IsNaN(s.LastUpdatedDays) || double.IsInfinity(s.LastUpdatedDays) || s.LastUpdatedDays < 0 || s.LastUpdatedDays > w.Days + 1e-6)
                    throw new ArgumentException("Invalid smelter site.");
            }
        }
    }
}
