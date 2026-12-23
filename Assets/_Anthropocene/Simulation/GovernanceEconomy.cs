using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Anthropocene.Simulation
{
    // Transient computed capital governance metrics (zero heap allocations).
    public readonly struct CapitalGovernanceMetrics
    {
        public readonly double BandwidthCapacity;
        public readonly double BandwidthLoad;
        public readonly double OverextensionRatio;
        public readonly double EnforcementEfficacy;
        public readonly double InstitutionalDurability;
        public readonly double TradeSignalFactor;
        public readonly int SubordinateCount;
        public readonly int IntegratedCount;
        public readonly int DesiredPoliticalStewards;

        public CapitalGovernanceMetrics(
            double bandwidthCapacity,
            double bandwidthLoad,
            double overextensionRatio,
            double enforcementEfficacy,
            double institutionalDurability,
            double tradeSignalFactor,
            int subordinateCount,
            int integratedCount,
            int desiredPoliticalStewards)
        {
            BandwidthCapacity = bandwidthCapacity;
            BandwidthLoad = bandwidthLoad;
            OverextensionRatio = overextensionRatio;
            EnforcementEfficacy = enforcementEfficacy;
            InstitutionalDurability = institutionalDurability;
            TradeSignalFactor = tradeSignalFactor;
            SubordinateCount = subordinateCount;
            IntegratedCount = integratedCount;
            DesiredPoliticalStewards = desiredPoliticalStewards;
        }

        public static readonly CapitalGovernanceMetrics Empty = new CapitalGovernanceMetrics(0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0, 0, 0);
    }

    // Chalcolithic Slice D core governance engine: physical Steward administrative bandwidth (zero mana),
    // corridor-aware cost hierarchy & overextension feedback, direct subordinate directives, civic-gated
    // Direct Annexation, conserved Forced Nucleation (synoecism), dt-invariant generational cycling with
    // institutional durability separation & cultural shock posture, and O(C) sparse capital validation.
    // See Docs/ChalcolithicSliceDContract.md (§2-§6).
    public static class GovernanceEconomy
    {
        public const int SuccessionStream = 810;
        public const int GovernancePolicyStream = 820;
        private const double Epsilon = 1e-12;
        private const double BandwidthDistanceCap = 24.0;
        // C1 concave saturation for domestic civic Stewards: preserves exact linear small-village
        // scaling below DomesticStewardLinearKnee while preventing 1,500-3,500-pop urban bureaus
        // from supplying unbounded free imperial bandwidth without dedicated extra political Stewards.
        private const double DomesticStewardLinearKnee = 4.5;
        private const double DomesticStewardSaturationHeadroom = 3.0;

        // ---- Feature Gates (§2.1) ----
        public static bool Enabled(SimulationConfig cfg)
            => cfg?.Chalcolithic != null
               && cfg.Chalcolithic.Enabled
               && cfg.Chalcolithic.WarfareEnabled
               && cfg.Chalcolithic.PolitiesEnabled
               && cfg.Chalcolithic.GovernanceEnabled;

        public static bool Enabled(WorldState w) => w != null && Enabled(w.Config);

        // ---- Corridor-Aware Governance Distance (reuses TradeCorridorIndex & WarfareEconomy TLS scratch) ----
        // River basin uses RiverTransportCostMultiplier (0.50x), Sailing sea uses SailingTransportCostMultiplier (0.45x),
        // overland uses WarfareEconomy ruggedness-weighted distance (short-circuiting water corridors first).
        public static double EffectiveDistance(WorldState w, Camp a, Camp b,
            out bool reachable, out bool sameRiver, out bool sameSea)
        {
            reachable = false;
            sameRiver = false;
            sameSea = false;
            if (w == null || a == null || b == null) return double.PositiveInfinity;
            bool sailing = FishingEconomy.SailingEnabled(w, a) || FishingEconomy.SailingEnabled(w, b);
            return EffectiveDistanceFromTiles(w, a.Tile, b.Tile, sailing, out reachable, out sameRiver, out sameSea);
        }

        public static double EffectiveDistanceFromTiles(WorldState w, int fromTile, int toTile, bool sailingEnabled,
            out bool reachable, out bool sameRiver, out bool sameSea)
        {
            reachable = false;
            sameRiver = false;
            sameSea = false;
            if (w?.Tiles == null || w.Config?.Chalcolithic == null || !WarfareEconomy.Enabled(w.Config))
                return double.PositiveInfinity;
            int n = w.Tiles.Length;
            if (fromTile < 0 || fromTile >= n || toTile < 0 || toTile >= n)
                return double.PositiveInfinity;
            if (fromTile == toTile)
            {
                reachable = true;
                return 0.0;
            }

            var ch = w.Config.Chalcolithic;
            int hexDist = w.Map.Distance(fromTile, toTile);
            var corridors = TradeCorridorIndex.For(w);

            int maxOverland = Math.Max(ch.BaseRaidRange, Math.Max(ch.WealthTributeOverlandRange, ch.ConfederacyBaseRange));
            int maxRiver = Math.Max(ch.BaseRaidRange + ch.RiverRaidRangeBonus,
                Math.Max(ch.WealthTributeOverlandRange, ch.ConfederacyBaseRange) + ch.RiverTradeRangeBonus);
            int maxSea = Math.Max(ch.BaseRaidRange + ch.SailingRaidRangeBonus,
                Math.Max(ch.WealthTributeOverlandRange, ch.ConfederacyBaseRange) + ch.SailingTradeRangeBonus);

            sameRiver = corridors != null && corridors.SameRiverBasin(fromTile, toTile) && hexDist <= maxRiver;
            sameSea = sailingEnabled && corridors != null && corridors.SharesSeaComponent(fromTile, toTile) && hexDist <= maxSea;
            if (sameRiver || sameSea)
            {
                double best = double.PositiveInfinity;
                if (sameRiver) best = Math.Min(best, hexDist * ch.RiverTransportCostMultiplier);
                if (sameSea) best = Math.Min(best, hexDist * ch.SailingTransportCostMultiplier);
                reachable = true;
                return best;
            }

            if (hexDist > maxOverland)
                return double.PositiveInfinity;

            if (hexDist <= ch.BaseRaidRange)
            {
                double raidDist = WarfareEconomy.EffectiveDistance(w, fromTile, toTile, false,
                    out bool raidReachable, out _, out _);
                if (raidReachable)
                {
                    reachable = true;
                    return raidDist;
                }
                // Within BaseRaidRange but blocked by terrain/water within BaseRaidRange steps;
                // allow longer overland detour only if maxOverland > BaseRaidRange.
                if (maxOverland <= ch.BaseRaidRange)
                    return double.PositiveInfinity;
            }

            double overland = WarfareEconomy.OverlandDistance(w, fromTile, toTile, maxOverland);
            if (double.IsInfinity(overland))
                return double.PositiveInfinity;

            reachable = true;
            return overland;
        }

        // ---- Physical Steward Administrative Bandwidth (§3.2 - Zero Mana, O(1) in dt) ----
        private static double SaturateDomesticStewards(double rawDomestic)
        {
            if (!(rawDomestic > 0.0)) return 0.0;
            if (rawDomestic <= DomesticStewardLinearKnee) return rawDomestic;
            double excess = rawDomestic - DomesticStewardLinearKnee;
            return DomesticStewardLinearKnee
                + DomesticStewardSaturationHeadroom * excess / (excess + DomesticStewardSaturationHeadroom);
        }

        private static double InvertSaturatedDomesticStewards(double targetDomesticEff)
        {
            if (!(targetDomesticEff > 0.0)) return 0.0;
            if (targetDomesticEff <= DomesticStewardLinearKnee) return targetDomesticEff;
            double maxEff = DomesticStewardLinearKnee + DomesticStewardSaturationHeadroom;
            if (targetDomesticEff >= maxEff - Epsilon) return double.PositiveInfinity;
            double excessEff = targetDomesticEff - DomesticStewardLinearKnee;
            return DomesticStewardLinearKnee
                + DomesticStewardSaturationHeadroom * excessEff / (DomesticStewardSaturationHeadroom - excessEff);
        }

        // Concavely saturated domestic civic Stewards + linear dedicated extra political Stewards (sTot - sDom).
        internal static double EffectiveStewards(SimulationConfig cfg, double totalStewards, double requiredDomesticStewards)
        {
            double sTot = NonNegativeFinite(totalStewards);
            if (!(sTot > Epsilon) || cfg?.Chalcolithic == null) return 0.0;
            var ch = cfg.Chalcolithic;
            double sDom = NonNegativeFinite(requiredDomesticStewards);
            double sDomUsed = Math.Min(sTot, sDom);
            double sCore = Math.Min(sDomUsed, ch.GovernanceDomesticStewardShare * sDom);
            double sDomFlex = Math.Max(0.0, sDomUsed - sCore);
            double sDomRaw = ch.GovernanceDomesticStewardSynergy * sCore + sDomFlex;
            double sDomEff = SaturateDomesticStewards(sDomRaw);
            double sPol = Math.Max(0.0, sTot - sDom);
            return sDomEff + sPol;
        }

        public static double EffectiveStewards(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Population <= 0 || !CivicGovernance.Enabled(w.Config))
                return 0.0;
            int sTot = c.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Steward)) : 0;
            double sDom = NonNegativeFinite(CivicGovernance.RequiredStewards(w, c));
            return EffectiveStewards(w.Config, sTot, sDom);
        }

        public static double BandwidthCapacity(WorldState w, Camp c)
        {
            if (!Enabled(w) || c == null || c.Population <= 0)
                return 0.0;
            var cfg = w.Config;
            var ch = cfg.Chalcolithic;

            double b0 = ch.GovernanceBaseBandwidth * Numbers.Clamp(c.Population / 80.0, 0.35, 1.25);
            if (!CivicGovernance.Enabled(cfg))
                return NonNegativeFinite(b0);

            int sTot = c.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(c, WorkforceRoles.Steward)) : 0;
            double sDom = NonNegativeFinite(CivicGovernance.RequiredStewards(w, c));
            double sEff = EffectiveStewards(cfg, sTot, sDom);
            if (!(sEff > Epsilon))
                return NonNegativeFinite(b0);

            double complexity = ClampFinite(c.CivicComplexity, 0.0, 1.0);
            double cov = 0.60 + 0.40 * ClampFinite(CivicGovernance.CivicCoverage(w, c), 0.0, 1.0);
            bool has3A = CivicGovernance.HasAccounting(w, c);
            double alignRaw = CivicGovernance.AlignmentFriction(w, c);
            double fAlign = Math.Sqrt(Math.Max(1.0, Finite(alignRaw) ? alignRaw : 1.0));
            double stewardFlow = ch.GovernanceBandwidthPerSteward
                * sEff
                * (1.0 + ch.GovernanceComplexityGain * complexity)
                * cov
                * ((has3A ? ch.GovernanceAccountingMultiplier : 1.0) / fAlign);

            return NonNegativeFinite(b0 + stewardFlow);
        }

        // ---- Bandwidth Cost Hierarchy (§3.3) ----
        public static double ConfederacyBandwidthCost(SimulationConfig cfg, int memberCount)
        {
            if (!Enabled(cfg) || memberCount < 2) return 0.0;
            var ch = cfg.Chalcolithic;
            return NonNegativeFinite(ch.BandwidthCostConfederacy * (1.0 + 0.04 * Math.Max(0, memberCount - 2)));
        }

        public static double ConfederacyBandwidthCost(WorldState w, Confederacy league)
            => w == null || league?.Members == null ? 0.0 : ConfederacyBandwidthCost(w.Config, league.Members.Count);

        public static SubordinateDirective NormalizeDirective(int directiveKind)
            => directiveKind >= (int)SubordinateDirective.None && directiveKind <= (int)SubordinateDirective.TributeFocus
                ? (SubordinateDirective)directiveKind
                : SubordinateDirective.None;

        public static bool IsDirectiveAllowed(TributePact pact, SubordinateDirective directive)
        {
            if (pact == null) return false;
            if (directive == SubordinateDirective.None) return true;
            if (!Enum.IsDefined(typeof(SubordinateDirective), directive)) return false;
            if (directive == SubordinateDirective.FortifyPriority) return true;
            return pact.Kind != PactKind.PatronClient;
        }

        public static int AllowedDirectiveMask(TributePact pact)
        {
            if (pact == null) return 0;
            int mask = (1 << (int)SubordinateDirective.None) | (1 << (int)SubordinateDirective.FortifyPriority);
            if (pact.Kind != PactKind.PatronClient)
            {
                mask |= (1 << (int)SubordinateDirective.ExportCopperOrCraft)
                      | (1 << (int)SubordinateDirective.LevyMobilization)
                      | (1 << (int)SubordinateDirective.TributeFocus);
            }
            return mask;
        }

        public static double DirectiveBandwidthSurcharge(SimulationConfig cfg, SubordinateDirective directive,
            double effectiveDistance, bool directlyIntegrated)
        {
            if (!Enabled(cfg) || directive == SubordinateDirective.None) return 0.0;
            var ch = cfg.Chalcolithic;
            double bDir;
            switch (directive)
            {
                case SubordinateDirective.FortifyPriority: bDir = ch.BandwidthDirectiveFortify; break;
                case SubordinateDirective.ExportCopperOrCraft: bDir = ch.BandwidthDirectiveExport; break;
                case SubordinateDirective.LevyMobilization: bDir = ch.BandwidthDirectiveLevy; break;
                case SubordinateDirective.TributeFocus: bDir = ch.BandwidthDirectiveTribute; break;
                default: return 0.0;
            }
            double dEff = ClampEffectiveDistanceForBandwidth(effectiveDistance);
            double discount = directlyIntegrated ? ch.IntegratedDirectiveDiscount : 1.0;
            return NonNegativeFinite(bDir * (1.0 + ch.BandwidthDirectDistanceSlope * dEff) * discount);
        }

        public static double PactBandwidthCost(SimulationConfig cfg, PactKind kind, bool directlyIntegrated,
            SubordinateDirective directive, double effectiveDistance)
        {
            if (!Enabled(cfg)) return 0.0;
            var ch = cfg.Chalcolithic;
            bool integrated = directlyIntegrated || kind == PactKind.DirectAnnexed;
            double dEff = ClampEffectiveDistanceForBandwidth(effectiveDistance);

            double baseCost;
            if (integrated)
            {
                baseCost = ch.BandwidthCostDirectAnnexed
                    * (1.0 + ch.BandwidthDirectDistanceSlope * dEff + ch.BandwidthDirectDistanceQuad * dEff * dEff);
            }
            else
            {
                double kindBase = kind == PactKind.PatronClient
                    ? ch.BandwidthCostPatronClient
                    : kind == PactKind.HegemonicClient
                        ? ch.BandwidthCostHegemonicClient
                        : ch.BandwidthCostCoercedVassal;
                baseCost = kindBase * (1.0 + ch.BandwidthIndirectDistanceSlope * dEff);
            }

            double dirCost = DirectiveBandwidthSurcharge(cfg, directive, dEff, integrated);
            return NonNegativeFinite(baseCost + dirCost);
        }

        public static double PactBandwidthCost(WorldState w, Camp overlord, Camp subordinate, TributePact pact)
            => PactBandwidthCost(w, overlord, subordinate, pact, out _, out _, out _);

        public static double PactBandwidthCost(WorldState w, Camp overlord, Camp subordinate, TributePact pact,
            out double effectiveDistance, out bool sameRiver, out bool sameSea)
        {
            effectiveDistance = 0.0;
            sameRiver = false;
            sameSea = false;
            if (!Enabled(w) || overlord == null || subordinate == null || pact == null)
                return 0.0;

            double dEff = EffectiveDistance(w, overlord, subordinate, out bool reachable, out sameRiver, out sameSea);
            if (!reachable || !Finite(dEff))
            {
                int hexDist = w.Tiles != null && overlord.Tile >= 0 && subordinate.Tile >= 0
                    ? w.Map.Distance(overlord.Tile, subordinate.Tile) : 0;
                dEff = Math.Min(BandwidthDistanceCap, Math.Max(0, hexDist));
            }
            effectiveDistance = dEff;
            bool integrated = pact.DirectlyIntegrated || pact.Kind == PactKind.DirectAnnexed;
            var dir = NormalizeDirective(pact.DirectiveKind);
            if (!IsDirectiveAllowed(pact, dir)) dir = SubordinateDirective.None;
            return PactBandwidthCost(w.Config, pact.Kind, integrated, dir, dEff);
        }

        // ---- Enforcement Efficacy & Smooth Overextension Feedback (§3.4) ----
        public static double EnforcementEfficacy(SimulationConfig cfg, double overextensionRatio)
        {
            if (!Enabled(cfg)) return 1.0;
            double omega = NonNegativeFinite(overextensionRatio);
            if (omega <= 1.0) return 1.0;
            double exp = cfg.Chalcolithic.OverextensionEnforcementExponent;
            return Numbers.Clamp(Math.Pow(omega, -exp), 0.25, 1.0);
        }

        public static double EnforcementEfficacy(WorldState w, Camp overlord)
        {
            if (!Enabled(w) || overlord == null || overlord.Population <= 0) return 1.0;
            return ComputeCapitalMetrics(w, overlord).EnforcementEfficacy;
        }

        public static double OverextensionPenalty(SimulationConfig cfg, double overextensionRatio)
        {
            if (!Enabled(cfg)) return 0.0;
            double omega = NonNegativeFinite(overextensionRatio);
            if (omega <= 1.0) return 0.0;
            return Numbers.Clamp(cfg.Chalcolithic.OverextensionLoyaltyPenaltyScale * (omega - 1.0), 0.0, 0.75);
        }

        public static double OverextensionPenalty(SimulationConfig cfg, double overextensionRatio,
            double effectiveDistance, bool directlyIntegrated)
        {
            if (!Enabled(cfg)) return 0.0;
            double omega = NonNegativeFinite(overextensionRatio);
            if (omega <= 1.0) return 0.0;
            var ch = cfg.Chalcolithic;
            double dEff = ClampEffectiveDistanceForBandwidth(effectiveDistance);
            double distFactor = 0.60 + ch.OverextensionDistanceSlope * dEff;
            double coreFactor = directlyIntegrated ? 0.55 : 1.00;
            return Numbers.Clamp(ch.OverextensionLoyaltyPenaltyScale * (omega - 1.0) * distFactor * coreFactor, 0.0, 0.75);
        }

        public static double OverextensionPenalty(WorldState w, Camp overlord)
        {
            if (!Enabled(w) || overlord == null || overlord.Population <= 0) return 0.0;
            var metrics = ComputeCapitalMetrics(w, overlord);
            return OverextensionPenalty(w.Config, metrics.OverextensionRatio);
        }

        public static double OverextensionPenalty(WorldState w, Camp overlord, TributePact pact)
        {
            if (!Enabled(w) || overlord == null || overlord.Population <= 0) return 0.0;
            var metrics = ComputeCapitalMetrics(w, overlord);
            if (metrics.OverextensionRatio <= 1.0) return 0.0;
            if (pact == null) return OverextensionPenalty(w.Config, metrics.OverextensionRatio);
            return OverextensionPenalty(w, overlord, pact, metrics.OverextensionRatio, null);
        }

        // O(1) indexed overload for PolityEconomy.Close / Plan loops (avoids O(C * |P|) scans).
        public static double OverextensionPenalty(WorldState w, Camp overlord, TributePact pact,
            double overextensionRatio, IReadOnlyDictionary<int, Camp> campById = null)
        {
            if (!Enabled(w) || overlord == null || overextensionRatio <= 1.0) return 0.0;
            if (pact == null) return OverextensionPenalty(w.Config, overextensionRatio);
            Camp sub = LookupCamp(w, pact.SubordinateCamp, campById);
            double dEff = 0.0;
            if (sub != null)
            {
                dEff = EffectiveDistance(w, overlord, sub, out bool reachable, out _, out _);
                if (!reachable || !Finite(dEff))
                    dEff = w.Tiles != null && overlord.Tile >= 0 && sub.Tile >= 0
                        ? Math.Min(BandwidthDistanceCap, w.Map.Distance(overlord.Tile, sub.Tile)) : 0.0;
            }
            bool integrated = pact.DirectlyIntegrated || pact.Kind == PactKind.DirectAnnexed;
            return OverextensionPenalty(w.Config, overextensionRatio, dEff, integrated);
        }

        // ---- Capital Metrics & Political Steward Demand (§3.2-§3.5, §5.1) ----
        public static CapitalGovernanceMetrics ComputeCapitalMetrics(WorldState w, Camp capital)
        {
            if (!Enabled(w) || capital == null || capital.Population <= 0)
                return CapitalGovernanceMetrics.Empty;
            var league = PolityEconomy.ConfederacyOf(w, capital.Id);
            var subs = PolityEconomy.SubordinatesOf(w, capital.Id);
            return ComputeCapitalMetrics(w, capital, null, league, subs);
        }

        public static CapitalGovernanceMetrics ComputeCapitalMetrics(WorldState w, Camp capital,
            IReadOnlyDictionary<int, Camp> campById,
            IReadOnlyDictionary<int, Confederacy> confByCamp,
            IReadOnlyDictionary<int, List<TributePact>> subsByOverlord)
        {
            if (!Enabled(w) || capital == null || capital.Population <= 0)
                return CapitalGovernanceMetrics.Empty;
            Confederacy league = null;
            if (confByCamp != null) confByCamp.TryGetValue(capital.Id, out league);
            else league = PolityEconomy.ConfederacyOf(w, capital.Id);

            IReadOnlyList<TributePact> subs = null;
            if (subsByOverlord != null && subsByOverlord.TryGetValue(capital.Id, out var list))
                subs = list;
            else if (subsByOverlord == null)
                subs = PolityEconomy.SubordinatesOf(w, capital.Id);

            return ComputeCapitalMetrics(w, capital, campById, league, subs);
        }

        public static CapitalGovernanceMetrics ComputeCapitalMetrics(WorldState w, Camp capital,
            IReadOnlyDictionary<int, Camp> campById,
            Confederacy league,
            IReadOnlyList<TributePact> subordinates)
        {
            if (!Enabled(w) || capital == null || capital.Population <= 0)
                return CapitalGovernanceMetrics.Empty;

            var cfg = w.Config;
            double bCap = BandwidthCapacity(w, capital);
            double bLoad = league != null && league.Members != null && league.Members.Count >= 2
                ? ConfederacyBandwidthCost(cfg, league.Members.Count) : 0.0;

            int subCount = 0;
            int intCount = 0;
            int corridorSubs = 0;
            double sumTau = 0.0;

            if (subordinates != null)
            {
                for (int i = 0; i < subordinates.Count; i++)
                {
                    var p = subordinates[i];
                    if (p == null || p.OverlordCamp != capital.Id) continue;
                    var sub = LookupCamp(w, p.SubordinateCamp, campById);
                    if (sub == null || sub.Population <= 0) continue;

                    double cost = PactBandwidthCost(w, capital, sub, p, out _, out bool sameRiver, out bool sameSea);
                    bLoad += cost;
                    subCount++;
                    if (p.DirectlyIntegrated || p.Kind == PactKind.DirectAnnexed)
                        intCount++;
                    if (sameRiver || sameSea)
                        corridorSubs++;
                    sumTau += 0.5 * (PolityEconomy.BilateralTradeSignal(capital, sub) + PolityEconomy.BilateralTradeSignal(sub, capital));
                }
            }

            double omega = bLoad / Math.Max(0.25, bCap);
            double eta = EnforcementEfficacy(cfg, omega);

            // Institutional Durability Index I_dur (§5.1)
            double fCivic = 0.0;
            if (CivicGovernance.Enabled(cfg))
            {
                double cVal = ClampFinite(capital.CivicComplexity, 0.0, 1.0);
                double cov = ClampFinite(CivicGovernance.CivicCoverage(w, capital), 0.0, 1.0);
                double has3A = CivicGovernance.HasAccounting(w, capital) ? 1.0 : 0.0;
                fCivic = 0.55 * cVal * cov + 0.45 * has3A;
            }
            double fCorr = subCount > 0 ? corridorSubs / (double)subCount : 0.0;
            double barTau = subCount > 0 ? sumTau / subCount : 0.0;
            double diversity = ClampFinite(CivicCooperation.Signals(capital).diversity, 0.0, 1.0);
            double fTrade = Numbers.Clamp(barTau + 0.50 * diversity, 0.0, 1.0);
            double fBw = Numbers.Clamp(1.0 - Math.Max(0.0, omega - 1.0), 0.0, 1.0);
            double iDur = Numbers.Clamp(0.38 * fCivic + 0.24 * fCorr + 0.20 * fTrade + 0.18 * fBw, 0.0, 1.0);

            int desiredPolStewards = DesiredPoliticalStewards(w, capital, bLoad);
            return new CapitalGovernanceMetrics(bCap, bLoad, omega, eta, iDur, fTrade, subCount, intCount, desiredPolStewards);
        }

        public static int DesiredPoliticalStewards(WorldState w, Camp capital, double bandwidthLoad)
        {
            if (!Enabled(w) || capital == null || capital.Population <= 0 || !(bandwidthLoad > Epsilon))
                return 0;
            var cfg = w.Config;
            if (!CivicGovernance.StewardAvailable(w, capital))
                return 0;
            var ch = cfg.Chalcolithic;

            int freePop = WarfareEconomy.FreePopulation(capital);
            int maxPol = (int)Math.Floor(freePop * ch.MaxPoliticalStewardFraction);
            if (maxPol <= 0) return 0;

            double b0 = ch.GovernanceBaseBandwidth * Numbers.Clamp(capital.Population / 80.0, 0.35, 1.25);
            double sDom = NonNegativeFinite(CivicGovernance.RequiredStewards(w, capital));
            double reqCap = NonNegativeFinite(CivicGovernance.RequiredCivicCapital(w, capital));
            double capRatio = reqCap > Epsilon ? Math.Min(1.0, NonNegativeFinite(capital.CivicCapital) / reqCap) : 0.0;
            double coreStewards = sDom > Epsilon && capRatio > Epsilon ? capRatio * sDom : 0.0;

            double complexity = ClampFinite(capital.CivicComplexity, 0.0, 1.0);
            double cov = 0.60 + 0.40 * ClampFinite(capRatio, 0.0, 1.0);
            bool has3A = CivicGovernance.HasAccounting(w, capital);
            double alignRaw = CivicGovernance.AlignmentFriction(w, capital);
            double fAlign = Math.Sqrt(Math.Max(1.0, Finite(alignRaw) ? alignRaw : 1.0));
            double unitThroughput = ch.GovernanceBandwidthPerSteward
                * (1.0 + ch.GovernanceComplexityGain * complexity)
                * cov
                * ((has3A ? ch.GovernanceAccountingMultiplier : 1.0) / fAlign);
            if (!(unitThroughput > Epsilon)) return 0;

            double sEffFromCore = EffectiveStewards(cfg, coreStewards, sDom);
            double baseCapWithCore = b0 + sEffFromCore * unitThroughput;

            if (bandwidthLoad <= baseCapWithCore + Epsilon)
                return 0;

            double targetEff = (bandwidthLoad - b0) / unitThroughput;
            double sEffAtFullDom = EffectiveStewards(cfg, sDom, sDom);
            double sTotNeeded;
            if (targetEff >= sEffAtFullDom - Epsilon)
            {
                sTotNeeded = sDom + Math.Max(0.0, targetEff - sEffAtFullDom);
            }
            else
            {
                double targetDomRaw = InvertSaturatedDomesticStewards(targetEff);
                double coreThreshold = ch.GovernanceDomesticStewardShare * sDom;
                double rawAtCoreThreshold = ch.GovernanceDomesticStewardSynergy * coreThreshold;
                if (targetDomRaw <= rawAtCoreThreshold)
                    sTotNeeded = ch.GovernanceDomesticStewardSynergy > Epsilon
                        ? targetDomRaw / ch.GovernanceDomesticStewardSynergy
                        : coreThreshold;
                else
                    sTotNeeded = coreThreshold + (targetDomRaw - rawAtCoreThreshold);
            }

            double extraStewards = Math.Max(0.0, sTotNeeded - coreStewards);
            int desired = (int)Math.Ceiling(extraStewards);
            return Math.Min(maxPol, Math.Max(0, desired));
        }

        // ---- Directive Specs & Integrated Governance Modifiers (§3.5 & §4.2) ----
        public static GovernanceDirectiveSpec DirectiveSpecFor(WorldState w, TributePact pact, double enforcementEfficacy)
        {
            if (!Enabled(w) || pact == null)
                return GovernanceDirectiveSpec.None;

            var dir = NormalizeDirective(pact.DirectiveKind);
            if (dir == SubordinateDirective.None || !IsDirectiveAllowed(pact, dir))
                return GovernanceDirectiveSpec.None;

            var ch = w.Config.Chalcolithic;
            double eta = ClampFinite(enforcementEfficacy, 0.25, 1.0);
            bool integrated = pact.DirectlyIntegrated || pact.Kind == PactKind.DirectAnnexed;

            double fortifyMult = 1.0;
            double fortifyGap = 0.0;
            double exportMult = 1.0;
            double tradeAffinity = 0.0;
            double levyRetinue = 0.0;
            double devThrottle = 1.0;
            double complyBonus = 0.0;

            switch (dir)
            {
                case SubordinateDirective.FortifyPriority:
                    fortifyMult = 1.0 + 2.0 * eta;
                    fortifyGap = 0.50 * eta;
                    break;
                case SubordinateDirective.ExportCopperOrCraft:
                    exportMult = 1.0 + 1.8 * eta;
                    tradeAffinity = 0.15 * eta;
                    break;
                case SubordinateDirective.LevyMobilization:
                    levyRetinue = Math.Min(ch.MaxRetinueFraction, 0.06 + 0.04 * eta);
                    break;
                case SubordinateDirective.TributeFocus:
                    devThrottle = Numbers.Clamp(1.0 - 0.65 * eta, 0.10, 1.0);
                    complyBonus = 0.20 * eta;
                    break;
            }

            return new GovernanceDirectiveSpec(
                dir, eta, integrated,
                fortifyMult, fortifyGap, exportMult, tradeAffinity,
                levyRetinue, devThrottle, complyBonus);
        }

        public static double DirectiveResentment(WorldState w, TributePact pact)
        {
            if (!Enabled(w) || pact == null || pact.DirectlyIntegrated || pact.Kind == PactKind.DirectAnnexed)
                return 0.0;
            var dir = NormalizeDirective(pact.DirectiveKind);
            if (dir == SubordinateDirective.None) return 0.0;
            double pen = w.Config.Chalcolithic.NonIntegratedDirectiveResentment;
            if (dir == SubordinateDirective.TributeFocus) pen += 0.06;
            return pen;
        }

        public static double EffectiveComplianceMultiplier(WorldState w, TributePact pact, double enforcementEfficacy)
        {
            if (w == null || pact == null) return 0.0;
            double phi = PolityEconomy.ComplianceMultiplier(w.Config, pact.Loyalty);
            if (!Enabled(w)) return phi;

            double eta = ClampFinite(enforcementEfficacy, 0.25, 1.0);
            var dir = NormalizeDirective(pact.DirectiveKind);
            if (dir == SubordinateDirective.TributeFocus && IsDirectiveAllowed(pact, dir))
                phi = Math.Min(1.0, phi + 0.20 * eta);
            phi = Math.Min(phi, 0.50 + 0.50 * eta);
            return Numbers.Clamp(phi, 0.0, 1.0);
        }

        public static double SubordinateLevyContribution(WorldState w, TributePact pact, double enforcementEfficacy)
        {
            if (w == null || pact == null) return 0.0;
            double loy = ClampFinite(pact.Loyalty, 0.0, 1.0);
            if (!(loy > 0.0)) return 0.0;
            if (!Enabled(w))
                return pact.DefensiveLevyOwed ? 0.15 * loy : 0.0;

            double eta = ClampFinite(enforcementEfficacy, 0.25, 1.0);
            bool integrated = pact.DirectlyIntegrated || pact.Kind == PactKind.DirectAnnexed;
            var dir = NormalizeDirective(pact.DirectiveKind);

            if (dir == SubordinateDirective.LevyMobilization && IsDirectiveAllowed(pact, dir))
                return integrated ? 0.35 * eta : 0.30 * loy * eta;
            if (integrated)
                return 0.25 * loy * eta;
            return pact.DefensiveLevyOwed ? 0.15 * loy : 0.0;
        }

        public static double ExtractionFrictionFactor(WorldState w, TributePact pact, double enforcementEfficacy)
        {
            if (!Enabled(w) || pact == null || (!pact.DirectlyIntegrated && pact.Kind != PactKind.DirectAnnexed))
                return 1.0;
            double eta = ClampFinite(enforcementEfficacy, 0.25, 1.0);
            return 1.0 - (1.0 - w.Config.Chalcolithic.IntegratedExtractionFrictionFactor) * eta;
        }

        public static double IntegratedDefenseShareFor(WorldState w, double enforcementEfficacy)
            => Enabled(w) ? w.Config.Chalcolithic.IntegratedDefenseShare * ClampFinite(enforcementEfficacy, 0.25, 1.0) : 0.0;

        public static PolityTradeModifier IntegratedTradeModifier(WorldState w, double enforcementEfficacy, double exportCopperAffinityBonus = 0.0)
        {
            if (!Enabled(w)) return PolityTradeModifier.None;
            var ch = w.Config.Chalcolithic;
            double eta = ClampFinite(enforcementEfficacy, 0.25, 1.0);
            double mult = Numbers.Clamp(1.0 - ch.IntegratedTradeMarginReduction * eta, 0.20, 1.0);
            return new PolityTradeModifier(ch.IntegratedTradeRangeBonus, mult, true, true, Math.Max(0.0, exportCopperAffinityBonus));
        }

        public static double MartialShockTradeMultiplier(WorldState w, Camp camp, PolityCapitalState capitalState = null)
        {
            if (!Enabled(w) || camp == null) return 1.0;
            var st = capitalState;
            if (st == null) TryFindCapitalState(w, camp.Id, out st);
            if (st == null || st.ShockPostureApplied != 1 || !(st.RecentShockSeverity > Epsilon))
                return 1.0;
            double m = Math.Max(0.0, PolityWarfareSeam.MartialEthos(w, camp));
            if (!(m > Epsilon)) return 1.0;
            return 1.0 + w.Config.Chalcolithic.MartialShockTradeFriction * ClampFinite(st.RecentShockSeverity, 0.0, 1.0) * m;
        }

        // ---- Civic-Gated Direct Annexation (§4.2) ----
        public static bool CanDirectAnnexCivicGate(WorldState w, Camp capital, out string reason)
        {
            if (!Enabled(w)) { reason = "Governance disabled."; return false; }
            if (!CivicGovernance.Enabled(w.Config)) { reason = "Civic governance disabled."; return false; }
            if (capital == null || capital.Population <= 0) { reason = "Invalid capital."; return false; }
            var ch = w.Config.Chalcolithic;
            if (!CivicGovernance.HasAccounting(w, capital)) { reason = "Missing TokensAndAccounting."; return false; }
            if (ClampFinite(capital.CivicComplexity, 0.0, 1.0) < ch.AnnexMinComplexity - 1e-12)
            {
                reason = "Insufficient CivicComplexity.";
                return false;
            }
            int stewards = capital.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(capital, WorkforceRoles.Steward)) : 0;
            if (stewards < ch.AnnexMinStewards) { reason = "Insufficient Stewards."; return false; }
            reason = null;
            return true;
        }

        public static bool CanDirectAnnex(WorldState w, Camp capital, Camp target, bool peaceful, out string reason)
            => CanDirectAnnex(w, capital, target, peaceful, null, null, null, null, out reason);

        public static bool CanDirectAnnex(WorldState w, Camp capital, Camp target, bool peaceful,
            IReadOnlyDictionary<int, Camp> campById,
            IReadOnlyDictionary<int, Confederacy> confByCamp,
            IReadOnlyDictionary<int, TributePact> overlordPactBySub,
            IReadOnlyDictionary<int, List<TributePact>> subsByOverlord,
            out string reason)
        {
            if (!CanDirectAnnexCivicGate(w, capital, out reason))
                return false;
            if (target == null || target.Population <= 0 || target.Id == capital.Id)
            {
                reason = "Invalid target.";
                return false;
            }

            var cfg = w.Config;
            var ch = cfg.Chalcolithic;

            TributePact capOverlord = overlordPactBySub != null
                ? (overlordPactBySub.TryGetValue(capital.Id, out var co) ? co : null)
                : PolityEconomy.OverlordPactOf(w, capital.Id);
            if (capOverlord != null)
            {
                reason = "Capital is subordinate.";
                return false;
            }

            TributePact targetPact = overlordPactBySub != null
                ? (overlordPactBySub.TryGetValue(target.Id, out var tp) ? tp : null)
                : PolityEconomy.OverlordPactOf(w, target.Id);
            bool alreadyMySub = targetPact != null && targetPact.OverlordCamp == capital.Id;

            IReadOnlyList<TributePact> mySubs = subsByOverlord != null
                ? (subsByOverlord.TryGetValue(capital.Id, out var sl) ? sl : null)
                : PolityEconomy.SubordinatesOf(w, capital.Id);
            int subCount = mySubs?.Count ?? 0;
            if (!alreadyMySub && subCount >= ch.MaxTributariesPerOverlord)
            {
                reason = "MaxTributariesPerOverlord reached.";
                return false;
            }

            Confederacy capLeague = confByCamp != null
                ? (confByCamp.TryGetValue(capital.Id, out var cl) ? cl : null)
                : PolityEconomy.ConfederacyOf(w, capital.Id);

            if (peaceful)
            {
                if (!alreadyMySub)
                {
                    reason = "Peaceful annexation requires an existing subordinate.";
                    return false;
                }
                if (targetPact.DirectlyIntegrated || targetPact.Kind == PactKind.DirectAnnexed)
                {
                    reason = "Target is already directly integrated.";
                    return false;
                }
                if (ClampFinite(targetPact.Loyalty, 0.0, 1.0) < ch.PeacefulAnnexMinLoyalty - 1e-12)
                {
                    reason = "Subordinate loyalty below PeacefulAnnexMinLoyalty.";
                    return false;
                }
            }
            else
            {
                if (capLeague != null && capLeague.Members != null && capLeague.Members.BinarySearch(target.Id) >= 0)
                {
                    reason = "Cannot conquer fellow Confederacy member.";
                    return false;
                }
                if (alreadyMySub && (targetPact.DirectlyIntegrated || targetPact.Kind == PactKind.DirectAnnexed))
                {
                    reason = "Target is already directly integrated.";
                    return false;
                }
            }

            double dEff = EffectiveDistance(w, capital, target, out bool reachable, out _, out _);
            if (!reachable || dEff > ch.AnnexMaxEffectiveDistance + 1e-9)
            {
                reason = "Target beyond AnnexMaxEffectiveDistance.";
                return false;
            }

            // Projected bandwidth check: Omega_after <= AnnexMaxProjectedOverextension
            var metrics = ComputeCapitalMetrics(w, capital, campById, capLeague, mySubs);
            double priorCost = alreadyMySub ? PactBandwidthCost(w, capital, target, targetPact) : 0.0;
            SubordinateDirective dir = alreadyMySub ? NormalizeDirective(targetPact.DirectiveKind) : SubordinateDirective.None;
            if (alreadyMySub && !IsDirectiveAllowed(targetPact, dir)) dir = SubordinateDirective.None;
            double annexedCost = PactBandwidthCost(cfg, PactKind.DirectAnnexed, true, dir, dEff);
            double loadAfter = Math.Max(0.0, metrics.BandwidthLoad - priorCost) + annexedCost;
            double omegaAfter = loadAfter / Math.Max(0.25, metrics.BandwidthCapacity);
            if (omegaAfter > ch.AnnexMaxProjectedOverextension + 1e-9)
            {
                reason = "Projected overextension exceeds AnnexMaxProjectedOverextension.";
                return false;
            }

            reason = null;
            return true;
        }

        public static bool CanForcedNucleate(WorldState w, Camp victor, Camp victim, double breachIntensity, out string reason)
        {
            if (!Enabled(w)) { reason = "Governance disabled."; return false; }
            if (victor == null || victim == null || victor.Id == victim.Id || victor.Population <= 0 || victim.Population <= 0)
            {
                reason = "Invalid camps.";
                return false;
            }
            var ch = w.Config.Chalcolithic;
            if (breachIntensity < ch.ForcedNucleationBreachThreshold - 1e-9)
            {
                reason = "Breach below ForcedNucleationBreachThreshold.";
                return false;
            }
            double dEff = EffectiveDistance(w, victor, victim, out bool reachable, out _, out _);
            if (!reachable || dEff > ch.NucleationMaxEffectiveDistance + 1e-9)
            {
                reason = "Target beyond NucleationMaxEffectiveDistance.";
                return false;
            }
            reason = null;
            return true;
        }

        // Creates or upgrades a DirectlyIntegrated pact once CanDirectAnnex has succeeded (§4.2.2).
        public static TributePact ApplyDirectAnnexation(WorldState w, Camp capital, Camp target, bool peaceful,
            TributeForm defaultForm, TurnRecord record)
        {
            if (!Enabled(w) || capital == null || target == null || capital.Id == target.Id
                || capital.Population <= 0 || target.Population <= 0)
                return null;

            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            var graph = PolityEconomy.EnsureGraph(w);

            RemoveFromConfederacy(graph, target.Id);
            List<TributePact> formerSubs = null;
            if (!peaceful && graph.Pacts != null)
            {
                for (int i = 0; i < graph.Pacts.Count; i++)
                {
                    var p = graph.Pacts[i];
                    if (p != null && p.OverlordCamp == target.Id)
                        (formerSubs ??= new List<TributePact>(4)).Add(p.Copy());
                }
            }
            graph.Pacts.RemoveAll(p => p != null && (p.OverlordCamp == target.Id
                || (p.SubordinateCamp == target.Id && p.OverlordCamp != capital.Id)));

            double truceEnd = w.Days + ch.TributeTruceYears * cfg.DaysPerYear;
            TributePact pact = null;
            for (int i = 0; i < graph.Pacts.Count; i++)
            {
                var p = graph.Pacts[i];
                if (p != null && p.SubordinateCamp == target.Id && p.OverlordCamp == capital.Id)
                {
                    pact = p;
                    break;
                }
            }

            if (pact != null)
            {
                pact.Kind = PactKind.DirectAnnexed;
                pact.DirectlyIntegrated = true;
                pact.AnnualBurdenShare = Numbers.Clamp(pact.AnnualBurdenShare > 0 ? pact.AnnualBurdenShare : ch.TributeTierStandard, 0.12, 0.22);
                pact.Loyalty = peaceful ? Math.Max(ClampFinite(pact.Loyalty, 0.0, 1.0), 0.78) : 0.58;
                pact.PatronCredibility = Math.Max(ClampFinite(pact.PatronCredibility, 0.0, 1.0), 0.70);
                pact.DefensiveLevyOwed = true;
                pact.FamineReliefPromised = true;
                pact.ConsecutiveDefaults = 0;
                pact.LastUpdatedDays = w.Days;
                pact.NonAggressionUntilDays = Math.Max(pact.NonAggressionUntilDays, truceEnd);
            }
            else
            {
                pact = new TributePact
                {
                    Id = graph.NextPolityId++,
                    OverlordCamp = capital.Id,
                    SubordinateCamp = target.Id,
                    Kind = PactKind.DirectAnnexed,
                    Form = defaultForm,
                    AnnualBurdenShare = Numbers.Clamp(ch.TributeTierStandard, 0.12, 0.22),
                    Loyalty = peaceful ? 0.78 : 0.58,
                    PatronCredibility = 0.70,
                    FoundedDays = w.Days,
                    LastUpdatedDays = w.Days,
                    NonAggressionUntilDays = truceEnd,
                    DefensiveLevyOwed = true,
                    FamineReliefPromised = true,
                    WealthPatronageActive = false,
                    DirectiveKind = (int)SubordinateDirective.None,
                    DirectlyIntegrated = true
                };
                graph.Pacts.Add(pact);
            }

            pact.BandwidthCost = PactBandwidthCost(w, capital, target, pact);
            UpsertTruceLinear(graph, capital.Id, target.Id, truceEnd, "Submission");
            AppendReport(record, new PolityReport
            {
                Turn = w.Turn,
                Kind = "DirectAnnexed",
                ActorCamp = capital.Id,
                TargetCamp = target.Id,
                PolityId = pact.Id,
                PactKind = PactKind.DirectAnnexed,
                TributeForm = pact.Form,
                Quantity = pact.AnnualBurdenShare,
                Detail = peaceful ? "Peaceful" : "Conquered"
            });
            if (!peaceful && formerSubs != null && formerSubs.Count > 0)
                PolityEconomy.TryInheritFormerSubordinates(w, capital, target, formerSubs, record);
            return pact;
        }

        // ---- Forced Nucleation / Synoecism (§4.1.2) ----
        // CRITICAL INVARIANTS:
        //  - Keeps victim in w.Camps with Population == 0 (NEVER w.Camps.Remove!).
        //  - Removes victim's Kilns & Weirs (their validators forbid Camp < 0!).
        //  - Releases Cultivation, Irrigation, FisherySites, FixedHousing (+ FixedHousingChanged), Smelters (halved),
        //    Fortifications (removed), Civic/Sanitation, Pastures, SubsistenceClaims, Political graph.
        //  - Conserves 100% of Copper (<= 1e-9), 100% of domestic herds (transfer or release to wild, 0 animal delta),
        //    and 100% of victim people + victim detached Hunters (0 integer delta).
        public static bool ExecuteForcedNucleation(WorldState w, Camp victor, Camp victim, PolityRaidOutcome raid, TurnRecord record)
        {
            if (!Enabled(w) || victor == null || victim == null || victor.Id == victim.Id
                || victor.Population <= 0 || victim.Population <= 0)
                return false;

            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            if (raid != null && raid.BreachIntensity < ch.ForcedNucleationBreachThreshold - 1e-9)
                return false;

            double dEff = EffectiveDistance(w, victor, victim, out bool reachable, out bool sameRiver, out bool sameSea);
            if (!reachable || dEff > ch.NucleationMaxEffectiveDistance + 1e-9)
                return false;

            // Capture victim's prior Confederacy peers BEFORE detaching victim from the political graph.
            HashSet<int> priorConfederates = null;
            var victimLeague = PolityEconomy.ConfederacyOf(w, victim.Id);
            if (victimLeague?.Members != null)
                priorConfederates = new HashSet<int>(victimLeague.Members);

            // 1. Exact Fixed-Capital & Operator Release
            if (w.Tiles != null && victim.Tile >= 0 && victim.Tile < w.Tiles.Length)
            {
                foreach (int tId in w.Map.Radius(victim.Tile, 1))
                {
                    if (tId >= 0 && tId < w.Tiles.Length && w.Tiles[tId] != null && w.Tiles[tId].CultivationOperator == victim.Id)
                    {
                        w.Tiles[tId].CultivationOperator = -1;
                        w.Tiles[tId].CultivationOperatingFraction = 0;
                    }
                }
            }
            victim.CultivationFocusTile = -1;

            IrrigationEconomy.ReleaseAbandoned(w, victim.Id);
            if (!IrrigationEconomy.Enabled(w))
            {
                if (w.Canals != null)
                    for (int i = 0; i < w.Canals.Count; i++)
                        if (w.Canals[i] != null && w.Canals[i].Operator == victim.Id) w.Canals[i].Operator = -1;
                if (w.IrrigatedFields != null)
                    for (int i = 0; i < w.IrrigatedFields.Count; i++)
                        if (w.IrrigatedFields[i] != null && w.IrrigatedFields[i].Operator == victim.Id) w.IrrigatedFields[i].Operator = -1;
            }

            if (w.FisherySites != null)
            {
                for (int i = 0; i < w.FisherySites.Count; i++)
                    if (w.FisherySites[i] != null && w.FisherySites[i].OperatorCampId == victim.Id)
                        w.FisherySites[i].OperatorCampId = -1;
            }
            victim.LastSelectedFishingGrounds?.Clear();

            if (w.FixedHousing != null)
            {
                w.FixedHousing.RemoveAll(s => s != null && s.CampId == victim.Id);
                NeolithicProduction.FixedHousingChanged(w);
            }

            // Kilns & Weirs forbid Camp < 0 in Validate(): remove all sites owned by victim.
            if (w.Kilns != null && w.Kilns.Count > 0)
            {
                if (w.Kilns.TryGetValue(victim.Tile, out var tk) && tk != null && tk.Camp == victim.Id)
                    w.Kilns.Remove(victim.Tile);
                if (w.Kilns.Count > 0)
                {
                    List<int> remKilns = null;
                    foreach (var pair in w.Kilns)
                        if (pair.Value != null && pair.Value.Camp == victim.Id)
                            (remKilns ??= new List<int>(2)).Add(pair.Key);
                    if (remKilns != null)
                        for (int i = 0; i < remKilns.Count; i++)
                            w.Kilns.Remove(remKilns[i]);
                }
            }

            if (w.Weirs != null && w.Weirs.Count > 0)
            {
                List<int> remWeirs = null;
                foreach (var pair in w.Weirs)
                    if (pair.Value != null && pair.Value.Camp == victim.Id)
                        (remWeirs ??= new List<int>(4)).Add(pair.Key);
                if (remWeirs != null)
                    for (int i = 0; i < remWeirs.Count; i++)
                        w.Weirs.Remove(remWeirs[i]);
            }

            // Smelters: halve capacity and release to Camp = -1.
            if (w.Smelters != null && w.Smelters.TryGetValue(victim.Tile, out var smelter)
                && smelter != null && smelter.Camp == victim.Id)
            {
                smelter.Capacity = NonNegativeFinite(smelter.Capacity * 0.50);
            }
            CopperEconomy.ReleaseAbandoned(w, victim);

            // Fortifications: release and remove razed walls at victim.Tile.
            if (w.Fortifications != null && w.Fortifications.TryGetValue(victim.Tile, out var fort)
                && fort != null && fort.Camp == victim.Id)
            {
                WarfareEconomy.ReleaseAbandoned(w, victim);
                w.Fortifications.Remove(victim.Tile);
            }
            victim.ActiveFortificationCapital = 0;
            victim.ActiveFortificationTier = 0;
            victim.UseActiveFortification = false;

            CivicGovernance.ReleaseAbandoned(victim);

            w.PastureAgreements?.RemoveAll(a => a == null || a.Host == victim.Id || a.Visitor == victim.Id);
            w.SubsistenceClaims?.RemoveAll(sc => sc == null || sc.Camp == victim.Id);

            List<TributePact> formerSubs = null;
            if (w.Polities != null)
            {
                RemoveFromConfederacy(w.Polities, victim.Id);
                if (w.Polities.Pacts != null)
                {
                    for (int i = 0; i < w.Polities.Pacts.Count; i++)
                    {
                        var p = w.Polities.Pacts[i];
                        if (p != null && p.OverlordCamp == victim.Id)
                            (formerSubs ??= new List<TributePact>(4)).Add(p.Copy());
                    }
                }
                w.Polities.Pacts?.RemoveAll(p => p == null || p.SubordinateCamp == victim.Id || p.OverlordCamp == victim.Id);
                w.Polities.Offers?.RemoveAll(o => o == null || o.FromCamp == victim.Id || o.ToCamp == victim.Id);
                w.Polities.Truces?.RemoveAll(t => t == null || t.CampA == victim.Id || t.CampB == victim.Id);
                w.Polities.CapitalStates?.RemoveAll(s => s == null || s.Camp == victim.Id);
            }

            // 2. Exact Portable Inventory, Copper Mass & Food Conservation
            victor.Inventory ??= new CampInventory();
            if (victim.Inventory != null)
            {
                var vInv = victim.Inventory;
                var oInv = victor.Inventory;

                // 100% Copper conservation (<= 1e-9)
                oInv.CopperOre += NonNegativeFinite(vInv.CopperOre);
                oInv.CopperIngots += NonNegativeFinite(vInv.CopperIngots);
                oInv.CopperTools += NonNegativeFinite(vInv.CopperTools);
                oInv.CopperWeapons += NonNegativeFinite(vInv.CopperWeapons);
                vInv.CopperOre = 0;
                vInv.CopperIngots = 0;
                vInv.CopperTools = 0;
                vInv.CopperWeapons = 0;

                // Other portable goods looted at f_loot = Clamp(0.85 * rho_proj, 0.35, 0.85); remainder burned/zeroed.
                double rhoProj = WarfareEconomy.ProjectionFactor(cfg, dEff);
                double fLoot = Numbers.Clamp(0.85 * rhoProj, 0.35, 0.85);
                oInv.Cloth += NonNegativeFinite(vInv.Cloth) * fLoot;
                oInv.AnimalFabric += NonNegativeFinite(vInv.AnimalFabric) * fLoot;
                oInv.Pots += NonNegativeFinite(vInv.Pots) * fLoot;
                oInv.Tools += NonNegativeFinite(vInv.Tools) * fLoot;
                oInv.HandTools += NonNegativeFinite(vInv.HandTools) * fLoot;
                oInv.FarmTools += NonNegativeFinite(vInv.FarmTools) * fLoot;
                oInv.HerdingTools += NonNegativeFinite(vInv.HerdingTools) * fLoot;
                oInv.FishingTools += NonNegativeFinite(vInv.FishingTools) * fLoot;
                oInv.LightHousingUnits += NonNegativeFinite(vInv.LightHousingUnits) * fLoot;
                oInv.Stone += NonNegativeFinite(vInv.Stone) * fLoot;
                oInv.Clay += NonNegativeFinite(vInv.Clay) * fLoot;
                oInv.Wood += NonNegativeFinite(vInv.Wood) * fLoot;
                oInv.HousingMaterial += NonNegativeFinite(vInv.HousingMaterial) * fLoot;
                oInv.ImprovedCeramics += NonNegativeFinite(vInv.ImprovedCeramics) * fLoot;

                vInv.Cloth = 0;
                vInv.AnimalFabric = 0;
                vInv.Pots = 0;
                vInv.Tools = 0;
                vInv.HandTools = 0;
                vInv.FarmTools = 0;
                vInv.HerdingTools = 0;
                vInv.FishingTools = 0;
                vInv.LightHousingUnits = 0;
                vInv.Stone = 0;
                vInv.Clay = 0;
                vInv.Wood = 0;
                vInv.HousingMaterial = 0;
                vInv.ImprovedCeramics = 0;
                vInv.HousingUnits = 0;
                vInv.Houses = 0;
            }

            // Food: transfer corridor-aware fraction capped by victor storage room; log remainder as FoodBurned.
            double vPlant = NonNegativeFinite(victim.PlantFood);
            double vAnimal = NonNegativeFinite(victim.AnimalFood);
            double vAquatic = NonNegativeFinite(victim.AquaticFood);
            double vTotalFood = vPlant + vAnimal + vAquatic;
            if (vTotalFood > Epsilon)
            {
                double rhoFood = WarfareEconomy.FoodLootRetention(cfg, dEff, sameRiver, sameSea);
                double wantFood = vTotalFood * Numbers.Clamp(rhoFood, 0.0, 1.0);
                double victorCap = NeolithicProduction.StorageCapacity(w, victor, cfg.GenerationIntervals);
                double room = Math.Max(0.0, victorCap - Math.Max(0.0, victor.Food));
                double takeFood = Math.Min(wantFood, room);
                double movedFood = 0.0;
                if (takeFood > Epsilon)
                {
                    double frac = Numbers.Clamp(takeFood / vTotalFood, 0.0, 1.0);
                    double dp = vPlant * frac;
                    double da = vAnimal * frac;
                    double dq = vAquatic * frac;
                    victor.PlantFood += dp;
                    victor.AnimalFood += da;
                    victor.AquaticFood += dq;
                    movedFood = dp + da + dq;
                }
                double burnedFood = Math.Max(0.0, vTotalFood - movedFood);
                if (raid?.Report != null)
                {
                    raid.Report.FoodLooted += movedFood;
                    raid.Report.FoodBurned += burnedFood;
                }
                if (burnedFood > Epsilon)
                    record?.Log("ForcedNucleation FoodBurned: " + burnedFood.ToString("F2", CultureInfo.InvariantCulture)
                        + " at razed camp " + victim.Id + ".");
            }
            victim.PlantFood = 0;
            victim.AnimalFood = 0;
            victim.AquaticFood = 0;

            // 3. Exact Livestock Conservation (0 animal delta)
            if (w.Herds != null && w.Herds.Count > 0)
            {
                bool victorHusbandry = CultivationEconomy.HusbandryEnabled(victor);
                List<Herd> victimHerds = null;
                for (int i = 0; i < w.Herds.Count; i++)
                {
                    var h = w.Herds[i];
                    if (h != null && h.DomesticCamp == victim.Id)
                        (victimHerds ??= new List<Herd>(4)).Add(h);
                }
                if (victimHerds != null)
                {
                    if (victimHerds.Count > 1) victimHerds.Sort((a, b) => a.Id.CompareTo(b.Id));
                    for (int i = 0; i < victimHerds.Count; i++)
                    {
                        var h = victimHerds[i];
                        if (victorHusbandry)
                        {
                            h.DomesticCamp = victor.Id;
                            h.OwnerSociety = victor.SocietyId;
                            h.Tile = victor.Tile;
                        }
                        else
                        {
                            h.DomesticCamp = -1;
                            h.OwnerSociety = -1;
                        }
                    }
                }
            }

            // 4. Exact Population & Detached-Hunter Conservation (0 integer delta)
            int totalNucleated = 0;
            bool physicalDemography = PhysicalDemography.Enabled(cfg);

            // Step A: Reabsorb detached victim Hunters cleanly (ZERO orphans!)
            if (w.Hunters != null && w.Hunters.Count > 0)
            {
                List<Hunter> victimHunters = null;
                for (int i = 0; i < w.Hunters.Count; i++)
                {
                    var h = w.Hunters[i];
                    if (h != null && h.SourceCamp == victim.Id && h.Population > 0)
                        (victimHunters ??= new List<Hunter>(4)).Add(h);
                }
                if (victimHunters != null)
                {
                    if (victimHunters.Count > 1) victimHunters.Sort((a, b) => a.Id.CompareTo(b.Id));
                    for (int i = 0; i < victimHunters.Count; i++)
                    {
                        var h = victimHunters[i];
                        Camp dest = h.Tile == victim.Tile
                            ? victor
                            : FindNearestRefuge(w, h.Tile, victim, victor, ch.CaptiveEscapeReturnRange, priorConfederates, allowVictor: true) ?? victor;

                        int hPop = h.Population;
                        int destBefore = dest.Population;
                        if (physicalDemography)
                        {
                            if (destBefore + hPop > 0)
                            {
                                dest.FoodDeficitYears = (dest.FoodDeficitYears * destBefore + h.FoodDeficitYears * hPop) / (destBefore + hPop);
                                dest.DeficitSeverity = (dest.DeficitSeverity * destBefore + h.DeficitSeverity * hPop) / (destBefore + hPop);
                            }
                            dest.GrowthRemainder += NonNegativeFinite(h.GrowthRemainder);
                            dest.DeathRemainder += NonNegativeFinite(h.DeathRemainder);
                        }
                        dest.Population = destBefore + hPop;
                        dest.PlantFood += NonNegativeFinite(h.CarriedFood);
                        h.Population = 0;
                        h.CarriedFood = 0;
                        h.GrowthRemainder = 0;
                        h.DeathRemainder = 0;

                        if (dest.Id == victor.Id) totalNucleated += hPop;
                        if (record != null)
                        {
                            record.PopulationChanges.Add(new PopulationChange { Camp = victim.Id, Entity = h.Id, Kind = "NucleationDetachedHunters", Count = -hPop });
                            record.PopulationChanges.Add(new PopulationChange { Camp = dest.Id, Entity = dest.Id, Kind = "NucleationDetachedHunters", Count = hPop });
                        }
                    }
                }
                w.Hunters.RemoveAll(h => h == null || h.Population <= 0 || h.SourceCamp == victim.Id);
            }

            // Step B: Transfer victim resident survivors (existing captives -> new captives -> refugees -> victor free)
            int existingCap = Math.Min(Math.Max(0, victim.Captives), victim.Population);
            if (existingCap > 0)
            {
                totalNucleated += WarfareEconomy.TransferPeople(w, victim, victor, existingCap,
                    fromCaptives: true, toCaptives: true, record, "NucleationCaptives");
            }

            int freeRem = victim.Population;
            if (freeRem > 0)
            {
                int newCap = Math.Min(freeRem, (int)Math.Ceiling(freeRem * ch.NucleationCaptiveShare));
                if (newCap > 0)
                {
                    totalNucleated += WarfareEconomy.TransferPeople(w, victim, victor, newCap,
                        fromCaptives: false, toCaptives: true, record, "NucleationCaptives");
                }

                int freeLeft = victim.Population;
                if (freeLeft > 0)
                {
                    Camp refuge = FindNearestRefuge(w, victim.Tile, victim, victor, ch.CaptiveEscapeRefugeRange, priorConfederates, allowVictor: false);
                    int toRefuge = refuge != null ? (int)Math.Floor(freeLeft * (1.0 - ch.NucleationCapitalFreeShare)) : 0;
                    if (toRefuge > 0)
                    {
                        WarfareEconomy.TransferPeople(w, victim, refuge, toRefuge,
                            fromCaptives: false, toCaptives: false, record, "NucleationRefugees");
                    }
                    if (victim.Population > 0)
                    {
                        totalNucleated += WarfareEconomy.TransferPeople(w, victim, victor, victim.Population,
                            fromCaptives: false, toCaptives: false, record, "ForcedNucleation");
                    }
                }
            }

            // Finalize dead razed camp IN PLACE (NEVER remove from w.Camps!)
            victim.Population = 0;
            victim.Captives = 0;
            victim.CaptiveAssimilationRemainder = 0;
            victim.CaptiveEscapeRemainder = 0;
            victim.CaptiveOrigins = null;
            victim.Workforce?.Normalize(0);
            victim.IsVillage = false;
            victim.VillageTurns = 0;
            victim.GrowthRemainder = 0;
            victim.DeathRemainder = 0;
            victim.EmergencyExitFission = false;
            victim.TributeExports = null;
            victim.TributeOwed = null;
            victim.PolityObligation = null;
            victim.CorveeBuilderYears = 0;

            // 5. Reputation & History
            victor.PredatorReputation = Math.Min(1.0, NonNegativeFinite(victor.PredatorReputation) + 0.35);
            AppendReport(record, new PolityReport
            {
                Turn = w.Turn,
                Kind = "ForcedNucleation",
                ActorCamp = victor.Id,
                TargetCamp = victim.Id,
                Quantity = totalNucleated,
                Detail = "Synoecism"
            });
            if (formerSubs != null && formerSubs.Count > 0)
                PolityEconomy.TryInheritFormerSubordinates(w, victor, victim, formerSubs, record);
            return true;
        }

        // ---- Generational Cycling, Institutional Durability & Cultural Shock Posture (§5) ----
        public static double ReignLengthYears(WorldState w, int campId, int successionCount)
        {
            if (w?.Config?.Chalcolithic == null) return 22.0;
            double mean = w.Config.Chalcolithic.MeanReignYears;
            double u = Numbers.Random(w.Seed, SuccessionStream, campId, successionCount);
            return mean * (0.75 + 0.50 * u);
        }

        public static void AdvanceGenerationalCycling(WorldState w, TurnRecord record, double years,
            HashSet<int> defeatedCamps = null, HashSet<int> failedPatronOverlords = null)
        {
            if (!Enabled(w) || w.Polities == null)
                return;

            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            var graph = w.Polities;
            double dt = NonNegativeFinite(years);

            // Build O(C + |P| + |L|) lookup maps ONCE
            var campById = BuildCampMap(w);
            var confByCamp = BuildConfederacyMap(graph);
            var subsByOverlord = BuildSubordinatesMap(graph, campById);
            var capitalByCamp = BuildCapitalStateMap(graph);

            // Derive defeat & patron-failure sets if not supplied by caller
            if (defeatedCamps == null)
            {
                defeatedCamps = new HashSet<int>();
                if (record?.Raids != null)
                {
                    for (int i = 0; i < record.Raids.Count; i++)
                    {
                        var r = record.Raids[i];
                        if (r != null && r.BreachIntensity >= 0.35)
                            defeatedCamps.Add(r.Defender);
                    }
                }
            }
            if (failedPatronOverlords == null)
            {
                failedPatronOverlords = new HashSet<int>();
                if (record?.PolityReports != null)
                {
                    for (int i = 0; i < record.PolityReports.Count; i++)
                    {
                        var pr = record.PolityReports[i];
                        if (pr != null && string.Equals(pr.Kind, "PatronDefenseFailed", StringComparison.Ordinal))
                            failedPatronOverlords.Add(pr.ActorCamp);
                    }
                }
            }

            // Indexed truce lookup for O(1) Fracture truce upserts
            var truceByKey = new Dictionary<(int, int, string), DiplomaticTruce>(graph.Truces != null ? graph.Truces.Count : 0);
            if (graph.Truces != null)
            {
                for (int i = 0; i < graph.Truces.Count; i++)
                {
                    var t = graph.Truces[i];
                    if (t != null) truceByKey[(t.CampA, t.CampB, t.Reason ?? "Truce")] = t;
                }
            }

            void UpsertTruceIndexed(int campA, int campB, double endDays, string reason)
            {
                if (campA == campB) return;
                int lo = campA < campB ? campA : campB;
                int hi = campA < campB ? campB : campA;
                string tag = reason ?? "Truce";
                var key = (lo, hi, tag);
                if (truceByKey.TryGetValue(key, out var existing))
                {
                    if (endDays > existing.EndDays) existing.EndDays = endDays;
                }
                else
                {
                    graph.Truces ??= new List<DiplomaticTruce>();
                    var nt = new DiplomaticTruce { CampA = lo, CampB = hi, EndDays = endDays, Reason = tag };
                    graph.Truces.Add(nt);
                    truceByKey[key] = nt;
                }
            }

            // Mercantile Confederacy solidarity boost under shared shocks (§5.3)
            if (graph.Confederacies != null)
            {
                for (int i = 0; i < graph.Confederacies.Count; i++)
                {
                    var league = graph.Confederacies[i];
                    if (league?.Members == null || league.Members.Count < 2) continue;
                    for (int m = 0; m < league.Members.Count; m++)
                    {
                        int mId = league.Members[m];
                        if (!campById.TryGetValue(mId, out var mc) || mc.Population <= 0) continue;
                        double mEthos = PolityWarfareSeam.MartialEthos(w, mc);
                        if (!(mEthos <= -0.15)) continue;
                        double memShock = 0.0;
                        if (defeatedCamps.Contains(mId)) memShock += ch.LegitimacyDefeatShock;
                        if (mc.FoodNeedsMetRatio < 0.80)
                            memShock += ch.LegitimacyFamineShock * Numbers.Clamp((0.80 - ClampFinite(mc.FoodNeedsMetRatio, 0.0, 1.0)) / 0.20, 0.0, 1.0);
                        if (memShock > Epsilon)
                            league.Cohesion = Numbers.Clamp(ClampFinite(league.Cohesion, 0.0, 1.0) + 0.06 * memShock * Math.Max(0.0, -mEthos), 0.0, 1.0);
                    }
                }
            }

            var overlordIds = new List<int>(subsByOverlord.Keys);
            overlordIds.Sort();

            HashSet<int> fracturedPactIds = null;
            double fractureTruceDays = Math.Max(cfg.MinDays, dt > Epsilon ? dt * cfg.DaysPerYear : cfg.TurnDays);

            for (int oi = 0; oi < overlordIds.Count; oi++)
            {
                int overlordId = overlordIds[oi];
                if (!campById.TryGetValue(overlordId, out var overlord) || overlord.Population <= 0)
                    continue;

                var subs = subsByOverlord[overlordId];
                if (subs == null || subs.Count == 0)
                    continue;

                if (subs.Count > 1) subs.Sort((a, b) => a.Id.CompareTo(b.Id));

                if (!capitalByCamp.TryGetValue(overlordId, out var st) || st == null)
                {
                    st = new PolityCapitalState
                    {
                        Camp = overlordId,
                        Legitimacy = 0.75,
                        LastEnforcementEfficacy = 1.0
                    };
                    capitalByCamp[overlordId] = st;
                }

                confByCamp.TryGetValue(overlordId, out var league);
                var metrics = ComputeCapitalMetrics(w, overlord, campById, league, subs);
                double omega = metrics.OverextensionRatio;
                double eta = metrics.EnforcementEfficacy;
                double iDur = metrics.InstitutionalDurability;
                double fTrade = metrics.TradeSignalFactor;

                st.BandwidthCapacity = metrics.BandwidthCapacity;
                st.BandwidthLoad = metrics.BandwidthLoad;
                st.OverextensionRatio = omega;
                st.LastEnforcementEfficacy = eta;

                // 1. Discrete turn shocks (§5.2.1)
                double shock = 0.0;
                if (defeatedCamps.Contains(overlordId))
                    shock += ch.LegitimacyDefeatShock * (1.0 - 0.50 * iDur);
                if (overlord.FoodNeedsMetRatio < 0.80)
                {
                    double famineSev = Numbers.Clamp((0.80 - ClampFinite(overlord.FoodNeedsMetRatio, 0.0, 1.0)) / 0.20, 0.0, 1.0);
                    shock += ch.LegitimacyFamineShock * famineSev * (1.0 - 0.45 * iDur);
                }
                if (failedPatronOverlords.Contains(overlordId))
                    shock += 0.12 * (1.0 - 0.40 * iDur);

                double mVal = PolityWarfareSeam.MartialEthos(w, overlord);
                if (mVal < 0.0 && fTrade > Epsilon)
                    shock *= (1.0 - 0.20 * Math.Max(0.0, -mVal) * fTrade);

                double curLeg = Numbers.Clamp(ClampFinite(st.Legitimacy, 0.0, 1.0) - shock, 0.0, 1.0);
                double curShockMem = ClampFinite(st.RecentShockSeverity, 0.0, 1.0);
                double shockTarget = Numbers.Clamp(shock * 2.2 + Math.Max(0.0, omega - 1.0) * 0.5, 0.0, 1.0);
                double legBase = 0.30 + 0.65 * iDur - 0.30 * Math.Max(0.0, omega - 1.0);

                // 2 & 3. Deterministic physical-year succession clock interleaved with exact coupled
                // (RecentShockSeverity, Legitimacy) relaxation -> exact semigroup dt-invariance across SmoothCalendar splits!
                double reignYears = NonNegativeFinite(st.ReignYears);
                double remDt = dt;
                int succSteps = 0;

                while (remDt > Epsilon && succSteps < 2)
                {
                    double tK = ReignLengthYears(w, overlordId, st.SuccessionCount);
                    if (reignYears + remDt >= tK - 1e-9)
                    {
                        double dtHit = Math.Max(0.0, Math.Min(remDt, tK - reignYears));
                        if (dtHit > Epsilon)
                        {
                            AdvanceCoupledLegitimacyState(curShockMem, curLeg, shockTarget, legBase,
                                ch.ShockMemoryRelaxRate, ch.LegitimacyRelaxRate, dtHit,
                                out curShockMem, out curLeg);
                        }
                        reignYears = Math.Max(0.0, reignYears + dtHit - tK);
                        if (reignYears < 1e-12) reignYears = 0.0;
                        remDt = Math.Max(0.0, remDt - dtHit);
                        st.SuccessionCount++;
                        succSteps++;

                        double deltaLSucc = ch.SuccessionShockBase * (1.0 - 0.75 * iDur) * (1.0 + 0.35 * Math.Max(0.0, omega - 1.0));
                        curLeg = Numbers.Clamp(curLeg - deltaLSucc, 0.0, 1.0);

                        for (int si = 0; si < subs.Count; si++)
                        {
                            var p = subs[si];
                            bool integrated = p.DirectlyIntegrated || p.Kind == PactKind.DirectAnnexed;
                            double dip = (integrated ? 0.35 : 0.75) * deltaLSucc;
                            p.Loyalty = Numbers.Clamp(ClampFinite(p.Loyalty, 0.0, 1.0) - dip, 0.0, 1.0);
                        }

                        AppendReport(record, new PolityReport
                        {
                            Turn = w.Turn,
                            Kind = "Succession",
                            ActorCamp = overlordId,
                            TargetCamp = -1,
                            Quantity = deltaLSucc
                        });
                    }
                    else
                    {
                        break;
                    }
                }

                if (remDt > Epsilon)
                {
                    AdvanceCoupledLegitimacyState(curShockMem, curLeg, shockTarget, legBase,
                        ch.ShockMemoryRelaxRate, ch.LegitimacyRelaxRate, remDt,
                        out curShockMem, out curLeg);
                    reignYears += remDt;
                }

                st.ReignYears = NonNegativeFinite(reignYears);
                st.RecentShockSeverity = Numbers.Clamp(curShockMem, 0.0, 1.0);
                st.Legitimacy = Numbers.Clamp(curLeg, 0.0, 1.0);

                // 4. Polity Fracture & Core De-Integration Cascade (§5.2.4)
                if (st.Legitimacy < ch.PolityFractureLegitimacyThreshold)
                {
                    for (int si = 0; si < subs.Count; si++)
                    {
                        var p = subs[si];
                        if (!campById.TryGetValue(p.SubordinateCamp, out var sub) || sub.Population <= 0)
                            continue;

                        double dEff = EffectiveDistance(w, overlord, sub, out bool reachable, out bool sameRiver, out bool sameSea);
                        if (!reachable || !Finite(dEff))
                            dEff = w.Tiles != null && overlord.Tile >= 0 && sub.Tile >= 0
                                ? Math.Min(BandwidthDistanceCap, w.Map.Distance(overlord.Tile, sub.Tile)) : 0.0;

                        bool integrated = p.DirectlyIntegrated || p.Kind == PactKind.DirectAnnexed;
                        if (!integrated)
                        {
                            bool isCorridor = sameRiver || sameSea;
                            double drop = 0.28 * (1.0 - 0.45 * (isCorridor ? 1.0 : 0.0));
                            p.Loyalty = Numbers.Clamp(ClampFinite(p.Loyalty, 0.0, 1.0) - drop, 0.0, 1.0);
                            if (p.Loyalty < ch.VassalRebellionThreshold)
                            {
                                fracturedPactIds ??= new HashSet<int>();
                                fracturedPactIds.Add(p.Id);
                                UpsertTruceIndexed(sub.Id, overlordId, w.Days + fractureTruceDays, "Fracture");
                                AppendReport(record, new PolityReport
                                {
                                    Turn = w.Turn,
                                    Kind = "SuccessionFracture",
                                    ActorCamp = sub.Id,
                                    TargetCamp = overlordId,
                                    PolityId = p.Id,
                                    PactKind = p.Kind,
                                    Quantity = st.Legitimacy
                                });
                            }
                        }
                        else if (st.Legitimacy < ch.CoreDeintegrationLegitimacyThreshold
                            && omega > 1.25
                            && dEff > 0.70 * ch.AnnexMaxEffectiveDistance)
                        {
                            p.DirectlyIntegrated = false;
                            p.DirectiveKind = (int)SubordinateDirective.None;
                            p.Kind = PactKind.CoercedVassal;
                            p.BandwidthCost = PactBandwidthCost(cfg, p.Kind, false, SubordinateDirective.None, dEff);
                            AppendReport(record, new PolityReport
                            {
                                Turn = w.Turn,
                                Kind = "CoreDeintegrated",
                                ActorCamp = sub.Id,
                                TargetCamp = overlordId,
                                PolityId = p.Id,
                                PactKind = p.Kind,
                                Quantity = st.Legitimacy
                            });
                        }
                    }
                }

                // 5. Cultural Shock Posture (§5.3)
                if (st.RecentShockSeverity >= 0.30 || st.Legitimacy < 0.45)
                {
                    if (mVal >= 0.20) st.ShockPostureApplied = 1;
                    else if (mVal <= -0.15) st.ShockPostureApplied = 2;
                    else st.ShockPostureApplied = 0;
                }
                else
                {
                    st.ShockPostureApplied = 0;
                }
            }

            if (fracturedPactIds != null && fracturedPactIds.Count > 0)
                graph.Pacts.RemoveAll(p => p == null || fracturedPactIds.Contains(p.Id));

            // Synchronize CapitalStates cleanly (prunes overlords that lost all subordinates & refreshes bandwidth)
            UpdateCapitalStatesIndexed(w, graph, campById, confByCamp, capitalByCamp);
        }

        // Exact closed-form analytical solution for coupled (RecentShockSeverity, Legitimacy) ODE:
        //   dS/dt = lambdaS * (sTarget - S)
        //   dL/dt = lambdaL * (Clamp(legBase - 0.20 * S, 0.05, 1.0) - L)
        // Semigroup-exact across arbitrary SmoothCalendar turn splits (1x20 == 2x10 == 4x5 == 20x1 to < 1e-12).
        private static void AdvanceCoupledLegitimacyState(
            double s0, double l0, double sTarget, double legBase,
            double lambdaS, double lambdaL, double dt,
            out double sEnd, out double lEnd)
        {
            sEnd = Numbers.Clamp(CivicGovernance.Relax(s0, sTarget, lambdaS, dt), 0.0, 1.0);
            if (!(dt > 0.0) || !(lambdaL > 0.0))
            {
                lEnd = Numbers.Clamp(l0, 0.0, 1.0);
                return;
            }

            const double minEq = 0.05;
            const double maxEq = 1.00;
            const double beta = 0.20;

            double eq0 = legBase - beta * s0;
            double eqEnd = legBase - beta * sEnd;

            if (eq0 <= minEq && eqEnd <= minEq)
            {
                lEnd = Numbers.Clamp(CivicGovernance.Relax(l0, minEq, lambdaL, dt), 0.0, 1.0);
                return;
            }
            if (eq0 >= maxEq && eqEnd >= maxEq)
            {
                lEnd = Numbers.Clamp(CivicGovernance.Relax(l0, maxEq, lambdaL, dt), 0.0, 1.0);
                return;
            }

            // If target crosses 0.05 or 1.0 inside (0, dt), split analytically at earliest crossing.
            double deltaS = s0 - sTarget;
            if (Math.Abs(deltaS) > 1e-12 && lambdaS > 0.0)
            {
                double tHit = double.PositiveInfinity;
                double[] bounds = { minEq, maxEq };
                for (int b = 0; b < 2; b++)
                {
                    double sAtBound = (legBase - bounds[b]) / beta;
                    double ratio = (sAtBound - sTarget) / deltaS;
                    if (ratio > 0.0 && ratio < 1.0)
                    {
                        double candidate = -Math.Log(ratio) / lambdaS;
                        if (candidate > 1e-12 && candidate < dt - 1e-12 && candidate < tHit)
                            tHit = candidate;
                    }
                }
                if (!double.IsInfinity(tHit))
                {
                    AdvanceCoupledLegitimacyState(s0, l0, sTarget, legBase, lambdaS, lambdaL, tHit, out double sMid, out double lMid);
                    AdvanceCoupledLegitimacyState(sMid, lMid, sTarget, legBase, lambdaS, lambdaL, dt - tHit, out sEnd, out lEnd);
                    return;
                }
            }

            // Interior unclamped segment: exact integrating-factor formula using Expm1 for numerical stability.
            double lInf = legBase - beta * sTarget;
            double expL = Math.Exp(-lambdaL * dt);
            double diff = lambdaL - lambdaS;
            double coupling = Math.Abs(diff) > 1e-9
                ? lambdaL * expL * (PhysicalDemography.Expm1(diff * dt) / diff)
                : lambdaL * dt * expL;

            lEnd = Numbers.Clamp(lInf + (l0 - lInf) * expL - beta * deltaS * coupling, 0.0, 1.0);
        }

        // ---- Sparse Capital State Synchronization (O(C + |P| + |L|)) ----
        public static void UpdateCapitalStates(WorldState w)
        {
            if (!Enabled(w) || w.Polities == null)
                return;
            var graph = w.Polities;
            var campById = BuildCampMap(w);
            var confByCamp = BuildConfederacyMap(graph);
            var capitalByCamp = BuildCapitalStateMap(graph);
            UpdateCapitalStatesIndexed(w, graph, campById, confByCamp, capitalByCamp);
        }

        private static void UpdateCapitalStatesIndexed(WorldState w, PolityGraph graph,
            Dictionary<int, Camp> campById,
            Dictionary<int, Confederacy> confByCamp,
            Dictionary<int, PolityCapitalState> existingByCamp)
        {
            var subsByOverlord = BuildSubordinatesMap(graph, campById);
            if (subsByOverlord.Count == 0)
            {
                graph.CapitalStates = new List<PolityCapitalState>();
                return;
            }

            var overlordIds = new List<int>(subsByOverlord.Keys);
            overlordIds.Sort();
            var next = new List<PolityCapitalState>(overlordIds.Count);

            for (int i = 0; i < overlordIds.Count; i++)
            {
                int ovId = overlordIds[i];
                if (!campById.TryGetValue(ovId, out var overlord) || overlord.Population <= 0)
                    continue;
                var subs = subsByOverlord[ovId];
                if (subs == null || subs.Count == 0)
                    continue;

                // Update each pact's persisted BandwidthCost in the same linear pass
                for (int si = 0; si < subs.Count; si++)
                {
                    var p = subs[si];
                    if (campById.TryGetValue(p.SubordinateCamp, out var sub) && sub.Population > 0)
                        p.BandwidthCost = PactBandwidthCost(w, overlord, sub, p);
                }

                confByCamp.TryGetValue(ovId, out var league);
                var metrics = ComputeCapitalMetrics(w, overlord, campById, league, subs);

                PolityCapitalState st;
                if (!existingByCamp.TryGetValue(ovId, out st) || st == null)
                {
                    st = new PolityCapitalState
                    {
                        Camp = ovId,
                        Legitimacy = 0.75,
                        LastEnforcementEfficacy = 1.0
                    };
                }

                st.BandwidthCapacity = metrics.BandwidthCapacity;
                st.BandwidthLoad = metrics.BandwidthLoad;
                st.OverextensionRatio = metrics.OverextensionRatio;
                st.LastEnforcementEfficacy = metrics.EnforcementEfficacy;
                next.Add(st);
            }

            graph.CapitalStates = next;
        }

        // ---- Observation-Safe Targets & Unified Multi-Settlement Telemetry (§4.2, §6.1, §6.2) ----
        public static void ComputeGovernanceObservationTargets(
            WorldState w, Camp c,
            out bool canDirectAnnexCivicGate,
            out GovernanceDirectiveTarget[] directiveTargets,
            out int[] peacefulAnnexTargets,
            out GovernanceConquestTarget[] conquestTargets)
        {
            var subs = PolityEconomy.SubordinatesOf(w, c != null ? c.Id : -1);
            ComputeGovernanceObservationTargets(w, c, null, null, null, subs, null,
                out canDirectAnnexCivicGate, out directiveTargets, out peacefulAnnexTargets, out conquestTargets);
        }

        // O(1)-lookup friendly overload backed by PlanningIndex's prebuilt polity maps.
        // Populates identically in Build and BuildForValidation while keeping BuildForValidation.KnownSettlements empty.
        public static void ComputeGovernanceObservationTargets(
            WorldState w, Camp c,
            IReadOnlyDictionary<int, Camp> campById,
            IReadOnlyDictionary<int, Confederacy> confByCamp,
            IReadOnlyDictionary<int, TributePact> overlordPactBySub,
            IReadOnlyList<TributePact> mySubPacts,
            HashSet<long> activeTrucePairs,
            out bool canDirectAnnexCivicGate,
            out GovernanceDirectiveTarget[] directiveTargets,
            out int[] peacefulAnnexTargets,
            out GovernanceConquestTarget[] conquestTargets)
        {
            canDirectAnnexCivicGate = false;
            directiveTargets = Array.Empty<GovernanceDirectiveTarget>();
            peacefulAnnexTargets = Array.Empty<int>();
            conquestTargets = Array.Empty<GovernanceConquestTarget>();

            if (!Enabled(w) || c == null || c.Population <= 0 || w.Tiles == null || c.Tile < 0 || c.Tile >= w.Tiles.Length)
                return;

            canDirectAnnexCivicGate = CanDirectAnnexCivicGate(w, c, out _);

            TributePact myOverlord = overlordPactBySub != null
                ? (overlordPactBySub.TryGetValue(c.Id, out var op) ? op : null)
                : PolityEconomy.OverlordPactOf(w, c.Id);
            if (myOverlord != null)
                return; // Subordinates cannot issue directives or annex/subjugate.

            var cfg = w.Config;
            var ch = cfg.Chalcolithic;
            Confederacy myLeague = confByCamp != null
                ? (confByCamp.TryGetValue(c.Id, out var ml) ? ml : null)
                : PolityEconomy.ConfederacyOf(w, c.Id);

            double bCap = BandwidthCapacity(w, c);
            double bLoad = myLeague != null && myLeague.Members != null && myLeague.Members.Count >= 2
                ? ConfederacyBandwidthCost(cfg, myLeague.Members.Count) : 0.0;

            int subCount = 0;
            Dictionary<int, TributePact> mySubByCamp = null;
            Dictionary<int, double> mySubCost = null;
            List<GovernanceDirectiveTarget> dirList = null;

            if (mySubPacts != null && mySubPacts.Count > 0)
            {
                mySubByCamp = new Dictionary<int, TributePact>(mySubPacts.Count);
                mySubCost = new Dictionary<int, double>(mySubPacts.Count);
                dirList = new List<GovernanceDirectiveTarget>(mySubPacts.Count);

                for (int i = 0; i < mySubPacts.Count; i++)
                {
                    var sp = mySubPacts[i];
                    if (sp == null || sp.OverlordCamp != c.Id) continue;
                    var sub = LookupCamp(w, sp.SubordinateCamp, campById);
                    if (sub == null || sub.Population <= 0) continue;

                    double cost = PactBandwidthCost(w, c, sub, sp);
                    bLoad += cost;
                    subCount++;
                    mySubByCamp[sp.SubordinateCamp] = sp;
                    mySubCost[sp.SubordinateCamp] = cost;
                    dirList.Add(new GovernanceDirectiveTarget
                    {
                        Camp = sp.SubordinateCamp,
                        AllowedDirectiveMask = AllowedDirectiveMask(sp)
                    });
                }
            }

            if (dirList != null && dirList.Count > 0)
            {
                if (dirList.Count > 1) dirList.Sort((a, b) => a.Camp.CompareTo(b.Camp));
                directiveTargets = dirList.ToArray();
            }

            // Peaceful Direct Annexation targets (mode = 0)
            if (canDirectAnnexCivicGate && mySubPacts != null && mySubPacts.Count > 0)
            {
                List<int> peacefulList = null;
                for (int i = 0; i < mySubPacts.Count; i++)
                {
                    var sp = mySubPacts[i];
                    if (sp == null || sp.OverlordCamp != c.Id) continue;
                    if (sp.DirectlyIntegrated || sp.Kind == PactKind.DirectAnnexed) continue;
                    if (ClampFinite(sp.Loyalty, 0.0, 1.0) < ch.PeacefulAnnexMinLoyalty - 1e-12) continue;

                    var sub = LookupCamp(w, sp.SubordinateCamp, campById);
                    if (sub == null || sub.Population <= 0) continue;

                    double dEff = EffectiveDistance(w, c, sub, out bool reachable, out _, out _);
                    if (!reachable || dEff > ch.AnnexMaxEffectiveDistance + 1e-9) continue;

                    double priorCost = mySubCost != null && mySubCost.TryGetValue(sp.SubordinateCamp, out double pc) ? pc : 0.0;
                    var dir = NormalizeDirective(sp.DirectiveKind);
                    if (!IsDirectiveAllowed(sp, dir)) dir = SubordinateDirective.None;
                    double annexCost = PactBandwidthCost(cfg, PactKind.DirectAnnexed, true, dir, dEff);
                    double omegaAfter = (Math.Max(0.0, bLoad - priorCost) + annexCost) / Math.Max(0.25, bCap);
                    if (omegaAfter <= ch.AnnexMaxProjectedOverextension + 1e-9)
                    {
                        peacefulList ??= new List<int>(4);
                        if (!peacefulList.Contains(sp.SubordinateCamp))
                            peacefulList.Add(sp.SubordinateCamp);
                    }
                }
                if (peacefulList != null && peacefulList.Count > 0)
                {
                    if (peacefulList.Count > 1) peacefulList.Sort();
                    peacefulAnnexTargets = peacefulList.ToArray();
                }
            }

            // Conquest campaign targets (modes 1..3) — strictly fog-safe from c.People.Memory.Contacts & c's own sailing!
            var contacts = c.People?.Memory?.Contacts;
            if (PolityWarfareSeam.CanProjectCoercion(w, c) && contacts != null && contacts.Count > 0)
            {
                bool sailing = FishingEconomy.SailingEnabled(w, c);
                int tileCount = w.Tiles.Length;
                var map = w.Map;
                int maxAnyHex = PolityEconomy.WealthTributeRange(cfg, true, sailing);
                List<GovernanceConquestTarget> conqList = null;
                HashSet<int> seenConq = null;

                for (int i = 0; i < contacts.Count; i++)
                {
                    var k = contacts[i];
                    if (k == null || k.Moved || k.Tile < 0 || k.Tile >= tileCount) continue;
                    if (k.Camp == c.Id || k.Owner == c.Player) continue;
                    if (map.Distance(c.Tile, k.Tile) > maxAnyHex) continue;
                    if (myLeague != null && myLeague.Members != null && myLeague.Members.BinarySearch(k.Camp) >= 0) continue;

                    TributePact existingPact = null;
                    bool alreadyMySub = mySubByCamp != null && mySubByCamp.TryGetValue(k.Camp, out existingPact);
                    if (alreadyMySub && (existingPact.DirectlyIntegrated || existingPact.Kind == PactKind.DirectAnnexed))
                        continue;

                    long pairKey = PolityPlan.PairKey(c.Id, k.Camp);
                    bool hasTruce = activeTrucePairs != null
                        ? activeTrucePairs.Contains(pairKey)
                        : PolityEconomy.HasActiveTruce(w, c.Id, k.Camp, w.Days);
                    if (hasTruce) continue;

                    double dEff = EffectiveDistanceFromTiles(w, c.Tile, k.Tile, sailing,
                        out bool reachable, out bool sameRiver, out bool sameSea);
                    if (!reachable || !Finite(dEff)) continue;

                    int hexDist = map.Distance(c.Tile, k.Tile);
                    if (hexDist > PolityEconomy.WealthTributeRange(cfg, sameRiver, sameSea)) continue;

                    int modeMask = 0;
                    bool canAddSub = alreadyMySub || subCount < ch.MaxTributariesPerOverlord;

                    // Mode 1: ConquerAnnex
                    if (canDirectAnnexCivicGate && canAddSub && dEff <= ch.AnnexMaxEffectiveDistance + 1e-9)
                    {
                        double priorCost = alreadyMySub && mySubCost != null && mySubCost.TryGetValue(k.Camp, out double pc) ? pc : 0.0;
                        var dir = alreadyMySub ? NormalizeDirective(existingPact.DirectiveKind) : SubordinateDirective.None;
                        if (alreadyMySub && !IsDirectiveAllowed(existingPact, dir)) dir = SubordinateDirective.None;
                        double annexCost = PactBandwidthCost(cfg, PactKind.DirectAnnexed, true, dir, dEff);
                        double omegaAfter = (Math.Max(0.0, bLoad - priorCost) + annexCost) / Math.Max(0.25, bCap);
                        if (omegaAfter <= ch.AnnexMaxProjectedOverextension + 1e-9)
                            modeMask |= 1 << (int)ConquestMode.ConquerAnnex;
                    }

                    // Mode 2: ConquerNucleate (synoecism razes target; requires no subordinate slot)
                    if (dEff <= ch.NucleationMaxEffectiveDistance + 1e-9)
                        modeMask |= 1 << (int)ConquestMode.ConquerNucleate;

                    // Mode 3: ConquerHarshSubjugate
                    if (canAddSub)
                        modeMask |= 1 << (int)ConquestMode.ConquerHarshSubjugate;

                    if (modeMask != 0)
                    {
                        seenConq ??= new HashSet<int>();
                        if (seenConq.Add(k.Camp))
                        {
                            conqList ??= new List<GovernanceConquestTarget>(4);
                            conqList.Add(new GovernanceConquestTarget
                            {
                                Camp = k.Camp,
                                AllowedModeMask = modeMask,
                                EffectiveDistance = dEff,
                                RiverCorridor = sameRiver,
                                SailingCorridor = sameSea
                            });
                        }
                    }
                }

                if (conqList != null && conqList.Count > 0)
                {
                    if (conqList.Count > 1) conqList.Sort((a, b) => a.Camp.CompareTo(b.Camp));
                    conquestTargets = conqList.ToArray();
                }
            }
        }

        // Owner-only telemetry builder for DirectlyIntegrated subordinates ONLY (never leaks indirect vassal private stocks).
        public static ObservedIntegratedSubordinateDto[] BuildIntegratedSubordinateDtos(
            WorldState w, Camp capital,
            IReadOnlyDictionary<int, Camp> campById,
            IReadOnlyList<TributePact> mySubPacts,
            double enforcementEfficacy)
        {
            if (!Enabled(w) || capital == null || capital.Population <= 0 || mySubPacts == null || mySubPacts.Count == 0)
                return Array.Empty<ObservedIntegratedSubordinateDto>();

            List<ObservedIntegratedSubordinateDto> list = null;
            var cfg = w.Config;
            for (int i = 0; i < mySubPacts.Count; i++)
            {
                var sp = mySubPacts[i];
                if (sp == null || sp.OverlordCamp != capital.Id) continue;
                if (!sp.DirectlyIntegrated && sp.Kind != PactKind.DirectAnnexed) continue;

                var sub = LookupCamp(w, sp.SubordinateCamp, campById);
                if (sub == null || sub.Population <= 0) continue;

                double cost = PactBandwidthCost(w, capital, sub, sp, out double dEff, out bool sameRiver, out bool sameSea);
                WarfareEconomy.FortificationCapital(w, sub, w.Days, out int fortTier);
                double fortCov = WarfareEconomy.FortificationCoverage(w, sub, useActiveIfSet: false);
                int foodCond = Knowledge.Band(sub.Food, Math.Max(1.0, sub.Population * cfg.Consumption * cfg.GenerationIntervals), cfg);
                int retinue = sub.Workforce != null ? Math.Max(0, CultivationEconomy.Workers(sub, WorkforceRoles.Retinue)) : 0;
                var dir = NormalizeDirective(sp.DirectiveKind);
                if (!IsDirectiveAllowed(sp, dir)) dir = SubordinateDirective.None;

                list ??= new List<ObservedIntegratedSubordinateDto>(4);
                list.Add(new ObservedIntegratedSubordinateDto
                {
                    Camp = sub.Id,
                    Tile = sub.Tile,
                    Population = sub.Population,
                    FoodCondition = foodCond,
                    DeficitTurns = sub.DeficitTurns,
                    FortificationTier = fortTier,
                    FortificationCoverage = fortCov,
                    CopperIngots = sub.Inventory != null ? sub.Inventory.CopperIngots : 0.0,
                    CopperWeapons = sub.Inventory != null ? sub.Inventory.CopperWeapons : 0.0,
                    SmelterCapacity = CopperEconomy.SmelterCapacity(w, sub, w.Days),
                    RetinuePopulation = retinue,
                    ActiveDirective = dir,
                    DirectiveCompliance = EffectiveComplianceMultiplier(w, sp, enforcementEfficacy),
                    LoyaltyBand = PolityEconomy.ComputeLoyaltyBand(sp.Loyalty),
                    BandwidthCost = cost,
                    EffectiveDistance = dEff,
                    RiverCorridor = sameRiver,
                    SailingCorridor = sameSea
                });
            }

            if (list == null || list.Count == 0)
                return Array.Empty<ObservedIntegratedSubordinateDto>();
            if (list.Count > 1) list.Sort((a, b) => a.Camp.CompareTo(b.Camp));
            return list.ToArray();
        }

        // ---- Fast Sparse Lookup Helper (O(log |CapitalStates|) binary search on canonical sorted list) ----
        public static bool TryFindCapitalState(WorldState w, int campId, out PolityCapitalState state)
        {
            state = null;
            var list = w?.Polities?.CapitalStates;
            if (list == null || list.Count == 0) return false;
            int lo = 0, hi = list.Count - 1;
            while (lo <= hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                var st = list[mid];
                if (st == null) break;
                int cmp = st.Camp.CompareTo(campId);
                if (cmp == 0) { state = st; return true; }
                if (cmp < 0) lo = mid + 1;
                else hi = mid - 1;
            }
            // Safe linear fallback only if an unsorted hand-crafted list was supplied
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].Camp == campId)
                {
                    state = list[i];
                    return true;
                }
            }
            return false;
        }

        // ---- Structural Validation (SaveCodec.MigrateGenerationalDefaults & TurnResolver.Invariants) ----
        // Safe when w.Tiles == null (SaveCodec.Load calls MigrateGenerationalDefaults before reading tiles).
        public static void Validate(WorldState w)
        {
            if (w == null) return;
            if (!TryValidate(w, out string message))
                throw new InvalidOperationException(message);
        }

        internal static void ValidateLoaded(WorldState w)
        {
            if (w == null) return;
            if (!TryValidate(w, out string message))
                throw new InvalidDataException(message);
        }

        private static bool TryValidate(WorldState w, out string message)
        {
            var g = w.Polities;
            if (!Enabled(w))
            {
                if (g != null)
                {
                    if (g.CapitalStates != null)
                    {
                        message = "PolityGraph.CapitalStates must be null when GovernanceEnabled is false.";
                        return false;
                    }
                    if (g.Pacts != null)
                    {
                        for (int i = 0; i < g.Pacts.Count; i++)
                        {
                            var p = g.Pacts[i];
                            if (p == null) continue;
                            if (p.Kind == PactKind.DirectAnnexed || p.DirectlyIntegrated || p.DirectiveKind != 0)
                            {
                                message = "Slice D TributePact governance fields must be inactive when GovernanceEnabled is false.";
                                return false;
                            }
                        }
                    }
                }
                message = null;
                return true;
            }

            if (g == null)
            {
                message = null;
                return true;
            }

            // O(C) alive camp set built ONCE
            var aliveCamps = new HashSet<int>(w.Camps != null ? w.Camps.Count : 0);
            if (w.Camps != null)
            {
                for (int i = 0; i < w.Camps.Count; i++)
                {
                    var c = w.Camps[i];
                    if (c != null && c.Population > 0)
                        aliveCamps.Add(c.Id);
                }
            }

            if (g.Pacts != null)
            {
                for (int i = 0; i < g.Pacts.Count; i++)
                {
                    var p = g.Pacts[i];
                    if (p == null) continue;
                    bool isAnnexedKind = p.Kind == PactKind.DirectAnnexed;
                    if (p.DirectlyIntegrated != isAnnexedKind)
                    {
                        message = "TributePact.DirectlyIntegrated must match Kind == PactKind.DirectAnnexed.";
                        return false;
                    }
                    if (!Enum.IsDefined(typeof(SubordinateDirective), p.DirectiveKind))
                    {
                        message = "TributePact.DirectiveKind out of SubordinateDirective bounds.";
                        return false;
                    }
                    var dir = (SubordinateDirective)p.DirectiveKind;
                    if (!IsDirectiveAllowed(p, dir))
                    {
                        message = "PatronClient TributePact cannot hold non-defensive SubordinateDirective.";
                        return false;
                    }
                    if (!FiniteNonNegative(p.BandwidthCost))
                    {
                        message = "TributePact.BandwidthCost must be finite and nonnegative.";
                        return false;
                    }
                }
            }

            if (g.CapitalStates != null)
            {
                int prevCamp = -1;
                for (int i = 0; i < g.CapitalStates.Count; i++)
                {
                    var st = g.CapitalStates[i];
                    if (st == null || st.Camp <= prevCamp || !aliveCamps.Contains(st.Camp)
                        || !FiniteNonNegative(st.BandwidthCapacity)
                        || !FiniteNonNegative(st.BandwidthLoad)
                        || !FiniteNonNegative(st.OverextensionRatio)
                        || !FiniteNonNegative(st.ReignYears)
                        || !FiniteInRange(st.Legitimacy, 0.0, 1.0)
                        || st.SuccessionCount < 0
                        || !FiniteInRange(st.RecentShockSeverity, 0.0, 1.0)
                        || !FiniteInRange(st.LastEnforcementEfficacy, 0.0, 1.0)
                        || st.ShockPostureApplied < 0 || st.ShockPostureApplied > 2)
                    {
                        message = "Invalid PolityCapitalState.";
                        return false;
                    }
                    prevCamp = st.Camp;
                }
            }

            message = null;
            return true;
        }

        // ---- Internal O(C) Map Builders & Local Helpers ----
        internal static Dictionary<int, Camp> BuildCampMap(WorldState w)
        {
            var map = new Dictionary<int, Camp>(w?.Camps != null ? w.Camps.Count : 0);
            if (w?.Camps == null) return map;
            for (int i = 0; i < w.Camps.Count; i++)
            {
                var c = w.Camps[i];
                if (c != null) map[c.Id] = c;
            }
            return map;
        }

        internal static Dictionary<int, Confederacy> BuildConfederacyMap(PolityGraph graph)
        {
            var map = new Dictionary<int, Confederacy>();
            if (graph?.Confederacies == null) return map;
            for (int i = 0; i < graph.Confederacies.Count; i++)
            {
                var l = graph.Confederacies[i];
                if (l?.Members == null) continue;
                for (int m = 0; m < l.Members.Count; m++)
                    map[l.Members[m]] = l;
            }
            return map;
        }

        internal static Dictionary<int, List<TributePact>> BuildSubordinatesMap(PolityGraph graph, Dictionary<int, Camp> campById)
        {
            var map = new Dictionary<int, List<TributePact>>();
            if (graph?.Pacts == null) return map;
            for (int i = 0; i < graph.Pacts.Count; i++)
            {
                var p = graph.Pacts[i];
                if (p == null) continue;
                if (campById != null)
                {
                    if (!campById.TryGetValue(p.OverlordCamp, out var ov) || ov.Population <= 0) continue;
                    if (!campById.TryGetValue(p.SubordinateCamp, out var sub) || sub.Population <= 0) continue;
                }
                if (!map.TryGetValue(p.OverlordCamp, out var list))
                    map[p.OverlordCamp] = list = new List<TributePact>(4);
                list.Add(p);
            }
            return map;
        }

        internal static Dictionary<int, PolityCapitalState> BuildCapitalStateMap(PolityGraph graph)
        {
            var map = new Dictionary<int, PolityCapitalState>(graph?.CapitalStates != null ? graph.CapitalStates.Count : 0);
            if (graph?.CapitalStates == null) return map;
            for (int i = 0; i < graph.CapitalStates.Count; i++)
            {
                var st = graph.CapitalStates[i];
                if (st != null) map[st.Camp] = st;
            }
            return map;
        }

        private static Camp LookupCamp(WorldState w, int campId, IReadOnlyDictionary<int, Camp> campById)
        {
            if (campById != null)
                return campById.TryGetValue(campId, out var c) ? c : null;
            if (w?.Camps == null) return null;
            for (int i = 0; i < w.Camps.Count; i++)
                if (w.Camps[i] != null && w.Camps[i].Id == campId)
                    return w.Camps[i];
            return null;
        }

        private static Camp FindNearestRefuge(WorldState w, int originTile, Camp victim, Camp victor,
            int maxRange, HashSet<int> priorConfederates, bool allowVictor)
        {
            if (w?.Camps == null || originTile < 0 || w.Tiles == null || originTile >= w.Tiles.Length)
                return null;
            var map = w.Map;
            Camp best = null;
            bool bestAffinity = false;
            int bestDist = int.MaxValue;

            for (int i = 0; i < w.Camps.Count; i++)
            {
                var cand = w.Camps[i];
                if (cand == null || cand.Population <= 0 || cand.Id == victim.Id) continue;
                if (!allowVictor && cand.Id == victor.Id) continue;
                if (cand.Tile < 0 || cand.Tile >= w.Tiles.Length) continue;
                int d = map.Distance(originTile, cand.Tile);
                if (d > maxRange) continue;

                bool aff = (priorConfederates != null && priorConfederates.Contains(cand.Id))
                    || (victim.People != null && cand.People != null && Kinship.Affinity(victim.People, cand.People) > 0.25);

                if (best == null
                    || (aff && !bestAffinity)
                    || (aff == bestAffinity && (d < bestDist || (d == bestDist && cand.Id < best.Id))))
                {
                    best = cand;
                    bestAffinity = aff;
                    bestDist = d;
                }
            }
            return best;
        }

        private static void RemoveFromConfederacy(PolityGraph graph, int campId)
        {
            if (graph?.Confederacies == null) return;
            for (int i = graph.Confederacies.Count - 1; i >= 0; i--)
            {
                var l = graph.Confederacies[i];
                if (l?.Members == null || !l.Members.Remove(campId)) continue;
                if (l.Members.Count < 2)
                {
                    graph.Confederacies.RemoveAt(i);
                }
                else
                {
                    if (l.AnchorCamp == campId) l.AnchorCamp = l.Members[0];
                    if (l.LeadingMemberCamp == campId) l.LeadingMemberCamp = -1;
                }
            }
        }

        private static void UpsertTruceLinear(PolityGraph graph, int campA, int campB, double endDays, string reason)
        {
            if (graph == null || campA == campB) return;
            graph.Truces ??= new List<DiplomaticTruce>();
            int lo = campA < campB ? campA : campB;
            int hi = campA < campB ? campB : campA;
            string tag = reason ?? "Truce";
            for (int i = 0; i < graph.Truces.Count; i++)
            {
                var t = graph.Truces[i];
                if (t != null && t.CampA == lo && t.CampB == hi && string.Equals(t.Reason, tag, StringComparison.Ordinal))
                {
                    if (endDays > t.EndDays) t.EndDays = endDays;
                    return;
                }
            }
            graph.Truces.Add(new DiplomaticTruce { CampA = lo, CampB = hi, EndDays = endDays, Reason = tag });
        }

        private static void AppendReport(TurnRecord record, PolityReport report)
        {
            if (record == null || report == null) return;
            record.PolityReports ??= new List<PolityReport>();
            record.PolityReports.Add(report);
        }

        private static double ClampEffectiveDistanceForBandwidth(double effectiveDistance)
            => double.IsNaN(effectiveDistance) || effectiveDistance <= 0.0
                ? 0.0
                : (double.IsInfinity(effectiveDistance) ? BandwidthDistanceCap : Math.Min(BandwidthDistanceCap, effectiveDistance));

        private static double ClampFinite(double v, double lo, double hi)
            => double.IsNaN(v) ? 0.0 : (double.IsInfinity(v) ? (v > 0 ? hi : lo) : Numbers.Clamp(v, lo, hi));

        private static double NonNegativeFinite(double v)
            => double.IsNaN(v) || v <= 0.0 ? 0.0 : (double.IsInfinity(v) ? double.MaxValue : v);

        private static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        private static bool FiniteInRange(double v, double lo, double hi)
            => Finite(v) && v >= lo && v <= hi;

        private static bool FiniteNonNegative(double v)
            => Finite(v) && v >= 0.0;
    }
}
