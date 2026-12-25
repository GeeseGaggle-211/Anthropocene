using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Anthropocene.Simulation
{
    public enum MartialFocus { Auto = 0, Conciliatory = 1, Martial = 2 }
    public enum SecurityPosture { Normal = 0, Alert = 1, MartialAusterity = 2 }

    [Serializable]
    public sealed class FortificationSite
    {
        public int Camp, Tile;
        public int Tier; // 0 = none, 1 = Ditch & Palisade, 2 = Mudbrick / Stone Ramparts
        public double Capital, LastUpdatedDays;
    }

    [Serializable]
    public sealed class CaptiveOrigin
    {
        public int OriginCamp, Count;
        public CaptiveOrigin Copy() => new CaptiveOrigin { OriginCamp = OriginCamp, Count = Count };
    }

    // Transient per-turn fortification planning target attached to ProductionOrder.
    public sealed class FortificationOrder
    {
        public int TargetTier; // 0 = none, 1 = Ditch & Palisade, 2 = Ramparts
        public double MaintenanceTarget;
        public double BuildTarget;
        public bool UpgradeToTier2;
    }

    // Transient per-turn locked raid order frozen in TurnPlanning.Prepare.
    public sealed class RaidPlan
    {
        public int AttackerCamp;
        public int TargetCamp;
        public int PlannedTargetTile;
        public int MobilizedMilitia;
        public double EffectiveDistance;
        public bool RiverCorridor;
        public bool SailingCorridor;
    }

    // Transient deferred capture committed in CommitPostDemography after ReconcilePhysicalEvents.
    public sealed class PendingCapture
    {
        public int AttackerCamp;
        public int DefenderCamp;
        public int DesiredCaptures;
        public double ForceRatio;
        public RaidReport Report;
    }

    [Serializable]
    public sealed class RaidReport
    {
        public int Turn;
        public int Attacker, Defender;
        public int AttackerTile, TargetTile;
        public string Status; // "Aborted", "Evaded", "Repulsed", "Raided", "Sacked"
        public double EffectiveDistance;
        public bool RiverCorridor, SailingCorridor;
        public int AttackerRetinue, AttackerMilitia;
        public int DefenderRetinue, DefenderMilitia;
        public int DefenderFortificationTier;
        public double DefenderFortificationCoverage;
        public double OffensivePower, DefensivePower, ForceRatio, BreachIntensity;
        public int AnimalsTaken, AnimalsSlaughteredForFood;
        public int CaptivesTaken;
        public double CopperOreLooted, CopperIngotsLooted, CopperToolsLooted, CopperWeaponsLooted;
        public double ClothLooted, AnimalFabricLooted, PotsLooted, FoodLooted;
        public double FoodBurned, PotsDestroyed, FixedHousingDestroyed, LightHousingDestroyed, FortificationDestroyed;
        public double KilnDestroyed, SmelterDestroyed, CultivationDisrupted;
        public double AttackerMortalityRate, DefenderMortalityRate;
        public double AttackerWeaponsWorn, AttackerIngotsRecovered;
        public double DefenderWeaponsWorn, DefenderIngotsRecovered;
    }

    // Chalcolithic Slice B engine: baseline & copper warfare, three-pillar settlement military,
    // fixed fortification capital, analytical duration-safe raiding, conserved captives,
    // dated qualitative military intelligence bands, and Martial Ethos (M in [-1, +1]).
    // See Docs/ChalcolithicSliceBContract.md.
    public static class WarfareEconomy
    {
        public const int RaidVarianceStream = 610;
        public const int RaidHerdLootStream = 611;
        public const int RaidCaptureStream = 612;
        public const int MaxCaptiveOrigins = 8;
        private const double Epsilon = 1e-12;
        private const double SitePruneThreshold = 1e-6;

        // ---- Feature Gates ----
        public static bool Enabled(SimulationConfig cfg)
            => cfg?.Chalcolithic != null && cfg.Chalcolithic.Enabled && cfg.Chalcolithic.WarfareEnabled;

        public static bool Enabled(WorldState w) => w != null && Enabled(w.Config);

        public static bool FortificationTier1Unlocked(WorldState w, Camp c)
            => Enabled(w) && c != null && c.Population > 0
               && c.People != null && c.People.Progression != null && c.People.Progression.Era == Era.Neolithic;

        public static bool FortificationTier2Unlocked(WorldState w, Camp c)
        {
            if (!FortificationTier1Unlocked(w, c) || !c.People.HasTech(NeolithicTech.Construction))
                return false;
            var ch = w.Config.Chalcolithic;
            if (CivicGovernance.Enabled(w.Config))
                return ClampFinite(c.CivicComplexity, 0, 1) >= ch.FortificationTier2MinComplexity;
            return c.IsVillage && c.Population >= ch.FortificationTier2NonCivicMinPop;
        }

        public static double MaxRetinueFractionFor(SimulationConfig cfg, SecurityPosture posture)
        {
            if (!Enabled(cfg)) return 0;
            var ch = cfg.Chalcolithic;
            return posture == SecurityPosture.MartialAusterity ? ch.AusterityMaxRetinueFraction : ch.MaxRetinueFraction;
        }

        // ---- Fixed Fortification Capital (WorldState.Fortifications) ----
        public static double RequiredFortificationCapital(SimulationConfig cfg, int tier, double population)
        {
            if (!Enabled(cfg) || tier <= 0) return 0;
            var ch = cfg.Chalcolithic;
            double perSqrt = tier >= 2 ? ch.FortificationTier2PerSqrtPop : ch.FortificationTier1PerSqrtPop;
            return perSqrt * Math.Sqrt(Math.Max(1.0, NonNegativeFinite(population)));
        }

        public static double FortificationDecayRate(SimulationConfig cfg, int tier)
        {
            if (!Enabled(cfg) || tier <= 0) return 0;
            var ch = cfg.Chalcolithic;
            return tier >= 2 ? ch.FortificationTier2DecayPerYear : ch.FortificationTier1DecayPerYear;
        }

        public static FortificationSite OwnedSite(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || w.Fortifications == null) return null;
            if (!w.Fortifications.TryGetValue(c.Tile, out var site) || site == null) return null;
            return site.Camp == c.Id && site.Tier > 0 ? site : null;
        }

        public static double FortificationCapital(WorldState w, Camp c, double days)
            => FortificationCapital(w, c, days, out _);

        public static double FortificationCapital(WorldState w, Camp c, double days, out int tier)
        {
            tier = 0;
            var site = OwnedSite(w, c);
            if (site == null) return 0;
            tier = site.Tier;
            double elapsedYears = Math.Max(0, days - site.LastUpdatedDays) / w.Config.DaysPerYear;
            double cap = CivicGovernance.RetainCapital(site.Capital, FortificationDecayRate(w.Config, tier), elapsedYears, 0);
            if (!(cap > SitePruneThreshold)) { tier = 0; return 0; }
            return cap;
        }

        public static int FortificationTier(WorldState w, Camp c, bool useActiveIfSet = true)
        {
            if (!Enabled(w) || c == null) return 0;
            if (useActiveIfSet && c.UseActiveFortification)
                return c.ActiveFortificationCapital > SitePruneThreshold ? c.ActiveFortificationTier : 0;
            FortificationCapital(w, c, w.Days, out int tier);
            return tier;
        }

        public static double FortificationCoverage(WorldState w, Camp c, double? populationOverride = null, bool useActiveIfSet = true)
        {
            if (!Enabled(w) || c == null) return 0;
            int tier;
            double cap;
            if (useActiveIfSet && c.UseActiveFortification)
            {
                tier = c.ActiveFortificationTier;
                cap = NonNegativeFinite(c.ActiveFortificationCapital);
            }
            else
            {
                cap = FortificationCapital(w, c, w.Days, out tier);
            }
            if (tier <= 0 || !(cap > SitePruneThreshold)) return 0;
            double req = RequiredFortificationCapital(w.Config, tier, populationOverride ?? c.Population);
            return req > Epsilon ? Numbers.Clamp(cap / req, 0, 1) : 0;
        }

        public static void FortificationDefenseParams(SimulationConfig cfg, int tier, double coverage,
            out double defenseMultiplier, out double garrisonFloor)
        {
            defenseMultiplier = 1.0;
            garrisonFloor = 0.0;
            if (!Enabled(cfg) || tier <= 0 || !(coverage > 0)) return;
            var ch = cfg.Chalcolithic;
            double cov = ClampFinite(coverage, 0, 1);
            if (tier >= 2)
            {
                defenseMultiplier = 1.0 + ch.FortificationTier2DefenseBonus * cov;
                garrisonFloor = ch.FortificationTier2GarrisonFloor * cov;
            }
            else
            {
                defenseMultiplier = 1.0 + ch.FortificationTier1DefenseBonus * cov;
                garrisonFloor = ch.FortificationTier1GarrisonFloor * cov;
            }
        }

        public static double FortificationMaintenanceTarget(WorldState w, Camp c, double years, double? populationOverride = null)
        {
            if (!Enabled(w) || c == null || !(years > 0) || double.IsNaN(years)) return 0;
            double kOpen = FortificationCapital(w, c, w.Days, out int tier);
            if (tier <= 0 || !(kOpen > SitePruneThreshold)) return 0;
            double req = RequiredFortificationCapital(w.Config, tier, populationOverride ?? c.Population);
            double rate = FortificationDecayRate(w.Config, tier);
            if (!(req > 0) || !(rate > 0)) return 0;
            if (double.IsInfinity(years)) return double.MaxValue;
            return NonNegativeFinite(rate * Math.Min(kOpen, req) * years);
        }

        public static double FortificationBuildDemand(WorldState w, Camp c, double years,
            out int targetTier, out bool isUpgrade, double? populationOverride = null, bool allowTier2 = true)
        {
            targetTier = 0;
            isUpgrade = false;
            if (!FortificationTier1Unlocked(w, c) || !(years > 0) || double.IsNaN(years)) return 0;
            if (w.Fortifications != null && w.Fortifications.TryGetValue(c.Tile, out var other)
                && other != null && other.Camp >= 0 && other.Camp != c.Id)
                return 0;

            double pop = populationOverride ?? c.Population;
            double kOpen = FortificationCapital(w, c, w.Days, out int curTier);
            bool canT2 = allowTier2 && FortificationTier2Unlocked(w, c);

            if (curTier >= 2)
            {
                targetTier = 2;
                double req2 = RequiredFortificationCapital(w.Config, 2, pop);
                return Math.Max(0, req2 - kOpen);
            }
            if (curTier == 1)
            {
                if (canT2)
                {
                    targetTier = 2;
                    isUpgrade = true;
                    double req2 = RequiredFortificationCapital(w.Config, 2, pop);
                    return Math.Max(0, req2 - 0.50 * kOpen);
                }
                targetTier = 1;
                double req1 = RequiredFortificationCapital(w.Config, 1, pop);
                return Math.Max(0, req1 - kOpen);
            }

            if (canT2)
            {
                targetTier = 2;
                isUpgrade = true;
                return RequiredFortificationCapital(w.Config, 2, pop);
            }
            targetTier = 1;
            return RequiredFortificationCapital(w.Config, 1, pop);
        }

        // Atomic post-Layer-1 commit: freezes non-retroactive opening retained capital BEFORE
        // adding newly built walls so current-turn raids never benefit from same-turn construction.
        public static void CommitFortification(WorldState w, Camp c, double years,
            double maintPaid, double built, bool upgradeToTier2, double endDays)
        {
            if (w == null || c == null || !Enabled(w.Config)) return;
            double buildAmt = NonNegativeFinite(built);
            double maintAmt = NonNegativeFinite(maintPaid);

            FortificationSite existing = null;
            if (w.Fortifications != null && w.Fortifications.TryGetValue(c.Tile, out var s) && s != null)
            {
                if (s.Camp >= 0 && s.Camp != c.Id)
                {
                    if (buildAmt > Epsilon)
                        throw new InvalidOperationException("Foreign fortification construction.");
                    c.ActiveFortificationCapital = 0;
                    c.ActiveFortificationTier = 0;
                    c.UseActiveFortification = true;
                    return;
                }
                if (s.Camp == c.Id && s.Tier > 0)
                    existing = s;
            }

            int curTier = 0;
            double kOpen = 0;
            if (existing != null)
            {
                curTier = existing.Tier;
                double preElapsed = Math.Max(0, w.Days - existing.LastUpdatedDays) / w.Config.DaysPerYear;
                kOpen = CivicGovernance.RetainCapital(existing.Capital, FortificationDecayRate(w.Config, curTier), preElapsed, 0);
                if (!(kOpen > SitePruneThreshold))
                {
                    curTier = 0;
                    kOpen = 0;
                }
            }

            double kRetained = curTier > 0
                ? CivicGovernance.RetainCapital(kOpen, FortificationDecayRate(w.Config, curTier), years, maintAmt)
                : 0;
            if (!(kRetained > SitePruneThreshold)) kRetained = 0;

            c.ActiveFortificationCapital = NonNegativeFinite(kRetained);
            c.ActiveFortificationTier = curTier > 0 && kRetained > SitePruneThreshold ? curTier : 0;
            c.UseActiveFortification = true;

            bool canT2 = upgradeToTier2 && FortificationTier2Unlocked(w, c);
            int newTier = curTier;
            double newCap = kRetained;
            if (buildAmt > Epsilon)
            {
                if (curTier == 0)
                {
                    newTier = canT2 ? 2 : 1;
                    newCap = buildAmt;
                }
                else if (curTier == 1 && canT2)
                {
                    newTier = 2;
                    newCap = 0.50 * kRetained + buildAmt;
                }
                else
                {
                    newCap = kRetained + buildAmt;
                }
            }

            if (newTier <= 0 || newCap <= SitePruneThreshold)
            {
                if (existing != null && w.Fortifications != null)
                    w.Fortifications.Remove(c.Tile);
                return;
            }

            w.Fortifications ??= new Dictionary<int, FortificationSite>();
            w.Fortifications[c.Tile] = new FortificationSite
            {
                Camp = c.Id,
                Tile = c.Tile,
                Tier = newTier,
                Capital = NonNegativeFinite(newCap),
                LastUpdatedDays = endDays
            };
        }

        public static void ReleaseAbandoned(WorldState w, Camp c)
        {
            if (w?.Fortifications == null || c == null) return;
            if (w.Fortifications.TryGetValue(c.Tile, out var site) && site != null && site.Camp == c.Id)
                site.Camp = -1;
        }

        // ---- Martial Ethos (M in [-1, +1]), Reversible-Hysteresis ODE & 8 Symmetric Pole Trade-Offs ----
        public static double MartialSteeringOffset(SimulationConfig cfg, MartialFocus focus)
        {
            if (!Enabled(cfg)) return 0;
            double shift = cfg.Chalcolithic.MartialFocusSteeringShift;
            if (focus == MartialFocus.Conciliatory) return -shift;
            if (focus == MartialFocus.Martial) return shift;
            return 0;
        }

        public static double TargetMartialEthos(SimulationConfig cfg, double envMartial, MartialFocus focus)
            => ClampFinite(ClampFinite(envMartial, -1, 1) + MartialSteeringOffset(cfg, focus), -1, 1);

        // dM/dt = lambda_M * (M* - M + h_M * (1 - |M*|) * clamp(M / 0.15, -1, 1)).
        // Exact 3-region piecewise-affine boundary-hit solver (PR #53 reversible hysteresis).
        // Semigroup-exact across arbitrary SmoothCalendar turn durations with zero allocations.
        public static double AdvanceMartialEthos(SimulationConfig cfg, double currentM, double targetM, double years)
        {
            double m = ClampFinite(currentM, -1, 1);
            double e = ClampFinite(targetM, -1, 1);
            double rate = cfg?.Chalcolithic != null ? cfg.Chalcolithic.MartialRelaxationRate : 0.022;
            double strength = Enabled(cfg) ? cfg.Chalcolithic.MartialFeedbackStrength : 0;
            if (!(strength > 0)) return ClampFinite(CivicGovernance.Relax(m, e, rate, years), -1, 1);
            if (!(years > 0) || double.IsInfinity(years) || !(rate > 0) || double.IsInfinity(rate)) return m;
            const double width = 0.15;
            double bias = Math.Min(0.30, strength) * (1.0 - Math.Abs(e));
            double remaining = rate * years;
            for (int segment = 0; segment < 3; segment++)
            {
                double velocity = e - m + bias * Numbers.Clamp(m / width, -1, 1);
                if (velocity == 0) return m;
                bool lower = m < -width || (m == -width && velocity < 0);
                bool upper = m > width || (m == width && velocity > 0);
                double slope = lower || upper ? -1.0 : bias / width - 1.0;
                double intercept = lower ? e - bias : upper ? e + bias : e;
                velocity = intercept + slope * m;
                if (velocity == 0) return m;
                double boundary = lower ? -width : upper ? width : velocity > 0 ? width : -width;
                bool towardBoundary = !lower && !upper || lower && velocity > 0 || upper && velocity < 0;
                double hit = double.PositiveInfinity;
                if (towardBoundary)
                {
                    double travel = (boundary - m) / velocity;
                    double ratio = slope * travel;
                    if (slope == 0) hit = travel;
                    else if (ratio > -1.0) hit = PhysicalDemography.Log1p(ratio) / slope;
                }
                if (!double.IsInfinity(hit) && hit <= remaining)
                {
                    m = boundary;
                    remaining -= hit;
                    if (!(remaining > 0)) return m;
                    continue;
                }
                double step = slope == 0 ? velocity * remaining
                    : velocity * (PhysicalDemography.Expm1(slope * remaining) / slope);
                return ClampFinite(m + step, -1, 1);
            }
            return m;
        }

        public static void InitializeDaughterView(WorldState w, Camp parent, Camp view)
        {
            if (view == null) return;
            view.MartialFocus = MartialFocus.Auto;
            view.SecurityPosture = SecurityPosture.Normal;
            view.RecentRaidExposure = 0;
            view.RecentMilitaryOutcome = 0;
            view.PredatorReputation = 0;
            view.PatronReputation = 0;
            view.Captives = 0;
            view.CaptiveAssimilationRemainder = 0;
            view.CaptiveEscapeRemainder = 0;
            view.CaptiveOrigins = null;
            view.PendingWarfareMortalityRate = 0;
            view.ActiveFortificationCapital = 0;
            view.ActiveFortificationTier = 0;
            view.UseActiveFortification = false;
            view.MobilizedMilitia = 0;
            if (!Enabled(w?.Config) || parent == null)
            {
                view.CivicMartialEthos = 0;
                view.LastEnvironmentalMartialEthos = 0;
                return;
            }
            double daughterM = ClampFinite(w.Config.Chalcolithic.DaughterMartialRetention * ClampFinite(parent.CivicMartialEthos, -1, 1), -1, 1);
            view.CivicMartialEthos = daughterM;
            view.LastEnvironmentalMartialEthos = daughterM;
        }

        // Channel 1: Offensive & defensive combat morale
        public static double OffensiveMoraleMultiplier(double martialEthos)
            => 1.0 + 0.28 * ClampFinite(martialEthos, -1, 1);

        public static double DefensiveMoraleMultiplier(double martialEthos)
            => 1.0 + 0.18 * ClampFinite(martialEthos, -1, 1);

        public static double CombatMoraleMultiplier(Camp c, bool offensive)
            => c == null ? 1.0 : (offensive ? OffensiveMoraleMultiplier(c.CivicMartialEthos) : DefensiveMoraleMultiplier(c.CivicMartialEthos));

        // Channel 2: Mobilization efficiency & MartialAusterity QoL friction
        public static double MobilizationFrictionMultiplier(Camp c)
            => c == null ? 1.0 : 1.0 + 0.20 * ClampFinite(c.CivicMartialEthos, -1, 1);

        public static double AusterityQoLPenalty(Camp c)
        {
            if (c == null || c.SecurityPosture != SecurityPosture.MartialAusterity) return 0;
            return 0.10 * (1.0 - 0.55 * ClampFinite(c.CivicMartialEthos, -1, 1));
        }

        public static double AusterityQoLMultiplier(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.SecurityPosture != SecurityPosture.MartialAusterity) return 1.0;
            return Numbers.Clamp(1.0 - AusterityQoLPenalty(c), 0.70, 1.0);
        }

        // Channel 3: Deterrence signal & domestic raid pushback
        public static double DeterrenceSignalMultiplier(Camp c)
            => c == null ? 1.0 : 1.0 + 0.20 * ClampFinite(c.CivicMartialEthos, -1, 1);

        public static double DomesticRaidPushbackFactor(Camp c)
            => c == null ? 1.0 : 1.0 - 0.50 * ClampFinite(c.CivicMartialEthos, -1, 1);

        // Channel 4: Trade bargaining friction (Trade.Respond)
        public static double TradeMarginMultiplier(SimulationConfig cfg, Camp requester, Camp responder)
        {
            if (!Enabled(cfg) || requester == null || responder == null) return 1.0;
            var ch = cfg.Chalcolithic;
            double meanM = 0.5 * (ClampFinite(requester.CivicMartialEthos, -1, 1) + ClampFinite(responder.CivicMartialEthos, -1, 1));
            double maxPred = Math.Max(ClampFinite(requester.PredatorReputation, 0, 1), ClampFinite(responder.PredatorReputation, 0, 1));
            return Numbers.Clamp(1.0 + ch.MartialTradeFrictionScale * meanM + ch.PredatorTradeFrictionScale * maxPred, 0.65, 1.85);
        }

        public static double TradeMarginPenalty(SimulationConfig cfg, Camp requester, Camp responder)
            => TradeMarginMultiplier(cfg, requester, responder) - 1.0;

        // Channel 5: Peaceful immigration pull (Immigration.PolicyFor)
        public static double ImmigrationCostDelta(SimulationConfig cfg, Camp destination)
        {
            if (!Enabled(cfg) || destination == null) return 0;
            var ch = cfg.Chalcolithic;
            return ch.MartialImmigrationFriction * ClampFinite(destination.CivicMartialEthos, -1, 1)
                 + ch.PredatorImmigrationFriction * ClampFinite(destination.PredatorReputation, 0, 1);
        }

        public static double ImmigrationPullMultiplier(SimulationConfig cfg, Camp destination)
            => Numbers.Clamp(1.0 - ImmigrationCostDelta(cfg, destination), 0.50, 1.50);

        // Channel 6: Captive assimilation speed
        public static double AssimilationRateMultiplier(Camp c)
            => c == null ? 1.0 : 1.0 - 0.50 * ClampFinite(c.CivicMartialEthos, -1, 1);

        public static double CaptiveAssimilationRate(SimulationConfig cfg, Camp c)
            => !Enabled(cfg) || c == null ? 0 : cfg.Chalcolithic.CaptiveAssimilationRatePerYear * AssimilationRateMultiplier(c);

        // Channel 7: Civic cohesion & idle warrior peacetime feuds (NeolithicProduction.SocialCohesion)
        public static double IdleWarriorCrowdingPenalty(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Population <= 0) return 0;
            var ch = w.Config.Chalcolithic;
            double m = ClampFinite(c.CivicMartialEthos, -1, 1);
            if (!(m > 0)) return 0;
            int retinue = c.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Retinue)) : 0;
            if (retinue <= 0) return 0;
            double reqGuard = RequiredGuardRetinue(w, c);
            double idleRetinue = Math.Max(0, retinue - reqGuard);
            double maxRetinueRef = Math.Max(1.0, c.Population * ch.MaxRetinueFraction);
            double idleShare = Numbers.Clamp(idleRetinue / maxRetinueRef, 0, 1);
            double peace = 1.0 - ClampFinite(c.RecentRaidExposure, 0, 1);
            return ch.IdleWarriorFeudPenalty * m * idleShare * peace;
        }

        public static double CohesionMultiplier(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Population <= 0) return 1.0;
            var ch = w.Config.Chalcolithic;
            double m = ClampFinite(c.CivicMartialEthos, -1, 1);
            double idlePenalty = IdleWarriorCrowdingPenalty(w, c);
            double captiveFriction = 0;
            if (c.Captives > 0)
            {
                double captiveShare = Numbers.Clamp(c.Captives / Math.Max(1.0, (double)c.Population), 0, 1);
                double policing = CaptivePolicingRatio(w, c);
                captiveFriction = (0.06 * captiveShare + 0.10 * captiveShare * (1.0 - policing)) * (1.0 - 0.50 * m);
            }
            return Numbers.Clamp(1.0 - ch.MartialCohesionSensitivity * m - idlePenalty - captiveFriction, 0.75, 1.12);
        }

        // Channel 8 (Slice C Seam #5): Cooperative trust factor for voluntary leagues & patronage
        public static double CooperativeTrustFactor(Camp c)
        {
            if (c == null) return 1.0;
            double m = ClampFinite(c.CivicMartialEthos, -1, 1);
            double pred = ClampFinite(c.PredatorReputation, 0, 1);
            double pat = ClampFinite(c.PatronReputation, 0, 1);
            return Numbers.Clamp(1.0 - 0.25 * m - 0.45 * pred + 0.25 * pat, 0.20, 1.40);
        }

        // Slice C Seam #5: Update patron reliability reputation
        public static void RecordPatronAction(Camp patron, double delta, double years)
        {
            if (patron == null || double.IsNaN(delta) || double.IsInfinity(delta)) return;
            patron.PatronReputation = Numbers.Clamp(NonNegativeFinite(patron.PatronReputation) + delta, 0, 1);
        }

        // ---- Conserved Captives Cohort & Unfree Labor Helpers ----
        public static int FreePopulation(Camp c)
            => c == null ? 0 : Math.Max(0, c.Population - Math.Max(0, c.Captives));

        public static int MaxCaptiveWorkers(Camp c)
            => c == null ? 0 : Math.Min(Math.Max(0, c.Population), Math.Max(0, c.Captives));

        public static int FreeGatherers(Camp c)
        {
            if (c == null) return 0;
            int gatherers = Math.Max(0, c.GathererPopulation);
            if (c.Captives <= 0) return gatherers;
            int freeRes = FreePopulation(c);
            int freeOnlyRoles = c.Workforce != null
                ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Steward))
                  + Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Retinue))
                : 0;
            return Math.Min(gatherers, Math.Max(0, freeRes - freeOnlyRoles));
        }

        public static double RequiredGuardRetinue(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Captives <= 0) return 0;
            var ch = w.Config.Chalcolithic;
            double fortCov = FortificationCoverage(w, c);
            return (c.Captives / ch.CaptivesPerGuardRetinue) * (1.0 - ch.CaptiveFortificationPolicingReduction * fortCov);
        }

        public static double CaptivePolicingRatio(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Captives <= 0) return 1.0;
            var ch = w.Config.Chalcolithic;
            int retinue = c.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Retinue)) : 0;
            double weapons = NonNegativeFinite(c.Inventory?.CopperWeapons ?? 0);
            double covWepR = retinue > 0
                ? Numbers.Clamp(weapons / (retinue * ch.WeaponsPerRetinue), 0, 1)
                : 0;
            double readyMilitia = ReadinessMilitiaLaborCost(w, c);
            double gEff = retinue * (1.0 + 0.35 * covWepR) + 0.15 * readyMilitia;
            double gReq = RequiredGuardRetinue(w, c);
            return Numbers.Clamp(gEff / Math.Max(1.0, gReq), 0, 1);
        }

        public static double StratificationPush(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Population <= 0) return 0;
            var ch = w.Config.Chalcolithic;
            double pop = Math.Max(1.0, (double)c.Population);

            double captiveShare = Numbers.Clamp(Math.Max(0, c.Captives) / (pop * 0.25), 0, 1);
            double captivePush = ch.CaptiveStratificationPush * captiveShare;

            int retinue = c.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Retinue)) : 0;
            double retShare = retinue > 0
                ? Numbers.Clamp(retinue / (pop * Math.Max(0.05, ch.MaxRetinueFraction)), 0, 1) : 0;
            double weapons = NonNegativeFinite(c.Inventory?.CopperWeapons ?? 0);
            double wepCov = retinue > 0 && weapons > Epsilon
                ? Numbers.Clamp(weapons / Math.Max(1.0, retinue * ch.WeaponsPerRetinue), 0, 1) : 0;
            double retinuePush = 0.28 * retShare * (1.0 + 0.65 * wepCov);

            double outcome = ClampFinite(c.RecentMilitaryOutcome, -1, 1);
            double pred = ClampFinite(c.PredatorReputation, 0, 1);
            double victoryPush = outcome > 0 && (retinue > 0 || c.Captives > 0 || pred > 0.15)
                ? 0.22 * outcome * (0.50 + 0.50 * Math.Max(retShare, c.Captives > 0 ? 1.0 : pred)) : 0;

            double citadelPush = 0;
            if (c.IsVillage && (retinue > 0 || c.Captives > 0))
            {
                double fortCov = FortificationCoverage(w, c, useActiveIfSet: false);
                if (fortCov > 0)
                {
                    double capHold = Numbers.Clamp(Math.Max(0, c.Captives) / (pop * 0.15), 0, 1);
                    citadelPush = 0.12 * fortCov * Math.Max(retShare, capHold);
                }
            }

            return Numbers.Clamp(captivePush + retinuePush + victoryPush + citadelPush, 0, 0.95);
        }

        public static void ReconcileCaptiveCasualties(Camp camp, int popBefore, int netDeaths)
        {
            if (camp == null || camp.Captives <= 0) return;
            if (popBefore > 0 && netDeaths > 0)
            {
                int capLoss = (int)((long)netDeaths * camp.Captives / popBefore);
                if (capLoss > 0) ReduceCaptives(camp, capLoss);
            }
            int popNow = Math.Max(0, camp.Population);
            if (camp.Captives > popNow)
                ReduceCaptives(camp, camp.Captives - popNow);
            if (camp.Captives <= 0)
            {
                camp.Captives = 0;
                camp.CaptiveAssimilationRemainder = 0;
                camp.CaptiveEscapeRemainder = 0;
                camp.CaptiveOrigins = null;
            }
            EnforceFreeOnlyRoles(camp);
        }

        private static void ReduceCaptives(Camp camp, int amount, bool trimOrigins = true)
        {
            if (camp == null || amount <= 0 || camp.Captives <= 0) return;
            int before = camp.Captives;
            int actual = Math.Min(before, amount);
            camp.Captives = before - actual;
            if (camp.Captives <= 0)
            {
                camp.Captives = 0;
                camp.CaptiveAssimilationRemainder = 0;
                camp.CaptiveEscapeRemainder = 0;
                camp.CaptiveOrigins = null;
                return;
            }
            if (!trimOrigins || camp.CaptiveOrigins == null || camp.CaptiveOrigins.Count == 0)
                return;

            int originSum = 0;
            for (int i = 0; i < camp.CaptiveOrigins.Count; i++)
                originSum += Math.Max(0, camp.CaptiveOrigins[i].Count);
            if (originSum <= camp.Captives) return;

            int toRemove = originSum - camp.Captives;
            // Proportional deterministic trim in ascending OriginCamp order.
            int[] drops = new int[camp.CaptiveOrigins.Count];
            int droppedTotal = 0;
            for (int i = 0; i < camp.CaptiveOrigins.Count; i++)
            {
                int cnt = Math.Max(0, camp.CaptiveOrigins[i].Count);
                int d = (int)((long)toRemove * cnt / originSum);
                drops[i] = Math.Min(cnt, d);
                droppedTotal += drops[i];
            }
            int rem = toRemove - droppedTotal;
            for (int i = 0; i < camp.CaptiveOrigins.Count && rem > 0; i++)
            {
                int cnt = Math.Max(0, camp.CaptiveOrigins[i].Count);
                if (drops[i] < cnt) { drops[i]++; rem--; }
            }
            for (int i = camp.CaptiveOrigins.Count - 1; i >= 0; i--)
            {
                camp.CaptiveOrigins[i].Count -= drops[i];
                if (camp.CaptiveOrigins[i].Count <= 0)
                    camp.CaptiveOrigins.RemoveAt(i);
            }
            if (camp.CaptiveOrigins.Count == 0) camp.CaptiveOrigins = null;
        }

        private static void AddCaptiveOrigin(Camp camp, int originCamp, int count)
        {
            if (camp == null || originCamp < 0 || count <= 0) return;
            camp.CaptiveOrigins ??= new List<CaptiveOrigin>(4);
            int lo = 0, hi = camp.CaptiveOrigins.Count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                int cmp = camp.CaptiveOrigins[mid].OriginCamp.CompareTo(originCamp);
                if (cmp == 0)
                {
                    camp.CaptiveOrigins[mid].Count += count;
                    return;
                }
                if (cmp < 0) lo = mid + 1;
                else hi = mid - 1;
            }
            camp.CaptiveOrigins.Insert(lo, new CaptiveOrigin { OriginCamp = originCamp, Count = count });
            while (camp.CaptiveOrigins.Count > MaxCaptiveOrigins)
            {
                int evict = 0;
                for (int i = 1; i < camp.CaptiveOrigins.Count; i++)
                {
                    if (camp.CaptiveOrigins[i].Count < camp.CaptiveOrigins[evict].Count
                        || (camp.CaptiveOrigins[i].Count == camp.CaptiveOrigins[evict].Count
                            && camp.CaptiveOrigins[i].OriginCamp > camp.CaptiveOrigins[evict].OriginCamp))
                        evict = i;
                }
                camp.CaptiveOrigins.RemoveAt(evict);
            }
        }

        private static void EnforceFreeOnlyRoles(Camp camp)
        {
            if (camp?.Workforce == null) return;
            int freeRes = FreePopulation(camp);
            int retinue = Math.Max(0, CultivationEconomy.Workers(camp, WorkforceRoles.Retinue));
            int stewards = Math.Max(0, CultivationEconomy.Workers(camp, WorkforceRoles.Steward));
            int excess = retinue + stewards - freeRes;
            if (excess <= 0) return;
            if (retinue > 0)
            {
                int dropR = Math.Min(excess, retinue);
                camp.Workforce.Release(WorkforceRoles.Retinue, dropR, camp.Population);
                excess -= dropR;
            }
            if (excess > 0 && stewards > 0)
            {
                int dropS = Math.Min(excess, stewards);
                camp.Workforce.Release(WorkforceRoles.Steward, dropS, camp.Population);
            }
        }

        // Slice C Seam #4: Strictly conserved population transfer (sum of LinkedPopulation unchanged).
        public static int TransferPeople(WorldState w, Camp from, Camp to, int count,
            bool fromCaptives, bool toCaptives, TurnRecord record, string kind)
            => TransferPeopleInternal(w, from, to, count, fromCaptives, toCaptives, true, record, kind);

        private static int TransferPeopleInternal(WorldState w, Camp from, Camp to, int count,
            bool fromCaptives, bool toCaptives, bool trimOrigins, TurnRecord record, string kind)
        {
            if (w == null || from == null || to == null || from.Id == to.Id || count <= 0 || from.Population <= 0)
                return 0;

            int fromBefore = from.Population;
            int toBefore = to.Population;
            int actual = Math.Min(count, fromBefore);
            if (fromCaptives)
                actual = Math.Min(actual, Math.Max(0, from.Captives));
            else if (!toCaptives)
                actual = Math.Min(actual, FreePopulation(from));
            if (actual <= 0) return 0;

            double frac = actual / (double)fromBefore;
            from.Workforce.ApplyCasualties(fromBefore, actual);
            from.Population = fromBefore - actual;

            if (fromCaptives)
            {
                ReduceCaptives(from, actual, trimOrigins);
            }
            else if (toCaptives && from.Captives > 0)
            {
                // Raid capture seizes defender's existing captives first before free residents.
                int capTaken = Math.Min(actual, from.Captives);
                if (capTaken > 0) ReduceCaptives(from, capTaken, trimOrigins);
            }
            if (from.Captives > from.Population)
                ReduceCaptives(from, from.Captives - from.Population, true);

            if (PhysicalDemography.Enabled(w.Config))
            {
                double gMove = from.GrowthRemainder * frac;
                double dMove = from.DeathRemainder * frac;
                from.GrowthRemainder = Math.Max(0, from.GrowthRemainder - gMove);
                from.DeathRemainder = Math.Max(0, from.DeathRemainder - dMove);
                if (from.Population == 0)
                {
                    gMove += from.GrowthRemainder;
                    dMove += from.DeathRemainder;
                    from.GrowthRemainder = 0;
                    from.DeathRemainder = 0;
                }
                if (toBefore + actual > 0)
                {
                    to.FoodDeficitYears = (to.FoodDeficitYears * toBefore + from.FoodDeficitYears * actual) / (toBefore + actual);
                    to.DeficitSeverity = (to.DeficitSeverity * toBefore + from.DeficitSeverity * actual) / (toBefore + actual);
                }
                to.GrowthRemainder += gMove;
                to.DeathRemainder += dMove;
            }

            to.Population = toBefore + actual;
            from.Workforce.Normalize(from.Population);
            to.Workforce.Normalize(to.Population);
            EnforceFreeOnlyRoles(from);

            if (toCaptives)
            {
                to.Captives += actual;
                AddCaptiveOrigin(to, from.Id, actual);
            }

            if (record != null)
            {
                string tag = string.IsNullOrEmpty(kind) ? "WarfareTransfer" : kind;
                record.PopulationChanges.Add(new PopulationChange { Camp = from.Id, Entity = from.Id, Kind = tag, Count = -actual });
                record.PopulationChanges.Add(new PopulationChange { Camp = to.Id, Entity = to.Id, Kind = tag, Count = actual });
            }
            return actual;
        }

        public static void ResolveCaptiveEscapesAndAssimilation(WorldState w, double years, TurnRecord record,
            IReadOnlyDictionary<int, double> defenderBreachByCamp = null)
        {
            if (!Enabled(w) || w.Camps == null || w.Camps.Count == 0) return;
            var ch = w.Config.Chalcolithic;
            double dt = NonNegativeFinite(years);

            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            var campsByTile = new Dictionary<int, Camp>(w.Camps.Count);
            for (int i = 0; i < w.Camps.Count; i++)
            {
                var c = w.Camps[i];
                if (c == null) continue;
                campsById[c.Id] = c;
                if (c.Population > 0) campsByTile[c.Tile] = c;
            }

            var map = w.Map;
            foreach (var c in w.Camps.OrderBy(x => x.Id))
            {
                if (c == null || c.Population <= 0 || c.Captives <= 0) continue;

                // 1. Continuous escape hazard + raid-breach shock flight
                double pGuard = CaptivePolicingRatio(w, c);
                double rEsc = ch.CaptiveBaseEscapeRatePerYear * (1.0 - 0.85 * pGuard);
                double fEsc = rEsc > 0 && dt > 0 ? -PhysicalDemography.Expm1(-rEsc * dt) : 0;
                double breach = defenderBreachByCamp != null && defenderBreachByCamp.TryGetValue(c.Id, out double b) ? b : 0;
                double fShock = breach > 0 ? Numbers.Clamp(0.45 * breach, 0, 0.50) : 0;
                double fTot = 1.0 - (1.0 - fEsc) * (1.0 - fShock);

                double escProg = NonNegativeFinite(c.CaptiveEscapeRemainder) + c.Captives * fTot;
                int escaped = Math.Min(c.Captives, (int)Math.Floor(escProg));
                c.CaptiveEscapeRemainder = escaped >= c.Captives ? 0 : Math.Max(0, escProg - escaped);

                if (escaped > 0)
                {
                    int rem = escaped;

                    // 1a. Return to alive origin camp within CaptiveEscapeReturnRange
                    if (c.CaptiveOrigins != null && c.CaptiveOrigins.Count > 0)
                    {
                        for (int i = 0; c.CaptiveOrigins != null && i < c.CaptiveOrigins.Count && rem > 0 && c.Captives > 0; i++)
                        {
                            var entry = c.CaptiveOrigins[i];
                            if (entry == null || entry.Count <= 0) continue;
                            if (!campsById.TryGetValue(entry.OriginCamp, out var origin) || origin.Id == c.Id || origin.Population <= 0)
                                continue;
                            if (map.Distance(c.Tile, origin.Tile) > ch.CaptiveEscapeReturnRange)
                                continue;
                            int take = Math.Min(rem, Math.Min(entry.Count, c.Captives));
                            if (take <= 0) continue;
                            int moved = TransferPeopleInternal(w, c, origin, take, true, false, false, record, "CaptiveEscapeReturn");
                            entry.Count -= moved;
                            rem -= moved;
                        }
                        if (c.CaptiveOrigins != null)
                        {
                            c.CaptiveOrigins.RemoveAll(o => o == null || o.Count <= 0);
                            if (c.CaptiveOrigins.Count == 0) c.CaptiveOrigins = null;
                        }
                    }

                    // 1b. Join nearest alive non-self refuge within CaptiveEscapeRefugeRange (bounded local disk!)
                    if (rem > 0 && c.Captives > 0)
                    {
                        Camp bestRefuge = null;
                        double bestPred = double.PositiveInfinity;
                        int bestDist = int.MaxValue;
                        foreach (int tile in map.Radius(c.Tile, ch.CaptiveEscapeRefugeRange))
                        {
                            if (!campsByTile.TryGetValue(tile, out var cand) || cand.Id == c.Id || cand.Population <= 0)
                                continue;
                            int dist = map.Distance(c.Tile, tile);
                            if (dist > ch.CaptiveEscapeRefugeRange) continue;
                            double pred = ClampFinite(cand.PredatorReputation, 0, 1);
                            if (bestRefuge == null
                                || pred < bestPred - 1e-12
                                || (Math.Abs(pred - bestPred) <= 1e-12
                                    && (dist < bestDist || (dist == bestDist && cand.Id < bestRefuge.Id))))
                            {
                                bestRefuge = cand;
                                bestPred = pred;
                                bestDist = dist;
                            }
                        }
                        if (bestRefuge != null)
                        {
                            int moved = TransferPeopleInternal(w, c, bestRefuge, rem, true, false, true, record, "CaptiveEscapeRefuge");
                            rem -= moved;
                        }
                    }

                    // 1c. Isolated camp self-emancipation into free residents (zero people vanish!)
                    if (rem > 0 && c.Captives > 0)
                    {
                        int emancipated = Math.Min(rem, c.Captives);
                        ReduceCaptives(c, emancipated);
                        record?.Log("Camp " + c.Id + " captives (" + emancipated + ") self-emancipated.");
                    }
                }

                // 2. Generational assimilation into free residents (after escapes)
                if (c.Captives > 0 && dt > 0)
                {
                    double rAssim = ch.CaptiveAssimilationRatePerYear * AssimilationRateMultiplier(c);
                    double fAssim = rAssim > 0 ? -PhysicalDemography.Expm1(-rAssim * dt) : 0;
                    double assimProg = NonNegativeFinite(c.CaptiveAssimilationRemainder) + c.Captives * fAssim;
                    int assim = Math.Min(c.Captives, (int)Math.Floor(assimProg));
                    c.CaptiveAssimilationRemainder = assim >= c.Captives ? 0 : Math.Max(0, assimProg - assim);
                    if (assim > 0) ReduceCaptives(c, assim);
                }

                if (c.Captives <= 0)
                {
                    c.Captives = 0;
                    c.CaptiveAssimilationRemainder = 0;
                    c.CaptiveEscapeRemainder = 0;
                    c.CaptiveOrigins = null;
                }
            }
        }

        // ---- Bounded Overland Ruggedness Reachability & Corridor Distance (Slice C Seam #1) ----
        public static double ReliefStepCost(Relief relief)
        {
            switch (relief)
            {
                case Relief.Hills: return 1.30;
                case Relief.Highland: return 1.65;
                case Relief.Mountain: return 2.10;
                default: return 1.00;
            }
        }

        // Reusable per-thread generation-stamped scratch buffers for bounded overland BFS/Dijkstra.
        // Zero per-call Dictionary or IEnumerable<int> allocations; thread-safe under parallel planning.
        private sealed class OverlandScratch
        {
            private int[] stamp = Array.Empty<int>();
            private double[] dist = Array.Empty<double>();
            private int[] stepStamp = Array.Empty<int>();
            private int[] frontierA = new int[512];
            private int[] frontierB = new int[512];
            private double[] frontierCostA = new double[512];
            private double[] frontierCostB = new double[512];
            private int currentStamp;
            private int currentStepStamp;

            private void EnsureCapacity(int tileCount)
            {
                if (stamp.Length < tileCount)
                {
                    stamp = new int[tileCount];
                    dist = new double[tileCount];
                    stepStamp = new int[tileCount];
                    currentStamp = 0;
                    currentStepStamp = 0;
                }
                if (currentStamp >= int.MaxValue - 4)
                {
                    Array.Clear(stamp, 0, stamp.Length);
                    currentStamp = 0;
                }
                if (currentStepStamp >= int.MaxValue - 64)
                {
                    Array.Clear(stepStamp, 0, stepStamp.Length);
                    currentStepStamp = 0;
                }
            }

            private static void EnsureFrontier(ref int[] buf, int needed)
            {
                if (buf.Length < needed)
                    Array.Resize(ref buf, Math.Max(needed, buf.Length * 2));
            }

            private static void EnsureFrontierWithCost(ref int[] buf, ref double[] costBuf, int needed)
            {
                if (buf.Length < needed)
                {
                    int nextLen = Math.Max(needed, buf.Length * 2);
                    Array.Resize(ref buf, nextLen);
                    Array.Resize(ref costBuf, nextLen);
                }
            }

            // Single-source unweighted TraversableLand reachability BFS (<= maxSteps hops, visits each tile <= 1 time).
            internal bool BuildReachable(WorldState w, int fromTile, int maxSteps)
            {
                var tiles = w.Tiles;
                int n = tiles.Length;
                EnsureCapacity(n);
                currentStamp++;
                int mark = currentStamp;
                if (fromTile < 0 || fromTile >= n || maxSteps <= 0 || !tiles[fromTile].TraversableLand)
                    return false;

                var map = w.Map;
                stamp[fromTile] = mark;
                frontierA[0] = fromTile;
                int countA = 1;

                for (int step = 1; step <= maxSteps && countA > 0; step++)
                {
                    int countB = 0;
                    for (int i = 0; i < countA; i++)
                    {
                        int u = frontierA[i];
                        for (int dir = 0; dir < 6; dir++)
                        {
                            int nb = map.Neighbor(u, dir);
                            if (nb < 0 || stamp[nb] == mark || !tiles[nb].TraversableLand) continue;
                            stamp[nb] = mark;
                            EnsureFrontier(ref frontierB, countB + 1);
                            frontierB[countB++] = nb;
                        }
                    }
                    var tmp = frontierA; frontierA = frontierB; frontierB = tmp;
                    countA = countB;
                }
                return true;
            }

            internal bool IsMarked(int tile) => tile >= 0 && tile < stamp.Length && stamp[tile] == currentStamp;

            // Exact shortest ruggedness-weighted TraversableLand path within <= maxSteps hops.
            internal double ComputeWeightedDistance(WorldState w, int fromTile, int toTile, int maxSteps)
            {
                var tiles = w.Tiles;
                int n = tiles.Length;
                EnsureCapacity(n);
                currentStamp++;
                int mark = currentStamp;

                var map = w.Map;
                stamp[fromTile] = mark;
                dist[fromTile] = 0.0;
                frontierA[0] = fromTile;
                frontierCostA[0] = 0.0;
                int countA = 1;

                for (int step = 1; step <= maxSteps && countA > 0; step++)
                {
                    currentStepStamp++;
                    int sMark = currentStepStamp;
                    int countB = 0;
                    double bestTarget = stamp[toTile] == mark ? dist[toTile] : double.PositiveInfinity;

                    for (int i = 0; i < countA; i++)
                    {
                        int u = frontierA[i];
                        double costU = frontierCostA[i];
                        if (costU >= bestTarget) continue;

                        for (int dir = 0; dir < 6; dir++)
                        {
                            int nb = map.Neighbor(u, dir);
                            if (nb < 0 || !tiles[nb].TraversableLand) continue;
                            double cand = costU + ReliefStepCost(tiles[nb].Relief);
                            if (stamp[nb] == mark && cand >= dist[nb] - 1e-12) continue;
                            stamp[nb] = mark;
                            dist[nb] = cand;
                            if (nb == toTile && cand < bestTarget) bestTarget = cand;
                            if (stepStamp[nb] != sMark)
                            {
                                stepStamp[nb] = sMark;
                                EnsureFrontierWithCost(ref frontierB, ref frontierCostB, countB + 1);
                                frontierB[countB++] = nb;
                            }
                        }
                    }
                    for (int j = 0; j < countB; j++)
                        frontierCostB[j] = dist[frontierB[j]];

                    var tmpIdx = frontierA; frontierA = frontierB; frontierB = tmpIdx;
                    var tmpCost = frontierCostA; frontierCostA = frontierCostB; frontierCostB = tmpCost;
                    countA = countB;
                }
                return stamp[toTile] == mark ? dist[toTile] : double.PositiveInfinity;
            }
        }

        [ThreadStatic]
        private static OverlandScratch tlsOverlandScratch;

        private static OverlandScratch GetOverlandScratch()
            => tlsOverlandScratch ?? (tlsOverlandScratch = new OverlandScratch());

        // Exact shortest ruggedness-weighted TraversableLand path within <= maxSteps hops
        // (<= 91 tiles for BaseRaidRange = 5). Strictly forbids crossing oceans/water without Sailing.
        public static double OverlandDistance(WorldState w, int fromTile, int toTile, int maxSteps)
        {
            if (w?.Tiles == null || maxSteps <= 0) return double.PositiveInfinity;
            int n = w.Tiles.Length;
            if (fromTile < 0 || fromTile >= n || toTile < 0 || toTile >= n) return double.PositiveInfinity;
            if (fromTile == toTile) return 0.0;
            if (!w.Tiles[fromTile].TraversableLand || !w.Tiles[toTile].TraversableLand) return double.PositiveInfinity;
            if (w.Map.Distance(fromTile, toTile) > maxSteps) return double.PositiveInfinity;

            return GetOverlandScratch().ComputeWeightedDistance(w, fromTile, toTile, maxSteps);
        }

        // Slice C Seam #1: Unified overland ruggedness + river/Sailing corridor reachability.
        public static double EffectiveDistance(WorldState w, int fromTile, int toTile, bool sailingEnabled,
            out bool reachable, out bool riverCorridor, out bool sailingCorridor)
        {
            reachable = false;
            riverCorridor = false;
            sailingCorridor = false;
            if (w?.Tiles == null || !Enabled(w.Config)) return double.PositiveInfinity;
            int n = w.Tiles.Length;
            if (fromTile < 0 || fromTile >= n || toTile < 0 || toTile >= n) return double.PositiveInfinity;
            if (fromTile == toTile) { reachable = true; return 0.0; }

            var ch = w.Config.Chalcolithic;
            int hexDist = w.Map.Distance(fromTile, toTile);
            var corridors = TradeCorridorIndex.For(w);
            riverCorridor = corridors.SameRiverBasin(fromTile, toTile)
                && hexDist <= ch.BaseRaidRange + ch.RiverRaidRangeBonus;
            sailingCorridor = sailingEnabled
                && corridors.SharesSeaComponent(fromTile, toTile)
                && hexDist <= ch.BaseRaidRange + ch.SailingRaidRangeBonus;

            // Both river and sailing multipliers lie in (0, 1.0], whereas every overland step costs >= 1.0,
            // so a valid water corridor is guaranteed <= any overland distance; skip overland Dijkstra entirely.
            if (riverCorridor || sailingCorridor)
            {
                double corridorBest = double.PositiveInfinity;
                if (riverCorridor)
                    corridorBest = Math.Min(corridorBest, hexDist * ch.RiverRaidDistanceMultiplier);
                if (sailingCorridor)
                    corridorBest = Math.Min(corridorBest, hexDist * ch.SailingRaidDistanceMultiplier);
                reachable = true;
                return corridorBest;
            }

            if (hexDist > ch.BaseRaidRange)
                return double.PositiveInfinity;

            double overland = OverlandDistance(w, fromTile, toTile, ch.BaseRaidRange);
            if (double.IsInfinity(overland))
                return double.PositiveInfinity;

            reachable = true;
            return overland;
        }

        public static double ProjectionFactor(SimulationConfig cfg, double effectiveDistance)
        {
            if (!Enabled(cfg) || double.IsNaN(effectiveDistance) || double.IsInfinity(effectiveDistance)) return 0;
            return Math.Exp(-Math.Max(0, effectiveDistance) / cfg.Chalcolithic.RaidProjectionScale);
        }

        public static double FoodLootRetention(SimulationConfig cfg, double effectiveDistance, bool riverCorridor, bool sailingCorridor)
        {
            if (!Enabled(cfg) || double.IsNaN(effectiveDistance) || double.IsInfinity(effectiveDistance)) return 0;
            var ch = cfg.Chalcolithic;
            double scale = (riverCorridor || sailingCorridor) ? ch.RaidCorridorFoodDecayScale : ch.RaidOverlandFoodDecayScale;
            return Math.Exp(-Math.Max(0, effectiveDistance) / scale);
        }

        // Bounded O(|Contacts|) helper for SettlementObservation.RaidTargetCamps (including BuildForValidation).
        // Short-circuits water corridors & adjacent land, and runs at most ONE flat-scratch overland BFS per camp.
        public static int[] ReachableRaidTargets(WorldState w, Camp attacker)
        {
            if (!Enabled(w) || attacker == null || attacker.Population <= 0 || FreePopulation(attacker) < w.Config.MinimumCamp)
                return Array.Empty<int>();
            var contacts = attacker.People?.Memory?.Contacts;
            if (contacts == null || contacts.Count == 0)
                return Array.Empty<int>();

            bool sailing = FishingEconomy.SailingEnabled(w, attacker);
            var ch = w.Config.Chalcolithic;
            int baseRange = ch.BaseRaidRange;
            int riverMax = baseRange + ch.RiverRaidRangeBonus;
            int sailingMax = sailing ? baseRange + ch.SailingRaidRangeBonus : baseRange;
            int maxHex = Math.Max(riverMax, sailingMax);
            var corridors = TradeCorridorIndex.For(w);
            var map = w.Map;
            var tiles = w.Tiles;
            int tileCount = tiles.Length;
            int fromTile = attacker.Tile;

            OverlandScratch scratch = null;
            bool builtOverland = false;
            List<int> results = null;

            for (int i = 0; i < contacts.Count; i++)
            {
                var k = contacts[i];
                if (k == null || k.Moved || k.Tile < 0 || k.Tile >= tileCount) continue;
                if (k.Camp == attacker.Id || k.Owner == attacker.Player) continue;
                int hexDist = map.Distance(fromTile, k.Tile);
                if (hexDist > maxHex) continue;

                bool reachable = false;
                if (hexDist == 0)
                {
                    reachable = true;
                }
                else if ((hexDist <= riverMax && corridors.SameRiverBasin(fromTile, k.Tile))
                    || (sailing && hexDist <= sailingMax && corridors.SharesSeaComponent(fromTile, k.Tile)))
                {
                    reachable = true;
                }
                else if (hexDist <= baseRange)
                {
                    if (hexDist == 1 && tiles[fromTile].TraversableLand && tiles[k.Tile].TraversableLand)
                    {
                        reachable = true;
                    }
                    else
                    {
                        if (!builtOverland)
                        {
                            scratch = GetOverlandScratch();
                            scratch.BuildReachable(w, fromTile, baseRange);
                            builtOverland = true;
                        }
                        reachable = scratch.IsMarked(k.Tile);
                    }
                }

                if (reachable)
                {
                    results ??= new List<int>(4);
                    if (!results.Contains(k.Camp))
                        results.Add(k.Camp);
                }
            }
            if (results == null || results.Count == 0) return Array.Empty<int>();
            if (results.Count > 1) results.Sort();
            return results.ToArray();
        }

        // ---- Three-Pillar Settlement Military & Combat Power (Slice C Seam #2) ----
        public static int ComputeOffensiveMilitia(WorldState w, Camp attacker)
        {
            if (!Enabled(w) || attacker == null || attacker.Population <= 0) return 0;
            int retinue = attacker.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(attacker, WorkforceRoles.Retinue)) : 0;
            int freeAvail = Math.Max(0, FreePopulation(attacker) - retinue);
            if (freeAvail <= 0) return 0;
            double pA = ClampFinite(attacker.CivicStratification, -1, 1);
            double mA = ClampFinite(attacker.CivicMartialEthos, -1, 1);
            double postureBonus = attacker.SecurityPosture == SecurityPosture.Alert ? 0.05
                : attacker.SecurityPosture == SecurityPosture.MartialAusterity ? 0.10 : 0.0;
            double share = Numbers.Clamp(0.18 + 0.08 * Math.Max(0, -pA) + 0.10 * mA + postureBonus, 0.08, 0.38);
            int militia = (int)Math.Floor(freeAvail * share);
            if (militia <= 0 && retinue == 0)
                militia = Math.Min(freeAvail, Math.Max(1, freeAvail / 5));
            return militia;
        }

        public static double ReadinessMilitiaLaborCost(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Population <= 0) return 0;
            int retinue = c.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Retinue)) : 0;
            int freeAvail = Math.Max(0, FreePopulation(c) - retinue);
            if (freeAvail <= 0) return 0;
            if (c.SecurityPosture == SecurityPosture.Alert) return 0.03 * freeAvail;
            if (c.SecurityPosture == SecurityPosture.MartialAusterity) return 0.06 * freeAvail;
            return 0;
        }

        public static double TotalMilitaryMilitiaLaborDuty(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Population <= 0) return 0;
            double campaign = Math.Max(0, c.MobilizedMilitia) * w.Config.Chalcolithic.RaidMilitiaLaborDutyShare;
            double readiness = ReadinessMilitiaLaborCost(w, c);
            return Math.Min(Math.Max(0, c.GathererPopulation), campaign + readiness);
        }

        private static double ComputeOffensivePower(WorldState w, Camp attacker, int rA, int lA, double rhoProj,
            out double covWepRA)
        {
            covWepRA = 0;
            if (!Enabled(w) || attacker == null || !(rhoProj > 0)) return 0;
            var ch = w.Config.Chalcolithic;
            double weapons = NonNegativeFinite(attacker.Inventory?.CopperWeapons ?? 0);
            covWepRA = rA > 0 ? Numbers.Clamp(weapons / (rA * ch.WeaponsPerRetinue), 0, 1) : 0;
            double mA = CopperEconomy.Mastery(w, attacker);
            double mWepR = 1.0 + (ch.CopperWeaponRetinueBonus + ch.ArsenicalWeaponBonus * mA) * covWepRA;
            double remWeapons = Math.Max(0, weapons - rA * ch.WeaponsPerRetinue);
            double covWepL = lA > 0 ? Numbers.Clamp(remWeapons / Math.Max(1.0, (double)lA), 0, 1) : 0;
            double mWepL = 1.0 + ch.CopperWeaponMilitiaBonus * covWepL;
            double mPR = 1.0 + 0.15 * Math.Max(0, ClampFinite(attacker.CivicStratification, -1, 1));
            double mOff = OffensiveMoraleMultiplier(attacker.CivicMartialEthos);
            return rhoProj * (rA * ch.RetinueCombatWeight * mWepR * mPR + lA * mWepL) * mOff;
        }

        // Slice C Seam #2: Projected offensive power at targetTile.
        public static double ProjectedOffensivePower(WorldState w, Camp attacker, int targetTile)
        {
            if (!Enabled(w) || attacker == null || attacker.Population <= 0) return 0;
            double dEff = EffectiveDistance(w, attacker.Tile, targetTile, FishingEconomy.SailingEnabled(w, attacker),
                out bool reachable, out _, out _);
            if (!reachable) return 0;
            int rA = attacker.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(attacker, WorkforceRoles.Retinue)) : 0;
            int lA = attacker.MobilizedMilitia > 0
                ? Math.Min(attacker.MobilizedMilitia, Math.Max(0, FreePopulation(attacker) - rA))
                : ComputeOffensiveMilitia(w, attacker);
            return ComputeOffensivePower(w, attacker, rA, lA, ProjectionFactor(w.Config, dEff), out _);
        }

        private static double ComputeDefensivePower(WorldState w, Camp defender, double alliedDefensePower,
            out int rD, out int lD, out int fortTier, out double fortCov, out double fDef,
            out double covWepRD, out double pDefUnfort)
        {
            rD = 0; lD = 0; fortTier = 0; fortCov = 0; fDef = 1.0; covWepRD = 0; pDefUnfort = 0;
            if (!Enabled(w) || defender == null || defender.Population <= 0) return Math.Max(0, alliedDefensePower);
            var ch = w.Config.Chalcolithic;
            rD = defender.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(defender, WorkforceRoles.Retinue)) : 0;
            int freeAvailD = Math.Max(0, FreePopulation(defender) - rD);
            double pD = ClampFinite(defender.CivicStratification, -1, 1);
            double mD = ClampFinite(defender.CivicMartialEthos, -1, 1);
            double postureBonus = defender.SecurityPosture == SecurityPosture.Alert ? 0.06
                : defender.SecurityPosture == SecurityPosture.MartialAusterity ? 0.12 : 0.0;
            double sDef = Numbers.Clamp(0.25 + 0.10 * Math.Max(0, -pD) + 0.10 * mD + postureBonus, 0.12, 0.50);
            double lDFloat = freeAvailD * sDef;
            lD = (int)Math.Round(lDFloat);

            double weapons = NonNegativeFinite(defender.Inventory?.CopperWeapons ?? 0);
            covWepRD = rD > 0 ? Numbers.Clamp(weapons / (rD * ch.WeaponsPerRetinue), 0, 1) : 0;
            double masteryD = CopperEconomy.Mastery(w, defender);
            double mWepR = 1.0 + (ch.CopperWeaponRetinueBonus + ch.ArsenicalWeaponBonus * masteryD) * covWepRD;
            double remWeapons = Math.Max(0, weapons - rD * ch.WeaponsPerRetinue);
            double covWepL = lDFloat > 0 ? Numbers.Clamp(remWeapons / Math.Max(1.0, lDFloat), 0, 1) : 0;
            double mWepL = 1.0 + ch.CopperWeaponMilitiaBonus * covWepL;
            double mPR = 1.0 + 0.15 * Math.Max(0, pD);
            double mPEgal = 1.0 + 0.22 * Math.Max(0, -pD);
            double mReady = defender.SecurityPosture == SecurityPosture.Normal ? 0.85 : 1.00;

            if (defender.UseActiveFortification)
            {
                fortTier = defender.ActiveFortificationTier;
                double req = RequiredFortificationCapital(w.Config, fortTier, defender.Population);
                fortCov = fortTier > 0 && req > Epsilon ? Numbers.Clamp(NonNegativeFinite(defender.ActiveFortificationCapital) / req, 0, 1) : 0;
            }
            else
            {
                double cap = FortificationCapital(w, defender, w.Days, out fortTier);
                double req = RequiredFortificationCapital(w.Config, fortTier, defender.Population);
                fortCov = fortTier > 0 && req > Epsilon ? Numbers.Clamp(cap / req, 0, 1) : 0;
            }
            FortificationDefenseParams(w.Config, fortTier, fortCov, out fDef, out double fGar);

            pDefUnfort = (rD * ch.RetinueCombatWeight * mWepR * mPR + lDFloat * mWepL * mPEgal * mReady) * DefensiveMoraleMultiplier(mD);
            return fDef * pDefUnfort + fGar + Math.Max(0, NonNegativeFinite(alliedDefensePower));
        }

        // Slice C Seam #2: Settlement defensive combat power with optional Confederacy/Patron reinforcement.
        public static double DefensivePower(WorldState w, Camp defender, double alliedDefensePower = 0)
            => ComputeDefensivePower(w, defender, alliedDefensePower, out _, out _, out _, out _, out _, out _, out _);

        // ---- Pure Raid Planning & Analytical Duration-Safe Resolution ----
        public static List<RaidPlan> PlanRaids(WorldState w, IEnumerable<Order> acceptedOrders, PolityPlan polities = null)
        {
            var plans = new List<RaidPlan>();
            if (!Enabled(w) || w.Camps == null) return plans;

            if (acceptedOrders != null)
            {
                var campsById = new Dictionary<int, Camp>(w.Camps.Count);
                for (int i = 0; i < w.Camps.Count; i++)
                    if (w.Camps[i] != null) campsById[w.Camps[i].Id] = w.Camps[i];

                var seenAttackers = new HashSet<int>();
                foreach (var order in acceptedOrders)
                {
                    if (order == null || order.Kind != OrderKind.LaunchRaid) continue;
                    if (!seenAttackers.Add(order.Entity)) continue;
                    if (!campsById.TryGetValue(order.Entity, out var attacker) || attacker.Population <= 0) continue;
                    if (FreePopulation(attacker) < w.Config.MinimumCamp) continue;
                    if (!campsById.TryGetValue(order.Target, out var target) || target.Population <= 0 || target.Id == attacker.Id) continue;

                    double dEff = EffectiveDistance(w, attacker.Tile, target.Tile, FishingEconomy.SailingEnabled(w, attacker),
                        out bool reachable, out bool river, out bool sailing);
                    if (!reachable) continue;

                    plans.Add(new RaidPlan
                    {
                        AttackerCamp = attacker.Id,
                        TargetCamp = target.Id,
                        PlannedTargetTile = target.Tile,
                        MobilizedMilitia = ComputeOffensiveMilitia(w, attacker),
                        EffectiveDistance = dEff,
                        RiverCorridor = river,
                        SailingCorridor = sailing
                    });
                }
            }
            if (polities != null && polities.BackedRaids.Count > 0)
                PolityWarfareSeam.AttachBackedRaidsAndDefenders(w, polities, plans);
            plans.Sort((a, b) =>
            {
                int cmp = a.TargetCamp.CompareTo(b.TargetCamp);
                return cmp != 0 ? cmp : a.AttackerCamp.CompareTo(b.AttackerCamp);
            });
            return plans;
        }

        // Slice C Seam #3: Executes one analytical duration-safe raid (also callable directly for resisted tribute).
        public static RaidReport ExecuteSingleRaid(WorldState w, Camp attacker, Camp defender, RaidPlan plan,
            double alliedDefensePower, double years, TurnRecord record, List<PendingCapture> pendingCaptures)
        {
            double dt = NonNegativeFinite(years);
            var report = new RaidReport
            {
                Turn = w != null ? w.Turn : 0,
                Attacker = attacker != null ? attacker.Id : (plan != null ? plan.AttackerCamp : -1),
                Defender = defender != null ? defender.Id : (plan != null ? plan.TargetCamp : -1),
                AttackerTile = attacker != null ? attacker.Tile : -1,
                TargetTile = plan != null ? plan.PlannedTargetTile : (defender != null ? defender.Tile : -1),
                EffectiveDistance = plan != null ? plan.EffectiveDistance : 0,
                RiverCorridor = plan != null && plan.RiverCorridor,
                SailingCorridor = plan != null && plan.SailingCorridor
            };

            if (!Enabled(w) || attacker == null || attacker.Population <= 0 || defender == null || defender.Population <= 0 || attacker.Id == defender.Id)
            {
                report.Status = "Aborted";
                AppendRaidReport(record, report);
                return report;
            }

            var ch = w.Config.Chalcolithic;
            int plannedTile = plan != null && plan.PlannedTargetTile >= 0 ? plan.PlannedTargetTile : defender.Tile;
            if (defender.Tile != plannedTile)
            {
                // Target camp fled/moved away this turn: organic flight evasion!
                report.Status = "Evaded";
                int rEvade = attacker.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(attacker, WorkforceRoles.Retinue)) : 0;
                int lEvade = plan != null && plan.MobilizedMilitia > 0
                    ? Math.Min(plan.MobilizedMilitia, Math.Max(0, FreePopulation(attacker) - rEvade))
                    : ComputeOffensiveMilitia(w, attacker);
                report.AttackerRetinue = rEvade;
                report.AttackerMilitia = lEvade;
                double marchWearFrac = dt > 0 && ch.WeaponPeacetimeWearPerYear > 0
                    ? -PhysicalDemography.Expm1(-0.5 * ch.WeaponPeacetimeWearPerYear * dt) : 0;
                if (marchWearFrac > 0 && attacker.Inventory != null && attacker.Inventory.CopperWeapons > Epsilon)
                {
                    double engaged = Math.Min(attacker.Inventory.CopperWeapons, rEvade * ch.WeaponsPerRetinue + 0.25 * lEvade);
                    report.AttackerIngotsRecovered = CopperEconomy.ApplyWeaponWear(w, attacker, engaged * marchWearFrac, out double worn);
                    report.AttackerWeaponsWorn = worn;
                }
                AppendRaidReport(record, report);
                record?.Log("Raid: camp " + attacker.Id + " -> camp " + defender.Id + " (Evaded).");
                return report;
            }

            double dEff = plan != null ? plan.EffectiveDistance : EffectiveDistance(w, attacker.Tile, defender.Tile, FishingEconomy.SailingEnabled(w, attacker), out _, out _, out _);
            bool river = plan != null && plan.RiverCorridor;
            bool sailing = plan != null && plan.SailingCorridor;
            double rhoProj = ProjectionFactor(w.Config, dEff);
            double rhoFood = FoodLootRetention(w.Config, dEff, river, sailing);

            int rA = attacker.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(attacker, WorkforceRoles.Retinue)) : 0;
            int lA = plan != null && plan.MobilizedMilitia > 0
                ? Math.Min(plan.MobilizedMilitia, Math.Max(0, FreePopulation(attacker) - rA))
                : ComputeOffensiveMilitia(w, attacker);

            double pAtt = ComputeOffensivePower(w, attacker, rA, lA, rhoProj, out double covWepRA);
            double pDef = ComputeDefensivePower(w, defender, alliedDefensePower,
                out int rD, out int lD, out int fortTier, out double fortCov, out double fDef,
                out double covWepRD, out double pDefUnfort);

            report.AttackerRetinue = rA;
            report.AttackerMilitia = lA;
            report.DefenderRetinue = rD;
            report.DefenderMilitia = lD;
            report.DefenderFortificationTier = fortTier;
            report.DefenderFortificationCoverage = fortCov;
            report.OffensivePower = pAtt;
            report.DefensivePower = pDef;

            double u = Numbers.Random(w.Seed, RaidVarianceStream, attacker.Id ^ (defender.Id * 1009), w.Turn);
            double varMult = (1.0 - ch.RaidVarianceHalfWidth) + 2.0 * ch.RaidVarianceHalfWidth * u;
            double r = (pAtt * varMult) / Math.Max(1.0, pDef);
            report.ForceRatio = r;

            double betaEff = 0;
            if (r < 0.55)
            {
                report.Status = "Repulsed";
            }
            else
            {
                double beta = Numbers.Clamp((r - 0.55) / (r + 0.65), 0, 1);
                betaEff = beta / (1.0 + 0.35 * Math.Max(0, fDef - 1.0));
                report.BreachIntensity = betaEff;
                report.Status = betaEff >= 0.40 ? "Sacked" : "Raided";
            }

            if (betaEff > 0 && dt > 0)
            {
                double carry = (rA + lA) * ch.RaidCarryPerFighter * rhoProj * (river || sailing ? 2.5 : 1.0);
                double remainingCarry = Math.Max(0, carry);

                // Priority 1: Livestock (self-propelled, 0 carry weight for husbandry attackers)
                double fHerd = Math.Min(ch.RaidMaxHerdLootFraction, -PhysicalDemography.Expm1(-ch.RaidHerdLootRatePerYear * betaEff * dt));
                if (fHerd > 0 && w.Herds != null)
                {
                    bool attackerHusbandry = CultivationEconomy.HusbandryEnabled(attacker);
                    var defHerds = w.Herds.Where(h => h != null && h.DomesticCamp == defender.Id && h.Animals > 0)
                        .OrderBy(h => h.Id).ToArray();
                    for (int i = 0; i < defHerds.Length; i++)
                    {
                        var h = defHerds[i];
                        int take = DeterministicCount(h.Animals * fHerd, w.Seed, RaidHerdLootStream, h.Id ^ (attacker.Id * 31), w.Turn);
                        take = Math.Min(take, h.Animals);
                        if (take <= 0) continue;

                        if (attackerHusbandry)
                        {
                            int moved = TransferHerdAnimals(w, h, attacker, take);
                            report.AnimalsTaken += moved;
                        }
                        else
                        {
                            // Non-husbandry attacker converts plundered livestock to carcass food (capped by carry).
                            var species = w.Config.GetSpecies(h.Species);
                            double foodPerAnimal = species.FoodYield * rhoFood;
                            double maxFood = remainingCarry * ch.RaidFoodPerCarryUnit;
                            if (foodPerAnimal > Epsilon && maxFood > Epsilon)
                            {
                                int maxFit = (int)Math.Floor((maxFood + 1e-9) / foodPerAnimal);
                                int slaughter = Math.Min(take, maxFit);
                                if (slaughter > 0)
                                {
                                    h.Animals -= slaughter;
                                    double meat = Math.Min(maxFood, slaughter * foodPerAnimal);
                                    attacker.AnimalFood += meat;
                                    report.AnimalsSlaughteredForFood += slaughter;
                                    report.FoodLooted += meat;
                                    remainingCarry = Math.Max(0, remainingCarry - meat / Math.Max(Epsilon, ch.RaidFoodPerCarryUnit));
                                }
                            }
                        }
                    }
                }

                // Priority 2: Captives (self-propelled, 0 carry weight; committed post-demography)
                double fCap = Math.Min(ch.RaidMaxCaptureFraction, -PhysicalDemography.Expm1(-ch.RaidCaptureRatePerYear * betaEff * dt));
                if (fCap > 0 && pendingCaptures != null)
                {
                    int desired = DeterministicCount(defender.Population * fCap, w.Seed, RaidCaptureStream, defender.Id ^ (attacker.Id * 37), w.Turn);
                    int maxAbsorb = Math.Max(4, (int)(attacker.Population * 0.35));
                    desired = Math.Min(desired, maxAbsorb);
                    if (desired > 0)
                    {
                        pendingCaptures.Add(new PendingCapture
                        {
                            AttackerCamp = attacker.Id,
                            DefenderCamp = defender.Id,
                            DesiredCaptures = desired,
                            ForceRatio = r,
                            Report = report
                        });
                    }
                }

                // Priority 3: Portable high-value goods (strict priority & unit carry weights)
                double fGoods = -PhysicalDemography.Expm1(-ch.RaidGoodsLootRatePerYear * betaEff * dt);
                if (fGoods > 0 && remainingCarry > Epsilon && defender.Inventory != null && attacker.Inventory != null)
                {
                    report.CopperIngotsLooted = LootPortableGood(attacker, ref defender.Inventory.CopperIngots, ref attacker.Inventory.CopperIngots, fGoods, 1.0, ref remainingCarry, null);
                    report.CopperWeaponsLooted = LootPortableGood(attacker, ref defender.Inventory.CopperWeapons, ref attacker.Inventory.CopperWeapons, fGoods, 1.0, ref remainingCarry, null);
                    report.CopperToolsLooted = LootPortableGood(attacker, ref defender.Inventory.CopperTools, ref attacker.Inventory.CopperTools, fGoods, 1.0, ref remainingCarry, null);
                    report.ClothLooted = LootPortableGood(attacker, ref defender.Inventory.Cloth, ref attacker.Inventory.Cloth, fGoods, 0.5, ref remainingCarry, CraftGood.Cloth);
                    report.AnimalFabricLooted = LootPortableGood(attacker, ref defender.Inventory.AnimalFabric, ref attacker.Inventory.AnimalFabric, fGoods, 0.5, ref remainingCarry, CraftGood.AnimalFabric);
                    report.CopperOreLooted = LootPortableGood(attacker, ref defender.Inventory.CopperOre, ref attacker.Inventory.CopperOre, fGoods, 2.0, ref remainingCarry, null);
                    report.PotsLooted = LootPortableGood(attacker, ref defender.Inventory.Pots, ref attacker.Inventory.Pots, fGoods, 1.5, ref remainingCarry, null);
                }

                // Priority 4: Carried food (steeply overland-capped)
                if (fGoods > 0 && remainingCarry > Epsilon && rhoFood > Epsilon)
                {
                    double defFood = Math.Max(0, defender.Food);
                    double foodCap = remainingCarry * ch.RaidFoodPerCarryUnit * rhoFood;
                    double takeFood = Math.Min(defFood * fGoods * rhoFood, foodCap);
                    if (takeFood > Epsilon && defFood > Epsilon)
                    {
                        double frac = Numbers.Clamp(takeFood / defFood, 0, 1);
                        double dp = Math.Max(0, defender.PlantFood) * frac;
                        double da = Math.Max(0, defender.AnimalFood) * frac;
                        double dq = Math.Max(0, defender.AquaticFood) * frac;
                        defender.PlantFood = Math.Max(0, defender.PlantFood - dp);
                        defender.AnimalFood = Math.Max(0, defender.AnimalFood - da);
                        defender.AquaticFood = Math.Max(0, defender.AquaticFood - dq);
                        attacker.PlantFood += dp;
                        attacker.AnimalFood += da;
                        attacker.AquaticFood += dq;
                        report.FoodLooted += dp + da + dq;
                    }
                }

                // Step 5: Fixed-capital destruction on defender (post-resource-integration)
                double fDmg = Math.Min(ch.RaidMaxDestructionFraction, -PhysicalDemography.Expm1(-ch.RaidDestructionRatePerYear * betaEff * dt));
                if (fDmg > 0)
                {
                    if (defender.Inventory != null)
                    {
                        double potsLost = Math.Max(0, defender.Inventory.Pots) * (0.70 * fDmg);
                        defender.Inventory.Pots = Math.Max(0, defender.Inventory.Pots - potsLost);
                        report.PotsDestroyed = potsLost;

                        double lightLost = Math.Max(0, defender.Inventory.LightHousingUnits) * (0.45 * fDmg);
                        defender.Inventory.LightHousingUnits = Math.Max(0, defender.Inventory.LightHousingUnits - lightLost);
                        report.LightHousingDestroyed = lightLost;
                    }

                    double defFoodRem = Math.Max(0, defender.Food);
                    double burnedFood = defFoodRem * (0.35 * fDmg);
                    if (burnedFood > Epsilon && defFoodRem > Epsilon)
                    {
                        double bf = Numbers.Clamp(burnedFood / defFoodRem, 0, 1);
                        double bp = Math.Max(0, defender.PlantFood) * bf;
                        double ba = Math.Max(0, defender.AnimalFood) * bf;
                        double bq = Math.Max(0, defender.AquaticFood) * bf;
                        defender.PlantFood = Math.Max(0, defender.PlantFood - bp);
                        defender.AnimalFood = Math.Max(0, defender.AnimalFood - ba);
                        defender.AquaticFood = Math.Max(0, defender.AquaticFood - bq);
                        double actualBurned = bp + ba + bq;
                        report.FoodBurned = actualBurned;
                        if (record?.Demographics != null)
                        {
                            for (int i = 0; i < record.Demographics.Count; i++)
                                if (record.Demographics[i].Camp == defender.Id)
                                {
                                    record.Demographics[i].DiscardedInventory += actualBurned;
                                    break;
                                }
                        }
                    }

                    if (w.FixedHousing != null)
                    {
                        for (int i = 0; i < w.FixedHousing.Count; i++)
                        {
                            var fh = w.FixedHousing[i];
                            if (fh != null && fh.CampId == defender.Id && fh.Tile == defender.Tile && fh.Units > 0)
                            {
                                double lost = fh.Units * (0.45 * fDmg);
                                fh.Units = Math.Max(0, fh.Units - lost);
                                report.FixedHousingDestroyed += lost;
                            }
                        }
                    }

                    if (w.Fortifications != null && w.Fortifications.TryGetValue(defender.Tile, out var fSite)
                        && fSite != null && fSite.Camp == defender.Id && fSite.Capital > 0)
                    {
                        double fLost = fSite.Capital * (0.65 * fDmg);
                        fSite.Capital = Math.Max(0, fSite.Capital - fLost);
                        report.FortificationDestroyed = fLost;
                        if (defender.UseActiveFortification)
                        {
                            defender.ActiveFortificationCapital = Math.Max(0, defender.ActiveFortificationCapital - fLost);
                            if (defender.ActiveFortificationCapital <= SitePruneThreshold) defender.ActiveFortificationTier = 0;
                        }
                        if (fSite.Capital <= SitePruneThreshold)
                            w.Fortifications.Remove(defender.Tile);
                    }

                    if (w.Kilns != null && w.Kilns.TryGetValue(defender.Tile, out var kSite)
                        && kSite != null && kSite.Camp == defender.Id && kSite.Capacity > 0)
                    {
                        double kLost = kSite.Capacity * (0.35 * fDmg);
                        kSite.Capacity = Math.Max(0, kSite.Capacity - kLost);
                        report.KilnDestroyed = kLost;
                    }

                    if (w.Smelters != null && w.Smelters.TryGetValue(defender.Tile, out var sSite)
                        && sSite != null && sSite.Camp == defender.Id && sSite.Capacity > 0)
                    {
                        double sLost = sSite.Capacity * (0.35 * fDmg);
                        sSite.Capacity = Math.Max(0, sSite.Capacity - sLost);
                        report.SmelterDestroyed = sLost;
                    }

                    foreach (int tId in w.Map.Radius(defender.Tile, 1))
                    {
                        var tile = w.Tiles[tId];
                        if (tile != null && tile.CultivationOperator == defender.Id && tile.CultivationCapital > 0)
                        {
                            double cLost = tile.CultivationCapital * (0.30 * fDmg);
                            tile.CultivationCapital = Math.Max(0, tile.CultivationCapital - cLost);
                            tile.Cultivation = (float)CultivationEconomy.Intensity(w.Config, tile.CultivationCapital);
                            report.CultivationDisrupted += cLost;
                        }
                    }
                }
            }
            else if (r >= 0.35 && dt > 0)
            {
                // Close repulsed assault still inflicts light skirmish wear on defender walls.
                double fDmgSkirmish = Math.Min(ch.RaidMaxDestructionFraction, -PhysicalDemography.Expm1(-ch.RaidDestructionRatePerYear * 0.25 * dt));
                if (fDmgSkirmish > 0 && w.Fortifications != null && w.Fortifications.TryGetValue(defender.Tile, out var fSite)
                    && fSite != null && fSite.Camp == defender.Id && fSite.Capital > 0)
                {
                    double fLost = fSite.Capital * (0.15 * fDmgSkirmish);
                    fSite.Capital = Math.Max(0, fSite.Capital - fLost);
                    report.FortificationDestroyed = fLost;
                    if (fSite.Capital <= SitePruneThreshold)
                        w.Fortifications.Remove(defender.Tile);
                }
            }

            // Step 6: Conserved violent combat mortality rates routed via PhysicalDemography
            double eng = Numbers.Clamp(0.35 + 0.65 * Math.Min(r, 1.0 / Math.Max(0.25, r)), 0.35, 1.0);
            double d0 = ch.RaidBaseCombatMortalityRate;
            double dMax = ch.RaidMaxMortalityRate;
            double dAtt = Math.Min(dMax,
                d0 * eng * (1.0 / Math.Max(0.40, r))
                * (1.0 + 0.80 * Math.Max(0, fDef - 1.0))
                * (1.0 - 0.25 * covWepRA)
                * ((rA + lA) / Math.Max(1.0, (double)attacker.Population)));
            double dDef = Math.Min(dMax,
                d0 * eng * (Math.Min(2.5, r) / Math.Max(1.0, fDef))
                * (1.0 - 0.20 * covWepRD)
                * Math.Min(1.0, (2.0 * pAtt) / Math.Max(1.0, pDefUnfort)));

            attacker.PendingWarfareMortalityRate = Math.Min(dMax, NonNegativeFinite(attacker.PendingWarfareMortalityRate) + dAtt);
            defender.PendingWarfareMortalityRate = Math.Min(dMax, NonNegativeFinite(defender.PendingWarfareMortalityRate) + dDef);
            report.AttackerMortalityRate = dAtt;
            report.DefenderMortalityRate = dDef;

            // Step 6b: Combat weapon wear & exact 85% CopperIngots recasting
            double combatWearFrac = dt > 0 && ch.WeaponCombatWearPerYear > 0
                ? -PhysicalDemography.Expm1(-ch.WeaponCombatWearPerYear * dt) : 0;
            if (combatWearFrac > 0)
            {
                if (attacker.Inventory != null && attacker.Inventory.CopperWeapons > Epsilon)
                {
                    double engagedAtt = Math.Min(attacker.Inventory.CopperWeapons, rA * ch.WeaponsPerRetinue + 0.25 * lA);
                    report.AttackerIngotsRecovered = CopperEconomy.ApplyWeaponWear(w, attacker, engagedAtt * combatWearFrac, out double wornAtt);
                    report.AttackerWeaponsWorn = wornAtt;
                }
                if (defender.Inventory != null && defender.Inventory.CopperWeapons > Epsilon)
                {
                    double engagedDef = Math.Min(defender.Inventory.CopperWeapons, rD * ch.WeaponsPerRetinue + 0.25 * lD);
                    report.DefenderIngotsRecovered = CopperEconomy.ApplyWeaponWear(w, defender, engagedDef * combatWearFrac, out double wornDef);
                    report.DefenderWeaponsWorn = wornDef;
                }
            }

            AppendRaidReport(record, report);
            record?.Log("Raid: camp " + attacker.Id + " -> camp " + defender.Id + " (" + report.Status + ", r=" + r.ToString("F2") + ").");
            return report;
        }

        private static double LootPortableGood(Camp attacker, ref double defenderStock, ref double attackerStock,
            double frac, double unitWeight, ref double remainingCarry, CraftGood? storageGood)
        {
            if (!(remainingCarry > Epsilon) || !(defenderStock > Epsilon) || !(frac > 0)) return 0;
            double want = Math.Min(Math.Max(0, defenderStock) * frac, remainingCarry / unitWeight);
            if (storageGood.HasValue && attacker.GoodsStorage != null)
                want = attacker.GoodsStorage.Limit(attacker, storageGood.Value, want);
            if (!(want > Epsilon)) return 0;
            double actual = Math.Min(defenderStock, want);
            defenderStock = Math.Max(0, defenderStock - actual);
            attackerStock += actual;
            remainingCarry = Math.Max(0, remainingCarry - actual * unitWeight);
            return actual;
        }

        public static void ResolveRaids(WorldState w, IReadOnlyList<RaidPlan> plans, double years,
            TurnRecord record, List<PendingCapture> pendingCaptures, PolityPlan polities = null)
        {
            if (!Enabled(w) || w.Camps == null) return;
            var ch = w.Config.Chalcolithic;
            double dt = NonNegativeFinite(years);

            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            for (int i = 0; i < w.Camps.Count; i++)
                if (w.Camps[i] != null) campsById[w.Camps[i].Id] = w.Camps[i];

            var engagedCamps = new HashSet<int>();
            if (plans != null && plans.Count > 0)
            {
                var ordered = plans.Where(p => p != null)
                    .OrderBy(p => p.TargetCamp)
                    .ThenBy(p => p.AttackerCamp)
                    .ToArray();
                for (int i = 0; i < ordered.Length; i++)
                {
                    var plan = ordered[i];
                    campsById.TryGetValue(plan.AttackerCamp, out var att);
                    campsById.TryGetValue(plan.TargetCamp, out var def);
                    double alliedDefensePower = polities != null ? PolityWarfareSeam.AlliedDefensePowerFor(polities, plan.TargetCamp) : 0.0;
                    var report = ExecuteSingleRaid(w, att, def, plan, alliedDefensePower, dt, record, pendingCaptures);
                    if (report.Status != "Aborted" && report.Status != "Evaded")
                    {
                        engagedCamps.Add(plan.AttackerCamp);
                        engagedCamps.Add(plan.TargetCamp);
                    }
                }
            }

            // Peacetime Retinue drill/policing weapon wear (exact 85% CopperIngots recasting)
            double peaceWearFrac = dt > 0 && ch.WeaponPeacetimeWearPerYear > 0
                ? -PhysicalDemography.Expm1(-ch.WeaponPeacetimeWearPerYear * dt) : 0;
            if (peaceWearFrac > 0)
            {
                foreach (var c in w.Camps.OrderBy(x => x.Id))
                {
                    if (c == null || c.Population <= 0 || engagedCamps.Contains(c.Id)) continue;
                    if (c.Inventory == null || !(c.Inventory.CopperWeapons > Epsilon)) continue;
                    int retinue = c.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Retinue)) : 0;
                    if (retinue <= 0) continue;
                    double active = Math.Min(c.Inventory.CopperWeapons, retinue * ch.WeaponsPerRetinue);
                    CopperEconomy.ApplyWeaponWear(w, c, active * peaceWearFrac);
                }
            }
        }

        // Slice C Seam #4: Conserved livestock transfer (live herds for husbandry camps, carcass food otherwise).
        public static int TransferLivestock(WorldState w, Camp from, Camp to, int maxAnimals, TurnRecord record)
        {
            if (w?.Herds == null || from == null || to == null || from.Id == to.Id || maxAnimals <= 0)
                return 0;
            bool toHusbandry = CultivationEconomy.HusbandryEnabled(to);
            var herds = w.Herds.Where(h => h != null && h.DomesticCamp == from.Id && h.Animals > 0)
                .OrderBy(h => h.Id).ToArray();
            int remaining = maxAnimals;
            int totalMoved = 0;
            for (int i = 0; i < herds.Length && remaining > 0; i++)
            {
                var h = herds[i];
                int take = Math.Min(remaining, h.Animals);
                if (take <= 0) continue;
                if (toHusbandry)
                {
                    int moved = TransferHerdAnimals(w, h, to, take);
                    totalMoved += moved;
                    remaining -= moved;
                }
                else
                {
                    var species = w.Config.GetSpecies(h.Species);
                    h.Animals -= take;
                    to.AnimalFood += take * species.FoodYield;
                    totalMoved += take;
                    remaining -= take;
                }
            }
            if (totalMoved > 0)
                record?.Log("Livestock transfer: " + totalMoved + " animals from camp " + from.Id + " to camp " + to.Id + ".");
            return totalMoved;
        }

        private static int TransferHerdAnimals(WorldState w, Herd source, Camp receiver, int count)
        {
            if (source == null || receiver == null || count <= 0 || source.Animals <= 0) return 0;
            int take = Math.Min(count, source.Animals);
            source.Animals -= take;
            Herd dest = null;
            for (int i = 0; i < w.Herds.Count; i++)
            {
                var cand = w.Herds[i];
                if (cand != null && cand.DomesticCamp == receiver.Id && cand.Species == source.Species)
                {
                    if (dest == null || cand.Id < dest.Id) dest = cand;
                }
            }
            if (dest != null)
            {
                dest.Tile = receiver.Tile;
                dest.Animals += take;
            }
            else
            {
                var species = w.Config.GetSpecies(source.Species);
                w.Herds.Add(new Herd
                {
                    Id = w.NextId++,
                    Tile = receiver.Tile,
                    Animals = take,
                    Capacity = Math.Max(species.MaximumAnimals, species.MaximumHerdSize),
                    DomesticCamp = receiver.Id,
                    OwnerSociety = receiver.SocietyId,
                    Species = source.Species,
                    LastNutrition = 1,
                    LastFoodNutrition = 1,
                    LastWaterNutrition = 1,
                    ManagementFulfillment = 1,
                    NutritionInitialized = true
                });
            }
            return take;
        }

        // ---- Post-Demography Captive Commit & Close Pass ----
        public static void CommitPostDemography(WorldState w, IReadOnlyList<PendingCapture> pendingCaptures,
            double years, TurnRecord record)
        {
            if (!Enabled(w) || w.Camps == null) return;
            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            for (int i = 0; i < w.Camps.Count; i++)
                if (w.Camps[i] != null) campsById[w.Camps[i].Id] = w.Camps[i];

            // 1. Commit deferred raid captures from surviving defenders to surviving attackers
            if (pendingCaptures != null && pendingCaptures.Count > 0)
            {
                var ordered = pendingCaptures.Where(p => p != null && p.DesiredCaptures > 0)
                    .OrderBy(p => p.DefenderCamp)
                    .ThenBy(p => p.AttackerCamp)
                    .ToArray();
                for (int i = 0; i < ordered.Length; i++)
                {
                    var pc = ordered[i];
                    if (!campsById.TryGetValue(pc.AttackerCamp, out var att) || att.Population <= 0) continue;
                    if (!campsById.TryGetValue(pc.DefenderCamp, out var def) || def.Population <= 0) continue;
                    int floor = pc.ForceRatio > 3.5 ? 0 : Math.Min(w.Config.MinimumCamp, def.Population);
                    int avail = Math.Max(0, def.Population - floor);
                    int take = Math.Min(pc.DesiredCaptures, avail);
                    if (take <= 0) continue;
                    int taken = TransferPeopleInternal(w, def, att, take, false, true, true, record, "RaidCapture");
                    if (pc.Report != null) pc.Report.CaptivesTaken += taken;
                }
            }

            // 2. Collect defender breach severity from this turn's raids for shock-flight
            Dictionary<int, double> defenderBreach = null;
            if (record?.Raids != null && record.Raids.Count > 0)
            {
                defenderBreach = new Dictionary<int, double>();
                for (int i = 0; i < record.Raids.Count; i++)
                {
                    var rr = record.Raids[i];
                    if (rr == null || !(rr.BreachIntensity > 0)) continue;
                    defenderBreach.TryGetValue(rr.Defender, out double prior);
                    if (rr.BreachIntensity > prior) defenderBreach[rr.Defender] = rr.BreachIntensity;
                }
            }

            // 3. Resolve dt-invariant captive escapes and generational assimilation
            ResolveCaptiveEscapesAndAssimilation(w, years, record, defenderBreach);

            // 4. Release sites & clear transient state for depopulated camps
            for (int i = 0; i < w.Camps.Count; i++)
            {
                var c = w.Camps[i];
                if (c == null) continue;
                c.MobilizedMilitia = 0;
                c.UseActiveFortification = false;
                c.PendingWarfareMortalityRate = 0;
                if (c.Population <= 0)
                {
                    ReleaseAbandoned(w, c);
                    CopperEconomy.ReleaseAbandoned(w, c);
                    c.Captives = 0;
                    c.CaptiveAssimilationRemainder = 0;
                    c.CaptiveEscapeRemainder = 0;
                    c.CaptiveOrigins = null;
                }
            }
        }

        // Single-pass local index for O(C * K_con) MartialEthos environmental drivers.
        // Uses lazy single-source flat-scratch overland BFS (<= 1 per camp) and zero per-contact allocations.
        private sealed class WarfareLocalIndex
        {
            private readonly WorldState world;
            private readonly SimulationConfig cfg;
            private readonly TradeCorridorIndex corridors;
            private readonly Dictionary<int, long> animalsByCamp = new Dictionary<int, long>();
            private readonly Dictionary<int, double> canalSegmentsByOp = new Dictionary<int, double>();
            private readonly bool politiesEnabled;
            private readonly Dictionary<int, int> confIdByCamp;
            private readonly Dictionary<int, int> overlordByCamp;
            private readonly HashSet<int> peacefulPolityCamps;

            internal WarfareLocalIndex(WorldState world)
            {
                this.world = world;
                cfg = world.Config;
                corridors = TradeCorridorIndex.For(world);
                if (world.Herds != null)
                {
                    for (int i = 0; i < world.Herds.Count; i++)
                    {
                        var h = world.Herds[i];
                        if (h == null || h.DomesticCamp < 0 || h.Animals <= 0) continue;
                        animalsByCamp[h.DomesticCamp] = (animalsByCamp.TryGetValue(h.DomesticCamp, out long prior) ? prior : 0L) + h.Animals;
                    }
                }
                if (world.Canals != null)
                {
                    for (int i = 0; i < world.Canals.Count; i++)
                    {
                        var seg = world.Canals[i];
                        if (seg == null || seg.Operator < 0) continue;
                        double built = ClampFinite(seg.Construction, 0, 1);
                        if (!(built > 0)) continue;
                        canalSegmentsByOp[seg.Operator] = (canalSegmentsByOp.TryGetValue(seg.Operator, out double prior) ? prior : 0) + built;
                    }
                }
                politiesEnabled = PolityEconomy.Enabled(world);
                if (politiesEnabled && world.Polities != null)
                {
                    if (world.Polities.Confederacies != null && world.Polities.Confederacies.Count > 0)
                    {
                        confIdByCamp = new Dictionary<int, int>();
                        peacefulPolityCamps = new HashSet<int>();
                        for (int i = 0; i < world.Polities.Confederacies.Count; i++)
                        {
                            var league = world.Polities.Confederacies[i];
                            if (league?.Members == null) continue;
                            for (int j = 0; j < league.Members.Count; j++)
                            {
                                int m = league.Members[j];
                                confIdByCamp[m] = league.Id;
                                peacefulPolityCamps.Add(m);
                            }
                        }
                    }
                    if (world.Polities.Pacts != null && world.Polities.Pacts.Count > 0)
                    {
                        overlordByCamp = new Dictionary<int, int>(world.Polities.Pacts.Count);
                        for (int i = 0; i < world.Polities.Pacts.Count; i++)
                        {
                            var p = world.Polities.Pacts[i];
                            if (p == null) continue;
                            overlordByCamp[p.SubordinateCamp] = p.OverlordCamp;
                            if (p.Kind == PactKind.PatronClient || p.Kind == PactKind.DirectAnnexed)
                            {
                                peacefulPolityCamps ??= new HashSet<int>();
                                peacefulPolityCamps.Add(p.OverlordCamp);
                                peacefulPolityCamps.Add(p.SubordinateCamp);
                            }
                        }
                    }
                }
            }

            private bool IsPolityAlly(int a, int b)
            {
                if (!politiesEnabled) return false;
                if (confIdByCamp != null
                    && confIdByCamp.TryGetValue(a, out int ca)
                    && confIdByCamp.TryGetValue(b, out int cb)
                    && ca == cb)
                    return true;
                if (overlordByCamp != null)
                {
                    bool aHasOv = overlordByCamp.TryGetValue(a, out int ovA);
                    bool bHasOv = overlordByCamp.TryGetValue(b, out int ovB);
                    if (aHasOv && ovA == b) return true;
                    if (bHasOv && ovB == a) return true;
                    if (aHasOv && bHasOv && ovA == ovB) return true;
                }
                return false;
            }

            internal double Evaluate(Camp c)
            {
                if (c == null || c.Population <= 0 || world.Tiles == null || c.Tile < 0 || c.Tile >= world.Tiles.Length)
                    return 0;

                var ch = cfg.Chalcolithic;
                var map = world.Map;
                var tiles = world.Tiles;
                int tileCount = tiles.Length;
                int fromTile = c.Tile;
                double pop = Math.Max(1.0, (double)c.Population);
                double raidExp = ClampFinite(c.RecentRaidExposure, 0, 1);

                // Driver 1: Chronic Raid Exposure & Frontier Threat (E_threat in [0, 1])
                int ownMilBand = ComputeMilitaryBand(world, c);
                bool sailing = FishingEconomy.SailingEnabled(world, c);
                int baseRange = ch.BaseRaidRange;
                int riverMax = baseRange + ch.RiverRaidRangeBonus;
                int sailingMax = sailing ? baseRange + ch.SailingRaidRangeBonus : baseRange;
                int maxHex = Math.Max(riverMax, sailingMax);
                double predSum = 0;
                double targetTemptation = 0;
                var contacts = c.People?.Memory?.Contacts;
                if (contacts != null && contacts.Count > 0)
                {
                    OverlandScratch scratch = null;
                    bool builtOverland = false;
                    for (int i = 0; i < contacts.Count; i++)
                    {
                        var k = contacts[i];
                        if (k == null || k.Moved || k.Tile < 0 || k.Tile >= tileCount) continue;
                        if (k.Camp == c.Id || k.Owner == c.Player) continue;
                        int hexDist = map.Distance(fromTile, k.Tile);
                        if (hexDist > maxHex) continue;

                        bool reachable = false;
                        if (hexDist == 0)
                        {
                            reachable = true;
                        }
                        else if ((hexDist <= riverMax && corridors.SameRiverBasin(fromTile, k.Tile))
                            || (sailing && hexDist <= sailingMax && corridors.SharesSeaComponent(fromTile, k.Tile)))
                        {
                            reachable = true;
                        }
                        else if (hexDist <= baseRange)
                        {
                            if (hexDist == 1 && tiles[fromTile].TraversableLand && tiles[k.Tile].TraversableLand)
                            {
                                reachable = true;
                            }
                            else
                            {
                                if (!builtOverland)
                                {
                                    scratch = GetOverlandScratch();
                                    scratch.BuildReachable(world, fromTile, baseRange);
                                    builtOverland = true;
                                }
                                reachable = scratch.IsMarked(k.Tile);
                            }
                        }
                        if (!reachable) continue;

                        if (!IsPolityAlly(c.Id, k.Camp))
                        {
                            double strongerThreat = k.MilitaryBand > ownMilBand
                                ? (politiesEnabled && k.PredatorBand == 0 ? 0.10 : 0.25)
                                : 0.0;
                            predSum += 0.50 * (Numbers.Clamp(k.PredatorBand, 0, 3) / 3.0) + strongerThreat;
                            if (k.FortificationBand == 0)
                            {
                                if (k.WealthBand >= 3) targetTemptation += 1.0;
                                else if (k.WealthBand == 2) targetTemptation += 0.45;
                            }
                        }
                    }
                }
                double predatorNear = Numbers.Clamp(predSum / 1.5, 0, 1);
                double eThreat = Numbers.Clamp(0.65 * raidExp + 0.35 * predatorNear, 0, 1);

                // Driver 2: Ecological & Sunk-Capital Structure (E_eco in [-1, +1])
                animalsByCamp.TryGetValue(c.Id, out long animals);
                double herdRatio = Numbers.Clamp(animals / (pop * 1.5), 0, 1);

                double fixedPeople = NonNegativeFinite(NeolithicProduction.FixedHousingAt(world, c, world.Days) * cfg.Neolithic.HousingPeoplePerUnit);
                double lightPeople = NonNegativeFinite((c.Inventory?.LightHousingUnits ?? 0) * cfg.Neolithic.LightHousingPeoplePerUnit);
                double hDenom = fixedPeople + lightPeople + 2.0 * animals + 0.50 * pop;
                double hFixed = ClampFinite(fixedPeople / Math.Max(1e-9, hDenom), 0, 1);

                double sumE = 0;
                var homeTile = tiles[fromTile];
                if (homeTile != null && CultivationEconomy.Cultivable(homeTile) && homeTile.CultivationOperator == c.Id)
                    sumE = NonNegativeFinite(sumE + NonNegativeFinite(homeTile.CultivationCapital));
                for (int dir = 0; dir < 6; dir++)
                {
                    int nb = map.Neighbor(fromTile, dir);
                    if (nb < 0) continue;
                    var tile = tiles[nb];
                    if (tile != null && CultivationEconomy.Cultivable(tile) && tile.CultivationOperator == c.Id)
                        sumE = NonNegativeFinite(sumE + NonNegativeFinite(tile.CultivationCapital));
                }
                canalSegmentsByOp.TryGetValue(c.Id, out double canalSegments);
                double siteInfra = (KilnEconomy.Capacity(world, c, world.Days) > SitePruneThreshold ? 0.5 : 0.0)
                                 + (CopperEconomy.SmelterCapacity(world, c, world.Days) > SitePruneThreshold ? 0.5 : 0.0);
                double cInfra = Numbers.Clamp((canalSegments + 0.20 * sumE + siteInfra) / 4.0, 0, 1);
                double cSunk = 0.45 * hFixed + 0.55 * cInfra;

                double reliefPush = homeTile.Relief >= Relief.Mountain ? 0.65
                    : homeTile.Relief == Relief.Highland ? 0.50
                    : homeTile.Relief == Relief.Hills ? 0.25 : 0.0;
                double temptation = Numbers.Clamp(targetTemptation / 2.0, 0, 1);
                double mobileBonus = !c.IsVillage ? 0.22 * (1.0 - cSunk) : 0.0;
                double tradeVol = NonNegativeFinite(c.RecentTradeVolume);
                double tradeAct = tradeVol / (tradeVol + 0.12 * Math.Max(50.0, pop));
                double peace = 1.0 - raidExp;
                double herdWeight = politiesEnabled && c.IsVillage && homeTile.Relief == Relief.Lowland ? 0.35 : 0.70;
                double polityPeacePull = politiesEnabled && raidExp < 0.05 && ClampFinite(c.PredatorReputation, 0, 1) < 0.15
                    && peacefulPolityCamps != null && peacefulPolityCamps.Contains(c.Id)
                    ? 0.14 * peace * Math.Min(1.0, tradeAct / 0.22)
                    : 0.0;
                double eEco = Numbers.Clamp(
                    herdWeight * herdRatio * (1.0 - 0.40 * cSunk)
                    + 0.45 * reliefPush
                    + 0.45 * temptation * (1.0 - 0.55 * cSunk)
                    + mobileBonus
                    - 0.72 * tradeAct
                    - 0.55 * cSunk * peace
                    - polityPeacePull, -1, 1);

                // Driver 3: Military Institutions & Lived History (E_inst in [-1, +1])
                int retinue = c.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Retinue)) : 0;
                double retinueShare = Numbers.Clamp(retinue / (pop * 0.12), 0, 1);
                double captiveShare = Numbers.Clamp(Math.Max(0, c.Captives) / (pop * 0.20), 0, 1);
                double victoryBias = ClampFinite(c.RecentMilitaryOutcome, -1, 1);
                double coop = CivicCooperation.Signals(c).cooperation;
                double eInst = Numbers.Clamp(
                    0.42 * retinueShare
                    + 0.35 * captiveShare
                    + 0.32 * victoryBias
                    - 1.50 * coop, -1, 1);

                // Combined Environmental Attractor M_env in [-1, +1] (grounded in local threat, ecology, trade & institutions).
                return Numbers.Clamp(
                    0.45 * eThreat
                    + 0.45 * eEco
                    + 0.28 * eInst, -1, 1);
            }
        }

        public static double EvaluateEnvironmentalMartialEthos(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Population <= 0) return 0;
            return new WarfareLocalIndex(w).Evaluate(c);
        }

        // Runs in Pass 5 right after CivicGovernance.Close(w, record, horizon.Years).
        public static void Close(WorldState w, TurnRecord record, double horizonYears)
        {
            if (!Enabled(w) || w.Camps == null) return;
            var ch = w.Config.Chalcolithic;
            double dt = NonNegativeFinite(horizonYears);
            double refYears = Math.Max(1.0, w.Config.Neolithic.ReferenceTurnYears);
            double rate = ch.RaidExposureRelaxationRate;

            // 1. Aggregate turn raid signals from TurnRecord.Raids
            var raidExpByCamp = new Dictionary<int, double>();
            var predStepByCamp = new Dictionary<int, double>();
            var outcomeSumByCamp = new Dictionary<int, double>();
            var outcomeCountByCamp = new Dictionary<int, int>();

            if (record?.Raids != null)
            {
                for (int i = 0; i < record.Raids.Count; i++)
                {
                    var rr = record.Raids[i];
                    if (rr == null || rr.Status == "Aborted") continue;

                    double breach = ClampFinite(rr.BreachIntensity, 0, 1);
                    double attExp = rr.Status == "Evaded" ? 0.35 : (0.55 + 0.45 * breach);
                    raidExpByCamp[rr.Attacker] = Math.Max(raidExpByCamp.TryGetValue(rr.Attacker, out double pa) ? pa : 0, attExp);

                    double predStep = rr.Status == "Sacked" ? 0.65 : rr.Status == "Raided" ? 0.50 : 0.35;
                    predStepByCamp[rr.Attacker] = Math.Max(predStepByCamp.TryGetValue(rr.Attacker, out double pp) ? pp : 0, predStep);

                    double attOutcome = (rr.Status == "Sacked" || rr.Status == "Raided") ? 1.0
                        : rr.Status == "Repulsed" ? -0.7 : -0.2;
                    outcomeSumByCamp[rr.Attacker] = (outcomeSumByCamp.TryGetValue(rr.Attacker, out double osa) ? osa : 0) + attOutcome;
                    outcomeCountByCamp[rr.Attacker] = (outcomeCountByCamp.TryGetValue(rr.Attacker, out int oca) ? oca : 0) + 1;

                    if (rr.Status != "Evaded")
                    {
                        double defExp = 0.55 + 0.45 * breach;
                        raidExpByCamp[rr.Defender] = Math.Max(raidExpByCamp.TryGetValue(rr.Defender, out double pd) ? pd : 0, defExp);

                        double defOutcome = rr.Status == "Repulsed" ? 0.7
                            : rr.Status == "Sacked" ? -0.8 : -0.4;
                        outcomeSumByCamp[rr.Defender] = (outcomeSumByCamp.TryGetValue(rr.Defender, out double osd) ? osd : 0) + defOutcome;
                        outcomeCountByCamp[rr.Defender] = (outcomeCountByCamp.TryGetValue(rr.Defender, out int ocd) ? ocd : 0) + 1;
                    }
                }
            }

            // 2. Relax EMAs & apply turn raid shocks in canonical camp-ID order
            var campsById = new Dictionary<int, Camp>(w.Camps.Count);
            double horizonWeight = dt > 0 ? Math.Min(1.0, dt / refYears + 0.5 * (1.0 - Math.Min(1.0, dt / refYears))) : 0;
            foreach (var c in w.Camps.OrderBy(x => x.Id))
            {
                if (c == null) continue;
                campsById[c.Id] = c;
                if (c.Population <= 0) continue;

                double expDecayed = CivicGovernance.Relax(ClampFinite(c.RecentRaidExposure, 0, 1), 0, rate, dt);
                if (raidExpByCamp.TryGetValue(c.Id, out double expSig))
                    c.RecentRaidExposure = Numbers.Clamp(expDecayed + Math.Min(0.90, expSig) * horizonWeight, 0, 1);
                else
                    c.RecentRaidExposure = Numbers.Clamp(expDecayed, 0, 1);

                double predDecayed = CivicGovernance.Relax(ClampFinite(c.PredatorReputation, 0, 1), 0, rate, dt);
                if (predStepByCamp.TryGetValue(c.Id, out double predStep))
                    c.PredatorReputation = Numbers.Clamp(predDecayed + predStep * (1.0 - predDecayed), 0, 1);
                else
                    c.PredatorReputation = Numbers.Clamp(predDecayed, 0, 1);

                double outDecayed = CivicGovernance.Relax(ClampFinite(c.RecentMilitaryOutcome, -1, 1), 0, rate, dt);
                if (outcomeCountByCamp.TryGetValue(c.Id, out int oc) && oc > 0)
                {
                    double meanOutcome = outcomeSumByCamp[c.Id] / oc;
                    c.RecentMilitaryOutcome = ClampFinite(outDecayed + 0.50 * (meanOutcome - outDecayed), -1, 1);
                }
                else
                {
                    c.RecentMilitaryOutcome = ClampFinite(outDecayed, -1, 1);
                }

                c.PatronReputation = Numbers.Clamp(CivicGovernance.Relax(ClampFinite(c.PatronReputation, 0, 1), 0, rate, dt), 0, 1);
            }

            // 3. Evaluate local M_env and advance MartialEthos via semigroup-exact reversible hysteresis ODE
            var localIndex = new WarfareLocalIndex(w);
            foreach (var c in w.Camps.OrderBy(x => x.Id))
            {
                if (c == null || c.Population <= 0) continue;
                double mEnv = localIndex.Evaluate(c);
                c.LastEnvironmentalMartialEthos = mEnv;
                double target = TargetMartialEthos(w.Config, mEnv, c.MartialFocus);
                c.CivicMartialEthos = AdvanceMartialEthos(w.Config, c.CivicMartialEthos, target, dt);
            }

            // 4. Release dead/moved camp fortifications and prune decayed sites below threshold
            if (w.Fortifications != null && w.Fortifications.Count > 0)
            {
                List<int> toRemove = null;
                foreach (var pair in w.Fortifications)
                {
                    var site = pair.Value;
                    if (site == null)
                    {
                        toRemove ??= new List<int>();
                        toRemove.Add(pair.Key);
                        continue;
                    }
                    if (site.Camp >= 0 && (!campsById.TryGetValue(site.Camp, out var owner) || owner.Population <= 0 || owner.Tile != site.Tile))
                        site.Camp = -1;
                    double elapsedYears = Math.Max(0, w.Days - site.LastUpdatedDays) / w.Config.DaysPerYear;
                    double projected = CivicGovernance.RetainCapital(site.Capital, FortificationDecayRate(w.Config, site.Tier), elapsedYears, 0);
                    if (site.Tier <= 0 || projected <= SitePruneThreshold)
                    {
                        toRemove ??= new List<int>();
                        toRemove.Add(pair.Key);
                    }
                }
                if (toRemove != null)
                {
                    for (int i = 0; i < toRemove.Count; i++)
                        w.Fortifications.Remove(toRemove[i]);
                }
            }
        }

        // ---- Dated Qualitative Intelligence Bands (Observation-Safe; Never Leaks Raw M or Exact Stocks) ----
        public static int ComputeSizeBand(Camp c)
        {
            if (c == null || c.Population <= 0) return 0;
            if (c.Population < 40) return 1;
            if (c.Population < 150) return 2;
            if (c.Population < 500) return 3;
            if (c.Population < 1500) return 4;
            if (c.Population < 4000) return 5;
            if (c.Population < 10000) return 6;
            return 7;
        }

        public static int ComputeFortificationBand(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Population <= 0) return 0;
            double cap = FortificationCapital(w, c, w.Days, out int tier);
            if (tier <= 0 || !(cap > SitePruneThreshold)) return 0;
            if (tier >= 2 && FortificationCoverage(w, c, useActiveIfSet: false) >= 0.25) return 2;
            return 1;
        }

        public static int ComputeMilitaryBand(WorldState w, Camp c)
        {
            if (c == null || c.Population <= 0) return 0;
            int retinue = c.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Retinue)) : 0;
            double retFrac = retinue / Math.Max(1.0, (double)c.Population);
            double defPower = Enabled(w) ? DefensivePower(w, c) : 0;
            if (defPower >= 3000.0) return 7;
            if (defPower >= 1100.0) return 6;
            if (defPower >= 400.0) return 5;
            if (defPower >= 140.0 || (retinue >= 20 && retFrac >= 0.08)) return 4;
            if (defPower >= 65.0 || (retinue >= 8 && retFrac >= 0.05)) return 3;
            if (defPower >= 25.0 || retinue >= 2 || ComputeFortificationBand(w, c) >= 1) return 2;
            return 1;
        }

        public static int ComputeCopperArmingBand(WorldState w, Camp c)
        {
            if (!Enabled(w) || c?.Inventory == null) return 0;
            double wep = NonNegativeFinite(c.Inventory.CopperWeapons);
            if (!(wep >= 0.5)) return 0;
            int retinue = c.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Retinue)) : 0;
            double needed = Math.Max(4.0, retinue * w.Config.Chalcolithic.WeaponsPerRetinue);
            return wep >= 0.65 * needed ? 2 : 1;
        }

        public static int ComputeWealthBand(WorldState w, Camp c, int? domesticAnimals = null)
        {
            if (w == null || c == null || c.Population <= 0) return 0;
            double pop = Math.Max(1.0, (double)c.Population);
            double foodPerYr = Math.Max(1.0, PhysicalDemography.FoodPerPersonYear(w.Config));
            double foodYr = Math.Max(0, c.Food) / (pop * foodPerYr);
            int animals = domesticAnimals ?? 0;
            if (!domesticAnimals.HasValue && w.Herds != null)
            {
                for (int i = 0; i < w.Herds.Count; i++)
                {
                    var h = w.Herds[i];
                    if (h != null && h.DomesticCamp == c.Id && h.Animals > 0)
                        animals += h.Animals;
                }
            }
            var inv = c.Inventory;
            double goodsScore = inv == null ? 0 :
                (Math.Max(0, inv.CopperIngots) + Math.Max(0, inv.CopperTools) + Math.Max(0, inv.CopperWeapons)) * 2.0
                + (Math.Max(0, inv.Cloth) + Math.Max(0, inv.AnimalFabric)) * 0.25
                + Math.Max(0, inv.Pots) * 0.50;
            double wealth = foodYr * 0.40 + (goodsScore + animals * 0.50) / pop;
            if (wealth >= 2.2) return 4;
            if (wealth >= 1.1) return 3;
            if (wealth >= 0.45) return 2;
            return 1;
        }

        public static int ComputePredatorBand(Camp c)
        {
            double p = ClampFinite(c?.PredatorReputation ?? 0, 0, 1);
            if (p >= 0.65) return 3;
            if (p >= 0.35) return 2;
            if (p >= 0.15) return 1;
            return 0;
        }

        public static int ComputePatronBand(Camp c)
        {
            double p = ClampFinite(c?.PatronReputation ?? 0, 0, 1);
            if (p >= 0.55) return 2;
            if (p >= 0.20) return 1;
            return 0;
        }

        public static void PopulateIntel(WorldState w, SettlementContact contact, Camp target, int turn,
            bool includeMilitary = true, bool includeFortificationAndCopper = true, int? domesticAnimals = null)
        {
            if (!Enabled(w) || contact == null || target == null || target.Population <= 0) return;
            contact.IntelTurn = turn;
            contact.SizeBand = ComputeSizeBand(target);
            contact.WealthBand = ComputeWealthBand(w, target, domesticAnimals);
            contact.PredatorBand = ComputePredatorBand(target);
            contact.PatronBand = ComputePatronBand(target);
            if (includeFortificationAndCopper)
            {
                contact.FortificationBand = ComputeFortificationBand(w, target);
                contact.CopperArmingBand = ComputeCopperArmingBand(w, target);
            }
            if (includeMilitary)
            {
                contact.MilitaryBand = ComputeMilitaryBand(w, target);
            }
        }

        // ---- Validation & Invariants (SaveCodec & TurnResolver.Invariants) ----
        internal static void ValidateFortifications(WorldState w)
        {
            if (w?.Fortifications == null) return;
            int tileCount = w.Tiles != null ? w.Tiles.Length : w.Config.Width * w.Config.Height;
            foreach (var pair in w.Fortifications)
            {
                var s = pair.Value;
                if (s == null || pair.Key != s.Tile || s.Tile < 0 || s.Tile >= tileCount || s.Camp < -1
                    || s.Tier < 1 || s.Tier > 2
                    || !FiniteNonNegative(s.Capital)
                    || !FiniteNonNegative(s.LastUpdatedDays) || s.LastUpdatedDays > w.Days + 1e-6)
                    throw new ArgumentException("Invalid fortification site.");
            }
        }

        public static void Validate(WorldState w)
        {
            if (w == null) return;
            ValidateFortifications(w);
            if (w.Camps != null)
            {
                for (int i = 0; i < w.Camps.Count; i++)
                    if (!IsValidCampWarfare(w.Camps[i], out string message))
                        throw new InvalidOperationException(message);
            }
            if (w.Societies != null)
            {
                for (int i = 0; i < w.Societies.Count; i++)
                    if (!IsValidSocietyWarfare(w.Societies[i], out string message))
                        throw new InvalidOperationException(message);
            }
        }

        internal static void ValidateLoadedCamp(Camp c)
        {
            if (!IsValidCampWarfare(c, out string message))
                throw new InvalidDataException(message);
        }

        internal static void ValidateLoadedSociety(Society s)
        {
            if (!IsValidSocietyWarfare(s, out string message))
                throw new InvalidDataException(message);
        }

        private static bool IsValidCampWarfare(Camp c, out string message)
        {
            if (c == null) { message = "Missing camp."; return false; }
            if (!FiniteInRange(c.CivicMartialEthos, -1, 1)
                || !FiniteInRange(c.LastEnvironmentalMartialEthos, -1, 1)
                || !Enum.IsDefined(typeof(MartialFocus), c.MartialFocus)
                || !Enum.IsDefined(typeof(SecurityPosture), c.SecurityPosture)
                || !FiniteInRange(c.RecentRaidExposure, 0, 1)
                || !FiniteInRange(c.RecentMilitaryOutcome, -1, 1)
                || !FiniteInRange(c.PredatorReputation, 0, 1)
                || !FiniteInRange(c.PatronReputation, 0, 1)
                || c.Captives < 0 || c.Captives > Math.Max(0, c.Population)
                || !FiniteNonNegative(c.CaptiveAssimilationRemainder)
                || !FiniteNonNegative(c.CaptiveEscapeRemainder))
            {
                message = "Invalid camp warfare, captive or martial ethos state.";
                return false;
            }
            if (c.CaptiveOrigins != null)
            {
                if (c.CaptiveOrigins.Count > MaxCaptiveOrigins)
                {
                    message = "CaptiveOrigins exceeds maximum bound.";
                    return false;
                }
                int sum = 0;
                var seen = new HashSet<int>();
                for (int i = 0; i < c.CaptiveOrigins.Count; i++)
                {
                    var o = c.CaptiveOrigins[i];
                    if (o == null || o.OriginCamp < 0 || o.Count <= 0 || !seen.Add(o.OriginCamp))
                    {
                        message = "Invalid CaptiveOrigins entry.";
                        return false;
                    }
                    sum += o.Count;
                }
                if (sum > c.Captives)
                {
                    message = "CaptiveOrigins sum exceeds camp captives.";
                    return false;
                }
            }
            if (c.Captives > 0 && c.Workforce != null)
            {
                int freeOnly = Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Steward))
                             + Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Retinue));
                if (freeOnly > FreePopulation(c))
                {
                    message = "Free-only workforce roles exceed camp free population.";
                    return false;
                }
            }
            message = null;
            return true;
        }

        private static bool IsValidSocietyWarfare(Society s, out string message)
        {
            if (s == null) { message = "Missing society."; return false; }
            var contacts = s.Memory?.Contacts;
            if (contacts != null)
            {
                for (int i = 0; i < contacts.Count; i++)
                {
                    var k = contacts[i];
                    if (k == null) continue;
                    if (k.IntelTurn < 0
                        || k.SizeBand < 0 || k.SizeBand > 7
                        || k.FortificationBand < 0 || k.FortificationBand > 2
                        || k.MilitaryBand < 0 || k.MilitaryBand > 7
                        || k.CopperArmingBand < 0 || k.CopperArmingBand > 2
                        || k.WealthBand < 0 || k.WealthBand > 4
                        || k.PredatorBand < 0 || k.PredatorBand > 3
                        || k.PatronBand < 0 || k.PatronBand > 2
                        || k.PolityId < 0)
                    {
                        message = "Invalid settlement contact qualitative intel band.";
                        return false;
                    }
                }
            }
            message = null;
            return true;
        }

        // ---- Internal Utilities ----
        private static void AppendRaidReport(TurnRecord record, RaidReport report)
        {
            if (record == null || report == null) return;
            record.Raids ??= new List<RaidReport>();
            record.Raids.Add(report);
        }

        private static int DeterministicCount(double expected, int seed, int stream, int entityKey, int turn)
        {
            if (!(expected > 0) || double.IsNaN(expected) || double.IsInfinity(expected)) return 0;
            int whole = (int)Math.Floor(expected);
            double rem = expected - whole;
            if (!(rem > 1e-12)) return whole;
            double u = Numbers.Random(seed, stream, entityKey, turn);
            return whole + (u < rem ? 1 : 0);
        }

        private static double ClampFinite(double v, double lo, double hi)
            => double.IsNaN(v) ? 0 : (double.IsInfinity(v) ? (v > 0 ? hi : lo) : Numbers.Clamp(v, lo, hi));

        private static double NonNegativeFinite(double v)
            => double.IsNaN(v) || v <= 0 ? 0 : (double.IsInfinity(v) ? double.MaxValue : v);

        private static bool FiniteInRange(double v, double lo, double hi)
            => !double.IsNaN(v) && !double.IsInfinity(v) && v >= lo && v <= hi;

        private static bool FiniteNonNegative(double v)
            => !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0;
    }
}
